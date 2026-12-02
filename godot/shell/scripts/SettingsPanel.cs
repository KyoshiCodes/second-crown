using Godot;

namespace SecondCrownShell;

/// <summary>
/// Settings: the Day / Snowy night style, and an account summary (name, server address, last confirmed sign-in) with
/// Check sign-in and Log out. The summary comes from <see cref="SettingsView"/>: seeded from the sign-in reply and
/// replaced only by a confirmed read-only <c>GET /me</c> with the login token. Log out asks before forgetting the token.
/// The Style card marks the active style ("· active" on its button and an "Active style" line) and has its own confirmed
/// status line with a Refresh button. That line shows only <see cref="SettingsView.ConfirmedAtMs"/>, so it changes only
/// after the server confirms; pending and failed reads are explained on a separate line below it.
/// </summary>
public partial class SettingsPanel : ShellPanel
{
    private Button _day, _night, _refresh, _styleRefresh;
    private Label _name, _kind, _server, _confirmed, _readStatus, _active, _styleConfirmed, _styleStatus;

    public override string Title => "Settings";
    public override string Subtitle => "Account details and display style.";

    protected override void Build()
    {
        var (accountCard, account) = Card("Account");
        accountCard.Name = "SettingsAccount";
        accountCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(accountCard);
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
        _server = Field("Server", "SettingsServer");
        _confirmed = Field("Last confirmed sign-in", "SettingsConfirmed");
        account.AddChild(grid);

        var foot = ShellTheme.RowBox(10);
        var note = ShellTheme.Text("To change server, log out and type a new address on the sign-in screen.", "Dim", wrap: true);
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
        AddChild(styleCard);
        var row = ShellTheme.RowBox(8);
        var group = new ButtonGroup();
        _day = ShellTheme.Btn("Day", () => Shell.App.SetMode(ShellMode.Day));
        _night = ShellTheme.Btn("Snowy night", () => Shell.App.SetMode(ShellMode.Night));
        _day.Name = "StyleDay";
        _night.Name = "StyleNight";
        foreach (var b in new[] { _day, _night })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.CustomMinimumSize = new Vector2(190f, 34f);
            row.AddChild(b);
        }
        style.AddChild(row);
        _active = ShellTheme.Text("", "Subheading");
        _active.Name = "StyleActive";
        style.AddChild(_active);
        style.AddChild(ShellTheme.Text("Your style is saved on this device. Switching it sends no request.", "Dim", wrap: true));

        // Confirmed status line: only the last server-confirmed check time, never a pending or local guess.
        var status = ShellTheme.RowBox(10);
        status.Name = "StyleStatusRow";
        _styleConfirmed = ShellTheme.Text("", "Dim", wrap: true);
        _styleConfirmed.Name = "StyleConfirmed";
        _styleConfirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _styleConfirmed.VerticalAlignment = VerticalAlignment.Center;
        status.AddChild(_styleConfirmed);
        _styleRefresh = ShellTheme.Btn("Refresh", () => _ = Shell.RefreshSettings(),
            tooltip: "Confirm this account with the server");
        _styleRefresh.Name = "StyleRefresh";
        _styleRefresh.CustomMinimumSize = new Vector2(110f, 34f);
        _styleRefresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        status.AddChild(_styleRefresh);
        style.AddChild(status);
        _styleStatus = ShellTheme.Text("", "Bad", wrap: true);
        _styleStatus.Name = "StyleReadStatus";
        style.AddChild(_styleStatus);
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
        _server.Text = s.BaseUrl;
        _confirmed.Text = !v.HasView ? "—"
            : $"{ShellTheme.Clock(v.ConfirmedAtMs)} · {(v.FromSignIn ? "at sign-in" : "after account check")}";
        foreach (var l in new[] { _name, _kind, _server, _confirmed }) l.TooltipText = l.Text;
        var last = Shell.LastSettingsRead;
        _readStatus.ThemeTypeVariation = Shell.SettingsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SettingsRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
        _styleConfirmed.Text = v.HasView
            ? $"Last confirmed check: {ShellTheme.Clock(v.ConfirmedAtMs)} · {(v.FromSignIn ? "at sign-in" : "server confirmed")}"
            : "Last confirmed check: not confirmed yet";
        _styleStatus.ThemeTypeVariation = _readStatus.ThemeTypeVariation;
        _styleStatus.Text = Shell.SettingsRefreshing ? "Waiting for the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed check." : "")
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
        _active.Text = $"Active style: {(night ? "Snowy night" : "Day")}";
    }
}
