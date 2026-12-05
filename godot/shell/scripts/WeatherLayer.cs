using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The sky over the hold. Chosen by the shell's clock, never by the player.</summary>
public enum WeatherKind { Clear, Clouds, Rain, Snow }

/// <summary>
/// System-driven weather (child of <see cref="ShellApp"/>, above the backdrop and the night snow, below the screen).
/// There is no player setting: the weather follows the wall clock in <see cref="SlotSeconds"/> slots, so every shell
/// shows the same sky at the same time, and a timer checks for the next slot every <see cref="CheckSeconds"/>.
/// Purely visual: no state is saved and nothing is sent.
///
///   Clear  · a warm sunlit glow over the sky by Day, a cool moonlit one at night (outdoors only)
///   Clouds · a clear overcast veil with heavy cloud banks (dusk grey by Day, deeper blue-black at night)
///   Rain   · the overcast veil plus dense, fast slanted rain; outdoors at night it replaces the ambient snow
///   Snow   · a lighter veil plus thick, bright snowfall (added on top of the ambient night snow)
///
/// Strength is set by <see cref="VeilAlpha"/>, <see cref="DropCount"/> and <see cref="FlakeCount"/>; it only tints the
/// backdrop (the screen's panels draw above this layer), and the self-check measures panel text under every state.
/// Indoor scenes show the veil at half strength and no rain, snow or glow (the panels are inside). States fade into each
/// other over about <see cref="FadeSeconds"/>. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops entirely in Clear or Clouds. Seeded, so self-check screenshots
/// match run to run.
/// </summary>
public partial class WeatherLayer : Control
{
    public const int SlotSeconds = 300;
    public const double CheckSeconds = 10;
    public const float FadeSeconds = 3f;

    private struct Drop { public Vector2 P; public float Len, Speed; }
    private struct Flake { public Vector2 P; public float R, Speed, Sway, Phase; }

    /// <summary>Rain streaks on screen at full rain (was 90 before the stronger-weather pass).</summary>
    public const int DropCount = 170;
    /// <summary>Weather snowflakes on screen at full snow (was 60).</summary>
    public const int FlakeCount = 120;

    /// <summary>The overcast veil's opacity at full cloud, outdoors (was 0.24 by Day, 0.26 at night).</summary>
    public static float VeilAlpha(ShellMode mode) => mode == ShellMode.Night ? 0.40f : 0.38f;
    private readonly Drop[] _drops = new Drop[DropCount];
    private readonly Flake[] _flakes = new Flake[FlakeCount];
    private float _cloud, _rain, _snow, _clear;
    private float _time;
    private double _motionElapsed;
    private Timer _clock;

    public WeatherKind Kind { get; private set; } = WeatherKind.Clear;
    public ShellMode Mode { get; private set; } = ShellMode.Day;
    public bool Outdoor { get; private set; } = true;
    /// <summary>True while the self-check holds one state; the clock is ignored until <see cref="Unpin"/>.</summary>
    public bool Pinned { get; private set; }
    /// <summary>True when the weather controller hit an error and fell back to <see cref="WeatherKind.Clear"/>.</summary>
    public bool FallbackActive { get; private set; }
    /// <summary>Unix-seconds source used by the weather schedule (replaceable in self-checks).</summary>
    public Func<long> ClockSource { get; set; } = () => (long)Time.GetUnixTimeFromSystem();
    /// <summary>Raised when <see cref="Kind"/> changes (the app hides the night snow under rain).</summary>
    public event Action Changed;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var rng = new RandomNumberGenerator { Seed = 1407 };
        for (int i = 0; i < DropCount; i++)
            _drops[i] = new Drop
            {
                P = new Vector2(rng.Randf(), rng.Randf()),
                Len = rng.RandfRange(13f, 24f),
                Speed = rng.RandfRange(1.30f, 2.00f),
            };
        for (int i = 0; i < FlakeCount; i++)
            _flakes[i] = new Flake
            {
                P = new Vector2(rng.Randf(), rng.Randf()),
                R = rng.RandfRange(1.6f, 3.6f),
                Speed = rng.RandfRange(0.07f, 0.14f),
                Sway = rng.RandfRange(8f, 18f),
                Phase = rng.Randf() * Mathf.Tau,
            };
        try
        {
            _clock = new Timer { Name = "WeatherClock", WaitTime = CheckSeconds, Autostart = true };
            _clock.Timeout += FollowClock;
            AddChild(_clock);
            if (!Pinned)
            {
                Apply(ForTime(ClockSource()), instant: true);
                FallbackActive = false;
            }
        }
        catch (Exception ex)
        {
            GD.PushWarning($"WeatherLayer failed to start ({ex.Message}); falling back to Clear.");
            FallbackToClear();
        }
    }

    /// <summary>The weather for a slot of the wall clock: Clear 40%, Clouds 30%, Rain 15%, Snow 15%.
    /// Same answer on every PC, with no server and no saved state.</summary>
    public static WeatherKind ForSlot(long slot)
    {
        ulong h = unchecked((ulong)slot * 0x9E3779B97F4A7C15UL);
        h ^= h >> 31;
        h = unchecked(h * 0xBF58476D1CE4E5B9UL);
        h ^= h >> 27;
        int roll = (int)(h % 100);
        return roll < 40 ? WeatherKind.Clear : roll < 70 ? WeatherKind.Clouds : roll < 85 ? WeatherKind.Rain : WeatherKind.Snow;
    }

    public static WeatherKind ForTime(long unixSeconds) => ForSlot(Math.DivRem(unixSeconds, SlotSeconds, out _));

    private void FollowClock()
    {
        if (Pinned) return;
        try
        {
            Apply(ForTime(ClockSource()), instant: false);
            FallbackActive = false;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"WeatherLayer clock read failed ({ex.Message}); falling back to Clear.");
            FallbackToClear();
        }
    }

    private void FallbackToClear()
    {
        FallbackActive = true;
        Apply(WeatherKind.Clear, instant: true);
    }

    /// <summary>Self-check only: holds one state so screenshots match run to run. No player control calls this.</summary>
    public void Pin(WeatherKind kind)
    {
        Pinned = true;
        Apply(kind, instant: true);
    }

    /// <summary>Hands the weather back to the clock.</summary>
    public void Unpin()
    {
        Pinned = false;
        FollowClock();
    }

    /// <summary>Called by <see cref="ShellApp"/> when the style or the scene changes.</summary>
    public void SetSurroundings(ShellMode mode, bool outdoor)
    {
        Mode = mode;
        Outdoor = outdoor;
        UpdateProcess();
        QueueRedraw();
    }

    private void Apply(WeatherKind kind, bool instant)
    {
        bool changed = kind != Kind;
        Kind = kind;
        if (instant) (_cloud, _rain, _snow, _clear) = Targets(kind);
        UpdateProcess();
        QueueRedraw();
        if (changed) Changed?.Invoke();
    }

    private static (float cloud, float rain, float snow, float clear) Targets(WeatherKind kind) => kind switch
    {
        WeatherKind.Clouds => (1f, 0f, 0f, 0f),
        WeatherKind.Rain => (1f, 1f, 0f, 0f),
        WeatherKind.Snow => (0.7f, 0f, 1f, 0f),
        _ => (0f, 0f, 0f, 1f),
    };

    private bool Settled
    {
        get
        {
            var (c, r, s, g) = Targets(Kind);
            return _cloud == c && _rain == r && _snow == s && _clear == g;
        }
    }

    /// <summary>True when rain or snow is falling here (outdoors), or a change is still fading in.</summary>
    public bool Falling => Outdoor && (_rain > 0f || _snow > 0f);

    private void UpdateProcess() => SetProcess(Falling || !Settled);

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        float dt = SceneBackdrop.MotionStep(ref _motionElapsed, delta);
        if (dt == 0f) return;
        _time += dt;
        var (tc, tr, ts, tg) = Targets(Kind);
        float fade = dt / FadeSeconds;
        _cloud = Mathf.MoveToward(_cloud, tc, fade);
        _rain = Mathf.MoveToward(_rain, tr, fade);
        _snow = Mathf.MoveToward(_snow, ts, fade);
        _clear = Mathf.MoveToward(_clear, tg, fade);
        if (Outdoor)
        {
            for (int i = 0; i < DropCount; i++)
            {
                ref var d = ref _drops[i];
                d.P.Y += d.Speed * dt;
                d.P.X -= d.Speed * 0.18f * dt;
                if (d.P.Y > 1.03f) { d.P.Y -= 1.06f; d.P.X = Mathf.PosMod(d.P.X + 0.37f, 1f); }
                if (d.P.X < -0.03f) d.P.X += 1.06f;
            }
            for (int i = 0; i < FlakeCount; i++)
            {
                ref var f = ref _flakes[i];
                f.P.Y += f.Speed * (0.7f + f.R * 0.2f) * dt;
                if (f.P.Y > 1.02f) f.P.Y -= 1.04f;
            }
        }
        UpdateProcess();
        QueueRedraw();
    }

    public override void _Draw()
    {
        var size = Size;
        bool night = Mode == ShellMode.Night;
        float indoor = Outdoor ? 1f : 0.5f;
        if (_clear > 0f && Outdoor)
        {
            // Sunlit (Day) or moonlit (night) sky: three soft bands that fade toward the horizon.
            var glow = night ? new Color(0.70f, 0.82f, 1f, 0.08f) : new Color(1f, 0.84f, 0.52f, 0.11f);
            glow.A *= _clear;
            DrawRect(new Rect2(0f, 0f, size.X, size.Y * 0.38f), glow);
            DrawRect(new Rect2(0f, 0f, size.X, size.Y * 0.24f), glow);
            DrawRect(new Rect2(0f, 0f, size.X, size.Y * 0.12f), glow);
        }
        if (_cloud > 0f)
        {
            var veil = night ? new Color(0.03f, 0.04f, 0.07f) : new Color(0.14f, 0.15f, 0.19f);
            veil.A = VeilAlpha(Mode) * _cloud * indoor;
            DrawRect(new Rect2(Vector2.Zero, size), veil);
            if (Outdoor)
            {
                var band = night ? new Color(0.16f, 0.21f, 0.30f, 0.24f) : new Color(0.32f, 0.34f, 0.40f, 0.24f);
                band.A *= _cloud;
                DrawRect(new Rect2(0f, 0f, size.X, size.Y * 0.24f), band);
                DrawRect(new Rect2(size.X * 0.08f, size.Y * 0.10f, size.X * 0.72f, size.Y * 0.12f), new Color(band.R, band.G, band.B, band.A * 0.85f));
                DrawRect(new Rect2(size.X * 0.28f, size.Y * 0.16f, size.X * 0.64f, size.Y * 0.10f), new Color(band.R, band.G, band.B, band.A * 0.70f));
            }
        }
        if (!Outdoor) return;
        if (_rain > 0f)
        {
            var color = night ? new Color(0.72f, 0.80f, 0.94f, 0.42f) : new Color(0.82f, 0.87f, 0.94f, 0.48f);
            color.A *= _rain;
            foreach (var d in _drops)
            {
                var head = new Vector2(d.P.X * size.X, d.P.Y * size.Y);
                DrawLine(head, head + new Vector2(d.Len * 0.18f, -d.Len), color, 1.6f, antialiased: true);
            }
        }
        if (_snow > 0f)
        {
            foreach (var f in _flakes)
            {
                float x = f.P.X * size.X + Mathf.Sin(_time * 0.8f + f.Phase) * f.Sway;
                var color = night ? new Color(0.90f, 0.94f, 1f, 0.44f + f.R * 0.09f) : new Color(0.94f, 0.92f, 0.90f, 0.40f + f.R * 0.08f);
                color.A *= _snow;
                DrawCircle(new Vector2(x, f.P.Y * size.Y), f.R, color, antialiased: true);
            }
        }
    }
}
