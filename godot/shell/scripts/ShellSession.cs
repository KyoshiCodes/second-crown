using System.Text.Json.Nodes;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// What the shell remembers between runs, in <c>user://shell_session.json</c>: the server address, the login token
/// and the account the server named for it, plus the Day / Night choice and the clock's time zone. Nothing here is game state: stores and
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

    /// <summary>The top-bar clock's zone id (<see cref="ClockZones"/>); EST until the player picks one.</summary>
    public string TimeZone { get; set; } = ClockZones.DefaultId;

    /// <summary>True when <see cref="Load"/> saw an unrecognized non-blank <c>timeZone</c> and fell back to EST.</summary>
    public bool TimeZoneFallback { get; set; }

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
            string rawZone = ShellApi.Str(o, "timeZone");
            bool knownZone = string.IsNullOrWhiteSpace(rawZone) || ClockZones.TryGet(rawZone, out _);
            s.TimeZone = ClockZones.Get(rawZone).Id;
            s.TimeZoneFallback = !knownZone;
        }
        catch
        {
            GD.PushWarning($"{path} could not be read; starting signed out.");
        }
        return s;
    }

    public bool Save()
    {
        var o = new JsonObject();
        if (ServerChosen) o["baseUrl"] = BaseUrl;
        o["token"] = Token;
        o["accountId"] = AccountId;
        o["name"] = Name;
        o["kind"] = Kind;
        o["night"] = Night;
        o["timeZone"] = TimeZone;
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
