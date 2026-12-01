using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The guild kingdom (partial <see cref="Main"/>): a thin client of a server-authoritative <see cref="IGuildService"/>.
///
///   Authority  the service owns the guild. This shell holds only the last <see cref="GuildView"/> the service
///              confirmed (read-only: no method on it changes anything). Found, donate, build and unlock are requests;
///              the tab redraws from the view in the reply, never from a local guess. <see cref="GuildView.Can"/> only
///              greys buttons out. Replies with an older revision than ours are ignored.
///   Service    <see cref="CreateGuildService"/> is the swap point: <see cref="LocalGuildService"/> in-process, on
///              user://guild.json (live) or in memory (batch runs), or the HTTP adapter <see cref="RemoteGuildService"/>
///              speaking <see cref="GuildApi"/> / <see cref="GuildWire"/> JSON (MainGuildServer, Staff ▸ Server).
///   Time       the service stamps builds with its own clock (absolute Unix ms). When a build's finish time passes on
///              the shared clock, this asks the service, which finishes it; otherwise it fetches every 5 s.
///   Presence   the service keeps each member's last active time and current action; this reports yours (on your
///              board, in the guild hold, visiting someone) and shows the others' in the hold card and roster tooltip.
///   Ranks      you are the Guild Master; Bryn (Officer) and Odo (Member) are local stand-ins so ranked actions can be
///              tried on one machine. "Act as" picks who presses the buttons; the service decides what each rank may
///              do. A real server takes the actor from the session instead.
///   Treasury   The service pays a donation from its own copy of your home stores (the Node server keeps it in
///              stores.json; the stub in memory). This shell reports the strip's four totals (on the 5 s sync and just
///              before a donation, when they changed), asks, and debits the strip only after an Ok reply. A refusal
///              because the service counts too little shows what it counts. Halls and tiers are paid from the treasury.
///   Visits     while you look around another kingdom, guild changes are refused here, and the service refuses any
///              actor who is not on the roster.
///   Modifiers  the guild's own <see cref="KingdomModifierSnapshot"/> (<see cref="Guild.Snapshot"/>) is combined with the
///              board's in <see cref="PublishKingdom"/> (<see cref="KingdomModifierSnapshot.Combine"/>), so the hero gets
///              one snapshot; Hero ▸ Kingdom lists the guild part in teal.
///   Hold       Halls ▸ View guild hold draws the guild kingdom on its own board (MainVisit), with tier pips.
///   Raids      Guild ▸ Raid declares asynchronous PvP raids through the same service (MainRaid, IRaidService).
/// Batch runs never read or write guild.json (their service keeps the guild in memory), so their numbers stay the
/// board's alone; `-- --guild` opens its own file-backed service on a disposable file.
/// </summary>
public partial class Main
{
    private const string DefaultGuildPath = "user://guild.json";
    /// <summary>Seconds between routine fetches (the stub also stores the guild on a fetch at least every 15 s).</summary>
    private const float GuildSyncEvery = 5f;
    /// <summary>Guild text: light teal, readable on the walnut day card and the slate night card.</summary>
    internal static readonly Color GuildColor = new(0.55f, 0.90f, 0.84f);

    private string _guildPath = DefaultGuildPath;
    private bool _guildLive;                // reads / writes guild.json (off in batch runs except --guild)
    private bool _guildSaveBlocked;         // the service is unavailable or could not load the guild
    private IGuildService _guildService;
    private GuildView _guild;               // last view the service confirmed (null = no guild)
    private bool _guildBusy;                // a request is in flight
    private bool _guildDonating;            // a donation is out: the strip is debited when its reply arrives
    private bool _guildReportingStores;
    private long _guildDueRetryAt;          // shared-clock ms before asking again about a due build
    private long _guildViewReceivedAt;
    private string _guildPresence = "on their board";
    private bool _guildPresencePending;
    private string _guildActor;             // member id pressing the buttons
    private int _guildHall;                 // index into Guild.Halls (Halls view)
    private float _guildSyncTimer;
    private string _guildNote = "";
    private string _guildStatus = "", _guildPending = "";
    private string _storesReportedFor;          // whose stores the service last confirmed to us
    private Dictionary<string, long> _storesReported; // what it counted then (a report or a donate reply)
    private Color _guildStatusColor;
    private bool _guildPersisted = true;

    private VBoxContainer _guildPage, _guildMainView, _guildHallsView, _visitView;
    private Button _guildFoundButton, _guildActorButton, _guildTierButton, _guildHallButton, _guildBuildButton, _guildHoldButton;
    private readonly Button[] _donateButtons = new Button[4];
    private Label _guildHeader, _guildTierLabel, _guildBuildLabel, _guildBonus, _guildFeedback;
    private RichTextLabel _guildTreasury, _guildHallText;
    private ProgressBar _guildBuildBar;

    private string GuildFileOnDisk => ProjectSettings.GlobalizePath(_guildPath);
    private string GuildHex => UiTheme.Hex(GuildColor);

    /// <summary>Your id in the guild: the server account while its token is in use (MainAccount), else the profile id.</summary>
    private string MyGuildId => ActiveSession?.AccountId ?? _player?.Id ?? "me";
    private long GuildNow => _guildService?.Remote == true && _guild is { } view
        ? view.ServerUnixMs + (ClockNow - _guildViewReceivedAt) : ClockNow;

    /// <summary>The guild's snapshot for <see cref="PublishKingdom"/> (null when you have no guild).</summary>
    private KingdomModifierSnapshot GuildSnapshot() => _guild?.Snapshot();

    // ---------------------------------------------------------------- setup

    /// <summary>Called from BuildUi after the Hero tab (so every earlier tab keeps its index).</summary>
    private void BuildGuildUi()
    {
        var args = OS.GetCmdlineUserArgs();
        _guildLive = !MainMenu.IsBoardBatch(args);

        var page = _guildPage = _hud.AddTab("Guild");
        page.Name = "GuildPage";
        var views = GameHud.Row(page);
        views.AddThemeConstantOverride("separation", 2);
        _guildMainView = new VBoxContainer { Name = "GuildMain" };
        _guildHallsView = new VBoxContainer { Name = "GuildHalls", Visible = false };
        _visitView = BuildVisitView(); // MainVisit
        _raidView = BuildRaidView();   // MainRaid
        var all = new[] { _guildMainView, _guildHallsView, _visitView, _raidView };
        var group = new ButtonGroup();
        void View(string title, string name, VBoxContainer show)
        {
            var b = UiTheme.Button(views, title, () =>
            {
                foreach (var v in all) v.Visible = v == show;
                if (show == _visitView)
                {
                    ScanVisitSources();
                    RefreshVisitView();
                }
                if (show == _raidView)
                {
                    RefreshRaidUi();
                    if (!_raidBusy) SyncRaids();
                }
                RefreshGuildUi();
            }, fill: true);
            if (show == _raidView) _raidViewButton = b;
            b.Name = name;
            b.Alignment = HorizontalAlignment.Center;
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.SetPressedNoSignal(show == _guildMainView);
            b.AddThemeFontSizeOverride("font_size", UiTheme.Small);
            CompactButton(b);
        }
        View("Treasury", "GuildMainView", _guildMainView);
        View("Halls", "GuildHallsView", _guildHallsView);
        View("Visit", "GuildVisitView", _visitView);
        View("Raid", "GuildRaidView", _raidView);
        foreach (var v in all)
        {
            v.AddThemeConstantOverride("separation", 3);
            page.AddChild(v);
        }

        // ---- Guild: header, act-as, donations, treasury + bonus + log, tier
        var main = _guildMainView;
        main.AddThemeConstantOverride("separation", 1);
        _guildHeader = UiTheme.Caption("", UiTheme.Small);
        _guildHeader.Name = "GuildHeader";
        _guildHeader.ClipText = true;
        _guildHeader.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _guildHeader.AddThemeColorOverride("font_color", GuildColor);
        main.AddChild(_guildHeader);

        var actors = GameHud.Row(main);
        _guildFoundButton = Btn(actors, FoundGuild, "button only", "Found guild");
        _guildFoundButton.Name = "GuildFound";
        _guildFoundButton.Alignment = HorizontalAlignment.Center;
        _guildFoundButton.TooltipText = "Start a local guild with you as Guild Master (saved to guild.json).";
        UiTheme.AccentButton(_guildFoundButton);
        CompactButton(_guildFoundButton);
        _guildActorButton = Btn(actors, CycleGuildActor, "button only");
        _guildActorButton.Name = "GuildActor";
        _guildActorButton.Alignment = HorizontalAlignment.Center;
        CompactButton(_guildActorButton);

        var donations = GameHud.Row(main);
        donations.AddThemeConstantOverride("separation", 2);
        for (int i = 0; i < GameCore.Guild.Stores.Length; i++)
        {
            string store = GameCore.Guild.Stores[i];
            var b = Btn(donations, () => DonateToGuild(store), "button only", $"+{GameCore.Guild.DonateStep} {store}");
            b.Name = $"GuildDonate{store}";
            b.Alignment = HorizontalAlignment.Center;
            b.AddThemeFontSizeOverride("font_size", UiTheme.Small);
            b.AddThemeColorOverride("font_color", GameHud.StoreColor(store));
            b.ClipText = false; // "+25 Stone" stays whole: four content-sized buttons share the row
            b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            CompactButton(b);
            foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed" })
                if (b.GetThemeStylebox(state) is StyleBoxFlat box) box.ContentMarginLeft = box.ContentMarginRight = 2f;
            _donateButtons[i] = b;
        }

        _guildTreasury = HeroText("GuildTreasury", 16f);
        _guildTreasury.AutowrapMode = TextServer.AutowrapMode.Off;
        _guildTreasury.MouseFilter = Control.MouseFilterEnum.Pass;
        main.AddChild(_guildTreasury);

        _guildBonus = UiTheme.Caption();
        _guildBonus.Name = "GuildBonus";
        _guildBonus.ClipText = true;
        _guildBonus.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _guildBonus.MouseFilter = Control.MouseFilterEnum.Pass;
        _guildBonus.AddThemeColorOverride("font_color", GuildColor);
        main.AddChild(_guildBonus);

        var tierRow = GameHud.Row(main);
        tierRow.AddThemeConstantOverride("separation", 6);
        _guildTierButton = Btn(tierRow, UnlockGuildTier, "button only", "Unlock tier 2");
        _guildTierButton.Name = "GuildUnlockTier";
        _guildTierButton.Alignment = HorizontalAlignment.Center;
        _guildTierButton.CustomMinimumSize = new Vector2(108f, 0f);
        _guildTierButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        CompactButton(_guildTierButton);
        _guildTierLabel = UiTheme.Caption("", UiTheme.Small);
        _guildTierLabel.ClipText = true;
        _guildTierLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _guildTierLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _guildTierLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        tierRow.AddChild(_guildTierLabel);

        // ---- Halls: pick a hall, build / upgrade with a progress bar, the list, view the hold
        var halls = _guildHallsView;
        var pick = GameHud.Row(halls);
        var prev = UiTheme.Button(pick, "◂", () => CycleGuildHall(-1), "button only");
        prev.Alignment = HorizontalAlignment.Center;
        prev.CustomMinimumSize = new Vector2(26f, 0f);
        _guildHallButton = Btn(pick, () => CycleGuildHall(1), "button only");
        _guildHallButton.Name = "GuildHallPick";
        _guildHallButton.Alignment = HorizontalAlignment.Center;
        prev.TooltipText = "Previous hall";
        _guildHoldButton = Btn(pick, ToggleGuildHold, "button only", "View hold");
        _guildHoldButton.Name = "GuildViewHold";
        _guildHoldButton.Alignment = HorizontalAlignment.Center;
        _guildHoldButton.SizeFlagsStretchRatio = 0.6f;
        _guildHoldButton.TooltipText = "Look at the guild hold: its Guildhall and every hall, with gold pips for tiers.";

        var buildRow = GameHud.Row(halls);
        buildRow.AddThemeConstantOverride("separation", 6);
        _guildBuildButton = Btn(buildRow, StartGuildBuild, "button only", "Build");
        _guildBuildButton.Name = "GuildBuild";
        _guildBuildButton.Alignment = HorizontalAlignment.Center;
        _guildBuildButton.CustomMinimumSize = new Vector2(96f, 0f);
        _guildBuildButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        UiTheme.AccentButton(_guildBuildButton);
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 1);
        buildRow.AddChild(cell);
        _guildBuildLabel = UiTheme.Caption("", UiTheme.Small);
        _guildBuildLabel.ClipText = true;
        _guildBuildLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _guildBuildLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        cell.AddChild(_guildBuildLabel);
        _guildBuildBar = Bar(GuildColor, 6f);
        cell.AddChild(_guildBuildBar);

        _guildHallText = HeroText("GuildHallText", 34f);
        _guildHallText.ScrollActive = true;
        _guildHallText.MouseFilter = Control.MouseFilterEnum.Stop;
        _guildHallText.MouseForcePassScrollEvents = false;
        _guildHallText.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        halls.AddChild(_guildHallText);
        _guildFeedback = UiTheme.Caption();
        _guildFeedback.Name = "GuildFeedback";
        _guildFeedback.ClipText = true;
        _guildFeedback.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _guildFeedback.MouseFilter = Control.MouseFilterEnum.Pass;
        page.AddChild(_guildFeedback);

        if (GuildConfig.InvalidUrlSource is { } source)
            _hud.Toast("Invalid guild HTTP URL", $"Check {source}. Using the local stub.", false);
        InitGameSession(); // MainAccount: the saved game token, before the HTTP adapter is made
        _ = OpenGuild(CreateGuildService()); // the stub answers at once; a server reply would land a few frames later
    }

    // ---------------------------------------------------------------- the service (swap point), syncing and saving

    /// <summary>
    /// SWAP POINT: the only line that picks the guild service at start. <see cref="GuildServiceConfig"/> decides: the
    /// in-process stub (guild.json for live runs; memory for batch runs, which ignore the config) or the HTTP adapter,
    /// <see cref="RemoteGuildService"/>, which speaks <see cref="GuildApi"/> / <see cref="GuildWire"/> JSON to a server.
    /// Nothing else in the shell changes. Staff ▸ Server switches at run time (MainGuildServer).
    /// </summary>
    private IGuildService CreateGuildService() => _guildLive && GuildConfig.Http
        ? HttpGuildService(GuildConfig)   // MainGuildServer: the HTTP adapter (launch flag, SC_GUILD_URL or guild_service.json)
        : LocalGuildFallback();           // the stub: guild.json for live runs, memory for batch runs

    /// <summary>The stub on guild.json (or the check's file). <paramref name="clock"/> defaults to the shared clock.</summary>
    private LocalGuildService FileGuildService(System.Func<long> clock = null) =>
        new(new GuildFileStore(GuildFileOnDisk), clock ?? (() => ClockNow), new GuildFileStore(RaidFileOnDisk))
        {
            ResearchStore = new GuildFileStore(ResearchFileOnDisk), // MainResearch: research progress (user://research.json)
        };

    /// <summary>Uses <paramref name="service"/> from now on and fetches the guild from it. True when there is a guild.</summary>
    private async Task<bool> OpenGuild(IGuildService service)
    {
        if (!ReferenceEquals(_guildService, service) && _guildService is RemoteGuildService previous) previous.Dispose();
        bool hadGuild = _guild != null;
        _guildOpening = true;
        _gameSessionProblem = null;
        _guildService = service;
        RefreshNoticeContext();
        _guild = null;               // a new service starts its own revision count
        _storesReported = null;
        _storesReportedFor = null;
        _guildSaveBlocked = false;
        _guildBusy = false;
        _guildDueRetryAt = 0;
        _guildSyncTimer = 0;
        _guildPresencePending = false;
        _guildStatus = _guildNote = _guildPending = "";
        _guildPersisted = true;
        ResetRaidServiceView();
        ResetResearchView(); // MainResearch
        if (hadGuild) PublishKingdom(force: true);
        if (_visitRaidId != null || _visitIsGuild) LeaveVisit();
        var r = await GuildCall(s => s.Fetch(MyGuildId));
        if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return false;
        if (r is { Status: not GuildReplyStatus.Unavailable } && service.Remote)
            await ConfirmGameSession();
        if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return false;
        _guildOpening = false;
        RefreshServerAccountUi(); // MainAccount: the chip follows the service
        if (await FallBackIfUnreachable(service, r)) return _guild != null; // MainGuildServer: HTTP → local stub
        if (r?.Status == GuildReplyStatus.Unavailable && service is LocalGuildService local)
        {
            string why = local.UnavailableReason ?? r.Message;
            GD.PushWarning($"Guild file not loaded ({GuildFileOnDisk}): {why}");
            _hud.Toast("Guild file not loaded", "Keeping the existing file. Guild saving is paused for this session.", false);
        }
        if (_guild != null) _guildActor = _guild.Member(MyGuildId) != null || service.Remote ? MyGuildId : _guild.Master?.Id;
        RefreshGuildHold(); // MainVisit
        RefreshGuildUi();
        if (_guild != null) ReportGuildPresence(Visiting ? null : "on their board");
        SyncRaids(); // MainRaid: raids ride on the same service
        SyncResearch(); // MainResearch: so does research
        return _guild != null;
    }

    /// <summary>
    /// Sends one request and applies what the service confirmed: the reply's view replaces ours when it is at least as
    /// new. Returns null when the service could not be reached (nothing applied).
    /// </summary>
    private async Task<GuildReply> GuildCall(System.Func<IGuildService, Task<GuildReply>> request, string pending = "")
    {
        if (_guildBusy || _guildService == null || GameTokenRefused
            || (pending.Length > 0 && (_guildOpening || _gameSigningIn))) return null;
        var service = _guildService;
        _guildBusy = true;
        _guildPending = pending;
        if (pending.Length > 0) RefreshGuildUi();
        try
        {
            var call = request(service);
            if (!call.IsCompleted && pending.Length == 0) RefreshGuildUi();
            var r = await call;
            if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return null;
            NoteGuildAuth(service); // MainAccount: a 401 marks the token refused
            if (r.Status == GuildReplyStatus.Unavailable)
            {
                _guildSaveBlocked = true;
                SetGuildFeedback("Unavailable", GuildRetryNote(service, r.Message), GameHud.RefuseColor);
                return r;
            }
            if (r.View is { } incoming && _guild is { } shown && (incoming.Revision < shown.Revision
                || (incoming.Revision == shown.Revision && incoming.ServerUnixMs < shown.ServerUnixMs))) return null;
            if (r.Ok && r.View == null) throw new System.InvalidOperationException("confirmed guild reply has no view");

            if (_guildSaveBlocked) _guildStatus = _guildNote = "";
            _guildSaveBlocked = false;
            if (r.View != null || r.Status == GuildReplyStatus.NoGuild)
            {
                _guildPersisted = r.Persisted;
                _guild = r.View;
                _guildViewReceivedAt = ClockNow;
                PublishKingdom();
                RefreshGuildHold();
            }
            if (r.Finished.Count > 0)
                SetGuildFeedback("Confirmed", $"{string.Join(", ", r.Finished)} finished", GameHud.GainColor, true);
            return r;
        }
        catch (System.Exception e)
        {
            if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return null;
            if (!_guildSaveBlocked || pending.Length > 0)
            {
                GD.PushWarning($"Guild service: {e.Message}");
                _hud.Toast("Guild service unavailable", "No reply received. Showing the last confirmed guild.", false);
            }
            _guildSaveBlocked = true;
            SetGuildFeedback("Unavailable", "Showing the last confirmed guild", GameHud.RefuseColor);
            return null;
        }
        finally
        {
            if (ReferenceEquals(service, _guildService) && IsInsideTree())
            {
                _guildBusy = false;
                _guildPending = "";
                RefreshGuildUi();
                if (_visitIsGuild) RefreshVisitPanel();
            }
        }
    }

    /// <summary>
    /// Called every frame from _Process. A build whose absolute finish time has passed on the shared clock asks the
    /// service (which finishes it); otherwise the guild is fetched every <see cref="GuildSyncEvery"/> seconds.
    /// </summary>
    private void UpdateGuild(double delta)
    {
        if (_guildService == null || _guildOpening || GameTokenRefused) return;
        _guildSyncTimer += (float)delta;
        bool due = _guild?.Building is { } b && _guild.HallState(b).Build.Done(GuildNow) && ClockNow >= _guildDueRetryAt;
        if (!_guildBusy && (due || _guildSyncTimer >= GuildSyncEvery))
        {
            _guildSyncTimer = 0f;
            if (due) _guildDueRetryAt = ClockNow + 1_000; // the service's clock may lag ours: ask again in a second
            SyncGuild();
        }
        else if (_guildPresencePending && !_guildSaveBlocked && !_guildBusy) SendGuildPresence();
        if (_guild?.Building != null && _guildPage.Visible) RefreshGuildUi();
    }

    /// <summary>The routine fetch. When the strip changed since the service last counted it, the fetch is a store report.</summary>
    private async void SyncGuild()
    {
        if (_guildBusy) return;
        string me = MyGuildId;
        // While a research payment is out the strip still holds its cost, so only the research call reports it.
        var stores = !_raidClaimingLoot && !_researchSpending && StoresChangedFor(me) ? HomeStores() : null;
        GuildReply r;
        _guildReportingStores = stores != null;
        try
        {
            r = await GuildCall(s => stores != null ? s.ReportStores(me, stores) : s.Fetch(me));
            ApplyStoreCap(r, stores, r);
            NoteServerStores(me, r);
        }
        finally { _guildReportingStores = false; }
        if (r is { Ok: true }) SyncGuildMaster();
    }

    /// <summary>
    /// Replaces each clamped report amount with the service's latest count while keeping subsequent local changes.
    /// Add back an already-settled donation when its deduction is included in that count.
    /// </summary>
    private void ApplyStoreCap(GuildReply report, IReadOnlyDictionary<string, long> submitted, GuildReply latest, string settledStore = null)
    {
        if (report is not { WasClamped: true, Status: GuildReplyStatus.Ok or GuildReplyStatus.NoGuild }
            || submitted == null || latest?.Stores == null || !IsInsideTree()) return;
        var balances = new List<string>();
        foreach (var store in report.Clamped)
        {
            if (!latest.Stores.TryGetValue(store, out long accepted) || !submitted.TryGetValue(store, out long sent)) continue;
            long delta = _hud.Get(store) - sent;
            if (store == settledStore) delta += GameCore.Guild.DonateStep;
            _hud.Set(store, (int)System.Math.Clamp(accepted + delta, 0, int.MaxValue));
            balances.Add($"{store} {accepted:N0}");
        }
        if (balances.Count == 0) return;
        string summary = balances.Count == 1 ? balances[0] : $"{balances.Count} balances adjusted";
        _hud.Toast("Stores · Growth limit", balances.Count == 1 ? $"{summary} · server count" : $"{summary} · see Stores", null);
        SetStoresNote($"Growth limit · {summary}", $"Server balances\n{string.Join("\n", balances)}\nGrowth allowance uses server time.");
        RefreshStoresUi();
    }

    /// <summary>The strip's four home stores, as reported to the guild service.</summary>
    private Dictionary<string, long> HomeStores() => GameCore.Guild.Stores.ToDictionary(s => s, s => (long)_hud.Get(s));

    /// <summary>True when the service's last count for <paramref name="actor"/> differs from the strip (or there is none).</summary>
    private bool StoresChangedFor(string actor) => _storesReportedFor != actor || _storesReported == null
        || GameCore.Guild.Stores.Any(s => !_storesReported.TryGetValue(s, out long v) || v != _hud.Get(s));

    /// <summary>Remembers the service's count from a reply that carries one.</summary>
    private void NoteServerStores(string actor, GuildReply r) => NoteServerStores(actor, r?.Stores);

    /// <summary>Remembers the service's store count from any reply that carries one (guild, research).</summary>
    private void NoteServerStores(string actor, IReadOnlyDictionary<string, long> stores)
    {
        if (stores == null) return;
        _storesReportedFor = actor;
        _storesReported = new Dictionary<string, long>(stores);
    }

    /// <summary>Stores the guild now (stub only; a server stores its own). False when it could not.</summary>
    private bool FlushGuild() => _guildService is LocalGuildService local && local.Flush();

    /// <summary>Menu and quit: keep the guild.</summary>
    private void SaveGuildOnLeave()
    {
        FlushGuild();
        FlushRaidLedger();
    }

    /// <summary>
    /// Tells the service where you are ("in the guild hold", "visiting Rowan", "on their board"; null keeps the last
    /// one) and your current profile name, which the service copies onto your roster entry.
    /// </summary>
    private void ReportGuildPresence(string action)
    {
        if (action != null) _guildPresence = action;
        _guildPresencePending = _guild?.Member(MyGuildId) != null;
        SendGuildPresence();
    }

    private async void SendGuildPresence()
    {
        if (!_guildPresencePending || _guildBusy || _guildSaveBlocked) return;
        _guildPresencePending = false;
        await GuildCall(s => s.ReportPresence(MyGuildId, _player?.Name ?? "", _guildPresence));
    }

    /// <summary>The roster name follows your profile name (asks the service; never renames locally).</summary>
    private void SyncGuildMaster()
    {
        if (_player == null || _guild?.Member(MyGuildId) is not { } m || _guildBusy) return;
        string want = _player.Name.Trim();
        if (want.Length > GameCore.Guild.MaxNameLength) want = want[..GameCore.Guild.MaxNameLength];
        if (want.Length > 0 && m.Name != want) ReportGuildPresence(null);
    }

    // ---------------------------------------------------------------- actions (the service decides; this only asks)

    /// <summary>Guild changes are refused while you look around someone else's kingdom (the guild hold is yours).</summary>
    private bool GuildBlockedByVisit() => Visiting && !_visitIsGuild && VisitRefuses();
    private string GuildActionRestriction => Visiting && !_visitIsGuild ? "Return home to manage the guild"
        : GameTokenRefused ? "Server sign-in paused · open You" : _gameSigningIn ? "Checking server sign-in"
        : _guildSaveBlocked ? "Waiting for the guild service" : _guildBusy || _guildOpening ? "Waiting for a reply"
        : _guildService?.Remote == true && _guild != null && _guild.Member(MyGuildId) == null ? "Guild members can use this action" : null;
    private bool GuildActionLocked => GuildActionRestriction != null;

    private async void FoundGuild()
    {
        if (_guild != null || _guildService == null || GuildBlockedByVisit() || GuildActionLocked) return;
        string me = _player?.Name ?? "You";
        var r = await GuildCall(s => s.Found(MyGuildId, me, $"{me}'s Guild"), "Found guild");
        if (r is { Ok: true }) _guildActor = MyGuildId;
        ShowGuildResult(r);
    }

    private void CycleGuildActor()
    {
        if (_guild == null || _guild.Members.Count == 0 || _guildBusy || _guildService.Remote) return;
        int i = _guild.Members.ToList().FindIndex(m => m.Id == _guildActor);
        _guildActor = _guild.Members[(i + 1) % _guild.Members.Count].Id;
        RefreshGuildUi();
    }

    /// <summary>
    /// Asks the service to pay a donation from its copy of your stores. Nothing is taken from the strip before the
    /// reply; an Ok reply debits it once. When the strip changed since the service last counted it, the same request
    /// first reports the strip (one busy period, so no other guild call slips in between). The treasury comes from the reply.
    /// </summary>
    private async void DonateToGuild(string store)
    {
        if (GuildBlockedByVisit() || _guild == null || GuildActionLocked || _raidClaimingLoot || _researchSpending) return;
        int amount = GameCore.Guild.DonateStep;
        if (!_hud.ReserveDonation(store, amount))
        {
            _hud.Refuse(store);
            SetGuildFeedback("Declined", $"Need {amount} {store} · you have {_hud.Available(store):N0}", GameHud.RefuseColor, false);
            return;
        }
        string actor = _guildActor;
        var service = _guildService;
        var stores = StoresChangedFor(actor) ? HomeStores() : null;
        _guildDonating = true;
        GuildReply r = null, report = null;
        try
        {
            r = await GuildCall(async s =>
            {
                if (stores != null)
                {
                    report = await s.ReportStores(actor, stores);
                    if (!report.Ok) return report;
                }
                return await s.Donate(actor, store, amount);
            }, $"Donating {amount} {store}");
        }
        finally
        {
            _hud.SettleDonation(store, amount, r is { Ok: true } && IsInsideTree());
            _guildDonating = false;
        }
        if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return;
        // A clamped report before the donation: the strip takes the server's newest count (after any deduction).
        var latest = r?.Stores != null ? r : report;
        ApplyStoreCap(report, stores, latest, r is { Ok: true } ? store : null);
        NoteServerStores(actor, latest);
        if (r == null) return;
        if (r.Status == GuildReplyStatus.Refused && r.ShortStore == store && r.Store(store) is { } counted && counted < amount)
        {
            SetGuildFeedback("Declined", $"Need {amount} {store} · server counts {counted:N0}", GameHud.RefuseColor, false);
            RefreshGuildUi();
            return;
        }
        ShowGuildResult(r, toast: false);
    }

    private async void StartGuildBuild()
    {
        if (GuildBlockedByVisit() || _guild == null || GuildActionLocked) return;
        var hall = GameCore.Guild.Halls[_guildHall];
        ShowGuildResult(await GuildCall(s => s.StartBuild(_guildActor, hall.Id), hall.Name));
    }

    private async void UnlockGuildTier()
    {
        if (GuildBlockedByVisit() || _guild == null || GuildActionLocked) return;
        ShowGuildResult(await GuildCall(s => s.UnlockTier(_guildActor), "Unlock guild tier"));
    }

    private void CycleGuildHall(int dir)
    {
        _guildHall = (_guildHall + dir + GameCore.Guild.Halls.Length) % GameCore.Guild.Halls.Length;
        RefreshGuildUi();
    }

    private void ShowGuildResult(GuildReply reply, bool toast = true)
    {
        if (reply == null || !IsInsideTree()) return;
        if (reply.Ok) SetGuildFeedback("Confirmed", reply.Message, GameHud.GainColor, toast && reply.Persisted ? true : null);
        else if (reply.Status == GuildReplyStatus.Unavailable) SetGuildFeedback("Unavailable",
            GuildRetryNote(_guildService, reply.Message), GameHud.RefuseColor, false);
        else SetGuildFeedback("Declined", reply.Message, GameHud.RefuseColor, false);
        RefreshGuildUi();
    }

    private void SetGuildFeedback(string status, string note, Color color, bool? toast = null)
    {
        _guildStatus = status;
        _guildNote = note;
        _guildStatusColor = color;
        if (toast.HasValue) _hud.Toast($"Guild · {status}", note, toast);
        RefreshGuildFeedback();
    }

    private void RefreshGuildFeedback()
    {
        if (_guildFeedback == null) return;
        _guildFeedback.Visible = !_visitView.Visible && !_raidView.Visible;
        const string retry = "Save pending · The guild service will retry";
        if (_guildPending.Length > 0)
        {
            _guildFeedback.Text = $"Waiting · {_guildPending}";
            _guildFeedback.AddThemeColorOverride("font_color", UiTheme.Gold);
        }
        else if (GameTokenRefused)
        {
            _guildFeedback.Text = "Sign-in paused · open You";
            _guildFeedback.AddThemeColorOverride("font_color", GameHud.RefuseColor);
        }
        else if (!_guildPersisted && !_guildSaveBlocked)
        {
            _guildFeedback.Text = _guildStatus == "Confirmed" ? "Confirmed · Save pending" : "Guild save pending";
            _guildFeedback.AddThemeColorOverride("font_color", UiTheme.Gold);
        }
        else
        {
            _guildFeedback.Text = _guildStatus.Length > 0 ? $"{_guildStatus} · {_guildNote}"
                : GuildServiceLine();
            _guildFeedback.AddThemeColorOverride("font_color", _guildStatus.Length > 0 ? _guildStatusColor
                : _guildFellBack != null || GuildConfig.InvalidUrlSource != null ? UiTheme.Gold : UiTheme.Text);
        }
        string details = _guildPending.Length == 0 && _guildStatus.Length > 0
            ? $"{_guildStatus} · {_guildNote}" : _guildFeedback.Text;
        details += $"\n{GuildConnectionDetails()}";
        if (!_guildPersisted) details += $"\n{retry}";
        if (_guild?.Log.Count > 0) details += "\n\nRecent guild activity\n" + string.Join("\n", _guild.Log);
        _guildFeedback.TooltipText = details;
    }

    // ---------------------------------------------------------------- view

    /// <summary>Compact cost for one line ("F120 W120 S160 G250", ✗ after a store the treasury cannot cover).</summary>
    private static string CostLine(IReadOnlyDictionary<string, int> cost, GuildView g) =>
        string.Join(" ", GameCore.Guild.Stores.Where(cost.ContainsKey).Select(s =>
            $"{s[0]}{cost[s]}{(g.Treasury(s) >= cost[s] ? "" : "✗")}"));

    private void RefreshGuildUi()
    {
        if (_guildFeedback == null) return;
        RefreshGuildFeedback();
        RefreshGuildServiceUi(); // MainGuildServer: Staff ▸ Server line
        bool has = _guild != null;
        _guildFoundButton.Visible = !has;
        _guildFoundButton.Disabled = GuildActionLocked;
        _guildFoundButton.TooltipText = GuildActionRestriction ?? "Start a guild with you as Guild Master.";
        _guildActorButton.Visible = has;
        _guildActorButton.Disabled = GuildActionLocked || _guildService?.Remote == true;
        RefreshGuildDonations();
        _guildTreasury.Visible = _guildBonus.Visible = has;
        _guildTierButton.Disabled = !has;
        _guildBuildButton.Disabled = !has;
        _guildHoldButton.Disabled = !has;
        if (!has)
        {
            _guildHeader.Text = _guildSaveBlocked ? "Guild unavailable" : _guildBusy ? "Checking for a guild…" : "No guild yet";
            _guildTierLabel.Text = "";
            _guildTierButton.Text = "Unlock tier 2";
            _guildHallButton.Text = GameCore.Guild.Halls[_guildHall].Name;
            _guildBuildLabel.Text = "Found a guild first";
            _guildBuildBar.Value = 0;
            _guildHallText.Text = HallList(null);
            return;
        }
        var g = _guild;
        if (_guildService.Remote) _guildActor = MyGuildId;
        else if (g.Member(_guildActor) == null) _guildActor = g.Master?.Id;
        var actor = g.Member(_guildActor);
        string hdr = $"{g.Name} · Tier {g.Tier}";
        if (_guildHeader.Text != hdr) _guildHeader.Text = hdr;
        _guildHeader.TooltipText = $"{hdr} · {g.Members.Count} members";
        string act = actor == null ? "Viewing guild" : $"{GameCore.Guild.RankName(actor.Rank)} · {actor.Name}{(_guildService.Remote ? "" : " ▸")}";
        if (_guildActorButton.Text != act) _guildActorButton.Text = act;
        _guildActorButton.TooltipText = (_guildService.Remote ? "Guild roster and permissions\n" : "Act as a local guild member. Click to switch roles.\n") +
            "Member · Donate\nOfficer · Donate, build and upgrade\nGuild Master · Donate, build, upgrade and unlock tiers\n\n" +
            string.Join("\n", g.Members.Select(m => $"{m.Name} · {GameCore.Guild.RankName(m.Rank)} · {m.Donated:N0} donated · {PresenceText(g, m.Id)}"));

        var snap = g.Snapshot();
        string treasury = "[b]Treasury[/b]  " + string.Join(" · ", GameCore.Guild.Stores.Select(s =>
            $"{s[0]} [color=#{UiTheme.Hex(GameHud.StoreColor(s))}]{g.Treasury(s):N0}[/color]"));
        if (_guildTreasury.Text != treasury) _guildTreasury.Text = treasury;
        _guildTreasury.TooltipText = string.Join("\n", GameCore.Guild.Stores.Select(s => $"{s} · {g.Treasury(s):N0}"));
        _guildBonus.Text = snap.IsEmpty ? "Guild bonus · Finish a hall" : $"Guild bonus · {snap.EffectText()}";
        _guildBonus.TooltipText = _guildBonus.Text + "\nFinished hall bonuses contribute to Hero ▸ Kingdom.";
        bool maxed = g.Tier >= GameCore.Guild.MaxTier;
        _guildTierButton.Text = maxed ? "Tier 3 reached" : $"Unlock tier {g.Tier + 1}";
        string tierWhy = g.Can(_guildActor, GuildAction.UnlockTier);
        _guildTierButton.Disabled = maxed || tierWhy != null || GuildActionLocked;
        _guildTierLabel.Text = maxed ? "Every hall can reach tier III" : tierWhy?.StartsWith("Only") == true ? tierWhy
            : CostLine(GameCore.Guild.TierCost(g.Tier + 1), g);
        _guildTierLabel.TooltipText = maxed ? "" : $"Tier {g.Tier + 1} costs {GameCore.Guild.CostText(GameCore.Guild.TierCost(g.Tier + 1))} from the treasury.\n" +
                                                 $"It lets halls reach tier {Mathf.Min(g.Tier + 1, GameCore.Guild.MaxTier)} and opens tier-{g.Tier + 1} halls.\n{tierWhy ?? "Ready."}";
        _guildTierButton.TooltipText = GuildActionRestriction ?? _guildTierLabel.TooltipText;

        // Halls view
        var def = GameCore.Guild.Halls[_guildHall];
        var st = g.HallState(def.Id);
        _guildHallButton.Text = $"{def.Name} {(st.Tier == 0 ? "—" : GameCore.Guild.Roman(st.Tier))} ▸";
        _guildHallButton.TooltipText = $"{def.Name} ({BuildingFactory.Display(def.Model)} model)\nEach tier: {def.PerTier.EffectText()}\nNeeds guild tier {def.MinGuildTier}.";
        string why = g.Can(_guildActor, GuildAction.StartBuild, def.Id);
        if (st.Building)
        {
            _guildBuildButton.Text = $"Building {GameCore.Guild.Roman(st.Tier + 1)}";
            _guildBuildButton.Disabled = true;
            _guildBuildLabel.Text = GuildTimerCaption(st.Build);
            _guildBuildBar.Value = st.Build.Permille(GuildNow);
        }
        else
        {
            _guildBuildButton.Text = st.Tier == 0 ? "Build" : st.Tier >= GameCore.Guild.MaxTier ? "Highest" : "Upgrade";
            _guildBuildButton.Disabled = why != null || GuildActionLocked;
            _guildBuildLabel.Text = st.Tier >= GameCore.Guild.MaxTier ? "Tier III · complete"
                : why != null && !why.StartsWith("Treasury") ? why
                : CostLine(GameCore.Guild.BuildCost(def, st.Tier + 1), g);
            _guildBuildBar.Value = st.Tier * 1000 / GameCore.Guild.MaxTier;
        }
        _guildBuildLabel.AddThemeColorOverride("font_color", st.Building ? UiTheme.Gold : UiTheme.Dim);
        _guildBuildLabel.TooltipText = st.Building
            ? $"{def.Name} · Tier {st.Tier + 1}\n{LocalDeadline(st.Build.EndUnixMs)}\nConstruction continues while the game is closed."
            : st.Tier >= GameCore.Guild.MaxTier ? "" :
            $"Tier {st.Tier + 1} costs {GameCore.Guild.CostText(GameCore.Guild.BuildCost(def, st.Tier + 1))} and takes {OfflineSummary.Duration(GameCore.Guild.BuildMsPerTier * (st.Tier + 1))}.\n{why ?? "Ready."}";
        _guildBuildButton.TooltipText = GuildActionRestriction ?? _guildBuildLabel.TooltipText;
        string hallText = HallList(g);
        if (_guildHallText.Text != hallText) _guildHallText.Text = hallText;
        _guildHoldButton.Text = _visitIsGuild ? "Leave hold" : "View hold";
    }

    private string GuildTimerCaption(WallTimer build) => build.Done(GuildNow) ? "Awaiting confirmation"
        : $"{WallTimer.Countdown(build.LeftMs(GuildNow))} left · {ClockTime(build.EndUnixMs)}";

    /// <summary>"in the guild hold, just now" or "not seen yet" (the service's presence for one member).</summary>
    private string PresenceText(GuildView g, string memberId) => g.PresenceOf(memberId) is { LastActiveUnixMs: > 0 } p
        ? $"{p.Action}, {KingdomVisit.Ago(p.LastActiveUnixMs, GuildNow)}"
        : "not seen yet";

    /// <summary>The most recently active member other than you, as one line for the guild hold card (null if nobody).</summary>
    private string LatestGuildPresence() => _guild?.Presence
        .Where(p => p.MemberId != MyGuildId && p.LastActiveUnixMs > 0)
        .OrderByDescending(p => p.LastActiveUnixMs)
        .FirstOrDefault()?.Line(GuildNow);

    private void RefreshGuildDonations()
    {
        if (_guildActorButton == null) return;
        for (int i = 0; i < _donateButtons.Length; i++)
        {
            string store = GameCore.Guild.Stores[i];
            int stock = _hud.Available(store), amount = GameCore.Guild.DonateStep;
            var b = _donateButtons[i];
            b.Disabled = _guild == null || stock < amount || GuildActionLocked || _raidClaimingLoot || _researchSpending;
            b.TooltipText = _raidClaimingLoot ? "Wait for raid loot to reach your stores."
                : _researchSpending ? "Wait for the research payment to finish."
                : GuildActionRestriction ?? $"Donate {amount} {store} from your stores. Every rank can donate.\nYour {store} · {stock:N0}";
        }
    }

    private string HallList(GuildView g)
    {
        string dim = UiTheme.Hex(UiTheme.Dim), teal = GuildHex, amber = UiTheme.Hex(GameHud.SpendColor);
        var lines = new List<string>();
        for (int i = 0; i < GameCore.Guild.Halls.Length; i++)
        {
            var d = GameCore.Guild.Halls[i];
            var st = g?.HallState(d.Id) ?? default;
            string mark = i == _guildHall ? "▸ " : "";
            string tier = st.Tier == 0 ? "not built" : $"tier {GameCore.Guild.Roman(st.Tier)}";
            string effect = st.Tier == 0 ? $"each tier {d.PerTier.EffectText()}" : $"{Scaled(d.PerTier, st.Tier).EffectText()}";
            string building = st.Building ? $" [color=#{amber}](building {GameCore.Guild.Roman(st.Tier + 1)})[/color]" : "";
            string gate = g != null && g.Tier < d.MinGuildTier ? $" [color=#{dim}](guild tier {d.MinGuildTier})[/color]" : "";
            string line = st.Tier == 0
                ? $"{mark}[color=#{dim}]{d.Name} · {tier} · {effect}[/color]{building}{gate}"
                : $"{mark}{d.Name} {GameCore.Guild.Roman(st.Tier)} · [color=#{teal}]{effect}[/color]{building}";
            if (i == _guildHall) lines.Insert(0, line);
            else lines.Add(line);
        }
        return string.Join("\n", lines);
    }

    private static KingdomModifierSnapshot Scaled(KingdomModifierSnapshot per, int t) => new()
    {
        XpBonusPercent = per.XpBonusPercent * t, AttackBonus = per.AttackBonus * t, StrengthBonus = per.StrengthBonus * t,
        DefenceBonus = per.DefenceBonus * t, MaxHpBonus = per.MaxHpBonus * t, OfflineCapBonusMs = per.OfflineCapBonusMs * t,
        ExpeditionTicksSaved = per.ExpeditionTicksSaved * t,
    };
}
