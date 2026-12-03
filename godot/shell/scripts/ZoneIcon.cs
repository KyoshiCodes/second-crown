using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living combat-zone icon for the Combat zone cards, drawn in code like the skill icons (no image assets).
/// Each one sits in its own opaque gold-rimmed well, so the same bright marks read on Day's dusk-brown cards and
/// Snowy night's slate cards:
///   Forest · a pine sways over a steady campfire with a faint ember
///   Mountain · a snow-capped peak and pass trail with a faint cloud behind the ridgeline
/// In Snowy night one flake drifts along the edge of the well. Motion advances at most 30 times per second (the
/// backdrop's <see cref="SceneBackdrop.MotionStep"/>) and stops while the icon is hidden. Purely visual: no state,
/// no requests.
/// </summary>
public partial class ZoneIcon : Control
{
    public const float Side = 64f;

    public BackdropZone Zone { get; }
    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public ZoneIcon() : this(BackdropZone.Forest) { }

    public ZoneIcon(BackdropZone zone)
    {
        Zone = zone;
        // Stagger the loops so the two cards do not move in lockstep.
        _time = (int)zone * 1.37f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Pine = new(0.47f, 0.77f, 0.40f);
    private static readonly Color Bark = new(0.66f, 0.45f, 0.26f);
    private static readonly Color Log = new(0.56f, 0.38f, 0.22f);
    private static readonly Color Flame = new(1.00f, 0.66f, 0.24f);
    private static readonly Color FlameCore = new(1.00f, 0.90f, 0.52f);
    private static readonly Color Rock = new(0.62f, 0.65f, 0.70f);
    private static readonly Color RockShade = new(0.48f, 0.51f, 0.57f);
    private static readonly Color Snow = new(0.94f, 0.96f, 1.00f);
    private static readonly Color Trail = new(0.29f, 0.19f, 0.12f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Zone == BackdropZone.Mountain ? Snow : Pine;
    public Color AccentColor => Zone == BackdropZone.Mountain ? Trail : Flame;
    public Color AccentBackgroundColor => Zone == BackdropZone.Mountain ? Rock : WellColor;

    /// <summary>The well's fill: the theme's field colour, so it follows the style.</summary>
    public Color WellColor => (GetThemeStylebox("normal", "LineEdit") as StyleBoxFlat)?.BgColor ?? Colors.Black;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged) { _well = null; QueueRedraw(); }
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        float dt = SceneBackdrop.MotionStep(ref _motionElapsed, delta);
        if (dt == 0f) return;
        _time += dt;
        QueueRedraw();
    }

    // ------------------------------------------------------------------ drawing

    private float S => Mathf.Min(Size.X, Size.Y);
    private Vector2 O => (Size - new Vector2(S, S)) / 2f;
    private Vector2 U(float x, float y) => O + new Vector2(x, y) * S;

    private static float Frac(float v) => v - Mathf.Floor(v);

    public override void _Draw()
    {
        if (_well == null)
        {
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 8, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));
        if (Zone == BackdropZone.Mountain) DrawMountain();
        else DrawForest();
        if (Mode() == ShellMode.Night) DrawWellSnow();
    }

    private void DrawForest()
    {
        // A pine on the left whose tiers sway a little at the tip.
        float sway = Mathf.Sin(_time * 0.65f) * 0.008f;
        DrawRect(new Rect2(U(0.31f, 0.70f), new Vector2(0.07f, 0.14f) * S), Bark);
        for (int i = 0; i < 3; i++)
        {
            float top = 0.16f + i * 0.17f, bottom = top + 0.28f, half = 0.13f + i * 0.04f;
            float tip = sway * (3 - i) / 3f;
            DrawColoredPolygon(new[] { U(0.345f + tip, top), U(0.345f + half, bottom), U(0.345f - half, bottom) },
                i == 1 ? Pine : Pine.Darkened(0.10f));
        }

        // Ground line and the campfire on the right.
        DrawRect(new Rect2(U(0.14f, 0.84f), new Vector2(0.72f, 0.03f) * S), Log.Darkened(0.2f));
        var fire = U(0.68f, 0.80f);
        float s = S;
        DrawSetTransform(fire, 0.35f, Vector2.One);
        DrawRect(new Rect2(-0.13f * s, -0.025f * s, 0.26f * s, 0.05f * s), Log);
        DrawSetTransform(fire, -0.35f, Vector2.One);
        DrawRect(new Rect2(-0.13f * s, -0.025f * s, 0.26f * s, 0.05f * s), Log.Darkened(0.12f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);

        // The flame flickers in height and leans with a slow breeze.
        float flick = 0.85f + 0.035f * Mathf.Sin(_time * 2.5f) * Mathf.Sin(_time * 1.2f + 1.1f);
        float lean = Mathf.Sin(_time * 0.9f) * 0.009f;
        float h = 0.26f * flick;
        DrawColoredPolygon(new[] { U(0.58f, 0.79f), U(0.62f, 0.79f - h * 0.55f), U(0.68f + lean, 0.79f - h),
            U(0.74f, 0.79f - h * 0.55f), U(0.78f, 0.79f) }, Flame);
        DrawColoredPolygon(new[] { U(0.63f, 0.79f), U(0.68f + lean * 0.7f, 0.79f - h * 0.6f), U(0.73f, 0.79f) }, FlameCore);

        // One ember rises and fades.
        float t = Frac(_time / 3.8f);
        var p = U(0.68f + Mathf.Sin(t * Mathf.Tau) * 0.02f, 0.57f - t * 0.24f);
        DrawCircle(p, Mathf.Max(0.8f, 0.012f * S), new Color(FlameCore, 0.18f * Mathf.Sin(t * Mathf.Pi)));
    }

    private void DrawMountain()
    {
        // Keep the cloud behind the peaks so it never masks the cap or pass trail.
        float c = Frac(_time / 16f);
        float cx = 0.10f + c * 0.68f;
        var cloud = new Color(0.86f, 0.89f, 0.94f, 0.24f * Mathf.Sin(c * Mathf.Pi));
        DrawCircle(U(cx, 0.30f), 0.05f * S, cloud, antialiased: true);
        DrawCircle(U(cx + 0.06f, 0.28f), 0.06f * S, cloud, antialiased: true);
        DrawCircle(U(cx + 0.12f, 0.31f), 0.045f * S, cloud, antialiased: true);

        // A distant shoulder behind the main peak.
        DrawColoredPolygon(new[] { U(0.50f, 0.86f), U(0.74f, 0.40f), U(0.92f, 0.86f) }, RockShade);
        DrawColoredPolygon(new[] { U(0.74f, 0.40f), U(0.80f, 0.52f), U(0.68f, 0.52f) }, Snow.Darkened(0.10f));
        // The main peak and its snow cap.
        DrawColoredPolygon(new[] { U(0.08f, 0.86f), U(0.42f, 0.20f), U(0.76f, 0.86f) }, Rock);
        DrawColoredPolygon(new[] { U(0.42f, 0.20f), U(0.56f, 0.47f), U(0.48f, 0.43f), U(0.42f, 0.49f), U(0.35f, 0.43f), U(0.28f, 0.47f) }, Snow);
        // A switchback trail winding up to the pass.
        DrawPolyline(new[] { U(0.30f, 0.83f), U(0.46f, 0.76f), U(0.34f, 0.68f), U(0.52f, 0.60f), U(0.60f, 0.62f) },
            Trail, 0.038f * S, true);

        // A glint crosses the cap every few seconds.
        float g = Frac(_time / 7.0f);
        if (g < 0.35f)
        {
            float k = g / 0.35f;
            DrawCircle(U(0.32f + 0.20f * k, 0.42f - 0.10f * Mathf.Sin(k * Mathf.Pi)), 0.025f * S,
                new Color(Colors.White, 0.10f * Mathf.Sin(k * Mathf.Pi)), antialiased: true);
        }
    }

    private void DrawWellSnow()
    {
        float x = 0.91f + Mathf.Sin(_time * 0.6f) * 0.007f;
        float t = Frac(_time * 0.050f);
        float y = 0.12f + t * 0.68f;
        DrawCircle(U(x, y), Mathf.Max(0.8f, 0.012f * S), new Color(0.92f, 0.95f, 1f, 0.18f * Mathf.Sin(t * Mathf.Pi)));
    }
}
