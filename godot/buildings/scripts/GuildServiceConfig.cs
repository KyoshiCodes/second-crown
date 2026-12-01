using System;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace SecondCrownBuildings;

/// <summary>
/// Which guild service the prototype uses: the in-process stub (<c>local</c>) or the HTTP adapter (<c>http</c>) at
/// <see cref="BaseUrl"/>. Decided once at start, first match wins:
/// <list type="number">
///   <item>launch flags: <c>-- --guild-url=http://localhost:8790</c> (HTTP), <c>-- --guild-local</c> (stub),
///         <c>-- --guild-no-fallback</c> (stay on HTTP and keep retrying when the server is down)</item>
///   <item>environment: <c>SC_GUILD_URL=http://localhost:8790</c> (HTTP)</item>
///   <item>the file <c>user://guild_service.json</c>, written by Staff ▸ Server:
///         <c>{ "mode": "http", "baseUrl": "http://localhost:8790", "fallbackToLocal": true, "timeoutMs": 5000 }</c></item>
///   <item>default: the local stub</item>
/// </list>
/// Board batch checks ignore all of this and keep their in-memory stub.
/// </summary>
public sealed class GuildServiceConfig
{
    public const string FilePath = "user://guild_service.json";
    public const string EnvUrl = "SC_GUILD_URL";
    public const string DefaultUrl = "http://localhost:8790";
    public const string OracleUrl = "http://129.153.17.72:8787";
    public const int DefaultTimeoutMs = 5000;

    /// <summary>True = HTTP adapter, false = in-process stub.</summary>
    public bool Http { get; set; }
    public string BaseUrl { get; set; } = DefaultUrl;
    /// <summary>When the server cannot be reached at start, play on the local stub for the rest of the session.</summary>
    public bool FallbackToLocal { get; set; } = true;
    public int TimeoutMs { get; set; } = DefaultTimeoutMs;
    /// <summary>Where the choice came from ("launch flag", "SC_GUILD_URL", "guild_service.json", "default").</summary>
    public string Source { get; private set; } = "default";

    public string InvalidUrlSource { get; set; }

    /// <summary>A usable base URL (absolute http / https), trimmed of a trailing slash; null when not.</summary>
    public static string CleanUrl(string text)
    {
        text = (text ?? "").Trim();
        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            || uri.UserInfo.Length > 0 || text.Contains('?') || text.Contains('#'))
            return null;
        return uri.AbsoluteUri.TrimEnd('/');
    }

    /// <summary>Reads the launch flags, the environment and the file (in that order of priority).</summary>
    public static GuildServiceConfig Resolve(string[] args, string fileOnDisk)
    {
        var c = Load(fileOnDisk) ?? new GuildServiceConfig();
        string configuredUrl = Environment.GetEnvironmentVariable(EnvUrl);
        if (!string.IsNullOrWhiteSpace(configuredUrl)) c.ApplyUrl(configuredUrl, EnvUrl);
        string flag = args.FirstOrDefault(a => a.StartsWith("--guild-url=", StringComparison.Ordinal));
        if (flag != null) c.ApplyUrl(flag["--guild-url=".Length..], "launch flag");
        if (args.Contains("--guild-local"))
        {
            c.Http = false;
            c.Source = "launch flag";
            c.InvalidUrlSource = null;
        }
        if (args.Contains("--guild-no-fallback")) c.FallbackToLocal = false;
        return c;
    }

    private void ApplyUrl(string text, string source)
    {
        string url = CleanUrl(text);
        Http = url != null;
        BaseUrl = url ?? DefaultUrl;
        Source = source;
        InvalidUrlSource = Http ? null : source;
    }

    /// <summary>The file's settings, or null when there is no file or it cannot be read (then the defaults apply).</summary>
    public static GuildServiceConfig Load(string fileOnDisk)
    {
        try
        {
            if (!System.IO.File.Exists(fileOnDisk)) return null;
            var o = JsonNode.Parse(System.IO.File.ReadAllText(fileOnDisk))?.AsObject();
            if (o == null) return null;
            var c = new GuildServiceConfig
            {
                BaseUrl = CleanUrl(o["baseUrl"]?.GetValue<string>()) ?? DefaultUrl,
                FallbackToLocal = o["fallbackToLocal"]?.GetValue<bool>() ?? true,
                TimeoutMs = Math.Clamp(o["timeoutMs"]?.GetValue<int>() ?? DefaultTimeoutMs, 500, 60_000),
                Source = "guild_service.json",
            };
            if (o["mode"]?.GetValue<string>() == "http") c.ApplyUrl(o["baseUrl"]?.GetValue<string>(), c.Source);
            return c;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or FormatException)
        {
            Godot.GD.PushWarning($"{FilePath} not read: {e.Message}. Using the defaults.");
            return null;
        }
    }

    /// <summary>Writes the file. False when it could not.</summary>
    public bool Save(string fileOnDisk)
    {
        try
        {
            var o = new JsonObject
            {
                ["mode"] = Http ? "http" : "local",
                ["baseUrl"] = BaseUrl,
                ["fallbackToLocal"] = FallbackToLocal,
                ["timeoutMs"] = TimeoutMs,
            };
            string dir = System.IO.Path.GetDirectoryName(fileOnDisk);
            if (!string.IsNullOrEmpty(dir)) System.IO.Directory.CreateDirectory(dir);
            System.IO.File.WriteAllText(fileOnDisk, o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            Source = "guild_service.json";
            return true;
        }
        catch (Exception e) when (e is System.IO.IOException or UnauthorizedAccessException)
        {
            Godot.GD.PushWarning($"{FilePath} not saved: {e.Message}");
            return false;
        }
    }
}
