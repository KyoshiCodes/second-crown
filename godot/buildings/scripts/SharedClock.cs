using Godot;

namespace SecondCrownBuildings;

/// <summary>Who drives the <see cref="SharedClock"/>.</summary>
public enum ClockSource
{
    /// <summary>This machine's day cycle (the only source today).</summary>
    Local,

    /// <summary>A server snapshot was applied; the local cycle keeps ticking between snapshots.</summary>
    Server,
}

/// <summary>
/// A shared-time clock on top of the day/night cycle. Prototype only: nothing is sent or received yet.
///
/// The sky's <see cref="DayCycle.Time"/> (0 dawn · 1 day · 2 dusk · 3 night) maps onto a 24-hour face:
/// dawn 06:00, noon 12:00, dusk 18:00, midnight 00:00, and the day number goes up each time the cycle passes
/// midnight (stepping back past midnight goes back a day, never below Day 1). A jump (loading a save, a test
/// jumping to a phase) keeps the day number and only moves the hour.
///
/// Later a server can own the clock so every player sees the same hour: it sends <see cref="ToWire"/>-shaped
/// snapshots ({day, time}), the client applies them with <c>Main.ApplySharedTime</c> (which moves the sky and calls
/// <see cref="SetFromServer"/>), and the local cycle fills the gap until the next snapshot. The HUD shows the
/// source (LOCAL / SERVER) beside the time.
/// </summary>
public sealed class SharedClock
{
    public const int WireVersion = 1;

    /// <summary>Hour shown at <see cref="DayCycle.Time"/> = 0 (dawn).</summary>
    public const float DawnHour = 6f;

    /// <summary>Game hours per day-cycle unit (four units make a day).</summary>
    public const float HoursPerUnit = 6f;

    public ClockSource Source { get; private set; } = ClockSource.Local;

    /// <summary>1-based day number.</summary>
    public int Day => (int)(Shown / 24.0) + 1;

    /// <summary>Hour of day, 0..23.</summary>
    public int Hour => (int)(Shown % 24.0);

    /// <summary>Minute, rounded down to 5 so the readout does not flicker.</summary>
    public int Minute => (int)(Shown % 1.0 * 60.0) / 5 * 5;

    // Day, hour and minute all read this one value; the nudge stops a step that eases to 23:59.99 reading "Day 1 · 00:00".
    private double Shown => System.Math.Max(0.0, _hours + 0.002);

    /// <summary>"Day 2 · 14:35".</summary>
    public string Text => $"Day {Day} · {Hour:00}:{Minute:00}";

    /// <summary>"LOCAL" or "SERVER".</summary>
    public string SourceTag => Source == ClockSource.Server ? "SERVER" : "LOCAL";

    private double _hours = 12.0; // hours since 00:00 on Day 1 (starts at noon, like the sky)
    private float _time = 1f;

    /// <summary>Game hour for a day-cycle time (0..24, dawn = 06:00).</summary>
    public static float HourOfDay(float time) => Mathf.PosMod(DawnHour + time * HoursPerUnit, 24f);

    /// <summary>Call every frame with <see cref="DayCycle.Time"/>.</summary>
    public void Advance(float time)
    {
        float d = Mathf.PosMod(time - _time + 2f, 4f) - 2f; // shortest way round the cycle
        _time = time;
        if (Mathf.Abs(d) >= 1.5f) Jump(time);             // a load or a jump, not play / a step tween
        else _hours += d * HoursPerUnit;
        if (_hours < 0.0) _hours += 24.0;                  // no Day 0: going back past the first midnight stays on Day 1
    }

    /// <summary>Moves to <paramref name="time"/> on the current day.</summary>
    public void Jump(float time)
    {
        int day = Day;
        _time = time;
        _hours = (day - 1) * 24.0 + HourOfDay(time);
    }

    /// <summary>Applies a server snapshot (the sky must already be at <paramref name="time"/>).</summary>
    public void SetFromServer(int day, float time)
    {
        _time = Mathf.PosMod(time, 4f);
        _hours = (Mathf.Max(1, day) - 1) * 24.0 + HourOfDay(_time);
        Source = ClockSource.Server;
    }

    /// <summary>Back to the local cycle (keeps the current day and hour).</summary>
    public void UseLocal() => Source = ClockSource.Local;

    /// <summary>The snapshot a server would broadcast (and a client would send when hosting).</summary>
    public Godot.Collections.Dictionary ToWire() => new()
    {
        ["version"] = WireVersion,
        ["day"] = Day,
        ["time"] = _time,
        ["clock"] = $"{Hour:00}:{Minute:00}",
    };

    /// <summary>Reads a snapshot; false when it is missing fields or from a newer version.</summary>
    public static bool TryReadWire(Godot.Collections.Dictionary wire, out int day, out float time)
    {
        day = 1;
        time = 0f;
        if (wire == null || !wire.ContainsKey("day") || !wire.ContainsKey("time")) return false;
        if (wire.ContainsKey("version") && wire["version"].AsInt32() > WireVersion) return false;
        day = wire["day"].AsInt32();
        double t = wire["time"].AsDouble();
        if (day < 1 || double.IsNaN(t) || double.IsInfinity(t)) return false;
        time = Mathf.PosMod((float)t, 4f);
        return true;
    }
}
