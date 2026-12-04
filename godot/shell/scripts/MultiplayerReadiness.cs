namespace SecondCrownShell;

/// <summary>
/// The fixed multiplayer readiness checklist shown on Settings: which multiplayer pieces this shell build has wired,
/// and which still wait for a server change. It is a static view of the build. It never reads a server reply, never
/// sends a request and never changes game data. Identity stays with the login token (<c>Authorization: Bearer</c>);
/// the checklist itself checks nothing.
/// </summary>
public static class MultiplayerReadiness
{
    public const string ReadyText = "Ready";
    public const string NeedsServerText = "Needs server change";
    public const string Note =
        "What this build can already do for multiplayer. It is a fixed list: it does not change with server replies.";

    /// <summary>One checklist row. <see cref="Ready"/> is false when the shell waits for a server change.</summary>
    public readonly record struct Item(string Id, string Title, bool Ready, string Detail)
    {
        public string Status => Ready ? ReadyText : NeedsServerText;
    }

    public static readonly Item[] Items =
    {
        new("server", "Server URL switching", true,
            "Local, Live and Custom on the sign-in screen (or --server=live / local). A saved token stays scoped to one server."),
        new("identity", "Login token identity", true,
            "Every call except guest creation sends Authorization: Bearer. The token decides the account; no request names one."),
        new("status", "Multiplayer status line", true,
            "Home's Multiplayer chip names the server and the last confirmed reply. It moves only after a confirmed reply."),
        new("board", "Board presence + count", true,
            "Map's Check board reads the existing read-only GET /board and matches your row by the token-confirmed account id."),
        new("banner", "New client banner", true,
            "Fixed welcome text on sign-in and Home, with Open old client. No request, no server reply."),
        new("guild", "Guild presence indicator", false,
            "The shell already reads an optional guild key on GET /me. Today's server does not send one, so it shows Not available from the server yet."),
        new("roster", "Guild roster", false,
            "Needs a safe read-only guild route. POST /api/guild/fetch settles builds and marks notices read, so the shell does not call it."),
        new("discord", "Discord sign-in", false,
            "Needs a way for /auth/discord to hand a login token to the desktop client. Today Discord players copy a token from the web game."),
    };

    public static int ReadyCount
    {
        get
        {
            int n = 0;
            foreach (var i in Items) if (i.Ready) n++;
            return n;
        }
    }

    public static string Summary => $"{ReadyCount} of {Items.Length} ready · {Items.Length - ReadyCount} need a server change";
}
