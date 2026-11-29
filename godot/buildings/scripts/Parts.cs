using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Primitive part helpers shared by buildings, scenery and units.
/// Every part is a MeshInstance3D with a primitive mesh and a shared Palette material.
///
/// Node tags (all survive Node.Duplicate, which the exporters rely on):
///   meta "fx"        never exported (particles, snow caps, puddles, markers)
///   meta "grow"      how a snow cap / puddle scales in: "xy", "xyz", "y" or "xz"
///   group "snow_cap" / "puddle" / "smoke"  looked up by WeatherFx
/// </summary>
public static class Parts
{
    public const string SnowGroup = "snow_cap";
    public const string PuddleGroup = "puddle";
    public const string SmokeGroup = "smoke";

    // ---------------------------------------------------------------- primitives

    public static Node3D Group(Node3D parent, string name, Vector3 pos = default, Vector3 rotDeg = default)
    {
        var n = new Node3D { Name = name, Position = pos, RotationDegrees = rotDeg };
        parent.AddChild(n);
        return n;
    }

    public static MeshInstance3D Part(Node3D parent, string name, PrimitiveMesh mesh, string mat, Vector3 pos, Vector3 rotDeg)
    {
        mesh.Material = Palette.Get(mat);
        var mi = new MeshInstance3D { Name = name, Mesh = mesh, Position = pos, RotationDegrees = rotDeg };
        parent.AddChild(mi);
        return mi;
    }

    public static MeshInstance3D Box(Node3D p, string name, Vector3 size, Vector3 pos, string mat, Vector3 rotDeg = default) =>
        Part(p, name, new BoxMesh { Size = size }, mat, pos, rotDeg);

    /// <summary>Triangular prism: triangle in the XY plane, ridge along Z.</summary>
    public static MeshInstance3D Prism(Node3D p, string name, Vector3 size, Vector3 pos, string mat, Vector3 rotDeg = default) =>
        Part(p, name, new PrismMesh { Size = size }, mat, pos, rotDeg);

    /// <summary>Cylinder along Y. Top radius 0 makes a cone.</summary>
    public static MeshInstance3D Cyl(Node3D p, string name, float top, float bottom, float height, Vector3 pos, string mat, int segments, Vector3 rotDeg = default) =>
        Part(p, name, new CylinderMesh { TopRadius = top, BottomRadius = bottom, Height = height, RadialSegments = segments, Rings = 1 }, mat, pos, rotDeg);

    public static MeshInstance3D Sphere(Node3D p, string name, float radius, Vector3 pos, string mat) =>
        Part(p, name, new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = 7, Rings = 4 }, mat, pos, default);

    /// <summary>Very low-poly lump (5 x 3 sphere) squashed by <paramref name="scale"/>: rocks, rubble, sawdust.</summary>
    public static MeshInstance3D Lump(Node3D p, string name, float radius, Vector3 pos, Vector3 scale, string mat, float yawDeg = 0f)
    {
        var mi = Part(p, name, new SphereMesh { Radius = radius, Height = radius * 2f, RadialSegments = 5, Rings = 3 }, mat, pos, new Vector3(0f, yawDeg, 0f));
        mi.Scale = scale;
        return mi;
    }

    /// <summary>Ring lying flat on the XZ plane.</summary>
    public static MeshInstance3D Ring(Node3D p, string name, float inner, float outer, Vector3 pos, string mat, int segments = 12) =>
        Part(p, name, new TorusMesh { InnerRadius = inner, OuterRadius = outer, Rings = segments, RingSegments = 4 }, mat, pos, default);

    // ---------------------------------------------------------------- roof helpers

    /// <summary>
    /// Thin slab lying on one slope of a Prism of <paramref name="prism"/> size, placed in the prism's own
    /// frame (a Group at the prism's position and rotation). <paramref name="side"/> is +1 / -1 (the +X / -X slope),
    /// <paramref name="f"/> is 0 at the eave and 1 at the ridge, <paramref name="along"/> moves along the ridge (Z).
    /// </summary>
    public static MeshInstance3D SlopePatch(Node3D frame, string name, Vector3 prism, int side, float f, float along,
        Vector2 size, string mat, float lift = 0.006f)
    {
        float w = prism.X, h = prism.Y;
        float theta = Mathf.Atan2(h, w / 2f);
        var normal = new Vector3(side * h, w / 2f, 0f).Normalized();
        var pos = new Vector3(side * (w / 2f) * (1f - f), -h / 2f + h * f, along) + normal * lift;
        return Box(frame, name, new Vector3(size.X, 0.012f, size.Y), pos, mat, new Vector3(0f, 0f, Mathf.RadToDeg(-side * theta)));
    }

    // ---------------------------------------------------------------- weather props (never exported)

    /// <summary>Snow cap on a Prism roof (in the prism's frame). Shares the roof slope and grows down from the ridge.</summary>
    public static Node3D SnowPrism(Node3D frame, string name, Vector3 prism, float cover = 0.74f)
    {
        var apex = Group(frame, name, new Vector3(0f, prism.Y / 2f + 0.022f, 0f));
        float k = cover * 1.06f;
        Prism(apex, "Cap", new Vector3(prism.X * k, prism.Y * k, prism.Z + 0.03f), new Vector3(0f, -prism.Y * k / 2f, 0f), "snow");
        return MarkWeather(apex, SnowGroup, "xy");
    }

    /// <summary>Snow cap on a cone whose tip is at <paramref name="tip"/>. Grows out from the tip.</summary>
    public static Node3D SnowCone(Node3D parent, string name, Vector3 tip, float radius, float height, float cover = 0.68f)
    {
        var apex = Group(parent, name, tip + new Vector3(0f, 0.015f, 0f));
        float k = cover * 1.1f;
        Cyl(apex, "Cap", 0f, radius * k, height * k, new Vector3(0f, -height * k / 2f, 0f), "snow", 8);
        return MarkWeather(apex, SnowGroup, "xyz");
    }

    /// <summary>Flat snow layer whose underside sits at <paramref name="top"/>. Grows upward.</summary>
    public static Node3D SnowSlab(Node3D parent, string name, Vector3 top, Vector2 sizeXZ, float thickness = 0.046f, Vector3 rotDeg = default)
    {
        var root = Group(parent, name, top, rotDeg);
        Box(root, "Layer", new Vector3(sizeXZ.X, thickness, sizeXZ.Y), new Vector3(0f, thickness / 2f, 0f), "snow");
        return MarkWeather(root, SnowGroup, "y");
    }

    /// <summary>Snow dome on a round tree crown or a boulder.</summary>
    public static Node3D SnowDome(Node3D parent, string name, Vector3 top, float radius)
    {
        var root = Group(parent, name, top);
        Lump(root, "Dome", radius, new Vector3(0f, -radius * 0.22f, 0f), new Vector3(1f, 0.58f, 1f), "snow");
        return MarkWeather(root, SnowGroup, "xyz");
    }

    /// <summary>Glossy puddle on the ground (at.Y = surface height), only shown in rain.</summary>
    public static Node3D Puddle(Node3D parent, string name, Vector3 at, float rx, float rz, float yawDeg = 0f)
    {
        var root = Group(parent, name, new Vector3(at.X, at.Y + 0.004f, at.Z), new Vector3(0f, yawDeg, 0f));
        var mi = Cyl(root, "Water", rx, rx, 0.004f, Vector3.Zero, "puddle", 9);
        mi.Scale = new Vector3(1f, 1f, rz / rx);
        mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        return MarkWeather(root, PuddleGroup, "xz");
    }

    /// <summary>Soft rising smoke puff stream (chimneys, fires).</summary>
    public static CpuParticles3D Smoke(Node3D parent, string name, Vector3 pos, Color color, float size = 1f, int amount = 18)
    {
        var mat = new StandardMaterial3D
        {
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            Roughness = 1f,
        };
        var mesh = new SphereMesh { Radius = 0.062f, Height = 0.124f, RadialSegments = 6, Rings = 3, Material = mat };

        var scale = new Curve();
        scale.AddPoint(new Vector2(0f, 0.35f));
        scale.AddPoint(new Vector2(1f, 1.05f));

        var ramp = new Gradient
        {
            Offsets = new[] { 0f, 0.15f, 1f },
            Colors = new[] { new Color(color, 0f), new Color(color, 0.72f), new Color(color, 0f) },
        };

        var p = new CpuParticles3D
        {
            Name = name,
            Position = pos,
            Amount = amount,
            Lifetime = 3.2,
            Preprocess = 3.2,
            Mesh = mesh,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.024f,
            Direction = Vector3.Up,
            Spread = 12f,
            Gravity = new Vector3(0.14f, 0.08f, 0.05f),
            InitialVelocityMin = 0.18f,
            InitialVelocityMax = 0.28f,
            ScaleAmountMin = 1.25f * size,
            ScaleAmountMax = 1.75f * size,
            ScaleAmountCurve = scale,
            ColorRamp = ramp,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        p.SetMeta("fx", true);
        p.AddToGroup(SmokeGroup);
        parent.AddChild(p);
        return p;
    }

    /// <summary>Round snow / ice disc whose underside sits at <paramref name="top"/> (well water). Grows upward.</summary>
    public static Node3D SnowDisc(Node3D parent, string name, Vector3 top, float radius, float thickness = 0.012f)
    {
        var root = Group(parent, name, top);
        Cyl(root, "Disc", radius, radius, thickness, new Vector3(0f, thickness / 2f, 0f), "snow", 10);
        return MarkWeather(root, SnowGroup, "y");
    }

    /// <summary>
    /// A small point light that Ambient fades with the time of day (faint by day, <paramref name="energy"/> at night)
    /// and flickers: torches, lanterns. Tagged "fx", so it is never exported.
    /// </summary>
    public static OmniLight3D NightLight(Node3D parent, string name, Vector3 pos, Color color, float energy, float range)
    {
        var l = new OmniLight3D { Name = name, Position = pos, LightColor = color, LightEnergy = 0f, OmniRange = range, ShadowEnabled = false };
        l.SetMeta("fx", true);
        l.SetMeta("night_light", energy);
        parent.AddChild(l);
        return l;
    }

    /// <summary>Tags a node as a weather prop: hidden and collapsed until WeatherFx grows it in.</summary>
    private static Node3D MarkWeather(Node3D n, string group, string grow)
    {
        n.SetMeta("fx", true);
        n.SetMeta("grow", grow);
        n.AddToGroup(group);
        n.Visible = false;
        n.Scale = HiddenScale(grow);
        return n;
    }

    public static Vector3 HiddenScale(string grow) => grow switch
    {
        "xy" => new Vector3(0.02f, 0.02f, 1f),
        "y" => new Vector3(1f, 0.02f, 1f),
        "xz" => new Vector3(0.02f, 1f, 0.02f),
        _ => Vector3.One * 0.02f,
    };

    // ---------------------------------------------------------------- animation tags (read by Ambient)

    /// <summary>Continuous spin about a local axis (radians per second).</summary>
    public static T Spin<T>(T n, Vector3 axis, float speed, bool stopWhenDamaged = true) where T : Node3D
    {
        n.SetMeta("anim", "spin");
        n.SetMeta("axis", axis);
        n.SetMeta("speed", speed);
        n.SetMeta("stop_damaged", stopWhenDamaged);
        return n;
    }

    /// <summary>
    /// Generic motion: "flutter" (yaw), "slide" (position along axis), "flicker" (scale), "vane" (slow yaw),
    /// "sway" (swing about axis, amp in degrees), "ripple" (expanding XZ ring; speed = rings per second, phase 0..1).
    /// </summary>
    public static T Wave<T>(T n, string kind, float amp, float speed, float phase = 0f, Vector3 axis = default, bool stopWhenDamaged = false) where T : Node3D
    {
        n.SetMeta("anim", kind);
        n.SetMeta("amp", amp);
        n.SetMeta("speed", speed);
        n.SetMeta("phase", phase);
        n.SetMeta("axis", axis == default ? Vector3.Right : axis);
        n.SetMeta("stop_damaged", stopWhenDamaged);
        return n;
    }
}
