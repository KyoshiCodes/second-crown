using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Real-world time for the board (partial <see cref="Main"/>): one <see cref="ServerClock"/> that every timed system
/// reads — the hero's ticks, the expedition, skill cooldowns, guild hall builds and building-action cooldowns.
///
///   Shared now    <see cref="ClockNow"/> is sampled once at the top of every frame, so every action in a frame sees
///                 the same Unix millisecond. Timers store absolute start / end timestamps (<see cref="WallTimer"/>),
///                 never "time left", so they finish at the same real moment whether the game is open or closed.
///   Live play     the system clock (LOCAL). It never runs backwards inside a session.
///   Batch checks  a manual clock frozen at start-up; checks move it with <see cref="SkipClock"/> so every countdown is
///                 exact and nothing depends on how fast frames run.
///   Server        SERVER HOOK: when the Oracle server can answer with its time, <see cref="ApplyServerClock"/> feeds
///                 the sample to <see cref="ServerClock.ApplyServerTime"/>; nothing else changes.
///   Staff         Server tab ▸ "Skip +1 min" / "Skip +10 min" move the clock forward to test timers and the
///                 "While you were away" card without waiting.
///
/// The day / night <see cref="SharedClock"/> (MainShared) is separate: it is game time for the sky, not real time.
/// </summary>
public partial class Main
{
    /// <summary>A gap this long between the hero's clock and now (window frozen, PC asleep, staff skip) counts as time away.</summary>
    private const long LiveGapMs = 10_000;

    private readonly ServerClock _serverTime = CreateServerTime();
    private Label _serverTimeLabel;

    /// <summary>The shared clock's now for this frame (Unix ms).</summary>
    private long ClockNow => _serverTime.NowUnixMs;

    /// <summary>Kept for older call sites: the shared clock's now (not the raw system clock).</summary>
    private long UnixMsNow() => ClockNow;

    private static long SystemUnixMs() => (long)(Time.GetUnixTimeFromSystem() * 1000.0);

    private static ServerClock CreateServerTime() => MainMenu.IsBoardBatch(OS.GetCmdlineUserArgs())
        ? ServerClock.ManualAt(SystemUnixMs() / 1000 * 1000) // whole second, so check output is tidy
        : new ServerClock(SystemUnixMs);

    /// <summary>Top of _Process: one sample per frame.</summary>
    private void UpdateServerTime()
    {
        _serverTime.Sample();
        if (_serverTimeLabel?.IsVisibleInTree() == true) _serverTimeLabel.Text = ServerTimeText();
    }

    /// <summary>Moves the shared clock forward (staff skip and batch checks).</summary>
    private void SkipClock(long ms) => _serverTime.Skip(ms);

    /// <summary>"Real time 14:32:05 · LOCAL +10m 00s".</summary>
    private string ServerTimeText() => $"Real time {ClockTime(ClockNow)} · {_serverTime.Describe()}";

    /// <summary>The local time of day for a Unix-ms timestamp, "14:32:05".</summary>
    private static string ClockTime(long unixMs)
    {
        var local = System.DateTimeOffset.FromUnixTimeMilliseconds(System.Math.Max(0, unixMs)).ToLocalTime();
        return local.ToString("HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>"42s (at 14:32:05)": time left on a timer and the real time it ends.</summary>
    private string LeftAndAt(WallTimer t) => $"{WallTimer.Countdown(t.LeftMs(ClockNow))} (at {ClockTime(t.EndUnixMs)})";

    /// <summary>Server tab: the clock line and the staff skip buttons.</summary>
    private void BuildServerTimeUi(VBoxContainer page)
    {
        _serverTimeLabel = UiTheme.Caption(ServerTimeText());
        _serverTimeLabel.Name = "ServerTimeLabel";
        _serverTimeLabel.TooltipText = "The shared real-time clock that expeditions, cooldowns and guild builds count down on.";
        _serverTimeLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        page.AddChild(_serverTimeLabel);
        var row = GameHud.Row(page);
        Btn(row, () => StaffSkipTime(60_000), "button only · moves the shared clock forward one minute", "Skip +1 min").Name = "SkipMinute";
        Btn(row, () => StaffSkipTime(10L * 60_000), "button only · moves the shared clock forward ten minutes (counts as time away)", "Skip +10 min").Name = "SkipTenMinutes";
    }

    private void StaffSkipTime(long ms)
    {
        SkipClock(ms);
        _hud.Toast("Clock skipped", $"+{OfflineSummary.Duration(ms)} · {_serverTime.Describe()}", true);
    }

    /// <summary>SERVER HOOK: a server time sample (its Unix ms, and the local times the request left and came back).</summary>
    private void ApplyServerClock(long serverUnixMs, long sentLocalUnixMs, long receivedLocalUnixMs)
    {
        _serverTime.ApplyServerTime(serverUnixMs, sentLocalUnixMs, receivedLocalUnixMs);
    }
}
