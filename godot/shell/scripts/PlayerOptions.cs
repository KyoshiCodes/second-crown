using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// The player controls on Settings → Player controls: volume, language and window mode. Saved on this device in
/// <see cref="ShellSession"/>; none of them touch game state or send anything.
///
///   Volume      · 0–100. Scales the shell's sound (<see cref="ShellAudio"/>: ambient loop and button click); 0 is silent.
///   Language    · English, plus placeholders for later translations. The shell stays in English for now.
///   Window mode · Windowed, Fullscreen or Borderless. Applied to the Godot window at once and on every start.
///
/// There is deliberately no weather control: weather is system-driven (<see cref="WeatherLayer"/>).
/// </summary>
public static class PlayerOptions
{
    public const int DefaultVolume = 80;
    public const string DefaultLanguage = "en";
    public const string Windowed = "windowed";
    public const string Fullscreen = "fullscreen";
    public const string Borderless = "borderless";
    public const string DefaultWindowMode = Windowed;

    /// <summary>One language choice. <c>Ready</c> is false for placeholders that keep the shell in English.</summary>
    public readonly record struct Language(string Id, string Name, bool Ready);

    public static readonly Language[] Languages =
    {
        new("en", "English", true),
        new("es", "Spanish (soon)", false),
        new("fr", "French (soon)", false),
    };

    /// <summary>One window mode: its saved id and the label on the picker.</summary>
    public readonly record struct WindowChoice(string Id, string Name, string Tooltip);

    public static readonly WindowChoice[] WindowModes =
    {
        new(Windowed, "Windowed", "A normal window with a title bar"),
        new(Fullscreen, "Fullscreen", "Exclusive fullscreen on this monitor"),
        new(Borderless, "Borderless", "Fills the screen with no title bar; quick to switch away from"),
    };

    public static int ClampVolume(int volume) => Math.Clamp(volume, 0, 100);

    public static string VolumeText(int volume) => $"{ClampVolume(volume)}%";

    public static int LanguageIndex(string id) => Math.Max(0, Array.FindIndex(Languages, l => l.Id == id));

    public static Language GetLanguage(string id) => Languages[LanguageIndex(id)];

    public static bool IsLanguage(string id) => Array.Exists(Languages, l => l.Id == id);

    public static int WindowIndex(string id) => Math.Max(0, Array.FindIndex(WindowModes, w => w.Id == id));

    public static bool IsWindowMode(string id) => Array.Exists(WindowModes, w => w.Id == id);

    /// <summary>The Godot window mode a saved id stands for. Borderless is Godot's non-exclusive fullscreen window.</summary>
    public static DisplayServer.WindowMode GodotMode(string id) => id switch
    {
        Fullscreen => DisplayServer.WindowMode.ExclusiveFullscreen,
        Borderless => DisplayServer.WindowMode.Fullscreen,
        _ => DisplayServer.WindowMode.Windowed,
    };

    /// <summary>The saved id for the window's current mode (maximized and minimized count as Windowed).</summary>
    public static string CurrentWindowMode() => DisplayServer.WindowGetMode() switch
    {
        DisplayServer.WindowMode.ExclusiveFullscreen => Fullscreen,
        DisplayServer.WindowMode.Fullscreen => Borderless,
        _ => Windowed,
    };

    /// <summary>Switches the main window. Headless runs have no window, so this does nothing there.</summary>
    public static void ApplyWindowMode(string id)
    {
        if (DisplayServer.GetName() == "headless") return;
        var mode = GodotMode(id);
        if (DisplayServer.WindowGetMode() != mode) DisplayServer.WindowSetMode(mode);
    }
}
