using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

public enum WearStage { Clean, Worn, Damaged }

/// <summary>
/// Weathering / wear stages for a building.
///
/// Each building owns two prop groups built by BuildingFactory:
///   "Wear_Worn"    moss, cracks, patches, weeds   (visible at Worn and Damaged)
///   "Wear_Damaged" holes, rubble, scorch, wreckage (visible at Damaged)
/// Parts tagged with <see cref="Max"/> disappear above a stage (a roof that collapses,
/// a chimney that breaks). On top of that every mesh gets a grime overlay.
/// Wear meta is only ever put on groups or plain meshes, never on weather props,
/// so WeatherFx and Wear never fight over the same node's Visible flag.
/// </summary>
public static class Wear
{
    private static readonly HashSet<string> NoGrime = new() { "window", "flame", "water", "snow", "puddle", "keep_banner" };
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
        _worn ??= Overlay(new Color(0.30f, 0.27f, 0.18f, 0.20f));
        _damaged ??= Overlay(new Color(0.12f, 0.10f, 0.09f, 0.38f));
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

    private static StandardMaterial3D Overlay(Color c) => new()
    {
        AlbedoColor = c,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        Roughness = 1f,
    };
}
