namespace GameCore;

/// <summary>
/// Seeded random numbers (SplitMix64). The whole state is one <see cref="ulong"/>, so it saves and restores exactly.
/// Never reads the clock: the same seed always gives the same sequence on every machine.
/// </summary>
public sealed class Rng
{
    public ulong State { get; set; }

    public Rng(ulong seed) => State = seed;

    public ulong NextU64()
    {
        ulong z = State += 0x9E3779B97F4A7C15UL;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>A whole number in [0, <paramref name="maxExclusive"/>) without modulo bias.</summary>
    public int Next(int maxExclusive)
    {
        if (maxExclusive <= 1) return 0;
        ulong bound = (ulong)maxExclusive;
        ulong limit = ulong.MaxValue - ulong.MaxValue % bound;
        ulong v;
        do v = NextU64(); while (v >= limit);
        return (int)(v % bound);
    }

    /// <summary>A whole number in [<paramref name="min"/>, <paramref name="max"/>] (both included).</summary>
    public int Range(int min, int max) => max <= min ? min : min + Next(max - min + 1);

    /// <summary>True with a chance of <paramref name="permille"/> in 1000.</summary>
    public bool Chance(int permille) => Next(1000) < permille;
}
