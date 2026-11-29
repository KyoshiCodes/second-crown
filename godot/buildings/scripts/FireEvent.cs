using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// A fire on a roof: blocky flames, embers, a dark smoke plume and a flickering light.
/// Clear: full blaze. Snow: smaller (70%). Rain: damped to a smoulder (30%), no embers, and the smoke turns
/// to pale steam and billows more.
/// </summary>
public partial class FireEvent : WorldEvent
{
    public float Size { get; set; } = 1f;

    private CpuParticles3D _flames, _embers, _smoke;
    private OmniLight3D _light;
    private Gradient _smokeRamp;
    private static readonly Color SmokeDark = new(0.16f, 0.15f, 0.14f);
    private static readonly Color Steam = new(0.82f, 0.84f, 0.86f);

    protected override float WeatherStrength(Weather w) => w switch { Weather.Rain => 0.3f, Weather.Snow => 0.7f, _ => 1f };

    protected override void Build()
    {
        var flameScale = new Curve();
        flameScale.AddPoint(new Vector2(0f, 1f));
        flameScale.AddPoint(new Vector2(1f, 0.15f));
        _flames = new CpuParticles3D
        {
            Name = "Flames",
            Amount = 26,
            Lifetime = 0.75,
            Mesh = new BoxMesh { Size = Vector3.One * 0.055f, Material = GlowMaterial() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.09f * Size,
            Direction = Vector3.Up,
            Spread = 14f,
            Gravity = new Vector3(0f, 0.7f, 0f),
            InitialVelocityMin = 0.22f,
            InitialVelocityMax = 0.4f,
            AngularVelocityMin = -90f,
            AngularVelocityMax = 90f,
            ScaleAmountCurve = flameScale,
            ColorRamp = new Gradient
            {
                Offsets = new[] { 0f, 0.35f, 1f },
                Colors = new[] { new Color(1f, 0.95f, 0.6f, 0.95f), new Color(1f, 0.5f, 0.12f, 0.85f), new Color(0.6f, 0.12f, 0.04f, 0f) },
            },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_flames);

        _embers = new CpuParticles3D
        {
            Name = "Embers",
            Amount = 10,
            Lifetime = 1.6,
            Mesh = new BoxMesh { Size = Vector3.One * 0.012f, Material = GlowMaterial() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.1f * Size,
            Direction = Vector3.Up,
            Spread = 30f,
            Gravity = new Vector3(0.1f, 0.15f, 0f),
            InitialVelocityMin = 0.35f,
            InitialVelocityMax = 0.7f,
            Color = new Color(1f, 0.6f, 0.2f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_embers);

        _smoke = Parts.Smoke(this, "FireSmoke", new Vector3(0f, 0.22f * Size, 0f), SmokeDark, 1.5f * Size, 22);
        _smoke.RemoveFromGroup(Parts.SmokeGroup); // this node drives its own smoke from the weather
        _smokeRamp = _smoke.ColorRamp;

        _light = new OmniLight3D
        {
            Name = "FireLight",
            LightColor = new Color(1f, 0.58f, 0.24f),
            OmniRange = 1.5f * Size,
            LightEnergy = 0f,
            Position = new Vector3(0f, 0.15f, 0f),
            ShadowEnabled = false,
        };
        AddChild(_light);
    }

    protected override void UpdateFx(float dt)
    {
        float k = K;
        float wind = WeatherFx.Wind;
        _flames.ScaleAmountMin = 0.7f * k * Size;
        _flames.ScaleAmountMax = 1.3f * k * Size;
        _flames.InitialVelocityMin = 0.22f * (0.4f + 0.6f * k);
        _flames.InitialVelocityMax = 0.4f * (0.4f + 0.6f * k);
        _flames.Gravity = new Vector3(0.35f * (wind - 1f) + 0.04f, 0.7f * k, 0.1f * (wind - 1f));
        _flames.Emitting = k > 0.02f;
        _embers.Emitting = k > 0.55f;

        // Smoke: dark and tall when blazing, pale steam that billows wider when rain damps the fire.
        float steam = Mathf.Clamp((1f - k) / 0.7f, 0f, 1f) * (WeatherFx.Current == Weather.Rain ? 1f : 0.3f);
        var c = SmokeDark.Lerp(Steam, steam);
        _smokeRamp.SetColor(0, new Color(c, 0f));
        _smokeRamp.SetColor(1, new Color(c, 0.75f * Mathf.Min(1f, k * 3f)));
        _smokeRamp.SetColor(2, new Color(c, 0f));
        _smoke.ScaleAmountMin = (1.25f + 0.6f * steam) * 1.5f * Size;
        _smoke.ScaleAmountMax = (1.75f + 0.8f * steam) * 1.5f * Size;
        _smoke.Gravity = WeatherFx.Current switch
        {
            Weather.Rain => new Vector3(0.36f, 0.02f, 0.12f),
            Weather.Snow => new Vector3(0.2f, 0.1f, 0.06f),
            _ => new Vector3(0.14f, 0.12f, 0.05f),
        };
        _smoke.Emitting = k > 0.01f;

        float flicker = 0.82f + 0.18f * Mathf.Sin(Time * 17f) * Mathf.Sin(Time * 6.3f + 1.1f) + 0.06f * Mathf.Sin(Time * 31f);
        _light.LightEnergy = 1.8f * k * flicker;
    }
}
