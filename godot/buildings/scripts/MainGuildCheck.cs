using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>`-- --guild` batch check (partial <see cref="Main"/>). Needs a window (1280×720).</summary>
public partial class Main
{
    private sealed class DelayedGuildDonation(IGuildService service) : IGuildService
    {
        public TaskCompletionSource<GuildReply> Donation { get; } = new();
        public bool Remote => service.Remote;
        public Task<GuildReply> Fetch(string actorId) => service.Fetch(actorId);
        public Task<GuildReply> Found(string actorId, string actorName, string guildName) => service.Found(actorId, actorName, guildName);
        public Task<GuildReply> Donate(string actorId, string store, int amount) => Donation.Task;
        public Task<GuildReply> StartBuild(string actorId, string hallId) => service.StartBuild(actorId, hallId);
        public Task<GuildReply> UnlockTier(string actorId) => service.UnlockTier(actorId);
        public Task<GuildReply> ReportPresence(string actorId, string name, string action) => service.ReportPresence(actorId, name, action);
        public Task<GuildReply> ReportStores(string actorId, IReadOnlyDictionary<string, long> stores) => service.ReportStores(actorId, stores);
        public Task<RaidReply> FetchRaids(string actorId) => service.FetchRaids(actorId);
        public Task<RaidReply> DeclareRaid(string actorId, RaidFighter attacker, RaidTarget target) => service.DeclareRaid(actorId, attacker, target);
        public Task<RaidReply> ClaimRaid(string actorId, string raidId) => service.ClaimRaid(actorId, raidId);
    }

    /// <summary>
    /// The guild kingdom (found, ranked donations / builds / tier, the snapshot reaching the hero through the core, save
    /// round trip), the guild hold view, kingdom visits (sample, a shared visit card, a raw board save: read-only, home
    /// hidden and restored, files untouched, presence line), day and night clearance of the dock and the visit card,
    /// and that the board, hero, gear, mastery, skills, offline switch, expeditions and staff tools still work.
    /// Saves guild_*.png. Uses its own temporary files; never touches guild.json, hero.json or board_save.json.
    /// </summary>
    private async void BatchGuild()
    {
        string dir = ExportDir();
        string tag = System.Guid.NewGuid().ToString("N");
        _guildPath = $"{dir}/guild_check_{tag}.json";
        _heroPath = $"{dir}/guild_hero_check_{tag}.json";
        _savePath = $"{dir}/guild_board_check_{tag}.json";
        _visitDir = $"{dir}/guild_visits_{tag}";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Guild check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/guild_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        }
        void ClickAt(Vector2 at)
        {
            GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }
        void Click(Control c) => ClickAt(c.GetGlobalRect().GetCenter());
        T Find<T>(string name) where T : Node => (T)_hud.Root.FindChild(name, recursive: true, owned: false);
        Vector2 Screen(Vector3 point) => _camera.UnprojectPosition(point);
        Vector2[] BoardPolygon()
        {
            float half = TileSize * 0.5f;
            return new[]
            {
                Screen(TileCenter(0, 0) + new Vector3(-half, 0f, -half)), Screen(TileCenter(0, Cols - 1) + new Vector3(half, 0f, -half)),
                Screen(TileCenter(Rows - 1, Cols - 1) + new Vector3(half, 0f, half)), Screen(TileCenter(Rows - 1, 0) + new Vector3(-half, 0f, half)),
            };
        }
        Vector2[] Corners(Rect2 r) => new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) };
        bool Clear(Control c)
        {
            var r = c.GetGlobalRect();
            return GetViewport().GetVisibleRect().Encloses(r) && Geometry2D.IntersectPolygons(Corners(r), BoardPolygon()).Count == 0;
        }
        bool DockClear() => _hud.Dock.GetGlobalRect().Size.X <= GameHud.DockWidth + 1 && Clear(_hud.Dock);
        bool CardClear() => !_selectionPanel.Visible || Clear(_selectionPanel.Panel);
        bool Fits(Control c) => c.GetCombinedMinimumSize().X <= c.Size.X + 0.5f;
        bool TextFits(RichTextLabel r) => r.GetContentHeight() <= r.Size.Y + 1f || r.ScrollActive;
        bool HomeHidden() => _homeHidden.Count > 0 && _homeHidden.All(n => !IsInstanceValid(n) || !n.Visible)
            && GetChildren().OfType<Node3D>().Where(n => n != _sky && n != _camera && n != _visitRoot).All(n => !n.Visible);
        bool HomeShown() => _homeHidden.Count == 0 && FindChild("Board", false, false) is Node3D { Visible: true }
            && FindChild("Units", false, false) is Node3D { Visible: true } && _visitRoot == null;

        _heroLive = false;
        _guildLive = false;
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        _hero = new GameCore.Hero(2026, ClockNow);
        ResetKingdomFor(_hero);
        foreach (var s in GameHud.StoreNames) _hud.Set(s, 1000);
        _hud.ShowTab(_guildPage);
        await Frames(10);

        // ---- before a guild: the hero has only the board
        var boardOnly = ReadKingdom();
        Check(_guild == null && _hero.Kingdom.Guild == null && _hero.Kingdom.SameEffect(boardOnly), "no guild: the hero's snapshot is the board's");
        Check(_guildFoundButton.Visible && !_guildActorButton.Visible && _donateButtons.All(b => b.Disabled), "no guild: Found guild shows, donations are off");
        Check(DockClear(), $"the Guild tab clears the board (dock {_hud.Dock.GetGlobalRect()})");
        Check(_donateButtons.All(Fits) && Fits(_guildTierButton) && Fits(_guildFoundButton), "donation and tier buttons show their whole labels");
        Check(Fits(Find<Button>("GuildTab")) && Fits(Find<Button>("HeroTab")) && Fits(Find<Button>("BuildTab")), "the five player tabs fit the dock");
        const string unreadableGuild = "{ not json";
        System.IO.File.WriteAllText(GuildFileOnDisk, unreadableGuild);
        Check(!await OpenGuild(FileGuildService()) && _guildSaveBlocked, "a malformed guild save makes the service unavailable");
        FoundGuild();
        var foundOver = await _guildService.Found(_player.Id, "x", "x");
        Check(_guildFoundButton.Disabled && _guild == null && foundOver.Status == GuildReplyStatus.Unavailable
              && System.IO.File.ReadAllText(GuildFileOnDisk) == unreadableGuild, "founding cannot overwrite the refused guild file (button off, service refuses)");
        System.IO.File.Delete(GuildFileOnDisk);
        Check(!await OpenGuild(FileGuildService()) && !_guildSaveBlocked && !_guildService.Remote, "with the file gone the local service opens with no guild");
        await Frames(2);

        // ---- found it; ranks act through the core
        Click(_guildFoundButton);
        await Frames(3);
        Check(_guild != null && _guild.Master?.Id == _player.Id && _guildActor == _player.Id && _guild.Members.Count == 3, "Found guild makes you Guild Master with two stand-ins");
        Check(_hero.Kingdom.Guild != null && _hero.Kingdom.Guild.IsEmpty && _hero.Kingdom.SameEffect(boardOnly), "an empty guild adds nothing yet");
        Check(_guildHeader.Text.Contains("Tier 1") && _guildActorButton.Text.Contains("Guild Master"), "header and act-as name the tier and your rank");
        int wood = _hud.Get("Wood");
        var firstView = _guild;
        Click(Find<Button>("GuildDonateWood"));
        Check(_hud.Get("Wood") == wood - 25 && _guild.Treasury("Wood") == 25 && _guild.Member(_player.Id)!.Donated == 25,
            "donating moves 25 Wood from your strip to the treasury");
        Check(_storesReportedFor == _player.Id && _storesReported["Wood"] == wood - 25 && !StoresChangedFor(_player.Id),
            "the stub counted your stores from the report and deducted the donation, like the server");
        Check(!ReferenceEquals(firstView, _guild) && firstView.Treasury("Wood") == 0 && _guild.Revision == firstView.Revision + 1,
            "the treasury changes only in the new view the service confirmed");
        var confirmed = _guild;
        await GuildCall(_ => Task.FromResult(new GuildReply(GuildReplyStatus.Ok, "", firstView, System.Array.Empty<string>())));
        Check(ReferenceEquals(_guild, confirmed), "an older reply (lower revision) is ignored");
        var visitorTry = await _guildService.Donate("visitor-rowan", "Wood", 25);
        Check(visitorTry.Status == GuildReplyStatus.Refused && visitorTry.Message == "Not a guild member" && _guild.Treasury("Wood") == 25
              && _guild.Revision == confirmed.Revision, "the service refuses a visitor who is not on the roster");
        RefreshGuildUi();
        Check(_guild.PresenceOf(_player.Id) is { Action: "donating Wood" } && _guildActorButton.TooltipText.Contains("donating Wood, just now"),
            "the service returns your presence (last active, action) and the roster tooltip shows it");
        var localService = _guildService;
        var delayed = new DelayedGuildDonation(localService);
        Check(await OpenGuild(delayed), "open the delayed service fixture");
        _hud.Set("Wood", 50);
        var beforePending = _guild;
        DonateToGuild("Wood");
        ReportGuildPresence("in the guild hold");
        Check(_guildBusy && _guildDonating && ReferenceEquals(_guild, beforePending) && _hud.Get("Wood") == 50 && _hud.Available("Wood") == 25
              && _guildFeedback.Text == "Waiting · Donating 25 Wood" && _donateButtons.All(b => b.Disabled),
            "while the donation is out the displayed balance stays steady and the pending amount cannot be spent again");
        Check(!_hud.Change("Wood", -26) && _hud.Get("Wood") == 50 && !SaveBoard() && !LoadBoard()
              && _hud.Status.Text != "Donation pending",
            "local spending and a board save cannot consume or capture a pending donation");
        delayed.Donation.SetResult(visitorTry);
        await Frames(3);
        Check(!_guildBusy && _hud.Get("Wood") >= 50 && !_guildDonating && _guild.Treasury("Wood") == 25
              && _guildFeedback.Text == "Declined · Not a guild member", "a refusal leaves the strip as it was and shows the reason");
        Check(_guild.PresenceOf(_player.Id)?.Action == "in the guild hold", "a presence transition waits for the in-flight request");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(12);
        Check(DockClear() && _guildFeedback.IsVisibleInTree(), "decline feedback fits the Treasury in snowy night");
        await Shot("declined_night");
        // The service counts less than the strip shows: its refusal names its count and nothing is deducted.
        delayed = new DelayedGuildDonation(localService);
        Check(await OpenGuild(delayed), "open a second delayed fixture");
        _hud.Set("Wood", 50);
        DonateToGuild("Wood");
        var shortStores = new Dictionary<string, long> { ["Food"] = 1000, ["Wood"] = 10, ["Stone"] = 1000, ["Gold"] = 1000 };
        delayed.Donation.SetResult(new GuildReply(GuildReplyStatus.Refused,
            "Not enough Wood on the server: you have 10, the donation needs 25. Nothing changed.", _guild, System.Array.Empty<string>(), true, shortStores, "Wood"));
        await Frames(3);
        Check(!_guildBusy && _hud.Get("Wood") == 50 && _guild.Treasury("Wood") == 25 && _storesReported["Wood"] == 10
              && _guildFeedback.Text == "Declined · Need 25 Wood · server counts 10" && StoresChangedFor(_player.Id),
            $"an insufficient-stores refusal says what the server counts and deducts nothing ('{_guildFeedback.Text}')");
        var feedbackFont = _guildFeedback.GetThemeFont("font");
        float feedbackWidth = feedbackFont.GetStringSize(_guildFeedback.Text, HorizontalAlignment.Left, -1, _guildFeedback.GetThemeFontSize("font_size")).X;
        Check(DockClear() && feedbackWidth <= _guildFeedback.Size.X + 0.5f,
            $"the insufficient-stores line shows whole at night ({feedbackWidth:0} of {_guildFeedback.Size.X:0} px)");
        await Shot("short_stores_night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(12);
        Check(DockClear() && _guildFeedback.Text == "Declined · Need 25 Wood · server counts 10", "the insufficient-stores line stays readable by day");
        await Shot("short_stores_day");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        var pendingStore = new MemoryGuildStore(_guild.StateJson()) { FailWrites = true };
        Check(await OpenGuild(new LocalGuildService(pendingStore, () => ClockNow)), "open the write-failure fixture");
        _hud.Set("Wood", 50);
        DonateToGuild("Wood");
        Check(_guild.Treasury("Wood") == 50 && _hud.Get("Wood") == 25 && _guildFeedback.Text == "Confirmed · Save pending",
            "an accepted donation applies once even if its local write is pending");
        Check(!StoresChangedFor(_guildActor) && _storesReported["Wood"] == 25,
            "after the reply the service's count matches the strip, so the next donation needs no report");
        pendingStore.FailWrites = false;
        await GuildCall(s => s.Fetch(MyGuildId));
        Check(_guildFeedback.Text.StartsWith("Confirmed · +25 Wood") && !_guildDonating,
            "a saved retry clears the pending warning without charging again");
        Check(await OpenGuild(localService), "return from the delayed service fixture");
        _hud.Set("Wood", wood - 25);
        await Frames(2);
        Check(_donateButtons.All(Fits) && Fits(_guildActorButton), "with a guild, every donation label fits");
        _hud.Set("Wood", 0);
        RefreshStoresUi();
        Check(Find<Button>("GuildDonateWood").Disabled && Find<Button>("GuildDonateWood").TooltipText.Contains("Your Wood · 0"),
            "a short home store disables its donation and explains why");
        _hud.Set("Wood", wood - 25);
        Click(_guildActorButton);
        Click(_guildActorButton);
        await Frames(2);
        Check(_guild.Member(_guildActor)!.Rank == GuildRank.Member && _guildActorButton.Text.StartsWith("Member · Odo")
              && _guildActorButton.TooltipText.Contains("Member · Donate"), "act as the Member, with permissions on hover");
        foreach (var s in GameCore.Guild.Stores)
            for (int i = 0; i < 8; i++) DonateToGuild(s);
        Check(_guild.Treasury("Stone") == 200 && _guild.Member("local-member")!.Donated == 800, "the member donates (8 × 25 of each)");
        Click(Find<Button>("GuildHallsView"));
        await Frames(3);
        Check(_guildHallsView.Visible && DockClear() && TextFits(_guildHallText), "the Halls view opens and clears the board");
        Check(_guildBuildButton.Disabled && _guildBuildLabel.Text.Contains("Officers"), "a member cannot start a build (button off, reason shown)");
        long revBefore = _guild.Revision;
        var memberBuild = await _guildService.StartBuild(_guildActor, "war_hall");
        Check(memberBuild.Status == GuildReplyStatus.Refused && _guild.Revision == revBefore && _guild.Building == null, "and the service refuses it (nothing changes)");
        CycleGuildActor();
        CycleGuildActor();
        await Frames(2);
        Check(_guild.Member(_guildActor)!.Rank == GuildRank.Officer, "act as the Officer");
        Check(!_guildBuildButton.Disabled && _guildHallButton.Text.StartsWith("War Hall"), "the officer may build the War Hall");
        int strBefore = _hero.StrengthBonus, attBefore = _hero.AttackBonus;
        long startedAt = ClockNow;
        Click(_guildBuildButton);
        await Frames(2);
        var warHallTimer = _guild.HallState("war_hall").Build;
        Check(warHallTimer == WallTimer.Start(startedAt, GameCore.Guild.BuildMsPerTier) && _guildBuildButton.Disabled
              && _guildBuildLabel.Text.StartsWith("20s left") && _guildBuildLabel.TooltipText.Contains("local time"),
            "the War Hall starts on the shared clock and shows its finish time");
        Check(_hero.StrengthBonus == strBefore, "a hall under construction gives nothing");
        Click(Find<Button>("GuildViewHold"));
        await Frames(8);
        Check(Visiting && _visitIsGuild && HomeHidden() && _visitBuildings.Count == 2, "View hold: your board hides, the Guildhall and the War Hall site show");
        Check(_selectionPanel.Visible && CardClear() && DockClear(), "the guild hold card and dock clear the board");
        await Frames(2);
        Check(_guild.PresenceOf(_player.Id)?.Action == "in the guild hold" && _selectionPanel.Body.GetParsedText().Contains("Bryn · building the War Hall · just now"),
            $"the hold reports your presence and shows the latest member activity ({_selectionPanel.Body.GetParsedText().Replace('\n', '/')})");
        await Shot("hold_building_day");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        SkipClock(GameCore.Guild.BuildMsPerTier / 2);
        await Frames(18);
        Check(_guildBuildLabel.Text == $"10s left · {ClockTime(warHallTimer.EndUnixMs)}" && _guildBuildBar.Value == 500
              && _selectionPanel.Body.GetParsedText().Contains(_guildBuildLabel.Text) && CardClear() && DockClear(),
            "both guild views agree at the halfway point in snowy night");
        await Shot("hold_building_night");
        SkipClock(GameCore.Guild.BuildMsPerTier / 2 - 1);
        UpdateGuild(0);
        Check(_guild.Building == "war_hall", "the hall is still building one millisecond before its deadline");
        SkipClock(1);
        UpdateGuild(0);
        await Frames(6);
        Check(_guild.HallState("war_hall").Tier == 1 && _hero.StrengthBonus == strBefore + 2 && _hero.AttackBonus == attBefore + 1,
            $"War Hall I reaches the hero through the core: Str +2, Atk +1 (Str {_hero.StrengthBonus} vs {strBefore})");
        Check(_hero.Kingdom.Guild is { StrengthBonus: 2, AttackBonus: 1 } && !_hero.Kingdom.Guild.ExpeditionsOpen, "the hero's snapshot carries the guild part");
        Check(_visitBuildings.Count == 2 && _visitRoot.FindChild("TierPip1", true, false) != null, "the hold redraws with tier pips");
        var twin = new GameCore.Hero(2026, ClockNow);
        twin.SetKingdom(KingdomModifierSnapshot.Combine(ReadKingdom(), _guild.Snapshot()));
        Check(twin.Kingdom.SameEffect(_hero.Kingdom), "the board publishes exactly Combine(board, guild)");
        await Frames(30);
        Check(CardClear() && DockClear(), "the hold reads at night in snow (card and dock clear)");
        ClickAt(Screen(TileCenter(2, 3)));
        await Frames(3);
        Check(_selectionPanel.Body.GetParsedText().Contains("War Hall · clean · tier I") && _visitPickMark.Visible && CardClear(),
            "inspecting a guild hall shows its tier and outlines the tile");
        await Shot("hold_night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        KeyPress(Key.Escape);
        await Frames(4);
        Check(!Visiting && HomeShown(), "Esc leaves the hold and shows your board again");

        // Tier: only the master; then a tier-2 hall.
        Click(Find<Button>("GuildMainView"));
        await Frames(2);
        Check(_guildTierButton.Disabled && _guildTierLabel.Text.Contains("Only the Guild Master"), "the officer cannot unlock a tier");
        foreach (var s in GameCore.Guild.Stores) for (int i = 0; i < 6; i++) DonateToGuild(s);
        CycleGuildActor();
        CycleGuildActor(); // officer → member → master
        await Frames(2);
        Check(_guild.Member(_guildActor)!.Rank == GuildRank.GuildMaster && !_guildTierButton.Disabled, "the master may unlock tier 2");
        Click(_guildTierButton);
        await Frames(2);
        Check(_guild.Tier == 2 && _guildHeader.Text.Contains("Tier 2"), "tier 2 unlocked");
        Check(DockClear() && _guildTreasury.GetLineCount() == 1 && _guildBonus.Text == "Guild bonus · Atk +1 · Str +2",
            $"Treasury pins the balance and active bonus clear of the board ({_hud.Dock.GetGlobalRect()})");
        await Shot("guild_day");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(16);
        Check(DockClear() && _guildBonus.IsVisibleInTree(), "Treasury remains readable at night in snow");
        await Shot("guild_night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);

        // Hero ▸ Kingdom lists the guild part.
        _hud.ShowTab(_heroPage);
        await Frames(2);
        Click(Find<Button>("HeroKingdomView"));
        await Frames(3);
        Check(_kingdomView.Visible, "Hero ▸ Kingdom opens");
        Check(_kingdomSources.GetParsedText().StartsWith("Guild bonus · Atk +1 · Str +2") && _kingdomSources.Text.Contains("War Hall I")
              && _kingdomSources.Text.Contains("Personal hold") && _kingdomTotal.TooltipText.Contains("include your guild"),
            "Hero ▸ Kingdom separates the guild bonus and personal hold sources");
        Check(DockClear(), "the Kingdom view still clears the board");
        await Shot("hero_kingdom_guild");

        // Save round trip (the file holds the guild exactly; loading gives the same snapshot).
        Check(FlushGuild(), "the service stores the guild");
        string savedJson = System.IO.File.ReadAllText(GuildFileOnDisk);
        Check(savedJson.Contains("\"war_hall\"") && savedJson.Contains("\"tier\": 2") && savedJson.Contains("GuildMaster"), "guild.json holds tier, halls and ranks");
        var before = _guild.StateJson();
        Check(await OpenGuild(FileGuildService()) && _guild.StateJson() == before && _hero.StrengthBonus == strBefore + 2, "a restarted service loads the same guild and bonus");
        long savedAt = UnixMsNow();
        int xpBefore = _hero.Kingdom.XpBonusPercent;
        _hud.ShowTab(_guildPage);
        Click(Find<Button>("GuildHallsView"));
        await Frames(2);
        while (GameCore.Guild.Halls[_guildHall].Id != "sanctum") CycleGuildHall(1);
        Click(_guildBuildButton);
        await Frames(2);
        Check(_guild.Building == "sanctum", "start a Sanctum (the service stores it at once)");
        Check(System.IO.File.ReadAllText(GuildFileOnDisk).Contains($"\"buildDoneUnixMs\": {savedAt + GameCore.Guild.BuildMsPerTier}"), "guild.json keeps the build's real finish time");
        Check(await OpenGuild(FileGuildService(() => savedAt + 5_000)) && _guild.HallState("sanctum").LeftMs(savedAt + 5_000) == GameCore.Guild.BuildMsPerTier - 5_000,
            "a restarted service resumes construction from the saved time");
        Check(await OpenGuild(FileGuildService(() => savedAt + GameCore.Guild.BuildMsPerTier)) && _guild.HallState("sanctum").Tier == 1
              && _hero.Kingdom.XpBonusPercent == xpBefore + 5, "a service started after completion has the finished hall and the bonus is published");
        SkipClock(GameCore.Guild.BuildMsPerTier);
        Check(await OpenGuild(FileGuildService()) && _guild.HallState("sanctum").Tier == 1, "back on the shared clock");
        Click(Find<Button>("GuildMainView"));
        await Frames(2);

        // ---- visits: a shared card, the sample, a raw board save
        _hud.ShowTab(_guildPage);
        Click(Find<Button>("GuildVisitView"));
        await Frames(3);
        Check(_visitView.Visible && DockClear(), "the Visit view clears the board");
        Wear.Apply(_placed.First(p => p.Node.Name == "Mint").Node, WearStage.Damaged);
        Check(SaveBoard(), "save the board (a file to visit)");
        Click(_visitShareButton);
        await Frames(3);
        string cardPath = System.IO.Directory.GetFiles(VisitDirOnDisk, "*.json").SingleOrDefault();
        Check(cardPath != null && _visitSources.Any(s => s.Path == cardPath), "Share mine writes a visit card into the visits folder");
        string cardText = cardPath == null ? "" : System.IO.File.ReadAllText(cardPath);
        string boardText = System.IO.File.ReadAllText(SaveFileOnDisk);
        var cardTime = System.IO.File.GetLastWriteTimeUtc(cardPath ?? SaveFileOnDisk);

        // Sample first.
        _visitSourceIndex = 0;
        RefreshVisitView();
        Check(_visitText.Text.Contains("Rowan of Ashford") && _visitText.Text.Contains("Saved"), "the sample previews its owner and capture time");
        int boardBuildings = _placed.Count;
        Click(_visitGoButton);
        await Frames(8);
        Check(Visiting && !_visitIsGuild && _visit.Owner == "Rowan of Ashford" && HomeHidden(), "Visit opens the sample; your board hides");
        Check(_visitBuildings.Count >= 20 && _visitBuildings.All(b => !_placed.Any(p => p.Node == b)), "the visited buildings are drawn but never join your board");
        string card = _selectionPanel.Body.GetParsedText();
        Check(card.Contains("Saved just now") && card.Contains("expedition due in") && card.Contains("hero was fighting Grey Wolf"),
            $"the card shows presence and activity ({card.Split('\n').ElementAtOrDefault(1)})");
        Check(card.Contains("Hold bonuses · ") && card.Contains("Hero: total level") && card.Contains("Food"), "the card shows their bonus, hero and stores");
        Check(_visitText.GetParsedText().StartsWith("Read-only snapshot") && _visitShareButton.Disabled && _visitSourceButton.Disabled,
            "the dock shows a read-only snapshot with sharing and browsing off");
        Check(CardClear() && DockClear(), "card and dock clear the visited board (day)");
        await Shot("visit_day");
        // Read-only: board shortcuts are refused, nothing on your board or theirs changes.
        int blocked = _visitKeysBlocked;
        foreach (var key in new[] { Key.A, Key.I, Key.Key5, Key.Backspace, Key.G, Key.F, Key.K, Key.F5, Key.Tab })
        {
            KeyPress(key);
            await Frames(1);
        }
        Check(_visitKeysBlocked == blocked + 9 && !_placing && !_training && _encounter == null, "build, train, actions, wear, events, save and Tab are refused");
        int actionsBefore = _lastAction.Count;
        StartPlacing();
        RunBuildingAction(0);
        Check(!_placing && _placed.Count == boardBuildings && _lastAction.Count == actionsBefore, $"the dock's build and action entry points refuse too (placing {_placing}, {_placed.Count} vs {boardBuildings})");
        blocked = _visitKeysBlocked;
        _hud.ShowTab((Control)_encounterButton.GetParent());
        await Frames(2);
        Click(_encounterButton);
        _hud.ShowTab(_saveTools);
        await Frames(2);
        Click(_saveButton);
        Click(_loadButton);
        ShareVisitCard();
        Check(_visitKeysBlocked == blocked + 4 && _encounter == null && HomeHidden()
              && System.IO.Directory.GetFiles(VisitDirOnDisk, "*.json").Length == 1,
            "staff skirmish, Save, Load and sharing also respect the visit guard");
        // A visitor cannot change the guild either: the guild buttons are refused while away, nothing reaches the service.
        blocked = _visitKeysBlocked;
        long guildRev = _guild.Revision;
        int woodHome = _hud.Get("Wood");
        DonateToGuild("Wood");
        StartGuildBuild();
        UnlockGuildTier();
        Check(_visitKeysBlocked == blocked + 3 && _guild.Revision == guildRev && _hud.Get("Wood") == woodHome,
            "donate, build and unlock are refused during a visit (no request sent, stores untouched)");
        Check(_guild.PresenceOf(_player.Id)?.Action == "visiting Rowan of Ashford", "your presence says whom you are visiting");
        _hud.ShowTab(_guildPage);
        await Frames(2);
        var tilesBefore = _visit.Tiles;
        ClickAt(Screen(TileCenter(3, 3)));
        await Frames(3);
        Check(_visitPick == (3, 3) && _selectionPanel.Body.GetParsedText().Contains("D4 Academy · clean") && ReferenceEquals(tilesBefore, _visit.Tiles),
            "a click only inspects the tile (D4 Academy)");
        ClickAt(Screen(TileCenter(3, 4)));
        await Frames(3);
        Check(_selectionPanel.Body.GetParsedText().Contains("E4 Watchtower · under construction"), "a site reads as under construction");
        foreach (var key in new[] { Key.Q, Key.E, Key.Home })
        {
            int r = _keysRouted;
            KeyPress(key);
            await Frames(1);
            Check(_keysRouted == r + 1, $"camera key {key} works while visiting");
        }
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(30);
        Check(CardClear() && DockClear(), "card and dock clear the visited board (night)");
        await Shot("visit_night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);

        // The shared card: switch straight from one visit to another.
        Click(_visitGoButton); // leave
        await Frames(3);
        Check(!Visiting && HomeShown(), "Leave visit restores your board");
        _visitSourceIndex = _visitSources.FindIndex(s => s.Path == cardPath);
        Click(_visitGoButton);
        await Frames(8);
        Check(Visiting && _visit.Owner == _player.Name && _visit.Source == "visit card" && _visit.Hero != null, "your visit card opens as a snapshot");
        Check(_visit.OwnerId == MyGuildId && cardText.Contains($"\"ownerId\": \"{MyGuildId}\""), "the visit card carries your account id");
        var mint = _visit.Tiles.FirstOrDefault(t => t.Kind == "Mint");
        Check(mint.State == BuildingState.Damaged, "the card carries the board's wear (damaged Mint)");
        Check(_visit.Modifiers.SameEffect(boardOnly with { }) || _visit.Modifiers.SameEffect(ReadKingdom()), "the card's kingdom bonus is the board's own (no guild part)");
        KeyPress(Key.Escape);
        await Frames(3);

        // A raw board save (your own F5 file) visits too.
        ScanVisitSources();
        _visitSourceIndex = _visitSources.FindIndex(s => s.Label == "Your last board save");
        Check(_visitSourceIndex > 0, "your last board save is listed");
        Click(_visitGoButton);
        await Frames(6);
        Check(Visiting && _visit.Source == "board save" && _visit.Tiles.Any(t => t.Kind == "Mint" && t.State == BuildingState.Damaged), "a board save opens as a snapshot");
        KeyPress(Key.Escape);
        await Frames(3);
        Check(System.IO.File.ReadAllText(cardPath ?? SaveFileOnDisk) == cardText && System.IO.File.GetLastWriteTimeUtc(cardPath ?? SaveFileOnDisk) == cardTime
              && System.IO.File.ReadAllText(SaveFileOnDisk) == boardText, "visiting never writes the files it reads");
        ShareVisitCard();
        Check(System.IO.Directory.GetFiles(VisitDirOnDisk, "*.json").Length == 2 && System.IO.File.ReadAllText(cardPath ?? SaveFileOnDisk) == cardText,
            "sharing from home creates a fresh copy and leaves existing cards intact");
        System.IO.File.WriteAllText($"{VisitDirOnDisk}/broken.json", "{ not json");
        ScanVisitSources();
        _visitSourceIndex = _visitSources.FindIndex(s => s.Label == "broken");
        RefreshVisitView();
        Click(_visitGoButton);
        await Frames(2);
        Check(!Visiting && _visitText.Text.Contains("Cannot visit"), "a damaged file is refused and you stay home");
        Wear.Apply(_placed.First(p => p.Node.Name == "Mint").Node, WearStage.Clean);

        // ---- the HTTP adapter against a real local test server (MainGuildHttpCheck)
        await GuildHttpChecks(Check, Frames, Click, Shot, DockClear, Fits);

        // ---- everything else still works
        Check(HomeShown() && _placed.Count == boardBuildings, "home board back, unchanged");
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (row, col) == (r, c),
                $"free tile {TileName(row, col)} is reachable with the Guild tab open");
        KeyPress(Key.A);
        await Frames(2);
        Check(_placing, "A starts placing again at home");
        KeyPress(Key.Escape);
        await Frames(1);
        _selected = _placed.FindIndex(p => p.Node.Name == "Farm");
        _unitSelected = false;
        int food = _hud.Get("Food");
        KeyPress(Key.Key5);
        await Frames(2);
        Check(_hud.Get("Food") > food, "building actions work at home");
        _hud.ShowTab(_heroPage);
        await Frames(2);
        Click(Find<Button>("HeroCombatView"));
        await Frames(3);
        Check(_skillOverlay.Visible && !_skillOverlay.GetGlobalRect().Intersects(_hud.Dock.GetGlobalRect()), "the combat overlay is still there");
        bool offline = _hero.OfflineCombat;
        Click(_offlineToggle);
        await Frames(2);
        Check(_hero.OfflineCombat != offline, "the Offline combat switch flips");
        Click(_offlineToggle);
        while (!_hero.FoePresent) AdvanceHero(GameCore.Hero.TickMs);
        int routed = _keysRouted;
        KeyPress(Key.Key8);
        await Frames(1);
        Check(_keysRouted == routed + 1 && _hero.Queued == ActiveSkill.Guard, "skill keys queue in the core");
        while (_hero.ExpeditionOut) AdvanceHero(GameCore.Hero.TickMs);
        Check(SendExpedition() && _hero.ExpeditionOut, "expeditions set out");
        Click(Find<Button>("HeroSkillsView"));
        await Frames(2);
        Check(_setText.Text.Contains("Warden") && DockClear(), $"gear sets show (status '{_hud.Status.Text}', dock {_hud.Dock.GetGlobalRect()}, board {string.Join(" ", BoardPolygon())})");
        Click(Find<Button>("HeroMasteryView"));
        await Frames(2);
        Check(_masteryLabel.Text.StartsWith("Mastery") && DockClear(), "mastery shows");
        Check(_staff && _hud.Staff, "staff tools are on in batch runs");
        KeyPress(Key.K);
        await Frames(4);
        Check(_encounter != null, "K (staff) starts a skirmish again");
        KeyPress(Key.K);
        await Frames(2);
        KeyPress(Key.Tab);
        await Frames(1);
        Check(!_unitSelected, "Tab still selects buildings");

        foreach (var f in new[] { GuildFileOnDisk, SaveFileOnDisk, HeroFileOnDisk })
            if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
        if (System.IO.Directory.Exists(VisitDirOnDisk)) System.IO.Directory.Delete(VisitDirOnDisk, true);
        GD.Print(passed ? "Guild check passed" : "Guild check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
