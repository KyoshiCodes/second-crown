using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Root of the shell (scenes/app.tscn). Owns the session, the API client, the theme and the living backdrop, and swaps
/// between the screens: <see cref="WelcomeScreen"/> (first run: no server chosen yet), <see cref="LoginScreen"/>
/// (scenes/login.tscn) and <see cref="AppShell"/> (scenes/shell.tscn).
///
/// Launch flags (after <c>--</c>): <c>--server=URL</c> (or <c>live</c> / <c>local</c>) sets the server address, ahead of
/// the <c>SC_SHELL_SERVER</c> environment variable and the saved sign-in (<see cref="ShellServer"/>); <c>--night</c> / <c>--day</c> pick the
/// style; <c>--shell-check[=URL]</c> runs the windowed self-check (<see cref="ShellCheck"/>) and quits.
/// </summary>
public partial class ShellApp : Control
{
    public ShellSession Session { get; private set; }
    public ShellApi Api { get; private set; }
    public ShellMode Mode { get; private set; }
    public Control Screen { get; private set; }

    /// <summary>Where the start address came from (launch flag, SC_SHELL_SERVER, saved sign-in or default).</summary>
    public string ServerSource { get; private set; } = "default";

    public void SetServerSource(string source) =>
        ServerSource = string.IsNullOrWhiteSpace(source) ? "default" : source;

    /// <summary>The living background behind every screen; screens pick its scene with <see cref="SetScene"/>.</summary>
    public SceneBackdrop Backdrop { get; private set; }

    /// <summary>System-driven weather over the backdrop (<see cref="WeatherLayer"/>). The shell's clock picks it; there
    /// is no player setting.</summary>
    public WeatherLayer Weather { get; private set; }

    /// <summary>The shell's ambient sound, button clicks and action cues, scaled by the saved Volume.</summary>
    public ShellAudio Audio { get; private set; }

    private SnowLayer _snow;
    private Control _screenHost;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        string check = args.FirstOrDefault(a => a == "--shell-check" || a.StartsWith("--shell-check="));
        Session = check != null ? new ShellSession { FilePath = "user://shell_check_session.json" } : ShellSession.Load();
        string flag = args.FirstOrDefault(a => a.StartsWith(ShellServer.FlagPrefix))?[ShellServer.FlagPrefix.Length..];
        string env = OS.GetEnvironment(ShellServer.EnvVar);
        var (address, source) = ShellServer.Resolve(flag, env, Session.SavedUrl);
        if (flag != null && !ShellServer.IsUsable(flag))
            GD.PushWarning($"Ignoring {ShellServer.FlagPrefix}{flag}: not an http(s) address, 'live' or 'local'.");
        if (!string.IsNullOrWhiteSpace(env) && !ShellServer.IsUsable(env))
            GD.PushWarning($"Ignoring {ShellServer.EnvVar}={env}: not an http(s) address, 'live' or 'local'.");
        // A different server than the saved sign-in means the saved token belongs elsewhere: sign in again.
        if (address != ShellApi.Normalize(Session.BaseUrl)) Session.ForgetAccount();
        Session.BaseUrl = address;
        if (source != "default") Session.ServerChosen = true;
        ServerSource = source;
        if (args.Contains("--night")) Session.Night = true;
        if (args.Contains("--day")) Session.Night = false;
        Api = new ShellApi(Session.BaseUrl) { Token = Session.Token };

        Backdrop = new SceneBackdrop { Name = "Backdrop" };
        AddChild(Backdrop);
        _snow = new SnowLayer { Name = "Snow" };
        _snow.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(_snow);
        try
        {
            Weather = new WeatherLayer { Name = "Weather" };
            AddChild(Weather);
            // The self-check holds Clear so its screenshots and contrast samples match run to run.
            if (check != null) Weather.Pin(WeatherKind.Clear);
            Weather.Changed += UpdateSnow;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Weather controller failed to start ({ex.Message}); continuing with Clear fallback.");
            Weather = null;
        }
        // Sound starts at the saved volume, before the first screen (and its first scene) appears.
        try
        {
            Audio = new ShellAudio { Name = "Audio" };
            AddChild(Audio);
            Audio.SetVolume(Session.Volume);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Shell audio failed to start ({ex.Message}); continuing without sound.");
            Audio = null;
        }
        _screenHost = new Control { Name = "Screen", MouseFilter = MouseFilterEnum.Ignore };
        _screenHost.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_screenHost);
        ApplyMode(Session.Night ? ShellMode.Night : ShellMode.Day);
        // The self-check starts from a fresh session (Windowed) and switches modes itself.
        if (check == null) PlayerOptions.ApplyWindowMode(Session.WindowMode);

        if (check != null)
        {
            string url = check.Contains('=') ? check[(check.IndexOf('=') + 1)..] : "http://localhost:8787";
            AddChild(new ShellCheck(this, ShellApi.Normalize(url)));
            return;
        }
        switch (StartScreen(Session, source))
        {
            case Start.Resume: _ = Resume(); break;
            case Start.Welcome: ShowWelcome(); break;
            default: ShowLogin(); break;
        }
    }

    /// <summary>What a launch opens first.</summary>
    public enum Start { Resume, Welcome, Login }

    /// <summary>A saved token (pasted, guest or Discord: all are saved the same way by <see cref="SignedIn"/>) is
    /// checked with GET /me and, if the server still accepts it, opens the menu without the sign-in form. Otherwise a
    /// first run shows the welcome screen and everyone else gets sign-in.</summary>
    public static Start StartScreen(ShellSession session, string source) =>
        session.HasToken ? Start.Resume : NeedsWelcome(session, source) ? Start.Welcome : Start.Login;

    /// <summary>First run: no saved server, no token, and no launch flag or SC_SHELL_SERVER picked one.</summary>
    public static bool NeedsWelcome(ShellSession session, string source) =>
        !session.HasToken && !session.ServerChosen && source == "default";

    /// <summary>The first-run screen: explains the shell and asks Local / Live / Custom before sign-in. Sends nothing.</summary>
    public WelcomeScreen ShowWelcome()
    {
        var welcome = new WelcomeScreen { Name = "WelcomeScreen", App = this };
        SetScene(BackdropScene.Login);
        SwapScreen(welcome);
        return welcome;
    }

    /// <summary>Shows the first-run tip on welcome, or on sign-in if the server was supplied at launch.</summary>
    internal Label TakeWelcomeNote(ShellSession session = null)
    {
        var target = session ?? Session;
        if (target.WelcomeNoteSeen || target.SavedUrl != null || target.HasToken) return null;

        target.WelcomeNoteSeen = true;
        // The note can appear before a chosen address has been saved, even with a launch override.
        try
        {
            if (!target.Save(includeServerChoice: false))
                GD.PushWarning("The first-run note could not be marked as seen on this device.");
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"The first-run note could not be marked as seen on this device ({ex.Message}).");
        }

        var note = ShellTheme.Text("Sign in with Discord to get started. On Home, choose Refresh hold under Your hold to see your saved hold.",
            null, wrap: true);
        note.Name = "FirstRunWelcomeNote";
        return note;
    }

    /// <summary>Remembers a chosen server address (welcome screen or Settings). Sends nothing; false when the session
    /// file could not be written. The caller decides what to show next.</summary>
    public bool ChooseServer(string url, string source)
    {
        Session.BaseUrl = ShellServer.Canonical(url);
        Session.ServerChosen = true;
        Api.SetBase(Session.BaseUrl);
        SetServerSource(source);
        return Session.Save();
    }

    /// <summary>Settings' server switch. A login token belongs to one server, so a different address signs out here
    /// (the account and its progress stay on the old server) and opens sign-in for the new one.</summary>
    public LoginScreen SwitchServer(string url)
    {
        string next = ShellServer.Canonical(url);
        if (!ShellApi.IsValidBase(next) || next == ShellApi.Normalize(Session.BaseUrl)) return null;
        Session.ForgetAccount();
        Api.Token = "";
        bool saved = ChooseServer(next, "chosen in Settings");
        var login = ShowLogin();
        if (!saved)
            login.ShowError(ApiOutcome.Refused, "The session file could not be updated. The new server is used for now but may not be remembered.");
        return login;
    }

    /// <summary>Restyles every screen: theme, backdrop palette, snow on or off, weather colours.</summary>
    public void ApplyMode(ShellMode mode)
    {
        Mode = mode;
        Theme = ShellTheme.Build(mode);
        Backdrop.SetMode(mode);
        UpdateSnow();
        if (Screen is AppShell shell) shell.OnModeChanged();
        if (Screen is LoginScreen login) login.OnModeChanged();
        if (Screen is WelcomeScreen welcome) welcome.OnModeChanged();
    }

    /// <summary>Switches the living background and ambient layers. It never touches the session or the server view.</summary>
    public void SetScene(BackdropScene scene, BackdropZone? zone = null, bool onMap = false)
    {
        Backdrop.ShowScene(scene, zone);
        UpdateSnow();
        Audio?.SetOutdoor(Backdrop.Outdoor);
        Audio?.SetMap(onMap);
    }

    /// <summary>The shared snowfall shows on outdoor scenes at night (rain replaces it); indoor scenes show snow in
    /// their windows. The weather follows the same style and scene.</summary>
    private void UpdateSnow()
    {
        _snow.SetActive(Mode == ShellMode.Night && Backdrop.Outdoor && Weather?.Kind != WeatherKind.Rain);
        Weather?.SetSurroundings(Mode, Backdrop.Outdoor);
    }

    public void SetMode(ShellMode mode)
    {
        Session.Night = mode == ShellMode.Night;
        Session.Save();
        ApplyMode(mode);
    }

    /// <summary>Saves the clock's time zone (an id from <see cref="ClockZones"/>) and redraws the top-bar clock.
    /// Display only: changes no game state and sends nothing.</summary>
    public bool SetTimeZone(string id)
    {
        Session.TimeZone = ClockZones.Get(id).Id;
        Session.TimeZoneFallback = false;
        bool saved = Session.Save();
        if (Screen is AppShell shell) shell.Clock?.Refresh();
        return saved;
    }

    /// <summary>Saves the volume (0–100) and applies it at once to all shell sounds (0 is silent).
    /// Sends nothing.</summary>
    public bool SetVolume(int volume)
    {
        Session.Volume = PlayerOptions.ClampVolume(volume);
        Audio?.SetVolume(Session.Volume);
        return Session.Save();
    }

    /// <summary>Saves the language choice. Placeholders are remembered, but the shell stays in English. Sends nothing.</summary>
    public bool SetLanguage(string id)
    {
        Session.Language = PlayerOptions.GetLanguage(id).Id;
        Session.LanguageFallback = false;
        return Session.Save();
    }

    /// <summary>Switches the Godot window to Windowed, Fullscreen or Borderless and saves the choice. Sends nothing.</summary>
    public bool SetWindowMode(string id)
    {
        Session.WindowMode = PlayerOptions.WindowModes[PlayerOptions.WindowIndex(id)].Id;
        Session.WindowModeFallback = false;
        PlayerOptions.ApplyWindowMode(Session.WindowMode);
        return Session.Save();
    }

    public void ToggleMode() => SetMode(Mode == ShellMode.Day ? ShellMode.Night : ShellMode.Day);

    /// <summary>A saved token is checked with GET /me before the menu opens.</summary>
    public async Task Resume()
    {
        var login = ShowLogin();
        login.SetBusy(true, $"Checking your saved sign-in on {ShellServer.Describe(Api.BaseUrl)}…");
        string token = Session.Token;
        var r = await Api.Me(token);
        if (!GodotObject.IsInstanceValid(login) || !login.IsInsideTree() || Screen != login) return;
        if (r.IsOk) { SignedIn(token, r, Session.Kind); return; }
        login.SetBusy(false, "");
        if (r.Outcome == ApiOutcome.SignIn)
        {
            SignOut(ShellErrors.SavedSignInExpired(Api.BaseUrl, ShellApi.Str(r.Body, "reason")));
        }
        else login.ShowError(r);
    }

    public LoginScreen ShowLogin(ApiOutcome? why = null, string error = null)
    {
        var login = GD.Load<PackedScene>("res://scenes/login.tscn").Instantiate<LoginScreen>();
        login.App = this;
        SetScene(BackdropScene.Login);
        SwapScreen(login);
        if (error != null) login.ShowError(why ?? ApiOutcome.Refused, error);
        return login;
    }

    /// <summary>Called by the login screen once the server accepted a token (from /me, /guest or /auth/discord/desktop).
    /// Every route saves the token, account and server to the session file the same way, so the next launch resumes
    /// a Discord sign-in exactly like a pasted token (<see cref="StartScreen"/>). Sign out clears it again.</summary>
    public void SignedIn(string token, ApiResult reply, string fallbackKind, string route = null)
    {
        var account = reply.Body;
        Session.BaseUrl = Api.BaseUrl;
        Session.ServerChosen = true;
        Session.Token = token;
        Session.AccountId = ShellApi.Str(account, "id") ?? "";
        Session.Name = ShellApi.Str(account, "name") ?? "Guest";
        Session.Kind = ShellApi.Str(account, "kind") ?? fallbackKind ?? "";
        Session.Save();
        Api.Token = token;
        var shell = GD.Load<PackedScene>("res://scenes/shell.tscn").Instantiate<AppShell>();
        shell.App = this;
        // The sign-in reply is the first confirmed reply: it seeds the multiplayer status line, through the same check.
        if (shell.Settings.ApplySignIn(reply, Session.AccountId))
            shell.Link.Confirm(Api.BaseUrl, route ?? (ShellApi.Str(account, "token") != null ? "POST /guest" : "GET /me"), shell.Settings.ConfirmedAtMs);
        SwapScreen(shell);
    }

    /// <summary>The sign-out the player asked for (Sign out → confirm), while it runs; null before the first.</summary>
    public Task PendingSignOut { get; private set; }

    /// <summary>The player's own Sign out: asks the server to end the token (POST /auth/logout), so a copy of it stops
    /// working, then forgets it here (<see cref="SignOut"/>). Ok or a 401 (the server no longer knows it) both mean it
    /// is ended. Anything else (offline, an older server) still signs out on this device and says the server did not
    /// confirm. A 401 on any other route never comes here: that token is already dead, so it only signs out locally.</summary>
    public Task SignOutEverywhere()
    {
        PendingSignOut = EndSession();
        return PendingSignOut;
    }

    private bool _endingSession;

    private async Task EndSession()
    {
        string token = Session.Token;
        _endingSession = true;
        ApiResult r;
        try { r = token.Length > 0 ? await Api.Logout(token) : null; }
        finally { _endingSession = false; }
        bool ended = r == null || r.IsOk || r.Outcome == ApiOutcome.SignIn;
        // Another reply may have signed out meanwhile (a 401 elsewhere): then sign-in is already showing.
        if (Session.Token != token) return;
        if (ended) SignOut();
        else SignOut(ShellErrors.LogoutNotConfirmed(Api.BaseUrl), ApiOutcome.Unavailable);
    }

    /// <summary>Forgets the token and account on this device and opens sign-in, with <paramref name="reason"/> above it
    /// when there is one, titled by <paramref name="why"/> ("Please sign in again" for a refused token).</summary>
    public void SignOut(string reason = null, ApiOutcome why = ApiOutcome.SignIn)
    {
        // A refresh that was already running when the player confirmed Sign out may come back 401 once the server has
        // ended the token. That is the sign-out working, not an error: the player's own sign-out finishes it.
        if (_endingSession && reason != null) return;
        Session.ForgetAccount();
        Api.Token = "";
        bool saved = Session.Save();
        ServerSource = "saved sign-in";
        var login = ShowLogin(reason == null ? null : why, reason);
        if (!saved)
        {
            string failure = "The session file could not be updated. A saved sign-in may still be present on this device.";
            login.ShowError(reason == null ? ApiOutcome.Refused : why,
                reason == null ? failure : $"{reason}\n{failure}");
        }
    }

    private void SwapScreen(Control next)
    {
        if (Screen != null) { _screenHost.RemoveChild(Screen); Screen.QueueFree(); }
        Screen = next;
        _screenHost.AddChild(next);
    }

    public override void _ExitTree() => Api?.Dispose();
}
