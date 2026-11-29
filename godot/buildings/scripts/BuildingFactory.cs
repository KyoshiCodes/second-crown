using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Builds each low-poly building as a Node3D with MeshInstance3D children.
/// Every building sits at its local origin, on y = 0, inside a ~1.7 x 1.7 footprint
/// (one tile is 2 x 2), so it exports to glTF cleanly with no parent offset.
/// Parts are primitive meshes with the material set on the mesh itself.
/// </summary>
public static class BuildingFactory
{
    public static readonly string[] Kinds = { "Farm", "Cottage", "LumberCamp", "Quarry", "Keep" };

    public static Node3D Create(string kind) => kind switch
    {
        "Farm" => Farm(),
        "Cottage" => Cottage(),
        "LumberCamp" => LumberCamp(),
        "Quarry" => Quarry(),
        "Keep" => Keep(),
        "Grove" => Grove(),
        "Meadow" => Meadow(),
        _ => null,
    };

    // ---------------------------------------------------------------- buildings

    private static Node3D Farm()
    {
        var root = new Node3D { Name = "Farm" };

        // Barn
        Box(root, "BarnWalls", new Vector3(0.7f, 0.55f, 0.8f), new Vector3(-0.45f, 0.275f, 0f), "farm_wall");
        Prism(root, "BarnRoof", new Vector3(0.86f, 0.4f, 0.9f), new Vector3(-0.45f, 0.75f, 0f), "farm_roof");
        Box(root, "BarnDoor", new Vector3(0.02f, 0.32f, 0.34f), new Vector3(-0.09f, 0.16f, 0f), "farm_door");
        Box(root, "BarnLoft", new Vector3(0.02f, 0.12f, 0.14f), new Vector3(-0.09f, 0.45f, 0f), "window");

        // Silo
        Cyl(root, "Silo", 0.16f, 0.16f, 0.9f, new Vector3(-0.6f, 0.45f, -0.6f), "farm_silo", 8);
        Cyl(root, "SiloCap", 0f, 0.18f, 0.18f, new Vector3(-0.6f, 0.99f, -0.6f), "farm_roof", 8);

        // Field with crop rows
        Box(root, "Field", new Vector3(0.75f, 0.04f, 1.5f), new Vector3(0.42f, 0.02f, 0f), "soil");
        for (int i = 0; i < 5; i++)
        {
            Box(root, $"CropRow{i}", new Vector3(0.1f, 0.1f, 1.36f),
                new Vector3(0.14f + i * 0.14f, 0.09f, 0f), i % 2 == 0 ? "crop" : "wheat");
        }
        return root;
    }

    private static Node3D Cottage()
    {
        var root = new Node3D { Name = "Cottage" };

        Box(root, "Walls", new Vector3(0.8f, 0.5f, 0.6f), new Vector3(0f, 0.25f, 0f), "cottage_wall");
        foreach (var (x, z) in new[] { (-0.4f, -0.3f), (0.4f, -0.3f), (-0.4f, 0.3f), (0.4f, 0.3f) })
            Box(root, $"Post_{(x < 0 ? "W" : "E")}{(z < 0 ? "N" : "S")}", new Vector3(0.06f, 0.5f, 0.06f), new Vector3(x, 0.25f, z), "cottage_timber");
        Box(root, "TopBeam", new Vector3(0.84f, 0.05f, 0.64f), new Vector3(0f, 0.5f, 0f), "cottage_timber");

        // Ridge runs along X (the long side).
        Prism(root, "Roof", new Vector3(0.74f, 0.42f, 0.98f), new Vector3(0f, 0.73f, 0f), "cottage_roof", new Vector3(0f, 90f, 0f));
        Box(root, "Chimney", new Vector3(0.12f, 0.5f, 0.12f), new Vector3(0.25f, 0.8f, -0.12f), "cottage_chimney");

        Box(root, "Door", new Vector3(0.18f, 0.3f, 0.02f), new Vector3(0f, 0.15f, 0.31f), "cottage_door");
        Box(root, "WindowW", new Vector3(0.14f, 0.12f, 0.02f), new Vector3(-0.24f, 0.3f, 0.31f), "window");
        Box(root, "WindowE", new Vector3(0.14f, 0.12f, 0.02f), new Vector3(0.24f, 0.3f, 0.31f), "window");
        Box(root, "WindowSide", new Vector3(0.02f, 0.12f, 0.14f), new Vector3(0.41f, 0.3f, 0f), "window");

        Box(root, "Path", new Vector3(0.16f, 0.02f, 0.45f), new Vector3(0f, 0.01f, 0.55f), "dirt");
        Sphere(root, "Bush", 0.13f, new Vector3(0.5f, 0.11f, 0.5f), "leaf");
        Sphere(root, "Bush2", 0.1f, new Vector3(-0.48f, 0.09f, 0.52f), "leaf");
        return root;
    }

    private static Node3D LumberCamp()
    {
        var root = new Node3D { Name = "LumberCamp" };

        // Open sawmill shed on four posts
        foreach (var (x, z) in new[] { (-0.75f, -0.65f), (-0.05f, -0.65f), (-0.75f, -0.15f), (-0.05f, -0.15f) })
            Box(root, $"ShedPost{(x < -0.4f ? "W" : "E")}{(z < -0.4f ? "N" : "S")}", new Vector3(0.06f, 0.5f, 0.06f), new Vector3(x, 0.25f, z), "lumber_post");
        Box(root, "ShedRoof", new Vector3(0.86f, 0.05f, 0.66f), new Vector3(-0.4f, 0.53f, -0.4f), "lumber_roof", new Vector3(8f, 0f, 0f));

        Box(root, "SawBench", new Vector3(0.5f, 0.12f, 0.2f), new Vector3(-0.4f, 0.18f, -0.42f), "lumber_wood");
        Cyl(root, "SawBlade", 0.12f, 0.12f, 0.02f, new Vector3(-0.4f, 0.3f, -0.42f), "metal", 10, new Vector3(90f, 0f, 0f));
        Cyl(root, "BenchLog", 0.06f, 0.06f, 0.6f, new Vector3(-0.4f, 0.3f, -0.3f), "log", 6, new Vector3(0f, 0f, 90f));

        // Log pile: 3 / 2 / 1
        const float r = 0.08f;
        float[][] rows = { new[] { 0.25f, 0.41f, 0.57f }, new[] { 0.33f, 0.49f }, new[] { 0.41f } };
        for (int row = 0; row < rows.Length; row++)
        for (int i = 0; i < rows[row].Length; i++)
        {
            float y = r + row * 0.139f;
            Cyl(root, $"Log{row}_{i}", r, r, 0.7f, new Vector3(0.3f, y, rows[row][i]), "log", 6, new Vector3(0f, 0f, 90f));
        }

        Cyl(root, "Stump", 0.09f, 0.1f, 0.12f, new Vector3(0.55f, 0.06f, -0.55f), "log", 6);
        Pine(root, "Pine", new Vector3(0.6f, 0f, -0.15f), 1f);
        return root;
    }

    private static Node3D Quarry()
    {
        var root = new Node3D { Name = "Quarry" };

        // Terraced rock face being cut back
        Box(root, "RockBack", new Vector3(1.1f, 0.5f, 0.6f), new Vector3(-0.2f, 0.25f, -0.5f), "quarry_rock");
        Box(root, "RockStep", new Vector3(1.1f, 0.25f, 0.35f), new Vector3(-0.2f, 0.125f, -0.03f), "quarry_dark");
        Box(root, "Gravel", new Vector3(1.6f, 0.02f, 0.65f), new Vector3(0f, 0.01f, 0.48f), "quarry_dark");

        // Stacked cut blocks: 2x2 base, 1 on top
        const float s = 0.2f;
        int n = 0;
        for (int x = 0; x < 2; x++)
        for (int z = 0; z < 2; z++)
            Box(root, $"Block{n++}", new Vector3(s, s, s), new Vector3(0.45f + x * (s + 0.01f), s / 2f, 0.35f + z * (s + 0.01f)), "quarry_block");
        Box(root, $"Block{n}", new Vector3(s, s, s), new Vector3(0.55f, s * 1.5f, 0.45f), "quarry_block", new Vector3(0f, 15f, 0f));

        // Wooden crane lifting a block off the rock face
        Box(root, "CraneMast", new Vector3(0.05f, 0.8f, 0.05f), new Vector3(0.6f, 0.4f, -0.4f), "quarry_crane");
        Box(root, "CraneBoom", new Vector3(0.5f, 0.04f, 0.04f), new Vector3(0.4f, 0.78f, -0.4f), "quarry_crane");
        Box(root, "CraneRope", new Vector3(0.01f, 0.14f, 0.01f), new Vector3(0.2f, 0.71f, -0.4f), "quarry_rope");
        Box(root, "CraneLoad", new Vector3(0.14f, 0.14f, 0.14f), new Vector3(0.2f, 0.57f, -0.4f), "quarry_block");
        return root;
    }

    private static Node3D Keep()
    {
        var root = new Node3D { Name = "Keep" };

        // Curtain wall ring
        Box(root, "WallN", new Vector3(1.4f, 0.35f, 0.1f), new Vector3(0f, 0.175f, -0.65f), "keep_stone");
        Box(root, "WallS", new Vector3(1.4f, 0.35f, 0.1f), new Vector3(0f, 0.175f, 0.65f), "keep_stone");
        Box(root, "WallW", new Vector3(0.1f, 0.35f, 1.2f), new Vector3(-0.65f, 0.175f, 0f), "keep_stone");
        Box(root, "WallE", new Vector3(0.1f, 0.35f, 1.2f), new Vector3(0.65f, 0.175f, 0f), "keep_stone");
        Box(root, "Gate", new Vector3(0.24f, 0.24f, 0.12f), new Vector3(0f, 0.12f, 0.66f), "keep_gate");

        foreach (var (x, z) in new[] { (-0.65f, -0.65f), (0.65f, -0.65f), (-0.65f, 0.65f), (0.65f, 0.65f) })
        {
            string tag = $"{(z < 0 ? "N" : "S")}{(x < 0 ? "W" : "E")}";
            Cyl(root, $"Tower{tag}", 0.13f, 0.13f, 0.55f, new Vector3(x, 0.275f, z), "keep_stone", 8);
            Cyl(root, $"TowerRoof{tag}", 0f, 0.17f, 0.3f, new Vector3(x, 0.7f, z), "keep_roof", 8);
            Box(root, $"TowerFinial{tag}", new Vector3(0.05f, 0.07f, 0.05f), new Vector3(x, 0.87f, z), "keep_gold");
        }

        // Central tower with crown trim and merlons
        const float zc = -0.05f;
        Box(root, "Tower", new Vector3(0.55f, 1.1f, 0.55f), new Vector3(0f, 0.55f, zc), "keep_tower");
        Box(root, "CrownTrim", new Vector3(0.58f, 0.06f, 0.58f), new Vector3(0f, 1.07f, zc), "keep_gold");
        int m = 0;
        for (int ix = -1; ix <= 1; ix++)
        for (int iz = -1; iz <= 1; iz++)
        {
            if (ix == 0 && iz == 0) continue;
            Box(root, $"Merlon{m++}", new Vector3(0.1f, 0.1f, 0.1f), new Vector3(ix * 0.225f, 1.15f, zc + iz * 0.225f), "keep_tower");
        }
        Box(root, "TowerWindow", new Vector3(0.1f, 0.14f, 0.02f), new Vector3(0f, 0.75f, zc + 0.285f), "window");
        Box(root, "TowerWindowSide", new Vector3(0.02f, 0.14f, 0.1f), new Vector3(0.285f, 0.75f, zc), "window");

        // Banner
        Cyl(root, "FlagPole", 0.015f, 0.015f, 0.45f, new Vector3(0f, 1.325f, zc), "keep_gold", 6);
        Box(root, "Flag", new Vector3(0.25f, 0.15f, 0.01f), new Vector3(0.14f, 1.47f, zc), "keep_gold");
        return root;
    }

    // ---------------------------------------------------------------- scenery (not exported)

    private static Node3D Grove()
    {
        var root = new Node3D { Name = "Grove" };
        Pine(root, "PineA", new Vector3(-0.4f, 0f, -0.35f), 1.1f);
        Pine(root, "PineB", new Vector3(0.35f, 0f, -0.45f), 0.9f);
        RoundTree(root, "OakA", new Vector3(0.1f, 0f, 0.35f), 1f);
        RoundTree(root, "OakB", new Vector3(-0.5f, 0f, 0.45f), 0.8f);
        return root;
    }

    private static Node3D Meadow()
    {
        var root = new Node3D { Name = "Meadow" };
        Box(root, "Path", new Vector3(0.2f, 0.02f, 1.9f), new Vector3(0f, 0.01f, 0f), "dirt");
        Sphere(root, "BushA", 0.12f, new Vector3(-0.5f, 0.1f, -0.3f), "leaf");
        Sphere(root, "BushB", 0.1f, new Vector3(0.45f, 0.08f, 0.4f), "leaf");
        RoundTree(root, "Oak", new Vector3(0.5f, 0f, -0.4f), 0.9f);
        return root;
    }

    private static void Pine(Node3D parent, string name, Vector3 at, float scale)
    {
        var tree = new Node3D { Name = name, Position = at, Scale = Vector3.One * scale };
        parent.AddChild(tree);
        Cyl(tree, "Trunk", 0.04f, 0.05f, 0.2f, new Vector3(0f, 0.1f, 0f), "trunk", 6);
        Cyl(tree, "Lower", 0f, 0.22f, 0.4f, new Vector3(0f, 0.38f, 0f), "pine", 6);
        Cyl(tree, "Upper", 0f, 0.16f, 0.32f, new Vector3(0f, 0.6f, 0f), "pine", 6);
    }

    private static void RoundTree(Node3D parent, string name, Vector3 at, float scale)
    {
        var tree = new Node3D { Name = name, Position = at, Scale = Vector3.One * scale };
        parent.AddChild(tree);
        Cyl(tree, "Trunk", 0.04f, 0.05f, 0.25f, new Vector3(0f, 0.125f, 0f), "trunk", 6);
        Sphere(tree, "Crown", 0.2f, new Vector3(0f, 0.4f, 0f), "leaf");
    }

    // ---------------------------------------------------------------- part helpers

    private static MeshInstance3D Part(Node3D parent, string name, PrimitiveMesh mesh, string mat, Vector3 pos, Vector3 rotDeg)
    {
        mesh.Material = Palette.Get(mat);
        var mi = new MeshInstance3D { Name = name, Mesh = mesh, Position = pos, RotationDegrees = rotDeg };
        parent.AddChild(mi);
        return mi;
    }

    private static MeshInstance3D Box(Node3D p, string name, Vector3 size, Vector3 pos, string mat, Vector3 rotDeg = default) =>
        Part(p, name, new BoxMesh { Size = size }, mat, pos, rotDeg);

    /// <summary>Triangular prism: triangle in the XY plane, ridge along Z.</summary>
    private static MeshInstance3D Prism(Node3D p, string name, Vector3 size, Vector3 pos, string mat, Vector3 rotDeg = default) =>
        Part(p, name, new PrismMesh { Size = size }, mat, pos, rotDeg);

    /// <summary>Cylinder along Y. Top radius 0 makes a cone.</summary>
    private static MeshInstance3D Cyl(Node3D p, string name, float top, float bottom, float height, Vector3 pos, string mat, int segments, Vector3 rotDeg = default) =>
        Part(p, name, new CylinderMesh { TopRadius = top, BottomRadius = bottom, Height = height, RadialSegments = segments, Rings = 1 }, mat, pos, rotDeg);

    private static MeshInstance3D Sphere(Node3D p, string name, float radius, Vector3 pos, string mat) =>
        Part(p, name, new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = 7, Rings = 4 }, mat, pos, default);
}
