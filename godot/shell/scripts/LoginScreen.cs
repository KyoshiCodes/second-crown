using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// scenes/login.tscn: a centred WoW-style modal on the backdrop. Two ways in, both through routes the Node server has:
///   * Token: paste a game token, checked with GET /me (Bearer). 401 = wrong token.
///   * Guest: POST /guest?name=… makes a guest account and hands back its token.
/// Either way the shell keeps only the token; the server decides who it is.
/// Errors name the cause: wrong token, server unavailable (no reply / timeout / 5xx / bad address), or a refusal
/// such as the daily guest cap.
/// </summary>
public partial class LoginScreen : Control
{
    public ShellApp App { get; set; }

    private LineEdit _server, _token, _guestName;
    private Button _signIn, _guest, _mode, _reveal;
    private PanelContainer _errorBox;
    private Label _errorTitle, _errorBody, _status;

    /// <summary>Outcome of the last attempt (read by the self-check).</summary>
    public ApiOutcome? LastOutcome { get; private set; }

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var card = new PanelContainer { Name = "LoginCard", ThemeTypeVariation = "Modal" };
        center.AddChild(card);
        var col = ShellTheme.Column(10);
        col.CustomMinimumSize = new Vector2(420f, 0f);
        card.AddChild(col);

        var head = ShellTheme.RowBox(12);
        head.AddChild(new Crest { MarkScale = 1.3f });
        var titles = ShellTheme.Column(0);
        titles.AddChild(ShellTheme.Text("Second Crown", "Title"));
        titles.AddChild(ShellTheme.Text("Sign in to your hold", "Dim"));
        head.AddChild(titles);
        col.AddChild(head);
        col.AddChild(new HSeparator());

        col.AddChild(ShellTheme.Text("SERVER", "Caption"));
        _server = Field("LoginServer", App.Api.BaseUrl, "http://129.153.17.72:8787");
        _server.TooltipText = "The Second Crown server address. Leave /api off.";
        col.AddChild(_server);

        col.AddChild(ShellTheme.Text("GAME TOKEN", "Caption"));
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
        col.AddChild(tokenRow);
        _signIn = ShellTheme.Btn("Sign in", () => _ = SubmitToken(_token.Text), "Primary",
            "Checks the token with the server (GET /me)");
        _signIn.Name = "LoginSubmit";
        _signIn.CustomMinimumSize = new Vector2(0f, 38f);
        col.AddChild(_signIn);

        var or = ShellTheme.RowBox(10);
        or.AddChild(new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        or.AddChild(ShellTheme.Text("or", "Dim"));
        or.AddChild(new HSeparator { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter });
        col.AddChild(or);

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
        var errCol = ShellTheme.Column(2);
        _errorTitle = ShellTheme.Text("", "Bad");
        _errorBody = ShellTheme.Text("", null, wrap: true);
        _errorBody.CustomMinimumSize = new Vector2(380f, 0f);
        errCol.AddChild(_errorTitle);
        errCol.AddChild(_errorBody);
        _errorBox.AddChild(errCol);
        col.AddChild(_errorBox);

        _status = ShellTheme.Text("", "Dim");
        col.AddChild(_status);

        col.AddChild(new HSeparator());
        var foot = ShellTheme.RowBox(8);
        var note = ShellTheme.Text("Your token is kept on this PC only.", "Dim");
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foot.AddChild(note);
        _mode = ShellTheme.Btn("", () => App.ToggleMode(), tooltip: "Switch between the Day and Snowy night styles");
        foot.AddChild(_mode);
        col.AddChild(foot);

        OnModeChanged();
        (_token.Text.Length > 0 ? _signIn : (Control)_token).CallDeferred(Control.MethodName.GrabFocus);
    }

    public void OnModeChanged()
    {
        if (_mode != null) _mode.Text = App.Mode == ShellMode.Day ? "Style: Day" : "Style: Snowy night";
    }

    private static LineEdit Field(string name, string text, string placeholder) => new()
    {
        Name = name,
        Text = text,
        PlaceholderText = placeholder,
        CaretBlink = true,
        SelectAllOnFocus = true,
        CustomMinimumSize = new Vector2(0f, 34f),
    };

    public void PrefillToken(string token)
    {
        if (_token != null) _token.Text = token ?? "";
    }

    public void SetBusy(bool busy, string status)
    {
        _signIn.Disabled = busy;
        _guest.Disabled = busy;
        _server.Editable = !busy;
        _token.Editable = !busy;
        _guestName.Editable = !busy;
        _status.Text = status;
    }

    public void ShowError(ApiOutcome outcome, string message)
    {
        LastOutcome = outcome;
        _errorTitle.Text = outcome switch
        {
            ApiOutcome.SignIn => "Wrong token",
            ApiOutcome.Unavailable => "Server unavailable",
            _ => "Not signed in",
        };
        _errorBody.Text = message;
        _errorBox.Visible = true;
    }

    private void ClearError()
    {
        _errorBox.Visible = false;
        LastOutcome = null;
    }

    /// <summary>Applies the typed server address. False (with an error shown) when it is not a URL.</summary>
    private bool UseServer()
    {
        string url = ShellApi.Normalize(_server.Text);
        if (!ShellApi.IsValidBase(url))
        {
            ShowError(ApiOutcome.Unavailable, "That server address is not valid. Example: http://129.153.17.72:8787");
            return false;
        }
        _server.Text = url;
        App.Api.SetBase(url);
        return true;
    }

    public async Task<ApiResult> SubmitToken(string token)
    {
        ClearError();
        token = (token ?? "").Trim();
        if (token.Length == 0)
        {
            ShowError(ApiOutcome.Refused, "Paste a game token first, or play as a guest.");
            return null;
        }
        if (!UseServer()) return null;
        SetBusy(true, $"Checking the token with {App.Api.BaseUrl}…");
        var r = await App.Api.Me(token);
        if (!IsInstanceValid(this)) return r;
        SetBusy(false, "");
        LastOutcome = r.Outcome;
        if (r.IsOk) App.SignedIn(token, r.Body, null);
        else ShowError(r.Outcome, r.Message);
        return r;
    }

    public async Task<ApiResult> SubmitGuest(string name)
    {
        ClearError();
        if (!UseServer()) return null;
        name = (name ?? "").Trim();
        if (name.Length == 0) name = "Guest";
        SetBusy(true, $"Asking {App.Api.BaseUrl} for a guest account…");
        var r = await App.Api.Guest(name);
        if (!IsInstanceValid(this)) return r;
        SetBusy(false, "");
        LastOutcome = r.Outcome;
        string token = ShellApi.Str(r.Body, "token");
        if (r.IsOk && !string.IsNullOrEmpty(token)) App.SignedIn(token, r.Body, "guest");
        else if (r.IsOk) ShowError(ApiOutcome.Unavailable, "The server answered without a token. Try again.");
        else ShowError(r.Outcome, r.Message);
        return r;
    }
}
