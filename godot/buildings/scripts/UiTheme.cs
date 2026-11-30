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
    public static readonly Color Dim = new(0.74f, 0.71f, 0.66f);
    public static readonly Color Gold = new(1f, 0.86f, 0.46f);
    public static readonly Color GoldDeep = new(0.78f, 0.62f, 0.28f);

    private static readonly Color CardDay = new(0.07f, 0.065f, 0.06f, 0.91f);
    private static readonly Color CardNight = new(0.09f, 0.11f, 0.16f, 0.93f);
    private static readonly Color RimDay = new(0.90f, 0.76f, 0.42f, 0.52f);
    private static readonly Color RimNight = new(1.00f, 0.87f, 0.50f, 0.78f);

    private static readonly Color BtnDay = new(0.17f, 0.15f, 0.12f, 0.92f);
    private static readonly Color BtnNight = new(0.15f, 0.18f, 0.25f, 0.94f);
    private static readonly Color BtnHoverDay = new(0.24f, 0.20f, 0.14f, 0.96f);
    private static readonly Color BtnHoverNight = new(0.21f, 0.24f, 0.33f, 0.98f);
    private static readonly Color BtnPressDay = new(0.36f, 0.28f, 0.14f, 1f);
    private static readonly Color BtnPressNight = new(0.27f, 0.30f, 0.40f, 1f);
    private static readonly Color BtnHoverPressDay = new(0.40f, 0.31f, 0.16f, 1f);
    private static readonly Color BtnHoverPressNight = new(0.31f, 0.34f, 0.45f, 1f);

    // ---- spacing (px)
    public const int Gap = 6;
    public const int Pad = 9;
    public const int Radius = 6;
    public const float Margin = 10f;
    public const int Body = 13;
    public const int Small = 12;

    /// <summary>Card behind the info panels and the command dock.</summary>
    public static StyleBoxFlat Card { get; } = MakeCard(radius: Radius, leftRim: 2);
    /// <summary>Richer card for modal overlays (key help, transition loading).</summary>
    public static StyleBoxFlat ModalCard { get; } = MakeModalCard();
    /// <summary>Full-width strip at the top of the board (square corners, rim only on the bottom edge).</summary>
    public static StyleBoxFlat Strip { get; } = MakeStrip();

    private static readonly StyleBoxFlat _btnNormal = ButtonBox(BtnDay, new Color(Gold, 0.24f));
    private static readonly StyleBoxFlat _btnHover = ButtonBox(BtnHoverDay, new Color(Gold, 0.72f));
    private static readonly StyleBoxFlat _btnPressed = ButtonBox(BtnPressDay, Gold);
    private static readonly StyleBoxFlat _btnHoverPressed = ButtonBox(BtnHoverPressDay, Gold);
    public static StyleBoxFlat TabNormal { get; } = ButtonBox(BtnDay, new Color(Gold, 0.24f), padX: 1f);
    public static StyleBoxFlat TabHover { get; } = ButtonBox(BtnHoverDay, new Color(Gold, 0.72f), padX: 1f);
    public static StyleBoxFlat TabPressed { get; } = ButtonBox(BtnPressDay, Gold, padX: 1f);
    public static StyleBoxFlat TabHoverPressed { get; } = ButtonBox(BtnHoverPressDay, Gold, padX: 1f);
    private static readonly StyleBoxFlat _primaryNormal = ButtonBox(new Color(0.26f, 0.20f, 0.11f, 0.96f), new Color(Gold, 0.72f));
    private static readonly StyleBoxFlat _primaryHover = ButtonBox(new Color(0.35f, 0.27f, 0.14f, 1f), Gold);
    private static readonly StyleBoxFlat _tooltip = MakeTooltip();
    private static readonly StyleBoxLine _hSep = new() { Color = new Color(Gold, 0.24f), Thickness = 1 };
    private static readonly StyleBoxLine _vSep = new() { Color = new Color(Gold, 0.24f), Thickness = 1, Vertical = true };

    private static Theme _theme;
    private static Font _serif;

    public static Font Serif => _serif ??= new SystemFont
    {
        FontNames = new[] { "Georgia", "Palatino Linotype", "Book Antiqua", "Times New Roman", "serif" },
        FontWeight = 600,
    };

    /// <summary>Shared theme for buttons, labels and scroll bars. Assign it to the root Control of a screen.</summary>
    public static Theme Theme => _theme ??= BuildTheme();

    /// <summary>0 = noon, 1 = deep night (pass <see cref="DayCycle.Darkness"/>). Restyles every shared card and control.</summary>
    public static void SetDarkness(float darkness)
    {
        Color bg = CardDay.Lerp(CardNight, darkness);
        Color rim = RimDay.Lerp(RimNight, darkness);

        Card.BgColor = bg;
        Card.BorderColor = rim;
        ModalCard.BgColor = new Color(bg, 0.95f);
        ModalCard.BorderColor = rim;
        Strip.BgColor = new Color(bg, 0.90f);
        Strip.BorderColor = rim;

        Color btnBg = BtnDay.Lerp(BtnNight, darkness);
        Color btnRim = new(Gold, Mathf.Lerp(0.24f, 0.34f, darkness));
        Color hovBg = BtnHoverDay.Lerp(BtnHoverNight, darkness);
        Color hovRim = new(Gold, Mathf.Lerp(0.72f, 0.86f, darkness));
        Color prsBg = BtnPressDay.Lerp(BtnPressNight, darkness);
        Color hprBg = BtnHoverPressDay.Lerp(BtnHoverPressNight, darkness);

        foreach (var s in new[] { _btnNormal, TabNormal }) { s.BgColor = btnBg; s.BorderColor = btnRim; }
        foreach (var s in new[] { _btnHover, TabHover }) { s.BgColor = hovBg; s.BorderColor = hovRim; }
        foreach (var s in new[] { _btnPressed, TabPressed }) { s.BgColor = prsBg; s.BorderColor = rim; }
        foreach (var s in new[] { _btnHoverPressed, TabHoverPressed }) { s.BgColor = hprBg; s.BorderColor = Gold; }

        _tooltip.BgColor = new Color(bg, 0.97f);
        _tooltip.BorderColor = rim;

        var sepCol = new Color(Gold, Mathf.Lerp(0.24f, 0.36f, darkness));
        _hSep.Color = sepCol;
        _vSep.Color = sepCol;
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

    private static StyleBoxFlat MakeModalCard()
    {
        var s = new StyleBoxFlat
        {
            BgColor = new Color(CardDay, 0.95f),
            BorderColor = RimDay,
            ContentMarginLeft = 14f,
            ContentMarginRight = 14f,
            ContentMarginTop = 12f,
            ContentMarginBottom = 14f,
            ShadowSize = 8,
            ShadowColor = new Color(0f, 0f, 0f, 0.52f),
        };
        s.SetBorderWidthAll(1);
        s.BorderWidthTop = 2;
        s.SetCornerRadiusAll(7);
        return s;
    }

    private static StyleBoxFlat MakeTooltip()
    {
        var s = MakeCard(radius: 4, leftRim: 1);
        s.BgColor = new Color(CardDay, 0.97f);
        return s;
    }

    private static StyleBoxFlat MakeStrip()
    {
        var s = new StyleBoxFlat
        {
            BgColor = new Color(CardDay, 0.90f),
            BorderColor = RimDay,
            ContentMarginLeft = 12f,
            ContentMarginRight = 8f,
            ContentMarginTop = 4f,
            ContentMarginBottom = 4f,
            ShadowSize = 3,
            ShadowColor = new Color(0f, 0f, 0f, 0.3f),
        };
        s.BorderWidthBottom = 1;
        return s;
    }

    private static StyleBoxFlat ButtonBox(Color bg, Color rim, int rimWidth = 1, float padX = 8f)
    {
        var s = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = rim,
            ContentMarginLeft = padX,
            ContentMarginRight = padX,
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

        t.SetStylebox("normal", "Button", _btnNormal);
        t.SetStylebox("hover", "Button", _btnHover);
        t.SetStylebox("pressed", "Button", _btnPressed);
        t.SetStylebox("hover_pressed", "Button", _btnHoverPressed);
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
        t.SetColor("font_shadow_color", "RichTextLabel", new Color(0f, 0f, 0f, 0.40f));
        t.SetConstant("shadow_offset_x", "RichTextLabel", 0);
        t.SetConstant("shadow_offset_y", "RichTextLabel", 1);
        t.SetFontSize("normal_font_size", "RichTextLabel", Body);
        t.SetFontSize("bold_font_size", "RichTextLabel", Body + 1);

        t.SetStylebox("panel", "PanelContainer", Card);

        // Tooltips match the cards.
        t.SetStylebox("panel", "TooltipPanel", _tooltip);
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

        t.SetStylebox("separator", "HSeparator", _hSep);
        t.SetConstant("separation", "HSeparator", 6);
        t.SetStylebox("separator", "VSeparator", _vSep);
        t.SetConstant("separation", "VSeparator", 6);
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

    /// <summary>A tiny gold heraldic shield emblem shared by the title screen and top strip.</summary>
    public static Control Crest(int width = 16, int height = 20)
    {
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var shield = new Panel { CustomMinimumSize = new Vector2(width, height), MouseFilter = Control.MouseFilterEnum.Ignore };
        var s = new StyleBoxFlat { BgColor = new Color(0.36f, 0.12f, 0.12f), BorderColor = Gold };
        s.SetBorderWidthAll(2);
        s.CornerRadiusTopLeft = 2;
        s.CornerRadiusTopRight = 2;
        s.CornerRadiusBottomLeft = Mathf.Max(4, width / 2);
        s.CornerRadiusBottomRight = Mathf.Max(4, width / 2);
        shield.AddThemeStyleboxOverride("panel", s);
        float barW = Mathf.Max(2f, width * 0.125f);
        var bar = new ColorRect
        {
            Color = Gold,
            Position = new Vector2((width - barW) * 0.5f, height * 0.2f),
            Size = new Vector2(barW, height * 0.55f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        shield.AddChild(bar);
        holder.AddChild(shield);
        return holder;
    }

    /// <summary>A calm gold hairline accent rule.</summary>
    public static Control GoldRule(float width = 0f)
    {
        var rule = new ColorRect
        {
            Color = new Color(Gold, 0.42f),
            CustomMinimumSize = new Vector2(width, 1f),
            SizeFlagsHorizontal = width > 0f ? Control.SizeFlags.ShrinkBegin : Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        return rule;
    }

    /// <summary>Full-rect walnut fade veil for smooth scene transitions.</summary>
    public static ColorRect FadeVeil(Control parent, float startAlpha)
    {
        var veil = new ColorRect
        {
            Name = "FadeVeil",
            Color = new Color(0.06f, 0.055f, 0.05f, startAlpha),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        veil.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        parent.AddChild(veil);
        return veil;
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
    public static Button MenuButton(Container parent, string text, System.Action onPressed, float width = 260f, bool primary = false)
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
        if (primary) AccentButton(b);
        b.Pressed += onPressed;
        parent.AddChild(b);
        return b;
    }

    public static void AccentButton(Button button)
    {
        button.AddThemeStyleboxOverride("normal", _primaryNormal);
        button.AddThemeStyleboxOverride("hover", _primaryHover);
        button.AddThemeColorOverride("font_color", Gold);
    }
}
