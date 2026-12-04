using Godot;

namespace SecondCrownShell;

/// <summary>
/// Settings: the Day / Snowy night style, and an account summary (name, server address, last confirmed sign-in) with
/// Check sign-in and Log out. The summary comes from <see cref="SettingsView"/>: seeded from the sign-in reply and
/// replaced only by a confirmed read-only <c>GET /me</c> with the login token. Log out asks before forgetting the token.
/// The Style card marks the local selection on its button. Its account status displays only
/// <see cref="SettingsView.ConfirmedAtMs"/>. Pending and failed reads are explained separately.
/// Below them, a fixed Multiplayer readiness checklist (<see cref="MultiplayerReadiness"/>) that never reads a reply.
/// </summary>
public partial class SettingsPanel : ShellPanel
{
    private Button _day, _night, _refresh, _styleRefresh;
    private Label _name, _kind, _serverKind, _server, _confirmed, _readStatus, _styleConfirmed, _styleStatus;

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
        _serverKind = Field("Connection", "SettingsServerKind");
        _server = Field("Server", "SettingsServer");
        _confirmed = Field("Last account confirmation", "SettingsConfirmed");
        account.AddChild(grid);

        var foot = ShellTheme.RowBox(10);
        var note = ShellTheme.Text("To switch between Local and Live, log out and pick a server on the sign-in screen.", "Dim", wrap: true);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshSettings(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "SettingsRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        var logout = ShellTheme.Btn("Log out", null, "Danger", "Review the sign-out confirmation");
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
        _day = ShellTheme.Btn("Day", () => Shell.App.SetMode(ShellMode.Day), "StyleChoice");
        _night = ShellTheme.Btn("Snowy night", () => Shell.App.SetMode(ShellMode.Night), "StyleChoice");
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

        BuildReadiness(page);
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
        _serverKind.Text = ShellServer.Label(s.BaseUrl);
        _server.Text = s.BaseUrl;
        _confirmed.Text = !v.HasView ? "—"
            : $"{ShellTheme.Clock(v.ConfirmedAtMs)} · {(v.FromSignIn ? "at sign-in" : "after account check")}";
        foreach (var l in new[] { _name, _kind, _server, _confirmed }) l.TooltipText = l.Text;
        _serverKind.TooltipText = $"{_serverKind.Text} · {s.BaseUrl}";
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
    }
}
