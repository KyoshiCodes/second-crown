using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// An omen: a slowly turning glowing crystal with a tilted halo, a pulsing ring on the ground,
/// rising motes and a soft violet light. Clear: full glow. Rain: dimmer (65%), motes drift down.
/// Snow: faint (35%), fewer, smaller motes.
/// </summary>
public partial class OmenEvent : WorldEvent
{
    /// <summary>Height of the crystal above the ground under it (the ground ring sits at -Height).</summary>
    public float Height { get; set; } = 0.6f;

    private static readonly Color Glow = new(0.72f, 0.58f, 1f);
    private Node3D _crystalPivot, _halo;
    private StandardMaterial3D _crystalMat, _haloMat, _ringMat;
    private MeshInstance3D _ring;
    private CpuParticles3D _motes;
    private OmniLight3D _light;

    protected override float WeatherStrength(Weather w) => w switch { Weather.Snow => 0.35f, Weather.Rain => 0.65f, _ => 1f };

    protected override void Build()
    {
        _crystalMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.85f, 0.78f, 1f, 0.85f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = Glow,
            Roughness = 0.2f,
        };
        _crystalPivot = new Node3D { Name = "Crystal" };
        AddChild(_crystalPivot);
        // A 4-sided sphere with 2 rings is an octahedron: a low-poly gem.
        _crystalPivot.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.06f, Height = 0.2f, RadialSegments = 4, Rings = 2, Material = _crystalMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _haloMat = GlowMaterial();
        _haloMat.VertexColorUseAsAlbedo = false;
        _haloMat.AlbedoColor = new Color(Glow, 0.7f);
        _halo = new Node3D { Name = "Halo", RotationDegrees = new Vector3(70f, 0f, 0f) };
        AddChild(_halo);
        _halo.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.12f, OuterRadius = 0.135f, Rings = 16, RingSegments = 4, Material = _haloMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _ringMat = GlowMaterial();
        _ringMat.VertexColorUseAsAlbedo = false;
        _ringMat.AlbedoColor = new Color(Glow, 0.5f);
        _ring = new MeshInstance3D
        {
            Name = "GroundRing",
            Mesh = new TorusMesh { InnerRadius = 0.26f, OuterRadius = 0.3f, Rings = 20, RingSegments = 3, Material = _ringMat },
            Position = new Vector3(0f, -Height + 0.015f, 0f),
            Scale = new Vector3(1f, 0.15f, 1f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_ring);

        _motes = new CpuParticles3D
        {
            Name = "Motes",
            Amount = 26,
            Lifetime = 2.4,
            Preprocess = 2.4,
            Mesh = new BoxMesh { Size = Vector3.One * 0.016f, Material = GlowMaterial() },
            Position = new Vector3(0f, -Height + 0.05f, 0f),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring,
            EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = 0.28f,
            EmissionRingInnerRadius = 0.05f,
            EmissionRingHeight = 0.02f,
            Direction = Vector3.Up,
            Spread = 10f,
            Gravity = new Vector3(0f, 0.05f, 0f),
            InitialVelocityMin = 0.12f,
            InitialVelocityMax = 0.26f,
            ColorRamp = new Gradient
            {
                Offsets = new[] { 0f, 0.3f, 1f },
                Colors = new[] { new Color(Glow, 0f), new Color(0.9f, 0.85f, 1f, 0.9f), new Color(Glow, 0f) },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_motes);

        _light = new OmniLight3D
        {
            Name = "OmenLight",
            LightColor = Glow,
            OmniRange = 1.2f,
            LightEnergy = 0f,
            ShadowEnabled = false,
        };
        AddChild(_light);
        Scale = Vector3.One;
    }

    protected override void UpdateFx(float dt)
    {
        float k = K;
        float pulse = 0.8f + 0.2f * Mathf.Sin(Time * 2.6f);
        var w = WeatherFx.Current;

        _crystalPivot.Position = new Vector3(0f, 0.03f * Mathf.Sin(Time * 1.4f), 0f);
        _crystalPivot.Rotation = new Vector3(0f, Time * 0.9f, 0f);
        _crystalPivot.Scale = Vector3.One * Mathf.Clamp(k * 1.6f, 0f, 1f);
        _halo.Rotation = new Vector3(Mathf.DegToRad(70f), Time * -0.6f, 0f);
        _halo.Scale = Vector3.One * (0.6f + 0.4f * k);

        _crystalMat.EmissionEnergyMultiplier = 2.4f * k * pulse;
        _crystalMat.AlbedoColor = new Color(0.85f, 0.78f, 1f, 0.85f * Mathf.Clamp(k * 2f, 0f, 1f));
        _haloMat.AlbedoColor = new Color(Glow, 0.7f * k * pulse);
        _ringMat.AlbedoColor = new Color(Glow, 0.55f * k * (0.6f + 0.4f * Mathf.Sin(Time * 3.4f)));

        _motes.ScaleAmountMin = 0.6f * k;
        _motes.ScaleAmountMax = 1.2f * k;
        _motes.Emitting = k > 0.02f;
        _motes.Gravity = w == Weather.Rain ? new Vector3(0f, -0.12f, 0f) : new Vector3(0f, 0.05f, 0f);

        _light.LightEnergy = 0.9f * k * pulse;
    }
}
