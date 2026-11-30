using System;

namespace GameCore;

/// <summary>
/// A player action that can replace the hero's next scripted action. <see cref="None"/> means "follow the script".
/// </summary>
public enum ActiveSkill { None, QuickStrike, Guard, SecondWind }

/// <summary>One skill-bar slot: name, hotkey hint, cooldown in ticks and a one-line effect.</summary>
public sealed record ActiveSkillDef(ActiveSkill Id, string Name, int Cooldown, string Effect);

/// <summary>
/// The active layer on top of idle combat. The idle script always swings when the weapon is ready
/// (<see cref="ScriptAction"/>). A player may queue one skill; on the next tick with a foe present it replaces the
/// scripted action and the swing timer restarts. Skills buy speed (a swing now) or safety (blocking, healing), never
/// permanent power: no skill changes a bonus, a level or the gear, and offline catch-up never presses them for the
/// player. Two things widen the script itself (also offline): the Warden's Watch set (Guard when hurt) and the
/// Veteran mastery checkpoint (Quick Strike when ready). Those uses come with <see cref="CombatEvent.Auto"/> set.
/// </summary>
public static class ActiveSkills
{
    /// <summary>The default script's only action.</summary>
    public const string ScriptAction = "Swing";

    /// <summary>Guard blocks every foe blow that lands during this many ticks (3 s).</summary>
    public const int GuardTicks = 5;

    /// <summary>Second Wind heals this share of max HP (at least <see cref="SecondWindMinHeal"/>).</summary>
    public const int SecondWindPercent = 35;
    public const int SecondWindMinHeal = 4;

    public static readonly ActiveSkillDef[] All =
    {
        new(ActiveSkill.QuickStrike, "Quick Strike", 10, "Swing at once instead of waiting for the weapon"),
        new(ActiveSkill.Guard, "Guard", 20, $"Block every blow for {GuardTicks * Hero.TickMs / 1000.0:0.#}s (costs this swing)"),
        new(ActiveSkill.SecondWind, "Second Wind", 40, $"Recover {SecondWindPercent}% HP (costs this swing)"),
    };

    public static ActiveSkillDef? Find(ActiveSkill id) => id == ActiveSkill.None ? null : All[Slot(id)];

    /// <summary>0-based slot on the bar.</summary>
    public static int Slot(ActiveSkill id) => id switch
    {
        ActiveSkill.QuickStrike => 0,
        ActiveSkill.Guard => 1,
        ActiveSkill.SecondWind => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(id)),
    };

    public static int Heal(int maxHp, int percent = SecondWindPercent) => Math.Max(SecondWindMinHeal, maxHp * percent / 100);
}
