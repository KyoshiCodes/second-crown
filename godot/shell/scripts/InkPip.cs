using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living ink pip for the Bank ledger cards, drawn in code like the zone and skill icons (no image assets).
/// A cream quill leans into an opaque gold-rimmed well; its nib traces a tiny writing stroke, the stroke's ink
/// dries away, and the ink blot under the nib breathes. The ink takes the entry's status tint (open = gold,
/// sold = green, withdrawn = grey), while the quill stays the same bright cream, so the pip reads on Day's
/// dusk-brown cards and Snowy night's slate cards alike. In Snowy night one flake drifts along the well's edge.
/// Motion advances at most 30 times per second (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden.
/// Purely visual: no state, no requests.
/// </summary>
public partial class InkPip : Control
{
    public const float Side = 36f;

    /// <summary>The ledger status this pip tints its ink for: "open", "sold" or "cancelled".</summary>
    public string Status { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public InkPip() : this("open", "") { }

    /// <param name="id">The entry id: staggers the loop (the same way every run) so neighbouring cards do not
    /// write in lockstep.</param>
    public InkPip(string status, string id)
    {
        Status = status;
        int seed = 0;
        foreach (char c in id ?? "") seed = (seed * 31 + c) % 97;
        _time = seed * 0.173f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Feather = new(0.95f, 0.90f, 0.76f);
    private static readonly Color Vane = new(0.80f, 0.74f, 0.60f);
    private static readonly Color Shaft = new(0.66f, 0.55f, 0.38f);
    private static readonly Color Nib = new(0.30f, 0.26f, 0.22f);

    /// <summary>The ink for this entry's status.</summary>
    public Color InkColor => Status switch
    {
        "sold" => ShellTheme.Good,
        "open" => ShellTheme.BrightGold,
        _ => new Color(0.68f, 0.70f, 0.74f),
    };

    /// <summary>The pip's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Feather;

    /// <summary>The well's fill: the theme's field colour, so it follows the style.</summary>
    public Color WellColor => (GetThemeStylebox("normal", "LineEdit") as StyleBoxFlat)?.BgColor ?? Colors.Black;

    public override void _Ready()
    {
        CustomMinimumSize = new Vector2(Side, Side);
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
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
    private Vector2 U(Vector2 p) => U(p.X, p.Y);

    private static float Frac(float v) => v - Mathf.Floor(v);

    public override void _Draw()
    {
        if (_well == null)
        {
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 6, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));

        // One writing cycle: the nib traces a short wavy stroke, lifts, and the stroke's ink dries away.
        const float cycle = 4.2f;
        float t = Frac(_time / cycle);
        float write = Mathf.Clamp(t / 0.55f, 0f, 1f);
        float dry = t < 0.55f ? 1f : 1f - Mathf.Clamp((t - 0.55f) / 0.40f, 0f, 1f);

        var ink = InkColor;
        // The ink blot the quill rests over breathes a little.
        float breathe = 1f + 0.10f * Mathf.Sin(_time * 1.9f);
        DrawCircle(U(0.17f, 0.84f), 0.075f * S * breathe, new Color(ink, 0.85f), antialiased: true);
        DrawCircle(U(0.26f, 0.87f), 0.03f * S, new Color(ink, 0.55f), antialiased: true);

        // The stroke written so far.
        const int steps = 10;
        var line = new Vector2[steps + 1];
        int drawn = Mathf.Max(1, Mathf.RoundToInt(write * steps));
        for (int i = 0; i <= steps; i++) line[i] = U(Stroke(i / (float)steps));
        if (dry > 0.01f)
            DrawPolyline(line[..(drawn + 1)], new Color(ink, 0.9f * dry), Mathf.Max(1.2f, 0.045f * S), true);

        // The nib follows the stroke while writing, then lifts back toward the blot.
        var tip = t < 0.55f ? Stroke(write) : Stroke(1f).Lerp(new Vector2(0.17f, 0.76f), Mathf.Clamp((t - 0.55f) / 0.45f, 0f, 1f));
        DrawQuill(tip);

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.07f);
            DrawCircle(U(0.90f + Mathf.Sin(_time * 0.7f) * 0.012f, 0.12f + f * 0.70f), Mathf.Max(0.8f, 0.03f * S),
                new Color(0.92f, 0.95f, 1f, 0.22f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    /// <summary>A short wavy line along the lower left of the well, from 0 to 1.</summary>
    private static Vector2 Stroke(float k) =>
        new(0.16f + 0.30f * k, 0.78f - 0.04f * Mathf.Sin(k * Mathf.Tau * 1.5f));

    private void DrawQuill(Vector2 tip)
    {
        // The quill leans up and to the right from its nib; the whole feather moves with the nib.
        var dir = new Vector2(0.55f, -1f).Normalized();
        var side = new Vector2(-dir.Y, dir.X);
        var a = tip;
        var nibEnd = tip + dir * 0.12f;
        var top = tip + dir * 0.62f;

        DrawColoredPolygon(new[] { U(a), U(nibEnd + side * 0.035f), U(nibEnd - side * 0.035f) }, Nib);
        // The feather: a broad vane on one side of the shaft, a narrow one on the other.
        DrawColoredPolygon(new[]
        {
            U(nibEnd), U(nibEnd + dir * 0.12f + side * 0.14f), U(top - dir * 0.18f + side * 0.15f),
            U(top), U(top - dir * 0.20f - side * 0.07f), U(nibEnd + dir * 0.16f - side * 0.06f),
        }, Feather);
        DrawColoredPolygon(new[] { U(nibEnd + dir * 0.30f + side * 0.12f), U(nibEnd + dir * 0.36f + side * 0.16f),
            U(nibEnd + dir * 0.24f + side * 0.15f) }, Vane);
        DrawLine(U(nibEnd), U(top - dir * 0.04f), Shaft, Mathf.Max(1f, 0.028f * S), true);
    }
}
