namespace SecondCrownShell;

/// <summary>
/// The multiplayer status line: which server the shell is signed in to, whether it is the live playtest server or a
/// local one, and the last reply that server confirmed. <see cref="Confirm"/> is called only after a reply passed the
/// same checks that let it replace a panel's view (a complete Ok reply for this account), so a pending, refused or
/// failed call never moves the line. The server address comes from <see cref="ShellSession.BaseUrl"/>, the setting
/// <see cref="ShellServer"/> resolves at start-up. Nothing here sends a request.
/// </summary>
public sealed class ServerLink
{
    /// <summary>The server address that sent the last confirmed reply ("" = none yet).</summary>
    public string Url { get; private set; } = "";
    /// <summary>The route of the last confirmed reply, e.g. "POST /api/research/fetch".</summary>
    public string Route { get; private set; } = "";
    /// <summary>The server's own time on the last confirmed reply (Unix ms, 0 = none yet).</summary>
    public long ConfirmedAtMs { get; private set; }
    /// <summary>How many confirmed replies this session has seen.</summary>
    public int Confirmed { get; private set; }

    public bool HasReply => Confirmed > 0;

    /// <summary>Records a confirmed reply. Ignored for a blank address or a missing server time.</summary>
    public bool Confirm(string url, string route, long serverMs)
    {
        if (string.IsNullOrWhiteSpace(url) || serverMs <= 0) return false;
        Url = ShellApi.Normalize(url);
        Route = route ?? "";
        ConfirmedAtMs = serverMs;
        Confirmed++;
        return true;
    }

    /// <summary>"Live", "Local" or "Custom": the first word of the line.</summary>
    public static string Kind(string url) =>
        ShellServer.IsLive(url) ? "Live" : ShellServer.IsLocal(url) ? "Local" : "Custom";

    /// <summary>The one-line status. Before any confirmed reply it names the signed-in server and says it is waiting.</summary>
    public string Line(string signedInUrl)
    {
        string url = HasReply ? Url : ShellApi.Normalize(signedInUrl);
        string who = ShellServer.IsLive(url) ? "Live server (Oracle)" : ShellServer.IsLocal(url) ? "Local server (this PC)" : "Custom server";
        return HasReply
            ? $"{who} · {url} · last confirmed reply {ShellTheme.Clock(ConfirmedAtMs)}"
            : $"{who} · {url} · waiting for the first confirmed reply";
    }

    /// <summary>What the line means for other players, in plain words.</summary>
    public static string Meaning(string url) =>
        ShellServer.IsLive(url) ? "Shared playtest server: the web game and other players use this same server and account."
        : ShellServer.IsLocal(url) ? "A test server on this PC: nobody else can see it. Log out and pick Live to play on the shared server."
        : "Not the live playtest server. Log out and pick Live to play on the shared server.";
}
