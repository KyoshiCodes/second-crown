using Godot;

namespace SecondCrownShell;

/// <summary>
/// Settings: the Day / Snowy night style, and an account summary (name, server address, last confirmed sign-in) with
/// Check sign-in and Log out. The summary comes from <see cref="SettingsView"/>: seeded from the sign-in reply and
/// replaced only by a confirmed read-only <c>GET /me</c> with the login token. Log out asks before forgetting the token.
/// </summary>
public partial class SettingsPanel : ShellPanel
{
    private Button _day, _night, _refresh, _logout;
    private Label _name, _kind, _server, _confirmed, _readStatus;
    private ConfirmationDialog _confirmLogout;

    public override string Title => "Settings";
    public override string Subtitle => "Saved on this PC in user://shell_session.json.";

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
        _kind = Field("Account", "SettingsKind");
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
        _logout = ShellTheme.Btn("Log out", AskLogout, "Danger", "Forget the token on this PC and return to sign-in");
        _logout.Name = "SettingsLogout";
        _logout.CustomMinimumSize = new Vector2(110f, 36f);
        _logout.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_logout);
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
            b.CustomMinimumSize = new Vector2(140f, 34f);
            row.AddChild(b);
        }
        style.AddChild(row);
        style.AddChild(ShellTheme.Text("Day uses dusk-brown panels over dusk scenes. Snowy night uses night-slate panels, with snow outside and in the windows.", "Dim", wrap: true));

        _confirmLogout = new ConfirmationDialog
        {
            Name = "SettingsLogoutConfirm",
            Title = "Log out?",
            OkButtonText = "Log out",
            CancelButtonText = "Stay signed in",
            Exclusive = true,
        };
        _confirmLogout.GetOkButton().ThemeTypeVariation = "Danger";
        _confirmLogout.Confirmed += () => Shell.App.SignOut();
        AddChild(_confirmLogout);
    }

    /// <summary>Opens the confirmation; nothing is cleared until the player presses Log out in it.</summary>
    private void AskLogout()
    {
        string who = Shell.Settings.HasView ? Shell.Settings.AccountName : DisplayName(Shell.App.Session.Name);
        _confirmLogout.DialogText = $"Log out of {who}?\nThis forgets the token on this PC. Keep a copy of your game token to sign in again.";
        _confirmLogout.PopupCentered(new Vector2I(440, 0));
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
        _name.Text = DisplayName(v.HasView ? v.AccountName : s.Name);
        string kind = v.Kind.Length > 0 ? v.Kind : s.Kind;
        _kind.Text = $"{(kind.Length > 0 ? Capitalize(kind) : "Account")} · {s.AccountId}";
        _server.Text = Shell.App.Api.BaseUrl;
        _confirmed.Text = !v.HasView ? "—"
            : $"{ShellTheme.Clock(v.ConfirmedAtMs)} · {(v.FromSignIn ? "at sign-in" : "Check sign-in")}";
        foreach (var l in new[] { _name, _kind, _server, _confirmed }) l.TooltipText = l.Text;
        var last = Shell.LastSettingsRead;
        _readStatus.ThemeTypeVariation = Shell.SettingsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SettingsRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }

    private static string DisplayName(string name) => string.IsNullOrWhiteSpace(name) ? "Guest" : name.Trim();

    private static string Capitalize(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    public void OnModeChanged()
    {
        bool night = Shell.App.Mode == ShellMode.Night;
        _day.SetPressedNoSignal(!night);
        _night.SetPressedNoSignal(night);
    }
}
