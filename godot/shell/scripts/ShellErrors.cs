namespace SecondCrownShell;

/// <summary>
/// The shell's friendly wording for the common failure paths: a bad server address, a server that cannot be reached,
/// a timeout, a refused or expired token, a sign-in ended elsewhere, Discord not set up on that server and a wrong Discord code. Each message says what
/// happened in one short sentence and what to do next. <see cref="Title"/> picks the heading above it on the
/// sign-in and welcome screens. Wording only: nothing here sends a request, retries or touches a token.
/// </summary>
public static class ShellErrors
{
    public const string BadAddress =
        "That doesn't look like a server address. Try " + ShellServer.LocalUrl + ", or pick Local or Live.";

    public const string DiscordBadCode =
        "That code didn't work. Codes work once and expire quickly — press Sign in with Discord to get a new one.";

    public const string NoToken = "Paste a game token first, or play as a guest.";

    public const string NoCode = "Type the code from the Discord page first, or press Sign in with Discord.";

    /// <summary>No connection at all. Local servers get the start command; others get a connection hint.</summary>
    public static string Unreachable(string url) => ShellServer.IsLocal(url)
        ? $"Can't reach {ShellServer.Describe(url)}. Start it with node server/index.mjs, or pick Live."
        : $"Can't reach {ShellServer.Describe(url)}. Check your internet connection and try again.";

    public static string Timeout(string url, int timeoutMs) =>
        $"{ShellServer.DescribeStart(url)} took longer than {timeoutMs / 1000} s to answer. It may be busy or restarting — try again in a moment.";

    public static string TokenRejected(string url) =>
        $"{ShellServer.DescribeStart(url)} didn't accept that token. Copy a fresh game token from that server, or play as a guest.";

    /// <summary>The server answered 501: it runs, but has no Discord app keys.</summary>
    public static string DiscordNotSetUp(string url) => ShellServer.IsLive(url)
        ? "Discord sign-in is switched off on the live server right now. Paste a game token, or play as a guest."
        : $"Discord sign-in isn't set up on {ShellServer.Describe(url)}. Pick Live, paste a game token, or play as a guest.";

    /// <summary>An older server without the desktop Discord route (404 or the web game's page).</summary>
    public static string DiscordNotSupported(string url) =>
        $"{ShellServer.DescribeStart(url)} doesn't support desktop Discord sign-in yet. Paste a game token, or play as a guest.";

    /// <summary>A pasted token the server knows but that expired (unused for too long).</summary>
    public static string TokenExpired(string url) =>
        $"That token has expired on {ShellServer.Describe(url)}. Sign in with Discord, copy a fresh game token, or play as a guest.";

    /// <summary>How long an unused sign-in lasts on the server (server/session.mjs, TOKEN_TTL_MS), for messages.</summary>
    public const string SessionLifetime = "Sign-ins end after 30 days without use.";

    /// <summary>Signed out because the server refused the token in use (a 401 after sign-in). <paramref name="reason"/>
    /// is the server's: "expired" (unused too long), "unknown" (signed out, or replaced by a newer sign-in on this or
    /// another device), or null from an older server that does not say.</summary>
    public static string SessionEnded(string url, string reason) => reason switch
    {
        "expired" => $"Your sign-in has expired on {ShellServer.Describe(url)}. {SessionLifetime} Sign in again to continue.",
        "unknown" => $"Your sign-in on {ShellServer.Describe(url)} has ended: it was signed out, or you signed in again on another device or in the web game. Sign in again to continue.",
        _ => $"Your sign-in has expired on {ShellServer.Describe(url)}. Sign in again to continue.",
    };

    /// <summary>Signed out because the saved token stopped working when the shell started.</summary>
    public static string SavedSignInExpired(string url, string reason = null) => reason switch
    {
        "expired" => $"Your saved sign-in has expired on {ShellServer.Describe(url)}. {SessionLifetime} Sign in again to continue.",
        "unknown" => $"Your saved sign-in on {ShellServer.Describe(url)} has ended: it was signed out, or you signed in again on another device or in the web game. Sign in again to continue.",
        _ => $"Your saved sign-in has expired on {ShellServer.Describe(url)}. Sign in again to continue.",
    };

    /// <summary>Sign out cleared this device, but the server did not confirm it ended the token (offline, or an older
    /// server without POST /auth/logout).</summary>
    public static string LogoutNotConfirmed(string url) =>
        $"Signed out on this device. {ShellServer.DescribeStart(url)} did not confirm the sign-in was ended, so a copy of the old token may keep working until it expires.";

    /// <summary>The heading above an error on the sign-in or welcome screen.</summary>
    public static string Title(ApiOutcome outcome, ApiProblem problem = ApiProblem.None) => problem switch
    {
        ApiProblem.BadAddress => "Check the server address",
        ApiProblem.Unreachable => "Can't reach the server",
        ApiProblem.Timeout => "Server is slow to answer",
        ApiProblem.TokenRejected => "Token not accepted",
        ApiProblem.DiscordNotSetUp => "Discord isn't available here",
        ApiProblem.DiscordBadCode => "Code didn't work",
        ApiProblem.ServerError => "Server had a problem",
        ApiProblem.NotGameServer => "Not a Second Crown reply",
        _ => outcome switch
        {
            ApiOutcome.SignIn => "Please sign in again",
            ApiOutcome.Unavailable => "Server unavailable",
            _ => "Not signed in",
        },
    };
}
