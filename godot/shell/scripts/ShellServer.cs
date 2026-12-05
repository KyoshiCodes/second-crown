using System;

namespace SecondCrownShell;

/// <summary>
/// Which Second Crown server the shell talks to, and where that choice came from. First match wins:
///   1. launch flag      <c>-- --server=URL</c>  (also <c>--server=live</c> / <c>--server=local</c>)
///   2. environment      <c>SC_SHELL_SERVER=URL</c> (same shorthands)
///   3. saved session    the address last used to sign in, in <c>user://shell_session.json</c>
///   4. default          <see cref="LocalUrl"/>, a local <c>node server/index.mjs</c>
/// The live Oracle playtest server is <see cref="LiveUrl"/>. The sign-in screen also has Local / Live buttons that fill
/// the address field. The address is only a setting: it never changes what the shell accepts as a confirmed reply.
/// Players never see the live server's raw address: labels, hints, tooltips and error text call it "Live (Oracle)" or
/// "the live server", and its address field shows <c>live</c> (<see cref="FieldText"/>). Settings → Developer info
/// is the one place that shows it.
/// </summary>
public static class ShellServer
{
    public const string LocalUrl = "http://localhost:8787";
    public const string LiveUrl = "http://129.153.17.72:8787";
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
        return ShellApi.Normalize(v);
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
    public static bool IsLive(string url) => ShellApi.Normalize(url) == ShellApi.Normalize(LiveUrl);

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
