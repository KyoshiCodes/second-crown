using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// The Character panel's living portrait, drawn in code like the icons and backdrops (no image assets). A hero bust
/// stands in front of a hanging banner inside an opaque gold-rimmed well, so it reads on Day's dusk-brown cards and on
/// Snowy night's slate cards:
///   · the chest and shoulders rise and fall in a slow breath
///   · the banner behind ripples and the cloak sways a little
///   · a soft glint crosses the circlet every few seconds
///   · Snowy night adds three faint flakes near the edges of the well
/// The banner takes its colour from the confirmed crest (<see cref="Crest"/>); before a confirmed read it stays a
/// neutral grey-blue. Motion advances at most 30 times per second (<see cref="SceneBackdrop.MotionStep"/>) and stops
/// while the portrait is hidden. Purely visual: no state of its own, no requests.
/// </summary>
public partial class HeroPortrait : Control
{
    public static readonly Vector2 Area = new(150f, 180f);

    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;
    /// <summary>The confirmed crest id, or "" before a confirmed read. Read every frame.</summary>
    public Func<string> Crest { get; set; } = () => "";

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Armor = new(0.86f, 0.89f, 0.94f);
    private static readonly Color ArmorShade = new(0.62f, 0.66f, 0.74f);
    private static readonly Color Skin = new(0.93f, 0.78f, 0.64f);
    private static readonly Color Hair = new(0.42f, 0.28f, 0.18f);
    private static readonly Color Cloak = new(0.58f, 0.18f, 0.20f);
    private static readonly Color Pole = new(0.66f, 0.45f, 0.26f);
    private static readonly Color Unconfirmed = new(0.40f, 0.46f, 0.56f);

    /// <summary>The portrait's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Armor;

    /// <summary>The well's fill: the theme's field colour, so it follows the style.</summary>
    public Color WellColor => (GetThemeStylebox("normal", "LineEdit") as StyleBoxFlat)?.BgColor ?? Colors.Black;

    /// <summary>A stable banner colour for a crest id (no randomised string hash, so it is the same every run).</summary>
    public static Color BannerFor(string crest)
    {
        if (string.IsNullOrWhiteSpace(crest)) return Unconfirmed;
        switch (crest.Trim().ToLowerInvariant())
        {
            case "sun": return new Color(0.78f, 0.56f, 0.18f);
            case "moon": return new Color(0.30f, 0.38f, 0.66f);
            case "wolf": return new Color(0.42f, 0.46f, 0.50f);
            case "oak": return new Color(0.26f, 0.50f, 0.28f);
        }
        int sum = 0;
        foreach (char c in crest) sum = (sum * 31 + c) & 0xFFFF;
        Color[] palette = { new(0.62f, 0.20f, 0.24f), new(0.24f, 0.44f, 0.58f), new(0.46f, 0.28f, 0.58f), new(0.28f, 0.50f, 0.36f) };
        return palette[sum % palette.Length];
    }

    public override void _Ready()
    {
        CustomMinimumSize = Area;
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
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

    private Vector2 U(float x, float y) => new(x * Size.X, y * Size.Y);
    private float W => Size.X;

    private static float Frac(float v) => v - Mathf.Floor(v);

    public override void _Draw()
    {
        if (_well == null)
        {
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.75f), 2, 10, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(Vector2.Zero, Size));
        DrawBanner();
        DrawBust();
        if (Mode() == ShellMode.Night) DrawWellSnow();
    }

    private void DrawBanner()
    {
        var cloth = BannerFor(Crest());
        // The crossbar and its finials.
        DrawLine(U(0.18f, 0.10f), U(0.82f, 0.10f), Pole, Mathf.Max(2f, 0.025f * W), true);
        DrawCircle(U(0.18f, 0.10f), 0.025f * W, ShellTheme.DeepGold);
        DrawCircle(U(0.82f, 0.10f), 0.025f * W, ShellTheme.DeepGold);
        // A swallowtail cloth whose edges ripple slowly; points are built top to bottom down each side.
        const int steps = 8;
        var points = new Vector2[steps * 2 + 3];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float wave = Mathf.Sin(_time * 1.3f + t * 3.2f) * 0.012f * t;
            float y = 0.11f + t * 0.62f;
            points[i] = U(0.24f + wave, y);
            points[steps * 2 + 2 - i] = U(0.76f + wave, y);
        }
        float tail = Mathf.Sin(_time * 1.3f + 3.2f) * 0.012f;
        // The tail notch sits between the left bottom and the right bottom corners.
        points[steps + 1] = U(0.50f + tail, 0.63f);
        DrawColoredPolygon(points, cloth);
        // A soft fold that drifts across the cloth.
        float fold = Frac(_time / 5.0f);
        float fx = 0.28f + fold * 0.44f;
        DrawLine(U(fx, 0.13f), U(fx + 0.01f, 0.66f), new Color(Colors.Black, 0.10f * Mathf.Sin(fold * Mathf.Pi)), 0.05f * W);
        // Gold trim along the top.
        DrawLine(U(0.24f, 0.13f), U(0.76f, 0.13f), new Color(ShellTheme.DeepGold, 0.85f), Mathf.Max(1.5f, 0.012f * W), true);
    }

    private void DrawBust()
    {
        // One slow breath (about 4.2 s): shoulders rise a little and the chest widens a touch.
        float breath = (Mathf.Sin(_time * Mathf.Tau / 4.2f) + 1f) * 0.5f;
        float rise = breath * 0.012f;
        float widen = 1f + breath * 0.018f;
        float sway = Mathf.Sin(_time * 0.8f) * 0.008f;

        // Cloak behind the shoulders, swaying slightly at the hem.
        DrawColoredPolygon(new[]
        {
            U(0.30f, 0.60f - rise), U(0.70f, 0.60f - rise),
            U(0.86f + sway, 0.97f), U(0.14f + sway, 0.97f),
        }, Cloak);

        // Shoulders and chest plate.
        float cx = 0.5f, half = 0.26f * widen;
        var chest = new[]
        {
            U(cx - 0.10f, 0.62f - rise), U(cx + 0.10f, 0.62f - rise),
            U(cx + half, 0.74f - rise), U(cx + half + 0.02f, 0.97f),
            U(cx - half - 0.02f, 0.97f), U(cx - half, 0.74f - rise),
        };
        DrawColoredPolygon(chest, Armor);
        // Pauldrons.
        DrawCircle(U(cx - half + 0.05f, 0.75f - rise), 0.07f * W, ArmorShade);
        DrawCircle(U(cx + half - 0.05f, 0.75f - rise), 0.07f * W, ArmorShade);
        // A gold clasp and a central ridge.
        DrawLine(U(cx, 0.68f - rise), U(cx, 0.95f), ArmorShade, Mathf.Max(1.5f, 0.012f * W), true);
        DrawCircle(U(cx, 0.68f - rise), 0.028f * W, ShellTheme.BrightGold);

        // Neck and head, which rise slightly less than the shoulders.
        float headRise = rise * 0.6f;
        DrawRect(new Rect2(U(cx - 0.05f, 0.53f - headRise), new Vector2(0.10f * Size.X, 0.10f * Size.Y)), Skin.Darkened(0.12f));
        var head = U(cx, 0.43f - headRise);
        float r = 0.13f * W;
        DrawCircle(head, r, Skin);
        // Hair cap over the top of the head.
        var hair = new Vector2[10];
        for (int i = 0; i < hair.Length; i++)
        {
            float a = Mathf.Pi + i / (float)(hair.Length - 1) * Mathf.Pi;
            hair[i] = head + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (r * 1.04f);
        }
        DrawColoredPolygon(hair, Hair);
        // Eyes: a slow blink every few seconds.
        float blink = Frac(_time / 5.6f) > 0.97f ? 0.25f : 1f;
        foreach (float side in new[] { -1f, 1f })
            DrawRect(new Rect2(head + new Vector2(side * r * 0.40f - r * 0.10f, r * 0.05f), new Vector2(r * 0.20f, r * 0.14f * blink)), Hair.Darkened(0.4f));

        // Circlet with three points and a glint that passes along it.
        float cy = head.Y - r * 0.55f;
        var band = new Rect2(head.X - r * 0.95f, cy, r * 1.9f, r * 0.24f);
        DrawRect(band, ShellTheme.DeepGold);
        for (int i = -1; i <= 1; i++)
        {
            float px = head.X + i * r * 0.62f;
            float h = i == 0 ? r * 0.42f : r * 0.30f;
            DrawColoredPolygon(new[] { new Vector2(px - r * 0.14f, cy), new Vector2(px, cy - h), new Vector2(px + r * 0.14f, cy) }, ShellTheme.DeepGold);
        }
        DrawCircle(new Vector2(head.X, cy + r * 0.12f), r * 0.09f, new Color(0.86f, 0.24f, 0.26f));
        float g = Frac(_time / 4.0f);
        if (g < 0.35f)
        {
            float k = g / 0.35f;
            var p = new Vector2(band.Position.X + band.Size.X * k, cy + r * 0.12f);
            DrawCircle(p, r * 0.16f, new Color(Colors.White, 0.35f * Mathf.Sin(k * Mathf.Pi)), antialiased: true);
        }
    }

    private void DrawWellSnow()
    {
        for (int i = 0; i < 3; i++)
        {
            float x = (i == 1 ? 0.92f : 0.08f + i * 0.02f) + Mathf.Sin(_time * 0.6f + i * 1.9f) * 0.01f;
            float t = Frac(_time * 0.055f + i * 0.33f);
            float y = 0.06f + t * 0.86f;
            DrawCircle(U(x, y), Mathf.Max(0.9f, 0.012f * W), new Color(0.92f, 0.95f, 1f, 0.32f * Mathf.Sin(t * Mathf.Pi)));
        }
    }
}
