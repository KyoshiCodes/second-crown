using System;
using Godot;

namespace SecondCrownBuildings;

public enum DayPhase { Dawn, Day, Dusk, Night }

/// <summary>
/// Read-only time of day for everything else (windows, torches, campfire, omen, fireflies).
/// Written by SkyController every frame.
/// </summary>
public static class DayCycle
{
    /// <summary>0..4: 0 dawn, 1 day, 2 dusk, 3 night (fractions are in between).</summary>
    public static float Time { get; internal set; } = 1f;

    /// <summary>Nearest named phase.</summary>
    public static DayPhase Phase => (DayPhase)(Mathf.RoundToInt(Time) % 4);

    /// <summary>0 at noon, about 0.4 at dawn, 0.6 at dusk, 1 at night. Eased, so it never jumps.</summary>
    public static float Darkness { get; internal set; }

    /// <summary>Light that is weak by day and full at night: <paramref name="day"/> at noon → 1 at night.</summary>
    public static float NightLight(float day = 0.12f) => Mathf.Lerp(day, 1f, Darkness);
}

/// <summary>
/// Owns the sun (DirectionalLight3D), the WorldEnvironment (ambient + fog) and rain/snow particles.
/// Time of day runs dawn → day → dusk → night: it can be stepped (T / Shift+T), played (Y), or flipped
/// between day and night (N). The look for the current time and weather is eased toward every frame,
/// so stepping, playing and weather changes all blend the same way. Weather also tints the shared
/// Palette materials.
/// </summary>
public partial class SkyController : Node3D
{
    /// <summary>Seconds each phase lasts while the cycle plays (a full day is four of these).</summary>
    public const float PhaseSeconds = 10f;
    private const double StepSeconds = 1.5;

    public Weather Weather { get; private set; } = Weather.Clear;
    public DayPhase Phase => DayCycle.Phase;
    public bool IsNight => DayCycle.Phase == DayPhase.Night;
    public bool Playing { get; private set; }
    public event Action Changed;

    private DirectionalLight3D _sun;
    private DirectionalLight3D _fill;
    private Godot.Environment _env;
    private CpuParticles3D _rain, _rainSplash, _snow;
    private StandardMaterial3D _rainMat, _splashMat, _snowMat;

    private float _t = 1f;          // unwrapped while a step tween runs
    private float _stepTarget = 1f;
    private Tween _step;
    private Look _shown;
    private DayPhase _lastPhase = DayPhase.Day;

    private readonly record struct Look(
        Color SunColor, float SunEnergy, float SunPitch, float SunYaw,
        Color FillColor, float FillEnergy,
        Color Ambient, float AmbientEnergy,
        Color Background, Color Fog, float FogDensity,
        float WindowGlow, float Darkness)
    {
        public static Look Lerp(Look a, Look b, float t) => new(
            a.SunColor.Lerp(b.SunColor, t), Mathf.Lerp(a.SunEnergy, b.SunEnergy, t),
            Mathf.Lerp(a.SunPitch, b.SunPitch, t), LerpAngleDeg(a.SunYaw, b.SunYaw, t),
            a.FillColor.Lerp(b.FillColor, t), Mathf.Lerp(a.FillEnergy, b.FillEnergy, t),
            a.Ambient.Lerp(b.Ambient, t), Mathf.Lerp(a.AmbientEnergy, b.AmbientEnergy, t),
            a.Background.Lerp(b.Background, t), a.Fog.Lerp(b.Fog, t), Mathf.Lerp(a.FogDensity, b.FogDensity, t),
            Mathf.Lerp(a.WindowGlow, b.WindowGlow, t), Mathf.Lerp(a.Darkness, b.Darkness, t));

        private static float LerpAngleDeg(float a, float b, float t) =>
            Mathf.RadToDeg(Mathf.LerpAngle(Mathf.DegToRad(a), Mathf.DegToRad(b), t));
    }

    // Clear-weather look for each phase. The sun travels east (dawn) → high (day) → west (dusk);
    // at night the "sun" is a pale blue moon. Shortest-angle lerp keeps night → dawn continuous.
    private static readonly Look[] Phases =
    {
        // Dawn: low warm peach sun from the east, pink sky, lamps still lit.
        new(new Color(1.00f, 0.70f, 0.50f), 0.95f, -16f, -100f,
            new Color(0.60f, 0.62f, 0.90f), 0.32f,
            new Color(0.66f, 0.58f, 0.62f), 0.36f,
            new Color(0.93f, 0.70f, 0.60f), new Color(0.90f, 0.74f, 0.68f), 0.0028f,
            1.6f, 0.42f),
        // Day
        new(new Color(1.00f, 0.91f, 0.74f), 1.45f, -48f, -35f,
            new Color(0.68f, 0.82f, 1.00f), 0.38f,
            new Color(0.86f, 0.84f, 0.78f), 0.42f,
            new Color(0.56f, 0.77f, 0.94f), new Color(0.74f, 0.84f, 0.94f), 0.002f,
            0f, 0f),
        // Dusk: low orange sun from the west, violet shadows, windows lighting up.
        new(new Color(1.00f, 0.52f, 0.28f), 0.85f, -15f, 40f,
            new Color(0.48f, 0.42f, 0.78f), 0.32f,
            new Color(0.58f, 0.44f, 0.50f), 0.34f,
            new Color(0.80f, 0.46f, 0.42f), new Color(0.74f, 0.50f, 0.48f), 0.0032f,
            2.7f, 0.62f),
        // Night: moonlight.
        new(new Color(0.38f, 0.56f, 0.95f), 0.48f, -55f, 110f,
            new Color(0.24f, 0.40f, 0.72f), 0.28f,
            new Color(0.10f, 0.15f, 0.30f), 0.28f,
            new Color(0.03f, 0.05f, 0.11f), new Color(0.05f, 0.09f, 0.19f), 0.004f,
            3.6f, 1f),
    };

    public override void _Ready()
    {
        _sun = new DirectionalLight3D
        {
            Name = "Sun",
            RotationDegrees = new Vector3(-48f, -35f, 0f),
            ShadowEnabled = true,
            DirectionalShadowMaxDistance = 60f,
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

        _rain = MakeRain(out _rainMat);
        _rainSplash = MakeRainSplash(out _splashMat);
        _snow = MakeSnow(out _snowMat);
        AddChild(_rain);
        AddChild(_rainSplash);
        AddChild(_snow);

        ApplyWeather();
        _shown = LookAt(_t, Weather);
        ApplyLook(_shown);
        DayCycle.Time = _t;
        DayCycle.Darkness = _shown.Darkness;
    }

    // ---------------------------------------------------------------- time of day

    /// <summary>Step to the next (+1) or previous (-1) phase over 1.5 s. Stops the cycle if it was playing.</summary>
    public void StepPhase(int dir)
    {
        Playing = false;
        float from = StepRunning ? _stepTarget : _t;
        float to = dir > 0 ? Mathf.Floor(from + 0.001f) + 1f : Mathf.Ceil(from - 0.001f) - 1f;
        TweenTo(to, StepSeconds);
    }

    /// <summary>Quick toggle: night → day, anything else → night (forward through the day, so day → dusk → night).</summary>
    public void ToggleDayNight()
    {
        Playing = false;
        float from = StepRunning ? _stepTarget : _t;
        bool night = (DayPhase)(Mathf.PosMod(Mathf.RoundToInt(from), 4)) == DayPhase.Night;
        float target = night ? 1f : 3f;
        float to = target;
        while (to <= _t + 0.001f) to += 4f;
        TweenTo(to, StepSeconds);
    }

    /// <summary>Play / pause the continuous cycle (a full day takes 4 × <see cref="PhaseSeconds"/>).</summary>
    public void TogglePlay()
    {
        Playing = !Playing;
        if (Playing && _step != null && _step.IsValid()) _step.Kill();
        _t = Mathf.PosMod(_t, 4f);
        Changed?.Invoke();
    }

    /// <summary>Jump straight to a phase with no blend (batch screenshots).</summary>
    public void JumpTo(DayPhase phase)
    {
        Playing = false;
        if (_step != null && _step.IsValid()) _step.Kill();
        _t = _stepTarget = (int)phase;
        _shown = LookAt(_t, Weather);
        ApplyLook(_shown);
        DayCycle.Time = _t;
        DayCycle.Darkness = _shown.Darkness;
        Changed?.Invoke();
    }

    /// <summary>
    /// Loading a save: jump straight to a time of day (0 dawn · 1 day · 2 dusk · 3 night, fractions in between) and a
    /// weather, with no blend, and set whether the cycle plays.
    /// </summary>
    public void Restore(float time, Weather weather, bool playing)
    {
        if (_step != null && _step.IsValid()) _step.Kill();
        Playing = playing;
        _t = _stepTarget = Mathf.PosMod(time, 4f);
        Weather = weather;
        ApplyWeather();
        _shown = LookAt(_t, Weather);
        ApplyLook(_shown);
        DayCycle.Time = _t;
        DayCycle.Darkness = _shown.Darkness;
        _lastPhase = DayCycle.Phase;
        Changed?.Invoke();
    }

    private bool StepRunning => _step != null && _step.IsValid() && _step.IsRunning();

    private void TweenTo(float to, double seconds)
    {
        if (_step != null && _step.IsValid()) _step.Kill();
        _stepTarget = to;
        _step = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        _step.TweenMethod(Callable.From<float>(v => _t = v), _t, to, seconds);
        _step.TweenCallback(Callable.From(() => _t = Mathf.PosMod(_stepTarget, 4f)));
        Changed?.Invoke();
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        if (Playing) _t = Mathf.PosMod(_t + dt / PhaseSeconds, 4f);

        var target = LookAt(_t, Weather);
        _shown = Look.Lerp(_shown, target, 1f - Mathf.Exp(-dt * 3.5f));
        ApplyLook(_shown);

        DayCycle.Time = Mathf.PosMod(_t, 4f);
        DayCycle.Darkness = _shown.Darkness;
        if (DayCycle.Phase != _lastPhase)
        {
            _lastPhase = DayCycle.Phase;
            Changed?.Invoke();
        }
    }

    // ---------------------------------------------------------------- weather

    public void CycleWeather() => SetWeather((Weather)(((int)Weather + 1) % 3));

    public void SetWeather(Weather weather)
    {
        Weather = weather;
        ApplyWeather();
        Changed?.Invoke();
    }

    /// <summary>Re-tint shared materials for the current weather (used after a clean export).</summary>
    public void ReapplyMaterials() => Palette.ApplyWeather(Weather);

    private void ApplyWeather()
    {
        Palette.ApplyWeather(Weather);
        _rain.Emitting = Weather == Weather.Rain;
        _rainSplash.Emitting = Weather == Weather.Rain;
        _snow.Emitting = Weather == Weather.Snow;
    }

    // ---------------------------------------------------------------- look

    private static Look LookAt(float t, Weather weather)
    {
        t = Mathf.PosMod(t, 4f);
        int i = Mathf.FloorToInt(t) % 4;
        float f = t - Mathf.Floor(t);
        f = f * f * (3f - 2f * f); // dwell a little at each phase while playing
        var a = WithWeather(Phases[i], weather);
        var b = WithWeather(Phases[(i + 1) % 4], weather);
        return Look.Lerp(a, b, f);
    }

    private static Look WithWeather(Look l, Weather weather)
    {
        if (weather == Weather.Clear) return l;

        bool rain = weather == Weather.Rain;
        float d = l.Darkness;
        // Storm-slate (rain) or frost-blue (snow) atmosphere, darker as the light goes.
        Color tint = rain
            ? new Color(0.30f, 0.40f, 0.52f).Lerp(new Color(0.08f, 0.13f, 0.22f), d)
            : new Color(0.78f, 0.89f, 0.99f).Lerp(new Color(0.18f, 0.26f, 0.42f), d);

        float sunScale = rain ? 0.52f : 0.82f;
        float fillScale = rain ? 0.85f : 1.15f;
        float ambScale = rain ? 0.95f : 1.10f;
        float fogDensity = rain ? Mathf.Lerp(0.013f, 0.016f, d) : Mathf.Lerp(0.015f, 0.018f, d);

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

    private void ApplyLook(Look l)
    {
        _sun.LightColor = l.SunColor;
        _sun.LightEnergy = l.SunEnergy;
        _sun.RotationDegrees = new Vector3(l.SunPitch, l.SunYaw, 0f);
        _fill.LightColor = l.FillColor;
        _fill.LightEnergy = l.FillEnergy;
        _env.AmbientLightColor = l.Ambient;
        _env.AmbientLightEnergy = l.AmbientEnergy;
        _env.BackgroundColor = l.Background;
        _env.FogLightColor = l.Fog;
        _env.FogDensity = l.FogDensity;

        // Windows and the cottage lantern glow from dusk to dawn; torch and campfire flames burn brighter at night.
        Palette.Get("window").EmissionEnergyMultiplier = l.WindowGlow;
        Palette.Get("flame").EmissionEnergyMultiplier = Mathf.Lerp(1.5f, 3.0f, l.Darkness);

        // Rain and snow are unshaded, so dim them by hand or they glow white at night.
        float d = l.Darkness;
        _rainMat.AlbedoColor = new Color(0.70f, 0.84f, 1.0f, 0.62f).Lerp(new Color(0.34f, 0.44f, 0.66f, 0.42f), d);
        _splashMat.AlbedoColor = new Color(0.76f, 0.88f, 1.0f, 0.6f).Lerp(new Color(0.36f, 0.46f, 0.66f, 0.4f), d);
        _snowMat.AlbedoColor = new Color(0.96f, 0.99f, 1.0f).Lerp(new Color(0.52f, 0.60f, 0.78f), d);
    }

    // ---------------------------------------------------------------- particles

    private static CpuParticles3D MakeRain(out StandardMaterial3D mat)
    {
        mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            AlbedoColor = new Color(0.70f, 0.84f, 1.0f, 0.62f),
        };
        return new CpuParticles3D
        {
            Name = "Rain",
            Position = new Vector3(1f, 7f, 1f),
            Emitting = false,
            Amount = 2400,
            Lifetime = 0.8,
            Preprocess = 0.8,
            Mesh = new BoxMesh { Size = new Vector3(0.016f, 0.34f, 0.016f), Material = mat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(7.2f, 0.2f, 7.2f),
            Direction = new Vector3(0.18f, -1f, 0.06f).Normalized(),
            Spread = 3f,
            Gravity = new Vector3(1.6f, -9.8f, 0.5f),
            InitialVelocityMin = 7f,
            InitialVelocityMax = 9f,
            ScaleAmountMin = 0.7f, // mixed drop lengths read as depth
            ScaleAmountMax = 1.2f,
            ScaleAmountCurve = FxStyle.Life(0.85f, 1.05f),
            ColorRamp = FxStyle.SoftRamp(Colors.White, 1f),
            ParticleFlagAlignY = true,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    private static CpuParticles3D MakeRainSplash(out StandardMaterial3D mat)
    {
        mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            AlbedoColor = new Color(0.76f, 0.88f, 1.0f, 0.6f),
        };
        return new CpuParticles3D
        {
            Name = "RainSplash",
            Position = new Vector3(1f, 0.06f, 1f),
            Emitting = false,
            Amount = 640,
            Lifetime = 0.3,
            Preprocess = 0.3,
            Mesh = new BoxMesh { Size = new Vector3(0.022f, 0.022f, 0.022f), Material = mat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(6.1f, 0.18f, 6.1f),
            Direction = Vector3.Up,
            Spread = 55f,
            Gravity = new Vector3(0f, -4.5f, 0f),
            InitialVelocityMin = 0.5f,
            InitialVelocityMax = 1.1f,
            ScaleAmountCurve = FxStyle.Life(1f, 0.2f), // splashes shrink instead of popping out
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }

    private static CpuParticles3D MakeSnow(out StandardMaterial3D mat)
    {
        mat = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            VertexColorUseAsAlbedo = true,
            AlbedoColor = new Color(0.96f, 0.99f, 1.0f),
        };
        return new CpuParticles3D
        {
            Name = "Snow",
            Position = new Vector3(1f, 6f, 1f),
            Emitting = false,
            Amount = 1700,
            Lifetime = 6.0,
            Preprocess = 6.0,
            Mesh = new SphereMesh { Radius = 0.034f, Height = 0.068f, RadialSegments = 4, Rings = 2, Material = mat },
            EmissionShape = CpuParticles3D.EmissionShapeEnum.Box,
            EmissionBoxExtents = new Vector3(7.2f, 0.2f, 7.2f),
            Direction = Vector3.Down,
            Spread = 32f,
            Gravity = new Vector3(0.28f, -0.55f, 0.10f),
            InitialVelocityMin = 0.4f,
            InitialVelocityMax = 0.8f,
            ScaleAmountMin = 0.55f, // big near flakes and small far ones
            ScaleAmountMax = 1.3f,
            ScaleAmountCurve = FxStyle.Swell(),
            ColorRamp = FxStyle.SoftRamp(Colors.White, 0.95f),
            TangentialAccelMin = 0.02f, // a slow swirl instead of a straight drop
            TangentialAccelMax = 0.10f,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
        };
    }
}
