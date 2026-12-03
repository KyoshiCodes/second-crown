using System;
using Godot;

namespace SecondCrownShell;

/// <summary>The common quest motifs a Quests card can show. Display only: the server has no quest route yet.</summary>
public enum QuestKind { Scroll, Banner, Chest, Sword, Map, Crown }

/// <summary>
/// A small living quest icon for the Quests cards, drawn in code like the other card icons (no image assets).
/// Each sits in an opaque gold-rimmed well, so the same bright marks read on Day's dusk-brown cards and Snowy night's
/// slate cards:
///   Scroll · cream parchment between wooden rollers; the lower roller eases down and a third ink line writes itself
///   Banner · a cream pennant with a dark ink chevron ripples on a gold-tipped pole; a tinted trim runs along its foot
///   Chest  · a wooden chest with gold bands; the lid lifts a little and a gold glint rises from inside
///   Sword  · a silver blade with a dark fuller bobs gently while a glint slides down its edge
///   Map    · a cream map with a dashed ink route that darkens toward a steady destination mark
///   Crown  · a gold crown with tinted jewels and a dark band line; a gleam sweeps across it
/// The key marks (parchment, cloth, gold, silver) and the dark details keep the same colours in every style; the
/// card's tint only colours seals, trims and jewels. In Snowy night one faint flake drifts along the well's edge.
/// Motion advances at most 30 times per second (<see cref="SceneBackdrop.MotionStep"/>) and stops while hidden.
/// Purely visual: no state, no requests.
/// </summary>
public partial class QuestIcon : Control
{
    public const float Side = 52f;

    public QuestKind Kind { get; }
    /// <summary>The card's tint: the scroll's seal, the banner's trim, the map's X and the crown's jewels.</summary>
    public Color Tint { get; }
    /// <summary>Which style to draw (night adds a flake). Read every frame, so a style switch shows at once.</summary>
    public Func<ShellMode> Mode { get; set; } = () => ShellMode.Day;

    private float _time;
    private double _motionElapsed;
    private StyleBoxFlat _well;

    public QuestIcon() : this(QuestKind.Scroll, new Color(0.81f, 0.37f, 0.33f), "") { }

    /// <param name="seed">Staggers the loop (the same way every run) so neighbouring icons do not move in step.
    /// The Quests panel passes the signed-in account id from the login token plus the card id.</param>
    public QuestIcon(QuestKind kind, Color tint, string seed)
    {
        Kind = kind;
        Tint = tint;
        int s = (int)kind * 5;
        foreach (char c in seed ?? "") s = (s * 31 + c) % 97;
        _time = s * 0.191f;
    }

    // ---- fixed marks: bright enough against both wells (checked by the shell check)
    private static readonly Color Parchment = new(0.95f, 0.90f, 0.76f);
    private static readonly Color Ink = new(0.30f, 0.20f, 0.12f);
    private static readonly Color Wood = new(0.62f, 0.44f, 0.26f);
    private static readonly Color WoodEnd = new(0.85f, 0.70f, 0.45f);
    private static readonly Color DarkWood = new(0.42f, 0.27f, 0.14f);
    private static readonly Color Gold = new(1.00f, 0.82f, 0.36f);
    private static readonly Color GoldEdge = new(0.46f, 0.30f, 0.06f);
    private static readonly Color Silver = new(0.86f, 0.89f, 0.94f);

    /// <summary>The icon's main mark, the colour the readability check holds against the well.</summary>
    public Color KeyColor => Kind switch
    {
        QuestKind.Chest or QuestKind.Crown => Gold,
        QuestKind.Sword => Silver,
        _ => Parchment,
    };

    /// <summary>The icon's dark detail (ink line, chevron, keyhole, fuller, route, band), held to 3:1 against
    /// <see cref="KeyColor"/>, which it always sits on.</summary>
    public Color AccentColor => Kind switch
    {
        QuestKind.Chest or QuestKind.Crown => GoldEdge,
        _ => Ink,
    };

    internal Color DestinationColor => Tint.Darkened(0.24f);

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
    private float W(float unit, float least) => Mathf.Max(least, unit * S);

    private static float Frac(float v) => v - Mathf.Floor(v);
    /// <summary>0 → 1 → 0 over one loop, smoothly, so nothing snaps.</summary>
    private static float Swell(float phase) => 0.5f - 0.5f * Mathf.Cos(phase * Mathf.Tau);

    private void Rect(float x, float y, float w, float h, Color c) =>
        DrawRect(new Rect2(U(x, y), new Vector2(w, h) * S), c);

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
            case QuestKind.Scroll: DrawScroll(); break;
            case QuestKind.Banner: DrawBanner(); break;
            case QuestKind.Chest: DrawChest(); break;
            case QuestKind.Sword: DrawSword(); break;
            case QuestKind.Map: DrawMap(); break;
            case QuestKind.Crown: DrawCrown(); break;
        }

        if (Mode() == ShellMode.Night)
        {
            float f = Frac(_time * 0.035f);
            DrawCircle(U(0.90f + Mathf.Sin(_time * 0.5f) * 0.006f, 0.12f + f * 0.70f), W(0.018f, 0.8f),
                new Color(0.92f, 0.95f, 1f, 0.10f * Mathf.Sin(f * Mathf.Pi)), antialiased: true);
        }
    }

    private void DrawScroll()
    {
        const float left = 0.26f, right = 0.74f, top = 0.20f;
        float phase = Frac(_time / 9f);
        float bottom = 0.657f + 0.032f * Swell(phase);

        Rect(left, top, right - left, bottom - top, Parchment);
        Rect(right - 0.04f, top, 0.04f, bottom - top, new Color(0f, 0f, 0f, 0.08f));

        float line = W(0.045f, 1.5f);
        float inkLeft = left + 0.07f, inkRight = right - 0.07f;
        DrawLine(U(inkLeft, 0.30f), U(inkRight, 0.30f), Ink, line, true);
        DrawLine(U(inkLeft, 0.41f), U(inkRight - 0.04f, 0.41f), Ink, line, true);
        float write = Mathf.SmoothStep(0f, 1f, phase / 0.55f);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.72f) / 0.28f);
        if (write > 0f && fade > 0f)
            DrawLine(U(inkLeft, 0.52f), U(Mathf.Lerp(inkLeft, inkRight - 0.10f, write), 0.52f), new Color(Ink, 0.65f * fade), line, true);

        void Roller(float y)
        {
            DrawLine(U(left - 0.05f, y), U(right + 0.05f, y), Wood, W(0.08f, 2f), true);
            DrawCircle(U(left - 0.07f, y), W(0.05f, 1.5f), WoodEnd, antialiased: true);
            DrawCircle(U(right + 0.07f, y), W(0.05f, 1.5f), WoodEnd, antialiased: true);
        }
        Roller(top);
        Roller(bottom);

        var seal = U(0.50f, bottom + 0.08f);
        DrawLine(U(0.50f, bottom), seal, new Color(Tint, 0.9f), W(0.04f, 1f), true);
        float r = W(0.095f, 2f);
        DrawCircle(seal, r, Tint, antialiased: true);
        DrawCircle(seal, r * 0.55f, new Color(0f, 0f, 0f, 0.18f), antialiased: true);
        float glint = Mathf.Max(0f, Mathf.Sin(phase * Mathf.Tau));
        if (glint > 0f)
            DrawCircle(seal + new Vector2(-r * 0.35f, -r * 0.35f), r * 0.22f, new Color(Colors.White, 0.16f * glint), antialiased: true);
    }

    private void DrawBanner()
    {
        float t = _time;
        // Pole with a gold finial.
        DrawLine(U(0.27f, 0.16f), U(0.27f, 0.86f), Wood, W(0.05f, 1.5f), true);
        DrawCircle(U(0.27f, 0.15f), W(0.045f, 1.5f), Gold, antialiased: true);

        // The cloth: a top edge fixed at the pole, rippling more toward the free end, with a swallowtail foot.
        const int steps = 8;
        const float x0 = 0.30f, x1 = 0.76f, top = 0.20f, foot = 0.66f;
        var cloth = new Vector2[steps * 2 + 3];
        float Ripple(float k) => Mathf.Sin(t * 2.0f - k * 4.2f) * 0.016f * k;
        for (int i = 0; i <= steps; i++)
        {
            float k = (float)i / steps;
            cloth[i] = U(Mathf.Lerp(x0, x1, k), top + Ripple(k));
        }
        float tail = Ripple(1f);
        cloth[steps + 1] = U(x1, foot + tail);
        cloth[steps + 2] = U(Mathf.Lerp(x0, x1, 0.80f), foot - 0.09f + Ripple(0.8f));
        for (int i = 0; i < steps; i++)
        {
            float k = 0.70f - 0.70f * i / (steps - 1);
            cloth[steps + 3 + i] = U(Mathf.Lerp(x0, x1, k), foot + Ripple(k));
        }
        DrawColoredPolygon(cloth, Parchment);

        // Tinted trim along the foot (left part, before the swallowtail notch).
        float trimTop = foot - 0.07f;
        var trim = new Vector2[]
        {
            U(x0, trimTop + Ripple(0f)), U(Mathf.Lerp(x0, x1, 0.62f), trimTop + Ripple(0.62f)),
            U(Mathf.Lerp(x0, x1, 0.62f), foot - 0.005f + Ripple(0.62f)), U(x0, foot - 0.005f + Ripple(0f)),
        };
        DrawColoredPolygon(trim, Tint);

        // A dark ink chevron that rides the ripple.
        float cy = 0.36f, mid = Mathf.Lerp(x0, x1, 0.45f);
        float lw = W(0.06f, 2f);
        DrawLine(U(x0 + 0.07f, cy - 0.06f + Ripple(0.15f)), U(mid, cy + 0.05f + Ripple(0.45f)), Ink, lw, true);
        DrawLine(U(mid, cy + 0.05f + Ripple(0.45f)), U(x1 - 0.12f, cy - 0.06f + Ripple(0.75f)), Ink, lw, true);
    }

    private void DrawChest()
    {
        float phase = Frac(_time / 6f);
        float open = Mathf.SmoothStep(0f, 1f, Mathf.Clamp((Swell(phase) - 0.35f) / 0.65f, 0f, 1f));

        // Body: dark wood with two gold bands and a gold lock plate with a keyhole.
        const float x = 0.22f, w = 0.56f, bodyTop = 0.48f, bodyH = 0.30f;
        Rect(x, bodyTop, w, bodyH, DarkWood);
        Rect(x + 0.08f, bodyTop, 0.07f, bodyH, Gold);
        Rect(x + w - 0.15f, bodyTop, 0.07f, bodyH, Gold);
        Rect(0.42f, bodyTop + 0.02f, 0.16f, 0.15f, Gold);
        Rect(0.46f, bodyTop + 0.04f, 0.08f, 0.10f, GoldEdge);

        // A glint rising from inside while the lid is up.
        if (open > 0.05f)
        {
            float rise = Frac(_time * 0.6f);
            DrawCircle(U(0.50f + Mathf.Sin(_time * 2f) * 0.03f, bodyTop - 0.04f - rise * 0.14f), W(0.03f, 1.2f),
                new Color(Gold, 0.35f * open * Mathf.Sin(rise * Mathf.Pi)), antialiased: true);
            Rect(x + 0.03f, bodyTop - 0.03f * open, w - 0.06f, 0.03f * open, new Color(Gold, 0.30f * open));
        }

        // Lid: lifts a few pixels and tilts back on its rear edge.
        float lift = 0.045f * open;
        const float lidH = 0.16f;
        var lid = new Vector2[]
        {
            U(x, bodyTop - lift * 0.4f), U(x + w, bodyTop - lift * 0.4f),
            U(x + w - 0.02f, bodyTop - lidH - lift), U(x + 0.02f, bodyTop - lidH - lift),
        };
        DrawColoredPolygon(lid, Wood);
        Rect(x + 0.08f, bodyTop - lidH - lift, 0.07f, lidH + lift * 0.6f, Gold);
        Rect(x + w - 0.15f, bodyTop - lidH - lift, 0.07f, lidH + lift * 0.6f, Gold);
        Rect(x, bodyTop - lift * 0.4f - 0.015f, w, 0.03f, GoldEdge);
    }

    private void DrawSword()
    {
        float bob = Mathf.Sin(_time * 1.3f) * 0.012f;
        float Y(float y) => y + bob;

        // Blade: silver, pointing up, with a dark fuller down the middle.
        var blade = new Vector2[] { U(0.50f, Y(0.12f)), U(0.565f, Y(0.22f)), U(0.565f, Y(0.62f)), U(0.435f, Y(0.62f)), U(0.435f, Y(0.22f)) };
        DrawColoredPolygon(blade, Silver);
        Rect(0.48f, Y(0.24f), 0.04f, 0.34f, Ink);

        // A glint slides down the left edge once per loop.
        float g = Frac(_time / 4f);
        if (g < 0.5f)
        {
            float gy = Mathf.Lerp(0.20f, 0.60f, g / 0.5f);
            DrawCircle(U(0.45f, Y(gy)), W(0.022f, 1f), new Color(Colors.White, 0.30f * Mathf.Sin(g / 0.5f * Mathf.Pi)), antialiased: true);
        }

        // Crossguard, grip and pommel.
        Rect(0.31f, Y(0.62f), 0.38f, 0.06f, Gold);
        Rect(0.465f, Y(0.68f), 0.07f, 0.13f, DarkWood);
        DrawCircle(U(0.50f, Y(0.84f)), W(0.045f, 1.5f), Gold, antialiased: true);
        DrawCircle(U(0.36f, Y(0.65f)), W(0.03f, 1f), Tint, antialiased: true);
        DrawCircle(U(0.64f, Y(0.65f)), W(0.03f, 1f), Tint, antialiased: true);
    }

    private void DrawMap()
    {
        float phase = Frac(_time / 7f);

        // A cream sheet with two folds.
        Rect(0.18f, 0.22f, 0.64f, 0.56f, Parchment);
        Rect(0.39f, 0.22f, 0.012f, 0.56f, new Color(0f, 0f, 0f, 0.10f));
        Rect(0.60f, 0.22f, 0.012f, 0.56f, new Color(0f, 0f, 0f, 0.10f));

        // Steady landmarks: an ink hill and a dark wood tree, so the sheet reads as a map at once.
        DrawColoredPolygon(new[] { U(0.24f, 0.44f), U(0.30f, 0.34f), U(0.36f, 0.44f) }, Ink);
        Rect(0.62f, 0.28f, 0.10f, 0.08f, Ink);

        // Keep the route visible for the whole loop as the dark ink moves toward the destination.
        var pts = new[] { U(0.30f, 0.50f), U(0.40f, 0.64f), U(0.54f, 0.56f), U(0.68f, 0.68f) };
        float draw = Mathf.SmoothStep(0f, 1f, phase / 0.6f);
        float fade = 1f - Mathf.SmoothStep(0f, 1f, (phase - 0.85f) / 0.15f);
        const int dashes = 12;
        for (int i = 0; i < dashes; i++)
        {
            float a = (float)i / dashes, b = a + 0.5f / dashes;
            float ink = Mathf.Clamp((draw - a) * dashes, 0f, 1f) * fade;
            DrawLine(Along(pts, a), Along(pts, b), new Color(Ink, 0.72f + 0.28f * ink), W(0.04f, 1.5f), true);
        }

        // Steady destination mark with a darker stroke against the parchment.
        var x = U(0.70f, 0.70f);
        float arm = W(0.06f, 2f);
        float lw = W(0.05f, 2f);
        var mark = DestinationColor;
        DrawLine(x + new Vector2(-arm, -arm), x + new Vector2(arm, arm), mark, lw, true);
        DrawLine(x + new Vector2(-arm, arm), x + new Vector2(arm, -arm), mark, lw, true);
    }

    private static Vector2 Along(Vector2[] pts, float k)
    {
        float total = 0f;
        for (int i = 1; i < pts.Length; i++) total += pts[i].DistanceTo(pts[i - 1]);
        float want = Mathf.Clamp(k, 0f, 1f) * total;
        for (int i = 1; i < pts.Length; i++)
        {
            float seg = pts[i].DistanceTo(pts[i - 1]);
            if (want <= seg) return pts[i - 1].Lerp(pts[i], seg > 0f ? want / seg : 0f);
            want -= seg;
        }
        return pts[^1];
    }

    private void DrawCrown()
    {
        float phase = Frac(_time / 5f);
        float lift = Mathf.Sin(_time * 1.1f) * 0.012f;
        float Y(float y) => y + lift;

        // Crown body: three points over a gold band, with a dark band line and tinted jewels.
        var body = new[]
        {
            U(0.22f, Y(0.66f)), U(0.22f, Y(0.32f)), U(0.36f, Y(0.48f)), U(0.50f, Y(0.24f)),
            U(0.64f, Y(0.48f)), U(0.78f, Y(0.32f)), U(0.78f, Y(0.66f)),
        };
        DrawColoredPolygon(body, Gold);
        Rect(0.22f, Y(0.66f), 0.56f, 0.10f, Gold);
        Rect(0.22f, Y(0.635f), 0.56f, 0.04f, GoldEdge);
        foreach (float px in new[] { 0.22f, 0.50f, 0.78f })
            DrawCircle(U(px, Y(px == 0.50f ? 0.22f : 0.30f)), W(0.035f, 1.2f), Gold, antialiased: true);
        DrawCircle(U(0.36f, Y(0.71f)), W(0.03f, 1.2f), Tint, antialiased: true);
        DrawCircle(U(0.50f, Y(0.71f)), W(0.035f, 1.2f), Tint, antialiased: true);
        DrawCircle(U(0.64f, Y(0.71f)), W(0.03f, 1.2f), Tint, antialiased: true);

        // A soft gleam sweeps left to right once per loop.
        if (phase < 0.4f)
        {
            float gx = Mathf.Lerp(0.20f, 0.80f, phase / 0.4f);
            float a = 0.22f * Mathf.Sin(phase / 0.4f * Mathf.Pi);
            DrawLine(U(gx - 0.04f, Y(0.62f)), U(gx + 0.04f, Y(0.38f)), new Color(Colors.White, a), W(0.03f, 1f), true);
        }
    }
}
