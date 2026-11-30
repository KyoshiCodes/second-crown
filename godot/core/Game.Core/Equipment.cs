using System.Collections.Generic;

namespace GameCore;

public enum EquipSlot { Weapon, Shield, Head, Body }

/// <summary>A piece of gear. Bonuses are whole numbers; <see cref="Speed"/> (weapons only) is ticks between swings.</summary>
public sealed record ItemDef(string Id, string Name, EquipSlot Slot, int Attack, int Strength, int Defence, int Speed = 0)
{
    /// <summary>Simple "is this better" score used for auto-equip.</summary>
    public int Score => Attack + Strength + Defence;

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
    };

    private static readonly Dictionary<string, ItemDef> ById = Index();

    private static Dictionary<string, ItemDef> Index()
    {
        var d = new Dictionary<string, ItemDef>();
        foreach (var i in All) d[i.Id] = i;
        return d;
    }

    public static ItemDef? Find(string? id) => id != null && ById.TryGetValue(id, out var i) ? i : null;
}

/// <summary>What the hero wears: one item (or nothing) per slot.</summary>
public sealed class Equipment
{
    public static readonly EquipSlot[] Slots = { EquipSlot.Weapon, EquipSlot.Shield, EquipSlot.Head, EquipSlot.Body };

    /// <summary>Ticks between swings with no weapon.</summary>
    public const int UnarmedSpeed = 4;

    private readonly ItemDef?[] _worn = new ItemDef?[Slots.Length];

    public ItemDef? this[EquipSlot slot] => _worn[(int)slot];

    /// <summary>Puts <paramref name="item"/> in its slot; returns what was there.</summary>
    public ItemDef? Equip(ItemDef item)
    {
        var old = _worn[(int)item.Slot];
        _worn[(int)item.Slot] = item;
        return old;
    }

    public void Clear(EquipSlot slot) => _worn[(int)slot] = null;

    /// <summary>True when <paramref name="item"/> beats what is in its slot.</summary>
    public bool IsUpgrade(ItemDef item) => item.Score > (this[item.Slot]?.Score ?? -1);

    public int Attack => Sum(i => i.Attack);
    public int Strength => Sum(i => i.Strength);
    public int Defence => Sum(i => i.Defence);
    public int Speed => this[EquipSlot.Weapon] is { Speed: > 0 } w ? w.Speed : UnarmedSpeed;

    private int Sum(System.Func<ItemDef, int> f)
    {
        int s = 0;
        foreach (var i in _worn) if (i != null) s += f(i);
        return s;
    }
}
