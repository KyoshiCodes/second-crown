using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameCore;

/// <summary>
/// Hero save as JSON text. The core only turns state into text and back; the caller decides where the text lives and
/// passes the wall-clock time in (<c>savedAtUnixMs</c>), so the core never reads a clock or a file.
/// The rng state is written as a decimal string so no JSON reader rounds it.
/// </summary>
public static class HeroSave
{
    public const int Version = 1;

    private sealed class Dto
    {
        [JsonPropertyName("version")] public int Version { get; set; }
        [JsonPropertyName("savedAtUnixMs")] public long SavedAtUnixMs { get; set; }
        [JsonPropertyName("rng")] public string Rng { get; set; } = "";
        [JsonPropertyName("tick")] public long Tick { get; set; }
        [JsonPropertyName("style")] public string Style { get; set; } = "";
        [JsonPropertyName("fighting")] public bool Fighting { get; set; }
        [JsonPropertyName("hp")] public int Hp { get; set; }
        [JsonPropertyName("foe")] public string Foe { get; set; } = "";
        [JsonPropertyName("foeHp")] public int FoeHp { get; set; }
        [JsonPropertyName("heroWait")] public int HeroWait { get; set; }
        [JsonPropertyName("foeWait")] public int FoeWait { get; set; }
        [JsonPropertyName("respawnWait")] public int RespawnWait { get; set; }
        [JsonPropertyName("downWait")] public int DownWait { get; set; }
        [JsonPropertyName("kills")] public long Kills { get; set; }
        [JsonPropertyName("deaths")] public long Deaths { get; set; }
        [JsonPropertyName("gold")] public long Gold { get; set; }
        [JsonPropertyName("xp")] public Dictionary<string, long> Xp { get; set; } = new();
        [JsonPropertyName("gear")] public Dictionary<string, string> Gear { get; set; } = new();
    }

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public static string ToJson(Hero h, long savedAtUnixMs)
    {
        var dto = new Dto
        {
            Version = Version,
            SavedAtUnixMs = savedAtUnixMs,
            Rng = h.Rng.State.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Tick = h.TickCount,
            Style = h.Style.ToString(),
            Fighting = h.Fighting,
            Hp = h.Hp,
            Foe = h.FoeId,
            FoeHp = h.FoeHp,
            HeroWait = h.HeroWait,
            FoeWait = h.FoeWait,
            RespawnWait = h.RespawnWait,
            DownWait = h.DownWait,
            Kills = h.Kills,
            Deaths = h.Deaths,
            Gold = h.Gold,
        };
        foreach (var s in SkillSet.All) dto.Xp[s.ToString()] = h.Skills.Xp(s);
        foreach (var slot in Equipment.Slots)
            if (h.Gear[slot] is { } item) dto.Gear[slot.ToString()] = item.Id;
        return JsonSerializer.Serialize(dto, Options);
    }

    /// <summary>
    /// Reads a save. Throws <see cref="FormatException"/> for damaged text, a newer version or values out of range,
    /// so the caller can keep its current hero.
    /// </summary>
    public static Hero FromJson(string json, out long savedAtUnixMs)
    {
        Dto? dto;
        try { dto = JsonSerializer.Deserialize<Dto>(json); }
        catch (JsonException e) { throw new FormatException($"hero save is not valid JSON: {e.Message}", e); }
        if (dto == null) throw new FormatException("hero save is empty");
        if (dto.Version < 1 || dto.Version > Version) throw new FormatException($"hero save version {dto.Version} is not supported");
        if (!ulong.TryParse(dto.Rng, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out ulong rng))
            throw new FormatException("hero save rng is not a number");
        if (!Enum.TryParse(dto.Style, out Style style) || !Enum.IsDefined(style)) throw new FormatException($"unknown style '{dto.Style}'");
        if (Foes.Find(dto.Foe) is not { } foe) throw new FormatException($"unknown foe '{dto.Foe}'");
        if (dto.Tick < 0 || dto.Kills < 0 || dto.Deaths < 0 || dto.Gold < 0) throw new FormatException("negative counter in hero save");

        var h = new Hero(0);
        h.Rng.State = rng;
        foreach (var slot in Equipment.Slots) h.Gear.Clear(slot);
        foreach (var (key, id) in dto.Gear)
        {
            if (!Enum.TryParse(key, out EquipSlot slot) || Items.Find(id) is not { } item || item.Slot != slot)
                throw new FormatException($"bad gear entry {key}={id}");
            h.Gear.Equip(item);
        }
        foreach (var (key, xp) in dto.Xp)
        {
            if (!Enum.TryParse(key, out SkillId skill) || !Enum.IsDefined(skill) || xp < 0) throw new FormatException($"bad xp entry {key}={xp}");
            h.Skills.Set(skill, xp);
        }
        h.Restore(foe.Id);
        h.Style = style;
        h.Fighting = dto.Fighting;
        h.TickCount = dto.Tick;
        h.Hp = Math.Clamp(dto.Hp, 0, h.MaxHp);
        h.FoeHp = Math.Clamp(dto.FoeHp, 0, foe.Hp);
        h.HeroWait = Math.Clamp(dto.HeroWait, 0, 20);
        h.FoeWait = Math.Clamp(dto.FoeWait, 0, 20);
        h.RespawnWait = Math.Clamp(dto.RespawnWait, 0, Hero.RespawnTicks);
        h.DownWait = Math.Clamp(dto.DownWait, 0, Hero.RecoverTicks);
        h.Kills = dto.Kills;
        h.Deaths = dto.Deaths;
        h.Gold = dto.Gold;
        if (h.Hp == 0 && h.DownWait == 0) h.Hp = 1;
        savedAtUnixMs = dto.SavedAtUnixMs;
        return h;
    }
}
