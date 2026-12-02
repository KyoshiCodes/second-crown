using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living scroll for the Quests cards, drawn in code like the guild banners (no image assets).
/// A cream parchment sheet hangs between two wooden rollers in an opaque gold-rimmed well. The lower roller eases
/// down and back so the sheet unrolls a little and rolls up again; three ink lines write themselves in turn and fade;
/// a wax seal in the card's tint hangs from the lower roller with a soft glint. The parchment stays the same bright
/// cream and the ink the same dark brown in every style, so the scroll reads on Day's dusk-brown cards and Snowy
/// night's slate cards alike. In Snowy night one flake drifts along the well's edge. Motion advances at most 30 times
/// per second (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class QuestScroll : Control
{
    public const float Side = 44f;

    /// <summary>The wax seal's colour.</summary>
    public Color Seal { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public QuestScroll() : this(new Color(0.81f, 0.37f, 0.33f), "") { }

    /// <param name="seed">Staggers the loop (the same way every run) so neighbouring scrolls do not unroll in step.
    /// The Quests panel passes the signed-in account id from the login token plus the card id.</param>
    public QuestScroll(Color seal, string seed)
    {
        Seal = seal;
        int s = 0;
        foreach (char c in seed ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.191f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Parchment = new(0.95f, 0.90f, 0.76f);
    private static readonly Color Ink = new(0.30f, 0.20f, 0.12f);
    private static readonly Color Wood = new(0.62f, 0.44f, 0.26f);
    private static readonly Color WoodEnd = new(0.85f, 0.70f, 0.45f);

    /// <summary>The scroll's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Parchment;
    /// <summary>The ink, which the check holds against the parchment.</summary>
    public Color InkColor => Ink;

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

    // Sheet geometry in unit space: the top roller is fixed; the lower roller eases between BottomMin and BottomMax.
    private const float Left = 0.26f, Right = 0.74f, Top = 0.20f, BottomMin = 0.64f, BottomMax = 0.72f;
    private const float Loop = 7.2f;

    public override void _Draw()
    {
        if (_well == null)
        {
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 6, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));

        // Unroll: a smooth ease out and back over one loop, so the sheet never snaps.
        float phase = Frac(_time / Loop);
        float open = 0.5f - 0.5f * Mathf.Cos(phase * Mathf.Tau);
        float bottom = BottomMin + (BottomMax - BottomMin) * open;

        // The sheet, with a faint shade along its right edge for depth.
        DrawRect(new Rect2(U(Left, Top), new Vector2(Right - Left, bottom - Top) * S), Parchment);
        DrawRect(new Rect2(U(Right - 0.04f, Top), new Vector2(0.04f, bottom - Top) * S), new Color(0f, 0f, 0f, 0.08f));

        // Three ink lines write in turn across the first part of the loop, hold, then fade together before it restarts.
        float write = Mathf.Clamp(phase / 0.6f, 0f, 1f);
        float fade = phase < 0.8f ? 1f : 1f - (phase - 0.8f) / 0.2f;
        float lineWidth = Mathf.Max(1f, 0.035f * S);
        for (int i = 0; i < 3; i++)
        {
            float y = Top + 0.10f + i * 0.11f;
            if (y > bottom - 0.06f) break;
            float k = Mathf.Clamp(write * 3f - i, 0f, 1f);
            if (k <= 0f) continue;
            float x0 = Left + 0.07f, x1 = Right - 0.07f - (i == 2 ? 0.10f : 0f);
            DrawLine(U(x0, y), U(x0 + (x1 - x0) * k, y), new Color(Ink, 0.85f * fade), lineWidth, true);
        }

        // Rollers: a wooden rod with bright end caps, drawn over the sheet's edges.
        void Roller(float y)
        {
            DrawLine(U(Left - 0.05f, y), U(Right + 0.05f, y), Wood, Mathf.Max(2f, 0.08f * S), true);
            DrawCircle(U(Left - 0.07f, y), Mathf.Max(1.5f, 0.05f * S), WoodEnd, antialiased: true);
            DrawCircle(U(Right + 0.07f, y), Mathf.Max(1.5f, 0.05f * S), WoodEnd, antialiased: true);
        }
        Roller(Top);
        Roller(bottom);

        // Wax seal on a short ribbon from the lower roller, with a glint that passes once per loop.
        var ribbonTop = U(0.50f, bottom);
        var seal = U(0.50f, bottom + 0.08f);
        DrawLine(ribbonTop, seal, new Color(Seal, 0.9f), Mathf.Max(1f, 0.04f * S), true);
        float r = Mathf.Max(2f, 0.095f * S);
        DrawCircle(seal, r, Seal, antialiased: true);
        DrawCircle(seal, r * 0.55f, new Color(0f, 0f, 0f, 0.18f), antialiased: true);
        float glint = Mathf.Max(0f, Mathf.Sin(Frac(_time / 4.3f) * Mathf.Tau));
        if (glint > 0f)
            DrawCircle(seal + new Vector2(-r * 0.35f, -r * 0.35f), r * 0.28f, new Color(1f, 1f, 1f, 0.35f * glint), antialiased: true);

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.04f);
            DrawCircle(U(0.90f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.12f + f * 0.70f), Mathf.Max(0.8f, 0.018f * S),
                new Color(0.92f, 0.95f, 1f, 0.13f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }
}
