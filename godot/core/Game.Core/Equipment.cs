using System;
using System.Collections.Generic;

namespace GameCore;

public enum EquipSlot { Weapon, Shield, Head, Body }

/// <summary>
/// What a sidegrade does instead of adding numbers. Each one removes a switch the player would otherwise flip, or widens
/// a style. None of them raise a bonus, a level or the damage of a blow.
/// </summary>
public enum GearPerk
{
    None,
    /// <summary>Quarterstaff: style xp is split evenly between the trained style and Defence (Attack when training
    /// Defence). Same total xp; it removes the style switch for players who want two skills at once.</summary>
    SplitTraining,
    /// <summary>Herbalist's Cloak: below a quarter of max HP the hero steps back, rests until full and fights again on
    /// its own. It removes the Rest / Fight switch (also offline).</summary>
    AutoRest,
    /// <summary>Parrying Dagger: Guard no longer costs the swing.</summary>
    GuardKeepsSwing,
}

/// <summary>
/// A piece of gear. Bonuses are whole numbers; <see cref="Speed"/> (weapons only) is ticks between swings.
/// <see cref="Set"/> names the gear set it belongs to; <see cref="Perk"/> marks a sidegrade.
/// </summary>
public sealed record ItemDef(string Id, string Name, EquipSlot Slot, int Attack, int Strength, int Defence, int Speed = 0,
    string? Set = null, GearPerk Perk = GearPerk.None)
{
    /// <summary>Simple "is this better" score used for auto-equip.</summary>
    public int Score => Attack + Strength + Defence;

    /// <summary>Set pieces and sidegrades: the player chooses them; auto-equip never puts them on or takes them off.</summary>
    public bool Special => Set != null || Perk != GearPerk.None;

    public string BonusText
    {
        get
        {
            var parts = new List<string>();
            if (Attack != 0) parts.Add($"Atk +{Attack}");
            if (Strength != 0) parts.Add($"Str +{Strength}");
            if (Defence != 0) parts.Add($"Def +{Defence}");
            return parts.Count == 0 ? "—" : string.Join(" · ", parts);
        }
    }

    /// <summary>The one-line behaviour change (set name or perk), or null for plain gear.</summary>
    public string? SpecialText => Perk != GearPerk.None ? GearSets.PerkText(Perk)
        : GearSets.Find(Set) is { } s ? $"{s.Name} piece · set: {s.BonusText}" : null;
}

/// <summary>Every item in the prototype.</summary>
public static class Items
{
    public static readonly ItemDef[] All =
    {
        new("cudgel", "Ash Cudgel", EquipSlot.Weapon, 2, 2, 0, 4),
        new("shortsword", "Bronze Shortsword", EquipSlot.Weapon, 6, 5, 0, 4),
        new("hand_axe", "Woodsman's Axe", EquipSlot.Weapon, 5, 9, 0, 5),
        new("longsword", "Iron Longsword", EquipSlot.Weapon, 12, 11, 0, 5),
        new("crown_blade", "Crownwrought Blade", EquipSlot.Weapon, 20, 18, 0, 4),
        new("buckler", "Wicker Buckler", EquipSlot.Shield, 0, 0, 3),
        new("round_shield", "Oak Round Shield", EquipSlot.Shield, 0, 0, 7),
        new("tower_shield", "Iron-rimmed Shield", EquipSlot.Shield, 0, 0, 13),
        new("hood", "Wool Hood", EquipSlot.Head, 0, 0, 1),
        new("cap", "Boiled-leather Cap", EquipSlot.Head, 0, 0, 4),
        new("helm", "Nasal Helm", EquipSlot.Head, 1, 0, 8),
        new("tunic", "Quilted Tunic", EquipSlot.Body, 0, 0, 3),
        new("gambeson", "Padded Gambeson", EquipSlot.Body, 0, 0, 7),
        new("mail", "Riveted Mail", EquipSlot.Body, 0, 1, 14),

        // Gear sets (expedition finds). Mid-tier numbers: the best plain gear still beats each piece on raw bonuses.
        new("warden_hat", "Warden's Kettle Hat", EquipSlot.Head, 0, 0, 5, Set: "warden"),
        new("warden_pavise", "Warden's Pavise", EquipSlot.Shield, 0, 0, 9, Set: "warden"),
        new("outrider_sabre", "Outrider's Sabre", EquipSlot.Weapon, 8, 6, 0, 4, Set: "outrider"),
        new("outrider_leathers", "Riding Leathers", EquipSlot.Body, 1, 0, 6, Set: "outrider"),
        new("pilgrim_cowl", "Pilgrim's Cowl", EquipSlot.Head, 0, 0, 3, Set: "pilgrim"),
        new("pilgrim_habit", "Pilgrim's Habit", EquipSlot.Body, 0, 0, 5, Set: "pilgrim"),

        // Sidegrades (expedition finds): lower numbers than their tier, a behaviour instead.
        new("quarterstaff", "Ash Quarterstaff", EquipSlot.Weapon, 5, 3, 3, 4, Perk: GearPerk.SplitTraining),
        new("herb_cloak", "Herbalist's Cloak", EquipSlot.Body, 0, 0, 4, Perk: GearPerk.AutoRest),
        new("parry_dagger", "Parrying Dagger", EquipSlot.Shield, 3, 0, 2, Perk: GearPerk.GuardKeepsSwing),
    };

    /// <summary>What an expedition can bring back besides the foe's own drops (one roll, see <see cref="Expedition"/>).</summary>
    public static readonly string[] ExpeditionFinds =
    {
        "warden_hat", "warden_pavise", "outrider_sabre", "outrider_leathers", "pilgrim_cowl", "pilgrim_habit",
        "quarterstaff", "herb_cloak", "parry_dagger",
    };

    private static readonly Dictionary<string, ItemDef> ById = Index();

    private static Dictionary<string, ItemDef> Index()
    {
        var d = new Dictionary<string, ItemDef>();
        foreach (var i in All) d[i.Id] = i;
        return d;
    }

    public static ItemDef? Find(string? id) => id != null && ById.TryGetValue(id, out var i) ? i : null;

    /// <summary>Position in <see cref="All"/> (the stash keeps this order).</summary>
    public static int IndexOf(string id)
    {
        for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return i;
        return -1;
    }
}

/// <summary>What a completed set changes. Speed or safety, never a bigger bonus.</summary>
public enum SetBonus { None, ScriptGuard, SwiftStrike, Pilgrimage }

/// <summary>A gear set: its pieces (one per slot) and the behaviour a full set turns on.</summary>
public sealed record GearSetDef(string Id, string Name, SetBonus Bonus, string BonusName, string BonusText, string[] Pieces);

public static class GearSets
{
    /// <summary>Warden: the idle script raises Guard when hurt below this share of max HP.</summary>
    public const int ScriptGuardBelowPercent = 50;
    /// <summary>Pilgrim: Second Wind heals this share and its cooldown is this many ticks.</summary>
    public const int PilgrimHealPercent = 50, PilgrimSecondWindCooldown = 27;
    /// <summary>Herbalist's Cloak: steps back below this share of max HP.</summary>
    public const int AutoRestBelowPercent = 25;

    public static readonly GearSetDef[] All =
    {
        new("warden", "Warden's Watch", SetBonus.ScriptGuard, "Script guards",
            $"the idle script raises Guard below {ScriptGuardBelowPercent}% HP (also offline)",
            new[] { "warden_hat", "warden_pavise" }),
        new("outrider", "Outrider's Kit", SetBonus.SwiftStrike, "Swift strike",
            "Quick Strike recharges twice as fast (6s → 3s)",
            new[] { "outrider_sabre", "outrider_leathers" }),
        new("pilgrim", "Pilgrim's Vestments", SetBonus.Pilgrimage, "Pilgrimage",
            $"Second Wind heals {PilgrimHealPercent}% and recharges in {PilgrimSecondWindCooldown * Hero.TickMs / 1000.0:0.#}s (was 24s)",
            new[] { "pilgrim_cowl", "pilgrim_habit" }),
    };

    public static GearSetDef? Find(string? id)
    {
        foreach (var s in All) if (s.Id == id) return s;
        return null;
    }

    /// <summary>A few words for a crowded line ("rests itself below 25%").</summary>
    public static string PerkShort(GearPerk p) => p switch
    {
        GearPerk.SplitTraining => "splits style xp with Defence",
        GearPerk.AutoRest => $"rests itself below {AutoRestBelowPercent}% HP",
        GearPerk.GuardKeepsSwing => "Guard keeps the swing",
        _ => "",
    };

    public static string PerkText(GearPerk p) => p switch
    {
        GearPerk.SplitTraining => "Sidegrade: style xp is split with Defence (Attack when training Defence)",
        GearPerk.AutoRest => $"Sidegrade: below {AutoRestBelowPercent}% HP you step back and rest until full, then fight again",
        GearPerk.GuardKeepsSwing => "Sidegrade: Guard no longer costs your swing",
        _ => "",
    };
}

/// <summary>What the hero wears (one item or nothing per slot) and everything it owns (the stash).</summary>
public sealed class Equipment
{
    public static readonly EquipSlot[] Slots = { EquipSlot.Weapon, EquipSlot.Shield, EquipSlot.Head, EquipSlot.Body };

    /// <summary>Ticks between swings with no weapon.</summary>
    public const int UnarmedSpeed = 4;

    private readonly ItemDef?[] _worn = new ItemDef?[Slots.Length];
    private readonly SortedSet<int> _owned = new();

    public ItemDef? this[EquipSlot slot] => _worn[(int)slot];

    /// <summary>Puts <paramref name="item"/> in its slot (and in the stash); returns what was there.</summary>
    public ItemDef? Equip(ItemDef item)
    {
        Own(item);
        var old = _worn[(int)item.Slot];
        _worn[(int)item.Slot] = item;
        return old;
    }

    public void Clear(EquipSlot slot) => _worn[(int)slot] = null;

    /// <summary>Empties the stash (loading a save).</summary>
    internal void ClearStash() => _owned.Clear();

    /// <summary>Adds an item to the stash. False when it was already there.</summary>
    public bool Own(ItemDef item) => _owned.Add(Items.IndexOf(item.Id));

    public bool Owns(string id) => Items.IndexOf(id) is var i and >= 0 && _owned.Contains(i);

    /// <summary>The stash in <see cref="Items.All"/> order (worn items included).</summary>
    public IEnumerable<ItemDef> Owned
    {
        get { foreach (int i in _owned) yield return Items.All[i]; }
    }

    /// <summary>Owned items for one slot, in <see cref="Items.All"/> order.</summary>
    public List<ItemDef> OwnedFor(EquipSlot slot)
    {
        var list = new List<ItemDef>();
        foreach (var i in Owned) if (i.Slot == slot) list.Add(i);
        return list;
    }

    /// <summary>
    /// True when loot should go on by itself: plain gear that beats the plain gear in its slot. Set pieces and sidegrades
    /// are the player's choice, so they never go on automatically and a worn one is never swapped out.
    /// </summary>
    public bool IsUpgrade(ItemDef item) => !item.Special && this[item.Slot] is not { Special: true }
        && item.Score > (this[item.Slot]?.Score ?? -1);

    public int Attack => Sum(i => i.Attack);
    public int Strength => Sum(i => i.Strength);
    public int Defence => Sum(i => i.Defence);
    public int Speed => this[EquipSlot.Weapon] is { Speed: > 0 } w ? w.Speed : UnarmedSpeed;

    /// <summary>How many pieces of <paramref name="set"/> are worn.</summary>
    public int Pieces(GearSetDef set)
    {
        int n = 0;
        foreach (var i in _worn) if (i?.Set == set.Id) n++;
        return n;
    }

    public bool Complete(GearSetDef set) => Pieces(set) == set.Pieces.Length;

    /// <summary>True when a completed worn set gives <paramref name="bonus"/>.</summary>
    public bool Has(SetBonus bonus)
    {
        foreach (var s in GearSets.All) if (s.Bonus == bonus && Complete(s)) return true;
        return false;
    }

    /// <summary>True when a worn item carries <paramref name="perk"/>.</summary>
    public bool Has(GearPerk perk)
    {
        foreach (var i in _worn) if (i != null && i.Perk == perk) return true;
        return false;
    }

    private int Sum(Func<ItemDef, int> f)
    {
        int s = 0;
        foreach (var i in _worn) if (i != null) s += f(i);
        return s;
    }
}
