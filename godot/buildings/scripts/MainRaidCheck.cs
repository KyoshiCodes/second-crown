using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>`-- --raid` batch check (partial <see cref="Main"/>). Needs a window (1280×720).</summary>
public partial class Main
{
    /// <summary>Wraps a guild service and can hold its FetchRaids replies (to test "nothing changes until confirmed").</summary>
    private sealed class HeldRaidService(IGuildService service) : IGuildService
    {
        public TaskCompletionSource<RaidReply> Held { get; private set; }
        public RaidReply LastClaim { get; private set; }
        public void Hold() => Held = new TaskCompletionSource<RaidReply>();
        public void Release() => Held = null;
        public bool Remote => service.Remote;
        public Task<GuildReply> Fetch(string actorId) => service.Fetch(actorId);
        public Task<GuildReply> Found(string actorId, string actorName, string guildName) => service.Found(actorId, actorName, guildName);
        public Task<GuildReply> Donate(string actorId, string store, int amount) => service.Donate(actorId, store, amount);
        public Task<GuildReply> StartBuild(string actorId, string hallId) => service.StartBuild(actorId, hallId);
        public Task<GuildReply> UnlockTier(string actorId) => service.UnlockTier(actorId);
        public Task<GuildReply> ReportPresence(string actorId, string name, string action) => service.ReportPresence(actorId, name, action);
        public Task<GuildReply> ReportStores(string actorId, IReadOnlyDictionary<string, long> stores) => service.ReportStores(actorId, stores);
        public Task<RaidReply> FetchRaids(string actorId) => Held?.Task ?? service.FetchRaids(actorId);
        public Task<RaidReply> DeclareRaid(string actorId, RaidFighter attacker, RaidTarget target) => service.DeclareRaid(actorId, attacker, target);
        public async Task<RaidReply> ClaimRaid(string actorId, string raidId) => LastClaim = await service.ClaimRaid(actorId, raidId);
    }

    /// <summary>
    /// Asynchronous PvP: Guild ▸ Raid lists the service's provinces, a declared raid marches on the service clock, the
    /// defender and your stores stay as they were until the service confirms, the result matches an offline
    /// <see cref="RaidRules.Resolve"/> of the same declaration, the replay shows, loot lands once, a province can be
    /// scouted read-only and redraws with the confirmed damage, a visited snapshot can be raided while the visit stays
    /// read-only, the defender notice appears (local stub and a server reply), reads by day and night and clears the
    /// board, the dock and card clear the 6×6 board by day and by snowy night, and the guild, hero, gear, mastery,
    /// skills, offline switch, expeditions, board actions and staff tools still work. Saves raid_*.png. Uses its own
    /// in-memory and temporary stores; never touches guild.json, raids.json, hero.json or board_save.json.
    /// </summary>
    private async void BatchRaid()
    {
        string dir = ExportDir();
        string tag = System.Guid.NewGuid().ToString("N");
        _guildPath = $"{dir}/raid_guild_check_{tag}.json";
        _raidPath = $"{dir}/raid_check_{tag}.json";
        _heroPath = $"{dir}/raid_hero_check_{tag}.json";
        _savePath = $"{dir}/raid_board_check_{tag}.json";
        _visitDir = $"{dir}/raid_visits_{tag}";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Raid check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/raid_{name}.png";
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
        bool CardClear() => !_selectionPanel.Visible || Clear(_selectionPanel.Panel);
        bool Fits(Control c) => c.GetCombinedMinimumSize().X <= c.Size.X + 0.5f;
        bool HomeShown() => _homeHidden.Count == 0 && FindChild("Board", false, false) is Node3D { Visible: true } && _visitRoot == null;
        string Fingerprint(RaidResult r) => $"{r.Seed}|{r.Summary}|{r.AttackerHpLeft}|{r.DefenderHpLeft}|{r.Damaged}|{string.Join("/", r.Replay.Select(l => $"{l.AtUnixMs}:{l.Text}"))}";

        _heroLive = false;
        _guildLive = false;
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        _hero = new GameCore.Hero(2026, ClockNow);
        foreach (var sk in SkillSet.All) _hero.Skills.Set(sk, XpTable.XpForLevel(60)); // far above Greywater's garrison
        ResetKingdomFor(_hero);
        foreach (var s in GameHud.StoreNames) _hud.Set(s, 1000);
        var raidStore = new MemoryGuildStore();
        var local = new LocalGuildService(new MemoryGuildStore(), () => ClockNow, raidStore);
        var held = new HeldRaidService(local);
        await OpenGuild(held);
        _hud.ShowTab(_guildPage);
        await Frames(4);

        // ---- the Raid view
        Check(Fits(Find<Button>("GuildMainView")) && Fits(Find<Button>("GuildHallsView")) && Fits(Find<Button>("GuildVisitView")) && Fits(_raidViewButton),
            "the four guild views (Treasury · Halls · Visit · Raid) fit the dock");
        Click(_raidViewButton);
        await Frames(3);
        Check(_raidView.Visible && !_guildFeedback.Visible && DockClear(), $"Guild ▸ Raid opens and clears the board (dock {_hud.Dock.GetGlobalRect()})");
        Check(_raids != null && _raids.Targets.Count == 3 && RaidTargets().Count == 3 && _raidTargetButton.Text.StartsWith("Greywater Ford (1/3)"),
            $"three held provinces come from the service ({_raidTargetButton.Text})");
        Check(Fits(_raidDeclareButton) && Fits(_raidScoutButton) && !_raidDeclareButton.Disabled && _raidStatusLabel.Text == "Province raid target",
            "Declare and Scout show whole labels and identify the target type");
        CycleRaidTarget(1);
        CycleRaidTarget(-1);
        var ford = SelectedRaidTarget();
        Check(ford.Id == "province:greywater" && _raidText.GetParsedText().Contains("the Ashen Banner"), "the target card shows the holder and garrison");

        // ---- declare: a request; nothing about the defender changes yet
        int food = _hud.Get("Food"), gold = _hud.Get("Gold");
        long declaredAt = ClockNow;
        Click(_raidDeclareButton);
        await Frames(2);
        var raid = MarchingRaid;
        Check(raid != null && raid.DeclaredAtUnixMs == declaredAt && raid.ArrivesAtUnixMs == declaredAt + RaidRules.MarchMs && raid.TargetId == ford.Id,
            "Declare raid sends one request; the service stamps the march on its clock");
        Check(_raidDeclareButton.Disabled && _raidDeclareButton.Text == "Marching…" && _raidStatusLabel.Text.StartsWith("30s left"),
            $"one raid at a time; the status counts down ({_raidStatusLabel.Text})");
        Check(_raids.Target(ford.Id).Stores["Food"] == ford.Stores["Food"] && _raidLootApplied == 0 && _raidLootTotals.Count == 0, "the defender and your stores are unchanged while marching");
        Check(RaidPresenceOk(), "your presence says you are raiding");
        await Shot("marching_day");

        // Arrival with the service reply held: nothing changes on screen until it is confirmed.
        held.Hold();
        SkipClock(RaidRules.MarchMs);
        _raidDueRetryAt = 0;
        UpdateRaids(0);
        await Frames(2);
        Check(_raidBusy && MarchingRaid != null && _raids.Target(ford.Id).Stores["Food"] == ford.Stores["Food"] && _raidLootApplied == 0
              && _raidStatusLabel.Text.StartsWith("Waiting") == false && _raidStatusLabel.Text.Contains("Arrived"),
            $"arrival waits for the service; the defender stays as last confirmed ({_raidStatusLabel.Text})");
        held.Held.SetException(new System.Exception("network down"));
        await Frames(2);
        Check(!_raidBusy && MarchingRaid != null && _raids.Target(ford.Id).Revision == 1 && _raidLootApplied == 0,
            "a failed reply changes nothing (last confirmed raids kept)");
        held.Hold();
        _raidDueRetryAt = 0;
        UpdateRaids(0);
        held.Held.SetResult(RaidReply.Unavailable("Raid ledger not loaded"));
        await Frames(2);
        Check(_raidUnavailable && MarchingRaid != null && _raids.Target(ford.Id).Revision == 1 && _raidDeclareButton.Disabled,
            "an Unavailable reply changes nothing and pauses raiding");
        held.Release();
        _raidDueRetryAt = 0;
        UpdateRaids(0);
        await Frames(4);
        var done = _raids.Raid(raid.Id);
        Check(done is { Status: RaidStatus.Resolved, Result: not null } && !_raidUnavailable, "the confirmed reply resolves the raid");
        var offline = RaidRules.Resolve(MyGuildId, raid.Attacker, ford, raid.DeclaredAtUnixMs, raid.ArrivesAtUnixMs);
        Check(done?.Result != null && Fingerprint(done.Result) == Fingerprint(offline), "the service's result is exactly an offline Resolve of the same declaration");
        Check(offline.Victory && _raids.Target(ford.Id).Stores["Food"] == ford.Stores["Food"] - offline.Loot["Food"] && _raids.Target(ford.Id).Revision == 2,
            $"the defender changes with the confirmed result ({offline.Summary})");
        Check(NoticesShown.Count == 0 && !_hud.NoticePanel.Visible, "a province raid makes no defender notice (its holder is not a player)");
        for (int i = 0; i < 4 && _raidLootApplied == 0; i++)
        {
            UpdateRaids(0);
            await Frames(2);
        }
        bool LootIs(System.Collections.Generic.IReadOnlyDictionary<string, int> loot) => loot.All(kv => _raidLootTotals.GetValueOrDefault(kv.Key) == kv.Value) && _raidLootTotals.Count == loot.Count;
        Check(_raidLootApplied == 1 && LootIs(offline.Loot) && _hud.Get("Food") >= food + offline.Loot["Food"] && _hud.Get("Gold") >= gold + offline.Loot["Gold"]
              && _raids.Raid(raid.Id).LootClaimed, $"the loot lands once a claim is confirmed (Food {_hud.Get("Food")} vs {food})");
        for (int i = 0; i < 6; i++)
        {
            UpdateRaids(0);
            await Frames(1);
        }
        var confirmedLedger = _raids;
        await RaidCall(_ => Task.FromResult(held.LastClaim with { Revision = confirmedLedger.Revision - 1 }), claimId: raid.Id);
        Check(_raidLootApplied == 1 && LootIs(offline.Loot) && !(await local.ClaimRaid(MyGuildId, raid.Id)).Ok,
            "a replayed payout is never applied twice");
        Check(ReferenceEquals(_raids, confirmedLedger), "a stale claim reply cannot roll back the confirmed ledger");
        Check(_raidResultLabel.Text == "Victory · Greywater Ford" && _raidText.GetParsedText().Contains("Loot collected")
              && _raidResultLabel.TooltipText.Contains(ClockTime(raid.ArrivesAtUnixMs)), "result and wall-clock arrival are visible before scrolling");
        Check(_raidDeclareButton.Disabled && _raidDeclareButton.TooltipText.StartsWith("Raid again in"), "a cooldown before raiding the same province again");
        await Shot("result_day");
        Click(_raidReplayButton);
        await Frames(2);
        var replay = _raidText.GetParsedText();
        Check(replay.StartsWith("+00:00.0") && replay.Contains("+00:30.0") && offline.Replay.All(l => replay.Contains(l.Text))
              && _raidText.ScrollActive && DockClear() && _raidResultLabel.IsVisibleInTree(), "all replay events use recorded times and the outcome stays pinned");
        await Shot("replay_day");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(16);
        Check(DockClear() && _raidText.IsVisibleInTree() && _raidStatusLabel.IsVisibleInTree(), "the Raid view stays inside the dock at snowy night");
        await Shot("replay_night");
        Click(_raidReplayButton);
        await Frames(2);
        await Shot("result_night");

        // ---- scouting: a read-only look at the province, drawn from the service's copy (with the damage)
        Click(_raidScoutButton);
        await Frames(8);
        Check(Visiting && _visitRaidId == ford.Id && _visit.Tiles.SequenceEqual(_raids.Target(ford.Id).Tiles)
              && _visit.Tiles.Any(t => t.State == BuildingState.Worn), "Scout opens the province as the service holds it (one building worn)");
        Check(_selectionPanel.Body.GetParsedText().Contains("Held province") && CardClear() && DockClear(), "the scouting card and dock clear the board at night");
        await Shot("scout_night");
        int blocked = _visitKeysBlocked;
        KeyPress(Key.A);
        await Frames(1);
        Check(_visitKeysBlocked == blocked + 1 && !_placing, "scouting is read-only (board keys refused)");
        KeyPress(Key.Escape);
        await Frames(3);
        Check(!Visiting && HomeShown() && _visitRaidId == null, "Esc leaves the province");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);

        // ---- a visited snapshot: raid it as a separate action; the visit stays read-only
        Click(Find<Button>("GuildVisitView"));
        await Frames(2);
        Check(Fits(_visitGoButton) && Fits(_visitShareButton) && Fits(_visitRaidButton) && _visitRaidButton.Disabled, "Visit shows Raid (off at home)");
        _visitSourceIndex = 0;
        Click(_visitGoButton);
        await Frames(8);
        Check(Visiting && _visit.Owner == "Rowan of Ashford" && !_visitRaidButton.Disabled && _visitRaidButton.Text == "Plan raid", "visiting the sample offers raid planning");
        var visitTiles = _visit.Tiles;
        var savedTiles = visitTiles.Select(t => (t.Row, t.Col, t.State, t.Tier)).ToArray();
        var visitStores = _visit.Stores;
        Click(_visitRaidButton);
        await Frames(3);
        var snap = SelectedRaidTarget();
        Check(_raidView.Visible && snap.Kind == RaidTargetKind.Snapshot && snap.Holder == "Rowan of Ashford" && _raidTargetButton.Text.StartsWith("Rowan of Ashford's hold (1/"),
            "Plan raid opens Guild ▸ Raid with the visited hold selected");
        Check(_visit.OwnerId == SampleOwnerId && snap.HolderId == SampleOwnerId, "the visited hold's account id rides on its raid target");
        Check(MarchingRaid == null && _raids.Target(snap.Id) == null && _raidStatusLabel.Text == "Snapshot raid target",
            "planning selects a target without declaring a raid");
        Check(_raidViewButton.ButtonPressed && !Find<Button>("GuildVisitView").ButtonPressed && !_visitView.Visible, "only the Raid tab is lit");
        Click(_raidDeclareButton);
        await Frames(2);
        Check(MarchingRaid?.TargetId == snap.Id && ReferenceEquals(_visit.Tiles, visitTiles), "a raid on the visited hold is declared; the snapshot is untouched");
        Check(_selectionPanel.Body.GetParsedText().Contains("Service raid · Marching"), "the visit card identifies the service's marching raid");
        blocked = _visitKeysBlocked;
        foreach (var key in new[] { Key.A, Key.Key5, Key.F5 })
        {
            KeyPress(key);
            await Frames(1);
        }
        Check(_visitKeysBlocked == blocked + 3, "the visit stays read-only while the raid marches");
        SkipClock(RaidRules.MarchMs);
        _raidDueRetryAt = 0;
        for (int i = 0; i < 6; i++)
        {
            UpdateRaids(0);
            await Frames(2);
        }
        var snapDone = _raids.Raids.First(r => r.TargetId == snap.Id);
        Check(snapDone.Result != null && ReferenceEquals(_visit.Tiles, visitTiles) && ReferenceEquals(_visit.Stores, visitStores)
              && savedTiles.SequenceEqual(_visit.Tiles.Select(t => (t.Row, t.Col, t.State, t.Tier))),
            "the raid resolves; the snapshot on screen is exactly as it was read");
        string card = _selectionPanel.Body.GetParsedText();
        Check(card.Contains("Service raid · Victory") && card.Contains("Saved stores") && CardClear(), "the visit card separates the service result from the frozen stores");

        // ---- the defender notice: the stub shows what the hold's owner would get from a server
        await Frames(2);
        var stubNotice = NoticesShown.LastOrDefault();
        var snapResult = snapDone.Result!;
        Check(NoticesShown.Count == 1 && stubNotice is { Local: true, Holder: "Rowan of Ashford" } && stubNotice.RaidId == snapDone.Id
              && stubNotice.Outcome == snapResult.Outcome && stubNotice.LootTaken == (snapResult.Victory && snapResult.LootTotal > 0),
            $"a resolved snapshot raid makes one local defender notice ({NoticesShown.Count})");
        Check(stubNotice?.DefenderId == SampleOwnerId && snapDone.TargetHolderId == SampleOwnerId && !NoticeIsMine(stubNotice)
              && NoticeIsMine(stubNotice with { DefenderId = MyGuildId }) && !NoticeIsMine(stubNotice with { DefenderId = "someone-else", Holder = _player.Name })
              && NoticeIsMine(stubNotice with { DefenderId = "", Holder = _player.Name }),
            "the stub addresses the notice by account id (a same name is not enough); older cards fall back to the name");
        string expectText = $"{snapDone.AttackerName} raided {snapDone.TargetName}. Your defenders {(snapResult.Victory ? "fell" : "held")}.";
        Check(_hud.NoticePanel.Visible && _hud.NoticePanel.TooltipText.Contains(expectText) && _hud.NoticeText.Contains("Local preview")
              && _hud.NoticePanel.TooltipText.Contains($"account {SampleOwnerId}")
              && (snapResult.Damaged == null || _hud.NoticeText.Contains(RaidRules.Label(snapResult.Damaged.Value))),
            $"the notice says who raided, the result, loot and damage ({_hud.NoticeText.Replace('\n', '|')})");
        bool NoticeClear() => Clear(_hud.NoticePanel) && !_hud.NoticePanel.GetGlobalRect().Intersects(_hud.Dock.GetGlobalRect())
            && _hud.NoticePanel.GetGlobalRect().Position.Y >= _hud.TopInset && _hud.NoticePanel.Size.X <= GameHud.NoticeWidth + 40f;
        Check(NoticeClear(), $"the notice clears the 6×6 board, the strip and the dock by day ({_hud.NoticePanel.GetGlobalRect()})");
        await Shot("notice_day");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(16);
        Check(_hud.NoticePanel.Visible && NoticeClear() && UiTheme.Card.BgColor.Luminance < 0.3f, "the notice stays readable and clear of the board at snowy night");
        await Shot("notice_night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(4);
        Check(!QueueNotice(DefenderNotice.FromRaid(snapDone)) && NoticesShown.Count == 1, "the same raid never shows a second notice");

        // A server reply: "notifications" are read from the body; a repeated id is dropped; click shows the next.
        string reply = "{\"wire\":1,\"status\":\"Ok\",\"message\":\"\",\"finished\":[],\"persisted\":true,\"notifications\":[" +
            "{\"id\":\"notice-7\",\"raidId\":\"raid-9\",\"atUnixMs\":" + ClockNow + ",\"raider\":\"Cole\",\"target\":\"Your hold\",\"outcome\":\"Victory\"," +
            "\"lootTaken\":true,\"loot\":{\"Food\":32,\"Wood\":20},\"damaged\":{\"label\":\"Farm\",\"state\":\"worn\"},\"title\":\"Your hold was raided\"," +
            "\"text\":\"Cole raided Your hold. Your defenders fell. Taken: 32 Food, 20 Wood. Farm was left worn.\"}," +
            "{\"id\":\"notice-8\",\"raidId\":\"raid-10\",\"atUnixMs\":" + ClockNow + ",\"raider\":\"Dara\",\"target\":\"Your hold\",\"outcome\":\"Repelled\"," +
            "\"lootTaken\":false,\"loot\":{},\"damaged\":null,\"title\":\"Raid repelled\",\"text\":\"Dara raided Your hold. Your defenders held. No loot was taken.\"}]}";
        var parsed = DefenderNotice.FromReply(reply);
        Check(parsed.Count == 2 && parsed[0] is { Id: "notice-7", Raider: "Cole", Victory: true, LootTaken: true, DamagedLabel: "Farm", Local: false }
              && parsed[0].Loot["Food"] == 32 && parsed[1] is { Outcome: RaidOutcome.Repelled, LootTaken: false, DamagedLabel: null },
            "a server reply's notifications are read");
        Check(DefenderNotice.FromReply("{\"wire\":1,\"status\":\"Ok\"}").Count == 0 && DefenderNotice.FromReply("{\"notifications\":").Count == 0,
            "a reply without notices (or unreadable) gives none");
        _hud.DismissNotice();
        foreach (var n in parsed) QueueNotice(n);
        Check(!QueueNotice(parsed[0]), "a notice id the server sends twice is shown once");
        await Frames(2);
        Check(_hud.NoticeText.StartsWith("Your hold was raided\nCole · Your hold") && _hud.NoticeText.Contains("Loot taken · 32 Food, 20 Wood")
              && _hud.NoticeText.Contains("Farm · worn") && _hud.NoticeText.Contains("1 more") && NoticeClear(),
            $"the server's notice shows with the count of the next ({_hud.NoticeText.Replace('\n', '|')})");
        await Shot("notice_server_day");
        Click(_hud.NoticePanel);
        await Frames(2);
        Check(_hud.NoticeText.StartsWith("Raid repelled\nDara · Your hold\nNo loot taken"), "clicking shows the next notice");
        Click(_hud.NoticePanel);
        await Frames(2);
        Check(!_hud.NoticePanel.Visible && NoticesShown.Count == 3, "clicking the last one hides the card");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        QueueNotice(parsed[0] with { Id = "notice-long", Raider = new string('W', 32), Target = new string('W', 48) });
        await Frames(12);
        Check(NoticeClear() && _hud.NoticePanel.TooltipText.Contains("Farm was left worn"),
            "long names keep a bounded notice and the full details stay available on hover");
        await Shot("notice_server_night");
        _hud.DismissNotice();
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Shot("visit_raided_day");
        var savedVisit = _visit;
        _visit = savedVisit with { OwnerId = "different-account" };
        RefreshRaidUi();
        Check(SelectedRaidTarget()?.HolderId == "different-account" && _raidDeclareButton.Disabled
              && _raidDeclareButton.TooltipText.Contains("freshly shared visit card") && RaidLedgerLine() == null,
            "the raid view keeps the opened card and does not use another defender's saved hold");
        _visit = savedVisit;
        KeyPress(Key.Escape);
        await Frames(3);
        Check(!Visiting && HomeShown(), "home again");

        // ---- persistence: a restarted stub has the same ledger
        Check(local.FlushRaids() && raidStore.Text.Contains(raid.Id), "the stub stores the raid ledger");
        int paidBefore = _raidLootApplied;
        Check(paidBefore == 2, $"both won raids paid out once ({paidBefore})");
        await OpenGuild(new LocalGuildService(new MemoryGuildStore(), () => ClockNow, raidStore));
        await Frames(2);
        Check(_raids?.Raid(raid.Id) is { LootClaimed: true } r2 && Fingerprint(r2.Result!) == Fingerprint(offline) && _raidLootApplied == paidBefore,
            "a restarted service returns the same results and claims (no second payout)");

        var experiencedHero = _hero;
        _hero = new GameCore.Hero(2026, ClockNow);
        ResetKingdomFor(_hero);
        _raidTargetId = "province:high_cairn";
        var cairn = SelectedRaidTarget();
        RefreshRaidUi();
        Click(_raidDeclareButton);
        SkipClock(RaidRules.MarchMs);
        UpdateRaids(0);
        await Frames(3);
        Check(_raidResultLabel.Text == "Repelled · High Cairn" && _raidText.GetParsedText().Contains("No loot\nNo building damage")
              && _raids.Target(cairn.Id).Stores.SequenceEqual(cairn.Stores) && _raidLootApplied == paidBefore && DockClear(),
            "a repelled raid shows the outcome with no payout or damage");
        await Shot("repelled_day");
        _hero = experiencedHero;
        ResetKingdomFor(_hero);

        // ---- everything else still works
        Check(!_guildDonating, "no donation left waiting");
        Click(Find<Button>("GuildMainView"));
        await Frames(2);
        Click(_guildFoundButton);
        await Frames(3);
        Check(_guild != null && _guild.Members.Count == 3, "founding a guild still works next to raids");
        Click(Find<Button>("GuildDonateWood"));
        await Frames(2);
        Check(_guild.Treasury("Wood") == 25, "donations still work");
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

        foreach (var f in new[] { GuildFileOnDisk, RaidFileOnDisk, SaveFileOnDisk, HeroFileOnDisk })
            if (System.IO.File.Exists(f)) System.IO.File.Delete(f);
        if (System.IO.Directory.Exists(VisitDirOnDisk)) System.IO.Directory.Delete(VisitDirOnDisk, true);
        GD.Print(passed ? "Raid check passed" : "Raid check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }

    /// <summary>With no guild there is no roster presence; with one, the service records "raiding …".</summary>
    private bool RaidPresenceOk() => _guild == null || _guild.PresenceOf(MyGuildId)?.Action.StartsWith("raiding") == true;
}
