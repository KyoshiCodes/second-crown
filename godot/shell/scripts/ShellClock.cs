using System;
using System.Globalization;
using Godot;

namespace SecondCrownShell;

/// <summary>One choice in the clock's time-zone list. <c>Fixed</c> zones (EST, UTC) never shift for daylight saving;
/// the rest are looked up by IANA id, then by Windows id, and fall back to <c>Fixed</c> standard time if neither is
/// installed on this PC.</summary>
public sealed record ClockZone(string Id, string Name, string Tag, TimeSpan Fixed, string Iana = null, string Windows = null)
{
    /// <summary>The offset from UTC at <paramref name="when"/> (daylight saving included for named zones).</summary>
    public TimeSpan OffsetAt(DateTimeOffset when)
    {
        if (Id == ClockZones.LocalId) return TimeZoneInfo.Local.GetUtcOffset(when);
        var tz = Find();
        return tz?.GetUtcOffset(when) ?? Fixed;
    }

    private TimeZoneInfo _tz;
    private bool _looked;

    private TimeZoneInfo Find()
    {
        if (_looked) return _tz;
        _looked = true;
        foreach (string id in new[] { Iana, Windows })
        {
            if (string.IsNullOrEmpty(id)) continue;
            try { return _tz = TimeZoneInfo.FindSystemTimeZoneById(id); }
            catch (Exception) { /* not installed here: try the next id */ }
        }
        return null;
    }
}

/// <summary>
/// The clock's time-zone list and formatting. The server keeps EST, a fixed UTC−5 with no daylight-saving switch, for
/// daily resets and events (<see cref="ServerOffset"/>); the player can show any zone below on the top-bar clock. The
/// choice is saved in the session file as <see cref="ShellSession.TimeZone"/>. Default: EST.
/// </summary>
public static class ClockZones
{
    /// <summary>Server time is EST: always UTC−5 (it never says EDT).</summary>
    public static readonly TimeSpan ServerOffset = TimeSpan.FromHours(-5);
    public const string EstId = "est";
    public const string UtcId = "utc";
    public const string LocalId = "local";
    public const string DefaultId = EstId;

    public static readonly ClockZone[] All =
    {
        new(EstId, "EST · server time (UTC−5)", "EST", ServerOffset),
        new(UtcId, "UTC", "UTC", TimeSpan.Zero),
        new(LocalId, "This PC's time zone", "PC", TimeSpan.Zero),
        new("us-eastern", "US Eastern (New York)", "ET", TimeSpan.FromHours(-5), "America/New_York", "Eastern Standard Time"),
        new("us-central", "US Central (Chicago)", "CT", TimeSpan.FromHours(-6), "America/Chicago", "Central Standard Time"),
        new("us-mountain", "US Mountain (Denver)", "MT", TimeSpan.FromHours(-7), "America/Denver", "Mountain Standard Time"),
        new("us-pacific", "US Pacific (Los Angeles)", "PT", TimeSpan.FromHours(-8), "America/Los_Angeles", "Pacific Standard Time"),
        new("brazil", "Brazil (São Paulo)", "BRT", TimeSpan.FromHours(-3), "America/Sao_Paulo", "E. South America Standard Time"),
        new("uk", "UK (London)", "UK", TimeSpan.Zero, "Europe/London", "GMT Standard Time"),
        new("central-europe", "Central Europe (Berlin, Paris)", "CET", TimeSpan.FromHours(1), "Europe/Berlin", "W. Europe Standard Time"),
        new("india", "India (Kolkata)", "IST", new TimeSpan(5, 30, 0), "Asia/Kolkata", "India Standard Time"),
        new("japan", "Japan (Tokyo)", "JST", TimeSpan.FromHours(9), "Asia/Tokyo", "Tokyo Standard Time"),
        new("australia-east", "Australia East (Sydney)", "AET", TimeSpan.FromHours(10), "Australia/Sydney", "AUS Eastern Standard Time"),
    };

    /// <summary>Looks up <paramref name="id"/>, returning false (with EST) when it is blank or unknown.</summary>
    public static bool TryGet(string id, out ClockZone zone)
    {
        foreach (var z in All)
            if (string.Equals(z.Id, id, StringComparison.OrdinalIgnoreCase)) { zone = z; return true; }
        zone = All[0];
        return false;
    }

    /// <summary>The zone with this id, or EST for an unknown or blank id.</summary>
    public static ClockZone Get(string id)
    {
        TryGet(id, out var zone);
        return zone;
    }

    public static int IndexOf(string id) => Array.IndexOf(All, Get(id));

    /// <summary>"HH:mm:ss TAG" for a moment in a zone, e.g. "09:05:09 PT".</summary>
    public static string Format(DateTimeOffset when, ClockZone zone) =>
        when.ToOffset(zone.OffsetAt(when)).ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " " + zone.Tag;

    /// <summary>"HH:mm:ss EST": server time, always fixed UTC−5.</summary>
    public static string ServerTime(DateTimeOffset when) =>
        when.ToOffset(ServerOffset).ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " EST";

    /// <summary>The clock's hover text: server time first, then the zone being shown.</summary>
    public static string Tooltip(DateTimeOffset when, ClockZone zone) =>
        $"Server time: {ServerTime(when)} (UTC−5, no daylight saving)\n" +
        "Daily resets and server events run on server time.\n" +
        $"Showing: {zone.Name}. Change it in Settings → Clock.";
}

/// <summary>
/// The top bar's live clock: the current time in the player's chosen zone (<see cref="ShellSession.TimeZone"/>,
/// default EST), as "14:05:09 EST". Hovering shows server time (EST, fixed UTC−5) so players know when resets and
/// events happen. It reads only this PC's clock, never the server, so it is not a confirmed value and changes no game
/// state. The label and tooltip are rewritten once per wall-clock second (not every frame), and at once when the zone
/// changes; the chip uses the theme's Chip / HudValue styles, so it reads in both Day and Snowy night.
/// </summary>
public partial class ShellClock : PanelContainer
{
    private Label _label;
    private long _shownSecond = long.MinValue;
    private string _shownZone = "";

    /// <summary>Returns the zone id to show (normally the session's). Set before the node enters the tree.</summary>
    public Func<string> ZoneId { get; set; } = () => ClockZones.DefaultId;

    /// <summary>How many times the label text changed (read by the self-check to see it tick).</summary>
    public int Ticks { get; private set; }

    /// <summary>The text on the chip now, e.g. "14:05:09 EST".</summary>
    public string Text => _label?.Text ?? "";

    /// <summary>The zone the chip is showing.</summary>
    public ClockZone Zone => ClockZones.Get(ZoneId());

    public override void _Ready()
    {
        ThemeTypeVariation = "Chip";
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Pass;
        _label = ShellTheme.Text("", "HudValue");
        _label.Name = "ShellClockLabel";
        _label.MouseFilter = MouseFilterEnum.Ignore;
        // Monospace-like width: a fixed minimum keeps the top bar from shifting as digits change.
        _label.CustomMinimumSize = new Vector2(108f, 0f);
        _label.HorizontalAlignment = HorizontalAlignment.Center;
        AddChild(_label);
        Tick();
    }

    public override void _Process(double delta) => Tick();

    /// <summary>Redraws now (used when the zone changes in Settings).</summary>
    public void Refresh()
    {
        _shownSecond = long.MinValue;
        Tick();
    }

    private void Tick()
    {
        var now = DateTimeOffset.UtcNow;
        long second = now.ToUnixTimeSeconds();
        var zone = Zone;
        if (second == _shownSecond && zone.Id == _shownZone) return;
        _shownSecond = second;
        _shownZone = zone.Id;
        _label.Text = ClockZones.Format(now, zone);
        TooltipText = ClockZones.Tooltip(now, zone);
        Ticks++;
    }
}
