using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// An omen: a slowly turning glowing crystal with a tilted halo, a pulsing ring on the ground,
/// rising motes and a soft violet light. Clear: full glow. Rain: dimmer (62%), motes drift down.
/// Snow: faint (28%), fewer, smaller motes. Time of day: dim in daylight, strongest at night (light, crystal,
/// aura, halos, beam and ground ring all scale with DayCycle.Darkness). Arrives with the shared FxStyle pop ring.
/// </summary>
public partial class OmenEvent : WorldEvent
{
    /// <summary>Height of the crystal above the ground under it (the ground ring sits at -Height).</summary>
    public float Height { get; set; } = 0.6f;
    /// <summary>Scales crystal/ring footprint (smaller over single units, full size over tiles).</summary>
    public float RadiusScale { get; set; } = 1f;

    private static readonly Color Glow = new(0.76f, 0.52f, 1f);
    private static readonly Color FrostGlow = new(0.76f, 0.80f, 0.96f);
    private Node3D _crystalPivot, _halo, _halo2;
    private StandardMaterial3D _crystalMat, _auraMat, _haloMat, _ringMat, _beamMat;
    private MeshInstance3D _ring, _beam;
    private CpuParticles3D _motes;
    private OmniLight3D _light;
    private float _spinPhase;

    protected override float WeatherStrength(Weather w) => w switch { Weather.Snow => 0.28f, Weather.Rain => 0.62f, _ => 1f };

    protected override void Build()
    {
        float rs = RadiusScale;

        _crystalMat = new StandardMaterial3D
        {
            AlbedoColor = new Color(0.88f, 0.78f, 1f, 0.9f),
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            EmissionEnabled = true,
            Emission = Glow,
            Roughness = 0.18f,
        };
        _auraMat = GlowMaterial();
        _auraMat.VertexColorUseAsAlbedo = false;
        _auraMat.AlbedoColor = new Color(Glow, 0.28f);

        _crystalPivot = new Node3D { Name = "Crystal" };
        AddChild(_crystalPivot);
        // A 4-sided sphere with 2 rings is an octahedron: a low-poly gem.
        _crystalPivot.AddChild(new MeshInstance3D
        {
            Mesh = new SphereMesh { Radius = 0.085f * rs, Height = 0.26f * rs, RadialSegments = 4, Rings = 2, Material = _crystalMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });
        _crystalPivot.AddChild(new MeshInstance3D
        {
            Name = "Aura",
            Mesh = new SphereMesh { Radius = 0.13f * rs, Height = 0.32f * rs, RadialSegments = 4, Rings = 2, Material = _auraMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _haloMat = GlowMaterial();
        _haloMat.VertexColorUseAsAlbedo = false;
        _haloMat.AlbedoColor = new Color(Glow, 0.82f);
        _halo = new Node3D { Name = "Halo", RotationDegrees = new Vector3(70f, 0f, 0f) };
        AddChild(_halo);
        _halo.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.15f * rs, OuterRadius = 0.175f * rs, Rings = 16, RingSegments = 4, Material = _haloMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _halo2 = new Node3D { Name = "Halo2", RotationDegrees = new Vector3(-55f, 35f, 0f) };
        AddChild(_halo2);
        _halo2.AddChild(new MeshInstance3D
        {
            Mesh = new TorusMesh { InnerRadius = 0.11f * rs, OuterRadius = 0.128f * rs, Rings = 14, RingSegments = 4, Material = _haloMat },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        });

        _ringMat = GlowMaterial();
        _ringMat.VertexColorUseAsAlbedo = false;
        _ringMat.AlbedoColor = new Color(Glow, 0.65f);
        _ring = new MeshInstance3D
        {
            Name = "GroundRing",
            Mesh = new TorusMesh { InnerRadius = 0.32f * rs, OuterRadius = 0.38f * rs, Rings = 20, RingSegments = 3, Material = _ringMat },
            Position = new Vector3(0f, -Height + 0.015f, 0f),
            Scale = new Vector3(1f, 0.15f, 1f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_ring);

        _beamMat = GlowMaterial();
        _beamMat.VertexColorUseAsAlbedo = false;
        _beamMat.AlbedoColor = new Color(Glow, 0.2f);
        _beam = new MeshInstance3D
        {
            Name = "Beam",
            Mesh = new CylinderMesh { TopRadius = 0.045f * rs, BottomRadius = 0.24f * rs, Height = Height, RadialSegments = 10, Rings = 1, Material = _beamMat },
            Position = new Vector3(0f, -Height * 0.5f + 0.02f, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_beam);

        _motes = new CpuParticles3D
        {
            Name = "Motes",
            Amount = 32,
            Lifetime = 2.4,
            Preprocess = 2.4,
            Mesh = new BoxMesh { Size = Vector3.One * 0.022f, Material = FxStyle.Glow() },
            ScaleAmountCurve = FxStyle.Swell(),
            Position = new Vector3(0f, -Height + 0.05f, 0f),
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Ring,
            EmissionRingAxis = Vector3.Up,
            EmissionRingRadius = 0.34f * rs,
            EmissionRingInnerRadius = 0.06f * rs,
            EmissionRingHeight = 0.02f,
            Direction = Vector3.Up,
            Spread = 12f,
            Gravity = new Vector3(0f, 0.06f, 0f),
            InitialVelocityMin = 0.15f,
            InitialVelocityMax = 0.32f,
            ColorRamp = new Gradient
            {
                Offsets = new[] { 0f, 0.3f, 1f },
                Colors = new[] { new Color(Glow, 0f), new Color(0.92f, 0.85f, 1f, 0.95f), new Color(Glow, 0f) },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_motes);

        _light = new OmniLight3D
        {
            Name = "OmenLight",
            LightColor = Glow,
            OmniRange = 2.4f * rs,
            LightEnergy = 0f,
            ShadowEnabled = false,
        };
        AddChild(_light);
        Scale = Vector3.One;

        FxStyle.Pop(this, new Vector3(0f, -Height + 0.03f, 0f), Glow, 1.2f * rs);
    }

    protected override void UpdateFx(float dt)
    {
        float k = K;
        float pulse = 0.82f + 0.18f * Mathf.Sin(Time * 2.8f);
        float d = DayCycle.Darkness;
        float night = Mathf.Lerp(0.75f, 1.5f, d); // washed out by day, vivid at night
        var w = WeatherFx.Current;
        float soft = Mathf.Clamp((1f - k) / 0.72f, 0f, 1f) * (w == Weather.Snow ? 1f : 0.25f);
        var tint = Glow.Lerp(FrostGlow, soft);

        _spinPhase += dt * (w == Weather.Snow ? 0.45f : 1.0f);
        _crystalPivot.Position = new Vector3(0f, 0.035f * Mathf.Sin(Time * 1.6f), 0f);
        _crystalPivot.Rotation = new Vector3(0f, _spinPhase * 0.9f, 0f);
        _crystalPivot.Scale = Vector3.One * Mathf.Clamp(k * 1.6f, 0f, 1f);
        _halo.Rotation = new Vector3(Mathf.DegToRad(70f), _spinPhase * -0.7f, 0f);
        _halo.Scale = Vector3.One * (0.6f + 0.4f * k);
        _halo2.Rotation = new Vector3(Mathf.DegToRad(-55f), _spinPhase * 0.95f, 0f);
        _halo2.Scale = Vector3.One * (0.55f + 0.45f * k);

        float haloNight = Mathf.Lerp(0.82f, 1.25f, d);
        _crystalMat.Emission = tint;
        _crystalMat.EmissionEnergyMultiplier = 3.2f * k * pulse * night;
        _crystalMat.AlbedoColor = new Color(0.88f, 0.78f, 1f, 0.9f * Mathf.Clamp(k * 2f, 0f, 1f));
        _auraMat.AlbedoColor = new Color(tint, Mathf.Min(0.55f, 0.30f * k * k * pulse * haloNight));
        _haloMat.AlbedoColor = new Color(tint, Mathf.Min(1f, 0.85f * k * pulse * haloNight));
        _ringMat.AlbedoColor = new Color(tint, Mathf.Min(1f, 0.70f * k * night * (0.65f + 0.35f * Mathf.Sin(Time * 3.4f))));
        _beamMat.AlbedoColor = new Color(tint, 0.20f * k * k * pulse * night);
        _beam.Visible = k > 0.04f;

        _motes.ScaleAmountMin = 0.65f * k * Mathf.Lerp(1f, 1.25f, d);
        _motes.ScaleAmountMax = 1.3f * k * Mathf.Lerp(1f, 1.25f, d);
        _motes.Emitting = k > 0.02f;
        _motes.Gravity = w switch
        {
            Weather.Rain => new Vector3(0.18f, -0.22f, 0.06f),
            Weather.Snow => new Vector3(0.06f, 0.01f, 0.02f),
            _ => new Vector3(0f, 0.06f, 0f),
        };

        _light.LightColor = tint;
        _light.LightEnergy = 2.2f * k * pulse * night;
    }
}
