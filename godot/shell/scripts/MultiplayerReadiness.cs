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
        "What this build already supports for multiplayer and what still waits on a server update. Hover any row for details; this fixed list does not change with server replies.";

    /// <summary>One checklist row. <see cref="Ready"/> is false when the shell waits for a server change.</summary>
    public readonly record struct Item(string Id, string Title, bool Ready, string Detail)
    {
        public string Status => Ready ? ReadyText : NeedsServerText;
    }

    public static readonly Item[] Items =
    {
        new("server", "Server URL switching", true,
            "Switch between Local, Live (Oracle), or a Custom server on sign-in (or --server=live / local). Saved tokens stay scoped to one server."),
        new("identity", "Login token identity", true,
            "Every request except guest creation authenticates with your login token (Authorization: Bearer). The token decides your account."),
        new("status", "Multiplayer status line", true,
            "Home's Multiplayer chip shows which server you are on and the last confirmed reply time, updating only after a confirmed reply."),
        new("board", "Board presence + count", true,
            "Map's Check board reads the live GET /board standings and matches your realm by your token-confirmed account id."),
        new("banner", "New client banner", true,
            "Welcoming banner on sign-in and Home with an Open old client button. Fixed text; sends no requests."),
        new("guild", "Guild presence indicator", true,
            "Reads your guild from GET /me (guild name, member and active counts, or Not in a guild) after a confirmed sign-in check. Read-only, decided by your login token."),
        new("roster", "Guild roster", true,
            "Guild's Load roster lists your guild's members (name, rank, online) from read-only GET /guild after the server confirms a reply. Decided by your login token; it settles nothing and marks nothing read."),
        new("discord", "Discord sign-in", true,
            "Sign in with Discord opens Discord in your browser; the page then shows a one-time code. Type it on sign-in and POST /auth/discord/desktop hands back your login token."),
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

    public static string Summary => ReadyCount == Items.Length
        ? $"All {Items.Length} ready"
        : $"{ReadyCount} of {Items.Length} ready · {Items.Length - ReadyCount} need a server change";
}
