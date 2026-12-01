using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>`-- --research` batch check (partial <see cref="Main"/>). Needs a window (1280×720).</summary>
public partial class Main
{
    /// <summary>Wraps a guild service; can hold its research start / claim replies (to test "nothing changes until confirmed").</summary>
    private sealed class HeldResearchService(LocalGuildService service) : IGuildService, IResearchService
    {
        public TaskCompletionSource<bool> Gate { get; private set; }
        public void Hold() => Gate = new TaskCompletionSource<bool>();
        public void Release() { var g = Gate; Gate = null; g?.SetResult(true); }
        public bool Remote => service.Remote;
        public Task<GuildReply> Fetch(string actorId) => service.Fetch(actorId);
        public Task<GuildReply> Found(string actorId, string actorName, string guildName) => service.Found(actorId, actorName, guildName);
        public Task<GuildReply> Donate(string actorId, string store, int amount) => service.Donate(actorId, store, amount);
        public Task<GuildReply> StartBuild(string actorId, string hallId) => service.StartBuild(actorId, hallId);
        public Task<GuildReply> UnlockTier(string actorId) => service.UnlockTier(actorId);
        public Task<GuildReply> ReportPresence(string actorId, string name, string action) => service.ReportPresence(actorId, name, action);
        public Task<GuildReply> ReportStores(string actorId, IReadOnlyDictionary<string, long> stores) => service.ReportStores(actorId, stores);
        public Task<RaidReply> FetchRaids(string actorId) => service.FetchRaids(actorId);
        public Task<RaidReply> DeclareRaid(string actorId, RaidFighter attacker, RaidTarget target) => service.DeclareRaid(actorId, attacker, target);
        public Task<RaidReply> ClaimRaid(string actorId, string raidId) => service.ClaimRaid(actorId, raidId);
        public Task<ResearchReply> FetchResearch(string actorId) => service.FetchResearch(actorId);
        public async Task<ResearchReply> StartResearch(string actorId, string techId)
        {
            if (Gate is { } g) await g.Task;
            return await service.StartResearch(actorId, techId);
        }
        public async Task<ResearchReply> ClaimResearch(string actorId, string techId)
        {
            if (Gate is { } g) await g.Task;
            return await service.ClaimResearch(actorId, techId);
        }
    }

    /// <summary>Loops <see cref="RemoteGuildService"/> into an in-process service through <see cref="GuildApi.Handle"/> (the wire path).</summary>
    private sealed class LoopTransport(IGuildService server, string account) : IGuildTransport
    {
        public string Endpoint => "http://loop.test";
        public Task<GuildHttpResponse> Send(GuildHttpRequest request) =>
            GuildApi.Handle(server, request.Path, request.Body, request.Bearer == "loop-token" ? account : null);
    }

    /// <summary>
    /// Research trees: the Research tab lists the shared tree from the service, a start holds the cost on the strip and
    /// debits it only after the service confirms, the countdown runs on the service clock, an early claim is refused, a
    /// claim applies the bonus only after confirmation (and reaches the hero through the kingdom snapshot), progress
    /// survives a restarted stub on the same file, the HTTP client path works with a token, the tab reads by day and by
    /// snowy night and clears the 6×6 board, and the guild, donations, raids, hero, gear, mastery, skills, offline switch,
    /// expeditions, board actions and staff tools still work. Saves research_*.png. Uses in-memory stores only.
    /// </summary>
    private async void BatchResearch()
    {
        string dir = ExportDir();
        string tag = System.Guid.NewGuid().ToString("N");
        _guildPath = $"{dir}/research_guild_check_{tag}.json";
        _raidPath = $"{dir}/research_raid_check_{tag}.json";
        _researchPath = $"{dir}/research_check_{tag}.json";
        _heroPath = $"{dir}/research_hero_check_{tag}.json";
        _savePath = $"{dir}/research_board_check_{tag}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Research check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/research_{name}.png";
            var error = GetViewport().GetTexture().GetImage().SavePng(path);
            Check(error == Error.Ok, $"save {path}: {error}");
            if (error == Error.Ok) GD.Print($"Saved {path}");
        }
        void KeyPress(Key key)
        {
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
            GetViewport().PushInput(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
        }
        void Click(Control c)
        {
            var at = c.GetGlobalRect().GetCenter();
            GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }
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
        bool Fits(Control c) => c.GetCombinedMinimumSize().X <= c.Size.X + 0.5f;
        bool TextFits(RichTextLabel r) => r.GetContentHeight() <= r.Size.Y + 1f || r.ScrollActive;
        bool Near(long a, long b, long slack = 6) => System.Math.Abs(a - b) <= slack; // the strip trickles up a little each second
        async Task Idle()
        {
            for (int i = 0; i < 120 && (_guildBusy || _researchBusy || _raidBusy || _researchSpending); i++) await Frames(1);
            await Frames(2);
        }

        _heroLive = false;
        _guildLive = false;
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        _hero = new GameCore.Hero(2026, ClockNow);
        ResetKingdomFor(_hero);
        foreach (var s in GameHud.StoreNames) _hud.Set(s, 1000);
        long skew = 0; // moves the stub's clock (the service clock) ahead of the shared clock
        var researchFile = new MemoryGuildStore();
        var local = new LocalGuildService(new MemoryGuildStore(), () => ClockNow + skew, new MemoryGuildStore()) { ResearchStore = researchFile };
        var held = new HeldResearchService(local);
        await OpenGuild(held);
        _hud.ShowTab(_researchPage);
        await Frames(4);

        // ---- the tab: the shared tree from the service, readable, clear of the board
        Check(_research != null && _research.Completed.Count == 0 && _research.Active == null, "the service sends an empty research view");
        Check(_researchList.GetParsedText().Split('\n').Length == ResearchTree.Techs.Count && _researchList.GetParsedText().Contains("Field Drills"),
            "every tech of the shared tree is listed");
        Check(DockClear() && TextFits(_researchList), $"the Research tab clears the board (dock {_hud.Dock.GetGlobalRect()})");
        Check(new[] { "BuildTab", "StoresTab", "YouTab", "HeroTab", "GuildTab", "ResearchTab", "StaffTab" }.All(n => Fits(Find<Button>(n))),
            "the six player tabs and Staff fit the dock");
        Check(Fits(_researchActionButton) && Fits(_researchPrevButton) && _researchActionButton.Text == "Start" && !_researchActionButton.Disabled,
            "Start shows its whole label and is enabled for Field Drills");
        Check(_researchCost.Text == "Start cost · 60 Food · 40 Wood" && _researchDetail.Text == "Reward · +2 Attack"
              && _researchStatusLabel.Text == "30s · real time", "cost, reward and real-time duration have separate labels");
        CycleResearch(2);
        Check(PickedTech.Id == "tempered_steel" && _researchActionButton.Text == "Locked" && _researchActionButton.Disabled
            && _researchStatusLabel.Text == "Needs Field Drills", $"a locked tech says what it needs ({_researchStatusLabel.Text})");
        CycleResearch(-2);
        await Shot("tree_day");

        // ---- start: the cost is held, not taken, until the service confirms
        int attackBefore = _hero.AttackBonus;
        long food0 = _hud.Get("Food"), wood0 = _hud.Get("Wood");
        held.Hold();
        Click(_researchActionButton);
        await Frames(3);
        Check(_researchSpending && _researchStatusLabel.Text == "Waiting · Starting Field Drills", $"the start is pending ({_researchStatusLabel.Text})");
        Check(Near(_hud.Get("Food"), food0) && _hud.Available("Food") <= _hud.Get("Food") - 60 && _research.Active == null,
            "while pending the strip still shows the cost (held) and nothing is under way");
        Check(!SaveBoard() && !LoadBoard() && GuildSwitchBlocked(), "board saves, loads and service switches wait for the payment reply");
        held.Release();
        await Frames(4);
        Check(!_researchSpending && _research.Active?.TechId == "field_drills" && _hud.Available("Food") == _hud.Get("Food"),
            "the confirmed start is under way and the hold is released");
        Check(Near(_hud.Get("Food"), food0 - 60) && Near(_hud.Get("Wood"), wood0 - 40), $"the strip paid 60 Food and 40 Wood after Ok ({_hud.Get("Food")}, {_hud.Get("Wood")})");
        Check(_storesReported != null && Near(_storesReported["Food"], _hud.Get("Food")) && local.FetchResearch(MyGuildId).Result.Stores?["Food"] == _storesReported["Food"],
            "the service's store copy paid the same cost");
        Check(_research.Active.FinishesAtUnixMs - _research.Active.StartedAtUnixMs == 30_000 && _researchStatusLabel.Text.Contains("left"),
            $"the countdown runs on the service clock ({_researchStatusLabel.Text})");
        Check(_researchActionButton.Text == "Under way" && Fits(_researchActionButton) && _researchActionButton.Disabled && _hero.AttackBonus == attackBefore,
            "no bonus while researching");
        Check(researchFile.Text?.Contains("field_drills") == true, "the stub wrote research.json before confirming");
        CycleResearch(1);
        Check(_researchActionButton.Disabled && _researchStatusLabel.Text == "Field Drills is still under way", "one research at a time");
        CycleResearch(-1);

        // ---- an early claim is refused by the service
        ClaimResearchTech(ResearchTree.Find("field_drills"));
        await Frames(3);
        Check(_researchStatus.StartsWith("Claim declined · Field Drills finishes in") && _hero.AttackBonus == attackBefore && _researchClaimsApplied == 0,
            $"an early claim is declined and changes nothing ({_researchStatus})");

        // ---- a restarted stub on the same file keeps the wall-clock finish time
        long finishes = _research.Active.FinishesAtUnixMs;
        var restarted = new LocalGuildService(new MemoryGuildStore(), () => ClockNow + skew, new MemoryGuildStore()) { ResearchStore = new MemoryGuildStore(researchFile.Text) };
        Check(restarted.FetchResearch(MyGuildId).Result.View?.Active?.FinishesAtUnixMs == finishes, "the finish time survives a restart");

        // ---- the service clock passes the finish time: Claim, and the bonus only after confirmation
        skew += 30_000;
        SyncResearch();
        await Frames(4);
        Check(_researchActionButton.Text == "Claim" && !_researchActionButton.Disabled && _researchStatusLabel.Text == "Ready · press Claim",
            $"a finished research offers Claim ({_researchActionButton.Text} · {_researchStatusLabel.Text})");
        await Shot("ready_day");
        held.Hold();
        Click(_researchActionButton);
        await Frames(3);
        Check(_hero.AttackBonus == attackBefore && _hero.Kingdom.Research is not { IsEmpty: false }, "while the claim is pending the hero is unchanged");
        held.Release();
        await Frames(4);
        Check(_researchClaimsApplied == 1 && _research.IsDone("field_drills") && _hero.AttackBonus == attackBefore + 2
            && _hero.Kingdom.Research?.AttackBonus == 2, $"the confirmed claim adds +2 Attack (Atk {_hero.AttackBonus})");
        Check(_researchBonus.Text == "Research bonus · Atk +2" && _researchList.GetParsedText().Contains("✓ Field Drills"), "the tab shows the claimed bonus");
        ClaimResearchTech(ResearchTree.Find("field_drills"));
        await Frames(3);
        Check(_researchClaimsApplied == 1 && _hero.AttackBonus == attackBefore + 2, "a second claim applies nothing");

        // ---- short stores: refused before asking
        CycleResearch(2);
        _hud.Set("Stone", 10);
        RefreshResearchUi();
        Check(PickedTech.Id == "tempered_steel" && _researchActionButton.Disabled && _researchStatusLabel.Text.StartsWith("Need 80 Stone · you have 1"),
            $"a short strip disables Start ({_researchStatusLabel.Text})");
        _hud.Set("Stone", 1000);
        RefreshResearchUi();

        // ---- Hero ▸ Kingdom lists the research part
        _hud.ShowTab(_heroPage);
        Click(Find<Button>("HeroKingdomView"));
        await Frames(3);
        Check(_kingdomSources.GetParsedText().Contains("Research · Atk +2") && DockClear(), "Hero ▸ Kingdom lists the research bonus");

        // ---- snowy night: readable and clear
        _hud.ShowTab(_researchPage);
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Idle();
        StartResearchTech(ResearchTree.Find("tempered_steel"));
        await Frames(2);
        await Idle();
        Check(_research.Active?.TechId == "tempered_steel" && DockClear() && TextFits(_researchList), "a second research runs and the tab clears the board at night");
        await Shot("night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(2);
        await Shot("researching_day");

        // ---- the HTTP client path (RemoteGuildService → GuildApi → service), signed in with a token
        var server = new LocalGuildService(new MemoryGuildStore(), () => ClockNow, new MemoryGuildStore()) { ResearchStore = new MemoryGuildStore() };
        var remote = new RemoteGuildService(new LoopTransport(server, "acct-1")) { AccessToken = "loop-token" };
        await OpenGuild(remote);
        await Frames(4);
        Check(_research != null && _research.Completed.Count == 0, "a remote service sends its own research view (the old one is cleared)");
        Check(_hero.AttackBonus == attackBefore, "switching services drops the old service's research bonus");
        _researchPick = 1; // Herb Lore
        await Idle();
        long food1 = _hud.Get("Food");
        StartResearchTech(ResearchTree.Find("herb_lore"));
        await Frames(2);
        await Idle();
        Check(_research.Active?.TechId == "herb_lore" && server.FetchResearch("acct-1").Result.View?.Active?.TechId == "herb_lore"
            && Near(_hud.Get("Food"), food1 - 80), "over HTTP the token's account starts research and the strip pays after Ok");

        // ---- existing features still answer
        await OpenGuild(new LocalGuildService(new MemoryGuildStore(), () => ClockNow, new MemoryGuildStore()));
        await Frames(2);
        _hud.ShowTab(_guildPage);
        await Idle();
        FoundGuild();
        await Frames(2);
        await Idle();
        long wood = _hud.Get("Wood");
        DonateToGuild("Wood");
        await Frames(2);
        await Idle();
        Check(_guild != null && _guild.Treasury("Wood") == GameCore.Guild.DonateStep && Near(_hud.Get("Wood"), wood - GameCore.Guild.DonateStep),
            "founding a guild and donating (paid from the service copy) still work");
        SyncRaids();
        await Frames(3);
        Check(_raids is { Ok: true } && _raids.Targets.Count > 0, "raids still answer");
        _selected = _placed.FindIndex(p => p.Node.Name == "Farm");
        _unitSelected = false;
        int foodNow = _hud.Get("Food");
        KeyPress(Key.Key5);
        await Frames(2);
        Check(_hud.Get("Food") > foodNow, "building actions work at home");
        _hud.ShowTab(_heroPage);
        await Frames(2);
        Click(Find<Button>("HeroCombatView"));
        await Frames(3);
        bool offlineOn = _hero.OfflineCombat;
        Click(_offlineToggle);
        await Frames(2);
        Check(_hero.OfflineCombat != offlineOn, "the Offline combat switch flips");
        Click(_offlineToggle);
        while (!_hero.FoePresent) AdvanceHero(GameCore.Hero.TickMs);
        KeyPress(Key.Key8);
        await Frames(1);
        Check(_hero.Queued == ActiveSkill.Guard, "skill keys queue in the core");
        while (_hero.ExpeditionOut) AdvanceHero(GameCore.Hero.TickMs);
        Check(SendExpedition() && _hero.ExpeditionOut, "expeditions set out");
        Click(Find<Button>("HeroSkillsView"));
        await Frames(2);
        Check(_setText.Text.Length > 0 && DockClear(), "gear sets show");
        Click(Find<Button>("HeroMasteryView"));
        await Frames(2);
        Check(_masteryLabel.Text.StartsWith("Mastery") && DockClear(), "mastery shows");
        Check(_staff && _hud.Staff, "staff tools are on in batch runs");
        KeyPress(Key.K);
        await Frames(4);
        Check(_encounter != null, "K (staff) starts a skirmish");
        KeyPress(Key.K);
        await Frames(2);

        foreach (var f in new[] { GuildFileOnDisk, RaidFileOnDisk, ResearchFileOnDisk, SaveFileOnDisk, HeroFileOnDisk })
            if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
        GD.Print(passed ? "Research check passed" : "Research check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
