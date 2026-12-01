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
    private string _guildFellBack;             // why this session left HTTP for the stub (null = it did not)
    private LineEdit _guildUrlEdit;
    private Label _guildServiceLabel;
    private Button _guildFallbackButton;
    private VBoxContainer _serverGuildView;    // Staff ▸ Server ▸ Guild service

    private static string GuildConfigOnDisk => ProjectSettings.GlobalizePath(GuildServiceConfig.FilePath);

    /// <summary>The service choice. Live runs read flags / env / file once; batch runs get the in-memory default.</summary>
    private GuildServiceConfig GuildConfig => _guildConfig ??= MainMenu.IsBoardBatch(OS.GetCmdlineUserArgs())
        ? new GuildServiceConfig()
        : GuildServiceConfig.Resolve(OS.GetCmdlineUserArgs(), GuildConfigOnDisk);

    /// <summary>A text field has the keyboard (board shortcuts and arrow panning stay off).</summary>
    private bool TextFieldFocused => _nameEdit?.HasFocus() == true || _guildUrlEdit?.HasFocus() == true;

    private static RemoteGuildService HttpGuildService(GuildServiceConfig c) => new(new HttpGuildTransport(c.BaseUrl, c.TimeoutMs));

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
        GD.PushWarning($"Guild server: {remote.LastError}");
        if (!GuildConfig.FallbackToLocal)
        {
            _hud.Toast("Guild server unreachable", $"{remote.Endpoint} · retrying every 5 s", false);
            return false;
        }
        _guildFellBack = remote.LastError;
        _hud.Toast("Guild server unreachable", $"{remote.Endpoint} · using the local guild this session", false);
        await OpenGuild(LocalGuildFallback());
        return true;
    }

    /// <summary>Short status for the feedback line and the Server tab.</summary>
    private string GuildServiceLine()
    {
        if (_guildService is RemoteGuildService r)
            return r.Unreachable ? $"Guild server unreachable · {Host(r.Endpoint)}"
                : r.EverConnected ? $"Guild server · {Host(r.Endpoint)}" : $"Guild server · connecting to {Host(r.Endpoint)}";
        return _guildFellBack != null ? "Guild service · Local (server unreachable)" : "Guild service · Local";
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
            TooltipText = "Guild server base URL, e.g. http://localhost:8790 (local test server) or the Oracle server.\nEnter applies.",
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
        var oracle = Btn(urlRow, () => _guildUrlEdit.Text = GuildServiceConfig.OracleUrl, "button only · puts the Oracle server's address in the box", "Oracle");
        oracle.Name = "GuildUrlOracle";
        oracle.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        oracle.CustomMinimumSize = new Vector2(64f, 0f);
        oracle.Alignment = HorizontalAlignment.Center;

        var useRow = GameHud.Row(page);
        Btn(useRow, UseGuildHttp, "button only · talks to the server at the URL above (saved in guild_service.json)", "Use HTTP").Name = "GuildUseHttp";
        Btn(useRow, UseGuildLocal, "button only · back to the in-process stub on guild.json", "Use local stub").Name = "GuildUseLocal";
        _guildFallbackButton = Btn(page, ToggleGuildFallback, "button only · if the server is unreachable at start, play on the local stub");
        _guildFallbackButton.Name = "GuildFallback";
        _guildUrlEdit.Text = GuildConfig.BaseUrl;
        RefreshGuildServiceUi();
    }

    private void RefreshGuildServiceUi()
    {
        if (_guildServiceLabel == null) return;
        var c = GuildConfig;
        string line = _guildService == null ? c.ModeLabel : GuildServiceLine();
        _guildServiceLabel.Text = line;
        _guildServiceLabel.AddThemeColorOverride("font_color",
            _guildService is RemoteGuildService { Unreachable: true } || _guildFellBack != null ? GameHud.RefuseColor : GuildColor);
        string why = _guildService is RemoteGuildService { LastError: { } e } ? $"\n{e}" : _guildFellBack != null ? $"\nFell back: {_guildFellBack}" : "";
        _guildServiceLabel.TooltipText = $"{line}\nChosen by: {c.Source}{why}";
        _guildFallbackButton.Text = $"Fall back to local if unreachable: {(c.FallbackToLocal ? "on" : "off")}";
    }

    /// <summary>Staff ▸ Server ▸ Use HTTP: switch to the URL in the box now and remember it.</summary>
    private void UseGuildHttp()
    {
        if (GuildServiceConfig.CleanUrl(_guildUrlEdit.Text) is not { } url)
        {
            _hud.Toast("Not a server URL", "Use http://host:port, for example http://localhost:8790", false);
            return;
        }
        var c = GuildConfig;
        c.Http = true;
        c.BaseUrl = url;
        _guildUrlEdit.Text = url;
        SwitchGuildService(HttpGuildService(c), "Guild service · HTTP", url);
    }

    /// <summary>Staff ▸ Server ▸ Use local stub.</summary>
    private void UseGuildLocal()
    {
        GuildConfig.Http = false;
        SwitchGuildService(LocalGuildFallback(), "Guild service · Local", "In-process stub on guild.json");
    }

    private void ToggleGuildFallback()
    {
        GuildConfig.FallbackToLocal = !GuildConfig.FallbackToLocal;
        if (_guildLive) GuildConfig.Save(GuildConfigOnDisk);
        RefreshGuildServiceUi();
    }

    private void SwitchGuildService(IGuildService next, string title, string detail)
    {
        bool saved = !_guildLive || GuildConfig.Save(GuildConfigOnDisk);
        SaveGuildOnLeave(); // store the stub's guild and ledger before leaving it
        _guildFellBack = null;
        _hud.Toast(title, saved ? detail : $"{detail} · this session only (settings not saved)", true);
        _ = OpenGuild(next);
    }
}
