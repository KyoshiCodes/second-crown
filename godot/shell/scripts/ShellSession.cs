using System.Text.Json.Nodes;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// What the shell remembers between runs, in <c>user://shell_session.json</c>: the server address, the login token
/// and the account the server named for it, plus the Day / Night choice, the clock's time zone and the player controls (volume, language, window mode; see
/// <see cref="PlayerOptions"/>). Nothing here is game state: stores and
/// research always come from the server. The address is written only once the player chose a server (on the welcome
/// screen, in Settings, by signing in, or by a launch flag / SC_SHELL_SERVER): until then the file has no
/// <c>baseUrl</c> and the next start shows the welcome screen again (<see cref="ShellApp.NeedsWelcome"/>).
/// </summary>
public sealed class ShellSession
{
    /// <summary>A fresh install starts on the local server; see <see cref="ShellServer"/> for the live address.</summary>
    public const string DefaultUrl = ShellServer.LocalUrl;
    public const string DefaultPath = "user://shell_session.json";

    public string FilePath { get; init; } = DefaultPath;
    public string BaseUrl { get; set; } = DefaultUrl;
    public string Token { get; set; } = "";
    public string AccountId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Kind { get; set; } = "";
    public bool Night { get; set; }

    /// <summary>True once the first-run Discord and hold note has been shown on this device.</summary>
    public bool WelcomeNoteSeen { get; set; }

    /// <summary>The top-bar clock's zone id (<see cref="ClockZones"/>); EST until the player picks one.</summary>
    public string TimeZone { get; set; } = ClockZones.DefaultId;

    /// <summary>True when <see cref="Load"/> saw an unrecognized non-blank <c>timeZone</c> and fell back to EST.</summary>
    public bool TimeZoneFallback { get; set; }

    /// <summary>Volume 0–100 (<see cref="PlayerOptions"/>). Applied to <see cref="ShellAudio"/> at start and on every change.</summary>
    public int Volume { get; set; } = PlayerOptions.DefaultVolume;

    /// <summary>The chosen language id. Placeholders are saved, but the shell stays in English for now.</summary>
    public string Language { get; set; } = PlayerOptions.DefaultLanguage;

    /// <summary>True when <see cref="Load"/> saw an unrecognized non-blank <c>language</c> and fell back to English.</summary>
    public bool LanguageFallback { get; set; }

    /// <summary>Windowed, Fullscreen or Borderless (<see cref="PlayerOptions.WindowModes"/>); applied at start.</summary>
    public string WindowMode { get; set; } = PlayerOptions.DefaultWindowMode;

    /// <summary>True when <see cref="Load"/> saw an unrecognized non-blank <c>windowMode</c> and fell back to Windowed.</summary>
    public bool WindowModeFallback { get; set; }

    /// <summary>The address read from the session file, or null when there was no readable file.</summary>
    public string SavedUrl { get; private set; }

    /// <summary>True once a server was chosen: <see cref="Save"/> then writes <see cref="BaseUrl"/>.</summary>
    public bool ServerChosen { get; set; }

    public bool HasToken => Token.Length > 0;

    public static ShellSession Load(string path = DefaultPath)
    {
        var s = new ShellSession { FilePath = path };
        if (!FileAccess.FileExists(path)) return s;
        try
        {
            using var f = FileAccess.Open(path, FileAccess.ModeFlags.Read);
            if (JsonNode.Parse(f.GetAsText()) is not JsonObject o) return s;
            // An older live address (the plain-HTTP port) is read as today's live address, so the sign-in carries over.
            string savedUrl = ShellApi.Str(o, "baseUrl");
            s.SavedUrl = savedUrl == null ? null : ShellServer.Canonical(savedUrl);
            s.BaseUrl = s.SavedUrl ?? DefaultUrl;
            s.ServerChosen = s.SavedUrl != null;
            s.Token = ShellApi.Str(o, "token") ?? "";
            s.AccountId = ShellApi.Str(o, "accountId") ?? "";
            s.Name = ShellApi.Str(o, "name") ?? "";
            s.Kind = ShellApi.Str(o, "kind") ?? "";
            s.Night = o["night"] is JsonValue v && v.TryGetValue<bool>(out var n) && n;
            s.WelcomeNoteSeen = o["welcomeNoteSeen"] is JsonValue seen && seen.TryGetValue<bool>(out var shown) && shown;
            string rawZone = ShellApi.Str(o, "timeZone");
            bool knownZone = string.IsNullOrWhiteSpace(rawZone) || ClockZones.TryGet(rawZone, out _);
            s.TimeZone = ClockZones.Get(rawZone).Id;
            s.TimeZoneFallback = !knownZone;
            if (o["volume"] is JsonValue vol && vol.TryGetValue<int>(out var level)) s.Volume = PlayerOptions.ClampVolume(level);
            string language = ShellApi.Str(o, "language");
            if (PlayerOptions.IsLanguage(language)) s.Language = language;
            else s.LanguageFallback = !string.IsNullOrWhiteSpace(language);
            string window = ShellApi.Str(o, "windowMode");
            if (PlayerOptions.IsWindowMode(window)) s.WindowMode = window;
            else s.WindowModeFallback = !string.IsNullOrWhiteSpace(window);
        }
        catch
        {
            GD.PushWarning($"{path} could not be read; starting signed out.");
        }
        return s;
    }

    public bool Save(bool includeServerChoice = true)
    {
        var o = new JsonObject();
        if (ServerChosen && includeServerChoice) o["baseUrl"] = BaseUrl;
        o["token"] = Token;
        o["accountId"] = AccountId;
        o["name"] = Name;
        o["kind"] = Kind;
        o["night"] = Night;
        o["welcomeNoteSeen"] = WelcomeNoteSeen;
        o["timeZone"] = TimeZone;
        o["volume"] = PlayerOptions.ClampVolume(Volume);
        o["language"] = Language;
        o["windowMode"] = WindowMode;
        using var f = FileAccess.Open(FilePath, FileAccess.ModeFlags.Write);
        return f != null && f.StoreString(o.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    }

    public void ForgetAccount()
    {
        Token = "";
        AccountId = "";
        Name = "";
        Kind = "";
    }
}
