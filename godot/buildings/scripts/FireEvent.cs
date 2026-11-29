using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// A fire on a roof: blocky flames, embers, a dark smoke plume and a flickering light.
/// Clear: full blaze. Snow: smaller (70%). Rain: damped to a smoulder (30%), no embers, and the smoke turns
/// to pale steam and billows more. Uses the shared FxStyle hot ramp (same as campfire and clash sparks),
/// arrives with the shared pop ring, and its light and embers read stronger at night.
/// </summary>
public partial class FireEvent : WorldEvent
{
    public float Size { get; set; } = 1f;

    private CpuParticles3D _flames, _embers, _smoke;
    private MeshInstance3D _core;
    private StandardMaterial3D _coreMat;
    private OmniLight3D _light;
    private Gradient _smokeRamp;
    private static readonly Color SmokeDark = new(0.14f, 0.13f, 0.12f);
    private static readonly Color Steam = new(0.84f, 0.87f, 0.91f);

    protected override float WeatherStrength(Weather w) => w switch { Weather.Rain => 0.22f, Weather.Snow => 0.65f, _ => 1f };

    protected override void Build()
    {
        _coreMat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            AlbedoColor = new Color(1f, 0.62f, 0.18f, 0.85f),
        };
        _core = new MeshInstance3D
        {
            Name = "EmberCore",
            Mesh = new SphereMesh { Radius = 0.085f * Size, Height = 0.15f * Size, RadialSegments = 7, Rings = 4, Material = _coreMat },
            Position = new Vector3(0f, 0.04f * Size, 0f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_core);

        var flameScale = new Curve();
        flameScale.AddPoint(new Vector2(0f, 1.15f));
        flameScale.AddPoint(new Vector2(1f, 0.15f));
        _flames = new CpuParticles3D
        {
            Name = "Flames",
            Amount = 34,
            Lifetime = 0.85,
            Mesh = new BoxMesh { Size = new Vector3(0.075f, 0.1f, 0.075f), Material = FxStyle.Glow() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.12f * Size,
            Direction = Vector3.Up,
            Spread = 16f,
            Gravity = new Vector3(0f, 0.85f, 0f),
            InitialVelocityMin = 0.32f,
            InitialVelocityMax = 0.58f,
            AngularVelocityMin = -90f,
            AngularVelocityMax = 90f,
            ScaleAmountCurve = flameScale,
            ColorRamp = FxStyle.HotRamp(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_flames);

        _embers = new CpuParticles3D
        {
            Name = "Embers",
            Amount = 16,
            Lifetime = 1.7,
            Mesh = new BoxMesh { Size = Vector3.One * 0.018f, Material = FxStyle.Glow() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.12f * Size,
            Direction = Vector3.Up,
            Spread = 32f,
            Gravity = new Vector3(0.12f, 0.2f, 0f),
            InitialVelocityMin = 0.45f,
            InitialVelocityMax = 0.95f,
            ScaleAmountCurve = FxStyle.Life(1f, 0.2f), // embers cool and shrink instead of vanishing
            ColorRamp = FxStyle.HotRamp(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_embers);

        _smoke = Parts.Smoke(this, "FireSmoke", new Vector3(0f, 0.24f * Size, 0f), SmokeDark, 1.75f * Size, 26);
        _smoke.RemoveFromGroup(Parts.SmokeGroup); // this node drives its own smoke from the weather
        _smokeRamp = _smoke.ColorRamp;

        _light = new OmniLight3D
        {
            Name = "FireLight",
            LightColor = new Color(1f, 0.58f, 0.24f),
            OmniRange = 2.4f * Size,
            LightEnergy = 0f,
            Position = new Vector3(0f, 0.18f, 0f),
            ShadowEnabled = false,
        };
        AddChild(_light);

        FxStyle.Pop(this, new Vector3(0f, 0.05f, 0f), FxStyle.HotAmber, Size);
    }

    protected override void UpdateFx(float dt)
    {
        float k = K;
        float wind = WeatherFx.Wind;
        float flicker = 0.82f + 0.18f * Mathf.Sin(Time * 17f) * Mathf.Sin(Time * 6.3f + 1.1f) + 0.06f * Mathf.Sin(Time * 31f);

        _core.Scale = Vector3.One * (0.4f + 0.6f * k) * (0.92f + 0.12f * flicker);
        _coreMat.AlbedoColor = new Color(1f, 0.45f + 0.22f * k, 0.14f, 0.9f * k);
        _core.Visible = k > 0.02f;

        _flames.ScaleAmountMin = 0.75f * k * Size;
        _flames.ScaleAmountMax = 1.4f * k * Size;
        _flames.InitialVelocityMin = 0.32f * (0.35f + 0.65f * k);
        _flames.InitialVelocityMax = 0.58f * (0.35f + 0.65f * k);
        _flames.Gravity = new Vector3(0.4f * (wind - 1f) + 0.05f, 0.85f * k, 0.12f * (wind - 1f));
        _flames.Emitting = k > 0.02f;
        _embers.Emitting = k > 0.55f;
        _embers.Gravity = new Vector3(0.12f * wind, 0.2f, 0.04f * wind);
        _embers.ScaleAmountMin = FxStyle.NightBoost(1.4f);
        _embers.ScaleAmountMax = 1.4f * FxStyle.NightBoost(1.4f);

        // Smoke: dark and tall when blazing, pale steam that billows wider when rain damps the fire.
        float steam = Mathf.Clamp((1f - k) / 0.78f, 0f, 1f) * (WeatherFx.Current == Weather.Rain ? 1f : 0.28f);
        var c = SmokeDark.Lerp(Steam, steam);
        _smokeRamp.SetColor(0, new Color(c, 0f));
        _smokeRamp.SetColor(1, new Color(c, 0.82f * Mathf.Min(1f, k * 3.5f)));
        _smokeRamp.SetColor(2, new Color(c, 0f));
        _smoke.ScaleAmountMin = (1.3f + 0.75f * steam) * 1.75f * Size;
        _smoke.ScaleAmountMax = (1.85f + 0.95f * steam) * 1.75f * Size;
        _smoke.Gravity = WeatherFx.Current switch
        {
            Weather.Rain => new Vector3(0.42f, 0.02f, 0.14f),
            Weather.Snow => new Vector3(0.22f, 0.12f, 0.07f),
            _ => new Vector3(0.16f, 0.14f, 0.06f),
        };
        _smoke.Emitting = k > 0.01f;

        _light.LightEnergy = 3.2f * k * flicker * FxStyle.NightBoost(1.4f);
    }
}
