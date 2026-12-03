using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The guild roles a roster card can show.</summary>
public enum RosterRole { Leader, Officer, Member, Recruit }

/// <summary>
/// A small living roster icon for the Guild role cards, drawn in code like the other card icons (no image assets).
/// Each sits in an opaque gold-rimmed well, so the same bright marks read on Day's dusk-brown cards and Snowy night's
/// slate cards:
///   Leader  · a gold crown with ruby jewels bobs gently while a glint runs along its band
///   Officer · a silver-rimmed blue shield whose silver star twinkles under a passing sheen
///   Member  · a crimson pennant ripples from a cream pole, carrying a cream chevron
///   Recruit · a quill signs its name on a parchment strip below a printed line, then the ink dries and fades
/// In Snowy night one faint flake drifts along the well's edge. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class RosterIcon : Control
{
    public const float Side = 52f;

    public RosterRole Role { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public RosterIcon() : this(RosterRole.Member, "") { }

    /// <param name="seed">Staggers the loop (the same way every run) so neighbouring icons do not move in step.
    /// The roster passes the signed-in account id from the login token plus the card id.</param>
    public RosterIcon(RosterRole role, string seed)
    {
        Role = role;
        int s = (int)role * 7;
        foreach (char c in seed ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.173f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Gold = new(1.00f, 0.82f, 0.36f);
    private static readonly Color Ruby = new(0.62f, 0.10f, 0.14f);
    private static readonly Color Silver = new(0.86f, 0.89f, 0.94f);
    private static readonly Color Field = new(0.24f, 0.36f, 0.68f);
    private static readonly Color Cream = new(0.95f, 0.90f, 0.76f);
    private static readonly Color Crimson = new(0.81f, 0.37f, 0.33f);
    private static readonly Color Parchment = new(0.96f, 0.91f, 0.78f);
    private static readonly Color Ink = new(0.30f, 0.22f, 0.16f);
    private static readonly Color Feather = new(0.90f, 0.93f, 0.98f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Role switch
    {
        RosterRole.Leader => Gold,
        RosterRole.Officer => Silver,
        RosterRole.Member => Cream,
        _ => Parchment,
    };

    /// <summary>The icon's detail (jewels, star, cloth, ink), held to 3:1 against <see cref="AccentBackgroundColor"/>.</summary>
    public Color AccentColor => Role switch
    {
        RosterRole.Leader => Ruby,
        RosterRole.Officer => Silver,
        RosterRole.Member => Crimson,
        _ => Ink,
    };

    /// <summary>What the detail sits on: the crown, the shield field, the well or the parchment.</summary>
    public Color AccentBackgroundColor => Role switch
    {
        RosterRole.Leader => Gold,
        RosterRole.Officer => Field,
        RosterRole.Member => WellColor,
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
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 7, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));
        switch (Role)
        {
            case RosterRole.Leader: DrawCrown(); break;
            case RosterRole.Officer: DrawShield(); break;
            case RosterRole.Member: DrawPennant(); break;
            default: DrawQuill(); break;
        }
        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.04f);
            DrawCircle(U(0.92f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.13f + f * 0.68f), Mathf.Max(0.8f, 0.018f * S),
                new Color(0.92f, 0.95f, 1f, 0.13f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    private void DrawCrown()
    {
        float b = Mathf.Sin(_time * 1.2f) * 0.015f;
        Vector2 C(float x, float y) => U(x, y + b);
        DrawColoredPolygon(new[]
        {
            C(0.22f, 0.70f), C(0.22f, 0.34f), C(0.36f, 0.50f), C(0.50f, 0.28f),
            C(0.64f, 0.50f), C(0.78f, 0.34f), C(0.78f, 0.70f),
        }, Gold);
        foreach (var (x, y) in new[] { (0.22f, 0.32f), (0.50f, 0.26f), (0.78f, 0.32f) })
            DrawCircle(C(x, y), 0.045f * S, Gold, antialiased: true);
        // Band shading line and three jewels.
        DrawLine(C(0.22f, 0.56f), C(0.78f, 0.56f), Gold.Darkened(0.30f), Mathf.Max(1f, 0.025f * S), true);
        foreach (float x in new[] { 0.34f, 0.50f, 0.66f })
            DrawCircle(C(x, 0.635f), 0.055f * S, Ruby, antialiased: true);

        // A glint runs along the band, then the crown rests.
        float t = Frac(_time / 4.8f);
        if (t < 0.35f)
        {
            float k = t / 0.35f;
            float x = Mathf.Lerp(0.24f, 0.76f, k);
            DrawLine(C(x + 0.03f, 0.58f), C(x - 0.03f, 0.69f), new Color(Colors.White, 0.32f * Mathf.Sin(k * Mathf.Pi)),
                Mathf.Max(1.5f, 0.04f * S), true);
        }
    }

    private void DrawShield()
    {
        DrawColoredPolygon(new[] { U(0.24f, 0.20f), U(0.76f, 0.20f), U(0.76f, 0.50f), U(0.50f, 0.84f), U(0.24f, 0.50f) }, Silver);
        DrawColoredPolygon(new[] { U(0.30f, 0.26f), U(0.70f, 0.26f), U(0.70f, 0.49f), U(0.50f, 0.76f), U(0.30f, 0.49f) }, Field);

        // A five-pointed star that twinkles gently.
        float scale = 1f + Mathf.Sin(_time * 1.6f) * 0.06f;
        var center = U(0.50f, 0.47f);
        var star = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float r = (i % 2 == 0 ? 0.14f : 0.06f) * S * scale;
            float a = -Mathf.Pi / 2f + i * Mathf.Pi / 5f;
            star[i] = center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }
        DrawColoredPolygon(star, Silver);

        // A soft sheen crosses the upper field, then the shield rests.
        float t = Frac(_time / 5.2f);
        if (t < 0.4f)
        {
            float k = t / 0.4f;
            float x = Mathf.Lerp(0.36f, 0.66f, k);
            DrawLine(U(x, 0.28f), U(x - 0.05f, 0.46f), new Color(Colors.White, 0.18f * Mathf.Sin(k * Mathf.Pi)),
                Mathf.Max(1.5f, 0.05f * S), true);
        }
    }

    // Pennant geometry in unit space: hoisted on the pole at x = PoleX between Top and Bottom, flying to Tip.
    private const float PoleX = 0.28f, Top = 0.20f, Bottom = 0.56f, Tip = 0.84f;

    /// <summary>The ripple's vertical offset at k (0 = pole, 1 = tip): pinned at the pole, growing toward the tail.</summary>
    private float Wave(float k) => 0.024f * k * Mathf.Sin(_time * 1.35f - k * 4.2f);

    private void DrawPennant()
    {
        const int steps = 8;
        var cloth = new Vector2[2 * steps + 3];
        for (int i = 0; i <= steps; i++)
        {
            float k = i / (float)steps;
            float x = PoleX + (Tip - PoleX) * k;
            float taper = 0.03f * k;
            cloth[i] = U(x, Top + taper + Wave(k));
            cloth[2 * steps + 2 - i] = U(x, Bottom - taper + Wave(k));
        }
        cloth[steps + 1] = U(PoleX + (Tip - PoleX) * 0.80f, (Top + Bottom) / 2f + Wave(0.80f));
        DrawColoredPolygon(cloth, Crimson);

        float ck = 0.42f;
        float cx = PoleX + (Tip - PoleX) * ck;
        float cy = (Top + Bottom) / 2f + Wave(ck);
        DrawColoredPolygon(new[]
        {
            U(cx - 0.12f, cy - 0.09f), U(cx, cy + 0.03f), U(cx + 0.12f, cy - 0.09f),
            U(cx + 0.12f, cy - 0.01f), U(cx, cy + 0.11f), U(cx - 0.12f, cy - 0.01f),
        }, Cream);

        DrawLine(U(PoleX, 0.14f), U(PoleX, 0.88f), Cream, Mathf.Max(2f, 0.06f * S), true);
        DrawCircle(U(PoleX, 0.12f), Mathf.Max(1.5f, 0.06f * S), Cream, antialiased: true);
        DrawLine(U(PoleX - 0.09f, 0.88f), U(PoleX + 0.09f, 0.88f), Cream, Mathf.Max(1.5f, 0.05f * S), true);
    }

    private void DrawQuill()
    {
        // Parchment strip with curled ends and one printed line that never changes.
        DrawRect(new Rect2(U(0.14f, 0.52f), new Vector2(0.72f, 0.32f) * S), Parchment);
        DrawCircle(U(0.14f, 0.68f), 0.05f * S, Parchment.Darkened(0.10f), antialiased: true);
        DrawCircle(U(0.86f, 0.68f), 0.05f * S, Parchment.Darkened(0.10f), antialiased: true);
        DrawLine(U(0.22f, 0.61f), U(0.62f, 0.61f), Ink, Mathf.Max(2f, 0.05f * S));

        // The signature is written, held, then fades before the next loop.
        float t = Frac(_time / 6.4f);
        float write = Mathf.SmoothStep(0f, 1f, Mathf.Clamp(t / 0.5f, 0f, 1f));
        float alpha = 1f - Mathf.SmoothStep(0.82f, 1f, t);
        const int steps = 12;
        int drawn = Mathf.Max(1, (int)(write * steps));
        var sig = new Vector2[drawn + 1];
        for (int i = 0; i <= drawn; i++)
        {
            float k = i / (float)steps;
            sig[i] = U(0.22f + 0.50f * k, 0.74f + Mathf.Sin(k * 14f) * 0.025f);
        }
        if (drawn >= 1) DrawPolyline(sig, new Color(Ink, alpha), Mathf.Max(1.5f, 0.035f * S), true);

        // The quill follows the pen point while writing and lifts away to rest.
        var tip = sig[drawn];
        float lift = t < 0.5f ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp((t - 0.5f) / 0.2f, 0f, 1f)) * 0.06f;
        tip += new Vector2(0f, -lift * S);
        var end = tip + new Vector2(0.20f, -0.44f) * S;
        var dir = (end - tip).Normalized();
        var perp = new Vector2(-dir.Y, dir.X);
        var mid = tip + (end - tip) * 0.55f;
        DrawColoredPolygon(new[] { tip + dir * 0.10f * S, mid + perp * 0.07f * S, end, mid - perp * 0.03f * S }, Feather);
        DrawLine(tip, end, Ink, Mathf.Max(1f, 0.02f * S), true);
    }
}
