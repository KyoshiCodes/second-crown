using System;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Windowed self-check: <c>--path godot/shell --resolution 1280x720 -- --shell-check[=URL]</c> (default
/// http://localhost:8787, a local <c>node server/index.mjs</c>). Uses its own session file, so a real sign-in on this
/// PC is untouched. Walks the real screens against the real server:
///   first-run welcome (shown only with no saved server; Local / Live / Custom, bad custom address, readable in both styles, choice saved) ·
///   login (day + night) · friendly error titles (bad address, can't reach, token not accepted, Discord unavailable or bad code, timeout) · server address setting (resolve order, Local / Live presets) · wrong token → "Wrong token" · dead address → "Server unavailable" · guest sign-in ·
///   saved-token sign-in · a Discord sign-in saved and reused on launch · "Live (Oracle)" on the top bar, welcome and sign-in with no raw IP in any label or tooltip · the top-bar clock (readable, ticking each second, in the saved time zone with EST server time on hover) · Home resource cards with role lines, living icons and a confirmed-change glow (card Refresh waits for the server) · Home's Your hold card
///   (Refresh hold waits for GET /hold/summary; no save, a real saved hold, outage, both styles, hidden when signed out) · Inventory item
///   cards with living icons (one Refresh reads stores and vault; each card waits for its own confirmed source) · Research desk (Refresh research waits for the confirmed read) and typed research cards with living icons (book, scroll, lens…): card Start · early claim refused ·
///   card Claim (each waits for the server before its card changes) · Bank ledger read
///   (guest refusal and fixture replies through the confirmation gate; typed ledger cards with living ledger icons) · Combat zone cards and sword/shield/banner fight cards with living icons (Select sends nothing;
///   Check sign-in waits for GET /me) · Character hero card and Account, Motto and Crest cards (GET /me) with a living portrait and living icons · Skills cards with living icons including Fishing and an XP preview · Guild role cards with living icons, a sign-in check and the Guild roster list (Load roster waits for GET /guild) · Quests
///   log (Refresh quests waits for GET /me) and preview quest cards (title, type chip, description, goal inset, status
///   line that changes only after a confirmed read) with six living quest icons · Events log (Refresh events waits for
///   GET /me) and preview event cards (title, type chip, description, time inset, status line that changes only after
///   a confirmed read) with six living omens · Map survey log (Refresh map waits for GET /me) and preview
///   location cards (title, type chip, description, found-here inset, status line that changes only after a
///   confirmed read) with six living region icons · Settings account
///   summary, sign-in check, Style card active marker and confirmed status line (Refresh waits for GET /me), the top-bar gear,
///   the Discord status row, the Server card (Local / Live / Custom preview, then Switch and sign in) and confirmed sign out.
/// A local Discord test token in SECOND_CROWN_SHELL_TEST_BANK_TOKEN also checks confirmed reads and outage retention.
/// It also checks contrast on every living background in both styles and measures decorative redraws, and that the
/// system-driven weather layer exists, steps through Clear / Clouds / Rain / Snow on Home in both styles without error,
/// sends nothing, and has no player toggle. The sound (one ambient loop outdoors, a click on button presses) exists,
/// starts at the saved volume, follows the Volume slider, is silent at 0 and fades out indoors.
/// It reports test stores (POST /api/guild/stores) to the loopback server so a start can be paid.
/// Screenshots go to godot/shell/exports/shell_*.png. Prints "SHELL CHECK ok n/n" and quits (exit 1 on any failure).
/// </summary>
public partial class ShellCheck : Node
{
    private readonly ShellApp _app;
    private readonly string _url;
    private int _ok, _total;
    private Image _lastShot;

    public ShellCheck() { }

    public ShellCheck(ShellApp app, string url)
    {
        _app = app;
        _url = url;
    }

    public override void _Ready() => _ = Run();

    private void Expect(bool pass, string what)
    {
        _total++;
        if (pass) _ok++;
        GD.Print($"{(pass ? "ok  " : "FAIL")} {what}");
    }

    private async Task Frames(int n = 3)
    {
        for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private async Task Shot(string name)
    {
        var fade = _app.Backdrop.GetNode<ColorRect>("Fade");
        while (fade.Color.A > 0.001f) await Frames(1);
        await Frames(4);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        string dir = ProjectSettings.GlobalizePath("res://exports");
        DirAccess.MakeDirRecursiveAbsolute(dir);
        var image = GetViewport().GetTexture().GetImage();
        _lastShot = image;
        var result = image.SavePng($"{dir}/shell_{name}.png");
        Expect(result == Error.Ok, $"capture exports/shell_{name}.png");
    }

    private async Task Run()
    {
        try { await Steps(); }
        catch (Exception e) { Expect(false, "check threw: " + e); }
        GD.Print($"SHELL CHECK {(_ok == _total ? "ok" : "FAILED")} {_ok}/{_total}");
        GetTree().Quit(_ok == _total ? 0 : 1);
    }

    private async Task Steps()
    {
        if (!Uri.TryCreate(_url, UriKind.Absolute, out var address) || !address.IsLoopback || !ShellApi.IsValidBase(_url))
            throw new InvalidOperationException("The shell check needs a loopback Second Crown server.");

        _app.Session.BaseUrl = _url;
        _app.Api.SetBase(_url);
        _app.ApplyMode(ShellMode.Day);

        await Welcome();

        // ---- login, both styles
        var login = _app.ShowLogin();
        Expect(_app.Backdrop.Scene == BackdropScene.Login && _app.Backdrop.Mode == ShellMode.Day, "login shows the dusk login scene");
        await Shot("login_day");
        ExpectReadable(login, "LoginCard", "sign-in (Day)");
        ExpectReadable(login, "NewClientBanner", "New client banner on sign-in (Day)", inset: 4f);
        ExpectNewClientBanner(login, "sign-in");
        ExpectReadableButtons(login, "Day");
        await CheckServerSetting(login);
        _app.ApplyMode(ShellMode.Night);
        await Shot("login_night");
        ExpectReadable(login, "LoginCard", "sign-in (Snowy night)");
        ExpectReadable(login, "NewClientBanner", "New client banner on sign-in (Snowy night)", inset: 4f);
        ExpectReadableButtons(login, "Snowy night");

        var r = await login.SubmitToken("not-a-real-token");
        Expect(r?.Outcome == ApiOutcome.SignIn && login.LastOutcome == ApiOutcome.SignIn && r.Problem == ApiProblem.TokenRejected &&
            login.ErrorTitle == "Token not accepted" && r.Message.Contains("didn't accept that token", StringComparison.Ordinal),
            $"wrong token shows 'Token not accepted' with a next step ({r?.Message})");
        await Shot("login_wrong_token_night");

        var serverField = login.FindChild("LoginServer", recursive: true, owned: false) as LineEdit;
        serverField.Text = "http://127.0.0.1:9";
        var dead = await login.SubmitToken("not-a-real-token");
        Expect(dead?.Outcome == ApiOutcome.Unavailable && login.LastOutcome == ApiOutcome.Unavailable &&
            dead.Message.Contains("local server", StringComparison.Ordinal) &&
            dead.Message.Contains("node server/index.mjs", StringComparison.Ordinal),
            $"dead address is 'Server unavailable' ({dead?.Message})");
        Expect(dead?.Problem == ApiProblem.Unreachable && login.ErrorTitle == "Can't reach the server" &&
            dead.Message.StartsWith("Can't reach the local server", StringComparison.Ordinal),
            "dead address shows 'Can't reach the server' and how to start the local server");
        _app.ApplyMode(ShellMode.Day);
        await Shot("login_unavailable_day");
        int badAddressRequests = _app.Api.RequestsStarted;
        serverField.Text = "ftp://nope";
        var badAddress = await login.SubmitToken("not-a-real-token");
        Expect(badAddress == null && login.ErrorTitle == "Check the server address" &&
            _app.Api.RequestsStarted == badAddressRequests && _app.Screen == login,
            "a bad server address shows 'Check the server address' and sends nothing");
        serverField.Text = _url;

        // ---- Discord sign-in: button + code-entry readability in Day and Snowy night, and a wrong code signs nobody in
        Expect(login.FindChild("LoginDiscord", recursive: true, owned: false) is Button { Disabled: false, Text: "Sign in with Discord" },
            "sign-in shows a Sign in with Discord button");
        Expect(login.FindChild("LoginDiscordStep", recursive: true, owned: false) is Label { Visible: true } &&
            login.DiscordStep == LoginScreen.DiscordStepOpen,
            "sign-in shows the calm Discord step line (Step 1 of 2) before anything is sent");
        var discordCodeRow = (Control)login.FindChild("LoginDiscordCodeRow", recursive: true, owned: false);
        var discordHint = (Label)login.FindChild("LoginDiscordHint", recursive: true, owned: false);
        discordCodeRow.Visible = true;
        discordHint.Text = "Discord opened for Local in your browser. Approve Second Crown there, then enter the 8-character code shown on the page.";
        discordHint.Visible = true;
        await Frames();
        ExpectReadable(login, "LoginCard", "Discord code entry (Snowy night)");
        ExpectReadableButtons(login, "Discord code entry (Snowy night)");
        _app.ApplyMode(ShellMode.Day);
        await Frames();
        ExpectReadable(login, "LoginCard", "Discord code entry (Day)");
        ExpectReadableButtons(login, "Discord code entry (Day)");
        discordCodeRow.Visible = false;
        discordHint.Visible = false;
        discordHint.Text = "";
        await Frames();
        var discordBad = await login.SubmitDiscordCode("ZZZZ-ZZZZ");
        Expect(discordBad is { IsOk: false } &&
            login.LastOutcome is ApiOutcome.Refused or ApiOutcome.Unavailable &&
            login.FindChild("LoginError", recursive: true, owned: false) is Control { Visible: true } &&
            _app.Screen == login && _app.Api.Token.Length == 0,
            $"a wrong Discord code does not sign in ({discordBad?.Message})");
        Expect(login.DiscordStep == LoginScreen.DiscordStepRetry,
            $"a wrong Discord code turns the step line into a calm retry hint ({login.DiscordStep})");
        var stepLabel = login.FindChild("LoginDiscordStep", recursive: true, owned: false) as Label;
        login.SetDiscordStepForCheck(null);
        var discordWithoutHint = await login.SubmitDiscordCode("BADCODE1");
        Expect(discordWithoutHint != null && !discordWithoutHint.IsOk && login.DiscordStep == "" &&
            _app.Screen == login && _app.Api.Token.Length == 0,
            "when the Discord step hint is unavailable, the sign-in flow continues normally");
        login.SetDiscordStepForCheck(stepLabel);
        Expect(discordBad?.Problem switch
            {
                ApiProblem.DiscordNotSetUp => login.ErrorTitle == "Discord isn't available here" &&
                    discordBad.Message.Contains("isn't set up", StringComparison.Ordinal),
                ApiProblem.DiscordBadCode => login.ErrorTitle == "Code didn't work" && discordBad.Message == ShellErrors.DiscordBadCode,
                _ => false,
            }, $"a wrong Discord code names the cause: Discord not set up here, or a bad code ({login.ErrorTitle})");

        // ---- guest sign-in
        r = await login.SubmitGuest("Shell Check");
        Expect(r?.IsOk == true, $"guest sign-in ({r?.Message})");
        if (_app.Screen is not AppShell shell) { Expect(false, "menu opens after sign-in"); return; }
        Expect(_app.Api.Token.Length > 0 && _app.Session.AccountId.Length > 0, "token kept as identity");
        await Frames();

        string id = _app.Session.AccountId;
        string token = _app.Api.Token;
        Click(shell, "Navresearch");
        await WaitForIdle(shell);
        Expect(shell.View.HasView && shell.View.Stores == null &&
            TechStatus(shell, "field_drills") == "No server stores" &&
            TechAction(shell, "field_drills") is { Visible: true, Disabled: true, Text: "Start" } &&
            shell.FindChild("PrimaryAction", recursive: true, owned: false) is Button { Visible: true, Disabled: true },
            "both Start buttons explain a confirmed missing store copy and stay disabled");
        var seed = await _app.Api.Call("/api/guild/stores", new JsonObject
        {
            ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 65, ["Gold"] = 300 },
        });
        // Without a guild, the rules reply can be Refused even though the store copy was saved.
        Expect(seed.Body?["stores"] is JsonObject, $"test stores reported to the local server ({seed.Outcome}: {seed.Message})");
        await _app.Resume();
        if (_app.Screen is not AppShell resumed) { Expect(false, "saved token opens the menu"); return; }
        shell = resumed;
        Expect(_app.Session.AccountId == id && _app.Api.Token == token, "saved token resolves to the same confirmed account");
        await WaitForIdle(shell);
        shell = await DiscordPersistence(id, token);
        if (shell == null || _app.Screen != shell) return;
        await LiveBadge();

        // ---- Home
        r = await shell.Refresh();
        Expect(r?.IsOk == true && shell.View.HasView, "Home refresh confirms a view");
        Expect(shell.View.Stores != null && shell.View.Have("Food") == 400 &&
            shell.FindChild("HomeFood", recursive: true, owned: false) is Label { Text: "400" }, "Home shows the server's stores");
        Expect(_app.Backdrop.Scene == BackdropScene.Hold, "Home shows the hold courtyard");
        // The menu's own startup read and the read above are two confirmed copies of the same stores.
        Expect(AllResourceCards(shell) && HomeAmount(shell, "Stone") == "65" &&
            ServerView.StoreNames.All(s => HomeStatus(shell, s) == "No change since last update"),
            "Home shows four resource cards with living icons, confirmed amounts and status lines");
        Expect(ServerView.StoreNames.All(s => !HomeIcon(shell, s).Pulsing),
            "an unchanged confirmed copy lights no Home icon");
        if (r?.IsOk == true && r.Body?["stores"] is JsonObject) CheckHomeTrend(r);
        var raisedStone = await _app.Api.Call("/api/guild/stores", new JsonObject
        {
            ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 70, ["Gold"] = 300 },
        });
        Expect(ShellApi.Long(raisedStone.Body?["stores"] as JsonObject, "Stone") == 70, "raised test Stone is saved on the server");
        Click(shell, "Refresh");
        Expect(shell.Busy && HomeAmount(shell, "Stone") == "65" && !HomeIcon(shell, "Stone").Pulsing,
            "the footer refresh preserves Stone until the server confirms the gain");
        await WaitForIdle(shell);
        Expect(HomeAmount(shell, "Stone") == "70" && HomeStatus(shell, "Stone") == "+5 since last update" &&
            HomeIcon(shell, "Stone") is { Pulsing: true, PulseGain: true }, "the confirmed Stone gain lights its rim green");
        Click(shell, "Navsettings");
        Click(shell, "Navhome");
        Expect(!HomeIcon(shell, "Stone").Pulsing && HomeStatus(shell, "Stone") == "+5 since last update",
            "leaving Home dismisses the rim highlight and keeps the confirmed change");
        // Lower Stone on the server (70 → 60 still leaves Tempered Steel short later), then refresh from the card.
        var lowered = await _app.Api.Call("/api/guild/stores", new JsonObject
        {
            ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 60, ["Gold"] = 300 },
        });
        Expect(lowered.Body?["stores"] is JsonObject, $"lowered test Stone reported ({lowered.Outcome}: {lowered.Message})");
        long homeAt = shell.View.ConfirmedAtMs;
        int linkBeforeRefresh = shell.Link.Confirmed;
        string linkTextBeforeRefresh = (shell.FindChild("ServerLinkLine", recursive: true, owned: false) as Label)?.Text;
        Click(shell, "HomeRefresh");
        Expect(shell.Busy && shell.View.ConfirmedAtMs == homeAt && HomeAmount(shell, "Stone") == "70" &&
            HomeStatus(shell, "Stone") == "+5 since last update" &&
            shell.Link.Confirmed == linkBeforeRefresh &&
            (shell.FindChild("ServerLinkLine", recursive: true, owned: false) as Label)?.Text == linkTextBeforeRefresh &&
            shell.FindChild("StoresNote", recursive: true, owned: false) is Label { Text: "Waiting for the server…" } &&
            shell.FindChild("HomeRefresh", recursive: true, owned: false) is Button { Disabled: true } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh stores" } &&
            !HomeIcon(shell, "Stone").Pulsing,
            "both refresh controls wait while the confirmed Stone card and multiplayer line stay visible");
        await WaitForIdle(shell);
        Expect(shell.View.ConfirmedAtMs > homeAt && HomeAmount(shell, "Stone") == "60" &&
            HomeStatus(shell, "Stone") == "−10 since last update" && HomeAmount(shell, "Food") == "400" &&
            HomeStatus(shell, "Food") == "No change since last update" &&
            shell.Link.Confirmed == linkBeforeRefresh + 1 && shell.Link.Route == "POST /api/research/fetch" &&
            shell.FindChild("HomeStoneStatus", recursive: true, owned: false) is Label { ThemeTypeVariation: var tone } &&
            tone == "Warn",
            "a confirmed card Refresh updates the Stone card, its status line, and the multiplayer line");
        Expect(HomeIcon(shell, "Stone") is { Pulsing: true, PulseGain: false } && !HomeIcon(shell, "Food").Pulsing &&
            !HomeIcon(shell, "Gold").Pulsing,
            "only the confirmed Stone change lights its icon (amber for spending)");
        await Shot("home_day");
        ExpectReadable(shell, "Content", "Home (Day)");
        ExpectReadable(shell, "ServerLink", "multiplayer status line (Day)", inset: 4f);
        ExpectReadable(shell, "NewClientBanner", "New client banner on Home (Day)", inset: 4f);
        ExpectNewClientBanner(shell, "Home, after confirmed replies");
        ExpectReadable(shell, "ServerBadge", "server badge (Day)", inset: 4f);
        ExpectReadable(shell, "ShellClock", "top-bar clock (Day)", inset: 4f);
        ExpectReadableResources(shell, "Day");
        ExpectReadableButtons(shell, "Home (Day)");
        await ExpectIconCadence(ServerView.StoreNames.Select(s => shell.FindChild("ResourceIcon_" + s, recursive: true, owned: false) as Control).ToArray(),
            ServerView.StoreNames.Length, "Home resource icons (Day)");
        _app.ApplyMode(ShellMode.Night);
        await Shot("home_night");
        ExpectReadable(shell, "Content", "Home (Snowy night)");
        ExpectReadable(shell, "ServerLink", "multiplayer status line (Snowy night)", inset: 4f);
        ExpectReadable(shell, "NewClientBanner", "New client banner on Home (Snowy night)", inset: 4f);
        ExpectReadable(shell, "ServerBadge", "server badge (Snowy night)", inset: 4f);
        ExpectReadable(shell, "ShellClock", "top-bar clock (Snowy night)", inset: 4f);
        await ClockCheck(shell);
        ExpectReadableResources(shell, "Snowy night");
        ExpectReadableButtons(shell, "Home (Snowy night)");
        await ExpectIconCadence(ServerView.StoreNames.Select(s => shell.FindChild("ResourceIcon_" + s, recursive: true, owned: false) as Control).ToArray(),
            ServerView.StoreNames.Length, "Home resource icons (Snowy night)");
        homeAt = shell.View.ConfirmedAtMs;
        var linkLine = shell.FindChild("ServerLinkLine", recursive: true, owned: false) as Label;
        string linkBefore = linkLine?.Text;
        int linkCount = shell.Link.Confirmed;
        Expect(shell.Link.HasReply && shell.Link.Url == ShellApi.Normalize(_url) && shell.Link.Route == "POST /api/research/fetch" &&
            shell.Link.ConfirmedAtMs == homeAt && linkLine?.ThemeTypeVariation == "Good" &&
            linkBefore?.StartsWith($"Local server (this PC) · {ShellApi.Normalize(_url)} · last confirmed reply ", StringComparison.Ordinal) == true,
            "Home's multiplayer line names the local server and its last confirmed reply");
        _app.Api.SetBase("http://127.0.0.1:9");
        Click(shell, "Refresh");
        await WaitForIdle(shell);
        _app.Api.SetBase(_url);
        var unavailableStatus = shell.FindChild("Status", recursive: true, owned: false) as Label;
        var account = shell.FindChild("HomeAccountSummary", recursive: true, owned: false) as Label;
        var badge = shell.FindChild("ServerBadge", recursive: true, owned: false) as Control;
        var badgeLabel = shell.FindChild("ServerBadgeLabel", recursive: true, owned: false) as Label;
        Expect(unavailableStatus?.Text.StartsWith("Server unavailable", StringComparison.Ordinal) == true &&
            shell.View.ConfirmedAtMs == homeAt && HomeAmount(shell, "Stone") == "60" &&
            HomeStatus(shell, "Stone") == "−10 since last update" &&
            badge?.IsVisibleInTree() == true && badgeLabel?.Text == "Local" &&
            badge.TooltipText.StartsWith("Local server (this PC)", StringComparison.Ordinal) &&
            !badge.TooltipText.Contains(_url, StringComparison.Ordinal) &&
            account?.Text.Contains($"Local · Server: {_url}", StringComparison.Ordinal) == true &&
            account.Text.EndsWith($"Server: {_url}", StringComparison.Ordinal) &&
            shell.FindChild("HomeRefresh", recursive: true, owned: false) is Button { Disabled: false } &&
            ServerView.StoreNames.All(s => !HomeIcon(shell, s).Pulsing),
            "an unavailable footer Refresh keeps the balance, change, and signed-in server visible and lights no icon");
        Expect(shell.Link.Confirmed == linkCount && linkLine?.Text == linkBefore && shell.Link.ConfirmedAtMs == homeAt,
            "an unavailable Refresh leaves the multiplayer line unchanged");

        await HoldSummary(shell);
        await Inventory(shell);

        // ---- Research
        Click(shell, "Navresearch");
        await Frames();
        Expect(_app.Backdrop.Scene == BackdropScene.Research, "Research shows the library scene");
        Expect(ResearchTree.Techs.Count == 6, "research.json lists six techs");
        Expect(AllTechCards(shell) && TechStatus(shell, "field_drills") == "Ready" && TechStatus(shell, "herb_lore") == "Ready" &&
            TechStatus(shell, "tempered_steel") == "Locked" && TechStatus(shell, "royal_library") == "Locked" &&
            TechAction(shell, "field_drills") is { Visible: true, Text: "Start" } && TechAction(shell, "tempered_steel") is { Visible: false },
            "Research shows six tech cards with living icons and confirmed statuses");
        Expect(ResearchTree.Techs.All(t =>
                shell.FindChild("TechType_" + t.Id, recursive: true, owned: false) is Control { Visible: true } &&
                shell.FindChild("TechBlurb_" + t.Id, recursive: true, owned: false) is Label { Text.Length: > 0 } &&
                shell.FindChild("TechBonus_" + t.Id, recursive: true, owned: false) is Label bonus && bonus.Text == "Bonus · " + t.Summary &&
                shell.FindChild("TechBadge_" + t.Id, recursive: true, owned: false) is Control { Visible: true } &&
                shell.FindChild("TechDetails_" + t.Id, recursive: true, owned: false) is Control { Visible: true }) &&
            ResearchPanel.Flavor.Count == ResearchTree.Techs.Count && TechIcon.MotifFor("watch_rota") == TechIcon.Motif.Lens &&
            ResearchTree.Techs.Select(t => TechIcon.MotifFor(t.Id)).Distinct().Count() == ResearchTree.Techs.Count,
            "each research card has a type chip, description, bonus, cost inset and status badge, and its own living icon");
        {
            var grid = (GridContainer)shell.FindChild("TechGrid", recursive: true, owned: false);
            var cards = grid.GetChildren().ToArray();
            var statuses = ResearchTree.Techs.Select(t => TechStatus(shell, t.Id)).ToArray();
            var costs = ResearchTree.Techs.Select(t => TechCost(shell, t.Id)).ToArray();
            var reported = await _app.Api.Call("/api/guild/stores", new JsonObject
            {
                ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 60, ["Gold"] = 300 },
            });
            // A guest can receive NoGuild with confirmed stores in this route's reply.
            Expect(reported.Body?["stores"] is JsonObject updated && ShellApi.Long(updated, "Gold") == 300 && shell.View.Have("Gold") == 320,
                $"Node has a newer Gold balance before Research refreshes the confirmed view ({reported.Message})");
            long before = shell.View.ConfirmedAtMs;
            int requests = _app.Api.RequestsStarted;
            Click(shell, "ResearchRefresh");
            Expect(shell.Busy && shell.ResearchRefreshing && shell.View.ConfirmedAtMs == before &&
                shell.View.Have("Gold") == 320 && HomeAmount(shell, "Gold") == "320" &&
                grid.GetChildren().SequenceEqual(cards) && ResearchTree.Techs.Select(t => TechStatus(shell, t.Id)).SequenceEqual(statuses) &&
                ResearchTree.Techs.Select(t => TechCost(shell, t.Id)).SequenceEqual(costs) &&
                shell.FindChild("ResearchRefresh", recursive: true, owned: false) is Button { Disabled: true } &&
                shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true } &&
                TechAction(shell, "field_drills") is { Disabled: true } &&
                ResearchReadStatus(shell).StartsWith("Refreshing research", StringComparison.Ordinal) &&
                _app.Api.RequestsStarted == requests + 1,
                "Refresh research sends one read and keeps every card on its last confirmed status while waiting");
            await WaitForIdle(shell);
            Expect(shell.LastResearchRead?.IsOk == true && shell.View.ConfirmedAtMs >= before && !shell.ResearchRefreshing &&
                ResearchReadStatus(shell) == "" && grid.GetChildren().SequenceEqual(cards) &&
                ResearchTree.Techs.Select(t => TechStatus(shell, t.Id)).SequenceEqual(statuses) &&
                shell.View.Have("Gold") == 300 && HomeAmount(shell, "Gold") == "300" && InventoryAmount(shell, "Gold") == "300" &&
                (shell.FindChild("ResearchConfirmed", recursive: true, owned: false) as Label)?.Text.StartsWith("Last confirmed at", StringComparison.Ordinal) == true &&
                shell.FindChild("Refresh", recursive: true, owned: false) is Button { Text: "Refresh research" },
                "the confirmed research read updates the desk and shared Gold balance while reusing the cards");
        }
        await Shot("research_night");
        Click(shell, "TechAction_field_drills");
        Expect(shell.Busy && shell.View.ActiveId == null && TechStatus(shell, "field_drills") == "Ready" &&
            TechAction(shell, "field_drills") is { Disabled: true } &&
            TechCost(shell, "field_drills").StartsWith("Cost · ", StringComparison.Ordinal) &&
            shell.View.Have("Food") == 400, "the card's Start keeps its status and unpaid cost until the server confirms");
        await WaitForIdle(shell);
        Expect(shell.View.ActiveId == "field_drills" && shell.View.ActiveFinishesMs - shell.View.ActiveStartedMs == ResearchTree.Find("field_drills").DurationMs,
            "Start confirms Field Drills and its server deadline");
        Expect(shell.View.Have("Food") == 340 && shell.View.Have("Wood") == 260, "confirmed start deducts 60 Food and 40 Wood");
        Expect(HomeAmount(shell, "Food") == "340" && HomeStatus(shell, "Food") == "−60 since last update" &&
            HomeStatus(shell, "Stone") == "No change since last update", "Home's cards show the confirmed debit");
        if (shell.View.ActiveId != "field_drills") return;
        Expect(TechStatus(shell, "field_drills").StartsWith("In progress", StringComparison.Ordinal) &&
            TechAction(shell, "field_drills") is { Visible: false } && TechStatus(shell, "herb_lore") == "Waiting" &&
            TechCost(shell, "field_drills").StartsWith("Paid · ", StringComparison.Ordinal),
            "the confirmed start shows In progress and Paid on its card and Waiting on the others");

        long confirmed = shell.View.ConfirmedAtMs;
        int linkBeforeRefusal = shell.Link.Confirmed;
        long linkTimeBeforeRefusal = shell.Link.ConfirmedAtMs;
        var early = await shell.ClaimResearch("field_drills");
        Expect(early?.Outcome == ApiOutcome.Refused && shell.View.ConfirmedAtMs == confirmed &&
            shell.View.ActiveId == "field_drills" && !shell.View.Completed.Contains("field_drills") && shell.View.Have("Food") == 340 &&
            shell.Link.Confirmed == linkBeforeRefusal && shell.Link.ConfirmedAtMs == linkTimeBeforeRefusal,
            $"early claim refused and view/multiplayer line retained ({early?.Message})");
        Expect(TechStatus(shell, "field_drills").StartsWith("In progress", StringComparison.Ordinal), "a refused claim leaves the card In progress");
        CheckUnconfirmedReplies(shell.View, early);
        ((ResearchPanel)shell.Panel("research")).Select("field_drills");
        await Shot("research_active_night");
        _app.ApplyMode(ShellMode.Day);
        ((ResearchPanel)shell.Panel("research")).Select("royal_library");
        await Shot("research_day");

        _app.Api.SetBase("http://127.0.0.1:9");
        Click(shell, "Refresh");
        await WaitForIdle(shell);
        Expect(shell.LastResearchRead?.Outcome == ApiOutcome.Unavailable && confirmed == shell.View.ConfirmedAtMs &&
            shell.View.Have("Food") == 340, "unavailable server keeps the last confirmed balances");
        Expect(TechStatus(shell, "field_drills").StartsWith("In progress", StringComparison.Ordinal) &&
            TechCost(shell, "field_drills").StartsWith("Paid · ", StringComparison.Ordinal) &&
            ResearchReadStatus(shell).StartsWith("Refresh unavailable.", StringComparison.Ordinal) &&
            ResearchReadStatus(shell).EndsWith("Showing the last confirmed research.", StringComparison.Ordinal),
            "an unavailable Refresh research keeps the cards and says the research shown is the last confirmed");
        await Shot("research_unavailable_day");
        ExpectReadable(shell, "ResearchReadFeedback", "Research outage feedback (Day)", inset: 6f);
        _app.ApplyMode(ShellMode.Night);
        await Shot("research_unavailable_night");
        ExpectReadable(shell, "ResearchReadFeedback", "Research outage feedback (Snowy night)", inset: 6f);
        _app.ApplyMode(ShellMode.Day);
        _app.Api.SetBase(_url);
        ((ResearchPanel)shell.Panel("research")).Select("field_drills");
        await ToSignal(GetTree().CreateTimer((shell.View.RemainingMs + 1100) / 1000.0), SceneTreeTimer.SignalName.Timeout);
        ((ResearchPanel)shell.Panel("research")).Select("field_drills");
        await Frames();
        Expect(!shell.View.Completed.Contains("field_drills") && TechStatus(shell, "field_drills") == "Claimable" &&
            TechAction(shell, "field_drills") is { Visible: true, Text: "Claim" }, "elapsed timer alone does not unlock research");
        _app.Api.SetBase("http://127.0.0.1:9");
        Click(shell, "TechAction_field_drills");
        await WaitForIdle(shell);
        _app.Api.SetBase(_url);
        Expect(TechStatus(shell, "field_drills") == "Claimable" && !shell.View.Completed.Contains("field_drills") &&
            TechAction(shell, "field_drills") is { Visible: true, Disabled: false } && shell.View.ConfirmedAtMs == confirmed,
            "an unavailable Claim keeps the card and stores confirmed and allows a retry");
        Click(shell, "TechAction_field_drills");
        Expect(shell.Busy && !shell.View.Completed.Contains("field_drills") && TechStatus(shell, "field_drills") == "Claimable" &&
            TechAction(shell, "field_drills") is { Disabled: true },
            "the card's Claim waits for the server before changing");
        await WaitForIdle(shell);
        Expect(shell.View.Completed.Contains("field_drills") && shell.View.ActiveId == null && shell.View.Have("Food") == 340,
            "Claim confirms the unlock without another charge");
        Expect(ResearchReadStatus(shell) == "" && TechStatus(shell, "field_drills") == "Complete" && TechStatus(shell, "tempered_steel") == "Stores short" &&
            TechAction(shell, "tempered_steel") is { Visible: true, Disabled: true, Text: "Start" } &&
            TechStatus(shell, "herb_lore") == "Ready", "the confirmed claim completes the card, shows the unlocked tech's store shortfall, and clears the stale read error");
        await Shot("research_claimed_day");

        await Bank(shell);
        await Combat(shell);
        await Character(shell);
        await Skills(shell);
        await Guild(shell);
        await Quests(shell);
        await Events(shell);
        await Map(shell);
        await Settings(shell);
        await Backgrounds(shell);
        await Weather(shell);
        await PlayerControls(shell);
        await Sound(shell);

        _app.Api.Token = "not-a-real-token";
        var rejected = await shell.Refresh();
        Expect(rejected?.Outcome == ApiOutcome.SignIn && !_app.Session.HasToken &&
            _app.Screen is LoginScreen { LastOutcome: ApiOutcome.SignIn }, "a research 401 returns to sign-in and clears the session");
        if (_app.Screen is not LoginScreen signedOut) return;
        r = await signedOut.SubmitToken(token);
        Expect(r?.IsOk == true && _app.Screen is AppShell && _app.Session.AccountId == id, "pasted token signs back in to the same account");
        if (_app.Screen is not AppShell again) return;
        string pasted = token;
        token = _app.Api.Token;
        bool viaRenew = again.Link.Route == "POST " + ShellApi.RenewPath;
        var stale = await _app.Api.Me(pasted);
        Expect(token.Length > 0 && token != pasted && _app.Session.Token == token && viaRenew &&
            stale.Outcome == ApiOutcome.SignIn && ShellApi.Str(stale.Body, "reason") == "unknown",
            "a pasted token is swapped for a fresh one (POST /auth/renew): the pasted copy no longer works");
        Expect(again.Settings.HasView && again.Settings.FromSignIn && again.Settings.ConfirmedAtMs == r.ServerDateMs,
            "the token sign-in reply seeds Settings' last confirmed sign-in");

        await Frames();
        await WaitForIdle(again);
        Click(again, "Navsettings");
        _app.SetMode(ShellMode.Night);
        var pending = again.RefreshSettings();
        Click(again, "SettingsLogout");
        var confirmLogout = (ConfirmationDialog)again.FindChild("LogoutConfirm", recursive: true, owned: false);
        Expect(confirmLogout.Visible && _app.Screen == again && _app.Session.HasToken && again.SettingsRefreshing,
            "Settings log out waits for confirmation during a refresh");
        confirmLogout.GetOkButton().EmitSignal(Button.SignalName.Pressed);
        await pending;
        if (_app.PendingSignOut != null) await _app.PendingSignOut;
        await Frames();
        var revoked = await _app.Api.Me(token);
        Expect(_app.Screen is LoginScreen { LastOutcome: null } && revoked.Outcome == ApiOutcome.SignIn &&
            ShellApi.Str(revoked.Body, "reason") == "unknown",
            "Sign out asks the server to end the token (POST /auth/logout): a copy of it no longer works, and no error is shown");
        var savedSession = ShellSession.Load(_app.Session.FilePath);
        Expect(_app.Screen is LoginScreen && !_app.Session.HasToken && _app.Api.Token == "" &&
            !savedSession.HasToken && savedSession.AccountId == "" && savedSession.BaseUrl == _url &&
            savedSession.Night, "confirmed log out clears the saved account and keeps server and style preferences");
        Expect(ShellApp.StartScreen(savedSession, ShellServer.Resolve(null, null, savedSession.SavedUrl).Source) == ShellApp.Start.Login,
            "after sign out the next launch opens sign-in instead of reusing a token");
        Expect(_app.Screen is LoginScreen loggedOut && loggedOut.FindChild("HoldPresence", recursive: true, owned: false) == null &&
            loggedOut.FindChild("HoldCheck", recursive: true, owned: false) == null &&
            again.HoldPresence.Line(_app.Session.HasToken) == HoldPresenceView.SignedOut,
            "signed out: the shared hold presence line is hidden and the view gives the sign-in prompt");
        Expect(_app.Screen is LoginScreen loggedOutHold && loggedOutHold.FindChild("HoldSummaryCard", recursive: true, owned: false) == null &&
            loggedOutHold.FindChild("HoldSummaryRefresh", recursive: true, owned: false) == null &&
            loggedOutHold.FindChild("HoldBuildFarm", recursive: true, owned: false) == null &&
            again.Hold.Headline(_app.Session.HasToken) == HoldSummaryView.SignedOut,
            "signed out: the Your hold summary is hidden and the view gives 'Sign in to see your hold'");

        _app.Session.Token = "not-a-valid-saved-token";
        _app.Session.Save();
        await _app.Resume();
        var afterInvalidResume = ShellSession.Load(_app.Session.FilePath);
        Expect(_app.Screen is LoginScreen expiredLogin && !_app.Session.HasToken && !afterInvalidResume.HasToken &&
            expiredLogin.ErrorTitle == "Please sign in again" &&
            expiredLogin.FindChild("LoginError", recursive: true, owned: false) is Control { Visible: true },
            "an invalid saved token on startup is cleared and returns to sign-in with 'Please sign in again'");

        await EndedSessions();
        await SwitchServer();

        string bankToken = OS.GetEnvironment("SECOND_CROWN_SHELL_TEST_BANK_TOKEN");
        if (!string.IsNullOrWhiteSpace(bankToken)) await SignedInBank(bankToken);
    }

    /// <summary>
    /// Home's Your hold card against the real server: unread until Refresh hold, one read-only GET /hold/summary per
    /// press, "No saved hold yet" for the fresh guest, then the real summary after a disposable loopback save
    /// (PUT /save), an outage that keeps the last confirmed card, contrast in Day and Snowy night, and the view's
    /// parsing of odd replies. Leaves the style on Snowy night.
    /// </summary>
    private async Task HoldSummary(AppShell shell)
    {
        Click(shell, "Navhome");
        await Frames();
        Label L(string name) => shell.FindChild(name, recursive: true, owned: false) as Label;
        Control C(string name) => shell.FindChild(name, recursive: true, owned: false) as Control;
        string Chip(string name, string part) => (C(name)?.FindChild(part, recursive: true, owned: false) as Label)?.Text;
        Button HoldButton() => shell.FindChild("HoldSummaryRefresh", recursive: true, owned: false) as Button;
        var card = shell.FindChild("HoldSummaryCard", recursive: true, owned: false) as Control;
        var headline = L("HoldSummaryHeadline");
        Expect(_app.Session.HasToken && card != null && card.IsVisibleInTree() && headline != null &&
            !shell.Hold.HasView && shell.LastHoldRead == null && headline.Text == HoldSummaryView.NotChecked &&
            L("HoldSummaryResources") is { Visible: false } && L("HoldSummaryBuildings") is { Visible: false } &&
            C("HoldSummaryStoresBox") is { Visible: false } && C("HoldSummaryBuildingsBox") is { Visible: false } &&
            L("HoldSummaryArmy") is { Visible: false } && L("HoldSummaryRecent") is { Visible: false } &&
            L("HoldSummaryResearch") is { Visible: false } && L("HoldSummaryCulture") is { Visible: false } &&
            L("HoldSummaryWalls") is { Visible: false } && L("HoldSummaryVision") is { Visible: false } &&
            HoldButton() is { Visible: true, Disabled: false, Text: HoldSummaryView.RefreshLabel, TooltipText: HoldSummaryView.RefreshTooltip },
            "signed in: Home shows the Your hold card, unread until Refresh hold");
        Expect(L("HoldSummaryHint") is { Visible: true, Text: HoldSummaryView.HintUnread },
            "the unread hold list shows a calm hint to press Refresh hold once");
        if (card == null || headline == null) return;

        // Build farm: shown beside Refresh hold, disabled until a hold with a server savedAt is loaded; a forced press sends nothing.
        var buildFarm = shell.FindChild("HoldBuildFarm", recursive: true, owned: false) as Button;
        int beforeFarm = _app.Api.RequestsStarted;
        buildFarm?.EmitSignal(Button.SignalName.Pressed);
        await Frames();
        Expect(buildFarm is { Disabled: true, Text: HoldSummaryView.BuildFarmLabel, TooltipText: HoldSummaryView.BuildFarmNeedsHoldTooltip } &&
            buildFarm.IsVisibleInTree() && _app.Api.RequestsStarted == beforeFarm && !shell.Busy && !shell.CanBuildFarm &&
            headline.Text == HoldSummaryView.NotChecked && _app.Api.IntentRequestsStarted == 0 && shell.LastHoldBuild == null,
            "before Refresh hold, Build farm is disabled with a 'Refresh hold first' tooltip, and a forced press sends no request");

        long storesAt = shell.View.ConfirmedAtMs;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "HoldSummaryRefresh");
        Expect(shell.HoldRefreshing && _app.Api.RequestsStarted == requests + 1 && headline.Text == HoldSummaryView.NotChecked &&
            HoldButton() is { Disabled: true, Text: HoldSummaryView.RefreshBusyLabel },
            "Refresh hold sends one read and keeps the card until the server replies");
        Expect(L("HoldSummaryNote") is { Visible: true, Text: HoldSummaryView.RefreshStarted } &&
            HoldSummaryView.RefreshProgress(4) == HoldSummaryView.RefreshSlow,
            "while Refresh hold runs, a calm progress note says it is asking the server");
        Expect(L("HoldSummaryHint") is { Visible: true, Text: HoldSummaryView.HintLoading },
            "while the hold list loads, the hint says it is gathering stores and buildings");
        await WaitForIdle(shell);
        Expect(shell.LastHoldRead is { IsOk: true, ServerDateMs: > 0 } && shell.Hold.Known && !shell.Hold.HasHold &&
            headline.Text == HoldSummaryView.NoHold && _app.Api.RequestsStarted == requests + 1 &&
            shell.View.ConfirmedAtMs == storesAt && shell.Link.Route == "GET /hold/summary",
            $"a confirmed GET /hold/summary for a guest with no save says '{HoldSummaryView.NoHold}' and leaves the stores alone");
        Expect(L("HoldSummaryHint") is { Visible: true, Text: HoldSummaryView.HintEmpty },
            "an empty hold list shows the calm empty-list hint");
        buildFarm?.EmitSignal(Button.SignalName.Pressed);
        await Frames();
        Expect(buildFarm is { Disabled: true, TooltipText: HoldSummaryView.BuildFarmNeedsHoldTooltip } && !shell.CanBuildFarm &&
            _app.Api.RequestsStarted == requests + 1 && _app.Api.IntentRequestsStarted == 0,
            "with no saved hold (no savedAt), Build farm stays disabled and a forced press sends nothing");

        // A disposable hold for the loopback guest, saved the way the web game saves (PUT /save).
        var fixture = new JsonObject
        {
            ["meta"] = new JsonObject { ["version"] = 1, ["seed"] = 7, ["tick"] = 120, ["lastRealTime"] = 0, ["playTimeMs"] = 12000 },
            ["resources"] = new JsonObject { ["gold"] = "310", ["food"] = "1250.7", ["wood"] = "80", ["stone"] = "45" },
            ["buildings"] = new JsonArray
            {
                new JsonObject { ["id"] = "b1", ["typeId"] = "farm", ["realmId"] = "player", ["x"] = 1, ["y"] = 1, ["level"] = 1, ["completesAtTick"] = null },
                new JsonObject { ["id"] = "b2", ["typeId"] = "farm", ["realmId"] = "player", ["x"] = 2, ["y"] = 1, ["level"] = 1, ["completesAtTick"] = 50 },
                new JsonObject { ["id"] = "b3", ["typeId"] = "lumber_camp", ["realmId"] = "player", ["x"] = 3, ["y"] = 1, ["level"] = 1, ["completesAtTick"] = 200 },
            },
            ["units"] = new JsonArray(), ["citizens"] = new JsonArray(), ["realms"] = new JsonArray(), ["characters"] = new JsonArray(),
            ["opinions"] = new JsonArray(), ["wars"] = new JsonArray(), ["factions"] = new JsonArray(), ["inputLog"] = new JsonArray(),
            ["unlocks"] = new JsonArray(),
            ["flags"] = new JsonObject { ["prestige_level"] = 1, ["settlement_name"] = "Shellcheck Hold" },
            ["board"] = new JsonObject(),
        };
        using (var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) })
        using (var put = new HttpRequestMessage(HttpMethod.Put, _url + "/save"))
        {
            put.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _app.Api.Token);
            put.Content = new StringContent(fixture.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
            using var saved = await client.SendAsync(put);
            Expect(saved.IsSuccessStatusCode, $"the disposable loopback hold was saved on Node (HTTP {(int)saved.StatusCode})");
        }
        Expect(headline.Text == HoldSummaryView.NoHold, "a new save on the server leaves the card alone until Refresh hold");
        Click(shell, "HoldSummaryRefresh");
        await WaitForIdle(shell);
        Expect(shell.Hold.HasHold && headline.Text == "Shellcheck Hold · Prestige 1" && headline.ThemeTypeVariation == "TechTitle" &&
            L("HoldSummaryResources") is { Text: "Food 1,250 · Wood 80 · Stone 45 · Gold 310" } &&
            L("HoldSummaryBuildings") is { Text: "3 buildings (1 under construction) · 2 Farm, 1 Lumber camp" } &&
            L("HoldSummaryNote") is { Visible: true } note && note.Text.StartsWith("Saved by the web game ", StringComparison.Ordinal) &&
            L("HoldSummaryConfirmed")?.Text.StartsWith("Server confirmed at ", StringComparison.Ordinal) == true &&
            shell.View.ConfirmedAtMs == storesAt,
            $"the confirmed hold summary shows name, prestige, resources and buildings ({headline.Text})");
        Expect(L("HoldSummaryHint") is { Visible: false }, "a shown hold list hides the hint");
        // The polished card: a Stores grid of chips, a Buildings caption with chips, the plain lines hidden behind them.
        Expect(C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryStoresGrid") is GridContainer { Columns: 4 } storesGrid &&
            storesGrid.GetChildCount() == 4 && Chip("HoldStore_Food", "Second") == "1,250" && Chip("HoldStore_Gold", "Second") == "310" &&
            Chip("HoldStore_Wood", "First") == "Wood" && L("HoldSummaryStoresTitle") is { Text: HoldSummaryView.StoresTitle } &&
            L("HoldSummaryResources") is { Visible: false },
            "loaded: the stores show as a four-chip grid (swatch, name, amount) instead of one long line");
        Expect(C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryBuildingsTitle") is { Text: "Buildings · 3 (1 under construction)" } &&
            C("HoldSummaryBuildingsFlow") is { Visible: true } flow && flow.GetChildCount() == 2 &&
            Chip("HoldBuilding_Farm", "First") == "2×" && Chip("HoldBuilding_Lumber camp", "Second") == "Lumber camp" &&
            L("HoldSummaryBuildingsEmpty") is { Visible: false } && L("HoldSummaryBuildings") is { Visible: false },
            "loaded: buildings show a count caption and one chip per type, largest first");
        Expect(L("HoldSummaryArmy") is { Visible: true, Text: HoldSummaryView.ArmyLine } army &&
            army.ThemeTypeVariation == "Dim" && army.MouseFilter == Control.MouseFilterEnum.Pass,
            "loaded: a calm, dim 'Army: not loaded yet' line sits under the buildings with an active hover tooltip and offers no action");
        // Research: a calm read-only placeholder line. No button, no request.
        var researchLabel = L("HoldSummaryResearch");
        Expect(researchLabel is { Visible: true, Text: HoldSummaryView.ResearchLine, TooltipText: HoldSummaryView.ResearchTooltip } &&
            researchLabel.ThemeTypeVariation == "Dim" && researchLabel.MouseFilter == Control.MouseFilterEnum.Pass &&
            researchLabel.GetChildCount() == 0,
            "loaded: a dim read-only research line says research is not part of the hold summary yet");
        // Culture: a calm read-only placeholder line. No button, no request.
        var cultureLabel = L("HoldSummaryCulture");
        Expect(cultureLabel is { Visible: true, Text: HoldSummaryView.CultureLine, TooltipText: HoldSummaryView.CultureTooltip } &&
            cultureLabel.ThemeTypeVariation == "Dim" && cultureLabel.MouseFilter == Control.MouseFilterEnum.Pass &&
            cultureLabel.GetChildCount() == 0 &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false },
            "loaded: a dim read-only culture line says culture is not part of the hold summary yet, and Build farm is enabled");
        // Walls: a calm read-only placeholder line, just under culture. No button, no request.
        var wallsLabel = L("HoldSummaryWalls");
        Expect(wallsLabel is { Visible: true, Text: HoldSummaryView.WallsLine, TooltipText: HoldSummaryView.WallsTooltip } &&
            wallsLabel.ThemeTypeVariation == "Dim" && wallsLabel.MouseFilter == Control.MouseFilterEnum.Pass &&
            wallsLabel.GetChildCount() == 0 && cultureLabel != null &&
            wallsLabel.GetIndex() == cultureLabel.GetIndex() + 1 &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false },
            "loaded: a dim read-only walls line under culture says walls are not part of the hold summary yet, and Build farm is enabled");
        // Vision: a calm read-only placeholder line, just under walls. No button, no request.
        var visionLabel = L("HoldSummaryVision");
        Expect(visionLabel is { Visible: true, Text: HoldSummaryView.VisionLine, TooltipText: HoldSummaryView.VisionTooltip } &&
            visionLabel.ThemeTypeVariation == "Dim" && visionLabel.MouseFilter == Control.MouseFilterEnum.Pass &&
            visionLabel.GetChildCount() == 0 && wallsLabel != null &&
            visionLabel.GetIndex() == wallsLabel.GetIndex() + 1 &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false },
            "loaded: a dim read-only vision line under walls says vision is not part of the hold summary yet, and Build farm is enabled");
        // Recent activity: today's summary has no recent list, so the calm placeholder shows. No button, no request.
        var recentLabel = L("HoldSummaryRecent");
        Expect(recentLabel is { Visible: true, Text: HoldSummaryView.RecentPending, TooltipText: HoldSummaryView.RecentTooltip } &&
            recentLabel.ThemeTypeVariation == "Dim" && recentLabel.MouseFilter == Control.MouseFilterEnum.Pass && recentLabel.GetChildCount() == 0 &&
            !shell.Hold.RecentKnown && shell.Hold.RecentText == null,
            $"loaded: a dim read-only recent-activity line says recent activity is not part of the summary yet ({recentLabel?.Text})");
        Expect(shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button
                { Disabled: false, Visible: true, Text: HoldSummaryView.BuildFarmLabel, TooltipText: HoldSummaryView.BuildFarmTooltip } &&
            shell.CanBuildFarm && shell.Hold.SavedAtMs > 0 && _app.Api.IntentRequestsStarted == 0,
            "with a loaded hold that has a server savedAt, Build farm is enabled with its build tooltip (nothing sent yet)");
        Node cur = card;
        while (cur != null && cur is not HomePanel) cur = cur.GetParent();
        var home = cur as HomePanel;
        var hintLabel = L("HoldSummaryHint");
        home?.SetHoldHintForCheck(null);
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            HoldButton() is { Visible: true, Disabled: false },
            "when the hold list hint is unavailable, the hold summary and Refresh button keep working");
        home?.SetHoldHintForCheck(hintLabel);
        var noteLabel = L("HoldSummaryNote");
        home?.SetHoldNoteForCheck(null);
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            HoldButton() is { Visible: true, Disabled: false },
            "when the refresh hold note is unavailable, the Refresh hold flow keeps working");
        home?.SetHoldNoteForCheck(noteLabel);
        home?.SetHoldBuildFarmForCheck(null);
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            HoldButton() is { Visible: true, Disabled: false },
            "when Build farm is unavailable, the hold summary and Refresh hold keep working");
        home?.SetHoldBuildFarmForCheck(buildFarm);
        home?.SetHoldRecentForCheck(null);
        if (recentLabel != null) recentLabel.Visible = false;
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryArmy") is { Visible: true } && HoldButton() is { Visible: true, Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false, Visible: true },
            "when the recent-activity line is unavailable, the hold card, Refresh hold and the enabled Build farm keep working");
        home?.SetHoldRecentForCheck(recentLabel);
        home?.OnViewChanged();
        Expect(L("HoldSummaryRecent") is { Visible: true, Text: HoldSummaryView.RecentPending },
            "with the recent-activity line back, it shows the placeholder again");
        int beforeResearch = _app.Api.RequestsStarted;
        home?.SetHoldResearchForCheck(null);
        if (researchLabel != null) researchLabel.Visible = false;
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryArmy") is { Visible: true } && L("HoldSummaryRecent") is { Visible: true } &&
            HoldButton() is { Visible: true, Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false, Visible: true } &&
            _app.Api.RequestsStarted == beforeResearch,
            "when the research line is unavailable, the hold card, Refresh hold and the enabled Build farm keep working");
        home?.SetHoldResearchForCheck(researchLabel);
        home?.OnViewChanged();
        Expect(L("HoldSummaryResearch") is { Visible: true, Text: HoldSummaryView.ResearchLine } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false } &&
            _app.Api.RequestsStarted == beforeResearch,
            "with the research line back, it shows the placeholder again, Build farm stays enabled and nothing was sent");
        int beforeCulture = _app.Api.RequestsStarted;
        home?.SetHoldCultureForCheck(null);
        if (cultureLabel != null) cultureLabel.Visible = false;
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryArmy") is { Visible: true } && L("HoldSummaryResearch") is { Visible: true } &&
            L("HoldSummaryRecent") is { Visible: true } && HoldButton() is { Visible: true, Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false, Visible: true } &&
            _app.Api.RequestsStarted == beforeCulture,
            "when the culture line is unavailable, the hold card, Refresh hold, the other lines and the enabled Build farm keep working");
        home?.SetHoldCultureForCheck(cultureLabel);
        home?.OnViewChanged();
        Expect(L("HoldSummaryCulture") is { Visible: true, Text: HoldSummaryView.CultureLine } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false } &&
            _app.Api.RequestsStarted == beforeCulture,
            "with the culture line back, it shows the placeholder again, Build farm stays enabled and nothing was sent");
        int beforeWalls = _app.Api.RequestsStarted;
        home?.SetHoldWallsForCheck(null);
        if (wallsLabel != null) wallsLabel.Visible = false;
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryArmy") is { Visible: true } && L("HoldSummaryResearch") is { Visible: true } &&
            L("HoldSummaryCulture") is { Visible: true } && L("HoldSummaryRecent") is { Visible: true } &&
            HoldButton() is { Visible: true, Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false, Visible: true } &&
            _app.Api.RequestsStarted == beforeWalls,
            "when the walls line is unavailable, the hold card, Refresh hold, the other lines and the enabled Build farm keep working");
        home?.SetHoldWallsForCheck(wallsLabel);
        home?.OnViewChanged();
        Expect(L("HoldSummaryWalls") is { Visible: true, Text: HoldSummaryView.WallsLine } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false } &&
            _app.Api.RequestsStarted == beforeWalls,
            "with the walls line back, it shows the placeholder again, Build farm stays enabled and nothing was sent");
        int beforeVision = _app.Api.RequestsStarted;
        home?.SetHoldVisionForCheck(null);
        if (visionLabel != null) visionLabel.Visible = false;
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            C("HoldSummaryStoresBox") is { Visible: true } && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryArmy") is { Visible: true } && L("HoldSummaryResearch") is { Visible: true } &&
            L("HoldSummaryCulture") is { Visible: true } && L("HoldSummaryWalls") is { Visible: true } &&
            L("HoldSummaryRecent") is { Visible: true } &&
            HoldButton() is { Visible: true, Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false, Visible: true } &&
            _app.Api.RequestsStarted == beforeVision,
            "when the vision line is unavailable, the hold card, Refresh hold, the other lines and the enabled Build farm keep working");
        home?.SetHoldVisionForCheck(visionLabel);
        home?.OnViewChanged();
        Expect(L("HoldSummaryVision") is { Visible: true, Text: HoldSummaryView.VisionLine } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false } &&
            _app.Api.RequestsStarted == beforeVision,
            "with the vision line back, it shows the placeholder again, Build farm stays enabled and nothing was sent");

        // Home → Research: before a confirmed view, a calm empty-state inset (title, hint, no buttons) replaces the plain
        // "—" line; nothing is sent. If the inset cannot be created, the plain "—" line stands in as before.
        int beforeResearchEmpty = _app.Api.RequestsStarted;
        var researchSummary = home?.FindChild("HomeResearchSummary", recursive: true, owned: false) as Label;
        var researchEmpty = home?.FindChild("HomeResearchEmptyState", recursive: true, owned: false) as PanelContainer;
        Expect(shell.View.HasView && researchEmpty is { Visible: false } && researchSummary is { Visible: true } &&
            researchSummary.Text.Contains("techs complete", StringComparison.Ordinal),
            "with a confirmed view, Home's Research card shows the tech count and hides the empty-state inset");
        home?.ShowResearchForCheck(new ServerView());
        Expect(researchEmpty is { Visible: true } && researchEmpty.ThemeTypeVariation == "Chip" &&
            researchEmpty.MouseFilter == Control.MouseFilterEnum.Ignore &&
            home.FindChild("HomeResearchEmptyTitle", recursive: true, owned: false) is Label { Text: HomePanel.ResearchEmptyTitle } &&
            home.FindChild("HomeResearchEmptyHint", recursive: true, owned: false) is Label { Text: HomePanel.ResearchEmptyHint } &&
            researchEmpty.FindChildren("*", nameof(Button), recursive: true, owned: false).Count == 0 &&
            researchSummary is { Visible: false } && researchEmpty.GetIndex() == researchSummary.GetIndex() + 1 &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false } &&
            _app.Api.RequestsStarted == beforeResearchEmpty,
            "before a confirmed view, Home's Research card shows a calm empty-state inset (title, hint, no buttons) and sends nothing");
        var researchInset = home?.SetResearchEmptyStateForCheck(null);
        home?.ShowResearchForCheck(new ServerView());
        Expect(home != null && researchEmpty is { Visible: false } && researchSummary is { Visible: true, Text: "—" } &&
            HoldButton() is { Visible: true, Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false, Visible: true } &&
            _app.Api.RequestsStarted == beforeResearchEmpty,
            "when the Research inset is unavailable, the plain \"—\" line shows as before, the hold card works and Build farm stays enabled");
        home?.SetResearchEmptyStateForCheck(researchInset);
        home?.ShowResearchForCheck(new ServerView());
        Expect(researchEmpty is { Visible: true } && researchSummary is { Visible: false } && _app.Api.RequestsStarted == beforeResearchEmpty,
            "with the Research inset back, the calm empty state returns");
        home?.OnViewChanged();
        Expect(researchEmpty is { Visible: false } && researchSummary is { Visible: true } &&
            researchSummary.Text.Contains("techs complete", StringComparison.Ordinal) && _app.Api.RequestsStarted == beforeResearchEmpty,
            "redrawn from the confirmed view, the Research card shows the tech count again and nothing was sent");

        // If the polished sections or the army line cannot be created, the plain lines stand in and the card keeps working.
        var sections = home?.SetHoldSectionsForCheck(null, null) ?? default;
        var armyLabel = L("HoldSummaryArmy");
        home?.SetHoldArmyForCheck(null);
        home?.OnViewChanged();
        Expect(home != null && headline.Text == "Shellcheck Hold · Prestige 1" &&
            L("HoldSummaryResources") is { Visible: true, Text: "Food 1,250 · Wood 80 · Stone 45 · Gold 310" } &&
            L("HoldSummaryBuildings") is { Visible: true, Text: "3 buildings (1 under construction) · 2 Farm, 1 Lumber camp" } &&
            HoldButton() is { Visible: true, Disabled: false } && shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: false },
            "when the Stores / Buildings sections are unavailable, the plain resource and building lines stand in");
        home?.SetHoldSectionsForCheck(sections.Stores, sections.Buildings);
        home?.SetHoldArmyForCheck(armyLabel);
        home?.OnViewChanged();
        Expect(C("HoldSummaryStoresBox") is { Visible: true } && L("HoldSummaryResources") is { Visible: false } &&
            L("HoldSummaryArmy") is { Visible: true },
            "with the sections back, the polished card returns");

        string[] kept = { headline.Text, L("HoldSummaryResources").Text, L("HoldSummaryBuildings").Text };
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshHold();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Hold.HasHold &&
            kept.SequenceEqual(new[] { headline.Text, L("HoldSummaryResources").Text, L("HoldSummaryBuildings").Text }) &&
            L("HoldSummaryNote") is { Visible: true } downNote && downNote.ThemeTypeVariation == "Bad" &&
            downNote.Text.Contains("Showing the last confirmed hold", StringComparison.Ordinal) &&
            HoldButton() is { Disabled: false, Text: "Refresh hold" },
            "an outage keeps the last confirmed hold and says why");

        // Empty state: a confirmed hold with no buildings shows a calm line, not an empty grid. Its savedAt is 0, so Build farm
        // is disabled (no baseSavedAt to send).
        var realHold = shell.Hold;
        var emptyReply = new ApiResult(ApiOutcome.Ok, 200, new JsonObject
        {
            ["hold"] = new JsonObject
            {
                ["name"] = "Bare Hold", ["prestige"] = 0L, ["tick"] = 1L, ["savedAt"] = 0L,
                ["resources"] = new JsonObject { ["food"] = "10" },
                ["buildings"] = new JsonObject { ["total"] = 0L, ["building"] = 0L, ["types"] = new JsonArray() },
            },
        }, "") { ServerDateMs = realHold.ConfirmedAtMs + 1 };
        Expect(realHold.Apply(emptyReply), "the empty-buildings fixture applies to the hold view");
        home?.OnViewChanged();
        await Frames();
        Expect(headline.Text == "Bare Hold · Prestige 0" && C("HoldSummaryBuildingsBox") is { Visible: true } &&
            L("HoldSummaryBuildingsTitle") is { Text: HoldSummaryView.BuildingsTitle },
            $"a hold with no buildings keeps the Buildings section with a plain caption ({headline.Text} / {L("HoldSummaryBuildingsTitle")?.Text})");
        Expect(L("HoldSummaryBuildingsEmpty") is { Visible: true, Text: HoldSummaryView.BuildingsEmpty } &&
            C("HoldSummaryBuildingsFlow") is { Visible: false } && L("HoldSummaryBuildings") is { Visible: false },
            $"a hold with no buildings shows the calm empty line instead of an empty chip row (empty {L("HoldSummaryBuildingsEmpty")?.Visible}, flow {C("HoldSummaryBuildingsFlow")?.Visible}, line {L("HoldSummaryBuildings")?.Visible})");
        Expect(C("HoldSummaryStoresGrid") is GridContainer { } g1 && g1.GetChildCount() == 1 &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button { Disabled: true, Visible: true, TooltipText: HoldSummaryView.BuildFarmNeedsHoldTooltip },
            $"the empty hold's stores grid holds one chip and, with no savedAt, Build farm is disabled with its 'Refresh hold first' tooltip (chips {(C("HoldSummaryStoresGrid") as GridContainer)?.GetChildCount()})");
        int beforeEmptyFarm = _app.Api.RequestsStarted;
        (shell.FindChild("HoldBuildFarm", recursive: true, owned: false) as Button)?.EmitSignal(Button.SignalName.Pressed);
        await Frames();
        Expect(_app.Api.RequestsStarted == beforeEmptyFarm && _app.Api.IntentRequestsStarted == 0 && !shell.Busy,
            "a forced Build farm press on a hold without savedAt sends nothing, and no POST /intent");
        Click(shell, "HoldSummaryRefresh");
        await WaitForIdle(shell);
        Expect(headline.Text == "Shellcheck Hold · Prestige 1" && L("HoldSummaryBuildingsEmpty") is { Visible: false } &&
            C("HoldSummaryBuildingsFlow") is { Visible: true },
            "Refresh hold brings the real hold back after the empty-state check");

        await BuildFarmFlow(shell, fixture, headline);

        // Readable in both styles: scroll the card into view, measure, then scroll back to the top.
        ScrollContainer scroll = null;
        for (Node n = card.GetParent(); n != null && scroll == null; n = n.GetParent()) scroll = n as ScrollContainer;
        scroll?.EnsureControlVisible(card);
        _app.ApplyMode(ShellMode.Day);
        await Shot("home_hold_day");
        ExpectReadable(shell, "HoldSummaryCard", "Your hold card (Day)");
        ExpectReadableButtons(shell, "Your hold (Day)");
        _app.ApplyMode(ShellMode.Night);
        await Shot("home_hold_night");
        ExpectReadable(shell, "HoldSummaryCard", "Your hold card (Snowy night)");
        ExpectReadableButtons(shell, "Your hold (Snowy night)");
        if (scroll != null) scroll.ScrollVertical = 0;
        await Frames();

        var hv = new HoldSummaryView();
        ApiResult Reply(long at, JsonObject body, ApiOutcome outcome = ApiOutcome.Ok, int http = 200) =>
            new(outcome, http, body, "") { ServerDateMs = at };
        JsonObject Hold(JsonNode resources, JsonNode types = null, long total = 1, long building = 0) => new()
        {
            ["hold"] = new JsonObject
            {
                ["name"] = null, ["prestige"] = 0, ["tick"] = 5, ["savedAt"] = 0, ["resources"] = resources,
                ["buildings"] = new JsonObject { ["total"] = total, ["building"] = building, ["types"] = types ?? new JsonArray() },
            },
        };
        long now = shell.Hold.ConfirmedAtMs;
        Expect(hv.Headline(false) == HoldSummaryView.SignedOut && hv.Headline(true) == HoldSummaryView.NotChecked &&
            !hv.Apply(Reply(0, Hold(new JsonObject()))) && !hv.Apply(Reply(now, null, ApiOutcome.Unavailable, 0)) &&
            !hv.Apply(Reply(now, null, ApiOutcome.Unavailable, 503)) && !hv.Apply(Reply(now, null, ApiOutcome.Refused, 403)) &&
            hv.ResourcesLine == "" && hv.BuildingsLine == "",
            "the hold view moves only for a dated reply and gives the sign-in prompt when signed out");
        Expect(hv.Apply(Reply(now + 1, new JsonObject { ["hold"] = null })) && hv.Headline(true) == HoldSummaryView.NoHold &&
            hv.Headline(false) == HoldSummaryView.SignedOut &&
            hv.Apply(Reply(now + 2, Hold(new JsonObject { ["gold"] = "3e21" }, new JsonArray(new JsonObject { ["type"] = "keep", ["count"] = 1L })))) &&
            hv.Headline(true) == "Your hold · Prestige 0" && hv.ResourcesLine == "Gold 3e21" && hv.BuildingsLine == "1 building · 1 Keep",
            "no save says so; a hold without a name reads 'Your hold' and very large amounts stay short");
        Expect(hv.Apply(Reply(now + 3, new JsonObject { ["ok"] = true })) && hv.Headline(true) == HoldSummaryView.NotAvailable &&
            hv.Apply(Reply(now + 4, Hold(new JsonObject { ["gold"] = "lots" }))) && hv.Headline(true) == HoldSummaryView.NotAvailable &&
            hv.Apply(Reply(now + 5, Hold(new JsonObject(), total: 1, building: 2))) && hv.Headline(true) == HoldSummaryView.NotAvailable &&
            hv.Apply(Reply(now + 6, null, ApiOutcome.Refused, 404)) && hv.Headline(true) == HoldSummaryView.NotAvailable,
            "an unreadable hold or a server without /hold/summary falls back to not available yet");
        Expect(hv.Apply(Reply(now + 7, Hold(new JsonObject { ["food"] = "1" }, total: 0))) && hv.BuildingsLine == HoldSummaryView.BuildingsEmpty &&
            hv.BuildingsHeading == HoldSummaryView.BuildingsTitle && hv.BuildingCells.Count == 0 && hv.StoreCells.Count == 1,
            "no buildings gives the empty-state line and a plain Buildings caption");
        JsonObject WithRecent(JsonNode recent)
        {
            var body = Hold(new JsonObject { ["food"] = "1" });
            ((JsonObject)body["hold"])["recent"] = recent;
            return body;
        }
        Expect(hv.RecentLine == HoldSummaryView.RecentPending &&
            hv.Apply(Reply(now + 8, WithRecent(new JsonArray("Built a farm", "Older entry")))) &&
            hv.RecentKnown && hv.RecentLine == HoldSummaryView.RecentPrefix + "Built a farm" &&
            hv.Apply(Reply(now + 9, WithRecent(new JsonArray(new JsonObject { ["text"] = "  Raised\n a wall  " })))) &&
            hv.RecentLine == HoldSummaryView.RecentPrefix + "Raised a wall",
            "a summary with a recent list shows its newest entry (a string or { text }), whitespace tidied");
        Expect(hv.Apply(Reply(now + 10, WithRecent(new JsonArray()))) && hv.RecentLine == HoldSummaryView.RecentNone &&
            hv.Apply(Reply(now + 11, WithRecent(JsonValue.Create("oops")))) && hv.HasHold && hv.RecentLine == HoldSummaryView.RecentPending &&
            hv.Apply(Reply(now + 12, WithRecent(new JsonArray(5L)))) && hv.HasHold && hv.RecentLine == HoldSummaryView.RecentPending &&
            hv.Apply(Reply(now + 13, WithRecent(new JsonArray(new string('x', 300))))) &&
            hv.RecentText.Length == HoldSummaryView.RecentMaxChars && hv.RecentText.EndsWith("…", StringComparison.Ordinal),
            "an empty recent list says 'No recent activity'; an odd one keeps the placeholder and the hold; long entries are cut");
        Expect(hv.Apply(Reply(now + 14, new JsonObject { ["hold"] = null })) && hv.RecentLine == "" && !hv.RecentKnown,
            "with no hold to show, the recent-activity line is empty (hidden)");
    }

    /// <summary>
    /// Inventory against the real server: six item cards, stores from POST /api/research/fetch and the vault from
    /// GET /auction (refused for a guest). Raises Gold on the server, then checks that the card waits for the
    /// confirmed read, that the refused vault leaves Banners and Relics unconfirmed, and that an outage keeps every card.
    /// Leaves the style on Snowy night and Gold at 320 (Research only needs 20).
    /// </summary>
    private async Task Inventory(AppShell shell)
    {
        Click(shell, "Navinventory");
        await Frames();
        Expect(_app.Backdrop.Scene == BackdropScene.Hold && AllInventoryCards(shell) && InventoryAmount(shell, "Stone") == "60" &&
            InventoryAmount(shell, "Banners") == "—" && InventoryStatus(shell, "Relics") == "Requires Discord" &&
            shell.LastInventoryRead == null && !shell.Busy &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Text: "Refresh inventory" },
            "Inventory shows six item cards with descriptions, unlit 60 px living icons, the confirmed stores, and sends nothing on open");

        var raised = await _app.Api.Call("/api/guild/stores", new JsonObject
        {
            ["stores"] = new JsonObject { ["Food"] = 400, ["Wood"] = 300, ["Stone"] = 60, ["Gold"] = 320 },
        });
        Expect(raised.Body?["stores"] is JsonObject, $"raised test Gold reported ({raised.Outcome}: {raised.Message})");
        long storesAt = shell.View.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs, skills = shell.Skills.ConfirmedAtMs, guild = shell.Guild.ConfirmedAtMs;
        long settings = shell.Settings.ConfirmedAtMs;
        var confirmed = (Label)shell.FindChild("InventoryConfirmed", recursive: true, owned: false);
        var note = (Label)shell.FindChild("InventoryNote", recursive: true, owned: false);
        string beforeRefresh = confirmed.Text;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "InventoryRefresh");
        Expect(shell.Busy && shell.InventoryRefreshing && shell.View.ConfirmedAtMs == storesAt && InventoryAmount(shell, "Gold") == "300" &&
            confirmed.Text == beforeRefresh && note.Text == "Checking stores and vault balances…" &&
            shell.FindChild("InventoryRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh inventory" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh inventory" },
            "both Inventory refresh controls wait while the confirmed Gold card stays visible");
        bool held = true;
        while (shell.InventoryRefreshing)
        {
            held &= shell.View.Have("Gold") == 300 && HomeAmount(shell, "Gold") == "300" &&
                InventoryAmount(shell, "Gold") == "300" && confirmed.Text == beforeRefresh && !InventoryIcon(shell, "Gold").Pulsing;
            await Frames(1);
        }
        await WaitForIdle(shell);
        Expect(held, "Inventory holds the shared store view and leaves the Gold icon unlit through both requests");
        var read = shell.LastInventoryRead;
        Expect(_app.Api.RequestsStarted == requests + 2 && read?.Stores.IsOk == true && shell.View.ConfirmedAtMs > storesAt &&
            InventoryAmount(shell, "Gold") == "320" && InventoryStatus(shell, "Gold") == "+20 since last update" &&
            shell.FindChild("InventoryStatus_Gold", recursive: true, owned: false) is Label { ThemeTypeVariation: var goldTone } && goldTone == "Good" &&
            InventoryStatus(shell, "Stone") == "No change since last update" && HomeAmount(shell, "Gold") == "320",
            "a confirmed Inventory Refresh updates the Gold card and Home together");
        Expect(InventoryIcon(shell, "Gold") is { Pulsing: true, PulseGain: true } && !InventoryIcon(shell, "Stone").Pulsing &&
            !InventoryIcon(shell, "Banners").Pulsing && !InventoryIcon(shell, "Relics").Pulsing,
            "only the confirmed Gold gain lights its Inventory icon rim green");
        Expect(read?.Vault?.Outcome == ApiOutcome.Refused && shell.LastLedgerRead == read.Vault && !shell.Ledger.HasView &&
            InventoryAmount(shell, "Banners") == "—" && InventoryStatus(shell, "Banners") == "Requires Discord" &&
            InventoryStatus(shell, "Relics") == "Requires Discord" &&
            note.Text == "The practice vault requires a Discord-linked game token." &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: var outcome } &&
            outcome.Contains("Stores confirmed\nPractice vault requires a Discord-linked account.", StringComparison.Ordinal),
            "a refused guest vault read reports why beside the successful stores result");
        Expect(shell.Combat.ConfirmedAtMs == combat && shell.Skills.ConfirmedAtMs == skills && shell.Guild.ConfirmedAtMs == guild &&
            shell.Settings.ConfirmedAtMs == settings, "an Inventory read leaves Combat, Skills, Guild and Settings alone");
        CheckVaultTrend();

        foreach (var (mode, style) in new[] { (ShellMode.Night, "night"), (ShellMode.Day, "day") })
        {
            _app.ApplyMode(mode);
            string name = mode == ShellMode.Day ? "Day" : "Snowy night";
            await Shot($"inventory_{style}");
            ExpectReadable(shell, "Content", $"Inventory ({name})");
            foreach (var (item, _) in InventoryPanel.Items)
            {
                ExpectReadable(shell, "InventoryCard_" + item, $"{item} item card ({name})");
                ExpectReadable(shell, "InventoryBalance_" + item, $"{item} inventory balance inset ({name})", inset: 4f);
                if (shell.FindChild("InventoryIcon_" + item, recursive: true, owned: false) is ResourceIcon icon)
                    ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{item} item icon ({name})");
                else Expect(false, $"{item} item icon ({name}): nothing rendered to measure");
            }
            ExpectReadableButtons(shell, $"Inventory ({name})");
            await ExpectIconCadence(InventoryPanel.Items.Select(i => shell.FindChild("InventoryIcon_" + i.Item, recursive: true, owned: false) as Control).ToArray(),
                InventoryPanel.Items.Length, $"Inventory item icons ({name})");
        }

        storesAt = shell.View.ConfirmedAtMs;
        string beforeOutage = confirmed.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        Click(shell, "Refresh");
        await WaitForIdle(shell);
        _app.Api.SetBase(_url);
        Expect(shell.LastInventoryRead is { Stores.Outcome: ApiOutcome.Unavailable, Vault.Outcome: ApiOutcome.Unavailable } &&
            shell.View.ConfirmedAtMs == storesAt && InventoryAmount(shell, "Gold") == "320" &&
            InventoryPanel.Items.All(i => !InventoryIcon(shell, i.Item).Pulsing) &&
            InventoryStatus(shell, "Gold") == "+20 since last update" &&
            InventoryStatus(shell, "Relics") == "Requires Discord" &&
            confirmed.Text == beforeOutage && note.ThemeTypeVariation == "Warn" &&
            note.Text.StartsWith("Refresh incomplete.", StringComparison.Ordinal) &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: var line } &&
            line.StartsWith("Stores unavailable", StringComparison.Ordinal) &&
            shell.FindChild("InventoryRefresh", recursive: true, owned: false) is Button { Disabled: false },
            "an unavailable footer Refresh keeps every Inventory card, lights no icon and allows a retry");
        _app.ApplyMode(ShellMode.Night);
    }

    private static string InventoryAmount(AppShell shell, string item) =>
        (shell.FindChild("InventoryAmount_" + item, recursive: true, owned: false) as Label)?.Text ?? "";

    private static string InventoryStatus(AppShell shell, string item) =>
        (shell.FindChild("InventoryStatus_" + item, recursive: true, owned: false) as Label)?.Text ?? "";

    private static ResourceIcon InventoryIcon(AppShell shell, string item) =>
        shell.FindChild("InventoryIcon_" + item, recursive: true, owned: false) as ResourceIcon;

    private static bool AllInventoryCards(AppShell shell) => InventoryPanel.Items.All(i =>
        shell.FindChild("InventoryName_" + i.Item, recursive: true, owned: false) is Label { Text: var n } && n == i.Item &&
        shell.FindChild("InventoryDescription_" + i.Item, recursive: true, owned: false) is Label { Text: var d } &&
        d == InventoryPanel.Descriptions[i.Item] && d.Length > 0 &&
        InventoryIcon(shell, i.Item) is { } icon && icon.IsVisibleInTree() && icon.Store == i.Item &&
        icon.Size.X >= InventoryPanel.IconEdge - 0.5f && !icon.Pulsing);

    /// <summary>Fixture vault replies through the ledger gate: amounts and changes appear only from confirmed reads.</summary>
    private void CheckVaultTrend()
    {
        const string me = "inventory-fixture";
        var ledger = new LedgerView();
        var trend = new VaultTrend();
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string banners, string relics, long at) => new(ApiOutcome.Ok, 200, new JsonObject
        {
            ["mode"] = "practice",
            ["userId"] = me,
            ["account"] = new JsonObject { ["gold"] = "5", ["iron"] = "0", ["banners"] = banners, ["relics"] = relics },
            ["listings"] = new JsonArray(),
        }, "") { ServerDateMs = at };
        Expect(ledger.Apply(Reply("1", "0", now), me) && InventoryPanel.VaultAmount(ledger, "Banners") == 1 &&
            InventoryPanel.VaultAmount(ledger, "Relics") == 0, "a confirmed vault fills the Banners and Relics amounts");
        trend.Observe(ledger);
        Expect(!ledger.Apply(Reply("9", "9", 0), me) && InventoryPanel.VaultAmount(ledger, "Banners") == 1,
            "a vault reply without the server's Date cannot change the cards");
        Expect(ledger.Apply(Reply("3", "0", now), me), "a second confirmed vault can share the first one's time");
        trend.Observe(ledger);
        trend.Observe(ledger);
        Expect(trend.Change("Banners") == 2 && trend.Change("Relics") == 0,
            "Inventory computes vault changes between confirmed reads and keeps them across redraws");
    }

    /// <summary>
    /// Bank against the real server: a guest's ledger read is refused (the server keeps the practice ledger for
    /// Discord accounts), so the panel stays empty and says why. Fixture replies also check the ledger gate.
    /// </summary>
    private async Task Bank(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long food = shell.View.Have("Food");
        Click(shell, "Navbank");
        await Frames();
        Expect(_app.Backdrop.Scene == BackdropScene.Bank, "Bank shows the vault scene");
        Label BL(string name) => shell.FindChild(name, recursive: true, owned: false) as Label;
        Expect(!shell.Ledger.HasView && shell.FindChild("BankEmptyState", recursive: true, owned: false) is PanelContainer { Visible: true } &&
            BL("BankEmptyTitle") is { Text: BankPanel.EmptyTitleUnread } && BL("BankEmptyHint") is { Text: "Confirmed listings appear here after a refresh." } &&
            BL("BankEmpty") is { Visible: false } && !shell.Busy,
            "Bank opens with a calm empty-state inset (no actions) and sends nothing until Refresh");

        Click(shell, "BankRefresh");
        Expect(shell.LedgerRefreshing && shell.FindChild("BankRefresh", recursive: true, owned: false) is Button { Disabled: true } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh ledger" },
            "both Bank refresh controls wait for the server");
        await WaitForIdle(shell);
        var guest = shell.LastLedgerRead;
        Expect(guest?.Outcome == ApiOutcome.Refused && guest.Http == 403 && !shell.Ledger.HasView &&
            shell.Ledger.Entries.Count == 0, $"guest ledger read is refused and nothing is shown ({guest?.Message})");
        Expect(shell.FindChild("BankStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains(guest?.Message ?? "?") && status.Text.Contains("Discord-linked"), "Bank shows the refusal and how to sign in");
        Expect(shell.FindChild("BankEmptyState", recursive: true, owned: false) is PanelContainer { Visible: true } emptyState &&
            BL("BankEmptyTitle") is { Text: BankPanel.EmptyTitleGuest } &&
            BL("BankEmptyHint") is { Text: "Listings are unavailable for a guest account." } &&
            BL("BankEmpty") is { Visible: false, Text: "Listings are unavailable for a guest account." } &&
            emptyState.FindChildren("*", nameof(Button), recursive: true, owned: false).Count == 0,
            "the refused guest ledger explains why the listings are empty in the calm inset, with no buttons");
        // If the empty-state inset cannot be created, the plain line stands in and Refresh ledger keeps working.
        Node bankNode = shell.FindChild("BankEmptyState", recursive: true, owned: false);
        while (bankNode != null && bankNode is not BankPanel) bankNode = bankNode.GetParent();
        var bank = bankNode as BankPanel;
        var inset = bank?.SetEmptyStateForCheck(null);
        bank?.OnViewChanged();
        Expect(bank != null && BL("BankEmpty") is { Visible: true, Text: "Listings are unavailable for a guest account." } &&
            shell.FindChild("BankEmptyState", recursive: true, owned: false) is Control { Visible: false } &&
            shell.FindChild("BankRefresh", recursive: true, owned: false) is Button { Disabled: false },
            "when the Bank empty-state inset is unavailable, the plain empty line shows as before and Refresh ledger works");
        bank?.SetEmptyStateForCheck(inset);
        bank?.OnViewChanged();
        Expect(shell.FindChild("BankEmptyState", recursive: true, owned: false) is Control { Visible: true } && BL("BankEmpty") is { Visible: false },
            "with the inset back, the calm empty state returns");
        Expect(shell.View.ConfirmedAtMs == research && shell.View.Have("Food") == food,
            "a ledger read leaves Home and Research's confirmed view alone");
        _app.ApplyMode(ShellMode.Day);
        await Shot("bank_refused_day");
        ExpectReadable(shell, "Content", "Bank empty (Day)");
        CheckLedgerReplies(_app.Session.AccountId);
        await BankCardSample(shell);
    }

    /// <summary>
    /// A guest's ledger is refused, so the real Bank grid stays empty. To measure the ledger cards and their living
    /// icons anyway, this builds five check-only cards (listing, sale, purchase, market sale, withdrawal) with
    /// <see cref="LedgerView.Entry"/> and <see cref="BankPanel.EntryCard"/> beside the empty grid, measures them in
    /// both styles, and removes them. They never touch <see cref="AppShell.Ledger"/>.
    /// </summary>
    private async Task BankCardSample(AppShell shell)
    {
        int requests = _app.Api.RequestsStarted;
        if (shell.FindChild("BankEntries", recursive: true, owned: false) is not GridContainer grid ||
            shell.FindChild("BankScroll", recursive: true, owned: false) is not ScrollContainer scroll)
        {
            Expect(false, "Bank ledger cards sit in a grid");
            return;
        }
        Expect(grid.Columns == BankPanel.Columns && grid.GetChildCount() == 0, "Bank ledger cards sit in an empty grid until a confirmed read");
        long at = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        const string me = "sample-me";
        var sample = new GridContainer { Name = "BankCardSample", Columns = BankPanel.Columns, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var entries = new[]
        {
            (LedgerView.Entry(me, "sample-list", me, "You", "iron", "2", "15", "open", null, at), LedgerKind.Listing, "Listing · Iron", "2 Iron · asking 15 gold"),
            (LedgerView.Entry(me, "sample-sale", me, "You", "banners", "1", "40", "sold", "p-ash", at - 30_000), LedgerKind.Sale, "Sale · Banners", "1 Banner for 40 gold"),
            (LedgerView.Entry(me, "sample-buy", "p-ash", "Ash", "relics", "1", "90", "sold", me, at - 60_000), LedgerKind.Purchase, "Purchase · Relics", "1 Relic for 90 gold"),
            (LedgerView.Entry(me, "sample-market", "p-cy", "Cy", "iron", "6", "30", "sold", "p-ash", at - 90_000), LedgerKind.MarketSale, "Market sale · Iron", "6 Iron for 30 gold"),
            (LedgerView.Entry(me, "sample-wd", "p-bea", "Bea", "iron", "4", "12", "cancelled", null, at - 120_000), LedgerKind.Withdrawal, "Withdrawal · Iron", "4 Iron · was 12 gold"),
        };
        foreach (var (e, kind, title, amount) in entries)
            Expect(e.Kind == kind && e.Title == title && e.Amount == amount, $"{title}: ledger type, title and amount come from the listing");
        foreach (var (e, _, _, _) in entries) sample.AddChild(BankPanel.EntryCard(e, () => _app.Mode));
        grid.GetParent().AddChild(sample);
        try
        {
            foreach (var (mode, style) in new[] { (ShellMode.Day, "day"), (ShellMode.Night, "night") })
            {
                _app.ApplyMode(mode);
                scroll.ScrollVertical = 0;
                await Shot($"bank_cards_{style}");
                foreach (var (e, _, _, _) in entries)
                {
                    var card = sample.GetNode<Control>("Entry" + e.Id);
                    if (!scroll.GetGlobalRect().Encloses(card.GetGlobalRect()))
                    {
                        scroll.EnsureControlVisible(card);
                        await Shot($"bank_cards_scrolled_{style}");
                    }
                    Expect(scroll.GetGlobalRect().Grow(1f).Encloses(card.GetGlobalRect()), $"{e.Title} ledger card is fully shown ({style})");
                    ExpectReadable(sample, "Entry" + e.Id, $"{e.Title} ledger card ({style})");
                    ExpectReadable(sample, "EntryDetails_" + e.Id, $"{e.Title} amount inset ({style})", inset: 4f);
                    string word = BankPanel.StatusWord(e.Status).Text;
                    if (sample.FindChild("LedgerIcon_" + e.Id, recursive: true, owned: false) is LedgerIcon icon && icon.Kind == e.Kind &&
                        sample.FindChild("EntryTitle_" + e.Id, recursive: true, owned: false) is Label { Text: var t } && t == e.Title &&
                        sample.FindChild("EntryAmount_" + e.Id, recursive: true, owned: false) is Label { Text: var a } && a == e.Amount &&
                        sample.FindChild("EntryTime_" + e.Id, recursive: true, owned: false) is Label time &&
                        time.Text == $"First seen {ShellTheme.Clock(e.SeenAtMs)}" &&
                        sample.FindChild("EntryStatus_" + e.Id, recursive: true, owned: false) is Label status && status.Text == word &&
                        status.GetParent() is PanelContainer badge && badge.GetThemeStylebox("panel") is StyleBoxFlat fill &&
                        sample.FindChild("EntryText_" + e.Id, recursive: true, owned: false) is Label { Text: var text } && text == e.Text)
                    {
                        ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{e.Title} ledger icon ({style})");
                        ExpectReadableMark(icon, icon.AccentColor, icon.AccentBackgroundColor, $"{e.Title} ledger icon detail ({style})", minimumContrast: 3f);
                        float ratio = (Luminance(status.GetThemeColor("font_color")) + 0.05f) / (Luminance(fill.BgColor) + 0.05f);
                        Expect(ratio >= 4.5f, $"{word} ledger badge ({style}): {ratio:0.0}:1");
                    }
                    else Expect(false, $"{e.Title} ledger card ({style}): missing icon, title, amount, first-seen time, status or description");
                }
                await ExpectIconCadence(entries.Select(x => sample.FindChild("LedgerIcon_" + x.Item1.Id, recursive: true, owned: false) as Control).ToArray(),
                    entries.Length, $"Bank ledger icons ({style})");
            }
        }
        finally
        {
            sample.GetParent().RemoveChild(sample);
            sample.QueueFree();
        }
        Expect(!shell.Ledger.HasView && grid.GetChildCount() == 0 && _app.Api.RequestsStarted == requests,
            "ledger icons are purely visual: no requests and no change to the confirmed ledger");
    }

    /// <summary>
    /// Combat's zone cards preview a background locally. Only a confirmed account read updates the check time.
    /// </summary>
    private async Task Combat(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long food = shell.View.Have("Food");
        var done = shell.View.Completed.ToHashSet();
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        bool PreviewsUnchanged() => CombatPanel.Zones.All(z =>
            shell.FindChild("ZoneDescription_" + z.Zone, recursive: true, owned: false) is Label l && l.Text == z.Blurb) &&
            CombatPanel.Fights.All(f => shell.FindChild("FightStatus_" + f.Id, recursive: true, owned: false) is Label { Text: "Soon" });
        bool Confirmed(string text) => shell.FindChild("CombatConfirmed", recursive: true, owned: false) is Label { Text: var c } && c == text;
        bool CardSelected(BackdropZone zone) => CombatPanel.Zones.All(z =>
            shell.FindChild("ZoneCard_" + z.Zone, recursive: true, owned: false) is PanelContainer box &&
            box.ThemeTypeVariation == (z.Zone == zone ? "CardSelected" : "Card"));
        Click(shell, "Navcombat");
        await Frames();
        Expect(_app.Backdrop.Scene == BackdropScene.Combat && !shell.Combat.HasView && !shell.Busy &&
            _app.Api.RequestsStarted == requests && PreviewsUnchanged() && Confirmed("Not checked yet"),
            "Combat opens the zone and fight cards without a request");
        Expect(CombatPanel.Zones.Length >= 2 && CombatPanel.Zones.All(z =>
                shell.FindChild("ZoneCard_" + z.Zone, recursive: true, owned: false) is PanelContainer &&
                shell.FindChild("ZoneIcon_" + z.Zone, recursive: true, owned: false) is ZoneIcon icon && icon.Zone == z.Zone &&
                shell.FindChild("ZoneName_" + z.Zone, recursive: true, owned: false) is Label name && name.Text == CombatPanel.ZoneName(z.Zone)),
            "every zone card has a name, scenery description and living icon");
        Expect(CombatPanel.Fights.Length == 3 && CombatPanel.Fights.All(f =>
                shell.FindChild("FightCard_" + f.Id, recursive: true, owned: false) is PanelContainer card && card.IsVisibleInTree() &&
                shell.FindChild("CombatIcon_" + f.Id, recursive: true, owned: false) is CombatIcon icon && icon.Kind == f.Id &&
                icon.Size.X >= CombatPanel.FightIconEdge - 0.5f &&
                shell.FindChild("FightTitle_" + f.Id, recursive: true, owned: false) is Label { Text: var t } && t == f.Title &&
                shell.FindChild("FightDescription_" + f.Id, recursive: true, owned: false) is Label { Text: var d } && d == f.Description) &&
            CombatPanel.Fights.All(f => shell.FindChild("FightCard_" + f.Id, recursive: true, owned: false) is Control c &&
                c.FindChildren("*", "Button", true, false).Count == 0),
            "every fight card has a title, a description, a status line and a living sword, shield or banner, and no fight button");

        Click(shell, "ZoneMountain");
        await Frames();
        Expect(_app.Api.RequestsStarted == requests && !shell.Combat.HasView && _app.Backdrop.Zone == BackdropZone.Mountain &&
            shell.FindChild("ZoneMountain", recursive: true, owned: false) is Button { Text: "Previewing", ButtonPressed: true } &&
            shell.FindChild("ZoneForest", recursive: true, owned: false) is Button { Text: "Preview", ButtonPressed: false } &&
            CardSelected(BackdropZone.Mountain) && PreviewsUnchanged() && Confirmed("Not checked yet"),
            "the Mountain preview changes the background and highlight without a request or a status change");
        Click(shell, "ZoneForest");
        await Frames();
        Expect(_app.Api.RequestsStarted == requests && _app.Backdrop.Zone == BackdropZone.Forest && CardSelected(BackdropZone.Forest) &&
            shell.FindChild("ZoneForest", recursive: true, owned: false) is Button { Text: "Previewing", ButtonPressed: true },
            "Forest becomes the active preview without a request");

        Click(shell, "CombatRefresh");
        Expect(shell.CombatRefreshing && !shell.Combat.HasView && _app.Api.RequestsStarted == requests + 1 &&
            shell.FindChild("CombatRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" } &&
            shell.FindChild("CombatReadStatus", recursive: true, owned: false) is Label { Visible: true, Text: "Checking sign-in with the server…" } &&
            PreviewsUnchanged() && Confirmed("Not checked yet"),
            "both sign-in controls wait while the check time and previews stay visible");
        await WaitForIdle(shell);
        Expect(shell.LastCombatRead is { IsOk: true, ServerDateMs: > 0 } confirmedReply && shell.Combat.HasView &&
            ShellApi.Str(confirmedReply.Body, "id") == _app.Session.AccountId &&
            shell.Combat.ConfirmedAtMs == confirmedReply.ServerDateMs &&
            PreviewsUnchanged() &&
            Confirmed(ShellTheme.Clock(confirmedReply.ServerDateMs)),
            "confirmed GET /me updates the check time and keeps the zone and fight previews");
        long confirmed = shell.Combat.ConfirmedAtMs;
        string confirmedLine = ShellTheme.Clock(confirmed);
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshCombat();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Combat.ConfirmedAtMs == confirmed && PreviewsUnchanged() && Confirmed(confirmedLine) &&
            shell.FindChild("CombatReadStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains("last confirmed sign-in time"), "outage keeps the confirmed sign-in time and says why");
        Click(shell, "Refresh");
        Expect(shell.CombatRefreshing && shell.Combat.ConfirmedAtMs == confirmed && Confirmed(confirmedLine) && PreviewsUnchanged(),
            "refreshing status keeps the previous confirmation until the reply");
        int checking = _app.Api.RequestsStarted;
        Click(shell, "ZoneMountain");
        Expect(_app.Api.RequestsStarted == checking && _app.Backdrop.Zone == BackdropZone.Mountain && Confirmed(confirmedLine) && PreviewsUnchanged(),
            "Mountain pass remains selectable during a status refresh and does not add a request");
        await WaitForIdle(shell);
        Expect(shell.LastCombatRead?.IsOk == true && shell.Combat.ConfirmedAtMs >= confirmed &&
            Confirmed(ShellTheme.Clock(shell.Combat.ConfirmedAtMs)) && PreviewsUnchanged() &&
            _app.Backdrop.Zone == BackdropZone.Mountain, "the footer confirms the status and keeps the selected zone");
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navcombat");
        Expect(_app.Api.RequestsStarted == checking && CardSelected(BackdropZone.Mountain) &&
            shell.FindChild("ZoneMountain", recursive: true, owned: false) is Button { ButtonPressed: true } &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: "" },
            "reopening Combat keeps the preview and clears the unrelated footer message without a request");
        var lastRead = shell.LastCombatRead;
        long lastTime = shell.Combat.ConfirmedAtMs;
        Click(shell, "ZoneForest");
        Expect(_app.Api.RequestsStarted == checking && ReferenceEquals(shell.LastCombatRead, lastRead) &&
            shell.Combat.ConfirmedAtMs == lastTime && Confirmed(ShellTheme.Clock(lastTime)) && PreviewsUnchanged() &&
            shell.View.ConfirmedAtMs == research && shell.View.Have("Food") == food && shell.View.Completed.SetEquals(done) &&
            shell.Ledger.Revision == ledger, "zone selection preserves confirmed sign-in, stores, research and ledger");

        var gate = new CombatView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200) =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = "Shell Check" }, "") { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me), "a Combat read for another account is ignored");
        Expect(!gate.Apply(Reply(me, 0), me), "a Combat read without the server's Date is ignored");
        Expect(!gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView, "a refused Combat read confirms nothing");
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now, "a complete Combat read for this account confirms");
    }

    /// <summary>
    /// Skills previews a static catalog and confirms only the account check through GET /me.
    /// </summary>
    /// <summary>
    /// Character starts unconfirmed, fills its hero summary only from a confirmed GET /me with the login token, keeps
    /// it through an outage, and leaves every other confirmed view alone.
    /// </summary>
    private async Task Character(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        long guild = shell.Guild.ConfirmedAtMs;
        long quests = shell.Quests.ConfirmedAtMs;
        long events = shell.Events.ConfirmedAtMs;
        long map = shell.Map.ConfirmedAtMs;
        long settings = shell.Settings.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navcharacter");
        await Frames();
        Label L(string name) => (Label)shell.FindChild(name, recursive: true, owned: false);
        var portrait = shell.FindChild("CharacterPortrait", recursive: true, owned: false) as HeroPortrait;
        Expect(_app.Backdrop.Scene == BackdropScene.Guild && !shell.Character.HasView && !shell.Busy &&
            portrait?.IsVisibleInTree() == true && portrait.Crest() == "" &&
            _app.Api.RequestsStarted == requests && L("CharacterKind").Text == "—" && L("CharacterConfirmed").Text == "Not checked yet" &&
            L("CharacterHeroName").Text == "Character profile" && L("CharacterTitle").ThemeTypeVariation == "Dim" &&
            !L("CharacterReadStatus").Visible &&
            CharacterCardsReady(shell) && CharacterPanel.Cards.All(c =>
                FindCharacterIcon(shell, c.Id) is { Pulsing: false } && L("CharacterCardStatus_" + c.Id).Text == "Not confirmed yet" &&
                L(c.Value).Text == "—"),
            "Character opens with a living portrait, three unconfirmed identity cards with living icons and no request");
        // Hero stats: a calm empty-state inset (title, hint, no buttons) replaces the plain preview line; nothing is sent.
        var statsEmpty = shell.FindChild("CharacterStatsEmptyState", recursive: true, owned: false) as PanelContainer;
        Expect(statsEmpty is { Visible: true } && statsEmpty.ThemeTypeVariation == "Chip" &&
            shell.FindChild("CharacterStatsEmptyTitle", recursive: true, owned: false) is Label { Text: CharacterPanel.StatsEmptyTitle } &&
            shell.FindChild("CharacterStatsEmptyHint", recursive: true, owned: false) is Label { Text: CharacterPanel.StatsEmptyHint } &&
            statsEmpty.FindChildren("*", nameof(Button), recursive: true, owned: false).Count == 0 &&
            L("CharacterStatsNote") is { Visible: false } &&
            CharacterPanel.PlannedStats.All(p => shell.FindChild("CharacterStat_" + p.Name, recursive: true, owned: false) is Control { Visible: true }) &&
            _app.Api.RequestsStarted == requests,
            "Hero stats shows a calm empty-state inset (title, hint, no buttons) above the planned rows and sends nothing");
        // If the inset cannot be created, the plain preview line stands in and the panel keeps working.
        Node charNode = statsEmpty;
        while (charNode != null && charNode is not CharacterPanel) charNode = charNode.GetParent();
        var characterPanel = charNode as CharacterPanel;
        var statsInset = characterPanel?.SetStatsEmptyStateForCheck(null);
        characterPanel?.OnViewChanged();
        Expect(characterPanel != null && statsEmpty is { Visible: false } &&
            L("CharacterStatsNote") is { Visible: true, Text: CharacterPanel.StatsNote } &&
            shell.FindChild("CharacterRefresh", recursive: true, owned: false) is Button { Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button &&
            _app.Api.RequestsStarted == requests,
            "when the Hero stats inset is unavailable, the plain preview line shows as before, Refresh character works, Build farm is still there and nothing is sent");
        characterPanel?.SetStatsEmptyStateForCheck(statsInset);
        characterPanel?.OnViewChanged();
        Expect(statsEmpty is { Visible: true } && L("CharacterStatsNote") is { Visible: false } && _app.Api.RequestsStarted == requests,
            "with the Hero stats inset back, the calm empty state returns");

        Click(shell, "CharacterRefresh");
        Expect(shell.CharacterRefreshing && !shell.Character.HasView && _app.Api.RequestsStarted == requests + 1 &&
            L("CharacterKind").Text == "—" && L("CharacterHeroName").Text == "Character profile" &&
            portrait?.Crest() == "" && L("CharacterConfirmed").Text == "Not checked yet" &&
            L("CharacterReadStatus") is { Visible: true, Text: "Checking your profile with the server…" } &&
            shell.FindChild("CharacterRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh character" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh character" },
            "both Character refresh controls wait for the server reply");
        await WaitForIdle(shell);
        Expect(shell.LastCharacterRead is { IsOk: true, ServerDateMs: > 0 } reply && shell.Character.HasView &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && shell.Character.AccountName == _app.Session.Name &&
            L("CharacterHeroName").Text == _app.Session.Name &&
            L("CharacterKind").Text.Length > 1 && L("CharacterCrest").Text != "—" &&
            L("CharacterConfirmed").Text == ShellTheme.Clock(reply.ServerDateMs) && !L("CharacterReadStatus").Visible &&
            L("CharacterTitle").Text == CharacterPanel.TitleFor(shell.Character.Kind, shell.Character.Crest) &&
            portrait?.Crest() == shell.Character.Crest && FindCharacterIcon(shell, "Crest")?.Crest() == shell.Character.Crest &&
            CharacterPanel.Cards.All(c => L("CharacterCardStatus_" + c.Id).Text == "First confirmed check" &&
                FindCharacterIcon(shell, c.Id) is { Pulsing: false }),
            "the same-account reply fills the hero card and identity cards without a change glow");

        long confirmed = shell.Character.ConfirmedAtMs;
        int revision = shell.Character.Revision;
        string name = L("CharacterHeroName").Text, time = L("CharacterConfirmed").Text;
        string oldMotto = L("CharacterMotto").Text, oldCrest = portrait?.Crest();
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshCharacter();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Character.ConfirmedAtMs == confirmed &&
            shell.Character.Revision == revision && L("CharacterHeroName").Text == name && L("CharacterConfirmed").Text == time &&
            L("CharacterMotto").Text == oldMotto && portrait?.Crest() == oldCrest &&
            L("CharacterReadStatus") is { Visible: true } status && status.Text.Contains("last confirmed profile") &&
            CharacterPanel.Cards.All(c => L("CharacterCardStatus_" + c.Id).Text == "First confirmed check" &&
                FindCharacterIcon(shell, c.Id) is { Pulsing: false }),
            "outage keeps the profile, portrait crest and card lines and lights no icon");
        const string mottoText = "Keep the watch through every winter. Hold the gates until dawn.";
        // Update only the disposable loopback account to simulate an edit from the web client.
        using (var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) })
        using (var update = new HttpRequestMessage(HttpMethod.Put, _url + "/profile"))
        {
            update.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _app.Api.Token);
            update.Content = new StringContent(new JsonObject { ["motto"] = mottoText, ["crest"] = "moon" }.ToJsonString(),
                System.Text.Encoding.UTF8, "application/json");
            using var updated = await client.SendAsync(update);
            Expect(updated.IsSuccessStatusCode, "the disposable profile update was saved on Node");
        }
        Expect(L("CharacterMotto").Text == oldMotto && portrait?.Crest() == oldCrest,
            "a server-side profile change leaves the open card unchanged until refresh");
        Click(shell, "Refresh");
        Expect(shell.CharacterRefreshing && shell.Character.Revision == revision && L("CharacterConfirmed").Text == time &&
            L("CharacterMotto").Text == oldMotto && portrait?.Crest() == oldCrest &&
            CharacterPanel.Cards.All(c => FindCharacterIcon(shell, c.Id) is { Pulsing: false }),
            "footer refresh keeps the former profile, crest and unlit icons until the reply");
        await WaitForIdle(shell);
        Expect(shell.LastCharacterRead?.IsOk == true && shell.Character.Revision == revision + 1 &&
            L("CharacterMotto").Text == $"“{mottoText}”" && L("CharacterCrest").Text == "Moon" && portrait?.Crest() == "moon" &&
            L("Status").Text.StartsWith("Profile confirmed at ", StringComparison.Ordinal),
            "the footer refresh confirms the new motto and updates the portrait crest");
        Expect(FindCharacterIcon(shell, "Motto") is { Pulsing: true } && FindCharacterIcon(shell, "Crest") is { Pulsing: true } &&
            FindCharacterIcon(shell, "Account") is { Pulsing: false } && FindCharacterIcon(shell, "Crest").Crest() == "moon" &&
            L("CharacterCardStatus_Motto").Text == "Changed at the last check" &&
            L("CharacterCardStatus_Crest").Text == "Changed at the last check" &&
            L("CharacterCardStatus_Account").Text == "Unchanged at the last check" &&
            L("CharacterTitle").Text == CharacterPanel.TitleFor(shell.Character.Kind, "moon"),
            "the confirmed motto and crest change lights only those two icons and updates the title");
        Expect(shell.View.ConfirmedAtMs == research && shell.Combat.ConfirmedAtMs == combat && shell.Skills.ConfirmedAtMs == skills &&
            shell.Guild.ConfirmedAtMs == guild && shell.Quests.ConfirmedAtMs == quests && shell.Events.ConfirmedAtMs == events &&
            shell.Map.ConfirmedAtMs == map && shell.Settings.ConfirmedAtMs == settings && shell.Ledger.Revision == ledger,
            "Character reads leave the other panel confirmations and the ledger alone");
        requests = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navcharacter");
        Expect(_app.Api.RequestsStarted == requests && L("CharacterMotto").Text == $"“{mottoText}”" &&
            L("CharacterCardStatus_Motto").Text == "Changed at the last check" && L("Status").Text == "" &&
            CharacterPanel.Cards.All(c => FindCharacterIcon(shell, c.Id) is { Pulsing: false }),
            "reopening Character clears stale feedback and rim highlights and keeps the confirmed changes");

        var gate = new CharacterView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200, string who = "Shell Check",
            string kind = "guest", JsonNode motto = null) =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = who, ["kind"] = kind, ["motto"] = motto ?? "Hold fast", ["crest"] = "moon" }, "")
            { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.Apply(Reply(me, now, kind: " "), me) && !gate.HasView,
            "Character ignores other accounts, undated, refused and kindless replies");
        var nullCrest = Reply(me, now + 3000);
        nullCrest.Body["crest"] = null;
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now && gate.Motto == "Hold fast" && gate.Crest == "moon" &&
            !gate.Apply(Reply(me, now + 1000, who: " "), me) && !gate.Apply(Reply(me, now + 2000, motto: JsonValue.Create(7)), me) &&
            !gate.Apply(nullCrest, me) && gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check" &&
            gate.Crest == "moon" && gate.Revision == 1,
            "a complete reply confirms the profile and blank or malformed fields preserve it");
        Expect(HeroPortrait.BannerFor("ember") == HeroPortrait.BannerFor("ember") && HeroPortrait.BannerFor("") != HeroPortrait.BannerFor("sun"),
            "the banner colour is stable for a crest and neutral before a confirmed read");
        var trend = new ProfileTrend();
        var tracked = new CharacterView();
        bool none = !trend.Observe(tracked) && trend.Changed("Motto") == null;
        tracked.Apply(Reply(me, now), me);
        bool first = trend.Observe(tracked) && !trend.Observe(tracked) && trend.Changed("Motto") == null;
        tracked.Apply(Reply(me, now, motto: "Hold fast"), me);
        bool same = trend.Observe(tracked) && trend.Changed("Motto") == false && trend.Changed("Crest") == false;
        tracked.Apply(Reply(me, now + 1000, motto: "Stand firm"), me);
        bool moved = trend.Observe(tracked) && trend.Changed("Motto") == true && trend.Changed("Account") == false &&
            !trend.Observe(tracked) && trend.Changed("Motto") == true;
        Expect(none && first && same && moved && CharacterPanel.TitleFor("guest", "moon") == "Guest of the Moon crest" &&
            CharacterPanel.TitleFor("discord", "") == "Discord hero without a crest",
            "profile changes are counted only between confirmed checks, kept across redraws, and titles read plainly");
        Click(shell, "Navhome");
    }

    /// <summary>Scrolls Combat's fight cards into view, then measures each card, icon mark and icon detail and the
    /// icons' redraw cadence in one style. Purely visual: no requests.</summary>
    private async Task CombatFights(AppShell shell, string style)
    {
        int requests = _app.Api.RequestsStarted;
        if (shell.FindChild("CombatFights", recursive: true, owned: false) is not Control fights)
        {
            Expect(false, $"Combat fight cards ({style}): nothing rendered to measure");
            return;
        }
        Node up = fights.GetParent();
        while (up != null && up is not ScrollContainer) up = up.GetParent();
        (up as ScrollContainer)?.EnsureControlVisible(fights);
        await Frames();
        await Shot($"combat_fights_{style}");
        var icons = new System.Collections.Generic.List<Control>();
        foreach (var f in CombatPanel.Fights)
        {
            ExpectReadable(shell, "FightCard_" + f.Id, $"{f.Title} fight card ({style})");
            ExpectReadable(shell, "FightDetails_" + f.Id, $"{f.Title} status inset ({style})", inset: 4f);
            if (shell.FindChild("CombatIcon_" + f.Id, recursive: true, owned: false) is CombatIcon icon)
            {
                ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{f.Title} icon ({style})");
                ExpectReadableMark(icon, icon.AccentColor, icon.AccentBackgroundColor, $"{f.Title} icon detail ({style})", minimumContrast: 3f);
                icons.Add(icon);
            }
            else Expect(false, $"{f.Title} icon ({style}): nothing rendered to measure");
        }
        await ExpectIconCadence(icons.ToArray(), CombatPanel.Fights.Length, $"Combat fight icons ({style})");
        (up as ScrollContainer)?.Set("scroll_vertical", 0);
        await Frames();
        Expect(_app.Api.RequestsStarted == requests, $"Combat fight cards send no request ({style})");
    }

    private static CharacterIcon FindCharacterIcon(AppShell shell, string id) =>
        shell.FindChild("CharacterIcon_" + id, recursive: true, owned: false) as CharacterIcon;

    /// <summary>All three identity cards are built, visible, titled and carry a full-size living icon of their own motif.</summary>
    private static bool CharacterCardsReady(AppShell shell) => CharacterPanel.Cards.All(c =>
        shell.FindChild("CharacterCard_" + c.Id, recursive: true, owned: false) is Control { Visible: true } card && card.IsVisibleInTree() &&
        shell.FindChild("CharacterCardTitle_" + c.Id, recursive: true, owned: false) is Label { Text: var t } && t == c.Title &&
        shell.FindChild("CharacterCardDescription_" + c.Id, recursive: true, owned: false) is Label { Text: var d } && d == c.Description &&
        FindCharacterIcon(shell, c.Id) is { } icon && icon.IsVisibleInTree() && icon.Kind == c.Id &&
        icon.Size.X >= CharacterPanel.IconEdge - 0.5f);

    private async Task Skills(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navskills");
        await Frames();
        bool AllCards() => SkillsView.All.All(skill =>
            shell.FindChild("Skill" + skill.Kind, recursive: true, owned: false) is PanelContainer card && card.IsVisibleInTree() &&
            shell.FindChild("SkillName" + skill.Kind, recursive: true, owned: false) is Label label && label.Text == skill.Name &&
            shell.FindChild("SkillDescription" + skill.Kind, recursive: true, owned: false) is Label { Text: var d } && d == skill.Description &&
            shell.FindChild("SkillIcon" + skill.Kind, recursive: true, owned: false) is SkillIcon icon && icon.IsVisibleInTree() &&
            icon.Kind == skill.Kind && icon.Size.X >= SkillsPanel.IconEdge - 0.5f);
        bool XpPreview() => SkillsView.All.All(skill =>
            shell.FindChild("SkillLevel" + skill.Kind, recursive: true, owned: false) is Label { Text: SkillsView.LevelLine } &&
            shell.FindChild("SkillXpText" + skill.Kind, recursive: true, owned: false) is Label { Text: SkillsView.XpCaption } &&
            shell.FindChild("SkillProgress" + skill.Kind, recursive: true, owned: false) is Label { Text: SkillsView.ProgressUnavailable } &&
            shell.FindChild("SkillXp" + skill.Kind, recursive: true, owned: false) is ProgressBar { Value: 0 } bar && bar.IsVisibleInTree());
        var lastCheck = (Label)shell.FindChild("SkillsConfirmed", recursive: true, owned: false);
        Expect(_app.Backdrop.Scene == BackdropScene.Skills && !shell.Skills.HasView && !shell.Busy &&
            _app.Api.RequestsStarted == requests && SkillsView.All.Count == 6 && AllCards() &&
            lastCheck.Text == "Not checked yet",
            "Skills opens six skill cards (title, description, living icon) without a request");
        Expect(XpPreview(), "every card shows Level —, an empty XP bar and — XP before a confirmed read");
        Expect(SkillsView.All.All(skill => shell.FindChild("Skill" + skill.Kind, recursive: true, owned: false) is Control c &&
                c.FindChildren("*", "Button", true, false).Count == 0),
            "skill cards carry no action buttons; only Check sign-in talks to the server");

        Click(shell, "SkillsRefresh");
        Expect(shell.SkillsRefreshing && !shell.Skills.HasView && AllCards() && _app.Api.RequestsStarted == requests + 1 &&
            lastCheck.Text == "Not checked yet" &&
            shell.FindChild("SkillsReadStatus", recursive: true, owned: false) is Label { Visible: true, Text: "Checking sign-in with the server…" } &&
            shell.FindChild("SkillsRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" },
            "both Skills sign-in controls wait for the account reply");
        Expect(XpPreview(), "a pending Skills read leaves the level, XP lines and bars alone");
        await WaitForIdle(shell);
        Expect(shell.LastSkillsRead is { IsOk: true, ServerDateMs: > 0 } reply && shell.Skills.HasView &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && AllCards() &&
            shell.Skills.ConfirmedAtMs == reply.ServerDateMs &&
            lastCheck.Text == ShellTheme.Clock(reply.ServerDateMs),
            "the same-account reply updates the Skills account check time");
        Expect(XpPreview(), "a confirmed sign-in leaves the unavailable level and XP intact");

        long confirmed = shell.Skills.ConfirmedAtMs;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshSkills();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Skills.ConfirmedAtMs == confirmed && AllCards() &&
            lastCheck.Text == ShellTheme.Clock(confirmed) &&
            shell.FindChild("SkillsReadStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains("last confirmed sign-in time") && XpPreview(),
            "outage preserves the Skills check time and previews, and explains why");
        Click(shell, "Refresh");
        Expect(shell.SkillsRefreshing && shell.Skills.ConfirmedAtMs == confirmed && lastCheck.Text == ShellTheme.Clock(confirmed) && XpPreview(),
            "footer refresh keeps the last check until the reply");
        await WaitForIdle(shell);
        Expect(shell.LastSkillsRead?.IsOk == true && shell.Skills.ConfirmedAtMs >= confirmed && AllCards() && XpPreview() &&
            lastCheck.Text == ShellTheme.Clock(shell.Skills.ConfirmedAtMs),
            "the footer confirms sign-in and preserves the skill catalog and preview");
        Expect(shell.View.ConfirmedAtMs == research && shell.Combat.ConfirmedAtMs == combat && shell.Ledger.Revision == ledger,
            "Skills reads leave stores, research, Combat's sign-in check and the ledger alone");

        var gate = new SkillsView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200) =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = "Shell Check" }, "") { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView,
            "Skills ignores other accounts, undated and refused replies");
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now &&
            !gate.Apply(Reply("someone-else", now + 1000), me) && gate.ConfirmedAtMs == now,
            "a complete account reply confirms and a later mismatched reply preserves the time");
        Click(shell, "Navhome");
    }

    /// <summary>
    /// Guild checks the signed-in account through read-only GET /me. Pending or failed reads keep the last
    /// confirmation. The roster preview stays fixed.
    /// </summary>
    private async Task Guild(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navguild");
        await Frames();
        var line = (Label)shell.FindChild("GuildConfirmed", recursive: true, owned: false);
        var roster = (GridContainer)shell.FindChild("GuildRoster", recursive: true, owned: false);
        var presence = (Label)shell.FindChild("GuildPresence", recursive: true, owned: false);
        var cards = roster.GetChildren().ToArray();
        bool RosterUnchanged() => GuildRosterShown(shell) && roster.GetChildren().SequenceEqual(cards);
        Expect(_app.Backdrop.Scene == BackdropScene.Guild && !shell.Guild.HasView && !shell.Busy &&
            _app.Api.RequestsStarted == requests && line.Text == "Sign-in not checked yet" && RosterUnchanged() &&
            presence.Text == "Guild presence: not checked yet" && GuildPanel.Roster.Length == 4,
            "Guild opens four role previews without a request");
        Expect(GuildPanel.Roster.All(r => shell.FindChild("Roster_" + r.Id, recursive: true, owned: false) is Control c &&
                c.FindChildren("*", "Button", true, false).Count == 0),
            "roster cards carry no action buttons; only Check sign-in talks to the server");
        // Planned: a calm empty-state inset (title, hint, no buttons) above the plain Treasury and Halls rows; nothing is sent.
        var plannedEmpty = shell.FindChild("GuildPlannedEmptyState", recursive: true, owned: false) as PanelContainer;
        bool PlannedRowsShown() => GuildPanel.PlannedFeatures.All(f =>
            shell.FindChild("GuildPlanned_" + f.Name, recursive: true, owned: false) is Control { Visible: true });
        Expect(plannedEmpty is { Visible: true } && plannedEmpty.ThemeTypeVariation == "Chip" &&
            shell.FindChild("GuildPlannedEmptyTitle", recursive: true, owned: false) is Label { Text: GuildPanel.PlannedEmptyTitle } &&
            shell.FindChild("GuildPlannedEmptyHint", recursive: true, owned: false) is Label { Text: GuildPanel.PlannedEmptyHint } &&
            plannedEmpty.FindChildren("*", nameof(Button), recursive: true, owned: false).Count == 0 &&
            (shell.FindChild("GuildPlanned", recursive: true, owned: false) as Control)?.FindChildren("*", nameof(Button), recursive: true, owned: false).Count == 0 &&
            PlannedRowsShown() && _app.Api.RequestsStarted == requests,
            "Guild Planned shows a calm empty-state inset (title, hint, no buttons) above the planned rows and sends nothing");
        // If the inset cannot be created, the plain planned rows stand alone, as before, and Build farm is untouched.
        Node plannedNode = plannedEmpty;
        while (plannedNode != null && plannedNode is not GuildPanel) plannedNode = plannedNode.GetParent();
        var plannedPanel = plannedNode as GuildPanel;
        var plannedInset = plannedPanel?.SetPlannedEmptyStateForCheck(null);
        plannedPanel?.OnViewChanged();
        Expect(plannedPanel != null && plannedEmpty is { Visible: false } && PlannedRowsShown() &&
            shell.FindChild("GuildRefresh", recursive: true, owned: false) is Button { Disabled: false } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button &&
            _app.Api.RequestsStarted == requests,
            "when the Guild Planned inset is unavailable, the plain planned rows show as before, Check sign-in works, Build farm is still there and nothing is sent");
        plannedPanel?.SetPlannedEmptyStateForCheck(plannedInset);
        plannedPanel?.OnViewChanged();
        Expect(plannedEmpty is { Visible: true } && PlannedRowsShown() && _app.Api.RequestsStarted == requests,
            "with the Guild Planned inset back, the calm empty state returns");

        Click(shell, "GuildRefresh");
        Expect(shell.GuildRefreshing && !shell.Guild.HasView && _app.Api.RequestsStarted == requests + 1 &&
            line.Text == "Sign-in not checked yet" && RosterUnchanged() && presence.Text == "Guild presence: not checked yet" &&
            shell.FindChild("GuildReadStatus", recursive: true, owned: false) is Label { Visible: true, Text: "Checking sign-in with the server…" } &&
            shell.FindChild("GuildRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" },
            "both Guild sign-in controls wait for the server reply and preserve the preview");
        await WaitForIdle(shell);
        Expect(shell.LastGuildRead is { IsOk: true, ServerDateMs: > 0 } reply && shell.Guild.HasView &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && shell.Guild.AccountName == _app.Session.Name &&
            line.Text == $"Signed in as {shell.Guild.AccountName} · checked at {ShellTheme.Clock(reply.ServerDateMs)}" &&
            RosterUnchanged(), "the same-account reply confirms the account line and keeps all four role cards");
        // A current server sends "guild" on GET /me (null or { name, members, online }); an older one, or one without
        // guild.json, leaves it out. Either way the line follows the confirmed reply, and Home's tooltip repeats it.
        bool replyHasGuild = shell.LastGuildRead?.Body?.ContainsKey("guild") == true;
        string presenceText = "Guild presence: " + shell.Guild.PresenceLine;
        Expect(shell.Guild.HasView && shell.Guild.PresenceKnown == replyHasGuild && presence.Text == presenceText &&
            (replyHasGuild ? shell.Guild.PresenceLine != GuildView.NotAvailable : shell.Guild.PresenceLine == GuildView.NotAvailable) &&
            (shell.FindChild("GuildPresenceInset", recursive: true, owned: false) as Control)?.TooltipText
                .Contains(ShellTheme.Clock(shell.Guild.ConfirmedAtMs), StringComparison.Ordinal) == true &&
            (shell.Panel("home").FindChild("ServerLink", recursive: true, owned: false) as Control)?.TooltipText
                .Contains(presenceText, StringComparison.Ordinal) == true,
            "Guild presence lights up from the confirmed GET /me guild data (or says it is not available), and Home's tooltip matches");

        long confirmed = shell.Guild.ConfirmedAtMs;
        string confirmedLine = line.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshGuild();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Guild.ConfirmedAtMs == confirmed &&
            line.Text == confirmedLine && RosterUnchanged() && presence.Text == presenceText &&
            shell.FindChild("GuildReadStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains("last confirmed sign-in time"), "outage preserves Guild's account check and explains why");
        Click(shell, "Refresh");
        Expect(shell.GuildRefreshing && shell.Guild.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            RosterUnchanged(), "footer keeps the confirmed account and role cards while waiting");
        await WaitForIdle(shell);
        Expect(shell.LastGuildRead?.IsOk == true && shell.Guild.ConfirmedAtMs >= confirmed && RosterUnchanged() &&
            line.Text == $"Signed in as {shell.Guild.AccountName} · checked at {ShellTheme.Clock(shell.Guild.ConfirmedAtMs)}",
            "the footer confirms the Guild sign-in");
        string latestLine = line.Text;
        int afterRefresh = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navguild");
        Expect(line.Text == latestLine && RosterUnchanged() && _app.Api.RequestsStarted == afterRefresh &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: "" },
            "reopening Guild clears an unrelated footer message and keeps its confirmation");
        Expect(shell.View.ConfirmedAtMs == research && shell.Combat.ConfirmedAtMs == combat &&
            shell.Skills.ConfirmedAtMs == skills && shell.Ledger.Revision == ledger,
            "Guild reads leave stores, research, Combat and Skills checks and the ledger alone");

        var gate = new GuildView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200, string name = "Shell Check") =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = name }, "") { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView && gate.AccountName == "",
            "Guild ignores other accounts, undated and refused replies");
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check" &&
            !gate.Apply(Reply("someone-else", now + 1000), me) && !gate.Apply(Reply(me, now + 2000, name: " "), me) &&
            gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check",
            "a complete account reply confirms Guild and invalid identity or blank name preserves it");

        // Guild presence: read from an optional "guild" key on the same confirmed reply, never from a refused one.
        var pg = new GuildView();
        ApiResult WithGuild(string id, long at, JsonNode guild, ApiOutcome outcome = ApiOutcome.Ok) =>
            new(outcome, 200, new JsonObject { ["id"] = id, ["name"] = "Shell Check", ["guild"] = guild }, "") { ServerDateMs = at };
        JsonObject G(string name, long? members = null, long? online = null)
        {
            var o = new JsonObject { ["name"] = name };
            if (members is long m) o["members"] = m;
            if (online is long n) o["online"] = n;
            return o;
        }
        Expect(pg.PresenceLine == "not checked yet" && pg.Apply(Reply(me, now), me) && !pg.PresenceKnown &&
            pg.PresenceLine == GuildView.NotAvailable, "a reply with no guild key leaves Guild presence not available");
        Expect(pg.Apply(WithGuild(me, now + 1, null), me) && pg.PresenceKnown && !pg.InGuild && pg.PresenceLine == "Not in a guild",
            "\"guild\": null reads as not in a guild");
        Expect(pg.Apply(WithGuild(me, now + 2, G(" The Second Crown ", 4, 2)), me) && pg.InGuild &&
            pg.PresenceLine == "In The Second Crown · 4 members · 2 online", "a guild with counts shows name, members and online");
        Expect(pg.Apply(WithGuild(me, now + 3, G("Aster", 1)), me) && pg.PresenceLine == "In Aster · 1 member" &&
            pg.Apply(WithGuild(me, now + 4, G("Aster")), me) && pg.PresenceLine == "In Aster", "member and online counts are optional");
        Expect(!pg.Apply(WithGuild("someone-else", now + 5, G("Other", 9, 9)), me) &&
            !pg.Apply(WithGuild(me, now + 6, G("Other", 9, 9), ApiOutcome.Refused), me) && pg.PresenceLine == "In Aster",
            "other accounts and refused replies never move Guild presence");
        Expect(pg.Apply(WithGuild(me, now + 7, G(" ")), me) && pg.PresenceLine == GuildView.NotAvailable &&
            pg.Apply(WithGuild(me, now + 8, G("Aster", -1)), me) && pg.PresenceLine == GuildView.NotAvailable &&
            pg.Apply(WithGuild(me, now + 9, G("Aster", 2, 5)), me) && pg.PresenceLine == GuildView.NotAvailable &&
            pg.Apply(WithGuild(me, now + 10, JsonValue.Create(5)), me) && pg.PresenceLine == GuildView.NotAvailable,
            "unreadable guild data falls back to not available without blocking the account check");

        await GuildRoster(shell);
        Click(shell, "Navhome");
    }

    /// <summary>
    /// Guild roster: Load roster sends one read-only GET /guild with the login token. Only a dated server reply moves
    /// the list; pending reads and outages keep the last confirmed list, and the Guild sign-in check is never touched.
    /// </summary>
    private async Task GuildRoster(AppShell shell)
    {
        var line = (Label)shell.FindChild("GuildRosterLine", recursive: true, owned: false);
        var list = (VBoxContainer)shell.FindChild("GuildRosterList", recursive: true, owned: false);
        var load = (Button)shell.FindChild("GuildRosterLoad", recursive: true, owned: false);
        long guild = shell.Guild.ConfirmedAtMs;
        int requests = _app.Api.RequestsStarted;
        Expect(!shell.Roster.HasView && shell.LastRosterRead == null && line.Text.StartsWith("Roster not loaded yet", StringComparison.Ordinal) &&
            list.GetChildCount() == 0 && load is { Disabled: false, Text: "Load roster" } && _app.Api.RequestsStarted == requests,
            "Guild roster starts unloaded and Check sign-in never sends GET /guild");
        Label GL(string name) => shell.FindChild(name, recursive: true, owned: false) as Label;
        var rosterEmpty = shell.FindChild("GuildRosterEmptyState", recursive: true, owned: false) as PanelContainer;
        Expect(rosterEmpty is { Visible: true } && rosterEmpty.ThemeTypeVariation == "Chip" &&
            GL("GuildRosterEmptyTitle") is { Text: GuildPanel.EmptyTitleUnread } &&
            GL("GuildRosterEmptyHint") is { Text: GuildPanel.EmptyHintUnread } &&
            rosterEmpty.FindChildren("*", nameof(Button), recursive: true, owned: false).Count == 0 &&
            line.Visible && _app.Api.RequestsStarted == requests,
            "the unloaded roster shows a calm empty-state inset (title, hint, no buttons) under its line and sends nothing");

        Click(shell, "GuildRosterLoad");
        Expect(shell.RosterRefreshing && !shell.Roster.HasView && _app.Api.RequestsStarted == requests + 1 &&
            load is { Disabled: true, Text: "Loading…" } && line.Text.StartsWith("Roster not loaded yet", StringComparison.Ordinal) &&
            shell.FindChild("GuildRosterStatus", recursive: true, owned: false) is Label { Visible: true, Text: "Loading the guild roster from the server…" },
            "Load roster sends one read and keeps the list until the server replies");
        await WaitForIdle(shell);
        await Frames();
        var r = shell.Roster;
        Expect(shell.LastRosterRead is { ServerDateMs: > 0 } reply && r.HasView && r.ConfirmedAtMs == reply.ServerDateMs &&
            _app.Api.RequestsStarted == requests + 1 && shell.Guild.ConfirmedAtMs == guild && shell.Link.Route == "GET /guild" &&
            list.GetChildCount() == r.Members.Count && load is { Disabled: false, Text: "Load roster" } &&
            (r.InGuild ? line.Text.StartsWith(r.Line, StringComparison.Ordinal) && r.Members.Count(m => m.IsYou) == 1 &&
                Enumerable.Range(0, r.Members.Count).All(i =>
                    list.FindChild("RosterMemberName_" + i, recursive: true, owned: false) is Label { AutowrapMode: not TextServer.AutowrapMode.Off } &&
                    (r.Members[i].Online is not bool ||
                        (list.FindChild("RosterMemberStatus_" + i, recursive: true, owned: false) is Label st &&
                         (st.ThemeTypeVariation == "Good" || st.ThemeTypeVariation == "Dim"))))
                : r.Known ? line.Text.StartsWith("You are not in a guild yet.", StringComparison.Ordinal)
                : line.Text == RosterView.NotAvailable + "."),
            "a confirmed GET /guild reply fills the roster (or says not in a guild / not available) and leaves the sign-in check alone");
        Expect(r.Members.Count == 0
                ? rosterEmpty is { Visible: true } && GL("GuildRosterEmptyTitle")?.Text == GuildPanel.EmptyTitle(r) &&
                  GL("GuildRosterEmptyHint")?.Text == GuildPanel.EmptyHint(r)
                : rosterEmpty is { Visible: false },
            $"after a confirmed reply the roster empty state matches the roster ({GL("GuildRosterEmptyTitle")?.Text}, {r.Members.Count} members)");
        // If the empty-state inset cannot be created, the plain roster line stands alone and Load roster keeps working.
        Node guildNode = line;
        while (guildNode != null && guildNode is not GuildPanel) guildNode = guildNode.GetParent();
        var guildPanel = guildNode as GuildPanel;
        string lineBefore = line.Text;
        int beforeFallback = _app.Api.RequestsStarted;
        var rosterInset = guildPanel?.SetEmptyStateForCheck(null);
        guildPanel?.OnViewChanged();
        Expect(guildPanel != null && rosterEmpty is { Visible: false } && line is { Visible: true } && line.Text == lineBefore &&
            list.GetChildCount() == r.Members.Count && load is { Disabled: false, Text: "Load roster" } &&
            shell.FindChild("HoldBuildFarm", recursive: true, owned: false) is Button &&
            _app.Api.RequestsStarted == beforeFallback,
            "when the roster empty state is unavailable, the plain roster line shows as before, Load roster works, Build farm is still there and nothing is sent");
        guildPanel?.SetEmptyStateForCheck(rosterInset);
        guildPanel?.OnViewChanged();
        Expect(rosterEmpty != null && rosterEmpty.Visible == (r.Members.Count == 0) && line.Text == lineBefore &&
            _app.Api.RequestsStarted == beforeFallback,
            "with the roster inset back, the calm empty state returns");
        // Wording gate: every roster state has its own calm title and hint.
        var unread = new RosterView();
        Expect(GuildPanel.EmptyTitle(unread) == GuildPanel.EmptyTitleUnread && GuildPanel.EmptyHint(unread) == GuildPanel.EmptyHintUnread,
            "an unread roster's empty state says it has not been read yet");
        bool replyHasGuild = shell.LastRosterRead?.Body?.ContainsKey("guild") == true;
        Expect(r.Known == replyHasGuild, "the roster follows the reply's guild key");

        long confirmed = r.ConfirmedAtMs;
        string kept = line.Text;
        int rows = list.GetChildCount();
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshRoster();
        _app.Api.SetBase(_url);
        await Frames();
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Roster.ConfirmedAtMs == confirmed && line.Text == kept &&
            list.GetChildCount() == rows &&
            shell.FindChild("GuildRosterStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains("Showing the last confirmed roster", StringComparison.Ordinal),
            "an outage keeps the last confirmed roster and says why");

        // RosterView gate: only dated replies move it; unreadable rosters fall back to not available.
        var g = new RosterView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(long at, JsonObject body, ApiOutcome outcome = ApiOutcome.Ok, int http = 200) =>
            new(outcome, http, body, "") { ServerDateMs = at };
        JsonObject Row(string id, string name, string rank = "Member", bool? online = null)
        {
            var o = new JsonObject { ["id"] = id, ["name"] = name, ["rank"] = rank };
            if (online is bool b) o["online"] = b;
            return o;
        }
        JsonObject Roster(string name, params JsonNode[] rows) => new() { ["guild"] = new JsonObject { ["name"] = name, ["members"] = new JsonArray(rows) } };
        Expect(g.Line == "not loaded yet" && !g.Apply(Reply(0, Roster("Aster", Row(me, "Me"))), me) &&
            !g.Apply(Reply(now, null, ApiOutcome.Unavailable, 503), me) && !g.Apply(Reply(now, null, ApiOutcome.Refused, 403), me) &&
            !g.HasView, "undated, unavailable and refused roster replies never move the list");
        Expect(g.Apply(Reply(now, new JsonObject { ["guild"] = null }), me) && g.Known && !g.InGuild && g.Line == RosterView.NotInGuild &&
            GuildPanel.EmptyTitle(g) == GuildPanel.EmptyTitleNoGuild && GuildPanel.EmptyHint(g) == GuildPanel.EmptyHintNoGuild,
            "\"guild\": null reads as not in a guild");
        Expect(g.Apply(Reply(now + 1, Roster(" Aster ", Row("a", "Ada", "GuildMaster", true), Row(me, " Me ", "Officer", false))), me) &&
            g.InGuild && g.Members.Count == 2 && g.Members[0].RankTitle == "Guild Master" && g.Members[1] is { IsYou: true, Name: "Me", Online: false } &&
            g.Line == "Aster · 2 members · 1 online", "a roster lists each member with rank, online and the signed-in account marked");
        Expect(g.Apply(Reply(now + 2, Roster("Aster", Row(me, "Me"))), me) && g.Members[0].Online == null && g.Line == "Aster · 1 member",
            "online flags are optional");
        Expect(g.Apply(Reply(now + 3, Roster("Aster", Row("a", "Ada"))), me) && g.Line == RosterView.NotAvailable &&
            g.Apply(Reply(now + 4, Roster("Aster", Row(me, "Me"), new JsonObject { ["name"] = "no id" })), me) && g.Line == RosterView.NotAvailable &&
            g.Apply(Reply(now + 5, Roster(" ", Row(me, "Me"))), me) && g.Line == RosterView.NotAvailable &&
            g.Apply(Reply(now + 6, new JsonObject { ["ok"] = true }), me) && g.Line == RosterView.NotAvailable &&
            g.Apply(Reply(now + 7, null, ApiOutcome.Refused, 404), me) && g.Line == RosterView.NotAvailable && g.Members.Count == 0 &&
            GuildPanel.EmptyTitle(g) == GuildPanel.EmptyTitleUnavailable && GuildPanel.EmptyHint(g) == GuildPanel.EmptyHintUnavailable,
            "a roster without this account, a row without an id, a blank name, no guild key or a server without /guild reads as not available");
    }

    /// <summary>
    /// Quests confirms the account through read-only GET /me; the quest cards keep their fixed text and only their
    /// status lines move from "awaiting" to "preview" once a reply is confirmed.
    /// </summary>
    private async Task Quests(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        long guild = shell.Guild.ConfirmedAtMs;
        long settings = shell.Settings.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navquests");
        await Frames();
        var line = (Label)shell.FindChild("QuestsConfirmed", recursive: true, owned: false);
        var account = (Label)shell.FindChild("QuestsSummary", recursive: true, owned: false);
        var feedback = (Control)shell.FindChild("QuestsReadFeedback", recursive: true, owned: false);
        var grid = (GridContainer)shell.FindChild("QuestsGrid", recursive: true, owned: false);
        var cards = grid.GetChildren().ToArray();
        bool CardsUnchanged() => QuestCardsShown(shell) && grid.GetChildren().SequenceEqual(cards);
        bool StatusLines(string text) => QuestsPanel.Quests.All(q =>
            shell.FindChild("QuestStatus_" + q.Id, recursive: true, owned: false) is Label { Text: var t } && t == text);
        Expect(_app.Backdrop.Scene == BackdropScene.Research && !shell.Quests.HasView && !shell.Busy &&
            _app.Api.RequestsStarted == requests && line.Text == "Awaiting server confirmation" && CardsUnchanged() &&
            StatusLines(QuestsPanel.StatusUnconfirmed) &&
            shell.FindChild("QuestsRefresh", recursive: true, owned: false) is Button { Text: "Refresh quests" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Text: "Refresh quests" },
            "Quests opens the quest board and sends no request");

        Click(shell, "QuestsRefresh");
        Expect(shell.QuestsRefreshing && !shell.Quests.HasView && _app.Api.RequestsStarted == requests + 1 &&
            line.Text == "Awaiting server confirmation" && CardsUnchanged() && StatusLines(QuestsPanel.StatusUnconfirmed) &&
            shell.FindChild("QuestsRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refreshing…" } &&
            shell.FindChild("QuestsReadStatus", recursive: true, owned: false) is Label { Text: "Refreshing quests…" } waiting &&
            waiting.IsVisibleInTree() &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh quests" },
            "both Quests refresh controls wait for the server reply");
        await WaitForIdle(shell);
        Expect(shell.LastQuestsRead is { IsOk: true, ServerDateMs: > 0 } reply && shell.Quests.HasView &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && shell.Quests.AccountName == _app.Session.Name &&
            line.Text == $"Last confirmed at {ShellTheme.Clock(reply.ServerDateMs)}" &&
            account.Text == $"Signed in as {shell.Quests.AccountName}" && !feedback.IsVisibleInTree() &&
            CardsUnchanged() && StatusLines(QuestsPanel.StatusPreview),
            "the same-account reply updates the quest log and card status lines and keeps the quest text");

        long confirmed = shell.Quests.ConfirmedAtMs;
        string confirmedLine = line.Text;
        string confirmedAccount = account.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshQuests();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Quests.ConfirmedAtMs == confirmed &&
            line.Text == confirmedLine && account.Text == confirmedAccount && CardsUnchanged() && StatusLines(QuestsPanel.StatusPreview) &&
            shell.FindChild("QuestsReadStatus", recursive: true, owned: false) is Label status && status.IsVisibleInTree() &&
            status.Text.StartsWith("Refresh unavailable. ") &&
            status.Text.Contains("last confirmed sign-in time"), "outage preserves the Quests check and explains why");
        var startingStyle = _app.Mode;
        foreach (var (mode, style) in new[] { (ShellMode.Day, "day"), (ShellMode.Night, "night") })
        {
            _app.ApplyMode(mode);
            await Shot($"quests_unavailable_{style}");
            ExpectReadable(shell, "QuestsReadFeedback", $"Quests outage feedback ({style})", inset: 6f);
        }
        _app.ApplyMode(startingStyle);
        // HTTP Date has second precision. Ensure the retry can show a distinct server time.
        await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout);
        requests = _app.Api.RequestsStarted;
        Click(shell, "Refresh");
        Expect(shell.QuestsRefreshing && shell.Quests.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(QuestsPanel.StatusPreview) &&
            _app.Api.RequestsStarted == requests + 1,
            "footer sends one read and keeps the confirmed Quests check and cards while waiting");
        await WaitForIdle(shell);
        Expect(shell.LastQuestsRead is { IsOk: true } retry && shell.Quests.ConfirmedAtMs > confirmed &&
            shell.Quests.ConfirmedAtMs == retry.ServerDateMs && line.Text == $"Last confirmed at {ShellTheme.Clock(retry.ServerDateMs)}" &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(QuestsPanel.StatusPreview) && !feedback.IsVisibleInTree(),
            "a confirmed footer retry advances the server time and clears the outage while reusing the preview cards");
        string latestLine = line.Text;
        int afterRefresh = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navquests");
        Expect(line.Text == latestLine && CardsUnchanged() && _app.Api.RequestsStarted == afterRefresh &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: "" },
            "reopening Quests clears an unrelated footer message and keeps its confirmation");
        Expect(shell.View.ConfirmedAtMs == research && shell.Combat.ConfirmedAtMs == combat &&
            shell.Skills.ConfirmedAtMs == skills && shell.Guild.ConfirmedAtMs == guild &&
            shell.Settings.ConfirmedAtMs == settings && shell.Ledger.Revision == ledger,
            "Quests reads leave stores, research, Combat, Skills, Guild and Settings checks and the ledger alone");

        var gate = new QuestsView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200, string name = "Shell Check") =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = name }, "") { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView && gate.AccountName == "",
            "Quests ignores other accounts, undated and refused replies");
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check" &&
            !gate.Apply(Reply("someone-else", now + 1000), me) && !gate.Apply(Reply(me, now + 2000, name: " "), me) &&
            gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check",
            "a complete account reply confirms Quests and invalid identity or blank name preserves it");
        Click(shell, "Navhome");
    }

    /// <summary>Every quest card shows its fixed title, type chip, description and goal, a status line and its living
    /// icon, whatever the server confirmed; the six motifs are all different.</summary>
    private static bool QuestCardsShown(AppShell shell) =>
        shell.FindChild("QuestsGrid", recursive: true, owned: false) is GridContainer { Columns: QuestsPanel.Columns } grid &&
        grid.GetChildCount() == QuestsPanel.Quests.Length &&
        QuestsPanel.Quests.Select(q => q.Kind).Distinct().Count() == QuestsPanel.Quests.Length && QuestsPanel.Quests.All(q =>
            shell.FindChild("QuestTitle_" + q.Id, recursive: true, owned: false) is Label title && title.Text == q.Title &&
            title.IsVisibleInTree() &&
            shell.FindChild("QuestType_" + q.Id, recursive: true, owned: false) is Label type && type.Text == q.Type &&
            type.IsVisibleInTree() &&
            shell.FindChild("QuestBlurb_" + q.Id, recursive: true, owned: false) is Label blurb && blurb.Text == q.Blurb &&
            shell.FindChild("QuestGoal_" + q.Id, recursive: true, owned: false) is Label goal && goal.Text == q.Goal &&
            shell.FindChild("QuestStatus_" + q.Id, recursive: true, owned: false) is Label line &&
            (line.Text == QuestsPanel.StatusUnconfirmed || line.Text == QuestsPanel.StatusPreview) &&
            shell.FindChild("QuestIcon_" + q.Id, recursive: true, owned: false) is QuestIcon icon && icon.IsVisibleInTree() &&
            icon.Kind == q.Kind);

    /// <summary>
    /// Events confirms the account through read-only GET /me; the event cards keep their fixed text and only their
    /// status lines move from "unconfirmed" to "preview" once a reply is confirmed.
    /// </summary>
    private async Task Events(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long character = shell.Character.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        long guild = shell.Guild.ConfirmedAtMs;
        long quests = shell.Quests.ConfirmedAtMs;
        long settings = shell.Settings.ConfirmedAtMs;
        long map = shell.Map.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navevents");
        await Frames();
        var line = (Label)shell.FindChild("EventsConfirmed", recursive: true, owned: false);
        var account = (Label)shell.FindChild("EventsSummary", recursive: true, owned: false);
        var feedback = (Control)shell.FindChild("EventsReadFeedback", recursive: true, owned: false);
        var grid = (GridContainer)shell.FindChild("EventsGrid", recursive: true, owned: false);
        var cards = grid.GetChildren().ToArray();
        bool CardsUnchanged() => NoticeCardsShown(shell) && grid.GetChildren().SequenceEqual(cards);
        bool StatusLines(string text) => EventsPanel.Notices.All(n =>
            shell.FindChild("NoticeStatus_" + n.Id, recursive: true, owned: false) is Label { Text: var t } && t == text);
        Expect(_app.Backdrop.Scene == BackdropScene.Hold && !shell.Events.HasView && !shell.Busy &&
            _app.Api.RequestsStarted == requests && line.Text == "Awaiting server confirmation" && CardsUnchanged() &&
            StatusLines(EventsPanel.StatusUnconfirmed) &&
            shell.FindChild("EventsRefresh", recursive: true, owned: false) is Button { Text: "Refresh events" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Text: "Refresh events" },
            "Events opens the event board and sends no request");

        Click(shell, "EventsRefresh");
        Expect(shell.EventsRefreshing && !shell.Events.HasView && _app.Api.RequestsStarted == requests + 1 &&
            line.Text == "Awaiting server confirmation" && CardsUnchanged() && StatusLines(EventsPanel.StatusUnconfirmed) &&
            shell.FindChild("EventsRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refreshing…" } &&
            shell.FindChild("EventsReadStatus", recursive: true, owned: false) is Label { Text: "Checking your account…" } waiting &&
            waiting.IsVisibleInTree() &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh events" },
            "both Events refresh controls wait for the server reply");
        await WaitForIdle(shell);
        Expect(shell.LastEventsRead is { IsOk: true, ServerDateMs: > 0 } reply && shell.Events.HasView &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && shell.Events.AccountName == _app.Session.Name &&
            line.Text == $"Last confirmed at {ShellTheme.Clock(reply.ServerDateMs)}" &&
            account.Text == $"Signed in as {shell.Events.AccountName}" && !feedback.IsVisibleInTree() &&
            CardsUnchanged() && StatusLines(EventsPanel.StatusPreview),
            "the same-account reply updates the event log and card status lines and keeps the event text");

        long confirmed = shell.Events.ConfirmedAtMs;
        string confirmedLine = line.Text;
        string confirmedAccount = account.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshEvents();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Events.ConfirmedAtMs == confirmed &&
            line.Text == confirmedLine && account.Text == confirmedAccount && CardsUnchanged() && StatusLines(EventsPanel.StatusPreview) &&
            shell.FindChild("EventsReadStatus", recursive: true, owned: false) is Label status && status.IsVisibleInTree() &&
            status.Text.StartsWith("Refresh unavailable. ") &&
            status.Text.Contains("last confirmed account and time"), "outage preserves the Events check and explains why");
        var startingStyle = _app.Mode;
        foreach (var (mode, style) in new[] { (ShellMode.Day, "day"), (ShellMode.Night, "night") })
        {
            _app.ApplyMode(mode);
            await Shot($"events_unavailable_{style}");
            ExpectReadable(shell, "EventsReadFeedback", $"Events outage feedback ({style})", inset: 6f);
        }
        _app.ApplyMode(startingStyle);
        // HTTP Date has second precision. Ensure the retry can show a distinct server time.
        await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout);
        requests = _app.Api.RequestsStarted;
        Click(shell, "Refresh");
        Expect(shell.EventsRefreshing && shell.Events.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(EventsPanel.StatusPreview) &&
            _app.Api.RequestsStarted == requests + 1,
            "footer sends one read and keeps the confirmed Events check and cards while waiting");
        _app.ApplyMode(startingStyle == ShellMode.Day ? ShellMode.Night : ShellMode.Day);
        Expect(shell.EventsRefreshing && shell.Events.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(EventsPanel.StatusPreview) &&
            _app.Api.RequestsStarted == requests + 1,
            "changing style during the Events retry sends no request and keeps the last confirmation");
        await WaitForIdle(shell);
        _app.ApplyMode(startingStyle);
        Expect(shell.LastEventsRead is { IsOk: true } retry && shell.Events.ConfirmedAtMs > confirmed &&
            shell.Events.ConfirmedAtMs == retry.ServerDateMs && line.Text == $"Last confirmed at {ShellTheme.Clock(retry.ServerDateMs)}" &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(EventsPanel.StatusPreview) && !feedback.IsVisibleInTree(),
            "a confirmed footer retry advances the server time and clears the outage while reusing the event cards");
        string latestLine = line.Text;
        int afterRefresh = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navevents");
        Expect(line.Text == latestLine && CardsUnchanged() && _app.Api.RequestsStarted == afterRefresh &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: "" },
            "reopening Events clears an unrelated footer message and keeps its confirmation");
        Expect(shell.View.ConfirmedAtMs == research && shell.Character.ConfirmedAtMs == character && shell.Combat.ConfirmedAtMs == combat &&
            shell.Skills.ConfirmedAtMs == skills && shell.Guild.ConfirmedAtMs == guild && shell.Quests.ConfirmedAtMs == quests &&
            shell.Settings.ConfirmedAtMs == settings && shell.Map.ConfirmedAtMs == map && shell.Ledger.Revision == ledger,
            "Events reads leave stores, research, Character, Combat, Skills, Guild, Quests, Map and Settings checks and the ledger alone");

        var gate = new EventsView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200, string name = "Shell Check") =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = name }, "") { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView && gate.AccountName == "",
            "Events ignores other accounts, undated and refused replies");
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check" &&
            !gate.Apply(Reply("someone-else", now + 1000), me) && !gate.Apply(Reply(me, now + 2000, name: " "), me) &&
            gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check",
            "a complete account reply confirms Events and invalid identity or blank name preserves it");
        Click(shell, "Navhome");
    }

    /// <summary>
    /// Map confirms the account through read-only GET /me; the location cards keep their fixed text and only their
    /// status lines move from "unconfirmed" to "preview" once a reply is confirmed.
    /// </summary>
    private async Task Map(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long character = shell.Character.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        long guild = shell.Guild.ConfirmedAtMs;
        long quests = shell.Quests.ConfirmedAtMs;
        long events = shell.Events.ConfirmedAtMs;
        long settings = shell.Settings.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navmap");
        await Frames();
        var line = (Label)shell.FindChild("MapConfirmed", recursive: true, owned: false);
        var account = (Label)shell.FindChild("MapSummary", recursive: true, owned: false);
        var feedback = (Control)shell.FindChild("MapReadFeedback", recursive: true, owned: false);
        var grid = (GridContainer)shell.FindChild("MapGrid", recursive: true, owned: false);
        var cards = grid.GetChildren().ToArray();
        bool CardsUnchanged() => RegionCardsShown(shell) && grid.GetChildren().SequenceEqual(cards);
        bool StatusLines(string text) => MapPanel.Regions.All(r =>
            shell.FindChild("RegionStatus_" + r.Id, recursive: true, owned: false) is Label { Text: var t } && t == text);
        Expect(_app.Backdrop.Scene == BackdropScene.Skills && !shell.Map.HasView && !shell.Busy &&
            _app.Api.RequestsStarted == requests && line.Text == "Account awaiting confirmation" && CardsUnchanged() &&
            StatusLines(MapPanel.StatusUnconfirmed) &&
            shell.FindChild("MapRefresh", recursive: true, owned: false) is Button { Text: "Refresh map" } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Text: "Refresh map" },
            "Map opens the realm atlas and sends no request");
        Expect(shell.FindChild("BottomBar", recursive: true, owned: false) is Control bar &&
            bar.GetGlobalRect().End.Y <= GetViewport().GetVisibleRect().Size.Y + 0.5f &&
            shell.FindChild("Navsettings", recursive: true, owned: false) is Control last &&
            last.GetGlobalRect().End.Y <= bar.GetGlobalRect().Position.Y + 0.5f,
            "all thirteen sidebar entries and the footer bar fit in the window");

        Click(shell, "MapRefresh");
        Expect(shell.MapRefreshing && !shell.Map.HasView && _app.Api.RequestsStarted == requests + 1 &&
            line.Text == "Account awaiting confirmation" && CardsUnchanged() && StatusLines(MapPanel.StatusUnconfirmed) &&
            shell.FindChild("MapRefresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refreshing…" } &&
            shell.FindChild("MapReadStatus", recursive: true, owned: false) is Label { Text: "Checking your account…" } waiting &&
            waiting.IsVisibleInTree() &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Refresh map" },
            "both Map refresh controls wait for the server reply");
        await WaitForIdle(shell);
        Expect(shell.LastMapRead is { IsOk: true, ServerDateMs: > 0 } reply && shell.Map.HasView &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && shell.Map.AccountName == _app.Session.Name &&
            line.Text == $"Account confirmed at {ShellTheme.Clock(reply.ServerDateMs)}" &&
            account.Text == $"Signed in as {shell.Map.AccountName}" && !feedback.IsVisibleInTree() &&
            CardsUnchanged() && StatusLines(MapPanel.StatusPreview),
            "the same-account reply updates the survey log and card status lines and keeps the location text");

        long confirmed = shell.Map.ConfirmedAtMs;
        string confirmedLine = line.Text;
        string confirmedAccount = account.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshMap();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Map.ConfirmedAtMs == confirmed &&
            line.Text == confirmedLine && account.Text == confirmedAccount && CardsUnchanged() && StatusLines(MapPanel.StatusPreview) &&
            shell.FindChild("MapReadStatus", recursive: true, owned: false) is Label status && status.IsVisibleInTree() &&
            status.Text.StartsWith("Refresh unavailable. ") &&
            status.Text.Contains("last confirmed account and time"), "outage preserves the Map check and explains why");
        var startingStyle = _app.Mode;
        foreach (var (mode, style) in new[] { (ShellMode.Day, "day"), (ShellMode.Night, "night") })
        {
            _app.ApplyMode(mode);
            await Shot($"map_unavailable_{style}");
            ExpectReadable(shell, "MapReadFeedback", $"Map outage feedback ({style})", inset: 6f);
        }
        _app.ApplyMode(startingStyle);
        // HTTP Date has second precision. Ensure the retry can show a distinct server time.
        await ToSignal(GetTree().CreateTimer(1.1), SceneTreeTimer.SignalName.Timeout);
        requests = _app.Api.RequestsStarted;
        Click(shell, "Refresh");
        Expect(shell.MapRefreshing && shell.Map.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(MapPanel.StatusPreview) &&
            _app.Api.RequestsStarted == requests + 1,
            "footer sends one read and keeps the confirmed Map check and cards while waiting");
        _app.ApplyMode(startingStyle == ShellMode.Day ? ShellMode.Night : ShellMode.Day);
        Expect(shell.MapRefreshing && shell.Map.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(MapPanel.StatusPreview) &&
            _app.Api.RequestsStarted == requests + 1,
            "changing style during the Map retry sends no request and keeps the last confirmation");
        Click(shell, "Navhome");
        await WaitForIdle(shell);
        _app.ApplyMode(startingStyle);
        Expect(shell.Current is HomePanel && shell.View.ConfirmedAtMs == research && _app.Api.RequestsStarted == requests + 1,
            "the Map reply completes while Home is open without changing the Home snapshot or sending another read");
        Click(shell, "Navmap");
        Expect(shell.LastMapRead is { IsOk: true } retry && shell.Map.ConfirmedAtMs > confirmed &&
            shell.Map.ConfirmedAtMs == retry.ServerDateMs && line.Text == $"Account confirmed at {ShellTheme.Clock(retry.ServerDateMs)}" &&
            account.Text == confirmedAccount && CardsUnchanged() && StatusLines(MapPanel.StatusPreview) && !feedback.IsVisibleInTree(),
            "a confirmed footer retry advances the server time and clears the outage while reusing the location cards");
        string latestLine = line.Text;
        int afterRefresh = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navmap");
        Expect(line.Text == latestLine && CardsUnchanged() && _app.Api.RequestsStarted == afterRefresh &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: "" },
            "reopening Map clears an unrelated footer message and keeps its confirmation");

        // Board presence: its own read-only GET /board (login token). Refresh map never sends it, and the board read
        // never moves the Map account check, the location cards or any other panel's view.
        var presence = (Label)shell.FindChild("BoardPresence", recursive: true, owned: false);
        var boardCheck = (Button)shell.FindChild("BoardCheck", recursive: true, owned: false);
        Control HomeLink() => shell.Panel("home").FindChild("ServerLink", recursive: true, owned: false) as Control;
        Expect(!shell.Board.HasView && shell.LastBoardRead == null && presence.Text == "Board presence: not checked yet" &&
            boardCheck is { Disabled: false, Text: "Check board" } &&
            HomeLink()?.TooltipText.Contains("Board presence: not checked yet", StringComparison.Ordinal) == true &&
            shell.FindChild("BoardCount", recursive: true, owned: false) is Label { Text: "Board count: not checked yet" } &&
            HomeLink()?.TooltipText.Contains("Board count: not checked yet", StringComparison.Ordinal) == true,
            "Refresh map leaves Board presence and the board count unchecked and sends no board read");
        long mapConfirmed = shell.Map.ConfirmedAtMs;
        requests = _app.Api.RequestsStarted;
        Click(shell, "BoardCheck");
        Expect(shell.BoardRefreshing && !shell.Board.HasView && _app.Api.RequestsStarted == requests + 1 &&
            presence.Text == "Board presence: not checked yet" && boardCheck is { Disabled: true, Text: "Checking…" } &&
            shell.FindChild("BoardCount", recursive: true, owned: false) is Label { Text: "Board count: not checked yet" } &&
            shell.FindChild("MapRefresh", recursive: true, owned: false) is Button { Disabled: true },
            "Check board sends one read and keeps the indicator until the server replies");
        await WaitForIdle(shell);
        Expect(shell.LastBoardRead is { IsOk: true, ServerDateMs: > 0 } boardReply && shell.Board.HasView && shell.Board.Known &&
            shell.Board.ConfirmedAtMs == boardReply.ServerDateMs && _app.Api.RequestsStarted == requests + 1 &&
            presence.Text == "Board presence: " + shell.Board.PresenceLine && presence.Text != "Board presence: not checked yet" &&
            HomeLink()?.TooltipText.Contains("Board presence: " + shell.Board.PresenceLine, StringComparison.Ordinal) == true &&
            shell.FindChild("BoardCount", recursive: true, owned: false) is Label boardCount &&
            boardCount.Visible && boardCount.Text == "Board count: " + shell.Board.CountLine &&
            boardCount.Text != "Board count: not checked yet" &&
            HomeLink()?.TooltipText.Contains("Board count: " + shell.Board.CountLine, StringComparison.Ordinal) == true &&
            shell.Map.ConfirmedAtMs == mapConfirmed && line.Text == latestLine && CardsUnchanged() && StatusLines(MapPanel.StatusPreview),
            "a confirmed GET /board reply moves Board presence (Map and Home tooltip) and leaves the Map check alone");
        long boardConfirmed = shell.Board.ConfirmedAtMs;
        string boardLine = presence.Text;
        string countLine = ((Label)shell.FindChild("BoardCount", recursive: true, owned: false)).Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var boardDown = await shell.RefreshBoard();
        _app.Api.SetBase(_url);
        Expect(boardDown?.Outcome == ApiOutcome.Unavailable && shell.Board.ConfirmedAtMs == boardConfirmed &&
            presence.Text == boardLine && shell.FindChild("BoardCount", recursive: true, owned: false) is Label { Text: var keptCount } &&
            keptCount == countLine && shell.Map.ConfirmedAtMs == mapConfirmed && line.Text == latestLine && CardsUnchanged() &&
            shell.FindChild("BoardPresenceInset", recursive: true, owned: false) is Control { TooltipText: var boardTip } &&
            boardTip.Contains("Showing the last confirmed board presence", StringComparison.Ordinal),
            "an outage keeps the last confirmed Board presence and says why");

        var bg = new BoardView();
        string bme = _app.Session.AccountId;
        long bnow = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        JsonObject Row(string id, long prestige) => new() { ["id"] = id, ["name"] = id, ["prestige"] = prestige };
        ApiResult Board(long at, JsonObject body, ApiOutcome outcome = ApiOutcome.Ok, int http = 200) =>
            new(outcome, http, body, "") { ServerDateMs = at };
        JsonObject Rows(params JsonNode[] rows) => new() { ["board"] = new JsonArray(rows) };
        Expect(bg.PresenceLine == "not checked yet" && bg.CountLine == "not checked yet" && !bg.Apply(Board(0, Rows(Row(bme, 3))), bme) &&
            !bg.Apply(Board(bnow, null, ApiOutcome.Unavailable, 0), bme) && !bg.Apply(Board(bnow, null, ApiOutcome.Refused, 403), bme) &&
            !bg.HasView, "undated, unavailable and refused board replies never move Board presence");
        Expect(bg.Apply(Board(bnow, new JsonObject { ["ok"] = true }), bme) && bg.HasView && !bg.Known &&
            bg.PresenceLine == BoardView.NotAvailable && bg.CountLine == BoardView.NotAvailable, "a reply with no board data shows Not available from the server yet");
        Expect(bg.Apply(Board(bnow + 1, Rows(Row("a", 9), Row(bme, 7), Row("c", 1))), bme) && bg.OnBoard &&
            bg.PresenceLine == "Rank 2 of 3 on the board · 7 prestige" && bg.CountLine == "3 realms on the board", "a listed account shows its rank and prestige");
        Expect(bg.Apply(Board(bnow + 2, Rows(Row("a", 9))), bme) && bg.Known && !bg.OnBoard &&
            bg.PresenceLine == "Not on the board yet · 1 realm listed" && bg.CountLine == "1 realm on the board", "an unlisted account shows the board size");
        Expect(bg.Apply(Board(bnow + 5, Rows()), bme) && bg.Known && !bg.OnBoard &&
            bg.PresenceLine == "Not on the board yet · no realms listed yet" && bg.CountLine == BoardView.NoRealms, "an empty board says no realms on the board yet");
        Expect(bg.Apply(Board(bnow + 3, Rows(Row(bme, 1), new JsonObject { ["name"] = "no id" })), bme) &&
            bg.PresenceLine == BoardView.NotAvailable && bg.CountLine == BoardView.NotAvailable &&
            bg.Apply(Board(bnow + 4, null, ApiOutcome.Refused, 404), bme) &&
            bg.PresenceLine == BoardView.NotAvailable && bg.CountLine == BoardView.NotAvailable,
            "an unreadable board or a server without /board falls back to not available yet");

        // Shared hold presence: its own read-only GET /hold/presence (login token). Check board never sends it, and
        // the line moves (Map and Home tooltip) only after a dated server reply.
        var hold = (Label)shell.FindChild("HoldPresence", recursive: true, owned: false);
        var holdCheck = (Button)shell.FindChild("HoldCheck", recursive: true, owned: false);
        Expect(_app.Session.HasToken && !shell.HoldPresence.HasView && shell.LastHoldPresenceRead == null &&
            hold is { Text: HoldPresenceView.NotChecked } && hold.IsVisibleInTree() &&
            shell.FindChild("BoardPresenceInset", recursive: true, owned: false) is Control holdInset && holdInset.IsAncestorOf(hold) &&
            holdCheck is { Disabled: false, Text: "Who's here" } && holdCheck.IsVisibleInTree() &&
            HomeLink()?.TooltipText.Contains(HoldPresenceView.NotChecked, StringComparison.Ordinal) == true,
            "signed in: the shared hold presence line shows under the board count (Map and Home tooltip) and sends no read on its own");
        long boardBefore = shell.Board.ConfirmedAtMs;
        requests = _app.Api.RequestsStarted;
        Click(shell, "HoldCheck");
        Expect(shell.HoldPresenceRefreshing && _app.Api.RequestsStarted == requests + 1 && hold.Text == HoldPresenceView.NotChecked &&
            holdCheck is { Disabled: true, Text: "Checking…" },
            "Who's here sends one read and keeps the line until the server replies");
        await WaitForIdle(shell);
        Expect(shell.LastHoldPresenceRead is { IsOk: true, ServerDateMs: > 0 } holdReply && shell.HoldPresence.Known &&
            shell.HoldPresence.ConfirmedAtMs == holdReply.ServerDateMs && shell.HoldPresence.Others >= 0 &&
            _app.Api.RequestsStarted == requests + 1 && hold.Text == shell.HoldPresenceLine &&
            hold.Text.StartsWith(HoldPresenceView.Prefix, StringComparison.Ordinal) && hold.Text != HoldPresenceView.NotChecked &&
            (shell.HoldPresence.Others == 0 ? hold.Text == HoldPresenceView.Alone : hold.Text.EndsWith(" here", StringComparison.Ordinal)) &&
            HomeLink()?.TooltipText.Contains(hold.Text, StringComparison.Ordinal) == true &&
            shell.Board.ConfirmedAtMs == boardBefore && presence.Text == boardLine,
            $"a confirmed GET /hold/presence reply moves the shared hold presence line ({hold.Text}) and leaves Board presence alone");
        string holdLine = hold.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var holdDown = await shell.RefreshHoldPresence();
        _app.Api.SetBase(_url);
        Expect(holdDown?.Outcome == ApiOutcome.Unavailable && hold.Text == holdLine &&
            shell.FindChild("BoardPresenceInset", recursive: true, owned: false) is Control { TooltipText: var holdTip } &&
            holdTip.Contains("Showing the last confirmed hold presence", StringComparison.Ordinal),
            "an outage keeps the last confirmed shared hold presence and says why");

        var hg = new HoldPresenceView();
        ApiResult Hold(long at, JsonObject body, ApiOutcome outcome = ApiOutcome.Ok, int http = 200) =>
            new(outcome, http, body, "") { ServerDateMs = at };
        JsonObject Others(long n) => new() { ["others"] = n, ["windowSeconds"] = 60L };
        Expect(hg.Line(false) == HoldPresenceView.SignedOut && hg.Line(true) == HoldPresenceView.NotChecked &&
            !hg.Apply(Hold(0, Others(2))) && !hg.Apply(Hold(bnow, null, ApiOutcome.Unavailable, 0)) &&
            !hg.Apply(Hold(bnow, null, ApiOutcome.Refused, 403)) && !hg.HasView,
            "signed out shows the sign-in prompt; undated, unavailable and refused replies never move hold presence");
        Expect(hg.Apply(Hold(bnow, Others(0))) && hg.Line(true) == "Hold presence: You are alone" &&
            hg.Apply(Hold(bnow + 1, Others(1))) && hg.Line(true) == "Hold presence: 1 other player here" &&
            hg.Apply(Hold(bnow + 2, Others(3))) && hg.Line(true) == "Hold presence: 3 other players here" && hg.WindowSeconds == 60 &&
            hg.Line(false) == HoldPresenceView.SignedOut,
            "hold presence reads alone, one other player and several, and still prompts sign-in without a token");
        Expect(hg.Apply(Hold(bnow + 3, new JsonObject { ["ok"] = true })) && hg.Line(true) == HoldPresenceView.NotAvailable &&
            hg.Apply(Hold(bnow + 4, Others(-1))) && hg.Line(true) == HoldPresenceView.NotAvailable &&
            hg.Apply(Hold(bnow + 5, null, ApiOutcome.Refused, 404)) && hg.Line(true) == HoldPresenceView.NotAvailable,
            "an unreadable count or a server without /hold/presence falls back to not available yet");
        Expect(shell.View.ConfirmedAtMs == research && shell.Character.ConfirmedAtMs == character && shell.Combat.ConfirmedAtMs == combat &&
            shell.Skills.ConfirmedAtMs == skills && shell.Guild.ConfirmedAtMs == guild && shell.Quests.ConfirmedAtMs == quests &&
            shell.Events.ConfirmedAtMs == events && shell.Settings.ConfirmedAtMs == settings && shell.Ledger.Revision == ledger,
            "Map reads leave stores, research, Character, Combat, Skills, Guild, Quests, Events and Settings checks and the ledger alone");

        var gate = new MapView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200, string name = "Shell Check") =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = name }, "") { ServerDateMs = at };
        Expect(!gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView && gate.AccountName == "",
            "Map ignores other accounts, undated and refused replies");
        Expect(gate.Apply(Reply(me, now), me) && gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check" &&
            !gate.Apply(Reply("someone-else", now + 1000), me) && !gate.Apply(Reply(me, now + 2000, name: " "), me) &&
            gate.ConfirmedAtMs == now && gate.AccountName == "Shell Check",
            "a complete account reply confirms Map and invalid identity or blank name preserves it");
        Click(shell, "Navhome");
    }

    /// <summary>Every location card shows its fixed title, type chip, description and finds line, a status line and its
    /// living icon, whatever the server confirmed; the six icons are all different.</summary>
    private static bool RegionCardsShown(AppShell shell) =>
        shell.FindChild("MapGrid", recursive: true, owned: false) is GridContainer { Columns: MapPanel.Columns } grid &&
        grid.GetChildCount() == MapPanel.Regions.Length &&
        MapPanel.Regions.Select(r => r.Icon).Distinct().Count() == MapPanel.Regions.Length && MapPanel.Regions.All(r =>
            shell.FindChild("RegionTitle_" + r.Id, recursive: true, owned: false) is Label title && title.Text == r.Title &&
            title.IsVisibleInTree() &&
            shell.FindChild("RegionType_" + r.Id, recursive: true, owned: false) is Label type && type.Text == r.Type &&
            type.IsVisibleInTree() &&
            shell.FindChild("RegionBlurb_" + r.Id, recursive: true, owned: false) is Label blurb && blurb.Text == r.Blurb &&
            shell.FindChild("RegionFinds_" + r.Id, recursive: true, owned: false) is Label finds && finds.Text == r.Finds &&
            finds.GetParent().GetChild(0) is Label { Text: "Location features" } &&
            shell.FindChild("RegionStatus_" + r.Id, recursive: true, owned: false) is Label line &&
            (line.Text == MapPanel.StatusUnconfirmed || line.Text == MapPanel.StatusPreview) &&
            shell.FindChild("RegionIcon_" + r.Id, recursive: true, owned: false) is RegionIcon icon && icon.IsVisibleInTree() &&
            icon.Kind == r.Icon);

    /// <summary>Every event card shows its fixed title, type chip, description and time line, a status line and its
    /// living omen, whatever the server confirmed; the six omens are all different.</summary>
    private static bool NoticeCardsShown(AppShell shell) =>
        shell.FindChild("EventsGrid", recursive: true, owned: false) is GridContainer { Columns: EventsPanel.Columns } grid &&
        grid.GetChildCount() == EventsPanel.Notices.Length &&
        EventsPanel.Notices.Select(n => n.Omen).Distinct().Count() == EventsPanel.Notices.Length && EventsPanel.Notices.All(n =>
            shell.FindChild("NoticeTitle_" + n.Id, recursive: true, owned: false) is Label title && title.Text == n.Title &&
            title.IsVisibleInTree() &&
            shell.FindChild("NoticeType_" + n.Id, recursive: true, owned: false) is Label type && type.Text == n.Type &&
            type.IsVisibleInTree() &&
            shell.FindChild("NoticeBlurb_" + n.Id, recursive: true, owned: false) is Label blurb && blurb.Text == n.Blurb &&
            shell.FindChild("NoticeWhen_" + n.Id, recursive: true, owned: false) is Label when && when.Text == n.When &&
            shell.FindChild("NoticeStatus_" + n.Id, recursive: true, owned: false) is Label line &&
            (line.Text == EventsPanel.StatusUnconfirmed || line.Text == EventsPanel.StatusPreview) &&
            shell.FindChild("EventOmen_" + n.Id, recursive: true, owned: false) is EventOmen omen && omen.IsVisibleInTree() &&
            omen.Kind == n.Omen);

    /// <summary>
    /// Settings' Discord row and Server card: the guest is told how to use Discord; Local / Live / Custom only preview a
    /// switch (nothing sent, nothing saved, still signed in); a bad custom address is caught; Cancel goes back; the card
    /// and its switch row read well in both styles.
    /// </summary>
    private async Task ServerCard(AppShell shell)
    {
        int requests = _app.Api.RequestsStarted;
        var panel = (SettingsPanel)shell.Current;
        var discord = (Label)shell.FindChild("SettingsDiscord", recursive: true, owned: false);
        Expect(_app.Session.Kind == "guest" && discord.Text == SettingsPanel.DiscordStatus("guest") &&
            discord.Text.Contains("Sign in with Discord", StringComparison.Ordinal) &&
            SettingsPanel.DiscordStatus("discord") == "Signed in with Discord",
            "the Discord row tells a guest how to use Discord (and says Signed in with Discord for a Discord account)");
        var card = (Control)shell.FindChild("SettingsServerCard", recursive: true, owned: false);
        var now = (Label)shell.FindChild("SettingsServerNow", recursive: true, owned: false);
        var switchRow = (Control)shell.FindChild("SettingsServerSwitchRow", recursive: true, owned: false);
        var switchButton = (Button)shell.FindChild("SettingsServerSwitch", recursive: true, owned: false);
        var note = (Label)shell.FindChild("SettingsServerSwitchNote", recursive: true, owned: false);
        Expect(now.Text == "Connected to Local" && panel.PendingKind == null && !switchRow.Visible &&
            shell.FindChild("SettingsServerLocal", recursive: true, owned: false) is Button { ButtonPressed: true } &&
            shell.FindChild("SettingsServerLive", recursive: true, owned: false) is Button { ButtonPressed: false } &&
            shell.FindChild("SettingsServerCustomRow", recursive: true, owned: false) is Control { Visible: false },
            "the Server card names the current server and marks Local");
        var scroll = (ScrollContainer)shell.FindChild("SettingsScroll", recursive: true, owned: false);

        Click(shell, "SettingsServerLive");
        await Frames();
        Expect(panel.PendingKind == "Live" && panel.PendingUrl == ShellServer.LiveUrl && switchRow.Visible && !switchButton.Disabled &&
            note.Text.Contains("the live server", StringComparison.Ordinal) && note.Text.Contains("signs you out", StringComparison.Ordinal) &&
            _app.Session.HasToken && _app.Session.BaseUrl == _url && ShellSession.Load(_app.Session.FilePath).BaseUrl == _url &&
            _app.Api.RequestsStarted == requests && _app.Screen == shell,
            "picking Live previews the switch and warns it signs out; nothing is sent or saved yet");
        foreach (var mode in new[] { ShellMode.Day, ShellMode.Night })
        {
            _app.ApplyMode(mode);
            scroll.EnsureControlVisible(card);
            await Frames();
            string style = mode == ShellMode.Day ? "day" : "night";
            await Shot($"settings_server_{style}");
            ExpectReadable(shell, "SettingsServerCard", $"Settings server card ({style})");
            ExpectReadable(shell, "SettingsServerSwitchRow", $"Settings server switch row ({style})", inset: 5f);
        }
        _app.ApplyMode(ShellMode.Day);
        Click(shell, "SettingsServerCancel");
        await Frames();
        Expect(panel.PendingKind == null && !switchRow.Visible &&
            shell.FindChild("SettingsServerLocal", recursive: true, owned: false) is Button { ButtonPressed: true },
            "Cancel goes back to the current server");

        Click(shell, "SettingsServerCustom");
        var customUrl = (LineEdit)shell.FindChild("SettingsServerCustomUrl", recursive: true, owned: false);
        customUrl.Text = "ftp://nope";
        customUrl.EmitSignal(LineEdit.SignalName.TextChanged, customUrl.Text);
        await Frames();
        Expect(customUrl.IsVisibleInTree() && switchButton.Disabled &&
            shell.FindChild("SettingsServerError", recursive: true, owned: false) is Label { Visible: true } error &&
            error.Text == ShellErrors.BadAddress &&
            note.Text.Contains("Fix the server address", StringComparison.Ordinal) &&
            _app.Api.RequestsStarted == requests,
            "a bad custom address in Settings is caught, explains how to enable Switch, and keeps Switch disabled");
        foreach (var mode in new[] { ShellMode.Day, ShellMode.Night })
        {
            _app.ApplyMode(mode);
            scroll.EnsureControlVisible(card);
            await Frames();
            string style = mode == ShellMode.Day ? "day" : "night";
            await Shot($"settings_server_error_{style}");
            ExpectReadable(shell, "SettingsServerCard", $"Settings server card with error ({style})");
            ExpectReadable(shell, "SettingsServerErrorBox", $"Settings server error box ({style})", inset: 4f);
            ExpectReadable(shell, "SettingsServerSwitchRow", $"Settings server switch row with error ({style})", inset: 5f);
        }
        _app.ApplyMode(ShellMode.Day);
        Click(shell, "SettingsServerCancel");
        scroll.ScrollVertical = 0;
        await Frames();
    }

    /// <summary>Settings' "Switch and sign in": signs out here, saves the new address and opens sign-in on it, sending
    /// nothing. Then puts the check's own server back.</summary>
    /// <summary>
    /// A sign-in the server ended, against a disposable loopback socket (a real token cannot be aged 30 days here): a
    /// saved token the server calls expired on startup, a token that expires or is ended elsewhere while the menu is open
    /// (the menu's own first read gets the 401), and a Sign out the server does not confirm. Each clears the session on
    /// disk and returns to sign-in with its own message. The real server's expiry, logout and renew are covered by
    /// server/session.test.mjs; the real logout is checked above.
    /// </summary>
    private async Task EndedSessions()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        var stop = new System.Threading.CancellationTokenSource();
        string reply = "";
        int served = 0;
        var loop = Task.Run(async () =>
        {
            while (!stop.IsCancellationRequested)
            {
                System.Net.Sockets.TcpClient tcp;
                try { tcp = await listener.AcceptTcpClientAsync(stop.Token).ConfigureAwait(false); }
                catch { break; }
                using (tcp)
                {
                    try
                    {
                        using var stream = tcp.GetStream();
                        var buf = new byte[8192];
                        var sb = new System.Text.StringBuilder();
                        while (!sb.ToString().Contains("\r\n\r\n", StringComparison.Ordinal))
                        {
                            int n = await stream.ReadAsync(buf, 0, buf.Length).ConfigureAwait(false);
                            if (n <= 0) break;
                            sb.Append(System.Text.Encoding.ASCII.GetString(buf, 0, n));
                        }
                        var bytes = System.Text.Encoding.UTF8.GetBytes(reply);
                        await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                        System.Threading.Interlocked.Increment(ref served);
                    }
                    catch { /* the client gave up: next connection */ }
                }
            }
        });
        static string Reply(string statusLine, string body) =>
            $"HTTP/1.1 {statusLine}\r\nContent-Type: application/json\r\nContent-Length: {System.Text.Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";
        string expired = Reply("401 Unauthorized", "{\"error\":\"Your sign-in has expired. Sign in again to continue.\",\"reason\":\"expired\"}");
        string ended = Reply("401 Unauthorized", "{\"error\":\"unauthorized\",\"reason\":\"unknown\"}");
        string fake = $"http://127.0.0.1:{((System.Net.IPEndPoint)listener.LocalEndpoint).Port}";
        var account = new JsonObject { ["id"] = "guest_ended", ["name"] = "Ended", ["kind"] = "guest" };
        try
        {
            _app.ChooseServer(fake, "saved sign-in");

            // Saved token, expired on the server, at startup.
            reply = expired;
            _app.Session.Token = "expired-saved-token";
            _app.Session.AccountId = "guest_ended";
            _app.Session.Save();
            await _app.Resume();
            var onDisk = ShellSession.Load(_app.Session.FilePath);
            Expect(_app.Screen is LoginScreen startLogin && !_app.Session.HasToken && !onDisk.HasToken && onDisk.AccountId == "" &&
                startLogin.ErrorTitle == "Please sign in again" &&
                startLogin.ErrorBody.Contains("has expired", StringComparison.Ordinal) &&
                startLogin.ErrorBody.Contains(ShellErrors.SessionLifetime, StringComparison.Ordinal),
                "a saved token the server calls expired is cleared on startup, with 'Please sign in again' and the 30-day rule");

            // A token that expires, or is ended elsewhere, while the menu is open: the menu's own first read gets the 401.
            foreach (var (body, words, what) in new[]
            {
                (expired, "has expired", "expired"),
                (ended, "signed in again on another device", "ended elsewhere (signed out, or a newer sign-in)"),
            })
            {
                reply = body;
                int before = served;
                _app.SignedIn("in-use-token", new ApiResult(ApiOutcome.Ok, 200, (JsonObject)account.DeepClone(), "")
                    { ServerDateMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }, "guest", "GET /me");
                for (int i = 0; i < 600 && _app.Screen is AppShell; i++) await Frames(1);
                var saved = ShellSession.Load(_app.Session.FilePath);
                Expect(served > before && _app.Screen is LoginScreen inUse && !_app.Session.HasToken && !saved.HasToken &&
                    _app.Api.Token == "" && inUse.ErrorTitle == "Please sign in again" &&
                    inUse.ErrorBody.Contains(words, StringComparison.Ordinal),
                    $"a token {what} while the menu is open clears the session and returns to sign-in with a clear message");
            }

            // Sign out while the server cannot confirm: this device still forgets the token, and says so.
            reply = Reply("503 Service Unavailable", "{\"error\":\"down\"}");
            _app.SignedIn("unconfirmed-token", new ApiResult(ApiOutcome.Ok, 200, (JsonObject)account.DeepClone(), "")
                { ServerDateMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() }, "guest", "GET /me");
            await Frames();
            await _app.SignOutEverywhere();
            var afterOut = ShellSession.Load(_app.Session.FilePath);
            Expect(_app.Screen is LoginScreen outLogin && !_app.Session.HasToken && !afterOut.HasToken &&
                outLogin.ErrorBody == ShellErrors.LogoutNotConfirmed(fake),
                "a Sign out the server does not confirm still clears this device and says the old token may keep working");
        }
        finally
        {
            stop.Cancel();
            listener.Stop();
            try { await loop; } catch { /* stopped */ }
            stop.Dispose();
            _app.ChooseServer(_url, "saved sign-in");
            var login = _app.ShowLogin();
            if (login.FindChild("LoginServer", recursive: true, owned: false) is LineEdit field) field.Text = _url;
        }
    }

    private async Task SwitchServer()
    {
        if (_app.Screen is not LoginScreen login) { Expect(false, "sign-in is shown before the server switch check"); return; }
        // The first guest's token was ended by Sign out, so a new guest signs in for this check.
        var r = await login.SubmitGuest("Shell Check Switch");
        if (r?.IsOk != true || _app.Screen is not AppShell shell) { Expect(false, $"sign back in for the server switch ({r?.Message})"); return; }
        await WaitForIdle(shell);
        Click(shell, "SettingsGear");
        await Frames();
        Click(shell, "SettingsServerCustom");
        var customUrl = (LineEdit)shell.FindChild("SettingsServerCustomUrl", recursive: true, owned: false);
        const string other = "http://127.0.0.1:9";
        customUrl.Text = other;
        customUrl.EmitSignal(LineEdit.SignalName.TextChanged, customUrl.Text);
        await Frames();
        int requests = _app.Api.RequestsStarted;
        Click(shell, "SettingsServerSwitch");
        await Frames();
        var saved = ShellSession.Load(_app.Session.FilePath);
        Expect(_app.Screen is LoginScreen next && !_app.Session.HasToken && _app.Api.Token == "" && _app.Api.BaseUrl == other &&
            saved.ServerChosen && saved.BaseUrl == other && !saved.HasToken && _app.Api.RequestsStarted == requests &&
            next.FindChild("LoginServer", recursive: true, owned: false) is LineEdit { Text: other } &&
            next.FindChild("LoginServerHint", recursive: true, owned: false) is Label { Text: var hint } &&
            hint.Contains("chosen in Settings", StringComparison.Ordinal),
            "Switch and sign in signs out, saves the new server and opens sign-in on it without sending anything");
        _app.ChooseServer(_url, "saved sign-in");
        if (_app.Screen is LoginScreen back && back.FindChild("LoginServer", recursive: true, owned: false) is LineEdit field)
            field.Text = _url;
    }

    /// <summary>
    /// Settings shows the account summary seeded from the sign-in reply, replaces it only after a confirmed GET /me,
    /// keeps it through an outage, and asks before Log out clears anything.
    /// </summary>
    private async Task Settings(AppShell shell)
    {
        long research = shell.View.ConfirmedAtMs;
        long character = shell.Character.ConfirmedAtMs;
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        long guild = shell.Guild.ConfirmedAtMs;
        long quests = shell.Quests.ConfirmedAtMs;
        long events = shell.Events.ConfirmedAtMs;
        long map = shell.Map.ConfirmedAtMs;
        int ledger = shell.Ledger.Revision;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        await Frames();
        Click(shell, "SettingsGear");
        await Frames();
        Expect(shell.Current is SettingsPanel && shell.FindChild("Navsettings", recursive: true, owned: false) is Button { ButtonPressed: true } &&
            _app.Api.RequestsStarted == requests, "the top-bar gear opens Settings and sends nothing");
        var name = (Label)shell.FindChild("SettingsName", recursive: true, owned: false);
        var serverKind = (Label)shell.FindChild("SettingsServerKind", recursive: true, owned: false);
        var server = (Label)shell.FindChild("SettingsServer", recursive: true, owned: false);
        var line = (Label)shell.FindChild("SettingsConfirmed", recursive: true, owned: false);
        Expect(_app.Backdrop.Scene == BackdropScene.Settings && !shell.Busy && _app.Api.RequestsStarted == requests &&
            shell.Settings.HasView && shell.Settings.FromSignIn && shell.Settings.AccountName == _app.Session.Name &&
            name.Text == _app.Session.Name && serverKind.Text == "Local" && server.Text == _url &&
            line.Text.EndsWith(" · at sign-in", StringComparison.Ordinal),
            "Settings opens with the sign-in's confirmed account summary and sends no request");
        var styleLine = (Label)shell.FindChild("StyleConfirmed", recursive: true, owned: false);
        var styleRefresh = (Button)shell.FindChild("StyleRefresh", recursive: true, owned: false);
        var styleStatus = (Label)shell.FindChild("StyleReadStatus", recursive: true, owned: false);
        Expect(styleLine.Text == $"Account confirmed at {ShellTheme.Clock(shell.Settings.ConfirmedAtMs)}" &&
            styleRefresh.Text == "Check sign-in" && !styleRefresh.Disabled && !styleStatus.Visible,
            "the Style status line opens with the sign-in's confirmed check time");
        ExpectReadiness(shell, "on open");
        Expect(_app.Api.RequestsStarted == requests, "the Multiplayer readiness checklist sends no request");
        await ServerCard(shell);

        string signedInStyle = styleLine.Text;
        long signedInAt = shell.Settings.ConfirmedAtMs;
        int styleRequests = _app.Api.RequestsStarted;
        Click(shell, "StyleRefresh");
        Expect(shell.SettingsRefreshing && _app.Api.RequestsStarted == styleRequests + 1 && styleRefresh.Disabled &&
            styleLine.Text == signedInStyle && styleStatus.Visible && styleStatus.Text == "Checking sign-in…",
            "Style Refresh keeps the status line unchanged while the server reply is pending");
        var previousMode = _app.Mode;
        var otherMode = previousMode == ShellMode.Day ? ShellMode.Night : ShellMode.Day;
        Click(shell, otherMode == ShellMode.Day ? "StyleDay" : "StyleNight");
        Expect(_app.Mode == otherMode && StyleSelected(shell, otherMode) &&
            ShellSession.Load(_app.Session.FilePath).Night == (otherMode == ShellMode.Night) &&
            shell.SettingsRefreshing && _app.Api.RequestsStarted == styleRequests + 1 &&
            shell.Settings.ConfirmedAtMs == signedInAt && styleLine.Text == signedInStyle,
            "a style choice saves locally during a refresh without changing the confirmation or starting another request");
        Click(shell, previousMode == ShellMode.Day ? "StyleDay" : "StyleNight");
        Node styleCur = shell.FindChild("StyleDay", recursive: true, owned: false);
        while (styleCur != null && styleCur is not SettingsPanel) styleCur = styleCur.GetParent();
        var settingsPanel = styleCur as SettingsPanel;
        var styleNote = shell.FindChild("StyleCurrentNote", recursive: true, owned: false) as Label;
        settingsPanel?.SetStyleNoteForCheck(null);
        _app.ApplyMode(otherMode);
        Expect(settingsPanel != null &&
            shell.FindChild("StyleDay", recursive: true, owned: false) is Button dBtn && dBtn.ButtonPressed == (otherMode == ShellMode.Day) &&
            shell.FindChild("StyleNight", recursive: true, owned: false) is Button nBtn && nBtn.ButtonPressed == (otherMode == ShellMode.Night),
            "when the current style note is unavailable, switching styles keeps working");
        settingsPanel?.SetStyleNoteForCheck(styleNote);
        _app.ApplyMode(previousMode);
        await WaitForIdle(shell);
        Expect(shell.LastSettingsRead?.IsOk == true && !shell.Settings.FromSignIn && !styleRefresh.Disabled && !styleStatus.Visible &&
            styleLine.Text == $"Account confirmed at {ShellTheme.Clock(shell.Settings.ConfirmedAtMs)}" &&
            shell.Link.Route == "GET /me" &&
            (shell.FindChild("ServerBadge", recursive: true, owned: false) as Control)?.TooltipText.Contains("Last confirmed route: GET /me", StringComparison.Ordinal) == true,
            "a confirmed GET /me from Style Refresh updates the status line, multiplayer route, and top-bar badge");
        string styleConfirmed = styleLine.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var styleDown = await shell.RefreshSettings();
        _app.Api.SetBase(_url);
        Expect(styleDown?.Outcome == ApiOutcome.Unavailable && styleLine.Text == styleConfirmed && styleStatus.Visible &&
            styleStatus.Text == "Check failed. Showing the last confirmed time.", "outage keeps the Style status line and explains why");
        Click(shell, "StyleRefresh");
        await WaitForIdle(shell);
        Expect(shell.LastSettingsRead?.IsOk == true && !styleStatus.Visible, "Style Refresh recovers after the outage");

        long signedIn = shell.Settings.ConfirmedAtMs;
        string signedInLine = line.Text;
        int accountRequests = _app.Api.RequestsStarted;
        Click(shell, "SettingsRefresh");
        Expect(shell.SettingsRefreshing && shell.Settings.ConfirmedAtMs == signedIn &&
            line.Text == signedInLine && _app.Api.RequestsStarted == accountRequests + 1 &&
            shell.FindChild("SettingsRefresh", recursive: true, owned: false) is Button { Disabled: true } &&
            shell.FindChild("Refresh", recursive: true, owned: false) is Button { Disabled: true, Text: "Check sign-in" },
            "Settings keeps the summary unchanged while the server reply is pending");
        await WaitForIdle(shell);
        Expect(shell.LastSettingsRead is { IsOk: true, ServerDateMs: > 0 } reply &&
            ShellApi.Str(reply.Body, "id") == _app.Session.AccountId && shell.Settings.ConfirmedAtMs >= signedIn &&
            !shell.Settings.FromSignIn && line.Text.EndsWith(" · after account check", StringComparison.Ordinal) &&
            styleLine.Text == $"Account confirmed at {ShellTheme.Clock(shell.Settings.ConfirmedAtMs)}",
            "a confirmed GET /me updates Settings' last confirmed sign-in");
        ExpectReadiness(shell, "after a confirmed GET /me");

        long confirmed = shell.Settings.ConfirmedAtMs;
        string confirmedLine = line.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var failedRead = shell.RefreshSettings();
        Expect(server.Text == _url && line.Text == confirmedLine, "pending refresh keeps the signed-in server and account summary");
        var down = await failedRead;
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Settings.ConfirmedAtMs == confirmed && line.Text == confirmedLine &&
            server.Text == _url && name.Text == _app.Session.Name &&
            shell.FindChild("SettingsReadStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains("last confirmed sign-in time"), "outage keeps Settings' confirmed summary and explains why");
        ExpectReadiness(shell, "after an outage");
        Click(shell, "Refresh");
        Expect(shell.SettingsRefreshing && shell.Settings.ConfirmedAtMs == confirmed, "footer Check sign-in waits for the server in Settings");
        await WaitForIdle(shell);
        Expect(shell.LastSettingsRead?.IsOk == true && shell.Settings.ConfirmedAtMs >= confirmed, "the footer confirms Settings' sign-in");
        Expect(shell.View.ConfirmedAtMs == research && shell.Character.ConfirmedAtMs == character &&
            shell.Combat.ConfirmedAtMs == combat && shell.Skills.ConfirmedAtMs == skills && shell.Guild.ConfirmedAtMs == guild &&
            shell.Quests.ConfirmedAtMs == quests && shell.Events.ConfirmedAtMs == events && shell.Map.ConfirmedAtMs == map &&
            shell.Ledger.Revision == ledger,
            "Settings reads leave the other panel confirmations and the ledger alone");

        int beforeLogout = _app.Api.RequestsStarted;
        Click(shell, "SettingsLogout");
        await Frames();
        var dialog = (ConfirmationDialog)shell.FindChild("LogoutConfirm", recursive: true, owned: false);
        Expect(dialog.Visible && dialog.DialogText.Contains(shell.Settings.AccountName) && _app.Screen == shell &&
            dialog.GuiGetFocusOwner() == dialog.GetCancelButton() && dialog.Transient && dialog.Exclusive &&
            _app.Session.HasToken && ShellSession.Load(_app.Session.FilePath).HasToken &&
            _app.Api.Token.Length > 0 && _app.Api.RequestsStarted == beforeLogout,
            "Log out asks for confirmation before clearing anything");
        await Shot("settings_logout_confirm_day");
        dialog.PushInput(new InputEventKey { Keycode = Key.Enter, Pressed = true });
        dialog.PushInput(new InputEventKey { Keycode = Key.Enter, Pressed = false });
        await Frames();
        Expect(!dialog.Visible && _app.Screen == shell && _app.Session.HasToken && shell.Settings.ConfirmedAtMs >= confirmed &&
            shell.GetViewport().GuiGetFocusOwner()?.Name == "SettingsLogout",
            "Enter chooses Stay signed in and restores focus to Settings Log out");
        if (_app.Screen != shell) throw new InvalidOperationException("The default dialog action signed out.");
        Click(shell, "Navhome");
        _app.ApplyMode(ShellMode.Night);
        Click(shell, "Logout");
        await Shot("settings_logout_confirm_night");
        Expect(dialog.Visible && _app.Api.RequestsStarted == beforeLogout && _app.Session.HasToken &&
            dialog.GuiGetFocusOwner() == dialog.GetCancelButton(), "top-bar Log out opens the same confirmation outside Settings");
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, Pressed = true });
        await Frames();
        Input.ParseInputEvent(new InputEventKey { Keycode = Key.Escape, Pressed = false });
        await Frames();
        Expect(!dialog.Visible && _app.Screen == shell && _app.Session.HasToken && ShellSession.Load(_app.Session.FilePath).HasToken &&
            shell.GetViewport().GuiGetFocusOwner()?.Name == "Logout", "Escape cancels top-bar Log out and preserves the saved session");
        if (dialog.Visible) dialog.GetCancelButton().EmitSignal(Button.SignalName.Pressed);

        var gate = new SettingsView();
        string me = _app.Session.AccountId;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        ApiResult Reply(string id, long at, ApiOutcome outcome = ApiOutcome.Ok, int http = 200, string who = "Shell Check", string kind = "guest") =>
            new(outcome, http, new JsonObject { ["id"] = id, ["name"] = who, ["kind"] = kind }, "") { ServerDateMs = at };
        Expect(!gate.ApplySignIn(null, me) && !gate.Apply(Reply("someone-else", now), me) && !gate.Apply(Reply(me, 0), me) &&
            !gate.Apply(Reply(me, now, ApiOutcome.Refused, 403), me) && !gate.HasView && gate.AccountName == "",
            "Settings ignores missing, other-account, undated and refused replies");
        Expect(gate.ApplySignIn(Reply(me, now), me) && gate.FromSignIn && gate.Kind == "guest" &&
            !gate.Apply(Reply(me, now + 1000, who: " "), me) && gate.FromSignIn && gate.ConfirmedAtMs == now &&
            !gate.Apply(Reply(me, now + 1000, kind: ""), me) && gate.Kind == "guest" && gate.ConfirmedAtMs == now &&
            gate.Apply(Reply(me, now + 2000), me) && !gate.FromSignIn && gate.ConfirmedAtMs == now + 2000,
            "Settings takes the sign-in reply, then only complete account replies");
        Click(shell, "Navhome");
    }

    /// <summary>Every roster card shows its fixed title, its role line and a living role icon, whatever the server
    /// confirmed.</summary>
    private static bool GuildRosterShown(AppShell shell) =>
        shell.FindChild("GuildRosterAvailability", recursive: true, owned: false) is Label { Text: GuildPanel.RolePreviewNote } &&
        shell.FindChild("GuildRoster", recursive: true, owned: false) is GridContainer { Columns: GuildPanel.Columns } grid &&
        grid.GetChildCount() == GuildPanel.Roster.Length && GuildPanel.Roster.All(r =>
            shell.FindChild("RosterTitle_" + r.Id, recursive: true, owned: false) is Label title && title.Text == r.Title &&
            title.IsVisibleInTree() &&
            shell.FindChild("RosterLine_" + r.Id, recursive: true, owned: false) is Label line && line.Text == r.Line &&
            shell.FindChild("RosterIcon_" + r.Id, recursive: true, owned: false) is RosterIcon icon && icon.IsVisibleInTree() &&
            icon.Role == r.Role && icon.Size.X >= GuildPanel.IconEdge - 0.5f);

    /// <summary>Sample the main rendered mark of every skill icon against its well.</summary>
    private void ExpectReadableIcons(AppShell shell, string style)
    {
        foreach (var skill in SkillsView.All)
        {
            if (shell.FindChild("SkillIcon" + skill.Kind, recursive: true, owned: false) is SkillIcon icon)
                ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{skill.Name} icon ({style})");
            else Expect(false, $"{skill.Name} icon ({style}): nothing rendered to measure");
        }
    }

    /// <summary>Sample one icon's main rendered mark against its well, excluding highlights and the border.</summary>
    private void ExpectReadableMark(Control icon, Color key, Color background, string what, float minimumContrast = 4.5f)
    {
        if (_lastShot == null)
        {
            Expect(false, $"{what}: nothing rendered to measure");
            return;
        }
        var view = GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(_lastShot.GetWidth() / view.X, _lastShot.GetHeight() / view.Y);
        var r = icon.GetGlobalRect().Grow(-6f);
        float backgroundLight = Luminance(background), leastContrast = float.PositiveInfinity;
        int markPixels = 0;
        for (float x = r.Position.X; x <= r.End.X; x++)
            for (float y = r.Position.Y; y <= r.End.Y; y++)
            {
                int px = (int)(x * scale.X), py = (int)(y * scale.Y);
                if (px < 0 || py < 0 || px >= _lastShot.GetWidth() || py >= _lastShot.GetHeight()) continue;
                var pixel = _lastShot.GetPixel(px, py);
                if (Mathf.Abs(pixel.R - key.R) > 0.045f || Mathf.Abs(pixel.G - key.G) > 0.045f ||
                    Mathf.Abs(pixel.B - key.B) > 0.045f) continue;
                markPixels++;
                float markLight = Luminance(pixel);
                float ratio = (Mathf.Max(markLight, backgroundLight) + 0.05f) /
                    (Mathf.Min(markLight, backgroundLight) + 0.05f);
                leastContrast = Mathf.Min(leastContrast, ratio);
            }
        float rendered = markPixels > 0 ? leastContrast : 0f;
        Expect(markPixels >= 12 && rendered >= minimumContrast, $"{what}: rendered mark {rendered:0.0}:1 ({markPixels} pixels)");
    }

    private Task ExpectIconCadence(AppShell shell, string style) =>
        ExpectIconCadence(SkillsView.All.Select(k => shell.FindChild("SkillIcon" + k.Kind, recursive: true, owned: false) as Control).ToArray(),
            SkillsView.All.Count, $"Skills icons ({style})");

    /// <summary>Living icons animate, but no faster than the backdrop's 30 redraws per second.</summary>
    private async Task ExpectIconCadence(Control[] found, int expected, string what)
    {
        var icons = found.Where(i => i != null).ToArray();
        var draws = new int[icons.Length];
        var handlers = new Action[icons.Length];
        for (int i = 0; i < icons.Length; i++)
        {
            int n = i;
            handlers[i] = () => draws[n]++;
            icons[i].Draw += handlers[i];
        }
        double engineSeconds = 0;
        try
        {
            while (engineSeconds < 1.0)
            {
                await Frames(1);
                engineSeconds += GetProcessDeltaTime();
            }
        }
        finally
        {
            for (int i = 0; i < icons.Length; i++) icons[i].Draw -= handlers[i];
        }
        double budget = Math.Ceiling(engineSeconds * 30) + 1;
        Expect(icons.Length == expected && draws.All(d => d > 0 && d <= budget),
            $"{what}: {string.Join("/", draws)} redraws over {engineSeconds:0.00}s (at most {budget})");
    }

    private static string HomeAmount(AppShell shell, string store) =>
        (shell.FindChild("Home" + store, recursive: true, owned: false) as Label)?.Text ?? "";

    private void CheckHomeTrend(ApiResult confirmed)
    {
        const string fetch = "/api/research/fetch";
        var view = new ServerView();
        var trend = new StoreTrend();
        Expect(view.Apply(confirmed, fetch, null), "Home trend fixture accepts a confirmed store copy");
        trend.Observe(view);
        var body = (JsonObject)confirmed.Body.DeepClone();
        body["stores"]["Gold"] = view.Have("Gold") + 20;
        Expect(trend.Change("Gold") == null && view.Apply(confirmed with { Body = body }, fetch, null),
            "a second confirmed store copy can share the first copy's timestamp");
        trend.Observe(view);
        trend.Observe(view);
        Expect(trend.Change("Gold") == 20 && trend.Change("Stone") == 0,
            "Home computes the new delta at the same timestamp and preserves it across redraws");
    }

    private static string HomeStatus(AppShell shell, string store) =>
        (shell.FindChild("Home" + store + "Status", recursive: true, owned: false) as Label)?.Text ?? "";

    private static ResourceIcon HomeIcon(AppShell shell, string store) =>
        shell.FindChild("ResourceIcon_" + store, recursive: true, owned: false) as ResourceIcon;

    private static bool AllResourceCards(AppShell shell) => ServerView.StoreNames.All(s =>
        shell.FindChild("ResourceName_" + s, recursive: true, owned: false) is Label { Text: var n } && n == s &&
        shell.FindChild("ResourceRole_" + s, recursive: true, owned: false) is Label { Text: var role } && role == HomePanel.Roles[s] &&
        shell.FindChild("ResourceCaption_" + s, recursive: true, owned: false) is Label { Text: "In store", Visible: true } &&
        HomeIcon(shell, s) is { Size.X: >= HomePanel.IconEdge - 0.5f } &&
        shell.FindChild("ResourceIcon_" + s, recursive: true, owned: false) is ResourceIcon icon && icon.IsVisibleInTree() &&
        icon.Store == s);

    /// <summary>Sample every Home resource card and its icon's main mark against the well.</summary>
    private void ExpectReadableResources(AppShell shell, string style)
    {
        foreach (var store in ServerView.StoreNames)
        {
            ExpectReadable(shell, "ResourceCard_" + store, $"{store} card ({style})");
            ExpectReadable(shell, "ResourceBalance_" + store, $"{store} balance inset ({style})", inset: 4f);
            if (shell.FindChild("ResourceIcon_" + store, recursive: true, owned: false) is ResourceIcon icon)
                ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{store} icon ({style})");
            else Expect(false, $"{store} icon ({style}): nothing rendered to measure");
        }
    }

    private static string TechStatus(AppShell shell, string id) =>
        (shell.FindChild("TechStatus_" + id, recursive: true, owned: false) as Label)?.Text ?? "";

    private static string ResearchReadStatus(AppShell shell) =>
        shell.FindChild("ResearchReadStatus", recursive: true, owned: false) is Label l && l.IsVisibleInTree() ? l.Text : "";

    private static string TechCost(AppShell shell, string id) =>
        (shell.FindChild("TechCost_" + id, recursive: true, owned: false) as Label)?.Text ?? "";

    private static Button TechAction(AppShell shell, string id) =>
        shell.FindChild("TechAction_" + id, recursive: true, owned: false) as Button;

    private static bool AllTechCards(AppShell shell) => ResearchTree.Techs.All(t =>
        shell.FindChild("TechName_" + t.Id, recursive: true, owned: false) is Label label && label.Text == t.Name &&
        shell.FindChild("TechIcon_" + t.Id, recursive: true, owned: false) is TechIcon icon && icon.IsVisibleInTree() &&
        icon.Kind == TechIcon.MotifFor(t.Id) && icon.Kind != TechIcon.Motif.Book);

    private void CheckLedgerReplies(string me)
    {
        var ledger = new LedgerView();
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        JsonObject Listing(string id, string seller, string name, string item, string q, string price, string status, string buyer = null)
        {
            var l = new JsonObject { ["id"] = id, ["sellerId"] = seller, ["sellerName"] = name, ["item"] = item, ["quantity"] = q, ["price"] = price, ["status"] = status };
            if (buyer != null) l["buyerId"] = buyer;
            return l;
        }
        JsonObject Fixture(params JsonObject[] listings) => new()
        {
            ["mode"] = "practice",
            ["userId"] = me,
            ["account"] = new JsonObject { ["gold"] = "80", ["iron"] = "3", ["banners"] = "1", ["relics"] = "0" },
            ["listings"] = new JsonArray(listings.Select(l => (JsonNode)l).ToArray()),
        };
        ApiResult Reply(JsonObject body, long at) => new(ApiOutcome.Ok, 200, body, "") { ServerDateMs = at };

        var first = Fixture(Listing("mine-old", me, "Shell Check", "iron", "2", "15", "open"),
            Listing("mine-new", me, "Shell Check", "banners", "1", "40", "open"),
            Listing("sold-3", "p-ash", "Ash", "relics", "1", "90", "sold", me),
            Listing("wd-2", "p-bea", "Bea", "iron", "4", "12", "cancelled"));
        Expect(!ledger.Apply(new ApiResult(ApiOutcome.Refused, 403, first, "no") { ServerDateMs = now }, me),
            "a refused read never fills the ledger");
        var other = (JsonObject)first.DeepClone();
        other["userId"] = "someone-else";
        Expect(!ledger.Apply(Reply(other, now), me), "a ledger for another account is ignored");
        Expect(!ledger.Apply(Reply(first, 0), me), "a ledger without the server's Date is ignored");
        Expect(!ledger.HasView, "unconfirmed replies leave Bank empty");

        Expect(ledger.Apply(Reply(first, now - 60_000), me) && ledger.Entries.Count == 4 &&
            ledger.Entries[0].Id == "mine-new" && ledger.Entries[1].Id == "mine-old" &&
            ledger.Vault?["gold"] == "80", "fixture ledger: own open listings newest first, vault balances");
        var second = Fixture(Listing("mine-old", me, "Shell Check", "iron", "2", "15", "sold", "p-ash"),
            Listing("mine-new", me, "Shell Check", "banners", "1", "40", "open"),
            Listing("new-5", "p-cy", "Cy", "relics", "2", "120", "open"),
            Listing("sold-3", "p-ash", "Ash", "relics", "1", "90", "sold", me),
            Listing("wd-2", "p-bea", "Bea", "iron", "4", "12", "cancelled"));
        Expect(ledger.Apply(Reply(second, now), me) && ledger.Entries.Count == 5 &&
            ledger.Entries[0].SeenAtMs == now && ledger.Entries.Take(2).All(e => e.Id is "mine-old" or "new-5") &&
            ledger.Entries.Single(e => e.Id == "mine-new").SeenAtMs == now - 60_000 &&
            ledger.Entries.Single(e => e.Id == "mine-old").Text == "Your 2 Iron sold for 15 gold.",
            "a later read puts newly confirmed entries first and keeps earlier times");
        Expect(ledger.Entries.Single(e => e.Id == "mine-old") is { Kind: LedgerKind.Sale, Title: "Sale · Iron", Amount: "2 Iron for 15 gold" } &&
            ledger.Entries.Single(e => e.Id == "mine-new") is { Kind: LedgerKind.Listing, Amount: "1 Banner · asking 40 gold" } &&
            ledger.Entries.Single(e => e.Id == "new-5").Kind == LedgerKind.Listing &&
            ledger.Entries.Single(e => e.Id == "sold-3") is { Kind: LedgerKind.Purchase, Title: "Purchase · Relics" } &&
            ledger.Entries.Single(e => e.Id == "wd-2") is { Kind: LedgerKind.Withdrawal, Amount: "4 Iron · was 12 gold" },
            "confirmed listings become sale, listing, purchase and withdrawal cards with their amounts");
        int revision = ledger.Revision;
        var broken = (JsonObject)second.DeepClone();
        broken["listings"]![0]!["quantity"] = "2\n";
        broken["account"]!["gold"] = "900";
        Expect(!ledger.Apply(Reply(broken, now + 1000), me) && ledger.Revision == revision &&
            ledger.ConfirmedAtMs == now && ledger.Vault?["gold"] == "80", "an invalid listing cannot replace any part of the ledger");
        Expect(ledger.Apply(Reply(second, now + 1000), me) && ledger.ConfirmedAtMs == now + 1000 && ledger.Revision == revision,
            "an identical confirmed list updates the read time without changing the cards");
    }

    private async Task SignedInBank(string token)
    {
        // GET /me + SignedIn, not SubmitToken: pasting would swap the test token for a new one (POST /auth/renew) and the
        // token in SECOND_CROWN_SHELL_TEST_BANK_TOKEN would stop working for the next run.
        var signedIn = await _app.Api.Me(token);
        if (signedIn.IsOk) _app.SignedIn(token, signedIn, null);
        Expect(signedIn?.IsOk == true && _app.Session.Kind == "discord", "local test token signs in to a Discord-linked account");
        if (_app.Screen is not AppShell shell) return;
        await WaitForIdle(shell);
        long home = shell.View.ConfirmedAtMs;
        Click(shell, "Navguild");
        Click(shell, "GuildRefresh");
        await WaitForIdle(shell);
        Expect(shell.LastGuildRead is { IsOk: true } guildRead && ShellApi.Str(guildRead.Body, "id") == _app.Session.AccountId &&
            shell.Guild.AccountName == _app.Session.Name && GuildRosterShown(shell),
            "the disposable token confirms Guild sign-in and preserves the roster preview");

        Click(shell, "Navbank");
        Expect(!shell.Ledger.HasView && !shell.Busy, "a new signed-in account starts with an empty Bank view");
        Click(shell, "Refresh");
        Expect(shell.LedgerRefreshing && !shell.Ledger.HasView, "Bank footer refresh waits for confirmation before populating");
        await WaitForIdle(shell);

        var cards = (Container)shell.FindChild("BankEntries", recursive: true, owned: false);
        var first = cards.GetChildCount() == 0 ? null : cards.GetChild(0);
        Expect(shell.LastLedgerRead is { IsOk: true, ServerDateMs: > 0 } reply &&
            ShellApi.Str(reply.Body, "userId") == _app.Session.AccountId && shell.Ledger.Vault != null && first != null &&
            cards.GetChildCount() == Math.Min(shell.Ledger.Entries.Count, BankPanel.MaxCards),
            "real Node reply shows the token account's balances and confirmed listings");
        if (first == null) return;
        var confirmedLine = (Label)shell.FindChild("BankConfirmed", recursive: true, owned: false);
        var gold = (Label)shell.FindChild("Bankgold", recursive: true, owned: false);
        var firstSeen = (Label)first.FindChild("EntryTime_*", recursive: true, owned: false);
        string seen = firstSeen.Text;

        foreach (var (mode, style) in new[] { (ShellMode.Day, "day"), (ShellMode.Night, "night") })
        {
            _app.ApplyMode(mode);
            await Shot($"bank_entries_{style}");
            ExpectReadable(shell, "BankVault", $"Bank vault ({style})");
            ExpectReadable(shell, "BankLedger", $"Bank listings ({style})");
            if (first.FindChild("LedgerIcon_*", recursive: true, owned: false) is LedgerIcon icon &&
                first.FindChild("EntryTitle_*", recursive: true, owned: false) is Label { Text.Length: > 0 } &&
                first.FindChild("EntryAmount_*", recursive: true, owned: false) is Label { Text.Length: > 0 })
            {
                ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"newest ledger card's icon ({style})");
                ExpectReadableMark(icon, icon.AccentColor, icon.AccentBackgroundColor, $"newest ledger card's icon detail ({style})", minimumContrast: 3f);
                await ExpectIconCadence(new Control[] { icon }, 1, $"newest ledger card's icon ({style})");
            }
            else Expect(false, $"newest ledger card ({style}): no ledger icon, title or amount rendered");
        }
        long beforeRefresh = shell.Ledger.ConfirmedAtMs;
        string beforeRefreshLine = confirmedLine.Text, confirmedGold = gold.Text;
        Click(shell, "BankRefresh");
        Expect(shell.LedgerRefreshing && cards.GetChild(0) == first && firstSeen.Text == seen && gold.Text == confirmedGold &&
            shell.Ledger.ConfirmedAtMs == beforeRefresh && confirmedLine.Text == beforeRefreshLine &&
            shell.FindChild("BankStatus", recursive: true, owned: false) is Label { Visible: true, Text: "Refreshing ledger…" },
            "pending refresh keeps the cards, first-seen time, balances and confirmation visible");
        await WaitForIdle(shell);
        Expect(shell.LastLedgerRead is { IsOk: true } same && cards.GetChild(0) == first && firstSeen.Text == seen &&
            shell.Ledger.ConfirmedAtMs == same.ServerDateMs && gold.Text == confirmedGold,
            "an identical real reply confirms the read and keeps the card and first-seen time");
        int revision = shell.Ledger.Revision;
        string beforeOutage = confirmedLine.Text;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.RefreshLedger();
        _app.Api.SetBase(_url);
        Expect(down?.Outcome == ApiOutcome.Unavailable && shell.Ledger.Revision == revision && cards.GetChild(0) == first &&
            confirmedLine.Text == beforeOutage && gold.Text == confirmedGold && firstSeen.Text == seen &&
            shell.FindChild("BankStatus", recursive: true, owned: false) is Label { Visible: true } status &&
            status.Text.Contains("last confirmed ledger"), "outage keeps confirmed cards visible and explains their status");
        Expect(shell.View.ConfirmedAtMs == home && home > 0, "Bank reads leave the confirmed Home and Research snapshot intact");
        int afterOutage = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        shell.SetStatus("Synced stores");
        Click(shell, "Navbank");
        Expect(_app.Api.RequestsStarted == afterOutage && confirmedLine.Text == beforeOutage && cards.GetChild(0) == first &&
            shell.FindChild("Status", recursive: true, owned: false) is Label { Text: "" },
            "reopening Bank clears unrelated footer feedback and keeps the confirmed ledger");

        // Use a validated fixture to exercise a change without writing to the configured test account's ledger.
        var confirmed = await shell.RefreshLedger();
        var body = (JsonObject)confirmed.Body.DeepClone();
        const string fixtureId = "shell-listing-fixture";
        body["listings"].AsArray().Insert(0, new JsonObject
        {
            ["id"] = fixtureId, ["sellerId"] = _app.Session.AccountId, ["sellerName"] = _app.Session.Name,
            ["item"] = "iron", ["quantity"] = "1", ["price"] = "3", ["status"] = "open",
        });
        var fixture = confirmed with { Body = body, ServerDateMs = confirmed.ServerDateMs + 1000 };
        Expect(shell.Ledger.Apply(fixture, _app.Session.AccountId), "a complete same-account fixture confirms a new ledger entry");
        shell.Panel("bank").OnViewChanged();
        Expect(cards.GetChild(0).Name == "Entry" + fixtureId && cards.GetChild(1) == first,
            "a confirmed insert keeps the unchanged card and its ledger icon");
        Click(shell, "Refresh");
        await WaitForIdle(shell);
        Expect(shell.LastLedgerRead?.IsOk == true && cards.GetChild(0) == first &&
            cards.FindChild("Entry" + fixtureId, recursive: false, owned: false) == null,
            "the next confirmed server view removes the fixture and retains the original card");

        Click(shell, "Navinventory");
        Click(shell, "InventoryRefresh");
        await WaitForIdle(shell);
        Expect(shell.LastInventoryRead?.Vault?.IsOk == true && shell.Ledger.Vault != null &&
            InventoryAmount(shell, "Banners") == InventoryPanel.VaultAmount(shell.Ledger, "Banners")?.ToString("N0") &&
            InventoryAmount(shell, "Relics") == InventoryPanel.VaultAmount(shell.Ledger, "Relics")?.ToString("N0"),
            "a Discord account's Inventory shows the confirmed vault Banners and Relics");
        var vault = shell.Ledger.Vault;
        var amount = InventoryAmount(shell, "Banners");
        var bannerStatus = InventoryStatus(shell, "Banners");
        _app.Api.SetBase("http://127.0.0.1:9");
        Click(shell, "Refresh");
        await WaitForIdle(shell);
        _app.Api.SetBase(_url);
        Expect(shell.LastInventoryRead is { Stores.Outcome: ApiOutcome.Unavailable, Vault.Outcome: ApiOutcome.Unavailable } &&
            ReferenceEquals(shell.Ledger.Vault, vault) && InventoryAmount(shell, "Banners") == amount &&
            InventoryStatus(shell, "Banners") == bannerStatus,
            "an unavailable Inventory refresh preserves the confirmed vault amount and change");
        Click(shell, "Navbank");
        _app.Api.Token = "not-a-real-token";
        var expired = await shell.RefreshLedger();
        Expect(expired?.Outcome == ApiOutcome.SignIn && _app.Screen is LoginScreen && !_app.Session.HasToken, "a Bank 401 clears the session");
    }

    /// <summary>Every section's living background, both styles. Purely visual: the confirmed view must not move.</summary>
    private async Task Backgrounds(AppShell shell)
    {
        long confirmed = shell.View.ConfirmedAtMs;
        long food = shell.View.Have("Food");
        long combat = shell.Combat.ConfirmedAtMs;
        long skills = shell.Skills.ConfirmedAtMs;
        long guild = shell.Guild.ConfirmedAtMs;
        long quests = shell.Quests.ConfirmedAtMs;
        long events = shell.Events.ConfirmedAtMs;
        long map = shell.Map.ConfirmedAtMs;
        long settings = shell.Settings.ConfirmedAtMs;
        long character = shell.Character.ConfirmedAtMs;
        int requests = _app.Api.RequestsStarted;
        foreach (var mode in new[] { ShellMode.Day, ShellMode.Night })
        {
            _app.ApplyMode(mode);
            string style = mode == ShellMode.Day ? "day" : "night";
            foreach (var (id, scene) in new[] { ("character", BackdropScene.Guild), ("guild", BackdropScene.Guild), ("quests", BackdropScene.Research), ("events", BackdropScene.Hold), ("map", BackdropScene.Skills), ("combat", BackdropScene.Combat), ("skills", BackdropScene.Skills), ("settings", BackdropScene.Settings), ("bank", BackdropScene.Bank) })
            {
                Click(shell, "Nav" + id);
                await Frames();
                Expect(_app.Backdrop.Scene == scene, $"{id} shows its own background ({style})");
                await Shot($"{id}_{style}");
                ExpectReadable(shell, "Content", $"{id} ({style})");
                if (scene == BackdropScene.Bank)
                    await ExpectMotionCadence($"Bank ({style})", outdoorSnow: false);
                if (id == "character")
                {
                    ExpectReadable(shell, "CharacterHero", $"Character hero card ({style})");
                    var characterIcons = new System.Collections.Generic.List<Control>();
                    foreach (var c in CharacterPanel.Cards)
                    {
                        ExpectReadable(shell, "CharacterCard_" + c.Id, $"Character {c.Title} card ({style})");
                        ExpectReadable(shell, "CharacterDetails_" + c.Id, $"Character {c.Title} detail inset ({style})", inset: 4f);
                        if (FindCharacterIcon(shell, c.Id) is { } cardIcon)
                        {
                            ExpectReadableMark(cardIcon, cardIcon.KeyColor, cardIcon.WellColor, $"Character {c.Title} icon ({style})");
                            ExpectReadableMark(cardIcon, cardIcon.AccentColor, cardIcon.AccentBackgroundColor, $"Character {c.Title} icon detail ({style})", minimumContrast: 3f);
                            characterIcons.Add(cardIcon);
                        }
                        else Expect(false, $"Character {c.Title} icon ({style}): nothing rendered to measure");
                    }
                    await ExpectIconCadence(characterIcons.ToArray(), CharacterPanel.Cards.Length, $"Character card icons ({style})");
                    ExpectReadableButtons(shell, $"Character ({style})");
                    if (shell.FindChild("CharacterPortrait", recursive: true, owned: false) is HeroPortrait portrait)
                    {
                        ExpectReadableMark(portrait, portrait.KeyColor, portrait.WellColor, $"Character portrait ({style})");
                        await ExpectIconCadence(new Control[] { portrait }, 1, $"Character portrait ({style})");
                    }
                    else Expect(false, $"Character portrait ({style}): nothing rendered to measure");
                    // The identity cards push the stats preview below the fold: scroll to it before measuring.
                    if (shell.FindChild("CharacterPlanned", recursive: true, owned: false) is Control planned)
                    {
                        Node up = planned.GetParent();
                        while (up != null && up is not ScrollContainer) up = up.GetParent();
                        (up as ScrollContainer)?.EnsureControlVisible(planned);
                        await Frames();
                        await Shot($"character_stats_{style}");
                        ExpectReadable(shell, "CharacterPlanned", $"Character stats card ({style})");
                        if (shell.FindChild("CharacterStatsEmptyState", recursive: true, owned: false) is Control { Visible: true })
                            ExpectReadable(shell, "CharacterStatsEmptyState", $"Hero stats empty state ({style})", inset: 4f);
                        (up as ScrollContainer)?.Set("scroll_vertical", 0);
                    }
                    else Expect(false, $"Character stats card ({style}): no rendered panel to measure");
                }
                else if (scene == BackdropScene.Guild)
                {
                    ExpectReadable(shell, "GuildStatus", $"Guild status card ({style})");
                    ExpectReadable(shell, "GuildPresenceInset", $"Guild presence inset ({style})", inset: 4f);
                    // The Guild roster list sits above the role previews, so clip the previews card to the scroll view.
                    var guildScroll = (ScrollContainer)shell.FindChild("GuildScroll", recursive: true, owned: false);
                    ExpectReadable(shell, "GuildRosterCard", $"Guild roster list ({style})", clip: guildScroll.GetGlobalRect());
                    if (shell.FindChild("GuildRosterEmptyState", recursive: true, owned: false) is Control { Visible: true })
                    {
                        ExpectReadable(shell, "GuildRosterEmptyState", $"Guild roster empty state ({style})", inset: 4f, clip: guildScroll.GetGlobalRect());
                    }
                    ExpectReadable(shell, "GuildMembers", $"Guild roster ({style})", clip: guildScroll.GetGlobalRect());
                    ExpectReadableButtons(shell, $"Guild ({style})");
                    Expect(GuildRosterShown(shell), $"Guild roster cards ({style})");
                    // The roster empty state can push the lower role cards below the fold: scroll them into view first.
                    if (shell.FindChild("Roster_" + GuildPanel.Roster[^1].Id, recursive: true, owned: false) is Control lastRole)
                    {
                        guildScroll.EnsureControlVisible(lastRole);
                        await Frames();
                        await Shot($"guild_roles_{style}");
                    }
                    foreach (var r in GuildPanel.Roster)
                    {
                        ExpectReadable(shell, "Roster_" + r.Id, $"{r.Title} roster card ({style})");
                        ExpectReadable(shell, "RosterDetails_" + r.Id, $"{r.Title} roster description ({style})", inset: 4f);
                        if (shell.FindChild("RosterIcon_" + r.Id, recursive: true, owned: false) is RosterIcon icon)
                        {
                            ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{r.Title} roster icon ({style})");
                            ExpectReadableMark(icon, icon.AccentColor, icon.AccentBackgroundColor, $"{r.Title} roster icon detail ({style})", minimumContrast: 3f);
                        }
                        else Expect(false, $"{r.Title} roster icon ({style}): nothing rendered to measure");
                    }
                    await ExpectIconCadence(GuildPanel.Roster.Select(r => shell.FindChild("RosterIcon_" + r.Id, recursive: true, owned: false) as Control).ToArray(),
                        GuildPanel.Roster.Length, $"Guild roster icons ({style})");
                    guildScroll.Set("scroll_vertical", 0);
                    await Frames();
                    await ExpectMotionCadence($"Guild ({style})", outdoorSnow: false);
                    // The roster cards can push Planned below the fold: scroll to it before measuring.
                    if (shell.FindChild("GuildPlanned", recursive: true, owned: false) is Control guildPlanned)
                    {
                        Node up = guildPlanned.GetParent();
                        while (up != null && up is not ScrollContainer) up = up.GetParent();
                        (up as ScrollContainer)?.EnsureControlVisible(guildPlanned);
                        await Frames();
                        await Shot($"guild_planned_{style}");
                        ExpectReadable(shell, "GuildPlanned", $"Guild planned card ({style})");
                        if (shell.FindChild("GuildPlannedEmptyState", recursive: true, owned: false) is Control { Visible: true })
                            ExpectReadable(shell, "GuildPlannedEmptyState", $"Guild planned empty state ({style})", inset: 4f);
                        (up as ScrollContainer)?.Set("scroll_vertical", 0);
                        await Frames();
                    }
                    else Expect(false, $"Guild planned card ({style}): no rendered panel to measure");
                }
                if (id == "quests")
                {
                    var questsScroll = (ScrollContainer)shell.FindChild("QuestsScroll", recursive: true, owned: false);
                    ExpectReadable(shell, "QuestsStatus", $"Quests status card ({style})");
                    ExpectReadable(shell, "QuestsBoard", $"Quest board ({style})", clip: questsScroll.GetGlobalRect());
                    ExpectReadableButtons(shell, $"Quests ({style})");
                    Expect(QuestCardsShown(shell), $"Quest cards ({style})");
                    foreach (var q in QuestsPanel.Quests)
                    {
                        var questCard = (Control)shell.FindChild("Quest_" + q.Id, recursive: true, owned: false);
                        if (!questsScroll.GetGlobalRect().Grow(1f).Encloses(questCard.GetGlobalRect()))
                        {
                            questsScroll.EnsureControlVisible(questCard);
                            await Shot($"quests_{q.Id}_{style}");
                        }
                        Expect(questsScroll.GetGlobalRect().Grow(1f).Encloses(questCard.GetGlobalRect()), $"{q.Title} card is fully shown ({style})");
                        ExpectReadable(shell, "Quest_" + q.Id, $"{q.Title} quest card ({style})");
                        ExpectReadable(shell, "QuestGoalInset_" + q.Id, $"{q.Title} goal inset ({style})", inset: 4f);
                        if (shell.FindChild("QuestIcon_" + q.Id, recursive: true, owned: false) is QuestIcon icon)
                        {
                            ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{q.Title} {q.Kind} icon ({style})");
                            ExpectReadableMark(icon, icon.AccentColor, icon.KeyColor, $"{q.Title} {q.Kind} icon detail ({style})", minimumContrast: 3f);
                            if (icon.Kind == QuestKind.Map)
                                ExpectReadableMark(icon, icon.DestinationColor, icon.KeyColor, $"{q.Title} destination mark ({style})");
                        }
                        else Expect(false, $"{q.Title} quest icon ({style}): nothing rendered to measure");
                    }
                    questsScroll.ScrollVertical = 0;
                    await Frames();
                    await ExpectIconCadence(QuestsPanel.Quests.Select(q => shell.FindChild("QuestIcon_" + q.Id, recursive: true, owned: false) as Control).ToArray(),
                        QuestsPanel.Quests.Length, $"Quest icons ({style})");
                }
                if (id == "events")
                {
                    var eventsScroll = (ScrollContainer)shell.FindChild("EventsScroll", recursive: true, owned: false);
                    ExpectReadable(shell, "EventsStatus", $"Events status card ({style})");
                    ExpectReadable(shell, "EventsBoard", $"Event board ({style})", clip: eventsScroll.GetGlobalRect());
                    ExpectReadableButtons(shell, $"Events ({style})");
                    Expect(NoticeCardsShown(shell), $"Event cards ({style})");
                    foreach (var n in EventsPanel.Notices)
                    {
                        var eventCard = (Control)shell.FindChild("Notice_" + n.Id, recursive: true, owned: false);
                        if (!eventsScroll.GetGlobalRect().Grow(1f).Encloses(eventCard.GetGlobalRect()))
                        {
                            eventsScroll.EnsureControlVisible(eventCard);
                            await Shot($"events_{n.Id}_{style}");
                        }
                        Expect(eventsScroll.GetGlobalRect().Grow(1f).Encloses(eventCard.GetGlobalRect()), $"{n.Title} card is fully shown ({style})");
                        ExpectReadable(shell, "Notice_" + n.Id, $"{n.Title} event card ({style})");
                        ExpectReadable(shell, "NoticeWhenInset_" + n.Id, $"{n.Title} time inset ({style})", inset: 4f);
                        if (shell.FindChild("EventOmen_" + n.Id, recursive: true, owned: false) is EventOmen omen)
                        {
                            ExpectReadableMark(omen, omen.KeyColor, omen.WellColor, $"{n.Title} {n.Omen} omen ({style})");
                            ExpectReadableMark(omen, omen.AccentColor, omen.WellColor, $"{n.Title} {n.Omen} omen accent ({style})", minimumContrast: 3f);
                            if (omen.AccentOnKey)
                                ExpectReadableMark(omen, omen.AccentColor, omen.KeyColor, $"{n.Title} accent against its key mark ({style})",
                                    minimumContrast: omen.Kind == OmenKind.Harvest ? 3f : 4.5f);
                        }
                        else Expect(false, $"{n.Title} omen ({style}): nothing rendered to measure");
                    }
                    eventsScroll.ScrollVertical = 0;
                    await Frames();
                    await ExpectIconCadence(EventsPanel.Notices.Select(n => shell.FindChild("EventOmen_" + n.Id, recursive: true, owned: false) as Control).ToArray(),
                        EventsPanel.Notices.Length, $"Event omens ({style})");
                }
                if (id == "map")
                {
                    var mapScroll = (ScrollContainer)shell.FindChild("MapScroll", recursive: true, owned: false);
                    ExpectReadable(shell, "MapStatus", $"Map status card ({style})");
                    ExpectReadable(shell, "BoardPresenceInset", $"Board presence inset ({style})", inset: 4f);
                    Expect(shell.FindChild("HoldPresence", recursive: true, owned: false) is Label holdShown && holdShown.IsVisibleInTree() &&
                        shell.FindChild("BoardPresenceInset", recursive: true, owned: false) is Control holdBox && holdBox.IsAncestorOf(holdShown) &&
                        holdShown.Text.StartsWith(HoldPresenceView.Prefix, StringComparison.Ordinal),
                        $"Shared hold presence line sits in the measured presence inset ({style})");
                    ExpectReadable(shell, "MapBoard", $"Realm atlas ({style})", clip: mapScroll.GetGlobalRect());
                    ExpectReadableButtons(shell, $"Map ({style})");
                    Expect(RegionCardsShown(shell), $"Map location cards ({style})");
                    foreach (var r in MapPanel.Regions)
                    {
                        var regionCard = (Control)shell.FindChild("Region_" + r.Id, recursive: true, owned: false);
                        if (!mapScroll.GetGlobalRect().Grow(1f).Encloses(regionCard.GetGlobalRect()))
                        {
                            mapScroll.EnsureControlVisible(regionCard);
                            await Shot($"map_{r.Id}_{style}");
                        }
                        Expect(mapScroll.GetGlobalRect().Grow(1f).Encloses(regionCard.GetGlobalRect()), $"{r.Title} card is fully shown ({style})");
                        ExpectReadable(shell, "Region_" + r.Id, $"{r.Title} location card ({style})");
                        ExpectReadable(shell, "RegionFindsInset_" + r.Id, $"{r.Title} features inset ({style})", inset: 4f);
                        if (shell.FindChild("RegionIcon_" + r.Id, recursive: true, owned: false) is RegionIcon icon)
                        {
                            ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{r.Title} {r.Icon} icon ({style})");
                            string accent = icon.AccentOnKey ? $"{r.Title} accent against its key mark" : $"{r.Title} icon accent";
                            ExpectReadableMark(icon, icon.AccentColor, icon.AccentBackgroundColor, $"{accent} ({style})", minimumContrast: 4.5f);
                        }
                        else Expect(false, $"{r.Title} region icon ({style}): nothing rendered to measure");
                    }
                    mapScroll.ScrollVertical = 0;
                    await Frames();
                    await ExpectIconCadence(MapPanel.Regions.Select(r => shell.FindChild("RegionIcon_" + r.Id, recursive: true, owned: false) as Control).ToArray(),
                        MapPanel.Regions.Length, $"Region icons ({style})");
                }
                if (id == "skills")
                {
                    foreach (var skill in SkillsView.All)
                    {
                        ExpectReadable(shell, "Skill" + skill.Kind, $"{skill.Name} card ({style})");
                        ExpectReadable(shell, "SkillDetails" + skill.Kind, $"{skill.Name} XP inset ({style})", inset: 4f);
                        ExpectReadableSkillProgress(shell, skill, style);
                    }
                    ExpectReadable(shell, "SkillsStatus", $"Skills sign-in card ({style})");
                    ExpectReadableIcons(shell, style);
                    await ExpectIconCadence(shell, style);
                }
                if (scene == BackdropScene.Settings)
                {
                    ExpectReadable(shell, "SettingsAccount", $"Settings account card ({style})");
                    ExpectReadable(shell, "SettingsStyle", $"Settings style card ({style})");
                    ExpectReadable(shell, "StyleStatusPanel", $"Settings confirmation row ({style})", inset: 5f);
                    // The readiness card sits below the Style card: scroll to it before measuring.
                    if (shell.FindChild("MultiplayerReadiness", recursive: true, owned: false) is Control readiness &&
                        shell.FindChild("SettingsScroll", recursive: true, owned: false) is ScrollContainer settingsScroll)
                    {
                        settingsScroll.EnsureControlVisible(readiness);
                        await Frames();
                        await Shot($"settings_readiness_{style}");
                        ExpectReadable(shell, "MultiplayerReadiness", $"Multiplayer readiness card ({style})");
                        ExpectReadable(shell, "ReadinessInset", $"Multiplayer readiness checklist ({style})", inset: 4f);
                        settingsScroll.ScrollVertical = 0;
                        await Frames();
                        await Shot($"settings_{style}");
                    }
                    else Expect(false, $"Multiplayer readiness card ({style}): no rendered panel to measure");
                    ExpectReadableButtons(shell, $"Settings ({style})");
                    await ExpectMotionCadence($"Settings ({style})", outdoorSnow: false);
                    Expect(StyleSelected(shell, mode), $"Settings highlights only the {style} style");
                    var other = mode == ShellMode.Day ? ShellMode.Night : ShellMode.Day;
                    _app.ApplyMode(other);
                    Expect(StyleSelected(shell, other), "Settings reflects a style change while open");
                    _app.ApplyMode(mode);
                }
            }
            Click(shell, "Navcombat");
            Click(shell, "ZoneForest");
            await Shot($"combat_forest_{style}");
            ExpectReadable(shell, "Content", $"combat forest ({style})");
            ExpectReadable(shell, "CombatStatus", $"Combat account check card ({style})");
            foreach (var (zone, _) in CombatPanel.Zones)
            {
                ExpectReadable(shell, "ZoneCard_" + zone, $"{CombatPanel.ZoneName(zone)} zone card ({style})");
                ExpectReadable(shell, "ZoneDetails_" + zone, $"{CombatPanel.ZoneName(zone)} zone description ({style})", inset: 4f);
                if (shell.FindChild("ZoneIcon_" + zone, recursive: true, owned: false) is ZoneIcon icon)
                {
                    ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{CombatPanel.ZoneName(zone)} zone icon ({style})");
                    ExpectReadableMark(icon, icon.AccentColor, icon.AccentBackgroundColor,
                        $"{CombatPanel.ZoneName(zone)} zone icon detail ({style})", minimumContrast: 3f);
                }
                else Expect(false, $"{CombatPanel.ZoneName(zone)} zone icon ({style}): nothing rendered to measure");
            }
            ExpectReadableButtons(shell, $"Combat ({style})");
            await ExpectIconCadence(CombatPanel.Zones.Select(z => shell.FindChild("ZoneIcon_" + z.Zone, recursive: true, owned: false) as Control).ToArray(),
                CombatPanel.Zones.Length, $"Combat zone icons ({style})");
            await ExpectMotionCadence($"Combat forest ({style})", outdoorSnow: mode == ShellMode.Night);
            await CombatFights(shell, style);
            Click(shell, "ZoneMountain");
            await Frames();
            Expect(_app.Backdrop.Scene == BackdropScene.Combat && _app.Backdrop.Zone == BackdropZone.Mountain &&
                shell.FindChild("ZoneMountain", recursive: true, owned: false) is Button { ButtonPressed: true, Text: "Previewing" } &&
                shell.FindChild("ZoneForest", recursive: true, owned: false) is Button { ButtonPressed: false, Text: "Preview" },
                $"combat zone preview selects and shows the mountain pass ({style})");
            var forestCard = shell.FindChild("ZoneCard_Forest", recursive: true, owned: false) as Control;
            var mountainCard = shell.FindChild("ZoneCard_Mountain", recursive: true, owned: false) as Control;
            Expect(forestCard != null && mountainCard != null && Mathf.IsEqualApprox(forestCard.Size.Y, mountainCard.Size.Y),
                $"preview cards stay aligned after switching ({style})");
            await Shot($"combat_mountain_{style}");
            ExpectReadable(shell, "Content", $"combat mountain ({style})");
            ExpectReadable(shell, "CombatStatus", $"combat status card ({style})");
            ExpectReadable(shell, "ZoneCard_Mountain", $"selected Mountain zone card ({style})");
            await ExpectMotionCadence($"Combat mountain ({style})", outdoorSnow: mode == ShellMode.Night);
            Click(shell, "ZoneForest");
            Click(shell, "Navresearch");
            var researchScroll = (ScrollContainer)shell.FindChild("ResearchScroll", recursive: true, owned: false);
            researchScroll.ScrollVertical = 0;
            await Shot($"research_scene_{style}");
            ExpectReadable(shell, "Content", $"Research ({style})");
            ExpectReadable(shell, "Detail", $"Research details ({style})");
            ExpectReadable(shell, "ResearchDesk", $"Research desk ({style})");
            foreach (var tech in ResearchTree.Techs)
            {
                var card = (Control)shell.FindChild("TechCard_" + tech.Id, recursive: true, owned: false);
                if (!researchScroll.GetGlobalRect().Grow(1f).Encloses(card.GetGlobalRect()))
                {
                    researchScroll.EnsureControlVisible(card);
                    await Shot($"research_scrolled_{style}");
                }
                Expect(researchScroll.GetGlobalRect().Grow(1f).Encloses(card.GetGlobalRect()), $"{tech.Name} card is fully shown ({style})");
                ExpectReadable(shell, "TechCard_" + tech.Id, $"{tech.Name} card ({style})");
                ExpectReadable(shell, "TechDetails_" + tech.Id, $"{tech.Name} cost and time inset ({style})", inset: 4f);
                ExpectReadable(shell, "TechBadge_" + tech.Id, $"{tech.Name} status badge ({style})", inset: 4f);
                if (shell.FindChild("TechIcon_" + tech.Id, recursive: true, owned: false) is TechIcon icon)
                {
                    ExpectReadableMark(icon, icon.KeyColor, icon.WellColor, $"{tech.Name} icon ({style})");
                    if (icon.Kind == TechIcon.Motif.Banner)
                        ExpectReadableMark(icon, TechIcon.BannerStitch, icon.KeyColor, $"{tech.Name} banner stitching ({style})");
                    if (icon.Kind == TechIcon.Motif.Quill)
                        ExpectReadableMark(icon, TechIcon.Ink, TechIcon.Parchment, $"{tech.Name} scroll ink ({style})");
                    if (icon.Kind == TechIcon.Motif.Lens)
                        ExpectReadableMark(icon, TechIcon.Beacon, TechIcon.Parchment, $"{tech.Name} map beacon ({style})");
                }
                else Expect(false, $"{tech.Name} icon ({style}): nothing rendered to measure");
            }
            ExpectReadableButtons(shell, $"Research ({style})");
            await ExpectIconCadence(ResearchTree.Techs.Select(t => shell.FindChild("TechIcon_" + t.Id, recursive: true, owned: false) as Control).ToArray(),
                ResearchTree.Techs.Count, $"Research icons ({style})");
            if (mode == ShellMode.Night)
                await ExpectMotionCadence("Research (Snowy night)", outdoorSnow: false);
        }
        Expect(_app.Api.RequestsStarted == requests && shell.View.ConfirmedAtMs == confirmed &&
            shell.View.Have("Food") == food && shell.Combat.ConfirmedAtMs == combat && shell.Skills.ConfirmedAtMs == skills &&
            shell.Guild.ConfirmedAtMs == guild && shell.Quests.ConfirmedAtMs == quests &&
            shell.Events.ConfirmedAtMs == events && shell.Map.ConfirmedAtMs == map && shell.Settings.ConfirmedAtMs == settings && shell.Character.ConfirmedAtMs == character && !shell.Busy,
            "switching backgrounds sends nothing and keeps the confirmed view");
        Click(shell, "Navhome");
    }

    private static bool StyleSelected(AppShell shell, ShellMode mode) =>
        shell.FindChild("StyleDay", recursive: true, owned: false) is Button day &&
        shell.FindChild("StyleNight", recursive: true, owned: false) is Button night &&
        day.ButtonPressed == (mode == ShellMode.Day) && night.ButtonPressed == (mode == ShellMode.Night) &&
        day.Text == (mode == ShellMode.Day ? "Day · active" : "Day") &&
        night.Text == (mode == ShellMode.Night ? "Snowy night · active" : "Snowy night") &&
        day.ThemeTypeVariation == "StyleChoice" && night.ThemeTypeVariation == "StyleChoice" &&
        shell.FindChild("StyleCurrentNote", recursive: true, owned: false) is Label { Visible: true } note &&
        note.Text == SettingsPanel.CurrentStyleNote(mode) &&
        note.Text.Contains(SettingsPanel.StyleName(mode), StringComparison.Ordinal) &&
        day.GetThemeStylebox("pressed") is StyleBoxFlat { BorderWidthTop: 2 } pressed &&
        pressed.BorderColor == ShellTheme.BrightGold;

    /// <summary>Sample the rendered panel's inner margins, where the backdrop is visible through the fill.</summary>
    private void ExpectReadableSkillProgress(AppShell shell, SkillsView.Skill skill, string style)
    {
        if (_lastShot == null ||
            shell.FindChild("SkillXp" + skill.Kind, recursive: true, owned: false) is not ProgressBar bar ||
            shell.FindChild("SkillXpText" + skill.Kind, recursive: true, owned: false) is not Label xp ||
            shell.FindChild("SkillLevel" + skill.Kind, recursive: true, owned: false) is not Label progress ||
            shell.FindChild("SkillProgress" + skill.Kind, recursive: true, owned: false) is not Label unavailable ||
            shell.FindChild("SkillDetails" + skill.Kind, recursive: true, owned: false) is not PanelContainer inset ||
            inset.GetThemeStylebox("panel") is not StyleBoxFlat insetStyle || bar.GetThemeStylebox("fill") is not StyleBoxFlat fill)
        {
            Expect(false, $"{skill.Name} XP ({style}): no track or labels to measure");
            return;
        }

        var rect = bar.GetGlobalRect();
        var viewport = GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(_lastShot.GetWidth() / viewport.X, _lastShot.GetHeight() / viewport.Y);
        int x = Mathf.FloorToInt(rect.GetCenter().X * scale.X);
        int top = Mathf.FloorToInt(rect.Position.Y * scale.Y);
        int center = Mathf.FloorToInt(rect.GetCenter().Y * scale.Y);
        // The top edge can land on a fractional pixel when the bar is centered beside its label.
        float rim = Mathf.Max(Luminance(_lastShot.GetPixel(x, top)), Luminance(_lastShot.GetPixel(x, top + 1)));
        float track = Luminance(_lastShot.GetPixel(x, center));
        float insetFill = Luminance(insetStyle.BgColor);
        float rimContrast = (rim + 0.05f) / (Mathf.Max(track, insetFill) + 0.05f);
        float fillContrast = (Luminance(fill.BgColor) + 0.05f) / (track + 0.05f);
        float labelLight = Mathf.Min(Luminance(unavailable.GetThemeColor("font_color")),
            Mathf.Min(Luminance(xp.GetThemeColor("font_color")), Luminance(progress.GetThemeColor("font_color"))));
        float labelContrast = (labelLight + 0.05f) / (insetFill + 0.05f);
        Expect(bar.Value == 0 && rect.Size.X >= 120f && rect.Size.Y >= 12f && rimContrast >= 3f && fillContrast >= 3f && labelContrast >= 4.5f,
            $"{skill.Name} XP ({style}): rim {rimContrast:0.0}:1, fill palette {fillContrast:0.0}:1, text {labelContrast:0.0}:1");
    }

    private void ExpectReadable(Control screen, string panelName, string what, float inset = 9f, Rect2? clip = null)
    {
        if (_lastShot == null || screen.FindChild(panelName, recursive: true, owned: false) is not Control panel)
        {
            Expect(false, $"{what}: no rendered panel to measure");
            return;
        }
        var view = GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(_lastShot.GetWidth() / view.X, _lastShot.GetHeight() / view.Y);
        var r = panel.GetGlobalRect().Grow(-inset);
        float worstBg = 0f;
        void Sample(float x, float y)
        {
            if (clip is Rect2 bounds && !bounds.HasPoint(new Vector2(x, y))) return;
            int px = (int)(x * scale.X), py = (int)(y * scale.Y);
            if (px >= 0 && py >= 0 && px < _lastShot.GetWidth() && py < _lastShot.GetHeight())
                worstBg = Mathf.Max(worstBg, Luminance(_lastShot.GetPixel(px, py)));
        }
        for (float x = r.Position.X; x <= r.End.X; x += 4)
        {
            Sample(x, r.Position.Y);
            Sample(x, r.End.Y);
        }
        for (float y = r.Position.Y; y <= r.End.Y; y += 4)
        {
            Sample(r.Position.X, y);
            Sample(r.End.X, y);
        }
        var dim = screen.GetThemeColor("font_color", "Dim");
        float ratio = (Luminance(dim) + 0.05f) / (worstBg + 0.05f);
        Expect(worstBg > 0f && ratio >= 7f, $"{what}: sampled panel contrast {ratio:0.0}:1");
    }

    /// <summary>
    /// The Multiplayer readiness checklist is fixed: one row per <see cref="MultiplayerReadiness.Items"/> entry, in order,
    /// with the same title, status, colour and tooltip whatever the server replied, and the required pieces present.
    /// </summary>
    private void ExpectReadiness(Control screen, string where)
    {
        var card = screen.FindChild("MultiplayerReadiness", recursive: true, owned: false) as Control;
        bool rows = card is { Visible: true } && MultiplayerReadiness.Items.Length >= 5;
        foreach (var item in MultiplayerReadiness.Items)
        {
            var row = card?.FindChild("Readiness_" + item.Id, recursive: true, owned: false) as Control;
            var title = row?.FindChild("ReadinessTitle_" + item.Id, recursive: true, owned: false) as Label;
            var status = row?.FindChild("ReadinessStatus_" + item.Id, recursive: true, owned: false) as Label;
            var dot = row?.FindChild("ReadinessDot_" + item.Id, recursive: true, owned: false) as ColorRect;
            rows &= row is { Visible: true } && title?.Text == item.Title &&
                title.AutowrapMode != TextServer.AutowrapMode.Off && status?.Text == item.Status &&
                status.ThemeTypeVariation == (item.Ready ? "Good" : "Warn") &&
                dot?.Color == (item.Ready ? ShellTheme.Good : ShellTheme.Warn) &&
                row.TooltipText.Contains(item.Detail, StringComparison.Ordinal);
        }
        bool Has(string id, bool ready) => MultiplayerReadiness.Items.Any(i => i.Id == id && i.Ready == ready);
        Expect(rows && Has("server", true) && Has("status", true) && Has("guild", true) && Has("roster", true) && Has("board", true) &&
            Has("banner", true) && Has("identity", true) && Has("discord", true) &&
            card.FindChild("ReadinessSummary", recursive: true, owned: false) is Label { Text: var summary } &&
            summary == MultiplayerReadiness.Summary &&
            card.FindChild("ReadinessNote", recursive: true, owned: false) is Label { Text: MultiplayerReadiness.Note },
            $"Multiplayer readiness checklist ({where}) lists every piece with its fixed Ready / Needs server change status");
    }

    /// <summary>The banner is fixed text: same headline, body and old-client note before sign-in and after server replies.</summary>
    private void ExpectNewClientBanner(Control screen, string where)
    {
        var banner = screen.FindChild("NewClientBanner", recursive: true, owned: false) as NewClientBanner;
        var head = banner?.FindChild("NewClientHeadline", recursive: true, owned: false) as Label;
        var body = banner?.FindChild("NewClientBody", recursive: true, owned: false) as Label;
        var note = banner?.FindChild("NewClientOldNote", recursive: true, owned: false) as Label;
        var open = banner?.FindChild("NewClientOpenOld", recursive: true, owned: false) as Button;
        Expect(banner is { Visible: true } &&
            head is { Visible: true } && head.Text == NewClientBanner.Headline &&
            head.AutowrapMode != TextServer.AutowrapMode.Off &&
            body is { Visible: true } && body.Text == NewClientBanner.Body &&
            note is { Visible: true } && note.Text == NewClientBanner.OldClientNote &&
            !note.Text.Contains(LiveIp, StringComparison.Ordinal) && !banner.TooltipText.Contains(LiveIp, StringComparison.Ordinal) &&
            !open.TooltipText.Contains(LiveIp, StringComparison.Ordinal) &&
            open is { Disabled: false },
            $"New client banner ({where}) names the new client and how to reach the old web client");
    }

    private void ExpectReadableButtons(Control screen, string style)
    {
        float lowest = float.PositiveInfinity;
        foreach (string type in new[] { "Button", "Primary", "Danger", "Sidebar", "ZoneButton", "StyleChoice" })
            foreach (var (state, font) in new[] { ("normal", "font_color"), ("hover", "font_hover_color"), ("pressed", "font_pressed_color") })
            {
                var fill = (StyleBoxFlat)screen.GetThemeStylebox(state, type);
                var panel = (StyleBoxFlat)screen.GetThemeStylebox("panel", "SideBar");
                Color background = panel.BgColor.Lerp(fill.BgColor, fill.BgColor.A);
                float text = Luminance(screen.GetThemeColor(font, type));
                lowest = Mathf.Min(lowest, (text + 0.05f) / (Luminance(background) + 0.05f));
            }
        Expect(lowest >= 4.5f, $"{style}: enabled button labels {lowest:0.0}:1 or better");
    }

    /// <summary>
    /// The weather layer is the shell's own: it exists, is held at Clear for the check, the clock schedule is stable and
    /// reaches every state, each state shows on Home in both styles (rain and snow animate outdoors, Clear and Clouds
    /// stay still, rain replaces the night snow), indoor scenes get no rain, nothing is sent, and no button anywhere lets
    /// the player change it.
    /// </summary>
    private async Task Weather(AppShell shell)
    {
        var weather = _app.GetNodeOrNull<WeatherLayer>("Weather");
        Expect(weather != null && _app.Weather == weather && weather.Pinned && weather.Kind == WeatherKind.Clear,
            "weather layer exists and is held at Clear for the check");
        if (weather == null) return;
        var snow = _app.GetNode<SnowLayer>("Snow");
        var seen = new System.Collections.Generic.HashSet<WeatherKind>();
        bool stable = true;
        for (long slot = 0; slot < 200; slot++)
        {
            seen.Add(WeatherLayer.ForSlot(slot));
            stable &= WeatherLayer.ForSlot(slot) == WeatherLayer.ForTime(slot * WeatherLayer.SlotSeconds + 7);
        }
        Expect(seen.Count == 4 && stable, $"weather clock reaches all four states and is the same on every call ({seen.Count} seen)");
        Expect(WeatherLayer.DropCount >= 150 && WeatherLayer.FlakeCount >= 100 &&
            WeatherLayer.VeilAlpha(ShellMode.Day) >= 0.35f && WeatherLayer.VeilAlpha(ShellMode.Night) >= 0.35f,
            $"stronger weather: {WeatherLayer.DropCount} rain streaks, {WeatherLayer.FlakeCount} snowflakes, veil " +
            $"{WeatherLayer.VeilAlpha(ShellMode.Day):0.00} by Day / {WeatherLayer.VeilAlpha(ShellMode.Night):0.00} at night");
        var modeBefore = _app.Mode;
        int requests = _app.Api.RequestsStarted;
        Click(shell, "Navhome");
        await Frames();
        foreach (var mode in new[] { ShellMode.Day, ShellMode.Night })
        {
            _app.ApplyMode(mode);
            string style = mode == ShellMode.Day ? "day" : "night";
            string label = mode == ShellMode.Day ? "Day" : "Snowy night";
            Image clearShot = null;
            foreach (var kind in new[] { WeatherKind.Clear, WeatherKind.Clouds, WeatherKind.Rain, WeatherKind.Snow })
            {
                weather.Pin(kind);
                await Frames();
                bool falling = kind is WeatherKind.Rain or WeatherKind.Snow;
                bool nightSnow = mode == ShellMode.Night && kind != WeatherKind.Rain;
                Expect(weather.Kind == kind && weather.Visible && weather.Mode == mode && weather.Outdoor &&
                    weather.IsProcessing() == falling && snow.IsProcessing() == nightSnow,
                    $"Home weather {kind} ({label}): {(falling ? "animates" : "still")}, night snow {(nightSnow ? "on" : "off")}");
                await Shot($"weather_{kind.ToString().ToLowerInvariant()}_{style}");
                ExpectReadable(shell, "Content", $"Home under {kind} ({label})");
                ExpectReadable(shell, "ServerLink", $"multiplayer status line under {kind} ({label})", inset: 4f);
                ExpectReadableResources(shell, $"{label}, {kind}");
                if (kind == WeatherKind.Clear) clearShot = _lastShot;
                else if (clearShot != null)
                {
                    float change = ScreenChange(shell, clearShot, _lastShot);
                    Expect(change >= 0.012f, $"{kind} is easy to see against Clear on Home ({label}): mean backdrop change {change:0.000}");
                }
            }
        }
        Click(shell, "Navresearch");
        await Frames();
        weather.Pin(WeatherKind.Rain);
        await Frames();
        Expect(weather.Kind == WeatherKind.Rain && !weather.Outdoor && !weather.IsProcessing(),
            "indoor scenes show the rain veil only, with no falling rain");
        Click(shell, "Navsettings");
        await Frames();
        bool toggle = false;
        void Scan(Node n)
        {
            if (n is BaseButton b && ((b is Button { Text: var t } && t.Contains("weather", StringComparison.OrdinalIgnoreCase)) ||
                b.Name.ToString().Contains("weather", StringComparison.OrdinalIgnoreCase)))
                toggle = true;
            foreach (var c in n.GetChildren()) Scan(c);
        }
        Scan(shell);
        Expect(!toggle, "no player control changes the weather (system-driven)");
        weather.Pin(WeatherKind.Clear);
        _app.ApplyMode(modeBefore);
        Click(shell, "Navhome");
        await Frames();
        Expect(_app.Api.RequestsStarted == requests && weather.Kind == WeatherKind.Clear && !weather.IsProcessing(),
            "weather sends nothing and returns to Clear");

        var broken = new WeatherLayer { Name = "BrokenWeather", ClockSource = () => throw new InvalidOperationException("clock unavailable") };
        AddChild(broken);
        try
        {
            await Frames();
            Expect(broken.Kind == WeatherKind.Clear && broken.FallbackActive && !broken.IsProcessing(),
                "a weather controller failure falls back cleanly to Clear");
        }
        finally
        {
            RemoveChild(broken);
            broken.QueueFree();
        }
    }

    /// <summary>Mean per-pixel luminance difference between two screenshots of the same screen, sampled every 2 px over
    /// the open backdrop only (the gutters around the top bar, sidebar, content and bottom bar), where weather shows.</summary>
    private float ScreenChange(AppShell shell, Image a, Image b)
    {
        if (a == null || b == null || a.GetSize() != b.GetSize()) return 0f;
        var covered = new[] { "TopBar", "Sidebar", "Content", "Detail", "BottomBar" }
            .Select(n => shell.FindChild(n, recursive: true, owned: false) as Control)
            .Where(c => c != null && c.IsVisibleInTree())
            .Select(c => c.GetGlobalRect())
            .ToArray();
        var view = GetViewport().GetVisibleRect().Size;
        var scale = new Vector2(a.GetWidth() / view.X, a.GetHeight() / view.Y);
        double sum = 0;
        int n = 0;
        for (float y = 0; y < view.Y; y += 2)
            for (float x = 0; x < view.X; x += 2)
            {
                var point = new Vector2(x, y);
                if (covered.Any(rect => rect.HasPoint(point))) continue;
                int px = (int)(x * scale.X), py = (int)(y * scale.Y);
                sum += Math.Abs(Luminance(a.GetPixel(px, py)) - Luminance(b.GetPixel(px, py)));
                n++;
            }
        return n > 0 ? (float)(sum / n) : 0f;
    }

    /// <summary>
    /// Checks the generated loops and one-shots, their playback, and the saved Volume in both styles.
    /// The wind follows outdoor scenes and the water follows Map / Board. Sends nothing and restores the volume.
    /// </summary>
    private async Task Sound(AppShell shell)
    {
        var audio = _app.Audio;
        var ambient = audio?.Ambient;
        var mapWater = audio?.MapWater;
        var click = audio?.Click;
        var actions = new[]
        {
            (Cue: ShellActionSound.Train, Player: audio?.Train, Gain: ShellAudio.TrainGain),
            (Cue: ShellActionSound.Build, Player: audio?.Build, Gain: ShellAudio.BuildGain),
            (Cue: ShellActionSound.War, Player: audio?.War, Gain: ShellAudio.WarGain),
        };
        static bool Generated(AudioStreamPlayer player, AudioStreamWav.LoopModeEnum loopMode, int maxBytes) =>
            player is { Stream: AudioStreamWav wav } && player.IsInsideTree() &&
            wav.LoopMode == loopMode && wav.Format == AudioStreamWav.FormatEnum.Format16Bits &&
            wav.MixRate == ShellAudio.MixRate && !wav.Stereo &&
            wav.Data is { Length: > 0 } data && data.Length <= maxBytes && data.Any(sampleByte => sampleByte != 0);
        const AudioStreamWav.LoopModeEnum loop = AudioStreamWav.LoopModeEnum.Forward;
        const AudioStreamWav.LoopModeEnum once = AudioStreamWav.LoopModeEnum.Disabled;
        bool streamsReady = Generated(ambient, loop, 400_000) && Generated(mapWater, loop, 400_000) && Generated(click, once, 10_000);
        Expect(audio != null && _app.GetNodeOrNull<ShellAudio>("Audio") == audio &&
            streamsReady && !Equals(ambient.Stream, mapWater.Stream), "separate generated wind and water loops and a wooden click exist");
        foreach (var (cue, player, _) in actions)
            Expect(Generated(player, once, ShellAudio.MixRate), $"the {cue} cue has a short generated one-shot stream");
        if (!streamsReady || actions.Any(action => !Generated(action.Player, once, ShellAudio.MixRate))) return;
        Expect(actions.Select(action => action.Player.Stream).Distinct().Count() == actions.Length,
            "the three action cues have separate streams");
        bool GainAt(AudioStreamPlayer player, float gain, int volume) =>
            Mathf.IsEqualApprox(player.VolumeDb, ShellAudio.ToDb(ShellAudio.Gain(gain, volume)));
        int requests = _app.Api.RequestsStarted;
        int failures = audio.Failures;
        int volumeBefore = _app.Session.Volume;
        string file = _app.Session.FilePath;

        // The saved volume is what the sound starts at: the shell applies it before its first screen.
        Expect(audio.Volume == _app.Session.Volume, $"the sound runs at the saved volume ({audio.Volume}%)");
        _app.SetVolume(35);
        var fresh = new ShellAudio { Name = "AudioProbe" };
        AddChild(fresh);
        fresh.SetVolume(ShellSession.Load(file).Volume);
        Expect(fresh.Volume == 35 && GainAt(fresh.Click, ShellAudio.ClickGain, 35) &&
            GainAt(fresh.Train, ShellAudio.TrainGain, 35) && GainAt(fresh.Build, ShellAudio.BuildGain, 35) &&
            GainAt(fresh.War, ShellAudio.WarGain, 35) && !fresh.Ambient.Playing && !fresh.MapWater.Playing && !fresh.Click.Playing,
            "a shell opening with a saved volume of 35% sets its players to 35% before any sound plays");
        RemoveChild(fresh);
        fresh.QueueFree();

        // Home is outdoors: the ambient plays and fades in.
        shell.Open("home");
        ulong from = Time.GetTicksMsec();
        while (audio.Fade < 1f && Time.GetTicksMsec() - from < 4000) await Frames(1);
        Expect(audio.Outdoor && ambient.Playing && !ambient.StreamPaused && audio.Fade >= 0.999f && !mapWater.Playing,
            "the wind plays on Home (outdoors) and the Map water is off");

        // The existing slider drives each player's gain.
        shell.Open("settings");
        await Frames();
        var slider = shell.FindChild("SettingsVolume", recursive: true, owned: false) as HSlider;
        Expect(slider != null, "Settings has the Volume slider");
        if (slider == null) return;
        slider.Value = 100;
        await Frames();
        float clickFull = click.VolumeDb;
        shell.Open("map");
        await Frames();
        Expect(mapWater.Playing && GainAt(mapWater, ShellAudio.MapWaterGain, 100) &&
            ShellAudio.MapWaterGain < ShellAudio.AmbientGain, "Map / Board starts a quieter ambient layer at 100% volume");
        foreach (var (cue, player, gain) in actions)
            Expect(GainAt(player, gain, 100), $"the {cue} cue uses its full gain at 100% volume");

        shell.Open("settings");
        slider.Value = 40;
        await Frames();
        float clickMid = click.VolumeDb;
        Expect(audio.Volume == 40 && clickMid < clickFull && !ShellAudio.IsSilent(click) &&
            Mathf.IsEqualApprox(clickFull, ShellAudio.ToDb(ShellAudio.ClickGain)) &&
            Mathf.IsEqualApprox(clickMid, ShellAudio.ToDb(ShellAudio.Gain(ShellAudio.ClickGain, 40))),
            $"moving the Volume slider changes the sound volume (click {clickFull:0.0} dB at 100% → {clickMid:0.0} dB at 40%)");

        // Settings is indoors: the ambient fades out and pauses.
        from = Time.GetTicksMsec();
        while (audio.Fade > 0f && Time.GetTicksMsec() - from < 4000) await Frames(1);
        await Frames();
        Expect(!audio.Outdoor && audio.Fade <= 0f && ShellAudio.IsSilent(ambient) && ambient.StreamPaused,
            "the ambient fades out and pauses on Settings (indoors)");

        shell.Open("map");
        await Frames();
        Expect(mapWater.Playing && GainAt(mapWater, ShellAudio.MapWaterGain, 40) && !ShellAudio.IsSilent(mapWater),
            "the Map / Board layer follows the slider to 40%");
        foreach (var (cue, player, gain) in actions)
        {
            audio.PlayAction(cue);
            Expect(player.Playing && GainAt(player, gain, 40) && !ShellAudio.IsSilent(player),
                $"the {cue} cue plays at the scaled 40% gain");
            player.Stop();
        }
        shell.Open("skills");
        await Frames();
        Expect(audio.Outdoor && ambient.Playing && !mapWater.Playing && ShellAudio.IsSilent(mapWater),
            "leaving Map / Board for Skills stops the water even though they share a backdrop");

        // Any button press plays the click.
        shell.Open("home");
        from = Time.GetTicksMsec();
        while (audio.Fade < 1f && Time.GetTicksMsec() - from < 4000) await Frames(1);
        float ambientMid = ambient.VolumeDb;
        Expect(Mathf.IsEqualApprox(ambientMid, ShellAudio.ToDb(ShellAudio.Gain(ShellAudio.AmbientGain, 40))) && !ShellAudio.IsSilent(ambient),
            $"the ambient follows the slider too ({ambientMid:0.0} dB at 40%)");
        var nav = shell.FindChild("Navhome", recursive: true, owned: false) as Button;
        int clicks = audio.Clicks;
        nav?.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames();
        Expect(nav != null && audio.Clicks == clicks + 1 && click.Playing, "pressing a button plays the click");

        // Volume 0: the loops and one-shots are silent, and a press makes no sound.
        _app.SetVolume(0);
        await Frames();
        click.Stop();
        clicks = audio.Clicks;
        nav?.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames();
        Expect(audio.Volume == 0 && ShellAudio.IsSilent(ambient) && ShellAudio.IsSilent(click) &&
            audio.Clicks == clicks + 1 && !click.Playing,
            $"at volume 0 the sounds are silent (ambient {ambient.VolumeDb:0} dB, click {click.VolumeDb:0} dB; a press plays nothing)");
        shell.Open("map");
        await Frames();
        Expect(ShellAudio.IsSilent(mapWater), "the Map / Board layer is silent at 0% volume");
        foreach (var (cue, player, _) in actions)
        {
            audio.PlayAction(cue);
            Expect(ShellAudio.IsSilent(player) && !player.Playing, $"the {cue} cue is skipped at 0% volume");
        }

        var modeBefore = _app.Mode;
        shell.Open("settings");
        await Frames();
        var volNote = shell.FindChild("SettingsVolumeNote", recursive: true, owned: false) as Label;
        Expect(volNote != null && !volNote.Visible, "SettingsVolumeNote is hidden when audio is healthy");
        _app.ApplyMode(ShellMode.Night);
        _app.SetVolume(55);
        await Frames();
        shell.Open("map");
        await Frames();
        Expect(audio.Volume == 55 && GainAt(click, ShellAudio.ClickGain, 55) && GainAt(mapWater, ShellAudio.MapWaterGain, 55) &&
            actions.All(action => GainAt(action.Player, action.Gain, 55)),
            "the slider applies to the Map layer and one-shots in Snowy night as well as Day");
        shell.Open("settings");
        audio.Unavailable = true;
        audio.StatusNote = ShellAudio.MissingNote;
        shell.Open("settings");
        await Frames();
        Expect(volNote != null && volNote.Visible && volNote.Text == ShellAudio.MissingNote,
            "Settings shows a short warning note when audio is unavailable");
        audio.Unavailable = false;
        audio.StatusNote = "";
        _app.ApplyMode(modeBefore);

        var missing = new ShellAudio { Name = "MissingAudio", AmbientSource = () => null };
        AddChild(missing);
        await Frames();
        Expect(missing.Unavailable && missing.StatusNote == ShellAudio.MissingNote && missing.Ambient == null,
            "a missing sound stream marks audio unavailable with a short note instead of crashing");
        RemoveChild(missing);
        missing.QueueFree();

        var missingExtra = new ShellAudio { Name = "MissingExtraAudio", MapWaterSource = () => null, WarSource = () => null };
        AddChild(missingExtra);
        await Frames();
        Expect(missingExtra.Unavailable && missingExtra.StatusNote == ShellAudio.MissingNote &&
            missingExtra.Ambient == null && missingExtra.MapWater == null && missingExtra.War == null,
            "a missing Map water or action cue also marks audio unavailable with a short note instead of crashing");
        RemoveChild(missingExtra);
        missingExtra.QueueFree();

        _app.SetVolume(volumeBefore);
        await Frames();
        Expect(audio.Volume == volumeBefore && audio.Failures == failures && audio.Failures == 0,
            $"the sound reports no errors, and the volume is back to {volumeBefore}%");
        Expect(_app.Api.RequestsStarted == requests, "the sound sends no request");
    }

    /// <summary>
    /// Settings → Player controls: Volume (0–100, stored only), Language (English plus placeholders, saved; the shell stays
    /// English) and Window mode (switches the real window and is saved). All three read back from the session file,
    /// send nothing, leave the weather alone, and stay readable in both styles. Restores the window afterwards.
    /// </summary>
    private async Task PlayerControls(AppShell shell)
    {
        var weather = _app.Weather;
        var weatherBefore = weather?.Kind;
        int requests = _app.Api.RequestsStarted;
        var modeBefore = _app.Mode;
        shell.Open("settings");
        await Frames();
        var card = shell.FindChild("SettingsControls", recursive: true, owned: false) as Control;
        var volume = shell.FindChild("SettingsVolume", recursive: true, owned: false) as HSlider;
        var volumeText = shell.FindChild("SettingsVolumeValue", recursive: true, owned: false) as Label;
        var language = shell.FindChild("SettingsLanguage", recursive: true, owned: false) as OptionButton;
        var languageNote = shell.FindChild("SettingsLanguageNote", recursive: true, owned: false) as Label;
        var window = shell.FindChild("SettingsWindowMode", recursive: true, owned: false) as OptionButton;
        var windowNote = shell.FindChild("SettingsWindowNote", recursive: true, owned: false) as Label;
        Expect(card is { Visible: true } && volume != null && volumeText != null && language != null && window != null &&
            languageNote != null && windowNote != null && card.IsVisibleInTree(),
            "Settings shows a Player controls card with Volume, Language and Window mode");
        if (card == null || volume == null || volumeText == null || language == null || window == null || languageNote == null || windowNote == null)
            return;
        string file = _app.Session.FilePath;
        Expect(volume.MinValue == 0 && volume.MaxValue == 100 && volume.Step == 1 &&
            (int)volume.Value == _app.Session.Volume && volumeText.Text == PlayerOptions.VolumeText(_app.Session.Volume) &&
            language.ItemCount == PlayerOptions.Languages.Length && language.GetItemText(0) == "English" &&
            language.GetItemText(1).EndsWith("(soon)", StringComparison.Ordinal) &&
            language.Selected == PlayerOptions.LanguageIndex(_app.Session.Language) &&
            window.ItemCount == 3 && window.GetItemText(0) == "Windowed" && window.GetItemText(1) == "Fullscreen" &&
            window.GetItemText(2) == "Borderless" && window.Selected == PlayerOptions.WindowIndex(_app.Session.WindowMode) &&
            new ShellSession().Volume == PlayerOptions.DefaultVolume && new ShellSession().Language == "en" &&
            new ShellSession().WindowMode == PlayerOptions.Windowed,
            $"Player controls show the saved values (volume {volumeText.Text}, {language.GetItemText(language.Selected)}, " +
            $"{window.GetItemText(window.Selected)}); a fresh install starts at 80%, English, Windowed");

        // Volume: the slider saves and shows the percentage; out-of-range values clamp.
        int volumeBefore = _app.Session.Volume;
        volume.Value = 35;
        await Frames();
        Expect(_app.Session.Volume == 35 && volumeText.Text == "35%" && ShellSession.Load(file).Volume == 35,
            "moving the Volume slider shows 35% and saves it");
        _app.SetVolume(140);
        bool high = ShellSession.Load(file).Volume == 100;
        _app.SetVolume(-5);
        bool low = ShellSession.Load(file).Volume == 0;
        Expect(high && low, "volume clamps to 0–100 when saved");
        _app.SetVolume(volumeBefore);

        // Language: a placeholder is saved, but the shell stays in English.
        string languageBefore = _app.Session.Language;
        language.Select(1);
        language.EmitSignal(OptionButton.SignalName.ItemSelected, 1);
        await Frames();
        Expect(_app.Session.Language == PlayerOptions.Languages[1].Id && ShellSession.Load(file).Language == PlayerOptions.Languages[1].Id &&
            languageNote.Text.Contains("stays in English", StringComparison.Ordinal) &&
            shell.FindChild("Navsettings", recursive: true, owned: false) is Button { Text: var navText } && navText.Contains("Settings", StringComparison.Ordinal),
            $"picking {PlayerOptions.Languages[1].Name} saves it and the shell stays in English");
        language.Select(0);
        language.EmitSignal(OptionButton.SignalName.ItemSelected, 0);
        await Frames();
        Expect(_app.Session.Language == "en" && ShellSession.Load(file).Language == "en" &&
            languageNote.Text.Contains("not wired yet", StringComparison.Ordinal),
            "picking English saves it and notes that translations are not wired yet");
        _app.SetLanguage(languageBefore);

        // The session file rejects nonsense: unknown language and window mode fall back, volume clamps.
        const string probePath = "user://shell_check_controls.json";
        using (var f = FileAccess.Open(probePath, FileAccess.ModeFlags.Write))
            f?.StoreString("{\"volume\": 250, \"language\": \"xx\", \"windowMode\": \"huge\"}");
        var probe = ShellSession.Load(probePath);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(probePath));
        Expect(probe.Volume == 100 && probe.Language == "en" && probe.LanguageFallback &&
            probe.WindowMode == PlayerOptions.Windowed && probe.WindowModeFallback,
            "a bad saved volume, language or window mode is read back as 100%, English and Windowed with fallback flags");
        _app.Session.LanguageFallback = true;
        _app.Session.WindowModeFallback = true;
        shell.Open("settings");
        await Frames();
        Expect(languageNote.ThemeTypeVariation == "Warn" && languageNote.Text.Contains("fell back to English", StringComparison.Ordinal) &&
            windowNote.ThemeTypeVariation == "Warn" && windowNote.Text.Contains("fell back to Windowed", StringComparison.Ordinal),
            "invalid saved language and window mode show short fallback warnings in Settings");
        language.Select(0);
        language.EmitSignal(OptionButton.SignalName.ItemSelected, 0);
        window.Select(0);
        window.EmitSignal(OptionButton.SignalName.ItemSelected, 0);
        await Frames();
        Expect(!_app.Session.LanguageFallback && !_app.Session.WindowModeFallback &&
            languageNote.ThemeTypeVariation == "Dim" && windowNote.ThemeTypeVariation == "Dim",
            "picking a language and window mode clears the fallback warnings");

        // Window mode: each choice switches the real Godot window and is saved; then the window is restored.
        bool hasWindow = DisplayServer.GetName() != "headless";
        var sizeBefore = DisplayServer.WindowGetSize();
        var positionBefore = DisplayServer.WindowGetPosition();
        var godotBefore = DisplayServer.WindowGetMode();
        try
        {
            foreach (var choice in new[] { PlayerOptions.Fullscreen, PlayerOptions.Borderless, PlayerOptions.Windowed })
            {
                int index = PlayerOptions.WindowIndex(choice);
                window.Select(index);
                window.EmitSignal(OptionButton.SignalName.ItemSelected, index);
                var want = PlayerOptions.GodotMode(choice);
                ulong from = Time.GetTicksMsec();
                while (hasWindow && DisplayServer.WindowGetMode() != want && Time.GetTicksMsec() - from < 3000) await Frames(1);
                await Frames(6);
                var actual = DisplayServer.WindowGetMode();
                Expect(_app.Session.WindowMode == choice && ShellSession.Load(file).WindowMode == choice &&
                    (!hasWindow || (actual == want && PlayerOptions.CurrentWindowMode() == choice)) &&
                    windowNote.Text.Contains(PlayerOptions.WindowModes[index].Name, StringComparison.Ordinal),
                    $"Window mode {PlayerOptions.WindowModes[index].Name} switches the window ({actual}) and is saved");
            }
        }
        finally
        {
            DisplayServer.WindowSetMode(godotBefore);
            await Frames(6);
            if (godotBefore == DisplayServer.WindowMode.Windowed)
            {
                DisplayServer.WindowSetSize(sizeBefore);
                DisplayServer.WindowSetPosition(positionBefore);
            }
            await Frames(6);
        }
        Expect(!hasWindow || (DisplayServer.WindowGetMode() == godotBefore && DisplayServer.WindowGetSize() == sizeBefore),
            $"the window is back to {godotBefore} at {sizeBefore.X}×{sizeBefore.Y} after the check");

        // Readable in both styles.
        var scroll = shell.FindChild("SettingsScroll", recursive: true, owned: false) as ScrollContainer;
        foreach (var mode in new[] { ShellMode.Day, ShellMode.Night })
        {
            _app.ApplyMode(mode);
            scroll?.EnsureControlVisible(card);
            await Frames();
            string style = mode == ShellMode.Day ? "day" : "night";
            await Shot($"settings_controls_{style}");
            ExpectReadable(shell, "SettingsControls", $"Settings player controls card ({style})");
        }
        if (scroll != null) scroll.ScrollVertical = 0;
        _app.ApplyMode(modeBefore);

        // Weather stays system-controlled: no control in Settings mentions it, and the controls never moved it.
        bool weatherControl = false;
        void Scan(Node n)
        {
            if (n is Godot.Range or BaseButton)
            {
                string text = n.Name.ToString() + " " + (n as Control)?.TooltipText + " " + (n as Button)?.Text;
                if (n is OptionButton o)
                    for (int i = 0; i < o.ItemCount; i++) text += " " + o.GetItemText(i);
                if (text.Contains("weather", StringComparison.OrdinalIgnoreCase)) weatherControl = true;
            }
            foreach (var c in n.GetChildren()) Scan(c);
        }
        Scan(shell);
        Expect(!weatherControl && weather != null && weather.Kind == weatherBefore,
            "weather stays system-controlled: no Settings control mentions weather, and the player controls leave it alone");
        Expect(_app.Api.RequestsStarted == requests, "the player controls send no request");
        shell.Open("home");
        await Frames();
    }

    private async Task ExpectMotionCadence(string scene, bool outdoorSnow)
    {
        var still = _app.Backdrop.GetNode<Control>("Still");
        var motion = _app.Backdrop.GetNode<Control>("Motion");
        var snow = _app.GetNode<SnowLayer>("Snow");
        int stillDraws = 0, motionDraws = 0, snowDraws = 0;
        void CountStill() => stillDraws++;
        void CountMotion() => motionDraws++;
        void CountSnow() => snowDraws++;
        still.Draw += CountStill;
        motion.Draw += CountMotion;
        snow.Draw += CountSnow;
        ulong from = Time.GetTicksMsec();
        ulong frames = Engine.GetProcessFrames();
        double engineSeconds = 0;
        try
        {
            while (engineSeconds < 1.0)
            {
                await Frames(1);
                engineSeconds += GetProcessDeltaTime();
            }
        }
        finally
        {
            still.Draw -= CountStill;
            motion.Draw -= CountMotion;
            snow.Draw -= CountSnow;
        }
        double seconds = (Time.GetTicksMsec() - from) / 1000.0;
        double budget = Math.Ceiling(engineSeconds * 30) + 1;
        bool snowState = outdoorSnow ? snow.IsProcessing() && snowDraws > 0 && snowDraws <= budget
            : !snow.IsProcessing() && snowDraws == 0;
        double fps = (Engine.GetProcessFrames() - frames) / seconds;
        Expect(stillDraws == 0 && motionDraws > 0 && motionDraws <= budget && snowState,
            $"{scene}: {stillDraws} still, {motionDraws} motion, {snowDraws} outdoor snow redraws over {engineSeconds:0.00}s of engine time ({fps:0} FPS)");
    }

    private static float Luminance(Color c)
    {
        static float Lin(float v) => v <= 0.04045f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * Lin(c.R) + 0.7152f * Lin(c.G) + 0.0722f * Lin(c.B);
    }

    /// <summary>
    /// A Discord sign-in is saved like any other: the one-time-code route hands its token to <see cref="ShellApp.SignedIn"/>,
    /// which writes it to the session file, and the next launch resumes it with GET /me instead of showing sign-in. The
    /// Discord reply is a local fixture (a loopback server has no Discord keys) carrying the real guest token, so the
    /// resume below is a real GET /me. Returns the resumed menu, or null.
    /// </summary>
    private async Task<AppShell> DiscordPersistence(string id, string token)
    {
        var reply = new ApiResult(ApiOutcome.Ok, 200, new JsonObject { ["id"] = id, ["name"] = _app.Session.Name, ["kind"] = "discord" }, "")
        {
            ServerDateMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };
        _app.SignedIn(token, reply, "discord", "POST " + ShellApi.DiscordDesktopPath);
        if (_app.Screen is AppShell viaDiscord) await WaitForIdle(viaDiscord);
        var saved = ShellSession.Load(_app.Session.FilePath);
        var start = ShellApp.StartScreen(saved, ShellServer.Resolve(null, null, saved.SavedUrl).Source);
        Expect(saved.Token == token && saved.Kind == "discord" && saved.AccountId == id && saved.BaseUrl == _url &&
            start == ShellApp.Start.Resume,
            "a Discord sign-in saves its token like a pasted one, so the next launch resumes instead of showing sign-in");
        int before = _app.Api.RequestsStarted;
        await _app.Resume();
        Expect(_app.Screen is AppShell && _app.Api.Token == token && _app.Session.AccountId == id &&
            _app.Api.RequestsStarted > before,
            "the saved Discord token is reused on launch: GET /me confirms it and the menu opens");
        if (_app.Screen is not AppShell resumed) return null;
        await WaitForIdle(resumed);
        return resumed;
    }

    /// <summary>The live server's host, which must never appear in a player-facing label or tooltip.</summary>
    /// The raw IP (from the plain-HTTP alias) is also part of the sslip.io host, so this catches both.
    private static readonly string LiveIp = new Uri(ShellServer.LiveAliases.Length > 0 ? ShellServer.LiveAliases[0] : ShellServer.LiveUrl).Host;

    /// <summary>The top bar names the live server "Live (Oracle)", never its raw address: not in the label, not in the
    /// tooltip, and not on Home. Only Settings → "Address (developer info)" shows it. Builds a hidden second menu with
    /// the live address in the session but the API still on the loopback server, so nothing is sent to the live server;
    /// the throwaway menu is freed and the address restored.</summary>
    private async Task LiveBadge()
    {
        string real = _app.Session.BaseUrl;
        _app.Session.BaseUrl = ShellServer.LiveUrl;
        var live = GD.Load<PackedScene>("res://scenes/shell.tscn").Instantiate<AppShell>();
        live.App = _app;
        live.Visible = false;
        AddChild(live);
        try
        {
            // Not the active screen, so its startup read is dropped on arrival (AppShell checks App.Screen): no waiting.
            await Frames();
            var label = live.FindChild("ServerBadgeLabel", recursive: true, owned: false) as Label;
            var badge = live.FindChild("ServerBadge", recursive: true, owned: false) as Control;
            Expect(label?.Text == "Live (Oracle)" && !label.Text.Contains(LiveIp, StringComparison.Ordinal) &&
                badge?.TooltipText.StartsWith("Live server (Oracle)", StringComparison.Ordinal) == true &&
                !badge.TooltipText.Contains(LiveIp, StringComparison.Ordinal) &&
                _app.Api.BaseUrl == _url,
                $"the live server shows as 'Live (Oracle)' on the top bar, with no raw IP in the label or tooltip ({label?.Text})");
            var home = live.Panel("home");
            var account = home?.FindChild("HomeAccountSummary", recursive: true, owned: false) as Label;
            var link = home?.FindChild("ServerLinkLine", recursive: true, owned: false) as Label;
            var linkBox = home?.FindChild("ServerLink", recursive: true, owned: false) as Control;
            if (home is ShellPanel p) p.OnViewChanged();
            Expect(account?.Text.EndsWith("Live (Oracle)", StringComparison.Ordinal) == true &&
                !account.Text.Contains(LiveIp, StringComparison.Ordinal) &&
                link?.Text.StartsWith("Live server (Oracle)", StringComparison.Ordinal) == true &&
                !link.Text.Contains(LiveIp, StringComparison.Ordinal) &&
                linkBox?.TooltipText.Contains(LiveIp, StringComparison.Ordinal) == false,
                "Home names the live server 'Live (Oracle)' with no raw IP in its account line, multiplayer line or tooltip");
        }
        finally
        {
            RemoveChild(live);
            live.QueueFree();
            _app.Session.BaseUrl = real;
        }
    }

    /// <summary>The top-bar clock: present, in the saved time zone (EST by default), ticking once per wall-clock second,
    /// with EST server time (fixed UTC−5) in its hover text. Switching the zone redraws at once and is saved.</summary>
    private async Task ClockCheck(AppShell shell)
    {
        var summer = new DateTimeOffset(2026, 7, 1, 17, 4, 9, TimeSpan.Zero);
        var winter = new DateTimeOffset(2026, 1, 1, 3, 0, 0, TimeSpan.Zero);
        Expect(ClockZones.ServerTime(summer) == "12:04:09 EST" && ClockZones.ServerTime(winter) == "22:00:00 EST" &&
            ClockZones.Format(summer, ClockZones.Get(ClockZones.EstId)) == "12:04:09 EST" &&
            ClockZones.Format(summer, ClockZones.Get(ClockZones.UtcId)) == "17:04:09 UTC" &&
            ClockZones.Format(summer, ClockZones.Get("india")) == "22:34:09 IST" &&
            ClockZones.Get("nope").Id == ClockZones.EstId && ClockZones.Get(null).Id == ClockZones.EstId &&
            new ShellSession().TimeZone == ClockZones.EstId,
            "clock zones: EST is a fixed UTC−5 in summer and across midnight, other zones convert, unknown ids and a fresh session fall back to EST");
        var probe = new ShellSession { FilePath = "user://shell_check_clock.json", TimeZone = "japan" };
        bool wrote = probe.Save();
        var loadedSession = ShellSession.Load(probe.FilePath);
        string loaded = loadedSession.TimeZone;
        bool validNoFallback = !loadedSession.TimeZoneFallback;
        probe.TimeZone = "Mars/Olympus";
        probe.Save();
        var badZoneSession = ShellSession.Load(probe.FilePath);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(probe.FilePath));
        Expect(wrote && loaded == "japan" && validNoFallback &&
            badZoneSession.TimeZone == ClockZones.EstId && badZoneSession.TimeZoneFallback,
            "the chosen time zone is saved and read back; an invalid saved time zone falls back to EST with TimeZoneFallback");

        if (shell.FindChild("ShellClock", recursive: true, owned: false) is not ShellClock { Visible: true } clock || !clock.IsVisibleInTree())
        {
            Expect(false, "the top bar shows the clock");
            return;
        }
        string startZone = _app.Session.TimeZone;
        _app.SetTimeZone(ClockZones.EstId);
        string first = clock.Text;
        int ticks = clock.Ticks;
        ulong from = Time.GetTicksMsec();
        while (clock.Ticks < ticks + 2 && Time.GetTicksMsec() - from < 4000) await Frames(1);
        Expect(first.EndsWith(" EST", StringComparison.Ordinal) && clock.Text != first && clock.Ticks >= ticks + 2 &&
            Close(clock.Text, ClockZones.ServerOffset),
            $"the top bar clock defaults to EST and updates every second ({first} → {clock.Text})");

        var pacific = ClockZones.Get("us-pacific");
        _app.SetTimeZone(pacific.Id);
        var now = DateTimeOffset.UtcNow;
        string tip = clock.TooltipText;
        Expect(_app.Session.TimeZone == pacific.Id && ShellSession.Load(_app.Session.FilePath).TimeZone == pacific.Id &&
            clock.Zone == pacific && clock.Text.EndsWith(" PT", StringComparison.Ordinal) && Close(clock.Text, pacific.OffsetAt(now)),
            $"the clock shows the selected time zone at once and the choice is saved ({clock.Text})");
        var serverAt = tip.Split('\n')[0];
        Expect(serverAt.StartsWith("Server time: ", StringComparison.Ordinal) && serverAt.Contains(" EST (UTC−5", StringComparison.Ordinal) &&
            Close(serverAt["Server time: ".Length..], ClockZones.ServerOffset) && tip.Contains(pacific.Name, StringComparison.Ordinal),
            $"hovering the clock shows EST server time ({serverAt})");

        // Settings → Clock lists every zone, marks the saved one, and explains an invalid-zone fallback.
        _app.Session.TimeZoneFallback = true;
        shell.Open("settings");
        await Frames();
        var zoneNote = shell.FindChild("SettingsTimeZoneNote", recursive: true, owned: false) as Label;
        Expect(zoneNote != null && zoneNote.Text.Contains("fell back to EST", StringComparison.Ordinal) &&
            zoneNote.ThemeTypeVariation == "Warn",
            "Settings → Clock shows a short fallback message when the saved time zone was invalid");
        _app.SetTimeZone(pacific.Id);
        shell.Open("settings");
        await Frames();
        var picker = shell.FindChild("SettingsTimeZone", recursive: true, owned: false) as OptionButton;
        Expect(picker != null && picker.ItemCount == ClockZones.All.Length && picker.Selected == ClockZones.IndexOf(pacific.Id) &&
            picker.GetItemText(0).StartsWith("EST", StringComparison.Ordinal) &&
            zoneNote != null && zoneNote.ThemeTypeVariation == "Dim" && !zoneNote.Text.Contains("fell back", StringComparison.Ordinal),
            "Settings → Clock lists the time zones (EST first), marks the saved one, and clears the fallback note after selection");
        if (picker != null)
        {
            int utc = ClockZones.IndexOf(ClockZones.UtcId);
            picker.Select(utc);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, utc);
            await Frames();
            Expect(_app.Session.TimeZone == ClockZones.UtcId && clock.Text.EndsWith(" UTC", StringComparison.Ordinal) &&
                clock.TooltipText.StartsWith("Server time: ", StringComparison.Ordinal),
                "picking UTC in Settings → Clock switches the top-bar clock at once; hover still shows EST server time");
        }
        _app.SetTimeZone(startZone);
        shell.Open("home");
        await Frames();

        static bool Close(string shown, TimeSpan offset)
        {
            if (shown.Length < 8 || !TimeSpan.TryParseExact(shown[..8], @"hh\:mm\:ss", null, out var t)) return false;
            var want = DateTimeOffset.UtcNow.ToOffset(offset).TimeOfDay;
            return Math.Abs(((want - t).TotalSeconds % 86400 + 86400 + 43200) % 86400 - 43200) < 3;
        }
    }

    /// <summary>
    /// Build farm against the real Node server (POST /intent, ADR-012), on the disposable loopback hold HoldSummary
    /// saved. In order: a sim refusal (400: the fixture's three work plots fill the plot cap) with the button disabled
    /// while in flight and a forced second press sending nothing; a stale base (409) after another PUT /save, which
    /// refreshes the card once; a success after a cottage frees a plot, applied like Refresh hold; an outage; and 501 /
    /// 503 from a one-shot loopback stub. Every refusal leaves the server's savedAt and the card as they were.
    /// </summary>
    private async Task BuildFarmFlow(AppShell shell, JsonObject fixture, Label headline)
    {
        Label L(string name) => shell.FindChild(name, recursive: true, owned: false) as Label;
        Button Farm() => shell.FindChild("HoldBuildFarm", recursive: true, owned: false) as Button;
        string Buildings() => shell.Hold.BuildingsLine;
        async Task<long> ServerSavedAt()
        {
            using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            using var get = new HttpRequestMessage(HttpMethod.Get, _url + "/hold/summary");
            get.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _app.Api.Token);
            using var res = await client.SendAsync(get);
            var body = JsonNode.Parse(await res.Content.ReadAsStringAsync()) as JsonObject;
            return ShellApi.Long(body?["hold"] as JsonObject, "savedAt", -1);
        }
        async Task<bool> PutSave(JsonObject save)
        {
            using var client = new System.Net.Http.HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            using var put = new HttpRequestMessage(HttpMethod.Put, _url + "/save");
            put.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _app.Api.Token);
            put.Content = new StringContent(save.ToJsonString(), System.Text.Encoding.UTF8, "application/json");
            using var res = await client.SendAsync(put);
            return res.IsSuccessStatusCode;
        }

        Expect(Farm() is { Disabled: false } && shell.CanBuildFarm && shell.FarmTileSkip == 0 &&
            HoldSummaryView.FarmTile(2, 0) == (2, 0) && HoldSummaryView.FarmTile(3, 0) == (3, 0) &&
            HoldSummaryView.FarmTile(16, 0) == (0, 1) && HoldSummaryView.FarmTile(3, 1) == (4, 0) &&
            HoldSummaryView.FarmTile(159, 1) == (0, 0) && HoldSummaryView.FarmTile(-5, -1) == (0, 0),
            "the farm tile rule walks the 16 × 10 hold in reading order from buildings total + refusals, wrapping at 160");

        // 400: the sim refuses (two farms and a lumber camp fill the two work plots a hold without cottages has).
        long savedAt = shell.Hold.SavedAtMs;
        string kept = Buildings(), keptHeadline = headline.Text;
        int requests = _app.Api.RequestsStarted, intents = _app.Api.IntentRequestsStarted;
        Click(shell, "HoldBuildFarm");
        Expect(shell.HoldBuilding && shell.Busy && _app.Api.IntentRequestsStarted == intents + 1 &&
            Farm() is { Disabled: true, Text: HoldSummaryView.BuildFarmBusyLabel } &&
            shell.FindChild("HoldSummaryRefresh", recursive: true, owned: false) is Button { Disabled: true } &&
            L("HoldSummaryNote") is { Text: HoldSummaryView.BuildFarmStarted } && shell.LastFarmTile == HoldSummaryView.FarmTile(3, 0),
            "Build farm sends one POST /intent for tile (3, 0) and is disabled with a calm note while it is in flight");
        Farm()?.EmitSignal(Button.SignalName.Pressed);
        Expect(_app.Api.IntentRequestsStarted == intents + 1 && await shell.BuildFarm() == null,
            "a second press while the build is in flight sends nothing");
        await WaitForIdle(shell);
        Expect(shell.LastHoldBuild is { Outcome: ApiOutcome.Refused, Http: 400 } && !shell.HoldBuilding && shell.FarmTileSkip == 1 &&
            shell.Hold.SavedAtMs == savedAt && Buildings() == kept && headline.Text == keptHeadline &&
            L("HoldSummaryNote") is { Text: HoldSummaryView.BuildFarmRefused } note400 && note400.ThemeTypeVariation != "Bad" &&
            Farm() is { Disabled: false, Text: HoldSummaryView.BuildFarmLabel } &&
            _app.Api.RequestsStarted == requests + 1 && await ServerSavedAt() == savedAt,
            "a 400 from the sim says so calmly, keeps the card, writes nothing on the server and leaves Build farm usable");

        // 409: the web game saves again (same state, new savedAt), so the card's base is stale.
        Expect(await PutSave(fixture), "a second web-game save of the same hold is accepted");
        long newer = await ServerSavedAt();
        requests = _app.Api.RequestsStarted;
        intents = _app.Api.IntentRequestsStarted;
        Click(shell, "HoldBuildFarm");
        await WaitForIdle(shell);
        Expect(newer > savedAt && shell.LastHoldBuild is { Outcome: ApiOutcome.Refused, Http: 409 } &&
            _app.Api.IntentRequestsStarted == intents + 1 && _app.Api.RequestsStarted == requests + 2 &&
            shell.LastHoldRead is { IsOk: true } && shell.Link.Route == "GET /hold/summary" &&
            shell.Hold.SavedAtMs == newer && await ServerSavedAt() == newer && Buildings() == kept &&
            shell.HoldBuildNote == AppShell.FarmRefreshedNote && L("HoldSummaryNote") is { Text: AppShell.FarmRefreshedNote } &&
            Farm() is { Disabled: false } && shell.FarmTileSkip == 1,
            "a 409 stale says so calmly, writes nothing, refreshes the hold once and leaves Build farm usable");

        // 200: a finished cottage frees two plots, so the sim builds; the reply's hold replaces the card like Refresh hold.
        var withCottage = (JsonObject)fixture.DeepClone();
        ((JsonObject)withCottage["meta"])["tick"] = 130;
        ((JsonArray)withCottage["buildings"]).Add(new JsonObject
        {
            ["id"] = "b4", ["typeId"] = "cottage", ["realmId"] = "player", ["x"] = 6, ["y"] = 6, ["level"] = 1, ["completesAtTick"] = null,
        });
        Expect(await PutSave(withCottage), "the web game saves the hold with a finished cottage");
        Click(shell, "HoldSummaryRefresh");
        await WaitForIdle(shell);
        long before = shell.Hold.SavedAtMs;
        int linkBefore = shell.Link.Confirmed;
        intents = _app.Api.IntentRequestsStarted;
        requests = _app.Api.RequestsStarted;
        Click(shell, "HoldBuildFarm");
        Expect(shell.HoldBuilding && Farm() is { Disabled: true }, "Build farm is disabled again while the second build is in flight");
        await WaitForIdle(shell);
        Expect(shell.LastHoldBuild is { IsOk: true, Http: 200 } && shell.LastHoldRead == shell.LastHoldBuild &&
            _app.Api.IntentRequestsStarted == intents + 1 && _app.Api.RequestsStarted == requests + 1 &&
            shell.LastFarmTile == HoldSummaryView.FarmTile(4, 1) && shell.FarmTileSkip == 0 &&
            shell.Hold.BuildingsTotal == 5 && shell.Hold.SavedAtMs > before && await ServerSavedAt() == shell.Hold.SavedAtMs &&
            shell.Hold.Types.Any(t => t.Type == "farm" && t.Count == 3) && headline.Text == keptHeadline &&
            shell.Link.Route == "POST /intent" && shell.Link.Confirmed == linkBefore + 1 && shell.HoldBuildNote == null &&
            Farm() is { Disabled: false, Text: HoldSummaryView.BuildFarmLabel },
            $"a 200 applies the reply's hold and savedAt to the card ({Buildings()}) and Build farm is ready again");

        // Outage: nothing answers. Calm error, card and server untouched, Build farm usable.
        kept = Buildings();
        savedAt = shell.Hold.SavedAtMs;
        _app.Api.SetBase("http://127.0.0.1:9");
        var down = await shell.BuildFarm();
        _app.Api.SetBase(_url);
        await Frames();
        Expect(down is { Outcome: ApiOutcome.Unavailable } && shell.Hold.SavedAtMs == savedAt && Buildings() == kept &&
            L("HoldSummaryNote") is { Text: HoldSummaryView.BuildFarmFailed } downNote && downNote.ThemeTypeVariation == "Bad" &&
            Farm() is { Disabled: false } && await ServerSavedAt() == savedAt,
            "no answer from the server: a calm error, nothing written, Build farm usable again");

        // 501 / 503 from a one-shot loopback stub (the real route only sends them for train/trade or a missing sim).
        foreach (int code in new[] { 501, 503 })
        {
            var stub = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            stub.Start();
            int port = ((System.Net.IPEndPoint)stub.LocalEndpoint).Port;
            string sent = "";
            var serve = Task.Run(async () =>
            {
                using var conn = await stub.AcceptTcpClientAsync();
                var stream = conn.GetStream();
                var buf = new byte[4096];
                int n = await stream.ReadAsync(buf, 0, buf.Length);
                sent = System.Text.Encoding.UTF8.GetString(buf, 0, n);
                string reply = code == 501 ? "{\"ok\":false,\"error\":\"intent not implemented\"}" : "{\"ok\":false,\"error\":\"intent unavailable\"}";
                string head = $"HTTP/1.1 {code} X\r\nContent-Type: application/json\r\nContent-Length: {reply.Length}\r\nConnection: close\r\n\r\n";
                var bytes = System.Text.Encoding.UTF8.GetBytes(head + reply);
                await stream.WriteAsync(bytes, 0, bytes.Length);
            });
            _app.Api.SetBase($"http://127.0.0.1:{port}");
            var r = await shell.BuildFarm();
            _app.Api.SetBase(_url);
            try { await serve; } catch { /* the stub only needs to answer once */ }
            stub.Stop();
            await Frames();
            Expect(r is { Outcome: ApiOutcome.Unavailable } && r.Http == code && shell.Hold.SavedAtMs == savedAt && Buildings() == kept &&
                sent.StartsWith("POST /intent ", StringComparison.Ordinal) &&
                sent.Contains($"\"baseSavedAt\":{savedAt}", StringComparison.Ordinal) &&
                sent.Contains("\"action\":\"build\"", StringComparison.Ordinal) && sent.Contains("\"typeId\":\"farm\"", StringComparison.Ordinal) &&
                L("HoldSummaryNote") is { Text: HoldSummaryView.BuildFarmFailed } && Farm() is { Disabled: false },
                $"HTTP {code} from POST /intent: a calm error, the build body was well formed, nothing changed, Build farm usable");
        }
        Expect(await ServerSavedAt() == savedAt, "after every refusal the server's hold is still the one the farm built");
    }

    private async Task WaitForIdle(AppShell shell)
    {
        while (shell.Busy) await Frames(1);
        await Frames();
    }

    /// <summary>
    /// First run: the welcome screen shows only when no server is saved (no token, no launch flag, no SC_SHELL_SERVER),
    /// starts on Live, catches a bad custom address before doing anything, reads well in both styles, sends nothing,
    /// and saves the chosen server so the next start goes straight to sign-in.
    /// </summary>
    private async Task Welcome()
    {
        Expect(ShellApp.NeedsWelcome(new ShellSession(), "default") &&
            !ShellApp.NeedsWelcome(new ShellSession { ServerChosen = true }, "default") &&
            !ShellApp.NeedsWelcome(new ShellSession(), "launch flag --server") &&
            !ShellApp.NeedsWelcome(new ShellSession(), ShellServer.EnvVar) &&
            !ShellApp.NeedsWelcome(new ShellSession { Token = "t" }, "default"),
            "the welcome screen is only for a first run: no saved server, token, launch flag or SC_SHELL_SERVER");
        var fresh = new ShellSession { FilePath = "user://shell_check_welcome.json", Night = true };
        fresh.Save();
        var reread = ShellSession.Load(fresh.FilePath);
        Expect(reread.SavedUrl == null && !reread.ServerChosen && reread.Night && !reread.WelcomeNoteSeen &&
            ShellApp.NeedsWelcome(reread, ShellServer.Resolve(null, null, reread.SavedUrl).Source),
            "saving only the style keeps the welcome screen for the next start");
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(fresh.FilePath));

        int requests = _app.Api.RequestsStarted;
        // A launch override can skip the server picker on a fresh profile.
        _app.Session.ServerChosen = true;
        var directLogin = _app.ShowLogin();
        var directSession = ShellSession.Load(_app.Session.FilePath);
        Expect(directLogin.FindChild("FirstRunWelcomeNote", recursive: true, owned: false) is Label { Visible: true } &&
            directSession.WelcomeNoteSeen && !directSession.ServerChosen && _app.Api.RequestsStarted == requests,
            "first-run sign-in shows and remembers the note without saving a launch override");

        var unsavedSession = new ShellSession { FilePath = "user://no_such_dir_for_check/shell_session.json" };
        var unsavedNote = _app.TakeWelcomeNote(unsavedSession);
        var repeatNote = _app.TakeWelcomeNote(unsavedSession);
        Expect(unsavedNote != null && repeatNote == null && unsavedSession.WelcomeNoteSeen,
            "if the first-run flag cannot be saved, the note still appears once and the shell continues");
        unsavedNote?.QueueFree();

        // Restore a fresh profile for the standard first-run route.
        _app.Session.WelcomeNoteSeen = false;
        _app.Session.ServerChosen = false;
        var welcome = _app.ShowWelcome();
        await Frames();
        Expect(_app.Screen == welcome && _app.Backdrop.Scene == BackdropScene.Login && welcome.Selected == WelcomeScreen.Choice.Live &&
            welcome.FindChild("WelcomeLive", recursive: true, owned: false) is Button { ButtonPressed: true } &&
            welcome.FindChild("WelcomeCustomRow", recursive: true, owned: false) is Control { Visible: false } &&
            welcome.FindChild("WelcomeContinue", recursive: true, owned: false) is Button { Disabled: false } &&
            welcome.FindChild("WelcomeIntro", recursive: true, owned: false) is Control { Visible: true },
            "welcome screen explains the shell and starts on Live (recommended)");
        var seen = ShellSession.Load(_app.Session.FilePath);
        Expect(welcome.FindChild("FirstRunWelcomeNote", recursive: true, owned: false) is Label { Visible: true, Text: var welcomeTip } &&
            welcomeTip.Contains("Sign in with Discord", StringComparison.Ordinal) &&
            welcomeTip.Contains("Refresh hold", StringComparison.Ordinal) && seen.WelcomeNoteSeen &&
            ShellApp.NeedsWelcome(seen, ShellServer.Resolve(null, null, seen.SavedUrl).Source) && _app.Api.RequestsStarted == requests,
            "the first launch shows and remembers the Discord and hold note without choosing a server or sending a request");
        Expect(welcome.FindChild("WelcomeHint", recursive: true, owned: false) is Label { Text: var liveHint, TooltipText: var liveTip, MouseFilter: Control.MouseFilterEnum.Pass } &&
            liveHint.StartsWith("Live (Oracle)", StringComparison.Ordinal) &&
            !liveHint.Contains(LiveIp, StringComparison.Ordinal) && !liveTip.Contains(LiveIp, StringComparison.Ordinal) &&
            welcome.FindChild("WelcomeLive", recursive: true, owned: false) is Button { TooltipText: var liveButtonTip } &&
            liveButtonTip.Contains("Live (Oracle)", StringComparison.Ordinal) && !liveButtonTip.Contains(LiveIp, StringComparison.Ordinal),
            "welcome names the live server 'Live (Oracle)' with no raw IP in the hint, its tooltip or the Live button tooltip");
        await Shot("welcome_day");
        ExpectReadable(welcome, "WelcomeCard", "welcome (Day)");
        ExpectReadableButtons(welcome, "welcome (Day)");
        ((Button)welcome.FindChild("WelcomeLive", recursive: true, owned: false)).EmitSignal(Button.SignalName.Pressed);
        await Frames();
        Expect(welcome.FindChild("WelcomeLive", recursive: true, owned: false) is Button { ButtonPressed: true },
            "clicking the active welcome server choice keeps it pressed");

        ((Button)welcome.FindChild("WelcomeLocal", recursive: true, owned: false)).EmitSignal(Button.SignalName.Pressed);
        Expect(welcome.Selected == WelcomeScreen.Choice.Local && welcome.ChosenUrl == ShellServer.LocalUrl &&
            welcome.FindChild("WelcomeHint", recursive: true, owned: false) is Label { Text: var localHint } &&
            localHint.Contains("node server/index.mjs", StringComparison.Ordinal), "Local explains how to start the local server");
        ((Button)welcome.FindChild("WelcomeCustom", recursive: true, owned: false)).EmitSignal(Button.SignalName.Pressed);
        var custom = (LineEdit)welcome.FindChild("WelcomeCustomUrl", recursive: true, owned: false);
        custom.Text = "ftp://nope";
        custom.EmitSignal(LineEdit.SignalName.TextChanged, custom.Text);
        Expect(welcome.Continue() == null && _app.Screen == welcome && welcome.ErrorTitle == "Check the server address" &&
            !_app.Session.ServerChosen && _app.Api.RequestsStarted == requests,
            "a bad custom address shows 'Check the server address', saves nothing and stays on the welcome screen");
        await Shot("welcome_error_day");
        ExpectReadable(welcome, "WelcomeError", "welcome error box (Day)", inset: 4f);
        _app.ApplyMode(ShellMode.Night);
        await Shot("welcome_night");
        ExpectReadable(welcome, "WelcomeCard", "welcome with an error (Snowy night)");
        ExpectReadable(welcome, "WelcomeError", "welcome error box (Snowy night)", inset: 4f);
        ExpectReadableButtons(welcome, "welcome (Snowy night)");
        _app.ApplyMode(ShellMode.Day);

        welcome = _app.ShowWelcome();
        Expect(welcome.FindChild("FirstRunWelcomeNote", recursive: true, owned: false) == null,
            "reopening the welcome screen before a server is chosen skips the note once seen");
        welcome.Pick(WelcomeScreen.Choice.Custom);
        await Frames();
        custom = (LineEdit)welcome.FindChild("WelcomeCustomUrl", recursive: true, owned: false);
        custom.Text = _url;
        custom.EmitSignal(LineEdit.SignalName.TextChanged, custom.Text);
        var next = welcome.Continue();
        await Frames();
        var saved = ShellSession.Load(_app.Session.FilePath);
        Expect(next != null && _app.Screen == next && _app.Session.ServerChosen && _app.Api.BaseUrl == _url &&
            saved.ServerChosen && saved.BaseUrl == _url && !saved.HasToken && saved.WelcomeNoteSeen &&
            !ShellApp.NeedsWelcome(saved, ShellServer.Resolve(null, null, saved.SavedUrl).Source) &&
            next.FindChild("FirstRunWelcomeNote", recursive: true, owned: false) == null &&
            next.FindChild("LoginServer", recursive: true, owned: false) is LineEdit { Text: var field } && field == _url &&
            next.FindChild("LoginServerHint", recursive: true, owned: false) is Label { Text: var hint } &&
            hint.Contains("welcome screen", StringComparison.Ordinal) && _app.Api.RequestsStarted == requests,
            "Continue saves the chosen server, opens sign-in on it and sends nothing");
    }

    /// <summary>The server address setting: resolve order, shorthands, labels, web-page and unexpected replies,
    /// and the Local / Live presets on the sign-in screen (which only fill the field: no request is sent until Sign in).</summary>
    private async Task CheckServerSetting(LoginScreen login)
    {
        Expect(ShellSession.DefaultUrl == ShellServer.LocalUrl && new ShellSession().BaseUrl == ShellServer.LocalUrl,
            "a fresh session defaults to the local server");
        Expect(ShellServer.Resolve(null, null, null) == (ShellServer.LocalUrl, "default"), "no setting → local default");
        Expect(ShellServer.Resolve(null, null, "http://example.test:9000/").Url == "http://example.test:9000",
            "saved sign-in address is used when nothing overrides it");
        Expect(ShellServer.Resolve(null, "live", "http://example.test:9000").Url == ShellServer.LiveUrl &&
            ShellServer.Resolve(null, "live", null).Source == ShellServer.EnvVar, "SC_SHELL_SERVER=live beats the saved address");
        Expect(ShellServer.Resolve("local", "live", null).Url == ShellServer.LocalUrl, "--server beats SC_SHELL_SERVER");
        Expect(ShellServer.Resolve("ftp://nope", "  ", "http://example.test:9000").Url == "http://example.test:9000",
            "invalid or blank overrides are skipped");
        Expect(ShellServer.LiveUrl.Length > 0 && ShellServer.Expand(ShellServer.LiveUrl + "/api/") == ShellServer.LiveUrl,
            "the live address comes from the second_crown/live_server_url setting and a typed copy normalizes");
        Expect(ShellServer.IsSecure("https://play.example.org") && !ShellServer.IsSecure(_url) &&
            ShellServer.Transport("https://play.example.org/api/") == "Encrypted (https)" && ShellServer.Transport(_url) == "Not encrypted (http)" &&
            ShellApi.IsValidBase(ShellServer.Expand("https://play.example.org/api/")) && ShellServer.Label("https://play.example.org") == "Custom",
            "an https:// address is accepted, normalized and labelled encrypted");
        Expect(ShellServer.IsSecure(ShellServer.LiveUrl) && ShellServer.LiveAliases.Length > 0 &&
            ShellServer.LiveAliases.All(a => ShellServer.IsLive(a) && ShellServer.Expand(a) == ShellServer.LiveUrl &&
                ShellServer.Canonical(a + "/api/") == ShellServer.LiveUrl && ShellServer.Label(a) == "Live (Oracle)" &&
                ShellServer.FieldText(a) == "live" && ShellServer.Resolve(null, null, a).Url == ShellServer.LiveUrl),
            "Live is the HTTPS address; the old plain-HTTP address still counts as Live and is moved to HTTPS");
        const string aliasFile = "user://shell_check_alias.json";
        using (var f = FileAccess.Open(aliasFile, FileAccess.ModeFlags.Write))
            f.StoreString($"{{\"baseUrl\":\"{ShellServer.LiveAliases.FirstOrDefault() ?? ""}\",\"token\":\"t\",\"accountId\":\"a\"}}");
        var aliasSession = ShellSession.Load(aliasFile);
        DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(aliasFile));
        Expect(aliasSession.SavedUrl == ShellServer.LiveUrl && aliasSession.BaseUrl == ShellServer.LiveUrl && aliasSession.HasToken,
            "a session saved on the old plain-HTTP live address loads as the HTTPS one and keeps its sign-in");
        Expect(ShellServer.Label(ShellServer.LiveUrl) == "Live (Oracle)" && ShellServer.Label(_url) == "Local" &&
            ShellServer.Label("http://example.test") == "Custom", "server labels");
        Expect(ShellServer.IsLive(ShellServer.LiveUrl) && !ShellServer.IsLive(_url) &&
            ShellServer.IsLocal(_url) && !ShellServer.IsLocal(ShellServer.LiveUrl) &&
            ShellServer.ShortName(ShellServer.LiveUrl) == "the live server" &&
            ShellServer.ShortName(_url) == "the local server" &&
            ShellServer.ShortName("http://example.test") == "http://example.test" &&
            ShellServer.Describe(ShellServer.LiveUrl) == "the live server (Oracle)" &&
            ShellServer.DescribeStart(ShellServer.LiveUrl) == "The live server (Oracle)" &&
            ShellServer.FieldText(ShellServer.LiveUrl) == "live" && ShellServer.Expand(ShellServer.FieldText(ShellServer.LiveUrl)) == ShellServer.LiveUrl &&
            ShellServer.DescribeStart(ShellServer.LocalUrl) == $"The local server ({ShellServer.LocalUrl})" &&
            ShellServer.DescribeStart("http://example.test") == "http://example.test",
            "server descriptions name live vs local clearly, never print the live IP, and keep custom URLs intact");
        Expect(ShellApi.LooksLikePage("  <!DOCTYPE html><html>") && ShellApi.LooksLikePage("<head><title>x</title>") &&
            !ShellApi.LooksLikePage("{\"error\":\"x\"}"), "web-page replies are recognised");
        var link = new ServerLink();
        Expect(!link.HasReply && link.Line(ShellServer.LiveUrl) == "Live server (Oracle) · waiting for the first confirmed reply" &&
            link.Line(_url).StartsWith("Local server (this PC) · ", StringComparison.Ordinal) &&
            link.Line("http://example.test").StartsWith("Custom server · http://example.test", StringComparison.Ordinal),
            "multiplayer line names the server and waits before any confirmed reply");
        Expect(!link.Confirm(ShellServer.LiveUrl, "GET /me", 0) && !link.Confirm("  ", "GET /me", 1) &&
            !link.Confirm("ftp://nope", "GET /me", 1) && !link.HasReply,
            "multiplayer line ignores a reply without a server time or valid http(s) address");
        Expect(link.Confirm(ShellServer.LiveUrl + "/api/", "GET /me", 1_700_000_000_000) && link.HasReply &&
            link.Url == ShellServer.LiveUrl && link.Route == "GET /me" && link.Confirmed == 1 &&
            link.Line(_url).StartsWith("Live server (Oracle) · last confirmed reply ", StringComparison.Ordinal) &&
            !link.Tooltip(ShellServer.LiveUrl).Contains(LiveIp, StringComparison.Ordinal) &&
            link.Tooltip(ShellServer.LiveUrl).Contains("Shared playtest server", StringComparison.Ordinal) &&
            link.Tooltip(ShellServer.LiveUrl).Contains("Last confirmed route: GET /me", StringComparison.Ordinal) &&
            ServerLink.Kind(ShellServer.LiveUrl) == "Live" && ServerLink.Kind(_url) == "Local" && ServerLink.Kind("http://example.test") == "Custom",
            "a confirmed reply names the server that sent it");

        var field = login.FindChild("LoginServer", recursive: true, owned: false) as LineEdit;
        var hint = login.FindChild("LoginServerHint", recursive: true, owned: false) as Label;
        var live = login.FindChild("LoginServerLive", recursive: true, owned: false) as Button;
        var local = login.FindChild("LoginServerLocal", recursive: true, owned: false) as Button;
        int before = _app.Api.RequestsStarted;
        live?.EmitSignal(Button.SignalName.Pressed);
        await Frames();
        Expect(field?.Text == "live" && hint?.Text.StartsWith("Live (Oracle)") == true &&
            !hint.Text.Contains(LiveIp, StringComparison.Ordinal) && !live.TooltipText.Contains(LiveIp, StringComparison.Ordinal) &&
            live?.ButtonPressed == true && local?.ButtonPressed == false &&
            _app.Api.RequestsStarted == before && _app.Api.BaseUrl == _url,
            "Live highlights itself, fills 'live' (never the raw IP), and sends nothing");
        local?.EmitSignal(Button.SignalName.Pressed);
        await Frames();
        Expect(field?.Text == ShellServer.LocalUrl && hint?.Text.StartsWith("Local") == true &&
            local?.ButtonPressed == true && live?.ButtonPressed == false,
            "Local highlights itself and fills the local address");
        if (field != null)
        {
            field.Text = "http://example.test:9000";
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            await Frames();
            Expect(hint?.Text.StartsWith("Custom") == true && local?.ButtonPressed == false && live?.ButtonPressed == false,
                "a custom address leaves both Local and Live presets unpressed");
            field.Text = "live";
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            await Frames();
            Expect(hint?.Text.StartsWith("Live (Oracle) · ") == true && !hint.Text.Contains(LiveIp, StringComparison.Ordinal) &&
                live?.ButtonPressed == true && local?.ButtonPressed == false && _app.Api.RequestsStarted == before,
                "typing 'live' names Live (Oracle) without previewing its IP and sends nothing");
            field.Text = _url;
            field.EmitSignal(LineEdit.SignalName.TextChanged, field.Text);
            await Frames();
        }
        await CheckUnexpectedReplies();
    }

    /// <summary>Uses a disposable loopback TCP socket to verify HTML, redirect, non-JSON and 5xx replies become
    /// clear Server unavailable messages and never confirm an account or store view.</summary>
    private async Task CheckUnexpectedReplies()
    {
        var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            int port = ((System.Net.IPEndPoint)listener.LocalEndpoint).Port;
            using var api = new ShellApi($"http://127.0.0.1:{port}");
            var settingsGate = new SettingsView();
            var serverGate = new ServerView();

            async Task<ApiResult> ServeOnce(string rawResponse, Func<ShellApi, Task<ApiResult>> call)
            {
                var acceptTask = Task.Run(async () =>
                {
                    using var tcp = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    using var stream = tcp.GetStream();
                    var buf = new byte[4096];
                    int read = 0;
                    var sb = new System.Text.StringBuilder();
                    while (read < buf.Length)
                    {
                        int n = await stream.ReadAsync(buf, read, buf.Length - read).ConfigureAwait(false);
                        if (n <= 0) break;
                        sb.Append(System.Text.Encoding.ASCII.GetString(buf, read, n));
                        read += n;
                        if (sb.ToString().Contains("\r\n\r\n", StringComparison.Ordinal)) break;
                    }
                    var bytes = System.Text.Encoding.UTF8.GetBytes(rawResponse);
                    await stream.WriteAsync(bytes, 0, bytes.Length).ConfigureAwait(false);
                    await stream.FlushAsync().ConfigureAwait(false);
                });
                var res = await call(api);
                await acceptTask;
                return res;
            }

            static string HttpReply(string statusLine, string contentType, string body, string extraHeaders = "") =>
                $"HTTP/1.1 {statusLine}\r\nContent-Type: {contentType}\r\n{extraHeaders}Content-Length: {System.Text.Encoding.UTF8.GetByteCount(body)}\r\nConnection: close\r\n\r\n{body}";

            var htmlMe = await ServeOnce(HttpReply("200 OK", "text/html; charset=utf-8", "<!DOCTYPE html><html><body>Web game</body></html>"),
                a => a.Me("tok"));
            Expect(htmlMe.Outcome == ApiOutcome.Unavailable && htmlMe.Message.Contains("web page", StringComparison.Ordinal) &&
                !settingsGate.Apply(htmlMe, "id-1") && !settingsGate.HasView,
                "HTML reply on GET /me becomes Server unavailable and confirms nothing");

            var htmlFetch = await ServeOnce(HttpReply("200 OK", "text/html; charset=utf-8", "<html><body>Web game</body></html>"),
                a => a.Call("/api/research/fetch"));
            Expect(htmlFetch.Outcome == ApiOutcome.Unavailable && htmlFetch.Message.Contains("web page", StringComparison.Ordinal) &&
                !serverGate.Apply(htmlFetch, "/api/research/fetch", null) && !serverGate.HasView,
                "HTML reply on POST /api/research/fetch becomes Server unavailable and confirms nothing");

            var redirMe = await ServeOnce(HttpReply("302 Found", "text/plain", "", "Location: /login\r\n"),
                a => a.Me("tok"));
            Expect(redirMe.Outcome == ApiOutcome.Unavailable && redirMe.Message.Contains("redirected", StringComparison.Ordinal) &&
                !settingsGate.Apply(redirMe, "id-1"),
                "302 redirect on GET /me becomes Server unavailable");

            var redirFetch = await ServeOnce(HttpReply("302 Found", "text/plain", "", "Location: /login\r\n"),
                a => a.Call("/api/research/fetch"));
            Expect(redirFetch.Outcome == ApiOutcome.Unavailable && redirFetch.Message.Contains("redirected", StringComparison.Ordinal) &&
                !serverGate.Apply(redirFetch, "/api/research/fetch", null),
                "302 redirect on POST /api/research/fetch becomes Server unavailable");

            var plainFetch = await ServeOnce(HttpReply("200 OK", "text/plain", "not-json"),
                a => a.Call("/api/research/fetch"));
            Expect(plainFetch.Outcome == ApiOutcome.Unavailable && plainFetch.Message.Contains("unexpected", StringComparison.Ordinal) &&
                !serverGate.Apply(plainFetch, "/api/research/fetch", null),
                "non-JSON 200 on POST /api/research/fetch becomes Server unavailable");

            var plainLedger = await ServeOnce(HttpReply("200 OK", "text/plain", "not-json"),
                a => a.Ledger());
            Expect(plainLedger.Outcome == ApiOutcome.Unavailable && plainLedger.Message.Contains("unexpected", StringComparison.Ordinal),
                "non-JSON 200 on GET /auction becomes Server unavailable");

            var badGateway = await ServeOnce(HttpReply("502 Bad Gateway", "text/plain", "proxy error"),
                a => a.Me("tok"));
            Expect(badGateway.Outcome == ApiOutcome.Unavailable && badGateway.Message.Contains("temporary problem", StringComparison.Ordinal),
                "502 plain text on GET /me becomes Server unavailable with a soft message");

            var discordOff = await ServeOnce(HttpReply("501 Not Implemented", "application/json",
                "{\"error\":\"Discord sign-in is not set up on this server.\"}"), a => a.DiscordDesktop("ABCD-EFGH"));
            Expect(discordOff.Outcome == ApiOutcome.Unavailable && discordOff.Problem == ApiProblem.DiscordNotSetUp &&
                discordOff.Message.Contains("isn't set up", StringComparison.Ordinal) &&
                ShellErrors.Title(discordOff.Outcome, discordOff.Problem) == "Discord isn't available here",
                "501 on POST /auth/discord/desktop says Discord isn't set up on that server");
            var discordCode = await ServeOnce(HttpReply("400 Bad Request", "application/json",
                "{\"error\":\"That code is wrong or expired.\"}"), a => a.DiscordDesktop("ABCD-EFGH"));
            Expect(discordCode.Outcome == ApiOutcome.Refused && discordCode.Problem == ApiProblem.DiscordBadCode &&
                discordCode.Message == ShellErrors.DiscordBadCode && ShellErrors.Title(discordCode.Outcome, discordCode.Problem) == "Code didn't work",
                "400 on POST /auth/discord/desktop says the code didn't work and how to get a new one");
            var oldServer = await ServeOnce(HttpReply("404 Not Found", "text/plain", "not found"), a => a.DiscordDesktop("ABCD-EFGH"));
            Expect(oldServer.Problem == ApiProblem.DiscordNotSetUp && oldServer.Message.Contains("doesn't support desktop Discord", StringComparison.Ordinal),
                "404 on POST /auth/discord/desktop says the server doesn't support desktop Discord yet");
            Expect(badGateway.Problem == ApiProblem.ServerError && ShellErrors.Title(badGateway.Outcome, badGateway.Problem) == "Server had a problem" &&
                htmlMe.Problem == ApiProblem.NotGameServer && redirMe.Problem == ApiProblem.NotGameServer,
                "5xx, web-page and redirect replies get their own friendly titles");

            // A server that accepts the connection but never answers: the client gives up after its own timeout.
            var stall = Task.Run(async () =>
            {
                using var tcp = await listener.AcceptTcpClientAsync().ConfigureAwait(false);
                await Task.Delay(ShellApi.TimeoutMs + 2000).ConfigureAwait(false);
            });
            var slow = await api.Me("tok");
            Expect(slow.Outcome == ApiOutcome.Unavailable && slow.Problem == ApiProblem.Timeout &&
                slow.Message.Contains($"took longer than {ShellApi.TimeoutMs / 1000} s", StringComparison.Ordinal) &&
                ShellErrors.Title(slow.Outcome, slow.Problem) == "Server is slow to answer" && !settingsGate.Apply(slow, "id-1"),
                $"a silent server times out as 'Server is slow to answer' ({slow.Message})");
            await stall;

            var boardGate = new BoardView();
            var board401 = await ServeOnce(HttpReply("401 Unauthorized", "application/json", "{\"error\":\"unauthorized\"}"),
                a => a.Board());
            Expect(board401.Outcome == ApiOutcome.SignIn && !boardGate.Apply(board401, "id-1") && !boardGate.HasView,
                "401 on GET /board routes to SignIn and confirms nothing");

            var boardHtml = await ServeOnce(
                HttpReply("200 OK", "text/html; charset=utf-8", "<!DOCTYPE html><html><body>Web game</body></html>",
                    "Date: Fri, 04 Dec 2026 00:00:00 GMT\r\n"),
                a => a.Board());
            Expect(boardHtml.Outcome == ApiOutcome.Refused && boardHtml.ServerDateMs > 0 &&
                boardGate.Apply(boardHtml, "id-1") && boardGate.HasView && !boardGate.Known &&
                boardGate.PresenceLine == BoardView.NotAvailable && boardGate.CountLine == BoardView.NotAvailable,
                "dated HTML reply on GET /board confirms Not available from the server yet");

            var holdGate = new HoldSummaryView();
            var hold502 = await ServeOnce(HttpReply("502 Bad Gateway", "text/plain", "bad gateway"), a => a.HoldSummary());
            var hold302 = await ServeOnce(HttpReply("302 Found", "text/plain", "redirect", "Location: /other\r\n"), a => a.HoldSummary());
            Expect(hold502.Outcome == ApiOutcome.Unavailable && hold302.Outcome == ApiOutcome.Unavailable &&
                hold502.Message.StartsWith("Could not read your hold right now.", StringComparison.Ordinal) &&
                hold302.Message.StartsWith("Could not read your hold right now.", StringComparison.Ordinal) &&
                !hold502.Message.Contains("/hold/summary", StringComparison.Ordinal) && !hold502.Message.Contains("HTTP", StringComparison.Ordinal) &&
                !hold302.Message.Contains("/hold/summary", StringComparison.Ordinal) && !hold302.Message.Contains("HTTP", StringComparison.Ordinal) &&
                !holdGate.Apply(hold502) && !holdGate.Apply(hold302) && !holdGate.HasView,
                "502 and 302 on GET /hold/summary become friendly unavailable messages and never confirm");
        }
        finally
        {
            listener.Stop();
        }
    }

    private static void Click(AppShell shell, string name)
    {
        if (shell.FindChild(name, recursive: true, owned: false) is not Button { Disabled: false } button ||
            !button.IsVisibleInTree())
            throw new InvalidOperationException($"{name} is not available.");
        if (button.ToggleMode) button.ButtonPressed = true;
        button.EmitSignal(Button.SignalName.Pressed);
    }

    private void CheckUnconfirmedReplies(ServerView view, ApiResult refused)
    {
        if (refused?.Body == null) return;
        const string claim = "/api/research/claim";
        const string fetch = "/api/research/fetch";
        const string id = "field_drills";
        var body = (JsonObject)refused.Body.DeepClone();
        var ok = new ApiResult(ApiOutcome.Ok, 200, body, "");
        long confirmed = view.ConfirmedAtMs;
        body["status"] = "Ok";
        Expect(!view.Apply(ok, claim, id), "success without a matching claim receipt is ignored");
        Expect(!view.Apply(ok, "/api/research/start", "herb_lore"), "success for a different started tech is ignored");
        body["persisted"] = false;
        Expect(!view.Apply(ok, fetch, null), "success without persistence is ignored");
        body["persisted"] = true;
        body["stores"]!.AsObject().Remove("Food");
        Expect(!view.Apply(ok, fetch, null) && view.ConfirmedAtMs == confirmed && view.Have("Food") == 340 &&
            view.ActiveId == id, "incomplete stores cannot replace any part of the confirmed view");
    }
}
