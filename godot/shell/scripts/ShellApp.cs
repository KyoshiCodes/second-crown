using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Root of the shell (scenes/app.tscn). Owns the session, the API client, the theme and the backdrop, and swaps
/// between the two screens: <see cref="LoginScreen"/> (scenes/login.tscn) and <see cref="AppShell"/> (scenes/shell.tscn).
///
/// Launch flags (after <c>--</c>): <c>--server=URL</c> sets the server address; <c>--night</c> / <c>--day</c> pick the
/// style; <c>--shell-check[=URL]</c> runs the windowed self-check (<see cref="ShellCheck"/>) and quits.
/// </summary>
public partial class ShellApp : Control
{
    public ShellSession Session { get; private set; }
    public ShellApi Api { get; private set; }
    public ShellMode Mode { get; private set; }
    public Control Screen { get; private set; }

    private TextureRect _backdrop;
    private Gradient _gradient;
    private SnowLayer _snow;
    private Control _screenHost;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        string check = args.FirstOrDefault(a => a == "--shell-check" || a.StartsWith("--shell-check="));
        Session = check != null ? new ShellSession { FilePath = "user://shell_check_session.json" } : ShellSession.Load();
        string server = args.FirstOrDefault(a => a.StartsWith("--server="));
        if (server != null)
        {
            string address = ShellApi.Normalize(server["--server=".Length..]);
            if (address != ShellApi.Normalize(Session.BaseUrl)) Session.ForgetAccount();
            Session.BaseUrl = address;
        }
        if (args.Contains("--night")) Session.Night = true;
        if (args.Contains("--day")) Session.Night = false;
        Api = new ShellApi(Session.BaseUrl) { Token = Session.Token };

        _gradient = new Gradient();
        _backdrop = new TextureRect
        {
            Name = "Backdrop",
            Texture = new GradientTexture2D
            {
                Gradient = _gradient,
                Fill = GradientTexture2D.FillEnum.Radial,
                FillFrom = new Vector2(0.5f, 0.35f),
                FillTo = new Vector2(1.15f, 1.2f),
                Width = 256,
                Height = 256,
            },
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _backdrop.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_backdrop);
        _snow = new SnowLayer { Name = "Snow" };
        _snow.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_snow);
        _screenHost = new Control { Name = "Screen", MouseFilter = MouseFilterEnum.Ignore };
        _screenHost.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_screenHost);
        ApplyMode(Session.Night ? ShellMode.Night : ShellMode.Day);

        if (check != null)
        {
            string url = check.Contains('=') ? check[(check.IndexOf('=') + 1)..] : "http://localhost:8787";
            AddChild(new ShellCheck(this, ShellApi.Normalize(url)));
            return;
        }
        if (Session.HasToken) _ = Resume();
        else ShowLogin();
    }

    /// <summary>Restyles every screen: theme, backdrop gradient, snow on or off.</summary>
    public void ApplyMode(ShellMode mode)
    {
        Mode = mode;
        Theme = ShellTheme.Build(mode);
        var (centre, edge) = ShellTheme.Backdrop(mode);
        _gradient.Colors = new[] { centre, edge };
        _gradient.Offsets = new[] { 0f, 1f };
        _snow.Visible = mode == ShellMode.Night;
        if (Screen is AppShell shell) shell.OnModeChanged();
        if (Screen is LoginScreen login) login.OnModeChanged();
    }

    public void SetMode(ShellMode mode)
    {
        Session.Night = mode == ShellMode.Night;
        Session.Save();
        ApplyMode(mode);
    }

    public void ToggleMode() => SetMode(Mode == ShellMode.Day ? ShellMode.Night : ShellMode.Day);

    /// <summary>A saved token is checked with GET /me before the menu opens.</summary>
    public async Task Resume()
    {
        var login = ShowLogin();
        login.SetBusy(true, "Checking your saved sign-in…");
        string token = Session.Token;
        var r = await Api.Me(token);
        if (!GodotObject.IsInstanceValid(login) || !login.IsInsideTree() || Screen != login) return;
        if (r.IsOk) { SignedIn(token, r.Body, Session.Kind); return; }
        login.SetBusy(false, "");
        if (r.Outcome == ApiOutcome.SignIn)
        {
            Session.ForgetAccount();
            Session.Save();
            login.ShowError(ApiOutcome.SignIn, "Your saved token was refused by the server. Sign in again.");
        }
        else login.ShowError(r.Outcome, r.Message);
    }

    public LoginScreen ShowLogin(ApiOutcome? why = null, string error = null)
    {
        var login = GD.Load<PackedScene>("res://scenes/login.tscn").Instantiate<LoginScreen>();
        login.App = this;
        SwapScreen(login);
        if (error != null) login.ShowError(why ?? ApiOutcome.Refused, error);
        return login;
    }

    /// <summary>Called by the login screen once the server accepted a token (from /me or /guest).</summary>
    public void SignedIn(string token, JsonObject account, string fallbackKind)
    {
        Session.BaseUrl = Api.BaseUrl;
        Session.Token = token;
        Session.AccountId = ShellApi.Str(account, "id") ?? "";
        Session.Name = ShellApi.Str(account, "name") ?? "Guest";
        Session.Kind = ShellApi.Str(account, "kind") ?? fallbackKind ?? "";
        Session.Save();
        Api.Token = token;
        var shell = GD.Load<PackedScene>("res://scenes/shell.tscn").Instantiate<AppShell>();
        shell.App = this;
        SwapScreen(shell);
    }

    public void SignOut(string reason = null)
    {
        Session.ForgetAccount();
        Session.Save();
        Api.Token = "";
        ShowLogin(reason == null ? null : ApiOutcome.SignIn, reason);
    }

    private void SwapScreen(Control next)
    {
        if (Screen != null) { _screenHost.RemoveChild(Screen); Screen.QueueFree(); }
        Screen = next;
        _screenHost.AddChild(next);
    }

    public override void _ExitTree() => Api?.Dispose();
}
