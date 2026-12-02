using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The region a <see cref="RegionIcon"/> draws.</summary>
public enum RegionKind { Hold, Forest, Hills }

/// <summary>
/// A small living region icon for the Map cards, drawn in code like the event omens (no image assets), in an opaque
/// gold-rimmed well. Hold: a pale stone keep with a gently moving gold pennant and an inset gold window.
/// Forest: a broad tree with a lightly swaying canopy and drifting leaf. Hills: a dark trail across sage hills
/// under a faint cloud and a gliding bird. The main silhouettes and accents stay opaque in both styles while
/// decorative details fade. In Snowy night one flake drifts along the well's edge. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class RegionIcon : Control
{
    public const float Side = 48f;

    public RegionKind Kind { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public RegionIcon() : this(RegionKind.Hold, "") { }

    /// <param name="seed">Staggers the loop (the same way every run) so neighbouring icons do not move in step.
    /// The Map panel passes the signed-in account id from the login token plus the region id.</param>
    public RegionIcon(RegionKind kind, string seed)
    {
        Kind = kind;
        int s = 0;
        foreach (char c in seed ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.173f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Stone = new(0.90f, 0.87f, 0.80f);
    private static readonly Color Gold = new(0.98f, 0.80f, 0.36f);
    private static readonly Color WindowFrame = new(0.32f, 0.24f, 0.15f);
    private static readonly Color Canopy = new(0.56f, 0.82f, 0.46f);
    private static readonly Color CanopyShade = new(0.40f, 0.64f, 0.34f);
    private static readonly Color Trunk = new(0.80f, 0.60f, 0.38f);
    private static readonly Color Sage = new(0.70f, 0.84f, 0.54f);
    private static readonly Color FarHill = new(0.42f, 0.54f, 0.40f);
    private static readonly Color Trail = new(0.34f, 0.25f, 0.15f);
    private static readonly Color Leaf = new(0.92f, 0.70f, 0.30f);

    /// <summary>The icon's main mark (keep stone, canopy or front hill), held at 4.5:1 against the well.</summary>
    public Color KeyColor => Kind switch { RegionKind.Forest => Canopy, RegionKind.Hills => Sage, _ => Stone };
    /// <summary>The icon's accent (gold trim, trunk or trail), held at 3:1 against its surrounding colour.</summary>
    public Color AccentColor => Kind switch { RegionKind.Forest => Trunk, RegionKind.Hills => Trail, _ => Gold };
    public Color AccentBackgroundColor => Kind == RegionKind.Hills ? Sage : WellColor;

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

    private void Box(Color color, float x, float y, float w, float h) =>
        DrawRect(new Rect2(U(x, y), new Vector2(w, h) * S), color);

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
            case RegionKind.Forest: DrawForest(); break;
            case RegionKind.Hills: DrawHills(); break;
            default: DrawHold(); break;
        }

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.035f);
            DrawCircle(U(0.90f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.12f + f * 0.70f), Mathf.Max(0.8f, 0.018f * S),
                new Color(0.92f, 0.95f, 1f, 0.10f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    /// <summary>A pale keep with a gold pennant, an inset window and faint chimney smoke.</summary>
    private void DrawHold()
    {
        // Smoke first, behind the keep: two soft puffs from the left tower.
        for (int i = 0; i < 2; i++)
        {
            float f = Frac(_time * 0.10f + i * 0.5f);
            DrawCircle(U(0.27f + f * 0.06f, 0.36f - f * 0.24f), (0.04f + f * 0.04f) * S,
                new Color(0.78f, 0.78f, 0.80f, 0.10f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }

        // Side towers, central keep, crenels.
        Box(Stone, 0.20f, 0.44f, 0.16f, 0.40f);
        Box(Stone, 0.64f, 0.44f, 0.16f, 0.40f);
        Box(Stone, 0.36f, 0.34f, 0.28f, 0.50f);
        foreach (float x in new[] { 0.20f, 0.30f, 0.64f, 0.74f }) Box(Stone, x, 0.39f, 0.06f, 0.05f);
        foreach (float x in new[] { 0.36f, 0.47f, 0.58f }) Box(Stone, x, 0.29f, 0.06f, 0.05f);

        // Gate: the well colour cut into the keep, so the stone frames it.
        Box(_well.BgColor, 0.44f, 0.68f, 0.12f, 0.16f);
        DrawCircle(U(0.50f, 0.68f), 0.06f * S, _well.BgColor, antialiased: true);

        // A dark frame separates the solid gold window from the pale stone.
        Box(WindowFrame, 0.425f, 0.425f, 0.15f, 0.18f);
        Box(Gold, 0.45f, 0.45f, 0.10f, 0.13f);

        // Pole and pennant: the pennant is convex strips following a small travelling wave away from the pole.
        DrawLine(U(0.50f, 0.29f), U(0.50f, 0.10f), Stone, Mathf.Max(1.5f, 0.035f * S), true);
        const float left = 0.51f, right = 0.74f, top = 0.11f, bottom = 0.21f;
        float W(float x) => Mathf.Sin(_time * 1.1f - x * 10f) * 0.012f * ((x - left) / (right - left));
        float[] xs = { left, 0.57f, 0.63f, 0.68f };
        for (int i = 0; i < xs.Length - 1; i++)
        {
            float a = xs[i], b = xs[i + 1];
            float ta = top + (a - left) * 0.18f, tb = top + (b - left) * 0.18f;
            float ba = bottom - (a - left) * 0.18f, bb = bottom - (b - left) * 0.18f;
            Poly(Gold, new(a, ta + W(a)), new(b, tb + W(b)), new(b, bb + W(b)), new(a, ba + W(a)));
        }
        float last = xs[^1], mid = (top + bottom) / 2f;
        Poly(Gold, new(last, top + (last - left) * 0.18f + W(last)), new(right, mid + W(right)),
            new(last, bottom - (last - left) * 0.18f + W(last)));
    }

    /// <summary>A broad tree whose canopy sways over a light trunk; one leaf drifts down and fades.</summary>
    private void DrawForest()
    {
        float sway = Mathf.Sin(_time * 0.65f) * 0.012f;

        // A falling leaf, drawn first so it never covers the tree.
        float f = Frac(_time * 0.12f);
        float lx = 0.70f + Mathf.Sin(_time * 1.1f) * 0.03f, ly = 0.30f + f * 0.52f;
        DrawCircle(U(lx, ly), Mathf.Max(1f, 0.028f * S), new Color(Leaf, 0.32f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);

        // Ground shadow under the tree.
        DrawCircle(U(0.48f, 0.84f), 0.04f * S, new Color(0f, 0f, 0f, 0.12f), antialiased: true);

        // Trunk with two roots: always solid.
        Poly(Trunk, new(0.44f, 0.86f), new(0.45f, 0.56f), new(0.53f, 0.56f), new(0.54f, 0.86f));
        Poly(Trunk, new(0.38f, 0.86f), new(0.45f, 0.78f), new(0.47f, 0.86f));
        Poly(Trunk, new(0.51f, 0.86f), new(0.53f, 0.78f), new(0.60f, 0.86f));

        // Canopy: a shaded back layer, then the bright crown, swaying gently as one.
        DrawCircle(U(0.34f + sway, 0.46f), 0.13f * S, CanopyShade, antialiased: true);
        DrawCircle(U(0.66f + sway, 0.46f), 0.13f * S, CanopyShade, antialiased: true);
        DrawCircle(U(0.37f + sway, 0.40f), 0.13f * S, Canopy, antialiased: true);
        DrawCircle(U(0.63f + sway, 0.40f), 0.13f * S, Canopy, antialiased: true);
        DrawCircle(U(0.50f + sway * 1.2f, 0.30f), 0.16f * S, Canopy, antialiased: true);
        DrawCircle(U(0.50f + sway, 0.46f), 0.12f * S, Canopy, antialiased: true);
    }

    /// <summary>Two hills with a dark trail over the front one and faint motion in the sky.</summary>
    private void DrawHills()
    {
        // Sky extras first, so the hills always cover them.
        float c = Frac(_time * 0.03f);
        float cx = 0.12f + c * 0.64f, ca = 0.24f * Mathf.Sin(c * Mathf.Pi);
        var cloud = new Color(0.94f, 0.95f, 0.98f, ca);
        DrawCircle(U(cx, 0.24f), 0.055f * S, cloud, antialiased: true);
        DrawCircle(U(cx + 0.06f, 0.21f), 0.07f * S, cloud, antialiased: true);
        DrawCircle(U(cx + 0.12f, 0.24f), 0.05f * S, cloud, antialiased: true);
        float b = Frac(_time * 0.04f + 0.4f);
        float bx = 0.85f - b * 0.70f, by = 0.32f + Mathf.Sin(_time * 0.6f) * 0.012f;
        var bird = new Color(Stone, 0.28f * Mathf.Sin(b * Mathf.Pi));
        float bw = Mathf.Max(1f, 0.025f * S);
        DrawLine(U(bx - 0.04f, by - 0.025f), U(bx, by), bird, bw, true);
        DrawLine(U(bx, by), U(bx + 0.04f, by - 0.025f), bird, bw, true);

        // Hills: convex domes with flat bases.
        Dome(FarHill, 0.52f, 0.92f, 0.86f, 0.30f);
        Dome(Sage, 0.10f, 0.70f, 0.86f, 0.32f);

        // Grass tufts on the far hill sway; drawn in a darker green so they never match the key.
        float sway = Mathf.Sin(_time * 1.2f) * 0.012f;
        var tuft = new Color(0.30f, 0.40f, 0.28f);
        float tw = Mathf.Max(1f, 0.022f * S);
        foreach (float x in new[] { 0.76f, 0.82f })
            DrawLine(U(x, 0.64f), U(x + sway, 0.59f), tuft, tw, true);

        // The trail: a dark ribbon contained within the front hill.
        var path = new Vector2[9];
        for (int i = 0; i < path.Length; i++)
        {
            float t = i / (float)(path.Length - 1);
            path[i] = U(0.40f + Mathf.Sin(t * Mathf.Pi * 1.5f) * 0.06f * (1f - t * 0.5f), 0.83f - t * 0.23f);
        }
        DrawPolyline(path, Trail, Mathf.Max(2.5f, 0.07f * S), true);
    }

    private void Dome(Color color, float x0, float x1, float baseY, float height)
    {
        const int steps = 14;
        var pts = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps;
            float u = t * 2f - 1f;
            pts[i] = U(Mathf.Lerp(x0, x1, t), baseY - height * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)));
        }
        DrawColoredPolygon(pts, color);
    }
}
