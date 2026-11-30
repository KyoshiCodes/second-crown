using System;

namespace GameCore;

/// <summary>Who sets "now" on a <see cref="ServerClock"/>.</summary>
public enum TimeSource
{
    /// <summary>This machine's wall clock (plus any staff skip).</summary>
    Local,

    /// <summary>A server time sample was applied: now = local clock + the measured server offset.</summary>
    Server,
}

/// <summary>
/// A real-world countdown with absolute ends (Unix milliseconds). Pure: it never reads a clock; every question takes
/// "now" as an argument, so the same start and the same duration always give the same answer, on any machine and
/// after any reload. <see cref="None"/> (both ends 0) is "no timer running".
/// </summary>
public readonly record struct WallTimer(long StartUnixMs, long EndUnixMs)
{
    public static readonly WallTimer None = default;

    /// <summary>A timer that starts at <paramref name="nowUnixMs"/> and runs <paramref name="durationMs"/> (at least 1 ms).</summary>
    public static WallTimer Start(long nowUnixMs, long durationMs) => new(nowUnixMs, nowUnixMs + Math.Max(1, durationMs));

    /// <summary>True while a timer is set (finished or not); false for <see cref="None"/>.</summary>
    public bool Active => EndUnixMs > StartUnixMs;

    public long DurationMs => Active ? EndUnixMs - StartUnixMs : 0;

    /// <summary>Time left at <paramref name="nowUnixMs"/>, 0…<see cref="DurationMs"/> (a clock set back never adds time).</summary>
    public long LeftMs(long nowUnixMs) => Active ? Math.Clamp(EndUnixMs - nowUnixMs, 0, DurationMs) : 0;

    public bool Done(long nowUnixMs) => Active && nowUnixMs >= EndUnixMs;

    /// <summary>Progress 0…1000 for a bar.</summary>
    public int Permille(long nowUnixMs) => Active ? (int)((DurationMs - LeftMs(nowUnixMs)) * 1000 / DurationMs) : 0;

    /// <summary>The same timer moved by <paramref name="ms"/> (used when a clock was set back, so the time left is kept).</summary>
    public WallTimer Shift(long ms) => Active ? new(StartUnixMs + ms, EndUnixMs + ms) : this;

    /// <summary>"42s", "1m 05s", "2h 10m": time left rounded up to whole seconds, so it never reads 0s while running.</summary>
    public static string Countdown(long leftMs) => OfflineSummary.Duration(leftMs <= 0 ? 0 : leftMs + 999);
}

/// <summary>
/// The one "now" every timed thing in the prototype reads (hero ticks, expeditions, skill cooldowns, guild hall builds,
/// building-action cooldowns). Today it is a local stand-in for a server clock; later a real server replaces it by
/// calling <see cref="ApplyServerTime"/> with its own time — nothing else changes, because every timer already stores
/// absolute Unix-millisecond timestamps.
///
/// Pure: the clock is read through the delegate given to the constructor (the Godot shell passes the system clock; the
/// check program passes a fake). Rules:
///   · <see cref="Sample"/> once per frame. Every system then reads the same <see cref="NowUnixMs"/> for that frame,
///     so actions taken in one frame agree to the millisecond.
///   · Within a session time never runs backwards: if the source jumps back (a server correction, the OS clock set
///     back) "now" holds still until the source catches up.
///   · A manual clock (<see cref="ManualAt"/>) only moves when told to (<see cref="Skip"/>, <see cref="SetManual"/>):
///     batch checks use it so every countdown is exact.
/// </summary>
public sealed class ServerClock
{
    private readonly Func<long>? _read;
    private long _manualMs;
    private long _now;

    public TimeSource Source { get; private set; } = TimeSource.Local;

    /// <summary>Added to the source: the server offset after <see cref="ApplyServerTime"/>, plus any staff skip.</summary>
    public long OffsetMs { get; private set; }

    /// <summary>Round trip of the last server sample (ms; 0 before any).</summary>
    public long LastRoundTripMs { get; private set; }

    /// <summary>True for a clock that only moves when told to (batch checks).</summary>
    public bool Manual => _read == null;

    /// <summary>"Now" for this frame, in Unix milliseconds.</summary>
    public long NowUnixMs => _now;

    /// <param name="readLocalUnixMs">Reads this machine's wall clock in Unix milliseconds.</param>
    public ServerClock(Func<long> readLocalUnixMs)
    {
        _read = readLocalUnixMs ?? throw new ArgumentNullException(nameof(readLocalUnixMs));
        _now = _read();
    }

    private ServerClock(long startUnixMs)
    {
        _manualMs = startUnixMs;
        _now = startUnixMs;
    }

    /// <summary>A clock frozen at <paramref name="startUnixMs"/> until moved by hand.</summary>
    public static ServerClock ManualAt(long startUnixMs) => new(startUnixMs);

    /// <summary>Reads the source once (call at the start of each frame). Never goes backwards on a live clock.</summary>
    public long Sample()
    {
        long t = (_read?.Invoke() ?? _manualMs) + OffsetMs;
        if (!Manual && t < _now) t = _now;
        _now = t;
        return t;
    }

    /// <summary>Moves time forward by <paramref name="ms"/> (staff "skip" and batch checks). Negative values are ignored.</summary>
    public void Skip(long ms)
    {
        if (ms <= 0) return;
        long target = _now + ms;
        OffsetMs += ms;
        Sample();
        _now = Math.Max(_now, target);
    }

    /// <summary>Manual clocks only: sets "now" outright (may go back, to test a clock that was set back).</summary>
    public void SetManual(long unixMs)
    {
        if (!Manual) throw new InvalidOperationException("only a manual clock can be set");
        _manualMs = unixMs;
        OffsetMs = 0;
        _now = unixMs;
    }

    /// <summary>
    /// SERVER HOOK. Applies a server time sample: the server said <paramref name="serverUnixMs"/> for a request sent at
    /// local time <paramref name="sentLocalUnixMs"/> and answered at <paramref name="receivedLocalUnixMs"/>. The server
    /// is assumed to have read its clock halfway through the round trip. Replaces any staff skip.
    /// </summary>
    public void ApplyServerTime(long serverUnixMs, long sentLocalUnixMs, long receivedLocalUnixMs)
    {
        long rtt = Math.Max(0, receivedLocalUnixMs - sentLocalUnixMs);
        long localAtServerRead = sentLocalUnixMs + rtt / 2;
        LastRoundTripMs = rtt;
        if (Manual) _manualMs = localAtServerRead;
        OffsetMs = serverUnixMs - localAtServerRead;
        Source = TimeSource.Server;
        Sample();
    }

    /// <summary>Back to the local clock (keeps any staff skip only on a local source; "now" never runs back).</summary>
    public void UseLocal()
    {
        if (Source == TimeSource.Server) OffsetMs = 0;
        Source = TimeSource.Local;
        Sample();
    }

    /// <summary>"LOCAL", "LOCAL +10m 00s", "SERVER +0.4s".</summary>
    public string Describe()
    {
        string tag = Source == TimeSource.Server ? "SERVER" : "LOCAL";
        if (OffsetMs == 0) return tag;
        long abs = Math.Abs(OffsetMs);
        string amount = abs < 10_000 ? (abs / 1000.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "s" : OfflineSummary.Duration(abs);
        return $"{tag} {(OffsetMs > 0 ? "+" : "−")}{amount}";
    }
}
