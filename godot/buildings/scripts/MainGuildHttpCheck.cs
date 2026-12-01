using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using GameCoreServer;
using Godot;

namespace SecondCrownBuildings;

/// <summary>The HTTP adapter part of the `-- --guild` batch check (partial <see cref="Main"/>).</summary>
public partial class Main
{
    /// <summary>
    /// Runs a real guild test server on localhost inside this process (<see cref="GuildHttpHost"/> + an in-memory stub
    /// whose clock runs 90 s ahead of ours), switches to it with Staff ▸ Server ▸ Use HTTP and checks: found / donate /
    /// build / presence / raids over HTTP, results applied only from server replies, build times from the server clock,
    /// a server lost mid-session (last confirmed guild stays, nothing applied, no switch), fallback to the local stub
    /// when unreachable at start, staying on HTTP with fallback off, a bad URL refused, and the Server tab readable in
    /// day and night without covering the board. Restores the previous service at the end.
    /// </summary>
    private async Task GuildHttpChecks(System.Action<bool, string> Check, System.Func<int, Task> Frames, System.Action<Control> Click,
        System.Func<string, Task> Shot, System.Func<bool> DockClear, System.Func<Control, bool> Fits)
    {
        async Task<bool> Until(System.Func<bool> done, float seconds = 8f)
        {
            ulong end = Time.GetTicksMsec() + (ulong)(seconds * 1000);
            while (!done() && Time.GetTicksMsec() < end) await Frames(1);
            return done();
        }
        T Find<T>(string name) where T : Node => (T)_hud.Root.FindChild(name, recursive: true, owned: false);
        bool StripFits() => _hud.TopInset <= GameHud.StripHeight
            && GetViewport().GetVisibleRect().Encloses(Find<Control>("StatusStrip").GetGlobalRect());

        var previous = _guildService;
        var config = GuildConfig;
        bool configHttp = config.Http, configFallback = config.FallbackToLocal;
        string configUrl = config.BaseUrl;
        const long ServerAhead = 90_000;
        var server = new LocalGuildService(new MemoryGuildStore(), () => ClockNow + ServerAhead, new MemoryGuildStore());
        GuildHttpHost host = null;
        for (int port = 18790; port < 18800 && host == null; port++)
        {
            var h = new GuildHttpHost(server, $"http://localhost:{port}/");
            try { h.Start(); host = h; }
            catch (System.Net.HttpListenerException) { h.Dispose(); }
        }
        Check(host != null, "a local guild test server starts on localhost");
        if (host == null) return;

        // ---- Staff ▸ Server: a bad URL is refused, then Use HTTP switches to the test server
        var serverPage = (Control)_serverGuildView.GetParent();
        async Task ShowGuildService()
        {
            _hud.ShowTab(serverPage);
            await Frames(2);
            Click(Find<Button>("ServerGuildView"));
            await Frames(2);
        }
        await ShowGuildService();
        Check(_serverGuildView.Visible && !Find<Control>("ServerHooks").Visible, "Server ▸ Guild service shows the guild service view");
        _guildUrlEdit.Text = "not a url";
        Click(Find<Button>("GuildUseHttp"));
        await Frames(2);
        Check(ReferenceEquals(_guildService, previous) && _hud.ToastText == "Invalid HTTP base URL", "a bad URL is refused and the service stays");
        Check(GuildServiceConfig.CleanUrl(" https://localhost:8790/guild-test/ ") == "https://localhost:8790/guild-test"
              && GuildServiceConfig.CleanUrl("http://localhost:8790?mode=test") == null
              && GuildServiceConfig.CleanUrl("http://localhost:8790/#test") == null
              && GuildServiceConfig.CleanUrl("http://player@localhost:8790") == null,
            "base URL allows a path prefix and rejects credentials, queries and fragments");
        var badFlag = GuildServiceConfig.Resolve(new[] { "--guild-url=invalid" }, "");
        Check(!badFlag.Http && badFlag.InvalidUrlSource == "launch flag", "an invalid explicit URL cannot select a lower-priority server");
        _guildUrlEdit.Text = host.BaseUrl + "/";
        Click(Find<Button>("GuildUseHttp"));
        Check(_guildOpening && _raids == null && _raidDeclareButton.Disabled, "a switch clears the old raid list before the HTTP fetch completes");
        Check(await Until(() => _guildService is RemoteGuildService { EverConnected: true } && !_guildBusy), "Use HTTP connects to the test server");
        var remote = _guildService as RemoteGuildService;
        Check(remote != null && remote.Endpoint == host.BaseUrl && config.Http && config.BaseUrl == host.BaseUrl && _guild == null && !_guildSaveBlocked,
            "the shell now talks HTTP (fresh server: no guild yet)");
        Check(_hud.ToastText != "Invalid HTTP base URL", "the corrected URL clears the earlier error");
        await Frames(2);
        Check(_guildServiceLabel.Text.StartsWith("HTTP connected · localhost:") && Fits(Find<Button>("GuildUseHttp")) && Fits(Find<Button>("GuildUseLocal"))
              && Fits(Find<Button>("GuildUrlOracle")) && Fits(_guildFallbackButton), $"the Server tab names the server and its buttons fit ('{_guildServiceLabel.Text}')");
        Check(DockClear(), $"the Server tab clears the board by day (dock {_hud.Dock.GetGlobalRect()})");
        await Shot("http_server_day");
        _sky.JumpTo(DayPhase.Night);
        await Frames(12);
        Check(DockClear() && _guildServiceLabel.IsVisibleInTree(), "the Server tab clears the board at night");
        await Shot("http_server_night");
        _sky.JumpTo(DayPhase.Day);

        // ---- found and donate over HTTP: the strip and the treasury follow the server's replies only
        _hud.ShowTab(_guildPage);
        Click(Find<Button>("GuildMainView"));
        await Frames(3);
        Check(_guildFeedback.Text.StartsWith("HTTP connected · localhost:"), $"the guild feedback line names the server ('{_guildFeedback.Text}')");
        Click(_guildFoundButton);
        Check(await Until(() => _guild != null && !_guildBusy), "Found guild over HTTP");
        Check(_guild?.Master?.Id == _player.Id && _guildActor == _player.Id && _guildActorButton.Disabled
              && _guild.StateJson() == server.Fetch(_player.Id).Result.View!.StateJson(), "you are Guild Master on the server; act-as is off for a remote service");
        _hud.Set("Wood", 100);
        var beforeDonation = _guild;
        Click(Find<Button>("GuildDonateWood"));
        Check(_guildBusy && _guildDonating && _hud.Get("Wood") == 100 && _hud.Available("Wood") == 75 && ReferenceEquals(_guild, beforeDonation),
            "while the HTTP request is out nothing is deducted or applied");
        UseGuildLocal();
        Check(ReferenceEquals(_guildService, remote) && config.Http, "a service switch waits for an in-flight donation to be confirmed");
        Check(await Until(() => !_guildBusy), "the donation reply arrives");
        Check(_hud.Get("Wood") == 75 && !_guildDonating && _guild.Treasury("Wood") == 25 && server.Fetch(_player.Id).Result.View!.Treasury("Wood") == 25,
            "the confirmed donation debits the strip once and the treasury matches the server");
        Check(_storesReported?["Wood"] == 75 && !StoresChangedFor(_player.Id),
            "the server deducted the donation from its copy of your stores (stores sent and returned over HTTP)");
        // another device reported less Wood: the server refuses from its own count, and the strip is not touched
        await server.ReportStores(_player.Id, GameCore.Guild.Stores.ToDictionary(s => s, s => s == "Wood" ? 10L : 1_000L));
        var shortReply = await GuildCall(s => s.Donate(MyGuildId, "Wood", 25), "short");
        Check(shortReply is { Status: GuildReplyStatus.Refused, ShortStore: "Wood" } && shortReply.Store("Wood") == 10 && _guild.Treasury("Wood") == 25
              && _hud.Get("Wood") == 75 && shortReply.Message.StartsWith("Not enough Wood on the server"),
            "the server checks its own copy of your stores and refuses a donation it cannot cover");
        // ---- the growth cap (the stub runs the Node server's rule when CapStoreGrowth is on)
        server.CapStoreGrowth = true;
        _hud.Set("Food", 2_000_000_000);
        _hud.Set("Wood", 10);
        _hud.Set("Stone", 1_000);
        _hud.Set("Gold", 2_000_000_000);
        SyncGuild();
        Check(_guildReportingStores && _hud.Change("Food", -20) && !LoadBoard(),
            "spending can finish during a report, while load waits for the reported balance");
        Check(await Until(() => !_guildBusy && _hud.Get("Gold") < 1_000_000), "an invented Gold total is sent and answered");
        long ServerCount(string store) => server.Donate(_player.Id, store, 0).Result.Store(store) ?? -1; // refused: reads the copy only
        long serverGold = ServerCount("Gold");
        long serverFood = ServerCount("Food");
        Check(_hud.Get("Gold") == serverGold && _hud.Get("Food") == serverFood - 20 && _hud.Get("Wood") == 10
              && _hud.ToastText == "Stores · Growth limit" && _storesNote.Text == "Growth limit · 2 balances adjusted"
              && _storesNote.TooltipText.Contains($"Food {serverFood:N0}") && _storesNote.TooltipText.Contains($"Gold {serverGold:N0}")
              && _storesReported?["Gold"] == serverGold && StoresChangedFor(_player.Id),
            $"clamping uses the server counts, preserves spending, and lists both balances ('{_storesNote.Text}')");
        _hud.ShowTab(_storesPage);
        await Frames(3);
        Check(Fits(_storesNote) && DockClear() && StripFits(), "the growth summary fits by day");
        await Shot("http_store_cap_day");
        _sky.JumpTo(DayPhase.Night);
        await Frames(12);
        Check(Fits(_storesNote) && DockClear() && StripFits(), "the growth summary and toast stay clear of the board at night");
        await Shot("http_store_cap_night");
        _sky.JumpTo(DayPhase.Day);
        _hud.ShowTab(_guildPage);
        Check(await Until(() => !GuildActionLocked && !_guildReportingStores && !_raidClaimingLoot),
            $"the periodic report finishes before the donation ('{GuildActionRestriction}')");
        _hud.Set("Stone", 2_000_000_000);
        long treasuryStone = _guild.Treasury("Stone");
        DonateToGuild("Stone");
        Check(_guildDonating || _guild.Treasury("Stone") > treasuryStone, "the Stone donation starts");
        Check(await Until(() => !_guildBusy && !_guildDonating && _hud.Get("Stone") < 1_000_000),
            $"the donation after an inflated Stone report gets its reply ('{_guildFeedback.Text}')");
        long serverStone = ServerCount("Stone");
        Check(_guild.Treasury("Stone") == treasuryStone + GameCore.Guild.DonateStep && _hud.Get("Stone") == serverStone
              && serverStone < 1_000_000 && _hud.ToastText == "Stores · Growth limit"
              && _storesNote.TooltipText.Contains($"Stone {serverStone:N0}"),
            $"the report before a donation is clamped; the donation is paid from the server's count and the strip matches it (Stone {_hud.Get("Stone")})");
        server.CapStoreGrowth = false;
        Check(await server.ReportStores(_player.Id, GameCore.Guild.Stores.ToDictionary(s => s, _ => 10_000L)) is { Ok: true }, "fund the server copy for the build");
        foreach (var s in GameCore.Guild.Stores) await server.Donate(_player.Id, s, 400); // another member's donations, on the server
        var build = await GuildCall(s => s.StartBuild(MyGuildId, "war_hall"), "War Hall");
        var timer = build?.View?.HallState("war_hall").Build;
        Check(build is { Ok: true } && timer?.StartUnixMs == build.View!.ServerUnixMs && timer.Value.StartUnixMs >= ClockNow + ServerAhead - 5_000
              && _guild.Treasury("Wood") == 425 - GameCore.Guild.BuildCost(GameCore.Guild.Hall("war_hall")!, 1).GetValueOrDefault("Wood"),
            "a build started over HTTP is stamped with the server's clock (90 s ahead), not ours; others' donations arrive with the view");
        Check(System.Math.Abs(GuildNow - (ClockNow + ServerAhead)) < 5_000, "the shell counts build time on the server's clock");
        ReportGuildPresence("in the guild hold");
        Check(await Until(() => !_guildBusy && _guild.PresenceOf(_player.Id)?.Action == "in the guild hold"), "presence goes to the server and comes back");

        // ---- raids ride on the same HTTP service
        Click(Find<Button>("GuildRaidView"));
        Check(await Until(() => _raids != null && !_raidBusy), "raid targets arrive over HTTP");
        Check(_raids?.Targets.Count == 3 && !_raidUnavailable && System.Math.Abs(RaidNow - (ClockNow + ServerAhead)) < 5_000,
            "three provinces from the server; raid time follows the server clock");
        var veteran = new Hero(3, ClockNow);
        foreach (var skill in SkillSet.All) veteran.Skills.Set(skill, XpTable.XpForLevel(30));
        foreach (string item in new[] { "longsword", "round_shield", "mail" }) veteran.Gear.Equip(Items.Find(item));
        var ford = _raids?.Target("province:greywater");
        if (ford != null)
        {
            var declare = await RaidCall(s => s.DeclareRaid(MyGuildId, RaidFighter.FromHero("Aster", veteran), ford), "Declaring raid");
            var march = declare?.Raids.FirstOrDefault(raid => raid.Marching);
            Check(march is { } m && m.DeclaredAtUnixMs == declare.ServerUnixMs && m.ArrivesAtUnixMs == m.DeclaredAtUnixMs + RaidRules.MarchMs
                  && m.DeclaredAtUnixMs == ClockNow + ServerAhead, "HTTP confirms the raid with server-clock declaration and arrival times");
            if (march is { } raid)
            {
                SkipClock(RaidRules.MarchMs);
                Check(await Until(() => _raids?.Raid(raid.Id)?.Result != null && !_raidBusy), "raid resolution is received over HTTP at arrival");
                Check(await Until(() => _raids?.Raid(raid.Id)?.LootClaimed == true && !_raidBusy)
                      && (await server.FetchRaids(MyGuildId)).Raid(raid.Id)?.LootClaimed == true,
                    "the automatic raid claim goes through HTTP and credits service-confirmed loot");
            }
        }
        Click(Find<Button>("GuildMainView"));
        await Frames(2);

        // ---- game login token: sent on every guild and raid call, the account replaces the actor, a bad token is 401
        Check(host.LastAuthorization == null && _hud.ServerTagText == "Signed out",
            $"with no token nothing is sent but the actor, and the chip says Signed out ('{_hud.ServerTagText}')");
        host.Accounts = token => token == "tok-aster" ? "acct-aster" : null; // behave like the Node server
        _gameSession = new GameSession(host.BaseUrl, "tok-aster", "acct-aster", "Aster", "guest");
        var scoped = _gameSession with { BaseUrl = host.BaseUrl + "/Guild" };
        Check(scoped.For(host.BaseUrl + "/Guild/") && !scoped.For(host.BaseUrl + "/guild") && !scoped.For(host.BaseUrl),
            "a saved token matches its normalized base URL, including the case of its path");
        using (var other = HttpGuildService(new GuildServiceConfig { Http = true, BaseUrl = host.BaseUrl + "/other" }))
            Check(other.AccessToken == null, "a different base URL leaves the saved token off the transport");
        ReconnectGuildForAccount(host.BaseUrl);
        Check(await Until(() => _guildService is RemoteGuildService { EverConnected: true, AccessToken: "tok-aster" } && !_guildBusy && !_guildOpening),
            "signing in reconnects the HTTP guild with the token");
        Check(host.LastAuthorization == "Bearer tok-aster" && MyGuildId == "acct-aster" && _guildActor == "acct-aster" && _guild?.Member("acct-aster") == null,
            "the token rides on the guild fetch and the server account is your guild id");
        Click(Find<Button>("GuildRaidView"));
        Check(await Until(() => _raids != null && !_raidBusy) && host.LastAuthorization == "Bearer tok-aster", "raid calls carry the token too");
        Click(Find<Button>("GuildMainView"));
        _hud.ShowTab(_playerTab);
        await Frames(3);
        Check(_hud.ServerTagText == "Online" && _serverAccountLabel.Text == "Server · Aster (guest)" && Fits(_serverAccountLabel)
              && Fits(_serverGuestButton) && Fits(_serverPasteButton) && _serverGuestButton.Text == "Forget" && !_serverGuestButton.Disabled,
            $"the chip and You tab show the signed-in account ('{_hud.ServerTagText}', '{_serverAccountLabel.Text}')");
        Check(DockClear() && StripFits(), "the You tab with server sign-in fits and clears the board by day");
        await Shot("http_token_day");
        Click(Find<Button>("ServerPasteToken"));
        await Frames(2);
        Check(_serverTokenRow.Visible && !_serverStatusRow.Visible && _serverTokenEdit.Secret && Fits(_serverTokenEdit) && Fits(_serverUseTokenButton)
              && DockClear() && TextFieldFocused, "Token swaps the row for a hidden-text paste box that fits and clears the board");
        Click(Find<Button>("ServerTokenCancel"));
        await Frames(2);
        Check(_serverStatusRow.Visible && !_serverTokenRow.Visible && _serverTokenEdit.Text == "", "✕ goes back without sending anything");
        _sky.JumpTo(DayPhase.Night);
        await Frames(12);
        Check(DockClear() && StripFits() && _serverAccountLabel.IsVisibleInTree(), "the You tab with server sign-in fits and clears the board at night");
        await Shot("http_token_night");
        _sky.JumpTo(DayPhase.Day);

        var confirmedGuild = _guild;
        var confirmedRaids = _raids;
        var authenticatedService = _guildService;
        var checkResponse = new TaskCompletionSource<GameSignIn>();
        Task checking = SignIn(_ => checkResponse.Task);
        UseGuildLocal();
        Check(_gameSigningIn && _serverPasteButton.Disabled && ReferenceEquals(_guildService, authenticatedService),
            "a token check blocks switching services until it returns");
        checkResponse.SetResult(new GameSignIn(null, "The candidate token was refused.", Refused: true));
        await checking;
        Check(!GameTokenRefused && _hud.ServerTagText == "Online" && ReferenceEquals(_guild, confirmedGuild),
            "a rejected replacement token leaves the current signed-in session active");
        _hud.ClearToast();
        host.Accounts = _ => null;
        await RaidCall(s => s.FetchRaids(MyGuildId));
        Check(GameTokenRefused && ReferenceEquals(_guildService, authenticatedService)
              && ReferenceEquals(_guild, confirmedGuild) && ReferenceEquals(_raids, confirmedRaids)
              && _donateButtons.All(b => b.Disabled) && _raidDeclareButton.Disabled,
            "a raid 401 pauses both surfaces and retains the last confirmed guild and raids");
        bool sentAfterRefusal = false;
        await GuildCall(s => { sentAfterRefusal = true; return s.Fetch(MyGuildId); });
        Check(!sentAfterRefusal && _hud.ServerTagText == "Refused" && _guildFeedback.Text == "Sign-in paused · open You",
            "a refused session keeps its recovery message and stops polling");
        await Shot("http_token_refused_day");
        _sky.JumpTo(DayPhase.Night);
        await Frames(12);
        Check(Fits(_serverAccountLabel) && DockClear() && StripFits(), "the refused token state fits at night");
        await Shot("http_token_refused_night");
        _sky.JumpTo(DayPhase.Day);

        _gameSession = _gameSession with { Token = "tok-stale" };
        ReconnectGuildForAccount(host.BaseUrl);
        Check(await Until(() => !_guildOpening && !_guildBusy), "a stale token's fetch comes back");
        Check(_guildService is RemoteGuildService { SignInRefused: true } && GameTokenRefused && _guildSaveBlocked && _guild == null
              && host.LastAuthorization == "Bearer tok-stale" && _hud.ServerTagText == "Refused" && _serverAccountLabel.Text == "Server · sign-in paused",
            $"a refused token (401) is shown as Refused, applies nothing and does not fall back to the stub ('{_hud.ServerTagText}')");

        Click(_serverGuestButton); // shows Forget while a token is saved
        Check(await Until(() => _guildService is RemoteGuildService { EverConnected: true, AccessToken: null } && !_guildBusy && !_guildOpening),
            "signing out of the server reconnects without a token");
        Check(host.LastAuthorization == null && MyGuildId == _player.Id && _guild?.Master?.Id == _player.Id && _hud.ServerTagText == "Signed out"
              && _serverGuestButton.Text == "Guest", "with no token the actor field is used again (local stub / offline testing path)");
        Check(DockClear() && StripFits() && Fits(_serverAccountLabel), "the signed-out account row and chip fit by day");
        await Shot("http_token_signed_out_day");
        _sky.JumpTo(DayPhase.Night);
        var previousWeather = _sky.Weather;
        _sky.SetWeather(Weather.Snow);
        await Frames(12);
        Check(DockClear() && StripFits() && Fits(_serverAccountLabel) && _hud.ServerTagText == "Signed out", "signed out fits on a snowy night");
        await Shot("http_token_signed_out_night");
        _sky.SetWeather(previousWeather);
        _sky.JumpTo(DayPhase.Day);
        host.Accounts = null;
        remote = _guildService as RemoteGuildService; // the reconnect made a new client
        _hud.ShowTab(_guildPage);
        Click(Find<Button>("GuildMainView"));
        await Frames(2);

        // ---- the server goes away mid-session: the last confirmed guild stays and nothing is applied
        var lastConfirmed = _guild;
        host.Dispose();
        SyncGuild();
        Check(await Until(() => !_guildBusy && _guildSaveBlocked), "a lost server is noticed on the next fetch");
        _hud.Set("Wood", 100);
        DonateToGuild("Wood");
        await Frames(2);
        Check(ReferenceEquals(_guildService, remote) && ReferenceEquals(_guild, lastConfirmed) && _hud.Get("Wood") == 100 && !_guildDonating
              && _guildFeedback.Text == "Unavailable · Cannot connect · retrying" && _donateButtons.All(b => b.Disabled),
            $"mid-session loss keeps the last confirmed guild, refuses donations and never switches guilds ('{_guildFeedback.Text}')");
        Check(DockClear(), "the unavailable line fits the dock");
        await Shot("http_unreachable");

        // ---- unreachable at start: fall back to the local stub, or stay and retry
        config.FallbackToLocal = true;
        const string dead = "http://127.0.0.1:1";
        await ShowGuildService();
        _guildUrlEdit.Text = dead;
        Click(Find<Button>("GuildUseHttp"));
        Check(await Until(() => _guildService is LocalGuildService && !_guildOpening && !_guildBusy),
            "a failed HTTP selection finishes opening on the local stub");
        Check(_guildService is LocalGuildService && _guildFellBack?.Endpoint == dead && !_guildSaveBlocked
              && _hud.ToastText == "Using local stub", "unreachable at start: a clear notice, then the local stub for this session");
        RefreshGuildUi();
        Check(_guildFeedback.Text == "Local fallback · Cannot connect" && _guildServiceLabel.TooltipText.Contains(dead),
            "the feedback line and the Server tab say the session fell back");
        await ShowGuildService();
        await Shot("http_fallback_day");
        _sky.JumpTo(DayPhase.Night);
        await Frames(12);
        Check(DockClear() && Fits(_guildServiceLabel) && _guildServiceLabel.Text == "Local fallback · Cannot connect",
            "fallback stays readable at night and clears the board");
        await Shot("http_fallback_night");
        _sky.JumpTo(DayPhase.Day);
        config.FallbackToLocal = false;
        Click(_guildFallbackButton);
        await Frames(1);
        Check(config.FallbackToLocal && _guildFallbackButton.Text.EndsWith("On"), "the fallback switch flips");
        Click(_guildFallbackButton);
        await OpenGuild(HttpGuildService(new GuildServiceConfig { Http = true, BaseUrl = dead, TimeoutMs = 3000 }));
        Check(_guildService is RemoteGuildService { Unreachable: true } && _guildSaveBlocked && _guild == null && _guildFoundButton.Disabled,
            "with fallback off the shell stays on HTTP, shows Unavailable and offers nothing to press");

        // ---- back to the stub, then to the service the rest of the check uses
        await ShowGuildService();
        Click(Find<Button>("GuildUseLocal"));
        Check(await Until(() => _guildService is LocalGuildService && !_guildBusy) && !config.Http && _guildFellBack == null,
            "Use local stub switches back");
        config.Http = configHttp;
        config.FallbackToLocal = configFallback;
        config.BaseUrl = configUrl;
        _guildUrlEdit.Text = configUrl;
        await OpenGuild(previous);
        Click(Find<Button>("ServerHooksView"));
        await Frames(1);
        Check(Find<Control>("ServerHooks").Visible, "Server ▸ Hooks shows the hooks again");
        _hud.ShowTab(_guildPage);
        await Frames(2);
    }
}
