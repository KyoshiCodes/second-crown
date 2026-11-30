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

    private double Now => ClockNow / 1000.0;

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

    private string ServerTimeText() => $"Timer clock {ClockTime(ClockNow)} · {_serverTime.Describe()}";

    /// <summary>The local time of day for a Unix-ms timestamp, "14:32:05".</summary>
    private static string ClockTime(long unixMs, string format = "HH:mm:ss") =>
        System.DateTimeOffset.FromUnixTimeMilliseconds(System.Math.Clamp(unixMs, 0, 253_402_300_799_999)).ToLocalTime()
            .ToString(format, System.Globalization.CultureInfo.InvariantCulture);

    private string TimerCaption(WallTimer timer) => $"{WallTimer.Countdown(timer.LeftMs(ClockNow))} left · {ClockTime(timer.EndUnixMs)}";

    private static string LocalDeadline(long endUnixMs) => $"Ends {ClockTime(endUnixMs, "yyyy-MM-dd HH:mm:ss.fff zzz")} local time";

    /// <summary>Server tab: the clock line and the staff skip buttons.</summary>
    private void BuildServerTimeUi(VBoxContainer page)
    {
        _serverTimeLabel = UiTheme.Caption(ServerTimeText());
        _serverTimeLabel.Name = "ServerTimeLabel";
        _serverTimeLabel.TooltipText = "Expeditions, cooldowns and guild builds use this real-world clock. The board's day and night follow the sky clock.";
        _serverTimeLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        _serverTimeLabel.ClipText = true;
        _serverTimeLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _serverTimeLabel.AddThemeColorOverride("font_color", UiTheme.Text);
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
