using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Weather response on top of the Palette tint that SkyController already applies:
///   snow  - snow caps grow on roofs, wall tops, trees and unit shoulders; units walk at 60%
///   rain  - puddles spread on the ground; units walk at 85%; flags and smoke get more wind
///   clear - snow melts, puddles dry up
/// </summary>
public static class WeatherFx
{
    public static float Wind { get; private set; } = 1f;
    public static float WalkSpeed { get; private set; } = 1f;

    private static readonly Dictionary<ulong, Tween> Tweens = new();
    private static readonly RandomNumberGenerator Rng = new() { Seed = 7 };

    public static void Apply(SceneTree tree, Weather weather, bool instant)
    {
        WalkSpeed = weather switch { Weather.Snow => 0.6f, Weather.Rain => 0.85f, _ => 1f };
        Wind = weather switch { Weather.Rain => 1.7f, Weather.Snow => 1.25f, _ => 1f };

        foreach (var node in tree.GetNodesInGroup(Parts.SnowGroup))
            if (node is Node3D n) Grow(n, weather == Weather.Snow, instant, accumulate: 2.6, melt: 1.4);

        foreach (var node in tree.GetNodesInGroup(Parts.PuddleGroup))
            if (node is Node3D n) Grow(n, weather == Weather.Rain, instant, accumulate: 1.8, melt: 2.2);

        foreach (var node in tree.GetNodesInGroup(Parts.SmokeGroup))
            if (node is CpuParticles3D p) p.Gravity = new Vector3(0.12f * Wind * Wind, weather == Weather.Rain ? 0.0f : 0.05f, 0.04f * Wind);
    }

    private static void Grow(Node3D n, bool on, bool instant, double accumulate, double melt)
    {
        var hidden = Parts.HiddenScale(n.HasMeta("grow") ? n.GetMeta("grow").AsString() : "xyz");
        ulong id = n.GetInstanceId();
        if (Tweens.TryGetValue(id, out var old) && old.IsValid()) old.Kill();

        if (instant)
        {
            n.Visible = on;
            n.Scale = on ? Vector3.One : hidden;
            return;
        }

        var tween = n.CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        Tweens[id] = tween;
        if (on)
        {
            n.Visible = true;
            tween.TweenProperty(n, "scale", Vector3.One, accumulate).SetDelay(Rng.RandfRange(0f, 0.9f));
        }
        else
        {
            tween.TweenProperty(n, "scale", hidden, melt).SetDelay(Rng.RandfRange(0f, 0.5f));
            tween.TweenCallback(Callable.From(() => n.Visible = false));
        }
    }
}
