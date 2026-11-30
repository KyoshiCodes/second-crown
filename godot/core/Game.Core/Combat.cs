using System;

namespace GameCore;

public enum CombatEventKind
{
    HeroHit, HeroMiss, FoeHit, FoeMiss, FoeSlain, FoeAppears, HeroDown, HeroUp, LevelUp, Gold, Loot, Equipped,
    /// <summary>An expedition sets out (<see cref="CombatEvent.Amount"/> = ticks) / comes back (Amount = gold).</summary>
    ExpeditionOut, ExpeditionBack,
    /// <summary>A queued skill replaced the scripted action (<see cref="CombatEvent.Action"/>; Amount = hp healed).</summary>
    SkillUsed,
    /// <summary>Guard turned aside a blow that would have landed.</summary>
    Blocked,
    /// <summary>The mastery pool rose to / fell below a checkpoint (<see cref="CombatEvent.Amount"/> = its percent).</summary>
    CheckpointReached, CheckpointLost,
    /// <summary>Rally spent pool points (Amount) to refresh every skill.</summary>
    Rally,
    /// <summary>Herbalist's Cloak: the hero stepped back to rest / is back in the fight.</summary>
    SteppedBack, SteppedIn,
}

/// <summary>
/// One thing that happened on a tick. <see cref="Amount"/> is damage, gold or the new level; <see cref="Skill"/> is set
/// for level-ups; <see cref="ItemId"/> for loot; <see cref="FoeId"/> names the foe involved.
/// </summary>
public readonly record struct CombatEvent(long Tick, CombatEventKind Kind, int Amount = 0, SkillId Skill = SkillId.Attack,
    string? ItemId = null, string? FoeId = null, ActiveSkill Action = ActiveSkill.None, bool Auto = false,
    MasteryCheckpoint Checkpoint = MasteryCheckpoint.QuickRecovery)
{
    /// <summary>A short log line ("You hit the Grey Wolf for 3.").</summary>
    public string Describe()
    {
        string foe = Foes.Find(FoeId)?.Name ?? "foe";
        string item = Items.Find(ItemId)?.Name ?? "something";
        return Kind switch
        {
            CombatEventKind.HeroHit => $"You hit the {foe} for {Amount}.",
            CombatEventKind.HeroMiss => $"You miss the {foe}.",
            CombatEventKind.FoeHit => $"The {foe} hits you for {Amount}.",
            CombatEventKind.FoeMiss => $"The {foe} misses.",
            CombatEventKind.FoeSlain => $"The {foe} falls.",
            CombatEventKind.FoeAppears => $"A {foe} steps out.",
            CombatEventKind.HeroDown => "You are knocked down.",
            CombatEventKind.HeroUp => "You get back up.",
            CombatEventKind.LevelUp => $"{Skill} is now level {Amount}!",
            CombatEventKind.Gold => $"You pick up {Amount} gold.",
            CombatEventKind.Loot => $"Loot: {item}.",
            CombatEventKind.Equipped => $"You equip the {item}.",
            CombatEventKind.ExpeditionOut => $"An expedition sets out ({Amount * Hero.TickMs / 1000}s).",
            CombatEventKind.ExpeditionBack => $"The expedition returns with {Amount} gold.",
            CombatEventKind.SkillUsed => (Auto ? "▷ Script · " : "▶ ") + Action switch
            {
                ActiveSkill.QuickStrike => "Quick Strike — you swing at once.",
                ActiveSkill.Guard => $"Guard — you raise your guard ({ActiveSkills.GuardTicks * Hero.TickMs / 1000.0:0.#}s).",
                ActiveSkill.SecondWind => $"Second Wind — you recover {Amount} HP.",
                _ => "Skill.",
            },
            CombatEventKind.Blocked => $"You block the {foe}'s blow.",
            CombatEventKind.CheckpointReached => $"Mastery {Amount}% reached: {Mastery.Def(Checkpoint).Name}.",
            CombatEventKind.CheckpointLost => $"Mastery fell below {Amount}%: {Mastery.Def(Checkpoint).Name} is off.",
            CombatEventKind.Rally => $"Rally! {Amount} mastery spent; every skill is ready.",
            CombatEventKind.SteppedBack => "You step back to bind your wounds.",
            CombatEventKind.SteppedIn => "Rested and whole, you step back in.",
            _ => Kind.ToString(),
        };
    }

    /// <summary>Events worth keeping in a summary (not every swing).</summary>
    public bool Notable => Kind is CombatEventKind.LevelUp or CombatEventKind.Loot or CombatEventKind.Equipped
        or CombatEventKind.HeroDown or CombatEventKind.ExpeditionBack
        or CombatEventKind.CheckpointReached or CombatEventKind.CheckpointLost;
}

/// <summary>
/// The combat formulas. Integer maths only. Effective level = level + 8 (+3 for the trained style).
/// Hit chance (per-mille) = 1000 · att / (att + def), clamped to 50…950, where att and def are effective level times
/// (bonus + 64). Max hit = 1 + effStrength · (strength bonus + 32) / 256.
/// </summary>
public static class CombatRules
{
    public const int StyleBoost = 3;

    public static int HitChancePermille(long attRoll, long defRoll)
    {
        if (attRoll <= 0) return 50;
        long c = 1000 * attRoll / (attRoll + Math.Max(1, defRoll));
        return (int)Math.Clamp(c, 50, 950);
    }

    public static long Roll(int effectiveLevel, int bonus) => (long)effectiveLevel * (bonus + 64);

    public static int MaxHit(int effectiveStrength, int strengthBonus) => 1 + effectiveStrength * (strengthBonus + 32) / 256;

    /// <summary>Xp for the trained style per point of damage.</summary>
    public const int StyleXpPerDamage = 4;
    /// <summary>Vitality xp per point of damage.</summary>
    public const int VitalityXpPerDamage = 2;
}
