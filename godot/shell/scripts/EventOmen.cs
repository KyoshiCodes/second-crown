using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The theme an <see cref="EventOmen"/> draws.</summary>
public enum OmenKind { Storm, Festival, Raid }

/// <summary>
/// A small living omen for the Events notice cards, drawn in code like the quest scrolls (no image assets), in an
/// opaque gold-rimmed well. Storm: a pale cloud drifts, rain falls beside a yellow bolt, and a soft flash lights the
/// well behind the cloud. Festival: a gold flame with a cream core sways over a bronze brazier while sparks rise.
/// Raid: an ivory war banner with a crimson stripe ripples on its pole while smoke drifts behind it. The key mark and
/// the accent stay the same bright colours in every style and are always drawn solid, so the omen reads on Day's
/// dusk-brown cards and Snowy night's slate cards alike; only decorative extras fade. In Snowy night one flake drifts
/// along the well's edge. Motion advances at most 30 times per second (<see cref="SceneBackdrop.MotionStep"/>) and
/// stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class EventOmen : Control
{
    public const float Side = 48f;

    public OmenKind Kind { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public EventOmen() : this(OmenKind.Storm, "") { }

    /// <param name="seed">Staggers the loop (the same way every run) so neighbouring omens do not move in step.
    /// The Events panel passes the signed-in account id from the login token plus the notice id.</param>
    public EventOmen(OmenKind kind, string seed)
    {
        Kind = kind;
        int s = 0;
        foreach (char c in seed ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.173f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Cloud = new(0.90f, 0.92f, 0.96f);
    private static readonly Color Bolt = new(0.98f, 0.84f, 0.36f);
    private static readonly Color Rain = new(0.62f, 0.76f, 0.96f);
    private static readonly Color Flame = new(0.98f, 0.72f, 0.26f);
    private static readonly Color Core = new(1.00f, 0.95f, 0.74f);
    private static readonly Color Bronze = new(0.58f, 0.40f, 0.24f);
    private static readonly Color Cloth = new(0.94f, 0.89f, 0.79f);
    private static readonly Color Stripe = new(0.81f, 0.37f, 0.33f);
    private static readonly Color Wood = new(0.62f, 0.44f, 0.26f);
    private static readonly Color Finial = new(0.88f, 0.72f, 0.40f);

    /// <summary>The omen's main mark (cloud, flame or banner cloth), held at 4.5:1 against the well.</summary>
    public Color KeyColor => Kind switch { OmenKind.Festival => Flame, OmenKind.Raid => Cloth, _ => Cloud };
    /// <summary>The omen's accent (bolt, flame core or banner stripe), held at 3:1 against the well.</summary>
    public Color AccentColor => Kind switch { OmenKind.Festival => Core, OmenKind.Raid => Stripe, _ => Bolt };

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

    private void Poly(Color color, params Vector2[] unit)
    {
        var pts = new Vector2[unit.Length];
        for (int i = 0; i < unit.Length; i++) pts[i] = U(unit[i].X, unit[i].Y);
        DrawColoredPolygon(pts, color);
    }

    public override void _Draw()
    {
        if (_well == null)
        {
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 6, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));

        switch (Kind)
        {
            case OmenKind.Festival: DrawFestival(); break;
            case OmenKind.Raid: DrawRaid(); break;
            default: DrawStorm(); break;
        }

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.035f);
            DrawCircle(U(0.90f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.12f + f * 0.70f), Mathf.Max(0.8f, 0.018f * S),
                new Color(0.92f, 0.95f, 1f, 0.10f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    /// <summary>A pale cloud drifts a little; rain falls either side of a yellow bolt; a flash glows behind once a loop.</summary>
    private void DrawStorm()
    {
        const float loop = 6f;
        float phase = Frac(_time / loop);
        // The flash: a quick rise and fall early in the loop, behind everything so the marks keep their colours.
        float flash = phase < 0.12f ? Mathf.Sin(phase / 0.12f * Mathf.Pi) : 0f;
        if (flash > 0f)
            DrawCircle(U(0.52f, 0.46f), 0.34f * S, new Color(Bolt, 0.14f * flash), antialiased: true);

        // Rain: four short streaks that fall and fade, clear of the bolt.
        float lineWidth = Mathf.Max(1f, 0.035f * S);
        float[] xs = { 0.32f, 0.39f, 0.68f, 0.75f };
        for (int i = 0; i < xs.Length; i++)
        {
            float f = Frac(_time * 0.9f + i * 0.29f);
            float y = 0.56f + f * 0.26f;
            DrawLine(U(xs[i], y), U(xs[i] - 0.02f, y + 0.07f), new Color(Rain, 0.75f * Mathf.Sin(f * Mathf.Pi)), lineWidth, true);
        }

        // The bolt: always drawn solid so it stays readable; it does not move.
        Poly(Bolt, new(0.55f, 0.52f), new(0.44f, 0.70f), new(0.51f, 0.70f), new(0.46f, 0.86f),
            new(0.62f, 0.64f), new(0.54f, 0.64f), new(0.61f, 0.52f));

        // The cloud: three puffs over a flat base, drifting gently.
        float dx = Mathf.Sin(_time * 0.6f) * 0.02f;
        DrawCircle(U(0.37f + dx, 0.42f), 0.12f * S, Cloud, antialiased: true);
        DrawCircle(U(0.52f + dx, 0.35f), 0.16f * S, Cloud, antialiased: true);
        DrawCircle(U(0.66f + dx, 0.43f), 0.12f * S, Cloud, antialiased: true);
        DrawRect(new Rect2(U(0.37f + dx, 0.42f), new Vector2(0.29f, 0.12f) * S), Cloud);
    }

    /// <summary>A gold flame with a cream core sways over a bronze brazier; sparks rise and fade.</summary>
    private void DrawFestival()
    {
        float sway = Mathf.Sin(_time * 2.1f) * 0.035f + Mathf.Sin(_time * 3.7f) * 0.015f;
        float lift = Mathf.Sin(_time * 2.9f) * 0.025f;

        // Sparks first, so they never cover the flame.
        for (int i = 0; i < 3; i++)
        {
            float f = Frac(_time * 0.45f + i * 0.33f);
            float x = 0.50f + (i - 1) * 0.12f + Mathf.Sin(_time * 1.3f + i) * 0.03f;
            DrawCircle(U(x, 0.40f - f * 0.26f), Mathf.Max(0.8f, 0.022f * S), new Color(Flame, 0.7f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }

        // Outer flame, then its core: the tip sways and lifts, the base stays in the brazier.
        Poly(Flame, new(0.33f, 0.68f), new(0.32f, 0.57f), new(0.38f + sway * 0.4f, 0.45f), new(0.50f + sway, 0.20f - lift),
            new(0.61f + sway * 0.4f, 0.43f), new(0.68f, 0.56f), new(0.67f, 0.68f));
        Poly(Core, new(0.42f, 0.68f), new(0.41f, 0.60f), new(0.46f + sway * 0.3f, 0.51f), new(0.50f + sway * 0.6f, 0.41f - lift * 0.6f),
            new(0.55f + sway * 0.3f, 0.50f), new(0.59f, 0.60f), new(0.58f, 0.68f));

        // Brazier bowl and legs.
        Poly(Bronze, new(0.28f, 0.66f), new(0.72f, 0.66f), new(0.62f, 0.77f), new(0.38f, 0.77f));
        float legWidth = Mathf.Max(1.5f, 0.04f * S);
        DrawLine(U(0.42f, 0.77f), U(0.36f, 0.87f), Bronze, legWidth, true);
        DrawLine(U(0.58f, 0.77f), U(0.64f, 0.87f), Bronze, legWidth, true);
    }

    /// <summary>An ivory war banner with a crimson stripe ripples on its pole; smoke drifts behind.</summary>
    private void DrawRaid()
    {
        // Smoke behind the banner: two soft puffs that rise and fade.
        for (int i = 0; i < 2; i++)
        {
            float f = Frac(_time * 0.12f + i * 0.5f);
            DrawCircle(U(0.70f + f * 0.08f, 0.82f - f * 0.62f), (0.06f + f * 0.05f) * S,
                new Color(0.70f, 0.70f, 0.72f, 0.12f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }

        // Pole and finial.
        DrawLine(U(0.30f, 0.17f), U(0.30f, 0.87f), Wood, Mathf.Max(2f, 0.055f * S), true);
        DrawCircle(U(0.30f, 0.16f), Mathf.Max(1.5f, 0.045f * S), Finial, antialiased: true);

        // Cloth: convex strips whose edges follow a travelling wave that grows away from the pole. The stripe is one
        // of the strips, so it ripples with the cloth.
        const float left = 0.32f, right = 0.78f, top = 0.22f, bottom = 0.56f, notch = 0.68f;
        float W(float x) => Mathf.Sin(_time * 2.2f - x * 9f) * 0.03f * ((x - left) / (right - left));
        float[] xs = { left, 0.40f, 0.44f, 0.55f, 0.62f, notch };
        for (int i = 0; i < xs.Length - 1; i++)
        {
            float a = xs[i], b = xs[i + 1];
            Poly(i == 2 ? Stripe : Cloth, new(a, top + W(a)), new(b, top + W(b)), new(b, bottom + W(b)), new(a, bottom + W(a)));
        }
        // Swallowtail: two convex quads that meet at a V cut into the free edge.
        float mid = (top + bottom) / 2f, cut = right - 0.08f;
        Poly(Cloth, new(notch, top + W(notch)), new(right, top + W(right)), new(cut, mid + W(cut)), new(notch, mid + W(notch)));
        Poly(Cloth, new(notch, mid + W(notch)), new(cut, mid + W(cut)), new(right, bottom + W(right)), new(notch, bottom + W(notch)));
    }
}
