using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// The rest of the live game's units: Banner, Warden, Ranger, Champion, Halberdier, Cedar Stalker, Reef Raider,
/// Ironclad (foot) and Cavalry, Outrider, Lancer, Dune Lancer, Horse Archer (mounted). Same rigs, wear props and clip
/// rules as the first seven (idle, walk, ready, attack; every clip of one unit animates the same nodes).
/// The existing Scout stays as its own prototype; Outrider is the live game's light scout horse.
/// </summary>
public static partial class UnitFactory
{
    /// <summary>Kinds that sit on a horse (taller: omen height, selection framing).</summary>
    public static bool Mounted(string kind) =>
        kind is "Scout" or "Knight" or "Cavalry" or "Outrider" or "Lancer" or "DuneLancer" or "HorseArcher";

    /// <summary>Display names for the panels (the live game's names).</summary>
    public static string Display(string kind) => kind switch
    {
        "CedarStalker" => "Cedar Stalker",
        "ReefRaider" => "Reef Raider",
        "DuneLancer" => "Dune Lancer",
        "HorseArcher" => "Horse Archer",
        "Catapult" => "Catapult (Siege Engine)",
        _ => kind,
    };

    // ================================================================ foot

    /// <summary>Colour guard: kettle helm, red tunic, a standard with a fluttering three-piece flag (jabs with the finial).</summary>
    private static Unit Banner()
    {
        var u = NewUnit("Banner", 0.28f);
        var b = Humanoid(u, "keep_banner", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "KettleHat", 0.026f, 0.034f, 0.026f, new Vector3(0f, top - 0.012f, 0f), "steel", 7);
        Cyl(b.Head, "KettleBrim", 0.05f, 0.05f, 0.006f, new Vector3(0f, top - 0.024f, 0f), "steel", 8);
        SnowSlab(b.Head, "SnowHat", new Vector3(0f, top + 0.001f, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "Tabard", new Vector3(0.075f, 0.1f, 0.008f), new Vector3(0f, 0.045f, 0.033f), "keep_gold");
        Box(b.Torso, "Baldric", new Vector3(0.012f, 0.13f, 0.068f), new Vector3(0f, 0.06f, 0f), "leather", new Vector3(0f, 0f, -36f));
        Box(b.Hips, "Sword", new Vector3(0.008f, 0.09f, 0.012f), new Vector3(-0.05f, -0.03f, 0.01f), "steel", new Vector3(20f, 0f, 8f));

        var std = b.Weapon = Group(b.HandR, "Standard", new Vector3(0f, 0f, 0.012f), new Vector3(8f, 0f, 0f));
        Cyl(std, "Pole", 0.0065f, 0.0065f, 0.62f, new Vector3(0f, 0.2f, 0f), "shaft", 5);
        Box(std, "Crossbar", new Vector3(0.008f, 0.008f, 0.012f), new Vector3(0f, 0.46f, 0f), "keep_gold");
        u.StrikeNode = Cyl(std, "Finial", 0f, 0.013f, 0.045f, new Vector3(0f, 0.53f, 0f), "keep_gold", 4);
        var segs = new Node3D[3];
        Node3D s = Group(std, "Flag", new Vector3(0.004f, 0.4f, 0f));
        for (int i = 0; i < 3; i++)
        {
            var next = Group(s, $"FlagSeg{i}", new Vector3(i == 0 ? 0f : 0.05f, 0f, 0f));
            var cloth = Box(next, "Cloth", new Vector3(0.05f, 0.11f - i * 0.012f, 0.006f), new Vector3(0.025f, 0f, 0f), i == 1 ? "keep_gold" : "keep_banner");
            if (i == 2) Wear.IntactOnly(cloth);
            segs[i] = s = next;
        }

        b.ArmR.RotationDegrees = new Vector3(-14f, 0f, 4f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 30f, armSwingR: 10f);
        var (ready, attack) = HumanCombat(u, b, ThrustPoses(b, twoHanded: true), Default);
        AddFlutter(u, segs, idle, walk, ready, attack);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Hold guard: sallet with visor, mail skirt, tall tower shield, arming sword.</summary>
    private static Unit Warden()
    {
        var u = NewUnit("Warden", 0.25f);
        var b = Humanoid(u, "cloth_warden", "steel");
        b.Rig.Scale = Vector3.One * 1.04f;
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Sallet", 0.03f, 0.042f, 0.042f, new Vector3(0f, top - 0.016f, -0.004f), "steel", 8);
        Box(b.Head, "SalletTail", new Vector3(0.05f, 0.012f, 0.03f), new Vector3(0f, top - 0.036f, -0.032f), "steel", new Vector3(-20f, 0f, 0f));
        Box(b.Head, "Visor", new Vector3(0.05f, 0.022f, 0.01f), new Vector3(0f, top - 0.034f, 0.038f), "steel");
        Box(b.Head, "VisorSlit", new Vector3(0.04f, 0.004f, 0.004f), new Vector3(0f, top - 0.03f, 0.044f), "keep_slit");
        SnowSlab(b.Head, "SnowSallet", new Vector3(0f, top + 0.005f, -0.004f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "MailSkirt", new Vector3(0.1f, 0.03f, 0.066f), new Vector3(0f, -0.004f, 0f), "steel");
        Box(b.Torso, "Surcoat", new Vector3(0.1f, 0.08f, 0.066f), new Vector3(0f, 0.05f, 0f), "cloth_warden");
        Box(b.Torso, "Badge", new Vector3(0.028f, 0.028f, 0.004f), new Vector3(0f, 0.065f, 0.034f), "keep_gold", new Vector3(0f, 0f, 45f));

        var shield = Group(b.ArmL, "TowerShield", new Vector3(-0.026f, -0.06f, 0.014f));
        Box(shield, "Board", new Vector3(0.01f, 0.17f, 0.09f), Vector3.Zero, "cloth_warden");
        Box(shield, "RimTop", new Vector3(0.012f, 0.012f, 0.094f), new Vector3(0f, 0.085f, 0f), "steel");
        Box(shield, "RimBottom", new Vector3(0.012f, 0.012f, 0.094f), new Vector3(0f, -0.085f, 0f), "steel");
        Box(shield, "Emblem", new Vector3(0.012f, 0.04f, 0.04f), new Vector3(-0.001f, 0.02f, 0f), "keep_gold", new Vector3(45f, 0f, 0f));
        var gash = Wear.Group(shield, WearStage.Damaged);
        Box(gash, "Gash", new Vector3(0.014f, 0.06f, 0.012f), new Vector3(-0.002f, -0.03f, 0.02f), "scorch", new Vector3(30f, 0f, 0f));

        var sword = b.Weapon = Group(b.HandR, "Sword", new Vector3(0f, 0f, 0.01f), new Vector3(10f, 0f, 0f));
        Box(sword, "Grip", new Vector3(0.01f, 0.035f, 0.01f), Vector3.Zero, "leather");
        Box(sword, "Guard", new Vector3(0.012f, 0.01f, 0.05f), new Vector3(0f, 0.02f, 0f), "steel");
        Box(sword, "Blade", new Vector3(0.006f, 0.14f, 0.016f), new Vector3(0f, 0.095f, 0f), "steel");
        u.StrikeNode = Cyl(sword, "Tip", 0f, 0.009f, 0.02f, new Vector3(0f, 0.175f, 0f), "steel", 4);

        b.ArmL.RotationDegrees = new Vector3(-24f, 0f, -6f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 14f, armSwingR: 28f, walkLen: 0.74f);
        var (ready, attack) = HumanCombat(u, b, SwingPoses(b, twoHanded: false), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Field bowman: long green cloak, wide-brimmed hat with a feather, longbow, quiver at the hip.</summary>
    private static Unit Ranger()
    {
        var u = NewUnit("Ranger", 0.33f);
        var b = Humanoid(u, "cloth_ranger", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "HatCrown", 0.026f, 0.034f, 0.03f, new Vector3(0f, top - 0.008f, 0f), "leather", 7);
        Cyl(b.Head, "HatBrim", 0.058f, 0.058f, 0.006f, new Vector3(0f, top - 0.022f, 0f), "leather", 9);
        Box(b.Head, "Feather", new Vector3(0.006f, 0.05f, 0.014f), new Vector3(0.028f, top + 0.01f, -0.01f), "keep_banner", new Vector3(-20f, 0f, -18f));
        SnowSlab(b.Head, "SnowHat", new Vector3(0f, top + 0.007f, 0f), new Vector2(0.06f, 0.06f), 0.02f);
        Box(b.Torso, "Cloak", new Vector3(0.1f, 0.15f, 0.012f), new Vector3(0f, 0.03f, -0.036f), "cloth_ranger", new Vector3(-8f, 0f, 0f));
        Box(b.Torso, "Hood", new Vector3(0.07f, 0.03f, 0.03f), new Vector3(0f, 0.105f, -0.03f), "cloth_ranger");
        Box(b.Torso, "BeltTrim", new Vector3(0.102f, 0.016f, 0.066f), new Vector3(0f, 0.018f, 0f), "leather");
        Box(b.Torso, "BeltClasp", new Vector3(0.018f, 0.018f, 0.008f), new Vector3(0f, 0.018f, 0.035f), "keep_gold");
        var quiver = Group(b.Hips, "Quiver", new Vector3(0.05f, -0.02f, -0.01f), new Vector3(-20f, 0f, 10f));
        Cyl(quiver, "Tube", 0.015f, 0.015f, 0.09f, Vector3.Zero, "leather", 6);
        for (int i = 0; i < 3; i++)
            Box(quiver, $"Fletch{i}", new Vector3(0.008f, 0.025f, 0.008f), new Vector3(-0.007f + i * 0.007f, 0.055f, 0f), "farm_trim");

        var bow = b.Weapon = Group(b.HandL, "Longbow", new Vector3(0f, 0f, 0.015f), new Vector3(14f, 0f, 0f));
        Box(bow, "Grip", new Vector3(0.01f, 0.04f, 0.012f), Vector3.Zero, "leather");
        Box(bow, "LimbUp", new Vector3(0.008f, 0.16f, 0.01f), new Vector3(0f, 0.095f, 0.012f), "shaft", new Vector3(10f, 0f, 0f));
        Box(bow, "LimbDown", new Vector3(0.008f, 0.16f, 0.01f), new Vector3(0f, -0.095f, 0.012f), "shaft", new Vector3(-10f, 0f, 0f));
        Box(bow, "String", new Vector3(0.003f, 0.34f, 0.003f), new Vector3(0f, 0f, -0.002f), "farm_trim");
        u.StrikeNode = bow;
        u.Strike = StrikeKind.Arrow;
        u.Range = 1.45f;

        b.ArmL.RotationDegrees = new Vector3(-14f, 0f, -5f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 18f, armSwingR: 32f, walkLen: 0.64f);
        var (ready, attack) = HumanCombat(u, b, ShootPoses(b), new Timeline(0.55f, 0.6f, 0.72f, 0.58f, 1.5f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>The named blade: taller, crowned helm, purple surcoat and cape with gold trim, two-handed greatsword.</summary>
    private static Unit Champion()
    {
        var u = NewUnit("Champion", 0.3f);
        var b = Humanoid(u, "cloth_champion", "steel");
        b.Rig.Scale = Vector3.One * 1.12f;
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Helm", 0.034f, 0.039f, 0.05f, new Vector3(0f, top - 0.022f, 0f), "steel", 8);
        Box(b.Head, "Visor", new Vector3(0.05f, 0.005f, 0.006f), new Vector3(0f, top - 0.022f, 0.038f), "keep_slit");
        Cyl(b.Head, "Circlet", 0.041f, 0.041f, 0.01f, new Vector3(0f, top - 0.002f, 0f), "keep_gold", 8);
        for (int i = 0; i < 4; i++)
        {
            float a = i * Mathf.Tau / 4f + 0.4f;
            Cyl(b.Head, $"CrownPoint{i}", 0f, 0.007f, 0.018f, new Vector3(Mathf.Cos(a) * 0.036f, top + 0.012f, Mathf.Sin(a) * 0.036f), "keep_gold", 4);
        }
        SnowSlab(b.Head, "SnowHelm", new Vector3(0f, top + 0.004f, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "Surcoat", new Vector3(0.1f, 0.1f, 0.066f), new Vector3(0f, 0.05f, 0f), "cloth_champion");
        Box(b.Torso, "Trim", new Vector3(0.102f, 0.012f, 0.068f), new Vector3(0f, 0.004f, 0f), "keep_gold");
        Box(b.Torso, "Lion", new Vector3(0.03f, 0.035f, 0.004f), new Vector3(0f, 0.065f, 0.034f), "keep_gold");
        Box(b.Torso, "Cape", new Vector3(0.1f, 0.17f, 0.01f), new Vector3(0f, 0.02f, -0.038f), "cloth_champion", new Vector3(-7f, 0f, 0f));
        Box(b.Torso, "CapeTrim", new Vector3(0.102f, 0.016f, 0.012f), new Vector3(0f, -0.062f, -0.048f), "keep_gold", new Vector3(-7f, 0f, 0f));
        Box(b.ArmL, "PauldronL", new Vector3(0.038f, 0.032f, 0.04f), new Vector3(-0.006f, -0.006f, 0f), "steel");
        Box(b.ArmR, "PauldronR", new Vector3(0.038f, 0.032f, 0.04f), new Vector3(0.006f, -0.006f, 0f), "steel");

        var sword = b.Weapon = Group(b.HandR, "Greatsword", new Vector3(0f, 0f, 0.01f), new Vector3(12f, 0f, 0f));
        Box(sword, "Grip", new Vector3(0.011f, 0.06f, 0.011f), new Vector3(0f, -0.006f, 0f), "leather");
        Sphere(sword, "Pommel", 0.011f, new Vector3(0f, -0.04f, 0f), "keep_gold");
        Box(sword, "Guard", new Vector3(0.012f, 0.012f, 0.07f), new Vector3(0f, 0.028f, 0f), "keep_gold");
        Box(sword, "Blade", new Vector3(0.007f, 0.24f, 0.02f), new Vector3(0f, 0.152f, 0f), "steel");
        u.StrikeNode = Cyl(sword, "Tip", 0f, 0.011f, 0.025f, new Vector3(0f, 0.285f, 0f), "steel", 4);
        u.ClashScale = 1.3f;

        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 28f, armSwingR: 18f, walkLen: 0.72f);
        var (ready, attack) = HumanCombat(u, b, SwingPoses(b, twoHanded: true), new Timeline(0.4f, 0.52f, 0.66f, 0.48f, 1.0f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Crown Marches polearm: striped yellow-and-red doublet, crested morion, halberd (axe, spike and top point).</summary>
    private static Unit Halberdier()
    {
        var u = NewUnit("Halberdier", 0.27f);
        var b = Humanoid(u, "cloth_halberd", "keep_banner");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Morion", 0.024f, 0.038f, 0.03f, new Vector3(0f, top - 0.012f, 0f), "steel", 8);
        Box(b.Head, "MorionBrim", new Vector3(0.09f, 0.006f, 0.07f), new Vector3(0f, top - 0.026f, 0f), "steel");
        Box(b.Head, "Crest", new Vector3(0.008f, 0.02f, 0.06f), new Vector3(0f, top + 0.008f, 0f), "steel");
        SnowSlab(b.Head, "SnowMorion", new Vector3(0f, top + 0.003f, 0f), new Vector2(0.05f, 0.06f), 0.02f);
        foreach (float x in new[] { -0.03f, 0.03f })
            Box(b.Torso, $"Stripe{x:0.00}", new Vector3(0.016f, 0.1f, 0.064f), new Vector3(x, 0.055f, 0f), "keep_banner");
        Box(b.Torso, "Collar", new Vector3(0.07f, 0.014f, 0.05f), new Vector3(0f, TorsoH - 0.004f, 0f), "farm_trim");

        var hal = b.Weapon = Group(b.HandR, "Halberd", new Vector3(0f, 0f, 0.012f), new Vector3(14f, 0f, 0f));
        Cyl(hal, "Shaft", 0.006f, 0.006f, 0.48f, new Vector3(0f, 0.12f, 0f), "shaft", 5);
        Box(hal, "Axe", new Vector3(0.006f, 0.058f, 0.052f), new Vector3(0f, 0.33f, 0.027f), "steel");
        Box(hal, "Spike", new Vector3(0.005f, 0.012f, 0.03f), new Vector3(0f, 0.33f, -0.02f), "steel", new Vector3(-15f, 0f, 0f));
        u.StrikeNode = Cyl(hal, "Point", 0f, 0.01f, 0.05f, new Vector3(0f, 0.385f, 0f), "steel", 4);
        Box(hal, "Tassel", new Vector3(0.012f, 0.02f, 0.012f), new Vector3(0f, 0.29f, 0f), "keep_banner");

        b.ArmR.RotationDegrees = new Vector3(-16f, 0f, 4f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 30f, armSwingR: 16f);
        var (ready, attack) = HumanCombat(u, b, SwingPoses(b, twoHanded: true), new Timeline(0.4f, 0.52f, 0.66f, 0.48f, 1.0f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Cedar Kin forest skirmisher: bark-brown hood with leafy mantle, javelins, a knife at the belt.</summary>
    private static Unit CedarStalker()
    {
        var u = NewUnit("CedarStalker", 0.36f);
        var b = Humanoid(u, "cloth_stalker", "cloth_ranger");
        float top = b.HeadTop - TorsoH;
        Sphere(b.Head, "Hood", HeadR * 1.14f, new Vector3(0f, top - HeadR - 0.002f, -0.008f), "cloth_stalker");
        Box(b.Head, "Face", new Vector3(0.04f, 0.035f, 0.01f), new Vector3(0f, top - HeadR - 0.004f, 0.032f), "skin");
        Box(b.Head, "Paint", new Vector3(0.042f, 0.008f, 0.004f), new Vector3(0f, top - HeadR + 0.004f, 0.038f), "leaf");
        SnowSlab(b.Head, "SnowHood", new Vector3(0f, top - 0.004f, -0.006f), new Vector2(0.06f, 0.065f), 0.022f);
        for (int i = 0; i < 4; i++)
            Lump(b.Torso, $"Leaf{i}", 0.026f, new Vector3(-0.04f + i * 0.027f, TorsoH - 0.01f, -0.012f), new Vector3(1.2f, 0.6f, 1.1f), i % 2 == 0 ? "leaf" : "pine", i * 40f);
        Box(b.Torso, "Mantle", new Vector3(0.1f, 0.06f, 0.012f), new Vector3(0f, 0.08f, -0.036f), "leaf", new Vector3(-10f, 0f, 0f));
        Box(b.Hips, "Knife", new Vector3(0.008f, 0.05f, 0.012f), new Vector3(0.052f, -0.02f, 0.01f), "steel", new Vector3(10f, 0f, -8f));
        var bundle = Group(b.Torso, "Bundle", new Vector3(0.015f, 0.05f, -0.045f), new Vector3(-8f, 0f, -18f));
        for (int i = 0; i < 2; i++)
        {
            Cyl(bundle, $"Spare{i}", 0.004f, 0.004f, 0.22f, new Vector3(-0.005f + i * 0.01f, 0.03f, 0f), "shaft", 4);
            Cyl(bundle, $"SpareTip{i}", 0f, 0.007f, 0.022f, new Vector3(-0.005f + i * 0.01f, 0.15f, 0f), "steel", 4);
        }

        var jav = b.Weapon = Group(b.HandR, "Javelin", new Vector3(0f, 0f, 0.012f), new Vector3(10f, 0f, 0f));
        Cyl(jav, "Shaft", 0.0045f, 0.0045f, 0.3f, new Vector3(0f, 0.06f, 0f), "shaft", 4);
        u.StrikeNode = Cyl(jav, "Tip", 0f, 0.009f, 0.035f, new Vector3(0f, 0.225f, 0f), "steel", 4);
        u.Ammo = jav;
        u.Strike = StrikeKind.Javelin;
        u.Range = 1.3f;

        b.ArmR.RotationDegrees = new Vector3(-10f, 0f, 4f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 36f, armSwingR: 26f, walkLen: 0.56f);
        var (ready, attack) = HumanCombat(u, b, ThrowPoses(b), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Tide Clans boarder: striped shirt, red bandana, bare forearms, bearded boarding axe and a white salt shield.</summary>
    private static Unit ReefRaider()
    {
        var u = NewUnit("ReefRaider", 0.31f);
        var b = Humanoid(u, "cloth_reef", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Bandana", 0.036f, 0.037f, 0.022f, new Vector3(0f, top - 0.014f, 0f), "keep_banner", 7);
        Box(b.Head, "Knot", new Vector3(0.016f, 0.03f, 0.008f), new Vector3(0.01f, top - 0.03f, -0.036f), "keep_banner", new Vector3(0f, 0f, 20f));
        Box(b.Head, "Beard", new Vector3(0.036f, 0.02f, 0.014f), new Vector3(0f, top - 0.06f, 0.026f), "horse_mane");
        SnowSlab(b.Head, "SnowBandana", new Vector3(0f, top - 0.003f, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        foreach (float y in new[] { 0.03f, 0.065f, 0.1f })
            Box(b.Torso, $"Stripe{y:0.00}", new Vector3(0.097f, 0.012f, 0.062f), new Vector3(0f, y, 0f), "salt");
        foreach (var arm in new[] { b.ArmL, b.ArmR })
            Box(arm, "Forearm", new Vector3(0.024f, 0.045f, 0.026f), new Vector3(0f, -0.075f, 0f), "skin");
        Box(b.Torso, "Sash", new Vector3(0.102f, 0.018f, 0.066f), new Vector3(0f, 0.02f, 0f), "keep_banner");

        var shield = Group(b.ArmL, "SaltShield", new Vector3(-0.022f, -0.06f, 0.01f), new Vector3(0f, -15f, 90f));
        Cyl(shield, "Board", 0.05f, 0.05f, 0.01f, Vector3.Zero, "salt", 10);
        Cyl(shield, "Band", 0.052f, 0.052f, 0.006f, new Vector3(0f, -0.002f, 0f), "cloth_reef", 10);
        Cyl(shield, "Boss", 0.012f, 0.015f, 0.012f, new Vector3(0f, 0.008f, 0f), "steel", 6);
        var gash = Wear.Group(shield, WearStage.Damaged);
        Box(gash, "Gash", new Vector3(0.046f, 0.012f, 0.012f), new Vector3(0.015f, 0.004f, 0.018f), "scorch", new Vector3(0f, 35f, 0f));

        var axe = b.Weapon = Group(b.HandR, "Axe", new Vector3(0f, 0f, 0.01f), new Vector3(12f, 0f, 0f));
        Cyl(axe, "Haft", 0.006f, 0.006f, 0.2f, new Vector3(0f, 0.07f, 0f), "shaft", 5);
        Box(axe, "Head", new Vector3(0.006f, 0.04f, 0.05f), new Vector3(0f, 0.15f, 0.025f), "steel");
        Box(axe, "Beard", new Vector3(0.006f, 0.025f, 0.02f), new Vector3(0f, 0.125f, 0.04f), "steel", new Vector3(30f, 0f, 0f));
        u.StrikeNode = Box(axe, "Edge", new Vector3(0.008f, 0.045f, 0.006f), new Vector3(0f, 0.15f, 0.052f), "steel");

        b.ArmL.RotationDegrees = new Vector3(-20f, 0f, -6f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 18f, armSwingR: 26f, walkLen: 0.64f);
        var (ready, attack) = HumanCombat(u, b, SwingPoses(b, twoHanded: false), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Iron March plate: full harness, barred great helm, dark tabard, two-handed war hammer. Slow.</summary>
    private static Unit Ironclad()
    {
        var u = NewUnit("Ironclad", 0.22f);
        var b = Humanoid(u, "plate", "plate");
        b.Rig.Scale = Vector3.One * 1.06f;
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "GreatHelm", 0.038f, 0.04f, 0.06f, new Vector3(0f, top - 0.03f, 0f), "plate", 8);
        Cyl(b.Head, "HelmTop", 0.022f, 0.038f, 0.014f, new Vector3(0f, top + 0.007f, 0f), "plate", 8);
        for (int i = 0; i < 3; i++)
            Box(b.Head, $"Bar{i}", new Vector3(0.005f, 0.03f, 0.005f), new Vector3(-0.012f + i * 0.012f, top - 0.034f, 0.039f), "keep_slit");
        Box(b.Head, "EyeSlit", new Vector3(0.05f, 0.006f, 0.006f), new Vector3(0f, top - 0.016f, 0.038f), "keep_slit");
        SnowSlab(b.Head, "SnowHelm", new Vector3(0f, top + 0.014f, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "Breastplate", new Vector3(0.1f, 0.09f, 0.07f), new Vector3(0f, 0.06f, 0f), "plate");
        Box(b.Torso, "Tabard", new Vector3(0.06f, 0.08f, 0.006f), new Vector3(0f, 0.035f, 0.037f), "quarry_dark");
        Box(b.Torso, "TabardTrim", new Vector3(0.062f, 0.012f, 0.008f), new Vector3(0f, 0.002f, 0.037f), "keep_gold");
        Box(b.Torso, "Rivets", new Vector3(0.09f, 0.008f, 0.072f), new Vector3(0f, 0.1f, 0f), "steel");
        Box(b.ArmL, "PauldronL", new Vector3(0.042f, 0.036f, 0.044f), new Vector3(-0.008f, -0.006f, 0f), "plate");
        Box(b.ArmR, "PauldronR", new Vector3(0.042f, 0.036f, 0.044f), new Vector3(0.008f, -0.006f, 0f), "plate");
        foreach (var leg in new[] { b.LegL, b.LegR })
            Box(leg, "Poleyn", new Vector3(0.036f, 0.02f, 0.04f), new Vector3(0f, -0.055f, 0.004f), "steel");

        var ham = b.Weapon = Group(b.HandR, "WarHammer", new Vector3(0f, 0f, 0.012f), new Vector3(12f, 0f, 0f));
        Cyl(ham, "Shaft", 0.0065f, 0.0065f, 0.34f, new Vector3(0f, 0.08f, 0f), "shaft", 5);
        Box(ham, "Head", new Vector3(0.032f, 0.036f, 0.062f), new Vector3(0f, 0.24f, 0.008f), "plate");
        Box(ham, "Spike", new Vector3(0.008f, 0.012f, 0.042f), new Vector3(0f, 0.24f, -0.038f), "steel", new Vector3(-10f, 0f, 0f));
        u.StrikeNode = Box(ham, "Face", new Vector3(0.034f, 0.038f, 0.008f), new Vector3(0f, 0.24f, 0.04f), "steel");
        u.ClashScale = 1.4f;

        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 18f, armSwingR: 14f, walkLen: 0.86f);
        var (ready, attack) = HumanCombat(u, b, SwingPoses(b, twoHanded: true), new Timeline(0.42f, 0.55f, 0.7f, 0.52f, 1.15f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    // ================================================================ mounted

    /// <summary>Fast shock horse: black horse, kettle-helmed rider in a red coat, couched spear.</summary>
    private static Unit Cavalry()
    {
        var u = NewUnit("Cavalry", 0.48f);
        var rig = Group(u, "Rig");
        var h = Horse(rig, "horse_black", "horse_mane", "cloth_cavalry", barded: false);
        var b = Rider(u, rig, "cloth_cavalry", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "KettleHat", 0.026f, 0.034f, 0.028f, new Vector3(0f, top - 0.012f, 0f), "steel", 7);
        Cyl(b.Head, "KettleBrim", 0.05f, 0.05f, 0.006f, new Vector3(0f, top - 0.025f, 0f), "steel", 8);
        SnowSlab(b.Head, "SnowHat", new Vector3(0f, top + 0.002f, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "Jack", new Vector3(0.1f, 0.08f, 0.066f), new Vector3(0f, 0.05f, 0f), "leather");
        Box(b.Torso, "Sash", new Vector3(0.012f, 0.12f, 0.068f), new Vector3(0f, 0.06f, 0f), "keep_gold", new Vector3(0f, 0f, 36f));

        var spear = b.Weapon = Group(b.HandR, "Spear", new Vector3(0f, 0f, 0.012f), new Vector3(15f, 0f, 0f));
        Cyl(spear, "Shaft", 0.006f, 0.006f, 0.44f, new Vector3(0f, 0.13f, 0f), "shaft", 5);
        u.StrikeNode = Cyl(spear, "Tip", 0f, 0.013f, 0.045f, new Vector3(0f, 0.37f, 0f), "steel", 4);
        u.ClashScale = 1.25f;
        u.StepExtents = new Vector3(0.06f, 0.005f, 0.12f);

        HumanWear(b);
        HorseWear(h, barded: false);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.66f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), LancePoses(h, b), CavalrySway(h, b),
            new Timeline(0.4f, 0.52f, 0.66f, 0.5f, 1.15f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Light scout horse: smaller bay with saddlebags, hooded rider in leather, curved sabre (overhead cut).</summary>
    private static Unit Outrider()
    {
        var u = NewUnit("Outrider", 0.52f);
        var rig = Group(u, "Rig");
        rig.Scale = Vector3.One * 0.96f;
        var h = Horse(rig, "horse", "horse_mane", "cloth_ranger", barded: false);
        foreach (float x in new[] { -0.05f, 0.05f })
            Box(h.Root, $"Saddlebag{(x < 0 ? "L" : "R")}", new Vector3(0.02f, 0.04f, 0.05f), new Vector3(x, HorseBodyY + 0.005f, -0.08f), "leather");
        var b = Rider(u, rig, "leather", "trousers");
        float top = b.HeadTop - TorsoH;
        Sphere(b.Head, "Hood", HeadR * 1.12f, new Vector3(0f, top - HeadR - 0.002f, -0.008f), "cloth_ranger");
        Box(b.Head, "Face", new Vector3(0.04f, 0.035f, 0.01f), new Vector3(0f, top - HeadR - 0.004f, 0.032f), "skin");
        SnowSlab(b.Head, "SnowHood", new Vector3(0f, top - 0.004f, -0.006f), new Vector2(0.06f, 0.065f), 0.022f);
        Box(b.Torso, "Cloak", new Vector3(0.09f, 0.11f, 0.01f), new Vector3(0f, 0.04f, -0.036f), "cloth_ranger", new Vector3(-12f, 0f, 0f));

        var sabre = b.Weapon = Group(b.HandR, "Sabre", new Vector3(0f, 0f, 0.01f), new Vector3(10f, 0f, 0f));
        Box(sabre, "Grip", new Vector3(0.01f, 0.035f, 0.01f), Vector3.Zero, "leather");
        Box(sabre, "Guard", new Vector3(0.012f, 0.008f, 0.04f), new Vector3(0f, 0.02f, 0f), "keep_gold");
        Box(sabre, "BladeLow", new Vector3(0.005f, 0.09f, 0.016f), new Vector3(0f, 0.07f, 0f), "steel");
        Box(sabre, "BladeHigh", new Vector3(0.005f, 0.07f, 0.014f), new Vector3(0f, 0.145f, 0.008f), "steel", new Vector3(14f, 0f, 0f));
        u.StrikeNode = Cyl(sabre, "Tip", 0f, 0.008f, 0.018f, new Vector3(0f, 0.185f, 0.016f), "steel", 4);
        u.ClashScale = 1.1f;
        u.StepExtents = new Vector3(0.055f, 0.005f, 0.11f);

        HumanWear(b);
        HorseWear(h, barded: false);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.6f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), CavalrySwingPoses(h, b), CavalrySway(h, b),
            new Timeline(0.4f, 0.52f, 0.66f, 0.49f, 1.05f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Couched lance: green caparison, chapel-de-fer helmet, long lance with a green-and-white pennant.</summary>
    private static Unit Lancer()
    {
        var u = NewUnit("Lancer", 0.42f);
        var rig = Group(u, "Rig");
        rig.Scale = Vector3.One * 1.03f;
        var h = Horse(rig, "horse", "horse_mane", "cloth_lancer", barded: true, bardMat: "cloth_lancer");
        var b = Rider(u, rig, "cloth_lancer", "steel");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Chapel", 0.024f, 0.036f, 0.03f, new Vector3(0f, top - 0.012f, 0f), "steel", 8);
        Cyl(b.Head, "ChapelBrim", 0.054f, 0.048f, 0.01f, new Vector3(0f, top - 0.027f, 0f), "steel", 9);
        SnowSlab(b.Head, "SnowHelm", new Vector3(0f, top + 0.003f, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "Brigandine", new Vector3(0.1f, 0.08f, 0.066f), new Vector3(0f, 0.055f, 0f), "cloth_lancer");
        Box(b.ArmR, "Pauldron", new Vector3(0.036f, 0.03f, 0.038f), new Vector3(0.006f, -0.006f, 0f), "steel");

        var lance = b.Weapon = Group(b.HandR, "Lance", new Vector3(0f, 0f, 0.012f), new Vector3(15f, 0f, 0f));
        Cyl(lance, "Shaft", 0.007f, 0.007f, 0.6f, new Vector3(0f, 0.17f, 0f), "shaft", 5);
        Cyl(lance, "Vamplate", 0.008f, 0.022f, 0.03f, new Vector3(0f, 0.02f, 0f), "steel", 6);
        u.StrikeNode = Cyl(lance, "Tip", 0f, 0.012f, 0.045f, new Vector3(0f, 0.49f, 0f), "steel", 4);
        Box(lance, "PennantA", new Vector3(0.006f, 0.04f, 0.045f), new Vector3(0f, 0.42f, -0.022f), "cloth_lancer");
        Box(lance, "PennantB", new Vector3(0.006f, 0.03f, 0.04f), new Vector3(0f, 0.42f, -0.064f), "farm_trim");
        u.ClashScale = 1.35f;
        u.StepExtents = new Vector3(0.065f, 0.005f, 0.13f);

        HumanWear(b);
        HorseWear(h, barded: true);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.8f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), LancePoses(h, b), CavalrySway(h, b),
            new Timeline(0.42f, 0.54f, 0.68f, 0.52f, 1.3f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Sand Banner light lance: palomino, rider in sand robes with turban and veil, tasselled lance, small round shield.</summary>
    private static Unit DuneLancer()
    {
        var u = NewUnit("DuneLancer", 0.5f);
        var rig = Group(u, "Rig");
        var h = Horse(rig, "horse_sand", "horse_mane", "keep_banner", barded: false);
        foreach (float x in new[] { -0.052f, 0.052f })
        for (int i = 0; i < 3; i++)
            Box(h.Root, $"Tassel{(x < 0 ? "L" : "R")}{i}", new Vector3(0.01f, 0.03f, 0.01f), new Vector3(x, HorseBodyY - 0.01f, -0.04f + i * 0.04f), "keep_gold");
        var b = Rider(u, rig, "cloth_dune", "cloth_dune");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Turban", 0.034f, 0.04f, 0.03f, new Vector3(0f, top - 0.012f, 0f), "cloth_dune", 8);
        Cyl(b.Head, "TurbanWrap", 0.041f, 0.041f, 0.01f, new Vector3(0f, top - 0.02f, 0f), "keep_banner", 8, new Vector3(10f, 0f, 0f));
        Box(b.Head, "Veil", new Vector3(0.044f, 0.024f, 0.01f), new Vector3(0f, top - 0.052f, 0.03f), "cloth_dune");
        SnowSlab(b.Head, "SnowTurban", new Vector3(0f, top + 0.003f, 0f), new Vector2(0.055f, 0.055f), 0.02f);
        Box(b.Torso, "Robe", new Vector3(0.1f, 0.13f, 0.068f), new Vector3(0f, 0.035f, 0f), "cloth_dune");
        Box(b.Torso, "RobeTail", new Vector3(0.09f, 0.08f, 0.01f), new Vector3(0f, -0.01f, -0.04f), "cloth_dune", new Vector3(-20f, 0f, 0f));
        var shield = Group(b.ArmL, "Shield", new Vector3(-0.022f, -0.06f, 0.01f), new Vector3(0f, -15f, 90f));
        Cyl(shield, "Board", 0.04f, 0.04f, 0.008f, Vector3.Zero, "leather", 9);
        Cyl(shield, "Boss", 0.014f, 0.016f, 0.012f, new Vector3(0f, 0.008f, 0f), "keep_gold", 6);

        var lance = b.Weapon = Group(b.HandR, "Lance", new Vector3(0f, 0f, 0.012f), new Vector3(15f, 0f, 0f));
        Cyl(lance, "Shaft", 0.0055f, 0.0055f, 0.52f, new Vector3(0f, 0.15f, 0f), "shaft", 5);
        u.StrikeNode = Cyl(lance, "Tip", 0f, 0.012f, 0.05f, new Vector3(0f, 0.435f, 0f), "steel", 4);
        Box(lance, "Tassel", new Vector3(0.014f, 0.03f, 0.014f), new Vector3(0f, 0.39f, 0f), "keep_banner");
        u.ClashScale = 1.2f;
        u.StepExtents = new Vector3(0.06f, 0.005f, 0.12f);

        HumanWear(b);
        HorseWear(h, barded: false);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.64f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), LancePoses(h, b), CavalrySway(h, b),
            new Timeline(0.4f, 0.52f, 0.66f, 0.5f, 1.15f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    /// <summary>Wind Host mounted bow: steppe pony with a fur saddle cloth, fur-hatted rider, recurve bow, quiver at the hip.</summary>
    private static Unit HorseArcher()
    {
        var u = NewUnit("HorseArcher", 0.5f);
        var rig = Group(u, "Rig");
        rig.Scale = Vector3.One * 0.94f;
        var h = Horse(rig, "horse", "horse_mane", "fur", barded: false);
        var b = Rider(u, rig, "cloth_steppe", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "FurHat", 0.04f, 0.042f, 0.022f, new Vector3(0f, top - 0.014f, 0f), "fur", 8);
        Cyl(b.Head, "HatTop", 0.016f, 0.03f, 0.024f, new Vector3(0f, top + 0.006f, 0f), "keep_banner", 6);
        SnowSlab(b.Head, "SnowHat", new Vector3(0f, top - 0.003f, 0f), new Vector2(0.06f, 0.06f), 0.02f);
        Box(b.Torso, "Coat", new Vector3(0.1f, 0.12f, 0.066f), new Vector3(0f, 0.04f, 0f), "cloth_steppe");
        Box(b.Torso, "CoatTrim", new Vector3(0.012f, 0.12f, 0.068f), new Vector3(0.01f, 0.05f, 0f), "fur", new Vector3(0f, 0f, 10f));
        var quiver = Group(h.Root, "Quiver", new Vector3(0.055f, HorseBodyY + 0.01f, 0.02f), new Vector3(-30f, 0f, 0f));
        Cyl(quiver, "Tube", 0.015f, 0.015f, 0.09f, Vector3.Zero, "leather", 6);
        for (int i = 0; i < 3; i++)
            Box(quiver, $"Fletch{i}", new Vector3(0.008f, 0.025f, 0.008f), new Vector3(-0.007f + i * 0.007f, 0.055f, 0f), "keep_banner");

        var bow = b.Weapon = Group(b.HandL, "Recurve", new Vector3(0f, 0f, 0.015f), new Vector3(14f, 0f, 0f));
        Box(bow, "Grip", new Vector3(0.01f, 0.035f, 0.012f), Vector3.Zero, "leather");
        Box(bow, "LimbUp", new Vector3(0.008f, 0.09f, 0.01f), new Vector3(0f, 0.058f, 0.014f), "shaft", new Vector3(18f, 0f, 0f));
        Box(bow, "TipUp", new Vector3(0.008f, 0.03f, 0.01f), new Vector3(0f, 0.11f, 0.008f), "horse_mane", new Vector3(-30f, 0f, 0f));
        Box(bow, "LimbDown", new Vector3(0.008f, 0.09f, 0.01f), new Vector3(0f, -0.058f, 0.014f), "shaft", new Vector3(-18f, 0f, 0f));
        Box(bow, "TipDown", new Vector3(0.008f, 0.03f, 0.01f), new Vector3(0f, -0.11f, 0.008f), "horse_mane", new Vector3(30f, 0f, 0f));
        Box(bow, "String", new Vector3(0.003f, 0.22f, 0.003f), new Vector3(0f, 0f, -0.002f), "farm_trim");
        u.StrikeNode = bow;
        u.Strike = StrikeKind.Arrow;
        u.Range = 1.35f;
        u.StepExtents = new Vector3(0.055f, 0.005f, 0.11f);

        HumanWear(b);
        HorseWear(h, barded: false);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.62f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), HorseShootPoses(h, b), CavalrySway(h, b),
            new Timeline(0.55f, 0.6f, 0.72f, 0.58f, 1.4f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    // ================================================================ new pose sets

    /// <summary>
    /// Overhead cut (sword, axe, hammer, halberd): blade up in front, raised over the head and back, brought down in
    /// front. Arm angles are absolute and chosen so every step is a short arc (318° ≡ -42°), so the quaternion keys
    /// never take the long way round. <paramref name="twoHanded"/> moves the off hand with the weapon hand.
    /// </summary>
    private static (Pose, Pose, Pose) SwingPoses(Body b, bool twoHanded)
    {
        float aR = b.ArmR.RotationDegrees.X, aL = b.ArmL.RotationDegrees.X, wR = b.Weapon.RotationDegrees.X;
        const float readyArm = 318f, windArm = 165f, hitArm = 290f; // absolute arm pitch
        const float readyW = 72f, windW = 40f, hitW = 190f;          // weapon pitch relative to the arm
        var ready = new Pose { Pos = new Vector3(0f, -0.016f, 0f) }
            .R(b.Torso, new Vector3(8f, 18f, 0f)).R(b.Head, new Vector3(-6f, -16f, 0f))
            .R(b.LegL, new Vector3(-22f, 0f, 0f)).R(b.LegR, new Vector3(16f, 0f, 0f))
            .R(b.ArmR, new Vector3(readyArm - aR, 0f, 0f))
            .R(b.Weapon, new Vector3(readyW - wR, 0f, 0f))
            .R(b.ArmL, twoHanded ? new Vector3(readyArm - aL, 0f, 24f) : new Vector3(-36f - aL, 0f, -4f));
        var windup = new Pose { Pos = new Vector3(0f, 0.006f, -0.018f) }
            .R(b.ArmR, new Vector3(windArm - readyArm, 0f, 0f)).R(b.Weapon, new Vector3(windW - readyW, 0f, 0f))
            .R(b.Torso, new Vector3(-14f, 12f, 0f)).R(b.Head, new Vector3(-4f, -8f, 0f))
            .R(b.ArmL, twoHanded ? new Vector3(windArm - readyArm, 0f, 0f) : new Vector3(-16f, 0f, 0f));
        var strike = new Pose { Pos = new Vector3(0f, -0.024f, 0.065f) }
            .R(b.ArmR, new Vector3(hitArm - readyArm, 0f, 0f)).R(b.Weapon, new Vector3(hitW - readyW, 0f, 0f))
            .R(b.Torso, new Vector3(22f, -30f, 0f)).R(b.Head, new Vector3(-6f, 24f, 0f))
            .R(b.LegL, new Vector3(-14f, 0f, 0f)).R(b.LegR, new Vector3(12f, 0f, 0f))
            .R(b.ArmL, twoHanded ? new Vector3(hitArm - readyArm, 0f, 0f) : new Vector3(18f, 0f, 0f));
        return (ready, windup, strike);
    }

    /// <summary>Mounted overhead cut: the horse gathers and lunges as in <see cref="LancePoses"/>, the rider swings the blade.</summary>
    private static (Pose, Pose, Pose) CavalrySwingPoses(HorseRig h, Body b)
    {
        float aR = b.ArmR.RotationDegrees.X, wR = b.Weapon.RotationDegrees.X;
        const float readyArm = 318f, windArm = 165f, hitArm = 292f;
        const float readyW = 72f, windW = 40f, hitW = 186f;
        var (fl, fr, bl, br) = (h.Legs[0], h.Legs[1], h.Legs[2], h.Legs[3]);
        var ready = new Pose()
            .R(b.Torso, new Vector3(8f, 0f, 0f)).R(b.Head, new Vector3(-6f, 0f, 0f)).R(b.ArmL, new Vector3(-10f, 0f, 0f))
            .R(b.ArmR, new Vector3(readyArm - aR, 0f, 8f)).R(b.Weapon, new Vector3(readyW - wR, 0f, 0f))
            .R(h.Neck, new Vector3(-8f, 0f, 0f)).R(h.Head, new Vector3(4f, 0f, 0f)).R(h.Tail, new Vector3(12f, 0f, 0f));
        var windup = new Pose { Pos = new Vector3(0f, 0.016f, -0.04f) }
            .R(h.Root, new Vector3(-9f, 0f, 0f)).R(h.Neck, new Vector3(-14f, 0f, 0f))
            .R(fl, new Vector3(-36f, 0f, 0f)).R(fr, new Vector3(-32f, 0f, 0f)).R(bl, new Vector3(14f, 0f, 0f)).R(br, new Vector3(14f, 0f, 0f))
            .R(b.ArmR, new Vector3(windArm - readyArm, 0f, 0f)).R(b.Weapon, new Vector3(windW - readyW, 0f, 0f))
            .R(b.Torso, new Vector3(-10f, 10f, 0f)).R(h.Tail, new Vector3(14f, 0f, 0f));
        var strike = new Pose { Pos = new Vector3(0f, 0.014f, 0.1f) }
            .R(h.Root, new Vector3(6f, 0f, 0f))
            .R(fl, new Vector3(-46f, 0f, 0f)).R(fr, new Vector3(-40f, 0f, 0f)).R(bl, new Vector3(36f, 0f, 0f)).R(br, new Vector3(32f, 0f, 0f))
            .R(h.Neck, new Vector3(20f, 0f, 0f)).R(h.Head, new Vector3(-8f, 0f, 0f))
            .R(b.ArmR, new Vector3(hitArm - readyArm, 0f, 0f)).R(b.Weapon, new Vector3(hitW - readyW, 0f, 0f))
            .R(b.Torso, new Vector3(18f, -18f, 0f)).R(b.ArmL, new Vector3(-8f, 0f, 0f));
        return (ready, windup, strike);
    }

    /// <summary>Mounted bow: the rider uses the foot archer's draw and loose; the horse settles and tosses its head on the release.</summary>
    private static (Pose, Pose, Pose) HorseShootPoses(HorseRig h, Body b)
    {
        var (ready, windup, strike) = ShootPoses(b);
        ready.R(h.Neck, new Vector3(-6f, 0f, 0f)).R(h.Tail, new Vector3(10f, 0f, 0f));
        windup.R(h.Neck, new Vector3(-8f, 0f, 0f)).R(h.Legs[0], new Vector3(-8f, 0f, 0f));
        strike.R(h.Root, new Vector3(-4f, 0f, 0f)).R(h.Neck, new Vector3(14f, 6f, 0f)).R(h.Head, new Vector3(-10f, 0f, 0f)).R(h.Tail, new Vector3(16f, 0f, 0f));
        return (ready, windup, strike);
    }

    // ================================================================ cloth flutter on unit clips

    /// <summary>
    /// Adds fluttering rotation tracks (yaw, chained) for <paramref name="segs"/> to every clip, so a carried flag
    /// moves in idle, walk, ready and attack alike and still exports with F8. Whole cycles per clip keep loops seamless.
    /// </summary>
    private static void AddFlutter(Unit u, Node3D[] segs, params Animation[] clips)
    {
        foreach (var a in clips)
        {
            float len = (float)a.Length;
            int cycles = Mathf.Max(1, Mathf.RoundToInt(len * 1.8f));
            int samples = Mathf.Max(16, cycles * 10);
            for (int i = 0; i < segs.Length; i++)
            {
                var n = segs[i];
                var rest = n.RotationDegrees;
                int t = a.AddTrack(Animation.TrackType.Rotation3D);
                string path = n.Name;
                for (var p = n.GetParent(); p != null && p != u; p = p.GetParent()) path = $"{p.Name}/{path}";
                a.TrackSetPath(t, path);
                float amp = 16f + i * 8.5f;
                for (int k = 0; k <= samples; k++)
                {
                    float ph = Mathf.Tau * cycles * k / samples - i * 1.1f;
                    var e = (rest + new Vector3(0f, amp * Mathf.Sin(ph), 0f)) * (Mathf.Pi / 180f);
                    a.RotationTrackInsertKey(t, len * k / samples, Basis.FromEuler(e).GetRotationQuaternion());
                }
            }
        }
    }
}
