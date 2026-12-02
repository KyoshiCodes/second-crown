using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living research icon for one tech card, drawn in code like <see cref="SkillIcon"/> (no image assets). Each
/// sits in the same dark well with a gold rim, so the bright marks read on Day's dusk-brown cards and Snowy night's
/// slate cards:
///   Field Drills · a war banner ripples on its pole
///   Herb Lore · a green flask bubbles
///   Tempered Steel · a steel gear turns and throws an occasional spark
///   Scribes' Ledger · a quill writes a line of ink across a scroll
///   Watch Rota · an hourglass runs its sand, then turns over
///   Royal Library · a star pulses above a closed tome
/// Any other tech id falls back to an open book. In Snowy night two faint flakes drift near the edges of the well.
/// Motion advances at most 30 times per second (<see cref="SceneBackdrop.MotionStep"/>) and stops while the icon is
/// hidden. Purely visual: no state, no requests.
/// </summary>
public partial class TechIcon : Control
{
    public const float Side = 52f;

    public enum Motif { Banner, Flask, Gear, Quill, Hourglass, Star, Book }

    public string TechId { get; }
    public Motif Kind { get; }
    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public TechIcon() : this("") { }

    public TechIcon(string techId)
    {
        TechId = techId ?? "";
        Kind = MotifFor(TechId);
        // Stagger the loops so the card grid does not move in lockstep.
        _time = (int)Kind * 0.61f;
    }

    public static Motif MotifFor(string techId) => techId switch
    {
        "field_drills" => Motif.Banner,
        "herb_lore" => Motif.Flask,
        "tempered_steel" => Motif.Gear,
        "scribes_ledger" => Motif.Quill,
        "watch_rota" => Motif.Hourglass,
        "royal_library" => Motif.Star,
        _ => Motif.Book,
    };

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Crimson = new(1.00f, 0.52f, 0.42f);
    private static readonly Color Brew = new(0.52f, 0.92f, 0.46f);
    private static readonly Color Glass = new(0.80f, 0.88f, 0.94f);
    private static readonly Color Steel = new(0.84f, 0.88f, 0.94f);
    private static readonly Color Parchment = new(0.96f, 0.91f, 0.78f);
    private static readonly Color Ink = new(0.30f, 0.24f, 0.20f);
    private static readonly Color Feather = new(0.92f, 0.95f, 1.00f);
    private static readonly Color Sand = new(1.00f, 0.80f, 0.44f);
    private static readonly Color Wood = new(0.66f, 0.45f, 0.26f);
    private static readonly Color Spark = new(1.00f, 0.88f, 0.42f);
    private static readonly Color Tome = new(0.36f, 0.48f, 0.78f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Kind switch
    {
        Motif.Banner => Crimson,
        Motif.Flask => Brew,
        Motif.Gear => Steel,
        Motif.Quill => Parchment,
        Motif.Hourglass => Sand,
        Motif.Star => Spark,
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
            case Motif.Banner: DrawBanner(); break;
            case Motif.Flask: DrawFlask(); break;
            case Motif.Gear: DrawGear(); break;
            case Motif.Quill: DrawQuill(); break;
            case Motif.Hourglass: DrawHourglass(); break;
            case Motif.Star: DrawStar(); break;
            default: DrawBook(); break;
        }
        if (Mode() == ShellMode.Night) DrawWellSnow();
    }

    private void DrawBanner()
    {
        DrawLine(U(0.26f, 0.86f), U(0.26f, 0.14f), Wood, Mathf.Max(2f, 0.05f * S), true);
        DrawCircle(U(0.26f, 0.14f), 0.04f * S, ShellTheme.BrightGold, antialiased: true);
        DrawRect(new Rect2(U(0.16f, 0.84f), new Vector2(0.20f, 0.05f) * S), Wood.Darkened(0.2f));
        // The cloth: top and bottom edges ripple with a travelling wave that grows toward the free end.
        const int n = 8;
        var pts = new Vector2[n * 2 + 2];
        for (int i = 0; i <= n; i++)
        {
            float k = i / (float)n;
            float wave = Mathf.Sin(_time * 2.4f - k * 4.2f) * 0.045f * k;
            pts[i] = U(0.28f + k * 0.56f, 0.20f + wave);
            pts[n * 2 + 1 - i] = U(0.28f + k * 0.56f, 0.56f + wave - k * 0.06f);
        }
        DrawColoredPolygon(pts, Crimson);
        // A gold chevron sewn on the cloth, riding the same wave.
        float w = Mathf.Sin(_time * 2.4f - 0.5f * 4.2f) * 0.045f * 0.5f;
        DrawPolyline(new[] { U(0.42f, 0.32f + w), U(0.54f, 0.42f + w), U(0.66f, 0.32f + w) }, ShellTheme.BrightGold, Mathf.Max(1.5f, 0.04f * S), true);
    }

    private void DrawFlask()
    {
        // Round-bottomed flask: liquid first, then the glass outline over it.
        var bulb = U(0.5f, 0.64f);
        float r = 0.24f * S;
        DrawCircle(bulb, r, new Color(Glass, 0.18f), antialiased: true);
        // The brew is the part of the bulb below a chord; tilting both chord ends by the same angle sloshes the surface.
        float slosh = Mathf.Sin(_time * 1.6f) * 0.10f;
        var liquid = new Vector2[17];
        for (int i = 0; i < liquid.Length; i++)
        {
            float a = Mathf.Lerp(-0.25f, Mathf.Pi + 0.25f, i / 16f) + slosh;
            liquid[i] = bulb + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r - 1.5f);
        }
        DrawColoredPolygon(liquid, Brew);
        DrawArc(bulb, r, -1.15f, Mathf.Tau - 1.99f, 24, Glass, Mathf.Max(1.5f, 0.035f * S), true);
        DrawLine(U(0.43f, 0.44f), U(0.43f, 0.18f), Glass, Mathf.Max(1.5f, 0.035f * S), true);
        DrawLine(U(0.57f, 0.44f), U(0.57f, 0.18f), Glass, Mathf.Max(1.5f, 0.035f * S), true);
        DrawRect(new Rect2(U(0.40f, 0.12f), new Vector2(0.20f, 0.07f) * S), Wood);
        // Three bubbles rise from the brew and fade at the neck.
        for (int i = 0; i < 3; i++)
        {
            float t = Frac(_time / 2.2f + i * 0.34f);
            float y = Mathf.Lerp(0.78f, 0.30f, t);
            float x = 0.5f + Mathf.Sin(t * Mathf.Tau + i * 2f) * (y > 0.45f ? 0.08f : 0.025f);
            float a = Mathf.Sin(t * Mathf.Pi);
            DrawCircle(U(x, y), Mathf.Max(1f, (0.025f + 0.012f * i) * S), new Color(Colors.White, 0.55f * a), antialiased: true);
        }
    }

    private void DrawGear()
    {
        var c = U(0.5f, 0.5f);
        float s = S;
        float angle = _time * 0.6f;
        DrawSetTransform(c, angle, Vector2.One);
        const int teeth = 8;
        for (int i = 0; i < teeth; i++)
        {
            float a = i * Mathf.Tau / teeth;
            var dir = Vector2.Right.Rotated(a);
            var side = new Vector2(-dir.Y, dir.X) * 0.065f * s;
            DrawColoredPolygon(new[] { dir * 0.24f * s - side, dir * 0.36f * s - side * 0.75f, dir * 0.36f * s + side * 0.75f, dir * 0.24f * s + side }, Steel);
        }
        DrawCircle(Vector2.Zero, 0.27f * s, Steel, antialiased: true);
        DrawCircle(Vector2.Zero, 0.20f * s, Steel.Darkened(0.18f), antialiased: true);
        DrawCircle(Vector2.Zero, 0.09f * s, WellColor, antialiased: true);
        for (int i = 0; i < 4; i++)
            DrawLine(Vector2.Right.Rotated(i * Mathf.Pi / 2f) * 0.10f * s, Vector2.Right.Rotated(i * Mathf.Pi / 2f) * 0.19f * s, Steel, Mathf.Max(1.5f, 0.04f * s), true);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        // Now and then a spark flies off the top edge.
        float t = Frac(_time / 3.4f);
        if (t < 0.25f)
        {
            float k = t / 0.25f;
            var p = U(0.62f + k * 0.18f, 0.16f - Mathf.Sin(k * Mathf.Pi) * 0.06f + k * 0.04f);
            DrawCircle(p, Mathf.Max(1f, 0.022f * s), new Color(Spark, 0.75f * (1f - k)), antialiased: true);
        }
    }

    private void DrawQuill()
    {
        // Scroll with rolled ends.
        DrawRect(new Rect2(U(0.14f, 0.40f), new Vector2(0.72f, 0.42f) * S), Parchment);
        DrawCircle(U(0.14f, 0.61f), 0.06f * S, Parchment.Darkened(0.12f), antialiased: true);
        DrawCircle(U(0.86f, 0.61f), 0.06f * S, Parchment.Darkened(0.12f), antialiased: true);
        DrawLine(U(0.22f, 0.52f), U(0.78f, 0.52f), new Color(Ink, 0.35f), 1f, true);
        DrawLine(U(0.22f, 0.70f), U(0.62f, 0.70f), new Color(Ink, 0.35f), 1f, true);
        // The quill writes a wavy ink line across the middle, rests, then the line fades and it starts again.
        float t = Frac(_time / 5.0f);
        float write = Mathf.Clamp(t / 0.6f, 0f, 1f);
        float fade = t < 0.85f ? 1f : 1f - (t - 0.85f) / 0.15f;
        var tip = U(0.22f, 0.61f);
        if (write > 0f)
        {
            int steps = Mathf.Max(2, (int)(write * 14));
            var ink = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float x = i / 14f;
                ink[i] = U(0.22f + x * 0.56f, 0.61f + Mathf.Sin(x * 22f) * 0.02f);
            }
            DrawPolyline(ink, new Color(Ink, fade), Mathf.Max(1.2f, 0.028f * S), true);
            tip = ink[steps];
        }
        float bob = t < 0.6f ? Mathf.Sin(_time * 9f) * 0.012f : 0f;
        DrawSetTransform(tip + new Vector2(0, bob * S), -0.6f, Vector2.One);
        float s = S;
        DrawColoredPolygon(new[] { Vector2.Zero, new Vector2(0.05f * s, -0.18f * s), new Vector2(0.03f * s, -0.46f * s),
            new Vector2(-0.06f * s, -0.30f * s) }, Feather);
        DrawLine(Vector2.Zero, new Vector2(0.03f * s, -0.44f * s), Feather.Darkened(0.35f), 1f, true);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawHourglass()
    {
        // Sand runs for most of the loop, then the glass turns over (the sand flips with it, so it stays full).
        float t = Frac(_time / 6.0f);
        float run = Mathf.Clamp(t / 0.82f, 0f, 1f);
        float turn = t < 0.82f ? 0f : Mathf.SmoothStep(0f, 1f, (t - 0.82f) / 0.18f);
        float s = S;
        DrawSetTransform(U(0.5f, 0.5f), turn * Mathf.Pi, Vector2.One);
        float top = 1f - run;
        // Top bulb sand shrinks toward the waist; bottom pile grows from the base.
        float th = 0.26f * top;
        if (th > 0.01f)
            DrawColoredPolygon(new[] { new Vector2(-0.20f * s * (0.3f + 0.7f * top), (-0.04f - th) * s),
                new Vector2(0.20f * s * (0.3f + 0.7f * top), (-0.04f - th) * s), new Vector2(0, -0.03f * s) }, Sand);
        float bh = 0.26f * run;
        if (bh > 0.01f)
            DrawColoredPolygon(new[] { new Vector2(-0.22f * s, 0.32f * s), new Vector2(0.22f * s, 0.32f * s),
                new Vector2(0.06f * s * Mathf.Max(0.25f, 1f - run), (0.32f - bh) * s), new Vector2(-0.06f * s * Mathf.Max(0.25f, 1f - run), (0.32f - bh) * s) }, Sand);
        if (run < 1f && turn == 0f)
            DrawLine(new Vector2(0, -0.03f * s), new Vector2(0, (0.32f - bh) * s), Sand, Mathf.Max(1f, 0.022f * s));
        // Glass outline and the wooden caps.
        var glass = new[] { new Vector2(-0.24f * s, -0.32f * s), new Vector2(0.24f * s, -0.32f * s), new Vector2(0.03f * s, -0.02f * s),
            new Vector2(0.03f * s, 0.02f * s), new Vector2(0.24f * s, 0.32f * s), new Vector2(-0.24f * s, 0.32f * s),
            new Vector2(-0.03f * s, 0.02f * s), new Vector2(-0.03f * s, -0.02f * s), new Vector2(-0.24f * s, -0.32f * s) };
        DrawPolyline(glass, new Color(Glass, 0.85f), Mathf.Max(1.2f, 0.028f * s), true);
        DrawRect(new Rect2(-0.30f * s, -0.40f * s, 0.60f * s, 0.07f * s), Wood);
        DrawRect(new Rect2(-0.30f * s, 0.33f * s, 0.60f * s, 0.07f * s), Wood);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawStar()
    {
        // A closed tome with gold trim.
        DrawRect(new Rect2(U(0.18f, 0.60f), new Vector2(0.64f, 0.24f) * S), Tome);
        DrawRect(new Rect2(U(0.22f, 0.62f), new Vector2(0.60f, 0.06f) * S), Parchment);
        DrawRect(new Rect2(U(0.18f, 0.78f), new Vector2(0.64f, 0.03f) * S), ShellTheme.DeepGold);
        DrawRect(new Rect2(U(0.18f, 0.60f), new Vector2(0.06f, 0.24f) * S), Tome.Darkened(0.25f));
        // A five-point star above it breathes and slowly turns; a ring of light swells on each pulse.
        float pulse = 0.5f + 0.5f * Mathf.Sin(_time * 1.8f);
        var c = U(0.5f, 0.33f);
        float outer = (0.17f + 0.03f * pulse) * S, inner = outer * 0.45f;
        DrawCircle(c, outer * 1.35f, new Color(Spark, 0.10f + 0.12f * pulse), antialiased: true);
        var pts = new Vector2[10];
        float spin = _time * 0.25f;
        for (int i = 0; i < 10; i++)
        {
            float a = -Mathf.Pi / 2f + spin + i * Mathf.Pi / 5f;
            pts[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (i % 2 == 0 ? outer : inner);
        }
        DrawColoredPolygon(pts, Spark);
    }

    private void DrawBook()
    {
        var cover = new Color(0.62f, 0.30f, 0.22f);
        DrawColoredPolygon(new[] { U(0.10f, 0.40f), U(0.5f, 0.47f), U(0.90f, 0.40f), U(0.90f, 0.80f), U(0.5f, 0.86f), U(0.10f, 0.80f) }, cover);
        DrawColoredPolygon(new[] { U(0.14f, 0.36f), U(0.5f, 0.43f), U(0.5f, 0.80f), U(0.14f, 0.74f) }, Parchment);
        DrawColoredPolygon(new[] { U(0.86f, 0.36f), U(0.5f, 0.43f), U(0.5f, 0.80f), U(0.86f, 0.74f) }, Parchment.Darkened(0.06f));
        float t = Frac(_time / 4.8f);
        if (t < 0.4f)
        {
            float p = Mathf.SmoothStep(0f, 1f, t / 0.4f);
            float edge = 0.5f + 0.36f * Mathf.Cos(Mathf.Pi * p);
            if (Mathf.Abs(edge - 0.5f) > 0.008f)
                DrawColoredPolygon(new[] { U(0.5f, 0.43f), U(edge, 0.36f), U(edge, 0.74f), U(0.5f, 0.80f) }, Parchment.Darkened(0.06f));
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
