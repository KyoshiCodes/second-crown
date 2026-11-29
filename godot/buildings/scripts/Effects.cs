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

    /// <summary>6x6 board bounds (Keep sits at 0, 0; board center is 1, 1): projectiles land inside it.</summary>
    private const float BoardMin = -4.85f;
    private const float BoardMax = 6.85f;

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
        var w = WeatherFx.Current;
        var root = NewRoot("Clash", pos, 1.6);
        if (sparks)
        {
            int count = w == Weather.Rain ? 14 : w == Weather.Snow ? 16 : 18;
            float speedScale = w == Weather.Rain ? 0.85f : 1f;
            // ParticleFlagAlignY aligns local +Y with velocity, so sparks are elongated along Y.
            root.AddChild(Burst("Sparks", amount: count, lifetime: w == Weather.Rain ? 0.38 : 0.48,
                size: new Vector3(0.012f, 0.075f, 0.012f) * scale * speedScale,
                ramp: SparkRamp(w),
                velocity: (0.8f * scale * speedScale, 1.75f * scale * speedScale), spread: 72f,
                gravity: new Vector3(0f, -4.5f, 0f), alignToVelocity: true, glow: w != Weather.Snow));
            Flash(root, scale, w);

            if (w == Weather.Rain)
                AddSteamHiss(root, 6, scale);
        }
        Dust(root, 0.75f * scale, 12);
    }

    /// <summary>Compact impact spark + shock ring when a skirmish blow lands (works cleanly in clear, rain, snow and night).</summary>
    public static void HitSpark(Vector3 pos, float scale = 0.72f)
    {
        var w = WeatherFx.Current;
        bool snow = w == Weather.Snow;
        var root = NewRoot("HitSpark", pos, 0.9);
        int count = w == Weather.Rain ? 7 : 9;
        float speedScale = w == Weather.Rain ? 0.85f : 1f;
        root.AddChild(Burst("Sparks", amount: count, lifetime: 0.34,
            size: new Vector3(0.011f, 0.068f, 0.011f) * scale,
            ramp: SparkRamp(w),
            velocity: (0.65f * scale * speedScale, 1.35f * scale * speedScale), spread: 64f,
            gravity: new Vector3(0f, -4.2f, 0f), alignToVelocity: true, glow: !snow));
        FxStyle.Pop(root, Vector3.Zero, snow ? new Color(1f, 0.66f, 0.20f) : FxStyle.HotAmber, 0.58f * scale);
        if (w == Weather.Rain)
            AddSteamHiss(root, 4, 0.75f * scale);
    }

    private static Color[] SparkRamp(Weather w) => w switch
    {
        Weather.Rain => new[] { new Color(1f, 0.96f, 0.78f, 1f), new Color(1f, 0.76f, 0.35f, 1f), new Color(0.75f, 0.45f, 0.25f, 0f) },
        Weather.Snow => new[] { new Color(1f, 0.90f, 0.45f, 1f), new Color(1f, 0.48f, 0.08f, 1f), new Color(0.8f, 0.18f, 0.04f, 0f) },
        _ => new[] { new Color(FxStyle.HotWhite, 1f), new Color(FxStyle.HotAmber, 1f), new Color(FxStyle.HotRed, 0f) }, // shared with fire / campfire
    };

    private static void AddSteamHiss(Node3D root, int amount, float scale) =>
        root.AddChild(Burst("SteamHiss", amount: amount, lifetime: 0.45, size: Vector3.One * 0.032f * scale,
            ramp: new[] { new Color(0.84f, 0.90f, 0.96f, 0.55f), new Color(0.80f, 0.86f, 0.94f, 0.28f), new Color(0.78f, 0.85f, 0.94f, 0f) },
            velocity: (0.25f * scale, 0.55f * scale), spread: 40f,
            gravity: new Vector3(0.18f, 0.55f, 0.06f), alignToVelocity: false, glow: false, sphere: true));

    /// <summary>A short light pop, expanding flash ball, and flat shock ring.</summary>
    private static void Flash(Node3D root, float scale, Weather weather)
    {
        bool snow = weather == Weather.Snow;
        Color flashCol = snow ? new Color(1f, 0.68f, 0.22f) : new Color(1f, 0.88f, 0.62f);

        var light = new OmniLight3D
        {
            Name = "Flash",
            LightColor = flashCol,
            LightEnergy = 4.0f * FxStyle.NightBoost(1.4f),
            OmniRange = 1.2f * scale,
            ShadowEnabled = false,
        };
        root.AddChild(light);
        root.CreateTween().TweenProperty(light, "light_energy", 0f, 0.30);

        var mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = snow ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(flashCol, snow ? 0.88f : 0.92f),
        };
        var ball = new MeshInstance3D
        {
            Name = "FlashBall",
            Mesh = new SphereMesh { Radius = 0.065f, Height = 0.13f, RadialSegments = 8, Rings = 4, Material = mat },
            Scale = Vector3.One * 0.35f * scale,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(ball);

        var ringMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = snow ? BaseMaterial3D.BlendModeEnum.Mix : BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(flashCol, 0.82f),
        };
        var ring = new MeshInstance3D
        {
            Name = "ShockRing",
            Mesh = new TorusMesh { InnerRadius = 0.04f, OuterRadius = 0.065f, Rings = 14, RingSegments = 4, Material = ringMat },
            Scale = new Vector3(0.35f * scale, 0.2f, 0.35f * scale),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        root.AddChild(ring);

        var t = root.CreateTween().SetParallel();
        t.TweenProperty(ball, "scale", Vector3.One * 1.85f * scale, 0.20);
        t.TweenProperty(mat, "albedo_color:a", 0f, 0.20);
        t.TweenProperty(ring, "scale", new Vector3(2.1f * scale, 0.2f, 2.1f * scale), 0.22);
        t.TweenProperty(ringMat, "albedo_color:a", 0f, 0.22);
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

    public static float FlightTime(StrikeKind kind, float dist) => kind switch
    {
        StrikeKind.Arrow => Mathf.Clamp(dist / 3.4f, 0.22f, 0.55f),
        StrikeKind.Javelin => Mathf.Clamp(dist / 2.2f, 0.28f, 0.75f),
        StrikeKind.Stone => 1.1f,
        _ => 0f,
    };

    private static void Launch(Unit u, Vector3 start)
    {
        var aim = u.AimTarget;
        bool aimHit = u.AimHit;
        u.AimTarget = null;
        u.AimHit = false;

        Vector3 target;
        if (aim is Vector3 a)
        {
            target = new Vector3(Mathf.Clamp(a.X, BoardMin, BoardMax), a.Y, Mathf.Clamp(a.Z, BoardMin, BoardMax));
        }
        else
        {
            var fwd = u.GlobalBasis.Z;
            fwd.Y = 0f;
            fwd = fwd.Normalized();
            target = start + fwd * u.Range;
            target = new Vector3(Mathf.Clamp(target.X, BoardMin, BoardMax), 0.01f, Mathf.Clamp(target.Z, BoardMin, BoardMax));
        }

        float dist = start.DistanceTo(target);
        float arcScale = aim.HasValue ? Mathf.Clamp(dist / Mathf.Max(u.Range, 0.5f), 0.35f, 1.0f) : 1f;
        var (mesh, arc) = u.Strike switch
        {
            StrikeKind.Stone => (StoneMesh(), 0.75f),
            StrikeKind.Javelin => (ShaftMesh(0.34f, 0.0065f, fletched: false), 0.32f * arcScale),
            _ => (ShaftMesh(0.16f, 0.0045f, fletched: true), 0.18f * arcScale),
        };
        double time = aim.HasValue
            ? FlightTime(u.Strike, dist)
            : u.Strike switch { StrikeKind.Stone => 1.1, StrikeKind.Javelin => 0.7, _ => 0.5 };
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
                Dust(stoneDust, 1.5f, 16);
                stoneDust.AddChild(Burst("Chips", 12, 0.75, Vector3.One * 0.025f,
                    new[] { new Color(0.5f, 0.5f, 0.52f, 1f), new Color(0.45f, 0.45f, 0.47f, 1f), new Color(0.4f, 0.4f, 0.42f, 0f) },
                    (0.6f, 1.2f), 60f, new Vector3(0f, -4f, 0f), false, false));

                var ringMat = new StandardMaterial3D
                {
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                    AlbedoColor = WeatherFx.Current == Weather.Snow ? new Color(0.85f, 0.90f, 0.96f, 0.7f) : new Color(0.64f, 0.54f, 0.40f, 0.7f),
                };
                var ring = new MeshInstance3D
                {
                    Name = "ImpactRing",
                    Mesh = new TorusMesh { InnerRadius = 0.08f, OuterRadius = 0.12f, Rings = 14, RingSegments = 4, Material = ringMat },
                    Position = new Vector3(0f, 0.015f, 0f),
                    Scale = new Vector3(0.4f, 0.2f, 0.4f),
                    CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
                };
                stoneDust.AddChild(ring);
                var rt = stoneDust.CreateTween().SetParallel();
                rt.TweenProperty(ring, "scale", new Vector3(2.4f, 0.2f, 2.4f), 0.35);
                rt.TweenProperty(ringMat, "albedo_color:a", 0f, 0.35);
                mesh.QueueFree();
            }
            else if (aimHit)
            {
                mesh.QueueFree();
            }
            else
            {
                // Arrows and javelins stick in the ground for a moment
                var puff = NewRoot("Impact", target, 1.2);
                Dust(puff, 0.55f, 7);
            }
        }));
    }

    private static Vector3 Arc(Vector3 a, Vector3 b, float height, float t) =>
        a.Lerp(b, t) + Vector3.Up * (height * 4f * t * (1f - t));

    /// <summary>Shaft and tip lying along -Z, so LookAt points it down the flight path.</summary>
    private static Node3D ShaftMesh(float length, float radius, bool fletched)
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
        if (fletched)
        {
            holder.AddChild(new MeshInstance3D
            {
                Name = "Fletch",
                Mesh = new BoxMesh { Size = new Vector3(radius * 3.2f, radius * 3.2f, length * 0.18f), Material = Palette.Get("flower") },
                Position = new Vector3(0f, 0f, length * 0.42f),
            });
        }
        return holder;
    }

    private static Node3D StoneMesh() => new MeshInstance3D
    {
        Name = "Stone",
        Mesh = new SphereMesh { Radius = 0.042f, Height = 0.076f, RadialSegments = 5, Rings = 3, Material = Palette.Get("quarry_rock") },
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
        var mat = glow ? FxStyle.Glow() : FxStyle.Soft();
        PrimitiveMesh mesh = sphere
            ? new SphereMesh { Radius = size.X, Height = size.X * 2f, RadialSegments = 6, Rings = 3, Material = mat }
            : new BoxMesh { Size = size, Material = mat };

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
            ScaleAmountCurve = sphere ? FxStyle.Life(1f, 1.8f) : FxStyle.Life(1f, 0.15f),
            ColorRamp = ramp.Length == 3 ? FxStyle.Ramp(ramp[0], ramp[1], ramp[2]) : new Gradient { Colors = ramp },
            ParticleFlagAlignY = alignToVelocity,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Emitting = true,
        };
        p.SetMeta("fx", true);
        return p;
    }
}
