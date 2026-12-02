using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// A small living resource icon for one Home store card, drawn in code like <see cref="TechIcon"/> (no image assets).
/// Each sits in the same dark well with a gold rim, so the bright marks read on Day's dusk-brown cards and Snowy
/// night's slate cards:
///   Food · a grain sack whose wheat ears sway, with a grain that now and then drops
///   Wood · a timber log whose end grain catches a slow light while a sprout on the bark sways
///   Stone · an ashlar block with a glint running along its top edge and a faint puff of dust
///   Gold · a coin spins above a short stack and catches a gleam
/// In Snowy night a faint flake drifts along the edge of the well. Motion advances at most 30 times per second
/// (<see cref="SceneBackdrop.MotionStep"/>) and stops while the icon is hidden. Purely visual: no state, no requests.
/// </summary>
public partial class ResourceIcon : Control
{
    public const float Side = 56f;

    public string Store { get; }
    /// <summary>Which style to draw (night adds snow in the well). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public ResourceIcon() : this("Food") { }

    public ResourceIcon(string store)
    {
        Store = store ?? "";
        // Stagger the loops so the four cards do not move in lockstep.
        _time = Array.IndexOf(ServerView.StoreNames, Store) * 0.83f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Burlap = new(0.88f, 0.75f, 0.52f);
    private static readonly Color Twine = new(0.58f, 0.40f, 0.24f);
    private static readonly Color Wheat = new(1.00f, 0.86f, 0.46f);
    private static readonly Color EndGrain = new(0.94f, 0.79f, 0.56f);
    private static readonly Color Ring = new(0.70f, 0.50f, 0.30f);
    private static readonly Color Bark = new(0.62f, 0.42f, 0.24f);
    private static readonly Color Leaf = new(0.52f, 0.86f, 0.42f);
    private static readonly Color Ashlar = new(0.80f, 0.82f, 0.86f);
    private static readonly Color AshlarTop = new(0.90f, 0.91f, 0.94f);
    private static readonly Color AshlarSide = new(0.60f, 0.63f, 0.69f);
    private static readonly Color Coin = new(1.00f, 0.84f, 0.32f);
    private static readonly Color CoinEdge = new(0.80f, 0.60f, 0.20f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Store switch
    {
        "Food" => Burlap,
        "Wood" => EndGrain,
        "Stone" => Ashlar,
        "Gold" => Coin,
        _ => Burlap,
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
        _time += dt * 0.65f;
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
            _well = ShellTheme.Box(WellColor, new Color(ShellTheme.DeepGold, 0.65f), 1, 8, 0, 0);
            _well.BgColor = new Color(_well.BgColor, 1f);
        }
        DrawStyleBox(_well, new Rect2(O, new Vector2(S, S)));
        switch (Store)
        {
            case "Wood": DrawLog(); break;
            case "Stone": DrawAshlar(); break;
            case "Gold": DrawCoins(); break;
            default: DrawSack(); break;
        }
        if (Mode() == ShellMode.Night) DrawWellSnow();
    }

    private void DrawSack()
    {
        // Wheat ears first, so the sack's mouth covers their stalks. Each stalk sways from the sack's neck.
        for (int i = 0; i < 3; i++)
        {
            float lean = (i - 1) * 0.30f + Mathf.Sin(_time * 1.5f + i * 1.3f) * 0.07f;
            var root = U(0.50f + (i - 1) * 0.05f, 0.40f);
            var dir = new Vector2(Mathf.Sin(lean), -Mathf.Cos(lean));
            var head = root + dir * 0.30f * S;
            DrawLine(root, head, Wheat.Darkened(0.25f), Mathf.Max(1.2f, 0.025f * S), true);
            // The ear: a chain of small grains along the top of the stalk.
            for (int g = 0; g < 4; g++)
            {
                var p = root + dir * (0.16f + g * 0.045f) * S;
                var side = new Vector2(-dir.Y, dir.X) * 0.032f * S;
                float grain = (0.030f - g * 0.003f) * S;
                DrawCircle(p + side, grain, Wheat, antialiased: true);
                DrawCircle(p - side, grain, Wheat, antialiased: true);
            }
            DrawCircle(root + dir * 0.34f * S, 0.020f * S, Wheat, antialiased: true);
        }
        // The sack: a rounded body with a gathered neck tied with twine.
        var body = new Vector2[18];
        for (int i = 0; i < body.Length; i++)
        {
            float a = Mathf.Lerp(-0.30f, Mathf.Pi + 0.30f, i / (float)(body.Length - 1));
            body[i] = U(0.50f, 0.66f) + new Vector2(Mathf.Cos(a) * 0.32f, Mathf.Sin(a) * 0.22f) * S;
        }
        var sack = new Vector2[body.Length + 2];
        sack[0] = U(0.36f, 0.42f);
        sack[1] = U(0.64f, 0.42f);
        for (int i = 0; i < body.Length; i++) sack[i + 2] = body[i];
        DrawColoredPolygon(sack, Burlap);
        // The folded-over lip and the twine tie.
        DrawColoredPolygon(new[] { U(0.33f, 0.40f), U(0.67f, 0.40f), U(0.63f, 0.47f), U(0.37f, 0.47f) }, Burlap.Darkened(0.12f));
        DrawLine(U(0.36f, 0.49f), U(0.64f, 0.49f), Twine, Mathf.Max(1.5f, 0.04f * S), true);
        // A seam and a shadow so the shape reads as cloth.
        DrawLine(U(0.32f, 0.72f), U(0.68f, 0.72f), new Color(Twine, 0.45f), 1f, true);
        // Now and then one grain drops from an ear past the sack.
        float t = Frac(_time / 3.8f);
        if (t < 0.35f)
        {
            float k = t / 0.35f;
            DrawCircle(U(0.80f, 0.20f + k * 0.62f), Mathf.Max(1f, 0.018f * S), new Color(Wheat, 0.55f * (1f - k)), antialiased: true);
        }
    }

    private void DrawLog()
    {
        // The log lies across the well: the bark side, then the cut end facing out on the right.
        var a = U(0.26f, 0.34f);
        var b = U(0.64f, 0.34f);
        float r = 0.19f * S;
        DrawColoredPolygon(new[] { a, b, b + new Vector2(0, 2 * r), a + new Vector2(0, 2 * r) }, Bark);
        DrawCircle(a + new Vector2(0, r), r, Bark.Darkened(0.15f), antialiased: true);
        for (int i = 0; i < 3; i++)
        {
            float y = 0.41f + i * 0.11f;
            DrawLine(U(0.24f, y), U(0.58f, y + 0.01f), Bark.Darkened(0.28f), 1f, true);
        }
        // Cut end: pale end grain with growth rings; a slow light sweeps across it.
        var c = b + new Vector2(0, r);
        DrawCircle(c, r, EndGrain, antialiased: true);
        DrawArc(c, r * 0.68f, 0, Mathf.Tau, 24, Ring, Mathf.Max(1f, 0.02f * S), true);
        DrawArc(c, r * 0.36f, 0, Mathf.Tau, 18, Ring, Mathf.Max(1f, 0.02f * S), true);
        DrawCircle(c, Mathf.Max(1f, 0.025f * S), Ring, antialiased: true);
        DrawArc(c, r, 0, Mathf.Tau, 28, Bark.Darkened(0.2f), Mathf.Max(1.5f, 0.035f * S), true);
        float glow = 0.5f + 0.5f * Mathf.Sin(_time * 1.1f);
        DrawArc(c, r * 0.86f, -2.4f + glow * 0.6f, -1.4f + glow * 0.6f, 10, new Color(Colors.White, 0.22f), Mathf.Max(1f, 0.03f * S), true);
        // A small sprout on the bark sways.
        float sway = Mathf.Sin(_time * 1.7f) * 0.18f;
        var root = U(0.40f, 0.34f);
        var tip = root + new Vector2(Mathf.Sin(sway), -Mathf.Cos(sway)) * 0.14f * S;
        DrawLine(root, tip, Leaf.Darkened(0.2f), Mathf.Max(1.2f, 0.025f * S), true);
        DrawSetTransform(tip, sway - 0.7f, Vector2.One);
        DrawColoredPolygon(new[] { Vector2.Zero, new Vector2(0.05f * S, -0.03f * S), new Vector2(0.10f * S, 0), new Vector2(0.05f * S, 0.03f * S) }, Leaf);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private void DrawAshlar()
    {
        // A dressed block in three-quarter view: bright top, front face (the key mark) and a shaded side.
        var top = new[] { U(0.20f, 0.36f), U(0.62f, 0.36f), U(0.80f, 0.26f), U(0.38f, 0.26f) };
        var front = new[] { U(0.20f, 0.36f), U(0.62f, 0.36f), U(0.62f, 0.78f), U(0.20f, 0.78f) };
        var side = new[] { U(0.62f, 0.36f), U(0.80f, 0.26f), U(0.80f, 0.68f), U(0.62f, 0.78f) };
        DrawColoredPolygon(side, AshlarSide);
        DrawColoredPolygon(front, Ashlar);
        DrawColoredPolygon(top, AshlarTop);
        // Chisel marks and a drafted margin on the front face.
        var mark = new Color(AshlarSide.Darkened(0.2f), 0.7f);
        DrawPolyline(new[] { U(0.25f, 0.41f), U(0.57f, 0.41f), U(0.57f, 0.73f), U(0.25f, 0.73f), U(0.25f, 0.41f) }, mark, 1f, true);
        for (int i = 0; i < 3; i++)
            DrawLine(U(0.31f + i * 0.09f, 0.50f), U(0.34f + i * 0.09f, 0.64f), mark, 1f, true);
        // A glint travels along the top front edge, rests, then returns.
        float t = Frac(_time / 4.2f);
        if (t < 0.45f)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / 0.45f);
            var p = U(0.22f + k * 0.38f, 0.36f);
            float a = Mathf.Sin(k * Mathf.Pi);
            DrawCircle(p, 0.05f * S, new Color(Colors.White, 0.18f * a), antialiased: true);
            DrawLine(p - new Vector2(0.04f * S, 0), p + new Vector2(0.04f * S, 0), new Color(Colors.White, 0.55f * a), 1.2f, true);
        }
        // A faint puff of dust at the foot of the block.
        float d = Frac(_time / 5.4f + 0.5f);
        if (d < 0.4f)
        {
            float k = d / 0.4f;
            for (int i = 0; i < 3; i++)
                DrawCircle(U(0.24f + i * 0.06f - k * 0.04f, 0.82f - k * 0.06f - i * 0.01f), (0.02f + 0.02f * k) * S,
                    new Color(AshlarTop, 0.22f * (1f - k)), antialiased: true);
        }
    }

    private void DrawCoins()
    {
        // A short stack of coins: the key mark stays fully drawn.
        for (int i = 0; i < 3; i++)
        {
            float y = 0.78f - i * 0.07f;
            DrawSetTransform(U(0.42f, y), 0f, new Vector2(1f, 0.38f));
            DrawCircle(Vector2.Zero, 0.20f * S, CoinEdge, antialiased: true);
            DrawSetTransform(U(0.42f, y - 0.025f), 0f, new Vector2(1f, 0.38f));
            DrawCircle(Vector2.Zero, 0.20f * S, Coin, antialiased: true);
        }
        // A coin spins above the stack (its width follows a slow cosine), bobbing gently.
        float spin = Mathf.Cos(_time * 1.6f);
        float bob = Mathf.Sin(_time * 0.8f) * 0.02f;
        var c = U(0.66f, 0.34f + bob);
        float w = Mathf.Max(0.12f, Mathf.Abs(spin));
        DrawSetTransform(c, 0f, new Vector2(w, 1f));
        DrawCircle(Vector2.Zero, 0.17f * S, CoinEdge, antialiased: true);
        DrawCircle(Vector2.Zero, 0.135f * S, spin >= 0 ? Coin : Coin.Darkened(0.08f), antialiased: true);
        if (w > 0.4f)
        {
            // A crown stamp on the face.
            var stamp = CoinEdge;
            float s = S;
            DrawPolyline(new[] { new Vector2(-0.06f * s, 0.03f * s), new Vector2(-0.06f * s, -0.04f * s), new Vector2(-0.03f * s, -0.01f * s),
                new Vector2(0, -0.05f * s), new Vector2(0.03f * s, -0.01f * s), new Vector2(0.06f * s, -0.04f * s), new Vector2(0.06f * s, 0.03f * s),
                new Vector2(-0.06f * s, 0.03f * s) }, stamp, Mathf.Max(1f, 0.02f * s), true);
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        // A gleam crosses the spinning coin when it faces out.
        if (spin > 0.85f)
        {
            float a = (spin - 0.85f) / 0.15f;
            DrawLine(c + new Vector2(-0.04f, -0.08f) * S, c + new Vector2(0.03f, 0.06f) * S, new Color(Colors.White, 0.45f * a), Mathf.Max(1f, 0.025f * S), true);
        }
    }

    private void DrawWellSnow()
    {
        float x = 0.91f + Mathf.Sin(_time * 0.7f) * 0.009f;
        float t = Frac(_time * 0.065f);
        float y = 0.12f + t * 0.75f;
        DrawCircle(U(x, y), Mathf.Max(0.8f, 0.015f * S), new Color(0.92f, 0.95f, 1f, 0.20f * Mathf.Sin(t * Mathf.Pi)));
    }
}
