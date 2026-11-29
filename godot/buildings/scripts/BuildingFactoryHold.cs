using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// The rest of the live game's buildings (Gold Mine, Granary, Sawmill, Mason Yard, Market, Mint, Barracks, Stables,
/// Archery Range, Academy, Siege Workshop, Watchtower, Chapel, Infirmary, Walls, Gate) plus the open "Field" tile.
/// Same rules as the first five: one ~1.8 x 1.8 footprint at the local origin on y = 0, flat palette colours,
/// worn / damaged props in Wear groups, snow caps and puddles as weather props, Ambient animation tags.
///
/// Walls and Gate are rim pieces: they run along the tile's north edge (-Z, the full 2.0 tile width so neighbouring
/// segments join). Main rotates them 90° for the west rim.
/// </summary>
public static partial class BuildingFactory
{
    // ================================================================ shared helpers

    /// <summary>A gabled block: the frame holds the roof prism, so wear patches can be laid on its slopes.</summary>
    private readonly record struct Roof(Node3D Frame, Vector3 Size, Vector3 Rot);

    /// <summary>
    /// Walls box of <paramref name="size"/> standing on <paramref name="at"/> (footprint centre, ground level) plus a
    /// gabled roof with ridge and snow cap. <paramref name="alongX"/> puts the ridge along X.
    /// </summary>
    private static Roof Hall(Node3D root, string name, Vector3 size, Vector3 at, string wall, string roof, bool alongX,
        float roofH = 0.32f, float overhang = 0.06f, string ridge = "cottage_timber")
    {
        Box(root, name, size, at + new Vector3(0f, size.Y / 2f, 0f), wall);
        var rot = alongX ? new Vector3(0f, 90f, 0f) : Vector3.Zero;
        var rs = alongX
            ? new Vector3(size.Z + overhang * 2f, roofH, size.X + overhang * 2f)
            : new Vector3(size.X + overhang * 2f, roofH, size.Z + overhang * 2f);
        var frame = Group(root, $"{name}RoofFrame", at + new Vector3(0f, size.Y + roofH / 2f, 0f), rot);
        Prism(frame, $"{name}Roof", rs, Vector3.Zero, roof);
        Box(frame, $"{name}Ridge", new Vector3(0.04f, 0.03f, rs.Z + 0.02f), new Vector3(0f, roofH / 2f, 0f), ridge);
        SnowPrism(frame, $"Snow{name}", rs);
        return new Roof(frame, rs, rot);
    }

    /// <summary>
    /// Standard wear for a <see cref="Hall"/>: moss / faded tiles on the roof, dirt splash, a crack and a faded patch on
    /// the south and east faces (worn); a roof hole with a bare rafter and soot, scorch on both faces (damaged).
    /// </summary>
    private static void HallWear(Node3D worn, Node3D dmg, Roof r, Vector3 size, Vector3 at, string name, bool roofHole = true)
    {
        float hx = size.X / 2f, hz = size.Z / 2f;
        var wf = Group(worn, $"{name}RoofW", r.Frame.Position, r.Rot);
        SlopePatch(wf, "MossA", r.Size, 1, 0.22f, r.Size.Z * 0.22f, new Vector2(r.Size.X * 0.2f, r.Size.Z * 0.24f), "moss");
        SlopePatch(wf, "MossB", r.Size, -1, 0.3f, -r.Size.Z * 0.2f, new Vector2(r.Size.X * 0.18f, r.Size.Z * 0.2f), "moss");
        SlopePatch(wf, "Fade", r.Size, 1, 0.5f, -r.Size.Z * 0.18f, new Vector2(r.Size.X * 0.18f, r.Size.Z * 0.22f), "fade_cool");
        SlopePatch(wf, "Missing", r.Size, -1, 0.6f, r.Size.Z * 0.15f, new Vector2(0.06f, 0.08f), "hole");
        Box(worn, $"{name}DirtS", new Vector3(size.X * 0.96f, 0.07f, 0.008f), at + new Vector3(0f, 0.035f, hz + 0.005f), "dirt_stain");
        Box(worn, $"{name}DirtE", new Vector3(0.008f, 0.07f, size.Z * 0.96f), at + new Vector3(hx + 0.005f, 0.035f, 0f), "dirt_stain");
        Box(worn, $"{name}Crack", new Vector3(0.01f, size.Y * 0.4f, 0.004f), at + new Vector3(-hx * 0.45f, size.Y * 0.55f, hz + 0.004f), "crack", new Vector3(0f, 0f, 16f));
        Box(worn, $"{name}FadeE", new Vector3(0.006f, size.Y * 0.36f, size.Z * 0.32f), at + new Vector3(hx + 0.004f, size.Y * 0.6f, hz * 0.3f), "fade_warm");

        var df = Group(dmg, $"{name}RoofD", r.Frame.Position, r.Rot);
        if (roofHole)
        {
            SlopePatch(df, "Soot", r.Size, 1, 0.48f, r.Size.Z * 0.08f, new Vector2(r.Size.X * 0.36f, r.Size.Z * 0.4f), "scorch", 0.002f);
            SlopePatch(df, "Hole", r.Size, 1, 0.45f, r.Size.Z * 0.08f, new Vector2(r.Size.X * 0.24f, r.Size.Z * 0.26f), "hole", 0.004f);
            SlopePatch(df, "Rafter", r.Size, 1, 0.45f, r.Size.Z * 0.05f, new Vector2(r.Size.X * 0.28f, 0.02f), "lumber_post", 0.012f);
        }
        Box(dmg, $"{name}ScorchS", new Vector3(size.X * 0.34f, size.Y * 0.5f, 0.006f), at + new Vector3(hx * 0.32f, size.Y * 0.56f, hz + 0.007f), "scorch");
        Box(dmg, $"{name}ScorchE", new Vector3(0.006f, size.Y * 0.46f, size.Z * 0.34f), at + new Vector3(hx + 0.007f, size.Y * 0.5f, -hz * 0.3f), "scorch");
    }

    /// <summary>Window pane (glows from dusk to dawn) on a face; <paramref name="eastFace"/> turns it to face +X.</summary>
    private static void Win(Node3D p, string name, Vector3 at, float w = 0.1f, float h = 0.12f, bool eastFace = false) =>
        Box(p, name, eastFace ? new Vector3(0.02f, h, w) : new Vector3(w, h, 0.02f), at, "window");

    /// <summary>Flag pole with chained fluttering cloth segments; the last segment tears off when damaged.</summary>
    private static void Flag(Node3D p, string name, Vector3 foot, float height, string a, string b, int segs = 3, float seg = 0.06f)
    {
        Cyl(p, $"{name}Pole", 0.011f, 0.011f, height, foot + new Vector3(0f, height / 2f, 0f), "keep_gold", 6);
        Sphere(p, $"{name}Finial", 0.018f, foot + new Vector3(0f, height + 0.012f, 0f), "keep_gold");
        Node3D s = Group(p, name, foot + new Vector3(0.008f, height - 0.07f, 0f));
        for (int i = 0; i < segs; i++)
        {
            var next = Wave(Group(s, $"Seg{i}", new Vector3(i == 0 ? 0f : seg, 0f, 0f)), "flutter", 14f + i * 6.5f, 5.8f, -i * 1.05f);
            var cloth = Box(next, "Cloth", new Vector3(seg, 0.12f - i * 0.012f, 0.007f), new Vector3(seg / 2f, 0f, 0f), i == 1 ? b : a);
            if (i == segs - 1) Wear.IntactOnly(cloth);
            s = next;
        }
    }

    private static void Torch(Node3D p, string name, Vector3 at, float phase)
    {
        Box(p, $"{name}Bracket", new Vector3(0.015f, 0.06f, 0.04f), at + new Vector3(0f, -0.04f, 0f), "metal");
        var flame = Wave(Group(p, name, at), "flicker", 0.32f, 7f + phase, phase);
        Box(flame, "Flame", new Vector3(0.025f, 0.05f, 0.025f), new Vector3(0f, 0.02f, 0f), "flame");
        NightLight(p, $"{name}Light", at + new Vector3(0f, 0.05f, 0.06f), new Color(1f, 0.62f, 0.26f), 1.2f, 1.05f);
    }

    private static void Crate(Node3D p, string name, Vector3 at, float s = 0.09f, float yaw = 0f, string mat = "lumber_wood") =>
        Box(p, name, new Vector3(s, s * 0.9f, s), at + new Vector3(0f, s * 0.45f, 0f), mat, new Vector3(0f, yaw, 0f));

    private static void Barrel(Node3D p, string name, Vector3 at) =>
        Cyl(p, name, 0.036f, 0.036f, 0.085f, at + new Vector3(0f, 0.0425f, 0f), "lumber_wood", 8);

    // ================================================================ Field (scenery, not exported)

    private static Node3D Field()
    {
        var root = new Node3D { Name = "Field" };
        Box(root, "Track", new Vector3(1.9f, 0.015f, 0.18f), new Vector3(0f, 0.008f, 0.1f), "dirt");
        for (int i = 0; i < 6; i++)
        {
            float x = -0.75f + i * 0.3f, z = (i % 2 == 0 ? -0.55f : 0.62f) + (i % 3) * 0.06f;
            Lump(root, $"Tuft{i}", 0.04f, new Vector3(x, 0.02f, z), new Vector3(1.2f, 0.7f, 1f), "leaf", i * 30f);
        }
        Lump(root, "Stone", 0.05f, new Vector3(0.66f, 0.02f, -0.7f), new Vector3(1.3f, 0.6f, 1f), "quarry_rock", 20f);
        Sphere(root, "Bush", 0.09f, new Vector3(-0.72f, 0.07f, -0.72f), "leaf");
        SnowDome(root, "SnowBush", new Vector3(-0.72f, 0.15f, -0.72f), 0.07f);
        Puddle(root, "PuddleTrack", new Vector3(0.3f, 0.016f, 0.1f), 0.1f, 0.06f);
        Puddle(root, "PuddleTrack2", new Vector3(-0.5f, 0.016f, 0.08f), 0.07f, 0.05f);
        return root;
    }

    // ================================================================ Walls (rim segment)

    private static Node3D Walls(bool corner = false)
    {
        var root = new Node3D { Name = "Walls" };
        const float z = -0.8f, h = 0.42f, d = 0.18f;

        // Three wall sections so the middle one can be breached.
        Box(root, "WallW", new Vector3(0.7f, h, d), new Vector3(-0.65f, h / 2f, z), "keep_stone");
        Box(root, "WallE", new Vector3(0.7f, h, d), new Vector3(0.65f, h / 2f, z), "keep_stone");
        var mid = Wear.IntactOnly(Group(root, "WallMidGroup"));
        Box(mid, "WallMid", new Vector3(0.6f, h, d), new Vector3(0f, h / 2f, z), "keep_stone");
        Box(root, "Footing", new Vector3(2.0f, 0.05f, d + 0.04f), new Vector3(0f, 0.025f, z), "stone");
        Box(root, "WalkW", new Vector3(0.7f, 0.025f, d + 0.04f), new Vector3(-0.65f, h + 0.012f, z), "stone");
        Box(root, "WalkE", new Vector3(0.7f, 0.025f, d + 0.04f), new Vector3(0.65f, h + 0.012f, z), "stone");
        Box(mid, "WalkMid", new Vector3(0.6f, 0.025f, d + 0.04f), new Vector3(0f, h + 0.012f, z), "stone");
        for (int i = 0; i < 9; i++)
        {
            float x = -0.9f + i * 0.225f;
            var parent = Mathf.Abs(x) < 0.3f ? mid : root;
            var m = Box(parent, $"Merlon{i}", new Vector3(0.1f, 0.08f, 0.06f), new Vector3(x, h + 0.065f, z - 0.07f), "keep_stone");
            if (i == 7) Wear.IntactOnly(m);
        }
        Box(root, "ParapetIn", new Vector3(2.0f, 0.035f, 0.03f), new Vector3(0f, h + 0.04f, z + 0.1f), "keep_stone");
        SnowSlab(root, "SnowWalkW", new Vector3(-0.65f, h + 0.025f, z), new Vector2(0.68f, 0.16f), 0.022f);
        SnowSlab(root, "SnowWalkE", new Vector3(0.65f, h + 0.025f, z), new Vector2(0.68f, 0.16f), 0.022f);
        SnowSlab(mid, "SnowWalkMid", new Vector3(0f, h + 0.025f, z), new Vector2(0.58f, 0.16f), 0.022f);
        // Buttresses and a stair up to the wall walk on the inner (south) face.
        foreach (float x in new[] { -0.35f, 0.25f })
            Box(root, $"Buttress{x:0.00}", new Vector3(0.08f, 0.3f, 0.08f), new Vector3(x, 0.15f, z + 0.13f), "stone", new Vector3(-10f, 0f, 0f));
        for (int i = 0; i < 6; i++)
        {
            float sh = 0.07f * (i + 1);
            Box(root, $"Stair{i}", new Vector3(0.09f, sh, 0.14f), new Vector3(0.38f + i * 0.09f, sh / 2f, z + 0.16f), "stone");
        }
        Torch(root, "Torch", new Vector3(-0.15f, 0.32f, z + 0.105f), 0.4f);
        Barrel(root, "Barrel", new Vector3(-0.2f, 0f, z + 0.22f));
        Lump(root, "StonePile", 0.06f, new Vector3(0.0f, 0.02f, z + 0.3f), new Vector3(1.4f, 0.6f, 1f), "quarry_block");

        // Corner tower at the west end.
        var tw = new Vector3(-0.78f, 0f, z);
        Cyl(root, "Tower", 0.2f, 0.22f, 0.66f, tw + new Vector3(0f, 0.33f, 0f), "keep_stone", 8);
        Cyl(root, "TowerBand", 0.215f, 0.215f, 0.03f, tw + new Vector3(0f, 0.6f, 0f), "keep_tower", 8);
        Box(root, "TowerSlit", new Vector3(0.025f, 0.08f, 0.01f), tw + new Vector3(0.08f, 0.36f, 0.19f), "keep_slit", new Vector3(0f, 22f, 0f));
        Box(root, "TowerDoor", new Vector3(0.08f, 0.13f, 0.02f), tw + new Vector3(0.12f, 0.065f, 0.17f), "keep_gate", new Vector3(0f, 35f, 0f));
        var roof = Wear.IntactOnly(Group(root, "TowerRoofGroup"));
        Cyl(roof, "TowerRoof", 0f, 0.26f, 0.32f, tw + new Vector3(0f, 0.82f, 0f), "keep_roof", 8);
        Box(roof, "TowerFinial", new Vector3(0.04f, 0.06f, 0.04f), tw + new Vector3(0f, 1.0f, 0f), "keep_gold");
        SnowCone(roof, "SnowTower", tw + new Vector3(0f, 0.98f, 0f), 0.26f, 0.32f);
        Puddle(root, "PuddleIn", new Vector3(0.1f, 0f, z + 0.45f), 0.1f, 0.05f);
        Puddle(root, "PuddleStair", new Vector3(0.6f, 0f, z + 0.38f), 0.06f, 0.05f, 20f);

        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MossInW", new Vector3(0.4f, 0.07f, 0.006f), new Vector3(-0.55f, 0.04f, z + d / 2f + 0.004f), "moss");
        Box(worn, "MossInE", new Vector3(0.3f, 0.05f, 0.006f), new Vector3(0.7f, 0.03f, z + d / 2f + 0.004f), "moss");
        Box(worn, "CrackA", new Vector3(0.008f, 0.18f, 0.004f), new Vector3(-0.42f, 0.26f, z + d / 2f + 0.003f), "crack", new Vector3(0f, 0f, 14f));
        Box(worn, "CrackB", new Vector3(0.008f, 0.14f, 0.004f), new Vector3(0.12f, 0.2f, z + d / 2f + 0.003f), "crack", new Vector3(0f, 0f, -18f));
        Box(worn, "Stain", new Vector3(0.22f, 0.16f, 0.004f), new Vector3(0.7f, 0.25f, z + d / 2f + 0.003f), "fade_cool");
        Lump(worn, "Ivy", 0.06f, new Vector3(-0.58f, 0.08f, z + 0.11f), new Vector3(1.6f, 1.2f, 0.4f), "leaf");
        Box(worn, "MossTower", new Vector3(0.1f, 0.12f, 0.006f), tw + new Vector3(0.05f, 0.08f, 0.2f), "moss", new Vector3(0f, 20f, 0f));

        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "BreachStubW", new Vector3(0.14f, 0.24f, d), new Vector3(-0.23f, 0.12f, z), "keep_stone");
        Box(dmg, "BreachJag", new Vector3(0.1f, 0.12f, d), new Vector3(-0.17f, 0.3f, z), "keep_stone", new Vector3(0f, 0f, 18f));
        Box(dmg, "BreachStubE", new Vector3(0.16f, 0.16f, d), new Vector3(0.22f, 0.08f, z), "keep_stone");
        Lump(dmg, "RubbleIn", 0.16f, new Vector3(0.02f, 0.04f, z + 0.18f), new Vector3(1.4f, 0.4f, 1f), "rubble");
        Lump(dmg, "RubbleOut", 0.12f, new Vector3(-0.05f, 0.03f, z - 0.2f), new Vector3(1.3f, 0.45f, 1f), "keep_stone", 30f);
        Box(dmg, "LooseBlock", new Vector3(0.08f, 0.06f, 0.1f), new Vector3(0.18f, 0.03f, z + 0.36f), "keep_stone", new Vector3(0f, 30f, 8f));
        Box(dmg, "ScorchIn", new Vector3(0.3f, 0.22f, 0.006f), new Vector3(0.6f, 0.2f, z + d / 2f + 0.006f), "scorch");
        Cyl(dmg, "TowerStub", 0.2f, 0.21f, 0.05f, tw + new Vector3(0f, 0.685f, 0f), "rubble", 7);
        Cyl(dmg, "FallenTowerRoof", 0f, 0.26f, 0.32f, tw + new Vector3(0.42f, 0.12f, 0.42f), "keep_roof", 8, new Vector3(15f, 30f, 100f));
        Smoke(dmg, "BreachSmoke", new Vector3(0f, 0.15f, z + 0.05f), new Color(0.22f, 0.21f, 0.2f), 1.2f, 14);

        if (corner)
        {
            // Second arm down the tile's west edge, from the corner tower to the next tile, so the rim closes.
            root.SetMeta("variant", "corner");
            const float x = -0.8f, len = 1.8f, zc = 0.1f;
            Box(root, "ArmWall", new Vector3(d, h, len), new Vector3(x, h / 2f, zc), "keep_stone");
            Box(root, "ArmFooting", new Vector3(d + 0.04f, 0.05f, len), new Vector3(x, 0.025f, zc), "stone");
            Box(root, "ArmWalk", new Vector3(d + 0.04f, 0.025f, len), new Vector3(x, h + 0.012f, zc), "stone");
            Box(root, "ArmParapetIn", new Vector3(0.03f, 0.035f, len), new Vector3(x + 0.1f, h + 0.04f, zc), "keep_stone");
            for (int i = 0; i < 8; i++)
                Box(root, $"ArmMerlon{i}", new Vector3(0.06f, 0.08f, 0.1f), new Vector3(x - 0.07f, h + 0.065f, -0.55f + i * 0.225f), "keep_stone");
            SnowSlab(root, "SnowArmWalk", new Vector3(x, h + 0.025f, zc), new Vector2(0.16f, len - 0.02f), 0.022f);
            Box(worn, "ArmMoss", new Vector3(0.006f, 0.07f, 0.5f), new Vector3(x + d / 2f + 0.004f, 0.04f, 0.3f), "moss");
            Box(worn, "ArmCrack", new Vector3(0.004f, 0.16f, 0.008f), new Vector3(x + d / 2f + 0.003f, 0.24f, -0.1f), "crack", new Vector3(14f, 0f, 0f));
            Box(dmg, "ArmScorch", new Vector3(0.006f, 0.2f, 0.34f), new Vector3(x + d / 2f + 0.006f, 0.2f, 0.45f), "scorch");
            Lump(dmg, "ArmRubble", 0.08f, new Vector3(x + 0.2f, 0.03f, 0.5f), new Vector3(1f, 0.45f, 1.4f), "rubble");
        }
        return root;
    }

    // ================================================================ Gate (rim gatehouse)

    private static Node3D Gate()
    {
        var root = new Node3D { Name = "Gate" };
        const float z = -0.8f, h = 0.42f, d = 0.18f;

        Box(root, "Road", new Vector3(0.3f, 0.015f, 1.75f), new Vector3(0f, 0.008f, 0.05f), "dirt");
        foreach (float s in new[] { -1f, 1f })
        {
            string t = s < 0 ? "W" : "E";
            Box(root, $"Wall{t}", new Vector3(0.38f, h, d), new Vector3(s * 0.81f, h / 2f, z), "keep_stone");
            Box(root, $"Walk{t}", new Vector3(0.38f, 0.025f, d + 0.04f), new Vector3(s * 0.81f, h + 0.012f, z), "stone");
            for (int i = 0; i < 2; i++)
                Box(root, $"WallMerlon{t}{i}", new Vector3(0.1f, 0.08f, 0.06f), new Vector3(s * (0.72f + i * 0.2f), h + 0.065f, z - 0.07f), "keep_stone");
            SnowSlab(root, $"SnowWalk{t}", new Vector3(s * 0.81f, h + 0.025f, z), new Vector2(0.36f, 0.16f), 0.022f);

            // Flanking towers
            var tp = new Vector3(s * 0.4f, 0f, z + 0.02f);
            Box(root, $"Tower{t}", new Vector3(0.3f, 0.74f, 0.4f), tp + new Vector3(0f, 0.37f, 0f), "keep_tower");
            Box(root, $"TowerPlinth{t}", new Vector3(0.34f, 0.08f, 0.44f), tp + new Vector3(0f, 0.04f, 0f), "keep_stone");
            Box(root, $"TowerCourse{t}", new Vector3(0.32f, 0.03f, 0.42f), tp + new Vector3(0f, 0.5f, 0f), "keep_stone");
            Box(root, $"TowerSlit{t}", new Vector3(0.025f, 0.09f, 0.01f), tp + new Vector3(0f, 0.32f, 0.205f), "keep_slit");
            Win(root, $"TowerWindow{t}", tp + new Vector3(0f, 0.6f, 0.205f), 0.06f, 0.08f);
            var top = Group(root, $"TowerTop{t}");
            if (s > 0) Wear.IntactOnly(top);
            for (int i = 0; i < 4; i++)
            {
                float mx = -0.1f + (i % 2) * 0.2f, mz = i < 2 ? -0.16f : 0.16f;
                Box(top, $"Merlon{i}", new Vector3(0.08f, 0.08f, 0.08f), tp + new Vector3(mx, 0.78f, mz), "keep_tower");
            }
            SnowSlab(top, $"SnowTop{t}", tp + new Vector3(0f, 0.74f, 0f), new Vector2(0.28f, 0.38f), 0.026f);
            Flag(top, $"Banner{t}", tp + new Vector3(0f, 0.74f, 0f), 0.3f, "keep_banner", "keep_gold");
            Torch(root, $"Torch{t}", new Vector3(s * 0.22f, 0.3f, z + 0.25f), s * 2f);
        }
        // Arch over the passage, doors and portcullis
        Box(root, "Arch", new Vector3(0.52f, 0.2f, 0.36f), new Vector3(0f, 0.56f, z + 0.02f), "keep_tower");
        Box(root, "ArchTrim", new Vector3(0.54f, 0.025f, 0.38f), new Vector3(0f, 0.465f, z + 0.02f), "keep_gold");
        for (int i = 0; i < 3; i++)
            Box(root, $"ArchMerlon{i}", new Vector3(0.08f, 0.07f, 0.06f), new Vector3(-0.15f + i * 0.15f, 0.695f, z - 0.13f), "keep_tower");
        SnowSlab(root, "SnowArch", new Vector3(0f, 0.66f, z + 0.02f), new Vector2(0.5f, 0.34f), 0.026f);
        Box(root, "Passage", new Vector3(0.24f, 0.44f, 0.36f), new Vector3(0f, 0.22f, z + 0.02f), "keep_slit");
        var doors = Wear.IntactOnly(Group(root, "Doors"));
        foreach (float s in new[] { -1f, 1f })
        {
            Box(doors, $"Door{(s < 0 ? "W" : "E")}", new Vector3(0.115f, 0.4f, 0.03f), new Vector3(s * 0.06f, 0.2f, z + 0.17f), "keep_gate", new Vector3(0f, s * -12f, 0f));
            Box(doors, $"Band{(s < 0 ? "W" : "E")}", new Vector3(0.11f, 0.02f, 0.034f), new Vector3(s * 0.06f, 0.28f, z + 0.17f), "metal", new Vector3(0f, s * -12f, 0f));
        }
        var port = Wear.IntactOnly(Group(root, "Portcullis"));
        for (int i = 0; i < 5; i++)
            Box(port, $"Bar{i}", new Vector3(0.012f, 0.22f, 0.012f), new Vector3(-0.1f + i * 0.05f, 0.33f, z - 0.17f), "metal");
        Box(port, "Cross", new Vector3(0.23f, 0.012f, 0.012f), new Vector3(0f, 0.28f, z - 0.17f), "metal");
        Puddle(root, "PuddleRoad", new Vector3(0.03f, 0.015f, 0.2f), 0.1f, 0.06f);
        Puddle(root, "PuddleRoad2", new Vector3(-0.04f, 0.015f, 0.62f), 0.07f, 0.05f);
        Barrel(root, "BarrelA", new Vector3(0.36f, 0f, z + 0.42f));
        Barrel(root, "BarrelB", new Vector3(0.44f, 0f, z + 0.38f));
        Crate(root, "Crate", new Vector3(-0.38f, 0f, z + 0.42f), 0.09f, 12f);

        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MossW", new Vector3(0.006f, 0.1f, 0.3f), new Vector3(-0.248f, 0.05f, z + 0.02f), "moss");
        Box(worn, "MossE", new Vector3(0.2f, 0.08f, 0.006f), new Vector3(0.4f, 0.06f, z + 0.226f), "moss");
        Box(worn, "CrackT", new Vector3(0.008f, 0.2f, 0.004f), new Vector3(-0.45f, 0.42f, z + 0.224f), "crack", new Vector3(0f, 0f, 12f));
        Box(worn, "FadeT", new Vector3(0.16f, 0.2f, 0.004f), new Vector3(0.36f, 0.38f, z + 0.224f), "fade_cool");
        Box(worn, "DirtRoad", new Vector3(0.36f, 0.006f, 0.4f), new Vector3(0f, 0.017f, z + 0.42f), "dirt_stain");
        Box(worn, "PatchDoor", new Vector3(0.05f, 0.08f, 0.006f), new Vector3(-0.07f, 0.12f, z + 0.19f), "plank_new");

        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "BurntDoor", new Vector3(0.22f, 0.26f, 0.03f), new Vector3(0f, 0.13f, z + 0.17f), "scorch", new Vector3(0f, 0f, 5f));
        Box(dmg, "BentBarA", new Vector3(0.012f, 0.2f, 0.012f), new Vector3(-0.05f, 0.34f, z - 0.17f), "metal", new Vector3(0f, 0f, 16f));
        Box(dmg, "BentBarB", new Vector3(0.012f, 0.14f, 0.012f), new Vector3(0.06f, 0.37f, z - 0.17f), "metal", new Vector3(0f, 0f, -10f));
        Box(dmg, "TowerStubE", new Vector3(0.3f, 0.06f, 0.4f), new Vector3(0.4f, 0.77f, z + 0.02f), "rubble", new Vector3(0f, 0f, 6f));
        Lump(dmg, "TopRubble", 0.1f, new Vector3(0.55f, 0.04f, z + 0.36f), new Vector3(1.3f, 0.5f, 1f), "rubble");
        Box(dmg, "FallenMerlon", new Vector3(0.08f, 0.08f, 0.08f), new Vector3(0.7f, 0.04f, z + 0.5f), "keep_tower", new Vector3(0f, 30f, 20f));
        Box(dmg, "ScorchArch", new Vector3(0.4f, 0.16f, 0.006f), new Vector3(0f, 0.56f, z + 0.203f), "scorch");
        Smoke(dmg, "GateSmoke", new Vector3(0f, 0.3f, z + 0.25f), new Color(0.22f, 0.21f, 0.2f), 1.2f, 14);
        return root;
    }

    // ================================================================ Watchtower

    private static Node3D Watchtower()
    {
        var root = new Node3D { Name = "Watchtower" };
        Box(root, "Base", new Vector3(0.56f, 0.26f, 0.56f), new Vector3(0f, 0.13f, 0f), "stone");
        Box(root, "BaseCap", new Vector3(0.6f, 0.03f, 0.6f), new Vector3(0f, 0.275f, 0f), "keep_stone");
        Box(root, "BaseDoor", new Vector3(0.1f, 0.16f, 0.02f), new Vector3(0f, 0.08f, 0.285f), "keep_gate");
        const float py = 1.25f;
        foreach (var (x, z) in new[] { (-0.22f, -0.22f), (0.22f, -0.22f), (-0.22f, 0.22f), (0.22f, 0.22f) })
        {
            Box(root, $"Post{(x < 0 ? "W" : "E")}{(z < 0 ? "N" : "S")}", new Vector3(0.05f, py - 0.29f, 0.05f), new Vector3(x, 0.29f + (py - 0.29f) / 2f, z), "lumber_post");
        }
        // Cross braces on the two camera-facing sides and the back
        foreach (float y in new[] { 0.55f, 0.95f })
        {
            Box(root, $"BraceS{y:0.0}", new Vector3(0.5f, 0.02f, 0.02f), new Vector3(0f, y, 0.22f), "lumber_wood", new Vector3(0f, 0f, 38f));
            Box(root, $"BraceE{y:0.0}", new Vector3(0.02f, 0.02f, 0.5f), new Vector3(0.22f, y, 0f), "lumber_wood", new Vector3(38f, 0f, 0f));
            Box(root, $"BraceN{y:0.0}", new Vector3(0.5f, 0.02f, 0.02f), new Vector3(0f, y, -0.22f), "lumber_wood", new Vector3(0f, 0f, -38f));
            Box(root, $"BraceW{y:0.0}", new Vector3(0.02f, 0.02f, 0.5f), new Vector3(-0.22f, y, 0f), "lumber_wood", new Vector3(-38f, 0f, 0f));
        }
        // Ladder on the south face
        Box(root, "LadderL", new Vector3(0.015f, 0.98f, 0.015f), new Vector3(-0.05f, 0.78f, 0.26f), "lumber_wood", new Vector3(-4f, 0f, 0f));
        Box(root, "LadderR", new Vector3(0.015f, 0.98f, 0.015f), new Vector3(0.05f, 0.78f, 0.26f), "lumber_wood", new Vector3(-4f, 0f, 0f));
        for (int i = 0; i < 8; i++)
            Box(root, $"Rung{i}", new Vector3(0.1f, 0.012f, 0.012f), new Vector3(0f, 0.36f + i * 0.11f, 0.262f - i * 0.0077f), "lumber_wood");
        // Platform, railing, brazier
        Box(root, "Platform", new Vector3(0.66f, 0.05f, 0.66f), new Vector3(0f, py, 0f), "lumber_wood");
        SnowSlab(root, "SnowPlatform", new Vector3(0f, py + 0.025f, 0f), new Vector2(0.62f, 0.62f), 0.024f);
        var rail = Group(root, "Railing");
        foreach (var (x, z) in new[] { (-0.31f, -0.31f), (0.31f, -0.31f), (-0.31f, 0.31f), (0.31f, 0.31f) })
            Box(rail, $"RailPost{x:0.0}{z:0.0}", new Vector3(0.025f, 0.38f, 0.025f), new Vector3(x, py + 0.19f, z), "lumber_post");
        Box(rail, "RailN", new Vector3(0.64f, 0.02f, 0.02f), new Vector3(0f, py + 0.14f, -0.31f), "lumber_wood");
        Box(rail, "RailW", new Vector3(0.02f, 0.02f, 0.64f), new Vector3(-0.31f, py + 0.14f, 0f), "lumber_wood");
        Box(rail, "RailE", new Vector3(0.02f, 0.02f, 0.64f), new Vector3(0.31f, py + 0.14f, 0f), "lumber_wood");
        Wear.IntactOnly(Box(rail, "RailS", new Vector3(0.64f, 0.02f, 0.02f), new Vector3(0f, py + 0.14f, 0.31f), "lumber_wood"));
        var brazier = Wear.IntactOnly(Group(root, "Brazier", new Vector3(0.14f, py + 0.025f, 0.14f)));
        Cyl(brazier, "Bowl", 0.06f, 0.035f, 0.05f, new Vector3(0f, 0.09f, 0f), "metal", 7);
        Cyl(brazier, "Stand", 0.01f, 0.02f, 0.07f, new Vector3(0f, 0.035f, 0f), "metal", 5);
        var flame = Wave(Group(brazier, "BrazierFlame", new Vector3(0f, 0.13f, 0f)), "flicker", 0.35f, 8f, 0.7f);
        Box(flame, "Flame", new Vector3(0.05f, 0.08f, 0.05f), new Vector3(0f, 0.02f, 0f), "flame", new Vector3(0f, 45f, 0f));
        NightLight(brazier, "BrazierLight", new Vector3(0f, 0.2f, 0f), new Color(1f, 0.6f, 0.25f), 2.1f, 2.2f);
        // Pyramid roof on four poles
        var roof = Wear.IntactOnly(Group(root, "RoofGroup"));
        foreach (var (x, z) in new[] { (-0.29f, -0.29f), (0.29f, -0.29f), (-0.29f, 0.29f), (0.29f, 0.29f) })
            Box(roof, $"RoofPole{x:0.0}{z:0.0}", new Vector3(0.02f, 0.3f, 0.02f), new Vector3(x, py + 0.4f, z), "lumber_post");
        Cyl(roof, "Roof", 0f, 0.5f, 0.34f, new Vector3(0f, py + 0.72f, 0f), "lumber_roof", 4, new Vector3(0f, 45f, 0f));
        SnowCone(roof, "SnowRoof", new Vector3(0f, py + 0.89f, 0f), 0.5f, 0.34f, 0.62f);
        Flag(roof, "Pennant", new Vector3(0f, py + 0.86f, 0f), 0.24f, "cloth_spear", "keep_gold", 3, 0.05f);
        // A woodpile and a horn post at the foot
        for (int i = 0; i < 3; i++)
            Cyl(root, $"Wood{i}", 0.03f, 0.03f, 0.24f, new Vector3(0.45f, 0.03f, -0.1f + i * 0.065f), "log", 6, new Vector3(90f, 0f, 0f));
        SnowSlab(root, "SnowWood", new Vector3(0.45f, 0.06f, -0.035f), new Vector2(0.07f, 0.24f), 0.02f);
        Box(root, "Path", new Vector3(0.14f, 0.015f, 0.6f), new Vector3(0f, 0.008f, 0.6f), "dirt");
        Puddle(root, "PuddlePath", new Vector3(0.02f, 0.015f, 0.62f), 0.08f, 0.06f);

        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MossBase", new Vector3(0.3f, 0.08f, 0.006f), new Vector3(-0.1f, 0.05f, 0.284f), "moss");
        Box(worn, "MossBaseE", new Vector3(0.006f, 0.1f, 0.3f), new Vector3(0.284f, 0.06f, 0.08f), "moss");
        Box(worn, "CrackBase", new Vector3(0.008f, 0.14f, 0.004f), new Vector3(0.16f, 0.15f, 0.283f), "crack", new Vector3(0f, 0f, -14f));
        Box(worn, "PatchPlatform", new Vector3(0.14f, 0.012f, 0.1f), new Vector3(-0.15f, py + 0.028f, 0.18f), "plank_new");
        Box(worn, "DirtBase", new Vector3(0.56f, 0.06f, 0.008f), new Vector3(0f, 0.03f, 0.285f), "dirt_stain");
        Lump(worn, "Weeds", 0.04f, new Vector3(-0.32f, 0.03f, 0.3f), new Vector3(1f, 0.8f, 1f), "leaf");

        var dmg = Wear.Group(root, WearStage.Damaged);
        Cyl(dmg, "FallenRoof", 0f, 0.5f, 0.34f, new Vector3(0.6f, 0.17f, 0.5f), "lumber_roof", 4, new Vector3(20f, 45f, 75f));
        Box(dmg, "BrokenRail", new Vector3(0.36f, 0.02f, 0.02f), new Vector3(0.12f, py + 0.06f, 0.33f), "lumber_wood", new Vector3(0f, 0f, -24f));
        Box(dmg, "FallenRail", new Vector3(0.3f, 0.02f, 0.02f), new Vector3(0.2f, 0.012f, 0.45f), "lumber_wood", new Vector3(0f, 25f, 0f));
        Box(dmg, "ScorchPostS", new Vector3(0.056f, 0.4f, 0.056f), new Vector3(0.22f, 0.8f, 0.22f), "scorch");
        Box(dmg, "ScorchPlatform", new Vector3(0.3f, 0.01f, 0.3f), new Vector3(0.1f, py + 0.028f, 0.1f), "scorch");
        Box(dmg, "KnockedBrazier", new Vector3(0.1f, 0.04f, 0.06f), new Vector3(-0.42f, 0.03f, 0.42f), "metal", new Vector3(30f, 20f, 80f));
        Lump(dmg, "Ash", 0.06f, new Vector3(-0.35f, 0.02f, 0.45f), new Vector3(1.3f, 0.35f, 1f), "scorch");
        Smoke(dmg, "TowerSmoke", new Vector3(0f, py + 0.1f, 0f), new Color(0.24f, 0.22f, 0.2f), 1.1f, 12);
        return root;
    }

    // ================================================================ Chapel

    private static Node3D Chapel()
    {
        var root = new Node3D { Name = "Chapel" };
        var nave = new Vector3(0.5f, 0.42f, 0.86f);
        var at = new Vector3(-0.15f, 0f, 0.05f);
        Box(root, "Plinth", new Vector3(0.56f, 0.05f, 0.92f), at + new Vector3(0f, 0.025f, 0f), "stone");
        var roof = Hall(root, "Nave", nave, at, "chapel_stone", "slate", alongX: false, roofH: 0.44f, ridge: "keep_stone");
        // Buttresses down the east side, lancet windows between them
        for (int i = 0; i < 3; i++)
        {
            float z = at.Z - 0.3f + i * 0.3f;
            Box(root, $"Buttress{i}", new Vector3(0.06f, 0.3f, 0.06f), new Vector3(at.X + 0.27f, 0.15f, z), "keep_stone", new Vector3(0f, 0f, -8f));
            if (i < 2) Win(root, $"Lancet{i}", new Vector3(at.X + 0.255f, 0.24f, z + 0.15f), 0.05f, 0.16f, eastFace: true);
        }
        // South front: door with arch, round window above, steps
        Box(root, "Door", new Vector3(0.13f, 0.22f, 0.02f), at + new Vector3(0f, 0.11f, 0.435f), "keep_gate");
        Box(root, "DoorArch", new Vector3(0.17f, 0.04f, 0.03f), at + new Vector3(0f, 0.235f, 0.437f), "keep_stone");
        Cyl(root, "RoseWindow", 0.06f, 0.06f, 0.02f, at + new Vector3(0f, 0.5f, 0.44f), "window", 10, new Vector3(90f, 0f, 0f));
        Cyl(root, "RoseFrame", 0.072f, 0.072f, 0.015f, at + new Vector3(0f, 0.5f, 0.436f), "keep_stone", 10, new Vector3(90f, 0f, 0f));
        Box(root, "Step", new Vector3(0.22f, 0.03f, 0.08f), at + new Vector3(0f, 0.015f, 0.5f), "stone");
        // Bell tower at the north end with a swinging bell and a spire
        var tp = at + new Vector3(0f, 0f, -0.5f);
        Box(root, "BellTower", new Vector3(0.28f, 0.82f, 0.28f), tp + new Vector3(0f, 0.41f, 0f), "chapel_stone");
        Box(root, "BellCourse", new Vector3(0.3f, 0.03f, 0.3f), tp + new Vector3(0f, 0.62f, 0f), "keep_stone");
        foreach (var (dx, dz, ry) in new[] { (0f, 0.141f, 0f), (0.141f, 0f, 90f) })
            Box(root, $"Louvre{ry}", new Vector3(0.1f, 0.12f, 0.02f), tp + new Vector3(dx, 0.73f, dz), "keep_slit", new Vector3(0f, ry, 0f));
        // The bell hangs still and peals every Ambient.PealPeriod seconds (or when rung from the Life tab); phase 12 puts
        // the first peal 6 s after the board opens. Soft rings spread from the belfry while it peals (fx, never exported).
        var bell = Wave(Group(root, "Bell", tp + new Vector3(0f, 0.79f, 0.15f)), "bell", 34f, 3.4f, 12f, Vector3.Right, stopWhenDamaged: true);
        Cyl(bell, "BellBody", 0.022f, 0.038f, 0.05f, new Vector3(0f, -0.035f, 0f), "keep_gold", 8);
        Sphere(bell, "Clapper", 0.008f, new Vector3(0f, -0.062f, 0f), "metal");
        var chimes = Group(root, "Chimes", tp + new Vector3(0f, 0.74f, 0f));
        chimes.SetMeta("fx", true);
        for (int i = 0; i < 2; i++)
        {
            var chime = Wave(Group(chimes, $"Chime{i}"), "chime", i * 0.5f, 0.9f, 12f, stopWhenDamaged: true);
            chime.Visible = false;
            var ring = Ring(chime, "Ring", 0.16f, 0.175f, Vector3.Zero, "ripple", 18);
            ring.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
            ring.MaterialOverride = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(1f, 0.86f, 0.42f, 0f),
            };
        }
        var spire = Wear.IntactOnly(Group(root, "SpireGroup"));
        Cyl(spire, "Spire", 0f, 0.22f, 0.46f, tp + new Vector3(0f, 1.05f, 0f), "slate", 4, new Vector3(0f, 45f, 0f));
        Box(spire, "SpireCross", new Vector3(0.012f, 0.08f, 0.012f), tp + new Vector3(0f, 1.32f, 0f), "keep_gold");
        Box(spire, "SpireCrossBar", new Vector3(0.05f, 0.012f, 0.012f), tp + new Vector3(0f, 1.33f, 0f), "keep_gold");
        SnowCone(spire, "SnowSpire", tp + new Vector3(0f, 1.28f, 0f), 0.22f, 0.46f, 0.55f);
        // Churchyard: headstones, yew, path, low wall
        for (int i = 0; i < 4; i++)
        {
            var hs = new Vector3(0.42f + (i % 2) * 0.2f, 0f, -0.35f + (i / 2) * 0.32f);
            Box(root, $"Headstone{i}", new Vector3(0.06f, 0.08f, 0.02f), hs + new Vector3(0f, 0.04f, 0f), "quarry_block", new Vector3(i == 3 ? 10f : 0f, 0f, i == 2 ? 6f : 0f));
            Cyl(root, $"HeadstoneTop{i}", 0.03f, 0.03f, 0.02f, hs + new Vector3(0f, 0.08f, 0f), "quarry_block", 6, new Vector3(90f, 0f, 0f));
            SnowSlab(root, $"SnowStone{i}", hs + new Vector3(0f, 0.11f, 0f), new Vector2(0.05f, 0.02f), 0.015f);
        }
        Pine(root, "Yew", new Vector3(0.6f, 0f, 0.5f), 0.75f);
        Box(root, "Path", new Vector3(0.14f, 0.015f, 0.38f), at + new Vector3(0f, 0.008f, 0.72f), "dirt");
        Box(root, "YardWallE", new Vector3(0.04f, 0.08f, 1.4f), new Vector3(0.84f, 0.04f, -0.05f), "stone");
        SnowSlab(root, "SnowYardWall", new Vector3(0.84f, 0.08f, -0.05f), new Vector2(0.04f, 1.38f), 0.02f);
        NightLight(root, "DoorLamp", at + new Vector3(0.12f, 0.3f, 0.5f), new Color(1f, 0.74f, 0.4f), 0.95f, 1.05f);
        Box(root, "Lamp", new Vector3(0.03f, 0.04f, 0.03f), at + new Vector3(0.12f, 0.27f, 0.45f), "window");
        Puddle(root, "PuddlePath", at + new Vector3(0.02f, 0.015f, 0.75f), 0.07f, 0.05f);

        var worn = Wear.Group(root, WearStage.Worn);
        HallWear(worn, Wear.Group(root, WearStage.Damaged), roof, nave, at, "Nave");
        Box(worn, "MossTower", new Vector3(0.006f, 0.16f, 0.2f), tp + new Vector3(0.143f, 0.1f, 0f), "moss");
        Lump(worn, "WeedsYard", 0.04f, new Vector3(0.5f, 0.03f, -0.1f), new Vector3(1.2f, 0.7f, 1f), "leaf");
        Box(worn, "LeaningStone", new Vector3(0.06f, 0.08f, 0.02f), new Vector3(0.62f, 0.035f, 0.1f), "quarry_block", new Vector3(18f, 0f, 0f));

        var dmg = root.GetNode<Node3D>("Wear_Damaged");
        Cyl(dmg, "SpireStub", 0.1f, 0.15f, 0.08f, tp + new Vector3(0f, 0.86f, 0f), "rubble", 4, new Vector3(0f, 45f, 0f));
        Cyl(dmg, "FallenSpire", 0f, 0.22f, 0.46f, new Vector3(-0.62f, 0.14f, -0.5f), "slate", 4, new Vector3(10f, 30f, 95f));
        Box(dmg, "BrokenRose", new Vector3(0.1f, 0.1f, 0.006f), at + new Vector3(0f, 0.5f, 0.452f), "hole", new Vector3(0f, 0f, 45f));
        Lump(dmg, "Rubble", 0.08f, new Vector3(-0.5f, 0.03f, -0.3f), new Vector3(1.3f, 0.5f, 1f), "rubble");
        Box(dmg, "ToppledStone", new Vector3(0.06f, 0.08f, 0.02f), new Vector3(0.62f, 0.012f, -0.03f), "quarry_block", new Vector3(90f, 20f, 0f));
        return root;
    }

    // ================================================================ Academy

    private static Node3D Academy()
    {
        var root = new Node3D { Name = "Academy" };
        var hall = new Vector3(0.95f, 0.5f, 0.5f);
        var at = new Vector3(-0.2f, 0f, -0.3f);
        Box(root, "Plinth", new Vector3(1.0f, 0.05f, 0.56f), at + new Vector3(0f, 0.025f, 0f), "stone");
        var roof = Hall(root, "Hall", hall, at, "chapel_stone", "slate", alongX: true, roofH: 0.3f, ridge: "keep_gold");
        Box(root, "Cornice", new Vector3(0.98f, 0.03f, 0.53f), at + new Vector3(0f, 0.5f, 0f), "keep_stone");
        // Tall arched windows and a portico of columns on the south face
        for (int i = 0; i < 4; i++)
        {
            float x = at.X - 0.36f + i * 0.24f;
            Win(root, $"Window{i}", new Vector3(x, 0.3f, at.Z + 0.255f), 0.08f, 0.2f);
            Cyl(root, $"WindowArch{i}", 0.04f, 0.04f, 0.02f, new Vector3(x, 0.4f, at.Z + 0.256f), "window", 8, new Vector3(90f, 0f, 0f));
        }
        Box(root, "Porch", new Vector3(0.4f, 0.04f, 0.18f), new Vector3(at.X, 0.02f, at.Z + 0.34f), "keep_stone");
        foreach (float x in new[] { -0.15f, -0.05f, 0.05f, 0.15f })
            Cyl(root, $"Column{x:0.00}", 0.018f, 0.02f, 0.4f, new Vector3(at.X + x, 0.24f, at.Z + 0.4f), "farm_trim", 6);
        Box(root, "Pediment", new Vector3(0.42f, 0.05f, 0.2f), new Vector3(at.X, 0.46f, at.Z + 0.34f), "farm_trim");
        Prism(root, "PedimentTop", new Vector3(0.42f, 0.1f, 0.2f), new Vector3(at.X, 0.535f, at.Z + 0.34f), "farm_trim");
        SnowSlab(root, "SnowPediment", new Vector3(at.X, 0.485f, at.Z + 0.34f), new Vector2(0.4f, 0.18f), 0.02f);
        Box(root, "Door", new Vector3(0.1f, 0.2f, 0.02f), new Vector3(at.X, 0.12f, at.Z + 0.256f), "keep_gate");
        Box(root, "PorchLamp", new Vector3(0.03f, 0.04f, 0.03f), new Vector3(at.X + 0.09f, 0.24f, at.Z + 0.28f), "window");
        NightLight(root, "PorchLight", new Vector3(at.X + 0.09f, 0.25f, at.Z + 0.35f), new Color(1f, 0.76f, 0.44f), 0.85f, 1.0f);
        // Round observatory tower at the east end: copper dome turning slowly, telescope
        var tp = new Vector3(0.52f, 0f, -0.3f);
        Cyl(root, "Tower", 0.2f, 0.21f, 0.85f, tp + new Vector3(0f, 0.425f, 0f), "chapel_stone", 10);
        Cyl(root, "TowerBand", 0.215f, 0.215f, 0.03f, tp + new Vector3(0f, 0.55f, 0f), "keep_gold", 10);
        Win(root, "TowerWindow", tp + new Vector3(0f, 0.4f, 0.205f), 0.06f, 0.12f);
        Win(root, "TowerWindowE", tp + new Vector3(0.205f, 0.66f, 0f), 0.06f, 0.1f, eastFace: true);
        var dome = Wear.IntactOnly(Wave(Group(root, "Dome", tp + new Vector3(0f, 0.85f, 0f)), "vane", 48f, 0.42f, stopWhenDamaged: true));
        Lump(dome, "DomeShell", 0.21f, Vector3.Zero, new Vector3(1f, 0.85f, 1f), "copper");
        Box(dome, "Slot", new Vector3(0.05f, 0.2f, 0.02f), new Vector3(0f, 0.08f, 0.17f), "keep_slit", new Vector3(-35f, 0f, 0f));
        Cyl(dome, "Telescope", 0.016f, 0.022f, 0.24f, new Vector3(0f, 0.16f, 0.16f), "keep_gold", 6, new Vector3(55f, 0f, 0f));
        SnowDome(dome, "SnowDome", new Vector3(0f, 0.17f, 0f), 0.17f);
        // Garden: sundial, bench, book cart, banner
        Cyl(root, "Sundial", 0.05f, 0.06f, 0.1f, new Vector3(0.1f, 0.05f, 0.45f), "keep_stone", 8);
        Box(root, "Gnomon", new Vector3(0.006f, 0.04f, 0.04f), new Vector3(0.1f, 0.12f, 0.45f), "metal", new Vector3(35f, 0f, 0f));
        SnowSlab(root, "SnowSundial", new Vector3(0.1f, 0.1f, 0.45f), new Vector2(0.09f, 0.09f), 0.018f);
        Box(root, "Bench", new Vector3(0.22f, 0.02f, 0.06f), new Vector3(-0.45f, 0.07f, 0.4f), "lumber_wood");
        foreach (float x in new[] { -0.54f, -0.36f })
            Box(root, $"BenchLeg{x:0.00}", new Vector3(0.02f, 0.06f, 0.05f), new Vector3(x, 0.03f, 0.4f), "lumber_post");
        var cart = Group(root, "BookCart", new Vector3(0.45f, 0f, 0.35f), new Vector3(0f, -20f, 0f));
        Box(cart, "Bed", new Vector3(0.16f, 0.04f, 0.1f), new Vector3(0f, 0.08f, 0f), "lumber_wood");
        Cyl(cart, "Wheel", 0.04f, 0.04f, 0.012f, new Vector3(0f, 0.04f, 0.056f), "lumber_post", 8, new Vector3(90f, 0f, 0f));
        for (int i = 0; i < 4; i++)
            Box(cart, $"Book{i}", new Vector3(0.025f, 0.05f, 0.07f), new Vector3(-0.05f + i * 0.032f, 0.125f, 0f), i % 2 == 0 ? "cloth_spear" : "keep_banner");
        SnowSlab(cart, "SnowBooks", new Vector3(0f, 0.15f, 0f), new Vector2(0.14f, 0.08f), 0.018f);
        Flag(root, "Banner", new Vector3(-0.62f, 0f, 0.15f), 0.6f, "cloth_spear", "keep_gold");
        Box(root, "Path", new Vector3(0.12f, 0.015f, 0.5f), new Vector3(at.X, 0.008f, 0.62f), "dirt");
        Puddle(root, "PuddlePath", new Vector3(at.X, 0.015f, 0.6f), 0.07f, 0.06f);
        Puddle(root, "PuddleGarden", new Vector3(0.3f, 0f, 0.6f), 0.08f, 0.05f, 15f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, hall, at, "Hall");
        Box(worn, "MossTower", new Vector3(0.14f, 0.12f, 0.006f), tp + new Vector3(0.03f, 0.1f, 0.206f), "moss");
        Lump(worn, "WeedsGarden", 0.04f, new Vector3(-0.1f, 0.03f, 0.5f), new Vector3(1.2f, 0.8f, 1f), "leaf");
        Box(worn, "FadeColumn", new Vector3(0.04f, 0.2f, 0.006f), new Vector3(at.X - 0.15f, 0.2f, at.Z + 0.42f), "fade_cool");
        Lump(dmg, "BrokenDome", 0.16f, tp + new Vector3(0f, 0.86f, 0f), new Vector3(1f, 0.45f, 1f), "copper", 40f);
        Lump(dmg, "DomeShard", 0.07f, new Vector3(0.78f, 0.03f, 0.1f), new Vector3(1.3f, 0.5f, 1f), "copper", 20f);
        Cyl(dmg, "FallenTelescope", 0.016f, 0.022f, 0.24f, new Vector3(0.7f, 0.025f, 0.25f), "keep_gold", 6, new Vector3(0f, 30f, 90f));
        Box(dmg, "ToppledColumn", new Vector3(0.04f, 0.4f, 0.04f), new Vector3(at.X + 0.1f, 0.03f, at.Z + 0.6f), "farm_trim", new Vector3(90f, 70f, 0f));
        Lump(dmg, "Pages", 0.05f, new Vector3(0.38f, 0.01f, 0.48f), new Vector3(1.5f, 0.2f, 1f), "farm_trim");
        Smoke(dmg, "HallSmoke", new Vector3(at.X + 0.1f, 0.75f, at.Z), new Color(0.24f, 0.22f, 0.2f), 1f, 12);
        return root;
    }

    // ================================================================ Mint

    private static Node3D Mint()
    {
        var root = new Node3D { Name = "Mint" };
        var body = new Vector3(0.8f, 0.46f, 0.58f);
        var at = new Vector3(-0.1f, 0f, -0.25f);
        Box(root, "Plinth", new Vector3(0.86f, 0.06f, 0.64f), at + new Vector3(0f, 0.03f, 0f), "stone");
        var roof = Hall(root, "Strongroom", body, at, "keep_stone", "slate", alongX: true, roofH: 0.26f, ridge: "keep_gold");
        Box(root, "GoldCourse", new Vector3(0.82f, 0.03f, 0.6f), at + new Vector3(0f, 0.44f, 0f), "keep_gold");
        foreach (float x in new[] { -0.4f, 0.4f })
        foreach (float z in new[] { -0.29f, 0.29f })
            Box(root, $"Quoin{x:0.0}{z:0.00}", new Vector3(0.06f, 0.46f, 0.06f), at + new Vector3(x, 0.23f, z), "keep_tower");
        // Iron-banded door and barred windows on the south face
        Box(root, "Door", new Vector3(0.13f, 0.22f, 0.025f), at + new Vector3(0f, 0.11f, 0.3f), "keep_gate");
        Box(root, "DoorLamp", new Vector3(0.03f, 0.04f, 0.03f), at + new Vector3(0.11f, 0.26f, 0.32f), "window");
        NightLight(root, "DoorLight", at + new Vector3(0.11f, 0.27f, 0.38f), new Color(1f, 0.72f, 0.36f), 0.85f, 0.95f);
        foreach (float y in new[] { 0.06f, 0.16f })
            Box(root, $"DoorBand{y:0.00}", new Vector3(0.14f, 0.018f, 0.03f), at + new Vector3(0f, y, 0.3f), "metal");
        Box(root, "DoorStep", new Vector3(0.2f, 0.03f, 0.08f), at + new Vector3(0f, 0.015f, 0.34f), "stone");
        foreach (float x in new[] { -0.26f, 0.26f })
        {
            Win(root, $"Window{x:0.0}", at + new Vector3(x, 0.28f, 0.293f), 0.1f, 0.1f);
            for (int i = 0; i < 3; i++)
                Box(root, $"Bar{x:0.0}{i}", new Vector3(0.008f, 0.11f, 0.008f), at + new Vector3(x - 0.03f + i * 0.03f, 0.28f, 0.305f), "metal");
        }
        // Furnace chimney with smoke (breaks when damaged)
        var chim = Wear.IntactOnly(Group(root, "ChimneyGroup"));
        Box(chim, "Chimney", new Vector3(0.12f, 0.46f, 0.12f), at + new Vector3(-0.26f, 0.68f, -0.12f), "cottage_chimney");
        Box(chim, "ChimneyCap", new Vector3(0.15f, 0.03f, 0.15f), at + new Vector3(-0.26f, 0.92f, -0.12f), "stone");
        SnowSlab(chim, "SnowChimney", at + new Vector3(-0.26f, 0.935f, -0.12f), new Vector2(0.14f, 0.14f), 0.022f);
        Smoke(chim, "FurnaceSmoke", at + new Vector3(-0.26f, 0.96f, -0.12f), new Color(0.5f, 0.48f, 0.46f), 1.0f, 16);
        // Lean-to with the coin press: its weighted bar swings round on the screw
        var lean = new Vector3(0.52f, 0f, 0.2f);
        foreach (var (x, z) in new[] { (-0.14f, -0.14f), (0.14f, -0.14f), (-0.14f, 0.14f), (0.14f, 0.14f) })
            Box(root, $"LeanPost{x:0.00}{z:0.00}", new Vector3(0.03f, 0.34f, 0.03f), lean + new Vector3(x, 0.17f, z), "lumber_post");
        var leanRoof = Wear.IntactOnly(Group(root, "LeanRoofFrame", lean + new Vector3(0f, 0.36f, 0f), new Vector3(10f, 0f, 0f)));
        Box(leanRoof, "LeanRoof", new Vector3(0.36f, 0.03f, 0.36f), Vector3.Zero, "slate");
        SnowSlab(leanRoof, "SnowLean", new Vector3(0f, 0.015f, 0f), new Vector2(0.34f, 0.34f), 0.022f);
        Box(root, "PressBase", new Vector3(0.14f, 0.06f, 0.14f), lean + new Vector3(0f, 0.03f, 0f), "quarry_dark");
        Box(root, "PressFrame", new Vector3(0.12f, 0.2f, 0.03f), lean + new Vector3(0f, 0.14f, -0.05f), "metal");
        Box(root, "PressHead", new Vector3(0.14f, 0.03f, 0.12f), lean + new Vector3(0f, 0.24f, 0f), "metal");
        var press = Spin(Group(root, "PressBar", lean + new Vector3(0f, 0.27f, 0f)), Vector3.Up, 2.2f);
        Cyl(press, "Screw", 0.012f, 0.012f, 0.08f, new Vector3(0f, -0.02f, 0f), "metal", 6);
        Box(press, "Bar", new Vector3(0.24f, 0.012f, 0.012f), new Vector3(0f, 0.02f, 0f), "metal");
        Sphere(press, "WeightA", 0.022f, new Vector3(-0.12f, 0.02f, 0f), "quarry_dark");
        Sphere(press, "WeightB", 0.022f, new Vector3(0.12f, 0.02f, 0f), "quarry_dark");
        // Coin chest and stacks
        Box(root, "Chest", new Vector3(0.14f, 0.08f, 0.09f), new Vector3(0.45f, 0.04f, 0.58f), "keep_gate");
        Box(root, "ChestLid", new Vector3(0.145f, 0.025f, 0.095f), new Vector3(0.45f, 0.092f, 0.58f), "metal");
        for (int i = 0; i < 3; i++)
            Cyl(root, $"Coins{i}", 0.018f, 0.018f, 0.02f + i * 0.012f, new Vector3(0.6f + i * 0.04f, 0.01f + i * 0.006f, 0.6f), "keep_gold", 8);
        Box(root, "Path", new Vector3(0.14f, 0.015f, 0.6f), new Vector3(at.X, 0.008f, 0.4f), "keep_yard");
        Puddle(root, "PuddlePath", new Vector3(at.X, 0.015f, 0.45f), 0.07f, 0.06f);
        Puddle(root, "PuddleSide", new Vector3(-0.6f, 0f, 0.4f), 0.08f, 0.05f, 20f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Strongroom");
        Box(worn, "RustBand", new Vector3(0.14f, 0.02f, 0.032f), at + new Vector3(0f, 0.06f, 0.302f), "dirt_stain");
        Box(worn, "PatchLean", new Vector3(0.12f, 0.012f, 0.1f), lean + new Vector3(0.05f, 0.385f, 0.05f), "plank_new");
        Box(dmg, "ChimneyStub", new Vector3(0.12f, 0.28f, 0.12f), at + new Vector3(-0.26f, 0.59f, -0.12f), "cottage_chimney");
        Lump(dmg, "Bricks", 0.05f, new Vector3(-0.62f, 0.03f, 0.2f), new Vector3(1.2f, 0.6f, 1f), "cottage_chimney");
        Box(dmg, "CollapsedLean", new Vector3(0.36f, 0.03f, 0.36f), lean + new Vector3(0.06f, 0.12f, 0.04f), "slate", new Vector3(8f, 0f, -36f));
        Box(dmg, "BurstChest", new Vector3(0.145f, 0.025f, 0.095f), new Vector3(0.52f, 0.02f, 0.72f), "metal", new Vector3(80f, 30f, 0f));
        Lump(dmg, "SpilledCoins", 0.05f, new Vector3(0.48f, 0.01f, 0.7f), new Vector3(1.6f, 0.2f, 1f), "keep_gold");
        return root;
    }

    // ================================================================ Market

    private static Node3D Market()
    {
        var root = new Node3D { Name = "Market" };
        Box(root, "Square", new Vector3(1.6f, 0.02f, 1.6f), new Vector3(0f, 0.01f, 0f), "keep_yard");
        for (int i = 0; i < 4; i++)
            Box(root, $"Kerb{i}", i < 2 ? new Vector3(1.64f, 0.035f, 0.04f) : new Vector3(0.04f, 0.035f, 1.64f),
                i < 2 ? new Vector3(0f, 0.018f, i == 0 ? -0.8f : 0.8f) : new Vector3(i == 2 ? -0.8f : 0.8f, 0.018f, 0f), "stone");
        // Fountain with a spout column
        Cyl(root, "Basin", 0.24f, 0.26f, 0.09f, new Vector3(0f, 0.065f, 0f), "keep_stone", 10);
        Cyl(root, "BasinWater", 0.2f, 0.2f, 0.01f, new Vector3(0f, 0.105f, 0f), "water", 10);
        Cyl(root, "Spout", 0.035f, 0.045f, 0.24f, new Vector3(0f, 0.2f, 0f), "keep_stone", 8);
        Cyl(root, "SpoutBowl", 0.08f, 0.04f, 0.04f, new Vector3(0f, 0.33f, 0f), "keep_stone", 8);
        Sphere(root, "SpoutFinial", 0.025f, new Vector3(0f, 0.37f, 0f), "keep_gold");
        for (int i = 0; i < 3; i++)
        {
            var ripple = Wave(Group(root, $"Ripple{i}", new Vector3(0f, 0.112f, 0f)), "ripple", 0f, 0.5f, i / 3f);
            Ring(ripple, "Ring", 0.17f, 0.19f, Vector3.Zero, "ripple", 16).Scale = new Vector3(1f, 0.15f, 1f);
        }
        SnowDisc(root, "IceBasin", new Vector3(0f, 0.11f, 0f), 0.2f);
        // Three stalls around the square (the north-east stall's awning comes down when damaged)
        var stallA = PropFactory.Create("MarketStall");
        stallA.Name = "StallN";
        stallA.Position = new Vector3(-0.35f, 0f, -0.52f);
        root.AddChild(stallA);
        var stallB = PropFactory.Create("MarketStall");
        stallB.Name = "StallE";
        stallB.Position = new Vector3(0.52f, 0f, -0.2f);
        stallB.RotationDegrees = new Vector3(0f, -90f, 0f);
        root.AddChild(stallB);
        Wear.IntactOnly(stallB.GetNode<Node3D>("Awning"));
        var stallC = PropFactory.Create("MarketStall");
        stallC.Name = "StallW";
        stallC.Position = new Vector3(-0.52f, 0f, 0.32f);
        stallC.RotationDegrees = new Vector3(0f, 90f, 0f);
        root.AddChild(stallC);
        // Open / closed: Main shows "MarketOpen" (a green trading pennant on a pole) by dawn and day and "MarketClosed"
        // (cloth covers over the three counters) at dusk and night, or forces either from the Life tab. Both are fx:
        // state dressing that is never exported.
        var open = Group(root, "MarketOpen");
        open.SetMeta("fx", true);
        Cyl(open, "OpenPole", 0.009f, 0.009f, 0.46f, new Vector3(0.7f, 0.23f, -0.68f), "lumber_post", 5);
        Sphere(open, "OpenFinial", 0.014f, new Vector3(0.7f, 0.47f, -0.68f), "keep_gold");
        var pennant = Wave(Group(open, "OpenPennant", new Vector3(0.7f, 0.41f, -0.68f)), "flutter", 20f, 5.4f, 0.6f);
        Box(pennant, "Cloth", new Vector3(0.13f, 0.065f, 0.006f), new Vector3(0.07f, 0f, 0f), "leaf");
        Box(pennant, "Trim", new Vector3(0.13f, 0.012f, 0.007f), new Vector3(0.07f, -0.026f, 0f), "keep_gold");
        var closed = Group(root, "MarketClosed");
        closed.SetMeta("fx", true);
        closed.Visible = false;
        foreach (var stall in new[] { stallA, stallB, stallC })
        {
            var cover = Group(closed, $"Cover{stall.Name}", stall.Position, stall.RotationDegrees);
            Box(cover, "Cloth", new Vector3(0.48f, 0.05f, 0.17f), new Vector3(0f, 0.18f, 0.08f), "farm_silo");
            Box(cover, "Drape", new Vector3(0.48f, 0.1f, 0.012f), new Vector3(0f, 0.13f, 0.166f), "farm_silo");
            Box(cover, "Rope", new Vector3(0.012f, 0.052f, 0.18f), new Vector3(0f, 0.181f, 0.08f), "quarry_rope");
        }
        // Crates, barrels, sacks and a hand cart
        Crate(root, "CrateA", new Vector3(0.45f, 0f, 0.5f), 0.1f, 10f);
        Crate(root, "CrateB", new Vector3(0.58f, 0f, 0.55f), 0.08f, -15f, "plank_new");
        Crate(root, "CrateC", new Vector3(0.5f, 0.09f, 0.52f), 0.07f, 30f);
        Barrel(root, "BarrelA", new Vector3(0.3f, 0f, 0.62f));
        Barrel(root, "BarrelB", new Vector3(-0.1f, 0f, 0.62f));
        Lump(root, "Sack", 0.045f, new Vector3(0.2f, 0.04f, 0.58f), new Vector3(1f, 1.1f, 0.9f), "farm_silo");
        SnowSlab(root, "SnowCrates", new Vector3(0.5f, 0.15f, 0.52f), new Vector2(0.07f, 0.07f), 0.018f);
        Puddle(root, "PuddleSquare", new Vector3(0.3f, 0.02f, 0.25f), 0.1f, 0.06f);
        Puddle(root, "PuddleSquare2", new Vector3(-0.2f, 0.02f, -0.1f), 0.07f, 0.05f, 30f);

        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MudSquare", new Vector3(0.5f, 0.006f, 0.36f), new Vector3(0.2f, 0.022f, 0.42f), "dirt_stain");
        Box(worn, "MossBasin", new Vector3(0.14f, 0.04f, 0.006f), new Vector3(0.05f, 0.05f, 0.255f), "moss");
        Box(worn, "CrackSquare", new Vector3(0.3f, 0.004f, 0.01f), new Vector3(-0.3f, 0.021f, 0.1f), "crack", new Vector3(0f, 30f, 0f));
        Lump(worn, "WeedsKerb", 0.035f, new Vector3(-0.74f, 0.03f, 0.74f), new Vector3(1.2f, 0.7f, 1f), "leaf");
        Box(worn, "Litter", new Vector3(0.06f, 0.006f, 0.04f), new Vector3(0.05f, 0.022f, 0.45f), "farm_trim", new Vector3(0f, 25f, 0f));
        var dmg = Wear.Group(root, WearStage.Damaged);
        var fallen = Group(dmg, "FallenAwning", new Vector3(0.52f, 0.1f, -0.2f), new Vector3(0f, -90f, 32f));
        for (int i = 0; i < 4; i++)
            Box(fallen, $"Stripe{i}", new Vector3(0.135f, 0.014f, 0.37f), new Vector3(-0.2f + i * 0.135f, 0f, 0f), i % 2 == 0 ? "keep_banner" : "awning");
        Box(dmg, "ScorchSquare", new Vector3(0.5f, 0.006f, 0.4f), new Vector3(0.4f, 0.022f, -0.1f), "scorch");
        Box(dmg, "OverturnedCrate", new Vector3(0.1f, 0.09f, 0.1f), new Vector3(0.2f, 0.05f, 0.4f), "lumber_wood", new Vector3(30f, 20f, 70f));
        Lump(dmg, "SpilledApples", 0.05f, new Vector3(0.12f, 0.02f, 0.3f), new Vector3(1.5f, 0.3f, 1f), "flower");
        Lump(dmg, "Rubble", 0.06f, new Vector3(-0.15f, 0.03f, 0.25f), new Vector3(1.2f, 0.5f, 1f), "rubble");
        Box(dmg, "CrackBasin", new Vector3(0.012f, 0.08f, 0.004f), new Vector3(-0.1f, 0.07f, 0.24f), "hole", new Vector3(0f, 0f, 12f));
        Smoke(dmg, "StallSmoke", new Vector3(0.5f, 0.15f, -0.2f), new Color(0.24f, 0.22f, 0.2f), 1f, 12);
        return root;
    }

    // ================================================================ Barracks

    private static Node3D Barracks()
    {
        var root = new Node3D { Name = "Barracks" };
        var body = new Vector3(1.25f, 0.4f, 0.48f);
        var at = new Vector3(0f, 0f, -0.48f);
        Box(root, "Footing", new Vector3(1.3f, 0.05f, 0.53f), at + new Vector3(0f, 0.025f, 0f), "stone");
        var roof = Hall(root, "Hall", body, at, "cottage_wall", "keep_roof", alongX: true, roofH: 0.3f);
        // Timber frame on the south face, door, shutters, a shield over the door
        for (int i = 0; i < 6; i++)
            Box(root, $"Stud{i}", new Vector3(0.035f, 0.4f, 0.02f), new Vector3(-0.6f + i * 0.24f, 0.2f, at.Z + 0.245f), "cottage_timber");
        Box(root, "Sill", new Vector3(1.26f, 0.03f, 0.025f), new Vector3(0f, 0.38f, at.Z + 0.247f), "cottage_timber");
        Box(root, "Door", new Vector3(0.15f, 0.26f, 0.02f), new Vector3(0f, 0.13f, at.Z + 0.25f), "cottage_door");
        Box(root, "DoorLamp", new Vector3(0.03f, 0.04f, 0.03f), new Vector3(0.13f, 0.28f, at.Z + 0.27f), "window");
        NightLight(root, "DoorLight", new Vector3(0.13f, 0.29f, at.Z + 0.34f), new Color(1f, 0.72f, 0.36f), 0.9f, 1.0f);
        foreach (float x in new[] { -0.36f, -0.12f, 0.36f })
            Win(root, $"Window{x:0.00}", new Vector3(x, 0.26f, at.Z + 0.25f), 0.1f, 0.1f);
        var shield = Group(root, "DoorShield", new Vector3(0f, 0.34f, at.Z + 0.26f), new Vector3(90f, 0f, 0f));
        Cyl(shield, "Board", 0.055f, 0.055f, 0.012f, Vector3.Zero, "cloth_spear", 10);
        Cyl(shield, "Boss", 0.015f, 0.018f, 0.015f, new Vector3(0f, 0.008f, 0f), "keep_gold", 6);
        // Training yard: two straw dummies, spear rack, a sparring ring of rope posts
        for (int i = 0; i < 2; i++)
        {
            var d = Wear.IntactOnly(Group(root, $"Dummy{i}", new Vector3(-0.5f + i * 0.28f, 0f, 0.35f)));
            Box(d, "Post", new Vector3(0.025f, 0.32f, 0.025f), new Vector3(0f, 0.16f, 0f), "fence");
            Box(d, "Arms", new Vector3(0.18f, 0.02f, 0.02f), new Vector3(0f, 0.24f, 0f), "fence");
            Lump(d, "Straw", 0.055f, new Vector3(0f, 0.22f, 0f), new Vector3(1f, 1.5f, 0.8f), "wheat");
            Sphere(d, "Head", 0.035f, new Vector3(0f, 0.32f, 0f), "wheat");
            SnowSlab(d, "SnowHead", new Vector3(0f, 0.345f, 0f), new Vector2(0.05f, 0.05f), 0.016f);
        }
        var rack = Group(root, "SpearRack", new Vector3(0.48f, 0f, 0.05f));
        Box(rack, "RackBar", new Vector3(0.3f, 0.02f, 0.03f), new Vector3(0f, 0.2f, 0f), "lumber_post");
        foreach (float x in new[] { -0.14f, 0.14f })
            Box(rack, $"RackLeg{x:0.00}", new Vector3(0.025f, 0.22f, 0.025f), new Vector3(x, 0.11f, 0f), "lumber_post");
        for (int i = 0; i < 5; i++)
        {
            var sp = Group(rack, $"Spear{i}", new Vector3(-0.1f + i * 0.05f, 0f, 0.02f), new Vector3(-10f, 0f, 0f));
            Cyl(sp, "Shaft", 0.006f, 0.006f, 0.38f, new Vector3(0f, 0.19f, 0f), "shaft", 4);
            Cyl(sp, "Tip", 0f, 0.012f, 0.04f, new Vector3(0f, 0.4f, 0f), "steel", 4);
        }
        SnowSlab(rack, "SnowRack", new Vector3(0f, 0.21f, 0f), new Vector2(0.3f, 0.03f), 0.016f);
        for (int i = 0; i < 4; i++)
        {
            var pp = new Vector3(0.18f + (i % 2) * 0.5f, 0f, 0.36f + (i / 2) * 0.4f);
            Box(root, $"RingPost{i}", new Vector3(0.025f, 0.14f, 0.025f), pp + new Vector3(0f, 0.07f, 0f), "fence");
        }
        Box(root, "RopeN", new Vector3(0.5f, 0.008f, 0.008f), new Vector3(0.43f, 0.12f, 0.36f), "siege_rope");
        Box(root, "RopeS", new Vector3(0.5f, 0.008f, 0.008f), new Vector3(0.43f, 0.12f, 0.76f), "siege_rope");
        Box(root, "RopeE", new Vector3(0.008f, 0.008f, 0.4f), new Vector3(0.68f, 0.12f, 0.56f), "siege_rope");
        Box(root, "Yard", new Vector3(1.5f, 0.012f, 0.75f), new Vector3(0f, 0.006f, 0.42f), "dirt");
        Flag(root, "Banner", new Vector3(-0.72f, 0f, -0.05f), 0.62f, "keep_banner", "keep_gold");
        Barrel(root, "WaterBarrel", new Vector3(-0.72f, 0f, 0.15f));
        Puddle(root, "PuddleYard", new Vector3(-0.1f, 0.012f, 0.5f), 0.1f, 0.06f);
        Puddle(root, "PuddleRing", new Vector3(0.45f, 0.012f, 0.6f), 0.08f, 0.05f, 20f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Hall");
        Lump(worn, "TornStraw", 0.04f, new Vector3(-0.44f, 0.01f, 0.45f), new Vector3(1.5f, 0.3f, 1f), "wheat");
        Box(worn, "PatchDoor", new Vector3(0.06f, 0.06f, 0.006f), new Vector3(0.03f, 0.08f, at.Z + 0.262f), "plank_new");
        Box(dmg, "FallenDummy", new Vector3(0.025f, 0.32f, 0.025f), new Vector3(-0.42f, 0.02f, 0.42f), "fence", new Vector3(0f, 30f, 88f));
        Lump(dmg, "StrawHeap", 0.07f, new Vector3(-0.3f, 0.02f, 0.4f), new Vector3(1.4f, 0.4f, 1f), "wheat");
        Box(dmg, "BrokenSpear", new Vector3(0.012f, 0.2f, 0.012f), new Vector3(0.4f, 0.01f, 0.2f), "shaft", new Vector3(0f, 50f, 90f));
        Smoke(dmg, "HallSmoke", new Vector3(0.2f, 0.65f, at.Z), new Color(0.24f, 0.22f, 0.2f), 1.1f, 12);
        return root;
    }

    // ================================================================ Stables

    private static Node3D Stables()
    {
        var root = new Node3D { Name = "Stables" };
        var body = new Vector3(1.3f, 0.34f, 0.46f);
        var at = new Vector3(0f, 0f, -0.48f);
        var roof = Hall(root, "Stable", body, at, "lumber_wood", "farm_roof", alongX: true, roofH: 0.28f, overhang: 0.09f);
        // Four stall bays with half-doors, hay loft hatch on the west gable
        for (int i = 0; i < 4; i++)
        {
            float x = -0.48f + i * 0.32f;
            Box(root, $"Bay{i}", new Vector3(0.2f, 0.24f, 0.02f), new Vector3(x, 0.14f, at.Z + 0.235f), "keep_slit");
            var half = Box(root, $"HalfDoor{i}", new Vector3(0.2f, 0.12f, 0.025f), new Vector3(x, 0.07f, at.Z + 0.245f), "cottage_door");
            if (i == 2) Wear.IntactOnly(half);
            Box(root, $"DoorBrace{i}", new Vector3(0.012f, 0.15f, 0.028f), new Vector3(x, 0.07f, at.Z + 0.247f), "farm_trim", new Vector3(0f, 0f, 52f));
            Box(root, $"BayPost{i}", new Vector3(0.035f, 0.34f, 0.03f), new Vector3(x + 0.16f, 0.17f, at.Z + 0.24f), "lumber_post");
        }
        Box(root, "BarnLamp", new Vector3(0.03f, 0.04f, 0.03f), new Vector3(0f, 0.29f, at.Z + 0.28f), "window");
        NightLight(root, "BarnLight", new Vector3(0f, 0.29f, at.Z + 0.35f), new Color(1f, 0.72f, 0.36f), 0.85f, 0.95f);
        Box(root, "LoftHatch", new Vector3(0.02f, 0.1f, 0.12f), new Vector3(-0.66f, 0.42f, at.Z), "cottage_door");
        Box(root, "LoftHay", new Vector3(0.03f, 0.03f, 0.1f), new Vector3(-0.665f, 0.37f, at.Z), "wheat");
        // Horse weathervane on the ridge
        Cyl(root, "VanePole", 0.008f, 0.008f, 0.12f, new Vector3(0.3f, 0.69f, at.Z), "metal", 5);
        var vane = Wave(Group(root, "Vane", new Vector3(0.3f, 0.75f, at.Z)), "vane", 48f, 0.7f);
        Box(vane, "HorseBody", new Vector3(0.008f, 0.03f, 0.07f), Vector3.Zero, "metal");
        Box(vane, "HorseNeck", new Vector3(0.008f, 0.04f, 0.015f), new Vector3(0f, 0.025f, 0.035f), "metal", new Vector3(25f, 0f, 0f));
        // Paddock: fence on three sides, trough, hay bales, a saddle on the rail
        var fence = Group(root, "Paddock");
        for (int i = 0; i < 7; i++)
            Box(fence, $"PostS{i}", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(-0.78f + i * 0.26f, 0.08f, 0.82f), "fence");
        for (int i = 0; i < 3; i++)
        {
            Box(fence, $"PostW{i}", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(-0.78f, 0.08f, 0.1f + i * 0.24f), "fence");
            Box(fence, $"PostE{i}", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(0.78f, 0.08f, 0.1f + i * 0.24f), "fence");
        }
        foreach (float y in new[] { 0.06f, 0.13f })
        {
            Wear.IntactOnly(Box(fence, $"RailS{y:0.00}", new Vector3(1.56f, 0.02f, 0.015f), new Vector3(0f, y, 0.82f), "fence"));
            Box(fence, $"RailW{y:0.00}", new Vector3(0.015f, 0.02f, 0.72f), new Vector3(-0.78f, y, 0.46f), "fence");
            Box(fence, $"RailE{y:0.00}", new Vector3(0.015f, 0.02f, 0.72f), new Vector3(0.78f, y, 0.46f), "fence");
        }
        Box(root, "PaddockFloor", new Vector3(1.5f, 0.012f, 0.72f), new Vector3(0f, 0.006f, 0.46f), "dirt");
        Box(root, "Trough", new Vector3(0.26f, 0.06f, 0.08f), new Vector3(0.5f, 0.03f, 0.2f), "lumber_wood");
        Box(root, "TroughWater", new Vector3(0.23f, 0.01f, 0.055f), new Vector3(0.5f, 0.058f, 0.2f), "water");
        SnowSlab(root, "SnowTrough", new Vector3(0.5f, 0.06f, 0.2f), new Vector2(0.24f, 0.06f), 0.014f);
        for (int i = 0; i < 3; i++)
            Cyl(root, $"Bale{i}", 0.07f, 0.07f, 0.14f, new Vector3(-0.55f + (i == 2 ? 0.08f : i * 0.16f), i == 2 ? 0.19f : 0.07f, 0.25f), "wheat", 8, new Vector3(0f, 0f, 90f));
        SnowSlab(root, "SnowBale", new Vector3(-0.47f, 0.255f, 0.25f), new Vector2(0.12f, 0.1f), 0.02f);
        Box(root, "Saddle", new Vector3(0.07f, 0.04f, 0.06f), new Vector3(-0.78f, 0.16f, 0.58f), "leather");
        Box(root, "SaddleCloth", new Vector3(0.09f, 0.05f, 0.012f), new Vector3(-0.78f, 0.12f, 0.58f), "cloth_spear", new Vector3(0f, 90f, 0f));
        Puddle(root, "PuddlePaddock", new Vector3(0.1f, 0.012f, 0.55f), 0.12f, 0.07f);
        Puddle(root, "PuddleTrough", new Vector3(0.36f, 0.012f, 0.3f), 0.07f, 0.05f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Stable");
        Box(worn, "Muck", new Vector3(0.6f, 0.006f, 0.3f), new Vector3(-0.1f, 0.013f, 0.3f), "dirt_stain");
        Box(worn, "SaggingRail", new Vector3(1.56f, 0.02f, 0.015f), new Vector3(0f, 0.1f, 0.82f), "fence", new Vector3(0f, 0f, -3f));
        Box(dmg, "LooseHalfDoor", new Vector3(0.2f, 0.12f, 0.025f), new Vector3(0.2f, 0.015f, at.Z + 0.42f), "cottage_door", new Vector3(90f, 20f, 0f));
        Box(dmg, "FallenRail", new Vector3(0.8f, 0.02f, 0.015f), new Vector3(0.3f, 0.012f, 0.9f), "fence", new Vector3(90f, 8f, 0f));
        Lump(dmg, "ScatteredHay", 0.07f, new Vector3(-0.3f, 0.015f, 0.4f), new Vector3(1.5f, 0.3f, 1f), "wheat");
        Smoke(dmg, "StableSmoke", new Vector3(-0.2f, 0.55f, at.Z), new Color(0.24f, 0.22f, 0.2f), 1.1f, 12);
        return root;
    }

    // ================================================================ Archery Range

    private static Node3D ArcheryRange()
    {
        var root = new Node3D { Name = "ArcheryRange" };
        Box(root, "Lane", new Vector3(1.5f, 0.012f, 1.2f), new Vector3(0.05f, 0.006f, 0.05f), "grass_alt");
        Box(root, "ShootLine", new Vector3(0.03f, 0.03f, 1.2f), new Vector3(-0.42f, 0.015f, 0.05f), "farm_trim");
        // Three straw targets on stands, facing the shooting line (west), arrows stuck in them
        for (int i = 0; i < 3; i++)
        {
            var tg = Group(root, $"Target{i}", new Vector3(0.62f, 0f, -0.42f + i * 0.42f));
            if (i == 1) Wear.IntactOnly(tg);
            Box(tg, "LegA", new Vector3(0.02f, 0.26f, 0.02f), new Vector3(0.05f, 0.12f, -0.07f), "lumber_post", new Vector3(0f, 0f, 14f));
            Box(tg, "LegB", new Vector3(0.02f, 0.26f, 0.02f), new Vector3(0.05f, 0.12f, 0.07f), "lumber_post", new Vector3(0f, 0f, 14f));
            var face = Group(tg, "Face", new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0f, 90f - 12f));
            Cyl(face, "Straw", 0.11f, 0.11f, 0.04f, Vector3.Zero, "wheat", 12);
            Cyl(face, "RingW", 0.085f, 0.085f, 0.042f, Vector3.Zero, "farm_trim", 12);
            Cyl(face, "RingB", 0.06f, 0.06f, 0.044f, Vector3.Zero, "cloth_spear", 12);
            Cyl(face, "RingR", 0.035f, 0.035f, 0.046f, Vector3.Zero, "keep_banner", 10);
            Cyl(face, "Gold", 0.014f, 0.014f, 0.048f, Vector3.Zero, "keep_gold", 8);
            for (int a = 0; a < 2; a++)
            {
                var ar = Group(face, $"Arrow{a}", new Vector3((a - 0.5f) * 0.05f, 0.05f, 0.03f * a), new Vector3(0f, 0f, 0f));
                Cyl(ar, "Shaft", 0.003f, 0.003f, 0.1f, new Vector3(0f, 0.05f, 0f), "shaft", 4);
                Box(ar, "Fletch", new Vector3(0.012f, 0.025f, 0.004f), new Vector3(0f, 0.09f, 0f), "flower");
            }
            SnowSlab(tg, "SnowTarget", new Vector3(0.02f, 0.31f, 0f), new Vector2(0.05f, 0.2f), 0.018f);
        }
        // Open shelter with a bow rack at the west end
        var sh = new Vector3(-0.66f, 0f, -0.5f);
        foreach (var (x, z) in new[] { (-0.12f, -0.16f), (0.12f, -0.16f), (-0.12f, 0.16f), (0.12f, 0.16f) })
            Box(root, $"ShelterPost{x:0.00}{z:0.00}", new Vector3(0.03f, 0.32f, 0.03f), sh + new Vector3(x, 0.16f, z), "lumber_post");
        var sroof = Wear.IntactOnly(Group(root, "ShelterRoofFrame", sh + new Vector3(0f, 0.34f, 0f), new Vector3(0f, 0f, 10f)));
        Box(sroof, "ShelterRoof", new Vector3(0.32f, 0.03f, 0.4f), Vector3.Zero, "lumber_roof");
        SnowSlab(sroof, "SnowShelter", new Vector3(0f, 0.015f, 0f), new Vector2(0.3f, 0.38f), 0.022f);
        Box(root, "BowRack", new Vector3(0.02f, 0.02f, 0.3f), sh + new Vector3(-0.1f, 0.2f, 0f), "lumber_wood");
        for (int i = 0; i < 3; i++)
        {
            var bow = Group(root, $"RackBow{i}", sh + new Vector3(-0.09f, 0.16f, -0.09f + i * 0.09f));
            Box(bow, "LimbUp", new Vector3(0.008f, 0.12f, 0.01f), new Vector3(0f, 0.05f, 0.012f), "shaft", new Vector3(14f, 0f, 0f));
            Box(bow, "LimbDown", new Vector3(0.008f, 0.12f, 0.01f), new Vector3(0f, -0.07f, 0.012f), "shaft", new Vector3(-14f, 0f, 0f));
            Box(bow, "String", new Vector3(0.003f, 0.23f, 0.003f), new Vector3(0f, -0.01f, -0.004f), "farm_trim");
        }
        Cyl(root, "ArrowBarrel", 0.04f, 0.04f, 0.09f, sh + new Vector3(0.05f, 0.045f, 0.25f), "lumber_wood", 8);
        for (int i = 0; i < 4; i++)
            Box(root, $"BarrelFletch{i}", new Vector3(0.008f, 0.04f, 0.008f), sh + new Vector3(0.03f + (i % 2) * 0.03f, 0.11f, 0.24f + (i / 2) * 0.02f), "flower");
        Flag(root, "PennantN", new Vector3(0.84f, 0f, -0.75f), 0.42f, "keep_banner", "farm_trim", 3, 0.05f);
        Flag(root, "PennantS", new Vector3(0.84f, 0f, 0.82f), 0.42f, "keep_banner", "farm_trim", 3, 0.05f);
        Puddle(root, "PuddleLane", new Vector3(0.1f, 0.012f, 0.2f), 0.12f, 0.07f);
        Puddle(root, "PuddleLine", new Vector3(-0.42f, 0.012f, 0.45f), 0.06f, 0.05f);

        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "WornLane", new Vector3(0.9f, 0.006f, 0.12f), new Vector3(0.1f, 0.013f, 0.05f), "dirt");
        Box(worn, "WornLane2", new Vector3(0.9f, 0.006f, 0.1f), new Vector3(0.1f, 0.013f, -0.37f), "dirt");
        Lump(worn, "LooseStraw", 0.04f, new Vector3(0.55f, 0.01f, 0.25f), new Vector3(1.5f, 0.3f, 1f), "wheat");
        Box(worn, "StrayArrow", new Vector3(0.1f, 0.006f, 0.006f), new Vector3(0.3f, 0.016f, -0.2f), "shaft", new Vector3(0f, 25f, 0f));
        Box(worn, "FadeLine", new Vector3(0.032f, 0.004f, 0.4f), new Vector3(-0.42f, 0.031f, 0.3f), "dirt_stain");
        var dmg = Wear.Group(root, WearStage.Damaged);
        var down = Group(dmg, "ToppledTarget", new Vector3(0.6f, 0.03f, 0.05f), new Vector3(80f, 20f, 0f));
        Cyl(down, "Straw", 0.11f, 0.11f, 0.04f, Vector3.Zero, "wheat", 12);
        Cyl(down, "Ring", 0.06f, 0.06f, 0.044f, Vector3.Zero, "scorch", 12);
        Box(dmg, "FallenShelterRoof", new Vector3(0.32f, 0.03f, 0.4f), sh + new Vector3(0.1f, 0.06f, 0.05f), "lumber_roof", new Vector3(0f, 20f, 30f));
        Box(dmg, "ScorchLane", new Vector3(0.4f, 0.006f, 0.36f), new Vector3(0.2f, 0.014f, 0.3f), "scorch");
        Lump(dmg, "Ash", 0.07f, new Vector3(0.3f, 0.02f, 0.35f), new Vector3(1.3f, 0.35f, 1f), "scorch");
        return root;
    }

    // ================================================================ Siege Workshop

    private static Node3D SiegeWorkshop()
    {
        var root = new Node3D { Name = "SiegeWorkshop" };
        // Big open shed on six posts over the north half
        var sc = new Vector3(-0.15f, 0f, -0.42f);
        foreach (float x in new[] { -0.55f, 0f, 0.55f })
        foreach (float z in new[] { -0.28f, 0.28f })
        {
            var post = Box(root, $"ShedPost{x:0.0}{z:0.0}", new Vector3(0.05f, 0.56f, 0.05f), sc + new Vector3(x, 0.28f, z), "siege_dark");
            if (x > 0.5f && z > 0f) Wear.IntactOnly(post);
        }
        Box(root, "ShedBack", new Vector3(1.12f, 0.3f, 0.02f), sc + new Vector3(0f, 0.15f, -0.29f), "siege_wood");
        var shedRoof = Wear.IntactOnly(Group(root, "ShedRoofFrame", sc + new Vector3(0f, 0.6f, 0f), new Vector3(8f, 0f, 0f)));
        Box(shedRoof, "ShedRoof", new Vector3(1.26f, 0.05f, 0.7f), Vector3.Zero, "keep_roof");
        for (int i = 0; i < 4; i++)
            Box(shedRoof, $"Batten{i}", new Vector3(1.28f, 0.015f, 0.025f), new Vector3(0f, 0.032f, -0.3f + i * 0.2f), "siege_dark");
        SnowSlab(shedRoof, "SnowShed", new Vector3(0f, 0.025f, 0f), new Vector2(1.24f, 0.68f));
        // Half-built siege tower frame inside: posts, rungs, a scaffold plank
        var tf = sc + new Vector3(-0.3f, 0f, -0.05f);
        foreach (var (x, z) in new[] { (-0.1f, -0.1f), (0.1f, -0.1f), (-0.1f, 0.1f), (0.1f, 0.1f) })
            Box(root, $"TowerFrame{x:0.0}{z:0.0}", new Vector3(0.03f, 0.5f, 0.03f), tf + new Vector3(x, 0.25f, z), "siege_wood");
        foreach (float y in new[] { 0.15f, 0.32f, 0.48f })
        {
            Box(root, $"FrameRungS{y:0.00}", new Vector3(0.23f, 0.02f, 0.02f), tf + new Vector3(0f, y, 0.1f), "siege_wood");
            Box(root, $"FrameRungE{y:0.00}", new Vector3(0.02f, 0.02f, 0.23f), tf + new Vector3(0.1f, y, 0f), "siege_wood");
        }
        Box(root, "FrameDiag", new Vector3(0.02f, 0.4f, 0.02f), tf + new Vector3(0f, 0.25f, 0.1f), "siege_dark", new Vector3(0f, 0f, 28f));
        // Battering ram on wheels in front of the shed, under its own little roof
        var ram = Group(root, "Ram", new Vector3(0.25f, 0f, 0.35f));
        Box(ram, "RamBase", new Vector3(0.5f, 0.03f, 0.2f), new Vector3(0f, 0.09f, 0f), "siege_wood");
        foreach (float x in new[] { -0.17f, 0.17f })
        foreach (float z in new[] { -0.11f, 0.11f })
            Cyl(ram, $"Wheel{x:0.0}{z:0.0}", 0.055f, 0.055f, 0.02f, new Vector3(x, 0.055f, z), "siege_dark", 8, new Vector3(90f, 0f, 0f));
        Cyl(ram, "RamLog", 0.04f, 0.04f, 0.56f, new Vector3(0f, 0.2f, 0f), "log", 7, new Vector3(0f, 0f, 90f));
        Cyl(ram, "RamHead", 0.045f, 0.045f, 0.06f, new Vector3(0.3f, 0.2f, 0f), "metal", 7, new Vector3(0f, 0f, 90f));
        foreach (float x in new[] { -0.2f, 0.2f })
        {
            Box(ram, $"RamFrameS{x:0.0}", new Vector3(0.025f, 0.22f, 0.025f), new Vector3(x, 0.2f, 0.09f), "siege_dark");
            Box(ram, $"RamFrameN{x:0.0}", new Vector3(0.025f, 0.22f, 0.025f), new Vector3(x, 0.2f, -0.09f), "siege_dark");
        }
        var ramRoof = Group(ram, "RamRoofFrame", new Vector3(0f, 0.34f, 0f));
        Prism(ramRoof, "RamRoof", new Vector3(0.26f, 0.1f, 0.48f), Vector3.Zero, "siege_wood", new Vector3(0f, 90f, 0f));
        var ramSnowFrame = Group(ramRoof, "RamSnowFrame", Vector3.Zero, new Vector3(0f, 90f, 0f));
        ramSnowFrame.SetMeta("fx", true);
        SnowPrism(ramSnowFrame, "SnowRam", new Vector3(0.26f, 0.1f, 0.48f));
        // Timber stack, rope coils, a big spare wheel and a grindstone that turns
        for (int i = 0; i < 4; i++)
            Box(root, $"Timber{i}", new Vector3(0.6f, 0.04f, 0.05f), new Vector3(-0.35f, 0.02f + (i / 2) * 0.042f, 0.42f + (i % 2) * 0.055f), "siege_wood");
        SnowSlab(root, "SnowTimber", new Vector3(-0.35f, 0.085f, 0.45f), new Vector2(0.58f, 0.1f), 0.02f);
        Ring(root, "RopeCoilA", 0.03f, 0.055f, new Vector3(-0.72f, 0.02f, 0.2f), "siege_rope", 10);
        Ring(root, "RopeCoilB", 0.025f, 0.048f, new Vector3(-0.72f, 0.05f, 0.2f), "siege_rope", 10);
        var spare = Group(root, "SpareWheel", new Vector3(0.66f, 0.11f, -0.1f), new Vector3(0f, 0f, 12f));
        Cyl(spare, "Rim", 0.11f, 0.11f, 0.025f, Vector3.Zero, "siege_dark", 10, new Vector3(0f, 0f, 90f));
        Box(spare, "SpokeA", new Vector3(0.026f, 0.2f, 0.012f), Vector3.Zero, "siege_wood");
        Box(spare, "SpokeB", new Vector3(0.026f, 0.012f, 0.2f), Vector3.Zero, "siege_wood");
        Box(root, "GrindFrame", new Vector3(0.12f, 0.1f, 0.03f), new Vector3(0.62f, 0.05f, 0.65f), "siege_dark");
        var grind = Spin(Group(root, "Grindstone", new Vector3(0.62f, 0.12f, 0.65f)), Vector3.Back, 4.2f);
        Cyl(grind, "Stone", 0.06f, 0.06f, 0.03f, Vector3.Zero, "quarry_block", 10, new Vector3(90f, 0f, 0f));
        Box(grind, "Crank", new Vector3(0.01f, 0.06f, 0.01f), new Vector3(0.03f, 0f, 0.025f), "metal");
        Box(root, "ShedLamp", new Vector3(0.03f, 0.04f, 0.03f), sc + new Vector3(0f, 0.44f, 0.31f), "window");
        NightLight(root, "ShedLight", sc + new Vector3(0f, 0.44f, 0.38f), new Color(1f, 0.70f, 0.34f), 0.9f, 1.0f);
        Box(root, "Yard", new Vector3(1.6f, 0.012f, 0.8f), new Vector3(0f, 0.006f, 0.38f), "dirt");
        Lump(root, "Shavings", 0.1f, new Vector3(-0.05f, 0.01f, -0.3f), new Vector3(1.3f, 0.25f, 1f), "sawdust");
        Puddle(root, "PuddleYard", new Vector3(-0.1f, 0.012f, 0.68f), 0.1f, 0.05f);

        var worn = Wear.Group(root, WearStage.Worn);
        var wornRoof = Group(worn, "ShedRoofFrame", shedRoof.Position, shedRoof.RotationDegrees);
        Box(wornRoof, "MossA", new Vector3(0.3f, 0.012f, 0.2f), new Vector3(-0.3f, 0.031f, 0.15f), "moss");
        Box(wornRoof, "FadeRoof", new Vector3(0.3f, 0.01f, 0.24f), new Vector3(0.3f, 0.03f, -0.1f), "fade_cool");
        Box(worn, "Mud", new Vector3(0.5f, 0.006f, 0.3f), new Vector3(0.2f, 0.013f, 0.45f), "dirt_stain");
        Box(worn, "PatchRam", new Vector3(0.08f, 0.032f, 0.08f), new Vector3(0.1f, 0.1f, 0.42f), "plank_new");
        Lump(worn, "Weeds", 0.04f, new Vector3(0.75f, 0.03f, 0.3f), new Vector3(1.2f, 0.8f, 1f), "leaf");
        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "CollapsedRoof", new Vector3(1.26f, 0.05f, 0.7f), sc + new Vector3(0.1f, 0.28f, 0f), "keep_roof", new Vector3(8f, 0f, -26f));
        Box(dmg, "PostStub", new Vector3(0.05f, 0.2f, 0.05f), sc + new Vector3(0.55f, 0.1f, 0.28f), "siege_dark");
        Box(dmg, "FallenPost", new Vector3(0.05f, 0.4f, 0.05f), new Vector3(0.6f, 0.03f, 0.05f), "siege_dark", new Vector3(0f, 30f, 90f));
        Box(dmg, "ScorchRam", new Vector3(0.3f, 0.01f, 0.2f), new Vector3(0.25f, 0.11f, 0.35f), "scorch");
        Lump(dmg, "Splinters", 0.06f, new Vector3(-0.2f, 0.02f, 0.2f), new Vector3(1.4f, 0.4f, 1f), "siege_wood", 25f);
        Smoke(dmg, "ShedSmoke", sc + new Vector3(0.2f, 0.35f, 0f), new Color(0.24f, 0.22f, 0.2f), 1.1f, 12);
        return root;
    }

    // ================================================================ Granary

    private static Node3D Granary()
    {
        var root = new Node3D { Name = "Granary" };
        var body = new Vector3(0.74f, 0.36f, 0.52f);
        var at = new Vector3(-0.15f, 0.16f, -0.3f);
        // Staddle stones lift the store off the ground (one tips over when damaged)
        for (int i = 0; i < 6; i++)
        {
            var sp = new Vector3(at.X - 0.3f + (i % 3) * 0.3f, 0f, at.Z + (i < 3 ? -0.2f : 0.2f));
            var st = Group(root, $"Staddle{i}", sp);
            if (i == 5) Wear.IntactOnly(st);
            Cyl(st, "Stem", 0.025f, 0.04f, 0.13f, new Vector3(0f, 0.065f, 0f), "stone", 6);
            Cyl(st, "Cap", 0.06f, 0.05f, 0.03f, new Vector3(0f, 0.145f, 0f), "stone", 7);
        }
        Box(root, "Floor", new Vector3(0.78f, 0.03f, 0.56f), at + new Vector3(0f, -0.005f, 0f), "lumber_post");
        var roof = Hall(root, "Store", body, at, "lumber_wood", "thatch", alongX: true, roofH: 0.34f, overhang: 0.09f, ridge: "farm_roof");
        for (int i = 0; i < 4; i++)
            Box(root, $"Board{i}", new Vector3(0.02f, 0.36f, 0.02f), at + new Vector3(-0.3f + i * 0.2f, 0.18f, 0.265f), "lumber_post");
        Box(root, "Door", new Vector3(0.12f, 0.22f, 0.02f), at + new Vector3(0.1f, 0.12f, 0.268f), "cottage_door");
        Win(root, "Vent", at + new Vector3(-0.2f, 0.26f, 0.268f), 0.08f, 0.05f);
        for (int i = 0; i < 4; i++)
            Box(root, $"Step{i}", new Vector3(0.14f, 0.02f, 0.05f), new Vector3(at.X + 0.1f, 0.03f + i * 0.04f, at.Z + 0.48f - i * 0.05f), "lumber_wood");
        // Round grain bin, sacks and a grain cart
        Cyl(root, "Bin", 0.16f, 0.16f, 0.42f, new Vector3(0.55f, 0.21f, -0.5f), "farm_silo", 9);
        Cyl(root, "BinBand", 0.166f, 0.166f, 0.022f, new Vector3(0.55f, 0.3f, -0.5f), "metal", 9);
        var binCap = Wear.IntactOnly(Group(root, "BinCapGroup"));
        Cyl(binCap, "BinCap", 0f, 0.19f, 0.16f, new Vector3(0.55f, 0.5f, -0.5f), "thatch", 9);
        SnowCone(binCap, "SnowBin", new Vector3(0.55f, 0.58f, -0.5f), 0.19f, 0.16f);
        for (int i = 0; i < 4; i++)
            Lump(root, $"Sack{i}", 0.045f, new Vector3(0.35f + (i % 2) * 0.09f, 0.04f + (i / 2) * 0.07f, 0.12f), new Vector3(1f, 1.1f, 0.9f), "farm_silo", i * 20f);
        SnowSlab(root, "SnowSacks", new Vector3(0.4f, 0.15f, 0.12f), new Vector2(0.1f, 0.08f), 0.018f);
        var cart = Group(root, "GrainCart", new Vector3(-0.2f, 0f, 0.5f), new Vector3(0f, 15f, 0f));
        Box(cart, "Bed", new Vector3(0.3f, 0.04f, 0.16f), new Vector3(0f, 0.11f, 0f), "lumber_wood");
        Box(cart, "Grain", new Vector3(0.26f, 0.05f, 0.13f), new Vector3(0f, 0.15f, 0f), "wheat");
        foreach (float z in new[] { -0.09f, 0.09f })
            Cyl(cart, $"Wheel{z:0.00}", 0.065f, 0.065f, 0.015f, new Vector3(0f, 0.065f, z), "lumber_post", 8, new Vector3(90f, 0f, 0f));
        Box(cart, "Shafts", new Vector3(0.22f, 0.012f, 0.12f), new Vector3(0.24f, 0.09f, 0f), "lumber_post", new Vector3(0f, 0f, -10f));
        SnowSlab(cart, "SnowCart", new Vector3(0f, 0.175f, 0f), new Vector2(0.26f, 0.13f), 0.02f);
        Box(root, "Yard", new Vector3(1.2f, 0.012f, 0.6f), new Vector3(0.1f, 0.006f, 0.45f), "dirt");
        Puddle(root, "PuddleYard", new Vector3(0.2f, 0.012f, 0.45f), 0.1f, 0.06f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Store");
        Lump(worn, "Chaff", 0.06f, new Vector3(0.0f, 0.01f, 0.25f), new Vector3(1.5f, 0.2f, 1f), "wheat");
        Box(worn, "MossStaddle", new Vector3(0.05f, 0.04f, 0.006f), new Vector3(at.X, 0.05f, at.Z + 0.24f), "moss");
        Cyl(dmg, "TippedStaddle", 0.025f, 0.04f, 0.13f, new Vector3(at.X + 0.42f, 0.04f, at.Z + 0.32f), "stone", 6, new Vector3(0f, 0f, 80f));
        Lump(dmg, "SpilledGrain", 0.1f, new Vector3(0.3f, 0.01f, 0.0f), new Vector3(1.6f, 0.2f, 1.2f), "wheat");
        Cyl(dmg, "FallenBinCap", 0f, 0.19f, 0.16f, new Vector3(0.78f, 0.1f, -0.2f), "thatch", 9, new Vector3(20f, 0f, 100f));
        Smoke(dmg, "StoreSmoke", at + new Vector3(0.1f, 0.5f, 0f), new Color(0.24f, 0.22f, 0.2f), 1f, 12);
        return root;
    }

    // ================================================================ Infirmary

    private static Node3D Infirmary()
    {
        var root = new Node3D { Name = "Infirmary" };
        var body = new Vector3(1.0f, 0.4f, 0.5f);
        var at = new Vector3(-0.05f, 0f, -0.4f);
        Box(root, "Foundation", new Vector3(1.05f, 0.05f, 0.55f), at + new Vector3(0f, 0.025f, 0f), "stone");
        var roof = Hall(root, "Ward", body, at, "whitewash", "farm_roof", alongX: true, roofH: 0.3f);
        Box(root, "Door", new Vector3(0.14f, 0.24f, 0.02f), at + new Vector3(0.1f, 0.12f, 0.255f), "cottage_shutter");
        foreach (float x in new[] { -0.35f, -0.15f, 0.35f })
            Win(root, $"Window{x:0.00}", at + new Vector3(x, 0.26f, 0.255f), 0.1f, 0.1f);
        // Herb sign: a green leaf on a white board
        Box(root, "SignArm", new Vector3(0.012f, 0.012f, 0.06f), at + new Vector3(0.24f, 0.32f, 0.28f), "metal");
        var sign = Wave(Group(root, "Sign", at + new Vector3(0.24f, 0.31f, 0.31f)), "sway", 12f, 1.7f, 0.4f, Vector3.Right);
        Box(sign, "Board", new Vector3(0.08f, 0.06f, 0.008f), new Vector3(0f, -0.035f, 0f), "farm_trim");
        Lump(sign, "Leaf", 0.022f, new Vector3(0f, -0.035f, 0.006f), new Vector3(0.8f, 1.2f, 0.3f), "leaf");
        Box(root, "Lantern", new Vector3(0.03f, 0.045f, 0.03f), at + new Vector3(-0.04f, 0.3f, 0.29f), "window");
        NightLight(root, "LanternLight", at + new Vector3(-0.04f, 0.3f, 0.36f), new Color(1f, 0.74f, 0.4f), 0.8f, 0.9f);
        // Awning with two cots
        var aw = Wear.IntactOnly(Group(root, "AwningFrame", at + new Vector3(-0.28f, 0.32f, 0.42f), new Vector3(-14f, 0f, 0f)));
        Box(aw, "Awning", new Vector3(0.42f, 0.015f, 0.32f), Vector3.Zero, "farm_trim");
        SnowSlab(aw, "SnowAwning", new Vector3(0f, 0.008f, 0f), new Vector2(0.4f, 0.3f), 0.022f);
        foreach (float x in new[] { -0.45f, -0.1f })
            Box(root, $"AwningPole{x:0.00}", new Vector3(0.02f, 0.26f, 0.02f), new Vector3(at.X + x, 0.13f, at.Z + 0.56f), "lumber_post");
        for (int i = 0; i < 2; i++)
        {
            var cot = new Vector3(at.X - 0.38f + i * 0.2f, 0f, at.Z + 0.42f);
            Box(root, $"Cot{i}", new Vector3(0.1f, 0.03f, 0.22f), cot + new Vector3(0f, 0.07f, 0f), "lumber_wood");
            Box(root, $"Blanket{i}", new Vector3(0.1f, 0.015f, 0.14f), cot + new Vector3(0f, 0.09f, 0.03f), "bandage");
            Box(root, $"Pillow{i}", new Vector3(0.07f, 0.02f, 0.04f), cot + new Vector3(0f, 0.095f, -0.08f), "farm_trim");
            foreach (float z in new[] { -0.09f, 0.09f })
                Box(root, $"CotLeg{i}{z:0.00}", new Vector3(0.09f, 0.06f, 0.01f), cot + new Vector3(0f, 0.03f, z), "lumber_post");
        }
        // Herb garden beds and a laundry line with sheets swaying
        for (int i = 0; i < 3; i++)
        {
            var bed = new Vector3(0.2f + i * 0.22f, 0f, 0.38f);
            Box(root, $"Bed{i}", new Vector3(0.16f, 0.05f, 0.32f), bed + new Vector3(0f, 0.025f, 0f), "soil");
            for (int j = 0; j < 3; j++)
                Lump(root, $"Herb{i}{j}", 0.03f, bed + new Vector3(0f, 0.06f, -0.1f + j * 0.1f), new Vector3(1f, 0.9f, 1f), (i + j) % 3 == 0 ? "flower" : "crop");
            SnowSlab(root, $"SnowBed{i}", bed + new Vector3(0f, 0.05f, 0f), new Vector2(0.15f, 0.3f), 0.022f);
        }
        foreach (float x in new[] { -0.75f, -0.25f })
            Box(root, $"LinePole{x:0.00}", new Vector3(0.02f, 0.3f, 0.02f), new Vector3(x, 0.15f, 0.72f), "lumber_post");
        Box(root, "Line", new Vector3(0.5f, 0.005f, 0.005f), new Vector3(-0.5f, 0.28f, 0.72f), "siege_rope");
        for (int i = 0; i < 3; i++)
        {
            var sheet = Wave(Group(root, $"Sheet{i}", new Vector3(-0.66f + i * 0.15f, 0.28f, 0.72f)), "sway", 15f, 2.1f, i * 0.8f, Vector3.Right);
            var cloth = Box(sheet, "Cloth", new Vector3(0.11f, 0.13f, 0.006f), new Vector3(0f, -0.065f, 0f), i == 1 ? "farm_trim" : "bandage");
            if (i == 2) Wear.IntactOnly(cloth);
        }
        Box(root, "Path", new Vector3(0.12f, 0.015f, 0.5f), at + new Vector3(0.1f, 0.008f, 0.6f), "dirt");
        Puddle(root, "PuddlePath", at + new Vector3(0.1f, 0.015f, 0.75f), 0.07f, 0.05f);
        Puddle(root, "PuddleGarden", new Vector3(0.75f, 0f, 0.7f), 0.07f, 0.05f, 25f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Ward");
        Lump(worn, "WeedsBed", 0.035f, new Vector3(0.64f, 0.06f, 0.5f), new Vector3(1.2f, 0.8f, 1f), "leaf");
        Box(worn, "StainSheet", new Vector3(0.05f, 0.05f, 0.008f), new Vector3(-0.66f, 0.2f, 0.726f), "dirt_stain");
        Box(dmg, "FallenAwning", new Vector3(0.42f, 0.015f, 0.32f), at + new Vector3(-0.28f, 0.1f, 0.45f), "farm_trim", new Vector3(-10f, 10f, 22f));
        Box(dmg, "TornSheet", new Vector3(0.11f, 0.006f, 0.08f), new Vector3(-0.38f, 0.01f, 0.84f), "bandage", new Vector3(0f, 30f, 0f));
        Box(dmg, "ScorchBeds", new Vector3(0.3f, 0.006f, 0.3f), new Vector3(0.42f, 0.052f, 0.38f), "scorch");
        return root;
    }

    // ================================================================ Sawmill

    private static Node3D Sawmill()
    {
        var root = new Node3D { Name = "Sawmill" };
        var body = new Vector3(0.7f, 0.55f, 0.55f);
        var at = new Vector3(-0.35f, 0f, -0.42f);
        Box(root, "Footing", new Vector3(0.74f, 0.05f, 0.59f), at + new Vector3(0f, 0.025f, 0f), "stone");
        var roof = Hall(root, "Mill", body, at, "lumber_wood", "lumber_roof", alongX: false, roofH: 0.34f, ridge: "lumber_post");
        for (int i = 0; i < 4; i++)
            Box(root, $"Plank{i}", new Vector3(0.02f, 0.55f, 0.02f), at + new Vector3(0.355f, 0.275f, -0.21f + i * 0.14f), "lumber_post");
        Box(root, "Gallery", new Vector3(0.72f, 0.03f, 0.04f), at + new Vector3(0f, 0.3f, 0.29f), "lumber_post");
        Box(root, "BigDoor", new Vector3(0.2f, 0.26f, 0.02f), at + new Vector3(-0.1f, 0.13f, 0.28f), "cottage_door");
        Win(root, "LoftWindow", at + new Vector3(0.12f, 0.42f, 0.28f), 0.1f, 0.08f);
        Win(root, "SideWindow", at + new Vector3(0.36f, 0.42f, 0.05f), 0.1f, 0.08f, eastFace: true);
        // Frame saw outside: two uprights, the blade frame slides up and down over a log on the carriage
        var fs = new Vector3(0.35f, 0f, -0.2f);
        foreach (float x in new[] { -0.12f, 0.12f })
            Box(root, $"SawUpright{x:0.00}", new Vector3(0.04f, 0.52f, 0.04f), fs + new Vector3(x, 0.26f, 0f), "lumber_post");
        Box(root, "SawHead", new Vector3(0.3f, 0.04f, 0.05f), fs + new Vector3(0f, 0.52f, 0f), "lumber_post");
        var blade = Wave(Group(root, "SawFrame", fs + new Vector3(0f, 0.3f, 0f)), "slide", 0.1f, 5.6f, 0f, Vector3.Up, stopWhenDamaged: true);
        // Sawdust spraying off the cut while the mill runs (Ambient stops it when damaged or paused; faster when busy).
        var dustMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.86f, 0.73f, 0.48f, 0.92f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 0.95f,
        };
        var dust = new CpuParticles3D
        {
            Name = "SawdustSpray",
            Position = fs + new Vector3(0f, 0.25f, 0.02f),
            Amount = 18,
            Lifetime = 0.7,
            Mesh = new BoxMesh { Size = new Vector3(0.012f, 0.012f, 0.012f), Material = dustMat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(0.01f, 0.01f, 0.03f),
            Direction = new Vector3(1f, 0.6f, 0.3f),
            Spread = 35f,
            Gravity = new Vector3(0f, -2.2f, 0f),
            InitialVelocityMin = 0.18f,
            InitialVelocityMax = 0.34f,
            ScaleAmountMin = 0.6f,
            ScaleAmountMax = 1.2f,
            ScaleAmountCurve = FxStyle.Life(1f, 0.2f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        dust.SetMeta("fx", true);
        dust.SetMeta("activity", true);
        root.AddChild(dust);
        Box(blade, "FrameTop", new Vector3(0.2f, 0.025f, 0.025f), new Vector3(0f, 0.12f, 0f), "lumber_wood");
        Box(blade, "FrameBottom", new Vector3(0.2f, 0.025f, 0.025f), new Vector3(0f, -0.08f, 0f), "lumber_wood");
        Box(blade, "Blade", new Vector3(0.006f, 0.2f, 0.03f), new Vector3(0f, 0.02f, 0f), "metal");
        Box(root, "Carriage", new Vector3(0.12f, 0.06f, 0.9f), fs + new Vector3(0f, 0.08f, 0.25f), "lumber_post");
        Cyl(root, "CarriageLog", 0.07f, 0.07f, 0.7f, fs + new Vector3(0f, 0.18f, 0.3f), "log", 7, new Vector3(90f, 0f, 0f));
        Cyl(root, "LogEnd", 0.056f, 0.056f, 0.005f, fs + new Vector3(0f, 0.18f, 0.653f), "sawdust", 7, new Vector3(90f, 0f, 0f));
        SnowSlab(root, "SnowLog", fs + new Vector3(0f, 0.25f, 0.4f), new Vector2(0.08f, 0.4f), 0.02f);
        Lump(root, "Sawdust", 0.1f, fs + new Vector3(0.12f, 0f, 0.05f), new Vector3(1.2f, 0.25f, 1f), "sawdust");
        // Small water channel and a wheel that drives it
        Box(root, "Race", new Vector3(0.14f, 0.03f, 1.8f), new Vector3(0.82f, 0.01f, 0f), "water");
        Box(root, "RaceBank", new Vector3(0.025f, 0.05f, 1.8f), new Vector3(0.74f, 0.025f, 0f), "lumber_post");
        var wheel = Spin(Group(root, "Wheel", new Vector3(0.83f, 0.16f, -0.2f)), Vector3.Right, -2.8f);
        Cyl(wheel, "Hub", 0.03f, 0.03f, 0.08f, Vector3.Zero, "lumber_post", 6, new Vector3(0f, 0f, 90f));
        for (int i = 0; i < 6; i++)
        {
            var arm = Group(wheel, $"Arm{i}", default, new Vector3(i * 60f, 0f, 0f));
            Box(arm, "Spoke", new Vector3(0.015f, 0.14f, 0.015f), new Vector3(0f, 0.07f, 0f), "lumber_wood");
            var pad = Box(arm, "Paddle", new Vector3(0.07f, 0.05f, 0.012f), new Vector3(0f, 0.14f, 0f), "lumber_wood");
            if (i == 3) Wear.IntactOnly(pad);
        }
        Box(root, "Shaft", new Vector3(0.36f, 0.02f, 0.02f), new Vector3(0.63f, 0.16f, -0.2f), "metal");
        // Plank stacks with spacers
        for (int s = 0; s < 2; s++)
        {
            var sp = new Vector3(-0.42f + s * 0.38f, 0f, 0.45f);
            var stack = Group(root, $"PlankStack{s}", sp);
            if (s == 1) Wear.IntactOnly(stack);
            for (int i = 0; i < 4; i++)
                Box(stack, $"Layer{i}", new Vector3(0.3f, 0.025f, 0.2f), new Vector3(0f, 0.03f + i * 0.035f, 0f), i % 2 == 0 ? "plank_new" : "lumber_wood");
            SnowSlab(stack, "SnowStack", new Vector3(0f, 0.16f, 0f), new Vector2(0.29f, 0.19f), 0.022f);
        }
        Puddle(root, "PuddleYard", new Vector3(0.1f, 0f, 0.15f), 0.1f, 0.06f);
        Puddle(root, "PuddleRace", new Vector3(0.6f, 0f, 0.6f), 0.06f, 0.05f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Mill");
        Lump(worn, "SawdustMore", 0.09f, new Vector3(0.1f, 0f, 0.3f), new Vector3(1.3f, 0.25f, 1f), "sawdust");
        Lump(worn, "MossStack", 0.04f, new Vector3(-0.42f, 0.17f, 0.45f), new Vector3(1.4f, 0.4f, 1.2f), "moss");
        Box(dmg, "CollapsedStack", new Vector3(0.3f, 0.025f, 0.2f), new Vector3(0.0f, 0.03f, 0.55f), "plank_new", new Vector3(10f, 30f, 14f));
        Box(dmg, "CollapsedStack2", new Vector3(0.3f, 0.025f, 0.2f), new Vector3(0.08f, 0.04f, 0.48f), "lumber_wood", new Vector3(-8f, -20f, -18f));
        Box(dmg, "LoosePaddle", new Vector3(0.07f, 0.05f, 0.012f), new Vector3(0.82f, 0.02f, 0.4f), "lumber_wood", new Vector3(90f, 30f, 0f));
        Smoke(dmg, "MillSmoke", at + new Vector3(0.05f, 0.75f, 0f), new Color(0.24f, 0.22f, 0.2f), 1.1f, 12);
        return root;
    }

    // ================================================================ Mason Yard

    private static Node3D MasonYard()
    {
        var root = new Node3D { Name = "MasonYard" };
        // Lodge (workshop) on the north-west, open lean-to on its south side
        var body = new Vector3(0.6f, 0.38f, 0.42f);
        var at = new Vector3(-0.45f, 0f, -0.5f);
        var roof = Hall(root, "Lodge", body, at, "keep_stone", "keep_roof", alongX: true, roofH: 0.26f, ridge: "keep_stone");
        Box(root, "Door", new Vector3(0.12f, 0.22f, 0.02f), at + new Vector3(0.12f, 0.11f, 0.215f), "keep_gate");
        Win(root, "Window", at + new Vector3(-0.14f, 0.24f, 0.215f), 0.1f, 0.09f);
        Box(root, "Bench", new Vector3(0.3f, 0.04f, 0.1f), new Vector3(-0.45f, 0.12f, -0.1f), "lumber_wood");
        foreach (float x in new[] { -0.57f, -0.33f })
            Box(root, $"BenchLeg{x:0.00}", new Vector3(0.03f, 0.1f, 0.08f), new Vector3(x, 0.05f, -0.1f), "lumber_post");
        Box(root, "WorkBlock", new Vector3(0.1f, 0.07f, 0.07f), new Vector3(-0.42f, 0.175f, -0.1f), "quarry_block");
        Box(root, "Mallet", new Vector3(0.04f, 0.025f, 0.025f), new Vector3(-0.52f, 0.155f, -0.08f), "lumber_wood");
        // Half-carved column and a stack of cut blocks
        Cyl(root, "ColumnBase", 0.08f, 0.09f, 0.05f, new Vector3(0.0f, 0.025f, 0.2f), "quarry_block", 8);
        var col = Wear.IntactOnly(Group(root, "ColumnGroup"));
        Cyl(col, "ColumnShaft", 0.055f, 0.06f, 0.36f, new Vector3(0.0f, 0.23f, 0.2f), "farm_trim", 8);
        Box(col, "ColumnRough", new Vector3(0.13f, 0.1f, 0.13f), new Vector3(0.0f, 0.46f, 0.2f), "quarry_block");
        SnowSlab(col, "SnowColumn", new Vector3(0f, 0.51f, 0.2f), new Vector2(0.12f, 0.12f), 0.02f);
        for (int i = 0; i < 5; i++)
            Box(root, $"Block{i}", new Vector3(0.14f, 0.1f, 0.12f), new Vector3(-0.5f + (i % 3) * 0.15f, 0.05f + (i / 3) * 0.1f, 0.45f), "quarry_block", new Vector3(0f, (i * 7) % 15, 0f));
        SnowSlab(root, "SnowBlocks", new Vector3(-0.43f, 0.2f, 0.45f), new Vector2(0.28f, 0.12f), 0.022f);
        // Treadwheel crane: A-frame, a big wheel that turns, a jib with a block on the rope
        var cr = new Vector3(0.45f, 0f, -0.25f);
        foreach (float z in new[] { -0.14f, 0.14f })
        {
            Box(root, $"FrameA{z:0.00}", new Vector3(0.035f, 0.62f, 0.035f), cr + new Vector3(-0.1f, 0.3f, z), "lumber_post", new Vector3(0f, 0f, -14f));
            Box(root, $"FrameB{z:0.00}", new Vector3(0.035f, 0.62f, 0.035f), cr + new Vector3(0.1f, 0.3f, z), "lumber_post", new Vector3(0f, 0f, 14f));
        }
        Box(root, "FrameTop", new Vector3(0.05f, 0.04f, 0.34f), cr + new Vector3(0f, 0.6f, 0f), "lumber_post");
        var tread = Spin(Group(root, "Treadwheel", cr + new Vector3(0f, 0.24f, 0.22f)), Vector3.Back, 1.45f);
        Ring(tread, "Rim", 0.19f, 0.22f, Vector3.Zero, "lumber_wood", 12).RotationDegrees = new Vector3(90f, 0f, 0f);
        for (int i = 0; i < 4; i++)
            Box(tread, $"Spoke{i}", new Vector3(0.02f, 0.42f, 0.02f), Vector3.Zero, "lumber_wood", new Vector3(0f, 0f, i * 45f));
        var jib = Wear.IntactOnly(Group(root, "JibGroup"));
        Box(jib, "Jib", new Vector3(0.5f, 0.035f, 0.035f), cr + new Vector3(-0.2f, 0.66f, 0f), "lumber_post", new Vector3(0f, 0f, -10f));
        var hung = Wave(Group(jib, "HungSway", cr + new Vector3(-0.42f, 0.70f, 0f)), "sway", 7f, 1.3f, 0.5f, Vector3.Back, stopWhenDamaged: true);
        Box(hung, "Rope", new Vector3(0.008f, 0.3f, 0.008f), new Vector3(0f, -0.15f, 0f), "quarry_rope");
        Box(hung, "HungBlock", new Vector3(0.1f, 0.08f, 0.1f), new Vector3(0f, -0.33f, 0f), "quarry_block");
        SnowSlab(jib, "SnowJib", cr + new Vector3(-0.2f, 0.68f, 0f), new Vector2(0.46f, 0.035f), 0.018f, new Vector3(0f, 0f, -10f));
        Box(root, "Yard", new Vector3(1.6f, 0.012f, 1.0f), new Vector3(0.05f, 0.006f, 0.25f), "quarry_dark");
        Lump(root, "StoneDust", 0.12f, new Vector3(-0.2f, 0.01f, 0.1f), new Vector3(1.4f, 0.2f, 1f), "quarry_block");
        Lump(root, "Chips", 0.04f, new Vector3(0.12f, 0.02f, 0.35f), new Vector3(1.4f, 0.5f, 1f), "quarry_block", 30f);
        Puddle(root, "PuddleYard", new Vector3(0.3f, 0.012f, 0.55f), 0.1f, 0.06f);

        var worn = Wear.Group(root, WearStage.Worn);
        var dmg = Wear.Group(root, WearStage.Damaged);
        HallWear(worn, dmg, roof, body, at, "Lodge");
        Box(worn, "CrackBlock", new Vector3(0.005f, 0.08f, 0.01f), new Vector3(-0.43f, 0.06f, 0.512f), "crack", new Vector3(0f, 0f, 15f));
        Lump(worn, "MossBlocks", 0.04f, new Vector3(-0.55f, 0.11f, 0.45f), new Vector3(1.3f, 0.4f, 1f), "moss");
        Box(dmg, "BrokenJib", new Vector3(0.5f, 0.035f, 0.035f), new Vector3(0.1f, 0.04f, 0.1f), "lumber_post", new Vector3(0f, 30f, 8f));
        Box(dmg, "FallenHungBlock", new Vector3(0.1f, 0.08f, 0.1f), new Vector3(0.0f, 0.04f, -0.05f), "quarry_block", new Vector3(0f, 25f, 10f));
        Cyl(dmg, "ToppledColumn", 0.055f, 0.06f, 0.36f, new Vector3(0.18f, 0.06f, 0.32f), "farm_trim", 8, new Vector3(0f, 40f, 90f));
        Lump(dmg, "ColumnShards", 0.06f, new Vector3(0.05f, 0.03f, 0.25f), new Vector3(1.3f, 0.5f, 1f), "farm_trim", 20f);
        return root;
    }

    // ================================================================ Gold Mine

    private static Node3D GoldMine()
    {
        var root = new Node3D { Name = "GoldMine" };
        // Rocky hill on the north half
        Lump(root, "HillA", 0.55f, new Vector3(-0.15f, 0.12f, -0.45f), new Vector3(1.5f, 0.9f, 0.9f), "quarry_rock", 10f);
        Lump(root, "HillB", 0.38f, new Vector3(0.45f, 0.1f, -0.55f), new Vector3(1.1f, 0.9f, 1f), "quarry_dark", 40f);
        Lump(root, "HillC", 0.3f, new Vector3(-0.62f, 0.06f, -0.2f), new Vector3(1f, 0.8f, 1.1f), "quarry_rock", 70f);
        SnowDome(root, "SnowHillA", new Vector3(-0.15f, 0.6f, -0.5f), 0.4f);
        SnowDome(root, "SnowHillB", new Vector3(0.45f, 0.42f, -0.58f), 0.24f);
        Box(root, "GoldVein", new Vector3(0.18f, 0.02f, 0.012f), new Vector3(-0.42f, 0.32f, -0.1f), "keep_gold", new Vector3(0f, 20f, 25f));
        // Adit: dark opening with a timber frame (it caves in when damaged)
        var adit = new Vector3(0.0f, 0f, -0.06f);
        Box(root, "AditDark", new Vector3(0.2f, 0.24f, 0.04f), adit + new Vector3(0f, 0.12f, 0f), "hole");
        var frame = Wear.IntactOnly(Group(root, "AditFrame"));
        Box(frame, "PostW", new Vector3(0.04f, 0.27f, 0.04f), adit + new Vector3(-0.12f, 0.135f, 0.03f), "lumber_post");
        Box(frame, "PostE", new Vector3(0.04f, 0.27f, 0.04f), adit + new Vector3(0.12f, 0.135f, 0.03f), "lumber_post");
        Box(frame, "Lintel", new Vector3(0.32f, 0.045f, 0.05f), adit + new Vector3(0f, 0.29f, 0.03f), "lumber_post");
        SnowSlab(frame, "SnowLintel", adit + new Vector3(0f, 0.313f, 0.03f), new Vector2(0.3f, 0.05f), 0.018f);
        Box(root, "AditLamp", new Vector3(0.03f, 0.04f, 0.03f), adit + new Vector3(0.17f, 0.22f, 0.06f), "window");
        NightLight(root, "AditLight", adit + new Vector3(0.17f, 0.22f, 0.14f), new Color(1f, 0.72f, 0.36f), 1.2f, 1.15f);
        // Rails out of the adit to the spoil heap, an ore cart with gold
        Box(root, "RailW", new Vector3(0.012f, 0.012f, 0.9f), adit + new Vector3(-0.05f, 0.012f, 0.45f), "metal");
        Box(root, "RailE", new Vector3(0.012f, 0.012f, 0.9f), adit + new Vector3(0.05f, 0.012f, 0.45f), "metal");
        for (int i = 0; i < 5; i++)
            Box(root, $"Sleeper{i}", new Vector3(0.16f, 0.012f, 0.03f), adit + new Vector3(0f, 0.008f, 0.1f + i * 0.18f), "lumber_post");
        var cart = Wear.IntactOnly(Group(root, "OreCart", adit + new Vector3(0f, 0f, 0.5f)));
        Box(cart, "Tub", new Vector3(0.13f, 0.08f, 0.18f), new Vector3(0f, 0.08f, 0f), "quarry_crane");
        foreach (float x in new[] { -0.05f, 0.05f })
        foreach (float z in new[] { -0.06f, 0.06f })
            Cyl(cart, $"Wheel{x:0.00}{z:0.00}", 0.026f, 0.026f, 0.012f, new Vector3(x, 0.035f, z), "metal", 6, new Vector3(0f, 0f, 90f));
        Lump(cart, "Ore", 0.06f, new Vector3(0f, 0.13f, 0f), new Vector3(1f, 0.6f, 1.3f), "quarry_dark");
        Lump(cart, "Gold", 0.035f, new Vector3(0.02f, 0.16f, 0.02f), new Vector3(1f, 0.7f, 1f), "keep_gold");
        SnowSlab(cart, "SnowCart", new Vector3(0f, 0.165f, 0f), new Vector2(0.12f, 0.16f), 0.02f);
        Lump(root, "SpoilHeap", 0.18f, new Vector3(0.55f, 0.03f, 0.55f), new Vector3(1.3f, 0.5f, 1f), "quarry_dark", 30f);
        SnowDome(root, "SnowSpoil", new Vector3(0.55f, 0.1f, 0.55f), 0.16f);
        // Winch wheel on a frame over the hill's shoulder
        var wh = new Vector3(0.48f, 0.38f, -0.3f);
        foreach (float x in new[] { -0.06f, 0.06f })
            Box(root, $"WinchPost{x:0.00}", new Vector3(0.03f, 0.4f, 0.03f), wh + new Vector3(x, -0.05f, 0f), "lumber_post");
        var winch = Spin(Group(root, "WinchWheel", wh + new Vector3(0f, 0.16f, 0f)), Vector3.Right, 2.2f);
        Ring(winch, "Rim", 0.09f, 0.11f, Vector3.Zero, "lumber_wood", 10).RotationDegrees = new Vector3(0f, 0f, 90f);
        Box(winch, "SpokeA", new Vector3(0.015f, 0.2f, 0.015f), Vector3.Zero, "lumber_wood");
        Box(winch, "SpokeB", new Vector3(0.015f, 0.015f, 0.2f), Vector3.Zero, "lumber_wood");
        Box(root, "WinchRope", new Vector3(0.006f, 0.006f, 0.42f), new Vector3(0.24f, 0.38f, -0.18f), "quarry_rope", new Vector3(-20f, -55f, 0f));
        // Sluice trough with water and a pan of gold
        Box(root, "Sluice", new Vector3(0.5f, 0.05f, 0.08f), new Vector3(-0.45f, 0.1f, 0.45f), "lumber_wood", new Vector3(0f, 0f, -8f));
        Box(root, "SluiceWater", new Vector3(0.48f, 0.01f, 0.055f), new Vector3(-0.45f, 0.125f, 0.45f), "water", new Vector3(0f, 0f, -8f));
        foreach (float x in new[] { -0.65f, -0.25f })
            Box(root, $"SluiceLeg{x:0.00}", new Vector3(0.025f, x < -0.5f ? 0.13f : 0.07f, 0.025f), new Vector3(x, x < -0.5f ? 0.065f : 0.035f, 0.45f), "lumber_post");
        Cyl(root, "Pan", 0.06f, 0.045f, 0.02f, new Vector3(-0.15f, 0.01f, 0.62f), "metal", 9);
        Lump(root, "PanGold", 0.025f, new Vector3(-0.15f, 0.025f, 0.62f), new Vector3(1.2f, 0.4f, 1f), "keep_gold");
        Box(root, "Yard", new Vector3(1.5f, 0.012f, 0.75f), new Vector3(0.05f, 0.006f, 0.45f), "dirt");
        Puddle(root, "PuddleYard", new Vector3(-0.3f, 0.012f, 0.25f), 0.1f, 0.06f);
        Puddle(root, "PuddleRails", new Vector3(0.12f, 0.012f, 0.8f), 0.06f, 0.05f);

        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MossFrame", new Vector3(0.006f, 0.1f, 0.04f), adit + new Vector3(-0.142f, 0.06f, 0.03f), "moss");
        Lump(worn, "Scree", 0.07f, new Vector3(-0.35f, 0.02f, 0.05f), new Vector3(1.4f, 0.35f, 1f), "quarry_rock");
        Box(worn, "MudRails", new Vector3(0.2f, 0.006f, 0.4f), adit + new Vector3(0f, 0.015f, 0.3f), "dirt_stain");
        Lump(worn, "Weeds", 0.04f, new Vector3(0.75f, 0.03f, 0.1f), new Vector3(1.2f, 0.8f, 1f), "leaf");
        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "FallenLintel", new Vector3(0.32f, 0.045f, 0.05f), adit + new Vector3(0.04f, 0.05f, 0.12f), "lumber_post", new Vector3(10f, 25f, 12f));
        Box(dmg, "LeaningPost", new Vector3(0.04f, 0.27f, 0.04f), adit + new Vector3(0.1f, 0.12f, 0.06f), "lumber_post", new Vector3(0f, 0f, -28f));
        Lump(dmg, "CaveIn", 0.14f, adit + new Vector3(0f, 0.06f, 0.06f), new Vector3(1.4f, 0.8f, 1f), "rubble");
        Box(dmg, "ToppledCart", new Vector3(0.13f, 0.08f, 0.18f), adit + new Vector3(0.22f, 0.05f, 0.5f), "quarry_crane", new Vector3(0f, 30f, 80f));
        Lump(dmg, "SpilledOre", 0.07f, adit + new Vector3(0.3f, 0.02f, 0.62f), new Vector3(1.5f, 0.3f, 1f), "keep_gold");
        Smoke(dmg, "DustCloud", adit + new Vector3(0f, 0.15f, 0.1f), new Color(0.5f, 0.48f, 0.45f), 1f, 12);
        return root;
    }
}
