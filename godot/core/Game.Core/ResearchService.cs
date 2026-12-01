using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace GameCore;

/// <summary>
/// A read-only copy of one player's research as the service confirmed it. The client draws from it and asks
/// <see cref="CanStart"/> for button hints; every change is a request to <see cref="IResearchService"/>.
/// </summary>
public sealed class ResearchView
{
    private readonly ResearchProgress _p;

    public ResearchView(ResearchProgress progress, long serverUnixMs)
    {
        _p = progress.Clone();
        ServerUnixMs = serverUnixMs;
    }

    /// <summary>The service clock when it made this view.</summary>
    public long ServerUnixMs { get; }
    public ResearchActive? Active => _p.Active;
    public IReadOnlyList<string> Completed => _p.Completed;
    public bool IsDone(string id) => _p.IsDone(id);
    public ResearchStatus Status(string id, long nowUnixMs) => _p.Status(id, nowUnixMs);
    public string? CanStart(string id, long nowUnixMs) => _p.CanStart(id, nowUnixMs);
    public string? CanClaim(string id, long nowUnixMs) => _p.CanClaim(id, nowUnixMs);
    /// <summary>What the claimed research gives the hero.</summary>
    public KingdomModifierSnapshot Snapshot() => _p.Snapshot();
    /// <summary>Same JSON as the wire's "research" object (for comparing two views).</summary>
    public string StateJson() => _p.ToJsonObject().ToJsonString();
}

/// <summary>
/// The service's answer to a research request. <see cref="View"/> is the actor's research after the request (also after
/// a refusal). <see cref="Stores"/> is the actor's home stores as the service counts them after a start (the cost is
/// already off). <see cref="Claimed"/> is the tech this call claimed: the client applies its effect only then.
/// <see cref="ServerUnixMs"/> is 0 on a request-level refusal or when the service was unavailable.
/// </summary>
public sealed record ResearchReply(
    GuildReplyStatus Status, string Message, ResearchView? View, long ServerUnixMs, bool Persisted = true,
    IReadOnlyDictionary<string, long>? Stores = null, string? ShortStore = null, string? Claimed = null)
{
    public bool Ok => Status == GuildReplyStatus.Ok;
    public bool Confirmed => Ok && Persisted && ServerUnixMs > 0 && View != null;

    public bool ConfirmsStart(string techId) => Confirmed && View?.Active is { } active && active.TechId == techId
        && LocalGuildService.StoresProblem(Stores) == null;

    public bool ConfirmsClaim(string techId) => Confirmed && Claimed == techId && View?.IsDone(techId) == true;

    public static ResearchReply Unavailable(string message) => new(GuildReplyStatus.Unavailable, message, null, 0);
}

/// <summary>
/// Personal research trees, timed on the service clock and paid from the service's copy of the home stores.
/// The Node server answers it on POST /api/research/*; <see cref="LocalGuildService"/> runs the same rules in-process.
/// </summary>
public interface IResearchService
{
    /// <summary>The actor's research as it stands now.</summary>
    Task<ResearchReply> FetchResearch(string actorId);

    /// <summary>
    /// Starts a research: checks the tree rules, then the service's store copy, deducts the cost from that copy and
    /// stores both before answering Ok. The finish time is service clock + the tech's duration. The client debits its
    /// strip only after Ok.
    /// </summary>
    Task<ResearchReply> StartResearch(string actorId, string techId);

    /// <summary>Claims a research whose finish time has passed on the service clock. Its effect applies only after Ok.</summary>
    Task<ResearchReply> ClaimResearch(string actorId, string techId);
}

/// <summary>
/// The research reply on the wire (Node server and the C# test host send the same shape):
/// <code>
/// { "wire": 1, "status": "Ok", "message": "Field Drills started · ready in 30s", "persisted": true,
///   "serverUnixMs": 1764500000000,
///   "research": { "completed": ["herb_lore"], "active": { "id": "field_drills", "startedAtUnixMs": 1764500000000,
///                 "finishesAtUnixMs": 1764500030000 } },
///   "stores": { "Food": 940, "Wood": 960, "Stone": 1000, "Gold": 1000 }, "shortStore": "Gold", "claimed": "field_drills" }
/// </code>
/// "research" is absent on a request-level refusal and when unavailable (serverUnixMs 0).
/// </summary>
public static class ResearchWire
{
    public const int Version = 1;

    public static string ToJson(ResearchReply r)
    {
        var o = new JsonObject
        {
            ["wire"] = Version,
            ["status"] = r.Status.ToString(),
            ["message"] = r.Message,
            ["persisted"] = r.Persisted,
            ["serverUnixMs"] = r.ServerUnixMs,
        };
        if (r.View is { } v) o["research"] = JsonNode.Parse(v.StateJson());
        if (r.Stores is { } stores)
        {
            var so = new JsonObject();
            foreach (var s in Guild.Stores) if (stores.TryGetValue(s, out long amount)) so[s] = amount;
            o["stores"] = so;
        }
        if (r.ShortStore != null) o["shortStore"] = r.ShortStore;
        if (r.Claimed != null) o["claimed"] = r.Claimed;
        return o.ToJsonString();
    }

    /// <summary>Parses a reply. Anything malformed throws <see cref="FormatException"/>.</summary>
    public static ResearchReply FromJson(string json)
    {
        try
        {
            var o = JsonNode.Parse(json)?.AsObject() ?? throw new FormatException("research reply is empty");
            int wire = o["wire"]?.GetValue<int>() ?? 0;
            if (wire < 1 || wire > Version) throw new FormatException($"research reply wire {wire} is not supported");
            if (!Enum.TryParse(o["status"]?.GetValue<string>(), out GuildReplyStatus status) || !Enum.IsDefined(status))
                throw new FormatException("research reply has no valid status");
            long at = o["serverUnixMs"]?.GetValue<long>() ?? 0;
            ResearchView? view = o["research"] is JsonObject ro ? new ResearchView(ResearchProgress.FromJsonObject(ro), at) : null;
            Dictionary<string, long>? stores = null;
            if (o["stores"] is JsonObject so)
            {
                stores = new Dictionary<string, long>();
                foreach (var (key, value) in so)
                {
                    if (!Guild.Stores.Contains(key)) continue;
                    long v = value?.GetValue<long>() ?? throw new FormatException($"research reply store {key} is empty");
                    if (v < 0 || v > int.MaxValue) throw new FormatException($"research reply store {key} is out of range");
                    stores[key] = v;
                }
            }
            string? claimed = o["claimed"]?.GetValue<string>();
            if (claimed != null && ResearchTree.Find(claimed) == null) throw new FormatException($"research reply claimed an unknown tech '{claimed}'");
            return new ResearchReply(status, o["message"]?.GetValue<string>() ?? "", view, at,
                o["persisted"]?.GetValue<bool>() ?? false, stores, o["shortStore"]?.GetValue<string>(), claimed);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            throw new FormatException($"research reply is not valid: {e.Message}", e);
        }
    }

    // ---------------------------------------------------------------- the stub's save file (research.json)

    /// <summary>{ "wire": 1, "savedAtUnixMs": …, "players": { "&lt;id&gt;": { "completed": [...], "active": {...} } } }</summary>
    public static string SaveToJson(IReadOnlyDictionary<string, ResearchProgress> players, long savedAtUnixMs)
    {
        var po = new JsonObject();
        foreach (var (id, p) in players.OrderBy(kv => kv.Key, StringComparer.Ordinal)) po[id] = p.ToJsonObject();
        return new JsonObject { ["wire"] = Version, ["savedAtUnixMs"] = savedAtUnixMs, ["players"] = po }
            .ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    public static Dictionary<string, ResearchProgress> SaveFromJson(string json)
    {
        try
        {
            var o = JsonNode.Parse(json)?.AsObject() ?? throw new FormatException("research file is empty");
            if ((o["wire"]?.GetValue<int>() ?? 0) != Version) throw new FormatException("research file is not version 1");
            var players = new Dictionary<string, ResearchProgress>();
            foreach (var (id, n) in o["players"]?.AsObject() ?? throw new FormatException("research file has no players"))
                players[id] = ResearchProgress.FromJsonObject(n?.AsObject());
            return players;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            throw new FormatException($"research file is not valid: {e.Message}", e);
        }
    }
}

/// <summary>
/// The stub's research: the same rules as the Node server (server/research.mjs). Progress is kept per actor and stored
/// in the research store (user://research.json in the prototype) after every confirmed change; costs come off the same
/// in-memory store copy donations use (<see cref="ReportStores"/>), so an unreported player is refused exactly as on
/// the server.
/// </summary>
public sealed partial class LocalGuildService : IResearchService
{
    private IGuildStore? _researchStore;
    private readonly Dictionary<string, ResearchProgress> _research = new();

    /// <summary>Why the research file could not be loaded (null when it loaded or there was none).</summary>
    public string? ResearchUnavailableReason { get; private set; }

    /// <summary>
    /// Where research progress lives between runs (null = memory only). Set it right after construction: an existing
    /// file is read now, and an unreadable one pauses research without being overwritten.
    /// </summary>
    public IGuildStore? ResearchStore
    {
        get => _researchStore;
        set
        {
            _researchStore = value;
            _research.Clear();
            ResearchUnavailableReason = null;
            string? text;
            try { text = value?.Read(); }
            catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
            {
                ResearchUnavailableReason = e.Message;
                return;
            }
            if (text == null) return;
            try
            {
                foreach (var (id, p) in ResearchWire.SaveFromJson(text)) _research[id] = p;
            }
            catch (FormatException e)
            {
                ResearchUnavailableReason = e.Message;
                _research.Clear();
            }
        }
    }

    public Task<ResearchReply> FetchResearch(string actorId)
    {
        if (ResearchBlocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        return Task.FromResult(ResearchOf(GuildReplyStatus.Ok, "", actorId, now));
    }

    public Task<ResearchReply> StartResearch(string actorId, string techId)
    {
        if (ResearchBlocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        if (string.IsNullOrWhiteSpace(actorId)) return Task.FromResult(new ResearchReply(GuildReplyStatus.Refused, "Sign in first", null, 0));
        var p = Progress(actorId);
        if (p.CanStart(techId, now) is { } why) return Task.FromResult(ResearchOf(GuildReplyStatus.Refused, why, actorId, now));
        var tech = ResearchTree.Find(techId)!;
        _stores.TryGetValue(actorId, out var copy);
        if (ResearchProgress.Shortfall(copy, tech, out string? shortStore) is { } shortText)
            return Task.FromResult(ResearchOf(GuildReplyStatus.Refused, shortText, actorId, now) with { ShortStore = shortStore });

        var before = p.Clone();
        var paid = new Dictionary<string, long>(copy!);
        foreach (var (s, amount) in tech.Cost) copy![s] -= amount;
        string message = p.Start(tech.Id, now);
        if (!SaveResearch(now))
        {
            _research[actorId] = before;
            _stores[actorId] = paid;
            return Task.FromResult(ResearchReply.Unavailable("The research service could not save that, so nothing changed. Try again.") with { Persisted = false });
        }
        Touch(actorId, $"researching {tech.Name}", now);
        return Task.FromResult(ResearchOf(GuildReplyStatus.Ok, message, actorId, now));
    }

    public Task<ResearchReply> ClaimResearch(string actorId, string techId)
    {
        if (ResearchBlocked() is { } no) return Task.FromResult(no);
        long now = _clock();
        var p = Progress(actorId);
        if (p.CanClaim(techId, now) is { } why) return Task.FromResult(ResearchOf(GuildReplyStatus.Refused, why, actorId, now));
        var before = p.Clone();
        string message = p.Claim(techId);
        if (!SaveResearch(now))
        {
            _research[actorId] = before;
            return Task.FromResult(ResearchReply.Unavailable("The research service could not save that claim. Try again.") with { Persisted = false });
        }
        return Task.FromResult(ResearchOf(GuildReplyStatus.Ok, message, actorId, now) with { Claimed = techId });
    }

    private ResearchReply? ResearchBlocked() => ResearchUnavailableReason == null ? null
        : ResearchReply.Unavailable("Research file not loaded");

    private ResearchProgress Progress(string actorId)
    {
        if (!_research.TryGetValue(actorId ?? "", out var p)) _research[actorId ?? ""] = p = new ResearchProgress();
        return p;
    }

    private ResearchReply ResearchOf(GuildReplyStatus status, string message, string actorId, long now) =>
        new(status, message, new ResearchView(Progress(actorId), now), now, true, StoresOf(actorId));

    private bool SaveResearch(long now)
    {
        if (_researchStore == null) return true;
        try
        {
            var kept = _research.Where(kv => kv.Value.Active != null || kv.Value.Completed.Count > 0)
                .ToDictionary(kv => kv.Key, kv => kv.Value);
            _researchStore.Write(ResearchWire.SaveToJson(kept, now));
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
