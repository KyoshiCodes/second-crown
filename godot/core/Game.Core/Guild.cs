using System;
using System.Collections.Generic;
using System.Linq;

namespace GameCore;

/// <summary>Rank inside a guild. Higher ranks can do everything lower ranks can.</summary>
public enum GuildRank
{
    /// <summary>Donates to the treasury.</summary>
    Member,
    /// <summary>Donates and starts hall builds and upgrades.</summary>
    Officer,
    /// <summary>Everything, plus unlocking the next guild tier.</summary>
    GuildMaster,
}

/// <summary>Something a member asks the guild to do.</summary>
public enum GuildAction { Donate, StartBuild, UnlockTier }

/// <summary>One person on the guild roster. <see cref="Donated"/> counts every store unit they gave.</summary>
public sealed class GuildMember
{
    public string Id { get; }
    public string Name { get; internal set; }
    public GuildRank Rank { get; internal set; }
    public long Donated { get; internal set; }

    public GuildMember(string id, string name, GuildRank rank)
    {
        Id = id;
        Name = name;
        Rank = rank;
    }
}

/// <summary>
/// One kind of guild hall. Each tier gives <see cref="PerTier"/> once more and costs <see cref="CostPerTier"/> times the
/// target tier. <see cref="Model"/> is the board building used to draw it (display only).
/// </summary>
public sealed record GuildHallDef(
    string Id, string Name, string Model, KingdomModifierSnapshot PerTier,
    IReadOnlyDictionary<string, int> CostPerTier, int MinGuildTier, int Row, int Col);

/// <summary>
/// A hall as it stands: its finished tier and, while a build runs, the build's absolute real-world start and finish
/// times (<see cref="WallTimer.None"/> when idle).
/// </summary>
public readonly record struct GuildHallState(string Id, int Tier, WallTimer Build)
{
    public bool Building => Build.Active;

    /// <summary>Real time left on the build at <paramref name="nowUnixMs"/> (0 when idle or due).</summary>
    public long LeftMs(long nowUnixMs) => Build.LeftMs(nowUnixMs);
}

/// <summary>Result of a guild action: ok, or the reason it was refused (nothing changed).</summary>
public readonly record struct GuildResult(bool Ok, string Message)
{
    public static GuildResult Done(string message) => new(true, message);
    public static GuildResult No(string reason) => new(false, reason);
}

/// <summary>
/// The local guild kingdom: a treasury, a roster with ranks, a guild tier (1–3) and a handful of halls that are built
/// and upgraded separately from the personal board. It emits its own <see cref="KingdomModifierSnapshot"/>
/// (<see cref="Snapshot"/>) that the board combines with the personal one before handing it to the hero
/// (<see cref="KingdomModifierSnapshot.Combine"/>).
///
/// Pure rules: whole numbers only, no clock (the caller passes the shared clock's now to <see cref="StartBuild"/> and
/// <see cref="Update"/>; builds store absolute finish times, so they end at the same real moment open or closed), no I/O
/// (<see cref="GuildSave"/> turns it into text). Every action goes through <see cref="Can"/> first; a refused action
/// changes nothing.
/// </summary>
public sealed class Guild
{
    public const int MaxTier = 3;
    /// <summary>A build or upgrade takes this long per target tier (tier 2 = 2 ×).</summary>
    public const long BuildMsPerTier = 20_000;
    /// <summary>The largest single donation (one click gives <see cref="DonateStep"/>).</summary>
    public const int DonateStep = 25, MaxDonation = 10_000;
    public const int MaxMembers = 12, MaxNameLength = 24;
    private const int LogLines = 8;

    /// <summary>Stores in the treasury: the same four as the board's strip.</summary>
    public static readonly string[] Stores = { "Food", "Wood", "Stone", "Gold" };

    private const long QuarterHourMs = 15L * 60 * 1000;

    private static IReadOnlyDictionary<string, int> Cost(int food, int wood, int stone, int gold)
    {
        var d = new Dictionary<string, int>();
        if (food > 0) d["Food"] = food;
        if (wood > 0) d["Wood"] = wood;
        if (stone > 0) d["Stone"] = stone;
        if (gold > 0) d["Gold"] = gold;
        return d;
    }

    /// <summary>
    /// The halls, in display order. Tiles are on the guild hold's own 6×6 board (the Guildhall keep is at row 2, col 2).
    /// At tier 3 the whole guild gives at most: +15% xp, Atk +3, Str +6, Def +6, +12 max HP, +45 min offline,
    /// expeditions 18 s faster — well under the board's caps, so the personal kingdom still matters most.
    /// </summary>
    public static readonly GuildHallDef[] Halls =
    {
        new("war_hall", "War Hall", "Barracks", new() { AttackBonus = 1, StrengthBonus = 2 }, Cost(20, 40, 30, 20), 1, 2, 3),
        new("sanctum", "Sanctum", "Chapel", new() { XpBonusPercent = 5 }, Cost(0, 20, 40, 30), 1, 1, 1),
        new("hospice", "Hospice", "Infirmary", new() { MaxHpBonus = 4 }, Cost(40, 30, 10, 10), 1, 3, 1),
        new("bastion", "Bastion", "Watchtower", new() { DefenceBonus = 2 }, Cost(0, 30, 50, 10), 1, 1, 3),
        new("caravanserai", "Caravanserai", "Stables", new() { ExpeditionTicksSaved = 10 }, Cost(40, 40, 0, 30), 2, 3, 3),
        new("storehouse", "Storehouse", "Granary", new() { OfflineCapBonusMs = QuarterHourMs }, Cost(60, 30, 20, 0), 2, 4, 2),
    };

    /// <summary>What unlocking tier 2 / tier 3 costs (index = target tier).</summary>
    public static IReadOnlyDictionary<string, int> TierCost(int target) => target switch
    {
        2 => Cost(60, 60, 80, 100),
        3 => Cost(120, 120, 160, 250),
        _ => Cost(0, 0, 0, 0),
    };

    public static GuildHallDef? Hall(string? id) => Halls.FirstOrDefault(h => h.Id == id);

    /// <summary>Which ranks may do what. Members donate; officers also build; only the guild master unlocks tiers.</summary>
    public static bool Allows(GuildRank rank, GuildAction action) => action switch
    {
        GuildAction.Donate => true,
        GuildAction.StartBuild => rank >= GuildRank.Officer,
        GuildAction.UnlockTier => rank == GuildRank.GuildMaster,
        _ => false,
    };

    public static string RankName(GuildRank r) => r switch
    {
        GuildRank.GuildMaster => "Guild Master",
        GuildRank.Officer => "Officer",
        _ => "Member",
    };

    // ---------------------------------------------------------------- state

    public string Name { get; internal set; }
    public int Tier { get; internal set; } = 1;
    private readonly Dictionary<string, long> _treasury = Stores.ToDictionary(s => s, _ => 0L);
    private readonly List<GuildMember> _members = new();
    private readonly Dictionary<string, GuildHallState> _halls = Halls.ToDictionary(h => h.Id, h => new GuildHallState(h.Id, 0, WallTimer.None));
    private readonly List<string> _log = new();

    /// <summary>A build in progress (only one at a time): the hall id, or null.</summary>
    public string? Building => _halls.Values.Where(h => h.Building).Select(h => h.Id).FirstOrDefault();

    public IReadOnlyList<GuildMember> Members => _members;
    /// <summary>Newest first.</summary>
    public IReadOnlyList<string> Log => _log;
    public long Treasury(string store) => _treasury.TryGetValue(store, out long v) ? v : 0;
    public GuildHallState HallState(string id) => _halls.TryGetValue(id, out var s) ? s : new GuildHallState(id, 0, WallTimer.None);
    public GuildMember? Member(string? id) => _members.FirstOrDefault(m => m.Id == id);
    public GuildMember? Master => _members.FirstOrDefault(m => m.Rank == GuildRank.GuildMaster);

    public Guild(string name) => Name = Trim(name, "Guild");

    /// <summary>
    /// A new local guild: the player as guild master plus two stand-ins (an officer and a member) so ranked actions
    /// can be tried on one machine.
    /// </summary>
    public static Guild Founded(string name, string masterId, string masterName)
    {
        var g = new Guild(name);
        g.AddMember(masterId, masterName, GuildRank.GuildMaster);
        g.AddMember("local-officer", "Bryn", GuildRank.Officer);
        g.AddMember("local-member", "Odo", GuildRank.Member);
        g.Note($"{g.Name} founded by {Trim(masterName, "you")}.");
        return g;
    }

    private static string Trim(string? s, string fallback)
    {
        s = (s ?? "").Trim();
        if (s.Length == 0) return fallback;
        return s.Length > MaxNameLength ? s[..MaxNameLength] : s;
    }

    /// <summary>Adds someone (or returns the existing member with that id). Only one guild master.</summary>
    public GuildMember AddMember(string id, string name, GuildRank rank)
    {
        if (Member(id) is { } existing) return existing;
        if (_members.Count >= MaxMembers) throw new InvalidOperationException("guild roster is full");
        if (rank == GuildRank.GuildMaster && Master != null) rank = GuildRank.Officer;
        var m = new GuildMember(id, Trim(name, "member"), rank);
        _members.Add(m);
        return m;
    }

    /// <summary>Keeps a member's display name in step with their profile (the master's name follows the player).</summary>
    public void Rename(string id, string name)
    {
        if (Member(id) is { } m) m.Name = Trim(name, m.Name);
    }

    internal void Note(string line)
    {
        _log.Insert(0, line);
        if (_log.Count > LogLines) _log.RemoveAt(_log.Count - 1);
    }

    // ---------------------------------------------------------------- checks

    /// <summary>Why <paramref name="memberId"/> cannot do <paramref name="action"/> now (null when they can).</summary>
    public string? Can(string? memberId, GuildAction action, string? hallId = null)
    {
        if (Member(memberId) is not { } m) return "Not a guild member";
        if (!Allows(m.Rank, action))
            return action == GuildAction.UnlockTier ? "Only the Guild Master unlocks tiers" : "Officers and the Guild Master build";
        switch (action)
        {
            case GuildAction.StartBuild:
            {
                if (Hall(hallId) is not { } def) return "Unknown hall";
                if (Building is { } busy) return $"{Hall(busy)!.Name} is already being built";
                var st = HallState(def.Id);
                if (Tier < def.MinGuildTier) return $"Needs guild tier {def.MinGuildTier}";
                if (st.Tier >= MaxTier) return $"{def.Name} is at its highest tier";
                if (st.Tier >= Tier) return $"Unlock guild tier {Tier + 1} first";
                return Short(BuildCost(def, st.Tier + 1));
            }
            case GuildAction.UnlockTier:
                if (Tier >= MaxTier) return "Guild is at its highest tier";
                return Short(TierCost(Tier + 1));
            default:
                return null;
        }
    }

    public static IReadOnlyDictionary<string, int> BuildCost(GuildHallDef def, int targetTier) =>
        def.CostPerTier.ToDictionary(kv => kv.Key, kv => kv.Value * targetTier);

    private string? Short(IReadOnlyDictionary<string, int> cost)
    {
        var missing = cost.Where(kv => Treasury(kv.Key) < kv.Value).Select(kv => $"{kv.Value - Treasury(kv.Key)} {kv.Key}").ToList();
        return missing.Count == 0 ? null : $"Treasury short: {string.Join(", ", missing)}";
    }

    private void Pay(IReadOnlyDictionary<string, int> cost)
    {
        foreach (var (store, amount) in cost) _treasury[store] -= amount;
    }

    public static string CostText(IReadOnlyDictionary<string, int> cost) =>
        string.Join(" · ", Stores.Where(cost.ContainsKey).Select(s => $"{cost[s]} {s}"));

    // ---------------------------------------------------------------- actions

    /// <summary>
    /// Puts <paramref name="amount"/> of a store into the treasury. The caller takes it from the member's own stores
    /// first; the guild only records it.
    /// </summary>
    public GuildResult Donate(string memberId, string store, int amount)
    {
        if (Can(memberId, GuildAction.Donate) is { } why) return GuildResult.No(why);
        if (!_treasury.ContainsKey(store)) return GuildResult.No($"Unknown store '{store}'");
        if (amount <= 0 || amount > MaxDonation) return GuildResult.No($"Donate 1–{MaxDonation}");
        var m = Member(memberId)!;
        _treasury[store] += amount;
        m.Donated += amount;
        Note($"{m.Name} donated {amount} {store}.");
        return GuildResult.Done($"+{amount} {store} to the treasury");
    }

    /// <summary>
    /// Starts building a hall (tier 0 → 1) or upgrading it, paid from the treasury. It finishes at
    /// <paramref name="nowUnixMs"/> + <see cref="BuildMsPerTier"/> × the target tier, real-world time.
    /// </summary>
    public GuildResult StartBuild(string memberId, string hallId, long nowUnixMs)
    {
        if (Can(memberId, GuildAction.StartBuild, hallId) is { } why) return GuildResult.No(why);
        var def = Hall(hallId)!;
        var st = HallState(hallId);
        int target = st.Tier + 1;
        Pay(BuildCost(def, target));
        _halls[hallId] = st with { Build = WallTimer.Start(nowUnixMs, BuildMsPerTier * target) };
        string verb = st.Tier == 0 ? "started the" : $"began upgrading the";
        Note($"{Member(memberId)!.Name} {verb} {def.Name} (tier {target}).");
        return GuildResult.Done($"{def.Name} tier {target} under way");
    }

    /// <summary>Unlocks the next guild tier (guild master only), raising the highest tier halls can reach.</summary>
    public GuildResult UnlockTier(string memberId)
    {
        if (Can(memberId, GuildAction.UnlockTier) is { } why) return GuildResult.No(why);
        Pay(TierCost(Tier + 1));
        Tier++;
        Note($"{Member(memberId)!.Name} raised the guild to tier {Tier}.");
        return GuildResult.Done($"Guild tier {Tier} unlocked");
    }

    /// <summary>
    /// Finishes every build whose finish time is at or before <paramref name="nowUnixMs"/> (each frame, and on load
    /// with the time the game was closed already counted). Returns the names of halls that finished.
    /// </summary>
    public IReadOnlyList<string> Update(long nowUnixMs)
    {
        var done = new List<string>();
        foreach (var id in _halls.Keys.ToList())
        {
            var st = _halls[id];
            if (!st.Build.Done(nowUnixMs)) continue;
            st = new GuildHallState(id, st.Tier + 1, WallTimer.None);
            done.Add($"{Hall(id)!.Name} {Roman(st.Tier)}");
            Note($"{Hall(id)!.Name} reached tier {st.Tier}.");
            _halls[id] = st;
        }
        return done;
    }

    /// <summary>The wall clock went back: moves running builds back with it so their time left is kept.</summary>
    public void Rebase(long shiftMs)
    {
        if (shiftMs >= 0) return;
        foreach (var id in _halls.Keys.ToList())
            if (_halls[id].Building) _halls[id] = _halls[id] with { Build = _halls[id].Build.Shift(shiftMs) };
    }

    public static string Roman(int tier) => tier switch { 1 => "I", 2 => "II", 3 => "III", _ => "—" };

    // ---------------------------------------------------------------- the modifier snapshot

    /// <summary>
    /// What the guild gives a member's hero: each finished tier of each hall adds its <see cref="GuildHallDef.PerTier"/>.
    /// A hall being upgraded keeps its finished tier. Sources are one line per hall ("War Hall II", state, effect);
    /// halls under construction from tier 0 show as <see cref="BuildingState.Building"/>.
    /// </summary>
    public KingdomModifierSnapshot Snapshot()
    {
        int xp = 0, att = 0, str = 0, def = 0, hp = 0, saved = 0;
        long cap = 0;
        var sources = new List<KingdomSource>();
        foreach (var h in Halls)
        {
            var st = HallState(h.Id);
            if (st.Tier == 0)
            {
                if (st.Building) sources.Add(new KingdomSource(h.Name, BuildingState.Building, "nothing"));
                continue;
            }
            int t = st.Tier;
            var part = new KingdomModifierSnapshot
            {
                XpBonusPercent = h.PerTier.XpBonusPercent * t,
                AttackBonus = h.PerTier.AttackBonus * t,
                StrengthBonus = h.PerTier.StrengthBonus * t,
                DefenceBonus = h.PerTier.DefenceBonus * t,
                MaxHpBonus = h.PerTier.MaxHpBonus * t,
                OfflineCapBonusMs = h.PerTier.OfflineCapBonusMs * t,
                ExpeditionTicksSaved = h.PerTier.ExpeditionTicksSaved * t,
            };
            xp += part.XpBonusPercent; att += part.AttackBonus; str += part.StrengthBonus; def += part.DefenceBonus;
            hp += part.MaxHpBonus; cap += part.OfflineCapBonusMs; saved += part.ExpeditionTicksSaved;
            sources.Add(new KingdomSource($"{h.Name} {Roman(t)}", BuildingState.Ready, part.EffectText()));
        }
        return new KingdomModifierSnapshot
        {
            XpBonusPercent = Math.Min(xp, KingdomModifierSnapshot.MaxXpBonusPercent),
            AttackBonus = Math.Min(att, KingdomModifierSnapshot.MaxStatBonus),
            StrengthBonus = Math.Min(str, KingdomModifierSnapshot.MaxStatBonus),
            DefenceBonus = Math.Min(def, KingdomModifierSnapshot.MaxStatBonus),
            MaxHpBonus = Math.Min(hp, KingdomModifierSnapshot.MaxHpBonusCap),
            OfflineCapBonusMs = Math.Min(cap, KingdomModifierSnapshot.MaxOfflineCapBonusMs),
            ExpeditionTicksSaved = Math.Min(saved, KingdomModifierSnapshot.MaxExpeditionTicksSaved),
            Sources = sources,
        };
    }

    /// <summary>
    /// The guild hold as tiles for drawing (read-only): the Guildhall keep, then every hall that is built or under
    /// construction on its own tile. Tier is shown by the renderer (pips); a first build shows as Building.
    /// </summary>
    public IReadOnlyList<VisitTile> Tiles()
    {
        var tiles = new List<VisitTile> { new("Keep", 2, 2, BuildingState.Ready, Tier, "Guildhall") };
        foreach (var h in Halls)
        {
            var st = HallState(h.Id);
            if (st.Tier == 0 && !st.Building) continue;
            tiles.Add(new VisitTile(h.Model, h.Row, h.Col, st.Tier == 0 ? BuildingState.Building : BuildingState.Ready, st.Tier, h.Name));
        }
        return tiles;
    }

    // ---------------------------------------------------------------- save helpers

    /// <summary>A deep copy (the service hands copies to clients inside a <see cref="GuildView"/>, never its own guild).</summary>
    internal Guild Clone()
    {
        var c = new Guild(Name) { Tier = Tier };
        foreach (var (store, amount) in _treasury) c._treasury[store] = amount;
        foreach (var m in _members) c._members.Add(new GuildMember(m.Id, m.Name, m.Rank) { Donated = m.Donated });
        foreach (var (id, st) in _halls) c._halls[id] = st;
        c._log.AddRange(_log);
        return c;
    }

    internal void RestoreTreasury(string store, long amount) => _treasury[store] = Math.Max(0, amount);
    internal void RestoreHall(string id, int tier, WallTimer build) => _halls[id] = new GuildHallState(id, tier, build);
    internal void RestoreLog(IEnumerable<string> lines)
    {
        _log.Clear();
        foreach (var l in lines.Take(LogLines)) _log.Add(l);
    }
}
