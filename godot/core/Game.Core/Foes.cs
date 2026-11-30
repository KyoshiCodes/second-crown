using System.Collections.Generic;

namespace GameCore;

/// <summary>One drop: an item id and its chance per kill in per-mille.</summary>
public readonly record struct Drop(string ItemId, int Permille);

/// <summary>
/// A foe the hero can fight on repeat. <see cref="Speed"/> is ticks between its swings.
/// <see cref="Level"/> is a display hint only; the fight uses the other numbers.
/// </summary>
public sealed record FoeDef(
    string Id, string Name, int Level, int Hp, int Attack, int Defence, int MaxHit, int Speed,
    int GoldMin, int GoldMax, Drop[] Drops);

public static class Foes
{
    public static readonly FoeDef[] All =
    {
        new("hedge_thief", "Hedge Thief", 2, 8, 1, 1, 2, 5, 1, 4,
            new[] { new Drop("hood", 60), new Drop("cudgel", 50), new Drop("buckler", 40) }),
        new("grey_wolf", "Grey Wolf", 6, 16, 6, 4, 3, 4, 0, 2,
            new[] { new Drop("tunic", 40), new Drop("cap", 25) }),
        new("road_bandit", "Road Bandit", 12, 26, 12, 10, 5, 5, 4, 12,
            new[] { new Drop("shortsword", 30), new Drop("round_shield", 25), new Drop("gambeson", 20) }),
        new("bog_lurker", "Bog Lurker", 20, 40, 20, 18, 7, 6, 2, 8,
            new[] { new Drop("hand_axe", 25), new Drop("helm", 15) }),
        new("deserter", "Deserter Knight", 32, 60, 32, 34, 10, 5, 15, 40,
            new[] { new Drop("longsword", 18), new Drop("tower_shield", 14), new Drop("mail", 12) }),
        new("barrow_wight", "Barrow Wight", 45, 90, 46, 44, 13, 5, 30, 80,
            new[] { new Drop("crown_blade", 8), new Drop("mail", 20) }),
    };

    private static readonly Dictionary<string, FoeDef> ById = Index();

    private static Dictionary<string, FoeDef> Index()
    {
        var d = new Dictionary<string, FoeDef>();
        foreach (var f in All) d[f.Id] = f;
        return d;
    }

    public static FoeDef? Find(string? id) => id != null && ById.TryGetValue(id, out var f) ? f : null;

    public static int IndexOf(string id)
    {
        for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
        return -1;
    }
}
