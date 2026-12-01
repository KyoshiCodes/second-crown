using Godot;

namespace SecondCrownShell;

/// <summary>Settings: the Day / Snowy night style, the server and account in use, and Log out.</summary>
public partial class SettingsPanel : ShellPanel
{
    private Button _day, _night;
    private Label _server;

    public override string Title => "Settings";
    public override string Subtitle => "Saved on this PC in user://shell_session.json.";

    protected override void Build()
    {
        var (styleCard, style) = Card("Style");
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

        var (accountCard, account) = Card("Server and account");
        accountCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(accountCard);
        _server = ShellTheme.Text("", "Dim", wrap: true);
        account.AddChild(_server);
        account.AddChild(ShellTheme.Text("To change server, log out and type a new address on the sign-in screen.", "Dim", wrap: true));
        var logout = ShellTheme.Btn("Log out", () => Shell.App.SignOut(), "Danger");
        logout.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        account.AddChild(logout);
    }

    public override void OnShown()
    {
        Shell.SetPrimary(null, null);
        OnModeChanged();
        var s = Shell.App.Session;
        _server.Text = $"Server: {Shell.App.Api.BaseUrl}\nSigned in as {s.Name} ({(s.Kind.Length > 0 ? s.Kind : "account")} · {s.AccountId})";
    }

    public void OnModeChanged()
    {
        bool night = Shell.App.Mode == ShellMode.Night;
        _day.SetPressedNoSignal(!night);
        _night.SetPressedNoSignal(night);
    }
}
