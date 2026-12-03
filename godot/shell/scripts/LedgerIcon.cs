using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// The kinds of ledger entry a Bank card can show. Each comes only from a confirmed listing (<see cref="LedgerView"/>):
/// the practice exchange records listings, sales and withdrawals, so these are the ledger's real entry types.
/// </summary>
public enum LedgerKind { Listing, Sale, Purchase, MarketSale, Withdrawal }

/// <summary>
/// A small living ledger icon for the Bank cards, drawn in code like the other card icons (no image assets).
/// Each sits in an opaque gold-rimmed well, so the same bright marks read on Day's dusk-brown cards and Snowy night's
/// slate cards:
///   Listing    · a cream price tag swings gently from a gold nail, its ink price line steady
///   Sale       · a gold coin drops onto a short coin stack, which glints as it lands (gold in)
///   Purchase   · a tied burlap sack settles with a small bounce as a gold coin arcs away (gold out)
///   MarketSale · silver balance scales tip slowly between a gold weight and a cream bundle (other players' trades)
///   Withdrawal · a cream note slides back toward its slot while an ink cross is struck through it and fades
/// In Snowy night one faint flake drifts along the well's edge. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class LedgerIcon : Control
{
    public const float Side = 46f;

    public LedgerKind Kind { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public LedgerIcon() : this(LedgerKind.Listing, "") { }

    /// <param name="id">The entry id: staggers the loop (the same way every run) so neighbouring cards do not move
    /// in step.</param>
    public LedgerIcon(LedgerKind kind, string id)
    {
        Kind = kind;
        int s = (int)kind * 7;
        foreach (char c in id ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.173f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Gold = new(1.00f, 0.82f, 0.36f);
    private static readonly Color GoldEdge = new(0.50f, 0.34f, 0.08f);
    private static readonly Color Cream = new(0.95f, 0.90f, 0.76f);
    private static readonly Color Ink = new(0.30f, 0.22f, 0.16f);
    private static readonly Color Burlap = new(0.86f, 0.74f, 0.52f);
    private static readonly Color Cord = new(0.36f, 0.24f, 0.12f);
    private static readonly Color Silver = new(0.86f, 0.89f, 0.94f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Kind switch
    {
        LedgerKind.Sale => Gold,
        LedgerKind.Purchase => Burlap,
        LedgerKind.MarketSale => Silver,
        _ => Cream,
    };

    /// <summary>The icon's detail (price line, coin edge, cord, weight, cross), held to 3:1 against
    /// <see cref="AccentBackgroundColor"/>.</summary>
    public Color AccentColor => Kind switch
    {
        LedgerKind.Sale => GoldEdge,
        LedgerKind.Purchase => Cord,
        LedgerKind.MarketSale => Gold,
        _ => Ink,
    };

    /// <summary>What the detail sits on: the tag or note, the coins, the sack or the well.</summary>
    public Color AccentBackgroundColor => Kind switch
    {
        LedgerKind.Sale => Gold,
        LedgerKind.Purchase => Burlap,
        LedgerKind.MarketSale => WellColor,
        _ => Cream,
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
        switch (Kind)
        {
            case LedgerKind.Listing: DrawTag(); break;
            case LedgerKind.Sale: DrawCoins(); break;
            case LedgerKind.Purchase: DrawSack(); break;
            case LedgerKind.MarketSale: DrawScales(); break;
            default: DrawNote(); break;
        }
        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.04f);
            DrawCircle(U(0.92f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.13f + f * 0.68f), Mathf.Max(0.8f, 0.020f * S),
                new Color(0.92f, 0.95f, 1f, 0.10f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    /// <summary>A price tag swinging from a nail: a small pendulum on a five-second sway.</summary>
    private void DrawTag()
    {
        var nail = U(0.50f, 0.16f);
        float angle = Mathf.Sin(_time * 1.25f) * 0.12f;
        Vector2 R(float x, float y)
        {
            var p = new Vector2(x - 0.50f, y - 0.16f) * S;
            return nail + p.Rotated(angle);
        }
        DrawLine(nail, R(0.50f, 0.32f), Cream, Mathf.Max(1f, 0.025f * S), true);
        DrawColoredPolygon(new[] { R(0.50f, 0.30f), R(0.72f, 0.42f), R(0.72f, 0.84f), R(0.28f, 0.84f), R(0.28f, 0.42f) }, Cream);
        DrawCircle(R(0.50f, 0.40f), 0.035f * S, WellColor, antialiased: true);
        // The ink price: a coin mark and a steady line.
        DrawArc(R(0.40f, 0.60f), 0.065f * S, 0f, Mathf.Tau, 14, Ink, Mathf.Max(1f, 0.030f * S), true);
        // Crisp (not antialiased) so the ink keeps its exact colour at 46 px.
        DrawLine(R(0.52f, 0.60f), R(0.64f, 0.60f), Ink, Mathf.Max(2f, 0.045f * S));
        DrawLine(R(0.36f, 0.73f), R(0.64f, 0.73f), Ink, Mathf.Max(2f, 0.045f * S));
        DrawCircle(nail, Mathf.Max(1.5f, 0.045f * S), Gold, antialiased: true);
    }

    private void Coin(Vector2 c, float w, float h)
    {
        DrawRect(new Rect2(c - new Vector2(w, h) * S / 2f, new Vector2(w, h) * S), Gold);
        DrawLine(c + new Vector2(-w / 2f, h / 2f) * S, c + new Vector2(w / 2f, h / 2f) * S, GoldEdge, Mathf.Max(1.5f, 0.034f * S));
    }

    /// <summary>A coin drops onto a stack (gold coming in), lands with a glint, then rests before the next loop.</summary>
    private void DrawCoins()
    {
        const float w = 0.44f, h = 0.10f;
        for (int i = 0; i < 4; i++) Coin(U(0.48f + (i % 2 == 0 ? 0f : 0.03f), 0.80f - i * h), w, h);

        float t = Frac(_time / 4.8f);
        float fall = Mathf.Clamp(t / 0.30f, 0f, 1f);
        float y = Mathf.Lerp(0.14f, 0.80f - 4 * h, fall * fall);
        float a = t < 0.80f ? 1f : 1f - Mathf.SmoothStep(0.80f, 1f, t);
        var top = U(0.49f, y);
        DrawRect(new Rect2(top - new Vector2(w, h) * S / 2f, new Vector2(w, h) * S), new Color(Gold, a));
        DrawLine(top + new Vector2(-w / 2f, h / 2f) * S, top + new Vector2(w / 2f, h / 2f) * S, new Color(GoldEdge, a),
            Mathf.Max(1f, 0.028f * S));
        if (t >= 0.30f && t < 0.55f)
        {
            float k = (t - 0.30f) / 0.25f;
            DrawLine(U(0.30f + 0.36f * k, 0.36f), U(0.34f + 0.36f * k, 0.36f), new Color(Colors.White, 0.35f * Mathf.Sin(k * Mathf.Pi)),
                Mathf.Max(1f, 0.035f * S), true);
        }
    }

    /// <summary>A tied sack settles with a small squash, while a coin arcs away (gold going out).</summary>
    private void DrawSack()
    {
        float t = Frac(_time / 5.2f);
        float squash = t < 0.25f ? Mathf.Sin(t / 0.25f * Mathf.Pi) * 0.04f : 0f;
        float wide = 1f + squash, tall = 1f - squash;
        Vector2 B(float x, float y) => U(0.50f + (x - 0.50f) * wide, 0.86f - (0.86f - y) * tall);

        const int steps = 14;
        var body = new Vector2[steps + 3];
        for (int i = 0; i <= steps; i++)
        {
            float a = Mathf.Pi * i / steps;
            body[i] = B(0.50f + Mathf.Cos(a) * 0.28f, 0.62f + Mathf.Sin(a) * 0.24f);
        }
        body[steps + 1] = B(0.40f, 0.44f);
        body[steps + 2] = B(0.60f, 0.44f);
        DrawColoredPolygon(body, Burlap);
        // Neck, tied with a dark cord.
        DrawColoredPolygon(new[] { B(0.42f, 0.44f), B(0.36f, 0.26f), B(0.64f, 0.26f), B(0.58f, 0.44f) }, Burlap);
        DrawLine(B(0.39f, 0.40f), B(0.61f, 0.40f), Cord, Mathf.Max(2f, 0.050f * S));
        DrawLine(B(0.38f, 0.66f), B(0.62f, 0.66f), Cord, Mathf.Max(1.5f, 0.032f * S));

        if (t > 0.30f && t < 0.75f)
        {
            float k = (t - 0.30f) / 0.45f;
            var c = U(0.62f + 0.22f * k, 0.30f - 0.22f * Mathf.Sin(k * Mathf.Pi * 0.8f));
            float a = Mathf.Sin(k * Mathf.Pi);
            DrawCircle(c, 0.065f * S, new Color(Gold, a), antialiased: true);
            DrawArc(c, 0.065f * S, 0f, Mathf.Tau, 12, new Color(GoldEdge, a), Mathf.Max(1f, 0.022f * S), true);
        }
    }

    /// <summary>Balance scales that tip slowly between a gold weight and a cream bundle.</summary>
    private void DrawScales()
    {
        float tilt = Mathf.Sin(_time * 0.7f) * 0.10f;
        var pivot = U(0.50f, 0.28f);
        var arm = new Vector2(0.30f, 0f).Rotated(tilt) * S;
        var left = pivot - arm;
        var right = pivot + arm;
        float line = Mathf.Max(1f, 0.032f * S);

        DrawLine(U(0.50f, 0.28f), U(0.50f, 0.82f), Silver, Mathf.Max(1.5f, 0.045f * S), true);
        DrawLine(U(0.36f, 0.84f), U(0.64f, 0.84f), Silver, Mathf.Max(1.5f, 0.050f * S), true);
        DrawLine(left, right, Silver, line, true);
        DrawCircle(pivot, 0.045f * S, Silver, antialiased: true);

        foreach (var (end, isLeft) in new[] { (left, true), (right, false) })
        {
            var pan = end + new Vector2(0f, 0.30f * S);
            DrawLine(end, pan + new Vector2(-0.10f * S, 0f), Silver, Mathf.Max(1f, 0.018f * S), true);
            DrawLine(end, pan + new Vector2(0.10f * S, 0f), Silver, Mathf.Max(1f, 0.018f * S), true);
            DrawColoredPolygon(new[] { pan + new Vector2(-0.13f, 0f) * S, pan + new Vector2(0.13f, 0f) * S,
                pan + new Vector2(0.08f, 0.05f) * S, pan + new Vector2(-0.08f, 0.05f) * S }, Silver);
            if (isLeft) DrawCircle(pan + new Vector2(0f, -0.075f) * S, 0.075f * S, Gold, antialiased: true);
            else DrawRect(new Rect2(pan + new Vector2(-0.06f, -0.10f) * S, new Vector2(0.12f, 0.10f) * S), Cream);
        }
    }

    /// <summary>A note slides back toward its slot while an ink cross is struck through it, held, then fades.</summary>
    private void DrawNote()
    {
        float t = Frac(_time / 6.4f);
        float back = 0.04f * Mathf.SmoothStep(0f, 1f, t / 0.5f) * (1f - Mathf.SmoothStep(0.85f, 1f, t));
        Vector2 N(float x, float y) => U(x - back, y);

        // The slot: a gold bar at the left.
        DrawLine(U(0.16f, 0.22f), U(0.16f, 0.80f), Gold, Mathf.Max(1.5f, 0.045f * S), true);
        DrawColoredPolygon(new[] { N(0.22f, 0.26f), N(0.80f, 0.26f), N(0.80f, 0.78f), N(0.22f, 0.78f) }, Cream);
        DrawLine(N(0.30f, 0.38f), N(0.70f, 0.38f), Ink, Mathf.Max(2f, 0.045f * S));
        DrawLine(N(0.30f, 0.50f), N(0.62f, 0.50f), Ink, Mathf.Max(2f, 0.045f * S));

        float strike = Mathf.SmoothStep(0f, 1f, (t - 0.10f) / 0.35f);
        float fade = 1f - Mathf.SmoothStep(0.75f, 0.95f, t);
        if (strike > 0f && fade > 0f)
        {
            var ink = new Color(Ink, 0.85f * fade);
            float w = Mathf.Max(1.5f, 0.045f * S);
            float k1 = Mathf.Clamp(strike * 2f, 0f, 1f), k2 = Mathf.Clamp(strike * 2f - 1f, 0f, 1f);
            DrawLine(N(0.34f, 0.58f), N(0.34f + 0.32f * k1, 0.58f + 0.14f * k1), ink, w, true);
            if (k2 > 0f) DrawLine(N(0.66f, 0.58f), N(0.66f - 0.32f * k2, 0.58f + 0.14f * k2), ink, w, true);
        }
    }
}
