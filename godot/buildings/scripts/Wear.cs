using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Weathering / wear stages for a building or a unit (units carry the same Wear_Worn / Wear_Damaged groups on their body parts).
///
/// Each building owns two prop groups built by BuildingFactory:
///   "Wear_Worn"    moss, cracks, patches, weeds   (visible at Worn and Damaged)
///   "Wear_Damaged" holes, rubble, scorch, wreckage (visible at Damaged)
/// Parts tagged with <see cref="Max"/> disappear above a stage (a roof that collapses,
/// a chimney that breaks). On top of that every mesh gets a mottled patina overlay.
/// Wear meta is only ever put on groups or plain meshes, never on weather props,
/// so WeatherFx and Wear never fight over the same node's Visible flag.
/// </summary>
public enum WearStage { Clean, Worn, Damaged }

public static class Wear
{
    private static readonly HashSet<string> NoGrime = new()
    {
        "window", "flame", "water", "snow", "puddle", "keep_banner",
        "moss", "plank_new", "crack", "scorch", "hole", "rubble",
        "dirt_stain", "fade_warm", "fade_cool", "bandage",
    };
    private static StandardMaterial3D _worn;
    private static StandardMaterial3D _damaged;

    public static Node3D Group(Node3D building, WearStage min)
    {
        var g = new Node3D { Name = $"Wear_{min}", Visible = false };
        g.SetMeta("wear_min", (int)min);
        building.AddChild(g);
        return g;
    }

    /// <summary>Hide this node when the building is above <paramref name="max"/>.</summary>
    public static T Max<T>(T node, WearStage max) where T : Node3D
    {
        node.SetMeta("wear_max", (int)max);
        return node;
    }

    public static T IntactOnly<T>(T node) where T : Node3D => Max(node, WearStage.Worn);
    public static T CleanOnly<T>(T node) where T : Node3D => Max(node, WearStage.Clean);

    public static WearStage Get(Node3D building) =>
        building.HasMeta("wear") ? (WearStage)building.GetMeta("wear").AsInt32() : WearStage.Clean;

    public static WearStage Next(WearStage s) => (WearStage)(((int)s + 1) % 3);

    public static void Apply(Node3D building, WearStage stage)
    {
        _worn ??= Overlay(new Color(0.42f, 0.37f, 0.24f), 0.16f, 0.44f, seed: 17);
        _damaged ??= Overlay(new Color(0.10f, 0.08f, 0.07f), 0.36f, 0.68f, seed: 31);
        building.SetMeta("wear", (int)stage);
        var overlay = stage switch { WearStage.Worn => _worn, WearStage.Damaged => _damaged, _ => null };
        Walk(building, stage, overlay);
    }

    private static void Walk(Node node, WearStage stage, Material overlay)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is not Node3D n || n.HasMeta("fx")) continue; // weather props & particles keep their own state

            bool visible = true;
            if (n.HasMeta("wear_min")) visible &= (int)stage >= n.GetMeta("wear_min").AsInt32();
            if (n.HasMeta("wear_max")) visible &= (int)stage <= n.GetMeta("wear_max").AsInt32();
            if (n.HasMeta("wear_min") || n.HasMeta("wear_max")) n.Visible = visible;

            if (n is MeshInstance3D mi)
            {
                string key = (mi.Mesh as PrimitiveMesh)?.Material?.ResourceName ?? "";
                mi.MaterialOverlay = NoGrime.Contains(key) ? null : overlay;
            }
            Walk(n, stage, overlay);
        }
    }

    private static StandardMaterial3D Overlay(Color baseColor, float minAlpha, float maxAlpha, int seed)
    {
        const int size = 64;
        var img = Image.CreateEmpty(size, size, false, Image.Format.Rgba8);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n1 = TileNoise(x, y, 8, seed);
            float n2 = TileNoise(x, y, 4, seed + 53);
            float n = n1 * 0.65f + n2 * 0.35f;
            float a = Mathf.Lerp(minAlpha, maxAlpha, n);
            float shade = 0.88f + 0.24f * n;
            img.SetPixel(x, y, new Color(
                Mathf.Clamp(baseColor.R * shade, 0f, 1f),
                Mathf.Clamp(baseColor.G * shade, 0f, 1f),
                Mathf.Clamp(baseColor.B * shade, 0f, 1f),
                a));
        }
        return new StandardMaterial3D
        {
            AlbedoColor = Colors.White,
            AlbedoTexture = ImageTexture.CreateFromImage(img),
            Uv1Triplanar = true,
            Uv1Scale = new Vector3(1.8f, 1.8f, 1.8f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            Roughness = 1f,
            Metallic = 0f,
        };
    }

    private static float TileNoise(int x, int y, int cell, int seed)
    {
        int period = 64 / cell;
        int gx = (x / cell) % period;
        int gy = (y / cell) % period;
        int gx1 = (gx + 1) % period;
        int gy1 = (gy + 1) % period;
        float tx = (x % cell) / (float)cell;
        float ty = (y % cell) / (float)cell;
        float sx = tx * tx * (3f - 2f * tx);
        float sy = ty * ty * (3f - 2f * ty);

        float a = Hash01(gx, gy, seed);
        float b = Hash01(gx1, gy, seed);
        float c = Hash01(gx, gy1, seed);
        float d = Hash01(gx1, gy1, seed);
        return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
    }

    private static float Hash01(int x, int y, int seed)
    {
        uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xFFFFu) / 65535f;
    }
}
