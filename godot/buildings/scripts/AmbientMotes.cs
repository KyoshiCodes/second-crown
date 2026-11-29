using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Soft ambient effect, toggled with L:
///   fireflies  blinking yellow-green motes drifting low over the board; fade in at dusk, full at night
///   leaves     a few green / gold / rust leaves drifting down and tumbling; by day only
/// Clear weather: both. Rain: a few fireflies, leaves knocked down faster. Snow: neither.
/// Fades in and out (never pops). Tagged "fx", never exported.
/// </summary>
public partial class AmbientMotes : Node3D
{
    public bool Enabled { get; set; } = true;

    private CpuParticles3D _fireflies, _leaves;
    private StandardMaterial3D _flyMat, _leafMat;
    private float _flyK, _leafK;

    public override void _Ready()
    {
        SetMeta("fx", true);

        _flyMat = FxStyle.Glow();
        _fireflies = new CpuParticles3D
        {
            Name = "Fireflies",
            Position = new Vector3(0f, 0.3f, 0f),
            Amount = 46,
            Lifetime = 5.0,
            Preprocess = 5.0,
            Mesh = new SphereMesh { Radius = 0.011f, Height = 0.022f, RadialSegments = 6, Rings = 3, Material = _flyMat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(2.9f, 0.2f, 2.9f),
            Direction = Vector3.Up,
            Spread = 180f,
            Gravity = new Vector3(0f, 0.008f, 0f),
            InitialVelocityMin = 0.03f,
            InitialVelocityMax = 0.1f,
            TangentialAccelMin = -0.03f,
            TangentialAccelMax = 0.03f,
            ScaleAmountMin = 0.7f,
            ScaleAmountMax = 1.3f,
            // Each firefly blinks twice over its life.
            ColorRamp = new Gradient
            {
                Offsets = new[] { 0f, 0.12f, 0.28f, 0.45f, 0.62f, 0.8f, 1f },
                Colors = new[]
                {
                    new Color(0.85f, 1f, 0.45f, 0f), new Color(0.9f, 1f, 0.5f, 1f), new Color(0.85f, 1f, 0.45f, 0.1f),
                    new Color(0.85f, 1f, 0.45f, 0.05f), new Color(0.95f, 1f, 0.55f, 1f), new Color(0.85f, 1f, 0.45f, 0.15f),
                    new Color(0.85f, 1f, 0.45f, 0f),
                },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_fireflies);

        _leafMat = FxStyle.Soft(doubleSided: true);
        _leaves = new CpuParticles3D
        {
            Name = "Leaves",
            Position = new Vector3(0f, 1.9f, 0f),
            Amount = 34,
            Lifetime = 7.0,
            Preprocess = 7.0,
            Mesh = new BoxMesh { Size = new Vector3(0.032f, 0.003f, 0.022f), Material = _leafMat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(3f, 0.15f, 3f),
            Direction = Vector3.Down,
            Spread = 35f,
            Gravity = new Vector3(0.1f, -0.05f, 0.04f),
            InitialVelocityMin = 0.05f,
            InitialVelocityMax = 0.1f,
            TangentialAccelMin = -0.06f,
            TangentialAccelMax = 0.06f,
            AngularVelocityMin = -160f,
            AngularVelocityMax = 160f,
            ParticleFlagRotateY = true,
            ScaleAmountMin = 0.8f,
            ScaleAmountMax = 1.3f,
            ColorRamp = FxStyle.SoftRamp(Colors.White),
            ColorInitialRamp = new Gradient
            {
                Offsets = new[] { 0f, 0.4f, 0.75f, 1f },
                Colors = new[] { new Color(0.42f, 0.58f, 0.24f), new Color(0.80f, 0.66f, 0.24f), new Color(0.74f, 0.36f, 0.16f), new Color(0.56f, 0.28f, 0.14f) },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_leaves);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        var w = WeatherFx.Current;
        float d = DayCycle.Darkness;
        float on = Enabled ? 1f : 0f;

        float flyTarget = on * Mathf.SmoothStep(0.3f, 0.8f, d) * w switch { Weather.Rain => 0.3f, Weather.Snow => 0f, _ => 1f };
        float leafTarget = on * (1f - Mathf.SmoothStep(0.45f, 0.85f, d)) * w switch { Weather.Rain => 0.6f, Weather.Snow => 0f, _ => 1f };
        _flyK = Mathf.MoveToward(_flyK, flyTarget, dt * 0.6f);
        _leafK = Mathf.MoveToward(_leafK, leafTarget, dt * 0.6f);

        // Vertex colour × albedo: the albedo alpha fades the whole swarm.
        _flyMat.AlbedoColor = new Color(1f, 1f, 1f, _flyK);
        _fireflies.Emitting = _flyK > 0.01f;
        _leafMat.AlbedoColor = new Color(1f, 1f, 1f, _leafK);
        _leaves.Emitting = _leafK > 0.01f;

        float wind = WeatherFx.Wind;
        _leaves.Gravity = w == Weather.Rain ? new Vector3(0.2f, -0.22f, 0.07f) : new Vector3(0.1f * wind, -0.05f, 0.04f * wind);
    }
}
