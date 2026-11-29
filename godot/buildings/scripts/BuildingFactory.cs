using Godot;
using static SecondCrownBuildings.Parts;

namespace SecondCrownBuildings;

/// <summary>
/// Builds each low-poly building as a Node3D with MeshInstance3D children.
/// Every building sits at its local origin, on y = 0, inside a ~1.8 x 1.8 footprint
/// (one tile is 2 x 2), so it exports to glTF cleanly with no parent offset.
///
/// Each building also gets:
///   - wear props in "Wear_Worn" / "Wear_Damaged" groups (see Wear.cs)
///   - snow caps and puddles (weather props, never exported; see WeatherFx.cs)
///   - animation tags read by Ambient.cs (wheel, saw, flag, winch, torches, vane, smoke)
/// </summary>
public static partial class BuildingFactory
{
    /// <summary>Every building type in the live game (scenery tiles such as Grove / Meadow / Field are not listed).</summary>
    public static readonly string[] Kinds =
    {
        "Farm", "Cottage", "LumberCamp", "Quarry", "Keep",
        "GoldMine", "Granary", "Sawmill", "MasonYard", "Market", "Mint", "Barracks", "Stables",
        "ArcheryRange", "Academy", "SiegeWorkshop", "Watchtower", "Chapel", "Infirmary", "Walls", "Gate",
    };

    /// <summary>Display names for the panel (the live game's names).</summary>
    public static string Display(string kind) => kind switch
    {
        "LumberCamp" => "Lumber Camp",
        "GoldMine" => "Gold Mine",
        "MasonYard" => "Mason Yard",
        "ArcheryRange" => "Archery Range",
        "SiegeWorkshop" => "Siege Workshop",
        _ => kind,
    };

    public static Node3D Create(string kind) => kind switch
    {
        "Farm" => Farm(),
        "Cottage" => Cottage(),
        "LumberCamp" => LumberCamp(),
        "Quarry" => Quarry(),
        "Keep" => Keep(),
        "GoldMine" => GoldMine(),
        "Granary" => Granary(),
        "Sawmill" => Sawmill(),
        "MasonYard" => MasonYard(),
        "Market" => Market(),
        "Mint" => Mint(),
        "Barracks" => Barracks(),
        "Stables" => Stables(),
        "ArcheryRange" => ArcheryRange(),
        "Academy" => Academy(),
        "SiegeWorkshop" => SiegeWorkshop(),
        "Watchtower" => Watchtower(),
        "Chapel" => Chapel(),
        "Infirmary" => Infirmary(),
        "Walls" => Walls(),
        "WallsCorner" => Walls(corner: true),
        "Gate" => Gate(),
        "Grove" => Grove(),
        "Meadow" => Meadow(),
        "Field" => Field(),
        _ => null,
    };

    // ================================================================ Farm

    private static Node3D Farm()
    {
        var root = new Node3D { Name = "Farm" };

        // --- Barn on a stone footing, white corner trim, X-braced door
        Box(root, "BarnFooting", new Vector3(0.74f, 0.06f, 0.84f), new Vector3(-0.45f, 0.03f, 0f), "stone");
        Box(root, "BarnWalls", new Vector3(0.7f, 0.55f, 0.8f), new Vector3(-0.45f, 0.275f, 0f), "farm_wall");
        foreach (var (x, z) in new[] { (-0.8f, -0.4f), (-0.1f, -0.4f), (-0.8f, 0.4f), (-0.1f, 0.4f) })
            Box(root, $"Corner{(x < -0.4f ? "W" : "E")}{(z < 0 ? "N" : "S")}", new Vector3(0.05f, 0.56f, 0.05f), new Vector3(x, 0.28f, z), "farm_trim");
        Box(root, "EaveTrimE", new Vector3(0.03f, 0.04f, 0.84f), new Vector3(-0.09f, 0.54f, 0f), "farm_trim");

        Box(root, "BarnDoor", new Vector3(0.02f, 0.32f, 0.34f), new Vector3(-0.09f, 0.16f, 0f), "farm_door");
        Box(root, "DoorFrameTop", new Vector3(0.025f, 0.03f, 0.38f), new Vector3(-0.085f, 0.33f, 0f), "farm_trim");
        Box(root, "DoorBraceA", new Vector3(0.012f, 0.42f, 0.025f), new Vector3(-0.076f, 0.16f, 0f), "farm_trim", new Vector3(46f, 0f, 0f));
        Box(root, "DoorBraceB", new Vector3(0.012f, 0.42f, 0.025f), new Vector3(-0.076f, 0.16f, 0f), "farm_trim", new Vector3(-46f, 0f, 0f));
        Box(root, "BarnLoft", new Vector3(0.02f, 0.12f, 0.14f), new Vector3(-0.09f, 0.45f, 0f), "window");
        Box(root, "LoftHay", new Vector3(0.04f, 0.03f, 0.12f), new Vector3(-0.08f, 0.40f, 0f), "wheat");

        var roofSize = new Vector3(0.86f, 0.4f, 0.9f);
        var roof = Group(root, "BarnRoofFrame", new Vector3(-0.45f, 0.75f, 0f));
        Prism(roof, "BarnRoof", roofSize, Vector3.Zero, "farm_roof");
        Box(roof, "Ridge", new Vector3(0.05f, 0.03f, 0.92f), new Vector3(0f, 0.2f, 0f), "farm_trim");
        SnowPrism(roof, "SnowRoof", roofSize);

        // Weathervane on the ridge
        Cyl(root, "VanePole", 0.008f, 0.008f, 0.14f, new Vector3(-0.45f, 1.02f, 0.25f), "metal", 5);
        var vane = Wave(Group(root, "Vane", new Vector3(-0.45f, 1.08f, 0.25f)), "vane", 52f, 0.75f);
        Box(vane, "Arrow", new Vector3(0.012f, 0.012f, 0.13f), Vector3.Zero, "metal");
        Box(vane, "Fin", new Vector3(0.006f, 0.045f, 0.04f), new Vector3(0f, 0f, -0.055f), "metal");
        Cyl(vane, "Tip", 0f, 0.012f, 0.03f, new Vector3(0f, 0f, 0.075f), "metal", 4, new Vector3(90f, 0f, 0f));

        // --- Silo with iron bands (cap can be knocked off when damaged)
        Cyl(root, "Silo", 0.16f, 0.16f, 0.9f, new Vector3(-0.6f, 0.45f, -0.6f), "farm_silo", 8);
        Cyl(root, "SiloBandLow", 0.166f, 0.166f, 0.025f, new Vector3(-0.6f, 0.3f, -0.6f), "metal", 8);
        Cyl(root, "SiloBandHigh", 0.166f, 0.166f, 0.025f, new Vector3(-0.6f, 0.68f, -0.6f), "metal", 8);
        var siloCap = Wear.IntactOnly(Group(root, "SiloCapGroup"));
        Cyl(siloCap, "SiloCap", 0f, 0.18f, 0.18f, new Vector3(-0.6f, 0.99f, -0.6f), "farm_roof", 8);
        SnowCone(siloCap, "SnowSilo", new Vector3(-0.6f, 1.08f, -0.6f), 0.18f, 0.18f);

        // --- Hay bales and a water trough in the yard
        Cyl(root, "BaleA", 0.07f, 0.07f, 0.14f, new Vector3(-0.32f, 0.07f, 0.62f), "wheat", 8, new Vector3(0f, 0f, 90f));
        Cyl(root, "BaleB", 0.07f, 0.07f, 0.14f, new Vector3(-0.16f, 0.07f, 0.62f), "wheat", 8, new Vector3(0f, 0f, 90f));
        Cyl(root, "BaleC", 0.07f, 0.07f, 0.14f, new Vector3(-0.24f, 0.19f, 0.62f), "wheat", 8, new Vector3(0f, 0f, 90f));
        SnowSlab(root, "SnowBale", new Vector3(-0.24f, 0.255f, 0.62f), new Vector2(0.12f, 0.1f), 0.02f);
        Box(root, "Trough", new Vector3(0.22f, 0.06f, 0.08f), new Vector3(-0.62f, 0.03f, 0.62f), "lumber_wood");
        Box(root, "TroughWater", new Vector3(0.19f, 0.01f, 0.055f), new Vector3(-0.62f, 0.058f, 0.62f), "water");

        // --- Field with crop rows, fence on the open sides, a scarecrow
        Box(root, "Field", new Vector3(0.75f, 0.04f, 1.5f), new Vector3(0.42f, 0.02f, 0f), "soil");
        for (int i = 0; i < 5; i++)
            Box(root, $"CropRow{i}", new Vector3(0.1f, 0.1f, 1.36f), new Vector3(0.14f + i * 0.14f, 0.09f, 0f), i % 2 == 0 ? "crop" : "wheat");
        SnowSlab(root, "SnowField", new Vector3(0.42f, 0.14f, 0f), new Vector2(0.68f, 1.32f), 0.025f);

        var fence = Group(root, "Fence");
        for (int i = 0; i < 7; i++)
            Box(fence, $"PostE{i}", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(0.84f, 0.08f, -0.78f + i * 0.26f), "fence");
        for (int i = 0; i < 4; i++)
            Box(fence, $"PostS{i}", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(0.06f + i * 0.26f, 0.08f, 0.8f), "fence");
        foreach (float y in new[] { 0.06f, 0.13f })
        {
            Box(fence, $"RailE{y:0.00}", new Vector3(0.015f, 0.02f, 1.6f), new Vector3(0.84f, y, 0f), "fence");
            Wear.IntactOnly(Box(fence, $"RailS{y:0.00}", new Vector3(0.8f, 0.02f, 0.015f), new Vector3(0.45f, y, 0.8f), "fence"));
        }

        var crow = Group(root, "Scarecrow", new Vector3(0.42f, 0f, -0.25f));
        Box(crow, "Pole", new Vector3(0.02f, 0.32f, 0.02f), new Vector3(0f, 0.16f, 0f), "fence");
        Box(crow, "Arms", new Vector3(0.22f, 0.02f, 0.02f), new Vector3(0f, 0.25f, 0f), "fence");
        Box(crow, "Shirt", new Vector3(0.08f, 0.1f, 0.04f), new Vector3(0f, 0.22f, 0f), "cloth_militia");
        Sphere(crow, "Head", 0.035f, new Vector3(0f, 0.31f, 0f), "wheat");
        Cyl(crow, "Hat", 0f, 0.05f, 0.05f, new Vector3(0f, 0.36f, 0f), "farm_roof", 6);
        SnowCone(crow, "SnowHat", new Vector3(0f, 0.385f, 0f), 0.05f, 0.05f, 0.65f);

        Puddle(root, "PuddleYard", new Vector3(-0.05f, 0f, 0.55f), 0.08f, 0.05f, 20f);
        Puddle(root, "PuddleRow", new Vector3(0.6f, 0f, 0.5f), 0.06f, 0.1f);
        Puddle(root, "PuddleGate", new Vector3(-0.45f, 0f, 0.78f), 0.09f, 0.06f, -15f);

        // --- Wear: worn
        var worn = Wear.Group(root, WearStage.Worn);
        var wornRoof = Group(worn, "RoofFrame", roof.Position);
        SlopePatch(wornRoof, "MossA", roofSize, 1, 0.25f, 0.2f, new Vector2(0.18f, 0.22f), "moss");
        SlopePatch(wornRoof, "MossB", roofSize, -1, 0.15f, -0.25f, new Vector2(0.14f, 0.2f), "moss");
        SlopePatch(wornRoof, "MossC", roofSize, 1, 0.6f, -0.3f, new Vector2(0.1f, 0.12f), "moss");
        SlopePatch(wornRoof, "FadeRoof", roofSize, 1, 0.35f, -0.18f, new Vector2(0.16f, 0.22f), "fade_cool");
        Box(worn, "WallPatch", new Vector3(0.14f, 0.1f, 0.012f), new Vector3(-0.6f, 0.2f, 0.405f), "plank_new");
        Box(worn, "FadeWallE", new Vector3(0.012f, 0.16f, 0.22f), new Vector3(-0.095f, 0.36f, 0.18f), "fade_warm");
        Box(worn, "WallStain", new Vector3(0.012f, 0.12f, 0.2f), new Vector3(-0.807f, 0.12f, 0.1f), "crack");
        Box(worn, "DirtFootS", new Vector3(0.66f, 0.09f, 0.008f), new Vector3(-0.45f, 0.045f, 0.422f), "dirt_stain");
        Box(worn, "DirtFootE", new Vector3(0.008f, 0.09f, 0.76f), new Vector3(-0.078f, 0.045f, 0f), "dirt_stain");
        Box(worn, "MossFooting", new Vector3(0.24f, 0.04f, 0.01f), new Vector3(-0.56f, 0.03f, 0.425f), "moss");
        Box(worn, "SiloCrack", new Vector3(0.012f, 0.34f, 0.012f), new Vector3(-0.47f, 0.48f, -0.48f), "crack", new Vector3(0f, 0f, 10f));
        Box(worn, "LeaningPost", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(0.84f, 0.07f, 0.88f), "fence", new Vector3(0f, 0f, 25f));
        Box(worn, "SaggingRail", new Vector3(0.8f, 0.02f, 0.015f), new Vector3(0.45f, 0.08f, 0.8f), "fence", new Vector3(0f, 0f, -6f));
        Box(worn, "SaggingRail2", new Vector3(0.8f, 0.02f, 0.015f), new Vector3(0.45f, 0.14f, 0.8f), "fence", new Vector3(0f, 0f, 3f));
        Lump(worn, "WeedsA", 0.04f, new Vector3(-0.82f, 0.03f, 0.25f), new Vector3(1f, 0.8f, 1f), "leaf");
        Lump(worn, "WeedsB", 0.035f, new Vector3(-0.1f, 0.03f, -0.44f), new Vector3(1f, 0.8f, 1f), "leaf");

        // --- Wear: damaged
        var dmg = Wear.Group(root, WearStage.Damaged);
        var dmgRoof = Group(dmg, "RoofFrame", roof.Position);
        SlopePatch(dmgRoof, "RoofHole", roofSize, 1, 0.45f, -0.05f, new Vector2(0.22f, 0.3f), "hole", 0.004f);
        SlopePatch(dmgRoof, "RoofSoot", roofSize, 1, 0.48f, -0.05f, new Vector2(0.32f, 0.40f), "scorch", 0.002f);
        SlopePatch(dmgRoof, "Rafter1", roofSize, 1, 0.45f, -0.1f, new Vector2(0.26f, 0.02f), "lumber_post", 0.012f);
        SlopePatch(dmgRoof, "Rafter2", roofSize, 1, 0.45f, 0.04f, new Vector2(0.26f, 0.02f), "lumber_post", 0.012f);
        Box(dmg, "ScorchBarnE", new Vector3(0.012f, 0.24f, 0.28f), new Vector3(-0.093f, 0.30f, -0.14f), "scorch");
        Smoke(dmg, "BarnSmoke", new Vector3(-0.32f, 0.85f, -0.05f), new Color(0.24f, 0.22f, 0.20f), 1.0f, 12);
        Cyl(dmg, "FallenSiloCap", 0f, 0.18f, 0.18f, new Vector3(-0.32f, 0.11f, -0.62f), "farm_roof", 8, new Vector3(20f, 30f, 105f));
        Box(dmg, "ScorchRowA", new Vector3(0.1f, 0.012f, 0.42f), new Vector3(0.56f, 0.146f, 0.35f), "scorch", new Vector3(0f, 6f, 0f));
        Box(dmg, "ScorchRowB", new Vector3(0.1f, 0.012f, 0.26f), new Vector3(0.7f, 0.146f, 0.48f), "scorch", new Vector3(0f, -8f, 0f));
        Lump(dmg, "Ash", 0.07f, new Vector3(0.63f, 0.12f, 0.2f), new Vector3(1.3f, 0.35f, 1f), "scorch", 20f);
        Box(dmg, "FallenRail", new Vector3(0.8f, 0.02f, 0.015f), new Vector3(0.45f, 0.012f, 0.88f), "fence", new Vector3(90f, 8f, 0f));
        Box(dmg, "FallenPost", new Vector3(0.03f, 0.16f, 0.03f), new Vector3(0.7f, 0.016f, 0.9f), "fence", new Vector3(0f, 30f, 90f));
        Box(dmg, "LoosePlank", new Vector3(0.24f, 0.012f, 0.04f), new Vector3(0.0f, 0.01f, 0.25f), "farm_wall", new Vector3(0f, 35f, 0f));
        Lump(dmg, "RubbleA", 0.06f, new Vector3(-0.05f, 0.02f, -0.15f), new Vector3(1.2f, 0.5f, 1f), "rubble");
        Lump(dmg, "RubbleB", 0.04f, new Vector3(-0.02f, 0.015f, 0.12f), new Vector3(1f, 0.6f, 1.3f), "farm_roof", 40f);
        return root;
    }

    // ================================================================ Cottage

    private static Node3D Cottage()
    {
        var root = new Node3D { Name = "Cottage" };

        Box(root, "Foundation", new Vector3(0.86f, 0.07f, 0.66f), new Vector3(0f, 0.035f, 0f), "stone");
        Box(root, "Walls", new Vector3(0.8f, 0.5f, 0.6f), new Vector3(0f, 0.25f, 0f), "cottage_wall");
        foreach (var (x, z) in new[] { (-0.4f, -0.3f), (0.4f, -0.3f), (-0.4f, 0.3f), (0.4f, 0.3f) })
            Box(root, $"Post_{(x < 0 ? "W" : "E")}{(z < 0 ? "N" : "S")}", new Vector3(0.06f, 0.5f, 0.06f), new Vector3(x, 0.25f, z), "cottage_timber");
        Box(root, "TopBeam", new Vector3(0.84f, 0.05f, 0.64f), new Vector3(0f, 0.5f, 0f), "cottage_timber");
        Box(root, "MidBeamS", new Vector3(0.8f, 0.03f, 0.02f), new Vector3(0f, 0.42f, 0.305f), "cottage_timber");
        Box(root, "MidBeamN", new Vector3(0.8f, 0.03f, 0.02f), new Vector3(0f, 0.42f, -0.305f), "cottage_timber");
        Box(root, "BraceE1", new Vector3(0.02f, 0.4f, 0.03f), new Vector3(0.405f, 0.27f, -0.14f), "cottage_timber", new Vector3(35f, 0f, 0f));
        Box(root, "BraceE2", new Vector3(0.02f, 0.4f, 0.03f), new Vector3(0.405f, 0.27f, 0.14f), "cottage_timber", new Vector3(-35f, 0f, 0f));

        // Ridge runs along X (the long side). Roof is a prism rotated 90° around Y.
        var roofSize = new Vector3(0.74f, 0.42f, 0.98f);
        var roofRot = new Vector3(0f, 90f, 0f);
        var roof = Group(root, "RoofFrame", new Vector3(0f, 0.73f, 0f), roofRot);
        Prism(roof, "Roof", roofSize, Vector3.Zero, "cottage_roof");
        Box(roof, "Ridge", new Vector3(0.05f, 0.03f, 1.0f), new Vector3(0f, 0.21f, 0f), "cottage_timber");
        SnowPrism(roof, "SnowRoof", roofSize);

        // Chimney with cap and smoke (breaks when damaged)
        var chimney = Wear.IntactOnly(Group(root, "ChimneyGroup"));
        Box(chimney, "Chimney", new Vector3(0.12f, 0.5f, 0.12f), new Vector3(0.25f, 0.8f, -0.12f), "cottage_chimney");
        Box(chimney, "ChimneyCap", new Vector3(0.15f, 0.03f, 0.15f), new Vector3(0.25f, 1.06f, -0.12f), "stone");
        SnowSlab(chimney, "SnowChimney", new Vector3(0.25f, 1.075f, -0.12f), new Vector2(0.14f, 0.14f), 0.025f);
        Smoke(chimney, "ChimneySmoke", new Vector3(0.25f, 1.1f, -0.12f), new Color(0.88f, 0.87f, 0.84f), 1.05f, 18);

        // Front: door, step, windows with sills and shutters, lantern
        Box(root, "Door", new Vector3(0.18f, 0.3f, 0.02f), new Vector3(0f, 0.15f, 0.31f), "cottage_door");
        Box(root, "DoorHandle", new Vector3(0.015f, 0.015f, 0.015f), new Vector3(0.06f, 0.15f, 0.325f), "metal");
        Box(root, "Step", new Vector3(0.24f, 0.03f, 0.08f), new Vector3(0f, 0.015f, 0.35f), "stone");
        foreach (float x in new[] { -0.24f, 0.24f })
        {
            string s = x < 0 ? "W" : "E";
            Box(root, $"Window{s}", new Vector3(0.14f, 0.12f, 0.02f), new Vector3(x, 0.3f, 0.31f), "window");
            Box(root, $"Sill{s}", new Vector3(0.17f, 0.02f, 0.04f), new Vector3(x, 0.235f, 0.32f), "cottage_timber");
            Wear.CleanOnly(Box(root, $"ShutterL{s}", new Vector3(0.05f, 0.13f, 0.012f), new Vector3(x - 0.1f, 0.3f, 0.316f), "cottage_shutter"));
            Box(root, $"ShutterR{s}", new Vector3(0.05f, 0.13f, 0.012f), new Vector3(x + 0.1f, 0.3f, 0.316f), "cottage_shutter");
        }
        Box(root, "WindowSide", new Vector3(0.02f, 0.12f, 0.14f), new Vector3(0.41f, 0.3f, 0f), "window");
        Box(root, "FlowerBox", new Vector3(0.04f, 0.04f, 0.16f), new Vector3(0.43f, 0.22f, 0f), "cottage_timber");
        for (int i = 0; i < 3; i++)
            Sphere(root, $"Flower{i}", 0.022f, new Vector3(0.435f, 0.255f, -0.05f + i * 0.05f), i == 1 ? "wheat" : "flower");
        Box(root, "LanternArm", new Vector3(0.012f, 0.012f, 0.05f), new Vector3(0.14f, 0.4f, 0.33f), "metal");
        Box(root, "Lantern", new Vector3(0.035f, 0.05f, 0.035f), new Vector3(0.14f, 0.37f, 0.355f), "window");
        NightLight(root, "LanternLight", new Vector3(0.14f, 0.37f, 0.42f), new Color(1f, 0.72f, 0.36f), 0.85f, 0.95f);

        // West side woodpile
        for (int row = 0; row < 2; row++)
        for (int i = 0; i < 3 - row; i++)
            Cyl(root, $"Firewood{row}_{i}", 0.035f, 0.035f, 0.3f, new Vector3(-0.475f, 0.035f + row * 0.06f, -0.07f + i * 0.07f + row * 0.035f), "log", 6, new Vector3(90f, 0f, 0f));
        SnowSlab(root, "SnowWoodpile", new Vector3(-0.475f, 0.13f, -0.035f), new Vector2(0.08f, 0.3f), 0.02f);

        // Garden: path, picket fence with a gap, bushes
        Box(root, "Path", new Vector3(0.16f, 0.02f, 0.45f), new Vector3(0f, 0.01f, 0.6f), "dirt");
        var fence = Group(root, "Picket");
        for (int i = 0; i < 6; i++)
        {
            float x = i < 3 ? -0.7f + i * 0.2f : 0.3f + (i - 3) * 0.2f;
            Box(fence, $"Picket{i}", new Vector3(0.025f, 0.14f, 0.025f), new Vector3(x, 0.07f, 0.8f), "fence");
        }
        Box(fence, "RailW", new Vector3(0.46f, 0.02f, 0.015f), new Vector3(-0.5f, 0.09f, 0.8f), "fence");
        Wear.IntactOnly(Box(fence, "RailE", new Vector3(0.46f, 0.02f, 0.015f), new Vector3(0.5f, 0.09f, 0.8f), "fence"));
        Sphere(root, "Bush", 0.13f, new Vector3(0.55f, 0.11f, 0.5f), "leaf");
        Sphere(root, "Bush2", 0.1f, new Vector3(-0.5f, 0.09f, 0.5f), "leaf");
        SnowDome(root, "SnowBush", new Vector3(0.55f, 0.23f, 0.5f), 0.1f);
        SnowDome(root, "SnowBush2", new Vector3(-0.5f, 0.18f, 0.5f), 0.08f);

        Puddle(root, "PuddlePath", new Vector3(0.04f, 0.02f, 0.68f), 0.07f, 0.1f);
        Puddle(root, "PuddleSide", new Vector3(0.62f, 0f, -0.2f), 0.09f, 0.06f, 30f);

        // --- Wear: worn
        var worn = Wear.Group(root, WearStage.Worn);
        var wornRoof = Group(worn, "RoofFrame", roof.Position, roofRot);
        SlopePatch(wornRoof, "MossA", roofSize, 1, 0.2f, 0.25f, new Vector2(0.16f, 0.2f), "moss");
        SlopePatch(wornRoof, "MossB", roofSize, -1, 0.3f, -0.2f, new Vector2(0.16f, 0.22f), "moss");
        SlopePatch(wornRoof, "MossSouth", roofSize, -1, 0.18f, 0.2f, new Vector2(0.2f, 0.24f), "moss");
        SlopePatch(wornRoof, "MissingTile", roofSize, 1, 0.55f, -0.2f, new Vector2(0.06f, 0.08f), "hole");
        SlopePatch(wornRoof, "MissingTileS", roofSize, -1, 0.5f, 0.12f, new Vector2(0.07f, 0.09f), "hole");
        Box(worn, "FadePlasterS", new Vector3(0.24f, 0.16f, 0.008f), new Vector3(-0.16f, 0.22f, 0.303f), "fade_warm");
        Box(worn, "FadePlasterE", new Vector3(0.008f, 0.18f, 0.22f), new Vector3(0.403f, 0.32f, 0.12f), "fade_warm");
        Box(worn, "DirtSplashS", new Vector3(0.76f, 0.08f, 0.008f), new Vector3(0f, 0.045f, 0.332f), "dirt_stain");
        Box(worn, "DirtSplashE", new Vector3(0.008f, 0.08f, 0.58f), new Vector3(0.432f, 0.045f, 0f), "dirt_stain");
        Box(worn, "CrackA", new Vector3(0.012f, 0.1f, 0.004f), new Vector3(-0.12f, 0.33f, 0.302f), "crack", new Vector3(0f, 0f, 20f));
        Box(worn, "CrackB", new Vector3(0.008f, 0.07f, 0.004f), new Vector3(0.33f, 0.14f, 0.302f), "crack", new Vector3(0f, 0f, -15f));
        Box(worn, "CrookedShutter", new Vector3(0.05f, 0.13f, 0.012f), new Vector3(-0.35f, 0.28f, 0.32f), "cottage_shutter", new Vector3(0f, 0f, 18f));
        Box(worn, "CrookedShutterE", new Vector3(0.05f, 0.13f, 0.012f), new Vector3(0.13f, 0.28f, 0.32f), "cottage_shutter", new Vector3(0f, 0f, -14f));
        Lump(worn, "Weeds", 0.035f, new Vector3(-0.42f, 0.03f, 0.34f), new Vector3(1f, 0.8f, 1f), "leaf");

        // --- Wear: damaged
        var dmg = Wear.Group(root, WearStage.Damaged);
        var dmgRoof = Group(dmg, "RoofFrame", roof.Position, roofRot);
        SlopePatch(dmgRoof, "RoofHole", roofSize, -1, 0.4f, 0.15f, new Vector2(0.18f, 0.26f), "hole", 0.004f);
        SlopePatch(dmgRoof, "Rafter", roofSize, -1, 0.4f, 0.12f, new Vector2(0.22f, 0.02f), "cottage_timber", 0.012f);
        Box(dmg, "ChimneyStub", new Vector3(0.12f, 0.36f, 0.12f), new Vector3(0.25f, 0.68f, -0.12f), "cottage_chimney");
        Lump(dmg, "BricksA", 0.045f, new Vector3(0.38f, 0.03f, -0.42f), new Vector3(1.2f, 0.6f, 1f), "cottage_chimney");
        Lump(dmg, "BricksB", 0.035f, new Vector3(0.5f, 0.025f, -0.36f), new Vector3(1f, 0.7f, 1.2f), "cottage_chimney", 30f);
        foreach (float x in new[] { -0.24f, 0.24f })
        {
            Box(dmg, $"Board{x:0.00}a", new Vector3(0.18f, 0.025f, 0.01f), new Vector3(x, 0.3f, 0.326f), "plank_new", new Vector3(0f, 0f, 28f));
            Box(dmg, $"Board{x:0.00}b", new Vector3(0.18f, 0.025f, 0.01f), new Vector3(x, 0.3f, 0.328f), "plank_new", new Vector3(0f, 0f, -28f));
        }
        Box(dmg, "ScorchFront", new Vector3(0.22f, 0.20f, 0.006f), new Vector3(-0.18f, 0.34f, 0.306f), "scorch");
        Box(dmg, "ScorchEast", new Vector3(0.006f, 0.22f, 0.24f), new Vector3(0.406f, 0.36f, -0.12f), "scorch");
        Box(dmg, "ScorchWall", new Vector3(0.3f, 0.22f, 0.006f), new Vector3(-0.2f, 0.38f, -0.304f), "scorch");
        Box(dmg, "FallenRail", new Vector3(0.46f, 0.02f, 0.015f), new Vector3(0.5f, 0.01f, 0.86f), "fence", new Vector3(90f, 12f, 0f));
        return root;
    }

    // ================================================================ Lumber camp

    private static Node3D LumberCamp()
    {
        var root = new Node3D { Name = "LumberCamp" };

        // Open sawmill shed on four posts, plank back wall
        foreach (var (x, z) in new[] { (-0.75f, -0.65f), (-0.05f, -0.65f), (-0.75f, -0.15f), (-0.05f, -0.15f) })
        {
            string tag = $"{(x < -0.4f ? "W" : "E")}{(z < -0.4f ? "N" : "S")}";
            var post = Box(root, $"ShedPost{tag}", new Vector3(0.06f, 0.5f, 0.06f), new Vector3(x, 0.25f, z), "lumber_post");
            if (tag == "ES") Wear.IntactOnly(post);
        }
        Box(root, "BackWall", new Vector3(0.7f, 0.24f, 0.02f), new Vector3(-0.4f, 0.14f, -0.67f), "lumber_wood");
        Box(root, "BackWall2", new Vector3(0.7f, 0.02f, 0.025f), new Vector3(-0.4f, 0.27f, -0.67f), "lumber_post");

        var shedRoof = Wear.IntactOnly(Group(root, "ShedRoofFrame", new Vector3(-0.4f, 0.53f, -0.4f), new Vector3(8f, 0f, 0f)));
        Box(shedRoof, "ShedRoof", new Vector3(0.86f, 0.05f, 0.66f), Vector3.Zero, "lumber_roof");
        for (int i = 0; i < 3; i++)
            Box(shedRoof, $"Batten{i}", new Vector3(0.88f, 0.015f, 0.025f), new Vector3(0f, 0.032f, -0.25f + i * 0.25f), "lumber_post");
        SnowSlab(shedRoof, "SnowShed", new Vector3(0f, 0.025f, 0f), new Vector2(0.84f, 0.64f));

        // Saw bench: spinning blade with teeth, log sliding into it
        Box(root, "SawBench", new Vector3(0.5f, 0.12f, 0.2f), new Vector3(-0.4f, 0.18f, -0.42f), "lumber_wood");
        foreach (float x in new[] { -0.6f, -0.2f })
            Box(root, $"BenchLeg{x:0.0}", new Vector3(0.04f, 0.12f, 0.16f), new Vector3(x, 0.06f, -0.42f), "lumber_post");
        var saw = Spin(Group(root, "SawPivot", new Vector3(-0.4f, 0.3f, -0.42f)), Vector3.Back, 12f);
        Cyl(saw, "SawBlade", 0.12f, 0.12f, 0.02f, Vector3.Zero, "metal", 10, new Vector3(90f, 0f, 0f));
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6f;
            Box(saw, $"Tooth{i}", new Vector3(0.03f, 0.03f, 0.022f), new Vector3(Mathf.Cos(a) * 0.125f, Mathf.Sin(a) * 0.125f, 0f), "metal", new Vector3(0f, 0f, Mathf.RadToDeg(a) + 45f));
        }
        Cyl(saw, "Hub", 0.025f, 0.025f, 0.03f, Vector3.Zero, "lumber_post", 6, new Vector3(90f, 0f, 0f));
        var benchLog = Wave(Group(root, "BenchLogSlide", new Vector3(-0.4f, 0.3f, -0.3f)), "slide", 0.13f, 1.8f, 0f, Vector3.Right, stopWhenDamaged: true);
        Cyl(benchLog, "BenchLog", 0.06f, 0.06f, 0.6f, Vector3.Zero, "log", 6, new Vector3(0f, 0f, 90f));
        Lump(root, "Sawdust", 0.12f, new Vector3(-0.3f, 0.0f, -0.18f), new Vector3(1.1f, 0.25f, 0.8f), "sawdust");

        // Mill stream and water wheel driving the saw
        Box(root, "Stream", new Vector3(0.2f, 0.03f, 1.9f), new Vector3(0.82f, 0.005f, 0f), "water");
        Box(root, "BankW", new Vector3(0.03f, 0.04f, 1.9f), new Vector3(0.705f, 0.02f, 0f), "dirt");
        Box(root, "Axle", new Vector3(0.82f, 0.024f, 0.024f), new Vector3(0.36f, 0.2f, -0.42f), "metal");
        Box(root, "AxleBearing", new Vector3(0.05f, 0.2f, 0.05f), new Vector3(0.68f, 0.1f, -0.42f), "lumber_post");
        var wheel = Spin(Group(root, "WaterWheel", new Vector3(0.84f, 0.2f, -0.42f)), Vector3.Right, -2.3f);
        Cyl(wheel, "WheelHub", 0.04f, 0.04f, 0.09f, Vector3.Zero, "lumber_post", 6, new Vector3(0f, 0f, 90f));
        for (int i = 0; i < 8; i++)
        {
            float a = i * 45f;
            var spoke = Group(wheel, $"Arm{i}", default, new Vector3(a, 0f, 0f));
            Box(spoke, "Spoke", new Vector3(0.015f, 0.17f, 0.015f), new Vector3(0.03f, 0.085f, 0f), "lumber_wood");
            Box(spoke, "Spoke2", new Vector3(0.015f, 0.17f, 0.015f), new Vector3(-0.03f, 0.085f, 0f), "lumber_wood");
            var paddle = Box(spoke, "Paddle", new Vector3(0.09f, 0.06f, 0.012f), new Vector3(0f, 0.17f, 0f), "lumber_wood");
            if (i is 2 or 5) Wear.IntactOnly(paddle);
        }
        foreach (float x in new[] { 0.03f, -0.03f })
        {
            var rim = Ring(wheel, $"Rim{x:0.00}", 0.17f, 0.19f, new Vector3(x, 0f, 0f), "lumber_post", 10);
            rim.RotationDegrees = new Vector3(0f, 0f, 90f);
        }

        // Log pile: 3 / 2 / 1
        const float r = 0.08f;
        float[][] rows = { new[] { 0.25f, 0.41f, 0.57f }, new[] { 0.33f, 0.49f }, new[] { 0.41f } };
        for (int row = 0; row < rows.Length; row++)
        for (int i = 0; i < rows[row].Length; i++)
        {
            float y = r + row * 0.139f;
            var log = Cyl(root, $"Log{row}_{i}", r, r, 0.7f, new Vector3(0.3f, y, rows[row][i]), "log", 6, new Vector3(0f, 0f, 90f));
            if (row == 2) Wear.IntactOnly(log);
            Cyl(root, $"LogEnd{row}_{i}", r * 0.8f, r * 0.8f, 0.005f, new Vector3(0.652f, y, rows[row][i]), "sawdust", 6, new Vector3(0f, 0f, 90f));
        }
        SnowSlab(root, "SnowLogs", new Vector3(0.3f, 0.43f, 0.41f), new Vector2(0.66f, 0.1f), 0.025f);

        // Stump with axe, handcart with a log, pine
        Cyl(root, "Stump", 0.09f, 0.1f, 0.12f, new Vector3(0.55f, 0.06f, -0.65f), "log", 6);
        Cyl(root, "StumpTop", 0.085f, 0.085f, 0.005f, new Vector3(0.55f, 0.122f, -0.65f), "sawdust", 6);
        Box(root, "AxeHandle", new Vector3(0.014f, 0.16f, 0.014f), new Vector3(0.53f, 0.18f, -0.65f), "lumber_wood", new Vector3(0f, 0f, 25f));
        Box(root, "AxeHead", new Vector3(0.05f, 0.03f, 0.008f), new Vector3(0.565f, 0.13f, -0.65f), "metal", new Vector3(0f, 0f, 25f));
        SnowSlab(root, "SnowStump", new Vector3(0.55f, 0.125f, -0.65f), new Vector2(0.16f, 0.16f), 0.02f);

        var cart = Group(root, "Handcart", new Vector3(-0.42f, 0f, 0.4f), new Vector3(0f, -12f, 0f));
        Box(cart, "Bed", new Vector3(0.24f, 0.04f, 0.14f), new Vector3(0f, 0.1f, 0f), "lumber_wood");
        Box(cart, "SideN", new Vector3(0.24f, 0.04f, 0.012f), new Vector3(0f, 0.14f, -0.065f), "lumber_wood");
        Box(cart, "SideS", new Vector3(0.24f, 0.04f, 0.012f), new Vector3(0f, 0.14f, 0.065f), "lumber_wood");
        foreach (float z in new[] { -0.08f, 0.08f })
            Cyl(cart, $"Wheel{z:0.00}", 0.055f, 0.055f, 0.015f, new Vector3(0f, 0.055f, z), "lumber_post", 8, new Vector3(90f, 0f, 0f));
        Box(cart, "Handles", new Vector3(0.18f, 0.012f, 0.1f), new Vector3(0.2f, 0.09f, 0f), "lumber_post", new Vector3(0f, 0f, -12f));
        Cyl(cart, "CartLog", 0.045f, 0.045f, 0.26f, new Vector3(0f, 0.165f, 0f), "log", 6, new Vector3(0f, 0f, 90f));
        SnowSlab(cart, "SnowCart", new Vector3(0f, 0.21f, 0f), new Vector2(0.24f, 0.07f), 0.02f);

        Pine(root, "Pine", new Vector3(-0.72f, 0f, 0.75f), 1f);
        Puddle(root, "PuddleBench", new Vector3(-0.1f, 0f, 0.05f), 0.1f, 0.06f);
        Puddle(root, "PuddleStream", new Vector3(0.58f, 0f, 0.82f), 0.07f, 0.05f);

        // --- Wear: worn
        var worn = Wear.Group(root, WearStage.Worn);
        var wornShed = Group(worn, "ShedRoofFrame", shedRoof.Position, shedRoof.RotationDegrees);
        Box(wornShed, "MossA", new Vector3(0.24f, 0.012f, 0.2f), new Vector3(-0.22f, 0.031f, 0.15f), "moss");
        Box(wornShed, "MossB", new Vector3(0.16f, 0.012f, 0.14f), new Vector3(0.25f, 0.031f, -0.18f), "moss");
        Box(wornShed, "FadeRoof", new Vector3(0.22f, 0.01f, 0.24f), new Vector3(0.18f, 0.03f, 0.12f), "fade_cool");
        Lump(worn, "SawdustMore", 0.1f, new Vector3(-0.55f, 0f, -0.05f), new Vector3(1.2f, 0.3f, 1f), "sawdust");
        Box(worn, "MudSplash", new Vector3(0.28f, 0.008f, 0.32f), new Vector3(-0.22f, 0.004f, -0.08f), "dirt_stain");
        Box(worn, "BankMud", new Vector3(0.06f, 0.008f, 0.65f), new Vector3(0.67f, 0.004f, 0.2f), "dirt_stain");
        Box(worn, "CrackedPlank", new Vector3(0.18f, 0.012f, 0.004f), new Vector3(-0.5f, 0.12f, -0.656f), "crack", new Vector3(0f, 0f, 10f));
        Lump(worn, "Weeds", 0.04f, new Vector3(-0.78f, 0.03f, -0.1f), new Vector3(1f, 0.8f, 1f), "leaf");
        Lump(worn, "MossLogs", 0.045f, new Vector3(0.62f, 0.18f, 0.44f), new Vector3(1f, 0.6f, 1.3f), "moss");
        Lump(worn, "Bark", 0.03f, new Vector3(0.0f, 0.01f, 0.2f), new Vector3(1.5f, 0.4f, 1f), "log");

        // --- Wear: damaged
        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "CollapsedRoof", new Vector3(0.86f, 0.05f, 0.66f), new Vector3(-0.32f, 0.24f, -0.4f), "lumber_roof", new Vector3(8f, 0f, -32f));
        Box(dmg, "CrackRoof", new Vector3(0.32f, 0.012f, 0.06f), new Vector3(-0.30f, 0.27f, -0.35f), "hole", new Vector3(8f, 18f, -32f));
        Box(dmg, "PostStub", new Vector3(0.06f, 0.18f, 0.06f), new Vector3(-0.05f, 0.09f, -0.15f), "lumber_post");
        Box(dmg, "FallenPost", new Vector3(0.06f, 0.34f, 0.06f), new Vector3(0.1f, 0.03f, -0.05f), "lumber_post", new Vector3(0f, 40f, 90f));
        Cyl(dmg, "RolledLog", r, r, 0.7f, new Vector3(0.25f, r, 0.82f), "log", 6, new Vector3(0f, -8f, 90f));
        Box(dmg, "LoosePaddleA", new Vector3(0.09f, 0.06f, 0.012f), new Vector3(0.6f, 0.01f, 0.3f), "lumber_wood", new Vector3(90f, 20f, 0f));
        Box(dmg, "ScorchBench", new Vector3(0.22f, 0.01f, 0.14f), new Vector3(-0.35f, 0.242f, -0.42f), "scorch");
        Box(dmg, "ScorchGround", new Vector3(0.4f, 0.008f, 0.3f), new Vector3(-0.4f, 0.004f, 0.05f), "scorch");
        Lump(dmg, "Splinters", 0.05f, new Vector3(-0.2f, 0.02f, -0.05f), new Vector3(1.4f, 0.4f, 1f), "lumber_wood", 25f);
        return root;
    }

    // ================================================================ Quarry

    private static Node3D Quarry()
    {
        var root = new Node3D { Name = "Quarry" };

        // Terraced rock face being cut back, with strata lines and boulders
        Box(root, "RockBack", new Vector3(1.1f, 0.5f, 0.6f), new Vector3(-0.2f, 0.25f, -0.5f), "quarry_rock");
        Box(root, "RockTop", new Vector3(0.7f, 0.18f, 0.35f), new Vector3(-0.35f, 0.59f, -0.6f), "quarry_rock");
        Box(root, "RockStep", new Vector3(1.1f, 0.25f, 0.35f), new Vector3(-0.2f, 0.125f, -0.03f), "quarry_dark");
        Box(root, "StrataA", new Vector3(1.1f, 0.015f, 0.01f), new Vector3(-0.2f, 0.33f, -0.198f), "quarry_dark");
        Box(root, "StrataB", new Vector3(0.9f, 0.012f, 0.01f), new Vector3(-0.3f, 0.43f, -0.198f), "quarry_dark");
        Box(root, "StrataC", new Vector3(1.1f, 0.012f, 0.01f), new Vector3(-0.2f, 0.17f, 0.147f), "quarry_rock");
        Box(root, "Gravel", new Vector3(1.6f, 0.02f, 0.65f), new Vector3(0f, 0.01f, 0.48f), "quarry_dark");
        Lump(root, "BoulderA", 0.1f, new Vector3(-0.72f, 0.05f, 0.55f), new Vector3(1.2f, 0.8f, 1f), "quarry_rock", 20f);
        Lump(root, "BoulderB", 0.06f, new Vector3(-0.58f, 0.03f, 0.7f), new Vector3(1f, 0.7f, 1.1f), "quarry_rock", 60f);
        Lump(root, "ChipsA", 0.03f, new Vector3(0.1f, 0.02f, 0.45f), new Vector3(1.4f, 0.5f, 1f), "quarry_block");
        Lump(root, "ChipsB", 0.025f, new Vector3(-0.05f, 0.02f, 0.62f), new Vector3(1f, 0.5f, 1.3f), "quarry_block", 45f);
        SnowSlab(root, "SnowRockBack", new Vector3(0.05f, 0.5f, -0.4f), new Vector2(0.58f, 0.38f));
        SnowSlab(root, "SnowRockTop", new Vector3(-0.35f, 0.68f, -0.6f), new Vector2(0.7f, 0.35f));
        SnowSlab(root, "SnowStep", new Vector3(-0.2f, 0.25f, -0.03f), new Vector2(1.08f, 0.33f), 0.025f);
        SnowDome(root, "SnowBoulder", new Vector3(-0.72f, 0.12f, 0.55f), 0.08f);

        // Rails and a stone cart
        Box(root, "RailN", new Vector3(1.1f, 0.012f, 0.012f), new Vector3(-0.25f, 0.026f, 0.22f), "metal");
        Box(root, "RailS", new Vector3(1.1f, 0.012f, 0.012f), new Vector3(-0.25f, 0.026f, 0.32f), "metal");
        for (int i = 0; i < 6; i++)
            Box(root, $"Sleeper{i}", new Vector3(0.03f, 0.012f, 0.16f), new Vector3(-0.75f + i * 0.2f, 0.022f, 0.27f), "lumber_post");
        var cart = Group(root, "StoneCart", new Vector3(-0.35f, 0f, 0.27f));
        Box(cart, "Tub", new Vector3(0.2f, 0.08f, 0.13f), new Vector3(0f, 0.08f, 0f), "quarry_crane");
        foreach (float x in new[] { -0.065f, 0.065f })
        foreach (float z in new[] { -0.05f, 0.05f })
            Cyl(cart, $"Wheel{x:0.00}{z:0.00}", 0.026f, 0.026f, 0.012f, new Vector3(x, 0.035f, z), "metal", 6, new Vector3(90f, 0f, 0f));
        Box(cart, "Load", new Vector3(0.12f, 0.07f, 0.09f), new Vector3(0f, 0.13f, 0f), "quarry_block", new Vector3(0f, 10f, 0f));
        SnowSlab(cart, "SnowCart", new Vector3(0f, 0.165f, 0f), new Vector2(0.12f, 0.09f), 0.02f);

        // Stacked cut blocks: 2x2 base, 1 on top, pickaxe leaning
        const float s = 0.2f;
        int n = 0;
        for (int x = 0; x < 2; x++)
        for (int z = 0; z < 2; z++)
            Box(root, $"Block{n++}", new Vector3(s, s, s), new Vector3(0.45f + x * (s + 0.01f), s / 2f, 0.35f + z * (s + 0.01f)), "quarry_block");
        Wear.IntactOnly(Box(root, $"Block{n}", new Vector3(s, s, s), new Vector3(0.55f, s * 1.5f, 0.45f), "quarry_block", new Vector3(0f, 15f, 0f)));
        SnowSlab(root, "SnowBlocks", new Vector3(0.555f, 0.4f, 0.455f), new Vector2(0.19f, 0.19f), 0.025f, new Vector3(0f, 15f, 0f));
        Box(root, "PickHandle", new Vector3(0.014f, 0.2f, 0.014f), new Vector3(0.33f, 0.1f, 0.45f), "lumber_wood", new Vector3(0f, 0f, -18f));
        Box(root, "PickHead", new Vector3(0.1f, 0.016f, 0.016f), new Vector3(0.36f, 0.19f, 0.45f), "metal", new Vector3(0f, 0f, -18f));

        // Wooden crane with base, brace, winch drum and counterweight; rope and load go up and down
        Box(root, "CraneBase", new Vector3(0.18f, 0.05f, 0.18f), new Vector3(0.6f, 0.025f, -0.4f), "quarry_crane");
        Box(root, "CraneMast", new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0.6f, 0.4f, -0.4f), "quarry_crane");
        var drum = Spin(Group(root, "WinchDrumPivot", new Vector3(0.6f, 0.22f, -0.32f)), Vector3.Right, 1.8f);
        Cyl(drum, "WinchDrum", 0.04f, 0.04f, 0.1f, Vector3.Zero, "lumber_wood", 6, new Vector3(0f, 0f, 90f));
        Box(drum, "WinchCrank", new Vector3(0.012f, 0.06f, 0.012f), new Vector3(0.06f, -0.02f, 0f), "metal");
        var boom = Wear.IntactOnly(Group(root, "BoomGroup"));
        Box(boom, "CraneBoom", new Vector3(0.6f, 0.04f, 0.04f), new Vector3(0.42f, 0.78f, -0.4f), "quarry_crane");
        SnowSlab(boom, "SnowBoom", new Vector3(0.42f, 0.80f, -0.4f), new Vector2(0.56f, 0.04f), 0.02f);
        Box(boom, "CraneBrace", new Vector3(0.03f, 0.3f, 0.03f), new Vector3(0.5f, 0.68f, -0.4f), "quarry_crane", new Vector3(0f, 0f, -42f));
        Box(boom, "Counterweight", new Vector3(0.09f, 0.09f, 0.09f), new Vector3(0.71f, 0.74f, -0.4f), "quarry_dark");
        var winch = Wave(Group(boom, "Winch", new Vector3(0.2f, 0.76f, -0.4f)), "winch", 0.095f, 1.1f, 0f, default, stopWhenDamaged: true);
        var rope = Group(winch, "Rope");
        rope.Scale = new Vector3(1f, 0.12f, 1f); // rope length; Ambient scales this
        Box(rope, "RopeMesh", new Vector3(0.01f, 1f, 0.01f), new Vector3(0f, -0.5f, 0f), "quarry_rope");
        var load = Group(winch, "Load", new Vector3(0f, -0.12f, 0f));
        Box(load, "Hook", new Vector3(0.03f, 0.02f, 0.03f), new Vector3(0f, -0.01f, 0f), "metal");
        Box(load, "CraneLoad", new Vector3(0.14f, 0.14f, 0.14f), new Vector3(0f, -0.09f, 0f), "quarry_block");

        Puddle(root, "PuddleGravel", new Vector3(0.05f, 0.02f, 0.68f), 0.1f, 0.06f);
        Puddle(root, "PuddleRail", new Vector3(-0.6f, 0.02f, 0.4f), 0.06f, 0.05f);

        // --- Wear: worn
        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MossTop", new Vector3(0.3f, 0.012f, 0.2f), new Vector3(-0.5f, 0.686f, -0.62f), "moss");
        Box(worn, "MossBack", new Vector3(0.22f, 0.012f, 0.16f), new Vector3(0.15f, 0.506f, -0.5f), "moss");
        Box(worn, "MossStep", new Vector3(0.35f, 0.012f, 0.12f), new Vector3(-0.42f, 0.256f, 0.08f), "moss");
        Box(worn, "FadeRock", new Vector3(0.28f, 0.18f, 0.008f), new Vector3(0.08f, 0.34f, -0.197f), "fade_cool");
        Box(worn, "MudGravel", new Vector3(0.55f, 0.008f, 0.28f), new Vector3(-0.22f, 0.024f, 0.60f), "dirt_stain");
        Box(worn, "CrackBlock", new Vector3(0.005f, 0.14f, 0.012f), new Vector3(0.45f, 0.1f, 0.766f), "crack", new Vector3(0f, 0f, 15f));
        Box(worn, "CrackBlockE", new Vector3(0.006f, 0.12f, 0.012f), new Vector3(0.864f, 0.11f, 0.56f), "crack", new Vector3(14f, 0f, 0f));
        Box(worn, "CrackFace", new Vector3(0.012f, 0.2f, 0.005f), new Vector3(-0.5f, 0.3f, -0.197f), "crack", new Vector3(0f, 0f, -12f));
        Lump(worn, "Scree", 0.08f, new Vector3(0.25f, 0.02f, 0.2f), new Vector3(1.3f, 0.35f, 1f), "quarry_rock");

        // --- Wear: damaged
        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "CrackBack", new Vector3(0.035f, 0.44f, 0.012f), new Vector3(-0.18f, 0.36f, -0.196f), "hole", new Vector3(0f, 0f, -14f));
        Box(dmg, "ScorchCrane", new Vector3(0.28f, 0.008f, 0.28f), new Vector3(0.58f, 0.004f, -0.35f), "scorch");
        Box(dmg, "BrokenBoom", new Vector3(0.6f, 0.04f, 0.04f), new Vector3(0.25f, 0.06f, -0.08f), "quarry_crane", new Vector3(0f, 32f, 8f));
        Box(dmg, "FallenWeight", new Vector3(0.09f, 0.09f, 0.09f), new Vector3(0.62f, 0.045f, -0.12f), "quarry_dark", new Vector3(0f, 25f, 0f));
        Box(dmg, "FallenLoadA", new Vector3(0.08f, 0.14f, 0.14f), new Vector3(0.0f, 0.07f, 0.55f), "quarry_block", new Vector3(0f, 20f, 8f));
        Box(dmg, "FallenLoadB", new Vector3(0.06f, 0.1f, 0.14f), new Vector3(0.1f, 0.05f, 0.62f), "quarry_block", new Vector3(10f, -30f, 0f));
        Box(dmg, "ToppledBlock", new Vector3(s, s, s), new Vector3(0.92f, s / 2f, 0.12f), "quarry_block", new Vector3(0f, 35f, 0f));
        Lump(dmg, "RockfallA", 0.12f, new Vector3(-0.4f, 0.27f, 0.08f), new Vector3(1.3f, 0.5f, 1f), "quarry_rock");
        Lump(dmg, "RockfallB", 0.08f, new Vector3(-0.15f, 0.04f, 0.28f), new Vector3(1f, 0.6f, 1.2f), "quarry_rock", 40f);
        Lump(dmg, "RockfallC", 0.05f, new Vector3(-0.25f, 0.03f, 0.4f), new Vector3(1f, 0.7f, 1f), "quarry_dark", 15f);
        return root;
    }

    // ================================================================ Keep

    private static Node3D Keep()
    {
        var root = new Node3D { Name = "Keep" };

        Box(root, "Courtyard", new Vector3(1.2f, 0.01f, 1.2f), new Vector3(0f, 0.005f, 0f), "keep_yard");

        // Curtain wall ring with crenellations (east wall can be breached)
        Box(root, "WallN", new Vector3(1.4f, 0.35f, 0.1f), new Vector3(0f, 0.175f, -0.65f), "keep_stone");
        Box(root, "WallS", new Vector3(1.4f, 0.35f, 0.1f), new Vector3(0f, 0.175f, 0.65f), "keep_stone");
        Box(root, "WallW", new Vector3(0.1f, 0.35f, 1.2f), new Vector3(-0.65f, 0.175f, 0f), "keep_stone");
        var wallE = Wear.IntactOnly(Group(root, "WallEGroup"));
        Box(wallE, "WallE", new Vector3(0.1f, 0.35f, 1.2f), new Vector3(0.65f, 0.175f, 0f), "keep_stone");

        int m = 0;
        for (int i = 0; i < 6; i++)
        {
            float t = -0.45f + i * 0.18f;
            bool gap = i is 2 or 3; // over the gatehouse
            var mn = Box(root, $"MerlonN{m}", new Vector3(0.08f, 0.07f, 0.1f), new Vector3(t, 0.385f, -0.65f), "keep_stone");
            var mw = Box(root, $"MerlonW{m}", new Vector3(0.1f, 0.07f, 0.08f), new Vector3(-0.65f, 0.385f, t), "keep_stone");
            Box(wallE, $"MerlonE{m}", new Vector3(0.1f, 0.07f, 0.08f), new Vector3(0.65f, 0.385f, t), "keep_stone");
            if (!gap) Box(root, $"MerlonS{m}", new Vector3(0.08f, 0.07f, 0.1f), new Vector3(t, 0.385f, 0.65f), "keep_stone");
            if (i % 3 == 1) { Wear.IntactOnly(mn); Wear.IntactOnly(mw); }
            m++;
        }
        SnowSlab(root, "SnowWallN", new Vector3(0f, 0.35f, -0.65f), new Vector2(1.3f, 0.1f), 0.022f);
        SnowSlab(root, "SnowWallS", new Vector3(0f, 0.35f, 0.65f), new Vector2(1.3f, 0.1f), 0.022f);
        SnowSlab(root, "SnowWallW", new Vector3(-0.65f, 0.35f, 0f), new Vector2(0.1f, 1.1f), 0.022f);
        SnowSlab(wallE, "SnowWallE", new Vector3(0.65f, 0.35f, 0f), new Vector2(0.1f, 1.1f), 0.022f);

        // Gatehouse: flanking piers, lintel, gate, portcullis, torches
        foreach (float x in new[] { -0.18f, 0.18f })
            Box(root, $"GatePier{(x < 0 ? "W" : "E")}", new Vector3(0.1f, 0.44f, 0.16f), new Vector3(x, 0.22f, 0.68f), "keep_tower");
        Box(root, "Lintel", new Vector3(0.46f, 0.08f, 0.16f), new Vector3(0f, 0.4f, 0.68f), "keep_tower");
        Box(root, "LintelTrim", new Vector3(0.48f, 0.02f, 0.17f), new Vector3(0f, 0.45f, 0.68f), "keep_gold");
        SnowSlab(root, "SnowLintel", new Vector3(0f, 0.46f, 0.68f), new Vector2(0.46f, 0.15f), 0.025f);
        Wear.IntactOnly(Box(root, "Gate", new Vector3(0.24f, 0.28f, 0.12f), new Vector3(0f, 0.14f, 0.66f), "keep_gate"));
        var portcullis = Wear.IntactOnly(Group(root, "Portcullis"));
        for (int i = 0; i < 4; i++)
            Box(portcullis, $"Bar{i}", new Vector3(0.012f, 0.28f, 0.012f), new Vector3(-0.09f + i * 0.06f, 0.14f, 0.735f), "metal");
        foreach (float y in new[] { 0.09f, 0.2f })
            Box(portcullis, $"Cross{y:0.0}", new Vector3(0.22f, 0.012f, 0.012f), new Vector3(0f, y, 0.74f), "metal");
        foreach (float x in new[] { -0.27f, 0.27f })
        {
            string tag = x < 0 ? "W" : "E";
            Box(root, $"TorchBracket{tag}", new Vector3(0.015f, 0.06f, 0.04f), new Vector3(x, 0.27f, 0.72f), "metal");
            var flame = Wave(Group(root, $"Torch{tag}", new Vector3(x, 0.31f, 0.735f)), "flicker", 0.32f, 7f + x * 3f, x * 5f);
            Box(flame, "Flame", new Vector3(0.025f, 0.05f, 0.025f), new Vector3(0f, 0.02f, 0f), "flame");
            NightLight(root, $"TorchLight{tag}", new Vector3(x, 0.36f, 0.8f), new Color(1f, 0.62f, 0.26f), 1.35f, 1.15f);
        }

        // Corner towers with roofs, bands, slits (SE roof can be knocked off)
        foreach (var (x, z) in new[] { (-0.65f, -0.65f), (0.65f, -0.65f), (-0.65f, 0.65f), (0.65f, 0.65f) })
        {
            string tag = $"{(z < 0 ? "N" : "S")}{(x < 0 ? "W" : "E")}";
            Cyl(root, $"Tower{tag}", 0.13f, 0.13f, 0.55f, new Vector3(x, 0.275f, z), "keep_stone", 8);
            Cyl(root, $"TowerBand{tag}", 0.14f, 0.14f, 0.03f, new Vector3(x, 0.52f, z), "keep_tower", 8);
            Box(root, $"Slit{tag}", new Vector3(0.025f, 0.08f, 0.01f), new Vector3(x + Mathf.Sign(x) * 0.06f, 0.36f, z + Mathf.Sign(z) * 0.12f), "keep_slit",
                new Vector3(0f, Mathf.Sign(x) * Mathf.Sign(z) * 27f, 0f));
            var roofGroup = Group(root, $"TowerRoofGroup{tag}");
            if (tag == "SE") Wear.IntactOnly(roofGroup);
            Cyl(roofGroup, $"TowerRoof{tag}", 0f, 0.17f, 0.3f, new Vector3(x, 0.7f, z), "keep_roof", 8);
            Box(roofGroup, $"TowerFinial{tag}", new Vector3(0.05f, 0.07f, 0.05f), new Vector3(x, 0.87f, z), "keep_gold");
            SnowCone(roofGroup, $"SnowTower{tag}", new Vector3(x, 0.85f, z), 0.17f, 0.3f);
        }

        // Central tower: plinth, string course, door, windows, crown trim and merlons
        const float zc = -0.05f;
        Box(root, "TowerPlinth", new Vector3(0.62f, 0.08f, 0.62f), new Vector3(0f, 0.04f, zc), "keep_stone");
        Box(root, "Tower", new Vector3(0.55f, 1.1f, 0.55f), new Vector3(0f, 0.55f, zc), "keep_tower");
        Box(root, "StringCourse", new Vector3(0.57f, 0.03f, 0.57f), new Vector3(0f, 0.48f, zc), "keep_stone");
        Box(root, "CrownTrim", new Vector3(0.58f, 0.06f, 0.58f), new Vector3(0f, 1.07f, zc), "keep_gold");
        Box(root, "TowerDoor", new Vector3(0.12f, 0.18f, 0.02f), new Vector3(0f, 0.17f, zc + 0.28f), "keep_gate");
        Box(root, "TowerDoorArch", new Vector3(0.15f, 0.03f, 0.025f), new Vector3(0f, 0.27f, zc + 0.28f), "keep_stone");
        int k = 0;
        for (int ix = -1; ix <= 1; ix++)
        for (int iz = -1; iz <= 1; iz++)
        {
            if (ix == 0 && iz == 0) continue;
            var merlon = Box(root, $"Merlon{k}", new Vector3(0.1f, 0.1f, 0.1f), new Vector3(ix * 0.225f, 1.15f, zc + iz * 0.225f), "keep_tower");
            if (k is 2 or 5) Wear.IntactOnly(merlon);
            k++;
        }
        SnowSlab(root, "SnowTowerTop", new Vector3(0f, 1.1f, zc), new Vector2(0.48f, 0.48f), 0.03f);
        Box(root, "TowerWindow", new Vector3(0.1f, 0.14f, 0.02f), new Vector3(0f, 0.75f, zc + 0.285f), "window");
        Box(root, "TowerWindowSide", new Vector3(0.02f, 0.14f, 0.1f), new Vector3(0.285f, 0.75f, zc), "window");
        Box(root, "TowerWindowW", new Vector3(0.02f, 0.14f, 0.1f), new Vector3(-0.285f, 0.75f, zc), "window");
        Box(root, "TowerSlitS", new Vector3(0.03f, 0.08f, 0.02f), new Vector3(0f, 0.36f, zc + 0.285f), "keep_slit");

        // Courtyard: well and barrels
        Cyl(root, "Well", 0.06f, 0.06f, 0.07f, new Vector3(0.38f, 0.035f, 0.38f), "keep_stone", 8);
        Cyl(root, "WellWater", 0.045f, 0.045f, 0.005f, new Vector3(0.38f, 0.07f, 0.38f), "water", 8);
        SnowSlab(root, "SnowWell", new Vector3(0.38f, 0.07f, 0.38f), new Vector2(0.08f, 0.08f), 0.02f);
        foreach (float x in new[] { -0.44f, -0.36f })
            Cyl(root, $"Barrel{x:0.00}", 0.035f, 0.035f, 0.08f, new Vector3(x, 0.04f, 0.42f), "lumber_wood", 8);

        // Banner: four chained segments that flutter (last one tears off when damaged)
        Cyl(root, "FlagPole", 0.015f, 0.015f, 0.45f, new Vector3(0f, 1.325f, zc), "keep_gold", 6);
        Sphere(root, "FlagFinial", 0.022f, new Vector3(0f, 1.56f, zc), "keep_gold");
        Node3D seg = Group(root, "Flag", new Vector3(0.01f, 1.47f, zc));
        for (int i = 0; i < 4; i++)
        {
            var next = Wave(Group(seg, $"FlagSeg{i}", new Vector3(i == 0 ? 0f : 0.065f, 0f, 0f)), "flutter", 12f + i * 5f, 5.5f, -i * 1.05f);
            var cloth = Box(next, "Cloth", new Vector3(0.065f, 0.15f - i * 0.012f, 0.008f), new Vector3(0.0325f, 0f, 0f), i == 1 ? "keep_gold" : "keep_banner");
            if (i == 3) Wear.IntactOnly(cloth);
            seg = next;
        }

        Puddle(root, "PuddleGate", new Vector3(0.05f, 0f, 0.85f), 0.1f, 0.05f);
        Puddle(root, "PuddleYard", new Vector3(-0.3f, 0.01f, 0.25f), 0.07f, 0.06f);
        Puddle(root, "PuddleEast", new Vector3(0.82f, 0f, -0.15f), 0.08f, 0.05f, 25f);

        // --- Wear: worn
        var worn = Wear.Group(root, WearStage.Worn);
        Box(worn, "MossWallS", new Vector3(0.3f, 0.06f, 0.006f), new Vector3(-0.42f, 0.03f, 0.703f), "moss");
        Box(worn, "MossWallE", new Vector3(0.006f, 0.08f, 0.34f), new Vector3(0.703f, 0.04f, 0.12f), "moss");
        Box(worn, "MossWallW", new Vector3(0.006f, 0.08f, 0.4f), new Vector3(-0.703f, 0.04f, -0.2f), "moss");
        Box(worn, "MossTower", new Vector3(0.2f, 0.05f, 0.006f), new Vector3(0.12f, 0.1f, zc + 0.278f), "moss");
        Box(worn, "MossTowerE", new Vector3(0.006f, 0.12f, 0.24f), new Vector3(0.278f, 0.18f, zc - 0.06f), "moss");
        Box(worn, "FadeTowerS", new Vector3(0.18f, 0.22f, 0.006f), new Vector3(-0.12f, 0.52f, zc + 0.277f), "fade_cool");
        Box(worn, "FadeTowerE", new Vector3(0.006f, 0.24f, 0.2f), new Vector3(0.277f, 0.56f, zc + 0.08f), "fade_cool");
        Box(worn, "DirtGate", new Vector3(0.46f, 0.07f, 0.008f), new Vector3(0f, 0.035f, 0.762f), "dirt_stain");
        Box(worn, "CrackTower", new Vector3(0.01f, 0.22f, 0.004f), new Vector3(-0.15f, 0.65f, zc + 0.277f), "crack", new Vector3(0f, 0f, 12f));
        Box(worn, "CrackTowerE", new Vector3(0.004f, 0.24f, 0.01f), new Vector3(0.277f, 0.64f, zc - 0.12f), "crack", new Vector3(14f, 0f, 0f));
        Box(worn, "CrackWall", new Vector3(0.006f, 0.16f, 0.004f), new Vector3(0.45f, 0.18f, 0.702f), "crack", new Vector3(0f, 0f, -20f));
        Box(worn, "StainWallN", new Vector3(0.2f, 0.14f, 0.004f), new Vector3(0.3f, 0.2f, -0.702f), "crack");

        // --- Wear: damaged
        var dmg = Wear.Group(root, WearStage.Damaged);
        Box(dmg, "WallE_N", new Vector3(0.1f, 0.3f, 0.42f), new Vector3(0.65f, 0.15f, -0.39f), "keep_stone");
        Box(dmg, "WallE_NJag", new Vector3(0.1f, 0.12f, 0.14f), new Vector3(0.65f, 0.32f, -0.5f), "keep_stone");
        Box(dmg, "WallE_S", new Vector3(0.1f, 0.22f, 0.36f), new Vector3(0.65f, 0.11f, 0.42f), "keep_stone");
        Lump(dmg, "BreachRubbleOut", 0.14f, new Vector3(0.8f, 0.04f, 0.05f), new Vector3(1f, 0.45f, 1.5f), "rubble");
        Lump(dmg, "BreachRubbleIn", 0.1f, new Vector3(0.5f, 0.03f, 0.1f), new Vector3(1f, 0.5f, 1.3f), "keep_stone", 30f);
        Box(dmg, "LooseBlockA", new Vector3(0.08f, 0.06f, 0.1f), new Vector3(0.88f, 0.03f, -0.15f), "keep_stone", new Vector3(0f, 30f, 10f));
        Box(dmg, "LooseBlockB", new Vector3(0.07f, 0.06f, 0.08f), new Vector3(0.82f, 0.03f, 0.32f), "keep_stone", new Vector3(0f, -20f, 0f));
        Box(dmg, "BurntGate", new Vector3(0.24f, 0.2f, 0.12f), new Vector3(0f, 0.1f, 0.66f), "scorch", new Vector3(0f, 0f, 4f));
        Box(dmg, "BentBarA", new Vector3(0.012f, 0.22f, 0.012f), new Vector3(-0.06f, 0.15f, 0.74f), "metal", new Vector3(0f, 0f, 14f));
        Box(dmg, "BentBarB", new Vector3(0.012f, 0.16f, 0.012f), new Vector3(0.07f, 0.2f, 0.74f), "metal", new Vector3(0f, 0f, -8f));
        Box(dmg, "ScorchTower", new Vector3(0.24f, 0.3f, 0.004f), new Vector3(0.08f, 0.85f, zc + 0.277f), "scorch");
        Box(dmg, "ScorchTowerE", new Vector3(0.004f, 0.34f, 0.24f), new Vector3(0.278f, 0.72f, zc + 0.04f), "scorch");
        Box(dmg, "ScorchYard", new Vector3(0.36f, 0.006f, 0.3f), new Vector3(0.32f, 0.012f, 0.12f), "scorch");
        Cyl(dmg, "FallenRoofSE", 0f, 0.17f, 0.3f, new Vector3(0.88f, 0.1f, 0.84f), "keep_roof", 8, new Vector3(15f, 20f, 100f));
        Cyl(dmg, "TowerStubSE", 0.13f, 0.15f, 0.06f, new Vector3(0.65f, 0.58f, 0.65f), "rubble", 6);
        Smoke(dmg, "BreachSmoke", new Vector3(0.62f, 0.2f, 0.05f), new Color(0.22f, 0.21f, 0.2f), 1.4f, 18);
        return root;
    }

    // ================================================================ scenery (not exported)

    private static Node3D Grove()
    {
        var root = new Node3D { Name = "Grove" };
        Pine(root, "PineA", new Vector3(-0.4f, 0f, -0.35f), 1.1f);
        Pine(root, "PineB", new Vector3(0.35f, 0f, -0.45f), 0.9f);
        RoundTree(root, "OakA", new Vector3(0.1f, 0f, 0.35f), 1f);
        RoundTree(root, "OakB", new Vector3(-0.5f, 0f, 0.45f), 0.8f);
        Lump(root, "Rock", 0.07f, new Vector3(0.55f, 0.03f, 0.5f), new Vector3(1.2f, 0.7f, 1f), "quarry_rock", 30f);
        Puddle(root, "Puddle", new Vector3(-0.1f, 0f, -0.05f), 0.12f, 0.07f, 15f);
        return root;
    }

    private static Node3D Meadow()
    {
        var root = new Node3D { Name = "Meadow" };
        Box(root, "Path", new Vector3(0.2f, 0.02f, 1.9f), new Vector3(0f, 0.01f, 0f), "dirt");
        Sphere(root, "BushA", 0.12f, new Vector3(-0.5f, 0.1f, -0.3f), "leaf");
        Sphere(root, "BushB", 0.1f, new Vector3(0.45f, 0.08f, 0.4f), "leaf");
        SnowDome(root, "SnowBushA", new Vector3(-0.5f, 0.21f, -0.3f), 0.09f);
        SnowDome(root, "SnowBushB", new Vector3(0.45f, 0.17f, 0.4f), 0.08f);
        RoundTree(root, "Oak", new Vector3(0.5f, 0f, -0.4f), 0.9f);
        Puddle(root, "PuddlePathA", new Vector3(0.02f, 0.02f, -0.2f), 0.08f, 0.12f);
        Puddle(root, "PuddlePathB", new Vector3(-0.03f, 0.02f, 0.55f), 0.07f, 0.09f);
        return root;
    }

    private static void Pine(Node3D parent, string name, Vector3 at, float scale)
    {
        var tree = new Node3D { Name = name, Position = at, Scale = Vector3.One * scale };
        parent.AddChild(tree);
        Cyl(tree, "Trunk", 0.04f, 0.05f, 0.2f, new Vector3(0f, 0.1f, 0f), "trunk", 6);
        Cyl(tree, "Lower", 0f, 0.22f, 0.4f, new Vector3(0f, 0.38f, 0f), "pine", 6);
        SnowCone(tree, "SnowLower", new Vector3(0f, 0.58f, 0f), 0.22f, 0.4f, 0.45f);
        Cyl(tree, "Upper", 0f, 0.16f, 0.32f, new Vector3(0f, 0.6f, 0f), "pine", 6);
        SnowCone(tree, "SnowUpper", new Vector3(0f, 0.76f, 0f), 0.16f, 0.32f, 0.58f);
    }

    private static void RoundTree(Node3D parent, string name, Vector3 at, float scale)
    {
        var tree = new Node3D { Name = name, Position = at, Scale = Vector3.One * scale };
        parent.AddChild(tree);
        Cyl(tree, "Trunk", 0.04f, 0.05f, 0.25f, new Vector3(0f, 0.125f, 0f), "trunk", 6);
        Sphere(tree, "Crown", 0.2f, new Vector3(0f, 0.4f, 0f), "leaf");
        SnowDome(tree, "SnowCrown", new Vector3(0f, 0.58f, 0f), 0.15f);
    }
}
