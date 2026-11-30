using System;

namespace GameCore;

/// <summary>The four combat skills. Attack lands blows, Strength makes them hit harder, Defence turns blows aside,
/// Vitality raises the hero's hit points.</summary>
public enum SkillId { Attack, Strength, Defence, Vitality }

/// <summary>Which skill a fight trains (Vitality always trains alongside it).</summary>
public enum Style { Attack, Strength, Defence }

/// <summary>Experience curve: whole numbers only. Level n starts at 40·(n−1)·n + 10·(n−1)² xp (level 1 = 0 xp).</summary>
public static class XpTable
{
    public const int MaxLevel = 60;

    private static readonly long[] Start = Build();

    private static long[] Build()
    {
        var t = new long[MaxLevel + 2];
        for (int n = 1; n <= MaxLevel + 1; n++)
        {
            long k = n - 1;
            t[n] = 40 * k * n + 10 * k * k;
        }
        return t;
    }

    /// <summary>Total xp needed to reach <paramref name="level"/> (clamped to 1…MaxLevel).</summary>
    public static long XpForLevel(int level) => Start[Math.Clamp(level, 1, MaxLevel)];

    public static int LevelFor(long xp)
    {
        int level = 1;
        while (level < MaxLevel && xp >= Start[level + 1]) level++;
        return level;
    }

    /// <summary>Progress through the current level in per-mille (1000 at the top level).</summary>
    public static int ProgressPermille(long xp)
    {
        int level = LevelFor(xp);
        if (level >= MaxLevel) return 1000;
        long from = Start[level], to = Start[level + 1];
        return (int)((xp - from) * 1000 / (to - from));
    }
}

/// <summary>The hero's xp in every skill.</summary>
public sealed class SkillSet
{
    public static readonly SkillId[] All = { SkillId.Attack, SkillId.Strength, SkillId.Defence, SkillId.Vitality };

    private readonly long[] _xp = new long[All.Length];

    public long Xp(SkillId s) => _xp[(int)s];
    public int Level(SkillId s) => XpTable.LevelFor(_xp[(int)s]);

    /// <summary>Adds xp; returns the new level when it went up, otherwise 0.</summary>
    public int Add(SkillId s, long amount)
    {
        if (amount <= 0) return 0;
        int before = Level(s);
        _xp[(int)s] = Math.Min(_xp[(int)s] + amount, XpTable.XpForLevel(XpTable.MaxLevel) * 4);
        int after = Level(s);
        return after > before ? after : 0;
    }

    public void Set(SkillId s, long xp) => _xp[(int)s] = Math.Max(0, xp);

    public int TotalLevel()
    {
        int sum = 0;
        foreach (var s in All) sum += Level(s);
        return sum;
    }
}
