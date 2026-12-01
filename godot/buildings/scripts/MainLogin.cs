using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Prototype login, Discord link and the locked staff tools (partial <see cref="Main"/>). Nothing is sent anywhere.
///
/// Login: the first time the board opens (and after Sign out) a Sign in panel covers it. It asks for a display name and
/// offers Link Discord; Enter or "Enter the hold" signs in. The board takes no keys or clicks while the panel is up.
/// The profile (name, colour, Discord placeholder, signed-in flag) lives in user://player.json (<see cref="PlayerIdentity"/>).
///
/// Staff: the World, Board, Units, Life, Tools and Server tabs, the store cheat rows and the testing shortcuts
/// (time, weather, wear, fire, omen, skirmish, stores ±25, F5–F10 …, see <see cref="IsStaffKey"/>) exist only for staff.
/// A normal player sees Build · Stores (building actions) · You, and the staff keys do nothing. Staff status comes from
/// <see cref="ResolveStaff"/>: the Oracle server's answer when there is one (never, today), else the local testing
/// switches after sign-in: "staff": true in player.json or the `-- --as-staff` launch flag.
/// Board batch checks other than `-- --login` run as staff without signing in.
///
/// Server hooks: <see cref="_oracle"/> (<see cref="IOracleServer"/>, offline today) is asked for shared time, Discord
/// verification, staff status, and is handed presence. `-- --login` checks all of this.
/// </summary>
public partial class Main
{
    private readonly IOracleServer _oracle = new OfflineOracle();
    private bool _staff;
    private bool _forceStaff;
    private bool _staffBatch;
    private bool _previewPlayer;
    private ColorRect _loginOverlay;
    private LineEdit _loginName;
    private Label _loginDiscord, _loginDiscordNote, _loginError, _loginStaffNote;
    private Button _loginLink;
    private Label _youDiscord;
    private Button _youLink;
    private readonly List<Control> _storeCheatRows = new();
    private int _staffKeysBlocked;                  // staff shortcuts ignored for a normal player (checked by -- --login)

    /// <summary>True while the Sign in panel covers the board.</summary>
    private bool LoginOpen => _loginOverlay?.Visible == true;

    /// <summary>
    /// The testing shortcuts. Camera, selection, placement, training, building actions (5 / 6), H, F1 and F2 stay
    /// with every player.
    /// </summary>
    private static bool IsStaffKey(Key k) => k is Key.N or Key.T or Key.Y or Key.L or Key.W or Key.Key1 or Key.Key2
        or Key.Key3 or Key.G or Key.M or Key.R or Key.C or Key.U or Key.K or Key.F or Key.O or Key.Space or Key.X
        or Key.B or Key.J or Key.Equal or Key.Plus or Key.KpAdd or Key.Minus or Key.KpSubtract
        or Key.F5 or Key.F6 or Key.F7 or Key.F8 or Key.F9 or Key.F10;

    /// <summary>After the UI is built: decide staff access and show the Sign in panel if needed.</summary>
    private void InitLogin()
    {
        var args = OS.GetCmdlineUserArgs();
        bool batch = MainMenu.IsBoardBatch(args);
        _forceStaff = args.Contains("--as-staff");
        _staffBatch = batch && !args.Contains("--login");
        _staff = ResolveStaff();
        ApplyStaff();
        if (_staffBatch && _staff) _hud.ShowTab(0);
        if (batch) return;
        if (!_player.SignedIn) ShowLogin();
        else
        {
            StartPlayerClock();
            _hud.Toast($"Signed in as {_player.Name}", _staff ? "Staff tools unlocked" : _player.DiscordLabel, true);
        }
    }

    /// <summary>
    /// Staff access. SERVER HOOK: the Oracle server will own this answer (staff list keyed by verified Discord id).
    /// Until it answers, the local testing switches unlock staff after sign-in.
    /// </summary>
    private bool ResolveStaff()
    {
        if (_previewPlayer || (!_player.SignedIn && !_staffBatch)) return false;
        return _oracle.CheckStaff(_player) ?? (_forceStaff || _staffBatch || _player.DevStaff);
    }

    /// <summary>Shows or hides everything staff-only and refreshes the chip.</summary>
    private void ApplyStaff()
    {
        _hud.SetStaff(_staff);
        foreach (var row in _storeCheatRows) row.Visible = _staff;
        RefreshAccountUi();
        RefreshPanels();
    }

    /// <summary>For a normal player the day cycle runs on its own (a stand-in for server time); staff keep control.</summary>
    private void StartPlayerClock()
    {
        if (!_staff && !_sky.Playing) _sky.TogglePlay();
    }

    // ---------------------------------------------------------------- UI

    /// <summary>The Sign in panel (hidden until <see cref="ShowLogin"/>).</summary>
    private void BuildLoginUi()
    {
        _loginOverlay = new ColorRect
        {
            Name = "LoginOverlay",
            Color = new Color(0.03f, 0.03f, 0.04f, 0.62f),
            MouseFilter = Control.MouseFilterEnum.Stop,
            ZIndex = 20,
            Visible = false,
        };
        _loginOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _hud.Root.AddChild(_loginOverlay);
        var center = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _loginOverlay.AddChild(center);
        var card = new PanelContainer { Name = "LoginCard", MouseFilter = Control.MouseFilterEnum.Stop };
        card.AddThemeStyleboxOverride("panel", UiTheme.ModalCard);
        center.AddChild(card);
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(360f, 0f) };
        col.AddThemeConstantOverride("separation", 8);
        card.AddChild(col);

        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", UiTheme.Gap);
        head.AddChild(UiTheme.Crest());
        head.AddChild(UiTheme.Heading("Sign in", 20));
        col.AddChild(head);
        var intro = UiTheme.Caption("Your display name is saved on this device.", UiTheme.Body);
        intro.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(intro);
        col.AddChild(new HSeparator());

        col.AddChild(UiTheme.Caption("Display name", UiTheme.Body));
        _loginName = new LineEdit
        {
            Name = "LoginName",
            MaxLength = PlayerIdentity.MaxNameLength,
            PlaceholderText = "Your name",
            CaretBlink = true,
            SelectAllOnFocus = true,
            ContextMenuEnabled = false,
            KeepEditingOnTextSubmit = true, // a refused name leaves the box ready for typing
            TooltipText = $"Up to {PlayerIdentity.MaxNameLength} characters. Enter signs in.",
        };
        _loginName.AddThemeFontSizeOverride("font_size", UiTheme.Body + 2);
        _loginName.AddThemeColorOverride("font_color", UiTheme.Text);
        _loginName.AddThemeColorOverride("font_placeholder_color", new Color(UiTheme.Dim, 0.6f));
        _loginName.AddThemeColorOverride("caret_color", UiTheme.Gold);
        _loginName.AddThemeStyleboxOverride("normal", EditBox(new Color(UiTheme.Gold, 0.28f)));
        _loginName.AddThemeStyleboxOverride("focus", EditBox(UiTheme.Gold));
        _loginName.TextSubmitted += _ => SubmitLogin();
        col.AddChild(_loginName);

        var discordRow = GameHud.Row(col);
        _loginDiscord = UiTheme.Caption("", UiTheme.Body);
        _loginDiscord.VerticalAlignment = VerticalAlignment.Center;
        _loginDiscord.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        discordRow.AddChild(_loginDiscord);
        _loginLink = UiTheme.Button(discordRow, "Link Discord", ToggleDiscordLink);
        _loginLink.Name = "LoginLinkDiscord";
        _loginLink.Alignment = HorizontalAlignment.Center;
        _loginLink.CustomMinimumSize = new Vector2(120f, 0f);
        _loginDiscordNote = UiTheme.Caption();
        _loginDiscordNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(_loginDiscordNote);

        _loginServer = UiTheme.Caption();
        _loginServer.Name = "LoginServer";
        _loginServer.ClipText = true;
        _loginServer.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _loginServer.MouseFilter = Control.MouseFilterEnum.Pass;
        col.AddChild(_loginServer);
        var serverHint = UiTheme.Caption("Online guild and raids: You tab ▸ Guest, or paste a game token.");
        serverHint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(serverHint);

        _loginStaffNote = UiTheme.Caption("Staff testing enabled. Tools unlock after sign-in.");
        _loginStaffNote.AddThemeColorOverride("font_color", UiTheme.Gold);
        _loginStaffNote.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        col.AddChild(_loginStaffNote);
        _loginError = UiTheme.Caption();
        _loginError.Name = "LoginError";
        _loginError.AddThemeColorOverride("font_color", GameHud.RefuseColor);
        _loginError.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _loginError.Visible = false;
        col.AddChild(_loginError);

        col.AddChild(new HSeparator());
        var enter = UiTheme.Button(col, "Enter the hold", SubmitLogin, "Enter");
        enter.Name = "LoginSubmit";
        enter.Alignment = HorizontalAlignment.Center;
        enter.CustomMinimumSize = new Vector2(0f, 36f);
        enter.AddThemeFontSizeOverride("font_size", UiTheme.Body + 1);
        UiTheme.AccentButton(enter);
    }

    /// <summary>You tab: Discord status, Link / Unlink and Sign out (one row under the marker line).</summary>
    private void BuildAccountUi()
    {
        _playerTab.AddChild(new HSeparator());
        var row = GameHud.Row(_playerTab);
        _youDiscord = UiTheme.Caption();
        _youDiscord.Name = "YouDiscord";
        _youDiscord.ClipText = true; // the row must not widen the 292 px dock
        _youDiscord.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _youDiscord.VerticalAlignment = VerticalAlignment.Center;
        _youDiscord.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _youDiscord.MouseFilter = Control.MouseFilterEnum.Pass;
        row.AddChild(_youDiscord);
        _youLink = Btn(row, ToggleDiscordLink, "button only", "Link Discord");
        _youLink.Name = "YouLinkDiscord";
        _youLink.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        _youLink.CustomMinimumSize = new Vector2(92f, 0f);
        _youLink.Alignment = HorizontalAlignment.Center;
        var signOut = Btn(row, SignOut, "button only", "Sign out");
        signOut.Name = "SignOut";
        signOut.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        signOut.CustomMinimumSize = new Vector2(72f, 0f);
        signOut.Alignment = HorizontalAlignment.Center;
        signOut.TooltipText = "Sign out · the Sign in panel opens again";
    }

    /// <summary>
    /// Staff ▸ Server, two views so the dock stays clear of the board: Hooks (server hooks and shared-time overrides)
    /// and Guild service (local stub or HTTP adapter, MainGuildServer).
    /// </summary>
    private void BuildServerTab()
    {
        var page = _hud.AddTab("Server", staff: true);
        var views = GameHud.Row(page);
        views.AddThemeConstantOverride("separation", 2);
        var hooks = new VBoxContainer { Name = "ServerHooks" };
        var guild = _serverGuildView = new VBoxContainer { Name = "ServerGuild", Visible = false };
        var group = new ButtonGroup();
        void View(string title, string name, VBoxContainer show)
        {
            var b = UiTheme.Button(views, title, () =>
            {
                hooks.Visible = show == hooks;
                guild.Visible = show == guild;
                RefreshGuildServiceUi();
            }, fill: true);
            b.Name = name;
            b.Alignment = HorizontalAlignment.Center;
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.SetPressedNoSignal(show == hooks);
            b.AddThemeFontSizeOverride("font_size", UiTheme.Small);
            CompactButton(b);
        }
        View(_oracle.Connected ? "Hooks · online" : "Hooks · offline", "ServerHooksView", hooks);
        views.GetChild<Button>(0).TooltipText = _oracle.Connected ? "Oracle server connected" : "Oracle server offline";
        View("Guild service", "ServerGuildView", guild);
        foreach (var v in new[] { hooks, guild })
        {
            v.AddThemeConstantOverride("separation", page.GetThemeConstant("separation"));
            page.AddChild(v);
        }

        var timeRow = GameHud.Row(hooks);
        Btn(timeRow, RequestServerTime, "button only · asks the Oracle server for the hold clock", "Ask server time");
        Btn(timeRow, ApplyTestSnapshot, "button only · applies a made-up server snapshot (next day, noon)", "Test snapshot");
        var localRow = GameHud.Row(hooks);
        Btn(localRow, () => { UseLocalTime(); _hud.Toast("Local time", "The clock follows this board again.", true); },
            "button only · back to the local day cycle", "Use local time");
        Btn(localRow, VerifyDiscordWithServer, "button only · asks the Oracle server to verify the Discord link", "Verify Discord");
        var staffRow = GameHud.Row(hooks);
        Btn(staffRow, RecheckStaff, "button only · asks the Oracle server, else the local staff flag", "Check staff");
        Btn(staffRow, ViewAsPlayer, "button only · hides the staff tools until you sign out and in again", "View as player");
        BuildServerTimeUi(hooks); // MainTime: the real-time clock line and the skip buttons
        BuildGuildServiceRows(guild); // MainGuildServer: local stub or HTTP adapter
    }

    private void RefreshAccountUi()
    {
        RefreshServerAccountUi(); // MainAccount
        var state = _player.Discord;
        string status = _player.DiscordLabel;
        _hud?.SetAccount(status, state, _staff);
        var tint = GameHud.DiscordColor(state);
        string link = state == DiscordLink.None ? "Link Discord" : "Unlink";
        string detail = state switch
        {
            DiscordLink.Verified => "The server verified this Discord link.",
            DiscordLink.Pending => "Placeholder saved locally. Awaiting server verification.",
            _ => "Optional. Linking offline saves a local placeholder.",
        };
        if (_loginDiscord != null)
        {
            _loginDiscord.Text = status;
            _loginDiscord.AddThemeColorOverride("font_color", tint);
            _loginDiscordNote.Text = detail;
            _loginLink.Text = link;
            _loginLink.TooltipText = detail;
            _loginStaffNote.Visible = _player.DevStaff || _forceStaff;
        }
        if (_youDiscord != null)
        {
            _youDiscord.Text = status;
            _youDiscord.AddThemeColorOverride("font_color", tint);
            _youDiscord.TooltipText = detail;
            _youLink.Text = link;
            _youLink.TooltipText = detail;
        }
    }

    // ---------------------------------------------------------------- login flow

    private void ShowLogin()
    {
        if (_placing) StopPlacing();
        if (_training) StopTraining();
        _hud.CloseHelp();
        if (_nameEdit.HasFocus()) _nameEdit.ReleaseFocus();
        _hud.ClearToast();
        _nameEdit.FocusMode = Control.FocusModeEnum.None;
        _loginName.Text = _player.Name;
        _loginError.Visible = false;
        RefreshAccountUi();
        _loginOverlay.Visible = true;
        _loginName.GrabFocus();
        _loginName.Edit();
    }

    /// <summary>Enter / "Enter the hold": keeps the cleaned name, marks the profile signed in, decides staff.</summary>
    private void SubmitLogin()
    {
        string clean = PlayerIdentity.CleanName(_loginName.Text);
        string problem = clean == null ? "Enter a name to sign in."
            : !_player.SignIn(clean) ? "Could not save the profile. Check file access and try again."
            : null;
        if (problem != null)
        {
            _loginError.Text = problem;
            _loginError.Visible = true;
            _loginName.Text = clean ?? "";
            _loginName.GrabFocus();
            _loginName.Edit();
            return;
        }
        _loginName.Unedit();
        _loginName.ReleaseFocus();
        _loginOverlay.Visible = false;
        _nameEdit.FocusMode = Control.FocusModeEnum.All;
        _previewPlayer = false;
        _staff = ResolveStaff();
        ApplyStaff();
        StartPlayerClock();
        _hud.Toast($"Signed in as {_player.Name}", _staff ? "Staff tools unlocked" : _player.DiscordLabel, true);
    }

    private void SignOut()
    {
        if (!_player.SetSignedIn(false))
        {
            _hud.Toast("Not signed out", "Check profile file access and try again.", false);
            return;
        }
        _staff = ResolveStaff();
        ApplyStaff();
        ShowLogin();
    }

    /// <summary>
    /// Link Discord / Unlink. SERVER HOOK: <see cref="IOracleServer.BeginDiscordLink"/> will return a Discord sign-in URL
    /// to open; offline, a placeholder id is stored and the link stays pending until a server verifies it.
    /// </summary>
    private void ToggleDiscordLink()
    {
        if (_player.Discord != DiscordLink.None)
        {
            ReportDiscordChange(_player.UnlinkDiscord(), "Discord unlinked", "");
            return;
        }
        string url = _oracle.BeginDiscordLink(_player);
        if (url != null)
        {
            OS.ShellOpen(url);
            return;
        }
        ReportDiscordChange(_player.LinkDiscordPlaceholder(), "Discord pending", "Placeholder saved on this device.");
    }

    private void ReportDiscordChange(bool saved, string title, string detail)
    {
        const string failure = "Could not save the Discord change. Check file access and try again.";
        if (LoginOpen)
        {
            _loginError.Text = saved ? "" : failure;
            _loginError.Visible = !saved;
        }
        else _hud.Toast(saved ? title : "Discord not changed", saved ? detail : failure, saved ? null : false);
    }

    // ---------------------------------------------------------------- staff ▸ server

    /// <summary>SERVER HOOK: shared time from the Oracle server; offline the clock stays LOCAL.</summary>
    private void RequestServerTime()
    {
        long sent = SystemUnixMs();
        var snapshot = _oracle.RequestSharedTime();
        // A snapshot may also carry the server's real time ("unixMs"): that sets the shared real-time clock.
        if (snapshot != null && snapshot.ContainsKey("unixMs")) ApplyServerClock(snapshot["unixMs"].AsInt64(), sent, SystemUnixMs());
        if (snapshot != null && ApplySharedTime(snapshot)) _hud.Toast("Server time", _clock.Text, true);
        else _hud.Toast("No server time", "The Oracle server is not connected · the clock stays LOCAL.", false);
    }

    private void ApplyTestSnapshot()
    {
        var snapshot = new Godot.Collections.Dictionary { ["version"] = SharedClock.WireVersion, ["day"] = _clock.Day + 1, ["time"] = 1f };
        if (ApplySharedTime(snapshot)) _hud.Toast("Test snapshot applied", $"{_clock.Text} · SERVER", true);
    }

    /// <summary>SERVER HOOK: Discord verification; offline the link stays pending.</summary>
    private void VerifyDiscordWithServer()
    {
        string confirmed = _player.Discord == DiscordLink.None ? null : _oracle.VerifyDiscord(_player);
        if (confirmed != null && _player.SetDiscordFromServer(confirmed, verified: true))
            _hud.Toast("Discord verified", confirmed, true);
        else
            _hud.Toast("Discord not verified", _player.Discord == DiscordLink.None ? "Link Discord first (You tab)." : "No Oracle server yet · the link stays pending.", false);
    }

    private void RecheckStaff()
    {
        bool? server = _oracle.CheckStaff(_player);
        _staff = ResolveStaff();
        ApplyStaff();
        _hud.Toast(_staff ? "Staff confirmed" : "Not staff", server.HasValue ? "Answer from the Oracle server" : "No server yet · local staff flag used", _staff);
    }

    /// <summary>Hides the staff tools for this session (to see what a player sees). Sign out and in to get them back.</summary>
    private void ViewAsPlayer()
    {
        _previewPlayer = true;
        _staff = ResolveStaff();
        ApplyStaff();
        StartPlayerClock();
        _hud.Toast("Viewing as a player", "Staff tools hidden · sign out and in again to restore them.", null);
    }

    // ---------------------------------------------------------------- batch check

    /// <summary>
    /// `-- --login`: the Sign in panel (blocks the board, refuses an empty name, Link Discord placeholder), a normal
    /// player's dock, keys and key list (no staff tools anywhere), staff unlock (Staff tab, staff bar, staff keys, Server
    /// hooks offline), View as player, Sign out, and the version 1 profile upgrade. Saves login_*.png. Needs a window.
    /// </summary>
    private async void BatchLogin()
    {
        string dir = ExportDir();
        _savePath = $"{dir}/board_save_check_{System.Guid.NewGuid():N}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Login check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/login_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key, bool shift = false)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true, ShiftPressed = shift });
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false, ShiftPressed = shift });
        }
        void TypeText(string text)
        {
            foreach (char c in text)
            {
                GetViewport().PushInput(new InputEventKey { Unicode = c, Keycode = Key.None, Pressed = true });
                GetViewport().PushInput(new InputEventKey { Unicode = c, Keycode = Key.None, Pressed = false });
            }
        }
        void Click(Control control)
        {
            var at = control.GetGlobalRect().GetCenter();
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }
        T Find<T>(string name) where T : Node => (T)_hud.Root.FindChild(name, recursive: true, owned: false);
        bool AnyStaffPageVisible() => _hud.CurrentPage != null && _hud.IsStaffPage(_hud.CurrentPage);
        Vector2 Screen(Vector3 point) => _camera.UnprojectPosition(point);
        float h = TileSize * 0.5f;
        Vector2[] Board() => new[]
        {
            Screen(TileCenter(0, 0) + new Vector3(-h, 0f, -h)),
            Screen(TileCenter(0, Cols - 1) + new Vector3(h, 0f, -h)),
            Screen(TileCenter(Rows - 1, Cols - 1) + new Vector3(h, 0f, h)),
            Screen(TileCenter(Rows - 1, 0) + new Vector3(-h, 0f, h)),
        };
        bool Clear(Control control)
        {
            var rect = control.GetGlobalRect();
            return Geometry2D.IntersectPolygons(new[]
            {
                rect.Position, new Vector2(rect.End.X, rect.Position.Y), rect.End, new Vector2(rect.Position.X, rect.End.Y),
            }, Board()).Count == 0;
        }
        bool HudFits()
        {
            var strip = Find<Control>("StatusStrip");
            return _hud.TopInset <= GameHud.StripHeight && GetViewport().GetVisibleRect().Encloses(strip.GetGlobalRect())
                && _hud.Dock.Size.X <= GameHud.DockWidth + 1 && Clear(strip) && Clear(_hud.Dock) && Clear(_hud.Players.Root);
        }

        _sky.JumpTo(DayPhase.Day);
        await Frames(20);

        // ---- first run: signed out, not staff, the panel covers the board
        Check(!_player.SignedIn && !_staff, "a new profile starts signed out and not staff");
        Check(!_hud.Staff && !_hud.StaffButtonVisible && !_hud.StaffTagVisible && !AnyStaffPageVisible(), "no staff tools before sign-in");
        ShowLogin();
        await Frames(3);
        Check(LoginOpen && _loginName.HasFocus() && _loginName.Text == _player.Name, "the Sign in panel opens with the name box focused");
        Check(_loginDiscord.Text == "Discord unlinked" && _loginLink.Text == "Link Discord", "the panel shows Discord as unlinked");
        var phase = _sky.Phase;
        int routed = _keysRouted;
        KeyPress(Key.Escape);
        KeyPress(Key.F1);
        KeyPress(Key.Tab);
        await Frames(1);
        _loginName.ReleaseFocus();                      // even without the text box focused, the board stays locked
        KeyPress(Key.T);
        KeyPress(Key.H);
        await Frames(1);
        Check(LoginOpen && _keysRouted == routed && _sky.Phase == phase && !_hud.HelpOpen && _hud.Dock.Visible,
            "board shortcuts do nothing while the panel is open");

        Click(_loginLink);
        await Frames(2);
        Check(_player.Discord == DiscordLink.Pending && _player.DiscordId.StartsWith("placeholder-"), "Link Discord stores a pending placeholder id");
        Check(_loginLink.Text == "Unlink" && _loginDiscord.Text == "Discord pending" && _hud.DiscordTagText == "Discord pending"
            && _loginDiscordNote.Text.Contains("Placeholder") && _hud.ToastText == "", "the pending link feedback is inside the panel");
        Check(_player.ToWire()["discord"].AsString() == "pending" && !_player.ToWire().ContainsKey("staff"),
            "the wire carries the Discord claim and never the staff flag");
        await Shot("panel");

        _loginName.GrabFocus();
        _loginName.Text = "";
        KeyPress(Key.Enter);
        await Frames(2);
        Check(LoginOpen && _loginError.Visible && !_player.SignedIn, "an empty name is refused and the panel stays");
        _loginName.Clear();
        _loginName.GrabFocus();
        TypeText("Ash of Fen");
        KeyPress(Key.Enter);
        await Frames(3);
        Check(!LoginOpen && _player.SignedIn && _player.Name == "Ash of Fen", $"Enter signs in (got '{_player.Name}', signed in {_player.SignedIn})");
        Check(_hud.PlayerChipText == "Ash of Fen" && _hud.ToastText == "Signed in as Ash of Fen", "chip and notice show the signed-in name");
        Check(_sky.Playing, "the day cycle runs on its own for a player");
        _sky.TogglePlay();
        _sky.JumpTo(DayPhase.Day);

        // ---- a normal player: no staff tools anywhere
        Check(!_staff && !_hud.StaffButtonVisible && !_hud.StaffTagVisible, "a player without the staff flag gets no Staff tab");
        for (int tab = 0; tab < 9; tab++)
        {
            _hud.ShowTab(tab);
            await Frames(1);
            Check(!AnyStaffPageVisible() && !_hud.StaffBarVisible, $"tab {tab} never shows a staff page to a player");
        }
        Check(_storeCheatRows.All(r => !r.Visible), "the store cheat rows are hidden for a player");
        string help = _hud.HelpText;
        Check(help.Contains("rotate 90°") && help.Contains("toggle building placement") && help.Contains("Discord"),
            "the key list keeps the player keys");
        Check(!help.Contains("save board") && !help.Contains("time of day") && !help.Contains("export") && !help.Contains("skirmish"),
            "the key list hides the staff keys");
        var weather = _sky.Weather;
        phase = _sky.Phase;
        int blocked = _staffKeysBlocked;
        routed = _keysRouted;
        var staffKeys = new[] { Key.T, Key.Y, Key.N, Key.W, Key.Key1, Key.Key2, Key.Key3, Key.L, Key.G, Key.F, Key.O, Key.M,
            Key.R, Key.C, Key.U, Key.K, Key.Space, Key.X, Key.B, Key.J, Key.Equal, Key.Plus, Key.KpAdd, Key.Minus, Key.KpSubtract,
            Key.F5, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10 };
        foreach (var k in staffKeys)
        {
            KeyPress(k);
            await Frames(1);
        }
        Check(_keysRouted == routed && _staffKeysBlocked == blocked + staffKeys.Length, "every staff shortcut is ignored for a player");
        Check(_sky.Phase == phase && _sky.Weather == weather && _encounter == null && _fires.Count == 0 && !FileAccess.FileExists(_savePath),
            "nothing changed: time, weather, skirmish, fires, save file");
        var playerKeys = new (Key Key, bool Shift)[]
        {
            (Key.Tab, false), (Key.Tab, true), (Key.V, false), (Key.V, true), (Key.Escape, false), (Key.Z, false), (Key.Home, false),
            (Key.Q, false), (Key.E, false), (Key.P, false), (Key.P, false), (Key.H, false), (Key.H, false), (Key.F1, false), (Key.F1, false),
            (Key.F2, false), (Key.F2, false), (Key.A, false), (Key.Bracketright, false), (Key.Bracketleft, false),
            (Key.Backspace, false), (Key.Escape, false), (Key.I, false), (Key.Period, false), (Key.Comma, false),
            (Key.Backspace, false), (Key.Escape, false), (Key.Key5, false), (Key.Key6, false),
        };
        foreach (var (k, shift) in playerKeys)
        {
            int before = _keysRouted;
            KeyPress(k, shift);
            await Frames(1);
            Check(_keysRouted == before + 1, $"player shortcut {(shift ? "Shift+" : "")}{k} still works");
        }
        _hud.ShowTab(_playerTab);
        await Frames(10);
        Check(_youDiscord.Text == "Discord pending" && _youLink.Text == "Unlink", "the You tab shows the Discord link");
        Check(!_encounterPanel.Visible, "the skirmish card (a staff tool) is hidden from a player");
        Check(HudFits(), "the player HUD fits and clears the board");
        await Shot("player");

        // ---- server hooks are offline: every answer is "none" and nothing changes
        Check(!_oracle.Connected && _oracle.RequestSharedTime() == null && _oracle.CheckStaff(_player) == null
              && _oracle.VerifyDiscord(_player) == null && _oracle.BeginDiscordLink(_player) == null, "the offline Oracle answers nothing");
        VerifyDiscordWithServer();
        Check(_player.Discord == DiscordLink.Pending && _hud.ToastText == "Discord not verified", "Verify keeps the link pending offline");

        // ---- the staff flag in player.json (read back from the file; never sent on the wire)
        var json = new Json();
        string disk = ProjectSettings.GlobalizePath(_player.Path);
        Check(json.Parse(System.IO.File.ReadAllText(disk)) == Error.Ok, "profile file parses");
        var file = json.Data.AsGodotDictionary();
        Check(file["signedIn"].AsBool() && !file["staff"].AsBool() && file["discordId"].AsString() == _player.DiscordId, "the file keeps sign-in, staff and Discord");
        file["staff"] = true;
        string flagged = $"{dir}/player_staff_{System.Guid.NewGuid():N}.json";
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(flagged), Json.Stringify(file));
        var staffProfile = PlayerIdentity.LoadOrCreate(flagged);
        Check(staffProfile.DevStaff && staffProfile.SignedIn && staffProfile.Id == _player.Id && !staffProfile.ToWire().ContainsKey("staff"),
            "\"staff\": true in player.json is read as the local staff flag");
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(flagged));

        // ---- staff unlocked (the same switch -- --as-staff uses)
        _forceStaff = true;
        RecheckStaff();
        await Frames(2);
        Check(_staff && _hud.Staff && _hud.StaffButtonVisible && _hud.StaffTagVisible && _hud.ToastText == "Staff confirmed", "staff unlocks the Staff tab and chip tag");
        Check(_storeCheatRows.All(r => r.Visible) && _hud.HelpText.Contains("save board"), "staff get the store rows and staff keys in the list");
        Check(_encounterPanel.Visible, "staff see the skirmish card");
        Click(Find<Button>("StaffTab"));
        await Frames(2);
        Check(_hud.StaffBarVisible && AnyStaffPageVisible(), "the Staff tab opens the staff bar");
        _hud.ShowTab(8);
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        for (int tab = 0; tab < 9; tab++)
        {
            _hud.ShowTab(tab);
            await Frames(2);
            Check(HudFits(), $"the snowy-night HUD fits and clears the board on tab {tab}");
        }
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (r, c) == (row, col),
                $"free tile {TileName(row, col)} is reachable with the staff dock");
        await Shot("staff_night");
        routed = _keysRouted;
        KeyPress(Key.T);
        await Frames(1);
        Check(_keysRouted == routed + 1, "staff shortcuts work for staff");
        _hud.ShowTab(8);
        await Frames(2);
        Check(_hud.CurrentPage?.Name == "ServerPage", "Staff ▸ Server is the ninth tab");
        RequestServerTime();
        Check(_hud.ClockTag == "LOCAL" && _hud.ToastText == "No server time", "Ask server time leaves the clock LOCAL offline");
        ApplyTestSnapshot();
        await Frames(2);
        Check(_hud.ClockTag == "SERVER", "a test snapshot switches the clock to SERVER");
        UseLocalTime();
        await Frames(10);
        await Shot("staff");
        Click(Find<Button>("StaffBack"));
        await Frames(2);
        Check(!_hud.StaffBarVisible && !AnyStaffPageVisible(), "◂ returns to the player tabs");

        _sky.JumpTo(DayPhase.Day);
        ViewAsPlayer();
        await Frames(2);
        Check(!_staff && !_hud.StaffButtonVisible && !_hud.StaffTagVisible && _storeCheatRows.All(r => !r.Visible)
            && _sky.Playing, "View as player hides the staff tools and resumes the clock");

        // ---- sign out, re-enter with the launch flag, then sign out while staff tools are unlocked
        _hud.ShowTab(_playerTab);
        await Frames(2);
        Click(Find<Button>("SignOut"));
        await Frames(2);
        Check(LoginOpen && !_player.SignedIn && !_staff, "Sign out reopens the panel");
        Click(Find<Button>("LoginSubmit"));
        await Frames(2);
        Check(!LoginOpen && _staff && _hud.StaffButtonVisible, "signing in again restores the launch flag");
        _sky.JumpTo(DayPhase.Night);
        Click(Find<Button>("SignOut"));
        await Frames(2);
        Check(LoginOpen && !_player.SignedIn && !_staff && !_hud.StaffButtonVisible && !_hud.StaffTagVisible
            && !_nameEdit.HasFocus() && _hud.ToastText == "", "signing out locks staff and dismisses the previous sign-in notice");
        await Shot("panel_night");
        Click(_loginLink);
        await Frames(1);
        Check(_player.Discord == DiscordLink.None && _player.DiscordId == "" && _hud.DiscordTagText == "Discord unlinked", "Unlink clears the Discord placeholder");
        SubmitLogin();
        await Frames(2);
        Check(!LoginOpen && _player.SignedIn, "signing in again keeps the name");

        // ---- a version 1 profile still loads, signed out with no Discord
        string old = $"{dir}/player_v1_{System.Guid.NewGuid():N}.json";
        System.IO.File.WriteAllText(ProjectSettings.GlobalizePath(old), "{\"version\":1,\"id\":\"abcdef0123456789\",\"name\":\"Old Hand\",\"colorIndex\":2}");
        var v1 = PlayerIdentity.LoadOrCreate(old);
        Check(v1.Id == "abcdef0123456789" && v1.Name == "Old Hand" && !v1.SignedIn && !v1.DevStaff && v1.Discord == DiscordLink.None,
            "a version 1 profile loads signed out, not staff, no Discord");
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(old));

        DirAccess.RemoveAbsolute(_savePath);
        DirAccess.RemoveAbsolute(disk);
        GD.Print(passed ? "Login check passed" : "Login check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
