using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living skill icon, drawn in code like the backdrops (no image assets). Each one sits in its own dark
/// well with a gold rim, so the same bright marks read on Day's dusk-brown cards and Snowy night's slate cards:
///   Farming · a sprout sways and spreads its leaves
///   Woodcutting · a tree sheds an autumn leaf that drifts down
///   Mining · a pickaxe eases toward the rock with two faint sparks
///   Fishing · a fish leaps from rippling water and splashes back
///   Combat · a sword sways on guard with a glint running up the blade
///   Research · an open book turns a page
/// In Snowy night sparse flakes drift near the edges of the well. Motion advances at most 30 times per second (the backdrop's
/// <see cref="SceneBackdrop.MotionStep"/>) and stops while the icon is hidden. Purely visual: no state, no requests.
/// </summary>
public partial class SkillIcon : Control
{
    public const float Side = 64f;

    public SkillsView.Kind Kind { get; }
    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public SkillIcon() : this(SkillsView.Kind.Farming) { }

    public SkillIcon(SkillsView.Kind kind)
    {
        Kind = kind;
        // Stagger the loops so the grid does not move in lockstep.
        _time = (int)kind * 0.73f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Leaf = new(0.50f, 0.86f, 0.40f);
    private static readonly Color Canopy = new(0.42f, 0.74f, 0.36f);
    private static readonly Color Autumn = new(1.00f, 0.72f, 0.30f);
    private static readonly Color Bark = new(0.66f, 0.45f, 0.26f);
    private static readonly Color Soil = new(0.52f, 0.36f, 0.22f);
    private static readonly Color Steel = new(0.86f, 0.89f, 0.94f);
    private static readonly Color Rock = new(0.62f, 0.65f, 0.70f);
    private static readonly Color Parchment = new(0.96f, 0.91f, 0.78f);
    private static readonly Color Ink = new(0.45f, 0.35f, 0.26f);
    private static readonly Color Spark = new(1.00f, 0.88f, 0.42f);
    private static readonly Color FishScale = new(0.74f, 0.90f, 1.00f);
    private static readonly Color Water = new(0.32f, 0.60f, 0.86f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Kind switch
    {
        SkillsView.Kind.Farming => Leaf,
        SkillsView.Kind.Woodcutting => Canopy,
        SkillsView.Kind.Mining => Steel,
        SkillsView.Kind.Fishing => FishScale,
        SkillsView.Kind.Combat => Steel,
        _ => Parchment,
    };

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
        switch (Kind)
        {
            case SkillsView.Kind.Farming: DrawSprout(); break;
            case SkillsView.Kind.Woodcutting: DrawTree(); break;
            case SkillsView.Kind.Mining: DrawPickaxe(); break;
            case SkillsView.Kind.Fishing: DrawFish(); break;
            case SkillsView.Kind.Combat: DrawSword(); break;
            default: DrawBook(); break;
        }
        if (Mode() == ShellMode.Night) DrawWellSnow();
    }

    private void DrawSprout()
    {
        float sway = Mathf.Sin(_time * 1.1f) * 0.018f;
        float open = 0.90f + Mathf.Sin(_time * 1.3f) * 0.10f;
        DrawRect(new Rect2(U(0.18f, 0.80f), new Vector2(0.64f, 0.08f) * S), Soil);
        DrawCircle(U(0.30f, 0.80f), 0.05f * S, Soil);
        DrawCircle(U(0.70f, 0.80f), 0.05f * S, Soil);
        var baseP = U(0.5f, 0.80f);
        var top = U(0.5f + sway, 0.35f);
        DrawLine(baseP, top, Leaf, Mathf.Max(2f, 0.05f * S), true);
        float len = 0.20f * S * open;
        for (int side = -1; side <= 1; side += 2)
        {
            var dir = new Vector2(side, -0.55f - 0.25f * (1f - open)).Normalized();
            var perp = new Vector2(-dir.Y, dir.X) * len * 0.38f;
            var mid = top + dir * len * 0.5f;
            DrawColoredPolygon(new[] { top, mid + perp, top + dir * len, mid - perp }, Leaf);
        }
        DrawCircle(top, 0.035f * S, Leaf, antialiased: true);
    }

    private void DrawTree()
    {
        DrawRect(new Rect2(U(0.45f, 0.52f), new Vector2(0.10f, 0.32f) * S), Bark);
        DrawRect(new Rect2(U(0.24f, 0.83f), new Vector2(0.52f, 0.04f) * S), Soil);
        float breathe = 1f + Mathf.Sin(_time) * 0.012f;
        DrawCircle(U(0.36f, 0.45f), 0.15f * S * breathe, Canopy.Darkened(0.12f));
        DrawCircle(U(0.64f, 0.45f), 0.15f * S * breathe, Canopy.Darkened(0.12f));
        DrawCircle(U(0.50f, 0.33f), 0.21f * S * breathe, Canopy);
        // One autumn leaf drifting down from the canopy's edge.
        float t = Frac(_time / 4.6f);
        float alpha = Mathf.SmoothStep(0f, 0.16f, t) * (1f - Mathf.SmoothStep(0.75f, 1f, t));
        var p = U(0.66f + t * 0.12f + Mathf.Sin(t * Mathf.Tau) * 0.045f, 0.48f + t * 0.33f);
        float angle = Mathf.Sin(t * Mathf.Tau) * 0.50f;
        DrawSetTransform(p, angle, Vector2.One);
        float r = 0.06f * S;
        DrawColoredPolygon(new[] { new Vector2(0, -r), new Vector2(r * 0.6f, 0), new Vector2(0, r), new Vector2(-r * 0.6f, 0) },
            new Color(Autumn, 0.58f * alpha));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawPickaxe()
    {
        DrawColoredPolygon(new[] { U(0.52f, 0.86f), U(0.58f, 0.62f), U(0.72f, 0.56f), U(0.88f, 0.66f), U(0.90f, 0.86f) }, Rock);
        DrawPolyline(new[] { U(0.62f, 0.70f), U(0.70f, 0.66f), U(0.76f, 0.74f) }, Rock.Darkened(0.35f), 1.5f, true);
        // Ease through a small swing and rest on the rock.
        float t = Frac(_time / 3.0f);
        float swing = Mathf.SmoothStep(0f, 0.50f, t) * (1f - Mathf.SmoothStep(0.50f, 0.78f, t));
        float angle = Mathf.Lerp(0.95f, 0.25f, swing);
        var pivot = U(0.26f, 0.84f);
        DrawSetTransform(pivot, angle, Vector2.One);
        float s = S;
        DrawLine(Vector2.Zero, new Vector2(0, -0.50f * s), Bark, Mathf.Max(2f, 0.05f * s), true);
        var head = new[] { new Vector2(-0.22f * s, -0.38f * s), new Vector2(-0.10f * s, -0.49f * s), new Vector2(0, -0.52f * s),
            new Vector2(0.10f * s, -0.49f * s), new Vector2(0.22f * s, -0.38f * s) };
        DrawPolyline(head, Steel, Mathf.Max(2.5f, 0.06f * s), true);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        if (t >= 0.72f && t < 0.94f)
        {
            float k = (t - 0.72f) / 0.22f;
            var hit = U(0.66f, 0.56f);
            for (int i = 0; i < 2; i++)
            {
                var dir = Vector2.Up.Rotated(-0.50f + i * 0.85f);
                DrawCircle(hit + dir * k * 0.11f * s, Mathf.Max(1f, 0.018f * s), new Color(Spark, 0.48f * Mathf.Sin(k * Mathf.Pi)));
            }
        }
    }

    private void DrawFish()
    {
        float s = S;
        // Two rippling water lines across the bottom of the well.
        for (int line = 0; line < 2; line++)
        {
            float y = 0.74f + line * 0.09f;
            var pts = new Vector2[9];
            for (int i = 0; i < pts.Length; i++)
            {
                float x = 0.14f + i * 0.09f;
                pts[i] = U(x, y + Mathf.Sin(_time * 2.0f + x * 11f + line * 1.3f) * 0.012f);
            }
            DrawPolyline(pts, line == 0 ? Water : Water.Darkened(0.20f), Mathf.Max(1.5f, 0.035f * s), true);
        }
        // The fish leaps over the water one way, turns, and leaps back; it is mid-air for the whole loop so the mark is
        // always drawn.
        float phase = Frac(_time / 7.2f);
        bool back = phase >= 0.5f;
        float leg = back ? (phase - 0.5f) * 2f : phase * 2f;
        float k = Mathf.SmoothStep(0f, 1f, leg);
        float dir = back ? -1f : 1f;
        float x0 = back ? Mathf.Lerp(0.72f, 0.28f, k) : Mathf.Lerp(0.28f, 0.72f, k);
        float y0 = 0.64f - Mathf.Sin(k * Mathf.Pi) * 0.34f;
        float angle = dir * Mathf.Lerp(-0.75f, 0.75f, k);
        DrawSetTransform(U(x0, y0), angle, new Vector2(dir, 1f));
        float L = 0.17f * s, H = 0.075f * s;
        DrawColoredPolygon(new[] { new Vector2(L, 0), new Vector2(L * 0.35f, -H), new Vector2(-L * 0.45f, -H * 0.80f),
            new Vector2(-L * 0.75f, 0), new Vector2(-L * 0.45f, H * 0.80f), new Vector2(L * 0.35f, H) }, FishScale);
        float flick = Mathf.Sin(_time * 7f) * 0.20f * H;
        DrawColoredPolygon(new[] { new Vector2(-L * 0.70f, 0), new Vector2(-L * 1.10f, -H + flick), new Vector2(-L * 1.10f, H + flick) }, FishScale);
        DrawCircle(new Vector2(L * 0.55f, -H * 0.20f), Mathf.Max(1f, 0.018f * s), Ink);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        // A small splash where it left the water.
        if (leg < 0.22f)
        {
            float p = leg / 0.22f;
            float takeoff = back ? 0.72f : 0.28f;
            for (int i = -1; i <= 1; i += 2)
                DrawCircle(U(takeoff + i * p * 0.08f, 0.70f - Mathf.Sin(p * Mathf.Pi) * 0.08f), Mathf.Max(1f, 0.02f * s),
                    new Color(Colors.White, 0.45f * (1f - p)));
        }
    }

    private void DrawSword()
    {
        float s = S;
        float bob = Mathf.Sin(_time * 1.0f) * 0.04f;
        DrawSetTransform(U(0.5f, 0.52f), Mathf.Pi / 4f + bob, Vector2.One);
        DrawColoredPolygon(new[] { new Vector2(-0.045f * s, 0.10f * s), new Vector2(-0.045f * s, -0.36f * s), new Vector2(0, -0.44f * s),
            new Vector2(0.045f * s, -0.36f * s), new Vector2(0.045f * s, 0.10f * s) }, Steel);
        DrawLine(new Vector2(0, 0.08f * s), new Vector2(0, -0.38f * s), Steel.Darkened(0.30f), 1f, true);
        DrawRect(new Rect2(-0.16f * s, 0.10f * s, 0.32f * s, 0.055f * s), ShellTheme.DeepGold);
        DrawRect(new Rect2(-0.03f * s, 0.155f * s, 0.06f * s, 0.16f * s), Bark);
        DrawCircle(new Vector2(0, 0.35f * s), 0.045f * s, ShellTheme.BrightGold);
        float t = Frac(_time / 4.4f);
        if (t < 0.45f)
        {
            float k = t / 0.45f;
            var p = new Vector2(0, Mathf.Lerp(0.06f, -0.38f, k) * s);
            float a = Mathf.Sin(k * Mathf.Pi);
            DrawCircle(p, 0.038f * s, new Color(Colors.White, 0.30f * a), antialiased: true);
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawBook()
    {
        var cover = new Color(0.62f, 0.30f, 0.22f);
        DrawColoredPolygon(new[] { U(0.10f, 0.40f), U(0.5f, 0.47f), U(0.90f, 0.40f), U(0.90f, 0.80f), U(0.5f, 0.86f), U(0.10f, 0.80f) }, cover);
        DrawColoredPolygon(new[] { U(0.14f, 0.36f), U(0.5f, 0.43f), U(0.5f, 0.80f), U(0.14f, 0.74f) }, Parchment);
        DrawColoredPolygon(new[] { U(0.86f, 0.36f), U(0.5f, 0.43f), U(0.5f, 0.80f), U(0.86f, 0.74f) }, Parchment.Darkened(0.06f));
        for (int i = 0; i < 4; i++)
        {
            float y = 0.48f + i * 0.07f;
            DrawLine(U(0.20f, y), U(0.44f, y + 0.035f), Ink, 1f, true);
            DrawLine(U(0.56f, y + 0.035f), U(0.80f, y), Ink, 1f, true);
        }
        // A page lifts from the right and settles on the left, then the book rests.
        float t = Frac(_time / 4.8f);
        if (t < 0.4f)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / 0.4f);
            float edge = 0.5f + 0.36f * Mathf.Cos(Mathf.Pi * p);
            float lift = Mathf.Sin(Mathf.Pi * p) * 0.07f;
            if (Mathf.Abs(edge - 0.5f) > 0.008f)
            {
                var page = new[] { U(0.5f, 0.43f), U(edge, 0.36f - lift), U(edge, 0.74f - lift), U(0.5f, 0.80f) };
                DrawColoredPolygon(page, Parchment.Darkened(0.06f));
                DrawPolyline(page, Ink, 1f, true);
            }
        }
        DrawLine(U(0.5f, 0.43f), U(0.5f, 0.82f), Ink, 1.5f, true);
    }

    private void DrawWellSnow()
    {
        for (int i = 0; i < 2; i++)
        {
            float x = 0.09f + i * 0.82f + Mathf.Sin(_time * 0.7f + i * 1.7f) * 0.009f;
            float t = Frac(_time * 0.065f + i * 0.41f);
            float y = 0.12f + t * 0.75f;
            DrawCircle(U(x, y), Mathf.Max(0.8f, 0.015f * S), new Color(0.92f, 0.95f, 1f, 0.30f * Mathf.Sin(t * Mathf.Pi)));
        }
    }
}
