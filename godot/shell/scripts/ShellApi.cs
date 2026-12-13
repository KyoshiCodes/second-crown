using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace SecondCrownShell;

/// <summary>Ok = the server confirmed it. Refused = the server said no (rules, caps). SignIn = token refused (401).
/// Unavailable = no answer, a timeout, a 5xx or a reply that could not be read.</summary>
public enum ApiOutcome { Ok, Refused, SignIn, Unavailable }

/// <summary>Why a call failed, for the friendly title above its message (<see cref="ShellErrors"/>). Only names the
/// cause: it never changes the <see cref="ApiOutcome"/>, a retry or what happens to the token.</summary>
public enum ApiProblem { None, BadAddress, Unreachable, Timeout, TokenRejected, DiscordNotSetUp, DiscordBadCode, ServerError, NotGameServer }

public sealed record ApiResult(ApiOutcome Outcome, int Http, JsonObject Body, string Message)
{
    public bool IsOk => Outcome == ApiOutcome.Ok;
    /// <summary>The server's own clock from the reply's HTTP <c>Date</c> header (Unix ms, 0 = none).</summary>
    public long ServerDateMs { get; init; }
    /// <summary>The cause of a failure, when the client can name it (None for Ok and plain rules refusals).</summary>
    public ApiProblem Problem { get; init; }
}

/// <summary>How a route answers: account routes (/me, /guest), wire routes (/api/*), the practice ledger (/auction),
/// the public standings board (/board), the read-only guild roster (/guild), shared hold presence (/hold/presence) or
/// the player's own hold summary (/hold/summary), the farm build intent (/intent), or ending a sign-in (/auth/logout).</summary>
internal enum RouteKind { Account, Wire, Ledger, Board, Roster, HoldPresence, HoldSummary, Intent, Session }

/// <summary>
/// The shell's only network code. It speaks the routes the Node server (server/index.mjs) already has:
///   POST /guest?name=…      → { id, token, name }      a new guest account and its token
///   GET  /me  (Bearer)      → { id, name, kind, … }     verifies the account for a login token
///   POST /auth/renew  (Bearer)  → { id, name, kind, …, token }   sign in with a pasted token: the server swaps it for a
///                           fresh one (the pasted one stops working). Older servers without it: GET /me instead
///   POST /auth/logout (Bearer)  → { ok: true }          sign out: the server ends the token (401 = already ended)
///   POST /auth/discord/desktop  { "code": "ABCD-EFGH" }  → { id, token, name, kind }   Discord sign-in: the one-time
///                           code from the page GET /auth/discord/desktop ends on, swapped for the account's login token
///   POST /api/research/fetch|start|claim  (Bearer)  { "wire": 1, "tech": "…" }  → ResearchWire
///   GET  /auction (Bearer)  → { mode: "practice", userId, account, listings }   the practice ledger, read-only
///   GET  /board   (Bearer)  → { board: [ { id, name, prestige, wins, … } ] }   the standings board, read-only
///   GET  /guild   (Bearer)  → { guild: null | { name, members: [ { id, name, rank, online } ] } }   the guild roster, read-only
///   GET  /hold/presence (Bearer) → { others, windowSeconds }   other signed-in players looking at the shared hold now
///   GET  /hold/summary  (Bearer) → { hold: null | { name, tick, prestige, savedAt, resources, buildings } }   your saved hold, read-only
///   POST /intent  (Bearer)  { action: "build", args: { typeId: "farm", x, y }, baseSavedAt }  → { ok: true, savedAt, hold }
///                           Build farm (ADR-012): the server's sim and save gate decide; 409 stale, 400 refused
/// Every API call carries the login token as <c>Authorization: Bearer</c>; the token decides identity, so no body
/// names an account. No request carries a time: server replies stamp their own. A 401 carries the server's
/// <c>reason</c> when it gives one ("expired" after 30 days unused, "unknown" once signed out or replaced): see
/// <see cref="ShellErrors.SessionEnded"/>.
/// Calls never throw. The request runs off the main thread; a caller's <c>await</c> resumes on Godot's main thread.
/// </summary>
public sealed class ShellApi : IDisposable
{
    public const int WireVersion = 1;
    public const int TimeoutMs = 8000;

    private readonly HttpClient _http;

    public string BaseUrl { get; private set; }
    public string Token { get; set; } = "";
    internal int RequestsStarted { get; private set; }
    /// <summary>Requests started to <c>POST /intent</c> (ADR-012). Only <see cref="BuildFarm"/> sends one;
    /// <c>ShellCheck</c> counts them around every Build farm press.</summary>
    internal int IntentRequestsStarted { get; private set; }

    public ShellApi(string baseUrl)
    {
        _http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMilliseconds(TimeoutMs),
        };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("SecondCrownShell/0.1");
        BaseUrl = Normalize(baseUrl);
    }

    public void SetBase(string baseUrl) => BaseUrl = Normalize(baseUrl);

    /// <summary>Trims spaces and a trailing "/" or "/api", and adds http:// when no scheme was typed.</summary>
    public static string Normalize(string url)
    {
        url = (url ?? "").Trim().TrimEnd('/');
        if (url.EndsWith("/api", StringComparison.OrdinalIgnoreCase)) url = url[..^4];
        if (url.Length > 0 && !url.Contains("://")) url = "http://" + url;
        return IsValidBase(url) ? new Uri(url).AbsoluteUri.TrimEnd('/') : url;
    }

    public static bool IsValidBase(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttp || u.Scheme == Uri.UriSchemeHttps) &&
        u.Host.Length > 0 && u.UserInfo.Length == 0 && u.Query.Length == 0 && u.Fragment.Length == 0;

    public Task<ApiResult> Me(string token) => Send(HttpMethod.Get, "/me", null, token, RouteKind.Account);

    public const string RenewPath = "/auth/renew";
    public const string LogoutPath = "/auth/logout";

    /// <summary>POST /auth/renew with a pasted token: the server checks it and hands back a fresh token for the same
    /// account (the pasted one stops working), with the same account fields as GET /me.</summary>
    public Task<ApiResult> Renew(string token) => Send(HttpMethod.Post, RenewPath, "", token, RouteKind.Account);

    /// <summary>POST /auth/logout: asks the server to end this token, so a copy of it stops working. Ok, or SignIn (401)
    /// when the server no longer knows the token (already ended); anything else means it was not confirmed.</summary>
    public Task<ApiResult> Logout(string token) => Send(HttpMethod.Post, LogoutPath, "", token, RouteKind.Session);

    public Task<ApiResult> Guest(string name) =>
        Send(HttpMethod.Post, "/guest?name=" + Uri.EscapeDataString(name), "", null, RouteKind.Account);

    /// <summary>Opened in the player's browser (not sent from here): Discord login, ending on a one-time code page.</summary>
    public const string DiscordDesktopPath = "/auth/discord/desktop";

    /// <summary>The browser address that starts Discord sign-in on the current server.</summary>
    public string DiscordStartUrl => BaseUrl + DiscordDesktopPath;

    /// <summary>POST /auth/discord/desktop: swaps the one-time code from the Discord page for the account's login token.
    /// Sends no token. A wrong or expired code is Refused and the server writes nothing.</summary>
    public Task<ApiResult> DiscordDesktop(string code) =>
        Send(HttpMethod.Post, DiscordDesktopPath, new JsonObject { ["code"] = code }.ToJsonString(), null, RouteKind.Account);

    /// <summary>GET /auction with the login token: the server's practice ledger for this account. Read-only (a GET
    /// never writes there). The server answers 403 for accounts that did not sign in with Discord.</summary>
    public Task<ApiResult> Ledger() => Send(HttpMethod.Get, "/auction", null, Token, RouteKind.Ledger);

    /// <summary>GET /board with the login token: the server's standings board (top 50). Read-only; the server builds
    /// it from saves and changes nothing. A 404 or a web page (a server without the route) comes back Refused with the
    /// server's <c>Date</c>, so <see cref="BoardView"/> can say board data is not available yet.</summary>
    public Task<ApiResult> Board() => Send(HttpMethod.Get, "/board", null, Token, RouteKind.Board);

    /// <summary>GET /guild with the login token: the roster of the token account's guild. Read-only (the server
    /// settles nothing, touches no presence and marks no notice read). A 404 or a web page (a server without the route)
    /// comes back Refused with the server's <c>Date</c>, so <see cref="RosterView"/> can say the roster is not available
    /// yet. A 503 (guild data not loaded) is Unavailable and keeps the last confirmed roster.</summary>
    public Task<ApiResult> Roster() => Send(HttpMethod.Get, "/guild", null, Token, RouteKind.Roster);

    /// <summary>GET /hold/presence with the login token: how many other signed-in players asked within the server's
    /// window (60 s), i.e. are looking at the shared hold now. The server keeps that only in memory and never counts
    /// the caller; no save, board or guild data changes. A 404 or a web page (a server without the route) comes back
    /// Refused with the server's <c>Date</c>, so <see cref="HoldPresenceView"/> can say it is not available yet.</summary>
    public Task<ApiResult> HoldPresence() => Send(HttpMethod.Get, "/hold/presence", null, Token, RouteKind.HoldPresence);

    /// <summary>GET /hold/summary with the login token: a digest of the token account's own saved hold (resources,
    /// buildings, prestige, name), read from the save the web game last sent. Read-only; the server runs no sim and
    /// writes nothing. A 404 or a web page (a server without the route) comes back Refused with the server's
    /// <c>Date</c>, so <see cref="HoldSummaryView"/> can say it is not available yet. A 503 (unreadable save) is
    /// Unavailable and keeps the last confirmed card.</summary>
    public Task<ApiResult> HoldSummary() => Send(HttpMethod.Get, "/hold/summary", null, Token, RouteKind.HoldSummary);

    public const string IntentPath = "/intent";

    /// <summary>POST /intent with the login token: the ADR-012 farm build,
    /// <c>{ action: "build", args: { typeId: "farm", x, y }, baseSavedAt }</c>. The server runs packages/sim and the save
    /// gate. 200 <c>{ ok: true, savedAt, hold }</c> is Ok (the body carries the GET /hold/summary shape). 409 "stale" and
    /// 400 "bad request" are Refused (Http tells them apart). 501, 503, other 5xx, a 404 or a web page, and no answer
    /// are Unavailable. 401 is SignIn. The server writes nothing on any refusal.</summary>
    public Task<ApiResult> BuildFarm(long baseSavedAt, int x, int y)
    {
        var body = new JsonObject
        {
            ["action"] = "build",
            ["args"] = new JsonObject { ["typeId"] = "farm", ["x"] = x, ["y"] = y },
            ["baseSavedAt"] = baseSavedAt,
        };
        return Send(HttpMethod.Post, IntentPath, body.ToJsonString(), Token, RouteKind.Intent);
    }

    /// <summary>POSTs <c>{ "wire": 1, …extra }</c> to a guild / raid / research route with the login token.</summary>
    public Task<ApiResult> Call(string path, JsonObject extra = null)
    {
        var body = new JsonObject { ["wire"] = WireVersion };
        if (extra != null)
            foreach (var kv in extra) body[kv.Key] = kv.Value?.DeepClone();
        return Send(HttpMethod.Post, path, body.ToJsonString(), Token, RouteKind.Wire);
    }

    private async Task<ApiResult> Send(HttpMethod method, string path, string body, string token, RouteKind kind)
    {
        bool account = kind == RouteKind.Account;
        string server = BaseUrl;
        if (!IsValidBase(server))
            return new ApiResult(ApiOutcome.Unavailable, 0, null, ShellErrors.BadAddress) { Problem = ApiProblem.BadAddress };
        string target = ShellServer.Describe(server);
        string targetCap = ShellServer.DescribeStart(server);
        string route = path.Split('?')[0];
        int status;
        string text;
        long date = 0;
        try
        {
            using var msg = new HttpRequestMessage(method, server + path);
            if (body != null) msg.Content = new StringContent(body, Encoding.UTF8, "application/json");
            if (!string.IsNullOrEmpty(token)) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            RequestsStarted++;
            if (route == "/intent") IntentRequestsStarted++;
            using var res = await _http.SendAsync(msg).ConfigureAwait(false);
            status = (int)res.StatusCode;
            if (res.Headers.Date is DateTimeOffset when) date = when.ToUnixTimeMilliseconds();
            text = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
        }
        catch (TaskCanceledException)
        {
            return new ApiResult(ApiOutcome.Unavailable, 0, null, ShellErrors.Timeout(server, TimeoutMs)) { Problem = ApiProblem.Timeout };
        }
        catch (Exception)
        {
            return new ApiResult(ApiOutcome.Unavailable, 0, null, ShellErrors.Unreachable(server)) { Problem = ApiProblem.Unreachable };
        }

        JsonObject json = null;
        try { json = JsonNode.Parse(text) as JsonObject; } catch { /* not JSON */ }

        if (status == 401)
        {
            // The server says why when it can: "expired" (unused for 30 days) or "unknown" (signed out, or replaced by a
            // newer sign-in). A pasted token that is wrong stays "didn't accept that token".
            string reason = Str(json, "reason");
            string refused = account
                ? reason == "expired" ? ShellErrors.TokenExpired(server) : ShellErrors.TokenRejected(server)
                : ShellErrors.SessionEnded(server, reason);
            return new ApiResult(ApiOutcome.SignIn, status, json, refused) { Problem = ApiProblem.TokenRejected };
        }

        if (kind == RouteKind.Session)
        {
            if (status == 200 && json?["ok"] is JsonValue ok && ok.TryGetValue<bool>(out var done) && done)
                return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
            return new ApiResult(ApiOutcome.Unavailable, status, null, ShellErrors.LogoutNotConfirmed(server));
        }

        if (kind == RouteKind.Intent)
        {
            if (status == 200 && json?["ok"] is JsonValue okv && okv.TryGetValue<bool>(out var built) && built && json["hold"] is JsonObject)
                return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
            if (status == 409)
                return new ApiResult(ApiOutcome.Refused, status, json, HoldSummaryView.BuildFarmStale) { ServerDateMs = date };
            if (status == 400)
                return new ApiResult(ApiOutcome.Refused, status, json, HoldSummaryView.BuildFarmRefused) { ServerDateMs = date };
            return new ApiResult(ApiOutcome.Unavailable, status, null, HoldSummaryView.BuildFarmFailed)
                { Problem = status >= 500 ? ApiProblem.ServerError : ApiProblem.None };
        }

        if (kind is RouteKind.Board or RouteKind.Roster or RouteKind.HoldPresence or RouteKind.HoldSummary)
        {
            string what = kind switch
            {
                RouteKind.Board => "board data", RouteKind.Roster => "a guild roster", RouteKind.HoldSummary => "a hold summary", _ => "hold presence",
            };
            if (status == 200 && json != null) return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
            if (status == 404 || (status == 200 && LooksLikePage(text)))
                return new ApiResult(ApiOutcome.Refused, status, null, $"{targetCap} does not share {what} yet.") { ServerDateMs = date };
            if (status == 503 && Str(json, "error") is string down && down.Length > 0)
                return new ApiResult(ApiOutcome.Unavailable, status, null, down);
            if (status is >= 300 and < 400)
                return new ApiResult(ApiOutcome.Unavailable, status, null, kind switch
                {
                    RouteKind.HoldPresence => "Could not check who is in the hold right now. Check the server address or try again.",
                    RouteKind.HoldSummary => "Could not read your hold right now. Check the server address or try again.",
                    _ => $"{targetCap} redirected {route} (HTTP {status}). Check the server address.",
                });
            if (status >= 500)
                return new ApiResult(ApiOutcome.Unavailable, status, null, kind switch
                {
                    RouteKind.HoldPresence => "Could not check who is in the hold right now. Try again shortly.",
                    RouteKind.HoldSummary => "Could not read your hold right now. Try again shortly.",
                    _ => $"{targetCap} had a temporary problem (HTTP {status}). Try again shortly.",
                });
            return new ApiResult(ApiOutcome.Unavailable, status, null, kind switch
            {
                RouteKind.HoldPresence => "Could not check who is in the hold right now. Check the server address or try again.",
                RouteKind.HoldSummary => "Could not read your hold right now. Check the server address or try again.",
                _ => $"{targetCap} sent an unexpected reply for {route} (HTTP {status}).",
            });
        }

        // The live server answers unknown paths with the web game's page (HTTP 200 HTML). Name that instead of a
        // generic "unreadable reply", so a wrong address or an older server is easy to spot. Nothing is confirmed.
        if (json == null && LooksLikePage(text) && status != 401)
            return path == DiscordDesktopPath
                ? new ApiResult(ApiOutcome.Unavailable, status, null, ShellErrors.DiscordNotSupported(server)) { Problem = ApiProblem.DiscordNotSetUp }
                : new ApiResult(ApiOutcome.Unavailable, status, null,
                    $"{targetCap} returned a web page instead of a game reply for {route}. Check the address " +
                    "(leave /api off), or the server may not support this route yet.") { Problem = ApiProblem.NotGameServer };

        if (account)
        {
            string error = Str(json, "error");
            if (status == 200)
            {
                if (!string.IsNullOrWhiteSpace(Str(json, "id")) &&
                    (path == "/me" || !string.IsNullOrWhiteSpace(Str(json, "token"))))
                    return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
                return new ApiResult(ApiOutcome.Unavailable, status, null,
                    $"{targetCap} replied, but did not include an account confirmation. Check the server address and try again.")
                    { Problem = ApiProblem.NotGameServer };
            }
            if (status is >= 300 and < 400) return new ApiResult(ApiOutcome.Unavailable, status, null,
                $"{targetCap} redirected {route} (HTTP {status}). Check the server address.") { Problem = ApiProblem.NotGameServer };
            if (status == 404) return path == DiscordDesktopPath
                ? new ApiResult(ApiOutcome.Unavailable, status, json, ShellErrors.DiscordNotSupported(server)) { Problem = ApiProblem.DiscordNotSetUp }
                : new ApiResult(ApiOutcome.Unavailable, status, json,
                    $"{targetCap} does not have the {route} route. Check that this is a Second Crown server address.") { Problem = ApiProblem.NotGameServer };
            // 501 is how the server says Discord has no app keys there (server/index.mjs). Name it; send nothing more.
            if (status == 501 && path == DiscordDesktopPath) return new ApiResult(ApiOutcome.Unavailable, status, json,
                ShellErrors.DiscordNotSetUp(server)) { Problem = ApiProblem.DiscordNotSetUp };
            // 400 from the code exchange: a wrong, used or expired one-time code. The server wrote nothing.
            if (status == 400 && path == DiscordDesktopPath) return new ApiResult(ApiOutcome.Refused, status, json,
                ShellErrors.DiscordBadCode) { Problem = ApiProblem.DiscordBadCode };
            if (status == 429) return new ApiResult(ApiOutcome.Refused, status, json,
                error ?? "Too many new guests from this address today. Use a token instead.");
            if (status >= 500) return new ApiResult(ApiOutcome.Unavailable, status, json,
                error ?? $"{targetCap} had a temporary problem (HTTP {status}). Try again shortly.") { Problem = ApiProblem.ServerError };
            if (json == null && status < 400) return new ApiResult(ApiOutcome.Unavailable, status, null,
                $"{targetCap} sent an unexpected reply for {route} (HTTP {status}).");
            return new ApiResult(ApiOutcome.Refused, status, json, error ?? $"{targetCap} refused that request (HTTP {status}).");
        }

        if (kind == RouteKind.Ledger)
        {
            string error = Str(json, "error");
            if (status == 200 && json != null) return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
            if (status is >= 300 and < 400)
                return new ApiResult(ApiOutcome.Unavailable, status, null, $"{targetCap} redirected the ledger route (HTTP {status}). Check the server address.");
            if (status == 404)
                return new ApiResult(ApiOutcome.Unavailable, status, null, $"{targetCap} does not have a ledger route (HTTP 404).");
            if (status >= 500) return new ApiResult(ApiOutcome.Unavailable, status, json,
                error ?? $"{targetCap} could not load the ledger right now (HTTP {status}). Try again shortly.");
            if (json == null || status < 400)
                return new ApiResult(ApiOutcome.Unavailable, status, null, $"{targetCap} sent an unexpected ledger reply (HTTP {status}).");
            return new ApiResult(ApiOutcome.Refused, status, json, error ?? $"The ledger refused that request (HTTP {status}).");
        }

        if (json == null)
        {
            string msg = status == 404 ? $"{targetCap} does not have the {route} route (HTTP 404)."
                : status is >= 300 and < 400 ? $"{targetCap} redirected {route} (HTTP {status}). Check the server address."
                : status >= 500 ? $"{targetCap} had a temporary problem (HTTP {status}). Try again shortly."
                : $"{targetCap} sent an unexpected reply for {route} (HTTP {status}).";
            return new ApiResult(ApiOutcome.Unavailable, status, null, msg);
        }
        string wireStatus = Str(json, "status");
        string message = Str(json, "message") ?? "";
        if (status == 200 && wireStatus == "Ok") return new ApiResult(ApiOutcome.Ok, status, json, message);
        if (wireStatus == "Unavailable" || status >= 500 || wireStatus == null)
        {
            string msg = message.Length > 0 ? message
                : wireStatus == null && status < 500 ? $"{targetCap} sent an unexpected reply for {route} (HTTP {status})."
                : $"{targetCap} could not complete that right now (HTTP {status}). Try again shortly.";
            return new ApiResult(ApiOutcome.Unavailable, status, json, msg);
        }
        // "Refused" and any other rules answer (e.g. "NoGuild") are the server saying no.
        return new ApiResult(ApiOutcome.Refused, status, json, message.Length > 0 ? message : wireStatus);
    }

    /// <summary>True when a reply body is an HTML page rather than JSON.</summary>
    public static bool LooksLikePage(string text)
    {
        string t = (text ?? "").TrimStart();
        return t.StartsWith("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase) ||
            t.StartsWith("<html", StringComparison.OrdinalIgnoreCase) ||
            t.StartsWith("<head", StringComparison.OrdinalIgnoreCase);
    }

    public static string Str(JsonObject o, string key) =>
        o?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    public static long Long(JsonObject o, string key, long fallback = 0) =>
        o?[key] is JsonValue v && v.TryGetValue<long>(out var n) ? n : fallback;

    public void Dispose() => _http.Dispose();
}
