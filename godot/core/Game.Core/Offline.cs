using System;
using System.Collections.Generic;

namespace GameCore;

/// <summary>What happened while the player was away.</summary>
public sealed class OfflineSummary
{
    /// <summary>Time away as reported by the caller, and the part that was simulated (after the cap).</summary>
    public long AwayMs { get; init; }
    public long SimulatedMs { get; init; }
    public long Ticks { get; init; }
    /// <summary>True when the time away exceeded the cap, independently of whole-tick rounding.</summary>
    public bool Capped { get; init; }
    /// <summary>True when the hero was set to fight but Offline Combat was off, so the away time was spent resting.</summary>
    public bool CombatSkipped { get; init; }

    public long Kills { get; init; }
    public long Deaths { get; init; }
    public long Gold { get; init; }
    public long Expeditions { get; init; }
    public long DamageDealt { get; init; }
    public long DamageTaken { get; init; }
    public IReadOnlyDictionary<SkillId, long> XpGained { get; init; } = new Dictionary<SkillId, long>();
    public IReadOnlyList<(SkillId Skill, int From, int To)> Levels { get; init; } = Array.Empty<(SkillId, int, int)>();
    public IReadOnlyList<string> ItemsFound { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> ItemsEquipped { get; init; } = Array.Empty<string>();
    /// <summary>The mastery pool before and after, and every checkpoint crossed on the way ("+25%", "−10%").</summary>
    public long MasteryFrom { get; init; }
    public long MasteryTo { get; init; }
    public IReadOnlyList<string> Checkpoints { get; init; } = Array.Empty<string>();
    /// <summary>Skills the script used by itself (Warden set, Veteran checkpoint).</summary>
    public long ScriptSkills { get; init; }

    public bool Empty => Ticks == 0 && Expeditions == 0;

    public static string Duration(long ms)
    {
        long s = Math.Max(0, ms / 1000);
        if (s < 60) return $"{s}s";
        long m = s / 60;
        if (m < 60) return $"{m}m {s % 60:00}s";
        string hours = $"{m / 60}h {m % 60:00}m";
        return s % 60 == 0 ? hours : $"{hours} {s % 60:00}s";
    }

    /// <summary>"27.4%" for a pool value.</summary>
    public static string MasteryText(long pool) => $"{pool * 100 / Mastery.Max}.{pool * 1000 / Mastery.Max % 10}%";

    /// <summary>"Wool Hood ×3, Ash Cudgel" in first-found order.</summary>
    public static string Grouped(IEnumerable<string> names)
    {
        var order = new List<string>();
        var count = new Dictionary<string, int>();
        foreach (var n in names)
        {
            if (!count.ContainsKey(n)) { order.Add(n); count[n] = 0; }
            count[n]++;
        }
        return string.Join(", ", order.ConvertAll(n => count[n] > 1 ? $"{n} ×{count[n]}" : n));
    }

    /// <summary>Plain-text lines for a summary card or the console.</summary>
    public List<string> Lines()
    {
        var lines = new List<string>
        {
            Capped
                ? $"Away {Duration(AwayMs)} · counted {Duration(SimulatedMs)} (cap)"
                : $"Away {Duration(AwayMs)}",
        };
        if (CombatSkipped) lines.Add("Offline combat was off: the hero rested.");
        if (Empty)
        {
            lines.Add("Nothing happened.");
            return lines;
        }
        lines.Add($"Foes slain: {Kills}   ·   Knocked down: {Deaths}");
        lines.Add($"Gold: +{Gold}   ·   Damage dealt {DamageDealt} / taken {DamageTaken}");
        if (Expeditions > 0) lines.Add($"Expeditions returned: {Expeditions}");
        foreach (var s in SkillSet.All)
            if (XpGained.TryGetValue(s, out long xp) && xp > 0) lines.Add($"{s}: +{xp:N0} xp");
        foreach (var (skill, from, to) in Levels) lines.Add($"Level up: {skill} {from} → {to}");
        if (ItemsFound.Count > 0) lines.Add($"Found: {Grouped(ItemsFound)}");
        if (ItemsEquipped.Count > 0) lines.Add($"Equipped: {string.Join(", ", ItemsEquipped)}");
        if (MasteryTo != MasteryFrom) lines.Add($"Mastery pool: {MasteryText(MasteryFrom)} → {MasteryText(MasteryTo)}");
        if (Checkpoints.Count > 0) lines.Add($"Checkpoints: {string.Join(", ", Checkpoints)}");
        if (ScriptSkills > 0) lines.Add($"Script skills used: {ScriptSkills}");
        return lines;
    }
}

/// <summary>
/// Offline catch-up: the same <see cref="Hero.Tick"/> as online play, run many times in a row. Time away is wall-clock
/// time: <see cref="CatchUp"/> measures it from the hero's own clock (<see cref="Hero.ClockUnixMs"/>, saved with the
/// hero) to the shared clock's now. The fight only counts up to the cap; the rest is skipped with
/// <see cref="Hero.SkipTime"/>, which still lets absolute timers finish (an expedition due in that time comes home, and
/// cooldowns end), so the hero's clock always lands on now. A saved queued skill can resolve when combat is enabled.
/// With <see cref="Hero.OfflineCombat"/> off, the hero rests for the away time instead of fighting — the same tick with
/// <see cref="Hero.Fighting"/> false — and goes back to the fight afterwards.
/// </summary>
public static class Offline
{
    /// <summary>Prototype cap: at most one hour of progress is counted (plus the kingdom's bonus, see <see cref="Hero.OfflineCapMs"/>).</summary>
    public const long DefaultCapMs = 60L * 60 * 1000;

    /// <summary>
    /// Catches the hero up to <paramref name="nowUnixMs"/> on the shared clock: the time away is
    /// now − <see cref="Hero.ClockUnixMs"/>. See <see cref="Run"/>.
    /// </summary>
    public static OfflineSummary CatchUp(Hero hero, long nowUnixMs, long? capMs = null, Action<CombatEvent>? onEvent = null) =>
        Run(hero, nowUnixMs - hero.ClockUnixMs, capMs, onEvent);

    /// <summary>
    /// Advances <paramref name="hero"/> by <paramref name="awayMs"/> of wall-clock time and reports what happened.
    /// Fighting counts whole ticks up to <paramref name="capMs"/> (by default the hero's <see cref="Hero.OfflineCapMs"/>);
    /// whole ticks past the cap are skipped without fighting, but expeditions and cooldowns still finish on time.
    /// A negative time (a clock set back) runs nothing and moves the hero's clock and timers back with it
    /// (<see cref="Hero.Rebase"/>), keeping the time left on each. <paramref name="onEvent"/> sees every event.
    /// </summary>
    public static OfflineSummary Run(Hero hero, long awayMs, long? capMs = null, Action<CombatEvent>? onEvent = null)
    {
        if (awayMs < 0) hero.Rebase(hero.ClockUnixMs + awayMs);
        long away = Math.Max(0, awayMs);
        long cap = Math.Max(0, capMs ?? hero.OfflineCapMs);
        long ticks = Math.Min(away, cap) / Hero.TickMs;

        var xpBefore = new Dictionary<SkillId, long>();
        var levelBefore = new Dictionary<SkillId, int>();
        foreach (var s in SkillSet.All)
        {
            xpBefore[s] = hero.Skills.Xp(s);
            levelBefore[s] = hero.Skills.Level(s);
        }
        long kills = hero.Kills, deaths = hero.Deaths, gold = hero.Gold, expeditions = hero.Expeditions;
        long dealt = 0, taken = 0, scripted = 0, poolBefore = hero.MasteryPool;
        var checkpoints = new List<string>();
        var found = new List<string>();
        var equipped = new List<string>();

        bool wasFighting = hero.Fighting;
        bool skipCombat = wasFighting && !hero.OfflineCombat;
        if (skipCombat) hero.Fighting = false;
        try
        {
            Action<CombatEvent> record = e =>
            {
                switch (e.Kind)
                {
                    case CombatEventKind.HeroHit: dealt += e.Amount; break;
                    case CombatEventKind.FoeHit: taken += e.Amount; break;
                    case CombatEventKind.Loot: found.Add(Items.Find(e.ItemId)?.Name ?? "?"); break;
                    case CombatEventKind.Equipped: equipped.Add(Items.Find(e.ItemId)?.Name ?? "?"); break;
                    case CombatEventKind.SkillUsed when e.Auto: scripted++; break;
                    case CombatEventKind.CheckpointReached: checkpoints.Add($"+{e.Amount}%"); break;
                    case CombatEventKind.CheckpointLost: checkpoints.Add($"−{e.Amount}%"); break;
                }
                onEvent?.Invoke(e);
            };
            hero.Run(ticks, record);
            hero.SkipTime(away - ticks * Hero.TickMs, record); // past the cap: the clock and its timers still run
        }
        finally
        {
            hero.Fighting = wasFighting;
        }

        var xpGained = new Dictionary<SkillId, long>();
        var levels = new List<(SkillId, int, int)>();
        foreach (var s in SkillSet.All)
        {
            xpGained[s] = hero.Skills.Xp(s) - xpBefore[s];
            int now = hero.Skills.Level(s);
            if (now > levelBefore[s]) levels.Add((s, levelBefore[s], now));
        }

        return new OfflineSummary
        {
            AwayMs = away,
            SimulatedMs = ticks * Hero.TickMs,
            Capped = away > cap,
            CombatSkipped = skipCombat && ticks > 0,
            Ticks = ticks,
            Kills = hero.Kills - kills,
            Deaths = hero.Deaths - deaths,
            Gold = hero.Gold - gold,
            Expeditions = hero.Expeditions - expeditions,
            DamageDealt = dealt,
            DamageTaken = taken,
            XpGained = xpGained,
            Levels = levels,
            ItemsFound = found,
            ItemsEquipped = equipped,
            MasteryFrom = poolBefore,
            MasteryTo = hero.MasteryPool,
            Checkpoints = checkpoints,
            ScriptSkills = scripted,
        };
    }
}
