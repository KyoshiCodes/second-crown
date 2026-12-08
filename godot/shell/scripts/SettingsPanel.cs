using Godot;

namespace SecondCrownShell;

/// <summary>
/// Settings (sidebar, or the gear in the top bar): an account summary (name, Discord status, server address, last
/// confirmed sign-in) with Check sign-in and Sign out; a Server card with Local / Live / Custom; and the Day / Snowy
/// night style. The summary comes from <see cref="SettingsView"/>: seeded from the sign-in reply and replaced only by a
/// confirmed read-only <c>GET /me</c> with the login token. Sign out asks before forgetting the token. Picking another
/// server only previews it: "Switch and sign in" then signs out here and opens sign-in on the new server
/// (<see cref="ShellApp.SwitchServer"/>), because a login token belongs to one server. Opening Settings sends nothing.
/// The Style card marks the local selection on its button. Its account status displays only
/// <see cref="SettingsView.ConfirmedAtMs"/>. Pending and failed reads are explained separately.
/// A Player controls card holds Volume (0–100: the ambient loop and button clicks; 0 is silent), Language (English plus "(soon)" placeholders;
/// the shell stays in English) and Window mode (Windowed / Fullscreen / Borderless, applied at once). All three are
/// saved on this device (<see cref="PlayerOptions"/>). There is no weather control: weather is system-driven.
/// A Clock card picks the top-bar clock's time zone (saved on this device, default EST; server time stays EST).
/// The raw server address appears only in the account grid's "Address (developer info)" row.
/// Below them, a fixed Multiplayer readiness checklist (<see cref="MultiplayerReadiness"/>) that never reads a reply.
/// </summary>
public partial class SettingsPanel : ShellPanel
{
    private Button _day, _night, _refresh, _styleRefresh, _pickLocal, _pickLive, _pickCustom, _switch;
    private Label _name, _kind, _discord, _serverKind, _server, _confirmed, _readStatus, _styleConfirmed, _styleStatus;
    private Label _serverNow, _switchNote, _serverError, _styleNote;
    private Tween _styleNoteFade;
    private ShellMode? _styleNoteMode;
    private LineEdit _customUrl;
    private OptionButton _zone;
    private Label _zoneNote;
    private HSlider _volume;
    private Label _volumeValue, _volumeNote, _languageNote, _windowNote;
    private OptionButton _language, _window;
    private Control _customRow, _switchRow;
    private PanelContainer _serverErrorBox;

    /// <summary>The server choice previewed in the Server card: null = the signed-in server, else Local / Live / Custom.</summary>
    public string PendingKind { get; private set; }

    public override string Title => "Settings";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "SettingsScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        var (accountCard, account) = Card("Account");
        accountCard.Name = "SettingsAccount";
        accountCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(accountCard);
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 6);
        Label Field(string caption, string name, string variation = null)
        {
            var c = ShellTheme.Text(caption, "Dim");
            c.CustomMinimumSize = new Vector2(150f, 0f);
            grid.AddChild(c);
            var v = ShellTheme.Text("", variation);
            v.Name = name;
            v.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            v.ClipText = true;
            v.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            v.MouseFilter = MouseFilterEnum.Pass;
            grid.AddChild(v);
            return v;
        }
        _name = Field("Name", "SettingsName", "Subheading");
        _kind = Field("Type and ID", "SettingsKind");
        _discord = Field("Discord", "SettingsDiscord");
        _serverKind = Field("Connection", "SettingsServerKind");
        _server = Field("Address (developer info)", "SettingsServer", "Dim");
        _confirmed = Field("Last account confirmation", "SettingsConfirmed");
        account.AddChild(grid);

        var foot = ShellTheme.RowBox(10);
        var note = ShellTheme.Text("Sign out to use another account. Your server choice stays saved.", "Dim", wrap: true);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshSettings(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "SettingsRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        var logout = ShellTheme.Btn("Sign out", null, "Danger", "Review the sign-out confirmation");
        logout.Name = "SettingsLogout";
        logout.CustomMinimumSize = new Vector2(110f, 36f);
        logout.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        logout.Pressed += () => Shell.AskLogout(logout);
        foot.AddChild(logout);
        account.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "SettingsReadStatus";
        account.AddChild(_readStatus);

        var (styleCard, style) = Card("Style");
        styleCard.Name = "SettingsStyle";
        styleCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(styleCard);
        var row = ShellTheme.RowBox(8);
        var group = new ButtonGroup();
        _day = ShellTheme.Btn("Day", () => Shell.App.SetMode(ShellMode.Day), "StyleChoice", "Warm dusk-brown panels");
        _night = ShellTheme.Btn("Snowy night", () => Shell.App.SetMode(ShellMode.Night), "StyleChoice", "Night-slate panels with falling snow");
        _day.Name = "StyleDay";
        _night.Name = "StyleNight";
        foreach (var b in new[] { _day, _night })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.CustomMinimumSize = new Vector2(190f, 38f);
            row.AddChild(b);
        }
        style.AddChild(row);
        try
        {
            _styleNote = ShellTheme.Text("", "Subheading", wrap: true);
            _styleNote.Name = "StyleCurrentNote";
            style.AddChild(_styleNote);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the current style note ({ex.Message}).");
            _styleNote = null;
        }
        style.AddChild(ShellTheme.Text("Your style is saved on this device.", "Dim", wrap: true));

        var statusPanel = new PanelContainer { Name = "StyleStatusPanel", ThemeTypeVariation = "Row" };
        style.AddChild(statusPanel);
        var status = ShellTheme.RowBox(10);
        statusPanel.AddChild(status);
        _styleConfirmed = ShellTheme.Text("", wrap: true);
        _styleConfirmed.Name = "StyleConfirmed";
        _styleConfirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _styleConfirmed.VerticalAlignment = VerticalAlignment.Center;
        status.AddChild(_styleConfirmed);
        _styleRefresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshSettings(),
            tooltip: "Verify this account with the server");
        _styleRefresh.Name = "StyleRefresh";
        _styleRefresh.CustomMinimumSize = new Vector2(138f, 36f);
        _styleRefresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        status.AddChild(_styleRefresh);
        _styleStatus = ShellTheme.Text("", "Bad", wrap: true);
        _styleStatus.Name = "StyleReadStatus";
        style.AddChild(_styleStatus);

        BuildControls(page);
        BuildClock(page);
        BuildServer(page);
        BuildReadiness(page);
    }

    /// <summary>The Player controls card: volume, language and window mode. Saved on this device; sends nothing.
    /// Volume sets the sound at once; language is a foundation (no translations yet); window mode switches the window at once.</summary>
    private void BuildControls(Container page)
    {
        var (card, body) = Card("Player controls");
        card.Name = "SettingsControls";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(card);
        HBoxContainer Row(string caption)
        {
            var row = ShellTheme.RowBox(10);
            var c = ShellTheme.Text(caption, "Dim");
            c.CustomMinimumSize = new Vector2(150f, 0f);
            c.VerticalAlignment = VerticalAlignment.Center;
            row.AddChild(c);
            body.AddChild(row);
            return row;
        }

        var volumeRow = Row("Volume");
        _volume = new HSlider
        {
            Name = "SettingsVolume",
            MinValue = 0,
            MaxValue = 100,
            Step = 1,
            CustomMinimumSize = new Vector2(300f, 36f),
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            FocusMode = FocusModeEnum.All,
            TooltipText = "Master volume for the ambient sound and button clicks. 0 is silent.",
        };
        _volume.ValueChanged += v =>
        {
            Shell.App.SetVolume((int)Mathf.Round(v));
            UpdateControlsCard();
        };
        volumeRow.AddChild(_volume);
        _volumeValue = ShellTheme.Text("", "Subheading");
        _volumeValue.Name = "SettingsVolumeValue";
        _volumeValue.CustomMinimumSize = new Vector2(56f, 0f);
        _volumeValue.VerticalAlignment = VerticalAlignment.Center;
        _volumeValue.MouseFilter = MouseFilterEnum.Pass;
        volumeRow.AddChild(_volumeValue);

        var languageRow = Row("Language");
        _language = new OptionButton
        {
            Name = "SettingsLanguage",
            CustomMinimumSize = new Vector2(300f, 36f),
            TooltipText = "The shell's language. Only English is ready; the others are coming.",
        };
        foreach (var l in PlayerOptions.Languages) _language.AddItem(l.Name);
        _language.ItemSelected += i =>
        {
            if (i >= 0 && i < PlayerOptions.Languages.Length) Shell.App.SetLanguage(PlayerOptions.Languages[i].Id);
            UpdateControlsCard();
        };
        languageRow.AddChild(_language);

        var windowRow = Row("Window mode");
        _window = new OptionButton
        {
            Name = "SettingsWindowMode",
            CustomMinimumSize = new Vector2(300f, 36f),
            TooltipText = "Windowed, Fullscreen, or Borderless. Changes at once.",
        };
        foreach (var w in PlayerOptions.WindowModes) _window.AddItem(w.Name);
        _window.ItemSelected += i =>
        {
            if (i >= 0 && i < PlayerOptions.WindowModes.Length) Shell.App.SetWindowMode(PlayerOptions.WindowModes[i].Id);
            UpdateControlsCard();
        };
        windowRow.AddChild(_window);

        _volumeNote = ShellTheme.Text("", "Warn", wrap: true);
        _volumeNote.Name = "SettingsVolumeNote";
        _volumeNote.Visible = false;
        body.AddChild(_volumeNote);
        _languageNote = ShellTheme.Text("", "Dim", wrap: true);
        _languageNote.Name = "SettingsLanguageNote";
        body.AddChild(_languageNote);
        _windowNote = ShellTheme.Text("", "Dim", wrap: true);
        _windowNote.Name = "SettingsWindowNote";
        body.AddChild(_windowNote);
    }

    private void UpdateControlsCard()
    {
        if (_volume == null) return;
        var s = Shell.App.Session;
        _volume.SetValueNoSignal(s.Volume);
        _volumeValue.Text = PlayerOptions.VolumeText(s.Volume);
        _volumeValue.TooltipText = $"Volume {_volumeValue.Text}";
        bool audioMissing = Shell.App.Audio == null || Shell.App.Audio.Unavailable;
        _volumeNote.Visible = audioMissing;
        _volumeNote.Text = audioMissing
            ? (Shell.App.Audio?.StatusNote is { Length: > 0 } note ? note : ShellAudio.MissingNote)
            : "";
        _language.Select(PlayerOptions.LanguageIndex(s.Language));
        var language = PlayerOptions.GetLanguage(s.Language);
        if (s.LanguageFallback)
        {
            _languageNote.ThemeTypeVariation = "Warn";
            _languageNote.Text = "Your saved language wasn't recognized, so the shell fell back to English. Pick a language above to save a new one.";
        }
        else
        {
            _languageNote.ThemeTypeVariation = "Dim";
            _languageNote.Text = language.Ready
                ? "Volume and language are saved on this device. Volume sets the ambient sound and button clicks; translations are not wired yet."
                : $"{language.Name.Replace(" (soon)", "")} is saved for later. The shell stays in English until translations arrive.";
        }
        int window = PlayerOptions.WindowIndex(s.WindowMode);
        _window.Select(window);
        _window.TooltipText = PlayerOptions.WindowModes[window].Tooltip;
        if (s.WindowModeFallback)
        {
            _windowNote.ThemeTypeVariation = "Warn";
            _windowNote.Text = "Your saved window mode wasn't recognized, so the shell fell back to Windowed. Pick a window mode above to save a new one.";
        }
        else
        {
            _windowNote.ThemeTypeVariation = "Dim";
            _windowNote.Text = $"Window mode: {PlayerOptions.WindowModes[window].Name}. Saved on this device and used the next time you start.";
        }
    }

    /// <summary>The Clock card: which time zone the top-bar clock shows. Display only: saved on this device, sends
    /// nothing. Server time (resets, events) is always EST and shows when hovering the clock.</summary>
    private void BuildClock(Container page)
    {
        var (card, body) = Card("Clock");
        card.Name = "SettingsClock";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(card);
        var row = ShellTheme.RowBox(10);
        var caption = ShellTheme.Text("Time zone", "Dim");
        caption.CustomMinimumSize = new Vector2(150f, 0f);
        caption.VerticalAlignment = VerticalAlignment.Center;
        row.AddChild(caption);
        _zone = new OptionButton
        {
            Name = "SettingsTimeZone",
            CustomMinimumSize = new Vector2(300f, 36f),
            TooltipText = "The time zone the top-bar clock shows. Server time stays EST.",
        };
        foreach (var z in ClockZones.All) _zone.AddItem(z.Name);
        _zone.ItemSelected += i =>
        {
            if (i >= 0 && i < ClockZones.All.Length) Shell.App.SetTimeZone(ClockZones.All[i].Id);
            UpdateClockCard();
        };
        row.AddChild(_zone);
        body.AddChild(row);
        _zoneNote = ShellTheme.Text("", "Dim", wrap: true);
        _zoneNote.Name = "SettingsTimeZoneNote";
        body.AddChild(_zoneNote);
    }

    private void UpdateClockCard()
    {
        if (_zone == null) return;
        var zone = ClockZones.Get(Shell.App.Session.TimeZone);
        _zone.Select(ClockZones.IndexOf(zone.Id));
        if (Shell.App.Session.TimeZoneFallback)
        {
            _zoneNote.ThemeTypeVariation = "Warn";
            _zoneNote.Text = "Your saved time zone wasn't recognized, so the clock fell back to EST (UTC−5). Pick a time zone above to save a new one.";
        }
        else
        {
            _zoneNote.ThemeTypeVariation = "Dim";
            _zoneNote.Text = $"The top bar shows {zone.Name}. Server time is always EST (UTC−5): hover the clock to see it. " +
                "Your choice is saved on this device.";
        }
    }

    /// <summary>The Server card: where this client points, and Local / Live / Custom to switch. Picking only previews;
    /// "Switch and sign in" is the one action that changes anything, and it sends no request itself.</summary>
    private void BuildServer(Container page)
    {
        var (card, body) = Card("Server");
        card.Name = "SettingsServerCard";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(card);
        _serverNow = ShellTheme.Text("", "Subheading", wrap: true);
        _serverNow.Name = "SettingsServerNow";
        body.AddChild(_serverNow);

        var row = ShellTheme.RowBox(8);
        var group = new ButtonGroup { AllowUnpress = false };
        Button Option(string name, string text, string kind, string tooltip)
        {
            var b = ShellTheme.Btn(text, () => PickServer(kind), "StyleChoice", tooltip);
            b.Name = name;
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.CustomMinimumSize = new Vector2(150f, 38f);
            row.AddChild(b);
            return b;
        }
        _pickLocal = Option("SettingsServerLocal", "Local", "Local", $"A test server on this PC ({ShellServer.LocalUrl})");
        _pickLive = Option("SettingsServerLive", "Live", "Live", "Live (Oracle): the shared playtest server");
        _pickCustom = Option("SettingsServerCustom", "Custom", "Custom", "Type another server address");
        body.AddChild(row);

        var customRow = ShellTheme.RowBox(6);
        customRow.Name = "SettingsServerCustomRow";
        _customRow = customRow;
        _customUrl = new LineEdit
        {
            Name = "SettingsServerCustomUrl",
            PlaceholderText = "http://your-server:8787",
            CaretBlink = true,
            SelectAllOnFocus = true,
            CustomMinimumSize = new Vector2(0f, 36f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = "The Second Crown server address. Leave /api off.",
        };
        _customUrl.TextChanged += _ => UpdateServerCard();
        customRow.AddChild(_customUrl);
        body.AddChild(customRow);
        _serverErrorBox = new PanelContainer { Name = "SettingsServerErrorBox", ThemeTypeVariation = "ErrorBox", Visible = false };
        _serverError = ShellTheme.Text("", null, wrap: true);
        _serverError.Name = "SettingsServerError";
        _serverErrorBox.AddChild(_serverError);
        body.AddChild(_serverErrorBox);

        var switchPanel = new PanelContainer { Name = "SettingsServerSwitchRow", ThemeTypeVariation = "Row" };
        _switchRow = switchPanel;
        body.AddChild(switchPanel);
        var switchRow = ShellTheme.RowBox(10);
        switchPanel.AddChild(switchRow);
        _switchNote = ShellTheme.Text("", null, wrap: true);
        _switchNote.Name = "SettingsServerSwitchNote";
        _switchNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _switchNote.VerticalAlignment = VerticalAlignment.Center;
        switchRow.AddChild(_switchNote);
        _switch = ShellTheme.Btn("Switch and sign in", () => SwitchServer(), "Primary",
            "Signs out here, saves the new server and opens sign-in for it");
        _switch.Name = "SettingsServerSwitch";
        _switch.CustomMinimumSize = new Vector2(160f, 36f);
        _switch.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        switchRow.AddChild(_switch);
        var cancel = ShellTheme.Btn("Cancel", () => PickServer(null), tooltip: "Stay on the current server");
        cancel.Name = "SettingsServerCancel";
        cancel.CustomMinimumSize = new Vector2(90f, 36f);
        cancel.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        switchRow.AddChild(cancel);
    }

    /// <summary>Previews a server choice (null = back to the signed-in server). Sends nothing.</summary>
    public void PickServer(string kind)
    {
        string current = ServerLink.Kind(Shell.App.Session.BaseUrl);
        PendingKind = kind == null || (kind == current && kind != "Custom") ? null : kind;
        if (PendingKind == "Custom")
            _customUrl.Text = current == "Custom" ? Shell.App.Session.BaseUrl : "";
        UpdateServerCard();
        if (PendingKind == "Custom") _customUrl.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>The address the previewed choice stands for, or null when nothing usable is picked.</summary>
    public string PendingUrl => PendingKind switch
    {
        "Local" => ShellServer.LocalUrl,
        "Live" => ShellServer.LiveUrl,
        "Custom" when ShellApi.IsValidBase(ShellServer.Expand(_customUrl.Text)) => ShellServer.Expand(_customUrl.Text),
        _ => null,
    };

    private void SwitchServer()
    {
        string url = PendingUrl;
        if (url == null || Shell.Busy) return;
        Shell.App.SwitchServer(url);
    }

    private void UpdateServerCard()
    {
        var s = Shell.App.Session;
        string current = ServerLink.Kind(s.BaseUrl);
        string shown = PendingKind ?? current;
        _pickLocal.SetPressedNoSignal(shown == "Local");
        _pickLive.SetPressedNoSignal(shown == "Live");
        _pickCustom.SetPressedNoSignal(shown == "Custom");
        _serverNow.Text = $"Connected to {ShellServer.Label(s.BaseUrl)}";
        _serverNow.TooltipText = ServerLink.Meaning(s.BaseUrl);
        _customRow.Visible = PendingKind == "Custom";

        string url = PendingUrl;
        bool same = url != null && url == ShellApi.Normalize(s.BaseUrl);
        _serverError.Text = PendingKind == "Custom" && url == null && (_customUrl.Text ?? "").Trim().Length > 0
            ? ShellErrors.BadAddress
            : "";
        bool hasError = _serverError.Text.Length > 0;
        _serverError.Visible = hasError;
        _serverErrorBox.Visible = hasError;
        _switchRow.Visible = PendingKind != null;
        _switch.Disabled = url == null || same || Shell.Busy;
        _switchNote.Text = PendingKind == null ? ""
            : url == null ? (_serverError.Visible ? "Fix the server address above to enable switching." : "Type the server address you want to use.")
            : same ? "This is the server you are signed in to."
            : $"Switching to {ShellServer.ShortName(url)} signs you out here. Your account and progress stay on {ShellServer.ShortName(s.BaseUrl)}.";
    }

    /// <summary>
    /// The fixed Multiplayer readiness card (<see cref="MultiplayerReadiness"/>): one row per piece, marked Ready or
    /// Needs server change. Built once from constants; it never reads <see cref="Shell"/> state or a server reply.
    /// </summary>
    private static void BuildReadiness(Container page)
    {
        var (card, body) = Card("Multiplayer readiness");
        card.Name = "MultiplayerReadiness";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(card);
        var note = ShellTheme.Text(MultiplayerReadiness.Note, "Dim", wrap: true);
        note.Name = "ReadinessNote";
        body.AddChild(note);

        var inset = new PanelContainer { Name = "ReadinessInset", ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Pass };
        body.AddChild(inset);
        var list = ShellTheme.Column(6);
        list.MouseFilter = MouseFilterEnum.Ignore;
        inset.AddChild(list);
        foreach (var item in MultiplayerReadiness.Items)
        {
            var row = ShellTheme.RowBox(10);
            row.Name = "Readiness_" + item.Id;
            row.MouseFilter = MouseFilterEnum.Pass;
            row.TooltipText = $"{item.Title}: {item.Status}.\n{item.Detail}";
            var dot = ShellTheme.Swatch(item.Ready ? ShellTheme.Good : ShellTheme.Warn, 8f);
            dot.Name = "ReadinessDot_" + item.Id;
            dot.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            dot.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(dot);
            var title = ShellTheme.Text(item.Title, null, wrap: true);
            title.Name = "ReadinessTitle_" + item.Id;
            title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            title.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(title);
            var status = ShellTheme.Text(item.Status, item.Ready ? "Good" : "Warn");
            status.Name = "ReadinessStatus_" + item.Id;
            status.HorizontalAlignment = HorizontalAlignment.Right;
            status.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(status);
            list.AddChild(row);
        }

        var summary = ShellTheme.Text(MultiplayerReadiness.Summary, "Dim", wrap: true);
        summary.Name = "ReadinessSummary";
        summary.TooltipText = "The server changes still needed are listed in godot/shell/README.md (Next server changes for multiplayer).";
        summary.MouseFilter = MouseFilterEnum.Pass;
        body.AddChild(summary);
    }

    public override void OnShown()
    {
        Shell.SetPrimary(null, null);
        OnModeChanged();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Settings;
        var s = Shell.App.Session;
        _refresh.Disabled = Shell.Busy;
        _styleRefresh.Disabled = Shell.Busy;
        _name.Text = DisplayName(v.HasView ? v.AccountName : s.Name);
        string kind = v.Kind.Length > 0 ? v.Kind : s.Kind;
        _kind.Text = $"{(kind.Length > 0 ? Capitalize(kind) : "Account")} · {s.AccountId}";
        _discord.Text = DiscordStatus(kind);
        _discord.ThemeTypeVariation = kind == "discord" ? "Good" : "";
        _serverKind.Text = ShellServer.Label(s.BaseUrl);
        _server.Text = s.BaseUrl;
        _confirmed.Text = !v.HasView ? "—"
            : $"{ShellTheme.Clock(v.ConfirmedAtMs)} · {(v.FromSignIn ? "at sign-in" : "after account check")}";
        foreach (var l in new[] { _name, _kind, _discord, _server, _confirmed }) l.TooltipText = l.Text;
        UpdateServerCard();
        _serverKind.TooltipText = ServerLink.Meaning(s.BaseUrl);
        _server.TooltipText = $"Developer info: the address this client sends requests to.\n{s.BaseUrl}\n{ShellServer.Transport(s.BaseUrl)}";
        UpdateClockCard();
        UpdateControlsCard();
        var last = Shell.LastSettingsRead;
        _readStatus.ThemeTypeVariation = Shell.SettingsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SettingsRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
        _styleConfirmed.Text = v.HasView
            ? $"Account confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Account confirmation unavailable";
        _styleStatus.ThemeTypeVariation = _readStatus.ThemeTypeVariation;
        _styleStatus.Text = Shell.SettingsRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? (v.HasView ? "Check failed. Showing the last confirmed time." : "Check failed. See the Account card for details.")
            : "";
        _styleStatus.Visible = _styleStatus.Text.Length > 0;
    }

    /// <summary>The Discord row: signed in with Discord, or how to switch to it. Comes from the confirmed account kind.</summary>
    public static string DiscordStatus(string kind) => kind == "discord"
        ? "Signed in with Discord"
        : "Not signed in with Discord · sign out, then choose Sign in with Discord";

    private static string DisplayName(string name) => string.IsNullOrWhiteSpace(name) ? "Guest" : name.Trim();

    private static string Capitalize(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    public void OnModeChanged()
    {
        bool night = Shell.App.Mode == ShellMode.Night;
        _day.SetPressedNoSignal(!night);
        _night.SetPressedNoSignal(night);
        _day.Text = night ? "Day" : "Day · active";
        _night.Text = night ? "Snowy night · active" : "Snowy night";
        _day.TooltipText = night ? "Switch to the Day style" : "Day is the active style";
        _night.TooltipText = night ? "Snowy night is the active style" : "Switch to the Snowy night style";
        SetStyleNote(Shell.App.Mode);
    }

    /// <summary>The shell style's plain name.</summary>
    public static string StyleName(ShellMode mode) => mode == ShellMode.Night ? "Snowy night" : "Day";

    /// <summary>The calm note under the Day / Snowy night buttons that names the current style.</summary>
    public static string CurrentStyleNote(ShellMode mode) => mode == ShellMode.Night
        ? "Current style: Snowy night — night-slate panels with falling snow."
        : "Current style: Day — warm dusk-brown panels.";

    /// <summary>Tooltip for the top-bar style toggle: names the current style and the one a click switches to.</summary>
    public static string StyleToggleTooltip(ShellMode mode) =>
        $"Current style: {StyleName(mode)}. Click to switch to {StyleName(mode == ShellMode.Night ? ShellMode.Day : ShellMode.Night)}.";

    internal void SetStyleNoteForCheck(Label label) => _styleNote = label;

    /// <summary>Names the current style. When the style actually changes, the note fades softly back in (0.45 s);
    /// display only. A missing or freed label is skipped so the Style card keeps working.</summary>
    private void SetStyleNote(ShellMode mode)
    {
        if (_styleNote == null || !IsInstanceValid(_styleNote)) return;
        try
        {
            bool changed = _styleNoteMode.HasValue && _styleNoteMode.Value != mode;
            _styleNoteMode = mode;
            _styleNote.Text = CurrentStyleNote(mode);
            _styleNote.TooltipText = "Pick Day or Snowy night above. Saved on this device; nothing is sent.";
            _styleNoteFade?.Kill();
            _styleNoteFade = null;
            if (changed && _styleNote.IsInsideTree())
            {
                _styleNote.Modulate = new Color(1f, 1f, 1f, 0.35f);
                _styleNoteFade = _styleNote.CreateTween();
                _styleNoteFade.TweenProperty(_styleNote, "modulate:a", 1f, 0.45f);
            }
            else _styleNote.Modulate = Colors.White;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not update the current style note ({ex.Message}).");
        }
    }
}
