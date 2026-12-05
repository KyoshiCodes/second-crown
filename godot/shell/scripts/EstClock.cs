using System;
using System.Globalization;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// The top bar's live clock: the current time in EST, a fixed UTC−5 (no daylight-saving switch), as "14:05:09 EST".
/// It reads only this PC's clock, never the server, so it is not a confirmed value and changes no game state. The
/// label is rewritten once per wall-clock second (not every frame); the chip uses the theme's Chip / HudValue styles, so it
/// reads in both Day and Snowy night.
/// </summary>
public partial class EstClock : PanelContainer
{
    /// <summary>EST is UTC−5. Fixed on purpose: the label always says EST, so it never shows EDT time.</summary>
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-5);

    private Label _label;
    private long _shownSecond = long.MinValue;

    /// <summary>How many times the label text changed (read by the self-check to see it tick).</summary>
    public int Ticks { get; private set; }

    /// <summary>The text on the chip now, e.g. "14:05:09 EST".</summary>
    public string Text => _label?.Text ?? "";

    /// <summary>"HH:mm:ss EST" for a moment in time, converted to UTC−5.</summary>
    public static string Format(DateTimeOffset when) => when.ToOffset(Offset).ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " EST";

    public override void _Ready()
    {
        ThemeTypeVariation = "Chip";
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
        TooltipText = "Current time in EST (UTC−5), from this PC's clock";
        _label = ShellTheme.Text("", "HudValue");
        _label.Name = "EstClockLabel";
        _label.MouseFilter = MouseFilterEnum.Ignore;
        // Monospace-like width: a fixed minimum keeps the top bar from shifting as digits change.
        _label.CustomMinimumSize = new Vector2(108f, 0f);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_label);
        Tick();
    }

    public override void _Process(double delta) => Tick();

    private void Tick()
    {
        var now = DateTimeOffset.UtcNow;
        long second = now.ToUnixTimeSeconds();
        if (second == _shownSecond) return;
        _shownSecond = second;
        _label.Text = Format(now);
        Ticks++;
    }
}
