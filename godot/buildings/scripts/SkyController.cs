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
    private Godot.Environment _env;
    private CpuParticles3D _rain;
    private CpuParticles3D _snow;
    private Tween _tween;

    private readonly record struct Look(
        Color SunColor, float SunEnergy,
        Color Ambient, float AmbientEnergy,
        Color Background, Color Fog, float FogDensity,
        float WindowGlow);

    public override void _Ready()
    {
        _sun = new DirectionalLight3D
        {
            Name = "Sun",
            RotationDegrees = new Vector3(-50f, -30f, 0f),
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 40f,
        };
        AddChild(_sun);

        _env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            TonemapMode = Godot.Environment.ToneMapper.Filmic,
            FogEnabled = true,
        };
        AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = _env });

        _rain = MakeRain();
        _snow = MakeSnow();
        AddChild(_rain);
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
        _snow.Emitting = Weather == Weather.Snow;

        var look = ComputeLook(IsNight, Weather);
        _tween?.Kill();

        if (instant)
        {
            _sun.LightColor = look.SunColor;
            _sun.LightEnergy = look.SunEnergy;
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
            ? new Look(new Color(0.45f, 0.55f, 0.85f), 0.3f,
                       new Color(0.20f, 0.24f, 0.40f), 0.55f,
                       new Color(0.04f, 0.06f, 0.12f), new Color(0.08f, 0.10f, 0.18f), 0.008f,
                       2.5f)
            : new Look(new Color(1.0f, 0.96f, 0.88f), 1.25f,
                       new Color(0.75f, 0.80f, 0.90f), 0.6f,
                       new Color(0.62f, 0.78f, 0.92f), new Color(0.75f, 0.82f, 0.90f), 0.004f,
                       0f);

        if (weather == Weather.Clear) return l;

        // Weather pulls the sky toward grey (rain) or white (snow); at night the target is dimmed.
        Color tint = weather == Weather.Rain ? new Color(0.48f, 0.52f, 0.58f) : new Color(0.88f, 0.91f, 0.96f);
        if (night) tint = tint.Darkened(0.8f);
        float sunScale = weather == Weather.Rain ? 0.55f : 0.8f;
        float fogAdd = weather == Weather.Rain ? 0.022f : 0.028f;

        return l with
        {
            SunColor = l.SunColor.Lerp(tint, 0.4f),
            SunEnergy = l.SunEnergy * sunScale,
            Ambient = l.Ambient.Lerp(tint, 0.5f),
            Background = l.Background.Lerp(tint, 0.65f),
            Fog = l.Fog.Lerp(tint, 0.7f),
            FogDensity = l.FogDensity + fogAdd,
        };
    }

    private static CpuParticles3D MakeRain()
    {
        var drop = new BoxMesh
        {
            Size = new Vector3(0.015f, 0.3f, 0.015f),
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor = new Color(0.72f, 0.80f, 0.95f, 0.55f),
            },
        };
        return new CpuParticles3D
        {
            Name = "Rain",
            Position = new Vector3(0f, 7f, 0f),
            Emitting = false,
            Amount = 700,
            Lifetime = 0.8,
            Preprocess = 0.8,
            Mesh = drop,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(4f, 0.2f, 4f),
            Direction = Vector3.Down,
            Spread = 3f,
            Gravity = new Vector3(0f, -9.8f, 0f),
            InitialVelocityMin = 7f,
            InitialVelocityMax = 9f,
        };
    }

    private static CpuParticles3D MakeSnow()
    {
        var flake = new SphereMesh
        {
            Radius = 0.03f,
            Height = 0.06f,
            RadialSegments = 4,
            Rings = 2,
            Material = new StandardMaterial3D
            {
                ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                AlbedoColor = new Color(0.97f, 0.98f, 1.0f),
            },
        };
        return new CpuParticles3D
        {
            Name = "Snow",
            Position = new Vector3(0f, 6f, 0f),
            Emitting = false,
            Amount = 450,
            Lifetime = 6.0,
            Preprocess = 6.0,
            Mesh = flake,
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(4f, 0.2f, 4f),
            Direction = Vector3.Down,
            Spread = 25f,
            Gravity = new Vector3(0f, -0.6f, 0f),
            InitialVelocityMin = 0.4f,
            InitialVelocityMax = 0.8f,
        };
    }
}
