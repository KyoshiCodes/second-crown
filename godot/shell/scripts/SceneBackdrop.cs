using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>Which living background is behind the current screen.</summary>
public enum BackdropScene { Login, Hold, Research, Guild, Combat, Skills, Settings, Bank }

/// <summary>Combat background zone. Forest also serves Skills (woodcutting country).</summary>
public enum BackdropZone { Forest, Mountain }

/// <summary>
/// The living background behind every screen (child of <see cref="ShellApp"/>, below the snow, the weather and the screen).
/// Each sidebar section has its own scene, with a Day (dusk) and a Snowy night palette:
///
///   Login    · dusk/night valley, distant keep, lantern posts · leaves (day) or snow (night), twinkling stars
///   Hold     · courtyard: keep, curtain wall, swaying banners, torches · fireflies / motes, chimney smoke
///   Research · library/observatory: shelves, arched window on the sky · floating pages, twinkling stars
///   Guild    · great hall: pillars, long banners, hearth · rising embers, hearth flicker
///   Combat   · forest or mountain pass (<see cref="Zone"/>) · drifting mist, falling leaves or needles
///   Skills   · the forest zone, lighter mist
///   Settings · quiet study: draped window, wall shelf, desk and candle · a few faint motes, a steady candle
///   Bank     · vault / counting house: round vault door, strongroom shelves, counting table · soft gold glow,
///              lantern and candle flicker, drifting dust, coin glints
///
/// Everything is drawn in code (no image assets), in three layers:
///   * Still  · sky, silhouettes, furniture. Redrawn only when the scene, mode or window size changes.
///   * Motion · particles, lights, banners. Updated at most 30 times per second.
///   * Veil   · a fixed vignette that darkens the edges and pulls the whole scene down behind the panels.
/// Seeded random numbers, so self-check screenshots match run to run. Mouse input passes straight through.
/// Indoor scenes show the night snow through their windows; outdoor scenes use the shared <see cref="SnowLayer"/>.
/// </summary>
public partial class SceneBackdrop : Control
{
    public BackdropScene Scene { get; private set; } = BackdropScene.Login;
    public BackdropZone Zone { get; private set; } = BackdropZone.Forest;
    public ShellMode Mode { get; private set; } = ShellMode.Day;

    /// <summary>True when the scene is outside (the shared snowfall shows in Night mode).</summary>
    public bool Outdoor => Scene is BackdropScene.Login or BackdropScene.Hold or BackdropScene.Combat or BackdropScene.Skills;

    private enum MoteKind { Leaf, Firefly, Page, Ember, Mist, Dust, Smoke, WindowSnow, Sparkle }

    private struct Mote { public MoteKind Kind; public Vector2 P, V; public float R, Phase, Spin; public Color C; public Rect2 Window; }
    private struct Light { public Vector2 P; public float R; public Color C; public float Phase, Flicker, Alpha; }
    private struct Banner { public Vector2 Top; public float W, H, Sway; public Color Cloth, Trim; public float Phase; }
    private struct Star { public Vector2 P; public float R, Phase; }

    private readonly List<Mote> _motes = new();
    private readonly List<Light> _lights = new();
    private readonly List<Banner> _banners = new();
    private readonly List<Star> _stars = new();
    private readonly List<Rect2> _windows = new();
    private static readonly Vector2 VaultCenter = new(0.55f, 0.60f);
    private static readonly Vector2 CombatCamp = new(0.69f, 0.79f);
    private const float EmberTop = 0.60f;
    private const float EmberBottom = 0.82f;
    private static readonly Vector2[] Leaf = { new(-1f, 0f), new(0f, -0.45f), new(1f, 0f), new(0f, 0.45f) };
    private const int BannerSegments = 8;
    private readonly Vector2[] _bannerLeft = new Vector2[BannerSegments + 1];
    private readonly Vector2[] _bannerRight = new Vector2[BannerSegments + 1];
    private readonly Vector2[] _bannerCloth = new Vector2[(BannerSegments + 1) * 2 + 1];
    private Rect2 _starField;
    private Control _still, _motion;
    private ColorRect _fade;
    private Tween _sceneFade;
    private TextureRect _veil;
    private double _motionElapsed;
    private float _time;
    private Palette _pal;

    /// <summary>One soft white radial spot, tinted per draw: every glow is a single textured quad, no banding.</summary>
    private static readonly GradientTexture2D GlowTex = new()
    {
        Gradient = new Gradient
        {
            Colors = new[] { new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.35f), new Color(1f, 1f, 1f, 0f) },
            Offsets = new[] { 0f, 0.35f, 1f },
        },
        Fill = GradientTexture2D.FillEnum.Radial,
        FillFrom = new Vector2(0.5f, 0.5f),
        FillTo = new Vector2(1f, 0.5f),
        Width = 64,
        Height = 64,
    };

    private static void Glow(CanvasItem c, Vector2 at, float r, Color col) =>
        c.DrawTextureRect(GlowTex, new Rect2(at - new Vector2(r, r), new Vector2(r * 2f, r * 2f)), false, col);

    /// <summary>One scene's colours for the current mode.</summary>
    private readonly record struct Palette(
        Color SkyTop, Color SkyLow, Color Far, Color Mid, Color Near, Color Ground, Color Wall, Color Trim, Color Glow, Color Accent, float Veil);

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _still = Layer("Still");
        _still.Draw += PaintStill;
        _motion = Layer("Motion");
        _motion.Draw += PaintMotion;
        _veil = new TextureRect
        {
            Name = "Veil",
            Texture = new GradientTexture2D
            {
                Gradient = new Gradient
                {
                    Colors = new[] { new Color(0f, 0f, 0f, 0.10f), new Color(0f, 0f, 0f, 0.62f) },
                    Offsets = new[] { 0.25f, 1f },
                },
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.45f),
                FillTo = new Vector2(1.1f, 1.1f),
                Width = 128,
                Height = 128,
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _veil.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_veil);
        // A light fade behind the UI when the scene changes.
        _fade = new ColorRect { Name = "Fade", Color = new Color(0f, 0f, 0f, 0f), MouseFilter = MouseFilterEnum.Ignore };
        _fade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_fade);
        Resized += () =>
        {
            _still.QueueRedraw();
            _motion.QueueRedraw();
        };
        Configure();
    }

    private Control Layer(string name)
    {
        var c = new Control { Name = name, MouseFilter = MouseFilterEnum.Ignore };
        c.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(c);
        return c;
    }

    /// <summary>Shows a scene. Same scene and zone = no change.</summary>
    public void ShowScene(BackdropScene scene, BackdropZone? zone = null)
    {
        var z = zone ?? Zone;
        if (scene == Scene && z == Zone) return;
        Scene = scene;
        Zone = z;
        Configure();
        if (_fade != null)
        {
            _sceneFade?.Kill();
            _fade.Color = new Color(0f, 0f, 0f, 0.18f);
            _sceneFade = CreateTween();
            _sceneFade.TweenProperty(_fade, "color:a", 0f, 0.30f);
        }
    }

    public void SetMode(ShellMode mode)
    {
        if (mode == Mode && _pal.SkyTop.A > 0f) return;
        Mode = mode;
        Configure();
    }

    // ------------------------------------------------------------------ fixtures and particles

    /// <summary>Rebuilds the palette, the fixtures (lights, banners, windows, stars) and the particles.</summary>
    private void Configure()
    {
        if (_still == null) return;
        bool night = Mode == ShellMode.Night;
        _pal = PaletteFor(Scene, night);
        _veil.Modulate = new Color(1f, 1f, 1f, _pal.Veil);
        _motes.Clear(); _lights.Clear(); _banners.Clear(); _stars.Clear(); _windows.Clear();
        _starField = new Rect2();
        var rng = new RandomNumberGenerator { Seed = (ulong)(1000 + (int)Scene * 31 + (int)Zone * 7 + (night ? 3 : 0)) };
        Color lamp = night ? new Color(1f, 0.78f, 0.45f) : new Color(1f, 0.72f, 0.38f);

        switch (Scene)
        {
            case BackdropScene.Login:
                _starField = new Rect2(0f, 0f, 1f, 0.45f);
                Stars(rng, night ? 28 : 8);
                AddLight(0.11f, 0.66f, 0.055f, lamp, rng);
                AddLight(0.24f, 0.70f, 0.045f, lamp, rng);
                AddLight(0.83f, 0.41f, 0.018f, lamp, rng); // keep windows
                AddLight(0.87f, 0.385f, 0.014f, lamp, rng);
                AddLight(0.795f, 0.445f, 0.014f, lamp, rng);
                if (!night) Motes(rng, MoteKind.Leaf, 14);
                break;
            case BackdropScene.Hold:
                AddLight(0.17f, 0.52f, 0.05f, lamp, rng);
                AddLight(0.83f, 0.52f, 0.05f, lamp, rng);
                AddLight(0.493f, 0.36f, 0.014f, lamp, rng);
                AddLight(0.507f, 0.42f, 0.014f, lamp, rng);
                AddBanner(0.30f, 0.50f, 0.035f, 0.17f, new Color(0.45f, 0.10f, 0.10f), rng);
                AddBanner(0.70f, 0.50f, 0.035f, 0.17f, new Color(0.45f, 0.10f, 0.10f), rng);
                AddBanner(0.50f, 0.25f, 0.018f, 0.07f, new Color(0.14f, 0.30f, 0.18f), rng);
                Motes(rng, night ? MoteKind.Dust : MoteKind.Firefly, night ? 8 : 10);
                Motes(rng, MoteKind.Smoke, 4);
                break;
            case BackdropScene.Research:
                _windows.Add(new Rect2(0.38f, 0.10f, 0.24f, 0.46f));
                _starField = _windows[0];
                Stars(rng, night ? 20 : 8);
                AddLight(0.27f, 0.62f, 0.035f, lamp, rng);
                AddLight(0.73f, 0.62f, 0.035f, lamp, rng);
                Motes(rng, MoteKind.Page, 5);
                Motes(rng, MoteKind.Dust, 6);
                break;
            case BackdropScene.Guild:
                _windows.Add(new Rect2(0.43f, 0.08f, 0.14f, 0.30f));
                // Long banners sway gently and the hearth glows steadily, so the hall stays calm behind the roster.
                foreach (float x in new[] { 0.15f, 0.36f, 0.64f, 0.85f })
                    AddBanner(x, 0.06f, 0.045f, 0.34f, x < 0.5f ? new Color(0.34f, 0.11f, 0.13f) : new Color(0.15f, 0.20f, 0.30f), rng, sway: 1.5f);
                AddLight(0.50f, 0.80f, 0.125f, new Color(1f, 0.55f, 0.22f), rng, flicker: 0.02f, alpha: night ? 0.19f : 0.21f);
                AddLight(0.255f, 0.50f, 0.026f, lamp, rng, flicker: 0.02f, alpha: 0.20f);
                AddLight(0.745f, 0.50f, 0.026f, lamp, rng, flicker: 0.02f, alpha: 0.20f);
                Motes(rng, MoteKind.Ember, 5);
                break;
            case BackdropScene.Combat:
            case BackdropScene.Skills:
                bool combat = Scene == BackdropScene.Combat;
                bool forest = !combat || Zone == BackdropZone.Forest;
                if (night) { _starField = new Rect2(0f, 0f, 1f, 0.35f); Stars(rng, combat ? 14 : 20); }
                Motes(rng, MoteKind.Mist, forest ? 2 : 1);
                if (forest) Motes(rng, night ? MoteKind.Firefly : MoteKind.Leaf, combat ? 5 : night ? 7 : 10);
                else if (!night) Motes(rng, MoteKind.Dust, 4);
                if (combat)
                    AddLight(CombatCamp.X, CombatCamp.Y - 0.025f, 0.028f, new Color(1f, 0.58f, 0.25f), rng, flicker: 0.025f, alpha: 0.18f);
                break;
            case BackdropScene.Settings:
                _windows.Add(new Rect2(0.62f, 0.14f, 0.15f, 0.30f));
                AddLight(0.33f, 0.665f, 0.032f, lamp, rng, flicker: 0.006f, alpha: 0.18f);
                Motes(rng, MoteKind.Dust, 4);
                break;
            case BackdropScene.Bank:
                _windows.Add(new Rect2(0.855f, 0.10f, 0.08f, 0.20f));
                AddLight(0.30f, 0.335f, 0.032f, lamp, rng, flicker: 0.02f, alpha: 0.22f);
                AddLight(0.70f, 0.335f, 0.032f, lamp, rng, flicker: 0.02f, alpha: 0.22f);
                AddLight(0.79f, 0.640f, 0.026f, lamp, rng, flicker: 0.035f, alpha: 0.20f);
                Motes(rng, MoteKind.Dust, 7);
                Sparkles(rng);
                break;
        }
        bool study = Scene == BackdropScene.Settings;
        if (night)
            foreach (var w in _windows)
                for (int i = 0, n = study ? 4 : 9; i < n; i++)
                    _motes.Add(new Mote
                    {
                        Kind = MoteKind.WindowSnow,
                        Window = w,
                        P = new Vector2(w.Position.X + rng.Randf() * w.Size.X, w.Position.Y + rng.Randf() * w.Size.Y),
                        V = new Vector2(0f, rng.RandfRange(0.012f, 0.03f) * (study ? 0.65f : 1f)),
                        R = rng.RandfRange(0.8f, 1.8f),
                        C = new Color(0.92f, 0.95f, 1f, study ? 0.30f : 0.48f),
                        Phase = rng.Randf() * Mathf.Tau,
                    });
        _still.QueueRedraw();
        _motion.QueueRedraw();
    }

    private void AddLight(float x, float y, float r, Color c, RandomNumberGenerator rng, float flicker = 0.045f, float alpha = 0.30f) =>
        _lights.Add(new Light { P = new Vector2(x, y), R = r, C = c, Phase = rng.Randf() * Mathf.Tau, Flicker = flicker, Alpha = alpha });

    /// <summary>Coin piles where the Bank's glints catch the light: strongroom shelves, the counting table, the chests.</summary>
    private static readonly Vector2[] CoinSpots =
    {
        new(0.048f, 0.38f), new(0.131f, 0.56f), new(0.048f, 0.73f),
        new(0.227f, 0.74f), new(0.725f, 0.68f), new(0.905f, 0.675f),
    };

    private void Sparkles(RandomNumberGenerator rng)
    {
        foreach (var spot in CoinSpots)
            _motes.Add(new Mote
            {
                Kind = MoteKind.Sparkle,
                P = spot,
                R = rng.RandfRange(4f, 6f),
                Phase = rng.Randf() * Mathf.Tau,
                Spin = rng.RandfRange(0.45f, 0.75f),
                C = new Color(1f, 0.87f, 0.54f),
            });
    }

    private void AddBanner(float x, float y, float w, float h, Color cloth, RandomNumberGenerator rng, float sway = 3.5f) =>
        _banners.Add(new Banner { Top = new Vector2(x, y), W = w, H = h, Sway = sway, Cloth = cloth, Trim = ShellTheme.DeepGold, Phase = rng.Randf() * Mathf.Tau });

    private void Stars(RandomNumberGenerator rng, int n)
    {
        for (int i = 0; i < n; i++)
            _stars.Add(new Star
            {
                P = new Vector2(_starField.Position.X + rng.Randf() * _starField.Size.X, _starField.Position.Y + rng.Randf() * _starField.Size.Y),
                R = rng.RandfRange(0.6f, 1.6f),
                Phase = rng.Randf() * Mathf.Tau,
            });
    }

    private void Motes(RandomNumberGenerator rng, MoteKind kind, int n)
    {
        bool night = Mode == ShellMode.Night;
        for (int i = 0; i < n; i++)
        {
            var m = new Mote { Kind = kind, P = new Vector2(rng.Randf(), rng.Randf()), Phase = rng.Randf() * Mathf.Tau, Spin = rng.RandfRange(-1.2f, 1.2f) };
            switch (kind)
            {
                case MoteKind.Leaf:
                    m.V = new Vector2(rng.RandfRange(0.008f, 0.022f), rng.RandfRange(0.02f, 0.045f));
                    m.R = rng.RandfRange(2.5f, 4.5f);
                    m.C = new[] { new Color(0.78f, 0.42f, 0.16f), new Color(0.66f, 0.30f, 0.12f), new Color(0.82f, 0.62f, 0.22f) }[rng.RandiRange(0, 2)];
                    m.C.A = 0.5f;
                    break;
                case MoteKind.Firefly:
                    m.P.Y = rng.RandfRange(0.45f, 0.92f);
                    m.R = rng.RandfRange(1.4f, 2.4f);
                    m.C = new Color(0.86f, 1f, 0.55f);
                    break;
                case MoteKind.Page:
                    m.V = new Vector2(rng.RandfRange(0.004f, 0.012f), -rng.RandfRange(0.006f, 0.016f));
                    m.R = rng.RandfRange(5f, 8f);
                    m.C = night ? new Color(0.80f, 0.84f, 0.92f, 0.27f) : new Color(0.93f, 0.86f, 0.70f, 0.32f);
                    break;
                case MoteKind.Ember:
                    m.P = new Vector2(rng.RandfRange(0.46f, 0.54f), rng.RandfRange(EmberTop, EmberBottom));
                    m.V = new Vector2(0f, -rng.RandfRange(0.018f, 0.038f));
                    m.R = rng.RandfRange(1.1f, 1.8f);
                    m.C = new Color(1f, rng.RandfRange(0.45f, 0.75f), 0.21f);
                    break;
                case MoteKind.Mist:
                    m.P.Y = rng.RandfRange(0.62f, 0.9f);
                    m.V = new Vector2(rng.RandfRange(0.004f, 0.01f) * (rng.Randf() < 0.5f ? -1f : 1f), 0f);
                    m.R = rng.RandfRange(0.22f, 0.38f);
                    m.C = night ? new Color(0.62f, 0.70f, 0.84f, 0.07f) : new Color(0.86f, 0.74f, 0.62f, 0.06f);
                    break;
                case MoteKind.Dust:
                    m.V = new Vector2(rng.RandfRange(-0.004f, 0.004f), rng.RandfRange(-0.006f, 0.002f));
                    m.R = rng.RandfRange(0.8f, 1.6f);
                    m.C = new Color(1f, 0.92f, 0.75f, 0.35f);
                    break;
                case MoteKind.Smoke:
                    m.P = new Vector2(rng.Randf() < 0.5f ? 0.415f : 0.585f, rng.Randf());
                    m.V = new Vector2(0.004f, -rng.RandfRange(0.012f, 0.02f));
                    m.R = rng.RandfRange(6f, 10f);
                    m.C = night ? new Color(0.70f, 0.74f, 0.82f, 0.10f) : new Color(0.55f, 0.48f, 0.42f, 0.12f);
                    break;
            }
            if (Scene == BackdropScene.Combat)
            {
                m.C.A *= 0.65f;
                m.V *= 0.70f;
            }
            if (Scene == BackdropScene.Settings)
            {
                m.C.A *= 0.45f;
                m.V *= 0.50f;
            }
            _motes.Add(m);
        }
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        float dt = MotionStep(ref _motionElapsed, delta);
        if (dt == 0f) return;
        _time += dt;
        for (int i = 0; i < _motes.Count; i++)
        {
            var m = _motes[i];
            switch (m.Kind)
            {
                case MoteKind.Leaf:
                    m.P += new Vector2(m.V.X + Mathf.Sin(_time * 0.9f + m.Phase) * 0.012f, m.V.Y) * dt;
                    if (m.P.Y > 1.05f) { m.P.Y = -0.05f; m.P.X = Mathf.PosMod(m.P.X - 0.3f, 1f); }
                    if (m.P.X > 1.05f) m.P.X = -0.05f;
                    break;
                case MoteKind.Page:
                    m.P += m.V * dt;
                    if (m.P.Y < -0.05f) { m.P.Y = 1.02f; m.P.X = Mathf.PosMod(m.P.X + 0.37f, 1f); }
                    if (m.P.X > 1.05f) m.P.X = -0.05f;
                    break;
                case MoteKind.Ember:
                    m.P += new Vector2(Mathf.Sin(_time * 1.6f + m.Phase) * 0.005f, m.V.Y) * dt;
                    if (m.P.Y < EmberTop) m.P.Y = EmberBottom;
                    break;
                case MoteKind.Mist:
                    m.P.X += m.V.X * dt;
                    if (m.P.X > 1.4f) m.P.X = -0.4f;
                    if (m.P.X < -0.4f) m.P.X = 1.4f;
                    break;
                case MoteKind.Dust:
                    m.P += m.V * dt;
                    m.P = new Vector2(Mathf.PosMod(m.P.X, 1f), Mathf.PosMod(m.P.Y, 1f));
                    break;
                case MoteKind.Smoke:
                    m.P += new Vector2(m.V.X + Mathf.Sin(_time * 0.6f + m.Phase) * 0.003f, m.V.Y) * dt;
                    if (m.P.Y < -0.05f) { m.P.Y = 0.30f; m.P.X = m.P.X < 0.5f ? 0.415f : 0.585f; }
                    break;
                case MoteKind.WindowSnow:
                    m.P.Y += m.V.Y * dt;
                    if (m.P.Y > m.Window.End.Y) m.P.Y = m.Window.Position.Y;
                    break;
            }
            _motes[i] = m;
        }
        _motion.QueueRedraw();
    }

    // Decorative motion advances at its own rate. Skip catch-up after a long frame.
    internal static float MotionStep(ref double elapsed, double delta)
    {
        const double interval = 1.0 / 30.0;
        elapsed += delta;
        if (elapsed < interval) return 0f;
        double remainder = elapsed % interval;
        float step = (float)System.Math.Min(elapsed - remainder, interval * 2);
        elapsed = remainder;
        return step * 0.65f;
    }

    // ------------------------------------------------------------------ palettes

    private static Palette PaletteFor(BackdropScene scene, bool night)
    {
        bool indoor = scene is BackdropScene.Research or BackdropScene.Guild or BackdropScene.Settings or BackdropScene.Bank;
        if (indoor)
            return night
                ? new Palette(new Color(0.10f, 0.12f, 0.18f), new Color(0.16f, 0.19f, 0.27f), new Color(0.08f, 0.10f, 0.15f),
                    new Color(0.11f, 0.13f, 0.19f), new Color(0.06f, 0.07f, 0.11f), new Color(0.05f, 0.06f, 0.09f),
                    new Color(0.13f, 0.15f, 0.21f), new Color(0.20f, 0.23f, 0.30f), new Color(1f, 0.76f, 0.45f), new Color(0.55f, 0.66f, 0.85f), 0.95f)
                : new Palette(new Color(0.30f, 0.20f, 0.24f), new Color(0.62f, 0.38f, 0.24f), new Color(0.13f, 0.09f, 0.07f),
                    new Color(0.17f, 0.12f, 0.09f), new Color(0.09f, 0.065f, 0.05f), new Color(0.07f, 0.05f, 0.04f),
                    new Color(0.19f, 0.14f, 0.10f), new Color(0.27f, 0.20f, 0.14f), new Color(1f, 0.70f, 0.38f), new Color(0.84f, 0.66f, 0.30f), 0.92f);
        return night
            ? new Palette(new Color(0.04f, 0.06f, 0.12f), new Color(0.17f, 0.22f, 0.33f), new Color(0.15f, 0.19f, 0.28f),
                new Color(0.10f, 0.13f, 0.20f), new Color(0.06f, 0.08f, 0.13f), new Color(0.48f, 0.54f, 0.65f),
                new Color(0.12f, 0.15f, 0.22f), new Color(0.20f, 0.24f, 0.32f), new Color(1f, 0.78f, 0.45f), new Color(0.80f, 0.86f, 0.96f), 0.95f)
            : new Palette(new Color(0.17f, 0.11f, 0.20f), new Color(0.66f, 0.40f, 0.25f), new Color(0.36f, 0.22f, 0.22f),
                new Color(0.22f, 0.14f, 0.14f), new Color(0.12f, 0.08f, 0.07f), new Color(0.15f, 0.11f, 0.07f),
                new Color(0.25f, 0.18f, 0.14f), new Color(0.34f, 0.25f, 0.18f), new Color(1f, 0.72f, 0.38f), new Color(0.98f, 0.70f, 0.38f), 0.9f);
    }

    // ------------------------------------------------------------------ still layer

    private Vector2 _size;
    private Vector2 P(float x, float y) => new(x * _size.X, y * _size.Y);

    private void PaintStill()
    {
        _size = _still.Size;
        var c = _still;
        var p = _pal;
        bool night = Mode == ShellMode.Night;
        switch (Scene)
        {
            case BackdropScene.Login:
                Sky(c, p.SkyTop, p.SkyLow, 0.62f);
                if (night) Moon(c, P(0.68f, 0.16f), 26f);
                else Sun(c, P(0.30f, 0.60f), 80f, p.Accent);
                Ridge(c, 0.50f, 0.07f, 3.1f, p.Far);
                Keep(c, 0.82f, 0.47f, 0.09f, p.Mid);
                Ridge(c, 0.62f, 0.05f, 7.7f, p.Mid);
                Ridge(c, 0.74f, 0.04f, 11.3f, p.Near);
                if (night) Ridge(c, 0.86f, 0.015f, 5.2f, p.Ground.Darkened(0.35f));
                foreach (float x in new[] { 0.11f, 0.24f }) Post(c, x, x < 0.2f ? 0.66f : 0.70f, p.Near.Darkened(0.4f));
                break;
            case BackdropScene.Hold:
                Sky(c, p.SkyTop, p.SkyLow, 0.55f);
                if (night) Moon(c, P(0.22f, 0.14f), 20f);
                Ridge(c, 0.42f, 0.04f, 2.3f, p.Far);
                Keep(c, 0.50f, 0.50f, 0.16f, p.Mid);
                CurtainWall(c, 0.52f, p.Wall, p.Trim);
                // courtyard floor
                Rect(c, 0f, 0.80f, 1f, 0.20f, night ? p.Ground.Darkened(0.55f) : p.Ground);
                for (int i = 0; i < 9; i++) c.DrawLine(P(0f, 0.80f + i * 0.025f), P(1f, 0.80f + i * 0.025f), new Color(0f, 0f, 0f, 0.12f), 1f);
                foreach (float x in new[] { 0.17f, 0.83f }) Post(c, x, 0.52f, p.Wall.Darkened(0.4f), bracket: true);
                Well(c, 0.50f, 0.78f, p.Trim);
                break;
            case BackdropScene.Research:
                Rect(c, 0f, 0f, 1f, 1f, p.Wall);
                Stones(c, p.Wall.Darkened(0.25f));
                ArchWindow(c, _windows[0], night ? new Color(0.05f, 0.07f, 0.14f) : p.SkyTop, night ? new Color(0.12f, 0.16f, 0.27f) : p.SkyLow, p.Trim);
                if (!night) Sun(c, P(0.50f, 0.52f), 40f, p.Accent);
                Shelves(c, 0.02f, 0.30f, p);
                Shelves(c, 0.68f, 0.30f, p);
                Rect(c, 0f, 0.86f, 1f, 0.14f, p.Ground);
                Telescope(c, 0.50f, 0.66f, p.Trim);
                foreach (float x in new[] { 0.27f, 0.73f }) Candle(c, x, 0.62f, p.Trim);
                break;
            case BackdropScene.Guild:
                Rect(c, 0f, 0f, 1f, 1f, p.Wall);
                Stones(c, p.Wall.Darkened(0.25f));
                foreach (var w in _windows) ArchWindow(c, w, night ? new Color(0.05f, 0.07f, 0.14f) : p.SkyTop, night ? new Color(0.12f, 0.16f, 0.27f) : p.SkyLow, p.Trim);
                foreach (float x in new[] { 0.05f, 0.255f, 0.50f, 0.745f, 0.95f })
                    if (x != 0.50f) Pillar(c, x, p.Mid, p.Trim);
                Rect(c, 0f, 0.86f, 1f, 0.14f, p.Ground);
                Hearth(c, 0.50f, 0.86f, p);
                foreach (float x in new[] { 0.255f, 0.745f }) Post(c, x, 0.50f, p.Mid.Darkened(0.3f), bracket: true);
                break;
            case BackdropScene.Combat:
            case BackdropScene.Skills:
                bool forest = Scene == BackdropScene.Skills || Zone == BackdropZone.Forest;
                Sky(c, p.SkyTop, p.SkyLow, 0.60f);
                if (night) Moon(c, P(0.78f, 0.15f), 22f);
                if (forest)
                {
                    Ridge(c, 0.46f, 0.05f, 1.7f, p.Far);
                    Pines(c, 0.58f, 0.10f, 18, 4.1f, p.Mid);
                    Pines(c, 0.72f, 0.16f, 12, 8.3f, p.Near);
                    Rect(c, 0f, 0.86f, 1f, 0.14f, night ? p.Ground.Darkened(0.68f) : p.Near.Darkened(0.4f));
                    Pines(c, 0.98f, 0.42f, 5, 2.9f, p.Near.Darkened(0.5f));
                }
                else
                {
                    Peaks(c, 0.30f, 0.30f, 5, 1.3f, p.Far, night ? new Color(0.64f, 0.71f, 0.82f) : new Color(0.74f, 0.58f, 0.50f));
                    Peaks(c, 0.67f, 0.20f, 4, 6.1f, p.Mid, night ? new Color(0.52f, 0.58f, 0.69f) : new Color(0.55f, 0.40f, 0.36f));
                    Ridge(c, 0.85f, 0.035f, 9.7f, p.Near);
                    Rect(c, 0f, 0.88f, 1f, 0.12f, night ? p.Ground.Darkened(0.68f) : p.Near.Darkened(0.4f));
                }
                if (Scene == BackdropScene.Combat) Camp(c, CombatCamp.X, CombatCamp.Y, p.Near.Darkened(0.3f), p.Trim);
                break;
            case BackdropScene.Settings:
                Rect(c, 0f, 0f, 1f, 1f, p.Wall.Darkened(0.1f));
                // wood panelling on the lower wall
                Rect(c, 0f, 0.58f, 1f, 0.42f, p.Mid.Darkened(0.15f));
                for (int i = 0; i < 14; i++) c.DrawLine(P(i / 14f, 0.58f), P(i / 14f, 1f), new Color(0f, 0f, 0f, 0.18f), 2f);
                ArchWindow(c, _windows[0], night ? new Color(0.05f, 0.07f, 0.14f) : p.SkyTop, night ? new Color(0.12f, 0.16f, 0.27f) : p.SkyLow, p.Trim);
                // light shaft from the window
                var sw = _windows[0];
                c.DrawColoredPolygon(new[] { P(sw.Position.X, sw.End.Y), P(sw.End.X, sw.End.Y), P(sw.End.X - 0.02f, 1f), P(sw.Position.X - 0.18f, 1f) },
                    new Color(night ? new Color(0.6f, 0.7f, 0.9f) : p.Accent, night ? 0.035f : 0.045f));
                Drapes(c, sw, p, night);
                WallShelf(c, 0.40f, 0.30f, p);
                Desk(c, 0.33f, 0.70f, p);
                Candle(c, 0.33f, 0.665f, p.Trim);
                break;
            case BackdropScene.Bank:
            {
                Rect(c, 0f, 0f, 1f, 1f, p.Wall);
                Stones(c, p.Wall.Darkened(0.25f));
                ArchWindow(c, _windows[0], night ? new Color(0.05f, 0.07f, 0.14f) : p.SkyTop, night ? new Color(0.12f, 0.16f, 0.27f) : p.SkyLow, p.Trim);
                var bw = _windows[0];
                foreach (float t in new[] { 0.25f, 0.75f })
                    c.DrawLine(P(bw.Position.X + bw.Size.X * t, bw.Position.Y + bw.Size.Y * 0.18f), P(bw.Position.X + bw.Size.X * t, bw.End.Y), p.Trim.Darkened(0.3f), 2f);
                Color gold = ShellTheme.DeepGold.Darkened(night ? 0.42f : 0.22f);
                VaultDoor(c, VaultCenter.X, VaultCenter.Y, 0.20f, p, gold);
                Glow(c, VaultCenter * _size, _size.Y * 0.26f, new Color(1f, 0.76f, 0.40f, 0.10f));
                Strongroom(c, 0.02f, 0.23f, p, gold);
                Rect(c, 0f, 0.86f, 1f, 0.14f, p.Ground);
                for (int i = 0; i < 12; i++) c.DrawLine(P(i / 12f, 0.86f), P(i / 12f - 0.03f, 1f), new Color(0f, 0f, 0f, 0.14f), 1f);
                Chest(c, 0.30f, 0.86f, 0.075f, gold);
                Chest(c, 0.62f, 0.86f, 0.06f, gold);
                CountingTable(c, 0.82f, 0.70f, p, gold);
                Candle(c, 0.79f, 0.640f, p.Trim);
                foreach (float x in new[] { 0.30f, 0.70f }) HangingLantern(c, x, 0.335f, p.Trim);
                break;
            }
        }
    }

    // ------------------------------------------------------------------ bank fixtures

    private void VaultDoor(CanvasItem c, float x, float y, float radius, Palette p, Color gold)
    {
        var at = P(x, y);
        float r = radius * _size.Y;
        // stone surround and the recess
        c.DrawCircle(at, r * 1.16f, p.Mid.Lightened(0.04f), antialiased: true);
        c.DrawCircle(at, r * 1.05f, new Color(0f, 0f, 0f, 0.45f), antialiased: true);
        c.DrawCircle(at, r, p.Trim.Darkened(0.30f), antialiased: true);
        c.DrawArc(at, r * 0.97f, 0f, Mathf.Tau, 64, gold, 3f, true);
        c.DrawCircle(at, r * 0.78f, p.Trim.Darkened(0.42f), antialiased: true);
        c.DrawArc(at, r * 0.78f, 0f, Mathf.Tau, 64, new Color(gold, 0.6f), 2f, true);
        // rim bolts
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.Tau / 16f;
            c.DrawCircle(at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.88f, Mathf.Max(2f, r * 0.03f), gold.Darkened(0.15f), antialiased: true);
        }
        // the wheel: six spokes round a hub
        for (int i = 0; i < 6; i++)
        {
            float a = i * Mathf.Tau / 6f + 0.26f;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            c.DrawLine(at + d * r * 0.10f, at + d * r * 0.42f, gold, Mathf.Max(3f, r * 0.04f), true);
            c.DrawCircle(at + d * r * 0.44f, Mathf.Max(3f, r * 0.045f), gold.Lightened(0.08f), antialiased: true);
        }
        c.DrawArc(at, r * 0.34f, 0f, Mathf.Tau, 48, gold, Mathf.Max(2f, r * 0.03f), true);
        c.DrawCircle(at, r * 0.11f, gold.Lightened(0.1f), antialiased: true);
        // hinges on the left
        foreach (float dy in new[] { -0.55f, 0.55f })
            c.DrawRect(new Rect2(at + new Vector2(-r * 1.12f, dy * r - r * 0.07f), new Vector2(r * 0.22f, r * 0.14f)), p.Trim.Darkened(0.15f));
    }

    private void CoinStack(CanvasItem c, float x, float baseY, int coins, Color gold)
    {
        var at = P(x, baseY);
        for (int i = 0; i < coins; i++)
            c.DrawRect(new Rect2(at + new Vector2(-6f, -3.2f * (i + 1)), new Vector2(12f, 3f)), i % 2 == 0 ? gold : gold.Darkened(0.12f));
        c.DrawRect(new Rect2(at + new Vector2(-6f, -3.2f * coins - 1f), new Vector2(12f, 1.2f)), gold.Lightened(0.25f));
    }

    private void Strongroom(CanvasItem c, float x, float w, Palette p, Color gold)
    {
        Rect(c, x, 0.22f, w, 0.64f, p.Mid);
        for (int s = 0; s < 3; s++)
        {
            float y = 0.40f + s * 0.18f;
            Rect(c, x, y, w, 0.012f, p.Trim);
            // one small chest and a few coin stacks per shelf
            float cx = x + w * (s % 2 == 0 ? 0.68f : 0.30f);
            Chest(c, cx, y, 0.045f, gold);
            foreach (var (fx, n) in new[] { (0.12f, 5 + s), (0.48f, 3 + s * 2), (0.90f, 4) })
                if (Mathf.Abs(x + w * fx - cx) > 0.035f) CoinStack(c, x + w * fx, y, n, gold);
        }
    }

    private void Chest(CanvasItem c, float x, float baseY, float w, Color gold)
    {
        float h = w * _size.X / Mathf.Max(_size.Y, 1f) * 0.55f;
        var wood = new Color(0.30f, 0.18f, 0.10f).Darkened(Mode == ShellMode.Night ? 0.45f : 0.2f);
        Rect(c, x - w / 2, baseY - h, w, h, wood);
        Rect(c, x - w / 2, baseY - h * 1.32f, w, h * 0.34f, wood.Lightened(0.08f));
        foreach (float t in new[] { 0.18f, 0.82f })
            Rect(c, x - w / 2 + w * t - 0.002f, baseY - h * 1.32f, 0.004f, h * 1.32f, gold);
        Rect(c, x - 0.004f, baseY - h * 1.02f, 0.008f, h * 0.30f, gold.Lightened(0.15f));
    }

    private void CountingTable(CanvasItem c, float x, float y, Palette p, Color gold)
    {
        var col = p.Near.Lightened(0.06f);
        Rect(c, x - 0.15f, y, 0.30f, 0.022f, col);
        Rect(c, x - 0.14f, y + 0.022f, 0.016f, 0.14f, col);
        Rect(c, x + 0.124f, y + 0.022f, 0.016f, 0.14f, col);
        // an open ledger book
        c.DrawColoredPolygon(new[] { P(x - 0.035f, y), P(x + 0.005f, y - 0.006f), P(x + 0.045f, y), P(x + 0.005f, y + 0.002f) },
            new Color(0.88f, 0.82f, 0.68f).Darkened(Mode == ShellMode.Night ? 0.5f : 0.25f));
        CoinStack(c, x - 0.095f, y, 4, gold);
        CoinStack(c, x - 0.065f, y, 7, gold);
        CoinStack(c, x + 0.085f, y, 5, gold);
        // balance scales
        var trim = p.Trim.Darkened(0.1f);
        float sx = x + 0.115f;
        c.DrawLine(P(sx, y), P(sx, y - 0.09f), trim, 3f);
        c.DrawLine(P(sx - 0.035f, y - 0.085f), P(sx + 0.035f, y - 0.095f), trim, 3f);
        foreach (var (px, py) in new[] { (sx - 0.035f, y - 0.085f), (sx + 0.035f, y - 0.095f) })
        {
            c.DrawLine(P(px, py), P(px - 0.012f, py + 0.04f), new Color(trim, 0.7f), 1f);
            c.DrawLine(P(px, py), P(px + 0.012f, py + 0.04f), new Color(trim, 0.7f), 1f);
            c.DrawColoredPolygon(new[] { P(px - 0.016f, py + 0.04f), P(px + 0.016f, py + 0.04f), P(px, py + 0.05f) }, gold.Darkened(0.1f));
        }
    }

    private void HangingLantern(CanvasItem c, float x, float y, Color trim)
    {
        var col = trim.Darkened(0.15f);
        var at = P(x, y);
        c.DrawLine(P(x, 0f), at + new Vector2(0f, -20f), new Color(col, 0.8f), 2f);
        c.DrawColoredPolygon(new[] { at + new Vector2(-8f, -14f), at + new Vector2(8f, -14f), at + new Vector2(5f, -20f), at + new Vector2(-5f, -20f) }, col);
        c.DrawRect(new Rect2(at + new Vector2(-7f, -14f), new Vector2(14f, 22f)), new Color(1f, 0.74f, 0.40f, 0.22f)); // lit glass
        c.DrawRect(new Rect2(at + new Vector2(-7f, -14f), new Vector2(14f, 22f)), col, false, 2f);
        c.DrawLine(at + new Vector2(0f, -14f), at + new Vector2(0f, 8f), new Color(col, 0.7f), 1f);
        c.DrawRect(new Rect2(at + new Vector2(-8f, 8f), new Vector2(16f, 3f)), col);
    }

    private void Sky(CanvasItem c, Color top, Color low, float horizon)
    {
        c.DrawPolygon(new[] { P(0, 0), P(1, 0), P(1, horizon), P(0, horizon) }, new[] { top, top, low, low });
        c.DrawRect(new Rect2(P(0, horizon), P(1, 1f - horizon)), low);
    }

    private void Rect(CanvasItem c, float x, float y, float w, float h, Color col) => c.DrawRect(new Rect2(P(x, y), P(w, h)), col);

    private static float Noise(float x, float seed) =>
        Mathf.Sin(x * 6.3f + seed) * 0.55f + Mathf.Sin(x * 13.7f + seed * 2.1f) * 0.3f + Mathf.Sin(x * 31.1f + seed * 0.7f) * 0.15f;

    private void Ridge(CanvasItem c, float baseY, float amp, float seed, Color col)
    {
        const int n = 48;
        var pts = new Vector2[n + 3];
        for (int i = 0; i <= n; i++) { float x = i / (float)n; pts[i] = P(x, baseY - amp * Noise(x, seed)); }
        pts[n + 1] = P(1, 1);
        pts[n + 2] = P(0, 1);
        c.DrawColoredPolygon(pts, col);
    }

    private void Peaks(CanvasItem c, float baseY, float height, int count, float seed, Color col, Color cap)
    {
        var pts = new List<Vector2> { P(0, 1), P(0, baseY + height * 0.6f) };
        var caps = new List<Vector2[]>();
        for (int i = 0; i < count; i++)
        {
            float x0 = i / (float)count, x1 = (i + 1) / (float)count;
            float top = baseY + height * 0.25f * (0.5f + 0.5f * Mathf.Sin(seed + i * 2.4f));
            float tx = Mathf.Lerp(x0, x1, 0.45f + 0.15f * Mathf.Sin(seed * 3f + i));
            float valley = baseY + height * (0.55f + 0.2f * Mathf.Sin(seed + i));
            pts.Add(P(tx, top));
            pts.Add(P(x1, valley));
            float capH = height * 0.16f;
            caps.Add(new[] { P(tx, top), P(tx + 0.045f, top + capH), P(tx + 0.015f, top + capH * 0.8f), P(tx - 0.01f, top + capH * 1.05f), P(tx - 0.04f, top + capH) });
        }
        pts.Add(P(1, 1));
        c.DrawColoredPolygon(pts.ToArray(), col);
        foreach (var cp in caps) c.DrawColoredPolygon(cp, new Color(cap, 0.55f));
    }

    private void Pines(CanvasItem c, float baseY, float height, int count, float seed, Color col)
    {
        for (int i = 0; i < count; i++)
        {
            float x = (i + 0.5f + 0.35f * Mathf.Sin(seed * 5f + i * 1.9f)) / count;
            float h = height * (0.75f + 0.35f * (0.5f + 0.5f * Mathf.Sin(seed + i * 3.3f)));
            float w = h * 0.42f * _size.Y / _size.X;
            c.DrawRect(new Rect2(P(x - w * 0.06f, baseY - h * 0.15f), P(w * 0.12f, h * 0.2f)), col.Darkened(0.2f));
            for (int t = 0; t < 3; t++)
            {
                float ty = baseY - h * (0.12f + t * 0.28f);
                float tw = w * (1f - t * 0.25f);
                c.DrawColoredPolygon(new[] { P(x - tw / 2, ty), P(x + tw / 2, ty), P(x, ty - h * 0.42f) }, col);
            }
        }
    }

    private void Keep(CanvasItem c, float cx, float baseY, float w, Color col)
    {
        float aspect = _size.X / Mathf.Max(_size.Y, 1f);
        float h = w * aspect * 1.05f;
        Rect(c, cx - w * 0.42f, baseY - h * 0.55f, w * 0.84f, h * 0.55f + 0.02f, col);
        Rect(c, cx - w * 0.16f, baseY - h * 0.95f, w * 0.32f, h * 0.95f, col);
        Rect(c, cx - w * 0.52f, baseY - h * 0.75f, w * 0.17f, h * 0.75f, col);
        Rect(c, cx + w * 0.35f, baseY - h * 0.75f, w * 0.17f, h * 0.75f, col);
        foreach (var (x0, x1, top) in new[] { (cx - w * 0.52f, cx - w * 0.35f, baseY - h * 0.75f), (cx + w * 0.35f, cx + w * 0.52f, baseY - h * 0.75f), (cx - w * 0.16f, cx + w * 0.16f, baseY - h * 0.95f) })
            for (float x = x0; x < x1 - 0.001f; x += (x1 - x0) / 3f)
                Rect(c, x, top - 0.012f, (x1 - x0) / 6f, 0.013f, col);
        // flag pole on the tall tower
        c.DrawLine(P(cx, baseY - h * 0.95f), P(cx, baseY - h * 1.12f), col, 2f);
    }

    private void CurtainWall(CanvasItem c, float top, Color wall, Color trim)
    {
        Rect(c, 0f, top, 1f, 0.80f - top, wall);
        for (int i = 0; i < 40; i++) Rect(c, i / 40f, top - 0.022f, 0.5f / 40f, 0.023f, wall);
        for (int row = 0; row < 7; row++)
        {
            float y = top + 0.035f + row * 0.04f;
            c.DrawLine(P(0, y), P(1, y), new Color(0f, 0f, 0f, 0.16f), 1f);
            for (int i = 0; i < 22; i++) { float x = (i + (row % 2) * 0.5f) / 22f; c.DrawLine(P(x, y), P(x, y + 0.04f), new Color(0f, 0f, 0f, 0.12f), 1f); }
        }
        // gate arch in the middle
        var arch = new List<Vector2> { P(0.455f, 0.80f) };
        for (int i = 0; i <= 12; i++) { float a = Mathf.Pi + i * Mathf.Pi / 12f; arch.Add(P(0.5f + Mathf.Cos(a) * 0.045f, 0.63f + Mathf.Sin(a) * 0.07f)); }
        arch.Add(P(0.545f, 0.80f));
        c.DrawColoredPolygon(arch.ToArray(), new Color(0f, 0f, 0f, 0.45f));
        c.DrawPolyline(arch.ToArray(), new Color(trim, 0.6f), 2f, true);
    }

    private void Post(CanvasItem c, float x, float y, Color col, bool bracket = false)
    {
        if (bracket)
        {
            c.DrawLine(P(x, y + 0.04f), P(x, y + 0.012f), col, 4f);
            c.DrawRect(new Rect2(P(x, y) - new Vector2(4f, 6f), new Vector2(8f, 12f)), col.Lightened(0.15f));
            return;
        }
        c.DrawLine(P(x, y), P(x, 1f), col, 4f);
        c.DrawRect(new Rect2(P(x, y) - new Vector2(6f, 9f), new Vector2(12f, 16f)), col.Lightened(0.1f));
    }

    private void Well(CanvasItem c, float x, float y, Color trim)
    {
        float w = 0.05f;
        Rect(c, x - w / 2, y - 0.04f, w, 0.04f, trim.Darkened(0.35f));
        c.DrawLine(P(x - w / 2, y - 0.04f), P(x - w / 2, y - 0.10f), trim.Darkened(0.2f), 3f);
        c.DrawLine(P(x + w / 2, y - 0.04f), P(x + w / 2, y - 0.10f), trim.Darkened(0.2f), 3f);
        c.DrawColoredPolygon(new[] { P(x - w * 0.7f, y - 0.10f), P(x + w * 0.7f, y - 0.10f), P(x, y - 0.135f) }, trim.Darkened(0.3f));
    }

    private void Stones(CanvasItem c, Color line)
    {
        var col = new Color(line, 0.35f);
        for (int row = 0; row < 18; row++)
        {
            float y = row / 18f;
            c.DrawLine(P(0, y), P(1, y), col, 1f);
            for (int i = 0; i < 16; i++) { float x = (i + (row % 2) * 0.5f) / 16f; c.DrawLine(P(x, y), P(x, y + 1f / 18f), col, 1f); }
        }
    }

    private void ArchWindow(CanvasItem c, Rect2 r, Color top, Color low, Color trim)
    {
        float archH = r.Size.X * 0.5f * _size.X / Mathf.Max(_size.Y, 1f);
        var pts = new List<Vector2>();
        for (int i = 0; i <= 16; i++)
        {
            float a = Mathf.Pi + i * Mathf.Pi / 16f;
            pts.Add(P(r.Position.X + r.Size.X * 0.5f + Mathf.Cos(a) * r.Size.X * 0.5f, r.Position.Y + archH + Mathf.Sin(a) * archH));
        }
        pts.Add(P(r.End.X, r.End.Y));
        pts.Add(P(r.Position.X, r.End.Y));
        var cols = new Color[pts.Count];
        for (int i = 0; i < pts.Count; i++) cols[i] = top.Lerp(low, Mathf.Clamp((pts[i].Y / _size.Y - r.Position.Y) / r.Size.Y, 0f, 1f));
        c.DrawPolygon(pts.ToArray(), cols);
        var rim = new List<Vector2>(pts) { pts[0] };
        c.DrawPolyline(rim.ToArray(), trim, 5f, true);
        // mullions
        c.DrawLine(P(r.Position.X + r.Size.X * 0.5f, r.Position.Y), P(r.Position.X + r.Size.X * 0.5f, r.End.Y), trim, 3f);
        c.DrawLine(P(r.Position.X, r.Position.Y + r.Size.Y * 0.55f), P(r.End.X, r.Position.Y + r.Size.Y * 0.55f), trim, 3f);
        Rect(c, r.Position.X - 0.01f, r.End.Y, r.Size.X + 0.02f, 0.015f, trim);
    }

    private void Shelves(CanvasItem c, float x, float w, Palette p)
    {
        Rect(c, x, 0.12f, w, 0.74f, p.Mid);
        var rng = new RandomNumberGenerator { Seed = (ulong)(x * 1000f) + 7 };
        var spines = new[] { new Color(0.42f, 0.14f, 0.12f), new Color(0.16f, 0.26f, 0.20f), new Color(0.20f, 0.22f, 0.36f), new Color(0.46f, 0.36f, 0.18f), new Color(0.30f, 0.20f, 0.14f) };
        for (int s = 0; s < 6; s++)
        {
            float y = 0.15f + s * 0.12f;
            Rect(c, x, y + 0.10f, w, 0.012f, p.Trim);
            float bx = x + 0.008f;
            while (bx < x + w - 0.02f)
            {
                float bw = rng.RandfRange(0.006f, 0.014f), bh = rng.RandfRange(0.06f, 0.095f);
                Rect(c, bx, y + 0.10f - bh, bw, bh, spines[rng.RandiRange(0, spines.Length - 1)].Darkened(Mode == ShellMode.Night ? 0.45f : 0.25f));
                bx += bw + 0.002f;
            }
        }
    }

    private void Telescope(CanvasItem c, float x, float y, Color trim)
    {
        var col = trim.Darkened(0.2f);
        c.DrawLine(P(x, y), P(x - 0.02f, 0.86f), col, 3f);
        c.DrawLine(P(x, y), P(x + 0.02f, 0.86f), col, 3f);
        c.DrawLine(P(x - 0.035f, y + 0.03f), P(x + 0.04f, y - 0.06f), col, 9f);
        c.DrawLine(P(x + 0.04f, y - 0.06f), P(x + 0.055f, y - 0.078f), col.Lightened(0.15f), 12f);
    }

    private void Candle(CanvasItem c, float x, float y, Color trim)
    {
        c.DrawRect(new Rect2(P(x, y) + new Vector2(-3f, 2f), new Vector2(6f, 16f)), new Color(0.90f, 0.85f, 0.72f));
        c.DrawRect(new Rect2(P(x, y) + new Vector2(-9f, 18f), new Vector2(18f, 4f)), trim);
    }

    private void Pillar(CanvasItem c, float x, Color col, Color trim)
    {
        Rect(c, x - 0.03f, 0f, 0.06f, 0.86f, col);
        Rect(c, x - 0.036f, 0.80f, 0.072f, 0.06f, col.Lightened(0.06f));
        Rect(c, x - 0.036f, 0.0f, 0.072f, 0.04f, col.Lightened(0.06f));
        c.DrawLine(P(x - 0.012f, 0.04f), P(x - 0.012f, 0.80f), new Color(0f, 0f, 0f, 0.2f), 2f);
        c.DrawLine(P(x + 0.012f, 0.04f), P(x + 0.012f, 0.80f), new Color(0f, 0f, 0f, 0.2f), 2f);
        c.DrawLine(P(x - 0.036f, 0.04f), P(x + 0.036f, 0.04f), new Color(trim, 0.5f), 2f);
    }

    private void Hearth(CanvasItem c, float x, float floor, Palette p)
    {
        Rect(c, x - 0.13f, floor - 0.26f, 0.26f, 0.26f, p.Mid.Lightened(0.05f));
        Rect(c, x - 0.15f, floor - 0.28f, 0.30f, 0.03f, p.Trim);
        Rect(c, x - 0.085f, floor - 0.17f, 0.17f, 0.17f, new Color(0.03f, 0.02f, 0.02f));
        // a still ember bed, so the hearth reads in both styles without a brighter flicker
        Rect(c, x - 0.07f, floor - 0.045f, 0.14f, 0.03f, new Color(0.42f, 0.16f, 0.06f));
        Rect(c, x - 0.05f, floor - 0.04f, 0.10f, 0.015f, new Color(0.62f, 0.28f, 0.08f));
        // log pile
        c.DrawLine(P(x - 0.05f, floor - 0.02f), P(x + 0.05f, floor - 0.035f), new Color(0.25f, 0.15f, 0.08f), 8f);
        c.DrawLine(P(x - 0.05f, floor - 0.035f), P(x + 0.05f, floor - 0.02f), new Color(0.30f, 0.18f, 0.10f), 8f);
    }

    private void Camp(CanvasItem c, float x, float y, Color col, Color trim)
    {
        c.DrawColoredPolygon(new[] { P(x + 0.06f, y + 0.02f), P(x + 0.16f, y + 0.02f), P(x + 0.11f, y - 0.10f) }, col);
        c.DrawLine(P(x + 0.11f, y - 0.10f), P(x + 0.11f, y - 0.14f), col, 2f);
        c.DrawLine(P(x - 0.02f, y + 0.015f), P(x + 0.02f, y), new Color(0.25f, 0.15f, 0.08f), 5f);
        c.DrawLine(P(x - 0.02f, y), P(x + 0.02f, y + 0.015f), new Color(0.30f, 0.18f, 0.10f), 5f);
    }

    private void Desk(CanvasItem c, float x, float y, Palette p)
    {
        var col = p.Near.Lightened(0.05f);
        Rect(c, x - 0.16f, y, 0.32f, 0.025f, col);
        Rect(c, x - 0.15f, y + 0.025f, 0.02f, 0.30f, col);
        Rect(c, x + 0.13f, y + 0.025f, 0.02f, 0.30f, col);
        Rect(c, x + 0.04f, y - 0.03f, 0.07f, 0.03f, p.Trim.Darkened(0.2f)); // book stack
        Rect(c, x + 0.05f, y - 0.05f, 0.05f, 0.02f, new Color(0.42f, 0.14f, 0.12f).Darkened(0.3f));
    }

    /// <summary>Two still drapes either side of the study window, tied back at two thirds of its height.</summary>
    private void Drapes(CanvasItem c, Rect2 w, Palette p, bool night)
    {
        Color cloth = (night ? new Color(0.20f, 0.17f, 0.24f) : new Color(0.34f, 0.13f, 0.12f)).Darkened(0.25f);
        float top = w.Position.Y - 0.02f, tie = w.Position.Y + w.Size.Y * 0.66f, bottom = w.End.Y + 0.05f;
        c.DrawLine(P(w.Position.X - 0.045f, top), P(w.End.X + 0.045f, top), p.Trim.Darkened(0.2f), 3f);
        foreach (float side in new[] { -1f, 1f })
        {
            float edge = side < 0 ? w.Position.X : w.End.X;
            float outer = edge + side * 0.04f, inner = edge - side * 0.012f;
            c.DrawColoredPolygon(new[] { P(outer, top), P(inner, top), P(edge + side * 0.004f, tie), P(inner + side * 0.008f, bottom), P(outer, bottom) }, cloth);
            c.DrawLine(P((outer + inner) / 2f, top), P((outer + edge) / 2f, bottom), new Color(0f, 0f, 0f, 0.22f), 1.5f);
            c.DrawCircle(P(edge + side * 0.01f, tie), 3f, p.Trim.Darkened(0.1f), antialiased: true);
        }
    }

    /// <summary>A short shelf of books on the study wall.</summary>
    private void WallShelf(CanvasItem c, float x, float y, Palette p)
    {
        Color wood = p.Near.Lightened(0.06f);
        Rect(c, x - 0.10f, y, 0.20f, 0.012f, wood);
        Color[] spines = { new(0.38f, 0.15f, 0.12f), new(0.20f, 0.26f, 0.20f), new(0.42f, 0.32f, 0.16f), new(0.22f, 0.22f, 0.34f) };
        float bx = x - 0.092f;
        for (int i = 0; i < 9; i++)
        {
            float w = 0.010f + (i * 7 % 3) * 0.003f, h = 0.045f + (i * 5 % 4) * 0.006f;
            Rect(c, bx, y - h, w, h, spines[i % spines.Length].Darkened(Mode == ShellMode.Night ? 0.55f : 0.35f));
            bx += w + 0.003f;
        }
    }

    private void Moon(CanvasItem c, Vector2 at, float r)
    {
        Glow(c, at, r * 4f, new Color(0.75f, 0.82f, 1f, 0.16f));
        c.DrawCircle(at, r, new Color(0.82f, 0.87f, 0.96f, 0.65f), antialiased: true);
        c.DrawCircle(at + new Vector2(r * 0.3f, -r * 0.15f), r * 0.85f, new Color(_pal.SkyTop, 0.55f));
    }

    private void Sun(CanvasItem c, Vector2 at, float r, Color col)
    {
        Glow(c, at, r * 2f, new Color(col, 0.20f));
    }

    // ------------------------------------------------------------------ motion layer

    private bool InsideWindow(Rect2 window, Vector2 at, float radius)
    {
        var bounds = new Rect2(window.Position * _size, window.Size * _size);
        if (!bounds.Grow(-radius).HasPoint(at)) return false;
        float archRadius = bounds.Size.X * 0.5f;
        var archCenter = bounds.Position + new Vector2(archRadius, archRadius);
        float insetRadius = archRadius - radius;
        return at.Y >= archCenter.Y || at.DistanceSquaredTo(archCenter) < insetRadius * insetRadius;
    }

    private void PaintMotion()
    {
        _size = _motion.Size;
        var c = _motion;
        bool night = Mode == ShellMode.Night;

        foreach (var s in _stars)
        {
            var at = P(s.P.X, s.P.Y);
            if (Scene == BackdropScene.Research && !InsideWindow(_starField, at, s.R)) continue;
            float a = 0.32f + 0.11f * Mathf.Sin(_time * 0.85f + s.Phase);
            c.DrawCircle(at, s.R, new Color(0.92f, 0.95f, 1f, a * (night ? 1f : 0.45f)), antialiased: true);
        }

        foreach (var m in _motes)
        {
            var at = P(m.P.X, m.P.Y);
            switch (m.Kind)
            {
                case MoteKind.Leaf:
                    c.DrawSetTransform(at, _time * m.Spin + m.Phase, Vector2.One * m.R);
                    c.DrawColoredPolygon(Leaf, m.C);
                    c.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                    break;
                case MoteKind.Firefly:
                {
                    var wander = at + new Vector2(Mathf.Sin(_time * 0.7f + m.Phase) * 14f, Mathf.Cos(_time * 0.9f + m.Phase * 1.7f) * 8f);
                    float a = (0.28f + 0.19f * Mathf.Sin(_time * 1.1f + m.Phase)) * m.C.A;
                    Glow(c, wander, m.R * 4f, new Color(m.C, a * 0.35f));
                    c.DrawCircle(wander, m.R, new Color(m.C, a));
                    break;
                }
                case MoteKind.Page:
                {
                    float bob = Mathf.Sin(_time * 1.1f + m.Phase) * 3f;
                    c.DrawSetTransform(at + new Vector2(0f, bob), Mathf.Sin(_time * 0.5f + m.Phase) * 0.28f, new Vector2(1f, 0.85f + 0.15f * Mathf.Sin(_time * 1.3f + m.Phase)));
                    c.DrawRect(new Rect2(-m.R, -m.R * 0.65f, m.R * 2f, m.R * 1.3f), m.C);
                    c.DrawLine(new Vector2(0f, -m.R * 0.65f), new Vector2(0f, m.R * 0.65f), new Color(0f, 0f, 0f, 0.15f), 1f);
                    c.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                    break;
                }
                case MoteKind.Ember:
                {
                    float life = Mathf.Clamp((m.P.Y - EmberTop) / (EmberBottom - EmberTop), 0f, 1f);
                    float a = Mathf.Sin(life * Mathf.Pi) * m.C.A;
                    c.DrawCircle(at, m.R, new Color(m.C, a));
                    break;
                }
                case MoteKind.Mist:
                {
                    var spread = new Vector2(2.3f, 0.40f) * (m.R * _size.Y);
                    c.DrawTextureRect(GlowTex, new Rect2(at - spread, spread * 2f), false, m.C);
                    break;
                }
                case MoteKind.Dust:
                    c.DrawCircle(at, m.R, new Color(m.C, m.C.A * (0.5f + 0.5f * Mathf.Sin(_time * 0.8f + m.Phase))));
                    break;
                case MoteKind.Smoke:
                {
                    float rise = Mathf.Clamp((0.30f - m.P.Y) / 0.35f, 0f, 1f);
                    c.DrawCircle(at, m.R * (1f + rise * 2.2f), new Color(m.C, m.C.A * (1f - rise)));
                    break;
                }
                case MoteKind.Sparkle:
                {
                    float a = 0.18f + 0.12f * Mathf.Sin(_time * m.Spin + m.Phase);
                    Glow(c, at, m.R, new Color(m.C, a));
                    break;
                }
                case MoteKind.WindowSnow:
                    at.X += Mathf.Sin(_time * 0.8f + m.Phase) * 2f;
                    if (InsideWindow(m.Window, at, m.R))
                        c.DrawCircle(at, m.R, m.C, antialiased: true);
                    break;
            }
        }

        foreach (var b in _banners) PaintBanner(c, b);

        foreach (var l in _lights)
        {
            float f = 1f + l.Flicker * Mathf.Sin(_time * 2.8f + l.Phase);
            var at = P(l.P.X, l.P.Y);
            float r = l.R * _size.Y * f;
            Glow(c, at, r * 1.6f, new Color(l.C, l.Alpha));
            c.DrawCircle(at, Mathf.Clamp(r * 0.10f, 1.6f, 5f), new Color(l.C.Lightened(0.18f), 0.69f), antialiased: true);
        }
    }

    private void PaintBanner(CanvasItem c, Banner b)
    {
        const int seg = BannerSegments;
        float w = b.W * _size.X, h = b.H * _size.Y;
        var top = P(b.Top.X, b.Top.Y);
        var left = _bannerLeft;
        var right = _bannerRight;
        for (int i = 0; i <= seg; i++)
        {
            float t = i / (float)seg;
            float sway = Mathf.Sin(_time + b.Phase + t * 2.4f) * b.Sway * t;
            left[i] = top + new Vector2(-w / 2 + sway, t * h);
            right[i] = top + new Vector2(w / 2 + sway, t * h);
            _bannerCloth[i] = left[i];
            _bannerCloth[2 * seg + 2 - i] = right[i];
        }
        // swallow-tail at the bottom
        _bannerCloth[seg + 1] = left[seg] + new Vector2(w / 2, -h * 0.12f);
        c.DrawColoredPolygon(_bannerCloth, b.Cloth);
        c.DrawPolyline(left, new Color(b.Trim, 0.8f), 2f, true);
        c.DrawPolyline(right, new Color(b.Trim, 0.8f), 2f, true);
        c.DrawLine(top + new Vector2(-w * 0.65f, 0f), top + new Vector2(w * 0.65f, 0f), b.Trim.Darkened(0.2f), 4f);
        // a small crown device in the cloth
        var mid = (left[seg / 3] + right[seg / 3]) / 2f;
        float s = w * 0.28f;
        c.DrawColoredPolygon(new[] { mid + new Vector2(-s, s * 0.6f), mid + new Vector2(-s, -s * 0.4f), mid + new Vector2(-s * 0.4f, 0f), mid + new Vector2(0f, -s * 0.7f),
            mid + new Vector2(s * 0.4f, 0f), mid + new Vector2(s, -s * 0.4f), mid + new Vector2(s, s * 0.6f) }, new Color(b.Trim, 0.85f));
    }
}
