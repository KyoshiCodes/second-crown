using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The region a <see cref="RegionIcon"/> draws.</summary>
public enum RegionKind { Hold, Forest, Hills, Mountain, Coast, Marsh }

/// <summary>
/// A small living region icon for the Map location cards, drawn in code like the event omens (no image assets), in an
/// opaque gold-rimmed well. Hold: a pale stone keep with a gently moving gold pennant and an inset gold window.
/// Forest: a broad tree with a lightly swaying canopy and drifting leaf. Hills: a dark trail across sage hills
/// under a faint cloud and a gliding bird. Mountain: a pale rock peak with a snowcap and a dark ridge line, mist
/// drifting past and a soft glint on the snow. Coast: an aqua sea with rolling foam lines and a dark-hulled boat that
/// bobs under an ivory sail beside a sand spit. Marsh: a pale green pool with deep green lily pads that bob, slow
/// ripples, swaying reeds and a drifting marsh light. The main silhouettes and accents stay opaque in both styles
/// while decorative details fade. In Snowy night one flake drifts along the well's edge. Motion advances at most 30
/// times per second (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden. Purely visual: no state, no requests.
/// </summary>
public partial class RegionIcon : Control
{
    public const float Side = 52f;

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
    private static readonly Color Rock = new(0.78f, 0.80f, 0.86f);
    private static readonly Color FarRock = new(0.46f, 0.50f, 0.58f);
    private static readonly Color Snow = new(0.98f, 0.99f, 1.00f);
    private static readonly Color Ridge = new(0.28f, 0.29f, 0.35f);
    private static readonly Color Sea = new(0.50f, 0.80f, 0.92f);
    private static readonly Color Sand = new(0.92f, 0.82f, 0.60f);
    private static readonly Color Hull = new(0.34f, 0.22f, 0.14f);
    private static readonly Color Sail = new(0.96f, 0.93f, 0.85f);
    private static readonly Color Pool = new(0.62f, 0.80f, 0.72f);
    private static readonly Color Pad = new(0.20f, 0.38f, 0.22f);
    private static readonly Color Reed = new(0.56f, 0.74f, 0.40f);
    private static readonly Color Cattail = new(0.58f, 0.38f, 0.22f);

    /// <summary>The icon's main mark (keep stone, canopy, front hill, peak rock, sea or pool), held at 4.5:1 against the well.</summary>
    public Color KeyColor => Kind switch
    {
        RegionKind.Forest => Canopy, RegionKind.Hills => Sage, RegionKind.Mountain => Rock,
        RegionKind.Coast => Sea, RegionKind.Marsh => Pool, _ => Stone,
    };
    /// <summary>The icon's accent (gold trim, trunk, trail, ridge line, boat hull or lily pads), held at 3:1 against
    /// the colour it sits on (<see cref="AccentBackgroundColor"/>).</summary>
    public Color AccentColor => Kind switch
    {
        RegionKind.Forest => Trunk, RegionKind.Hills => Trail, RegionKind.Mountain => Ridge,
        RegionKind.Coast => Hull, RegionKind.Marsh => Pad, _ => Gold,
    };
    /// <summary>What the accent is drawn on: the well for the hold and forest, the key mark for the others.</summary>
    public Color AccentBackgroundColor => Kind is RegionKind.Hold or RegionKind.Forest ? WellColor : KeyColor;
    /// <summary>True when the accent sits on the key mark rather than on the well.</summary>
    public bool AccentOnKey => Kind is not (RegionKind.Hold or RegionKind.Forest);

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
            case RegionKind.Mountain: DrawMountain(); break;
            case RegionKind.Coast: DrawCoast(); break;
            case RegionKind.Marsh: DrawMarsh(); break;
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

    /// <summary>A pale rock peak with a snowcap and a dark ridge line before a far slate peak; mist drifts past and
    /// a soft glint pulses on the snow.</summary>
    private void DrawMountain()
    {
        // A faint bird circles high on the right, behind everything.
        float b = _time * 0.5f;
        var bc = new Vector2(0.74f + Mathf.Cos(b) * 0.07f, 0.20f + Mathf.Sin(b) * 0.03f);
        var bird = new Color(Snow, 0.26f);
        float bw = Mathf.Max(1f, 0.022f * S);
        DrawLine(U(bc.X - 0.035f, bc.Y - 0.02f), U(bc.X, bc.Y), bird, bw, true);
        DrawLine(U(bc.X, bc.Y), U(bc.X + 0.035f, bc.Y - 0.02f), bird, bw, true);

        // Far peak, then the front peak: both flat-based triangles.
        Poly(FarRock, new(0.46f, 0.86f), new(0.70f, 0.36f), new(0.92f, 0.86f));
        Poly(Rock, new(0.10f, 0.86f), new(0.42f, 0.18f), new(0.74f, 0.86f));

        // Snowcap with two rock notches along its lower edge.
        Poly(Snow, new(0.42f, 0.18f), new(0.507f, 0.365f), new(0.333f, 0.365f));
        Poly(Rock, new(0.36f, 0.366f), new(0.39f, 0.33f), new(0.42f, 0.366f));
        Poly(Rock, new(0.44f, 0.366f), new(0.47f, 0.335f), new(0.50f, 0.366f));

        // The ridge: a dark line down the face, always solid.
        var ridge = new[] { U(0.425f, 0.36f), U(0.38f, 0.50f), U(0.43f, 0.64f), U(0.35f, 0.84f) };
        DrawPolyline(ridge, Ridge, Mathf.Max(2f, 0.05f * S), true);

        // Glint on the snow and a mist band drifting across the slopes (decorative, faded).
        float g = 0.5f + 0.5f * Mathf.Sin(_time * 1.3f);
        DrawCircle(U(0.43f, 0.27f), Mathf.Max(0.8f, 0.024f * S), new Color(1f, 1f, 1f, 0.15f + 0.35f * g), antialiased: true);
        float m = Frac(_time * 0.05f);
        var mist = new Color(0.94f, 0.95f, 0.98f, 0.16f * Mathf.Sin(m * Mathf.Pi));
        for (int i = 0; i < 3; i++)
            DrawCircle(U(0.08f + m * 0.70f + i * 0.08f, 0.66f + (i == 1 ? -0.02f : 0f)), 0.06f * S, mist, antialiased: true);
    }

    /// <summary>An aqua sea with rolling foam lines; a dark-hulled boat bobs under an ivory sail beside a sand spit.</summary>
    private void DrawCoast()
    {
        // A faint gull glides across the sky first.
        float gf = Frac(_time * 0.05f);
        float gx = 0.16f + gf * 0.60f, gy = 0.24f + Mathf.Sin(_time * 0.9f) * 0.012f;
        var gull = new Color(Snow, 0.30f * Mathf.Sin(gf * Mathf.Pi));
        float gw = Mathf.Max(1f, 0.022f * S);
        DrawLine(U(gx - 0.035f, gy - 0.02f), U(gx, gy), gull, gw, true);
        DrawLine(U(gx, gy), U(gx + 0.035f, gy - 0.02f), gull, gw, true);

        // The sea: always solid.
        Box(Sea, 0.10f, 0.50f, 0.80f, 0.36f);

        // Foam lines roll sideways across the water and fade at the ends.
        float lw = Mathf.Max(1f, 0.026f * S);
        for (int row = 0; row < 2; row++)
        {
            float y = 0.66f + row * 0.11f;
            var pts = new Vector2[9];
            for (int i = 0; i < pts.Length; i++)
            {
                float t = i / (float)(pts.Length - 1);
                pts[i] = U(0.14f + t * 0.72f, y + Mathf.Sin(t * Mathf.Pi * 3f - _time * 1.4f + row * 1.7f) * 0.012f);
            }
            DrawPolyline(pts, new Color(0.92f, 0.98f, 1f, 0.32f + 0.10f * Mathf.Sin(_time + row)), lw, true);
        }

        // Sand spit: a low dome along the lower left of the water.
        const int steps = 12;
        var sand = new Vector2[steps + 1];
        for (int i = 0; i <= steps; i++)
        {
            float t = i / (float)steps, u = t * 2f - 1f;
            sand[i] = U(Mathf.Lerp(0.10f, 0.50f, t), 0.86f - 0.08f * Mathf.Sqrt(Mathf.Max(0f, 1f - u * u)));
        }
        DrawColoredPolygon(sand, Sand);

        // The boat bobs as one: mast, ivory sail and a dark hull, always solid.
        float bob = Mathf.Sin(_time * 1.2f) * 0.014f;
        DrawLine(U(0.64f, 0.58f + bob), U(0.64f, 0.26f + bob), Hull, Mathf.Max(1.5f, 0.03f * S), true);
        Poly(Sail, new(0.655f, 0.28f + bob), new(0.80f, 0.54f + bob), new(0.655f, 0.54f + bob));
        Poly(Sail, new(0.625f, 0.34f + bob), new(0.625f, 0.54f + bob), new(0.52f, 0.54f + bob));
        Poly(Hull, new(0.48f, 0.56f + bob), new(0.84f, 0.56f + bob), new(0.78f, 0.63f + bob), new(0.54f, 0.63f + bob));
    }

    /// <summary>A pale green pool with deep green lily pads that bob, slow ripples, swaying reeds and a marsh light.</summary>
    private void DrawMarsh()
    {
        // The pool: a wide ellipse, always solid.
        const int steps = 20;
        var pool = new Vector2[steps];
        for (int i = 0; i < steps; i++)
        {
            float a = i / (float)steps * Mathf.Tau;
            pool[i] = U(0.50f + Mathf.Cos(a) * 0.38f, 0.70f + Mathf.Sin(a) * 0.16f);
        }
        DrawColoredPolygon(pool, Pool);

        // A ripple ring widens and fades on the water.
        float r = Frac(_time * 0.22f);
        DrawArc(U(0.36f, 0.72f), (0.03f + r * 0.08f) * S, 0f, Mathf.Tau, 18,
            new Color(1f, 1f, 1f, 0.40f * (1f - r)), Mathf.Max(1f, 0.018f * S), true);

        // Lily pads: deep green discs with a pool-coloured notch, bobbing gently. Always solid.
        (float x, float y, float rad, float phase)[] pads = { (0.58f, 0.66f, 0.075f, 0f), (0.70f, 0.75f, 0.06f, 1.7f), (0.46f, 0.78f, 0.055f, 3.1f) };
        foreach (var (x, y, rad, phase) in pads)
        {
            float dy = Mathf.Sin(_time * 0.9f + phase) * 0.008f;
            DrawCircle(U(x, y + dy), rad * S, Pad, antialiased: true);
            float n = phase + _time * 0.15f;
            Poly(Pool, new(x, y + dy), new(x + Mathf.Cos(n) * rad * 1.2f, y + dy + Mathf.Sin(n) * rad * 1.2f),
                new(x + Mathf.Cos(n + 0.6f) * rad * 1.2f, y + dy + Mathf.Sin(n + 0.6f) * rad * 1.2f));
        }

        // Reeds on the left bank sway in the wind; their cattail heads move with them.
        float sway = Mathf.Sin(_time * 0.8f) * 0.02f;
        float rw = Mathf.Max(1.5f, 0.03f * S);
        (float x, float top)[] reeds = { (0.20f, 0.30f), (0.26f, 0.38f), (0.31f, 0.34f), (0.82f, 0.40f) };
        for (int i = 0; i < reeds.Length; i++)
        {
            var (x, top) = reeds[i];
            float s = sway * (i == 3 ? 0.7f : 1f);
            DrawLine(U(x, 0.72f), U(x + s, top), Reed, rw, true);
            Poly(Cattail, new(x + s - 0.022f, top + 0.04f), new(x + s + 0.022f, top + 0.04f),
                new(x + s * 0.9f + 0.022f, top + 0.15f), new(x + s * 0.9f - 0.022f, top + 0.15f));
        }

        // A soft marsh light drifts over the water and fades.
        float w = Frac(_time * 0.06f);
        DrawCircle(U(0.40f + w * 0.36f, 0.42f + Mathf.Sin(_time * 1.1f) * 0.04f), Mathf.Max(1f, 0.03f * S),
            new Color(0.86f, 0.96f, 0.62f, 0.30f * Mathf.Sin(w * Mathf.Pi)), antialiased: true);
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
