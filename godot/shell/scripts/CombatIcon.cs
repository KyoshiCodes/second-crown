using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// The small living icons on Combat's fight cards, drawn in code like the other icons (no image assets). Each sits in
/// an opaque gold-rimmed well, so the same bright marks read on Day's dusk-brown cards and Snowy night's slate cards:
///   · Duel    — an upright steel sword with a gold guard that rocks slightly while a glint runs up the blade
///   · Defence — a round steel shield with a bronze-ringed gold boss that pulses softly and four gold rivets
///   · Raid    — an ivory banner with a red chevron that ripples on a pole with a gold finial
/// Snowy night adds two faint flakes near the edges of the well. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops while the icon is hidden. Purely visual: no state, no requests.
/// </summary>
public partial class CombatIcon : Control
{
    /// <summary>Every motif this icon can draw, in card order.</summary>
    public static readonly string[] Kinds = { "Duel", "Defence", "Raid" };

    public string Kind { get; }
    public float Edge { get; set; } = 56f;
    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Steel = new(0.86f, 0.89f, 0.94f);
    private static readonly Color SteelShade = new(0.62f, 0.66f, 0.74f);
    private static readonly Color Grip = new(0.52f, 0.34f, 0.20f);
    private static readonly Color Ivory = new(0.98f, 0.95f, 0.86f);
    private static readonly Color IvoryShade = new(0.84f, 0.79f, 0.68f);
    private static readonly Color Chevron = new(0.74f, 0.18f, 0.20f);
    private static readonly Color Pole = new(0.66f, 0.45f, 0.26f);
    private static readonly Color Bronze = new(0.55f, 0.38f, 0.16f);

    public CombatIcon() : this("Duel") { }

    public CombatIcon(string kind)
    {
        Kind = Array.IndexOf(Kinds, kind) >= 0 ? kind : "Duel";
        // Stagger the loops so the cards do not move in lockstep.
        _time = Array.IndexOf(Kinds, Kind) * 1.21f;
    }

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Kind == "Raid" ? Ivory : Steel;
    /// <summary>A detail drawn on top of the main mark, and the colour it sits on (checked at a lower ratio).</summary>
    public Color AccentColor => Kind switch { "Raid" => Chevron, "Defence" => Bronze, _ => ShellTheme.BrightGold };
    public Color AccentBackgroundColor => Kind switch { "Raid" => Ivory, "Defence" => Steel, _ => WellColor };

    /// <summary>The well's fill: the theme's field colour, so it follows the style.</summary>
    public Color WellColor => (GetThemeStylebox("normal", "LineEdit") as StyleBoxFlat)?.BgColor ?? Colors.Black;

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
            case "Defence": DrawShield(); break;
            case "Raid": DrawBanner(); break;
            default: DrawSword(); break;
        }
        if (Mode() == ShellMode.Night) DrawWellSnow();
    }

    private void DrawSword()
    {
        // The whole sword rocks a few degrees around its grip, like a fencer's salute.
        var pivot = U(0.50f, 0.74f);
        float rock = Mathf.Sin(_time * 0.9f) * 0.06f;
        DrawSetTransform(pivot, rock, Vector2.One);
        float s = S;
        Vector2 P(float x, float y) => new Vector2(x, y) * s;

        // A broad blade first, so the guard covers its root; a shaded fuller keeps the steel reading as a blade.
        DrawColoredPolygon(new[] { P(-0.075f, -0.10f), P(0.075f, -0.10f), P(0.075f, -0.52f), P(0f, -0.64f), P(-0.075f, -0.52f) }, Steel);
        DrawLine(P(0f, -0.12f), P(0f, -0.52f), SteelShade, Mathf.Max(1.2f, 0.022f * s), true);
        // Guard, grip and pommel.
        DrawRect(new Rect2(P(-0.22f, -0.12f), P(0.44f, 0.07f)), ShellTheme.BrightGold);
        DrawRect(new Rect2(P(-0.045f, -0.05f), P(0.09f, 0.16f)), Grip);
        DrawCircle(P(0f, 0.15f), 0.05f * s, ShellTheme.BrightGold);

        // A glint runs up the blade every few seconds.
        float g = Frac(_time / 4.8f);
        if (g < 0.4f)
        {
            float k = g / 0.4f;
            DrawCircle(P(0.035f, -0.14f - 0.40f * k), 0.035f * s, new Color(Colors.White, 0.30f * Mathf.Sin(k * Mathf.Pi)), antialiased: true);
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawShield()
    {
        var c = U(0.50f, 0.51f);
        float r = 0.36f * S;
        // A steel face inside a darker rim, quartered by two faint seams.
        DrawCircle(c, r, SteelShade);
        DrawCircle(c, r * 0.86f, Steel);
        float seam = Mathf.Max(1f, 0.018f * S);
        DrawLine(c + new Vector2(-r * 0.80f, 0f), c + new Vector2(r * 0.80f, 0f), SteelShade, seam, true);
        DrawLine(c + new Vector2(0f, -r * 0.80f), c + new Vector2(0f, r * 0.80f), SteelShade, seam, true);
        // Four rivets on the rim.
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.Pi / 4f + i * Mathf.Pi / 2f;
            DrawCircle(c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.93f, Mathf.Max(1f, 0.025f * S), ShellTheme.BrightGold);
        }
        // The boss breathes slowly, as if bracing for a blow.
        float breath = (Mathf.Sin(_time * Mathf.Tau / 3.6f) + 1f) * 0.5f;
        DrawCircle(c, r * (0.32f + 0.03f * breath), Bronze);
        DrawCircle(c, r * 0.20f, ShellTheme.BrightGold);
        DrawCircle(c + new Vector2(-r * 0.06f, -r * 0.07f), r * 0.07f, new Color(Colors.White, 0.35f + 0.15f * breath), antialiased: true);
    }

    private void DrawBanner()
    {
        // Pole and finial on the left.
        DrawRect(new Rect2(U(0.22f, 0.14f), new Vector2(0.05f, 0.74f) * S), Pole);
        DrawCircle(U(0.245f, 0.13f), 0.045f * S, ShellTheme.BrightGold);

        // The cloth ripples: each column of the fly end rises and falls a little, more toward the free edge.
        const int steps = 8;
        float left = 0.27f, right = 0.80f, top = 0.18f, bottom = 0.60f;
        var upper = new Vector2[steps + 1];
        var lower = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float wave = Mathf.Sin(_time * 2.2f - t * 4.2f) * 0.035f * t;
            float x = left + (right - left) * t;
            upper[i] = U(x, top + wave);
            lower[i] = U(x, bottom + wave);
        }
        var cloth = new Vector2[(steps + 1) * 2 + 1];
        for (int i = 0; i <= steps; i++) cloth[i] = upper[i];
        // A swallowtail notch at the fly end.
        float notchWave = Mathf.Sin(_time * 2.2f - 4.2f) * 0.035f;
        cloth[steps + 1] = U(right - 0.10f, (top + bottom) / 2f + notchWave);
        for (int i = 0; i <= steps; i++) cloth[steps + 2 + i] = lower[steps - i];
        DrawColoredPolygon(cloth, Ivory);

        // A red chevron that rides the same ripple.
        float mid = 0.42f;
        float w0 = Mathf.Sin(_time * 2.2f - 0.15f * 4.2f) * 0.035f * 0.15f;
        float w1 = Mathf.Sin(_time * 2.2f - mid * 4.2f) * 0.035f * mid;
        float w2 = Mathf.Sin(_time * 2.2f - 0.70f * 4.2f) * 0.035f * 0.70f;
        float xa = left + (right - left) * 0.15f, xb = left + (right - left) * mid, xc = left + (right - left) * 0.70f;
        float thick = 0.08f;
        DrawColoredPolygon(new[]
        {
            U(xa, 0.28f + w0), U(xb, 0.40f + w1), U(xc, 0.28f + w2),
            U(xc, 0.28f + thick + w2), U(xb, 0.40f + thick + w1), U(xa, 0.28f + thick + w0),
        }, Chevron);
        // A soft fold shadow down the middle.
        DrawLine(U(xb + 0.08f, top + 0.03f + w1), U(xb + 0.08f, bottom - 0.03f + w1), new Color(IvoryShade, 0.55f), Mathf.Max(1f, 0.018f * S), true);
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
