using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living banner pip for the Guild roster cards, drawn in code like the ink pips (no image assets).
/// A cream pole with a round finial stands at the left of an opaque gold-rimmed well; a swallowtail pennant in the
/// card's tint ripples from it, carrying a cream chevron that rides the wave. The pole, finial and chevron stay the
/// same bright cream, so the pip reads on Day's dusk-brown cards and Snowy night's slate cards alike. In Snowy night
/// one flake drifts along the well's edge. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class GuildBanner : Control
{
    public const float Side = 44f;

    /// <summary>The pennant's cloth colour.</summary>
    public Color Cloth { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public GuildBanner() : this(new Color(0.81f, 0.37f, 0.33f), "") { }

    /// <param name="seed">Staggers the ripple (the same way every run) so neighbouring banners do not wave in step.
    /// The roster passes the signed-in account id from the login token plus the card id.</param>
    public GuildBanner(Color cloth, string seed)
    {
        Cloth = cloth;
        int s = 0;
        foreach (char c in seed ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.173f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Cream = new(0.95f, 0.90f, 0.76f);

    /// <summary>The pip's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Cream;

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

    // Pennant geometry in unit space: hoisted on the pole at x = PoleX between Top and Bottom, flying to Tip.
    private const float PoleX = 0.26f, Top = 0.20f, Bottom = 0.56f, Tip = 0.86f;

    /// <summary>The ripple's vertical offset at k (0 = pole, 1 = tip): pinned at the pole, growing toward the tail.</summary>
    private float Wave(float k) => 0.024f * k * Mathf.Sin(_time * 1.35f - k * 4.2f);

    public override void _Draw()
    {
        if (_well == null)
        {
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 6, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));

        // The cloth: top and bottom edges ripple together; the tail is cut into a swallowtail notch.
        const int steps = 8;
        var top = new Vector2[steps + 1];
        var bottom = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float k = i / (float)steps;
            float x = PoleX + (Tip - PoleX) * k;
            float w = Wave(k);
            // The cloth narrows slightly toward the tail.
            float taper = 0.03f * k;
            top[i] = U(x, Top + taper + w);
            bottom[i] = U(x, Bottom - taper + w);
        }
        float notchK = 0.80f;
        var notch = U(PoleX + (Tip - PoleX) * notchK, (Top + Bottom) / 2f + Wave(notchK));
        var cloth = new Vector2[2 * steps + 3];
        for (int i = 0; i <= steps; i++) cloth[i] = top[i];
        cloth[steps + 1] = notch;
        for (int i = 0; i <= steps; i++) cloth[steps + 2 + i] = bottom[steps - i];
        DrawColoredPolygon(cloth, Cloth);

        // Fade the fold at both ends of its travel and keep it inside the swallowtail notch.
        float phase = Frac(_time / 5.6f);
        float fk = 0.14f + phase * 0.60f;
        float fx = PoleX + (Tip - PoleX) * fk;
        float fw = Wave(fk);
        DrawLine(U(fx, Top + 0.04f + fw), U(fx, Bottom - 0.04f + fw),
            new Color(0f, 0f, 0f, 0.12f * Mathf.Sin(phase * Mathf.Pi)), Mathf.Max(1f, 0.04f * S), true);

        // The chevron rides the cloth near its middle.
        float ck = 0.42f;
        float cx = PoleX + (Tip - PoleX) * ck;
        float cy = (Top + Bottom) / 2f + Wave(ck);
        DrawColoredPolygon(new[]
        {
            U(cx - 0.12f, cy - 0.09f), U(cx, cy + 0.03f), U(cx + 0.12f, cy - 0.09f),
            U(cx + 0.12f, cy - 0.01f), U(cx, cy + 0.11f), U(cx - 0.12f, cy - 0.01f),
        }, Cream);

        // Pole and finial, drawn last so the cloth's hoist tucks behind them.
        DrawLine(U(PoleX, 0.14f), U(PoleX, 0.88f), Cream, Mathf.Max(1.5f, 0.06f * S), true);
        DrawCircle(U(PoleX, 0.12f), Mathf.Max(1.5f, 0.06f * S), Cream, antialiased: true);
        DrawLine(U(PoleX - 0.08f, 0.88f), U(PoleX + 0.08f, 0.88f), Cream, Mathf.Max(1.2f, 0.045f * S), true);

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.04f);
            DrawCircle(U(0.92f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.13f + f * 0.68f), Mathf.Max(0.8f, 0.018f * S),
                new Color(0.92f, 0.95f, 1f, 0.13f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }
}
