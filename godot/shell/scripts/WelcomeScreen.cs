using Godot;

namespace SecondCrownShell;

/// <summary>
/// First-run welcome (no server saved yet, see <see cref="ShellApp.NeedsWelcome"/>): a centred modal on the login
/// backdrop that says what the shell is in three short lines and asks which server to use before sign-in:
///   * Live    the shared Oracle playtest server (<see cref="ShellServer.LiveUrl"/>), marked recommended. The hint
///             and tooltips name it "Live (Oracle)"; no address is shown here (Settings → Developer info has it)
///   * Local   a test server on this PC (<see cref="ShellServer.LocalUrl"/>, <c>node server/index.mjs</c>)
///   * Custom  any other http(s) address, typed into a field that appears under the choices
/// Continue saves the choice in the session file (<see cref="ShellApp.ChooseServer"/>) and opens sign-in. Nothing is
/// sent to any server from here; a bad custom address is caught before Continue does anything.
/// </summary>
public partial class WelcomeScreen : Control
{
    public ShellApp App { get; set; }

    /// <summary>The three choices, in the order shown.</summary>
    public enum Choice { Live, Local, Custom }

    private Button _live, _local, _custom, _continue, _mode;
    private LineEdit _customField;
    private Control _customRow;
    private Label _choiceHint, _errorTitle, _errorBody;
    private PanelContainer _errorBox;

    /// <summary>The highlighted choice (Live until the player picks another).</summary>
    public Choice Selected { get; private set; } = Choice.Live;

    /// <summary>The heading of the error box as shown, "" when hidden (read by the self-check).</summary>
    public string ErrorTitle => _errorBox is { Visible: true } ? _errorTitle.Text : "";

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;

        var center = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);
        var card = new PanelContainer { Name = "WelcomeCard", ThemeTypeVariation = "Modal" };
        center.AddChild(card);
        var col = ShellTheme.Column(10);
        col.CustomMinimumSize = new Vector2(460f, 0f);
        card.AddChild(col);

        var head = ShellTheme.RowBox(12);
        head.AddChild(new Crest { MarkScale = 1.3f });
        var titles = ShellTheme.Column(0);
        titles.AddChild(ShellTheme.Text("Welcome to Second Crown", "Title"));
        titles.AddChild(ShellTheme.Text("The new desktop client", "Dim"));
        head.AddChild(titles);
        col.AddChild(head);
        col.AddChild(new HSeparator());

        var intro = ShellTheme.Column(4);
        intro.Name = "WelcomeIntro";
        foreach (string line in new[]
        {
            "Your hold lives on a Second Crown server. This client shows it: stores, research, the bank, and more.",
            "Pick the server to connect to before you sign in.",
            "You can change this any time in Settings.",
        })
            intro.AddChild(ShellTheme.Text(line, null, wrap: true));
        if (App.TakeWelcomeNote() is { } firstRunNote) intro.AddChild(firstRunNote);
        col.AddChild(intro);

        col.AddChild(ShellTheme.Text("Server", "FieldLabel"));
        var choices = ShellTheme.RowBox(8);
        var group = new ButtonGroup { AllowUnpress = false };
        Button Option(string name, string text, Choice choice, string tooltip)
        {
            var b = ShellTheme.Btn(text, () => Pick(choice), "StyleChoice", tooltip);
            b.Name = name;
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            b.CustomMinimumSize = new Vector2(0f, 40f);
            choices.AddChild(b);
            return b;
        }
        _live = Option("WelcomeLive", "Live", Choice.Live, "Live (Oracle): the shared playtest server");
        _local = Option("WelcomeLocal", "Local", Choice.Local, "Local: a test server on this PC");
        _custom = Option("WelcomeCustom", "Custom", Choice.Custom, "Type another server address");
        col.AddChild(choices);

        var customRow = ShellTheme.RowBox(6);
        customRow.Name = "WelcomeCustomRow";
        _customRow = customRow;
        _customField = new LineEdit
        {
            Name = "WelcomeCustomUrl",
            PlaceholderText = "http://your-server:8787",
            CaretBlink = true,
            SelectAllOnFocus = true,
            CustomMinimumSize = new Vector2(0f, 38f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = "The Second Crown server address. Leave /api off.",
        };
        _customField.TextChanged += _ => { ClearError(); UpdateHint(); };
        _customField.TextSubmitted += _ => Continue();
        customRow.AddChild(_customField);
        col.AddChild(customRow);

        _choiceHint = ShellTheme.Text("", "Dim", wrap: true);
        _choiceHint.Name = "WelcomeHint";
        _choiceHint.MouseFilter = MouseFilterEnum.Pass;
        col.AddChild(_choiceHint);

        _errorBox = new PanelContainer { Name = "WelcomeError", ThemeTypeVariation = "ErrorBox", Visible = false };
        var errCol = ShellTheme.Column(4);
        _errorTitle = ShellTheme.Text("", "ErrorTitle", wrap: true);
        _errorBody = ShellTheme.Text("", null, wrap: true);
        _errorBody.CustomMinimumSize = new Vector2(420f, 0f);
        errCol.AddChild(_errorTitle);
        errCol.AddChild(_errorBody);
        _errorBox.AddChild(errCol);
        col.AddChild(_errorBox);

        _continue = ShellTheme.Btn("Continue to sign in", () => Continue(), "Primary", "Saves this server on this device and opens sign-in");
        _continue.Name = "WelcomeContinue";
        _continue.CustomMinimumSize = new Vector2(0f, 42f);
        col.AddChild(_continue);

        col.AddChild(new HSeparator());
        var foot = ShellTheme.RowBox(8);
        var note = ShellTheme.Text("Nothing is sent until you sign in.", "Dim", wrap: true);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        _mode = ShellTheme.Btn("", () => App.ToggleMode(), tooltip: "Switch between the Day and Snowy night styles");
        _mode.Name = "WelcomeStyle";
        _mode.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_mode);
        col.AddChild(foot);

        Pick(Choice.Live);
        OnModeChanged();
        _continue.CallDeferred(Control.MethodName.GrabFocus);
    }

    public void OnModeChanged()
    {
        if (_mode != null)
        {
            _mode.Text = App.Mode == ShellMode.Day ? "Style: Day" : "Style: Snowy night";
            _mode.TooltipText = SettingsPanel.StyleToggleTooltip(App.Mode);
        }
    }

    /// <summary>Highlights a choice and shows or hides the custom address field. Sends nothing.</summary>
    public void Pick(Choice choice)
    {
        Selected = choice;
        _live.SetPressedNoSignal(choice == Choice.Live);
        _local.SetPressedNoSignal(choice == Choice.Local);
        _custom.SetPressedNoSignal(choice == Choice.Custom);
        _customRow.Visible = choice == Choice.Custom;
        ClearError();
        UpdateHint();
        if (choice == Choice.Custom) _customField.CallDeferred(Control.MethodName.GrabFocus);
    }

    /// <summary>The address the current choice stands for (may be invalid for Custom).</summary>
    public string ChosenUrl => Selected switch
    {
        Choice.Live => ShellServer.LiveUrl,
        Choice.Local => ShellServer.LocalUrl,
        _ => ShellServer.Expand(_customField.Text),
    };

    private void UpdateHint()
    {
        _choiceHint.Text = Selected switch
        {
            Choice.Live => "Live (Oracle) · Recommended. The shared playtest: the web game and other players use this server.",
            Choice.Local => "Local · For testing on this PC. Start it first with node server/index.mjs.",
            _ => ShellApi.IsValidBase(ChosenUrl)
                ? $"{ShellServer.Label(ChosenUrl)} server"
                : "Type the address you were given, e.g. http://your-server:8787.",
        };
        // Server names only: the welcome screen never shows a raw address, not even on hover.
        _choiceHint.TooltipText = ShellApi.IsValidBase(ChosenUrl) ? ServerLink.Meaning(ChosenUrl) : "";
    }

    /// <summary>Saves the choice and opens sign-in. Returns the sign-in screen, or null (with an error shown) when the
    /// custom address is not usable.</summary>
    public LoginScreen Continue()
    {
        string url = ChosenUrl;
        if (!ShellApi.IsValidBase(url))
        {
            ShowError(ShellErrors.Title(ApiOutcome.Unavailable, ApiProblem.BadAddress), ShellErrors.BadAddress);
            _customField.GrabFocus();
            return null;
        }
        bool saved = App.ChooseServer(url, "chosen on the welcome screen");
        var login = App.ShowLogin();
        if (!saved)
            login.ShowError(ApiOutcome.Refused, "This server is used for now, but the choice could not be saved on this device.");
        return login;
    }

    private void ShowError(string title, string message)
    {
        _errorTitle.Text = title;
        _errorBody.Text = message;
        _errorBox.Visible = true;
    }

    private void ClearError()
    {
        if (_errorBox != null) _errorBox.Visible = false;
    }
}
