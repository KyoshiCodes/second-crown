using System;

namespace GameCore;

/// <summary>The four checkpoints on the mastery pool, lowest first.</summary>
public enum MasteryCheckpoint { QuickRecovery, Quartermaster, Drilled, Veteran }

/// <summary>
/// One checkpoint: the share of the pool it needs, its bonus, and the board building it also needs (null = none).
/// <see cref="Building"/> is a kind name from the board ("Barracks", "Academy").
/// </summary>
public sealed record MasteryCheckpointDef(MasteryCheckpoint Id, int Percent, string Name, string Effect, string? Building, string? Need)
{
    /// <summary>One word for the checkpoint row ("Recovery").</summary>
    public string Short => Id switch
    {
        MasteryCheckpoint.QuickRecovery => "Recovery",
        MasteryCheckpoint.Quartermaster => "Quartermaster",
        MasteryCheckpoint.Drilled => "Drilled",
        _ => "Veteran",
    };
}

/// <summary>
/// The mastery pool: one number that fills from combat (landed damage, kills, skill presses) and drains when the hero is
/// knocked down or spends it on Rally. Each checkpoint's bonus is on only while the pool is at or above it, so a drop
/// below a checkpoint turns that bonus off again until the pool refills. Two checkpoints also need a building on the
/// board (the kingdom snapshot says whether it stands), and one feeds the board back (faster building actions).
/// Whole numbers only; the pool lives on the <see cref="Hero"/> and is advanced inside its tick.
/// </summary>
public static class Mastery
{
    public const long Max = 10_000;

    /// <summary>Pool points per point of damage that lands, per foe slain, per active skill used.</summary>
    public const int PerDamage = 1, PerKill = 4, PerSkill = 1;
    /// <summary>A knock-down drains this many points (2.5% of the pool).</summary>
    public const int DownLoss = 250;
    /// <summary>Rally: spend this many points (10%) to refresh every active-skill cooldown.</summary>
    public const int RallyCost = 1_000;

    /// <summary>Quick recovery: back up after this many ticks (3 s instead of 8 × 0.6 s).</summary>
    public const int QuickRecoverTicks = 5;
    /// <summary>Drilled: active-skill cooldowns are this share of normal (percent).</summary>
    public const int DrilledCooldownPercent = 75;
    /// <summary>Quartermaster: board building actions recharge in this many seconds instead of 2.5.</summary>
    public const float QuartermasterActionSeconds = 1.5f;

    public static readonly MasteryCheckpointDef[] All =
    {
        new(MasteryCheckpoint.QuickRecovery, 10, "Quick recovery",
            $"back up after a knock-down in {QuickRecoverTicks * Hero.TickMs / 1000.0:0.#}s (was 4.8s)", null, null),
        new(MasteryCheckpoint.Quartermaster, 25, "Quartermaster",
            $"board building actions recharge in {QuartermasterActionSeconds:0.#}s (was 2.5s)", null, null),
        new(MasteryCheckpoint.Drilled, 50, "Drilled",
            $"active-skill cooldowns {100 - DrilledCooldownPercent}% shorter", "Barracks", "a working Barracks"),
        new(MasteryCheckpoint.Veteran, 95, "Veteran",
            "the idle script uses Quick Strike whenever it is ready (also offline)", "Academy", "a clean Academy"),
    };

    public static MasteryCheckpointDef Def(MasteryCheckpoint c) => All[(int)c];

    /// <summary>Pool points a checkpoint needs.</summary>
    public static long Threshold(MasteryCheckpoint c) => Max * Def(c).Percent / 100;

    /// <summary>The pool in per-mille of <see cref="Max"/> (for bars).</summary>
    public static int Permille(long pool) => (int)(Math.Clamp(pool, 0, Max) * 1000 / Max);
}
