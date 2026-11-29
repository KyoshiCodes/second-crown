using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// Townsfolk for the living board (ambient walkers): a villager with a water bucket, a porter with a sack on their
/// back, and a woodcutter with a log on the shoulder. They use the normal humanoid rig and clips (idle, walk, plus
/// ready / attack so every Unit has the same four), wear stages and snow caps, but they are not in
/// <see cref="Kinds"/>: never exported, not in the gallery, never in the skirmish.
/// </summary>
public static partial class UnitFactory
{
    public static readonly string[] LifeKinds = { "Villager", "Porter", "Woodcutter" };

    public static Unit CreateLife(string kind) => kind switch
    {
        "Villager" => Villager(),
        "Porter" => Porter(),
        "Woodcutter" => Woodcutter(),
        _ => null,
    };

    /// <summary>Straw hat (brim + crown) with a snow cap.</summary>
    private static void StrawHat(Body b)
    {
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "HatBrim", 0.058f, 0.058f, 0.006f, new Vector3(0f, top - 0.014f, 0f), "wheat", 9);
        Cyl(b.Head, "HatCrown", 0.026f, 0.034f, 0.026f, new Vector3(0f, top - 0.002f, 0f), "thatch", 8);
        SnowSlab(b.Head, "SnowHead", new Vector3(0f, top + 0.012f, 0f), new Vector2(0.06f, 0.06f), 0.02f);
    }

    private static Unit Villager()
    {
        var u = NewUnit("Villager", 0.22f);
        var b = Humanoid(u, "farm_silo", "trousers");
        StrawHat(b);
        Box(b.Torso, "Apron", new Vector3(0.07f, 0.08f, 0.008f), new Vector3(0f, 0.035f, 0.033f), "whitewash");

        // Water bucket hanging from the right hand
        var bucket = b.Weapon = Group(b.HandR, "Bucket", new Vector3(0f, -0.012f, 0.004f));
        Box(bucket, "Handle", new Vector3(0.004f, 0.03f, 0.004f), new Vector3(0f, -0.012f, 0f), "metal");
        u.StrikeNode = Cyl(bucket, "Pail", 0.026f, 0.021f, 0.036f, new Vector3(0f, -0.045f, 0f), "lumber_wood", 8);
        Cyl(bucket, "Band", 0.027f, 0.027f, 0.006f, new Vector3(0f, -0.036f, 0f), "metal", 8);
        Cyl(bucket, "Water", 0.022f, 0.022f, 0.003f, new Vector3(0f, -0.028f, 0f), "water", 8);

        b.ArmR.RotationDegrees = new Vector3(0f, 0f, 6f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 30f, armSwingR: 6f);
        var (ready, attack) = HumanCombat(u, b, ThrustPoses(b, twoHanded: false), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    private static Unit Porter()
    {
        var u = NewUnit("Porter", 0.2f);
        var b = Humanoid(u, "cottage_timber", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Hood", 0.036f, 0.04f, 0.03f, new Vector3(0f, top - 0.012f, -0.004f), "fence", 7);
        SnowSlab(b.Head, "SnowHead", new Vector3(0f, top + 0.004f, -0.004f), new Vector2(0.06f, 0.06f), 0.02f);
        // A full sack on the back, strapped across the chest
        Lump(b.Torso, "Sack", 0.05f, new Vector3(0f, 0.07f, -0.06f), new Vector3(1.1f, 1.25f, 0.8f), "farm_silo");
        Box(b.Torso, "Strap", new Vector3(0.012f, 0.12f, 0.066f), new Vector3(0.02f, 0.06f, 0f), "leather", new Vector3(0f, 0f, 28f));

        // Walking staff in the right hand
        var staff = b.Weapon = Group(b.HandR, "Staff", new Vector3(0f, 0f, 0.012f), new Vector3(8f, 0f, 0f));
        u.StrikeNode = Cyl(staff, "Shaft", 0.006f, 0.006f, 0.3f, new Vector3(0f, 0.06f, 0f), "shaft", 5);

        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 28f, armSwingR: 12f, walkLen: 0.74f);
        var (ready, attack) = HumanCombat(u, b, ThrustPoses(b, twoHanded: false), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    private static Unit Woodcutter()
    {
        var u = NewUnit("Woodcutter", 0.21f);
        var b = Humanoid(u, "cloth_ranger", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Cap", 0.034f, 0.04f, 0.022f, new Vector3(0f, top - 0.008f, -0.004f), "fur", 7);
        SnowSlab(b.Head, "SnowHead", new Vector3(0f, top + 0.004f, -0.004f), new Vector2(0.064f, 0.064f), 0.022f);
        // A log balanced on the left shoulder (runs front to back)
        Cyl(b.Torso, "ShoulderLog", 0.024f, 0.024f, 0.2f, new Vector3(-0.05f, TorsoH + 0.022f, -0.01f), "log", 7, new Vector3(90f, 0f, 0f));
        Cyl(b.Torso, "LogEnd", 0.019f, 0.019f, 0.004f, new Vector3(-0.05f, TorsoH + 0.022f, 0.091f), "sawdust", 7, new Vector3(90f, 0f, 0f));

        // Axe in the right hand
        var axe = b.Weapon = Group(b.HandR, "Axe", new Vector3(0f, 0f, 0.012f), new Vector3(14f, 0f, 0f));
        Cyl(axe, "Haft", 0.005f, 0.005f, 0.17f, new Vector3(0f, 0.03f, 0f), "shaft", 5);
        u.StrikeNode = Box(axe, "Head", new Vector3(0.008f, 0.03f, 0.04f), new Vector3(0f, 0.105f, 0.016f), "metal");

        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 4f, armSwingR: 22f);
        var (ready, attack) = HumanCombat(u, b, SwingPoses(b, twoHanded: false), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }
}
