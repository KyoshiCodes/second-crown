using System.Collections.Generic;
using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// Low-poly units built from primitives on a pivot rig (Rig / Hips / Torso / Head / ArmL / ArmR / LegL / LegR),
/// with keyframed clips: idle, walk, ready (combat stance) and attack (one shot).
/// Scale: a person is ~0.3 tall, the height of the cottage door.
/// The model faces +Z and stands on y = 0. Snow caps on shoulders / head / horse back are weather props.
/// Worn / damaged props (mud, patches, bandages, scorch) live in Wear_Worn / Wear_Damaged groups on the
/// body parts, so <see cref="Wear.Apply"/> works on units exactly as on buildings.
///
/// Every clip of one unit animates the same set of nodes, so blending between them never leaves a
/// limb stuck in another clip's pose.
/// </summary>
public static partial class UnitFactory
{
    public static readonly string[] Kinds =
    {
        "Militia", "Spearman", "Archer", "Scout", "Skirmisher", "Knight", "Catapult",
        "Banner", "Warden", "Ranger", "Champion", "Halberdier", "CedarStalker", "ReefRaider", "Ironclad",
        "Cavalry", "Outrider", "Lancer", "DuneLancer", "HorseArcher",
    };

    public static Unit Create(string kind) => kind switch
    {
        "Banner" => Banner(),
        "Warden" => Warden(),
        "Ranger" => Ranger(),
        "Champion" => Champion(),
        "Halberdier" => Halberdier(),
        "CedarStalker" => CedarStalker(),
        "ReefRaider" => ReefRaider(),
        "Ironclad" => Ironclad(),
        "Cavalry" => Cavalry(),
        "Outrider" => Outrider(),
        "Lancer" => Lancer(),
        "DuneLancer" => DuneLancer(),
        "HorseArcher" => HorseArcher(),
        "Militia" => Militia(),
        "Spearman" => Spearman(),
        "Archer" => Archer(),
        "Scout" => Scout(),
        "Skirmisher" => Skirmisher(),
        "Knight" => Knight(),
        "Catapult" => Catapult(),
        _ => null,
    };

    // Humanoid proportions
    private const float LegLen = 0.12f;
    private const float HipW = 0.026f;
    private const float TorsoH = 0.11f;
    private const float ShoulderW = 0.06f;
    private const float ArmLen = 0.1f;
    private const float HeadR = 0.034f;

    // Horse proportions
    private const float HorseLeg = 0.135f;
    private const float HorseBodyY = 0.18f;

    private sealed class Body
    {
        public Node3D Rig, Hips, Torso, Head, ArmL, ArmR, HandL, HandR, LegL, LegR, Weapon;
        public float HeadTop => TorsoH + 0.008f + HeadR * 2f;
    }

    private sealed class HorseRig
    {
        public Node3D Root, Neck, Head, Tail;
        public readonly Node3D[] Legs = new Node3D[4]; // FL, FR, BL, BR
    }

    // ================================================================ infantry

    private static Unit Militia()
    {
        var u = NewUnit("Militia", 0.3f);
        var b = Humanoid(u, "cloth_militia", "trousers");
        Cyl(b.Head, "Cap", 0.034f, 0.04f, 0.022f, new Vector3(0f, b.HeadTop - TorsoH - 0.008f, -0.004f), "leather", 7);
        SnowSlab(b.Head, "SnowHead", new Vector3(0f, b.HeadTop - TorsoH + 0.004f, -0.004f), new Vector2(0.064f, 0.064f), 0.022f);
        Box(b.Torso, "Apron", new Vector3(0.07f, 0.07f, 0.008f), new Vector3(0f, 0.04f, 0.033f), "fence");

        // Pitchfork held upright in the right hand
        var fork = b.Weapon = Group(b.HandR, "Pitchfork", new Vector3(0f, 0f, 0.012f), new Vector3(12f, 0f, 0f));
        Cyl(fork, "Shaft", 0.006f, 0.006f, 0.34f, new Vector3(0f, 0.08f, 0f), "shaft", 5);
        Box(fork, "Crossbar", new Vector3(0.045f, 0.008f, 0.008f), new Vector3(0f, 0.25f, 0f), "metal");
        for (int i = 0; i < 3; i++)
            Box(fork, $"Tine{i}", new Vector3(0.005f, 0.05f, 0.005f), new Vector3(-0.018f + i * 0.018f, 0.28f, 0f), "metal");
        u.StrikeNode = fork.GetNode<Node3D>("Tine1");

        b.ArmR.RotationDegrees = new Vector3(-12f, 0f, 4f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 34f, armSwingR: 16f);
        var (ready, attack) = HumanCombat(u, b, ThrustPoses(b, twoHanded: true), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    private static Unit Spearman()
    {
        var u = NewUnit("Spearman", 0.28f);
        var b = Humanoid(u, "cloth_spear", "trousers");
        Box(b.Torso, "Tabard", new Vector3(0.075f, 0.1f, 0.008f), new Vector3(0f, 0.045f, 0.033f), "keep_gold");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Helmet", 0.012f, 0.04f, 0.04f, new Vector3(0f, top - 0.012f, 0f), "steel", 7);
        Cyl(b.Head, "HelmetRim", 0.042f, 0.042f, 0.008f, new Vector3(0f, top - 0.03f, 0f), "steel", 7);
        Box(b.Head, "NoseGuard", new Vector3(0.008f, 0.03f, 0.008f), new Vector3(0f, top - 0.045f, 0.036f), "steel");
        SnowCone(b.Head, "SnowHelmet", new Vector3(0f, top + 0.008f, 0f), 0.04f, 0.04f, 0.6f);

        // Spear in the right hand, round shield on the left arm
        var spear = b.Weapon = Group(b.HandR, "Spear", new Vector3(0f, 0f, 0.012f), new Vector3(18f, 0f, 0f));
        Cyl(spear, "Shaft", 0.006f, 0.006f, 0.46f, new Vector3(0f, 0.12f, 0f), "shaft", 5);
        u.StrikeNode = Cyl(spear, "Head", 0f, 0.014f, 0.05f, new Vector3(0f, 0.375f, 0f), "steel", 4);
        var shield = Group(b.ArmL, "Shield", new Vector3(-0.022f, -0.06f, 0.01f), new Vector3(0f, -15f, 90f));
        Cyl(shield, "Board", 0.055f, 0.055f, 0.01f, Vector3.Zero, "cloth_spear", 10);
        Cyl(shield, "Rim", 0.058f, 0.058f, 0.006f, new Vector3(0f, -0.002f, 0f), "steel", 10);
        Cyl(shield, "Boss", 0.012f, 0.016f, 0.012f, new Vector3(0f, 0.008f, 0f), "keep_gold", 6);
        var dent = Wear.Group(shield, WearStage.Damaged);
        Box(dent, "Gash", new Vector3(0.05f, 0.012f, 0.012f), new Vector3(0.018f, 0.004f, 0.02f), "scorch", new Vector3(0f, 35f, 0f));

        b.ArmR.RotationDegrees = new Vector3(-18f, 0f, 3f);
        b.ArmL.RotationDegrees = new Vector3(-20f, 0f, -6f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 16f, armSwingR: 14f);
        var (ready, attack) = HumanCombat(u, b, ThrustPoses(b, twoHanded: false), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    private static Unit Archer()
    {
        var u = NewUnit("Archer", 0.32f);
        var b = Humanoid(u, "cloth_archer", "trousers");
        float top = b.HeadTop - TorsoH;
        // Hood: slightly larger shell behind the face plus a point
        Sphere(b.Head, "Hood", HeadR * 1.12f, new Vector3(0f, top - HeadR - 0.002f, -0.008f), "cloth_archer");
        Cyl(b.Head, "HoodPoint", 0f, 0.02f, 0.04f, new Vector3(0f, top - 0.02f, -0.03f), "cloth_archer", 5, new Vector3(-55f, 0f, 0f));
        Box(b.Head, "Face", new Vector3(0.04f, 0.035f, 0.01f), new Vector3(0f, top - HeadR - 0.004f, 0.032f), "skin");
        SnowSlab(b.Head, "SnowHood", new Vector3(0f, top - 0.004f, -0.006f), new Vector2(0.06f, 0.065f), 0.022f);
        Box(b.Torso, "Strap", new Vector3(0.012f, 0.13f, 0.065f), new Vector3(0f, 0.06f, 0f), "leather", new Vector3(0f, 0f, 38f));

        // Quiver on the back with fletchings
        var quiver = Group(b.Torso, "Quiver", new Vector3(0.02f, 0.07f, -0.04f), new Vector3(-12f, 0f, -18f));
        Cyl(quiver, "Tube", 0.016f, 0.016f, 0.1f, Vector3.Zero, "leather", 6);
        for (int i = 0; i < 3; i++)
            Box(quiver, $"Fletch{i}", new Vector3(0.008f, 0.03f, 0.008f), new Vector3(-0.007f + i * 0.007f, 0.06f, 0f), "flower");

        // Bow in the left hand: grip, two angled limbs, string
        var bow = b.Weapon = Group(b.HandL, "Bow", new Vector3(0f, 0f, 0.015f), new Vector3(14f, 0f, 0f));
        Box(bow, "Grip", new Vector3(0.01f, 0.04f, 0.012f), Vector3.Zero, "leather");
        Box(bow, "LimbUp", new Vector3(0.008f, 0.12f, 0.01f), new Vector3(0f, 0.075f, 0.012f), "shaft", new Vector3(14f, 0f, 0f));
        Box(bow, "LimbDown", new Vector3(0.008f, 0.12f, 0.01f), new Vector3(0f, -0.075f, 0.012f), "shaft", new Vector3(-14f, 0f, 0f));
        Box(bow, "String", new Vector3(0.003f, 0.27f, 0.003f), new Vector3(0f, 0f, -0.004f), "farm_trim");
        u.StrikeNode = bow;
        u.Strike = StrikeKind.Arrow;
        u.Range = 1.25f;

        b.ArmL.RotationDegrees = new Vector3(-14f, 0f, -5f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 18f, armSwingR: 34f);
        var (ready, attack) = HumanCombat(u, b, ShootPoses(b), new Timeline(0.55f, 0.6f, 0.72f, 0.58f, 1.4f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    private static Unit Skirmisher()
    {
        var u = NewUnit("Skirmisher", 0.34f);
        var b = Humanoid(u, "cloth_skirm", "trousers");
        float top = b.HeadTop - TorsoH;
        // Leather cap with a brim and feather, leather vest, strap
        Cyl(b.Head, "Cap", 0.03f, 0.037f, 0.02f, new Vector3(0f, top - 0.01f, 0f), "leather", 7);
        Cyl(b.Head, "Brim", 0.047f, 0.047f, 0.005f, new Vector3(0f, top - 0.02f, 0f), "leather", 8);
        Box(b.Head, "Feather", new Vector3(0.006f, 0.042f, 0.016f), new Vector3(-0.028f, top + 0.008f, -0.012f), "cloth_skirm", new Vector3(-16f, 0f, 18f));
        SnowSlab(b.Head, "SnowCap", new Vector3(0f, top, 0f), new Vector2(0.05f, 0.05f), 0.02f);
        Box(b.Torso, "Vest", new Vector3(0.1f, 0.07f, 0.066f), new Vector3(0f, 0.075f, 0f), "leather");
        Box(b.Torso, "Strap", new Vector3(0.012f, 0.13f, 0.07f), new Vector3(0f, 0.06f, 0f), "siege_dark", new Vector3(0f, 0f, -38f));

        // Spare javelins on the back
        var bundle = Group(b.Torso, "Bundle", new Vector3(-0.015f, 0.05f, -0.04f), new Vector3(-8f, 0f, 20f));
        for (int i = 0; i < 3; i++)
        {
            Cyl(bundle, $"Spare{i}", 0.004f, 0.004f, 0.22f, new Vector3(-0.008f + i * 0.008f, 0.03f, 0f), "shaft", 4);
            Cyl(bundle, $"SpareTip{i}", 0f, 0.007f, 0.022f, new Vector3(-0.008f + i * 0.008f, 0.15f, 0f), "steel", 4);
        }

        // Javelin in the right hand (it leaves the hand on the throw), buckler on the left forearm
        var jav = b.Weapon = Group(b.HandR, "Javelin", new Vector3(0f, 0f, 0.012f), new Vector3(10f, 0f, 0f));
        Cyl(jav, "Shaft", 0.0045f, 0.0045f, 0.3f, new Vector3(0f, 0.06f, 0f), "shaft", 4);
        u.StrikeNode = Cyl(jav, "Tip", 0f, 0.009f, 0.035f, new Vector3(0f, 0.225f, 0f), "steel", 4);
        u.Ammo = jav;
        u.Strike = StrikeKind.Javelin;
        u.Range = 1.3f;
        var buckler = Group(b.ArmL, "Buckler", new Vector3(-0.02f, -0.065f, 0.01f), new Vector3(0f, -15f, 90f));
        Cyl(buckler, "Board", 0.038f, 0.038f, 0.008f, Vector3.Zero, "siege_wood", 8);
        Cyl(buckler, "Rim", 0.041f, 0.041f, 0.005f, new Vector3(0f, -0.001f, 0f), "steel", 8);
        Cyl(buckler, "Boss", 0.01f, 0.013f, 0.01f, new Vector3(0f, 0.006f, 0f), "steel", 6);
        var bGash = Wear.Group(buckler, WearStage.Damaged);
        Box(bGash, "Gash", new Vector3(0.038f, 0.009f, 0.009f), new Vector3(0.01f, 0.004f, 0.012f), "scorch", new Vector3(0f, 35f, 0f));

        b.ArmR.RotationDegrees = new Vector3(-10f, 0f, 4f);
        b.ArmL.RotationDegrees = new Vector3(-16f, 0f, -6f);
        HumanWear(b);
        var (idle, walk) = HumanClips(u, b, armSwingL: 36f, armSwingR: 26f, walkLen: 0.58f);
        var (ready, attack) = HumanCombat(u, b, ThrowPoses(b), Default);
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    // ================================================================ cavalry

    private static Unit Scout()
    {
        var u = NewUnit("Scout", 0.45f);
        var rig = Group(u, "Rig");
        var h = Horse(rig, "horse", "horse_mane", "cloth_scout", barded: false);

        // Rider (shares the rig, so the horse's bob carries it)
        var b = Rider(u, rig, "cloth_scout", "trousers");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Helm", 0.03f, 0.038f, 0.03f, new Vector3(0f, top - 0.014f, 0f), "steel", 7);
        Box(b.Head, "Plume", new Vector3(0.008f, 0.03f, 0.05f), new Vector3(0f, top + 0.012f, -0.01f), "cloth_scout");
        SnowSlab(b.Head, "SnowHelm", new Vector3(0f, top + 0.001f, 0f), new Vector2(0.06f, 0.06f), 0.022f);
        Box(b.Torso, "Cloak", new Vector3(0.09f, 0.12f, 0.01f), new Vector3(0f, 0.04f, -0.036f), "cloth_scout", new Vector3(-10f, 0f, 0f));

        // Lance with a pennant
        var lance = b.Weapon = Group(b.HandR, "Lance", new Vector3(0f, 0f, 0.012f), new Vector3(15f, 0f, 0f));
        Cyl(lance, "Shaft", 0.006f, 0.006f, 0.5f, new Vector3(0f, 0.15f, 0f), "shaft", 5);
        u.StrikeNode = Cyl(lance, "Tip", 0f, 0.012f, 0.04f, new Vector3(0f, 0.42f, 0f), "steel", 4);
        Box(lance, "Pennant", new Vector3(0.006f, 0.04f, 0.07f), new Vector3(0f, 0.36f, -0.035f), "cloth_scout");
        u.ClashScale = 1.2f;
        u.StepExtents = new Vector3(0.06f, 0.005f, 0.12f);

        HumanWear(b);
        HorseWear(h, barded: false);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.72f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), LancePoses(h, b), CavalrySway(h, b),
            new Timeline(0.4f, 0.52f, 0.66f, 0.5f, 1.2f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    private static Unit Knight()
    {
        var u = NewUnit("Knight", 0.36f);
        var rig = Group(u, "Rig");
        rig.Scale = Vector3.One * 1.08f;
        var h = Horse(rig, "horse_grey", "horse_mane", "barding", barded: true);

        // Rider in mail (steel sleeves and legs) under a white surcoat with a red cross
        var b = Rider(u, rig, "steel", "steel");
        b.ArmL.RotationDegrees = new Vector3(-36f, 0f, -8f);
        Box(b.ArmL, "PauldronL", new Vector3(0.036f, 0.032f, 0.038f), new Vector3(-0.006f, -0.006f, 0f), "steel");
        Box(b.ArmR, "PauldronR", new Vector3(0.036f, 0.032f, 0.038f), new Vector3(0.006f, -0.006f, 0f), "steel");
        Box(b.Torso, "Surcoat", new Vector3(0.1f, 0.1f, 0.066f), new Vector3(0f, 0.05f, 0f), "cloth_knight");
        Box(b.Torso, "CrossV", new Vector3(0.016f, 0.07f, 0.004f), new Vector3(0f, 0.055f, 0.034f), "keep_banner");
        Box(b.Torso, "CrossH", new Vector3(0.06f, 0.016f, 0.004f), new Vector3(0f, 0.07f, 0.034f), "keep_banner");
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "GreatHelm", 0.037f, 0.038f, 0.058f, new Vector3(0f, top - 0.03f, 0f), "steel", 8);
        Cyl(b.Head, "HelmTop", 0.02f, 0.037f, 0.014f, new Vector3(0f, top + 0.006f, 0f), "steel", 8);
        Cyl(b.Head, "HelmBand", 0.04f, 0.04f, 0.008f, new Vector3(0f, top - 0.006f, 0f), "keep_gold", 8);
        Box(b.Head, "EyeSlit", new Vector3(0.05f, 0.006f, 0.006f), new Vector3(0f, top - 0.024f, 0.037f), "keep_slit");
        Box(b.Head, "Crest", new Vector3(0.01f, 0.032f, 0.054f), new Vector3(0f, top + 0.026f, 0f), "keep_gold");
        SnowSlab(b.Head, "SnowHelm", new Vector3(0f, top + 0.013f, 0f), new Vector2(0.05f, 0.05f), 0.02f);

        // Kite shield on the left arm (faces outward), lance with a vamplate guard
        var shield = Group(b.ArmL, "KiteShield", new Vector3(-0.024f, -0.05f, 0.012f), new Vector3(0f, 0f, 0f));
        Box(shield, "Upper", new Vector3(0.009f, 0.082f, 0.070f), Vector3.Zero, "cloth_knight");
        Box(shield, "Lower", new Vector3(0.009f, 0.034f, 0.046f), new Vector3(0f, -0.056f, 0f), "cloth_knight");
        Box(shield, "Point", new Vector3(0.009f, 0.022f, 0.022f), new Vector3(0f, -0.082f, 0f), "cloth_knight");
        Box(shield, "Stripe", new Vector3(0.011f, 0.11f, 0.015f), new Vector3(0f, -0.022f, 0f), "keep_banner");
        Box(shield, "Bar", new Vector3(0.011f, 0.015f, 0.070f), new Vector3(0f, 0.014f, 0f), "keep_banner");
        var gash = Wear.Group(shield, WearStage.Damaged);
        Box(gash, "Gash", new Vector3(0.014f, 0.055f, 0.012f), new Vector3(-0.002f, -0.01f, 0.018f), "scorch", new Vector3(30f, 0f, 0f));

        var lance = b.Weapon = Group(b.HandR, "Lance", new Vector3(0f, 0f, 0.012f), new Vector3(15f, 0f, 0f));
        Cyl(lance, "Shaft", 0.007f, 0.007f, 0.56f, new Vector3(0f, 0.16f, 0f), "shaft", 5);
        Cyl(lance, "Vamplate", 0.008f, 0.024f, 0.035f, new Vector3(0f, 0.02f, 0f), "steel", 6);
        u.StrikeNode = Cyl(lance, "Tip", 0f, 0.012f, 0.045f, new Vector3(0f, 0.46f, 0f), "steel", 4);
        Box(lance, "Pennant", new Vector3(0.006f, 0.04f, 0.08f), new Vector3(0f, 0.39f, -0.04f), "barding");
        u.ClashScale = 1.45f;
        u.StepExtents = new Vector3(0.065f, 0.005f, 0.13f);

        HumanWear(b);
        HorseWear(h, barded: true);
        var (idle, walk) = HorseClips(u, rig, h, b, walkLen: 0.84f);
        var (ready, attack) = CombatClips(u, rig, CavalryTracks(rig, h, b), LancePoses(h, b), CavalrySway(h, b),
            new Timeline(0.42f, 0.54f, 0.68f, 0.52f, 1.35f));
        AddPlayer(u, idle, walk, ready, attack);
        return u;
    }

    // ================================================================ siege

    /// <summary>
    /// Torsion catapult on four wheels. The throwing arm pivots on a rope bundle and, loaded, points
    /// back with the stone in its cup. Attack: the arm whips up against the stop bar and the stone flies.
    /// </summary>
    private static Unit Catapult()
    {
        var u = NewUnit("Catapult", 0.12f);
        var rig = Group(u, "Rig");
        rig.Scale = Vector3.One * 1.15f;
        u.StepExtents = new Vector3(0.16f, 0.005f, 0.20f);
        const float railY = 0.1f, wheelR = 0.075f;

        // Frame: two side rails, end beams with iron brackets, a plank deck
        foreach (var x in new[] { -0.12f, 0.12f })
        {
            Box(rig, x < 0 ? "RailL" : "RailR", new Vector3(0.035f, 0.035f, 0.52f), new Vector3(x, railY, 0f), "siege_wood");
            SnowSlab(rig, x < 0 ? "SnowRailL" : "SnowRailR", new Vector3(x, railY + 0.0175f, 0f), new Vector2(0.036f, 0.5f), 0.024f);
            foreach (var z in new[] { -0.225f, 0.225f })
                Box(rig, $"Bracket{(x < 0 ? "L" : "R")}{(z < 0 ? "B" : "F")}", new Vector3(0.042f, 0.04f, 0.042f), new Vector3(x, railY, z), "metal");
        }
        Box(rig, "BeamFront", new Vector3(0.28f, 0.03f, 0.035f), new Vector3(0f, railY, 0.225f), "siege_dark");
        Box(rig, "BeamBack", new Vector3(0.28f, 0.03f, 0.035f), new Vector3(0f, railY, -0.225f), "siege_dark");
        for (int i = 0; i < 4; i++)
        {
            float pz = -0.16f + i * 0.065f;
            var plank = Box(rig, $"Deck{i}", new Vector3(0.21f, 0.012f, 0.05f), new Vector3(0f, railY - 0.01f, pz), "siege_wood");
            if (i == 1) Wear.IntactOnly(plank); // this plank is gone when damaged
            else SnowSlab(rig, $"SnowDeck{i}", new Vector3(0f, railY - 0.004f, pz), new Vector2(0.19f, 0.045f), 0.016f);
        }

        // Wheels: a pivot per wheel (axis along X) so the move clip can roll them
        var wheels = new Node3D[4];
        int wi = 0;
        foreach (var (x, z) in new[] { (-0.155f, 0.17f), (0.155f, 0.17f), (-0.155f, -0.17f), (0.155f, -0.17f) })
        {
            var w = Group(rig, $"Wheel{wi}", new Vector3(x, wheelR, z));
            Cyl(w, "Rim", wheelR, wheelR, 0.022f, Vector3.Zero, "siege_dark", 9, new Vector3(0f, 0f, 90f));
            Cyl(w, "Tire", wheelR + 0.004f, wheelR + 0.004f, 0.012f, Vector3.Zero, "metal", 9, new Vector3(0f, 0f, 90f));
            Cyl(w, "Hub", 0.02f, 0.02f, 0.032f, Vector3.Zero, "metal", 6, new Vector3(0f, 0f, 90f));
            Box(w, "SpokeA", new Vector3(0.026f, wheelR * 1.7f, 0.012f), Vector3.Zero, "siege_wood");
            Box(w, "SpokeB", new Vector3(0.026f, 0.012f, wheelR * 1.7f), Vector3.Zero, "siege_wood");
            wheels[wi++] = w;
        }

        // Uprights and the stop bar the arm slams into
        const float pivotY = 0.15f, pivotZ = -0.02f;
        foreach (var x in new[] { -0.1f, 0.1f })
        {
            Box(rig, x < 0 ? "PostL" : "PostR", new Vector3(0.03f, 0.22f, 0.03f), new Vector3(x, railY + 0.11f, 0.02f), "siege_wood", new Vector3(-8f, 0f, 0f));
            Box(rig, x < 0 ? "BraceL" : "BraceR", new Vector3(0.022f, 0.16f, 0.022f), new Vector3(x, railY + 0.07f, 0.1f), "siege_dark", new Vector3(38f, 0f, 0f));
        }
        Box(rig, "StopBar", new Vector3(0.24f, 0.03f, 0.035f), new Vector3(0f, pivotY + 0.17f, pivotZ + 0.05f), "siege_dark");
        Box(rig, "StopPad", new Vector3(0.06f, 0.034f, 0.02f), new Vector3(0f, pivotY + 0.165f, pivotZ + 0.03f), "siege_rope");
        SnowSlab(rig, "SnowStopBar", new Vector3(0f, pivotY + 0.185f, pivotZ + 0.05f), new Vector2(0.23f, 0.036f), 0.022f);

        // Torsion bundle (rope skein) on the axle
        Cyl(rig, "Skein", 0.03f, 0.03f, 0.17f, new Vector3(0f, pivotY, pivotZ), "siege_rope", 8, new Vector3(0f, 0f, 90f));
        Cyl(rig, "Axle", 0.012f, 0.012f, 0.24f, new Vector3(0f, pivotY, pivotZ), "metal", 6, new Vector3(0f, 0f, 90f));

        // Winch at the back (grouped under WinchPivot so combat/idle clips crank it)
        var winch = Group(rig, "WinchPivot", new Vector3(0f, railY + 0.035f, -0.2f));
        Cyl(winch, "Winch", 0.022f, 0.022f, 0.2f, Vector3.Zero, "siege_dark", 7, new Vector3(0f, 0f, 90f));
        foreach (var x in new[] { -0.11f, 0.11f })
            Box(winch, x < 0 ? "CrankL" : "CrankR", new Vector3(0.01f, 0.06f, 0.01f), new Vector3(x, 0.02f, 0f), "metal", new Vector3(30f, 0f, 0f));

        // Throwing arm: loaded = pointing back, cup and stone at its end
        var arm = Group(rig, "Arm", new Vector3(0f, pivotY, pivotZ), new Vector3(14f, 0f, 0f));
        Box(arm, "Beam", new Vector3(0.03f, 0.03f, 0.34f), new Vector3(0f, 0f, -0.15f), "siege_wood");
        Box(arm, "Cup", new Vector3(0.075f, 0.022f, 0.075f), new Vector3(0f, 0.012f, -0.31f), "siege_dark");
        Box(arm, "CupRimL", new Vector3(0.008f, 0.02f, 0.075f), new Vector3(-0.034f, 0.03f, -0.31f), "siege_dark");
        Box(arm, "CupRimR", new Vector3(0.008f, 0.02f, 0.075f), new Vector3(0.034f, 0.03f, -0.31f), "siege_dark");
        SnowSlab(arm, "SnowArm", new Vector3(0f, 0.015f, -0.14f), new Vector2(0.032f, 0.22f), 0.02f);
        var stone = Lump(arm, "Stone", 0.036f, new Vector3(0f, 0.052f, -0.31f), new Vector3(1f, 0.9f, 1f), "quarry_rock");
        u.Ammo = stone;
        u.StrikeNode = stone;
        u.Strike = StrikeKind.Stone;
        u.Range = 1.7f;
        u.ClashScale = 1.6f;

        // Wear: patched rail, moss and mud (worn); scorch, splinted arm, broken plank on the ground (damaged)
        var worn = Wear.Group(rig, WearStage.Worn);
        Box(worn, "RailPatch", new Vector3(0.037f, 0.026f, 0.08f), new Vector3(0.12f, railY, 0.05f), "plank_new");
        Box(worn, "Moss", new Vector3(0.037f, 0.012f, 0.12f), new Vector3(-0.12f, railY - 0.016f, -0.12f), "moss");
        Box(worn, "BeamMud", new Vector3(0.282f, 0.014f, 0.037f), new Vector3(0f, railY - 0.01f, 0.225f), "dirt_stain");
        var damaged = Wear.Group(rig, WearStage.Damaged);
        Box(damaged, "Scorch", new Vector3(0.037f, 0.037f, 0.16f), new Vector3(-0.12f, railY, 0.08f), "scorch");
        Box(damaged, "ScorchPost", new Vector3(0.032f, 0.08f, 0.032f), new Vector3(-0.1f, railY + 0.12f, 0.02f), "scorch", new Vector3(-8f, 0f, 0f));
        Box(damaged, "BrokenPlank", new Vector3(0.12f, 0.012f, 0.045f), new Vector3(0.21f, 0.006f, -0.08f), "siege_wood", new Vector3(0f, 32f, 8f));
        var splint = Wear.Group(arm, WearStage.Damaged);
        Box(splint, "Splint", new Vector3(0.036f, 0.012f, 0.1f), new Vector3(0f, 0.02f, -0.1f), "plank_new");
        for (int i = 0; i < 3; i++)
            Box(splint, $"Lash{i}", new Vector3(0.04f, 0.04f, 0.01f), new Vector3(0f, 0.004f, -0.065f - i * 0.035f), "siege_rope");

        // Clips. Move: wheels roll one turn per cycle (circumference / speed), frame rumbles, arm jounces.
        var tracks = new List<Node3D> { rig, arm, winch };
        tracks.AddRange(wheels);
        float roll = Mathf.Tau * (wheelR * 1.15f) / u.BaseSpeed;
        var walk = new ClipBuilder(u, roll, samples: 24);
        walk.Pos(rig, p => new Vector3(0f, 0.010f * Mathf.Abs(Mathf.Sin(4f * p)), 0f));
        walk.Rot(rig, p => new Vector3(2.4f * Mathf.Sin(4f * p), 0f, 3.2f * Mathf.Sin(2f * p)));
        walk.Rot(arm, p => new Vector3(7.5f * Mathf.Sin(4f * p + 0.5f), 0f, 0f));
        walk.Rot(winch, p => new Vector3(8f * Mathf.Sin(4f * p), 0f, 0f));
        foreach (var w in wheels) walk.Rot(w, p => new Vector3(Mathf.RadToDeg(p), 0f, 0f));

        var idle = new ClipBuilder(u, 3.0f);
        idle.Pos(rig, p => new Vector3(0f, 0.002f * Mathf.Sin(p), 0f));
        idle.Rot(rig, p => new Vector3(0.8f * Mathf.Sin(p), 0f, 0f));
        idle.Rot(arm, p => new Vector3(3.5f * Mathf.Sin(p) + 1.5f * Mathf.Sin(3f * p), 0f, 0f)); // skein tension creaks
        idle.Rot(winch, p => new Vector3(10f * Mathf.Sin(p), 0f, 0f));
        foreach (var w in wheels) idle.Rot(w, p => Vector3.Zero);

        var ready = new Pose().R(arm, new Vector3(-12f, 0f, 0f)).R(winch, new Vector3(-90f, 0f, 0f));
        var windup = new Pose { Pos = new Vector3(0f, -0.005f, 0f) }.R(arm, new Vector3(-14f, 0f, 0f)).R(winch, new Vector3(-120f, 0f, 0f));
        var strike = new Pose { Pos = new Vector3(0f, 0.016f, -0.032f) }.R(arm, new Vector3(96f, 0f, 0f)).R(rig, new Vector3(-6f, 0f, 0f));
        foreach (var w in wheels) strike.R(w, new Vector3(-14f, 0f, 0f));
        var sway = new Pose().R(arm, new Vector3(2.5f, 0f, 0f)).R(winch, new Vector3(6f, 0f, 0f));
        var (readyClip, attack) = CombatClips(u, rig, tracks.ToArray(), (ready, windup, strike), sway,
            new Timeline(0.14f, 0.22f, 0.44f, 0.19f, 2.4f));

        AddPlayer(u, idle.Animation, walk.Animation, readyClip, attack);
        return u;
    }

    // ================================================================ shared rigs

    private static Unit NewUnit(string kind, float speed) => new() { Name = kind, Kind = kind, BaseSpeed = speed };

    private static Body Humanoid(Unit u, string cloth, string trousers, Node3D rigParent = null, Vector3 hipOffset = default, bool snowShoulders = true)
    {
        var b = new Body();
        b.Rig = rigParent ?? Group(u, "Rig");
        b.Hips = Group(b.Rig, rigParent == null ? "Hips" : "RiderHips", new Vector3(0f, LegLen, 0f) + hipOffset);

        foreach (var (side, x) in new[] { ("L", -HipW), ("R", HipW) })
        {
            var leg = Group(b.Hips, $"Leg{side}", new Vector3(x, 0f, 0f));
            Box(leg, "Leg", new Vector3(0.032f, LegLen - 0.02f, 0.034f), new Vector3(0f, -(LegLen - 0.02f) / 2f, 0f), trousers);
            Box(leg, "Boot", new Vector3(0.036f, 0.026f, 0.05f), new Vector3(0f, -LegLen + 0.013f, 0.007f), "leather");
            if (side == "L") b.LegL = leg; else b.LegR = leg;
        }

        b.Torso = Group(b.Hips, "Torso");
        Box(b.Torso, "Body", new Vector3(0.095f, TorsoH, 0.06f), new Vector3(0f, TorsoH / 2f, 0f), cloth);
        Box(b.Torso, "Belt", new Vector3(0.1f, 0.016f, 0.064f), new Vector3(0f, 0.012f, 0f), "leather");

        b.Head = Group(b.Torso, "Head", new Vector3(0f, TorsoH, 0f));
        Sphere(b.Head, "Skull", HeadR, new Vector3(0f, HeadR + 0.008f, 0f), "skin");
        Box(b.Head, "Neck", new Vector3(0.024f, 0.012f, 0.024f), new Vector3(0f, 0.004f, 0f), "skin");

        foreach (var (side, x) in new[] { ("L", -ShoulderW), ("R", ShoulderW) })
        {
            var arm = Group(b.Torso, $"Arm{side}", new Vector3(x, TorsoH - 0.012f, 0f));
            Box(arm, "Sleeve", new Vector3(0.026f, ArmLen, 0.028f), new Vector3(0f, -ArmLen / 2f, 0f), cloth);
            var hand = Group(arm, $"Hand{side}", new Vector3(0f, -ArmLen, 0f));
            Box(hand, "Hand", new Vector3(0.024f, 0.022f, 0.024f), Vector3.Zero, "skin");
            if (side == "L") { b.ArmL = arm; b.HandL = hand; } else { b.ArmR = arm; b.HandR = hand; }
        }

        if (snowShoulders)
            SnowSlab(b.Torso, "SnowShoulders", new Vector3(0f, TorsoH, 0f), new Vector2(0.13f, 0.068f), 0.022f);
        return b;
    }

    /// <summary>A seated rider on a horse rig: legs astride, reins arm forward, lance arm raised.</summary>
    private static Body Rider(Unit u, Node3D rig, string cloth, string trousers)
    {
        var b = Humanoid(u, cloth, trousers, rig, new Vector3(0f, HorseBodyY + 0.06f - LegLen, -0.01f), snowShoulders: true);
        b.LegL.RotationDegrees = new Vector3(-45f, 0f, -32f);
        b.LegR.RotationDegrees = new Vector3(-45f, 0f, 32f);
        b.ArmL.RotationDegrees = new Vector3(-40f, 0f, -4f);
        b.ArmR.RotationDegrees = new Vector3(-28f, 0f, 4f);
        return b;
    }

    private static HorseRig Horse(Node3D rig, string coat, string mane, string blanket, bool barded, string bardMat = "barding")
    {
        var h = new HorseRig();
        var horse = h.Root = Group(rig, "Horse");
        const float bodyY = HorseBodyY;
        Box(horse, "Barrel", new Vector3(0.085f, 0.085f, 0.24f), new Vector3(0f, bodyY, 0f), coat);
        Box(horse, "Chest", new Vector3(0.08f, 0.07f, 0.05f), new Vector3(0f, bodyY + 0.005f, 0.13f), coat);
        Box(horse, "Saddle", new Vector3(0.095f, 0.02f, 0.08f), new Vector3(0f, bodyY + 0.05f, -0.005f), "leather");
        Box(horse, "Blanket", new Vector3(0.1f, 0.06f, 0.1f), new Vector3(0f, bodyY + 0.025f, -0.005f), blanket);
        SnowSlab(horse, "SnowRump", new Vector3(0f, bodyY + 0.043f, -0.085f), new Vector2(0.084f, 0.075f), 0.022f);

        int li = 0;
        foreach (var (x, z, tag) in new[] { (-0.03f, 0.09f, "FL"), (0.03f, 0.09f, "FR"), (-0.03f, -0.09f, "BL"), (0.03f, -0.09f, "BR") })
        {
            var leg = Group(horse, $"Leg{tag}", new Vector3(x, HorseLeg, z));
            Box(leg, "Leg", new Vector3(0.024f, HorseLeg, 0.026f), new Vector3(0f, -HorseLeg / 2f, 0f), coat);
            Box(leg, "Hoof", new Vector3(0.028f, 0.018f, 0.03f), new Vector3(0f, -HorseLeg + 0.009f, 0.002f), "horse_mane");
            h.Legs[li++] = leg;
        }

        var neck = h.Neck = Group(horse, "Neck", new Vector3(0f, bodyY + 0.02f, 0.125f), new Vector3(35f, 0f, 0f));
        Box(neck, "NeckMesh", new Vector3(0.042f, 0.12f, 0.05f), new Vector3(0f, 0.05f, 0f), coat);
        Box(neck, "Mane", new Vector3(0.012f, 0.12f, 0.02f), new Vector3(0f, 0.055f, -0.03f), mane);
        SnowSlab(neck, "SnowNeck", new Vector3(0f, 0.055f, -0.032f), new Vector2(0.036f, 0.032f), 0.02f);
        var head = h.Head = Group(neck, "HorseHead", new Vector3(0f, 0.1f, 0f), new Vector3(20f, 0f, 0f));
        Box(head, "Skull", new Vector3(0.04f, 0.045f, 0.1f), new Vector3(0f, 0.0f, 0.035f), coat);
        Box(head, "Muzzle", new Vector3(0.034f, 0.035f, 0.03f), new Vector3(0f, -0.005f, 0.09f), "horse_mane");
        Box(head, "EarL", new Vector3(0.01f, 0.025f, 0.01f), new Vector3(-0.012f, 0.032f, 0f), coat);
        Box(head, "EarR", new Vector3(0.01f, 0.025f, 0.01f), new Vector3(0.012f, 0.032f, 0f), coat);
        var tail = h.Tail = Group(horse, "Tail", new Vector3(0f, bodyY + 0.03f, -0.12f), new Vector3(28f, 0f, 0f));
        Box(tail, "TailMesh", new Vector3(0.022f, 0.12f, 0.018f), new Vector3(0f, -0.06f, 0f), mane);

        if (barded)
        {
            // Caparison: side skirts with gold hems, chest and rump panels; steel chamfron and crinet
            foreach (var side in new[] { -1f, 1f })
            {
                string s = side < 0 ? "L" : "R";
                Box(horse, $"Caparison{s}", new Vector3(0.008f, 0.08f, 0.25f), new Vector3(side * 0.048f, bodyY - 0.035f, -0.005f), bardMat);
                Box(horse, $"Hem{s}", new Vector3(0.01f, 0.01f, 0.25f), new Vector3(side * 0.048f, bodyY - 0.075f, -0.005f), "keep_gold");
            }
            Box(horse, "Peytral", new Vector3(0.09f, 0.05f, 0.008f), new Vector3(0f, bodyY - 0.015f, 0.158f), bardMat);
            Box(horse, "Crupper", new Vector3(0.096f, 0.06f, 0.008f), new Vector3(0f, bodyY - 0.005f, -0.124f), bardMat);
            Box(neck, "Crinet", new Vector3(0.046f, 0.1f, 0.03f), new Vector3(0f, 0.05f, -0.016f), "steel");
            Box(head, "Chamfron", new Vector3(0.044f, 0.02f, 0.085f), new Vector3(0f, 0.016f, 0.04f), "steel");
        }
        return h;
    }

    /// <summary>Mud on boots and a patch on the back (worn); head and arm bandages and a scorch mark (damaged).</summary>
    private static void HumanWear(Body b)
    {
        foreach (var leg in new[] { b.LegL, b.LegR })
        {
            var worn = Wear.Group(leg, WearStage.Worn);
            Box(worn, "BootMud", new Vector3(0.04f, 0.018f, 0.054f), new Vector3(0f, -LegLen + 0.009f, 0.007f), "dirt_stain");
            Box(worn, "LegMud", new Vector3(0.035f, 0.022f, 0.037f), new Vector3(0f, -LegLen + 0.036f, 0f), "dirt_stain");
        }
        var tWorn = Wear.Group(b.Torso, WearStage.Worn);
        Box(tWorn, "BackPatch", new Vector3(0.03f, 0.03f, 0.006f), new Vector3(-0.016f, 0.05f, -0.032f), "fade_warm");
        Box(tWorn, "SideStain", new Vector3(0.004f, 0.03f, 0.036f), new Vector3(-0.049f, 0.025f, 0.005f), "dirt_stain");

        var tDam = Wear.Group(b.Torso, WearStage.Damaged);
        Box(tDam, "Scorch", new Vector3(0.004f, 0.045f, 0.044f), new Vector3(0.049f, 0.05f, 0f), "scorch");
        Box(tDam, "Tear", new Vector3(0.022f, 0.006f, 0.006f), new Vector3(0.012f, 0.03f, -0.033f), "hole", new Vector3(0f, 0f, 25f));
        var hDam = Wear.Group(b.Head, WearStage.Damaged);
        Cyl(hDam, "Bandage", HeadR * 1.07f, HeadR * 1.07f, 0.012f, new Vector3(0f, HeadR + 0.004f, 0f), "bandage", 8, new Vector3(-8f, 0f, 0f));
        var aDam = Wear.Group(b.ArmL, WearStage.Damaged);
        Cyl(aDam, "ArmBandage", 0.0205f, 0.0205f, 0.016f, new Vector3(0f, -0.055f, 0f), "bandage", 7);
    }

    /// <summary>Muddy hooves (worn); scorched flank and a bandaged foreleg (damaged).</summary>
    private static void HorseWear(HorseRig h, bool barded)
    {
        foreach (var leg in h.Legs)
        {
            var worn = Wear.Group(leg, WearStage.Worn);
            Box(worn, "HoofMud", new Vector3(0.032f, 0.03f, 0.034f), new Vector3(0f, -HorseLeg + 0.016f, 0.002f), "dirt_stain");
        }
        var flank = Wear.Group(h.Root, WearStage.Worn);
        if (barded)
        {
            foreach (var side in new[] { -1f, 1f })
                Box(flank, $"SkirtMud{(side < 0 ? "L" : "R")}", new Vector3(0.006f, 0.022f, 0.23f), new Vector3(side * 0.053f, HorseBodyY - 0.068f, -0.005f), "dirt_stain");
        }
        else
            Box(flank, "BellyMud", new Vector3(0.087f, 0.016f, 0.16f), new Vector3(0f, HorseBodyY - 0.036f, 0f), "dirt_stain");

        var dam = Wear.Group(h.Root, WearStage.Damaged);
        Box(dam, "Scorch", new Vector3(0.006f, 0.05f, 0.08f), new Vector3(barded ? 0.054f : 0.05f, HorseBodyY + 0.005f, -0.06f), "scorch");
        var legDam = Wear.Group(h.Legs[0], WearStage.Damaged);
        Cyl(legDam, "LegBandage", 0.019f, 0.019f, 0.024f, new Vector3(0f, -0.07f, 0f), "bandage", 7);
    }

    // ================================================================ walk / idle

    /// <summary>Standard human idle (breathing, looking around) and walk (legs, opposite arms, bob, sway).</summary>
    private static (Animation idle, Animation walk) HumanClips(Unit u, Body b, float armSwingL, float armSwingR, float walkLen = 0.68f)
    {
        var walk = new ClipBuilder(u, walkLen);
        walk.Pos(b.Rig, p => new Vector3(0.004f * Mathf.Sin(p), 0.018f * Mathf.Abs(Mathf.Cos(p)), 0f));
        walk.Rot(b.LegL, p => new Vector3(40f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.LegR, p => new Vector3(-40f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.ArmL, p => new Vector3(-armSwingL * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.ArmR, p => new Vector3(armSwingR * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.Torso, p => new Vector3(7f + 3f * Mathf.Cos(2f * p), 11f * Mathf.Sin(p), 4.5f * Mathf.Sin(p)));
        walk.Rot(b.Head, p => new Vector3(-4f + 2f * Mathf.Cos(2f * p), -7f * Mathf.Sin(p), 0f));
        walk.Rot(b.Weapon, p => new Vector3(5f * Mathf.Sin(p), 0f, 0f));

        var idle = new ClipBuilder(u, 2.6f);
        idle.Pos(b.Rig, p => new Vector3(0.005f * Mathf.Sin(p), 0.006f * (0.5f + 0.5f * Mathf.Sin(2f * p)), 0f));
        idle.Rot(b.LegL, p => Vector3.Zero);
        idle.Rot(b.LegR, p => Vector3.Zero);
        idle.Rot(b.ArmL, p => new Vector3(7f * Mathf.Sin(2f * p), 0f, -3f * Mathf.Sin(p)));
        idle.Rot(b.ArmR, p => new Vector3(-7f * Mathf.Sin(2f * p + 0.5f), 0f, 3f * Mathf.Sin(p)));
        idle.Rot(b.Torso, p => new Vector3(4.5f * Mathf.Sin(2f * p), 7f * Mathf.Sin(p), 2.5f * Mathf.Sin(p)));
        idle.Rot(b.Head, p => new Vector3(4f * Mathf.Sin(2f * p), 34f * Mathf.Sin(p) * Mathf.Abs(Mathf.Sin(p)), 0f));
        idle.Rot(b.Weapon, p => new Vector3(3f * Mathf.Sin(2f * p), 0f, 0f));

        return (idle.Animation, walk.Animation);
    }

    /// <summary>Horse walk (diagonal pairs FL+BR / FR+BL, nodding neck, swishing tail) and idle (grazing nod, tail swish).</summary>
    private static (Animation idle, Animation walk) HorseClips(Unit u, Node3D rig, HorseRig h, Body b, float walkLen)
    {
        var legs = h.Legs;
        var walk = new ClipBuilder(u, walkLen);
        walk.Pos(rig, p => new Vector3(0f, 0.016f * Mathf.Abs(Mathf.Cos(p)), 0f));
        walk.Rot(h.Root, p => new Vector3(2.6f * Mathf.Sin(2f * p), 0f, 2.0f * Mathf.Sin(p)));
        walk.Rot(legs[0], p => new Vector3(38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(legs[3], p => new Vector3(38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(legs[1], p => new Vector3(-38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(legs[2], p => new Vector3(-38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(h.Neck, p => new Vector3(11f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(h.Head, p => new Vector3(-7f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(h.Tail, p => new Vector3(4f * Mathf.Sin(2f * p), 0f, 16f * Mathf.Sin(p)));
        walk.Rot(b.Torso, p => new Vector3(6f * Mathf.Sin(2f * p), 4f * Mathf.Sin(p), 2.5f * Mathf.Sin(p)));
        walk.Rot(b.ArmL, p => new Vector3(7f * Mathf.Sin(2f * p), 0f, -3f * Mathf.Sin(p)));
        walk.Rot(b.ArmR, p => new Vector3(6f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(b.Head, p => new Vector3(-3f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(b.Weapon, p => new Vector3(4f * Mathf.Sin(2f * p), 0f, 0f));

        var idle = new ClipBuilder(u, 3.0f);
        idle.Pos(rig, p => new Vector3(0f, 0.005f * Mathf.Sin(2f * p), 0f));
        idle.Rot(h.Root, p => new Vector3(1.2f * Mathf.Sin(2f * p), 0f, 0f));
        foreach (var leg in legs) idle.Rot(leg, p => Vector3.Zero);
        idle.Rot(h.Neck, p => new Vector3(18f * Mathf.Max(0f, Mathf.Sin(p)), 6f * Mathf.Sin(p * 0.5f + 0.4f), 0f)); // lowers head now and then
        idle.Rot(h.Head, p => new Vector3(8f * Mathf.Max(0f, Mathf.Sin(p)), 0f, 0f));
        idle.Rot(h.Tail, p => new Vector3(0f, 0f, 24f * Mathf.Sin(2f * p)));
        idle.Rot(b.Torso, p => new Vector3(3f * Mathf.Sin(2f * p), 5f * Mathf.Sin(p), 0f));
        idle.Rot(b.ArmL, p => new Vector3(4f * Mathf.Sin(2f * p), 0f, -2f * Mathf.Sin(p)));
        idle.Rot(b.ArmR, p => new Vector3(5f * Mathf.Sin(2f * p), 0f, 0f));
        idle.Rot(b.Head, p => new Vector3(0f, 36f * Mathf.Sin(p), 0f));
        idle.Rot(b.Weapon, p => new Vector3(2.5f * Mathf.Sin(2f * p), 0f, 0f));

        return (idle.Animation, walk.Animation);
    }

    // ================================================================ combat

    /// <summary>Per-node rotation offsets (degrees, added to the rest pose) plus a rig position offset.</summary>
    private sealed class Pose
    {
        private readonly Dictionary<Node3D, Vector3> _rot = new();
        public Vector3 Pos;

        public Pose R(Node3D n, Vector3 deg)
        {
            if (n != null) _rot[n] = _rot.TryGetValue(n, out var o) ? o + deg : deg;
            return this;
        }

        public Vector3 Of(Node3D n) => n != null && _rot.TryGetValue(n, out var v) ? v : Vector3.Zero;
    }

    /// <summary>
    /// Attack timing as fractions of <see cref="Length"/>: wind up until <see cref="Windup"/>, strike until
    /// <see cref="Strike"/>, hold until <see cref="Hold"/>, then recover. The blow lands at <see cref="StrikeAt"/>.
    /// </summary>
    private readonly record struct Timeline(float Windup, float Strike, float Hold, float StrikeAt, float Length);

    private static readonly Timeline Default = new(0.38f, 0.5f, 0.65f, 0.46f, 0.9f);

    private static Node3D[] HumanTracks(Body b) => new[] { b.LegL, b.LegR, b.ArmL, b.ArmR, b.Torso, b.Head, b.Weapon };

    private static Node3D[] CavalryTracks(Node3D rig, HorseRig h, Body b) =>
        new[] { h.Root, h.Legs[0], h.Legs[1], h.Legs[2], h.Legs[3], h.Neck, h.Head, h.Tail, b.Torso, b.ArmL, b.ArmR, b.Head, b.Weapon };

    private static Pose HumanSway(Body b) => new Pose()
        .R(b.Torso, new Vector3(5f, 5f, 2f)).R(b.Head, new Vector3(2f, 12f, 0f))
        .R(b.ArmR, new Vector3(6f, 0f, 0f)).R(b.ArmL, new Vector3(4f, 0f, 0f))
        .R(b.Weapon, new Vector3(4f, 0f, 0f));

    private static Pose CavalrySway(HorseRig h, Body b) => new Pose()
        .R(h.Root, new Vector3(1.5f, 0f, 0f))
        .R(h.Neck, new Vector3(8f, 4f, 0f)).R(h.Tail, new Vector3(0f, 0f, 20f)).R(h.Legs[0], new Vector3(-11f, 0f, 0f))
        .R(b.Torso, new Vector3(4f, 4f, 0f)).R(b.ArmL, new Vector3(4f, 0f, 0f)).R(b.ArmR, new Vector3(4f, 0f, 0f))
        .R(b.Head, new Vector3(0f, 12f, 0f));

    private static (Animation ready, Animation attack) HumanCombat(Unit u, Body b, (Pose, Pose, Pose) poses, Timeline tl) =>
        CombatClips(u, b.Rig, HumanTracks(b), poses, HumanSway(b), tl);

    /// <summary>
    /// "ready": looping stance (ready pose + gentle sway). "attack": one shot from the ready pose through
    /// windup and strike and back to ready. Both animate exactly <paramref name="tracked"/> plus the rig position.
    /// </summary>
    private static (Animation ready, Animation attack) CombatClips(Unit u, Node3D rig, Node3D[] tracked,
        (Pose ready, Pose windup, Pose strike) poses, Pose sway, Timeline tl)
    {
        var (ready, windup, strike) = poses;

        var r = new ClipBuilder(u, 2.4f);
        r.Pos(rig, p => ready.Pos + new Vector3(0f, 0.007f * Mathf.Sin(2f * p), 0f));
        for (int i = 0; i < tracked.Length; i++)
        {
            var n = tracked[i];
            float ph = i * 0.7f;
            r.Rot(n, p => ready.Of(n) + sway.Of(n) * Mathf.Sin(2f * p + ph));
        }

        float W(float t) => Smooth(0f, tl.Windup, t) * (1f - Smooth(tl.Windup, tl.Strike, t));
        float S(float t) => Smooth(tl.Windup, tl.Strike, t) * (1f - Smooth(tl.Hold, 1f, t));
        var a = new ClipBuilder(u, tl.Length, samples: 48, loop: false);
        a.Pos(rig, p => { float t = p / Mathf.Tau; return ready.Pos + windup.Pos * W(t) + strike.Pos * S(t); });
        foreach (var n in tracked)
            a.Rot(n, p => { float t = p / Mathf.Tau; return ready.Of(n) + windup.Of(n) * W(t) + strike.Of(n) * S(t); });

        u.StrikeTime = tl.StrikeAt * tl.Length;
        return (r.Animation, a.Animation);
    }

    private static float Smooth(float a, float b, float t)
    {
        float x = Mathf.Clamp((t - a) / (b - a), 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    /// <summary>
    /// Spear / pitchfork: side-on stance with the point levelled forward, draw back, lunge.
    /// Weapon angles are worked out as totals (arm + weapon about X) so the point stays level whatever the rest pose.
    /// </summary>
    private static (Pose, Pose, Pose) ThrustPoses(Body b, bool twoHanded)
    {
        float aR = b.ArmR.RotationDegrees.X, aL = b.ArmL.RotationDegrees.X, wR = b.Weapon.RotationDegrees.X;
        const float readyArm = -60f, level = 78f;
        var ready = new Pose { Pos = new Vector3(0f, -0.018f, 0f) }
            .R(b.Torso, new Vector3(12f, 24f, 0f)).R(b.Head, new Vector3(-8f, -22f, 0f))
            .R(b.LegL, new Vector3(-24f, 0f, 0f)).R(b.LegR, new Vector3(18f, 0f, 0f))
            .R(b.ArmR, new Vector3(readyArm - aR, 0f, 0f))
            .R(b.Weapon, new Vector3(level - readyArm - wR, 0f, 0f))
            .R(b.ArmL, new Vector3((twoHanded ? -62f : -48f) - aL, 0f, twoHanded ? 18f : 0f));
        var windup = new Pose { Pos = new Vector3(0f, 0f, -0.018f) }
            .R(b.ArmR, new Vector3(28f, 0f, 0f)).R(b.Weapon, new Vector3(-28f, 0f, 0f))
            .R(b.Torso, new Vector3(-8f, 14f, 0f)).R(b.Head, new Vector3(0f, -12f, 0f));
        var strike = new Pose { Pos = new Vector3(0f, -0.012f, 0.055f) }
            .R(b.ArmR, new Vector3(-38f, 0f, 0f)).R(b.Weapon, new Vector3(48f, 0f, 0f))
            .R(b.Torso, new Vector3(16f, -38f, 0f)).R(b.Head, new Vector3(-6f, 32f, 0f))
            .R(b.LegL, new Vector3(-16f, 0f, 0f)).R(b.LegR, new Vector3(14f, 0f, 0f))
            .R(b.ArmL, new Vector3(twoHanded ? -32f : 10f, 0f, 0f));
        return (ready, windup, strike);
    }

    /// <summary>Bow: side-on, bow arm out, arrow nocked; draw to the cheek, release (the arrow flies at the release).</summary>
    private static (Pose, Pose, Pose) ShootPoses(Body b)
    {
        var aL = b.ArmL.RotationDegrees;
        var aR = b.ArmR.RotationDegrees;
        var bow = b.Weapon.RotationDegrees;
        var ready = new Pose { Pos = new Vector3(0f, -0.008f, 0f) }
            .R(b.Torso, new Vector3(4f, 64f, 0f)).R(b.Head, new Vector3(-4f, -60f, 0f))
            .R(b.LegL, new Vector3(-14f, 0f, -4f)).R(b.LegR, new Vector3(12f, 0f, 6f))
            .R(b.ArmL, new Vector3(-aL.X, 28f - aL.Y, -85f - aL.Z)) // Y swings the bow arm back in line with the facing
            .R(b.Weapon, new Vector3(-bow.X, 0f, 85f))
            .R(b.ArmR, new Vector3(-35f - aR.X, 0f, -70f - aR.Z));
        var windup = new Pose()
            .R(b.ArmR, new Vector3(28f, 0f, 34f)).R(b.Torso, new Vector3(-4f, 5f, 0f)).R(b.Head, new Vector3(0f, -5f, 0f));
        var strike = new Pose()
            .R(b.ArmR, new Vector3(40f, 0f, 58f)).R(b.Torso, new Vector3(-7f, 0f, 0f))
            .R(b.ArmL, new Vector3(0f, 0f, 8f)).R(b.Weapon, new Vector3(0f, 0f, -8f));
        return (ready, windup, strike);
    }

    /// <summary>Javelin: arm cocked high behind the head, lean back, whip through (the javelin leaves the hand).</summary>
    private static (Pose, Pose, Pose) ThrowPoses(Body b)
    {
        float aR = b.ArmR.RotationDegrees.X, aL = b.ArmL.RotationDegrees.X, wR = b.Weapon.RotationDegrees.X;
        const float cocked = 150f;
        var ready = new Pose { Pos = new Vector3(0f, -0.014f, 0f) }
            .R(b.Torso, new Vector3(4f, 26f, 0f)).R(b.Head, new Vector3(0f, -24f, 0f))
            .R(b.LegL, new Vector3(-22f, 0f, 0f)).R(b.LegR, new Vector3(18f, 0f, 0f))
            .R(b.ArmR, new Vector3(cocked - aR, 0f, 0f))
            .R(b.Weapon, new Vector3(75f - cocked - wR, 0f, 0f))
            .R(b.ArmL, new Vector3(-52f - aL, 0f, 0f));
        var windup = new Pose { Pos = new Vector3(0f, 0f, -0.022f) }
            .R(b.ArmR, new Vector3(18f, 0f, 0f)).R(b.Weapon, new Vector3(-18f, 0f, 0f))
            .R(b.Torso, new Vector3(-12f, 20f, 0f)).R(b.Head, new Vector3(0f, -14f, 0f)).R(b.ArmL, new Vector3(-14f, 0f, 0f));
        var strike = new Pose { Pos = new Vector3(0f, -0.012f, 0.055f) }
            .R(b.ArmR, new Vector3(-206f, 0f, 0f)).R(b.Weapon, new Vector3(64f, 0f, 0f))
            .R(b.Torso, new Vector3(20f, -46f, 0f)).R(b.Head, new Vector3(-4f, 34f, 0f))
            .R(b.LegL, new Vector3(-12f, 0f, 0f)).R(b.LegR, new Vector3(12f, 0f, 0f))
            .R(b.ArmL, new Vector3(36f, 0f, 0f));
        return (ready, windup, strike);
    }

    /// <summary>Couched lance: lance levelled, horse gathers (forelegs up), then lunges forward.</summary>
    private static (Pose, Pose, Pose) LancePoses(HorseRig h, Body b)
    {
        float aR = b.ArmR.RotationDegrees.X, wR = b.Weapon.RotationDegrees.X;
        const float readyArm = -58f, level = 85f;
        var (fl, fr, bl, br) = (h.Legs[0], h.Legs[1], h.Legs[2], h.Legs[3]);
        var ready = new Pose()
            .R(b.Torso, new Vector3(10f, 0f, 0f)).R(b.Head, new Vector3(-8f, 0f, 0f))
            .R(b.ArmL, new Vector3(-10f, 0f, 0f))
            .R(b.ArmR, new Vector3(readyArm - aR, 0f, 0f)).R(b.Weapon, new Vector3(level - readyArm - wR, 0f, 0f))
            .R(h.Neck, new Vector3(-10f, 0f, 0f)).R(h.Head, new Vector3(5f, 0f, 0f)).R(h.Tail, new Vector3(14f, 0f, 0f));
        var windup = new Pose { Pos = new Vector3(0f, 0.018f, -0.045f) }
            .R(h.Root, new Vector3(-10f, 0f, 0f))
            .R(h.Neck, new Vector3(-16f, 0f, 0f)).R(fl, new Vector3(-38f, 0f, 0f)).R(fr, new Vector3(-36f, 0f, 0f))
            .R(bl, new Vector3(16f, 0f, 0f)).R(br, new Vector3(16f, 0f, 0f))
            .R(b.Torso, new Vector3(-8f, 0f, 0f)).R(h.Tail, new Vector3(16f, 0f, 0f));
        var strike = new Pose { Pos = new Vector3(0f, 0.016f, 0.11f) }
            .R(h.Root, new Vector3(6f, 0f, 0f))
            .R(fl, new Vector3(-48f, 0f, 0f)).R(fr, new Vector3(-42f, 0f, 0f))
            .R(bl, new Vector3(38f, 0f, 0f)).R(br, new Vector3(34f, 0f, 0f))
            .R(h.Neck, new Vector3(22f, 0f, 0f)).R(h.Head, new Vector3(-8f, 0f, 0f))
            .R(b.Torso, new Vector3(16f, 0f, 0f)).R(b.ArmL, new Vector3(-12f, 0f, 0f))
            .R(b.ArmR, new Vector3(-14f, 0f, 0f)).R(b.Weapon, new Vector3(14f, 0f, 0f));
        return (ready, windup, strike);
    }

    private static void AddPlayer(Unit u, Animation idle, Animation walk, Animation ready, Animation attack)
    {
        var lib = new AnimationLibrary();
        lib.AddAnimation("idle", idle);
        lib.AddAnimation("walk", walk);
        lib.AddAnimation("ready", ready);
        lib.AddAnimation("attack", attack);
        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        player.AddAnimationLibrary("", lib);
        u.AddChild(player);
        u.Player = player;
    }
}
