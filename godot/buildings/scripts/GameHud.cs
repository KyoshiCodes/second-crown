using System.Collections.Generic;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The board's permanent interface, laid out so the 6x6 diamond stays clear (the board's corners point up, down, left
/// and right, so the screen corners are free):
///   Top strip     full width, 36 px: crest + hold name, prototype stores (Food, Wood, Stone, Gold), the shared
///                 clock (Day n · hh:mm, a LOCAL / SERVER tag, then phase and weather; see <see cref="SharedClock"/>),
///                 the player chip (colour dot + name; click opens the You tab), Keys and Menu.
///   Command dock  bottom-left card with tabs (World · Board · Units · Life · Tools · Build · Stores · You) and a
///                 two-line status footer (scout, view, last export), with the narrow Players card
///                 (<see cref="PresenceList"/>, F2 folds it) perched on its top-left edge. H hides both.
///   Key help      centred card listing every shortcut (F1 or the Keys button; Esc / F1 closes it).
/// The Selected (bottom-right) and Encounter (top-right, under the strip) cards are <see cref="HudPanel"/>s that Main
/// places using <see cref="TopInset"/>. All of it shares <see cref="UiTheme"/>, and <see cref="Update"/> applies the
/// day/night tint every frame.
/// Stores are prototype values only (no link to packages/sim): they trickle up slowly and change through
/// <see cref="Change"/> (Stores tab, building actions). A short-lived signed change sits beside the steady total.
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
    public PresenceList Players { get; }
    public bool HelpOpen => _helpOverlay.Visible;

    /// <summary>Clicking the player chip on the strip.</summary>
    public event System.Action PlayerChipPressed;

    /// <summary>Name shown on the player chip.</summary>
    public string PlayerChipText => _playerName.Text;

    /// <summary>Text of the toast under the top strip ("" once it has faded).</summary>
    public string ToastText => _toastLeft > 0f ? _toastLabel.Text : "";

    private readonly PanelContainer _strip;
    private readonly ColorRect _helpOverlay;
    private readonly PanelContainer _help;
    private readonly Label _clock;
    private readonly Label _clockTag;
    private readonly StyleBoxFlat _clockTagStyle;
    private readonly Label _conditions;
    private readonly Label _holdName;
    private readonly Label _titleName;
    private readonly StyleBoxFlat _phaseDotStyle;
    private readonly PanelContainer _playerChip;
    private readonly StyleBoxFlat _playerDotStyle;
    private readonly Label _playerName;
    private readonly Button _keysButton;
    private readonly HBoxContainer _tabBar;
    private readonly VBoxContainer _pages;
    private readonly ButtonGroup _tabGroup = new();
    private readonly List<(Button Tab, Control Page)> _tabs = new();
    private readonly List<Stock> _resources = new();
    private readonly PanelContainer _toast;
    private readonly Label _toastLabel;
    private readonly Label _toastDetail;
    private float _toastLeft;
    private const float ToastSeconds = 3.4f;

    private sealed class Stock
    {
        public string Name;
        public double Value, PerSecond;
        public Label Total, Delta;
        public float DeltaLeft;
    }

    public static readonly Color GainColor = new(0.56f, 0.95f, 0.50f);
    public static readonly Color SpendColor = new(1f, 0.74f, 0.38f);
    public static readonly Color RefuseColor = new(1f, 0.53f, 0.47f);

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
        _titleName = UiTheme.Heading("Second Crown", 16);
        row.AddChild(_titleName);
        _holdName = UiTheme.Caption("The Old Hold");
        _holdName.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(_holdName);

        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        row.AddChild(new VSeparator());

        var resRow = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        resRow.AddThemeConstantOverride("separation", 10);
        row.AddChild(resRow);
        AddResource(resRow, "Food", 260, 0.8);
        AddResource(resRow, "Wood", 180, 0.5);
        AddResource(resRow, "Stone", 120, 0.3);
        AddResource(resRow, "Gold", 90, 0.2);

        row.AddChild(new VSeparator());
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });

        var clockBox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        clockBox.AddThemeConstantOverride("separation", 6);
        row.AddChild(clockBox);
        clockBox.AddChild(MakePhaseDot(out _phaseDotStyle));
        _clock = new Label { Name = "SharedClock", VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Pass };
        _clock.AddThemeColorOverride("font_color", UiTheme.Gold);
        clockBox.AddChild(_clock);
        clockBox.AddChild(MakeClockTag(out _clockTag, out _clockTagStyle));
        _conditions = UiTheme.Caption();
        _conditions.VerticalAlignment = VerticalAlignment.Center;
        clockBox.AddChild(_conditions);

        _playerChip = MakePlayerChip(out _playerDotStyle, out _playerName);
        row.AddChild(_playerChip);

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
        _tabBar.AddThemeConstantOverride("separation", 0); // eight tabs share the 292 px dock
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

        // Players card: part of the dock, perched on its top-left edge (see PresenceList for why it is a separate card).
        Players = new PresenceList(Root);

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

        // ---------------------------------------------------------------- toast (save / load confirmations)
        _toast = new PanelContainer { Name = "Toast", MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false, ZIndex = 5 };
        _toast.AddThemeStyleboxOverride("panel", UiTheme.Card);
        var notice = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        notice.AddThemeConstantOverride("separation", 2);
        _toastLabel = UiTheme.Heading("", 15);
        _toastDetail = UiTheme.Caption();
        notice.AddChild(_toastLabel);
        notice.AddChild(_toastDetail);
        _toast.AddChild(notice);
        Root.AddChild(_toast);
    }

    /// <summary>
    /// A short notice below the left end of the strip, clear of the default board and visible with the dock hidden.
    /// </summary>
    public void Toast(string text, string detail, bool? ok)
    {
        _toastLabel.Text = text;
        _toastLabel.AddThemeColorOverride("font_color", ok == null ? UiTheme.Gold : ok.Value ? GainColor : RefuseColor);
        _toastDetail.Text = detail;
        _toastDetail.Visible = detail.Length > 0;
        _toastLeft = ToastSeconds;
        _toast.Visible = true;
        _toast.Modulate = Colors.White;
        _toast.ResetSize();
        _toast.Position = new Vector2(UiTheme.Margin, TopInset + UiTheme.Margin);
    }

    /// <summary>Height the top strip takes (cards in the top-right corner start below it).</summary>
    public float TopInset => _strip.Visible ? _strip.Size.Y : 0f;

    /// <summary>Shows the local player's name and colour on the strip.</summary>
    public void SetPlayer(string name, Color color)
    {
        _playerName.Text = name;
        _playerDotStyle.BgColor = color;
        _playerChip.TooltipText = $"{name}\nOpen your local name and banner controls";
    }

    public bool CoversPresence(Rect2 rect) => HelpOpen || rect.Position.Y < TopInset
        || (Dock.Visible && Dock.GetGlobalRect().Grow(4f).Intersects(rect))
        || (Players.Root.Visible && Players.Root.GetGlobalRect().Grow(4f).Intersects(rect))
        || (_toast.Visible && _toast.GetGlobalRect().Grow(4f).Intersects(rect));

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
        tab.AddThemeFontSizeOverride("font_size", UiTheme.Small);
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

    /// <summary>Text of the shared clock on the strip ("Day 1 · 12:00").</summary>
    public string ClockText => _clock.Text;

    /// <summary>"LOCAL" or "SERVER" beside the clock.</summary>
    public string ClockTag => _clockTag.Text;

    /// <summary>
    /// Call every frame: tint, placement, resource tick, clock readout. <paramref name="clock"/> is the shared time,
    /// <paramref name="conditions"/> the phase and weather.
    /// </summary>
    public void Update(double delta, Vector2 viewport, SharedClock clock, string conditions)
    {
        UiTheme.SetDarkness(DayCycle.Darkness);
        _holdName.Visible = viewport.X >= 1340f; // the shared clock and its LOCAL / SERVER tag need the room
        _titleName.Visible = viewport.X >= 1040f;
        _playerName.Visible = viewport.X >= 950f;
        foreach (var r in _resources)
        {
            r.Value += r.PerSecond * delta;
            r.Total.Text = $"{(int)r.Value:N0}";
            if (r.DeltaLeft > 0f)
            {
                r.DeltaLeft = Mathf.Max(0f, r.DeltaLeft - (float)delta);
                r.Delta.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, r.DeltaLeft / 0.30f));
            }
        }
        _clock.Text = clock.Text;
        bool server = clock.Source == ClockSource.Server;
        if (_clockTag.Text != clock.SourceTag)
        {
            _clockTag.Text = clock.SourceTag;
            var tint = server ? GainColor : UiTheme.Dim;
            _clockTag.AddThemeColorOverride("font_color", tint);
            _clockTagStyle.BorderColor = new Color(tint, 0.55f);
        }
        string tip = (server
            ? "Shared clock · driven by the server, so every player sees the same day and hour."
            : "Shared clock · driven by this computer's day cycle for now.\nLater a server can send the day and hour so every player sees the same time.")
            + $"\n\nNow: {conditions}";
        _clock.TooltipText = tip;
        _clockTag.TooltipText = tip;
        _conditions.Text = conditions;
        _conditions.Visible = viewport.X >= 1440f; // no room at 1280: the phase dot and the tooltip still give it
        _phaseDotStyle.BgColor = DayCycle.Phase switch
        {
            DayPhase.Dawn => new Color(1.00f, 0.72f, 0.50f),
            DayPhase.Dusk => new Color(0.95f, 0.56f, 0.34f),
            DayPhase.Night => new Color(0.55f, 0.74f, 1.00f),
            _ => UiTheme.Gold,
        };
        Status.Visible = Status.Text != "";

        if (_toastLeft > 0f)
        {
            _toastLeft = Mathf.Max(0f, _toastLeft - (float)delta);
            _toast.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, _toastLeft / 0.4f));
            _toast.Visible = _toastLeft > 0f;
            _toast.Position = new Vector2(UiTheme.Margin, TopInset + UiTheme.Margin);
        }

        Dock.ResetSize();
        Dock.Position = new Vector2(UiTheme.Margin, viewport.Y - Dock.Size.Y - UiTheme.Margin);
        Players.Root.Visible = Dock.Visible;
        Players.Root.ResetSize();
        Players.Root.Position = new Vector2(UiTheme.Margin, Dock.Position.Y - Players.Root.Size.Y - 4f);
        _help.ResetSize();
        _help.Position = (viewport - _help.Size) * 0.5f;
    }

    // ---------------------------------------------------------------- stores

    /// <summary>Whole units currently in a store (0 for an unknown name).</summary>
    public int Get(string name) => (int)(Find(name)?.Value ?? 0);

    /// <summary>Sets a store to an exact amount (loading a save); no delta flash. Negative values clamp to 0.</summary>
    public void Set(string name, int value)
    {
        var r = Find(name);
        if (r == null) return;
        r.Value = System.Math.Max(0, value);
        r.Total.Text = $"{(int)r.Value:N0}";
        r.DeltaLeft = 0f;
        r.Delta.Modulate = new Color(1f, 1f, 1f, 0f);
    }

    /// <summary>True when every (store, amount) pair can be paid now.</summary>
    public bool CanPay(params (string Name, int Amount)[] costs)
    {
        foreach (var (name, amount) in costs)
            if (Get(name) < amount) return false;
        return true;
    }

    /// <summary>
    /// Adds <paramref name="amount"/> to a store (negative spends). A spend that would go below zero is refused: nothing
    /// changes, the counter shows a shortage and the call returns false.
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
        ShowDelta(r, amount.ToString("+0;−0;0"), amount >= 0 ? GainColor : SpendColor);
        return true;
    }

    /// <summary>Marks a store that could not cover a spend.</summary>
    public void Refuse(string name)
    {
        var r = Find(name);
        if (r == null) return;
        ShowDelta(r, "Short", RefuseColor);
    }

    private static void ShowDelta(Stock stock, string text, Color color)
    {
        stock.Delta.Text = text;
        stock.Delta.AddThemeColorOverride("font_color", color);
        stock.Delta.Modulate = Colors.White;
        stock.DeltaLeft = 1.65f;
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

    private static Control MakeClockTag(out Label label, out StyleBoxFlat style)
    {
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var tag = new PanelContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        style = new StyleBoxFlat
        {
            BgColor = new Color(0f, 0f, 0f, 0.25f),
            BorderColor = new Color(UiTheme.Dim, 0.55f),
            ContentMarginLeft = 4f,
            ContentMarginRight = 4f,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        tag.AddThemeStyleboxOverride("panel", style);
        label = new Label { Name = "ClockSource", MouseFilter = Control.MouseFilterEnum.Pass, VerticalAlignment = VerticalAlignment.Center };
        label.AddThemeFontSizeOverride("font_size", 10);
        label.AddThemeColorOverride("font_color", UiTheme.Dim);
        tag.AddChild(label);
        holder.AddChild(tag);
        return holder;
    }

    private PanelContainer MakePlayerChip(out StyleBoxFlat dotStyle, out Label name)
    {
        var chip = new PanelContainer
        {
            Name = "PlayerChip",
            MouseFilter = Control.MouseFilterEnum.Stop,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand,
        };
        var box = new StyleBoxFlat
        {
            BgColor = new Color(0.08f, 0.075f, 0.09f, 0.96f),
            BorderColor = new Color(UiTheme.Gold, 0.50f),
            ContentMarginLeft = 7f,
            ContentMarginRight = 8f,
            ContentMarginTop = 1f,
            ContentMarginBottom = 1f,
        };
        box.SetBorderWidthAll(1);
        box.SetCornerRadiusAll(9);
        chip.AddThemeStyleboxOverride("panel", box);
        var inner = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        inner.AddThemeConstantOverride("separation", 6);
        chip.AddChild(inner);
        var holder = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        var dot = new Panel { CustomMinimumSize = new Vector2(13f, 13f), MouseFilter = Control.MouseFilterEnum.Ignore };
        dotStyle = new StyleBoxFlat { BgColor = Colors.White, BorderColor = new Color(0f, 0f, 0f, 0.6f) };
        dotStyle.SetBorderWidthAll(1);
        dotStyle.SetCornerRadiusAll(6);
        dot.AddThemeStyleboxOverride("panel", dotStyle);
        holder.AddChild(dot);
        inner.AddChild(holder);
        name = new Label
        {
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(120f, 0f),
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        name.AddThemeFontSizeOverride("font_size", UiTheme.Small + 1);
        inner.AddChild(name);
        chip.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
            {
                PlayerChipPressed?.Invoke();
                chip.AcceptEvent();
            }
        };
        chip.MouseEntered += () => box.BorderColor = new Color(UiTheme.Gold, 0.8f);
        chip.MouseExited += () => box.BorderColor = new Color(UiTheme.Gold, 0.50f);
        return chip;
    }

    private void AddResource(HBoxContainer row, string name, double start, double perSecond)
    {
        var box = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Pass, TooltipText = $"{name} · Stores and building actions" };
        box.AddThemeConstantOverride("separation", 4);
        row.AddChild(box);
        box.AddChild(Gem(StoreColor(name)));
        var n = UiTheme.Caption(name);
        n.VerticalAlignment = VerticalAlignment.Center;
        box.AddChild(n);
        var v = new Label
        {
            VerticalAlignment = VerticalAlignment.Center,
            HorizontalAlignment = HorizontalAlignment.Right,
            CustomMinimumSize = new Vector2(46f, 0f),
            Text = $"{(int)start:N0}",
        };
        v.AddThemeFontSizeOverride("font_size", 16);
        box.AddChild(v);
        var change = UiTheme.Caption();
        change.VerticalAlignment = VerticalAlignment.Center;
        change.CustomMinimumSize = new Vector2(35f, 0f);
        box.AddChild(change);
        _resources.Add(new Stock { Name = name, Value = start, PerSecond = perSecond, Total = v, Delta = change });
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
            ("F5 · F6", "save board · load board"),
        }),
        ("You", new[]
        {
            ("F2 · Players button", "show / hide the players list"),
            ("You tab · strip chip", "name (Enter) and colour"),
            ("Click tile / building / unit", "moves your marker"),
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
