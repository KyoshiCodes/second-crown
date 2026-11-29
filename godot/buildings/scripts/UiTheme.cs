using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// One visual language for every screen: the main menu, the gallery, the in-game top strip, the command dock and the
/// Selected / Encounter cards. Dark walnut cards with a thin gold rim and warm cream text by day; the same cards shift
/// to deep slate with a brighter rim at night (<see cref="SetDarkness"/>), so text stays readable on a bright noon
/// board and on a blue night one.
///
/// The styleboxes are shared instances: changing them once (SetDarkness) restyles every panel that uses them.
/// Fonts: a serif system font (Georgia, then any serif) for titles and headers, the Godot default for body text.
/// </summary>
public static class UiTheme
{
    // ---- colours
    public static readonly Color Text = new(0.97f, 0.94f, 0.88f);
    public static readonly Color Dim = new(0.68f, 0.66f, 0.61f);
    public static readonly Color Gold = new(1f, 0.86f, 0.46f);
    public static readonly Color GoldDeep = new(0.78f, 0.62f, 0.28f);

    private static readonly Color CardDay = new(0.07f, 0.065f, 0.06f, 0.90f);
    private static readonly Color CardNight = new(0.09f, 0.11f, 0.16f, 0.92f);
    private static readonly Color RimDay = new(0.92f, 0.78f, 0.42f, 0.56f);
    private static readonly Color RimNight = new(1f, 0.86f, 0.48f, 0.76f);

    // ---- spacing (px)
    public const int Gap = 6;
    public const int Pad = 9;
    public const int Radius = 6;
    public const float Margin = 10f;
    public const int Body = 13;
    public const int Small = 12;

    /// <summary>Card behind the info panels and the command dock.</summary>
    public static StyleBoxFlat Card { get; } = MakeCard(radius: Radius, leftRim: 2);
    /// <summary>Full-width strip at the top of the board (square corners, rim only on the bottom edge).</summary>
    public static StyleBoxFlat Strip { get; } = MakeStrip();

    private static Theme _theme;
    private static Font _serif;

    public static Font Serif => _serif ??= new SystemFont
    {
        FontNames = new[] { "Georgia", "Palatino Linotype", "Book Antiqua", "Times New Roman", "serif" },
        FontWeight = 600,
    };

    /// <summary>Shared theme for buttons, labels and scroll bars. Assign it to the root Control of a screen.</summary>
    public static Theme Theme => _theme ??= BuildTheme();

    /// <summary>0 = noon, 1 = deep night (pass <see cref="DayCycle.Darkness"/>). Restyles every shared card.</summary>
    public static void SetDarkness(float darkness)
    {
        Card.BgColor = CardDay.Lerp(CardNight, darkness);
        Card.BorderColor = RimDay.Lerp(RimNight, darkness);
        Strip.BgColor = new Color(CardDay.Lerp(CardNight, darkness), 0.88f);
        Strip.BorderColor = RimDay.Lerp(RimNight, darkness);
    }

    public static string Hex(Color c) => c.ToHtml(false);

    // ---------------------------------------------------------------- builders

    private static StyleBoxFlat MakeCard(int radius, int leftRim)
    {
        var s = new StyleBoxFlat
        {
            BgColor = CardDay,
            BorderColor = RimDay,
            ContentMarginLeft = Pad,
            ContentMarginRight = Pad,
            ContentMarginTop = 6f,
            ContentMarginBottom = 7f,
            ShadowSize = 4,
            ShadowColor = new Color(0f, 0f, 0f, 0.36f),
        };
        s.SetBorderWidthAll(1);
        s.BorderWidthLeft = leftRim;
        s.SetCornerRadiusAll(radius);
        return s;
    }

    private static StyleBoxFlat MakeStrip()
    {
        var s = new StyleBoxFlat
        {
            BgColor = new Color(CardDay, 0.88f),
            BorderColor = RimDay,
            ContentMarginLeft = 12f,
            ContentMarginRight = 8f,
            ContentMarginTop = 3f,
            ContentMarginBottom = 3f,
            ShadowSize = 3,
            ShadowColor = new Color(0f, 0f, 0f, 0.3f),
        };
        s.BorderWidthBottom = 1;
        return s;
    }

    private static StyleBoxFlat ButtonBox(Color bg, Color rim, int rimWidth = 1)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = rim,
            ContentMarginLeft = 8f,
            ContentMarginRight = 8f,
            ContentMarginTop = 3f,
            ContentMarginBottom = 4f,
        };
        s.SetBorderWidthAll(rimWidth);
        s.SetCornerRadiusAll(4);
        return s;
    }

    private static Theme BuildTheme()
    {
        var t = new Theme { DefaultFontSize = Body };

        t.SetStylebox("normal", "Button", ButtonBox(new Color(0.17f, 0.15f, 0.12f, 0.92f), new Color(Gold, 0.22f)));
        t.SetStylebox("hover", "Button", ButtonBox(new Color(0.24f, 0.20f, 0.14f, 0.96f), new Color(Gold, 0.70f)));
        t.SetStylebox("pressed", "Button", ButtonBox(new Color(0.36f, 0.28f, 0.14f, 1f), Gold));
        t.SetStylebox("hover_pressed", "Button", ButtonBox(new Color(0.40f, 0.31f, 0.16f, 1f), Gold));
        t.SetStylebox("disabled", "Button", ButtonBox(new Color(0.12f, 0.11f, 0.10f, 0.7f), new Color(Dim, 0.15f)));
        t.SetStylebox("focus", "Button", ButtonBox(new Color(0f, 0f, 0f, 0f), new Color(Gold, 0.9f)));
        t.SetColor("font_color", "Button", Text);
        t.SetColor("font_hover_color", "Button", Gold);
        t.SetColor("font_pressed_color", "Button", new Color(1f, 0.95f, 0.8f));
        t.SetColor("font_hover_pressed_color", "Button", new Color(1f, 0.95f, 0.8f));
        t.SetColor("font_focus_color", "Button", Gold);
        t.SetColor("font_disabled_color", "Button", new Color(Dim, 0.6f));
        t.SetFontSize("font_size", "Button", Body);

        t.SetColor("font_color", "Label", Text);
        t.SetColor("font_shadow_color", "Label", new Color(0f, 0f, 0f, 0.45f));
        t.SetConstant("shadow_offset_x", "Label", 0);
        t.SetConstant("shadow_offset_y", "Label", 1);
        t.SetFontSize("font_size", "Label", Body);

        t.SetColor("default_color", "RichTextLabel", Text);
        t.SetFontSize("normal_font_size", "RichTextLabel", Body);
        t.SetFontSize("bold_font_size", "RichTextLabel", Body + 1);

        t.SetStylebox("panel", "PanelContainer", Card);

        // Tooltips match the cards.
        var tip = MakeCard(radius: 4, leftRim: 1);
        tip.BgColor = new Color(0.07f, 0.065f, 0.06f, 0.97f);
        t.SetStylebox("panel", "TooltipPanel", tip);
        t.SetColor("font_color", "TooltipLabel", Text);
        t.SetFontSize("font_size", "TooltipLabel", Small);

        // Thin gold scroll bar for the gallery list.
        var grabber = new StyleBoxFlat { BgColor = new Color(Gold, 0.45f) };
        grabber.SetCornerRadiusAll(3);
        var grabberHi = new StyleBoxFlat { BgColor = new Color(Gold, 0.8f) };
        grabberHi.SetCornerRadiusAll(3);
        var track = new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.25f), ContentMarginLeft = 3f, ContentMarginRight = 3f };
        track.SetCornerRadiusAll(3);
        t.SetStylebox("scroll", "VScrollBar", track);
        t.SetStylebox("grabber", "VScrollBar", grabber);
        t.SetStylebox("grabber_highlight", "VScrollBar", grabberHi);
        t.SetStylebox("grabber_pressed", "VScrollBar", grabberHi);

        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(Gold, 0.25f), Thickness = 1 });
        t.SetConstant("separation", "HSeparator", 6);
        return t;
    }

    // ---------------------------------------------------------------- small widgets

    /// <summary>Gold serif heading (section titles, the menu title).</summary>
    public static Label Heading(string text, int size = 14)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontOverride("font", Serif);
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", Gold);
        return l;
    }

    /// <summary>Small dim caption (status lines, hints).</summary>
    public static Label Caption(string text = "", int size = Small)
    {
        var l = new Label { Text = text, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", Dim);
        return l;
    }

    /// <summary>
    /// A themed button that never takes keyboard focus (so Tab, Space and the other board keys keep working after a
    /// click). The shortcut goes in the tooltip.
    /// </summary>
    public static Button Button(Container parent, string text, System.Action onPressed, string shortcut = null, bool fill = false)
    {
        var b = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.None,
            Alignment = HorizontalAlignment.Left,
            TooltipText = shortcut == null ? "" : $"Shortcut: {shortcut}",
            SizeFlagsHorizontal = fill ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill,
        };
        if (onPressed != null) b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    /// <summary>A large menu button (main menu, gallery back button): serif, centred, generous padding.</summary>
    public static Button MenuButton(Container parent, string text, System.Action onPressed, float width = 260f)
    {
        var b = new Button
        {
            Text = text,
            FocusMode = Control.FocusModeEnum.All, // menus can be driven with the arrow keys + Enter
            CustomMinimumSize = new Vector2(width, 42f),
            Alignment = HorizontalAlignment.Center,
        };
        b.AddThemeFontOverride("font", Serif);
        b.AddThemeFontSizeOverride("font_size", 18);
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }
}
