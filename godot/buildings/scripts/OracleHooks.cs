namespace SecondCrownBuildings;

/// <summary>
/// Where the Oracle server (http://129.153.17.72:8787, process sc-cloud) will plug into the Godot prototype later.
/// Prototype only: there are no network calls. <see cref="OfflineOracle"/> answers every question with "no answer",
/// and <see cref="Main"/> falls back to local behaviour (local clock, unverified Discord, the player.json staff flag).
///
/// Rules for whoever fills this in:
///   - The server is the authority for shared time, Discord verification and staff status. A client value (including
///     player.json "staff": true) is a testing convenience and must never unlock anything on the server.
///   - Calls must not block the frame. Make them async (HttpRequest node or System.Net.Http) and hand results back on
///     the main thread (CallDeferred) before touching nodes.
///   - Solo play stays local (INVARIANTS 17). Do not copy game rules into the server; shared holds go through
///     packages/sim on the server (ADR-011).
/// </summary>
public interface IOracleServer
{
    /// <summary>True once a server session is open. Always false in the prototype.</summary>
    bool Connected { get; }

    /// <summary>
    /// Shared time. Later: GET the hold's clock and return a <see cref="SharedClock.ToWire"/>-shaped snapshot
    /// ({version, day, time}) for <c>Main.ApplySharedTime</c>. Returns null when there is no server answer.
    /// </summary>
    Godot.Collections.Dictionary RequestSharedTime();

    /// <summary>
    /// Starts the Discord link. Later: ask the server for a Discord OAuth URL (server holds the client secret), open it
    /// with OS.ShellOpen, and wait for the server to report the linked account. Returns the URL, or null when offline.
    /// </summary>
    string BeginDiscordLink(PlayerIdentity player);

    /// <summary>
    /// Verifies the stored Discord link. Later: the server checks the OAuth token for <see cref="PlayerIdentity.DiscordId"/>
    /// and answers with the confirmed account id (then <see cref="PlayerIdentity.SetDiscordFromServer"/>). Returns
    /// null when there is no server answer; the link stays pending.
    /// </summary>
    string VerifyDiscord(PlayerIdentity player);

    /// <summary>
    /// Staff status. Later: the server looks up the verified Discord account in its staff list. Returns null when there
    /// is no server answer, and only then does the prototype use the local player.json flag.
    /// </summary>
    bool? CheckStaff(PlayerIdentity player);

    /// <summary>Presence. Later: send <c>Main.PresenceWire()</c> when the marker moves. Does nothing offline.</summary>
    void SendPresence(Godot.Collections.Dictionary presence);
}

/// <summary>The prototype's server: never connected, every method is an intentional no-op.</summary>
public sealed class OfflineOracle : IOracleServer
{
    public bool Connected => false;

    // TODO(oracle): fetch the hold clock from the server.
    public Godot.Collections.Dictionary RequestSharedTime() => null;

    // TODO(oracle): request a Discord OAuth URL from the server and open it.
    public string BeginDiscordLink(PlayerIdentity player) => null;

    // TODO(oracle): ask the server to confirm the Discord account.
    public string VerifyDiscord(PlayerIdentity player) => null;

    // TODO(oracle): ask the server whether this verified account is staff.
    public bool? CheckStaff(PlayerIdentity player) => null;

    // TODO(oracle): send presence to the shared hold.
    public void SendPresence(Godot.Collections.Dictionary presence) { }
}
