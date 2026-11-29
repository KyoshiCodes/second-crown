using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Campfire particles and light. Same hot ramp as the building fire and clash sparks.
/// Clear: full. Snow: lower (70%). Rain: a low smoulder (35%) with steamy smoke. Night: brighter light,
/// more visible embers.
/// </summary>
public partial class CampfireFx : Node3D
{
    private CpuParticles3D _flames, _embers, _smoke;
    private OmniLight3D _light;
    private float _k, _time;

    public override void _Ready()
    {
        SetMeta("fx", true);

        _flames = new CpuParticles3D
        {
            Name = "Flames",
            Amount = 18,
            Lifetime = 0.6,
            Preprocess = 0.6,
            Mesh = new BoxMesh { Size = Vector3.One * 0.03f, Material = FxStyle.Glow() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.03f,
            Direction = Vector3.Up,
            Spread = 14f,
            Gravity = new Vector3(0f, 0.5f, 0f),
            InitialVelocityMin = 0.12f,
            InitialVelocityMax = 0.24f,
            AngularVelocityMin = -90f,
            AngularVelocityMax = 90f,
            ScaleAmountCurve = FxStyle.Life(1.1f, 0.1f),
            ColorRamp = FxStyle.HotRamp(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_flames);

        _embers = new CpuParticles3D
        {
            Name = "Embers",
            Amount = 8,
            Lifetime = 1.4,
            Preprocess = 1.4,
            Mesh = new BoxMesh { Size = Vector3.One * 0.01f, Material = FxStyle.Glow() },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere,
            EmissionSphereRadius = 0.03f,
            Direction = Vector3.Up,
            Spread = 30f,
            Gravity = new Vector3(0.06f, 0.12f, 0.02f),
            InitialVelocityMin = 0.25f,
            InitialVelocityMax = 0.5f,
            ScaleAmountCurve = FxStyle.Life(1f, 0.2f),
            ColorRamp = FxStyle.HotRamp(),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
        AddChild(_embers);

        _smoke = Parts.Smoke(this, "Smoke", new Vector3(0f, 0.12f, 0f), new Color(0.42f, 0.40f, 0.38f), 0.7f, 12);

        _light = new OmniLight3D
        {
            Name = "FireLight",
            LightColor = new Color(1f, 0.6f, 0.26f),
            OmniRange = 1.1f,
            LightEnergy = 0f,
            Position = new Vector3(0f, 0.08f, 0f),
            ShadowEnabled = false,
        };
        AddChild(_light);
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var w = WeatherFx.Current;
        float target = w switch { Weather.Rain => 0.35f, Weather.Snow => 0.7f, _ => 1f };
        _k = Mathf.MoveToward(_k, target, dt * 0.7f);
        float wind = WeatherFx.Wind;
        float flicker = 0.84f + 0.16f * Mathf.Sin(_time * 15f) * Mathf.Sin(_time * 5.7f + 0.8f);

        _flames.ScaleAmountMin = 0.7f * _k;
        _flames.ScaleAmountMax = 1.25f * _k;
        _flames.Gravity = new Vector3(0.25f * (wind - 1f), 0.5f * _k, 0.08f * (wind - 1f));
        _embers.Emitting = _k > 0.5f;
        _embers.ScaleAmountMin = 0.8f * FxStyle.NightBoost(1.4f);
        _embers.ScaleAmountMax = 1.3f * FxStyle.NightBoost(1.4f);

        // Smoulder in rain: paler, wider smoke.
        float steam = Mathf.Clamp((1f - _k) / 0.65f, 0f, 1f);
        _smoke.ScaleAmountMin = (1f + 0.6f * steam) * 0.7f * 1.25f;
        _smoke.ScaleAmountMax = (1f + 0.8f * steam) * 0.7f * 1.75f;

        _light.LightEnergy = 1.2f * _k * flicker * DayCycle.NightLight(0.3f);
    }
}
