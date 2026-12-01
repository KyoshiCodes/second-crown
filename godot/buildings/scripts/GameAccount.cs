using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

namespace SecondCrownBuildings;

/// <summary>
/// The game login token for one server (Oracle / Node <c>server/index.mjs</c>): the same token the web client keeps
/// after Guest or Discord sign-in. Stored on its own in <c>user://game_session.json</c> (never in player.json, never in
/// a board save, never in <see cref="PlayerIdentity.ToWire"/>):
/// <code>{ "version": 1, "baseUrl": "http://129.153.17.72:8787", "token": "…", "accountId": "guest_…", "name": "Aster", "kind": "guest" }</code>
/// A session belongs to one <see cref="BaseUrl"/>: it is only sent to that server, so a local stub or another server never
/// sees it. The prototype trusts nothing here; the server checks the token on every guild and raid request.
/// </summary>
public sealed record GameSession(string BaseUrl, string Token, string AccountId, string Name, string Kind)
{
    public const string FilePath = "user://game_session.json";
    public const int Version = 1;
    public const int MaxToken = 256;

    /// <summary>The token is for the server at <paramref name="baseUrl"/>.</summary>
    public bool For(string baseUrl) => string.Equals(BaseUrl, GuildServiceConfig.CleanUrl(baseUrl), StringComparison.Ordinal);

    /// <summary>"guest", "discord" or "token" for a label.</summary>
    public string KindLabel => Kind switch { "discord" => "Discord", "guest" => "guest", _ => "token" };

    /// <summary>A pasted token is usable: printable ASCII with no spaces, not too long.</summary>
    public static string CleanToken(string text)
    {
        text = (text ?? "").Trim();
        if (text.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) text = text[7..].Trim();
        if (text.Length == 0 || text.Length > MaxToken) return null;
        foreach (char c in text) if (c <= ' ' || c > '~') return null;
        return text;
    }

    public static GameSession Load(string fileOnDisk)
    {
        try
        {
            if (!System.IO.File.Exists(fileOnDisk)) return null;
            var o = JsonNode.Parse(System.IO.File.ReadAllText(fileOnDisk))?.AsObject();
            if (o?["version"]?.GetValue<int>() != Version) return null;
            string url = GuildServiceConfig.CleanUrl(o["baseUrl"]?.GetValue<string>());
            string token = CleanToken(o["token"]?.GetValue<string>());
            string id = o["accountId"]?.GetValue<string>() ?? "";
            if (url == null || token == null || id.Length == 0 || id.Length > 64) return null;
            return new GameSession(url, token, id, o["name"]?.GetValue<string>() ?? "", o["kind"]?.GetValue<string>() ?? "token");
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            Godot.GD.PushWarning($"{FilePath} not read: {e.Message}. Signed out of the game server.");
            return null;
        }
    }

    public bool Save(string fileOnDisk)
    {
        string tmp = $"{fileOnDisk}.{Guid.NewGuid():N}.tmp";
        try
        {
            var o = new JsonObject
            {
                ["version"] = Version,
                ["baseUrl"] = BaseUrl,
                ["token"] = Token,
                ["accountId"] = AccountId,
                ["name"] = Name,
                ["kind"] = Kind,
            };
            string dir = System.IO.Path.GetDirectoryName(fileOnDisk);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(tmp, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            System.IO.File.Move(tmp, fileOnDisk, overwrite: true);
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            Godot.GD.PushWarning($"{FilePath} not saved: {e.Message}");
            return false;
        }
        finally
        {
            if (System.IO.File.Exists(tmp)) Delete(tmp);
        }
    }

    public static bool Delete(string fileOnDisk)
    {
        try
        {
            if (System.IO.File.Exists(fileOnDisk)) System.IO.File.Delete(fileOnDisk);
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            Godot.GD.PushWarning($"{FilePath} not removed: {e.Message}");
            return false;
        }
    }
}

/// <summary>What a sign-in call gave: a session, or why not (<see cref="Refused"/> = the server said 401).</summary>
public sealed record GameSignIn(GameSession Session, string Error, bool Refused = false);

/// <summary>
/// The two server calls the prototype uses to get a token. Both reuse the web client's existing routes:
/// <list type="bullet">
///   <item><c>POST {base}/guest?name=…</c> → <c>{ id, token, name }</c>: a new guest account (rate-limited per address)</item>
///   <item><c>GET {base}/me</c> with <c>Authorization: Bearer &lt;token&gt;</c> → <c>{ id, name, kind }</c>: checks a token
///         you already have (pasted from the web client) and names its account; 401 when the server does not know it</item>
/// </list>
/// </summary>
public static class GameAccountClient
{
    private static HttpClient Client(int timeoutMs)
    {
        var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
        {
            Timeout = TimeSpan.FromMilliseconds(Math.Clamp(timeoutMs, 500, 60_000)),
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("SecondCrownPrototype/0.3");
        return http;
    }

    /// <summary>New guest account on the server; its token becomes the session.</summary>
    public static async Task<GameSignIn> Guest(string baseUrl, string name, int timeoutMs = GuildServiceConfig.DefaultTimeoutMs)
    {
        string url = GuildServiceConfig.CleanUrl(baseUrl);
        if (url == null) return new GameSignIn(null, "The server URL is not valid.");
        try
        {
            using var http = Client(timeoutMs);
            using var response = await http.PostAsync($"{url}/guest?name={Uri.EscapeDataString(name ?? "Guest")}", null).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            int status = (int)response.StatusCode;
            if (status == 429) return new GameSignIn(null, "Too many guest accounts from this address today. Paste an existing token instead.");
            if (status != 200) return new GameSignIn(null, $"The server answered HTTP {status} to guest sign-in.");
            var o = JsonNode.Parse(body)?.AsObject();
            string token = GameSession.CleanToken(o?["token"]?.GetValue<string>());
            string id = o?["id"]?.GetValue<string>() ?? "";
            if (token == null || id.Length is 0 or > 64) return new GameSignIn(null, "The server's guest reply could not be read.");
            return new GameSignIn(new GameSession(url, token, id, o["name"]?.GetValue<string>() ?? name ?? "", "guest"), null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or FormatException)
        {
            return new GameSignIn(null, Reason(url, e));
        }
    }

    /// <summary>Checks a token with GET /me. A good token becomes the session; 401 is <see cref="GameSignIn.Refused"/>.</summary>
    public static async Task<GameSignIn> Me(string baseUrl, string token, int timeoutMs = GuildServiceConfig.DefaultTimeoutMs)
    {
        string url = GuildServiceConfig.CleanUrl(baseUrl);
        token = GameSession.CleanToken(token);
        if (url == null) return new GameSignIn(null, "The server URL is not valid.");
        if (token == null) return new GameSignIn(null, "Paste the token as one line with no spaces.");
        try
        {
            using var http = Client(timeoutMs);
            using var request = new HttpRequestMessage(HttpMethod.Get, $"{url}/me");
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.SendAsync(request).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            int status = (int)response.StatusCode;
            if (status == 401) return new GameSignIn(null, "The server does not know this token. Sign in again.", Refused: true);
            if (status != 200) return new GameSignIn(null, $"The server answered HTTP {status} to the token check.");
            var o = JsonNode.Parse(body)?.AsObject();
            string id = o?["id"]?.GetValue<string>() ?? "";
            if (id.Length is 0 or > 64) return new GameSignIn(null, "The server's account reply could not be read.");
            return new GameSignIn(new GameSession(url, token, id, o["name"]?.GetValue<string>() ?? "", o["kind"]?.GetValue<string>() ?? "token"), null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or JsonException or InvalidOperationException or FormatException)
        {
            return new GameSignIn(null, Reason(url, e));
        }
    }

    private static string Reason(string url, Exception e) => e switch
    {
        TaskCanceledException => $"No reply from {url} in time.",
        HttpRequestException => $"Cannot reach {url}.",
        _ => $"The reply from {url} could not be read.",
    };
}
