using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// One shared look for every particle effect, so fire, campfire, clash, omen and the soft ambient motes
/// read as one family:
///   - hot things (flames, embers, sparks) use the same white → amber → red ramp and an additive glow
///   - soft things (smoke, dust, motes, leaves) use a lit, alpha-blended material
///   - every particle fades in and out (no popping) and shrinks or grows over its life
///   - effects that appear (fire lit, omen shown, clash) start with the same expanding "pop" ring
/// Glow strength follows <see cref="DayCycle.Darkness"/> through <see cref="NightBoost"/>.
/// </summary>
public static class FxStyle
{
    public static readonly Color HotWhite = new(1f, 0.97f, 0.80f);
    public static readonly Color HotAmber = new(1f, 0.62f, 0.18f);
    public static readonly Color HotRed = new(0.72f, 0.18f, 0.05f);

    /// <summary>White-hot → amber → dark red, fading out. Flames, embers and sparks all use it.</summary>
    public static Gradient HotRamp(float alpha = 1f) => Ramp(
        new Color(HotWhite, 0.95f * alpha), new Color(HotAmber, 0.85f * alpha), new Color(HotRed, 0f));

    /// <summary>Fades in quickly, holds, fades out. For motes, smoke-like puffs and leaves.</summary>
    public static Gradient SoftRamp(Color c, float alpha = 1f) => new()
    {
        Offsets = new[] { 0f, 0.15f, 0.75f, 1f },
        Colors = new[] { new Color(c, 0f), new Color(c, alpha), new Color(c, alpha * 0.8f), new Color(c, 0f) },
    };

    public static Gradient Ramp(Color a, Color b, Color c) => new()
    {
        Offsets = new[] { 0f, 0.4f, 1f },
        Colors = new[] { a, b, c },
    };

    /// <summary>Scale over a particle's life, from <paramref name="start"/> to <paramref name="end"/>.</summary>
    public static Curve Life(float start, float end)
    {
        var c = new Curve { MaxValue = Mathf.Max(2f, Mathf.Max(start, end)) };
        c.AddPoint(new Vector2(0f, start));
        c.AddPoint(new Vector2(1f, end));
        return c;
    }

    /// <summary>Grows in, holds, shrinks out: for floating motes.</summary>
    public static Curve Swell()
    {
        var c = new Curve();
        c.AddPoint(new Vector2(0f, 0.2f));
        c.AddPoint(new Vector2(0.25f, 1f));
        c.AddPoint(new Vector2(0.8f, 0.9f));
        c.AddPoint(new Vector2(1f, 0f));
        return c;
    }

    /// <summary>Unshaded additive material that takes the particle colour: flames, sparks, motes.</summary>
    public static StandardMaterial3D Glow() => new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        BlendMode = BaseMaterial3D.BlendModeEnum.Add,
        VertexColorUseAsAlbedo = true,
    };

    /// <summary>Lit, alpha-blended material that takes the particle colour: dust, leaves, smoke.</summary>
    public static StandardMaterial3D Soft(bool doubleSided = false) => new()
    {
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        VertexColorUseAsAlbedo = true,
        Roughness = 1f,
        CullMode = doubleSided ? BaseMaterial3D.CullModeEnum.Disabled : BaseMaterial3D.CullModeEnum.Back,
    };

    /// <summary>How much brighter a light or glow reads at night: 1 by day up to <paramref name="max"/> at night.</summary>
    public static float NightBoost(float max = 1.5f) => Mathf.Lerp(1f, max, DayCycle.Darkness);

    /// <summary>
    /// Expanding flat ring, a small flash ball and a light pop, freed after half a second.
    /// Used when an effect appears, so fire, omen and clash all "arrive" the same way.
    /// </summary>
    public static void Pop(Node3D parent, Vector3 localPos, Color color, float scale = 1f)
    {
        if (parent == null || !parent.IsInsideTree()) return;
        var root = new Node3D { Name = "Pop", Position = localPos };
        root.SetMeta("fx", true);
        parent.AddChild(root);

        bool snow = WeatherFx.Current == Weather.Snow;
        var ringMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = snow ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(color, snow ? 0.88f : 0.85f),
        };
        var ring = new MeshInstance3D
        {
            Name = "PopRing",
            Mesh = new TorusMesh { InnerRadius = 0.06f, OuterRadius = 0.085f, Rings = 16, RingSegments = 4, Material = ringMat },
            Scale = new Vector3(0.3f * scale, 0.2f, 0.3f * scale),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(ring);

        var ballMat = (StandardMaterial3D)ringMat.Duplicate();
        var ball = new MeshInstance3D
        {
            Name = "PopBall",
            Mesh = new SphereMesh { Radius = 0.06f, Height = 0.12f, RadialSegments = 8, Rings = 4, Material = ballMat },
            Scale = Vector3.One * 0.4f * scale,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(ball);

        var light = new OmniLight3D { Name = "PopLight", LightColor = color, LightEnergy = 2.5f * NightBoost(), OmniRange = 1.4f * scale, ShadowEnabled = false };
        root.AddChild(light);

        var t = root.CreateTween().SetParallel();
        t.TweenProperty(ring, "scale", new Vector3(2.6f * scale, 0.2f, 2.6f * scale), 0.45).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        t.TweenProperty(ringMat, "albedo_color:a", 0f, 0.45);
        t.TweenProperty(ball, "scale", Vector3.One * 1.6f * scale, 0.25);
        t.TweenProperty(ballMat, "albedo_color:a", 0f, 0.25);
        t.TweenProperty(light, "light_energy", 0f, 0.35);
        t.Chain().TweenCallback(Callable.From(root.QueueFree));
    }
}
