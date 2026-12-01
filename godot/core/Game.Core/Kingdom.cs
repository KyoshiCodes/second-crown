using System;
using System.Collections.Generic;

namespace GameCore;

/// <summary>How a building on the board stands, as far as the hero is concerned.</summary>
public enum BuildingState
{
    /// <summary>Clean and finished: full bonus.</summary>
    Ready,
    /// <summary>Worn: half the bonus (rounded down).</summary>
    Worn,
    /// <summary>Damaged: no bonus.</summary>
    Damaged,
    /// <summary>Still under construction: no bonus.</summary>
    Building,
}

/// <summary>One building as the board reports it: its kind name ("Academy", "Barracks" …) and its state.</summary>
public readonly record struct KingdomBuilding(string Kind, BuildingState State);

/// <summary>One line of "where a bonus comes from", for the Hero tab ("Academy · +10% skill xp").</summary>
public readonly record struct KingdomSource(string Kind, BuildingState State, string Effect);

/// <summary>
/// What the kingdom gives the hero, read once from the board's building layout. A plain value: the board builds it
/// with <see cref="FromBuildings"/> and hands it to <see cref="Hero.SetKingdom"/>; it never touches the hero itself.
/// Every number is a whole number so the tick stays deterministic. <see cref="None"/> is "no kingdom" (a bare hero).
/// </summary>
public sealed record KingdomModifierSnapshot
{
    /// <summary>Extra skill xp on every gain, in percent (10 = +10%).</summary>
    public int XpBonusPercent { get; init; }
    /// <summary>Added to the hero's gear bonuses in combat.</summary>
    public int AttackBonus { get; init; }
    public int StrengthBonus { get; init; }
    public int DefenceBonus { get; init; }
    /// <summary>Extra maximum hit points.</summary>
    public int MaxHpBonus { get; init; }
    /// <summary>Added to <see cref="Offline.DefaultCapMs"/>.</summary>
    public long OfflineCapBonusMs { get; init; }
    /// <summary>Expeditions need a working Gate or Barracks.</summary>
    public bool ExpeditionsOpen { get; init; }
    /// <summary>Ticks taken off <see cref="Expedition.BaseTicks"/> (Stables).</summary>
    public int ExpeditionTicksSaved { get; init; }
    /// <summary>A working (clean or worn) Barracks: opens the mastery pool's 50% checkpoint.</summary>
    public bool DrillYard { get; init; }
    /// <summary>A clean Academy: opens the mastery pool's 95% checkpoint.</summary>
    public bool Library { get; init; }

    /// <summary>True when the board stands for <paramref name="building"/> as a mastery requirement (null = none needed).</summary>
    public bool Opens(string? building) => building switch
    {
        null => true,
        "Barracks" => DrillYard,
        "Academy" => Library,
        _ => false,
    };

    /// <summary>The buildings that gave something (for display only; not part of the effect).</summary>
    public IReadOnlyList<KingdomSource> Sources { get; init; } = Array.Empty<KingdomSource>();

    public static readonly KingdomModifierSnapshot None = new();

    /// <summary>
    /// The guild's share of this snapshot, when it was made with <see cref="Combine"/> (display only: the effect fields
    /// above already include it). Null for a board-only snapshot. Not part of <see cref="SameEffect"/> or the hero save.
    /// </summary>
    public KingdomModifierSnapshot? Guild { get; init; }

    /// <summary>
    /// The claimed research's share of this snapshot, when it was added with <see cref="WithResearch"/> (display only,
    /// like <see cref="Guild"/>). Null when no research was added. Not part of <see cref="SameEffect"/> or the hero save.
    /// </summary>
    public KingdomModifierSnapshot? Research { get; init; }

    /// <summary>
    /// The personal board plus claimed research (<see cref="ResearchProgress.Snapshot"/>): numbers add up under the same
    /// caps, "open" flags are or-ed, <see cref="Sources"/> stays the board's list and <see cref="Research"/> keeps the
    /// research part for the UI. Call it before <see cref="Combine"/> (which keeps <see cref="Research"/>).
    /// </summary>
    public static KingdomModifierSnapshot WithResearch(KingdomModifierSnapshot personal, KingdomModifierSnapshot? research)
    {
        personal ??= None;
        if (research == null || research.IsEmpty) return research == null ? personal : personal with { Research = research };
        return Sum(personal, research) with { Sources = personal.Sources, Guild = personal.Guild, Research = research };
    }

    /// <summary>Every number added and capped; flags or-ed. Sources, Guild and Research are left empty.</summary>
    private static KingdomModifierSnapshot Sum(KingdomModifierSnapshot a, KingdomModifierSnapshot b) => new()
    {
        XpBonusPercent = Math.Min(a.XpBonusPercent + b.XpBonusPercent, MaxXpBonusPercent),
        AttackBonus = Math.Min(a.AttackBonus + b.AttackBonus, MaxStatBonus),
        StrengthBonus = Math.Min(a.StrengthBonus + b.StrengthBonus, MaxStatBonus),
        DefenceBonus = Math.Min(a.DefenceBonus + b.DefenceBonus, MaxStatBonus),
        MaxHpBonus = Math.Min(a.MaxHpBonus + b.MaxHpBonus, MaxHpBonusCap),
        OfflineCapBonusMs = Math.Min(a.OfflineCapBonusMs + b.OfflineCapBonusMs, MaxOfflineCapBonusMs),
        ExpeditionsOpen = a.ExpeditionsOpen || b.ExpeditionsOpen,
        ExpeditionTicksSaved = Math.Min(a.ExpeditionTicksSaved + b.ExpeditionTicksSaved, MaxExpeditionTicksSaved),
        DrillYard = a.DrillYard || b.DrillYard,
        Library = a.Library || b.Library,
    };

    /// <summary>
    /// The personal board plus the guild kingdom: every number adds up and is capped with the same caps as
    /// <see cref="FromBuildings"/>; "open" flags are or-ed. <see cref="Sources"/> stays the personal board's list and
    /// <see cref="Guild"/> keeps the guild part for the UI. A null or empty guild returns <paramref name="personal"/>.
    /// </summary>
    public static KingdomModifierSnapshot Combine(KingdomModifierSnapshot personal, KingdomModifierSnapshot? guild)
    {
        personal ??= None;
        if (guild == null || guild.IsEmpty) return guild == null ? personal : personal with { Guild = guild };
        return Sum(personal, guild) with { Sources = personal.Sources, Guild = guild, Research = personal.Research };
    }

    // ---------------------------------------------------------------- the rules table

    /// <summary>Caps so a crowded board cannot run away with the numbers.</summary>
    public const int MaxXpBonusPercent = 100, MaxStatBonus = 30, MaxHpBonusCap = 40, MaxExpeditionTicksSaved = 60;
    public const long MaxOfflineCapBonusMs = 3L * 60 * 60 * 1000;

    private const long HalfHourMs = 30L * 60 * 1000, QuarterHourMs = 15L * 60 * 1000;

    /// <summary>What one Ready building of a kind gives. Kinds that are not listed give nothing.</summary>
    private static readonly Dictionary<string, KingdomModifierSnapshot> PerBuilding = new()
    {
        ["Academy"] = new() { XpBonusPercent = 10 },
        ["Chapel"] = new() { XpBonusPercent = 5 },
        ["ArcheryRange"] = new() { AttackBonus = 4 },
        ["Barracks"] = new() { StrengthBonus = 4, ExpeditionsOpen = true },
        ["Watchtower"] = new() { DefenceBonus = 3 },
        ["Infirmary"] = new() { MaxHpBonus = 6 },
        ["Granary"] = new() { OfflineCapBonusMs = HalfHourMs },
        ["Cottage"] = new() { OfflineCapBonusMs = QuarterHourMs },
        ["Gate"] = new() { DefenceBonus = 2, ExpeditionsOpen = true },
        ["Stables"] = new() { ExpeditionTicksSaved = 30 },
    };

    /// <summary>The kinds that can give a bonus, in the order the table lists them.</summary>
    public static IEnumerable<string> BonusKinds => PerBuilding.Keys;

    /// <summary>
    /// Reads a layout. Ready buildings give their full bonus, worn ones half (rounded down; an "open" flag still
    /// counts), damaged ones and construction sites nothing. Bonuses of several buildings add up, then are capped.
    /// The order of <paramref name="buildings"/> only affects the order of <see cref="Sources"/>.
    /// </summary>
    public static KingdomModifierSnapshot FromBuildings(IEnumerable<KingdomBuilding> buildings)
    {
        int xp = 0, att = 0, str = 0, def = 0, hp = 0, saved = 0;
        long cap = 0;
        bool open = false, drill = false, library = false;
        var sources = new List<KingdomSource>();
        foreach (var b in buildings)
        {
            if (b.Kind == null || !PerBuilding.TryGetValue(b.Kind, out var m)) continue;
            int num = b.State switch { BuildingState.Ready => 2, BuildingState.Worn => 1, _ => 0 };
            if (b.Kind == "Barracks" && num > 0) drill = true;
            if (b.Kind == "Academy" && num == 2) library = true;
            if (num == 0)
            {
                sources.Add(new KingdomSource(b.Kind, b.State, "nothing"));
                continue;
            }
            var part = new KingdomModifierSnapshot
            {
                XpBonusPercent = m.XpBonusPercent * num / 2,
                AttackBonus = m.AttackBonus * num / 2,
                StrengthBonus = m.StrengthBonus * num / 2,
                DefenceBonus = m.DefenceBonus * num / 2,
                MaxHpBonus = m.MaxHpBonus * num / 2,
                OfflineCapBonusMs = m.OfflineCapBonusMs * num / 2,
                ExpeditionsOpen = m.ExpeditionsOpen,
                ExpeditionTicksSaved = m.ExpeditionTicksSaved * num / 2,
            };
            xp += part.XpBonusPercent;
            att += part.AttackBonus;
            str += part.StrengthBonus;
            def += part.DefenceBonus;
            hp += part.MaxHpBonus;
            cap += part.OfflineCapBonusMs;
            open |= part.ExpeditionsOpen;
            saved += part.ExpeditionTicksSaved;
            sources.Add(new KingdomSource(b.Kind, b.State, part.EffectText()));
        }
        return new KingdomModifierSnapshot
        {
            XpBonusPercent = Math.Min(xp, MaxXpBonusPercent),
            AttackBonus = Math.Min(att, MaxStatBonus),
            StrengthBonus = Math.Min(str, MaxStatBonus),
            DefenceBonus = Math.Min(def, MaxStatBonus),
            MaxHpBonus = Math.Min(hp, MaxHpBonusCap),
            OfflineCapBonusMs = Math.Min(cap, MaxOfflineCapBonusMs),
            ExpeditionsOpen = open,
            ExpeditionTicksSaved = Math.Min(saved, MaxExpeditionTicksSaved),
            DrillYard = drill,
            Library = library,
            Sources = sources,
        };
    }

    // ---------------------------------------------------------------- comparing and describing

    /// <summary>True when both snapshots change the hero in exactly the same way (sources are ignored).</summary>
    public bool SameEffect(KingdomModifierSnapshot? o) => o != null
        && XpBonusPercent == o.XpBonusPercent && AttackBonus == o.AttackBonus && StrengthBonus == o.StrengthBonus
        && DefenceBonus == o.DefenceBonus && MaxHpBonus == o.MaxHpBonus && OfflineCapBonusMs == o.OfflineCapBonusMs
        && ExpeditionsOpen == o.ExpeditionsOpen && ExpeditionTicksSaved == o.ExpeditionTicksSaved
        && DrillYard == o.DrillYard && Library == o.Library;

    /// <summary>True when there is no effect at all.</summary>
    public bool IsEmpty => SameEffect(None);

    /// <summary>"+10% skill xp · Def +3" — the effect only, in a fixed order. "nothing" when empty.</summary>
    public string EffectText()
    {
        var parts = new List<string>();
        if (XpBonusPercent != 0) parts.Add($"+{XpBonusPercent}% skill xp");
        if (AttackBonus != 0) parts.Add($"Atk +{AttackBonus}");
        if (StrengthBonus != 0) parts.Add($"Str +{StrengthBonus}");
        if (DefenceBonus != 0) parts.Add($"Def +{DefenceBonus}");
        if (MaxHpBonus != 0) parts.Add($"+{MaxHpBonus} max HP");
        if (OfflineCapBonusMs != 0) parts.Add($"+{OfflineSummary.Duration(OfflineCapBonusMs)} offline cap");
        if (ExpeditionTicksSaved != 0) parts.Add($"expeditions {ExpeditionTicksSaved * Hero.TickMs / 1000}s faster");
        if (ExpeditionsOpen && parts.Count == 0) parts.Add("expeditions open");
        return parts.Count == 0 ? "nothing" : string.Join(" · ", parts);
    }

    /// <summary>Applies the xp bonus to a gain (whole numbers, rounded down).</summary>
    public long ScaleXp(long xp) => xp <= 0 ? xp : xp * (100 + XpBonusPercent) / 100;
}

/// <summary>
/// The timed expedition: the hero sends a party out from the Gate or Barracks; it comes back after a number of ticks
/// with xp for the trained style and Vitality, gold and sometimes a piece of gear. It runs inside <see cref="Hero.Tick"/>
/// (also while resting or knocked down), so online play and offline catch-up treat it the same way.
/// </summary>
public static class Expedition
{
    /// <summary>100 ticks = 60 s of real time.</summary>
    public const int BaseTicks = 100;
    public const int MinTicks = 20;
    /// <summary>Reward: style xp = 80 + 12 · total level; Vitality gets half; gold 10…25 + total level.</summary>
    public const int XpBase = 80, XpPerTotalLevel = 12, GoldMin = 10, GoldMax = 25;
    /// <summary>Chance (per-mille) of one drop from the current foe's table.</summary>
    public const int DropPermille = 250;
    /// <summary>Chance (per-mille) of one find from <see cref="Items.ExpeditionFinds"/> (gear-set pieces and
    /// sidegrades), rolled after the drop. A find is picked among the pieces not owned yet (any piece once all are).</summary>
    public const int FindPermille = 400;

    public static int Ticks(KingdomModifierSnapshot k) => Math.Max(MinTicks, BaseTicks - k.ExpeditionTicksSaved);
}
