using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The board's permanent interface, laid out so the 6x6 diamond stays clear (the board's corners point up, down, left
/// and right, so the screen corners are free):
///   Top strip     full width, 36 px: crest + hold name, prototype stores (Food, Wood, Stone, Gold), time / weather
///                 readout, Keys and Menu.
///   Command dock  bottom-left card with tabs (World · Board · Units · Life · Tools · Build), plus a
///                 two-line status footer (scout, view, last export). H hides it.
///   Key help      centred card listing every shortcut (F1 or the Keys button; Esc / F1 closes it).
/// The Selected (bottom-right) and Encounter (top-right, under the strip) cards are <see cref="HudPanel"/>s that Main
/// places using <see cref="TopInset"/>. All of it shares <see cref="UiTheme"/>, and <see cref="Update"/> applies the
/// day/night tint every frame.
/// Stores are prototype values only (no link to packages/sim): they trickle up slowly and change through
/// <see cref="Change"/> (Stores tab, building actions). A gain flashes green, a spend flashes amber, and a refused spend
/// flashes red.
/// </summary>
public sealed class GameHud
{
    public const float StripHeight = 36f;
    public const float DockWidth = 292f;

    public Control Root { get; }
    public Control PanelRoot { get; }
    public PanelContainer Dock { get; }
    public Label Status { get; }
    public Label ScoutStatus { get; }
    public bool HelpOpen => _helpOverlay.Visible;

    private readonly PanelContainer _strip;
    private readonly ColorRect _helpOverlay;
    private readonly PanelContainer _help;
    private readonly Label _clock;
    private readonly StyleBoxFlat _phaseDotStyle;
    private readonly Button _keysButton;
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
        public Color Base;
        public Color FlashColor;
        public float Flash; // 1 right after a change, fades to 0
    }

    public static readonly Color GainColor = new(0.56f, 0.95f, 0.50f);
    public static readonly Color SpendColor = new(1f, 0.74f, 0.38f);
    public static readonly Color RefuseColor = new(1f, 0.36f, 0.30f);

    /// <summary>The four store names, in strip order.</summary>
    public static readonly string[] StoreNames = { "Food", "Wood", "Stone", "Gold" };

    /// <summary>Gem colour of a store (also used for floating "+40 Food" text on the board).</summary>
    public static Color StoreColor(string name) => name switch
    {
        "Food" => new Color(0.62f, 0.85f, 0.38f),
        "Wood" => new Color(0.78f, 0.56f, 0.34f),
        "Stone" => new Color(0.72f, 0.74f, 0.78f),
        _ => new Color(1f, 0.82f, 0.32f),
    };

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
        row.AddThemeConstantOverride("separation", 10);
        _strip.AddChild(row);

        row.AddChild(UiTheme.Crest());
        row.AddChild(UiTheme.Heading("Second Crown", 16));
        var hold = UiTheme.Caption("The Old Hold");
        hold.VerticalAlignment = VerticalAlignment.Center;
        hold.MouseFilter = Control.MouseFilterEnum.Pass;
        hold.TooltipText = "Prototype board — stores are prototype values, not game data";
        row.AddChild(hold);

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        row.AddChild(new VSeparator());

        var resRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        resRow.AddThemeConstantOverride("separation", 12);
        row.AddChild(resRow);
        AddResource(resRow, "Food", StoreColor("Food"), 260, 0.8, 0);
        AddResource(resRow, "Wood", StoreColor("Wood"), 180, 0.5, 0);
        AddResource(resRow, "Stone", StoreColor("Stone"), 120, 0.3, 0);
        AddResource(resRow, "Gold", StoreColor("Gold"), 90, 0.2, 0);

        row.AddChild(new VSeparator());
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

        var clockBox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        clockBox.AddThemeConstantOverride("separation", 6);
        row.AddChild(clockBox);
        clockBox.AddChild(MakePhaseDot(out _phaseDotStyle));
        _clock = new Label { VerticalAlignment = VerticalAlignment.Center };
        _clock.AddThemeColorOverride("font_color", UiTheme.Gold);
        clockBox.AddChild(_clock);

        _keysButton = UiTheme.Button(row, "Keys", ToggleHelp, "F1");
        _keysButton.ToggleMode = true;
        _keysButton.Alignment = HorizontalAlignment.Center;
        var menu = UiTheme.Button(row, "Menu", onMenu);
        menu.Alignment = HorizontalAlignment.Center;
        menu.TooltipText = "Back to the main menu";

        // ---------------------------------------------------------------- command dock
        Dock = new PanelContainer { Name = "CommandDock" };
        Dock.AddThemeStyleboxOverride("panel", UiTheme.Card);
        Root.AddChild(Dock);
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(DockWidth - 2 * UiTheme.Pad, 0f) };
        col.AddThemeConstantOverride("separation", 5);
        Dock.AddChild(col);

        var head = new HBoxContainer();
        col.AddChild(head);
        head.AddChild(UiTheme.Heading("Command", 15));
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var hint = UiTheme.Caption("H hide · F1 keys");
        hint.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(hint);
        col.AddChild(new HSeparator());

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

        PanelRoot = new Control { Name = "Panels", MouseFilter = Control.MouseFilterEnum.Ignore };
        PanelRoot.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        Root.AddChild(PanelRoot);

        // ---------------------------------------------------------------- key help
        _helpOverlay = new ColorRect
        {
            Name = "KeyHelpOverlay",
            Color = new Color(0.03f, 0.03f, 0.04f, 0.48f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            ZIndex = 10,
            Visible = false,
        };
        _helpOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _helpOverlay.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true }) CloseHelp();
        };
        Root.AddChild(_helpOverlay);

        _help = BuildHelp();
        _helpOverlay.AddChild(_help);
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
        tab.AddThemeStyleboxOverride("normal", UiTheme.TabNormal);
        tab.AddThemeStyleboxOverride("hover", UiTheme.TabHover);
        tab.AddThemeStyleboxOverride("pressed", UiTheme.TabPressed);
        tab.AddThemeStyleboxOverride("hover_pressed", UiTheme.TabHoverPressed);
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

    public void ShowTab(Control page) => ShowTab(_tabs.FindIndex(tab => tab.Page == page));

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
            r.Flash = Mathf.Max(0f, r.Flash - (float)delta * 1.6f);
            r.Label.AddThemeColorOverride("font_color", r.Base.Lerp(r.FlashColor, r.Flash));
            r.Label.Scale = Vector2.One * (1f + 0.14f * r.Flash * r.Flash);
        }
        _clock.Text = clock;
        _phaseDotStyle.BgColor = DayCycle.Phase switch
        {
            DayPhase.Dawn => new Color(1.00f, 0.72f, 0.50f),
            DayPhase.Dusk => new Color(0.95f, 0.56f, 0.34f),
            DayPhase.Night => new Color(0.55f, 0.74f, 1.00f),
            _ => UiTheme.Gold,
        };
        Status.Visible = Status.Text != "";

        Dock.ResetSize();
        Dock.Position = new Vector2(UiTheme.Margin, viewport.Y - Dock.Size.Y - UiTheme.Margin);
        _help.ResetSize();
        _help.Position = (viewport - _help.Size) * 0.5f;
    }

    // ---------------------------------------------------------------- stores

    /// <summary>Whole units currently in a store (0 for an unknown name).</summary>
    public int Get(string name) => (int)(Find(name)?.Value ?? 0);

    /// <summary>True when every (store, amount) pair can be paid now.</summary>
    public bool CanPay(params (string Name, int Amount)[] costs)
    {
        foreach (var (name, amount) in costs)
            if (Get(name) < amount) return false;
        return true;
    }

    /// <summary>
    /// Adds <paramref name="amount"/> to a store (negative spends). A spend that would go below zero is refused: nothing
    /// changes, the counter flashes red and the call returns false.
    /// </summary>
    public bool Change(string name, int amount)
    {
        var r = Find(name);
        if (r == null) return false;
        if (amount < 0 && r.Value + amount < 0)
        {
            Refuse(name);
            return false;
        }
        r.Value += amount;
        r.FlashColor = amount >= 0 ? GainColor : SpendColor;
        r.Flash = 1f;
        return true;
    }

    /// <summary>Flashes a counter red (a spend it could not cover).</summary>
    public void Refuse(string name)
    {
        var r = Find(name);
        if (r == null) return;
        r.FlashColor = RefuseColor;
        r.Flash = 1f;
    }

    private Stock Find(string name) => _resources.Find(r => r.Name == name);

    public void ToggleDock() => Dock.Visible = !Dock.Visible;

    public void ToggleHelp()
    {
        _helpOverlay.Visible = !_helpOverlay.Visible;
        _keysButton.SetPressedNoSignal(_helpOverlay.Visible);
    }

    public void CloseHelp()
    {
        _helpOverlay.Visible = false;
        _keysButton.SetPressedNoSignal(false);
    }

    // ---------------------------------------------------------------- builders

    private static Control MakePhaseDot(out StyleBoxFlat style)
    {
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var dot = new Panel { CustomMinimumSize = new Vector2(8f, 8f), MouseFilter = Control.MouseFilterEnum.Ignore };
        style = new StyleBoxFlat { BgColor = UiTheme.Gold, BorderColor = new Color(0f, 0f, 0f, 0.45f) };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(4);
        dot.AddThemeStyleboxOverride("panel", style);
        holder.AddChild(dot);
        return holder;
    }

    private void AddResource(HBoxContainer row, string name, Color color, double start, double perSecond, double cap)
    {
        var box = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass, TooltipText = $"{name} (prototype value, not game data; Stores tab and building actions change it)" };
        box.AddThemeConstantOverride("separation", 5);
        row.AddChild(box);
        box.AddChild(Gem(color));
        var n = UiTheme.Caption(name);
        n.VerticalAlignment = VerticalAlignment.Center;
        box.AddChild(n);
        var v = new Label { VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(cap > 0 ? 40f : 44f, 0f) };
        v.Resized += () => v.PivotOffset = new Vector2(0f, v.Size.Y * 0.5f);
        box.AddChild(v);
        _resources.Add(new Stock { Name = name, Value = start, PerSecond = perSecond, Cap = cap, Label = v, Base = UiTheme.Text });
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
            ("Tab / Shift+Tab · click", "next / previous building"),
            ("G / Shift+G", "cycle wear (selected / all)"),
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
        ("Life", new[]
        {
            ("Z", "focus on selection (follows unit)"),
            ("X", "ambient walkers on / off"),
            ("B", "ring the Chapel bell"),
            ("J / Shift+J", "bustle: selected building / all"),
        }),
        ("Stores", new[]
        {
            ("= / -", "gather 25 of each / spend 25 of each"),
            ("5 · 6", "first / second action of the building"),
        }),
        ("Placement", new[]
        {
            ("A", "toggle building placement"),
            ("I", "toggle unit placement"),
            ("[ / ]", "previous / next building"),
            (", / .", "previous / next unit"),
            ("Left click", "place on a free tile"),
            ("Backspace", "undo unit in Train mode, else building"),
            ("Esc / right-click", "stop placement"),
        }),
        ("Camera & tools", new[]
        {
            ("Q / E", "rotate 90°"),
            ("Wheel · P", "zoom · ortho / perspective"),
            ("Arrows · middle-drag", "pan"),
            ("Home", "reset view"),
            ("H · F1", "hide dock · key help"),
            ("F8 · F9 · F10", "export units · buildings · PNG"),
            ("F7", "bridge export: one building .glb"),
        }),
    };

    private PanelContainer BuildHelp()
    {
        var card = new PanelContainer { Name = "KeyHelp", MouseFilter = Control.MouseFilterEnum.Stop };
        card.AddThemeStyleboxOverride("panel", UiTheme.ModalCard);
        var col = new VBoxContainer();
        col.AddThemeConstantOverride("separation", UiTheme.Gap);
        card.AddChild(col);

        var helpHead = new HBoxContainer();
        col.AddChild(helpHead);
        helpHead.AddChild(UiTheme.Heading("Keys", 20));
        helpHead.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var closeBtn = UiTheme.Button(helpHead, "Close", CloseHelp, "Esc / F1");
        closeBtn.Alignment = HorizontalAlignment.Center;
        col.AddChild(new HSeparator());

        var cols = new HBoxContainer();
        cols.AddThemeConstantOverride("separation", 28);
        col.AddChild(cols);
        var leftCol = new VBoxContainer();
        var rightCol = new VBoxContainer();
        foreach (var c in new[] { leftCol, rightCol })
        {
            c.AddThemeConstantOverride("separation", 10);
            cols.AddChild(c);
        }
        string gold = UiTheme.Hex(UiTheme.Gold);
        for (int i = 0; i < HelpRows.Length; i++)
        {
            var (group, rows) = HelpRows[i];
            var text = new System.Text.StringBuilder($"[color=#{gold}][b]{group}[/b][/color]\n[table=2]");
            foreach (var (k, w) in rows) text.Append($"[cell][color=#{gold}]{k}[/color]   [/cell][cell]{w}[/cell]");
            text.Append("[/table]");
            var target = group is "World" or "Units" or "Camera & tools" or "Stores" ? leftCol : rightCol;
            target.AddChild(new RichTextLabel
            {
                BbcodeEnabled = true,
                FitContent = true,
                ScrollActive = false,
                Text = text.ToString(),
                CustomMinimumSize = new Vector2(345f, 0f),
                MouseFilter = Control.MouseFilterEnum.Ignore,
            });
        }
        col.AddChild(new HSeparator());
        col.AddChild(UiTheme.Caption("F1, Esc or click outside to close.  Menu button (top right) returns to the title screen."));
        return card;
    }
}
