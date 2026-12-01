using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The board's permanent interface, laid out so the 6x6 diamond stays clear (the board's corners point up, down, left
/// and right, so the screen corners are free):
///   Top strip     full width, 36 px: crest + hold name, prototype stores (Food, Wood, Stone, Gold), the shared
///                 clock (Day n · hh:mm, a LOCAL / SERVER tag, then phase and weather; see <see cref="SharedClock"/>),
///                 the player chip (colour dot + name; click opens the You tab), Keys and Menu.
///   Command dock  bottom-left card with the player tabs (Build · Stores · You, plus Staff when unlocked) and a
///                 two-line status footer (scout, view, last export). Staff swaps the tab bar for the staff tabs
///                 (◂ · World · Board · Units · Life · Tools · Server) in the same row, so the dock keeps its height.
///                 Tabs added with staff: true never show without <see cref="SetStaff"/>(true). With the narrow Players card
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
    /// <summary>Seconds a footer status message stays before the scout line comes back.</summary>
    public const float StatusSeconds = 10f;
    private string _statusSeen = "";
    private float _statusAge;
    public Label ScoutStatus { get; }
    public PresenceList Players { get; }
    public bool HelpOpen => _helpOverlay.Visible;

    /// <summary>Staff tabs and staff key rows are shown (see <see cref="SetStaff"/>).</summary>
    public bool Staff { get; private set; }

    /// <summary>The page currently shown in the dock.</summary>
    public Control CurrentPage => _current >= 0 && _current < _tabs.Count ? _tabs[_current].Page : null;

    /// <summary>True when the staff tab bar is showing.</summary>
    public bool StaffBarVisible => _staffBar.Visible;

    /// <summary>The Staff button on the player tab bar is showing.</summary>
    public bool StaffButtonVisible => _staffButton.Visible;

    /// <summary>Discord link status shown below the player name.</summary>
    public string DiscordTagText => _discordTag.Text;

    /// <summary>The STAFF tag on the player chip is showing.</summary>
    public bool StaffTagVisible => _staffTag.Visible;

    /// <summary>Game server sign-in tag on the player chip ("Online", "Signed out", "Refused"; "" when hidden).</summary>
    public string ServerTagText => _serverTag.Text;

    /// <summary>Visible text of the key list (for checks).</summary>
    public string HelpText
    {
        get
        {
            var sb = new System.Text.StringBuilder();
            foreach (var column in new[] { _helpLeft, _helpRight })
                foreach (var child in column.GetChildren())
                    if (child is RichTextLabel label) sb.AppendLine(label.GetParsedText());
            return sb.ToString();
        }
    }

    /// <summary>Clicking the player chip on the strip.</summary>
    public event System.Action PlayerChipPressed;

    /// <summary>Name shown on the player chip.</summary>
    public string PlayerChipText => _playerName.Text;

    /// <summary>Text of the toast under the top strip ("" once it has faded).</summary>
    public string ToastText => _toastLeft > 0f ? _toastLabel.Text : "";

    /// <summary>The raid-defender notice card (under the toast, top-left). Hidden when no notice is showing.</summary>
    public PanelContainer NoticePanel => _notice;

    /// <summary>Title, body and footer of the notice on screen ("" when none).</summary>
    public string NoticeText => _notice.Visible ? string.Join("\n", _noticeTitle.Text, _noticeBody.Text, _noticeFoot.Text) : "";

    /// <summary>The notice was clicked (or timed out): show the next one.</summary>
    public event System.Action NoticeDismissed;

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
    private readonly Label _discordTag;
    private readonly Label _staffTag;
    private readonly Label _serverTag;
    private bool _serverTagShown;
    private readonly Label _dockTitle;
    private readonly HBoxContainer _staffBar;
    private readonly Button _staffButton;
    private readonly ButtonGroup _staffGroup = new();
    private VBoxContainer _helpLeft, _helpRight;
    private int _current = -1, _lastPlayer = -1, _lastStaff = -1;
    private readonly Button _keysButton;
    private readonly HBoxContainer _tabBar;
    private readonly VBoxContainer _pages;
    private readonly ButtonGroup _tabGroup = new();
    private readonly List<(Button Tab, Control Page, bool Staff)> _tabs = new();
    private readonly List<Stock> _resources = new();
    private readonly PanelContainer _toast;
    private readonly Label _toastLabel;
    private readonly Label _toastDetail;
    private float _toastLeft;
    private const float ToastSeconds = 3.4f;
    private readonly PanelContainer _notice;
    private readonly Label _noticeTitle, _noticeBody, _noticeFoot;
    private float _noticeLeft;
    /// <summary>A notice stays this long unless clicked. Long enough to read three lines.</summary>
    public const float NoticeSeconds = 12f;
    /// <summary>Notice text width: two or three wrapped lines stay inside the top-left corner, clear of the board.</summary>
    public const float NoticeWidth = 248f;

    private sealed class Stock
    {
        public string Name;
        public double Value, PerSecond;
        public int Reserved;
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
        row.AddThemeConstantOverride("separation", 6);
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
        resRow.AddThemeConstantOverride("separation", 5);
        row.AddChild(resRow);
        AddResource(resRow, "Food", 260, 0.8);
        AddResource(resRow, "Wood", 180, 0.5);
        AddResource(resRow, "Stone", 120, 0.3);
        AddResource(resRow, "Gold", 90, 0.2);

        row.AddChild(new VSeparator());

        var clockBox = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        clockBox.AddThemeConstantOverride("separation", 6);
        row.AddChild(clockBox);
        clockBox.AddChild(MakePhaseDot(out _phaseDotStyle));
        _clock = new Label { Name = "SharedClock", VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Pass };
        _clock.AddThemeColorOverride("font_color", UiTheme.Gold);
        _clock.AddThemeFontSizeOverride("font_size", 16);
        _clock.CustomMinimumSize = new Vector2(100f, 0f);
        clockBox.AddChild(_clock);
        clockBox.AddChild(MakeClockTag(out _clockTag, out _clockTagStyle));
        _conditions = UiTheme.Caption();
        _conditions.Name = "ClockConditions";
        _conditions.VerticalAlignment = VerticalAlignment.Center;
        clockBox.AddChild(_conditions);

        _playerChip = MakePlayerChip(out _playerDotStyle, out _playerName, out _discordTag, out _staffTag, out _serverTag);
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
        _dockTitle = UiTheme.Heading("Command", 15);
        head.AddChild(_dockTitle);
        head.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var hint = UiTheme.Caption("F2 players · H hide · F1 keys");
        hint.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(hint);
        col.AddChild(new HSeparator());

        // Player tabs and staff tabs share one row: only one bar shows at a time.
        _tabBar = new HBoxContainer { Name = "PlayerTabs" };
        _tabBar.AddThemeConstantOverride("separation", 0);
        col.AddChild(_tabBar);
        _staffBar = new HBoxContainer { Name = "StaffTabs", Visible = false };
        _staffBar.AddThemeConstantOverride("separation", 0); // ◂ plus six staff tabs share the 292 px dock
        col.AddChild(_staffBar);
        // "Staff" (not "Staff tools") so six player tabs and Staff share the 292 px bar; the dock title still says Staff tools.
        _staffButton = StyleTab(UiTheme.Button(_tabBar, "Staff", () => ShowTab(_lastStaff), fill: true), null);
        _staffButton.Name = "StaffTab";
        _staffButton.ToggleMode = false;
        UiTheme.AccentButton(_staffButton);
        _staffButton.TooltipText = "Staff tools: testing, time, weather, exports, save / load";
        _staffButton.Visible = false;
        var back = StyleTab(UiTheme.Button(_staffBar, "◂", () => ShowTab(_lastPlayer)), null);
        back.Name = "StaffBack";
        back.ToggleMode = false;
        back.CustomMinimumSize = new Vector2(24f, 0f);
        back.TooltipText = "Back to Build, Stores and You";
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

        // ---------------------------------------------------------------- raid-defender notice (click to dismiss)
        _notice = new PanelContainer { Name = "RaidNotice", MouseFilter = Control.MouseFilterEnum.Stop, Visible = false, ZIndex = 5,
            MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        _notice.AddThemeStyleboxOverride("panel", UiTheme.Card);
        var noticeBox = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        noticeBox.AddThemeConstantOverride("separation", 2);
        _noticeTitle = UiTheme.Heading("", 14);
        _noticeBody = UiTheme.Caption("", 13);
        _noticeBody.AddThemeColorOverride("font_color", UiTheme.Text);
        _noticeBody.MaxLinesVisible = 4;
        _noticeFoot = UiTheme.Caption();
        foreach (var label in new[] { _noticeTitle, _noticeBody, _noticeFoot })
        {
            label.MouseFilter = Control.MouseFilterEnum.Ignore;
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.CustomMinimumSize = new Vector2(NoticeWidth, 0f);
            noticeBox.AddChild(label);
        }
        _notice.AddChild(noticeBox);
        _notice.GuiInput += e =>
        {
            if (e is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) return;
            _notice.AcceptEvent();
            DismissNotice();
        };
        Root.AddChild(_notice);
    }

    /// <summary>
    /// Shows a raid-defender notice in the top-left corner, under the toast (both clear of the default board). It stays
    /// <see cref="NoticeSeconds"/> or until clicked. <paramref name="titleColor"/> is drawn on the shared card, which
    /// is walnut by day and slate by night.
    /// </summary>
    /// <param name="restart">false only updates the text of the card on screen (its time left is kept).</param>
    public void ShowNotice(string title, Color titleColor, string body, string foot, string detail, bool restart = true)
    {
        _noticeTitle.Text = title;
        _noticeTitle.AddThemeColorOverride("font_color", titleColor);
        _noticeBody.Text = body;
        _noticeFoot.Text = foot;
        _noticeFoot.Visible = foot.Length > 0;
        _notice.TooltipText = detail;
        if (restart || !_notice.Visible) _noticeLeft = NoticeSeconds;
        _notice.Visible = true;
        _notice.Modulate = Colors.White;
        _notice.ResetSize();
        PlaceNotice();
    }

    /// <summary>Hides the notice now and asks for the next one.</summary>
    public void DismissNotice()
    {
        if (!_notice.Visible) return;
        _noticeLeft = 0f;
        _notice.Visible = false;
        NoticeDismissed?.Invoke();
    }

    private void PlaceNotice()
    {
        float y = TopInset + UiTheme.Margin + (_toast.Visible ? _toast.Size.Y + UiTheme.Gap : 0f);
        _notice.Position = new Vector2(UiTheme.Margin, y);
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

    public void ClearToast()
    {
        _toastLeft = 0f;
        _toast.Visible = false;
    }

    /// <summary>Shows the local player's name and colour on the strip.</summary>
    public void SetPlayer(string name, Color color)
    {
        _playerName.Text = name;
        _playerDotStyle.BgColor = color;
        UpdateChipTip();
    }

    /// <summary>Discord link and staff badge on the player chip.</summary>
    public void SetAccount(string discordText, DiscordLink link, bool staff)
    {
        _discordTag.Text = discordText;
        _discordTag.AddThemeColorOverride("font_color", DiscordColor(link));
        _discordTag.TooltipText = link switch
        {
            DiscordLink.Verified => "Discord linked and verified by the server",
            DiscordLink.Pending => "Placeholder saved on this device. Server verification is pending.",
            _ => "Discord not linked · You tab ▸ Link Discord",
        };
        _staffTag.Visible = staff;
        UpdateChipTip();
    }

    public static Color DiscordColor(DiscordLink link) => link switch
    {
        DiscordLink.Verified => GainColor,
        DiscordLink.Pending => SpendColor,
        _ => UiTheme.Dim,
    };

    /// <summary>
    /// The game server sign-in tag beside the player name. Empty text hides the tag.
    /// </summary>
    public void SetServer(string text, Color color, string tooltip)
    {
        _serverTagShown = text.Length > 0;
        _serverTag.Text = text;
        _serverTag.TooltipText = tooltip;
        _serverTag.AddThemeColorOverride("font_color", color);
        _serverTag.Visible = _serverTagShown && _playerName.Visible;
        UpdateChipTip();
    }

    private void UpdateChipTip() => _playerChip.TooltipText =
        $"{_playerName.Text}\n{_discordTag.TooltipText}{(_serverTagShown ? $"\n{_serverTag.TooltipText}" : "")}"
        + $"{(_staffTag.Visible ? "\nStaff tools unlocked" : "")}\nOpen your name, banner, Discord and server sign-in";

    public bool CoversPresence(Rect2 rect) => HelpOpen || rect.Position.Y < TopInset
        || (Dock.Visible && Dock.GetGlobalRect().Grow(4f).Intersects(rect))
        || (Players.Root.Visible && Players.Root.GetGlobalRect().Grow(4f).Intersects(rect))
        || (_toast.Visible && _toast.GetGlobalRect().Grow(4f).Intersects(rect))
        || (_notice.Visible && _notice.GetGlobalRect().Grow(4f).Intersects(rect));

    // ---------------------------------------------------------------- tabs

    /// <summary>
    /// Adds a dock tab and returns its page; put rows / buttons in the page. A <paramref name="staff"/> tab goes on the
    /// staff bar and stays hidden (button and page; Main also blocks its shortcuts) until <see cref="SetStaff"/>(true).
    /// </summary>
    public VBoxContainer AddTab(string name, bool staff = false)
    {
        var page = new VBoxContainer { Name = $"{name}Page", Visible = false };
        page.AddThemeConstantOverride("separation", 3);
        _pages.AddChild(page);
        var tab = StyleTab(UiTheme.Button(staff ? _staffBar : _tabBar, name, null, fill: true), staff ? _staffGroup : _tabGroup);
        tab.Name = $"{name}Tab";
        int index = _tabs.Count;
        tab.Pressed += () => ShowTab(index);
        _tabs.Add((tab, page, staff));
        if (staff) { if (_lastStaff < 0) _lastStaff = index; }
        else
        {
            if (_lastPlayer < 0) _lastPlayer = index;
            _tabBar.MoveChild(_staffButton, -1); // Staff stays last on the player bar
        }
        return page;
    }

    private static Button StyleTab(Button tab, ButtonGroup group)
    {
        tab.ToggleMode = true;
        tab.ButtonGroup = group;
        tab.Alignment = HorizontalAlignment.Center;
        tab.AddThemeStyleboxOverride("normal", UiTheme.TabNormal);
        tab.AddThemeStyleboxOverride("hover", UiTheme.TabHover);
        tab.AddThemeStyleboxOverride("pressed", UiTheme.TabPressed);
        tab.AddThemeStyleboxOverride("hover_pressed", UiTheme.TabHoverPressed);
        tab.AddThemeFontSizeOverride("font_size", UiTheme.Small);
        return tab;
    }

    /// <summary>
    /// Shows a tab by its add order. Without staff access a staff tab is never shown: the last player tab shows instead.
    /// </summary>
    public void ShowTab(int index)
    {
        if (index < 0 || index >= _tabs.Count) return;
        if (_tabs[index].Staff && !Staff) index = _lastPlayer;
        if (index < 0) return;
        bool staffView = _tabs[index].Staff;
        if (staffView) _lastStaff = index;
        else _lastPlayer = index;
        _current = index;
        for (int i = 0; i < _tabs.Count; i++)
        {
            _tabs[i].Page.Visible = i == index;
            _tabs[i].Tab.SetPressedNoSignal(i == index);
        }
        _tabBar.Visible = !staffView;
        _staffBar.Visible = staffView;
        _dockTitle.Text = staffView ? "Staff tools" : "Command";
        Dock.ResetSize();
    }

    public void ShowTab(Control page) => ShowTab(_tabs.FindIndex(tab => tab.Page == page));

    /// <summary>True when <paramref name="page"/> is a staff page.</summary>
    public bool IsStaffPage(Control page) => _tabs.Exists(tab => tab.Page == page && tab.Staff);

    /// <summary>
    /// Unlocks or locks the staff tools: the Staff tab, the staff pages and the staff rows of the key list. Locking
    /// while a staff page is open returns to the last player tab.
    /// </summary>
    public void SetStaff(bool on)
    {
        Staff = on;
        _staffButton.Visible = on;
        if (_current < 0 || (!on && _tabs[_current].Staff)) ShowTab(_lastPlayer);
        FillHelp();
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
        _holdName.Visible = viewport.X >= 1440f;
        _titleName.Visible = viewport.X >= 1040f;
        _playerName.Visible = viewport.X >= 950f;
        _playerName.GetParent<Control>().Visible = _playerName.Visible;
        _discordTag.Visible = _playerName.Visible;
        _serverTag.Visible = _serverTagShown && _playerName.Visible;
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
            var tint = server ? GainColor : UiTheme.Text;
            _clockTag.AddThemeColorOverride("font_color", tint);
            _clockTagStyle.BorderColor = new Color(tint, 0.55f);
        }
        string tip = (server
            ? "Server time · follows the latest shared snapshot."
            : "Local time · follows this board's day/night cycle.")
            + $"\n\nNow: {conditions}";
        _clock.TooltipText = tip;
        _clockTag.TooltipText = tip;
        _conditions.Text = conditions;
        _conditions.Visible = viewport.X >= 1280f;
        _strip.Size = new Vector2(viewport.X, StripHeight);
        _phaseDotStyle.BgColor = DayCycle.Phase switch
        {
            DayPhase.Dawn => new Color(1.00f, 0.72f, 0.50f),
            DayPhase.Dusk => new Color(0.95f, 0.56f, 0.34f),
            DayPhase.Night => new Color(0.55f, 0.74f, 1.00f),
            _ => UiTheme.Gold,
        };
        // The footer keeps one line so the dock never grows into the board's west corner: a status message (save, load,
        // export) takes the scout line's place and clears itself after StatusSeconds.
        if (Status.Text != _statusSeen)
        {
            _statusSeen = Status.Text;
            _statusAge = 0f;
        }
        else if (Status.Text != "" && (_statusAge += (float)delta) > StatusSeconds) Status.Text = _statusSeen = "";
        Status.Visible = Status.Text != "";
        ScoutStatus.Visible = !Status.Visible;

        if (_toastLeft > 0f)
        {
            _toastLeft = Mathf.Max(0f, _toastLeft - (float)delta);
            _toast.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, _toastLeft / 0.4f));
            _toast.Visible = _toastLeft > 0f;
            _toast.Position = new Vector2(UiTheme.Margin, TopInset + UiTheme.Margin);
        }
        if (_notice.Visible)
        {
            if (!_notice.GetGlobalRect().HasPoint(_notice.GetGlobalMousePosition()))
                _noticeLeft = Mathf.Max(0f, _noticeLeft - (float)delta);
            _notice.Modulate = new Color(1f, 1f, 1f, Mathf.Min(1f, _noticeLeft / 0.4f));
            PlaceNotice();
            if (_noticeLeft <= 0f) DismissNotice();
        }

        Dock.ResetSize();
        Dock.Position = new Vector2(UiTheme.Margin, viewport.Y - Dock.Size.Y - UiTheme.Margin);
        Players.Root.Visible = Dock.Visible;
        Players.Root.ResetSize();
        Players.Root.Position = new Vector2(UiTheme.Margin, Dock.Position.Y - Players.Root.Size.Y - UiTheme.Gap);
        _help.ResetSize();
        _help.Position = (viewport - _help.Size) * 0.5f;
    }

    // ---------------------------------------------------------------- stores

    /// <summary>Whole units currently in a store (0 for an unknown name).</summary>
    public int Get(string name) => (int)(Find(name)?.Value ?? 0);

    /// <summary>Spendable units, excluding an in-flight guild donation.</summary>
    public int Available(string name) => Find(name) is { } stock ? (int)stock.Value - stock.Reserved : 0;

    /// <summary>Holds spendable stock without changing the total on the strip.</summary>
    public bool ReserveDonation(string name, int amount)
    {
        if (Find(name) is not { } stock || amount <= 0 || Available(name) < amount) return false;
        stock.Reserved += amount;
        return true;
    }

    public void SettleDonation(string name, int amount, bool confirmed)
    {
        var stock = Find(name);
        stock.Reserved -= amount;
        if (confirmed) Change(name, -amount);
    }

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
            if (Available(name) < amount) return false;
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
        if (amount < 0 && r.Value - r.Reserved + amount < 0)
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
        var dot = new Panel { CustomMinimumSize = new Vector2(10f, 10f), MouseFilter = Control.MouseFilterEnum.Ignore };
        style = new StyleBoxFlat { BgColor = UiTheme.Gold, BorderColor = new Color(0f, 0f, 0f, 0.45f) };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(5);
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
            BgColor = new Color(0f, 0f, 0f, 0.42f),
            BorderColor = new Color(UiTheme.Dim, 0.55f),
            ContentMarginLeft = 4f,
            ContentMarginRight = 4f,
        };
        style.SetBorderWidthAll(1);
        style.SetCornerRadiusAll(3);
        tag.AddThemeStyleboxOverride("panel", style);
        label = new Label
        {
            Name = "ClockSource",
            MouseFilter = Control.MouseFilterEnum.Pass,
            CustomMinimumSize = new Vector2(40f, 0f),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
        };
        label.AddThemeFontSizeOverride("font_size", 11);
        tag.AddChild(label);
        holder.AddChild(tag);
        return holder;
    }

    private PanelContainer MakePlayerChip(out StyleBoxFlat dotStyle, out Label name, out Label discord, out Label staff, out Label server)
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
            ContentMarginTop = 0f,
            ContentMarginBottom = 0f,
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
        // The server status shares the fixed name row. Discord and STAFF stay on the line below it.
        var lines = new VBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        lines.AddThemeConstantOverride("separation", -5); // two lines inside the 36 px strip
        inner.AddChild(lines);
        var title = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore, CustomMinimumSize = new Vector2(112f, 0f) };
        title.AddThemeConstantOverride("separation", 5);
        lines.AddChild(title);
        name = new Label
        {
            VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        name.AddThemeFontSizeOverride("font_size", UiTheme.Body);
        title.AddChild(name);
        var account = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        account.AddThemeConstantOverride("separation", 5);
        lines.AddChild(account);
        discord = new Label { Name = "DiscordTag", MouseFilter = Control.MouseFilterEnum.Ignore };
        discord.AddThemeFontSizeOverride("font_size", 10);
        account.AddChild(discord);
        staff = new Label { Name = "StaffTag", Text = "STAFF", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore };
        staff.AddThemeFontSizeOverride("font_size", 10);
        staff.AddThemeColorOverride("font_color", UiTheme.Gold);
        account.AddChild(staff);
        server = new Label
        {
            Name = "ServerTag", Visible = false, MouseFilter = Control.MouseFilterEnum.Ignore,
            VerticalAlignment = VerticalAlignment.Center,
        };
        server.AddThemeFontSizeOverride("font_size", 10);
        title.AddChild(server);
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

    // Staff-only rows (S) stay out of the key list until the staff tools are unlocked; a group with no rows left is dropped.
    private const bool S = true;

    private static readonly (string Group, (string Keys, string What, bool Staff)[] Rows)[] HelpRows =
    {
        ("World · staff", new[]
        {
            ("T / Shift+T", "next / previous time of day", S),
            ("Y", "play / pause the day cycle", S),
            ("N", "quick day ↔ night", S),
            ("W · 1 2 3", "cycle weather · clear / rain / snow", S),
            ("L", "fireflies & leaves", S),
        }),
        ("Board", new[]
        {
            ("Tab / Shift+Tab · click", "next / previous building", false),
            ("G / Shift+G", "cycle wear (selected / all)", S),
            ("F / Shift+F", "fire on selected / put out all", S),
            ("O", "omen over the selected tile", S),
            ("M", "march the scout", S),
            ("Space", "pause building animations", S),
        }),
        ("Units", new[]
        {
            ("V / Shift+V · click", "select unit · Esc unselect", false),
            ("7 · 8 · 9", "Hero: Quick Strike · Guard · Second Wind", false),
            ("0", "Hero: Rally (spend 10% mastery)", false),
            ("K", "start / stop / clear skirmish", S),
            ("R · C", "combat stance · clash", S),
            ("U", "unit wear", S),
            ("Shift+O", "omen over next unit", S),
        }),
        ("Life", new[]
        {
            ("Z", "focus on selection (follows unit)", false),
            ("X", "ambient walkers on / off", S),
            ("B", "ring the Chapel bell", S),
            ("J / Shift+J", "bustle: selected building / all", S),
        }),
        ("Stores", new[]
        {
            ("5 · 6", "first / second action of the building", false),
            ("= / -", "gather 25 of each / spend 25 of each", S),
        }),
        ("Placement", new[]
        {
            ("A", "toggle building placement", false),
            ("I", "toggle unit placement", false),
            ("[ / ]", "previous / next building", false),
            (", / .", "previous / next unit", false),
            ("Left click", "place on a free tile", false),
            ("Backspace", "undo unit in Train mode, else building", false),
            ("Esc / right-click", "stop placement", false),
        }),
        ("Camera & tools", new[]
        {
            ("Q / E", "rotate 90°", false),
            ("Wheel · P", "zoom · ortho / perspective", false),
            ("Arrows · middle-drag", "pan", false),
            ("Home", "reset view", false),
            ("H · F1", "hide dock · key help", false),
            ("F8 · F9 · F10", "export units · buildings · PNG", S),
            ("F7", "bridge export: one building .glb", S),
            ("F5 · F6", "save board · load board", S),
        }),
        ("You", new[]
        {
            ("F2 · Players button", "show / hide the players list", false),
            ("You tab · strip chip", "name (Enter), colour, Discord", false),
            ("Sign out (You tab)", "back to the sign-in panel", false),
            ("Click tile / building / unit", "moves your marker", false),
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
        _helpLeft = new VBoxContainer();
        _helpRight = new VBoxContainer();
        foreach (var c in new[] { _helpLeft, _helpRight })
        {
            c.AddThemeConstantOverride("separation", 10);
            cols.AddChild(c);
        }
        col.AddChild(new HSeparator());
        col.AddChild(UiTheme.Caption("F1, Esc or click outside to close.  Menu button (top right) returns to the title screen."));
        FillHelp();
        return card;
    }

    /// <summary>(Re)writes the key list: staff rows only while <see cref="Staff"/> is on; empty groups are left out.</summary>
    private void FillHelp()
    {
        if (_helpLeft == null) return;
        foreach (var column in new[] { _helpLeft, _helpRight })
            foreach (var child in column.GetChildren())
            {
                column.RemoveChild(child);
                child.QueueFree();
            }
        string gold = UiTheme.Hex(UiTheme.Gold);
        foreach (var (group, rows) in HelpRows)
        {
            var shown = rows.Where(r => Staff || !r.Staff).ToArray();
            if (shown.Length == 0) continue;
            var text = new System.Text.StringBuilder($"[color=#{gold}][b]{group}[/b][/color]\n[table=2]");
            foreach (var (k, w, _) in shown) text.Append($"[cell][color=#{gold}]{k}[/color]   [/cell][cell]{w}[/cell]");
            text.Append("[/table]");
            var target = group is "World · staff" or "Units" or "Camera & tools" or "Stores" ? _helpLeft : _helpRight;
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
        _help?.ResetSize();
    }
}
