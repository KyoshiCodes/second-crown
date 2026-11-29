using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// Low-poly units built from primitives on a pivot rig (Rig / Hips / Torso / Head / ArmL / ArmR / LegL / LegR),
/// with keyframed idle and walk clips. Scale: a person is ~0.3 tall, the height of the cottage door.
/// The model faces +Z and stands on y = 0. Snow caps on shoulders / head / horse back are weather props.
/// </summary>
public static class UnitFactory
{
    public static readonly string[] Kinds = { "Militia", "Spearman", "Archer", "Scout" };

    public static Unit Create(string kind) => kind switch
    {
        "Militia" => Militia(),
        "Spearman" => Spearman(),
        "Archer" => Archer(),
        "Scout" => Scout(),
        _ => null,
    };

    // Humanoid proportions
    private const float LegLen = 0.12f;
    private const float HipW = 0.026f;
    private const float TorsoH = 0.11f;
    private const float ShoulderW = 0.06f;
    private const float ArmLen = 0.1f;
    private const float HeadR = 0.034f;

    private sealed class Body
    {
        public Node3D Rig, Hips, Torso, Head, ArmL, ArmR, HandL, HandR, LegL, LegR;
        public float HeadTop => TorsoH + 0.008f + HeadR * 2f;
    }

    // ================================================================ unit types

    private static Unit Militia()
    {
        var u = NewUnit("Militia", 0.3f);
        var b = Humanoid(u, "cloth_militia", "trousers");
        Cyl(b.Head, "Cap", 0.034f, 0.04f, 0.022f, new Vector3(0f, b.HeadTop - TorsoH - 0.008f, -0.004f), "leather", 7);
        SnowSlab(b.Head, "SnowHead", new Vector3(0f, b.HeadTop - TorsoH + 0.004f, -0.004f), new Vector2(0.064f, 0.064f), 0.022f);
        Box(b.Torso, "Apron", new Vector3(0.07f, 0.07f, 0.008f), new Vector3(0f, 0.04f, 0.033f), "fence");

        // Pitchfork held upright in the right hand
        var fork = Group(b.HandR, "Pitchfork", new Vector3(0f, 0f, 0.012f), new Vector3(12f, 0f, 0f));
        Cyl(fork, "Shaft", 0.006f, 0.006f, 0.34f, new Vector3(0f, 0.08f, 0f), "shaft", 5);
        Box(fork, "Crossbar", new Vector3(0.045f, 0.008f, 0.008f), new Vector3(0f, 0.25f, 0f), "metal");
        for (int i = 0; i < 3; i++)
            Box(fork, $"Tine{i}", new Vector3(0.005f, 0.05f, 0.005f), new Vector3(-0.018f + i * 0.018f, 0.28f, 0f), "metal");

        b.ArmR.RotationDegrees = new Vector3(-12f, 0f, 4f);
        HumanClips(u, b, armSwingL: 34f, armSwingR: 16f);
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
        var spear = Group(b.HandR, "Spear", new Vector3(0f, 0f, 0.012f), new Vector3(18f, 0f, 0f));
        Cyl(spear, "Shaft", 0.006f, 0.006f, 0.46f, new Vector3(0f, 0.12f, 0f), "shaft", 5);
        Cyl(spear, "Head", 0f, 0.014f, 0.05f, new Vector3(0f, 0.375f, 0f), "steel", 4);
        var shield = Group(b.ArmL, "Shield", new Vector3(-0.022f, -0.06f, 0.01f), new Vector3(0f, -15f, 90f));
        Cyl(shield, "Board", 0.055f, 0.055f, 0.01f, Vector3.Zero, "cloth_spear", 10);
        Cyl(shield, "Rim", 0.058f, 0.058f, 0.006f, new Vector3(0f, -0.002f, 0f), "steel", 10);
        Cyl(shield, "Boss", 0.012f, 0.016f, 0.012f, new Vector3(0f, 0.008f, 0f), "keep_gold", 6);

        b.ArmR.RotationDegrees = new Vector3(-18f, 0f, 3f);
        b.ArmL.RotationDegrees = new Vector3(-20f, 0f, -6f);
        HumanClips(u, b, armSwingL: 16f, armSwingR: 14f);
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
        var bow = Group(b.HandL, "Bow", new Vector3(0f, 0f, 0.015f), new Vector3(14f, 0f, 0f));
        Box(bow, "Grip", new Vector3(0.01f, 0.04f, 0.012f), Vector3.Zero, "leather");
        Box(bow, "LimbUp", new Vector3(0.008f, 0.12f, 0.01f), new Vector3(0f, 0.075f, 0.012f), "shaft", new Vector3(14f, 0f, 0f));
        Box(bow, "LimbDown", new Vector3(0.008f, 0.12f, 0.01f), new Vector3(0f, -0.075f, 0.012f), "shaft", new Vector3(-14f, 0f, 0f));
        Box(bow, "String", new Vector3(0.003f, 0.27f, 0.003f), new Vector3(0f, 0f, -0.004f), "farm_trim");

        b.ArmL.RotationDegrees = new Vector3(-14f, 0f, -5f);
        HumanClips(u, b, armSwingL: 18f, armSwingR: 34f);
        return u;
    }

    private static Unit Scout()
    {
        var u = NewUnit("Scout", 0.45f);
        var rig = Group(u, "Rig");

        // --- Horse
        const float legLen = 0.135f, bodyY = 0.18f;
        var horse = Group(rig, "Horse");
        Box(horse, "Barrel", new Vector3(0.085f, 0.085f, 0.24f), new Vector3(0f, bodyY, 0f), "horse");
        Box(horse, "Chest", new Vector3(0.08f, 0.07f, 0.05f), new Vector3(0f, bodyY + 0.005f, 0.13f), "horse");
        Box(horse, "Saddle", new Vector3(0.095f, 0.02f, 0.08f), new Vector3(0f, bodyY + 0.05f, -0.005f), "leather");
        Box(horse, "Blanket", new Vector3(0.1f, 0.06f, 0.1f), new Vector3(0f, bodyY + 0.025f, -0.005f), "cloth_scout");
        SnowSlab(horse, "SnowRump", new Vector3(0f, bodyY + 0.043f, -0.085f), new Vector2(0.084f, 0.075f), 0.022f);

        var legs = new Node3D[4];
        int li = 0;
        foreach (var (x, z, tag) in new[] { (-0.03f, 0.09f, "FL"), (0.03f, 0.09f, "FR"), (-0.03f, -0.09f, "BL"), (0.03f, -0.09f, "BR") })
        {
            var leg = Group(horse, $"Leg{tag}", new Vector3(x, legLen, z));
            Box(leg, "Leg", new Vector3(0.024f, legLen, 0.026f), new Vector3(0f, -legLen / 2f, 0f), "horse");
            Box(leg, "Hoof", new Vector3(0.028f, 0.018f, 0.03f), new Vector3(0f, -legLen + 0.009f, 0.002f), "horse_mane");
            legs[li++] = leg;
        }

        var neck = Group(horse, "Neck", new Vector3(0f, bodyY + 0.02f, 0.125f), new Vector3(35f, 0f, 0f));
        Box(neck, "NeckMesh", new Vector3(0.042f, 0.12f, 0.05f), new Vector3(0f, 0.05f, 0f), "horse");
        Box(neck, "Mane", new Vector3(0.012f, 0.12f, 0.02f), new Vector3(0f, 0.055f, -0.03f), "horse_mane");
        SnowSlab(neck, "SnowNeck", new Vector3(0f, 0.055f, -0.032f), new Vector2(0.036f, 0.032f), 0.02f);
        var head = Group(neck, "HorseHead", new Vector3(0f, 0.1f, 0f), new Vector3(20f, 0f, 0f));
        Box(head, "Skull", new Vector3(0.04f, 0.045f, 0.1f), new Vector3(0f, 0.0f, 0.035f), "horse");
        Box(head, "Muzzle", new Vector3(0.034f, 0.035f, 0.03f), new Vector3(0f, -0.005f, 0.09f), "horse_mane");
        Box(head, "EarL", new Vector3(0.01f, 0.025f, 0.01f), new Vector3(-0.012f, 0.032f, 0f), "horse");
        Box(head, "EarR", new Vector3(0.01f, 0.025f, 0.01f), new Vector3(0.012f, 0.032f, 0f), "horse");
        var tail = Group(horse, "Tail", new Vector3(0f, bodyY + 0.03f, -0.12f), new Vector3(28f, 0f, 0f));
        Box(tail, "TailMesh", new Vector3(0.022f, 0.12f, 0.018f), new Vector3(0f, -0.06f, 0f), "horse_mane");

        // --- Rider (shares the rig, so the horse's bob carries it)
        var b = Humanoid(u, "cloth_scout", "trousers", rig, new Vector3(0f, bodyY + 0.06f - LegLen, -0.01f), snowShoulders: true);
        b.LegL.RotationDegrees = new Vector3(-45f, 0f, -32f);
        b.LegR.RotationDegrees = new Vector3(-45f, 0f, 32f);
        b.ArmL.RotationDegrees = new Vector3(-40f, 0f, -4f);
        b.ArmR.RotationDegrees = new Vector3(-28f, 0f, 4f);
        float top = b.HeadTop - TorsoH;
        Cyl(b.Head, "Helm", 0.03f, 0.038f, 0.03f, new Vector3(0f, top - 0.014f, 0f), "steel", 7);
        Box(b.Head, "Plume", new Vector3(0.008f, 0.03f, 0.05f), new Vector3(0f, top + 0.012f, -0.01f), "cloth_scout");
        SnowSlab(b.Head, "SnowHelm", new Vector3(0f, top + 0.001f, 0f), new Vector2(0.06f, 0.06f), 0.022f);
        Box(b.Torso, "Cloak", new Vector3(0.09f, 0.12f, 0.01f), new Vector3(0f, 0.04f, -0.036f), "cloth_scout", new Vector3(-10f, 0f, 0f));

        // Lance with a pennant
        var lance = Group(b.HandR, "Lance", new Vector3(0f, 0f, 0.012f), new Vector3(15f, 0f, 0f));
        Cyl(lance, "Shaft", 0.006f, 0.006f, 0.5f, new Vector3(0f, 0.15f, 0f), "shaft", 5);
        Cyl(lance, "Tip", 0f, 0.012f, 0.04f, new Vector3(0f, 0.42f, 0f), "steel", 4);
        Box(lance, "Pennant", new Vector3(0.006f, 0.04f, 0.07f), new Vector3(0f, 0.36f, -0.035f), "cloth_scout");

        // --- Clips: diagonal-pair walk (FL+BR, FR+BL), nodding neck, swishing tail
        var walk = new ClipBuilder(u, 0.72f);
        walk.Pos(rig, p => new Vector3(0f, 0.016f * Mathf.Abs(Mathf.Cos(p)), 0f));
        walk.Rot(legs[0], p => new Vector3(38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(legs[3], p => new Vector3(38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(legs[1], p => new Vector3(-38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(legs[2], p => new Vector3(-38f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(neck, p => new Vector3(11f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(head, p => new Vector3(-7f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(tail, p => new Vector3(4f * Mathf.Sin(2f * p), 0f, 16f * Mathf.Sin(p)));
        walk.Rot(b.Torso, p => new Vector3(6f * Mathf.Sin(2f * p), 4f * Mathf.Sin(p), 2.5f * Mathf.Sin(p)));
        walk.Rot(b.ArmR, p => new Vector3(6f * Mathf.Sin(2f * p), 0f, 0f));
        walk.Rot(b.Head, p => new Vector3(-3f * Mathf.Sin(2f * p), 0f, 0f));

        var idle = new ClipBuilder(u, 3.0f);
        idle.Pos(rig, p => new Vector3(0f, 0.005f * Mathf.Sin(2f * p), 0f));
        foreach (var leg in legs) idle.Rot(leg, p => Vector3.Zero);
        idle.Rot(neck, p => new Vector3(18f * Mathf.Max(0f, Mathf.Sin(p)), 6f * Mathf.Sin(p * 0.5f + 0.4f), 0f)); // lowers head now and then
        idle.Rot(head, p => new Vector3(8f * Mathf.Max(0f, Mathf.Sin(p)), 0f, 0f));
        idle.Rot(tail, p => new Vector3(0f, 0f, 24f * Mathf.Sin(2f * p)));
        idle.Rot(b.Torso, p => new Vector3(3f * Mathf.Sin(2f * p), 5f * Mathf.Sin(p), 0f));
        idle.Rot(b.ArmR, p => new Vector3(5f * Mathf.Sin(2f * p), 0f, 0f));
        idle.Rot(b.Head, p => new Vector3(0f, 36f * Mathf.Sin(p), 0f));

        AddPlayer(u, idle.Animation, walk.Animation);
        return u;
    }

    // ================================================================ shared rig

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

    /// <summary>Standard human idle (breathing, looking around) and walk (legs, opposite arms, bob, sway).</summary>
    private static void HumanClips(Unit u, Body b, float armSwingL, float armSwingR)
    {
        var walk = new ClipBuilder(u, 0.68f);
        walk.Pos(b.Rig, p => new Vector3(0.004f * Mathf.Sin(p), 0.018f * Mathf.Abs(Mathf.Cos(p)), 0f));
        walk.Rot(b.LegL, p => new Vector3(40f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.LegR, p => new Vector3(-40f * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.ArmL, p => new Vector3(-armSwingL * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.ArmR, p => new Vector3(armSwingR * Mathf.Sin(p), 0f, 0f));
        walk.Rot(b.Torso, p => new Vector3(7f + 3f * Mathf.Cos(2f * p), 11f * Mathf.Sin(p), 4.5f * Mathf.Sin(p)));
        walk.Rot(b.Head, p => new Vector3(-4f + 2f * Mathf.Cos(2f * p), -7f * Mathf.Sin(p), 0f));

        var idle = new ClipBuilder(u, 2.6f);
        idle.Pos(b.Rig, p => new Vector3(0.005f * Mathf.Sin(p), 0.006f * (0.5f + 0.5f * Mathf.Sin(2f * p)), 0f));
        idle.Rot(b.LegL, p => Vector3.Zero);
        idle.Rot(b.LegR, p => Vector3.Zero);
        idle.Rot(b.ArmL, p => new Vector3(7f * Mathf.Sin(2f * p), 0f, -3f * Mathf.Sin(p)));
        idle.Rot(b.ArmR, p => new Vector3(-7f * Mathf.Sin(2f * p + 0.5f), 0f, 3f * Mathf.Sin(p)));
        idle.Rot(b.Torso, p => new Vector3(4.5f * Mathf.Sin(2f * p), 7f * Mathf.Sin(p), 2.5f * Mathf.Sin(p)));
        idle.Rot(b.Head, p => new Vector3(4f * Mathf.Sin(2f * p), 34f * Mathf.Sin(p) * Mathf.Abs(Mathf.Sin(p)), 0f));

        AddPlayer(u, idle.Animation, walk.Animation);
    }

    private static void AddPlayer(Unit u, Animation idle, Animation walk)
    {
        var lib = new AnimationLibrary();
        lib.AddAnimation("idle", idle);
        lib.AddAnimation("walk", walk);
        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        player.AddAnimationLibrary("", lib);
        u.AddChild(player);
        u.Player = player;
    }
}
