using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace GameCore;

public enum RaidStatus
{
    /// <summary>Declared; the party is on the road until <see cref="RaidRecord.ArrivesAtUnixMs"/>.</summary>
    Marching,
    /// <summary>The service fought it out; <see cref="RaidRecord.Result"/> is confirmed.</summary>
    Resolved,
}

/// <summary>
/// One declared raid as the service keeps it. The attacker's numbers and the target revision are frozen at declaration,
/// so the result depends only on what was declared and when. Immutable: the service replaces a record when it changes.
/// </summary>
public sealed record RaidRecord
{
    public string Id { get; init; } = "";
    public string AttackerId { get; init; } = "";
    public string AttackerName { get; init; } = "";
    public RaidFighter Attacker { get; init; } = RaidFighter.Garrison("Raider", 1, null);
    public string TargetId { get; init; } = "";
    public string TargetName { get; init; } = "";
    public string TargetHolder { get; init; } = "";
    /// <summary>The raided hold's account id ("" for provinces and old visit cards); its defender notice goes there.</summary>
    public string TargetHolderId { get; init; } = "";
    public RaidTargetKind Kind { get; init; }
    public long TargetRevision { get; init; }
    public long DeclaredAtUnixMs { get; init; }
    public long ArrivesAtUnixMs { get; init; }
    public RaidStatus Status { get; init; }
    public RaidResult? Result { get; init; }
    /// <summary>The raider has collected the loot (handed over exactly once by <see cref="IRaidService.ClaimRaid"/>).</summary>
    public bool LootClaimed { get; init; }

    public bool Marching => Status == RaidStatus.Marching;
    public bool Due(long nowUnixMs) => Marching && nowUnixMs >= ArrivesAtUnixMs;
    /// <summary>A won raid whose loot has not been handed over yet.</summary>
    public bool Unclaimed => Result is { Victory: true, LootTotal: > 0 } && !LootClaimed;
}

/// <summary>
/// The service's answer to a raid request: the targets as the service holds them (read-only), the actor's raids newest
/// first, the raid ledger <see cref="Revision"/>, loot handed over by this call (<see cref="Claimed"/>), and the raid ids
/// resolved while handling it. A client shows targets and results only from replies.
/// </summary>
public sealed record RaidReply(
    GuildReplyStatus Status, string Message, IReadOnlyList<RaidTarget> Targets, IReadOnlyList<RaidRecord> Raids,
    long Revision, long ServerUnixMs, IReadOnlyDictionary<string, int> Claimed, IReadOnlyList<string> Resolved,
    bool Persisted = true)
{
    public bool Ok => Status == GuildReplyStatus.Ok;
    public RaidTarget? Target(string? id) => Targets.FirstOrDefault(t => t.Id == id);
    public RaidRecord? Raid(string? id) => Raids.FirstOrDefault(r => r.Id == id);

    public static RaidReply Unavailable(string message) => new(GuildReplyStatus.Unavailable, message,
        Array.Empty<RaidTarget>(), Array.Empty<RaidRecord>(), 0, 0, new Dictionary<string, int>(), Array.Empty<string>());
}

/// <summary>
/// Asynchronous PvP: a thin extension of the guild service (every <see cref="IGuildService"/> is one). A raid is a
/// declared request; the service freezes the attacker, marches for <see cref="RaidRules.MarchMs"/> on its own clock and
/// resolves the fight offline with <see cref="RaidRules.Resolve"/> when it next handles a raid call after arrival.
/// Only the service changes a defender (<see cref="RaidRules.Apply"/>), and only when it confirms a result.
///
/// <paramref name="actorId"/> is the prototype's stand-in for the signed-in session (a real server ignores it).
/// </summary>
public interface IRaidService
{
    /// <summary>Resolves raids that have arrived, then returns targets and the actor's raids.</summary>
    Task<RaidReply> FetchRaids(string actorId);

    /// <summary>
    /// Declares a raid. <paramref name="attacker"/> is the raider's combat numbers now (the stub trusts and clamps them;
    /// a server reads its own copy of the hero). For a province only <c>target.Id</c> is read. For a snapshot the
    /// service registers the hold the first time it sees it and uses its own ledger after that.
    /// </summary>
    Task<RaidReply> DeclareRaid(string actorId, RaidFighter attacker, RaidTarget target);

    /// <summary>Hands over a won raid's loot once (later calls are refused).</summary>
    Task<RaidReply> ClaimRaid(string actorId, string raidId);
}

/// <summary>The raid half of the in-process stub (see GuildService.cs for the guild half).</summary>
public sealed partial class LocalGuildService
{
    public const int MaxRaidsKept = 40, RaidsPerReply = 8;

    private readonly IGuildStore? _raidStore;
    private readonly List<RaidTarget> _targets = new();
    private readonly List<RaidRecord> _raids = new();
    private long _raidRevision = 1;
    private int _nextRaidId = 1;
    private bool _raidDirty;

    /// <summary>Why the stored raid ledger could not be loaded (null when it loaded or there was none).</summary>
    public string? RaidUnavailableReason { get; private set; }

    /// <summary>
    /// The provinces the stub starts with: three holds held by rival guilds, weakest first. A server would own its
    /// own map; these exist so the prototype can raid with nobody else online.
    /// </summary>
    public static IReadOnlyList<RaidTarget> SeedProvinces()
    {
        RaidTarget P(string id, string name, string holder, int level, int units, (int, int, int, int) s, params (string Kind, int Row, int Col)[] tiles)
        {
            var list = tiles.Select(t => new VisitTile(t.Kind, t.Row, t.Col, BuildingState.Ready)).ToList();
            var k = KingdomModifierSnapshot.FromBuildings(list.Select(t => new KingdomBuilding(t.Kind == "WallsCorner" ? "Walls" : t.Kind, t.State)));
            var stores = new Dictionary<string, int> { ["Food"] = s.Item1, ["Wood"] = s.Item2, ["Stone"] = s.Item3, ["Gold"] = s.Item4 };
            return RaidTarget.Create(RaidTargetKind.Province, $"province:{id}", name, holder,
                RaidFighter.Garrison($"{name} garrison", level, k, units), stores, list);
        }
        return new[]
        {
            P("greywater", "Greywater Ford", "the Ashen Banner", 4, 1, (420, 300, 140, 90),
                ("Keep", 2, 2), ("Farm", 4, 1), ("Granary", 4, 0), ("Cottage", 1, 2), ("LumberCamp", 1, 5)),
            P("thornfield", "Thornfield March", "House Varr", 14, 3, (900, 700, 560, 380),
                ("Keep", 2, 2), ("Gate", 1, 0), ("Walls", 0, 1), ("Walls", 0, 2), ("Barracks", 2, 3), ("Market", 2, 4),
                ("Stables", 4, 2), ("Farm", 4, 1)),
            P("high_cairn", "High Cairn", "the Iron Pact", 30, 6, (1500, 1200, 1500, 1100),
                ("Keep", 2, 2), ("WallsCorner", 0, 0), ("Walls", 0, 1), ("Walls", 0, 2), ("Gate", 1, 0), ("Watchtower", 0, 5),
                ("Barracks", 2, 3), ("ArcheryRange", 4, 3), ("Mint", 1, 4), ("Infirmary", 3, 0)),
        };
    }

    private void LoadRaids()
    {
        _targets.AddRange(SeedProvinces());
        if (_raidStore == null) return;
        string? text;
        try { text = _raidStore.Read(); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            RaidUnavailableReason = e.Message;
            return;
        }
        if (text == null) return;
        try
        {
            var ledger = RaidWire.LedgerFromJson(text);
            foreach (var t in ledger.Targets)
            {
                int i = _targets.FindIndex(x => x.Id == t.Id);
                if (i >= 0) _targets[i] = t;
                else if (t.Kind == RaidTargetKind.Snapshot) _targets.Add(t); // a province the stub no longer seeds is dropped
            }
            _raids.AddRange(ledger.Raids.Take(MaxRaidsKept));
            _raidRevision = Math.Max(1, ledger.Revision);
            _nextRaidId = Math.Max(ledger.NextId, _raids.Count + 1);
        }
        catch (FormatException e)
        {
            RaidUnavailableReason = e.Message;
            _targets.Clear();
            _raids.Clear();
        }
    }

    public Task<RaidReply> FetchRaids(string actorId)
    {
        if (RaidUnavailableReason != null) return Task.FromResult(RaidReply.Unavailable("Raid ledger not loaded"));
        long now = _clock();
        var resolved = AdvanceRaids(now);
        bool persisted = !_raidDirty || SaveRaids(now);
        return Task.FromResult(RaidReplyFor(actorId, GuildReplyStatus.Ok, "", now, resolved, null, persisted));
    }

    public Task<RaidReply> DeclareRaid(string actorId, RaidFighter attacker, RaidTarget target)
    {
        if (RaidUnavailableReason != null) return Task.FromResult(RaidReply.Unavailable("Raid ledger not loaded"));
        long now = _clock();
        var resolved = AdvanceRaids(now);
        RaidReply No(string why) => RaidReplyFor(actorId, GuildReplyStatus.Refused, why, now, resolved, null,
            !_raidDirty || SaveRaids(now));
        if (string.IsNullOrWhiteSpace(actorId)) return Task.FromResult(No("Sign in first"));
        if (attacker == null || target == null || string.IsNullOrEmpty(target.Id)) return Task.FromResult(No("No target"));
        attacker = attacker.Sane();
        var known = _targets.FirstOrDefault(t => t.Id == target.Id);
        // Snapshot keys predate holder ids. A reused key must still refer to the saved defender.
        if (known?.Kind == RaidTargetKind.Snapshot && known.HolderId != DefenderMatch.Clean(target.HolderId))
            return Task.FromResult(No("That card's defender differs from the saved hold. Open a freshly shared visit card."));
        if (known == null)
        {
            if (target.Kind != RaidTargetKind.Snapshot || !target.Id.StartsWith("snap:")) return Task.FromResult(No("No such province"));
            // Stub trust: the first sight of a snapshot registers it as sent (a server would hold the snapshot itself).
            known = RaidTarget.Create(RaidTargetKind.Snapshot, target.Id, target.Name, target.Holder, target.Defender,
                target.Stores, target.Tiles, holderId: target.HolderId);
        }
        // Your own hold: by account id when the card carries one, else (old cards) by display name.
        if (known.Kind == RaidTargetKind.Snapshot && DefenderMatch.AddressedTo(known.HolderId, known.Holder, new[] { actorId }, new[] { attacker.Name }))
            return Task.FromResult(No("You cannot raid your own hold"));
        if (_raids.Any(r => r.Marching && r.AttackerId == actorId)) return Task.FromResult(No("Your raiders are already marching"));
        if (_raids.Any(r => r.Marching && r.TargetId == known.Id)) return Task.FromResult(No($"{known.Name} is already under attack"));
        var last = _raids.Where(r => r.AttackerId == actorId && r.TargetId == known.Id).OrderByDescending(r => r.DeclaredAtUnixMs).FirstOrDefault();
        if (last != null && now - last.DeclaredAtUnixMs < RaidRules.CooldownMs)
            return Task.FromResult(No($"Raid {known.Name} again in {WallTimer.Countdown(RaidRules.CooldownMs - (now - last.DeclaredAtUnixMs))}"));

        if (!_targets.Any(t => t.Id == known.Id)) _targets.Add(known);
        var raid = new RaidRecord
        {
            Id = $"raid-{_nextRaidId++}",
            AttackerId = actorId,
            AttackerName = attacker.Name,
            Attacker = attacker,
            TargetId = known.Id,
            TargetName = known.Name,
            TargetHolder = known.Holder,
            TargetHolderId = known.HolderId,
            Kind = known.Kind,
            TargetRevision = known.Revision,
            DeclaredAtUnixMs = now,
            ArrivesAtUnixMs = now + RaidRules.MarchMs,
            Status = RaidStatus.Marching,
        };
        _raids.Insert(0, raid);
        TrimRaids();
        _raidRevision++;
        _raidDirty = true;
        if (_guild?.Member(actorId) != null) Touch(actorId, $"raiding {known.Name}", now);
        return Task.FromResult(RaidReplyFor(actorId, GuildReplyStatus.Ok, $"Raid on {known.Name} declared", now, resolved, null, SaveRaids(now)));
    }

    public Task<RaidReply> ClaimRaid(string actorId, string raidId)
    {
        if (RaidUnavailableReason != null) return Task.FromResult(RaidReply.Unavailable("Raid ledger not loaded"));
        long now = _clock();
        var resolved = AdvanceRaids(now);
        int i = _raids.FindIndex(r => r.Id == raidId && r.AttackerId == actorId);
        string? why = i < 0 ? "No such raid" : _raids[i].Marching ? "The raid has not returned yet"
            : _raids[i].LootClaimed ? "Loot already collected" : !_raids[i].Unclaimed ? "Nothing to collect" : null;
        if (why != null)
            return Task.FromResult(RaidReplyFor(actorId, GuildReplyStatus.Refused, why, now, resolved, null, !_raidDirty || SaveRaids(now)));
        var unclaimed = _raids[i];
        _raids[i] = unclaimed with { LootClaimed = true };
        _raidRevision++;
        if (SaveRaids(now))
            return Task.FromResult(RaidReplyFor(actorId, GuildReplyStatus.Ok, "Loot collected", now, resolved, unclaimed.Result!.Loot, true));

        // A payout must survive restart before the client can credit home stores.
        _raids[i] = unclaimed;
        _raidRevision--;
        return Task.FromResult(RaidReplyFor(actorId, GuildReplyStatus.Refused, "Loot save pending", now, resolved, null, false));
    }

    /// <summary>Stores the raid ledger now (Menu and quit). False when it could not.</summary>
    public bool FlushRaids() => _raidStore != null && RaidUnavailableReason == null && SaveRaids(_clock());

    /// <summary>Fights out every raid that has arrived, oldest arrival first, and applies the confirmed results.</summary>
    private IReadOnlyList<string> AdvanceRaids(long now)
    {
        var done = new List<string>();
        foreach (var raid in _raids.Where(r => r.Due(now)).OrderBy(r => r.ArrivesAtUnixMs).ThenBy(r => r.Id).ToList())
        {
            int ti = _targets.FindIndex(t => t.Id == raid.TargetId);
            int ri = _raids.IndexOf(raid);
            if (ti < 0)
            {
                _raids[ri] = raid with { Status = RaidStatus.Resolved, Result = new RaidResult { Outcome = RaidOutcome.Repelled, EndedAtUnixMs = raid.ArrivesAtUnixMs,
                    Replay = new[] { new RaidReplayLine(raid.ArrivesAtUnixMs, $"{raid.TargetName} is gone; the raiders turn home.") } } };
            }
            else
            {
                // The target cannot change while a raid on it marches, so its revision is still the declared one.
                var target = _targets[ti] with { Revision = raid.TargetRevision };
                var result = RaidRules.Resolve(raid.AttackerId, raid.Attacker, target, raid.DeclaredAtUnixMs, raid.ArrivesAtUnixMs);
                _targets[ti] = RaidRules.Apply(_targets[ti], result);
                _raids[ri] = raid with { Status = RaidStatus.Resolved, Result = result };
            }
            _raidRevision++;
            _raidDirty = true;
            done.Add(raid.Id);
        }
        return done;
    }

    private void TrimRaids()
    {
        while (_raids.Count > MaxRaidsKept)
        {
            int drop = _raids.FindLastIndex(r => !r.Marching && !r.Unclaimed);
            if (drop < 0) drop = _raids.FindLastIndex(r => !r.Marching);
            if (drop < 0) break;
            _raids.RemoveAt(drop);
        }
    }

    private bool SaveRaids(long now)
    {
        try
        {
            _raidStore?.Write(RaidWire.LedgerToJson(new RaidLedger(_raidRevision, _nextRaidId, _targets, _raids), now));
            _raidDirty = false;
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            _raidDirty = true;
            return false;
        }
    }

    private RaidReply RaidReplyFor(string actorId, GuildReplyStatus status, string message, long now, IReadOnlyList<string> resolved,
        IReadOnlyDictionary<string, int>? claimed, bool persisted) => new(
        status, message,
        new ReadOnlyCollection<RaidTarget>(_targets.ToList()),
        new ReadOnlyCollection<RaidRecord>(_raids.Where(r => r.AttackerId == actorId).OrderByDescending(r => r.DeclaredAtUnixMs).Take(RaidsPerReply).ToList()),
        _raidRevision, now,
        new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(claimed ?? new Dictionary<string, int>())),
        new ReadOnlyCollection<string>(resolved.ToList()), persisted);
}

/// <summary>The stub's stored raid state (also what a server would keep): targets, recent raids and counters.</summary>
public sealed record RaidLedger(long Revision, int NextId, IReadOnlyList<RaidTarget> Targets, IReadOnlyList<RaidRecord> Raids);
