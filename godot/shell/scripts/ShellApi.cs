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

public sealed record ApiResult(ApiOutcome Outcome, int Http, JsonObject Body, string Message)
{
    public bool IsOk => Outcome == ApiOutcome.Ok;
    /// <summary>The server's own clock from the reply's HTTP <c>Date</c> header (Unix ms, 0 = none).</summary>
    public long ServerDateMs { get; init; }
}

/// <summary>How a route answers: account routes (/me, /guest), wire routes (/api/*) or the practice ledger (/auction).</summary>
internal enum RouteKind { Account, Wire, Ledger }

/// <summary>
/// The shell's only network code. It speaks the routes the Node server (server/index.mjs) already has:
///   POST /guest?name=…      → { id, token, name }      a new guest account and its token
///   GET  /me  (Bearer)      → { id, name, kind, … }     verifies the account for a login token
///   POST /api/research/fetch|start|claim  (Bearer)  { "wire": 1, "tech": "…" }  → ResearchWire
///   GET  /auction (Bearer)  → { mode: "practice", userId, account, listings }   the practice ledger, read-only
/// Every API call carries the login token as <c>Authorization: Bearer</c>; the token decides identity, so no body
/// names an account. No request carries a time: server replies stamp their own.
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

    public Task<ApiResult> Guest(string name) =>
        Send(HttpMethod.Post, "/guest?name=" + Uri.EscapeDataString(name), "", null, RouteKind.Account);

    /// <summary>GET /auction with the login token: the server's practice ledger for this account. Read-only (a GET
    /// never writes there). The server answers 403 for accounts that did not sign in with Discord.</summary>
    public Task<ApiResult> Ledger() => Send(HttpMethod.Get, "/auction", null, Token, RouteKind.Ledger);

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
            return new ApiResult(ApiOutcome.Unavailable, 0, null, "Enter a valid Second Crown server address.");
        int status;
        string text;
        long date = 0;
        try
        {
            using var msg = new HttpRequestMessage(method, server + path);
            if (body != null) msg.Content = new StringContent(body, Encoding.UTF8, "application/json");
            if (!string.IsNullOrEmpty(token)) msg.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            RequestsStarted++;
            using var res = await _http.SendAsync(msg).ConfigureAwait(false);
            status = (int)res.StatusCode;
            if (res.Headers.Date is DateTimeOffset when) date = when.ToUnixTimeMilliseconds();
            text = await res.Content.ReadAsStringAsync().ConfigureAwait(false);
        }
        catch (TaskCanceledException)
        {
            return new ApiResult(ApiOutcome.Unavailable, 0, null,
                $"No reply from {server} within {TimeoutMs / 1000} s. The server may be down or busy.");
        }
        catch (Exception)
        {
            return new ApiResult(ApiOutcome.Unavailable, 0, null,
                $"Cannot reach {server}. Check the address, or try again when the server is back.");
        }

        JsonObject json = null;
        try { json = JsonNode.Parse(text) as JsonObject; } catch { /* not JSON */ }

        // The live server answers unknown paths with the web game's page (HTTP 200 HTML). Name that instead of a
        // generic "unreadable reply", so a wrong address or an older server is easy to spot. Nothing is confirmed.
        if (json == null && LooksLikePage(text) && status != 401)
            return new ApiResult(ApiOutcome.Unavailable, status, null,
                $"{server} answered {path.Split('?')[0]} with a web page, not a game reply. Check the address " +
                "(leave /api off), or the server may be running an older version without this route.");

        if (status == 401)
            return new ApiResult(ApiOutcome.SignIn, status, json, account
                ? "That token was refused. Copy a fresh game token, or play as a guest."
                : "The server no longer accepts your token. Sign in again.");

        if (account)
        {
            string error = Str(json, "error");
            if (status == 200)
            {
                if (!string.IsNullOrWhiteSpace(Str(json, "id")) &&
                    (path == "/me" || !string.IsNullOrWhiteSpace(Str(json, "token"))))
                    return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
                return new ApiResult(ApiOutcome.Unavailable, status, null, "The server did not confirm an account. Check the server address and try again.");
            }
            if (status == 404) return new ApiResult(ApiOutcome.Unavailable, status, json,
                $"{server} has no {path.Split('?')[0]} route. Is this the Second Crown server?");
            if (status == 429) return new ApiResult(ApiOutcome.Refused, status, json,
                error ?? "Too many new guests from this address today. Use a token instead.");
            if (status >= 500) return new ApiResult(ApiOutcome.Unavailable, status, json,
                error ?? $"The server had a problem (HTTP {status}). Try again shortly.");
            return new ApiResult(ApiOutcome.Refused, status, json, error ?? $"The server refused that (HTTP {status}).");
        }

        if (kind == RouteKind.Ledger)
        {
            string error = Str(json, "error");
            if (status == 200 && json != null) return new ApiResult(ApiOutcome.Ok, status, json, "") { ServerDateMs = date };
            if (status == 404)
                return new ApiResult(ApiOutcome.Unavailable, status, null, $"{server} has no ledger route (HTTP {status}).");
            if (status >= 500) return new ApiResult(ApiOutcome.Unavailable, status, json,
                error ?? $"The ledger could not answer (HTTP {status}).");
            if (json == null || status < 400)
                return new ApiResult(ApiOutcome.Unavailable, status, null, $"The ledger reply could not be read (HTTP {status}).");
            return new ApiResult(ApiOutcome.Refused, status, json, error ?? $"The ledger refused that (HTTP {status}).");
        }

        if (json == null)
            return new ApiResult(ApiOutcome.Unavailable, status, null,
                status == 404 ? $"{server} has no {path} route (HTTP 404)." : $"Unreadable reply (HTTP {status}).");
        string wireStatus = Str(json, "status");
        string message = Str(json, "message") ?? "";
        if (status == 200 && wireStatus == "Ok") return new ApiResult(ApiOutcome.Ok, status, json, message);
        if (wireStatus == "Unavailable" || status >= 500 || wireStatus == null)
            return new ApiResult(ApiOutcome.Unavailable, status, json,
                message.Length > 0 ? message : $"The server could not answer (HTTP {status}).");
        // "Refused" and any other rules answer (e.g. "NoGuild") are the server saying no.
        return new ApiResult(ApiOutcome.Refused, status, json, message.Length > 0 ? message : wireStatus);
    }

    /// <summary>True when a reply body is an HTML page rather than JSON.</summary>
    public static bool LooksLikePage(string text)
    {
        string t = (text ?? "").TrimStart();
        return t.StartsWith("<!DOCTYPE html", StringComparison.OrdinalIgnoreCase) ||
            t.StartsWith("<html", StringComparison.OrdinalIgnoreCase);
    }

    public static string Str(JsonObject o, string key) =>
        o?[key] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    public static long Long(JsonObject o, string key, long fallback = 0) =>
        o?[key] is JsonValue v && v.TryGetValue<long>(out var n) ? n : fallback;

    public void Dispose() => _http.Dispose();
}
