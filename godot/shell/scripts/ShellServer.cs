using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Which Second Crown server the shell talks to, and where that choice came from. First match wins:
///   1. launch flag      <c>-- --server=URL</c>  (also <c>--server=live</c> / <c>--server=local</c>)
///   2. environment      <c>SC_SHELL_SERVER=URL</c> (same shorthands)
///   3. saved session    the address last used to sign in, in <c>user://shell_session.json</c>
///   4. default          <see cref="LocalUrl"/>, a local <c>node server/index.mjs</c>
/// The live Oracle playtest server is <see cref="LiveUrl"/>, read from the project setting
/// <c>second_crown/live_server_url</c> (<c>project.godot</c>, or an <c>override.cfg</c> beside the exported .exe): the
/// HTTPS address in front of the server (Caddy, docs/HTTPS.md), so a token never crosses the internet in plain HTTP.
/// Moving it to another domain is a settings change, not a code change. Older addresses of the same server
/// (<c>second_crown/live_server_aliases</c>, e.g. the plain-HTTP port) still count as Live, and a saved or typed one is
/// moved to <see cref="LiveUrl"/> (<see cref="Canonical"/>), so an existing sign-in carries over. The sign-in screen also has Local / Live buttons that fill
/// the address field. The address is only a setting: it never changes what the shell accepts as a confirmed reply.
/// Players never see the live server's raw address: labels, hints, tooltips and error text call it "Live (Oracle)" or
/// "the live server", and its address field shows <c>live</c> (<see cref="FieldText"/>). Settings → Developer info
/// is the one place that shows it.
/// </summary>
public static class ShellServer
{
    public const string LocalUrl = "http://localhost:8787";
    /// <summary>The project setting that names the live server (an http(s) address; https once it has a domain).</summary>
    public const string LiveSetting = "second_crown/live_server_url";

    /// <summary>The project setting listing older addresses of the live server (same accounts and tokens).</summary>
    public const string LiveAliasSetting = "second_crown/live_server_aliases";

    private static string _liveUrl;
    private static string[] _liveAliases;

    /// <summary>The normalized <see cref="LiveAliasSetting"/> addresses (http(s) only).</summary>
    public static string[] LiveAliases => _liveAliases ??= ReadAliasSetting();

    private static string[] ReadAliasSetting()
    {
        if (!ProjectSettings.HasSetting(LiveAliasSetting)) return Array.Empty<string>();
        var list = new System.Collections.Generic.List<string>();
        foreach (string raw in ProjectSettings.GetSetting(LiveAliasSetting).AsStringArray())
        {
            string url = ShellApi.Normalize(raw);
            if (ShellApi.IsValidBase(url)) list.Add(url);
        }
        return list.ToArray();
    }

    /// <summary>The address to use for <paramref name="url"/>: <see cref="LiveUrl"/> for an older live address, else the
    /// normalized address. Saved sessions and typed addresses go through this.</summary>
    public static string Canonical(string url)
    {
        string u = ShellApi.Normalize(url);
        return LiveUrl.Length > 0 && Array.IndexOf(LiveAliases, u) >= 0 ? LiveUrl : u;
    }

    /// <summary>The live server's address from <see cref="LiveSetting"/>, normalized; "" when the setting is missing or
    /// not an http(s) address (then Live is not offered as a working choice and nothing is live).</summary>
    public static string LiveUrl => _liveUrl ??= ReadLiveSetting();

    private static string ReadLiveSetting()
    {
        string raw = ProjectSettings.HasSetting(LiveSetting) ? ProjectSettings.GetSetting(LiveSetting).AsString() : "";
        string url = ShellApi.Normalize(raw);
        return ShellApi.IsValidBase(url) ? url : "";
    }
    public const string EnvVar = "SC_SHELL_SERVER";
    public const string FlagPrefix = "--server=";

    /// <summary>Turns "live" / "local" into their addresses; any other text is normalized as a URL.</summary>
    public static string Expand(string value)
    {
        string v = (value ?? "").Trim();
        if (v.Equals("live", StringComparison.OrdinalIgnoreCase) || v.Equals("oracle", StringComparison.OrdinalIgnoreCase))
            return LiveUrl;
        if (v.Equals("local", StringComparison.OrdinalIgnoreCase) || v.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            return LocalUrl;
        return Canonical(v);
    }

    /// <summary>Picks the start address. <paramref name="flag"/> is the text after <c>--server=</c> (or null),
    /// <paramref name="env"/> the value of <see cref="EnvVar"/> (or null/empty), <paramref name="saved"/> the session's
    /// saved address (or null when there is no session file). A blank or invalid flag or env value is skipped.</summary>
    public static (string Url, string Source) Resolve(string flag, string env, string saved)
    {
        if (Usable(flag, out var f)) return (f, "launch flag --server");
        if (Usable(env, out var e)) return (e, EnvVar);
        if (Usable(saved, out var s)) return (s, "saved sign-in");
        return (LocalUrl, "default");
    }

    /// <summary>True when <paramref name="url"/> normalizes to the live Oracle playtest server.</summary>
    public static bool IsLive(string url) => LiveUrl.Length > 0 && Canonical(url) == LiveUrl;

    /// <summary>True when <paramref name="url"/> uses https, so tokens and Discord codes are encrypted on the way.</summary>
    public static bool IsSecure(string url) =>
        Uri.TryCreate(ShellApi.Normalize(url), UriKind.Absolute, out var a) && a.Scheme == Uri.UriSchemeHttps;

    /// <summary>"Encrypted (https)" or "Not encrypted (http)": developer info for the address row in Settings.</summary>
    public static string Transport(string url) => IsSecure(url) ? "Encrypted (https)" : "Not encrypted (http)";

    /// <summary>True when <paramref name="url"/> normalizes to a loopback address on this PC.</summary>
    public static bool IsLocal(string url) =>
        Uri.TryCreate(ShellApi.Normalize(url), UriKind.Absolute, out var a) && a.IsLoopback;

    /// <summary>"Live (Oracle)", "Local" or "Custom", for badges and the address hint on the sign-in screen.</summary>
    public static string Label(string url)
    {
        if (IsLive(url)) return "Live (Oracle)";
        if (IsLocal(url)) return "Local";
        return "Custom";
    }

    /// <summary>"the live server", "the local server" or the custom URL, for short sentences.</summary>
    public static string ShortName(string url)
    {
        string u = ShellApi.Normalize(url);
        if (IsLive(u)) return "the live server";
        if (IsLocal(u)) return "the local server";
        return u.Length > 0 ? u : "the server";
    }

    /// <summary>"the live server", "the local server (http://…)" or the custom URL, for error bodies. The live
    /// server's address is never included.</summary>
    public static string Describe(string url)
    {
        string u = ShellApi.Normalize(url);
        if (IsLive(u)) return "the live server (Oracle)";
        if (IsLocal(u)) return $"the local server ({u})";
        return u.Length > 0 ? u : "the server";
    }

    /// <summary>Sentence-start variant of <see cref="Describe"/> without capitalizing a custom <c>http://</c> URL.</summary>
    public static string DescribeStart(string url)
    {
        string u = ShellApi.Normalize(url);
        if (IsLive(u)) return "The live server (Oracle)";
        if (IsLocal(u)) return $"The local server ({u})";
        return u.Length > 0 ? u : "The server";
    }

    /// <summary>What an address field shows for <paramref name="url"/>: <c>live</c> for the live server (so its raw
    /// address never appears on screen; <see cref="Expand"/> turns it back), otherwise the normalized address.</summary>
    public static string FieldText(string url) => IsLive(url) ? "live" : ShellApi.Normalize(url);

    public static bool IsUsable(string value) => Usable(value, out _);

    private static bool Usable(string value, out string url)
    {
        url = null;
        if (string.IsNullOrWhiteSpace(value)) return false;
        url = Expand(value);
        return ShellApi.IsValidBase(url);
    }
}
