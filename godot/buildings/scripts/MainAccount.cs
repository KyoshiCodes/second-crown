using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Game server sign-in (partial <see cref="Main"/>): the login token the Oracle / Node server issues, used for guild and
/// raid calls. The profile sign-in (<see cref="MainLogin"/>) only names you on this device; this one proves who you are
/// to the server.
///
///   Token     <see cref="GameSession"/> in user://game_session.json, bound to one server URL. Get one with
///             You ▸ Server ▸ Guest (POST /guest) or paste one from the web game (checked with GET /me).
///   Sending   <see cref="HttpGuildService"/> sets <see cref="RemoteGuildService.AccessToken"/>, so every guild and raid
///             request carries Authorization: Bearer &lt;token&gt;. The token goes only to the server it came from; the
///             local stub and other servers never see it. With no token, requests carry the profile id as "actor".
///   Identity  while the token is in use, your guild id is the server's account id (<see cref="MyGuildId"/>); without
///             one it is the profile id. That same id is your account id on visit cards and presence reports, and
///             raid-defender notices are addressed to it. Requests also carry the profile id as "localId".
///   Refused   a 401 (from GET /me at start or any guild / raid call) marks the token refused: the chip says Refused
///             and the guild shows Unavailable until you sign in again or sign out. Nothing changes silently.
/// </summary>
public partial class Main
{
    private GameSession _gameSession;
    private string _gameSessionProblem;
    private const string RejectedToken = "The server refused this token (401). Use Token to replace it or Forget to sign out.";
    private bool _gameSigningIn;
    private Label _serverAccountLabel;
    private HBoxContainer _serverStatusRow, _serverTokenRow;
    private LineEdit _serverTokenEdit;
    private Button _serverGuestButton, _serverPasteButton, _serverUseTokenButton, _serverCancelTokenButton;
    private Label _loginServer;

    private static string GameSessionOnDisk => ProjectSettings.GlobalizePath(GameSession.FilePath);

    /// <summary>Where sign-in goes: the HTTP guild server when one is chosen, else the Oracle playtest server.</summary>
    private string AccountServerUrl => GuildConfig.Http ? GuildConfig.BaseUrl : GuildServiceConfig.OracleUrl;

    /// <summary>The token is the one the current guild service sends (HTTP, same server).</summary>
    private GameSession ActiveSession =>
        _gameSession != null && _guildService is RemoteGuildService r
            && _gameSession.For(r.Endpoint) && _gameSession.Token == r.AccessToken ? _gameSession : null;

    private bool GameTokenRefused => _gameSessionProblem != null && ActiveSession != null;

    /// <summary>Live runs read user://game_session.json once (batch runs start signed out of the server).</summary>
    private void InitGameSession()
    {
        if (_guildLive) _gameSession = GameSession.Load(GameSessionOnDisk);
    }

    /// <summary>The HTTP adapter for <paramref name="c"/>, carrying the game token when it belongs to that server.</summary>
    private RemoteGuildService HttpGuildService(GuildServiceConfig c)
    {
        var transport = new HttpGuildTransport(c.BaseUrl, c.TimeoutMs);
        var remote = new RemoteGuildService(transport);
        if (_gameSession?.For(c.BaseUrl) == true) remote.AccessToken = _gameSession.Token;
        // The profile id (stable local fallback): while signed in, raid notices for cards shared offline still reach you.
        remote.LocalId = _player?.Id;
        NoteNoticeSource(remote, transport); // MainNotices: defender notices ride on this transport's replies
        return remote;
    }

    /// <summary>
    /// After the first fetch on an HTTP service with a token: confirm the token with GET /me (also refreshes the account
    /// name). Unreachable leaves the token as it is.
    /// </summary>
    private async Task ConfirmGameSession()
    {
        var service = _guildService;
        var session = ActiveSession;
        if (session == null || !_guildLive) return;
        var r = await GameAccountClient.Me(session.BaseUrl, session.Token, GuildConfig.TimeoutMs);
        if (!ReferenceEquals(service, _guildService) || !ReferenceEquals(session, ActiveSession) || !IsInsideTree() || GameTokenRefused) return;
        if (r.Refused)
        {
            PauseGameSession(RejectedToken);
        }
        else if (r.Session is { } account && account.AccountId != session.AccountId)
        {
            PauseGameSession("This token belongs to a different account. Use Token to check it again.");
        }
        else if (r.Session is { } fresh && (fresh.Name != session.Name || fresh.Kind != session.Kind))
        {
            _gameSession = session with { Name = fresh.Name, Kind = fresh.Kind };
            _gameSession.Save(GameSessionOnDisk);
        }
        RefreshServerAccountUi();
    }

    /// <summary>A refused token pauses both surfaces until the player changes or reconnects the session.</summary>
    private void NoteGuildAuth(IGuildService service)
    {
        if (service is RemoteGuildService { SignInRefused: true } && ActiveSession != null && !GameTokenRefused)
            PauseGameSession(RejectedToken);
        else
            RefreshServerAccountUi();
    }

    private void PauseGameSession(string reason)
    {
        _gameSessionProblem = reason;
        _hud.Toast("Server sign-in paused", "Open You to replace or forget the token.", false);
        RefreshServerAccountUi();
        RefreshGuildUi();
        RefreshRaidUi();
    }

    // ---------------------------------------------------------------- UI

    /// <summary>
    /// You tab, one row so the dock stays clear of the board: server state with Guest · Token · Forget. Token swaps the
    /// row for a paste box with Use and ✕ (Esc also goes back).
    /// </summary>
    private void BuildServerAccountUi()
    {
        var head = _serverStatusRow = GameHud.Row(_playerTab);
        head.Name = "ServerStatusRow";
        _serverAccountLabel = UiTheme.Caption();
        _serverAccountLabel.Name = "ServerAccount";
        _serverAccountLabel.ClipText = true; // the dock is 292 px
        _serverAccountLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _serverAccountLabel.VerticalAlignment = VerticalAlignment.Center;
        _serverAccountLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _serverAccountLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        head.AddChild(_serverAccountLabel);
        // Guest while signed out, Forget (sign out of the server) while a token is saved, like Link / Unlink Discord.
        _serverGuestButton = Btn(head, () => { if (_gameSession != null) SignOutOfServer(); else _ = SignInAsGuest(); }, "button only", "Guest");
        _serverGuestButton.Name = "ServerGuest";
        _serverGuestButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        _serverGuestButton.CustomMinimumSize = new Vector2(64f, 0f);
        _serverGuestButton.Alignment = HorizontalAlignment.Center;
        _serverPasteButton = Btn(head, () => ShowTokenRow(true), "button only", "Token");
        _serverPasteButton.Name = "ServerPasteToken";
        _serverPasteButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        _serverPasteButton.CustomMinimumSize = new Vector2(60f, 0f);
        _serverPasteButton.Alignment = HorizontalAlignment.Center;

        var row = _serverTokenRow = GameHud.Row(_playerTab);
        row.Name = "ServerTokenRow";
        row.Visible = false;
        _serverTokenEdit = new LineEdit
        {
            Name = "ServerToken",
            PlaceholderText = "Paste a token",
            Secret = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            CaretBlink = true,
            SelectAllOnFocus = true,
            ContextMenuEnabled = true,
            MaxLength = GameSession.MaxToken + 7,
            TooltipText = "A game token from the web game (Guest or Discord). Enter checks it with the server.",
        };
        _serverTokenEdit.AddThemeFontSizeOverride("font_size", UiTheme.Small);
        _serverTokenEdit.AddThemeColorOverride("font_color", UiTheme.Text);
        _serverTokenEdit.AddThemeColorOverride("font_placeholder_color", new Color(UiTheme.Dim, 0.7f));
        _serverTokenEdit.AddThemeColorOverride("caret_color", UiTheme.Gold);
        _serverTokenEdit.AddThemeStyleboxOverride("normal", EditBox(new Color(UiTheme.Gold, 0.28f)));
        _serverTokenEdit.AddThemeStyleboxOverride("focus", EditBox(UiTheme.Gold));
        _serverTokenEdit.TextSubmitted += text => { _serverTokenEdit.ReleaseFocus(); _ = SignInWithToken(); };
        _serverTokenEdit.GuiInput += e =>
        {
            if (e is not InputEventKey { Pressed: true, Keycode: Key.Escape }) return;
            _serverTokenEdit.AcceptEvent();
            if (!_gameSigningIn) ShowTokenRow(false);
        };
        row.AddChild(_serverTokenEdit);
        _serverUseTokenButton = Btn(row, () => _ = SignInWithToken(), "button only", "Use");
        _serverUseTokenButton.Name = "ServerUseToken";
        _serverUseTokenButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        _serverUseTokenButton.CustomMinimumSize = new Vector2(44f, 0f);
        _serverUseTokenButton.Alignment = HorizontalAlignment.Center;
        var cancel = _serverCancelTokenButton = Btn(row, () => ShowTokenRow(false), "button only", "✕");
        cancel.Name = "ServerTokenCancel";
        cancel.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        cancel.CustomMinimumSize = new Vector2(28f, 0f);
        cancel.Alignment = HorizontalAlignment.Center;
        cancel.TooltipText = "Back · nothing is sent";
    }

    /// <summary>Swaps the server row for the token paste box (true) or back (false, clearing the box).</summary>
    private void ShowTokenRow(bool show)
    {
        if (_serverTokenRow == null) return;
        _serverTokenRow.Visible = show;
        _serverStatusRow.Visible = !show;
        if (show) _serverTokenEdit.GrabFocus();
        else
        {
            _serverTokenEdit.Text = "";
            _serverTokenEdit.ReleaseFocus();
        }
    }

    /// <summary>Short state for the chip, the You tab and the Sign in card: (tag, line, colour, tooltip).</summary>
    private (string Tag, string Line, Color Color, string Tip) ServerAccountState()
    {
        string host = Host(AccountServerUrl);
        var remote = _guildService as RemoteGuildService;
        bool http = _guildService is RemoteGuildService || (_guildService == null && GuildConfig.Http);
        if (_gameSigningIn)
            return ("…", $"Server · signing in to {host}…", UiTheme.Gold, $"Signing in to {AccountServerUrl}");
        if (_gameSession == null)
            return (http ? "Signed out" : "Local", http ? "Server · signed out" : "Local play", UiTheme.Text,
                http ? $"Signed out of {host}. Guild and raids use your profile id. You ▸ Guest or paste a token."
                     : $"Guild and raids are on the local stub. You ▸ Guest signs in to {host}.");
        string who = _gameSession.Name.Length > 0 ? _gameSession.Name : _gameSession.AccountId;
        if (GameTokenRefused)
            return ("Refused", "Server · sign-in paused", GameHud.RefuseColor, _gameSessionProblem);
        if (ActiveSession != null && remote != null)
        {
            if (remote.Unreachable) return ("Offline", "Server · unavailable", UiTheme.Gold, remote.LastError);
            if (_guildOpening || !remote.EverConnected)
                return ("Checking", "Server · checking token", UiTheme.Gold, $"Checking sign-in at {host}.");
            return ("Online", $"Server · {who} ({_gameSession.KindLabel})", GameHud.GainColor,
                $"Signed in to {Host(_gameSession.BaseUrl)} as {who} ({_gameSession.KindLabel}). Guild and raid requests carry your token.");
        }
        return (http ? "Signed out" : "Local", "Server · token on hold", UiTheme.Text,
            $"Token saved for {Host(_gameSession.BaseUrl)}. The guild is not using that server right now, so the token is not sent.");
    }

    private void RefreshServerAccountUi()
    {
        var (tag, line, color, tip) = ServerAccountState();
        _hud?.SetServer(tag, color, tip);
        if (_serverAccountLabel != null)
        {
            _serverAccountLabel.Text = line;
            _serverAccountLabel.TooltipText = tip;
            _serverAccountLabel.AddThemeColorOverride("font_color", color);
            _serverGuestButton.Disabled = _serverPasteButton.Disabled = _serverUseTokenButton.Disabled
                = _serverCancelTokenButton.Disabled = _gameSigningIn;
            _serverTokenEdit.Editable = !_gameSigningIn;
            _serverUseTokenButton.Text = _gameSigningIn ? "Checking…" : "Use";
            _serverGuestButton.Text = _gameSession != null ? "Forget" : "Guest";
            _serverGuestButton.TooltipText = _gameSession != null
                ? "Sign out of the game server · removes the saved token from this device"
                : $"New guest account on {Host(AccountServerUrl)}; guild and raids then use its token";
            _serverPasteButton.TooltipText = $"Paste a game token you already have (web game) · checked with {Host(AccountServerUrl)}";
            _serverUseTokenButton.TooltipText = $"Check the pasted token with {Host(AccountServerUrl)} and use it";
        }
        if (_loginServer != null)
        {
            _loginServer.Text = line;
            _loginServer.TooltipText = tip;
            _loginServer.AddThemeColorOverride("font_color", color);
        }
    }

    // ---------------------------------------------------------------- sign in / out

    private Task SignInAsGuest() => SignIn(url => GameAccountClient.Guest(url, _player?.Name ?? "Guest", GuildConfig.TimeoutMs));

    private Task SignInWithToken()
    {
        if (GameSession.CleanToken(_serverTokenEdit.Text) == null)
        {
            _hud.Toast("No token", "Paste the token as one line with no spaces.", false);
            return Task.CompletedTask;
        }
        string token = _serverTokenEdit.Text;
        return SignIn(url => GameAccountClient.Me(url, token, GuildConfig.TimeoutMs));
    }

    /// <summary>Gets a session from the server, saves it, then reconnects the guild over HTTP with the token.</summary>
    private async Task SignIn(System.Func<string, Task<GameSignIn>> ask)
    {
        if (_gameSigningIn || GuildSwitchBlocked()) return;
        string url = AccountServerUrl;
        _gameSigningIn = true;
        RefreshServerAccountUi();
        RefreshGuildUi();
        RefreshRaidUi();
        var r = await ask(url);
        _gameSigningIn = false;
        if (!IsInsideTree()) return;
        RefreshServerAccountUi();
        RefreshGuildUi();
        RefreshRaidUi();
        if (r.Session == null)
        {
            _hud.Toast(r.Refused ? "Token refused" : "Sign-in failed", r.Error, false);
            return;
        }
        if (GuildSwitchBlocked()) return;
        bool saved = !_guildLive || r.Session.Save(GameSessionOnDisk);
        _gameSession = r.Session;
        ShowTokenRow(false);
        ReconnectGuildForAccount(url);
        string who = r.Session.Name.Length > 0 ? r.Session.Name : r.Session.AccountId;
        _hud.Toast($"Signed in to {Host(url)}", saved ? $"{who} ({r.Session.KindLabel})" : $"{who} · signed in for this run only", saved);
    }

    /// <summary>You ▸ Forget: drops the token. An HTTP guild reconnects without it (the profile id is the actor again).</summary>
    private void SignOutOfServer()
    {
        if (_gameSession == null || GuildSwitchBlocked()) return;
        if (_guildLive && !GameSession.Delete(GameSessionOnDisk))
        {
            _hud.Toast("Not signed out", "Could not remove game_session.json.", false);
            return;
        }
        bool wasActive = ActiveSession != null;
        _gameSession = null;
        _gameSessionProblem = null;
        if (wasActive) ReconnectGuildForAccount(GuildConfig.BaseUrl);
        RefreshServerAccountUi();
        _hud.Toast("Signed out of the server", "Guild and raids now use your profile id.", null);
    }

    /// <summary>Reopens the HTTP guild at <paramref name="url"/> so the new token (or none) and guild id apply.</summary>
    private void ReconnectGuildForAccount(string url)
    {
        var c = GuildConfig;
        c.Http = true;
        c.BaseUrl = url;
        if (_guildUrlEdit != null) _guildUrlEdit.Text = url;
        SwitchGuildService(HttpGuildService(c));
        RefreshServerAccountUi();
    }
}
