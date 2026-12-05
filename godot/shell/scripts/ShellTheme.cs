using System;
using Godot;

namespace SecondCrownShell;

/// <summary>Day = dusk-brown panels; Night = night-slate panels with falling snow behind them.</summary>
public enum ShellMode { Day, Night }

/// <summary>
/// The shell's one visual language, built as a Godot <see cref="Theme"/> per mode. Layout follows the Melvor idea
/// (sidebar, content, status bar), modals take a WoW-style double gold rim, and lists are plain OSRS-style rows.
/// The palette is our own: deep gold rims, dusk brown (day) or night slate (night) panels, a green primary button.
///
/// Every control styles itself through a theme type variation ("Primary", "Heading", "Card" …), never per-node colour
/// overrides, so switching <see cref="Build"/> on the root restyles the whole tree at once.
/// </summary>
public static class ShellTheme
{
    // ---- fixed accents (same in both modes)
    public static readonly Color DeepGold = new(0.84f, 0.66f, 0.30f);
    public static readonly Color BrightGold = new(1.00f, 0.84f, 0.45f);
    public static readonly Color Green = new(0.14f, 0.36f, 0.22f);
    public static readonly Color GreenHover = new(0.19f, 0.43f, 0.26f);
    public static readonly Color GreenRim = new(0.58f, 0.86f, 0.46f);
    public static readonly Color Good = new(0.56f, 0.88f, 0.48f);
    public static readonly Color Bad = new(1f, 0.66f, 0.59f);
    public static readonly Color Warn = new(1.00f, 0.78f, 0.36f);

    /// <summary>Store swatches for the resource lists (Food, Wood, Stone, Gold).</summary>
    public static Color StoreColor(string store) => store switch
    {
        "Food" => new Color(0.86f, 0.74f, 0.38f),
        "Wood" => new Color(0.66f, 0.45f, 0.26f),
        "Stone" => new Color(0.62f, 0.65f, 0.70f),
        "Gold" => new Color(1.00f, 0.84f, 0.30f),
        _ => DeepGold,
    };

    private readonly record struct Tones(
        Color Panel, Color PanelAlt, Color Bar, Color Field,
        Color Button, Color ButtonHover, Color Rim, Color Text, Color Dim);

    private static Tones For(ShellMode mode) => mode == ShellMode.Day
        ? new Tones(
            Panel: new Color(0.125f, 0.095f, 0.07f, 0.96f), PanelAlt: new Color(0.17f, 0.13f, 0.095f, 0.97f),
            Bar: new Color(0.12f, 0.087f, 0.063f), Field: new Color(0.07f, 0.052f, 0.038f),
            Button: new Color(0.23f, 0.175f, 0.12f), ButtonHover: new Color(0.31f, 0.235f, 0.15f),
            Rim: new Color(DeepGold, 0.78f), Text: new Color(0.97f, 0.93f, 0.85f), Dim: new Color(0.76f, 0.70f, 0.61f))
        : new Tones(
            Panel: new Color(0.085f, 0.11f, 0.155f, 0.96f), PanelAlt: new Color(0.115f, 0.145f, 0.20f, 0.98f),
            Bar: new Color(0.078f, 0.099f, 0.145f), Field: new Color(0.045f, 0.06f, 0.085f),
            Button: new Color(0.15f, 0.19f, 0.26f), ButtonHover: new Color(0.21f, 0.26f, 0.35f),
            Rim: new Color(BrightGold, 0.82f), Text: new Color(0.94f, 0.95f, 0.98f), Dim: new Color(0.71f, 0.75f, 0.82f));

    private static Font _serif;

    /// <summary>Serif titles (Georgia first), like the prototype's UiTheme.</summary>
    public static Font Serif => _serif ??= new SystemFont
    {
        FontNames = new[] { "Georgia", "Palatino Linotype", "Book Antiqua", "Times New Roman", "serif" },
        FontWeight = 600,
    };

    public static Theme Build(ShellMode mode)
    {
        var t = For(mode);
        var th = new Theme { DefaultFontSize = 14 };

        // ---- labels
        th.SetColor("font_color", "Label", t.Text);
        Label(th, "Title", BrightGold, 26, Serif);
        Label(th, "Heading", BrightGold, 21, Serif);
        Label(th, "Subheading", t.Text, 15, Serif);
        Label(th, "TechTitle", BrightGold, 17, Serif);
        Label(th, "Value", t.Text, 22, Serif);
        Label(th, "ResourceAmount", t.Text, 26, Serif);
        Label(th, "Dim", t.Dim, 13);
        Label(th, "Caption", BrightGold, 11);
        Label(th, "FieldLabel", BrightGold, 14);
        Label(th, "HudValue", t.Text, 16);
        Label(th, "Good", Good, 14);
        Label(th, "Bad", Bad, 14);
        Label(th, "ErrorTitle", Bad, 16, Serif);
        Label(th, "Warn", Warn, 14);

        // ---- panels
        th.SetStylebox("panel", "PanelContainer", Box(t.Panel, t.Rim, 1, 6, 12, 10));
        Panel(th, "TopBar", Box(t.Bar, t.Rim, 0, 0, 16, 8, bottom: 2));
        Panel(th, "BottomBar", Box(t.Bar, t.Rim, 0, 0, 16, 8, top: 1));
        Panel(th, "SideBar", Box(t.Bar, new Color(t.Rim, 0.55f), 1, 6, 10, 10));
        Panel(th, "Content", Box(new Color(t.Panel, 0.89f), new Color(t.Rim, 0.48f), 1, 6, 18, 16));
        Panel(th, "SettingsContent", Box(new Color(t.Panel, 0.79f), new Color(t.Rim, 0.48f), 1, 6, 18, 16));
        Panel(th, "Detail", Box(new Color(t.PanelAlt, 0.95f), new Color(t.Rim, 0.55f), 1, 6, 16, 14));
        Panel(th, "Card", Box(new Color(t.PanelAlt, 1f), new Color(t.Rim, 0.45f), 1, 6, 14, 12));
        // Same outer size as Card: the thicker gold rim comes out of the padding, so selecting does not shift the grid.
        Panel(th, "CardSelected", Box(new Color(t.PanelAlt, 1f), BrightGold, 2, 6, 13, 11));
        Panel(th, "Row", Box(new Color(t.Field, 0.75f), new Color(t.Rim, 0.18f), 1, 4, 10, 7));
        Panel(th, "RowSelected", Box(t.Field, BrightGold, 1, 4, 10, 7, left: 4));
        Panel(th, "Chip", Box(t.Field, new Color(t.Rim, 0.45f), 1, 6, 12, 5));
        Panel(th, "ErrorBox", Box(t.Field.Lerp(Bad, 0.10f), Bad, 1, 4, 12, 9, left: 3));
        Panel(th, "OkBox", Box(new Color(Good, 0.10f), new Color(Good, 0.8f), 1, 4, 12, 9));
        // WoW-style modal: thick bright rim, soft drop shadow, roomy padding.
        var modal = Box(new Color(t.Panel, 1f), BrightGold, 2, 8, 26, 22);
        modal.ShadowColor = new Color(0f, 0f, 0f, 0.55f);
        modal.ShadowSize = 18;
        Panel(th, "Modal", modal);
        // Confirmation dialogs (embedded windows) wear the same frame: gold rim around the title bar and the body.
        var frame = Box(new Color(t.Panel, 1f), BrightGold, 2, 8, 0, 0);
        frame.ExpandMarginLeft = frame.ExpandMarginRight = frame.ExpandMarginBottom = 8;
        frame.ExpandMarginTop = 36;
        frame.ShadowColor = new Color(0f, 0f, 0f, 0.55f);
        frame.ShadowSize = 18;
        th.SetStylebox("embedded_border", "Window", frame);
        th.SetStylebox("embedded_unfocused_border", "Window", frame);
        th.SetColor("title_color", "Window", BrightGold);
        th.SetFont("title_font", "Window", Serif);
        th.SetFontSize("title_font_size", "Window", 16);
        th.SetConstant("title_height", "Window", 36);
        th.SetStylebox("panel", "AcceptDialog", Box(new Color(t.Panel, 1f), Colors.Transparent, 0, 0, 16, 12));

        // ---- buttons
        Buttons(th, "Button", t.Text, t.Dim,
            Box(t.Button, new Color(t.Rim, 0.40f), 1, 5, 12, 6),
            Box(t.ButtonHover, t.Rim, 1, 5, 12, 6),
            Box(t.ButtonHover.Darkened(0.15f), BrightGold, 1, 5, 12, 6),
            Box(new Color(t.Button, 0.55f), new Color(t.Rim, 0.15f), 1, 5, 12, 6));
        th.SetTypeVariation("Primary", "Button");
        Buttons(th, "Primary", Colors.White, t.Dim,
            Box(Green, new Color(GreenRim, 0.65f), 1, 5, 14, 7),
            Box(GreenHover, GreenRim, 1, 5, 14, 7),
            Box(Green.Darkened(0.2f), GreenRim, 1, 5, 14, 7),
            Box(new Color(0.20f, 0.27f, 0.20f, 0.6f), new Color(GreenRim, 0.2f), 1, 5, 14, 7));
        th.SetTypeVariation("Danger", "Button");
        Buttons(th, "Danger", t.Text, t.Dim,
            Box(t.Button, new Color(Bad, 0.55f), 1, 5, 12, 6),
            Box(t.Button.Lerp(Bad, 0.25f), Bad, 1, 5, 12, 6),
            Box(t.Button.Lerp(Bad, 0.4f), Bad, 1, 5, 12, 6),
            Box(new Color(t.Button, 0.5f), new Color(Bad, 0.2f), 1, 5, 12, 6));
        th.SetTypeVariation("Sidebar", "Button");
        var side = Box(Colors.Transparent, Colors.Transparent, 0, 4, 12, 5);
        Buttons(th, "Sidebar", t.Text, new Color(t.Dim, 0.7f),
            side,
            Box(new Color(t.ButtonHover, 0.55f), new Color(0, 0, 0, 0), 0, 4, 12, 5),
            Box(t.ButtonHover, BrightGold, 0, 4, 12, 5, left: 3),
            side);
        th.SetColor("font_pressed_color", "Sidebar", BrightGold);
        th.SetColor("font_hover_pressed_color", "Sidebar", BrightGold);

        th.SetTypeVariation("ZoneButton", "Button");
        var selectedZone = Box(t.Button.Lerp(DeepGold, 0.14f), BrightGold, 2, 5, 12, 6);
        Buttons(th, "ZoneButton", t.Text, t.Dim,
            th.GetStylebox("normal", "Button"), th.GetStylebox("hover", "Button"),
            selectedZone, th.GetStylebox("disabled", "Button"));
        th.SetColor("font_pressed_color", "ZoneButton", BrightGold);
        th.SetColor("font_hover_pressed_color", "ZoneButton", BrightGold);

        th.SetTypeVariation("StyleChoice", "Button");
        Buttons(th, "StyleChoice", t.Text, t.Dim,
            th.GetStylebox("normal", "Button"), th.GetStylebox("hover", "Button"),
            Box(t.Button.Lerp(DeepGold, 0.10f), BrightGold, 2, 5, 12, 6), th.GetStylebox("disabled", "Button"));
        th.SetColor("font_pressed_color", "StyleChoice", BrightGold);
        th.SetColor("font_hover_pressed_color", "StyleChoice", BrightGold);

        // ---- XP bars (Skills): a clearly outlined dark track and a flat muted gold fill.
        th.SetTypeVariation("XpBar", "ProgressBar");
        th.SetStylebox("background", "XpBar", Box(t.Field, t.Dim.Darkened(0.22f), 1, 3, 0, 0));
        th.SetStylebox("fill", "XpBar", Box(DeepGold.Darkened(0.10f), DeepGold, 1, 3, 0, 0));

        // ---- text fields
        th.SetStylebox("normal", "LineEdit", Box(t.Field, new Color(t.Rim, 0.35f), 1, 4, 10, 7));
        th.SetStylebox("focus", "LineEdit", Box(new Color(0, 0, 0, 0), BrightGold, 2, 4, 10, 7));
        th.SetStylebox("read_only", "LineEdit", Box(new Color(t.Field, 0.6f), new Color(t.Rim, 0.15f), 1, 4, 10, 7));
        th.SetColor("font_color", "LineEdit", t.Text);
        th.SetColor("font_uneditable_color", "LineEdit", t.Dim);
        th.SetColor("font_placeholder_color", "LineEdit", t.Dim);
        th.SetColor("caret_color", "LineEdit", BrightGold);
        th.SetColor("selection_color", "LineEdit", new Color(DeepGold, 0.45f));

        // ---- separators, scroll bars, tooltips
        th.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new Color(t.Rim, 0.30f), Thickness = 1 });
        th.SetConstant("separation", "HSeparator", 10);
        th.SetStylebox("scroll", "VScrollBar", Box(new Color(t.Field, 0.5f), new Color(0, 0, 0, 0), 0, 4, 3, 3));
        th.SetStylebox("grabber", "VScrollBar", Box(new Color(t.Rim, 0.45f), new Color(0, 0, 0, 0), 0, 4, 3, 3));
        th.SetStylebox("grabber_highlight", "VScrollBar", Box(new Color(t.Rim, 0.75f), new Color(0, 0, 0, 0), 0, 4, 3, 3));
        th.SetStylebox("grabber_pressed", "VScrollBar", Box(BrightGold, new Color(0, 0, 0, 0), 0, 4, 3, 3));
        th.SetStylebox("slider", "HSlider", Box(t.Field, new Color(t.Rim, 0.45f), 1, 3, 0, 3));
        th.SetStylebox("grabber_area", "HSlider", Box(DeepGold.Darkened(0.10f), DeepGold, 1, 3, 0, 3));
        th.SetStylebox("grabber_area_highlight", "HSlider", Box(DeepGold, BrightGold, 1, 3, 0, 3));
        th.SetStylebox("focus", "HSlider", Box(Colors.Transparent, BrightGold, 2, 5, 0, 0));
        th.SetStylebox("panel", "TooltipPanel", Box(t.Bar, BrightGold, 1, 4, 10, 6));
        th.SetColor("font_color", "TooltipLabel", t.Text);
        return th;
    }

    private static void Label(Theme th, string name, Color color, int size, Font font = null)
    {
        th.SetTypeVariation(name, "Label");
        th.SetColor("font_color", name, color);
        th.SetFontSize("font_size", name, size);
        if (font != null) th.SetFont("font", name, font);
    }

    private static void Panel(Theme th, string name, StyleBox box)
    {
        th.SetTypeVariation(name, "PanelContainer");
        th.SetStylebox("panel", name, box);
    }

    private static void Buttons(Theme th, string type, Color text, Color disabledText,
        StyleBox normal, StyleBox hover, StyleBox pressed, StyleBox disabled)
    {
        th.SetStylebox("normal", type, normal);
        th.SetStylebox("hover", type, hover);
        th.SetStylebox("pressed", type, pressed);
        th.SetStylebox("hover_pressed", type, pressed);
        th.SetStylebox("disabled", type, disabled);
        th.SetStylebox("focus", type, Box(Colors.Transparent, BrightGold, 2, 5, 0, 0));
        foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" })
            th.SetColor(c, type, text);
        th.SetColor("font_disabled_color", type, disabledText);
    }

    /// <summary>A flat box. bw = border width on every side unless a side override is given.</summary>
    public static StyleBoxFlat Box(Color bg, Color border, int bw, int radius, float padX, float padY,
        int left = -1, int top = -1, int right = -1, int bottom = -1)
    {
        var b = new StyleBoxFlat
        {
            BgColor = bg,
            BorderColor = border,
            BorderWidthLeft = left >= 0 ? left : bw,
            BorderWidthTop = top >= 0 ? top : bw,
            BorderWidthRight = right >= 0 ? right : bw,
            BorderWidthBottom = bottom >= 0 ? bottom : bw,
            ContentMarginLeft = padX,
            ContentMarginRight = padX,
            ContentMarginTop = padY,
            ContentMarginBottom = padY,
            AntiAliasing = true,
        };
        b.SetCornerRadiusAll(radius);
        return b;
    }

    // ---- small builders used by every screen

    public static Label Text(string text, string variation = null, bool wrap = false)
    {
        var l = new Label { Text = text, ThemeTypeVariation = variation ?? "" };
        if (wrap) l.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        return l;
    }

    public static Button Btn(string text, Action onPressed, string variation = null, string tooltip = null)
    {
        var b = new Button { Text = text, ThemeTypeVariation = variation ?? "", TooltipText = tooltip ?? "", FocusMode = Control.FocusModeEnum.All };
        if (onPressed != null) b.Pressed += onPressed;
        return b;
    }

    public static VBoxContainer Column(int gap = 8)
    {
        var c = new VBoxContainer();
        c.AddThemeConstantOverride("separation", gap);
        return c;
    }

    public static HBoxContainer RowBox(int gap = 8)
    {
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", gap);
        return r;
    }

    public static Control Spacer() => new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };

    public static ColorRect Swatch(Color c, float size = 12f) => new()
    {
        Color = c,
        CustomMinimumSize = new Vector2(size, size),
        SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    /// <summary>"30s", "2m", "1m 05s", "1h 02m".</summary>
    public static string Duration(long ms)
    {
        if (ms < 0) ms = 0;
        long s = (ms + 999) / 1000;
        if (s < 60) return $"{s}s";
        long m = s / 60; s %= 60;
        if (m < 60) return s == 0 ? $"{m}m" : $"{m}m {s:00}s";
        return $"{m / 60}h {m % 60:00}m";
    }

    /// <summary>A server Unix-ms time as local wall-clock "HH:mm:ss".</summary>
    public static string Clock(long unixMs) =>
        unixMs <= 0 ? "—" : DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime().ToString("HH:mm:ss");
}
