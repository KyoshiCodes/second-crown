using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// scenes/shell.tscn: the main menu after sign-in, laid out like an idle-game client.
///
///   ┌ top bar: crown + name · character · Food Wood Stone Gold · Day/Night · ⚙ · Sign out ┐
///   │ sidebar │ content (one ShellPanel)                         │ detail (optional)  │
///   └ bottom bar: status line ·························· primary action · Refresh   ┘
///
/// The shell owns the one <see cref="ServerView"/> (last confirmed stores and research) and the one
/// <see cref="LedgerView"/> (last confirmed practice ledger, for Bank), the Character, Combat, Skills, Guild, Quests, Events, Map and Settings checks, and runs every server call, one at a time. A reply that carries a confirmed view replaces it; a failure keeps it and shows why in the status
/// line. A 401 sends the player back to the login screen with the reason.
/// </summary>
public partial class AppShell : Control
{
    public ShellApp App { get; set; }

    /// <summary>The top-bar clock (player's time zone; server time on hover).</summary>
    public ShellClock Clock { get; private set; }
    public ServerView View { get; } = new();
    public LedgerView Ledger { get; } = new();
    /// <summary>The multiplayer status line: the signed-in server and its last confirmed reply (Home and the top-bar badge).</summary>
    public ServerLink Link { get; } = new();
    /// <summary>The last ledger read's outcome, displayed in Bank alongside the confirmed snapshot.</summary>
    public ApiResult LastLedgerRead { get; private set; }
    /// <summary>The Research desk read outcome, cleared when a later snapshot refreshes the shared view.</summary>
    public ApiResult LastResearchRead { get; private set; }
    public bool ResearchRefreshing { get; private set; }
    public bool LedgerRefreshing { get; private set; }
    /// <summary>The last confirmed account check from the Combat panel (GET /me).</summary>
    public CombatView Combat { get; } = new();
    public ApiResult LastCombatRead { get; private set; }
    public bool CombatRefreshing { get; private set; }
    /// <summary>The last confirmed sign-in check from the Skills panel (GET /me).</summary>
    public SkillsView Skills { get; } = new();
    public ApiResult LastSkillsRead { get; private set; }
    public bool SkillsRefreshing { get; private set; }
    /// <summary>The last confirmed sign-in check from the Guild panel (GET /me).</summary>
    public GuildView Guild { get; } = new();
    public ApiResult LastGuildRead { get; private set; }
    public bool GuildRefreshing { get; private set; }
    /// <summary>The Guild roster list: the last confirmed read-only GET /guild.</summary>
    public RosterView Roster { get; } = new();
    public ApiResult LastRosterRead { get; private set; }
    public bool RosterRefreshing { get; private set; }
    /// <summary>The last confirmed account check from the Quests panel (GET /me; no quest route yet).</summary>
    public QuestsView Quests { get; } = new();
    public ApiResult LastQuestsRead { get; private set; }
    public bool QuestsRefreshing { get; private set; }
    /// <summary>The last confirmed account check from the Events panel (GET /me; no events route yet).</summary>
    public EventsView Events { get; } = new();
    public ApiResult LastEventsRead { get; private set; }
    public bool EventsRefreshing { get; private set; }
    /// <summary>The last confirmed account check from the Map panel (GET /me; no map route yet).</summary>
    public MapView Map { get; } = new();
    public ApiResult LastMapRead { get; private set; }
    public bool MapRefreshing { get; private set; }
    /// <summary>The Board presence indicator (Map, Home tooltip): the last confirmed GET /board read.</summary>
    public BoardView Board { get; } = new();
    public ApiResult LastBoardRead { get; private set; }
    public bool BoardRefreshing { get; private set; }
    /// <summary>The shared hold presence line (Map, Home tooltip): the last confirmed GET /hold/presence read.</summary>
    public HoldPresenceView HoldPresence { get; } = new();
    public ApiResult LastHoldPresenceRead { get; private set; }
    public bool HoldPresenceRefreshing { get; private set; }
    /// <summary>The shared hold presence line as shown now: the sign-in prompt when there is no login token.</summary>
    public string HoldPresenceLine => HoldPresence.Line(App.Session.HasToken);
    /// <summary>Home's Your hold card: the last confirmed read-only GET /hold/summary.</summary>
    public HoldSummaryView Hold { get; } = new();
    public ApiResult LastHoldRead { get; private set; }
    public bool HoldRefreshing { get; private set; }
    /// <summary>Build farm: true while its one POST /intent is in flight (the button is disabled meanwhile).</summary>
    public bool HoldBuilding { get; private set; }
    /// <summary>The last Build farm reply (null until pressed once).</summary>
    public ApiResult LastHoldBuild { get; private set; }
    /// <summary>The tile the last Build farm asked for.</summary>
    public (int X, int Y) LastFarmTile { get; private set; }
    /// <summary>Sim refusals (400) since the last successful build: moves <see cref="HoldSummaryView.FarmTile"/> on.</summary>
    internal int FarmTileSkip { get; private set; }
    /// <summary>A calm line for the hold card after a Build farm that did not build (null = none). Refresh hold clears it.</summary>
    public string HoldBuildNote { get; private set; }
    /// <summary>True when <see cref="HoldBuildNote"/> reports an error (not a calm rules answer).</summary>
    public bool HoldBuildNoteBad { get; private set; }
    public const string FarmRefreshedNote = "Your hold was refreshed. Press Build farm again to raise a farm.";
    /// <summary>Build farm may send now: signed in, a confirmed hold with a server savedAt, nothing else in flight.</summary>
    public bool CanBuildFarm => App.Session.HasToken && Hold.CanBuildFarm && !Busy;
    /// <summary>The Character hero summary: empty until a confirmed GET /me, refreshed only by one.</summary>
    public CharacterView Character { get; } = new();
    public ApiResult LastCharacterRead { get; private set; }
    public bool CharacterRefreshing { get; private set; }
    /// <summary>The Settings account summary: seeded from the sign-in reply, refreshed only by a confirmed GET /me.</summary>
    public SettingsView Settings { get; } = new();
    public ApiResult LastSettingsRead { get; private set; }
    public bool SettingsRefreshing { get; private set; }
    /// <summary>True for the whole Inventory read (stores, then vault), so its cards and buttons wait for both.</summary>
    public bool InventoryRefreshing { get; private set; }
    /// <summary>The last Inventory read's two outcomes; null until Inventory has asked once.</summary>
    public InventoryRead LastInventoryRead { get; private set; }
    public bool Busy { get; private set; }
    public ShellPanel Current { get; private set; }

    private readonly Dictionary<string, ShellPanel> _panels = new();
    private readonly Dictionary<string, Button> _nav = new();
    private readonly Dictionary<string, Label> _storeLabels = new();
    private Label _who, _status;
    private PanelContainer _storeChipRow, _serverBadge;
    private Button _mode, _refresh, _primary;
    private Action _primaryAction;
    private PanelContainer _content, _detail;
    private ConfirmationDialog _confirmLogout;
    private Control _logoutOrigin;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        var root = ShellTheme.Column(0);
        root.SetAnchorsPreset(LayoutPreset.FullRect);
        root.MouseFilter = MouseFilterEnum.Ignore;
        AddChild(root);

        root.AddChild(BuildTopBar());

        var middleMargin = new MarginContainer { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "right", "top", "bottom" }) middleMargin.AddThemeConstantOverride("margin_" + side, 10);
        root.AddChild(middleMargin);
        var middle = ShellTheme.RowBox(10);
        middle.MouseFilter = MouseFilterEnum.Ignore;
        middleMargin.AddChild(middle);

        middle.AddChild(BuildSidebar());
        _content = new PanelContainer { Name = "Content", ThemeTypeVariation = "Content", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        middle.AddChild(_content);
        _detail = new PanelContainer { Name = "Detail", ThemeTypeVariation = "Detail", CustomMinimumSize = new Vector2(280f, 0f), Visible = false };
        middle.AddChild(_detail);

        root.AddChild(BuildBottomBar());

        AddPanel("home", new HomePanel());
        AddPanel("character", new CharacterPanel());
        AddPanel("skills", new SkillsPanel());
        AddPanel("guild", new GuildPanel());
        AddPanel("quests", new QuestsPanel());
        AddPanel("events", new EventsPanel());
        AddPanel("map", new MapPanel());
        AddPanel("research", new ResearchPanel());
        AddPanel("bank", new BankPanel());
        AddPanel("inventory", new InventoryPanel());
        AddPanel("combat", new CombatPanel());
        AddPanel("settings", new SettingsPanel());
        BuildLogoutDialog();

        OnModeChanged();
        Open("home");
        UpdateStores();
        _ = Refresh();
    }

    // ------------------------------------------------------------------ layout

    private Control BuildTopBar()
    {
        var bar = new PanelContainer { Name = "TopBar", ThemeTypeVariation = "TopBar", CustomMinimumSize = new Vector2(0f, 54f) };
        var row = ShellTheme.RowBox(10);
        bar.AddChild(row);
        row.AddChild(new Crest());
        var logo = ShellTheme.Text("Second Crown", "Heading");
        logo.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(logo);
        row.AddChild(new VSeparator());

        var who = ShellTheme.Column(0);
        who.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        who.CustomMinimumSize = new Vector2(140f, 0f);
        _who = ShellTheme.Text(App.Session.Name, "Subheading");
        _who.Name = "CharacterName";
        _who.ClipText = true;
        _who.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _who.MouseFilter = MouseFilterEnum.Pass;
        _who.TooltipText = App.Session.Name;
        who.AddChild(_who);
        var kind = App.Session.Kind.Length > 0 ? App.Session.Kind : "account";
        var idLine = ShellTheme.Text($"{kind} account", "Dim");
        idLine.MouseFilter = MouseFilterEnum.Pass;
        idLine.TooltipText = $"Account id: {App.Session.AccountId}";
        who.AddChild(idLine);
        row.AddChild(who);

        string serverLabel = ShellServer.Label(App.Session.BaseUrl);
        var serverBadge = _serverBadge = new PanelContainer
        {
            Name = "ServerBadge",
            ThemeTypeVariation = "Chip",
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Pass,
        };
        UpdateServerBadge();
        var serverRow = ShellTheme.RowBox(6);
        serverRow.MouseFilter = MouseFilterEnum.Ignore;
        serverBadge.AddChild(serverRow);
        var dotColor = ShellServer.IsLive(App.Session.BaseUrl) ? ShellTheme.Good
            : ShellServer.IsLocal(App.Session.BaseUrl) ? ShellTheme.DeepGold : ShellTheme.Warn;
        var serverDot = ShellTheme.Swatch(dotColor, 8f);
        serverDot.Name = "ServerBadgeDot";
        serverRow.AddChild(serverDot);
        var serverText = ShellTheme.Text(serverLabel, "Dim");
        serverText.Name = "ServerBadgeLabel";
        serverText.MouseFilter = MouseFilterEnum.Ignore;
        serverRow.AddChild(serverText);
        row.AddChild(serverBadge);

        row.AddChild(ShellTheme.Spacer());

        _storeChipRow = new PanelContainer { ThemeTypeVariation = "Chip", SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var chips = ShellTheme.RowBox(12);
        _storeChipRow.AddChild(chips);
        foreach (var store in ServerView.StoreNames)
        {
            var chip = ShellTheme.RowBox(5);
            chip.AddChild(ShellTheme.Swatch(ShellTheme.StoreColor(store), 10f));
            var mini = ShellTheme.Column(0);
            mini.AddChild(ShellTheme.Text(store, "Dim"));
            var l = ShellTheme.Text("—", "HudValue");
            l.Name = "Store" + store;
            _storeLabels[store] = l;
            mini.AddChild(l);
            chip.AddChild(mini);
            chips.AddChild(chip);
        }
        row.AddChild(_storeChipRow);
        Clock = new ShellClock { Name = "ShellClock", ZoneId = () => App.Session.TimeZone };
        row.AddChild(Clock);

        _mode = ShellTheme.Btn("", () => App.ToggleMode(), tooltip: "Switch between the Day and Snowy night styles");
        _mode.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_mode);
        var gear = new GearButton { Name = "SettingsGear", TooltipText = "Settings: server, Discord, sign out, and style" };
        gear.Pressed += () => Open("settings");
        gear.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(gear);
        var logout = ShellTheme.Btn("Sign out", null, "Danger", "Review the sign-out confirmation");
        logout.Name = "Logout";
        logout.Pressed += () => AskLogout(logout);
        logout.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(logout);
        return bar;
    }

    private void BuildLogoutDialog()
    {
        _confirmLogout = new ConfirmationDialog
        {
            Name = "LogoutConfirm",
            Title = "Sign out?",
            OkButtonText = "Sign out",
            CancelButtonText = "Stay signed in",
            DialogAutowrap = true,
            DialogCloseOnEscape = true,
            Transient = true,
            Exclusive = true,
            Unresizable = true,
        };
        _confirmLogout.GetOkButton().ThemeTypeVariation = "Danger";
        _confirmLogout.Confirmed += () =>
        {
            SetBusy(true);
            SetStatus($"Signing out on {ServerTarget()}…");
            _ = App.SignOutEverywhere();
        };
        _confirmLogout.Canceled += () =>
        {
            var origin = _logoutOrigin;
            _logoutOrigin = null;
            Callable.From(() =>
            {
                if (IsInstanceValid(origin) && origin.IsInsideTree() && origin.IsVisibleInTree())
                    origin.GrabFocus();
            }).CallDeferred();
        };
        AddChild(_confirmLogout);
    }

    public void AskLogout(Control origin)
    {
        if (_confirmLogout.Visible) return;
        _logoutOrigin = origin;
        string name = Settings.HasView ? Settings.AccountName : App.Session.Name;
        _confirmLogout.DialogText = $"Sign out of {name} on {ServerTarget()}?\n\nThis ends the sign-in on the server and clears it from this device. You’ll need Discord or a game token to sign back in.";
        _confirmLogout.PopupCentered(new Vector2I(460, 0));
        Callable.From(() =>
        {
            if (IsInstanceValid(_confirmLogout) && _confirmLogout.IsInsideTree() && _confirmLogout.Visible)
                _confirmLogout.GetCancelButton().GrabFocus();
        }).CallDeferred();
    }

    private Control BuildSidebar()
    {
        var side = new PanelContainer { Name = "Sidebar", ThemeTypeVariation = "SideBar", CustomMinimumSize = new Vector2(196f, 0f) };
        var col = ShellTheme.Column(4);
        side.AddChild(col);
        var group = new ButtonGroup();
        void Section(string caption)
        {
            var c = ShellTheme.Text(caption, "Caption");
            c.CustomMinimumSize = new Vector2(0f, 24f);
            c.VerticalAlignment = VerticalAlignment.Bottom;
            col.AddChild(c);
        }
        void Nav(string id, string label, bool soon = false)
        {
            var b = ShellTheme.Btn(label + (soon ? "  ·  soon" : ""), () => Open(id), "Sidebar");
            b.Name = "Nav" + id;
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.Alignment = HorizontalAlignment.Left;
            b.CustomMinimumSize = new Vector2(0f, 32f);
            _nav[id] = b;
            col.AddChild(b);
        }
        Section("HOLD");
        Nav("home", "Home");
        Nav("research", "Research");
        Nav("bank", "Bank");
        Nav("inventory", "Inventory");
        Section("TRAINING");
        Nav("character", "Character");
        Nav("skills", "Skills");
        Section("REALM");
        Nav("guild", "Guild", soon: true);
        Nav("quests", "Quests", soon: true);
        Nav("events", "Events", soon: true);
        Nav("map", "Map", soon: true);
        Nav("combat", "Combat", soon: true);
        Section("OTHER");
        Nav("settings", "Settings");
        return side;
    }

    private Control BuildBottomBar()
    {
        var bar = new PanelContainer { Name = "BottomBar", ThemeTypeVariation = "BottomBar", CustomMinimumSize = new Vector2(0f, 62f) };
        var row = ShellTheme.RowBox(10);
        bar.AddChild(row);
        _status = ShellTheme.Text("", "Dim", wrap: true);
        _status.Name = "Status";
        _status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _status.VerticalAlignment = VerticalAlignment.Center;
        _status.MaxLinesVisible = 2;
        _status.MouseFilter = MouseFilterEnum.Pass;
        _status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        row.AddChild(_status);
        _primary = ShellTheme.Btn("", () => _primaryAction?.Invoke(), "Primary");
        _primary.Name = "PrimaryAction";
        _primary.CustomMinimumSize = new Vector2(150f, 34f);
        _primary.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _primary.Visible = false;
        row.AddChild(_primary);
        _refresh = ShellTheme.Btn("Refresh", () =>
        {
            if (Current is BankPanel) _ = RefreshLedger();
            else if (Current is ResearchPanel) _ = RefreshResearch();
            else if (Current is InventoryPanel) _ = RefreshInventory();
            else if (Current is CharacterPanel) _ = RefreshCharacter();
            else if (Current is CombatPanel) _ = RefreshCombat();
            else if (Current is SkillsPanel) _ = RefreshSkills();
            else if (Current is GuildPanel) _ = RefreshGuild();
            else if (Current is QuestsPanel) _ = RefreshQuests();
            else if (Current is EventsPanel) _ = RefreshEvents();
            else if (Current is MapPanel) _ = RefreshMap();
            else if (Current is SettingsPanel) _ = RefreshSettings();
            else _ = Refresh();
        });
        _refresh.Name = "Refresh";
        _refresh.CustomMinimumSize = new Vector2(110f, 34f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(_refresh);
        return bar;
    }

    private void AddPanel(string id, ShellPanel panel)
    {
        panel.Name = "Panel" + id;
        panel.Shell = this;
        panel.Visible = false;
        _panels[id] = panel;
        _content.AddChild(panel);
    }

    // ------------------------------------------------------------------ panel API

    public ShellPanel Panel(string id) => _panels[id];

    public void Open(string id)
    {
        if (!_panels.TryGetValue(id, out var panel)) return;
        foreach (var p in _panels.Values) p.Visible = p == panel;
        // SetPressedNoSignal bypasses the ButtonGroup, so set every entry explicitly.
        foreach (var (key, button) in _nav) button.SetPressedNoSignal(key == id);
        Current = panel;
        _content.ThemeTypeVariation = panel is SettingsPanel ? "SettingsContent" : "Content";
        _refresh.Text = panel switch
        {
            HomePanel => "Refresh stores",
            ResearchPanel => "Refresh research",
            BankPanel => "Refresh ledger",
            InventoryPanel => "Refresh inventory",
            CharacterPanel => "Refresh character",
            QuestsPanel => "Refresh quests",
            EventsPanel => "Refresh events",
            MapPanel => "Refresh map",
            CombatPanel or SkillsPanel or GuildPanel or SettingsPanel => "Check sign-in",
            _ => "Refresh",
        };
        _refresh.TooltipText = panel is BankPanel ? "Fetch the confirmed practice ledger from the server"
            : panel is InventoryPanel ? "Fetch the confirmed stores and practice vault from the server"
            : panel is CharacterPanel ? "Fetch your confirmed hero summary from the server"
            : panel is QuestsPanel or EventsPanel or MapPanel ? "Confirm this account with the server (read-only)"
            : panel is CombatPanel or SkillsPanel or GuildPanel or SettingsPanel ? "Verify this account with the server"
            : "Fetch the confirmed stores and research from the server";
        App.SetScene(SceneFor(id), onMap: panel is MapPanel);
        SetDetail(null);
        panel.OnShown();
    }

    /// <summary>Each sidebar section has its own living background (see <see cref="SceneBackdrop"/>).</summary>
    public static BackdropScene SceneFor(string id) => id switch
    {
        "research" or "quests" => BackdropScene.Research,
        "events" => BackdropScene.Hold,
        "bank" => BackdropScene.Bank,
        "guild" or "character" => BackdropScene.Guild,
        "combat" => BackdropScene.Combat,
        "skills" or "map" => BackdropScene.Skills,
        "settings" => BackdropScene.Settings,
        _ => BackdropScene.Hold,
    };

    /// <summary>Puts a control in the right detail panel, or hides the panel when null.</summary>
    public void SetDetail(Control content)
    {
        foreach (var child in _detail.GetChildren()) { _detail.RemoveChild(child); child.QueueFree(); }
        _detail.Visible = content != null;
        if (content != null) _detail.AddChild(content);
    }

    /// <summary>Sets the bottom bar's green action; null text hides it.</summary>
    public void SetPrimary(string text, Action action, bool enabled = true, string tooltip = null)
    {
        _primaryAction = action;
        _primary.Visible = text != null;
        _primary.Text = text ?? "";
        _primary.Disabled = !enabled || Busy;
        _primary.TooltipText = tooltip ?? "";
    }

    public enum Tone { Neutral, Good, Bad }

    public void SetStatus(string text, Tone tone = Tone.Neutral)
    {
        _status.Text = text;
        _status.TooltipText = text;
        _status.ThemeTypeVariation = tone switch { Tone.Good => "Good", Tone.Bad => "Bad", _ => "Dim" };
    }

    public void OnModeChanged()
    {
        if (_mode != null)
        {
            _mode.Text = App.Mode == ShellMode.Day ? "Style: Day" : "Style: Snowy night";
            _mode.TooltipText = SettingsPanel.StyleToggleTooltip(App.Mode);
        }
        if (Current is SettingsPanel settings) settings.OnModeChanged();
    }

    // ------------------------------------------------------------------ server calls

    private string ServerTarget() => ShellServer.ShortName(App.Session.BaseUrl);
    private string ServerTag() => ShellServer.Label(App.Session.BaseUrl);

    /// <summary>POST /api/research/fetch: read-only; returns the confirmed stores and research.</summary>
    public Task<ApiResult> Refresh() => Run("/api/research/fetch", null, $"Asking {ServerTarget()} for your stores and research…");

    /// <summary>The Research desk's Refresh: the same read-only POST /api/research/fetch with the login token, tracked so
    /// the panel can say it is waiting and why a read failed. The cards change only when <see cref="ServerView.Apply"/>
    /// accepts the complete reply; a refusal or outage keeps the last confirmed research.</summary>
    public async Task<ApiResult> RefreshResearch()
    {
        if (Busy) return null;
        ResearchRefreshing = true;
        var r = await Run("/api/research/fetch", null, $"Asking {ServerTarget()} for your research…");
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        ResearchRefreshing = false;
        LastResearchRead = r;
        if (r?.Outcome == ApiOutcome.Ok) SetStatus($"Research confirmed at {ShellTheme.Clock(View.ConfirmedAtMs)} · {ServerTag()}", Tone.Good);
        Current?.OnViewChanged();
        return r;
    }

    public Task<ApiResult> StartResearch(string techId) =>
        Run("/api/research/start", new JsonObject { ["tech"] = techId }, $"Starting {ResearchTree.Find(techId)?.Name ?? techId}…");

    public Task<ApiResult> ClaimResearch(string techId) =>
        Run("/api/research/claim", new JsonObject { ["tech"] = techId }, $"Claiming {ResearchTree.Find(techId)?.Name ?? techId}…");

    /// <summary>GET /auction: read-only. Replaces the Bank's ledger only when the whole reply is confirmed for this
    /// account; refusals (such as a guest account) and outages keep the last confirmed ledger.</summary>
    public async Task<ApiResult> RefreshLedger()
    {
        if (Busy) return null;
        LedgerRefreshing = true;
        SetBusy(true);
        SetStatus($"Asking {ServerTarget()} for your ledger…");
        var r = await App.Api.Ledger();
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        LedgerRefreshing = false;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        if (r.IsOk && !Ledger.Apply(r, App.Session.AccountId))
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm a ledger for this account.");
        LastLedgerRead = r;
        string retained = Ledger.HasView ? "\nShowing the last confirmed ledger." : "";
        switch (r.Outcome)
        {
            case ApiOutcome.Ok:
                Confirmed("GET /auction", Ledger.ConfirmedAtMs);
                SetStatus($"Ledger confirmed at {ShellTheme.Clock(Ledger.ConfirmedAtMs)} · {ServerTag()}", Tone.Good);
                break;
            case ApiOutcome.Refused:
                SetStatus("Refused: " + r.Message + retained, Tone.Bad);
                break;
            default:
                SetStatus("Server unavailable: " + r.Message + retained, Tone.Bad);
                break;
        }
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>
    /// Inventory: two read-only calls under one busy section, both with the login token as the Bearer identity.
    /// POST /api/research/fetch replaces the store copy (Food, Wood, Stone, Gold) and GET /auction replaces the
    /// practice vault (Banners, Relics). Apply each validated reply after both requests finish, so shared panels
    /// and the HUD publish together. A refused or failed half keeps its last confirmed view.
    /// </summary>
    public async Task<InventoryRead> RefreshInventory()
    {
        if (Busy) return null;
        InventoryRefreshing = true;
        SetBusy(true);
        SetStatus($"Asking {ServerTarget()} for your stores and vault…");
        const string fetch = "/api/research/fetch";
        var stores = await App.Api.Call(fetch, null);
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return null;
        if (stores.Outcome == ApiOutcome.SignIn)
        {
            InventoryRefreshing = false;
            SetBusy(false);
            App.SignOut(stores.Message);
            return new InventoryRead(stores, null);
        }
        var vault = await App.Api.Ledger();
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return null;
        InventoryRefreshing = false;
        SetBusy(false);
        if (vault.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(vault.Message);
            return new InventoryRead(stores, vault);
        }
        if (stores.IsOk && !View.Apply(stores, fetch, null))
            stores = new ApiResult(ApiOutcome.Unavailable, stores.Http, null, "The server reply did not confirm the store copy.");
        if (stores.IsOk)
        {
            LastResearchRead = null;
            UpdateStores();
            Confirmed("POST " + fetch, View.ConfirmedAtMs);
        }
        if (vault.IsOk && !Ledger.Apply(vault, App.Session.AccountId))
            vault = new ApiResult(ApiOutcome.Unavailable, vault.Http, null, "The server reply did not confirm a vault for this account.");
        if (vault.IsOk) Confirmed("GET /auction", Ledger.ConfirmedAtMs);
        LastLedgerRead = vault;
        var read = new InventoryRead(stores, vault);
        LastInventoryRead = read;

        string Half(string what, ApiResult r) => r.Outcome switch
        {
            ApiOutcome.Ok => $"{what} confirmed",
            ApiOutcome.Refused => $"{what} refused: {r.Message}",
            _ => $"{what} unavailable: {r.Message}",
        };
        var tone = stores.IsOk && vault.IsOk ? Tone.Good : stores.IsOk || vault.IsOk ? Tone.Neutral : Tone.Bad;
        string vaultStatus = vault is { Outcome: ApiOutcome.Refused, Http: 403 } && App.Session.Kind == "guest"
            ? "Practice vault requires a Discord-linked account."
            : Half("Vault", vault);
        SetStatus($"{Half("Stores", stores)}\n{vaultStatus}", tone);
        foreach (var p in _panels.Values) p.OnViewChanged();
        return read;
    }

    /// <summary>Refreshes the Character hero summary through GET /me with the login token.</summary>
    public Task<ApiResult> RefreshCharacter() =>
        CheckAccount(Character, on => CharacterRefreshing = on, r => LastCharacterRead = r);

    /// <summary>Confirms sign-in from Combat through GET /me with the login token.</summary>
    public Task<ApiResult> RefreshCombat() =>
        CheckAccount(Combat, on => CombatRefreshing = on, r => LastCombatRead = r);

    /// <summary>Checks sign-in from Skills through GET /me with the login token. The skill cards are fixed previews.</summary>
    public Task<ApiResult> RefreshSkills() =>
        CheckAccount(Skills, on => SkillsRefreshing = on, r => LastSkillsRead = r);

    /// <summary>Checks sign-in from Guild through GET /me with the login token. The role cards are fixed previews.</summary>
    public Task<ApiResult> RefreshGuild() =>
        CheckAccount(Guild, on => GuildRefreshing = on, r => LastGuildRead = r);

    /// <summary>Refresh quests: GET /me with the login token (no quest route yet). The quest log and card status lines
    /// change only after a confirmed reply for this account; the quest text is fixed preview copy.</summary>
    public Task<ApiResult> RefreshQuests() =>
        CheckAccount(Quests, on => QuestsRefreshing = on, r => LastQuestsRead = r);

    /// <summary>Refresh events: checks the account through read-only GET /me with the login token (no events route
    /// yet). Only a confirmed same-account reply moves the Event log and card status lines; the event cards are fixed previews.</summary>
    public Task<ApiResult> RefreshEvents() =>
        CheckAccount(Events, on => EventsRefreshing = on, r => LastEventsRead = r);

    /// <summary>Refresh map: checks the account through read-only GET /me with the login token (no map route yet). Only a
    /// confirmed same-account reply moves the Survey log and card status lines; the location cards are fixed previews.</summary>
    public Task<ApiResult> RefreshMap() =>
        CheckAccount(Map, on => MapRefreshing = on, r => LastMapRead = r);

    /// <summary>Check board: one read-only GET /board with the login token. Only a dated server reply moves the Board
    /// presence line (a board, or a server without the route → "not available yet"); outages keep the last line.
    /// It never touches the Map account check, so Refresh map stays a single GET /me.</summary>
    public async Task<ApiResult> RefreshBoard()
    {
        if (Busy) return null;
        BoardRefreshing = true;
        SetBusy(true);
        SetStatus($"Checking the board on {ServerTarget()}…");
        var r = await App.Api.Board();
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        BoardRefreshing = false;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        bool applied = Board.Apply(r, App.Session.AccountId);
        if (r.IsOk && !applied)
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm the board.");
        LastBoardRead = r;
        string retained = Board.HasView ? "\nShowing the last confirmed board presence." : "";
        if (applied)
        {
            Confirmed("GET /board", Board.ConfirmedAtMs);
            SetStatus($"Board presence: {Board.PresenceLine} · {ServerTag()}", Board.Known ? Tone.Good : Tone.Neutral);
        }
        else SetStatus("Board unavailable: " + r.Message + retained, Tone.Bad);
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>Who's here: one read-only GET /hold/presence with the login token. Only a dated server reply moves the
    /// shared hold presence line (a count, or a server without the route → "not available yet"); outages keep the last
    /// line. It never touches the board, so Check board stays a single GET /board.</summary>
    public async Task<ApiResult> RefreshHoldPresence()
    {
        if (Busy) return null;
        HoldPresenceRefreshing = true;
        SetBusy(true);
        SetStatus($"Checking who else is in the hold on {ServerTarget()}…");
        var r = await App.Api.HoldPresence();
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        HoldPresenceRefreshing = false;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        bool applied = HoldPresence.Apply(r);
        if (r.IsOk && !applied)
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm hold presence.");
        LastHoldPresenceRead = r;
        string retained = HoldPresence.HasView ? "\nShowing the last confirmed hold presence." : "";
        if (applied)
        {
            Confirmed("GET /hold/presence", HoldPresence.ConfirmedAtMs);
            SetStatus($"{HoldPresenceLine} · {ServerTag()}", HoldPresence.Known ? Tone.Good : Tone.Neutral);
        }
        else SetStatus("Could not check hold presence: " + r.Message + retained, Tone.Bad);
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>Refresh hold: one read-only GET /hold/summary with the login token. Only a dated server reply moves
    /// Home's Your hold card (a hold, no save yet, or a server without the route → "not available yet"); outages and a
    /// 503 keep the last confirmed card. It never touches the stores, so Refresh stores stays a single research fetch.</summary>
    public async Task<ApiResult> RefreshHold()
    {
        if (Busy) return null;
        HoldRefreshing = true;
        HoldBuildNote = null;
        SetBusy(true);
        SetStatus($"Reading your hold from {ServerTarget()}…");
        var r = await App.Api.HoldSummary();
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        HoldRefreshing = false;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        bool applied = Hold.Apply(r);
        if (r.IsOk && !applied)
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm a hold summary.");
        LastHoldRead = r;
        string retained = Hold.HasHold ? "\nShowing the last confirmed hold."
            : Hold.HasView ? "\nKeeping the last confirmed status."
            : "";
        if (applied)
        {
            Confirmed("GET /hold/summary", Hold.ConfirmedAtMs);
            SetStatus($"Hold: {Hold.Headline(App.Session.HasToken)} · {ServerTag()}", Hold.HasHold ? Tone.Good : Tone.Neutral);
        }
        else
        {
            string msg = r.Message.StartsWith("Could not read your hold", StringComparison.Ordinal)
                ? r.Message
                : "Could not read your hold: " + r.Message;
            SetStatus(msg + retained, Tone.Bad);
        }
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>Build farm: one POST /intent build for a farm on <see cref="HoldSummaryView.FarmTile"/>, with the card's
    /// savedAt as baseSavedAt. The shell writes nothing itself. 200 applies the reply's hold to the card exactly like
    /// Refresh hold. 409 (stale) says so calmly and runs one Refresh hold. 400 (the sim said no) says so and moves the
    /// tile rule on one plot. 501 / 503 / outages say so; nothing changes and Build farm is usable again.</summary>
    public async Task<ApiResult> BuildFarm()
    {
        if (!CanBuildFarm) return null;
        var tile = HoldSummaryView.FarmTile(Hold.BuildingsTotal, FarmTileSkip);
        LastFarmTile = tile;
        HoldBuildNote = null;
        long baseSavedAt = Hold.SavedAtMs;
        HoldBuilding = true;
        SetBusy(true);
        SetStatus($"Asking {ServerTarget()} to raise a farm at ({tile.X}, {tile.Y})…");
        var r = await App.Api.BuildFarm(baseSavedAt, tile.X, tile.Y);
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        HoldBuilding = false;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        if (r.IsOk)
        {
            bool applied = Hold.Apply(r);
            if (applied && Hold.HasHold)
            {
                FarmTileSkip = 0;
                LastHoldBuild = r;
                LastHoldRead = r;
                Confirmed("POST /intent", Hold.ConfirmedAtMs);
                SetStatus($"Farm raised at ({tile.X}, {tile.Y}). Hold: {Hold.Headline(true)} · {ServerTag()}", Tone.Good);
                foreach (var p in _panels.Values) p.OnViewChanged();
                return r;
            }
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null,
                "The server built the farm but its reply could not be read. Press Refresh hold to see it.");
        }
        LastHoldBuild = r;
        if (r.Outcome == ApiOutcome.Refused && r.Http == 409)
        {
            SetStatus(r.Message, Tone.Neutral);
            foreach (var p in _panels.Values) p.OnViewChanged();
            await RefreshHold();
            if (IsInstanceValid(this) && IsInsideTree() && App.Screen == this && LastHoldRead?.IsOk == true)
            {
                HoldBuildNote = FarmRefreshedNote;
                HoldBuildNoteBad = false;
                SetStatus(FarmRefreshedNote, Tone.Neutral);
                foreach (var p in _panels.Values) p.OnViewChanged();
            }
            return r;
        }
        if (r.Outcome == ApiOutcome.Refused) FarmTileSkip++;
        bool refused = r.Outcome == ApiOutcome.Refused;
        // The card keeps one calm line; the status bar carries the detail (an outage names the server and the cause).
        HoldBuildNote = refused || r.Http == 200 ? r.Message : HoldSummaryView.BuildFarmFailed;
        HoldBuildNoteBad = !refused;
        SetStatus(refused || r.Http == 200 || r.Message == HoldSummaryView.BuildFarmFailed ? r.Message : "Could not build a farm: " + r.Message,
            refused ? Tone.Neutral : Tone.Bad);
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>Load roster: one read-only GET /guild with the login token. Only a dated server reply moves the Guild
    /// roster list (a roster, not in a guild, or a server without the route → "not available yet"); outages and a 503
    /// keep the last confirmed list. It never touches the Guild sign-in check, so Check sign-in stays a single GET /me.</summary>
    public async Task<ApiResult> RefreshRoster()
    {
        if (Busy) return null;
        RosterRefreshing = true;
        SetBusy(true);
        SetStatus($"Loading the guild roster from {ServerTarget()}…");
        var r = await App.Api.Roster();
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        RosterRefreshing = false;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        bool applied = Roster.Apply(r, App.Session.AccountId);
        if (r.IsOk && !applied)
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm a guild roster.");
        LastRosterRead = r;
        string retained = Roster.HasView ? "\nShowing the last confirmed roster." : "";
        if (applied)
        {
            Confirmed("GET /guild", Roster.ConfirmedAtMs);
            SetStatus($"Guild roster: {Roster.Line} · {ServerTag()}", Roster.InGuild ? Tone.Good : Tone.Neutral);
        }
        else SetStatus("Guild roster unavailable: " + r.Message + retained, Tone.Bad);
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>Refreshes the Settings account summary through GET /me with the login token.</summary>
    public Task<ApiResult> RefreshSettings() =>
        CheckAccount(Settings, on => SettingsRefreshing = on, r => LastSettingsRead = r);

    /// <summary>One read-only GET /me with the login token. The panel's view changes only on a complete reply for this
    /// account; refusals and outages keep the last confirmed time and say why. A 401 returns to sign-in.</summary>
    private async Task<ApiResult> CheckAccount(IAccountCheck view, Action<bool> refreshing, Action<ApiResult> remember)
    {
        if (Busy) return null;
        bool profile = view == Character;
        refreshing(true);
        SetBusy(true);
        SetStatus(profile ? $"Checking your profile with {ServerTarget()}…" : $"Checking sign-in with {ServerTarget()}…");
        var r = await App.Api.Me(App.Api.Token);
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        refreshing(false);
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        if (r.IsOk && !view.Apply(r, App.Session.AccountId))
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm this account.");
        remember(r);
        string retained = !view.HasView ? "" : profile ? "\nShowing the last confirmed profile."
            : "\nShowing the last confirmed sign-in time.";
        switch (r.Outcome)
        {
            case ApiOutcome.Ok:
                Confirmed("GET /me", view.ConfirmedAtMs);
                SetStatus($"{(profile ? "Profile" : "Sign-in")} confirmed at {ShellTheme.Clock(view.ConfirmedAtMs)} · {ServerTag()}", Tone.Good);
                break;
            case ApiOutcome.Refused:
                SetStatus("Refused: " + r.Message + retained, Tone.Bad);
                break;
            default:
                SetStatus("Server unavailable: " + r.Message + retained, Tone.Bad);
                break;
        }
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    private async Task<ApiResult> Run(string path, JsonObject extra, string pending)
    {
        if (Busy) return null;
        SetBusy(true);
        SetStatus(pending);
        var r = await App.Api.Call(path, extra);
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        SetBusy(false);
        if (r.Outcome == ApiOutcome.SignIn)
        {
            App.SignOut(r.Message);
            return r;
        }
        if (r.IsOk && !View.Apply(r, path, ShellApi.Str(extra, "tech")))
            r = new ApiResult(ApiOutcome.Unavailable, r.Http, null, "The server reply did not confirm the requested update.");
        string retained = View.HasView ? "\nShowing the last confirmed view." : "";
        switch (r.Outcome)
        {
            case ApiOutcome.Ok:
                LastResearchRead = null;
                UpdateStores();
                Confirmed("POST " + path, View.ConfirmedAtMs);
                SetStatus(r.Message.Length > 0 ? r.Message : $"Synced with {ServerTarget()} at {ShellTheme.Clock(View.ConfirmedAtMs)}", Tone.Good);
                break;
            case ApiOutcome.Refused:
                SetStatus("Refused: " + r.Message + retained, Tone.Bad);
                break;
            default:
                SetStatus("Server unavailable: " + r.Message + retained, Tone.Bad);
                break;
        }
        foreach (var p in _panels.Values) p.OnViewChanged();
        return r;
    }

    /// <summary>Moves the multiplayer status line. Call only after a reply passed its view's confirmation check.</summary>
    private void Confirmed(string route, long serverMs)
    {
        if (Link.Confirm(App.Api.BaseUrl, route, serverMs)) UpdateServerBadge();
    }

    private void UpdateServerBadge()
    {
        if (_serverBadge == null) return;
        string url = App.Session.BaseUrl;
        // Names the server only ("Live (Oracle)", "Local", "Custom"): the raw address stays in Settings → Developer info.
        _serverBadge.TooltipText = $"{Link.Tooltip(url, address: false)}\nSwitch servers in Settings (gear icon).";
    }

    private void SetBusy(bool busy)
    {
        Busy = busy;
        _refresh.Disabled = busy;
        if (busy) Current?.OnViewChanged();
    }

    private void UpdateStores()
    {
        foreach (var store in ServerView.StoreNames)
            _storeLabels[store].Text = View.Stores == null ? "—" : $"{View.Have(store):N0}";
        _storeChipRow.TooltipText = !View.HasView ? "Waiting for a confirmed server view." : View.Stores == null
            ? "The server has no store copy for this account yet."
            : $"Last confirmed by the server at {ShellTheme.Clock(View.ConfirmedAtMs)}";
    }
}
