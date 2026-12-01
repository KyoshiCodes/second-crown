using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Which guild service the shell talks to (partial <see cref="Main"/>): the in-process stub or the HTTP adapter
/// (<see cref="RemoteGuildService"/> over <see cref="HttpGuildTransport"/>), chosen by <see cref="GuildServiceConfig"/>
/// (launch flag › SC_GUILD_URL › user://guild_service.json › local stub) and switchable in Staff ▸ Server.
///
///   Fallback  if the server gives nothing usable on the first fetch, a toast says so and, when fallbackToLocal is on
///             (the default), the session continues on the local stub (guild.json). With it off the shell stays on
///             HTTP, shows "Unavailable" and retries every 5 s; the first good reply reconnects.
///   Losing the server mid-session never switches guilds: the last confirmed view stays and fetches keep retrying.
/// </summary>
public partial class Main
{
    private GuildServiceConfig _guildConfig;
    private bool _guildOpening;
    private RemoteGuildService _guildFellBack; // failed HTTP selection, kept for the diagnostic text
    private LineEdit _guildUrlEdit;
    private Label _guildServiceLabel;
    private Button _guildFallbackButton;
    private VBoxContainer _serverGuildView;    // Staff ▸ Server ▸ Guild service

    private static string GuildConfigOnDisk => ProjectSettings.GlobalizePath(GuildServiceConfig.FilePath);

    public override void _ExitTree()
    {
        if (_guildService is RemoteGuildService remote) remote.Dispose();
    }

    /// <summary>The service choice. Live runs read flags / env / file once; batch runs get the in-memory default.</summary>
    private GuildServiceConfig GuildConfig => _guildConfig ??= MainMenu.IsBoardBatch(OS.GetCmdlineUserArgs())
        ? new GuildServiceConfig()
        : GuildServiceConfig.Resolve(OS.GetCmdlineUserArgs(), GuildConfigOnDisk);

    /// <summary>A text field has the keyboard (board shortcuts and arrow panning stay off).</summary>
    private bool TextFieldFocused => _nameEdit?.HasFocus() == true || _guildUrlEdit?.HasFocus() == true
        || _serverTokenEdit?.HasFocus() == true;

    /// <summary>The stub a session falls back to: guild.json for live runs, memory for batch runs.</summary>
    private LocalGuildService LocalGuildFallback() => _guildLive
        ? FileGuildService()
        : new LocalGuildService(new MemoryGuildStore(), () => ClockNow);

    /// <summary>
    /// After the first fetch from an HTTP service: when the server gave nothing usable, warn and (if allowed) open the
    /// local stub instead. True when it switched.
    /// </summary>
    private async Task<bool> FallBackIfUnreachable(IGuildService service, GuildReply first)
    {
        if (first?.Status != GuildReplyStatus.Unavailable || service is not RemoteGuildService { Unreachable: true } remote) return false;
        if (remote.SignInRefused || GameTokenRefused)
        {
            if (!GameTokenRefused)
                _hud.Toast("Server sign-in required", "Open You to sign in with Guest or Token.", false);
            return false;
        }
        GD.PushWarning($"Guild server: {remote.LastError}");
        if (!GuildConfig.FallbackToLocal)
        {
            _hud.Toast($"Guild HTTP · {remote.FailureCaption}", "Keeping HTTP. Retrying the guild connection.", false);
            return false;
        }
        _guildFellBack = remote;
        _hud.Toast("Using local stub", $"Guild HTTP · {remote.FailureCaption}. Guild and raids are local this session.", null);
        await OpenGuild(LocalGuildFallback());
        return true;
    }

    /// <summary>Short status for the feedback line and the Server tab.</summary>
    private string GuildServiceLine()
    {
        if (_guildService is RemoteGuildService r)
            return GameTokenRefused ? "HTTP · sign-in paused"
                : r.Unreachable ? $"HTTP · {r.FailureCaption} · retrying"
                : r.EverConnected ? $"HTTP connected · {Host(r.Endpoint)}{(ActiveSession != null ? " · token" : "")}"
                : $"HTTP connecting · {Host(r.Endpoint)}";
        if (_guildFellBack != null) return $"Local fallback · {_guildFellBack.FailureCaption}";
        return GuildConfig.InvalidUrlSource != null ? "Local stub · invalid HTTP URL" : "Local stub · this device";
    }

    private static string GuildRetryNote(IGuildService service, string message) =>
        service is RemoteGuildService { SignInRefused: true } ? "Sign-in refused (401) · open You"
        : service is RemoteGuildService { FailureCaption: { } caption } ? $"{caption} · retrying" : message;

    private string GuildConnectionDetails()
    {
        var remote = _guildService as RemoteGuildService ?? _guildFellBack;
        string details = $"Configured: {(GuildConfig.Http ? GuildConfig.BaseUrl : "Local stub")} ({GuildConfig.Source})";
        if (GuildConfig.InvalidUrlSource is { } invalid) details += $"\nInvalid HTTP base URL from {invalid}.";
        if (remote?.LastError is { } error) details += $"\n{error}";
        if (GameTokenRefused) details += $"\n{_gameSessionProblem}";
        details += _gameSession == null ? "\nGame token: none (requests carry the profile id as actor)"
            : $"\nGame token: {_gameSession.AccountId} for {Host(_gameSession.BaseUrl)}{(ActiveSession != null ? " (sent)" : " (not sent)")}";
        return details;
    }

    private static string Host(string url) => System.Uri.TryCreate(url, System.UriKind.Absolute, out var u) ? u.Authority : url;

    // ---------------------------------------------------------------- Staff ▸ Server

    /// <summary>Rows in Staff ▸ Server: current service, base URL, Use HTTP / Use local, Oracle URL, fallback switch.</summary>
    private void BuildGuildServiceRows(VBoxContainer page)
    {
        _guildServiceLabel = UiTheme.Caption();
        _guildServiceLabel.Name = "GuildServiceLabel";
        _guildServiceLabel.ClipText = true;
        _guildServiceLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _guildServiceLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        page.AddChild(_guildServiceLabel);

        var urlRow = GameHud.Row(page);
        _guildUrlEdit = new LineEdit
        {
            Name = "GuildUrl",
            PlaceholderText = GuildServiceConfig.DefaultUrl,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CaretBlink = true,
            SelectAllOnFocus = true,
            ContextMenuEnabled = true,
            TooltipText = "HTTP base URL for guild and raids. Example: http://localhost:8790\nEnter applies.",
        };
        _guildUrlEdit.AddThemeFontSizeOverride("font_size", UiTheme.Small);
        _guildUrlEdit.AddThemeColorOverride("font_color", UiTheme.Text);
        _guildUrlEdit.AddThemeColorOverride("font_placeholder_color", new Color(UiTheme.Dim, 0.6f));
        _guildUrlEdit.AddThemeColorOverride("caret_color", UiTheme.Gold);
        _guildUrlEdit.AddThemeStyleboxOverride("normal", EditBox(new Color(UiTheme.Gold, 0.28f)));
        _guildUrlEdit.AddThemeStyleboxOverride("focus", EditBox(UiTheme.Gold));
        _guildUrlEdit.TextSubmitted += _ => { _guildUrlEdit.ReleaseFocus(); UseGuildHttp(); };
        _guildUrlEdit.GuiInput += e =>
        {
            if (e is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
            _guildUrlEdit.Text = GuildConfig.BaseUrl;
            _guildUrlEdit.ReleaseFocus();
            _guildUrlEdit.AcceptEvent();
        };
        urlRow.AddChild(_guildUrlEdit);
        var oracle = Btn(urlRow, () => _guildUrlEdit.Text = GuildServiceConfig.OracleUrl,
            "Fills the Oracle address. Guild and raid API support is required to connect.", "Oracle");
        oracle.Name = "GuildUrlOracle";
        oracle.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        oracle.CustomMinimumSize = new Vector2(64f, 0f);
        oracle.Alignment = HorizontalAlignment.Center;

        var useRow = GameHud.Row(page);
        Btn(useRow, UseGuildHttp, "button only · talks to the server at the URL above (saved in guild_service.json)", "Use HTTP").Name = "GuildUseHttp";
        Btn(useRow, UseGuildLocal, "button only · back to the in-process stub on guild.json", "Use local stub").Name = "GuildUseLocal";
        _guildFallbackButton = Btn(page, ToggleGuildFallback,
            "Use the local stub if the first HTTP guild fetch fails. An established HTTP session stays on HTTP and retries.");
        _guildFallbackButton.Name = "GuildFallback";
        _guildUrlEdit.Text = GuildConfig.BaseUrl;
        RefreshGuildServiceUi();
    }

    private void RefreshGuildServiceUi()
    {
        if (_guildServiceLabel == null) return;
        var c = GuildConfig;
        string line = _guildService == null ? (c.Http ? "HTTP · waiting to connect" : "Local stub · this device") : GuildServiceLine();
        _guildServiceLabel.Text = line;
        _guildServiceLabel.AddThemeColorOverride("font_color",
            GameTokenRefused || _guildService is RemoteGuildService { Unreachable: true } ? GameHud.RefuseColor
                : _guildFellBack != null || c.InvalidUrlSource != null ? UiTheme.Gold : UiTheme.Text);
        _guildServiceLabel.TooltipText = $"{line}\n{GuildConnectionDetails()}";
        _guildFallbackButton.Text = $"Fallback on connect · {(c.FallbackToLocal ? "On" : "Off")}";
    }

    /// <summary>Staff ▸ Server ▸ Use HTTP: switch to the URL in the box now and remember it.</summary>
    private void UseGuildHttp()
    {
        if (GuildSwitchBlocked()) return;
        if (GuildServiceConfig.CleanUrl(_guildUrlEdit.Text) is not { } url)
        {
            _hud.Toast("Invalid HTTP base URL", "Use an HTTP(S) address such as http://localhost:8790", false);
            return;
        }
        var c = GuildConfig;
        c.Http = true;
        c.BaseUrl = url;
        _guildUrlEdit.Text = url;
        SwitchGuildService(HttpGuildService(c));
    }

    /// <summary>Staff ▸ Server ▸ Use local stub.</summary>
    private void UseGuildLocal()
    {
        if (GuildSwitchBlocked()) return;
        GuildConfig.Http = false;
        SwitchGuildService(LocalGuildFallback());
    }

    private void ToggleGuildFallback()
    {
        GuildConfig.FallbackToLocal = !GuildConfig.FallbackToLocal;
        if (_guildLive && !GuildConfig.Save(GuildConfigOnDisk))
            _hud.Toast("Fallback changed for this session", "Could not write guild_service.json.", false);
        RefreshGuildServiceUi();
    }

    private bool GuildSwitchBlocked()
    {
        if (_gameSigningIn)
        {
            _hud.Toast("Checking server sign-in", "Switch services once the sign-in reply arrives.", null);
            return true;
        }
        if (_guildReportingStores)
        {
            _hud.Toast("Store report pending", "Switch services after the store report returns.", null);
            return true;
        }
        if (!_researchSpending && _researchPending.Length == 0 && _guildPending.Length == 0 && _raidPending.Length == 0) return false;
        _hud.Toast("Waiting for the current action", "Switch services once the reply arrives.", null);
        return true;
    }

    private void SwitchGuildService(IGuildService next)
    {
        GuildConfig.InvalidUrlSource = null;
        _hud.ClearToast();
        if (_guildLive && !GuildConfig.Save(GuildConfigOnDisk))
            _hud.Toast("Guild service changed for this session", "Could not write guild_service.json.", false);
        SaveGuildOnLeave(); // store the stub's guild and ledger before leaving it
        _guildFellBack = null;
        _ = OpenGuild(next);
    }
}
