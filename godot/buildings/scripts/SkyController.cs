using System;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Owns the sun (DirectionalLight3D), the WorldEnvironment (ambient + fog) and
/// rain/snow particles. Day/night and weather combine into one target "look"
/// that is tweened in, and weather also tints the shared Palette materials.
/// </summary>
public partial class SkyController : Node3D
{
    public bool IsNight { get; private set; }
    public Weather Weather { get; private set; } = Weather.Clear;
    public event Action Changed;

    private const double TransitionSeconds = 1.2;

    private DirectionalLight3D _sun;
    private DirectionalLight3D _fill;
    private Godot.Environment _env;
    private CpuParticles3D _rain;
    private CpuParticles3D _rainSplash;
    private CpuParticles3D _snow;
    private Tween _tween;

    private readonly record struct Look(
        Color SunColor, float SunEnergy,
        Color FillColor, float FillEnergy,
        Color Ambient, float AmbientEnergy,
        Color Background, Color Fog, float FogDensity,
        float WindowGlow);

    public override void _Ready()
    {
        _sun = new DirectionalLight3D
        {
            Name = "Sun",
            RotationDegrees = new Vector3(-48f, -35f, 0f),
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 40f,
        };
        AddChild(_sun);

        _fill = new DirectionalLight3D
        {
            Name = "Fill",
            RotationDegrees = new Vector3(-28f, 110f, 0f),
            ShadowEnabled = false,
        };
        AddChild(_fill);

        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            FogEnabled = true,
        };
        AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = _env });

        _rain = MakeRain();
        _rainSplash = MakeRainSplash();
        _snow = MakeSnow();
        AddChild(_rain);
        AddChild(_rainSplash);
        AddChild(_snow);

        Apply(instant: true);
    }

    public void ToggleDayNight()
    {
        IsNight = !IsNight;
        Apply(instant: false);
    }

    public void CycleWeather() => SetWeather((Weather)(((int)Weather + 1) % 3));

    public void SetWeather(Weather weather)
    {
        Weather = weather;
        Apply(instant: false);
    }

    /// <summary>Re-tint shared materials for the current weather (used after a clean export).</summary>
    public void ReapplyMaterials() => Palette.ApplyWeather(Weather);

    private void Apply(bool instant)
    {
        Palette.ApplyWeather(Weather);
        _rain.Emitting = Weather == Weather.Rain;
        _rainSplash.Emitting = Weather == Weather.Rain;
        _snow.Emitting = Weather == Weather.Snow;

        var look = ComputeLook(IsNight, Weather);
        _tween?.Kill();

        if (instant)
        {
            _sun.LightColor = look.SunColor;
            _sun.LightEnergy = look.SunEnergy;
            _fill.LightColor = look.FillColor;
            _fill.LightEnergy = look.FillEnergy;
            _env.AmbientLightColor = look.Ambient;
            _env.AmbientLightEnergy = look.AmbientEnergy;
            _env.BackgroundColor = look.Background;
            _env.FogLightColor = look.Fog;
            _env.FogDensity = look.FogDensity;
            Palette.Get("window").EmissionEnergyMultiplier = look.WindowGlow;
        }
        else
        {
            _tween = CreateTween().SetParallel(true).SetTrans(Tween.TransitionType.Sine);
            _tween.TweenProperty(_sun, "light_color", look.SunColor, TransitionSeconds);
            _tween.TweenProperty(_sun, "light_energy", look.SunEnergy, TransitionSeconds);
            _tween.TweenProperty(_fill, "light_color", look.FillColor, TransitionSeconds);
            _tween.TweenProperty(_fill, "light_energy", look.FillEnergy, TransitionSeconds);
            _tween.TweenProperty(_env, "ambient_light_color", look.Ambient, TransitionSeconds);
            _tween.TweenProperty(_env, "ambient_light_energy", look.AmbientEnergy, TransitionSeconds);
            _tween.TweenProperty(_env, "background_color", look.Background, TransitionSeconds);
            _tween.TweenProperty(_env, "fog_light_color", look.Fog, TransitionSeconds);
            _tween.TweenProperty(_env, "fog_density", look.FogDensity, TransitionSeconds);
            _tween.TweenProperty(Palette.Get("window"), "emission_energy_multiplier", look.WindowGlow, TransitionSeconds);
        }

        Changed?.Invoke();
    }

    private static Look ComputeLook(bool night, Weather weather)
    {
        Look l = night
            ? new Look(new Color(0.38f, 0.56f, 0.95f), 0.48f,
                       new Color(0.24f, 0.40f, 0.72f), 0.28f,
                       new Color(0.10f, 0.15f, 0.30f), 0.28f,
                       new Color(0.03f, 0.05f, 0.11f), new Color(0.05f, 0.09f, 0.19f), 0.004f,
                       3.4f)
            : new Look(new Color(1.00f, 0.91f, 0.74f), 1.45f,
                       new Color(0.68f, 0.82f, 1.00f), 0.38f,
                       new Color(0.86f, 0.84f, 0.78f), 0.42f,
                       new Color(0.56f, 0.77f, 0.94f), new Color(0.74f, 0.84f, 0.94f), 0.002f,
                       0f);

        if (weather == Weather.Clear) return l;

        bool rain = weather == Weather.Rain;
        // Strong storm-slate (rain) or crisp frost-blue (snow) atmosphere without hiding buildings.
        Color tint = rain
            ? (night ? new Color(0.08f, 0.13f, 0.22f) : new Color(0.30f, 0.40f, 0.52f))
            : (night ? new Color(0.18f, 0.26f, 0.42f) : new Color(0.78f, 0.89f, 0.99f));

        float sunScale = rain ? 0.52f : 0.82f;
        float fillScale = rain ? 0.85f : 1.15f;
        float ambScale = rain ? 0.95f : 1.10f;
        float fogDensity = rain ? (night ? 0.016f : 0.013f) : (night ? 0.018f : 0.015f);

        return l with
        {
            SunColor = l.SunColor.Lerp(tint, rain ? 0.55f : 0.50f),
            SunEnergy = l.SunEnergy * sunScale,
            FillColor = l.FillColor.Lerp(tint, rain ? 0.60f : 0.65f),
            FillEnergy = l.FillEnergy * fillScale,
            Ambient = l.Ambient.Lerp(tint, rain ? 0.65f : 0.70f),
            AmbientEnergy = l.AmbientEnergy * ambScale,
            Background = l.Background.Lerp(tint, 0.80f),
            Fog = l.Fog.Lerp(tint, 0.85f),
            FogDensity = fogDensity,
        };
    }

    private static CpuParticles3D MakeRain()
    {
        var drop = new BoxMesh
        {
            Size = new Vector3(0.02f, 0.36f, 0.02f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(0.70f, 0.84f, 1.0f, 0.68f),
            },
        };
        return new CpuParticles3D
        {
            Name = "Rain",
            Position = new Vector3(0f, 7f, 0f),
            Emitting = false,
            Amount = 850,
            Lifetime = 0.8,
            Preprocess = 0.8,
            Mesh = drop,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(4f, 0.2f, 4f),
            Direction = new Vector3(0.18f, -1f, 0.06f).Normalized(),
            Spread = 3f,
            Gravity = new Vector3(1.6f, -9.8f, 0.5f),
            InitialVelocityMin = 7f,
            InitialVelocityMax = 9f,
            ParticleFlagAlignY = true,
        };
    }

    private static CpuParticles3D MakeRainSplash()
    {
        var splash = new BoxMesh
        {
            Size = new Vector3(0.025f, 0.025f, 0.025f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(0.76f, 0.88f, 1.0f, 0.65f),
            },
        };
        return new CpuParticles3D
        {
            Name = "RainSplash",
            Position = new Vector3(0f, 0.06f, 0f),
            Emitting = false,
            Amount = 220,
            Lifetime = 0.28,
            Preprocess = 0.28,
            Mesh = splash,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(3.0f, 0.18f, 3.0f),
            Direction = Vector3.Up,
            Spread = 55f,
            Gravity = new Vector3(0f, -4.5f, 0f),
            InitialVelocityMin = 0.5f,
            InitialVelocityMax = 1.1f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    private static CpuParticles3D MakeSnow()
    {
        var flake = new SphereMesh
        {
            Radius = 0.036f,
            Height = 0.072f,
            RadialSegments = 4,
            Rings = 2,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(0.96f, 0.99f, 1.0f),
            },
        };
        return new CpuParticles3D
        {
            Name = "Snow",
            Position = new Vector3(0f, 6f, 0f),
            Emitting = false,
            Amount = 620,
            Lifetime = 6.0,
            Preprocess = 6.0,
            Mesh = flake,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(4f, 0.2f, 4f),
            Direction = Vector3.Down,
            Spread = 32f,
            Gravity = new Vector3(0.28f, -0.55f, 0.10f),
            InitialVelocityMin = 0.4f,
            InitialVelocityMax = 0.8f,
        };
    }
}
