using System.Text.Json.Nodes;

namespace SecondCrownShell;

/// <summary>
/// The shared hold presence line: how many other signed-in players are looking at the shared hold right now, from
/// read-only <c>GET /hold/presence</c> (sent with the login token). The server answers <c>{ "others": N,
/// "windowSeconds": 60 }</c>: N counts other accounts that asked within the window, never the caller. It keeps that
/// table in memory only and changes no save, board or guild data.
///   · not signed in → <see cref="SignedOut"/> (the shell shows the prompt instead of a count)
///   · a dated reply with a whole-number <c>others</c> ≥ 0 → "Hold presence: You are alone" / "Hold presence: N other players here"
///   · a dated reply without a readable count (or a server that answers 404 / a web page) → "Hold presence: Not available from the server yet"
/// Undated replies, outages, 401 and 5xx never move it: the last confirmed line stays.
/// </summary>
public sealed class HoldPresenceView
{
    public const string Prefix = "Hold presence: ";
    public const string SignedOut = "Sign in to see who else is here";
    public const string NotChecked = Prefix + "not checked yet";
    public const string NotAvailable = Prefix + "Not available from the server yet";
    public const string Alone = Prefix + "You are alone";

    /// <summary>Server time (HTTP Date) of the last confirmed presence read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>True when the last confirmed reply carried a readable count.</summary>
    public bool Known { get; private set; }
    /// <summary>Other signed-in players the server saw in its window (-1 = not known).</summary>
    public int Others { get; private set; } = -1;
    /// <summary>The server's window in seconds (0 = not sent).</summary>
    public int WindowSeconds { get; private set; }

    /// <summary>Replaces the view only for a dated server reply: a count (Ok) or a server without the route
    /// (Refused, HTTP 404 or 200 page). Anything else keeps the last confirmed line.</summary>
    public bool Apply(ApiResult result)
    {
        if (result == null || result.ServerDateMs <= 0) return false;
        bool missingRoute = result.Outcome == ApiOutcome.Refused && result.Http is 404 or 200;
        if (!result.IsOk && !missingRoute) return false;
        ConfirmedAtMs = result.ServerDateMs;
        Known = false;
        Others = -1;
        WindowSeconds = 0;
        if (result.IsOk) Read(result.Body);
        return true;
    }

    private void Read(JsonObject body)
    {
        long others = ShellApi.Long(body, "others", -1);
        if (others < 0 || others > int.MaxValue) return;
        Known = true;
        Others = (int)others;
        long window = ShellApi.Long(body, "windowSeconds", 0);
        WindowSeconds = window is > 0 and <= 86_400 ? (int)window : 0;
    }

    /// <summary>The one-line shared hold presence, as Map and Home's multiplayer tooltip show it.</summary>
    public string Line(bool signedIn) =>
        !signedIn ? SignedOut
        : !HasView ? NotChecked
        : !Known ? NotAvailable
        : Others == 0 ? Alone
        : $"{Prefix}{Others} other {(Others == 1 ? "player" : "players")} here";
}
