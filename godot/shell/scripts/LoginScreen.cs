using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// scenes/login.tscn: a centred WoW-style modal on the backdrop. Three ways in, all through routes the Node server has:
///   * Token: paste a game token. POST /auth/renew (Bearer) checks it and swaps it for a fresh one, so the pasted copy
///     stops working (an older server without the route: GET /me). 401 = wrong or expired token.
///   * Discord: "Sign in with Discord" opens GET /auth/discord/desktop in the browser. After Discord, that page shows a
///     one-time code; typed here, POST /auth/discord/desktop swaps it for the account's login token. A calm step line
///     under the button (LoginDiscordStep) reads Step 1 of 2 → Step 2 of 2 → Checking… so the player knows what comes next.
///   * Guest: POST /guest?name=… makes a guest account and hands back its token.
/// Either way the shell keeps only the token; the server decides who it is. The address field has Local and Live
/// presets (<see cref="ShellServer"/>) and a hint naming where the address came from.
/// Errors carry a short friendly title from <see cref="ShellErrors"/> (Can't reach the server, Server is slow to answer,
/// Token not accepted, Discord isn't available here, Code didn't work…) above a one-line next step. A fixed <see cref="NewClientBanner"/> under the title says this is the new client and
/// how to reach the old web client.
/// </summary>
public partial class LoginScreen : Control
{
    public ShellApp App { get; set; }

    private LineEdit _server, _token, _guestName, _discordCode;
    private Button _signIn, _guest, _mode, _reveal, _local, _live, _discord, _discordUse;
    private PanelContainer _errorBox;
    private Label _errorTitle, _errorBody, _status, _serverHint, _discordHint, _discordStep;
    private Control _discordCodeRow;
    private string _hintSource;
    private bool _busy;

    /// <summary>Outcome of the last attempt (read by the self-check).</summary>
    public ApiOutcome? LastOutcome { get; private set; }

    /// <summary>The heading of the error box as shown (read by the self-check).</summary>
    public string ErrorTitle => _errorBox is { Visible: true } ? _errorTitle.Text : "";
    public string ErrorBody => _errorBox is { Visible: true } ? _errorBody.Text : "";

    /// <summary>The calm progress line under Sign in with Discord (read by the self-check).</summary>
    public string DiscordStep => _discordStep != null && IsInstanceValid(_discordStep) ? _discordStep.Text : "";

    internal void SetDiscordStepForCheck(Label label) => _discordStep = label;

    private void SetDiscordStep(string text)
    {
        if (_discordStep == null || !IsInstanceValid(_discordStep)) return;
        try { _discordStep.Text = text; }
        catch (System.Exception ex) { GD.PushWarning($"Could not update the Discord step hint ({ex.Message})."); }
    }

    public const string DiscordStepOpen = "Step 1 of 2 · Press Sign in with Discord. Your browser opens the Discord page.";
    public const string DiscordStepCode = "Step 2 of 2 · Approve Second Crown in your browser, then type the code it shows here. Take your time.";
    public const string DiscordStepChecking = "Checking your code with the server… this usually takes a few seconds.";
    public const string DiscordStepRetry = "Step 2 of 2 · Check the code on the Discord page and try again, or press Sign in with Discord for a fresh one.";

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var card = new PanelContainer { Name = "LoginCard", ThemeTypeVariation = "Modal" };
        center.AddChild(card);
        var col = ShellTheme.Column(9);
        col.CustomMinimumSize = new Vector2(420f, 0f);
        card.AddChild(col);

        var head = ShellTheme.RowBox(12);
        head.AddChild(new Crest { MarkScale = 1.3f });
        var titles = ShellTheme.Column(0);
        titles.AddChild(ShellTheme.Text("Second Crown", "Title"));
        titles.AddChild(ShellTheme.Text("Sign in to your hold", "Dim"));
        head.AddChild(titles);
        col.AddChild(head);
        col.AddChild(new NewClientBanner { Compact = true });
        col.AddChild(new HSeparator());

        var serverGroup = ShellTheme.Column(5);
        serverGroup.AddChild(ShellTheme.Text("Server address", "FieldLabel"));
        var serverRow = ShellTheme.RowBox(6);
        _server = Field("LoginServer", ShellServer.FieldText(App.Api.BaseUrl), ShellServer.LocalUrl);
        _server.TooltipText = "The Second Crown server address. Leave /api off. Type live or local as a shortcut.";
        _server.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _server.TextChanged += _ => UpdateServerHint(null);
        serverRow.AddChild(_server);
        _local = ShellTheme.Btn("Local", () => PickServer(ShellServer.LocalUrl), "StyleChoice",
            tooltip: $"Use a local test server ({ShellServer.LocalUrl})");
        _local.Name = "LoginServerLocal";
        _local.ToggleMode = true;
        serverRow.AddChild(_local);
        _live = ShellTheme.Btn("Live", () => PickServer(ShellServer.LiveUrl), "StyleChoice",
            tooltip: "Use Live (Oracle), the shared playtest server");
        _live.Name = "LoginServerLive";
        _live.ToggleMode = true;
        serverRow.AddChild(_live);
        serverGroup.AddChild(serverRow);
        _serverHint = ShellTheme.Text("", "Dim", wrap: true);
        _serverHint.Name = "LoginServerHint";
        serverGroup.AddChild(_serverHint);
        UpdateServerHint(App.ServerSource);
        col.AddChild(serverGroup);

        var signInGroup = ShellTheme.Column(5);
        signInGroup.AddChild(ShellTheme.Text("Game token", "FieldLabel"));
        var tokenRow = ShellTheme.RowBox(6);
        _token = Field("LoginToken", "", "Paste your game token");
        _token.Secret = true;
        _token.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _token.TextSubmitted += text => _ = SubmitToken(text);
        tokenRow.AddChild(_token);
        _reveal = ShellTheme.Btn("Show", () =>
        {
            _token.Secret = !_token.Secret;
            _reveal.Text = _token.Secret ? "Show" : "Hide";
        }, tooltip: "Show or hide the token");
        tokenRow.AddChild(_reveal);
        signInGroup.AddChild(tokenRow);
        _signIn = ShellTheme.Btn("Sign in", () => _ = SubmitToken(_token.Text), "Primary",
            "Checks the token with the server and swaps it for a fresh one (POST /auth/renew)");
        _signIn.Name = "LoginSubmit";
        _signIn.CustomMinimumSize = new Vector2(0f, 42f);
        signInGroup.AddChild(_signIn);
        col.AddChild(signInGroup);

        var or = ShellTheme.RowBox(10);
        or.AddChild(new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        or.AddChild(ShellTheme.Text("or", "Dim"));
        or.AddChild(new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        col.AddChild(or);

        var discordGroup = ShellTheme.Column(5);
        if (App.TakeWelcomeNote() is { } firstRunNote) discordGroup.AddChild(firstRunNote);
        _discord = ShellTheme.Btn("Sign in with Discord", () => StartDiscord(), tooltip:
            "Opens Discord in your browser (GET /auth/discord/desktop). The page then shows a one-time code to type here.");
        _discord.Name = "LoginDiscord";
        _discord.CustomMinimumSize = new Vector2(0f, 38f);
        discordGroup.AddChild(_discord);
        try
        {
            _discordStep = ShellTheme.Text(DiscordStepOpen, "Dim", wrap: true);
            _discordStep.Name = "LoginDiscordStep";
            discordGroup.AddChild(_discordStep);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the Discord step hint ({ex.Message}).");
            _discordStep = null;
        }
        var codeRow = ShellTheme.RowBox(6);
        codeRow.Name = "LoginDiscordCodeRow";
        codeRow.Visible = false;
        _discordCodeRow = codeRow;
        _discordCode = Field("LoginDiscordCode", "", "Code from the Discord page (ABCD-EFGH)");
        _discordCode.MaxLength = 12;
        _discordCode.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _discordCode.TextSubmitted += text => _ = SubmitDiscordCode(text);
        codeRow.AddChild(_discordCode);
        _discordUse = ShellTheme.Btn("Use code", () => _ = SubmitDiscordCode(_discordCode.Text), "Primary",
            "Swaps the code for your login token (POST /auth/discord/desktop)");
        _discordUse.Name = "LoginDiscordSubmit";
        codeRow.AddChild(_discordUse);
        discordGroup.AddChild(codeRow);
        _discordHint = ShellTheme.Text("", "Dim", wrap: true);
        _discordHint.Name = "LoginDiscordHint";
        _discordHint.Visible = false;
        discordGroup.AddChild(_discordHint);
        col.AddChild(discordGroup);

        var guestRow = ShellTheme.RowBox(6);
        _guestName = Field("GuestName", "", "Guest name (optional)");
        _guestName.MaxLength = 24;
        _guestName.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _guestName.TextSubmitted += text => _ = SubmitGuest(text);
        guestRow.AddChild(_guestName);
        _guest = ShellTheme.Btn("Play as guest", () => _ = SubmitGuest(_guestName.Text), tooltip:
            "Makes a new guest account on the server (POST /guest)");
        _guest.Name = "LoginGuest";
        guestRow.AddChild(_guest);
        col.AddChild(guestRow);

        _errorBox = new PanelContainer { ThemeTypeVariation = "ErrorBox", Visible = false };
        _errorBox.Name = "LoginError";
        var errCol = ShellTheme.Column(4);
        _errorTitle = ShellTheme.Text("", "ErrorTitle");
        _errorBody = ShellTheme.Text("", null, wrap: true);
        _errorBody.CustomMinimumSize = new Vector2(380f, 0f);
        errCol.AddChild(_errorTitle);
        errCol.AddChild(_errorBody);
        _errorBox.AddChild(errCol);
        col.AddChild(_errorBox);

        _status = ShellTheme.Text("", "Warn", wrap: true);
        _status.Visible = false;
        col.AddChild(_status);

        col.AddChild(new HSeparator());
        var foot = ShellTheme.RowBox(8);
        var note = ShellTheme.Text("Saved sign-in stays on this device.", "Dim");
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foot.AddChild(note);
        _mode = ShellTheme.Btn("", () => App.ToggleMode(), tooltip: "Switch between the Day and Snowy night styles");
        foot.AddChild(_mode);
        col.AddChild(foot);

        OnModeChanged();
        // Deferred, and only if this screen is still shown: a fast reply (a refused saved token) can replace it first.
        Callable.From(() =>
        {
            if (IsInstanceValid(_token) && _token.IsInsideTree()) _token.GrabFocus();
        }).CallDeferred();
    }

    public void OnModeChanged()
    {
        if (_mode != null)
        {
            _mode.Text = App.Mode == ShellMode.Day ? "Style: Day" : "Style: Snowy night";
            _mode.TooltipText = SettingsPanel.StyleToggleTooltip(App.Mode);
        }
    }

    /// <summary>Fills the address field with a preset. Nothing is sent until Sign in or Play as guest.</summary>
    private void PickServer(string url)
    {
        if (_busy) return;
        _server.Text = ShellServer.FieldText(url);
        _discordCodeRow.Visible = false;
        _discordHint.Visible = false;
        _discordCode.Text = "";
        SetDiscordStep(DiscordStepOpen);
        ClearError();
        UpdateServerHint("chosen here");
    }

    /// <summary>"Live (Oracle) · from SC_SHELL_SERVER" under the address field. Null source = typed by hand.</summary>
    private void UpdateServerHint(string source)
    {
        _hintSource = source;
        string raw = (_server.Text ?? "").Trim();
        string url = ShellServer.Expand(raw);
        bool valid = ShellApi.IsValidBase(url);
        string kind = valid ? ShellServer.Label(url) : "";
        _local?.SetPressedNoSignal(valid && kind == "Local");
        _live?.SetPressedNoSignal(valid && kind == "Live (Oracle)");
        if (!valid)
        {
            _serverHint.Text = "Enter an http(s) address, or press Local or Live";
            return;
        }
        string origin = source ?? "typed here";
        // The live address is never previewed: "live" (or the typed IP) just reads "Live (Oracle)".
        bool expanded = !ShellServer.IsLive(url) && !raw.TrimEnd('/').Equals(url, System.StringComparison.OrdinalIgnoreCase);
        _serverHint.Text = expanded ? $"{kind} ({url}) · {origin}" : $"{kind} · {origin}";
    }

    private static LineEdit Field(string name, string text, string placeholder) => new()
    {
        Name = name,
        Text = text,
        PlaceholderText = placeholder,
        CaretBlink = true,
        SelectAllOnFocus = true,
        CustomMinimumSize = new Vector2(0f, 38f),
    };

    public void SetBusy(bool busy, string status)
    {
        _busy = busy;
        _signIn.Disabled = busy;
        _guest.Disabled = busy;
        _discord.Disabled = busy;
        _discordUse.Disabled = busy;
        _discordCode.Editable = !busy;
        _reveal.Disabled = busy;
        _local.Disabled = busy;
        _live.Disabled = busy;
        _server.Editable = !busy;
        _token.Editable = !busy;
        _guestName.Editable = !busy;
        _status.Text = status;
        _status.Visible = busy;
    }

    public void ShowError(ApiOutcome outcome, string message, ApiProblem problem = ApiProblem.None)
    {
        LastOutcome = outcome;
        _errorTitle.Text = ShellErrors.Title(outcome, problem);
        _errorBody.Text = message;
        _errorBox.Visible = true;
    }

    /// <summary>Shows a failed reply with the title its cause calls for.</summary>
    public void ShowError(ApiResult result) => ShowError(result.Outcome, result.Message, result.Problem);

    private void ClearError()
    {
        _errorBox.Visible = false;
        LastOutcome = null;
    }

    /// <summary>Applies the typed server address. False (with an error shown) when it is not a URL.</summary>
    private bool UseServer()
    {
        string url = ShellServer.Expand(_server.Text);
        if (!ShellApi.IsValidBase(url))
        {
            ShowError(ApiOutcome.Unavailable, ShellErrors.BadAddress, ApiProblem.BadAddress);
            return false;
        }
        _server.Text = ShellServer.FieldText(url);
        App.Api.SetBase(url);
        if (_hintSource == null || _hintSource == "chosen here")
            App.SetServerSource(_hintSource ?? "typed here");
        UpdateServerHint(_hintSource ?? App.ServerSource);
        return true;
    }

    public async Task<ApiResult> SubmitToken(string token)
    {
        if (_busy) return null;
        ClearError();
        token = (token ?? "").Trim();
        if (token.Length == 0)
        {
            ShowError(ApiOutcome.Refused, ShellErrors.NoToken);
            return null;
        }
        if (!UseServer()) return null;
        SetBusy(true, $"Checking your token on {ShellServer.Describe(App.Api.BaseUrl)}…");
        // Signing in swaps the pasted token for a fresh one (POST /auth/renew): the pasted copy stops working. A server
        // without that route (404) gets the older check, GET /me, and the pasted token is kept.
        var r = await App.Api.Renew(token);
        string route = "POST " + ShellApi.RenewPath;
        if (r.Http == 404 && IsInstanceValid(this) && IsInsideTree() && App.Screen == this)
        {
            r = await App.Api.Me(token);
            route = null;
        }
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        SetBusy(false, "");
        LastOutcome = r.Outcome;
        if (r.IsOk) App.SignedIn(route == null ? token : ShellApi.Str(r.Body, "token"), r, null, route);
        else ShowError(r);
        return r;
    }

    /// <summary>Opens Discord sign-in for the typed server in the browser and shows the code field. Sends nothing
    /// from the shell. Returns the address opened, or null when the server address is not valid.</summary>
    public string StartDiscord()
    {
        if (_busy) return null;
        ClearError();
        if (!UseServer()) return null;
        string url = App.Api.DiscordStartUrl;
        var opened = OS.ShellOpen(url);
        if (opened != Error.Ok) DisplayServer.ClipboardSet(url);
        // The live server's address is never printed: if no browser opens, the link goes to the clipboard instead.
        ShowDiscordCode(opened == Error.Ok
            ? $"Discord opened for {ShellServer.Label(App.Api.BaseUrl)} in your browser. Approve Second Crown there, then enter the 8-character code shown on the page."
            : ShellServer.IsLive(App.Api.BaseUrl)
                ? "Could not open a browser. The Discord sign-in link was copied: paste it into your browser, then enter the 8-character code shown on the page."
                : $"Could not open a browser. Open {url} yourself, then enter the 8-character code shown on the page.");
        return url;
    }

    private void ShowDiscordCode(string hint)
    {
        _discordCodeRow.Visible = true;
        _discordHint.Text = hint;
        _discordHint.Visible = true;
        SetDiscordStep(DiscordStepCode);
        _discordCode.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>Swaps the one-time code from the Discord page for a login token (POST /auth/discord/desktop).</summary>
    public async Task<ApiResult> SubmitDiscordCode(string code)
    {
        if (_busy) return null;
        ClearError();
        code = (code ?? "").Trim();
        if (code.Length == 0)
        {
            ShowError(ApiOutcome.Refused, ShellErrors.NoCode);
            if (_discordCodeRow.Visible) _discordCode.GrabFocus();
            return null;
        }
        if (!UseServer()) return null;
        SetBusy(true, $"Checking your Discord code with {ShellServer.Describe(App.Api.BaseUrl)}…");
        SetDiscordStep(DiscordStepChecking);
        var r = await App.Api.DiscordDesktop(code);
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        SetBusy(false, "");
        LastOutcome = r.Outcome;
        if (r.IsOk) App.SignedIn(ShellApi.Str(r.Body, "token"), r, "discord", "POST " + ShellApi.DiscordDesktopPath);
        else
        {
            SetDiscordStep(DiscordStepRetry);
            ShowError(r);
        }
        return r;
    }

    public async Task<ApiResult> SubmitGuest(string name)
    {
        if (_busy) return null;
        ClearError();
        if (!UseServer()) return null;
        name = (name ?? "").Trim();
        if (name.Length == 0) name = "Guest";
        SetBusy(true, $"Asking {ShellServer.Describe(App.Api.BaseUrl)} for a guest account…");
        var r = await App.Api.Guest(name);
        if (!IsInstanceValid(this) || !IsInsideTree() || App.Screen != this) return r;
        SetBusy(false, "");
        LastOutcome = r.Outcome;
        if (r.IsOk) App.SignedIn(ShellApi.Str(r.Body, "token"), r, "guest");
        else ShowError(r);
        return r;
    }
}
