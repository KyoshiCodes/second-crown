using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace GameCore;

/// <summary>
/// One request the remote guild client sends: always a POST of a JSON body to a path under the base URL.
/// <paramref name="Bearer"/> is the game login token; a transport sends it as <c>Authorization: Bearer &lt;token&gt;</c>
/// and sends no Authorization header at all when it is null or empty.
/// </summary>
public sealed record GuildHttpRequest(string Path, string Body, string? Bearer = null);

/// <summary>What came back: the HTTP status and the body text (a <see cref="GuildWire"/> / <see cref="RaidWire"/> reply).</summary>
public sealed record GuildHttpResponse(int Status, string Body);

/// <summary>
/// Moves a <see cref="GuildHttpRequest"/> to a guild server and back. The core never opens sockets itself: the Godot
/// prototype passes an HttpClient transport, the checks pass an in-memory one. Throws when nothing came back (no route,
/// refused, timed out); <see cref="RemoteGuildService"/> turns that into <see cref="GuildReplyStatus.Unavailable"/>.
/// </summary>
public interface IGuildTransport
{
    /// <summary>Where requests go ("http://127.0.0.1:8790"), for messages.</summary>
    string Endpoint { get; }

    Task<GuildHttpResponse> Send(GuildHttpRequest request);
}

/// <summary>
/// The guild / raid HTTP protocol: endpoint paths, request bodies, and <see cref="Handle"/>, which answers a request with
/// any <see cref="IGuildService"/> (a test server wraps <see cref="LocalGuildService"/>; a real server implements the
/// same paths and fields). Every endpoint is <c>POST {base}{path}</c> with <c>Content-Type: application/json</c>; every
/// reply is <c>200</c> with a <see cref="GuildWire"/> (guild) or <see cref="RaidWire"/> (raid) body, including refusals.
///
/// <code>
/// POST /api/guild/fetch     { "wire": 1, "actor": "p-1" }
/// POST /api/guild/found     { "wire": 1, "actor": "p-1", "name": "Aster", "guild": "The Second Crown" }
/// POST /api/guild/donate    { "wire": 1, "actor": "p-1", "store": "Wood", "amount": 25 }
/// POST /api/guild/build     { "wire": 1, "actor": "p-1", "hall": "war_hall" }
/// POST /api/guild/tier      { "wire": 1, "actor": "p-1" }
/// POST /api/guild/presence  { "wire": 1, "actor": "p-1", "accountId": "p-1", "name": "Aster", "action": "in the guild hold" }
/// POST /api/guild/stores    { "wire": 1, "actor": "p-1", "stores": { "Food": 120, "Wood": 75, "Stone": 0, "Gold": 10 } }
/// POST /api/raids/fetch     { "wire": 1, "actor": "p-1" }
/// POST /api/raids/declare   { "wire": 1, "actor": "p-1", "attacker": { ...RaidWire fighter... }, "target": { ...RaidWire target... } }
/// POST /api/raids/claim     { "wire": 1, "actor": "p-1", "raid": "raid-3" }
/// POST /api/research/fetch  { "wire": 1, "actor": "p-1" }
/// POST /api/research/start  { "wire": 1, "actor": "p-1", "tech": "field_drills" }
/// POST /api/research/claim  { "wire": 1, "actor": "p-1", "tech": "field_drills" }
/// </code>
///
/// Research replies use <see cref="ResearchWire"/>. A start is paid from the server's store copy and timed on the server
/// clock; a claim succeeds only after that finish time.
///
/// No request carries a time: build starts, finishes, marches and arrivals come from the server's clock alone.
/// "actor" is the prototype's stand-in for a signed-in session. When the request carries a game token
/// (<c>Authorization: Bearer &lt;token&gt;</c>, see <see cref="RemoteGuildService.AccessToken"/>) the Node server takes the
/// player from the token and ignores "actor"; a token it does not know is answered <c>401</c>. With no token the
/// server (and <see cref="Handle"/>) uses "accountId" when the body has one, else "actor", which keeps the local stub
/// and offline tests working. Identity is never a display name. <see cref="RemoteGuildService.LocalId"/> adds
/// "localId" (the client's stable local fallback id) to every body, so a signed-in player still receives raid notices
/// for a visit card they shared under that id while offline. A malformed body or an unsupported wire answers <c>400</c>, an unknown path <c>404</c> (plain text).
/// </summary>
public static class GuildApi
{
    public const int Version = 1;

    public const string FetchPath = "/api/guild/fetch", FoundPath = "/api/guild/found", DonatePath = "/api/guild/donate",
        BuildPath = "/api/guild/build", TierPath = "/api/guild/tier", PresencePath = "/api/guild/presence",
        StoresPath = "/api/guild/stores", RaidsPath = "/api/raids/fetch", DeclarePath = "/api/raids/declare", ClaimPath = "/api/raids/claim",
        ResearchFetchPath = "/api/research/fetch", ResearchStartPath = "/api/research/start", ResearchClaimPath = "/api/research/claim";

    /// <summary>Every path, for documentation and the test server's index page.</summary>
    public static readonly IReadOnlyList<string> Paths = new[]
        { FetchPath, FoundPath, DonatePath, BuildPath, TierPath, PresencePath, StoresPath, RaidsPath, DeclarePath, ClaimPath,
          ResearchFetchPath, ResearchStartPath, ResearchClaimPath };

    // ---------------------------------------------------------------- request bodies (client side)

    public static GuildHttpRequest Fetch(string actor) => new(FetchPath, Body(actor));
    public static GuildHttpRequest Found(string actor, string name, string guild) => new(FoundPath, Body(actor, ("name", name), ("guild", guild)));
    public static GuildHttpRequest Donate(string actor, string store, int amount) => new(DonatePath, Body(actor, ("store", store), ("amount", amount)));
    public static GuildHttpRequest StartBuild(string actor, string hall) => new(BuildPath, Body(actor, ("hall", hall)));
    public static GuildHttpRequest UnlockTier(string actor) => new(TierPath, Body(actor));
    /// <summary>The presence report carries the account id explicitly (the same id as "actor"; a token still wins).</summary>
    public static GuildHttpRequest Presence(string actor, string name, string action) =>
        new(PresencePath, Body(actor, ("accountId", actor ?? ""), ("name", name), ("action", action)));
    public static GuildHttpRequest ReportStores(string actor, IReadOnlyDictionary<string, long> stores)
    {
        var so = new JsonObject();
        foreach (var (k, v) in stores) so[k] = v;
        var o = new JsonObject { ["wire"] = Version, ["actor"] = actor ?? "", ["stores"] = so };
        return new(StoresPath, o.ToJsonString());
    }
    public static GuildHttpRequest FetchRaids(string actor) => new(RaidsPath, Body(actor));
    public static GuildHttpRequest Claim(string actor, string raid) => new(ClaimPath, Body(actor, ("raid", raid)));
    public static GuildHttpRequest FetchResearch(string actor) => new(ResearchFetchPath, Body(actor));
    public static GuildHttpRequest StartResearch(string actor, string tech) => new(ResearchStartPath, Body(actor, ("tech", tech)));
    public static GuildHttpRequest ClaimResearch(string actor, string tech) => new(ResearchClaimPath, Body(actor, ("tech", tech)));

    public static GuildHttpRequest Declare(string actor, RaidFighter attacker, RaidTarget target)
    {
        var o = JsonNode.Parse(RaidWire.DeclarationToJson(attacker, target))!.AsObject();
        o["actor"] = actor ?? "";
        return new(DeclarePath, o.ToJsonString());
    }

    private static string Body(string actor, params (string Key, object? Value)[] fields)
    {
        var o = new JsonObject { ["wire"] = Version, ["actor"] = actor ?? "" };
        foreach (var (k, v) in fields)
            o[k] = v switch { int i => JsonValue.Create(i), string s => JsonValue.Create(s), _ => null };
        return o.ToJsonString();
    }

    // ---------------------------------------------------------------- the server side

    /// <summary>
    /// Answers one request with <paramref name="service"/>: routes by path, reads the body, calls the service and
    /// returns its reply on the wire. Pure (no sockets): a host only moves the strings. <paramref name="accountId"/> is
    /// the player a host took from a verified token; when given, the body's "actor" is ignored (as on the Node server).
    /// </summary>
    public static async Task<GuildHttpResponse> Handle(IGuildService service, string path, string body, string? accountId = null)
    {
        path = (path ?? "").TrimEnd('/');
        if (!Paths.Contains(path)) return new GuildHttpResponse(404, $"unknown endpoint {path}");
        JsonObject o;
        try
        {
            o = JsonNode.Parse(body ?? "")?.AsObject() ?? throw new FormatException("empty body");
            int wire = o["wire"]?.GetValue<int>() ?? 0;
            if (wire < 1 || wire > Version) throw new FormatException($"wire {wire} is not supported");
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException)
        {
            return BadRequest(path, e.Message);
        }
        try
        {
            // Identity: the verified token's account, else the body's account id, else "actor" (older clients).
            string bodyAccount = Str(o, "accountId").Trim();
            string actor = accountId ?? (bodyAccount.Length > 0 ? bodyAccount : Str(o, "actor"));
            switch (path)
            {
                case FetchPath: return Ok(await service.Fetch(actor));
                case FoundPath: return Ok(await service.Found(actor, Str(o, "name"), Str(o, "guild")));
                case DonatePath: return Ok(await service.Donate(actor, Str(o, "store"), o["amount"]?.GetValue<int>() ?? 0));
                case BuildPath: return Ok(await service.StartBuild(actor, Str(o, "hall")));
                case TierPath: return Ok(await service.UnlockTier(actor));
                case PresencePath: return Ok(await service.ReportPresence(actor, Str(o, "name"), Str(o, "action")));
                case StoresPath:
                {
                    if (o["stores"] is not JsonObject so) throw new FormatException("missing stores");
                    var stores = new Dictionary<string, long>();
                    foreach (var (k, v) in so) stores[k] = v?.GetValue<long>() ?? -1;
                    if (LocalGuildService.StoresProblem(stores) is { } bad) return BadRequest(path, bad["Bad request: ".Length..]);
                    return Ok(await service.ReportStores(actor, stores));
                }
                case RaidsPath: return Ok(await service.FetchRaids(actor));
                case ClaimPath: return Ok(await service.ClaimRaid(actor, Str(o, "raid")));
                case ResearchFetchPath or ResearchStartPath or ResearchClaimPath:
                {
                    if (service is not IResearchService research)
                        return new GuildHttpResponse(200, ResearchWire.ToJson(ResearchReply.Unavailable("Research is not offered by this service")));
                    var reply = path == ResearchFetchPath ? await research.FetchResearch(actor)
                        : path == ResearchStartPath ? await research.StartResearch(actor, Str(o, "tech"))
                        : await research.ClaimResearch(actor, Str(o, "tech"));
                    return new GuildHttpResponse(200, ResearchWire.ToJson(reply));
                }
                default: // DeclarePath
                    var (attacker, target) = RaidWire.DeclarationFromJson(o.ToJsonString());
                    return Ok(await service.DeclareRaid(actor, attacker, target));
            }
        }
        catch (Exception e) when (e is JsonException or FormatException or InvalidOperationException)
        {
            return BadRequest(path, e.Message);
        }
    }

    private static bool IsRaid(string path) => path.StartsWith("/api/raids/", StringComparison.Ordinal);
    private static bool IsResearch(string path) => path.StartsWith("/api/research/", StringComparison.Ordinal);

    private static GuildHttpResponse Ok(GuildReply r) => new(200, GuildWire.ToJson(r));
    private static GuildHttpResponse Ok(RaidReply r) => new(200, RaidWire.ToJson(r));

    /// <summary>The 401 a host sends when a request's game token is not known (same envelope as the Node server).</summary>
    public static GuildHttpResponse Unauthorized(string path)
    {
        const string message = "Game sign-in was refused. Check the bearer token.";
        if (IsResearch(path)) return new(401, ResearchWire.ToJson(ResearchReply.Unavailable(message) with { Status = GuildReplyStatus.Refused }));
        return new(401, IsRaid(path)
            ? RaidWire.ToJson(RaidReply.Unavailable(message) with { Status = GuildReplyStatus.Refused })
            : GuildWire.ToJson(new GuildReply(GuildReplyStatus.Refused, message, null, Array.Empty<string>())));
    }

    private static GuildHttpResponse BadRequest(string path, string why)
    {
        string message = $"Bad request: {why}";
        if (IsResearch(path)) return new(400, ResearchWire.ToJson(ResearchReply.Unavailable(message) with { Status = GuildReplyStatus.Refused }));
        return new(400, IsRaid(path)
            ? RaidWire.ToJson(RaidReply.Unavailable(message) with { Status = GuildReplyStatus.Refused })
            : GuildWire.ToJson(new GuildReply(GuildReplyStatus.Refused, message, null, Array.Empty<string>())));
    }

    private static string Str(JsonObject o, string key) => o[key]?.GetValue<string>() ?? "";
}

/// <summary>
/// The HTTP guild client: an <see cref="IGuildService"/> that sends every request to a server through an
/// <see cref="IGuildTransport"/> and parses the reply with <see cref="GuildWire"/> / <see cref="RaidWire"/>. It holds
/// no guild state and no clock: what it returns is exactly what the server confirmed. When nothing usable came back
/// (no connection, a timeout, an HTTP error without a wire body, a body it cannot read) the reply is
/// <see cref="GuildReplyStatus.Unavailable"/>, <see cref="Unreachable"/> is set and <see cref="LastError"/> says why;
/// the client then keeps its last confirmed view. The next good reply clears both.
/// </summary>
public sealed class RemoteGuildService : IGuildService, IResearchService, IDisposable
{
    private readonly IGuildTransport _transport;

    public RemoteGuildService(IGuildTransport transport) => _transport = transport;

    public void Dispose() => (_transport as IDisposable)?.Dispose();

    public bool Remote => true;

    /// <summary>The server's base URL.</summary>
    public string Endpoint => _transport.Endpoint;

    /// <summary>The last call got nothing usable from the server.</summary>
    public bool Unreachable { get; private set; }

    /// <summary>Why the last call failed (null after a good reply).</summary>
    public string? LastError { get; private set; }

    /// <summary>Short description of the last failed exchange for a status line.</summary>
    public string? FailureCaption { get; private set; }

    /// <summary>At least one call got a readable reply.</summary>
    public bool EverConnected { get; private set; }

    /// <summary>
    /// The game login token sent with every guild and raid request (<see cref="GuildHttpRequest.Bearer"/>), or null to
    /// send none (the server then uses the request's "actor"). Set it before the first call.
    /// </summary>
    public string? AccessToken { get; set; }

    /// <summary>
    /// The client's stable local fallback id (its profile id), sent as "localId" with every request when set. While
    /// signed in the actor is the server account; this lets the server also match raid notices addressed to the id
    /// the player used offline. Null or empty sends nothing.
    /// </summary>
    public string? LocalId { get; set; }

    /// <summary>The last call was answered 401: the server did not accept <see cref="AccessToken"/>. Cleared by a good reply.</summary>
    public bool SignInRefused { get; private set; }

    public Task<GuildReply> Fetch(string actorId) => Guild(GuildApi.Fetch(actorId));
    public Task<GuildReply> Found(string actorId, string actorName, string guildName) => Guild(GuildApi.Found(actorId, actorName, guildName));
    public Task<GuildReply> Donate(string actorId, string store, int amount) => Guild(GuildApi.Donate(actorId, store, amount));
    public Task<GuildReply> StartBuild(string actorId, string hallId) => Guild(GuildApi.StartBuild(actorId, hallId));
    public Task<GuildReply> UnlockTier(string actorId) => Guild(GuildApi.UnlockTier(actorId));
    public Task<GuildReply> ReportPresence(string actorId, string displayName, string action) => Guild(GuildApi.Presence(actorId, displayName, action));
    public Task<GuildReply> ReportStores(string actorId, IReadOnlyDictionary<string, long> stores) => Guild(GuildApi.ReportStores(actorId, stores));
    public Task<RaidReply> FetchRaids(string actorId) => Raid(GuildApi.FetchRaids(actorId));
    public Task<RaidReply> DeclareRaid(string actorId, RaidFighter attacker, RaidTarget target) => Raid(GuildApi.Declare(actorId, attacker, target));
    public Task<RaidReply> ClaimRaid(string actorId, string raidId) => Raid(GuildApi.Claim(actorId, raidId));
    public Task<ResearchReply> FetchResearch(string actorId) => Research(GuildApi.FetchResearch(actorId));
    public Task<ResearchReply> StartResearch(string actorId, string techId) => Research(GuildApi.StartResearch(actorId, techId));
    public Task<ResearchReply> ClaimResearch(string actorId, string techId) => Research(GuildApi.ClaimResearch(actorId, techId));

    private async Task<GuildReply> Guild(GuildHttpRequest request)
    {
        var (reply, error) = await Exchange(request, GuildWire.FromJson);
        if (request.Path == GuildApi.DonatePath && reply is { Ok: true }
            && (!reply.Persisted || LocalGuildService.StoresProblem(reply.Stores) != null))
        {
            (reply, error) = Fail<GuildReply>("Donation unconfirmed",
                "The server did not return a saved donation with the updated store balances.");
        }
        return reply ?? new GuildReply(GuildReplyStatus.Unavailable, error!, null, Array.Empty<string>());
    }

    private async Task<RaidReply> Raid(GuildHttpRequest request)
    {
        var (reply, error) = await Exchange(request, RaidWire.FromJson);
        return reply ?? RaidReply.Unavailable(error!);
    }

    /// <summary>
    /// A research request. An Ok start must come back saved, with the research under way and the store balances after
    /// the cost; an Ok claim must name the claimed tech. Anything less is treated as unconfirmed (nothing applied).
    /// </summary>
    private async Task<ResearchReply> Research(GuildHttpRequest request)
    {
        var (reply, error) = await Exchange(request, ResearchWire.FromJson);
        if (reply is { Ok: true } && (!reply.Persisted || reply.View == null
            || (request.Path == GuildApi.ResearchStartPath && (reply.View.Active == null || LocalGuildService.StoresProblem(reply.Stores) != null))
            || (request.Path == GuildApi.ResearchClaimPath && (reply.Claimed == null || !reply.View.IsDone(reply.Claimed)))))
        {
            (reply, error) = Fail<ResearchReply>("Research unconfirmed", "The server did not return a saved research change.");
        }
        return reply ?? ResearchReply.Unavailable(error!);
    }

    /// <summary>Sends and parses. Returns the parsed reply, or null and the reason nothing usable came back.</summary>
    private async Task<(T? Reply, string? Error)> Exchange<T>(GuildHttpRequest request, Func<string, T> parse) where T : class
    {
        GuildHttpResponse response;
        if (!string.IsNullOrEmpty(AccessToken)) request = request with { Bearer = AccessToken };
        if (!string.IsNullOrWhiteSpace(LocalId) && JsonNode.Parse(request.Body) is JsonObject withLocal)
        {
            withLocal["localId"] = DefenderMatch.Clean(LocalId);
            request = request with { Body = withLocal.ToJsonString() };
        }
        try
        {
            response = await _transport.Send(request);
        }
        catch (OperationCanceledException)
        {
            return Fail<T>("Connection timed out", $"No reply from {Endpoint} before the request timed out.");
        }
        catch (Exception e)
        {
            return Fail<T>("Cannot connect", $"Cannot reach the guild server at {Endpoint} ({Short(e.Message)})");
        }

        bool success = response.Status is >= 200 and < 300;
        if (!success && response.Status is not (400 or 413))
            return HttpError<T>(response.Status);

        T? reply = null;
        try { reply = parse(response.Body ?? ""); }
        catch (FormatException) { }
        catch (OverflowException) { }
        if (!success && reply is not GuildReply { Status: GuildReplyStatus.Refused }
                     && reply is not RaidReply { Status: GuildReplyStatus.Refused }
                     && reply is not ResearchReply { Status: GuildReplyStatus.Refused })
            return HttpError<T>(response.Status);
        if (reply == null || reply is GuildReply { Ok: true, View: null }
            || reply is GuildReply { View.ServerUnixMs: <= 0 }
            || reply is RaidReply { Ok: true, ServerUnixMs: <= 0 }
            || reply is ResearchReply { Ok: true, ServerUnixMs: <= 0 })
            return Fail<T>("Incompatible reply", $"The guild server at {Endpoint} sent a reply this client cannot read.");

        Unreachable = SignInRefused = false;
        LastError = FailureCaption = null;
        EverConnected = true;
        return (reply, null);
    }

    private (T? Reply, string? Error) HttpError<T>(int status) where T : class
    {
        string caption = status switch
        {
            401 => "Sign-in refused (401)",
            404 => "API missing (404)",
            405 => "API method refused (405)",
            413 => "Request too large (413)",
            _ => $"HTTP {status}",
        };
        SignInRefused = status == 401;
        return Fail<T>(caption, status == 401
            ? $"The guild server at {Endpoint} refused the game sign-in token (HTTP 401). Sign in again."
            : $"The guild server at {Endpoint} answered HTTP {status}.");
    }

    private (T? Reply, string? Error) Fail<T>(string caption, string error) where T : class
    {
        Unreachable = true;
        FailureCaption = caption;
        LastError = error;
        return (null, error);
    }

    private static string Short(string s) => s.Length <= 80 ? s : s[..80] + "…";
}
