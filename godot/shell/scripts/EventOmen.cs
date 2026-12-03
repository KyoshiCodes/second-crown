using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The theme an <see cref="EventOmen"/> draws.</summary>
public enum OmenKind { Storm, Festival, Raid, Comet, Harvest, BloodMoon }

/// <summary>
/// A small living omen for the Events notice cards, drawn in code like the quest icons (no image assets), in an
/// opaque gold-rimmed well. Storm: a pale cloud drifts and faint rain falls beside a steady yellow bolt.
/// Festival: a gold flame with a cream core sways over a bronze brazier while sparks rise.
/// Raid: an ivory war banner with a crimson stripe ripples on its pole while smoke drifts behind it.
/// Comet: a pale-gold head with an ember tail glides a little along its path while two faint stars twinkle.
/// Harvest: a gold wheat sheaf tied with a green band leans in a soft wind while chaff drifts off.
/// Blood moon: a crimson shadow slides back and forth across an ivory moon inside a faint red haze. The key mark and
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
    private static readonly Color Stripe = new(0.75f, 0.34f, 0.30f);
    private static readonly Color Wood = new(0.62f, 0.44f, 0.26f);
    private static readonly Color Finial = new(0.88f, 0.72f, 0.40f);
    private static readonly Color Head = new(1.00f, 0.94f, 0.78f);
    private static readonly Color Tail = new(0.96f, 0.54f, 0.30f);
    private static readonly Color Grain = new(0.95f, 0.80f, 0.40f);
    private static readonly Color Band = new(0.58f, 0.82f, 0.46f);
    private static readonly Color Moon = new(0.94f, 0.90f, 0.84f);
    private static readonly Color Shadow = new(0.80f, 0.30f, 0.28f);

    /// <summary>The omen's main mark (cloud, flame, banner cloth, comet head, wheat or moon), held at 4.5:1 against the well.</summary>
    public Color KeyColor => Kind switch
    {
        OmenKind.Festival => Flame, OmenKind.Raid => Cloth, OmenKind.Comet => Head,
        OmenKind.Harvest => Grain, OmenKind.BloodMoon => Moon, _ => Cloud,
    };
    /// <summary>The omen's accent (bolt, flame core, banner stripe, comet tail, sheaf band or moon shadow), held at 3:1
    /// against the well; the banner stripe and the moon shadow sit on the key mark and are held at 3:1 against it too.</summary>
    public Color AccentColor => Kind switch
    {
        OmenKind.Festival => Core, OmenKind.Raid => Stripe, OmenKind.Comet => Tail,
        OmenKind.Harvest => Band, OmenKind.BloodMoon => Shadow, _ => Bolt,
    };
    /// <summary>True when the accent is drawn on top of the key mark, so it must also read against it.</summary>
    public bool AccentOnKey => Kind is OmenKind.Raid or OmenKind.BloodMoon;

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
            case OmenKind.Comet: DrawComet(); break;
            case OmenKind.Harvest: DrawHarvest(); break;
            case OmenKind.BloodMoon: DrawBloodMoon(); break;
            default: DrawStorm(); break;
        }

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.035f);
            DrawCircle(U(0.90f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.12f + f * 0.70f), Mathf.Max(0.8f, 0.018f * S),
                new Color(0.92f, 0.95f, 1f, 0.10f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    /// <summary>A pale cloud drifts above slow rain and a steady yellow bolt.</summary>
    private void DrawStorm()
    {
        // Rain: four short streaks that fall and fade, clear of the bolt.
        float lineWidth = Mathf.Max(1f, 0.035f * S);
        float[] xs = { 0.32f, 0.39f, 0.68f, 0.75f };
        for (int i = 0; i < xs.Length; i++)
        {
            float f = Frac(_time * 0.45f + i * 0.29f);
            float y = 0.56f + f * 0.26f;
            DrawLine(U(xs[i], y), U(xs[i] - 0.02f, y + 0.07f), new Color(Rain, 0.38f * Mathf.Sin(f * Mathf.Pi)), lineWidth, true);
        }

        // The bolt: always drawn solid so it stays readable; it does not move.
        Poly(Bolt, new(0.55f, 0.52f), new(0.44f, 0.70f), new(0.51f, 0.70f), new(0.46f, 0.86f),
            new(0.62f, 0.64f), new(0.54f, 0.64f), new(0.61f, 0.52f));

        // The cloud: three puffs over a flat base, drifting gently.
        float dx = Mathf.Sin(_time * 0.5f) * 0.012f;
        DrawCircle(U(0.37f + dx, 0.42f), 0.12f * S, Cloud, antialiased: true);
        DrawCircle(U(0.52f + dx, 0.35f), 0.16f * S, Cloud, antialiased: true);
        DrawCircle(U(0.66f + dx, 0.43f), 0.12f * S, Cloud, antialiased: true);
        DrawRect(new Rect2(U(0.37f + dx, 0.42f), new Vector2(0.29f, 0.12f) * S), Cloud);
    }

    /// <summary>A gold flame with a cream core sways over a bronze brazier; sparks rise and fade.</summary>
    private void DrawFestival()
    {
        float sway = Mathf.Sin(_time * 1.4f) * 0.024f;
        float lift = Mathf.Sin(_time * 1.8f) * 0.014f;

        // Sparks first, so they never cover the flame.
        for (int i = 0; i < 3; i++)
        {
            float f = Frac(_time * 0.32f + i * 0.33f);
            float x = 0.50f + (i - 1) * 0.12f + Mathf.Sin(_time * 0.9f + i) * 0.02f;
            DrawCircle(U(x, 0.40f - f * 0.26f), Mathf.Max(0.8f, 0.022f * S), new Color(Flame, 0.36f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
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
                new Color(0.70f, 0.70f, 0.72f, 0.08f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }

        // Pole and finial.
        DrawLine(U(0.30f, 0.17f), U(0.30f, 0.87f), Wood, Mathf.Max(2f, 0.055f * S), true);
        DrawCircle(U(0.30f, 0.16f), Mathf.Max(1.5f, 0.045f * S), Finial, antialiased: true);

        // Cloth: convex strips whose edges follow a travelling wave that grows away from the pole. The stripe is one
        // of the strips, so it ripples with the cloth.
        const float left = 0.32f, right = 0.78f, top = 0.22f, bottom = 0.56f, notch = 0.68f;
        float W(float x) => Mathf.Sin(_time * 1.5f - x * 9f) * 0.018f * ((x - left) / (right - left));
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

    /// <summary>A pale-gold comet head with a solid ember tail glides a little along its path; two faint stars twinkle.</summary>
    private void DrawComet()
    {
        // Faint stars first, so the comet always covers them.
        for (int i = 0; i < 2; i++)
        {
            float a = 0.10f + 0.20f * (0.5f + 0.5f * Mathf.Sin(_time * 1.3f + i * 2.1f));
            var at = i == 0 ? U(0.28f, 0.26f) : U(0.74f, 0.76f);
            DrawCircle(at, Mathf.Max(0.8f, 0.022f * S), new Color(Head, a), antialiased: true);
        }

        // Head and tail travel together along the diagonal from lower left to upper right.
        float t = Mathf.Sin(_time * 0.45f) * 0.03f;
        var head = new Vector2(0.68f + t, 0.32f - t);
        var dir = new Vector2(-0.70f, 0.70f);   // towards the tail, already unit length
        var side = new Vector2(dir.Y, -dir.X);
        float len = 0.46f + Mathf.Sin(_time * 0.9f) * 0.02f;
        // A soft outer glow on the tail, then the solid tail: a long taper that is widest at the head.
        var tip = head + dir * (len + 0.06f);
        Poly(new Color(Tail, 0.25f), head + side * 0.15f, head - side * 0.15f, tip);
        Poly(Tail, head + side * 0.105f, head - side * 0.105f, head + dir * len);
        DrawCircle(U(head.X, head.Y), 0.13f * S, Head, antialiased: true);
    }

    /// <summary>A gold wheat sheaf tied with a green band leans in a soft wind; chaff drifts off to the right.</summary>
    private void DrawHarvest()
    {
        float lean = Mathf.Sin(_time * 1.1f) * 0.03f;

        // Chaff behind the sheaf: three flecks that drift right and fade.
        for (int i = 0; i < 3; i++)
        {
            float f = Frac(_time * 0.30f + i * 0.33f);
            DrawCircle(U(0.56f + f * 0.30f, 0.30f + i * 0.08f + Mathf.Sin(_time + i) * 0.02f), Mathf.Max(0.8f, 0.018f * S),
                new Color(Grain, 0.40f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }

        // Five stalks fan out from the band; their heads lean with the wind, the base stays put.
        float stalk = Mathf.Max(1.5f, 0.035f * S);
        float[] tops = { 0.30f, 0.40f, 0.50f, 0.60f, 0.70f };
        for (int i = 0; i < tops.Length; i++)
        {
            float tx = tops[i] + lean * (1f - Mathf.Abs(i - 2) * 0.2f);
            float ty = 0.24f + Mathf.Abs(i - 2) * 0.04f;
            DrawLine(U(0.50f, 0.62f), U(tx, ty + 0.10f), Grain, stalk, true);
            // The grain head: a small kernel diamond on top of the stalk.
            Poly(Grain, new(tx, ty - 0.02f), new(tx + 0.045f, ty + 0.07f), new(tx, ty + 0.15f), new(tx - 0.045f, ty + 0.07f));
        }
        // The lower stalks spread into a foot under the band.
        DrawLine(U(0.50f, 0.62f), U(0.38f, 0.86f), Grain, stalk, true);
        DrawLine(U(0.50f, 0.62f), U(0.50f, 0.87f), Grain, stalk, true);
        DrawLine(U(0.50f, 0.62f), U(0.62f, 0.86f), Grain, stalk, true);

        // The band that ties the sheaf, always solid.
        Poly(Band, new(0.39f, 0.58f), new(0.61f, 0.58f), new(0.61f, 0.67f), new(0.39f, 0.67f));
    }

    /// <summary>An ivory moon inside a faint red haze; a crimson shadow slides slowly across part of its face.</summary>
    private void DrawBloodMoon()
    {
        var c = new Vector2(0.50f, 0.52f);
        const float r = 0.27f;

        // The haze pulses softly behind the moon.
        float glow = 0.10f + 0.06f * Mathf.Sin(_time * 0.8f);
        DrawCircle(U(c.X, c.Y), (r + 0.08f) * S, new Color(Shadow, glow), antialiased: true);

        DrawCircle(U(c.X, c.Y), r * S, Moon, antialiased: true);

        // The shadow is the lens where a same-sized disc, offset by d to the right, overlaps the moon. d stays between
        // 0.7r and 1.3r so the moon's ivory face always shows next to the shadow.
        float d = r * (1.0f + 0.3f * Mathf.Sin(_time * 0.35f));
        float a = Mathf.Acos(d / (2f * r));
        const int steps = 12;
        // The moon's own edge inside the shadow disc (both corners included), then the shadow disc's edge inside the
        // moon without its two end points, which are those same corners: a repeated point would break the polygon.
        var lens = new Vector2[steps * 2];
        for (int i = 0; i <= steps; i++)
        {
            float ang = -a + 2f * a * i / steps;
            lens[i] = U(c.X + r * Mathf.Cos(ang), c.Y + r * Mathf.Sin(ang));
        }
        for (int i = 1; i < steps; i++)
        {
            float back = Mathf.Pi - a + 2f * a * i / steps;
            lens[steps + i] = U(c.X + d + r * Mathf.Cos(back), c.Y + r * Mathf.Sin(back));
        }
        DrawColoredPolygon(lens, Shadow);
    }
}
