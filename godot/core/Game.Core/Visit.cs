using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace GameCore;

/// <summary>
/// One building drawn in a visited (or guild) hold: the model kind, its tile, its state, a tier (0 = none shown) and a
/// display label ("War Hall", or the building's own name when empty).
/// </summary>
public readonly record struct VisitTile(string Kind, int Row, int Col, BuildingState State, int Tier = 0, string Label = "");

/// <summary>One unit standing in a visited hold.</summary>
public readonly record struct VisitUnit(string Kind, int Row, int Col);

/// <summary>
/// A short read-only look at someone's hero, taken from a hero save: enough for "who lives here" and a presence line.
/// Built with <see cref="From"/>; it holds copies, never the hero itself.
/// </summary>
public sealed record HeroGlance(
    int TotalLevel, long Kills, string FoeName, bool Fighting, bool OfflineCombat,
    int ExpeditionWaitTicks, long Expeditions, IReadOnlyList<string> Gear, long MasteryPool, string Style)
{
    public static HeroGlance From(Hero h) => new(
        h.Skills.TotalLevel(), h.Kills, h.Foe.Name, h.Fighting, h.OfflineCombat, h.ExpeditionWait, h.Expeditions,
        new ReadOnlyCollection<string>(Equipment.Slots.Select(s => h.Gear[s]?.Name).Where(n => n != null).Select(n => n!).ToList()),
        h.MasteryPool, h.Style.ToString());
}

/// <summary>
/// A read-only snapshot of another player's kingdom, made once from their saves. Nothing in it points back at a live
/// board, hero or file: lists are copied into read-only collections and every field is init-only, so a visitor can look
/// but cannot change what they visit. The Godot shell draws <see cref="Tiles"/> and <see cref="Units"/> and prints the
/// rest; it never writes the files it read.
/// </summary>
public sealed record KingdomVisit
{
    public string Owner { get; init; } = "Unknown";
    /// <summary>Where the snapshot came from ("visit card", "board save", "hero save", "sample").</summary>
    public string Source { get; init; } = "";
    /// <summary>When the owner's save was written (unix ms; 0 = unknown).</summary>
    public long LastActiveUnixMs { get; init; }
    public IReadOnlyList<VisitTile> Tiles { get; init; } = Array.Empty<VisitTile>();
    public IReadOnlyList<VisitUnit> Units { get; init; } = Array.Empty<VisitUnit>();
    /// <summary>What their kingdom gives their hero (from the board when there is one, else from the hero save).</summary>
    public KingdomModifierSnapshot Modifiers { get; init; } = KingdomModifierSnapshot.None;
    public HeroGlance? Hero { get; init; }
    /// <summary>Their four stores at save time (empty when unknown).</summary>
    public IReadOnlyDictionary<string, int> Stores { get; init; } = new Dictionary<string, int>();
    /// <summary>Weather and time of day at save time, as words ("snow · night"; empty when unknown).</summary>
    public string Sky { get; init; } = "";

    /// <summary>Freezes caller-made lists so the snapshot cannot be changed through them later.</summary>
    public static KingdomVisit Create(string owner, string source, long lastActiveUnixMs, IEnumerable<VisitTile> tiles,
        IEnumerable<VisitUnit>? units, KingdomModifierSnapshot? modifiers, HeroGlance? hero,
        IReadOnlyDictionary<string, int>? stores = null, string sky = "") => new()
    {
        Owner = string.IsNullOrWhiteSpace(owner) ? "Unknown" : owner.Trim(),
        Source = source,
        LastActiveUnixMs = Math.Max(0, lastActiveUnixMs),
        Tiles = new ReadOnlyCollection<VisitTile>(tiles.ToList()),
        Units = new ReadOnlyCollection<VisitUnit>((units ?? Array.Empty<VisitUnit>()).ToList()),
        Modifiers = modifiers ?? KingdomModifierSnapshot.None,
        Hero = hero,
        Stores = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>(stores ?? new Dictionary<string, int>())),
        Sky = sky,
    };

    /// <summary>"5m ago", "2h 10m ago", "3d ago", "just now"; "unknown" without a time.</summary>
    public static string Ago(long thenUnixMs, long nowUnixMs)
    {
        if (thenUnixMs <= 0) return "unknown";
        long s = Math.Max(0, (nowUnixMs - thenUnixMs) / 1000);
        if (s < 60) return "just now";
        long m = s / 60;
        if (m < 60) return $"{m}m ago";
        long h = m / 60;
        if (h < 48) return $"{h}h {m % 60:00}m ago";
        return $"{h / 24}d ago";
    }

    /// <summary>
    /// The presence / activity line: "Last active 12m ago · expedition out, back in ~20s · fighting Grey Wolf".
    /// The expedition clock runs on from the save time (a party that should be home reads "expedition due home").
    /// </summary>
    public string Presence(long nowUnixMs)
    {
        var parts = new List<string> { $"Last active {Ago(LastActiveUnixMs, nowUnixMs)}" };
        if (Hero is { } h)
        {
            if (h.ExpeditionWaitTicks > 0)
            {
                long leftMs = (long)h.ExpeditionWaitTicks * GameCore.Hero.TickMs
                    - (LastActiveUnixMs > 0 ? Math.Max(0, nowUnixMs - LastActiveUnixMs) : 0);
                parts.Add(leftMs > 0 ? $"expedition out, back in ~{OfflineSummary.Duration(leftMs)}" : "expedition due home");
            }
            parts.Add(h.Fighting ? $"fighting {h.FoeName}" : "resting");
        }
        return string.Join(" · ", parts);
    }
}
