using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace GameCore;

/// <summary>
/// Hero save as JSON text. The core only turns state into text and back; the caller decides where the text lives and
/// passes the wall-clock time in (<c>savedAtUnixMs</c>), so the core never reads a clock or a file.
/// The rng state is written as a decimal string so no JSON reader rounds it.
/// Version 2 adds the kingdom snapshot (effect only, so offline catch-up uses the kingdom as it was at save time) and
/// the expedition in flight. Version 1 files still load, with no kingdom and no expedition.
/// Version 3 adds the active layer (queued skill, cooldowns, Guard) and the Offline Combat switch. Version 1 and 2
/// files load with nothing queued, every skill ready and Offline Combat on (what they did before).
/// Version 4 adds the stash (every owned item), the mastery pool, the Herbalist's Cloak "stepped back" flag and the
/// kingdom's two mastery gates. Older files load with the worn gear as the stash and an empty pool.
/// </summary>
public static class HeroSave
{
    public const int Version = 4;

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
        [JsonPropertyName("expeditionWait")] public int ExpeditionWait { get; set; }
        [JsonPropertyName("expeditionLength")] public int ExpeditionLength { get; set; }
        [JsonPropertyName("expeditions")] public long Expeditions { get; set; }
        [JsonPropertyName("kingdom")] public KingdomDto? Kingdom { get; set; }
        [JsonPropertyName("offlineCombat")] public bool? OfflineCombat { get; set; }
        [JsonPropertyName("queued")] public string? Queued { get; set; }
        [JsonPropertyName("cooldowns")] public Dictionary<string, int>? Cooldowns { get; set; }
        [JsonPropertyName("guardWait")] public int GuardWait { get; set; }
        [JsonPropertyName("skillsUsed")] public long SkillsUsed { get; set; }
        [JsonPropertyName("stash")] public List<string>? Stash { get; set; }
        [JsonPropertyName("masteryPool")] public long MasteryPool { get; set; }
        [JsonPropertyName("steppedBack")] public bool SteppedBack { get; set; }
    }

    private sealed class KingdomDto
    {
        [JsonPropertyName("xpBonusPercent")] public int XpBonusPercent { get; set; }
        [JsonPropertyName("attack")] public int Attack { get; set; }
        [JsonPropertyName("strength")] public int Strength { get; set; }
        [JsonPropertyName("defence")] public int Defence { get; set; }
        [JsonPropertyName("maxHp")] public int MaxHp { get; set; }
        [JsonPropertyName("offlineCapBonusMs")] public long OfflineCapBonusMs { get; set; }
        [JsonPropertyName("expeditionsOpen")] public bool ExpeditionsOpen { get; set; }
        [JsonPropertyName("expeditionTicksSaved")] public int ExpeditionTicksSaved { get; set; }
        [JsonPropertyName("drillYard")] public bool DrillYard { get; set; }
        [JsonPropertyName("library")] public bool Library { get; set; }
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
            ExpeditionWait = h.ExpeditionWait,
            ExpeditionLength = h.ExpeditionLength,
            Expeditions = h.Expeditions,
            Kingdom = new KingdomDto
            {
                XpBonusPercent = h.Kingdom.XpBonusPercent,
                Attack = h.Kingdom.AttackBonus,
                Strength = h.Kingdom.StrengthBonus,
                Defence = h.Kingdom.DefenceBonus,
                MaxHp = h.Kingdom.MaxHpBonus,
                OfflineCapBonusMs = h.Kingdom.OfflineCapBonusMs,
                ExpeditionsOpen = h.Kingdom.ExpeditionsOpen,
                ExpeditionTicksSaved = h.Kingdom.ExpeditionTicksSaved,
                DrillYard = h.Kingdom.DrillYard,
                Library = h.Kingdom.Library,
            },
            OfflineCombat = h.OfflineCombat,
            Queued = h.Queued.ToString(),
            Cooldowns = new Dictionary<string, int>(),
            GuardWait = h.GuardWait,
            SkillsUsed = h.SkillsUsed,
            Stash = new List<string>(),
            MasteryPool = h.MasteryPool,
            SteppedBack = h.SteppedBack,
        };
        foreach (var item in h.Gear.Owned) dto.Stash.Add(item.Id);
        foreach (var def in ActiveSkills.All) dto.Cooldowns[def.Id.ToString()] = h.Cooldown(def.Id);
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
        var queued = ActiveSkill.None;
        if (dto.Queued is { Length: > 0 } q && (!Enum.TryParse(q, out queued) || !Enum.IsDefined(queued)))
            throw new FormatException($"unknown skill '{dto.Queued}'");
        if (dto.Tick < 0 || dto.Kills < 0 || dto.Deaths < 0 || dto.Gold < 0 || dto.Expeditions < 0 || dto.SkillsUsed < 0)
            throw new FormatException("negative counter in hero save");
        var kingdom = KingdomModifierSnapshot.None;
        if (dto.Kingdom is { } k)
        {
            // Out-of-range values are trimmed to the same caps FromBuildings uses, never trusted as-is.
            kingdom = new KingdomModifierSnapshot
            {
                XpBonusPercent = Math.Clamp(k.XpBonusPercent, 0, KingdomModifierSnapshot.MaxXpBonusPercent),
                AttackBonus = Math.Clamp(k.Attack, 0, KingdomModifierSnapshot.MaxStatBonus),
                StrengthBonus = Math.Clamp(k.Strength, 0, KingdomModifierSnapshot.MaxStatBonus),
                DefenceBonus = Math.Clamp(k.Defence, 0, KingdomModifierSnapshot.MaxStatBonus),
                MaxHpBonus = Math.Clamp(k.MaxHp, 0, KingdomModifierSnapshot.MaxHpBonusCap),
                OfflineCapBonusMs = Math.Clamp(k.OfflineCapBonusMs, 0, KingdomModifierSnapshot.MaxOfflineCapBonusMs),
                ExpeditionsOpen = k.ExpeditionsOpen,
                ExpeditionTicksSaved = Math.Clamp(k.ExpeditionTicksSaved, 0, KingdomModifierSnapshot.MaxExpeditionTicksSaved),
                DrillYard = k.DrillYard,
                Library = k.Library,
            };
        }

        var h = new Hero(0);
        h.Rng.State = rng;
        foreach (var slot in Equipment.Slots) h.Gear.Clear(slot);
        h.Gear.ClearStash();
        foreach (var id in dto.Stash ?? new List<string>())
        {
            if (Items.Find(id) is not { } owned) throw new FormatException($"unknown stash item '{id}'");
            h.Gear.Own(owned);
        }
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
        h.RestoreKingdom(kingdom);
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
        h.ExpeditionWait = Math.Clamp(dto.ExpeditionWait, 0, Expedition.BaseTicks);
        h.ExpeditionLength = h.ExpeditionWait == 0 ? 0 : Math.Clamp(dto.ExpeditionLength, h.ExpeditionWait, Expedition.BaseTicks);
        h.Expeditions = dto.Expeditions;
        h.OfflineCombat = dto.OfflineCombat ?? true;
        h.Queued = queued;
        h.GuardWait = Math.Clamp(dto.GuardWait, 0, ActiveSkills.GuardTicks);
        h.SkillsUsed = dto.SkillsUsed;
        h.MasteryPool = Math.Clamp(dto.MasteryPool, 0, Mastery.Max);
        h.SteppedBack = dto.SteppedBack && h.Gear.Has(GearPerk.AutoRest);
        foreach (var (key, ticks) in dto.Cooldowns ?? new Dictionary<string, int>())
        {
            if (!Enum.TryParse(key, out ActiveSkill skill) || !Enum.IsDefined(skill) || ActiveSkills.Find(skill) is not { } def)
                throw new FormatException($"bad cooldown entry {key}");
            h.RestoreCooldown(skill, Math.Clamp(ticks, 0, def.Cooldown));
        }
        if (h.Hp == 0 && h.DownWait == 0) h.Hp = 1;
        savedAtUnixMs = dto.SavedAtUnixMs;
        return h;
    }
}
