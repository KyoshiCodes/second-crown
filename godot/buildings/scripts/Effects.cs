using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Short combat effects. Nothing here is exported (all nodes are tagged "fx" and free themselves).
///   Clash      sparks + a white-hot flash + a light pop + a dust kick at a weapon point
///   Projectile arrow / javelin / stone flying an arc to the ground, with an impact puff at the end
/// The kicked-up dust follows the weather: brown dust when clear, water splashes in rain, snow puffs in snow.
/// </summary>
public static class Effects
{
    /// <summary>Parent for all effect nodes (set by Main).</summary>
    public static Node3D Root { get; set; }

    /// <summary>Board half-size: projectiles land inside it.</summary>
    private const float BoardEdge = 2.9f;

    private static readonly RandomNumberGenerator Rng = new() { Seed = 11 };

    /// <summary>Called by a unit when its attack clip reaches the strike frame.</summary>
    public static void Strike(Unit u)
    {
        if (Root == null || !GodotObject.IsInstanceValid(u) || !u.IsInsideTree()) return;
        var at = (u.StrikeNode ?? u).GlobalPosition;
        if (u.Strike == StrikeKind.Melee)
            Clash(at, u.ClashScale);
        else
            Launch(u, at);
    }

    // ---------------------------------------------------------------- clash

    /// <summary>Spark burst, flash and dust at <paramref name="pos"/>. Also callable on its own.</summary>
    public static void Clash(Vector3 pos, float scale = 1f, bool sparks = true)
    {
        var root = NewRoot("Clash", pos, 1.6);
        if (sparks)
        {
            root.AddChild(Burst("Sparks", amount: 16, lifetime: 0.45, size: new Vector3(0.008f, 0.008f, 0.04f) * scale,
                ramp: new[] { new Color(1f, 1f, 0.85f, 1f), new Color(1f, 0.72f, 0.25f, 1f), new Color(0.9f, 0.3f, 0.1f, 0f) },
                velocity: (0.7f * scale, 1.5f * scale), spread: 70f, gravity: new Vector3(0f, -4.5f, 0f), alignToVelocity: true, glow: true));
            Flash(root, scale);
        }
        Dust(root, 0.6f * scale, 10);
    }

    /// <summary>A short light pop and an expanding, fading white-hot ball.</summary>
    private static void Flash(Node3D root, float scale)
    {
        var light = new OmniLight3D
        {
            Name = "Flash",
            LightColor = new Color(1f, 0.82f, 0.55f),
            LightEnergy = 3.2f,
            OmniRange = 0.9f * scale,
            ShadowEnabled = false,
        };
        root.AddChild(light);
        root.CreateTween().TweenProperty(light, "light_energy", 0f, 0.28);

        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(1f, 0.92f, 0.7f, 0.9f),
        };
        var ball = new MeshInstance3D
        {
            Name = "FlashBall",
            Mesh = new SphereMesh { Radius = 0.05f, Height = 0.1f, RadialSegments = 8, Rings = 4, Material = mat },
            Scale = Vector3.One * 0.3f * scale,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(ball);
        var t = root.CreateTween().SetParallel();
        t.TweenProperty(ball, "scale", Vector3.One * 1.5f * scale, 0.18);
        t.TweenProperty(mat, "albedo_color:a", 0f, 0.18);
    }

    /// <summary>Kicked-up ground: dust when clear, splashes in rain, snow puffs in snow.</summary>
    private static void Dust(Node3D root, float scale, int amount)
    {
        var w = WeatherFx.Current;
        Color c = w switch
        {
            Weather.Rain => new Color(0.66f, 0.78f, 0.92f),
            Weather.Snow => new Color(0.96f, 0.97f, 1f),
            _ => new Color(0.64f, 0.54f, 0.40f),
        };
        // Rain: smaller, faster, falls back quickly. Snow: big soft puffs.
        float size = w switch { Weather.Rain => 0.022f, Weather.Snow => 0.05f, _ => 0.04f } * scale;
        var gravity = w == Weather.Rain ? new Vector3(0f, -3.2f, 0f) : new Vector3(0f, -0.25f, 0f);
        var vel = w == Weather.Rain ? (0.5f * scale, 0.9f * scale) : (0.15f * scale, 0.35f * scale);
        var dust = Burst("Dust", amount, lifetime: w == Weather.Rain ? 0.5 : 0.9, size: Vector3.One * size,
            ramp: new[] { new Color(c, 0.75f), new Color(c, 0.5f), new Color(c, 0f) },
            velocity: vel, spread: 80f, gravity: gravity, alignToVelocity: false, glow: false, sphere: true);
        dust.Position = new Vector3(0f, -root.GlobalPosition.Y + 0.02f, 0f); // at ground level under the hit
        dust.EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring;
        dust.EmissionRingAxis = Vector3.Up;
        dust.EmissionRingRadius = 0.06f * scale;
        dust.EmissionRingInnerRadius = 0.02f * scale;
        dust.EmissionRingHeight = 0.01f;
        dust.Direction = Vector3.Up;
        root.AddChild(dust);
    }

    // ---------------------------------------------------------------- projectiles

    private static void Launch(Unit u, Vector3 start)
    {
        var fwd = u.GlobalBasis.Z;
        fwd.Y = 0f;
        fwd = fwd.Normalized();
        var target = start + fwd * u.Range;
        target = new Vector3(Mathf.Clamp(target.X, -BoardEdge, BoardEdge), 0.01f, Mathf.Clamp(target.Z, -BoardEdge, BoardEdge));

        var (mesh, time, arc) = u.Strike switch
        {
            StrikeKind.Stone => (StoneMesh(), 1.1, 0.75f),
            StrikeKind.Javelin => (ShaftMesh(0.3f, 0.0045f), 0.7, 0.32f),
            _ => (ShaftMesh(0.14f, 0.003f), 0.5, 0.18f),
        };
        var kind = u.Strike;
        var root = NewRoot("Projectile", start, time + 2.0);
        root.AddChild(mesh);

        float spin = 0f;
        var tween = root.CreateTween();
        tween.TweenMethod(Callable.From<float>(t =>
        {
            var p = Arc(start, target, arc, t);
            var next = Arc(start, target, arc, Mathf.Min(1f, t + 0.02f));
            mesh.GlobalPosition = p;
            if (kind == StrikeKind.Stone)
            {
                spin += 0.25f;
                mesh.Rotation = new Vector3(spin, spin * 0.6f, 0f);
            }
            else if ((next - p).LengthSquared() > 1e-8f)
                mesh.LookAt(p + (next - p), Vector3.Up);
        }), 0f, 1f, time);
        tween.TweenCallback(Callable.From(() =>
        {
            if (kind == StrikeKind.Stone)
            {
                Clash(target, 1.3f, sparks: false);
                var stoneDust = NewRoot("Impact", target, 1.6);
                Dust(stoneDust, 1.4f, 16);
                stoneDust.AddChild(Burst("Chips", 10, 0.7, Vector3.One * 0.02f,
                    new[] { new Color(0.5f, 0.5f, 0.52f, 1f), new Color(0.45f, 0.45f, 0.47f, 1f), new Color(0.4f, 0.4f, 0.42f, 0f) },
                    (0.6f, 1.1f), 60f, new Vector3(0f, -4f, 0f), false, false));
                mesh.QueueFree();
            }
            else
            {
                // Arrows and javelins stick in the ground for a moment
                var puff = NewRoot("Impact", target, 1.2);
                Dust(puff, 0.5f, 6);
            }
        }));
    }

    private static Vector3 Arc(Vector3 a, Vector3 b, float height, float t) =>
        a.Lerp(b, t) + Vector3.Up * (height * 4f * t * (1f - t));

    /// <summary>Shaft and tip lying along -Z, so LookAt points it down the flight path.</summary>
    private static Node3D ShaftMesh(float length, float radius)
    {
        var shaft = new MeshInstance3D
        {
            Name = "Shaft",
            Mesh = new CylinderMesh { TopRadius = radius, BottomRadius = radius, Height = length, RadialSegments = 4, Rings = 1, Material = Palette.Get("shaft") },
            RotationDegrees = new Vector3(90f, 0f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.On,
        };
        var holder = new Node3D { Name = "Missile" };
        holder.AddChild(shaft);
        holder.AddChild(new MeshInstance3D
        {
            Name = "Tip",
            Mesh = new CylinderMesh { TopRadius = 0f, BottomRadius = radius * 2.2f, Height = length * 0.14f, RadialSegments = 4, Rings = 1, Material = Palette.Get("steel") },
            Position = new Vector3(0f, 0f, -length * 0.55f),
            RotationDegrees = new Vector3(-90f, 0f, 0f),
        });
        return holder;
    }

    private static Node3D StoneMesh() => new MeshInstance3D
    {
        Name = "Stone",
        Mesh = new SphereMesh { Radius = 0.032f, Height = 0.058f, RadialSegments = 5, Rings = 3, Material = Palette.Get("quarry_rock") },
    };

    // ---------------------------------------------------------------- helpers

    private static Node3D NewRoot(string name, Vector3 pos, double life)
    {
        var root = new Node3D { Name = name };
        root.SetMeta("fx", true);
        Root.AddChild(root);
        root.GlobalPosition = pos;
        root.GetTree().CreateTimer(life).Timeout += () =>
        {
            if (GodotObject.IsInstanceValid(root)) root.QueueFree();
        };
        return root;
    }

    /// <summary>One-shot particle burst with a colour ramp. Glowing bursts are unshaded and additive.</summary>
    private static CpuParticles3D Burst(string name, int amount, double lifetime, Vector3 size, Color[] ramp,
        (float min, float max) velocity, float spread, Vector3 gravity, bool alignToVelocity, bool glow, bool sphere = false)
    {
        var mat = new StandardMaterial3D
        {
            ShadingMode = glow ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = glow ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix,
            VertexColorUseAsAlbedo = true,
            Roughness = 1f,
        };
        PrimitiveMesh mesh = sphere
            ? new SphereMesh { Radius = size.X, Height = size.X * 2f, RadialSegments = 6, Rings = 3, Material = mat }
            : new BoxMesh { Size = size, Material = mat };

        var curve = new Curve();
        curve.AddPoint(new Vector2(0f, 1f));
        curve.AddPoint(new Vector2(1f, sphere ? 1.8f : 0.2f));
        curve.MaxValue = 2f;

        var p = new CpuParticles3D
        {
            Name = name,
            Amount = amount,
            Lifetime = lifetime,
            OneShot = true,
            Explosiveness = 0.95f,
            Randomness = 0.4f,
            Mesh = mesh,
            Direction = Vector3.Up,
            Spread = spread,
            Gravity = gravity,
            InitialVelocityMin = velocity.min,
            InitialVelocityMax = velocity.max,
            ScaleAmountCurve = curve,
            ColorRamp = new Gradient { Offsets = new[] { 0f, 0.4f, 1f }, Colors = ramp },
            ParticleFlagAlignY = alignToVelocity,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Emitting = true,
        };
        p.SetMeta("fx", true);
        return p;
    }
}
