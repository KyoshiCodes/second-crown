using System.Linq;
using System.Text;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The local player's identity for the prototype: a stable id, a display name and a banner colour picked from a fixed
/// list. It is kept in its own small JSON file (not the board save) so it survives new boards and can later be sent
/// to a server as-is (<see cref="ToWire"/>). Nothing here talks to a server, packages/sim or the live game.
/// File: user://player.json (on Windows %APPDATA%\Godot\app_userdata\Second Crown Buildings\player.json).
///
/// Version 2 adds the prototype login: <see cref="SignedIn"/>, a Discord link placeholder (<see cref="DiscordId"/>,
/// <see cref="Discord"/>) and the local staff flag (<see cref="DevStaff"/>). None of these are trusted: the Oracle
/// server will verify the Discord account and decide staff status (see <see cref="IOracleServer"/>). The staff flag
/// is a hand-edited testing switch ("staff": true in the file) and is never sent in <see cref="ToWire"/>.
/// Version 1 files still load (signed out, no Discord, not staff).
/// </summary>
public sealed class PlayerIdentity
{
    public const int Version = 2;
    public const int MaxNameLength = 16;
    public const string DefaultPath = "user://player.json";

    /// <summary>
    /// Banner colours. All are bright and saturated enough to read on grass, snow and the night board, and none is
    /// the selection gold or the encounter red / blue.
    /// </summary>
    public static readonly (string Name, Color Color)[] Colors =
    {
        ("Crimson", new Color(0.93f, 0.26f, 0.32f)),
        ("Amber", new Color(1.00f, 0.58f, 0.16f)),
        ("Lime", new Color(0.62f, 0.90f, 0.22f)),
        ("Jade", new Color(0.18f, 0.84f, 0.58f)),
        ("Sky", new Color(0.30f, 0.74f, 1.00f)),
        ("Violet", new Color(0.66f, 0.46f, 1.00f)),
        ("Rose", new Color(1.00f, 0.46f, 0.78f)),
        ("Pearl", new Color(0.94f, 0.94f, 0.96f)),
    };

    public string Id { get; private set; }
    public string Name { get; private set; }
    public int ColorIndex { get; private set; }
    public Color Color => Colors[ColorIndex].Color;

    /// <summary>Discord account id once linked; "" while not linked. A placeholder until the server fills it.</summary>
    public string DiscordId { get; private set; } = "";
    public DiscordLink Discord { get; private set; } = DiscordLink.None;

    /// <summary>Passed the login panel on this computer (cleared by Sign out).</summary>
    public bool SignedIn { get; private set; }

    /// <summary>
    /// Local testing switch for the Staff tools: "staff": true in player.json. Prototype only, never sent to a server
    /// and never set from inside the game; the server's answer (<see cref="IOracleServer.CheckStaff"/>) will replace it.
    /// </summary>
    public bool DevStaff { get; private set; }
    public string ColorName => Colors[ColorIndex].Name;

    /// <summary>Where this identity is stored (user:// path).</summary>
    public string Path { get; private set; } = DefaultPath;

    /// <summary>Raised after the name or colour changes (and the file has been written).</summary>
    public event System.Action Changed;

    private PlayerIdentity(string id, string name, int colorIndex)
    {
        Id = id;
        Name = name;
        ColorIndex = colorIndex;
    }

    /// <summary>A new identity: random id, "Player 123"-style name, random colour.</summary>
    public static PlayerIdentity CreateNew()
    {
        var rng = new RandomNumberGenerator();
        rng.Randomize();
        return new PlayerIdentity(System.Guid.NewGuid().ToString("N"), $"Player {rng.RandiRange(100, 999)}",
            rng.RandiRange(0, Colors.Length - 1));
    }

    /// <summary>
    /// Reads the identity file, or makes and saves a new identity when there is none. A damaged file is kept aside as
    /// player.json.bad and replaced, so the board always opens.
    /// </summary>
    public static PlayerIdentity LoadOrCreate(string path = DefaultPath)
    {
        string disk = ProjectSettings.GlobalizePath(path);
        if (FileAccess.FileExists(disk))
        {
            var loaded = TryRead(disk, out string problem);
            if (loaded != null)
            {
                loaded.Path = path;
                return loaded;
            }
            GD.PushWarning($"Player identity file is damaged ({problem}); starting a new one. Old file kept as {disk}.bad");
            try { System.IO.File.Copy(disk, $"{disk}.bad", overwrite: true); }
            catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException) { }
        }
        var fresh = CreateNew();
        fresh.Path = path;
        fresh.Save();
        return fresh;
    }

    private static PlayerIdentity TryRead(string disk, out string problem)
    {
        problem = "";
        string text;
        try { text = System.IO.File.ReadAllText(disk); }
        catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException)
        {
            problem = e.Message;
            return null;
        }
        var json = new Json();
        if (json.Parse(text) != Error.Ok || json.Data.VariantType != Variant.Type.Dictionary)
        {
            problem = "not a JSON object";
            return null;
        }
        var d = json.Data.AsGodotDictionary();
        string id = d.TryGetValue("id", out var idv) && idv.VariantType == Variant.Type.String ? idv.AsString() : "";
        string name = d.TryGetValue("name", out var nv) && nv.VariantType == Variant.Type.String ? CleanName(nv.AsString()) : null;
        int color = d.TryGetValue("colorIndex", out var cv) && cv.VariantType is Variant.Type.Int or Variant.Type.Float ? (int)cv.AsDouble() : -1;
        if (id.Length < 8 || id.Length > 64 || !id.All(char.IsAsciiLetterOrDigit)) problem = "bad id";
        else if (name == null) problem = "bad name";
        else if (color < 0 || color >= Colors.Length) problem = "bad colorIndex";
        if (problem != "") return null;
        // Version 2 fields: optional, so a version 1 file loads signed out with no Discord link.
        var identity = new PlayerIdentity(id, name, color);
        string discordId = d.TryGetValue("discordId", out var dv) && dv.VariantType == Variant.Type.String ? dv.AsString() : "";
        var link = d.TryGetValue("discord", out var lv) && lv.VariantType == Variant.Type.String ? ParseLink(lv.AsString()) : DiscordLink.None;
        if (discordId.Length > 64 || !discordId.All(c => char.IsAsciiLetterOrDigit(c) || c == '-')) discordId = "";
        identity.DiscordId = link == DiscordLink.None ? "" : discordId;
        identity.Discord = identity.DiscordId == "" ? DiscordLink.None : link;
        identity.SignedIn = d.TryGetValue("signedIn", out var sv) && sv.VariantType == Variant.Type.Bool && sv.AsBool();
        identity.DevStaff = d.TryGetValue("staff", out var st) && st.VariantType == Variant.Type.Bool && st.AsBool();
        return identity;
    }

    /// <summary>
    /// Tidies a typed name: drops control characters and markup brackets, collapses spaces, trims, cuts to
    /// <see cref="MaxNameLength"/>. Returns null when nothing usable is left.
    /// </summary>
    public static string CleanName(string raw)
    {
        if (raw == null) return null;
        var sb = new StringBuilder();
        bool space = false;
        int length = 0;
        foreach (var c in raw.EnumerateRunes())
        {
            if (Rune.IsWhiteSpace(c)) { space = length > 0; continue; }
            if (Rune.IsControl(c) || c.Value is '[' or ']' or '<' or '>') continue;
            if (length + (space ? 2 : 1) > MaxNameLength) break;
            if (space) { sb.Append(' '); length++; }
            space = false;
            sb.Append(c.ToString());
            length++;
        }
        string s = sb.ToString();
        return s.Length == 0 ? null : s;
    }

    /// <summary>Sets a cleaned name once it can be saved.</summary>
    public bool Rename(string raw)
    {
        string clean = CleanName(raw);
        if (clean == null) return false;
        if (clean == Name) return true;
        string before = Name;
        Name = clean;
        if (Save()) { Changed?.Invoke(); return true; }
        Name = before;
        return false;
    }

    public bool SetColor(int index)
    {
        index = Mathf.PosMod(index, Colors.Length);
        if (index == ColorIndex) return true;
        int before = ColorIndex;
        ColorIndex = index;
        if (Save()) { Changed?.Invoke(); return true; }
        ColorIndex = before;
        return false;
    }

    private static DiscordLink ParseLink(string s) => s switch
    {
        "pending" => DiscordLink.Pending,
        "verified" => DiscordLink.Verified,
        _ => DiscordLink.None,
    };

    /// <summary>"none", "pending" or "verified" (file and wire spelling).</summary>
    public string DiscordWire => Discord.ToString().ToLower();

    /// <summary>Short HUD text for the Discord link.</summary>
    public string DiscordLabel => Discord switch
    {
        DiscordLink.Verified => "Discord verified",
        DiscordLink.Pending => "Discord pending",
        _ => "Discord unlinked",
    };

    /// <summary>
    /// Prototype "Link Discord": stores a placeholder account id and marks it pending. The real flow will open Discord
    /// sign-in through the Oracle server (<see cref="IOracleServer.BeginDiscordLink"/>) and only the server can mark the
    /// link verified (<see cref="SetDiscordFromServer"/>).
    /// </summary>
    public bool LinkDiscordPlaceholder() => Apply(() =>
    {
        DiscordId = $"placeholder-{Id[..8]}";
        Discord = DiscordLink.Pending;
    });

    public bool UnlinkDiscord() => Apply(() =>
    {
        DiscordId = "";
        Discord = DiscordLink.None;
    });

    /// <summary>Where a server's Discord answer lands (not called yet: there is no server).</summary>
    public bool SetDiscordFromServer(string discordId, bool verified) => Apply(() =>
    {
        DiscordId = discordId ?? "";
        Discord = DiscordId == "" ? DiscordLink.None : verified ? DiscordLink.Verified : DiscordLink.Pending;
    });

    internal bool SignIn(string cleanName) => Apply(() =>
    {
        Name = cleanName;
        SignedIn = true;
    });

    public bool SetSignedIn(bool signedIn) => signedIn == SignedIn || Apply(() => SignedIn = signedIn);

    /// <summary>Changes fields, saves, and rolls back (returning false) if the file could not be written.</summary>
    private bool Apply(System.Action change)
    {
        var before = (Name, DiscordId, Discord, SignedIn);
        change();
        if (Save()) { Changed?.Invoke(); return true; }
        (Name, DiscordId, Discord, SignedIn) = before;
        return false;
    }

    /// <summary>
    /// The identity as a server would receive it. The Discord fields are claims for the server to check; the local
    /// staff flag is deliberately left out (staff status comes from the server, not the client).
    /// </summary>
    public Godot.Collections.Dictionary ToWire() => new()
    {
        ["version"] = Version,
        ["id"] = Id,
        ["name"] = Name,
        ["colorIndex"] = ColorIndex,
        ["color"] = $"#{Color.ToHtml(false)}",
        ["discordId"] = DiscordId,
        ["discord"] = DiscordWire,
    };

    /// <summary>What player.json holds: the wire fields plus the local-only sign-in and staff flags.</summary>
    private Godot.Collections.Dictionary ToFile()
    {
        var d = ToWire();
        d["signedIn"] = SignedIn;
        d["staff"] = DevStaff;
        return d;
    }

    /// <summary>Writes the identity file (temp file first, then swapped in). Returns false if it could not be written.</summary>
    public bool Save()
    {
        string disk = ProjectSettings.GlobalizePath(Path);
        string tmp = $"{disk}.{System.Guid.NewGuid():N}.tmp";
        try
        {
            System.IO.Directory.CreateDirectory(disk.GetBaseDir());
            System.IO.File.WriteAllText(tmp, Json.Stringify(ToFile(), "  "));
            System.IO.File.Move(tmp, disk, overwrite: true);
            return true;
        }
        catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save player identity to {disk}: {e.Message}");
            return false;
        }
        finally
        {
            if (FileAccess.FileExists(tmp)) DirAccess.RemoveAbsolute(tmp);
        }
    }
}

/// <summary>State of the Discord link. Only the Oracle server can move it to <see cref="Verified"/>.</summary>
public enum DiscordLink { None, Pending, Verified }

/// <summary>What a player is pointing at. Sent next to <see cref="PlayerIdentity.ToWire"/> once there is a server.</summary>
public enum PresenceKind { None, Tile, Building, Unit }

/// <summary>
/// A player's current pointer on the board: a tile (empty or not), a building, or a unit (with the tile it stands on).
/// <paramref name="Target"/> is the building or unit kind ("" for an empty tile).
/// </summary>
public readonly record struct Presence(PresenceKind Kind, int Row, int Col, string Target)
{
    public static readonly Presence None = new(PresenceKind.None, -1, -1, "");

    public Godot.Collections.Dictionary ToWire(string playerId) => new()
    {
        ["player"] = playerId,
        ["kind"] = Kind.ToString().ToLower(),
        ["row"] = Row,
        ["col"] = Col,
        ["target"] = Target,
    };
}
