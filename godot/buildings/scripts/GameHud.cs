using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The board's permanent interface, laid out so the 6x6 diamond stays clear (the board's corners point up, down, left
/// and right, so the screen corners are free):
///   Top strip     full width, 34 px: crest + hold name, placeholder resources, time / weather readout, Keys and Menu.
///   Command dock  bottom-left card with tabs (World · Board · Units · Tools) holding every board control, plus a
///                 two-line status footer (scout, view, last export). H hides it.
///   Key help      centred card listing every shortcut (F1 or the Keys button; Esc / F1 closes it).
/// The Selected (bottom-right) and Encounter (top-right, under the strip) cards are <see cref="HudPanel"/>s that Main
/// places using <see cref="TopInset"/>. All of it shares <see cref="UiTheme"/>, and <see cref="Update"/> applies the
/// day/night tint every frame.
/// Resource numbers are display-only placeholders that tick up slowly; the sim owns real economy numbers.
/// </summary>
public sealed class GameHud
{
    public const float StripHeight = 34f;
    public const float DockWidth = 292f;

    public Control Root { get; }
    public PanelContainer Dock { get; }
    public Label Status { get; }
    public Label ScoutStatus { get; }
    public bool HelpOpen => _help.Visible;

    private readonly PanelContainer _strip;
    private readonly PanelContainer _help;
    private readonly Label _clock;
    private readonly HBoxContainer _tabBar;
    private readonly VBoxContainer _pages;
    private readonly ButtonGroup _tabGroup = new();
    private readonly List<(Button Tab, Control Page)> _tabs = new();
    private readonly List<Stock> _resources = new();

    private sealed class Stock
    {
        public string Name;
        public double Value, PerSecond, Cap;
        public Label Label;
    }

    public GameHud(CanvasLayer layer, System.Action onMenu)
    {
        Root = new Control { Name = "Hud", MouseFilter = Control.MouseFilterEnum.Ignore, Theme = UiTheme.Theme };
        Root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        layer.AddChild(Root);

        // ---------------------------------------------------------------- top strip
        _strip = new PanelContainer { Name = "StatusStrip", MouseFilter = Control.MouseFilterEnum.Stop };
        _strip.AddThemeStyleboxOverride("panel", UiTheme.Strip);
        _strip.AnchorRight = 1f;
        _strip.OffsetBottom = StripHeight;
        Root.AddChild(_strip);

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 14);
        _strip.AddChild(row);

        row.AddChild(Crest());
        row.AddChild(UiTheme.Heading("Second Crown", 16));
        var hold = UiTheme.Caption("The Old Hold · prototype board");
        hold.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(hold);
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

        AddResource(row, "Gold", new Color(1f, 0.82f, 0.32f), 1240, 2.4, 0);
        AddResource(row, "Food", new Color(0.62f, 0.85f, 0.38f), 860, 1.6, 0);
        AddResource(row, "Wood", new Color(0.78f, 0.56f, 0.34f), 540, 1.1, 0);
        AddResource(row, "Stone", new Color(0.72f, 0.74f, 0.78f), 410, 0.7, 0);
        AddResource(row, "Folk", new Color(0.92f, 0.70f, 0.62f), 38, 0.02, 50);

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        _clock = new Label { VerticalAlignment = VerticalAlignment.Center };
        _clock.AddThemeColorOverride("font_color", UiTheme.Gold);
        row.AddChild(_clock);
        var keys = UiTheme.Button(row, "Keys", ToggleHelp, "F1");
        keys.Alignment = HorizontalAlignment.Center;
        var menu = UiTheme.Button(row, "Menu", onMenu);
        menu.Alignment = HorizontalAlignment.Center;
        menu.TooltipText = "Back to the main menu";

        // ---------------------------------------------------------------- command dock
        Dock = new PanelContainer { Name = "CommandDock" };
        Dock.AddThemeStyleboxOverride("panel", UiTheme.Card);
        Root.AddChild(Dock);
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(DockWidth - 2 * UiTheme.Pad, 0f) };
        col.AddThemeConstantOverride("separation", UiTheme.Gap);
        Dock.AddChild(col);

        var head = new HBoxContainer();
        col.AddChild(head);
        head.AddChild(UiTheme.Heading("Command", 15));
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var hint = UiTheme.Caption("H hide · F1 keys");
        hint.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(hint);

        _tabBar = new HBoxContainer();
        _tabBar.AddThemeConstantOverride("separation", 3);
        col.AddChild(_tabBar);
        _pages = new VBoxContainer();
        col.AddChild(_pages);

        col.AddChild(new HSeparator());
        ScoutStatus = UiTheme.Caption();
        ScoutStatus.AddThemeColorOverride("font_color", new Color(1f, 0.92f, 0.72f));
        col.AddChild(ScoutStatus);
        Status = UiTheme.Caption();
        Status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(Status);

        // ---------------------------------------------------------------- key help
        _help = BuildHelp();
        Root.AddChild(_help);
        _help.Visible = false;
    }

    /// <summary>Height the top strip takes (cards in the top-right corner start below it).</summary>
    public float TopInset => _strip.Visible ? StripHeight : 0f;

    // ---------------------------------------------------------------- tabs

    /// <summary>Adds a dock tab and returns its page; put rows / buttons in the page.</summary>
    public VBoxContainer AddTab(string name)
    {
        var page = new VBoxContainer { Visible = _tabs.Count == 0 };
        page.AddThemeConstantOverride("separation", 3);
        _pages.AddChild(page);
        var tab = UiTheme.Button(_tabBar, name, null, fill: true);
        tab.ToggleMode = true;
        tab.ButtonGroup = _tabGroup;
        tab.Alignment = HorizontalAlignment.Center;
        tab.ButtonPressed = _tabs.Count == 0;
        int index = _tabs.Count;
        tab.Pressed += () => ShowTab(index);
        _tabs.Add((tab, page));
        return page;
    }

    public void ShowTab(int index)
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Page.Visible = i == index;
            _tabs[i].Tab.SetPressedNoSignal(i == index);
        }
        Dock.ResetSize();
    }

    /// <summary>A row inside a page, for two or three buttons side by side.</summary>
    public static HBoxContainer Row(Container page)
    {
        var r = new HBoxContainer();
        r.AddThemeConstantOverride("separation", 3);
        page.AddChild(r);
        return r;
    }

    // ---------------------------------------------------------------- per frame

    /// <summary>Call every frame: tint, placement, resource tick, clock readout.</summary>
    public void Update(double delta, Vector2 viewport, string clock)
    {
        UiTheme.SetDarkness(DayCycle.Darkness);
        foreach (var r in _resources)
        {
            r.Value += r.PerSecond * delta;
            if (r.Cap > 0) r.Value = System.Math.Min(r.Value, r.Cap);
            r.Label.Text = r.Cap > 0 ? $"{(int)r.Value}/{(int)r.Cap}" : $"{(int)r.Value:N0}";
        }
        _clock.Text = clock;
        Status.Visible = Status.Text != "";

        Dock.ResetSize();
        Dock.Position = new Vector2(UiTheme.Margin, viewport.Y - Dock.Size.Y - UiTheme.Margin);
        _help.ResetSize();
        _help.Position = (viewport - _help.Size) * 0.5f;
    }

    public void ToggleDock() => Dock.Visible = !Dock.Visible;

    public void ToggleHelp() => _help.Visible = !_help.Visible;

    public void CloseHelp() => _help.Visible = false;

    // ---------------------------------------------------------------- builders

    private void AddResource(HBoxContainer row, string name, Color color, double start, double perSecond, double cap)
    {
        var box = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass, TooltipText = $"{name} (placeholder value, not game data)" };
        box.AddThemeConstantOverride("separation", 5);
        row.AddChild(box);
        box.AddChild(Gem(color));
        var n = UiTheme.Caption(name);
        n.VerticalAlignment = VerticalAlignment.Center;
        box.AddChild(n);
        var v = new Label { VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(cap > 0 ? 40f : 44f, 0f) };
        box.AddChild(v);
        _resources.Add(new Stock { Name = name, Value = start, PerSecond = perSecond, Cap = cap, Label = v });
    }

    /// <summary>A small rounded colour swatch (no icon font needed).</summary>
    private static Control Gem(Color color)
    {
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var gem = new Panel { CustomMinimumSize = new Vector2(10f, 10f), MouseFilter = Control.MouseFilterEnum.Ignore };
        var s = new StyleBoxFlat { BgColor = color, BorderColor = new Color(0f, 0f, 0f, 0.5f) };
        s.SetBorderWidthAll(1);
        s.SetCornerRadiusAll(3);
        gem.AddThemeStyleboxOverride("panel", s);
        holder.AddChild(gem);
        return holder;
    }

    /// <summary>A tiny gold crest: a shield shape built from two styled panels.</summary>
    private static Control Crest()
    {
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var shield = new Panel { CustomMinimumSize = new Vector2(16f, 20f), MouseFilter = Control.MouseFilterEnum.Ignore };
        var s = new StyleBoxFlat { BgColor = new Color(0.36f, 0.12f, 0.12f), BorderColor = UiTheme.Gold };
        s.SetBorderWidthAll(2);
        s.CornerRadiusTopLeft = 2;
        s.CornerRadiusTopRight = 2;
        s.CornerRadiusBottomLeft = 8;
        s.CornerRadiusBottomRight = 8;
        shield.AddThemeStyleboxOverride("panel", s);
        var bar = new ColorRect { Color = UiTheme.Gold, Position = new Vector2(7f, 4f), Size = new Vector2(2f, 11f), MouseFilter = Control.MouseFilterEnum.Ignore };
        shield.AddChild(bar);
        holder.AddChild(shield);
        return holder;
    }

    private static readonly (string Group, (string Keys, string What)[] Rows)[] HelpRows =
    {
        ("World", new[]
        {
            ("T / Shift+T", "next / previous time of day"),
            ("Y", "play / pause the day cycle"),
            ("N", "quick day ↔ night"),
            ("W · 1 2 3", "cycle weather · clear / rain / snow"),
            ("L", "fireflies & leaves"),
        }),
        ("Board", new[]
        {
            ("Tab / Shift+Tab", "next / previous building"),
            ("G / Shift+G", "wear on selected / all buildings"),
            ("F / Shift+F", "fire on selected / put out all"),
            ("O", "omen over the selected tile"),
            ("M", "march the scout"),
            ("Space", "pause building animations"),
        }),
        ("Units", new[]
        {
            ("K", "start / stop / clear skirmish"),
            ("V / Shift+V · click", "select unit · Esc unselect"),
            ("R · C", "combat stance · clash"),
            ("U", "unit wear"),
            ("Shift+O", "omen over next unit"),
        }),
        ("Camera & tools", new[]
        {
            ("Q / E", "rotate 90°"),
            ("Wheel · P", "zoom · ortho / perspective"),
            ("Arrows · middle-drag", "pan"),
            ("Home", "reset view"),
            ("H", "hide / show the command dock"),
            ("F8 · F9 · F10", "export units · buildings · PNG"),
        }),
    };

    private PanelContainer BuildHelp()
    {
        var card = new PanelContainer { Name = "KeyHelp", MouseFilter = Control.MouseFilterEnum.Stop };
        card.AddThemeStyleboxOverride("panel", UiTheme.Card);
        card.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true }) CloseHelp();
        };
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", UiTheme.Gap);
        card.AddChild(col);
        col.AddChild(UiTheme.Heading("Keys", 20));

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 28);
        grid.AddThemeConstantOverride("v_separation", 10);
        col.AddChild(grid);
        string gold = UiTheme.Hex(UiTheme.Gold);
        foreach (var (group, rows) in HelpRows)
        {
            var text = new System.Text.StringBuilder($"[color=#{gold}][b]{group}[/b][/color]\n[table=2]");
            foreach (var (k, w) in rows) text.Append($"[cell][color=#{gold}]{k}[/color]   [/cell][cell]{w}[/cell]");
            text.Append("[/table]");
            grid.AddChild(new RichTextLabel
            {
                BbcodeEnabled = true,
                FitContent = true,
                ScrollActive = false,
                Text = text.ToString(),
                CustomMinimumSize = new Vector2(330f, 0f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
        col.AddChild(UiTheme.Caption("F1, Esc or click to close.  Menu button (top right) returns to the title screen."));
        return card;
    }
}
