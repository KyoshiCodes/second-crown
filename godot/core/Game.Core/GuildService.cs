using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace GameCore;

/// <summary>How the guild service answered a request.</summary>
public enum GuildReplyStatus
{
    /// <summary>Done. The reply's view already includes the change.</summary>
    Ok,
    /// <summary>Refused by the rules (rank, treasury, tier, not a member). Nothing changed.</summary>
    Refused,
    /// <summary>This player has no guild yet (only Found works).</summary>
    NoGuild,
    /// <summary>The service cannot load or reach the guild. Nothing changes and nothing is overwritten.</summary>
    Unavailable,
}

/// <summary>
/// Where a guild member is and what they are doing, as the service last heard it. <see cref="LastActiveUnixMs"/> is the
/// service's own clock (0 = not seen since the service started). <see cref="AccountId"/> is the account the entry
/// belongs to (the server account when signed in, else the local fallback id); "" from an older server means the
/// member id, which is the same value.
/// </summary>
public sealed record GuildPresence(string MemberId, string Name, long LastActiveUnixMs, string Action, string AccountId = "")
{
    public const int MaxActionLength = 40;

    /// <summary>The account this presence belongs to (never the display name).</summary>
    public string Account => AccountId.Length > 0 ? AccountId : MemberId;

    /// <summary>"Bryn · donating Stone · 3m ago", or "Odo · not seen yet".</summary>
    public string Line(long nowUnixMs) => LastActiveUnixMs <= 0
        ? $"{Name} · not seen yet"
        : $"{Name} · {Action} · {KingdomVisit.Ago(LastActiveUnixMs, nowUnixMs)}";
}

/// <summary>
/// The service's answer. <see cref="View"/> is the guild after the request (also after a refusal, so the client stays
/// current); <see cref="Finished"/> names halls the service finished while handling it ("War Hall I").
/// <see cref="Persisted"/> is false when the service kept the change but could not store it yet (it retries).
/// <see cref="Stores"/> is the actor's home stores as the service counts them (Food, Wood, Stone, Gold), sent with
/// donate and store-report replies; null when the service sent none.
/// <see cref="Clamped"/> names stores the growth cap lowered on a store report (<see cref="StoreGrowth"/>), and
/// <see cref="StoresNote"/> is the service's text for it; both null when nothing was clamped.
/// </summary>
public sealed record GuildReply(
    GuildReplyStatus Status, string Message, GuildView? View, IReadOnlyList<string> Finished, bool Persisted = true,
    IReadOnlyDictionary<string, long>? Stores = null, string? ShortStore = null,
    IReadOnlyList<string>? Clamped = null, string? StoresNote = null)
{
    public bool Ok => Status == GuildReplyStatus.Ok;

    /// <summary>True when the service lowered at least one reported store to its own count.</summary>
    public bool WasClamped => Clamped is { Count: > 0 };

    /// <summary>What the service counts in one of the actor's stores, or null when the reply carries no stores.</summary>
    public long? Store(string name) => Stores != null && Stores.TryGetValue(name, out long v) ? v : null;
}

/// <summary>
/// A read-only copy of the guild as the service confirmed it. It wraps a private clone of the core
/// <see cref="Guild"/> and exposes only reads, so the client can draw it and ask <see cref="Can"/> for button hints but
/// cannot change it: every change is a request to <see cref="IGuildService"/>. <see cref="Revision"/> goes up with each
/// confirmed change; a client keeps the newest view it has seen.
/// </summary>
public sealed class GuildView
{
    private readonly Guild _g;

    internal GuildView(Guild clone, long revision, long serverUnixMs, IEnumerable<GuildPresence> presence)
    {
        _g = clone;
        Revision = revision;
        ServerUnixMs = serverUnixMs;
        Presence = new ReadOnlyCollection<GuildPresence>(presence.ToList());
        Members = new ReadOnlyCollection<GuildMember>(clone.Members.ToList());
        Log = new ReadOnlyCollection<string>(clone.Log.ToList());
    }

    internal Guild State => _g;

    /// <summary>Goes up by at least one with every confirmed change (and finished build).</summary>
    public long Revision { get; }
    /// <summary>The service's clock when it made this view.</summary>
    public long ServerUnixMs { get; }
    /// <summary>One entry per member, in roster order.</summary>
    public IReadOnlyList<GuildPresence> Presence { get; }

    public string Name => _g.Name;
    public int Tier => _g.Tier;
    public IReadOnlyList<GuildMember> Members { get; }
    public GuildMember? Master => _g.Master;
    public GuildMember? Member(string? id) => _g.Member(id);
    public IReadOnlyList<string> Log { get; }
    public long Treasury(string store) => _g.Treasury(store);
    public GuildHallState HallState(string id) => _g.HallState(id);
    public string? Building => _g.Building;
    /// <summary>The service's rules, read-only: why the member cannot do it now (null = the service should accept).</summary>
    public string? Can(string? memberId, GuildAction action, string? hallId = null) => _g.Can(memberId, action, hallId);
    public KingdomModifierSnapshot Snapshot() => _g.Snapshot();
    public IReadOnlyList<VisitTile> Tiles() => _g.Tiles();
    public GuildPresence? PresenceOf(string? memberId) => Presence.FirstOrDefault(p => p.MemberId == memberId);

    /// <summary>The guild's state as save JSON without a time stamp (for comparing two views).</summary>
    public string StateJson() => GuildSave.ToJson(_g, 0);
}

/// <summary>
/// The guild's authority. It owns the guild state; a client never changes a guild itself. Every mutation is a request
/// that the service checks against the core rules (<see cref="Guild"/>), applies, stores and answers with a fresh
/// <see cref="GuildView"/>. The service reads its own clock, so build start and finish times are absolute real-world
/// timestamps from the service, never from the client. Due builds finish when the service next handles any request.
///
/// <paramref name="actorId"/>: in the prototype the client says which member presses the button (the local stand-ins).
/// A real server takes the actor from the signed-in session and ignores this value.
///
/// Raids (asynchronous PvP) ride on the same service through <see cref="IRaidService"/>.
///
/// Implementations: <see cref="LocalGuildService"/> (in-process stub, today). Later an HTTP / socket client to the
/// Oracle server, sending and receiving <see cref="GuildWire"/> JSON. Methods are async so a network call fits.
/// </summary>
public interface IGuildService : IRaidService
{
    /// <summary>False for the in-process stub; true for a client that talks to a server.</summary>
    bool Remote { get; }

    /// <summary>The guild as it stands now (finishes due builds first). Anyone may read; NoGuild when there is none.</summary>
    Task<GuildReply> Fetch(string actorId);

    /// <summary>Founds a guild with the actor as Guild Master.</summary>
    Task<GuildReply> Found(string actorId, string actorName, string guildName);

    /// <summary>
    /// Records a donation into the treasury, paid from the service's copy of the actor's home stores: refused (nothing
    /// changes) when the copy is short or was never reported. The reply's <see cref="GuildReply.Stores"/> is the copy
    /// after the request; the client debits its own strip only on <see cref="GuildReplyStatus.Ok"/>.
    /// </summary>
    Task<GuildReply> Donate(string actorId, string store, int amount);

    /// <summary>
    /// Reports the actor's home stores (all of <see cref="Guild.Stores"/>, 0 to int.MaxValue). They become the service's
    /// copy, which donations are checked against and deducted from. Answers like <see cref="Fetch"/>, plus
    /// <see cref="GuildReply.Stores"/>. The Node server applies the growth cap (<see cref="StoreGrowth"/>): a rise
    /// above it is clamped and named in <see cref="GuildReply.Clamped"/>; the client then shows the service's count.
    /// </summary>
    Task<GuildReply> ReportStores(string actorId, IReadOnlyDictionary<string, long> stores);

    /// <summary>Starts a hall build or upgrade, paid from the treasury, timed on the service clock.</summary>
    Task<GuildReply> StartBuild(string actorId, string hallId);

    /// <summary>Unlocks the next guild tier (Guild Master only).</summary>
    Task<GuildReply> UnlockTier(string actorId);

    /// <summary>
    /// Updates the actor's presence (what they are doing) and display name. Changes no guild rules. Refused for a
    /// non-member.
    /// </summary>
    Task<GuildReply> ReportPresence(string actorId, string displayName, string action);
}

/// <summary>Where <see cref="LocalGuildService"/> keeps the guild between runs. The core never touches files itself.</summary>
public interface IGuildStore
{
    /// <summary>The stored text, or null when nothing is stored yet. May throw IOException / UnauthorizedAccessException.</summary>
    string? Read();

    /// <summary>Replaces the stored text. May throw IOException / UnauthorizedAccessException.</summary>
    void Write(string text);
}

/// <summary>An <see cref="IGuildStore"/> in memory (checks, and batch runs that must not write files).</summary>
public sealed class MemoryGuildStore : IGuildStore
{
    public string? Text { get; set; }
    /// <summary>Set to make the next writes fail (to test "kept but not stored").</summary>
    public bool FailWrites { get; set; }
    public int Writes { get; private set; }

    public MemoryGuildStore(string? text = null) => Text = text;

    public string? Read() => Text;

    public void Write(string text)
    {
        if (FailWrites) throw new System.IO.IOException("store is read-only");
        Text = text;
        Writes++;
    }
}

/// <summary>
/// The in-process guild service: the same contract a server will honour, run inside the game. It holds the only
/// mutable <see cref="Guild"/>, reads time from the clock it was given, stores the guild with <see cref="GuildSave"/>
/// after each confirmed change (and at least every <see cref="SaveEveryMs"/> on <see cref="IGuildService.Fetch"/>), and
/// keeps presence in memory. An unreadable store makes it <see cref="GuildReplyStatus.Unavailable"/>: it refuses
/// everything and never overwrites what is there. Every reply completes synchronously.
/// </summary>
public sealed partial class LocalGuildService : IGuildService
{
    public const long SaveEveryMs = 15_000;

    private readonly IGuildStore _store;
    private readonly Func<long> _clock;
    private readonly Dictionary<string, GuildPresence> _presence = new();
    /// <summary>Each actor's home stores as last reported, minus confirmed donations (memory only; reported again on open).</summary>
    private readonly Dictionary<string, Dictionary<string, long>> _stores = new();
    private readonly Dictionary<string, long> _storesReportedAt = new();
    private Guild? _guild;
    private long _revision;
    private bool _dirty;
    private long _savedAt;

    /// <param name="store">Where the guild lives between runs.</param>
    /// <param name="clock">The service's clock (Unix ms). Build times and raid marches come only from here.</param>
    /// <param name="raidStore">Where the raid ledger lives between runs (null = in memory only).</param>
    public LocalGuildService(IGuildStore store, Func<long> clock, IGuildStore? raidStore = null)
    {
        _store = store;
        _clock = clock;
        _raidStore = raidStore;
        Load();
        LoadRaids();
    }

    public bool Remote => false;

    /// <summary>Why the stored guild could not be loaded (null when it loaded or there was none).</summary>
    public string? UnavailableReason { get; private set; }

    private void Load()
    {
        string? text;
        try { text = _store.Read(); }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            UnavailableReason = e.Message;
            return;
        }
        if (text == null) return;
        long savedAt;
        try { _guild = GuildSave.FromJson(text, out savedAt); }
        catch (FormatException e)
        {
            UnavailableReason = e.Message;
            return;
        }
        long now = _clock();
        // Builds keep running while nobody is connected: their finish times are absolute. A clock set back since the
        // save moves running builds back with it, so they keep their time left.
        if (savedAt > 0 && now < savedAt)
        {
            _guild.Rebase(now - savedAt);
            _dirty = true;
        }
        _dirty |= _guild.Update(now).Count > 0;
        _revision = 1;
        _savedAt = now;
    }

    // ---------------------------------------------------------------- the contract

    public Task<GuildReply> Fetch(string actorId)
    {
        if (Blocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        var finished = Advance(now);
        if (_guild == null) return Task.FromResult(Reply(GuildReplyStatus.NoGuild, "No guild yet", now, finished));
        bool persisted = !_dirty;
        if (_dirty || now - _savedAt >= SaveEveryMs) persisted = Save(now); // finished builds, a failed write, or the periodic save
        return Task.FromResult(Reply(GuildReplyStatus.Ok, "", now, finished, persisted));
    }

    public Task<GuildReply> Found(string actorId, string actorName, string guildName)
    {
        if (Blocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        if (_guild != null)
        {
            var finished = Advance(now);
            bool persisted = finished.Count > 0 ? Save(now) : !_dirty;
            return Task.FromResult(Reply(GuildReplyStatus.Refused, "Already in a guild", now, finished, persisted));
        }
        if (string.IsNullOrWhiteSpace(actorId)) return Task.FromResult(Reply(GuildReplyStatus.Refused, "Sign in first", now, Array.Empty<string>()));
        _guild = Guild.Founded(guildName, actorId, actorName);
        _presence.Clear();
        _revision++;
        Touch(actorId, "founding the guild", now);
        return Task.FromResult(Reply(GuildReplyStatus.Ok, "Guild founded", now, Array.Empty<string>(), Save(now)));
    }

    /// <summary>
    /// Same order as the server: the guild rules first (on a copy), then the actor's store copy; the copy is deducted
    /// only together with an accepted donation.
    /// </summary>
    public Task<GuildReply> Donate(string actorId, string store, int amount)
    {
        string? shortStore = null;
        var reply = Mutate(actorId, $"donating {store}", (g, _) =>
        {
            var rules = g.Clone().Donate(actorId, store, amount);
            if (!rules.Ok) return rules;
            if (StoreShortfall(actorId, store, amount) is { } why)
            {
                if (_stores.ContainsKey(actorId)) shortStore = store;
                return GuildResult.No(why);
            }
            _stores[actorId][store] -= amount;
            return g.Donate(actorId, store, amount);
        }).Result;
        return Task.FromResult(reply with { Stores = StoresOf(actorId), ShortStore = shortStore });
    }

    public Task<GuildReply> ReportStores(string actorId, IReadOnlyDictionary<string, long> stores)
    {
        if (Blocked() is { } no) return Task.FromResult(no);
        if (string.IsNullOrWhiteSpace(actorId))
            return Task.FromResult(new GuildReply(GuildReplyStatus.Refused, "Sign in first", null, Array.Empty<string>()));
        if (StoresProblem(stores) is { } bad)
            return Task.FromResult(new GuildReply(GuildReplyStatus.Refused, bad, null, Array.Empty<string>()));
        long now = _clock();
        IReadOnlyList<string> clamped = Array.Empty<string>();
        var accepted = Guild.Stores.ToDictionary(s => s, s => stores[s]);
        if (CapStoreGrowth)
        {
            _stores.TryGetValue(actorId, out var old);
            long? at = _storesReportedAt.TryGetValue(actorId, out long t) ? t : null;
            (accepted, clamped) = StoreGrowth.Cap(old, at, stores, now);
        }
        if (!_stores.TryGetValue(actorId, out var before) || Guild.Stores.Any(s => before[s] != accepted[s]))
        {
            _stores[actorId] = accepted;
            _storesReportedAt[actorId] = Math.Max(now, _storesReportedAt.GetValueOrDefault(actorId));
        }
        var reply = Fetch(actorId).Result with { Stores = StoresOf(actorId) };
        return Task.FromResult(clamped.Count == 0 ? reply
            : reply with { Clamped = clamped, StoresNote = StoreGrowth.Note(clamped, accepted) });
    }

    /// <summary>
    /// Off by default: the in-process stub trusts reports, as before. On, it applies the same growth cap as the Node
    /// server (<see cref="StoreGrowth"/>), so checks can exercise the clamped reply without a server.
    /// </summary>
    public bool CapStoreGrowth { get; set; }

    /// <summary>Why a store report is not acceptable (null = it is): all four stores, whole numbers 0 to int.MaxValue.</summary>
    public static string? StoresProblem(IReadOnlyDictionary<string, long>? stores)
    {
        if (stores == null) return "Bad request: missing stores";
        foreach (var key in stores.Keys) if (!Guild.Stores.Contains(key)) return $"Bad request: unknown store '{key}'";
        foreach (var s in Guild.Stores)
            if (!stores.TryGetValue(s, out long v) || v < 0 || v > int.MaxValue)
                return $"Bad request: stores.{s} must be a whole number from 0 to {int.MaxValue}";
        return null;
    }

    /// <summary>Why the actor cannot pay <paramref name="amount"/> (null = they can). Same text as the Node server.</summary>
    private string? StoreShortfall(string actorId, string store, int amount)
    {
        if (!_stores.TryGetValue(actorId, out var copy)) return "The server has no record of your stores yet. Open the guild again and retry.";
        if (copy[store] < amount) return $"Not enough {store} on the server: you have {copy[store]:N0}, the donation needs {amount:N0}. Nothing changed.";
        return null;
    }

    private IReadOnlyDictionary<string, long>? StoresOf(string actorId) =>
        _stores.TryGetValue(actorId, out var copy) ? new Dictionary<string, long>(copy) : null;

    public Task<GuildReply> StartBuild(string actorId, string hallId) =>
        Mutate(actorId, $"building the {Guild.Hall(hallId)?.Name ?? "hall"}", (g, now) => g.StartBuild(actorId, hallId, now));

    public Task<GuildReply> UnlockTier(string actorId) =>
        Mutate(actorId, "raising the guild tier", (g, _) => g.UnlockTier(actorId));

    public Task<GuildReply> ReportPresence(string actorId, string displayName, string action)
    {
        if (Blocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        var finished = Advance(now);
        if (_guild == null) return Task.FromResult(Reply(GuildReplyStatus.NoGuild, "No guild yet", now, finished));
        if (_guild.Member(actorId) is not { } m)
        {
            bool saved = finished.Count > 0 ? Save(now) : !_dirty;
            return Task.FromResult(Reply(GuildReplyStatus.Refused, "Not a guild member", now, finished, saved));
        }
        bool renamed = !string.IsNullOrWhiteSpace(displayName) && m.Name != displayName.Trim();
        if (renamed)
        {
            _guild.Rename(actorId, displayName);
            _revision++;
        }
        Touch(actorId, action, now);
        bool persisted = renamed || finished.Count > 0 ? Save(now) : !_dirty;
        return Task.FromResult(Reply(GuildReplyStatus.Ok, "", now, finished, persisted));
    }

    /// <summary>Stores the guild now (the prototype calls this on Menu and quit). False when it could not.</summary>
    public bool Flush() => _guild != null && UnavailableReason == null && Save(_clock());

    // ---------------------------------------------------------------- inside the service

    private GuildReply? Blocked() => UnavailableReason == null ? null
        : new GuildReply(GuildReplyStatus.Unavailable, "Guild file not loaded", null, Array.Empty<string>());

    private Task<GuildReply> Mutate(string actorId, string presence, Func<Guild, long, GuildResult> op)
    {
        if (Blocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        var finished = Advance(now);
        if (_guild == null) return Task.FromResult(Reply(GuildReplyStatus.NoGuild, "No guild yet", now, finished));
        var r = op(_guild, now);
        if (r.Ok)
        {
            _revision++;
            Touch(actorId, presence, now);
        }
        bool persisted = r.Ok || finished.Count > 0 ? Save(now) : !_dirty;
        return Task.FromResult(Reply(r.Ok ? GuildReplyStatus.Ok : GuildReplyStatus.Refused, r.Message, now, finished, persisted));
    }

    /// <summary>Finishes builds that are due on the service clock.</summary>
    private IReadOnlyList<string> Advance(long now)
    {
        if (_guild == null) return Array.Empty<string>();
        var done = _guild.Update(now);
        if (done.Count > 0)
        {
            _revision++;
            _dirty = true;
        }
        return done;
    }

    private void Touch(string actorId, string action, long now)
    {
        if (_guild?.Member(actorId) is not { } m) return;
        action = (action ?? "").Trim();
        if (action.Length == 0) action = "active";
        if (action.Length > GuildPresence.MaxActionLength) action = action[..GuildPresence.MaxActionLength];
        _presence[m.Id] = new GuildPresence(m.Id, m.Name, now, action, m.Id);
    }

    private bool Save(long now)
    {
        if (_guild == null) return true;
        try
        {
            _store.Write(GuildSave.ToJson(_guild, now));
            _dirty = false;
            _savedAt = now;
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            _dirty = true;
            return false;
        }
    }

    private GuildReply Reply(GuildReplyStatus status, string message, long now, IReadOnlyList<string> finished, bool persisted = true)
    {
        GuildView? view = null;
        if (_guild != null)
        {
            var presence = _guild.Members.Select(m => _presence.TryGetValue(m.Id, out var p)
                ? p with { Name = m.Name }
                : new GuildPresence(m.Id, m.Name, 0, ""));
            view = new GuildView(_guild.Clone(), _revision, now, presence);
        }
        return new GuildReply(status, message, view, finished, persisted);
    }
}
