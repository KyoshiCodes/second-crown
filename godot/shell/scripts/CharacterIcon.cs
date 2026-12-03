using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// The small living icons on Character's identity cards, drawn in code like the other icons (no image assets). Each sits
/// in an opaque gold-rimmed well, so it reads on Day's dusk-brown cards and on Snowy night's slate cards:
///   · Account — a helmed figure that breathes slowly, with a plume that sways
///   · Motto   — an open scroll with two steady ink lines, a quietly written third line and a dipping quill
///   · Crest   — a heater shield in a shaded crest colour with a silver rim, an ivory star and a faint glint
/// Snowy night adds two faint flakes near the edges of the well. When a fresh confirmed profile check changes the card's
/// field, the panel calls <see cref="Pulse"/> and the rim glows green, fading over <see cref="PulseSeconds"/>. Motion
/// advances at most 30 times per second (<see cref="SceneBackdrop.MotionStep"/>) and stops while the icon is hidden.
/// Purely visual: no state of its own beyond the glow, no requests.
/// </summary>
public partial class CharacterIcon : Control
{
    public const float PulseSeconds = 1.15f;

    /// <summary>Every motif this icon can draw, in card order.</summary>
    public static readonly string[] Kinds = { "Account", "Motto", "Crest" };

    public string Kind { get; }
    public float Edge { get; set; } = 58f;
    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;
    /// <summary>The confirmed crest id, or "" before a confirmed read (the Crest icon's shield colour). Read every frame.</summary>
    public Func<string> Crest { get; set; } = () => "";

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well, _glow;
    private float _pulse;

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Silver = new(0.86f, 0.89f, 0.94f);
    private static readonly Color SilverShade = new(0.62f, 0.66f, 0.74f);
    private static readonly Color Parchment = new(0.95f, 0.88f, 0.70f);
    private static readonly Color ParchmentShade = new(0.80f, 0.70f, 0.50f);
    private static readonly Color Ink = new(0.30f, 0.20f, 0.14f);
    private static readonly Color Plume = new(0.78f, 0.22f, 0.24f);
    private static readonly Color Ivory = new(0.98f, 0.95f, 0.86f);

    public CharacterIcon() : this("Account") { }

    public CharacterIcon(string kind)
    {
        Kind = Array.IndexOf(Kinds, kind) >= 0 ? kind : "Account";
    }

    /// <summary>True while the confirmed-change glow is still fading.</summary>
    public bool Pulsing => _pulse > 0f;

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Kind == "Motto" ? Parchment : Silver;
    public Color AccentColor => Kind == "Crest" ? Ivory : Ink;
    public Color AccentBackgroundColor => Kind switch { "Crest" => ShieldField, "Motto" => Parchment, _ => Silver };
    private Color ShieldField => HeroPortrait.BannerFor(Crest()).Darkened(0.18f);

    /// <summary>The well's fill: the theme's field colour, so it follows the style.</summary>
    public Color WellColor => (GetThemeStylebox("normal", "LineEdit") as StyleBoxFlat)?.BgColor ?? Colors.Black;

    /// <summary>
    /// Light the rim green for a confirmed change to this card's field; <c>changed: false</c> clears any earlier glow.
    /// Callers must only pass changes between server-confirmed profile checks.
    /// </summary>
    public void Pulse(bool changed)
    {
        if (!IsVisibleInTree()) return;
        if (!changed)
        {
            if (!Pulsing) return;
            _pulse = 0f;
            QueueRedraw();
            return;
        }
        _pulse = PulseSeconds;
        QueueRedraw();
    }

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Edge, Edge);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Notification(int what)
    {
        if (what == NotificationThemeChanged) { _well = null; QueueRedraw(); }
        if (what == NotificationVisibilityChanged && !IsVisibleInTree() && Pulsing)
        {
            _pulse = 0f;
            QueueRedraw();
        }
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree()) return;
        float dt = SceneBackdrop.MotionStep(ref _motionElapsed, delta);
        if (dt == 0f) return;
        _time += dt;
        if (_pulse > 0f) _pulse = Mathf.Max(0f, _pulse - dt);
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
            case "Motto": DrawScroll(); break;
            case "Crest": DrawShield(); break;
            default: DrawFigure(); break;
        }
        if (Mode() == ShellMode.Night) DrawWellSnow();
        if (_pulse > 0f) DrawPulse();
    }

    private void DrawPulse()
    {
        // Keep the glow on the rim so it cannot tint or cross the mark.
        float k = _pulse / PulseSeconds;
        _glow ??= ShellTheme.Box(Colors.Transparent, ShellTheme.Good, 2, 8, 0, 0);
        _glow.BorderColor = new Color(ShellTheme.Good, 0.68f * k);
        DrawStyleBox(_glow, new Rect2(O, new Vector2(S, S)));
    }

    private void DrawFigure()
    {
        // A slow breath lifts the shoulders; the helm stays still so the face reads.
        float breath = (Mathf.Sin(_time * Mathf.Tau / 7f) + 1f) * 0.5f;
        float rise = breath * 0.008f;
        float sway = Mathf.Sin(_time * 0.85f) * 0.024f;

        // Plume first, so the helm covers its root.
        var root = U(0.50f, 0.24f);
        var tip = root + new Vector2(Mathf.Sin(-0.5f + sway), -Mathf.Cos(-0.5f + sway)) * 0.16f * S;
        DrawLine(root, tip, Plume, Mathf.Max(2f, 0.07f * S), true);
        DrawCircle(tip, 0.035f * S, Plume);

        // Shoulders.
        DrawColoredPolygon(new[]
        {
            U(0.36f, 0.66f - rise), U(0.64f, 0.66f - rise), U(0.84f, 0.76f - rise),
            U(0.86f, 0.90f), U(0.14f, 0.90f), U(0.16f, 0.76f - rise),
        }, Silver);
        DrawLine(U(0.50f, 0.70f - rise), U(0.50f, 0.88f), SilverShade, Mathf.Max(1.2f, 0.025f * S), true);
        DrawCircle(U(0.50f, 0.70f - rise), 0.035f * S, ShellTheme.BrightGold);

        // Helm: a dome with a visor slit.
        var head = U(0.50f, 0.44f);
        float r = 0.18f * S;
        DrawCircle(head, r, Silver);
        DrawRect(new Rect2(head.X - r, head.Y, r * 2f, r * 0.9f), Silver);
        DrawRect(new Rect2(head.X - r * 0.72f, head.Y + r * 0.05f, r * 1.44f, r * 0.20f), Ink);
        DrawLine(new Vector2(head.X, head.Y - r * 0.95f), new Vector2(head.X, head.Y + r * 0.05f), SilverShade, Mathf.Max(1f, 0.02f * S), true);
    }

    private void DrawScroll()
    {
        // Parchment sheet between two rolled ends.
        var sheet = new Rect2(U(0.20f, 0.24f), new Vector2(0.60f * S, 0.52f * S));
        DrawRect(sheet, Parchment);
        foreach (float y in new[] { 0.22f, 0.76f })
        {
            DrawRect(new Rect2(U(0.15f, y - 0.04f), new Vector2(0.70f * S, 0.08f * S)), ParchmentShade);
            DrawCircle(U(0.15f, y), 0.04f * S, ParchmentShade.Darkened(0.15f));
            DrawCircle(U(0.85f, y), 0.04f * S, ParchmentShade.Darkened(0.15f));
        }
        // Two steady ink lines keep the parchment legible as a shorter line writes and fades below.
        float stroke = 0.042f * S;
        DrawLine(U(0.28f, 0.35f), U(0.69f, 0.35f), Ink, stroke, true);
        DrawLine(U(0.28f, 0.47f), U(0.64f, 0.47f), Ink, stroke, true);
        float cycle = Frac(_time / 8f);
        float written = Mathf.SmoothStep(0f, 1f, cycle / 0.58f);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (cycle - 0.72f) / 0.28f);
        if (written > 0f && fade > 0f)
            DrawLine(U(0.28f, 0.59f), U(0.28f + 0.30f * written, 0.59f), new Color(Ink, 0.68f * fade), stroke, true);

        // The quill dips at the edge of the scroll.
        var pen = U(0.65f, 0.65f + Mathf.Sin(_time * 0.95f) * 0.014f);
        var dir = new Vector2(0.60f, -0.80f);
        var top = pen + dir * 0.25f * S;
        DrawLine(pen, top, Ivory.Darkened(0.05f), Mathf.Max(1.5f, 0.05f * S), true);
        DrawLine(pen, pen + dir * 0.06f * S, Ink, Mathf.Max(1f, 0.025f * S), true);
    }

    private void DrawShield()
    {
        // A heater shield: a silver rim around the crest-coloured field.
        DrawColoredPolygon(Shield(0.30f, 0.16f, 0.86f), Silver);
        DrawColoredPolygon(Shield(0.235f, 0.22f, 0.78f), ShieldField);

        // An ivory star that stays nearly upright.
        var c = U(0.50f, 0.46f);
        var star = new Vector2[10];
        float spin = Mathf.Sin(_time * 0.65f) * 0.05f;
        for (int i = 0; i < star.Length; i++)
        {
            float a = spin - Mathf.Pi / 2f + i * Mathf.Pi / 5f;
            float rad = (i % 2 == 0 ? 0.14f : 0.06f) * S;
            star[i] = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rad;
        }
        DrawColoredPolygon(star, Ivory);

        // A soft glint crosses the shield every few seconds.
        float g = Frac(_time / 5.6f);
        if (g < 0.35f)
        {
            float k = g / 0.35f;
            DrawCircle(U(0.32f + 0.30f * k, 0.27f + 0.08f * k), 0.052f * S, new Color(Colors.White, 0.11f * Mathf.Sin(k * Mathf.Pi)), antialiased: true);
        }
    }

    /// <summary>A heater-shield outline centred in the well: straight sides for the upper part, then curving to a point.</summary>
    private Vector2[] Shield(float half, float top, float bottom)
    {
        const int steps = 8;
        var right = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float w = t < 0.4f ? half : half * Mathf.Cos((t - 0.4f) / 0.6f * Mathf.Pi * 0.5f);
            right[i] = U(0.5f + w, top + t * (bottom - top));
        }
        // Right side from the top down to the tip, then the mirrored left side back up (the tip is shared).
        var points = new Vector2[steps * 2 + 1];
        for (int i = 0; i <= steps; i++) points[i] = right[i];
        float mid = U(0.5f, 0f).X;
        for (int i = 0; i < steps; i++)
        {
            var p = right[steps - 1 - i];
            points[steps + 1 + i] = new Vector2(2f * mid - p.X, p.Y);
        }
        return points;
    }

    private void DrawWellSnow()
    {
        for (int i = 0; i < 2; i++)
        {
            float x = (i == 0 ? 0.09f : 0.91f) + Mathf.Sin(_time * 0.45f + i * 1.9f) * 0.01f;
            float t = Frac(_time * 0.05f + i * 0.45f);
            float y = 0.08f + t * 0.84f;
            DrawCircle(U(x, y), Mathf.Max(0.9f, 0.016f * S), new Color(0.92f, 0.95f, 1f, 0.11f * Mathf.Sin(t * Mathf.Pi)));
        }
    }
}
