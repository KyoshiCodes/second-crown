using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Asynchronous PvP raids (partial <see cref="Main"/>): a thin client of <see cref="IRaidService"/>, which every
/// <see cref="IGuildService"/> is. Guild ▸ Raid.
///
///   Targets    the provinces the service holds (three rival holds in the stub) plus, while you visit someone's
///              snapshot, that hold. The list, stores, damage and garrison come only from service replies.
///   Declare    sends your hero's combat numbers now (<see cref="RaidFighter.FromHero"/>: skills, gear, kingdom + guild
///              bonuses, style) and the target. The service freezes them and marches for 30 s on its own clock. Your
///              live hero keeps fighting; a raid is a separate war band.
///   Resolve    when a raid's arrival time passes, this asks the service (FetchRaids), which fights it out offline with
///              the hero's combat maths on a seed made from who, what, the target revision and when. Same inputs, same
///              replay. The defender changes only inside the service, and only when it confirms the result.
///   Loot       a won raid's loot is handed over by ClaimRaid, once; only a confirmed claim adds it to your stores.
///   Visits     a visit stays read-only. Raiding is a separate declared action (Visit ▸ Raid, or Guild ▸ Raid); the
///              snapshot on screen is never changed, the card shows the service's ledger for that hold instead.
///   Scout      opens a province as a read-only visit drawn from the service's copy; a confirmed raid redraws it.
/// </summary>
public partial class Main
{
    private const string DefaultRaidPath = "user://raids.json";
    /// <summary>Raid text: warm red-orange, readable on the walnut day card and the slate night card.</summary>
    internal static readonly Color RaidColor = new(1f, 0.62f, 0.45f);

    private string _raidPath = DefaultRaidPath;
    private RaidReply _raids;                 // last reply the service confirmed (null = none yet)
    private long _raidsReceivedAt;
    private bool _raidBusy, _raidUnavailable, _raidClaimingLoot;
    private string _raidTargetId;             // selected target
    private string _raidStatus = "", _raidPending = "";
    private Color _raidStatusColor;
    private float _raidSyncTimer;
    private long _raidDueRetryAt, _raidClaimRetryAt;
    private long _raidUiSecond = -1;
    private string _visitRaidId;              // province being scouted (redrawn from confirmed replies)
    private int _raidLootApplied;             // claims applied to the strip (checked by -- --raid)
    private readonly Dictionary<string, int> _raidLootTotals = new(); // what confirmed claims added, per store
    private readonly HashSet<(string Actor, string Raid, long DeclaredAt)> _creditedRaids = new();
    private bool _raidReplayOpen;

    private VBoxContainer _raidView;
    private Button _raidPrevButton, _raidTargetButton, _raidScoutButton, _raidDeclareButton, _raidViewButton, _visitRaidButton;
    private Label _raidStatusLabel, _raidResultLabel;
    private Button _raidReplayButton;
    private ProgressBar _raidBar;
    private RichTextLabel _raidText;

    private string RaidFileOnDisk => ProjectSettings.GlobalizePath(_raidPath);
    private long RaidNow => _guildService?.Remote == true && _raids != null ? _raids.ServerUnixMs + (ClockNow - _raidsReceivedAt) : ClockNow;
    private string RaidHex => UiTheme.Hex(RaidColor);

    /// <summary>Your raid that is on the road (null = none).</summary>
    private RaidRecord MarchingRaid => _raids?.Raids.FirstOrDefault(r => r.Marching);

    // ---------------------------------------------------------------- UI (inside the Guild tab)

    private VBoxContainer BuildRaidView()
    {
        var view = new VBoxContainer { Name = "GuildRaid", Visible = false };
        var pick = GameHud.Row(view);
        _raidPrevButton = UiTheme.Button(pick, "◂", () => CycleRaidTarget(-1), "button only");
        _raidPrevButton.Alignment = HorizontalAlignment.Center;
        _raidPrevButton.CustomMinimumSize = new Vector2(26f, 0f);
        _raidPrevButton.TooltipText = "Previous raid target";
        _raidTargetButton = Btn(pick, () => CycleRaidTarget(1), "button only");
        _raidTargetButton.Name = "RaidTarget";
        _raidTargetButton.Alignment = HorizontalAlignment.Center;
        _raidScoutButton = Btn(pick, ToggleRaidScout, "button only", "Scout");
        _raidScoutButton.Name = "RaidScout";
        _raidScoutButton.Alignment = HorizontalAlignment.Center;
        _raidScoutButton.SizeFlagsStretchRatio = 0.45f;

        var row = GameHud.Row(view);
        row.AddThemeConstantOverride("separation", 6);
        _raidDeclareButton = Btn(row, DeclareRaid, "button only", "Declare raid");
        _raidDeclareButton.Name = "RaidDeclare";
        _raidDeclareButton.Alignment = HorizontalAlignment.Center;
        _raidDeclareButton.CustomMinimumSize = new Vector2(104f, 0f);
        _raidDeclareButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        UiTheme.AccentButton(_raidDeclareButton);
        CompactButton(_raidDeclareButton);
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 1);
        row.AddChild(cell);
        _raidStatusLabel = UiTheme.Caption("", UiTheme.Small);
        _raidStatusLabel.Name = "RaidStatus";
        _raidStatusLabel.ClipText = true;
        _raidStatusLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _raidStatusLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        cell.AddChild(_raidStatusLabel);
        _raidBar = Bar(RaidColor, 6f);
        cell.AddChild(_raidBar);

        var resultRow = GameHud.Row(view);
        resultRow.Name = "RaidResultRow";
        _raidResultLabel = UiTheme.Caption();
        _raidResultLabel.Name = "RaidResult";
        _raidResultLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _raidResultLabel.ClipText = true;
        _raidResultLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _raidResultLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        resultRow.AddChild(_raidResultLabel);
        _raidReplayButton = UiTheme.Button(resultRow, "Replay", ToggleRaidReplay, "button only");
        _raidReplayButton.Name = "RaidReplay";
        _raidReplayButton.Alignment = HorizontalAlignment.Center;
        CompactButton(_raidReplayButton);

        _raidText = HeroText("RaidText", 52f);
        _raidText.ScrollActive = true;
        _raidText.MouseFilter = Control.MouseFilterEnum.Stop;
        _raidText.MouseForcePassScrollEvents = false;
        _raidText.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        view.AddChild(_raidText);
        return view;
    }

    /// <summary>The targets to pick from: the visited snapshot first (while visiting one), then the service's list.</summary>
    private List<RaidTarget> RaidTargets()
    {
        var list = new List<RaidTarget>();
        if (VisitRaidTarget() is { } v)
            list.Add(HasSavedDefenderMismatch(v) ? v : _raids?.Target(v.Id) ?? v);
        if (_raids != null)
            list.AddRange(_raids.Targets.Where(t => list.All(x => x.Id != t.Id)));
        return list;
    }

    /// <summary>The snapshot you are visiting as a raid target (null at home, in the guild hold or scouting a province).</summary>
    private RaidTarget VisitRaidTarget() => Visiting && !_visitIsGuild && _visitRaidId == null ? RaidTarget.FromVisit(_visit) : null;

    private bool HasSavedDefenderMismatch(RaidTarget target) => target?.Kind == RaidTargetKind.Snapshot
        && _raids?.Target(target.Id) is { } saved && saved.HolderId != target.HolderId;

    private RaidTarget SelectedRaidTarget()
    {
        var list = RaidTargets();
        return list.FirstOrDefault(t => t.Id == _raidTargetId) ?? list.FirstOrDefault();
    }

    private void CycleRaidTarget(int dir)
    {
        var list = RaidTargets();
        if (list.Count == 0) return;
        int i = System.Math.Max(0, list.FindIndex(t => t.Id == _raidTargetId));
        _raidTargetId = list[(i + dir + list.Count) % list.Count].Id;
        RefreshRaidUi();
    }

    /// <summary>Opens Guild ▸ Raid with the visited hold selected (Visit ▸ Raid).</summary>
    private void RaidVisitedHold()
    {
        if (VisitRaidTarget() is not { } t) return;
        _raidTargetId = t.Id;
        _hud.ShowTab(_guildPage);
        _raidViewButton.ButtonPressed = true; // through the ButtonGroup, so the Visit tab lets go
        _raidViewButton.EmitSignal(BaseButton.SignalName.Pressed);
    }

    // ---------------------------------------------------------------- service calls

    /// <summary>Clears the old raid ledger as soon as a new guild service starts opening.</summary>
    private void ResetRaidServiceView()
    {
        _raids = null;
        _raidBusy = _raidUnavailable = _raidClaimingLoot = false;
        _raidStatus = _raidPending = "";
        _raidDueRetryAt = 0;
        _raidClaimRetryAt = 0;
        _raidSyncTimer = 0;
        _raidReplayOpen = false;
        RefreshRaidUi();
    }

    private async void SyncRaids() => await RaidCall(s => s.FetchRaids(MyGuildId));

    /// <summary>
    /// Sends one raid request and applies what the service confirmed. Loot in a confirmed claim is added to the strip
    /// (once: the service hands it over once). Replies older than the ledger we show are otherwise ignored.
    /// Returns null when nothing was received.
    /// </summary>
    private async Task<RaidReply> RaidCall(System.Func<IRaidService, Task<RaidReply>> request, string pending = "", string claimId = null)
    {
        if (_raidBusy || _guildService == null || _guildOpening || GameTokenRefused
            || (pending.Length > 0 && _gameSigningIn)
            || (claimId != null && (_guildReportingStores || _guildDonating || _researchSpending))) return null;
        var service = _guildService;
        string actor = MyGuildId;
        _raidBusy = true;
        _raidClaimingLoot = claimId != null;
        _raidPending = pending;
        if (_raidClaimingLoot) RefreshGuildDonations();
        if (pending.Length > 0) RefreshRaidUi();
        try
        {
            var r = await request(service);
            if (!ReferenceEquals(service, _guildService) || !IsInsideTree() || actor != MyGuildId) return null;
            NoteGuildAuth(service); // MainAccount
            if (r.Status == GuildReplyStatus.Unavailable)
            {
                _raidUnavailable = true;
                SetRaidStatus("Unavailable", GuildRetryNote(service, r.Message), GameHud.RefuseColor);
                return r;
            }
            // A request-level refusal explains the rejected action without sending a ledger.
            if (r.Status == GuildReplyStatus.Refused && r.ServerUnixMs == 0) return r;
            // A matching claim can carry a payout even if its ledger view is older than the view on screen.
            CreditRaidLoot(r, claimId, actor);
            QueueLocalNotices(service, r); // MainNotices: the stub's stand-in for a server's defender notice
            if (_raids != null && (r.Revision < _raids.Revision
                || (r.Revision == _raids.Revision && r.ServerUnixMs < _raids.ServerUnixMs))) return null;
            if (_raidUnavailable) _raidStatus = "";
            _raidUnavailable = false;
            string previousResult = ShownRaid?.Id;
            _raids = r;
            _raidsReceivedAt = ClockNow;
            if (ShownRaid is { Result: { } res } done && done.Id != previousResult)
            {
                _raidReplayOpen = false;
                _raidStatus = "";
                if (r.Resolved.Contains(done.Id))
                    _hud.Toast($"Raid · {res.Outcome}", $"{done.TargetName} · {res.Exchanges} exchanges", res.Victory);
            }
            RefreshScoutedProvince();
            return r;
        }
        catch (System.Exception e)
        {
            if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return null;
            GD.PushWarning($"Raid service: {e.Message}");
            _raidUnavailable = true;
            SetRaidStatus("Unavailable", "No reply. Showing the last confirmed raids", GameHud.RefuseColor);
            return null;
        }
        finally
        {
            if (ReferenceEquals(service, _guildService) && IsInsideTree())
            {
                _raidBusy = false;
                _raidClaimingLoot = false;
                _raidPending = "";
                if (claimId != null) RefreshGuildDonations();
                RefreshRaidUi();
                if (Visiting && !_visitIsGuild) RefreshVisitPanel();
            }
        }
    }

    private void CreditRaidLoot(RaidReply reply, string claimId, string actor)
    {
        if (claimId == null || !reply.Ok || !reply.Persisted || reply.Claimed.Count == 0
            || reply.Raid(claimId) is not { LootClaimed: true, Result.Victory: true } raid || raid.AttackerId != actor
            || !_creditedRaids.Add((actor, raid.Id, raid.DeclaredAtUnixMs))) return;
        foreach (string store in GameHud.StoreNames)
        {
            int amount = reply.Claimed.GetValueOrDefault(store);
            if (amount <= 0) continue;
            _hud.Change(store, amount);
            _raidLootTotals[store] = _raidLootTotals.GetValueOrDefault(store) + amount;
        }
        _raidLootApplied++;
        RefreshStoresUi();
    }

    /// <summary>
    /// Every frame from _Process: asks the service once a marching raid's arrival time has passed (then every second
    /// until it answers with a result), refreshes every 5 s while the Raid view is open, and collects won loot.
    /// </summary>
    private void UpdateRaids(double delta)
    {
        if (_guildService == null || _guildOpening) return;
        long second = RaidNow / 1000;
        if (_raidView.IsVisibleInTree() && second != _raidUiSecond && (MarchingRaid != null || _raids?.Raids.Count > 0))
        {
            _raidUiSecond = second;
            RefreshRaidUi();
        }
        if (_raidBusy || GameTokenRefused) return;
        _raidSyncTimer += (float)delta;
        bool due = MarchingRaid is { } m && RaidNow >= m.ArrivesAtUnixMs && ClockNow >= _raidDueRetryAt;
        if (due || (_raidSyncTimer >= GuildSyncEvery && _raidView.IsVisibleInTree()))
        {
            _raidSyncTimer = 0;
            if (due) _raidDueRetryAt = ClockNow + 1_000;
            SyncRaids();
        }
        else if (!_raidUnavailable && !_gameSigningIn && ClockNow >= _raidClaimRetryAt && _raids?.Raids.FirstOrDefault(r => r.Unclaimed) is { } won)
            ClaimRaidLoot(won.Id);
    }

    private async void DeclareRaid()
    {
        if (_raidBusy || _raidUnavailable || _guildService == null || _hero == null || MarchingRaid != null || SelectedRaidTarget() is not { } target) return;
        if (HasSavedDefenderMismatch(target)) return;
        var attacker = RaidFighter.FromHero(_player?.Name ?? "You", _hero);
        var r = await RaidCall(s => s.DeclareRaid(MyGuildId, attacker, target), $"Declaring raid on {target.Name}");
        if (r == null || !IsInsideTree()) return;
        if (r.Ok && r.Raids.FirstOrDefault(x => x.Marching && x.TargetId == target.Id) is { } declared)
        {
            _raidTargetId = target.Id;
            _raidStatus = "";
            _raidReplayOpen = false;
            _hud.Toast("Raid confirmed", $"{declared.TargetName} · arrives at {ClockTime(declared.ArrivesAtUnixMs)}", true);
        }
        else if (r.Status == GuildReplyStatus.Refused) SetRaidStatus("Declined", r.Message, GameHud.RefuseColor);
        RefreshRaidUi();
    }

    private async void ClaimRaidLoot(string raidId)
    {
        _raidClaimRetryAt = ClockNow + 1_000;
        var r = await RaidCall(s => s.ClaimRaid(MyGuildId, raidId), "Collecting loot", claimId: raidId);
        if (r is { Ok: false, Status: GuildReplyStatus.Refused, Persisted: true })
            SetRaidStatus("Claim declined", r.Message, GameHud.RefuseColor);
    }

    private void SetRaidStatus(string status, string note, Color color)
    {
        _raidStatus = $"{status} · {note}";
        _raidStatusColor = color;
        RefreshRaidUi();
    }

    /// <summary>Menu and quit: keep the raid ledger (stub only; a server stores its own).</summary>
    private bool FlushRaidLedger() => _guildService is LocalGuildService local && local.FlushRaids();

    // ---------------------------------------------------------------- scouting (read-only)

    private void ToggleRaidScout()
    {
        if (_visitRaidId != null) { LeaveVisit(); return; }
        if (SelectedRaidTarget() is not { Kind: RaidTargetKind.Province } t) return;
        if (Visiting) LeaveVisit();
        EnterVisit(ProvinceVisit(t), guild: false);
        _visitRaidId = t.Id;
        RefreshRaidUi();
        RefreshPanels();
    }

    private KingdomVisit ProvinceVisit(RaidTarget t) => KingdomVisit.Create(t.Name, $"held by {t.Holder}", RaidNow, t.Tiles, null,
        KingdomModifierSnapshot.FromBuildings(t.Tiles.Where(x => BuildingFactory.Kinds.Contains(KindName(x.Kind))).Select(x => new KingdomBuilding(KindName(x.Kind), x.State))),
        null, t.Stores);

    /// <summary>The scouted province redraws only from a confirmed reply with a newer revision.</summary>
    private void RefreshScoutedProvince()
    {
        if (_visitRaidId == null || !Visiting || _raids?.Target(_visitRaidId) is not { } t) return;
        var v = ProvinceVisit(t);
        string key = string.Join("|", v.Tiles.Select(x => $"{x.Kind}{x.Row}{x.Col}{x.State}{x.Tier}"));
        _visit = v;
        if (key != _visitKey) BuildVisitScene(v);
    }

    // ---------------------------------------------------------------- view

    private static string Stores(IReadOnlyDictionary<string, int> s) =>
        string.Join(" ", GameCore.Guild.Stores.Where(s.ContainsKey).Select(k => $"[color=#{UiTheme.Hex(GameHud.StoreColor(k))}]{k[0]}{s[k]:N0}[/color]"));

    private RaidRecord ShownRaid => _raids?.Raids.FirstOrDefault(r => r.Result != null);

    private void ToggleRaidReplay()
    {
        _raidReplayOpen = !_raidReplayOpen;
        RefreshRaidUi();
    }

    private void RefreshRaidUi()
    {
        if (_raidText == null) return;
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        if (_visitRaidButton != null)
        {
            bool canRaidVisit = VisitRaidTarget() != null;
            _visitRaidButton.Disabled = !canRaidVisit;
            _visitRaidButton.TooltipText = canRaidVisit ? "Open raid options for this hold. Declare the raid from the Raid view."
                : "Open a visit snapshot to plan a raid on it.";
        }
        var list = RaidTargets();
        var t = SelectedRaidTarget();
        if (t != null) _raidTargetId = t.Id;
        int idx = t == null ? 0 : list.FindIndex(x => x.Id == t.Id) + 1;
        string pickText = t == null ? (_raidUnavailable ? "Raids unavailable" : "No targets yet") : $"{t.Name} ({idx}/{list.Count}) ▸";
        if (_raidTargetButton.Text != pickText) _raidTargetButton.Text = pickText;
        _raidTargetButton.TooltipText = t == null ? "" : $"{t.Name} · held by {t.Holder}\n{t.Defender.Line}\n" +
            string.Join(" · ", GameHud.StoreNames.Where(t.Stores.ContainsKey).Select(s => $"{t.Stores[s]:N0} {s}"));
        _raidPrevButton.Disabled = _raidTargetButton.Disabled = list.Count <= 1;
        _raidScoutButton.Text = _visitRaidId != null ? "Leave" : "Scout";
        _raidScoutButton.Visible = _visitRaidId != null || t?.Kind == RaidTargetKind.Province;
        _raidScoutButton.TooltipText = _visitRaidId != null ? "Stop scouting and go home." : "Look at this province (read-only).";

        var marching = MarchingRaid;
        long now = RaidNow;
        string why = GameTokenRefused ? "Sign-in paused · open You" : _gameSigningIn ? "Checking server sign-in"
            : _raidUnavailable ? "Raid service unavailable" : _guildOpening || _raidBusy ? "Waiting for a reply" : _hero == null ? "No hero"
            : marching != null ? "Your raiders are already marching" : t == null ? "Pick a target" : null;
        bool defenderMismatch = HasSavedDefenderMismatch(t);
        if (why == null && defenderMismatch) why = "Open a freshly shared visit card";
        var last = t == null || defenderMismatch ? null : _raids?.Raids.Where(r => r.TargetId == t.Id).OrderByDescending(r => r.DeclaredAtUnixMs).FirstOrDefault();
        long coolLeft = last == null ? 0 : RaidRules.CooldownMs - (now - last.DeclaredAtUnixMs);
        if (why == null && coolLeft > 0) why = $"Raid again in {WallTimer.Countdown(coolLeft)}";
        _raidDeclareButton.Disabled = why != null;
        _raidDeclareButton.Text = marching != null ? "Marching…" : "Declare raid";
        var me = _hero == null ? null : RaidFighter.FromHero(_player?.Name ?? "You", _hero);
        _raidDeclareButton.TooltipText = why ?? $"Send a raid with your hero's current stats ({me?.Line}).\n" +
            "The service resolves it on arrival. Your hero keeps fighting at home.";

        string status;
        Color statusColor;
        if (_raidPending.Length > 0) { status = $"Waiting · {_raidPending}"; statusColor = UiTheme.Gold; }
        else if (GameTokenRefused) { status = why; statusColor = GameHud.RefuseColor; }
        else if (_raidUnavailable && _raidStatus.Length > 0) { status = _raidStatus; statusColor = _raidStatusColor; }
        else if (marching != null)
        {
            long left = marching.ArrivesAtUnixMs - now;
            status = left > 0 ? $"{WallTimer.Countdown(left)} left · {ClockTime(marching.ArrivesAtUnixMs)}" : "Arrived · awaiting reply";
            statusColor = UiTheme.Gold;
        }
        else if (_raidStatus.Length > 0) { status = _raidStatus; statusColor = _raidStatusColor; }
        else if (_raids is { Persisted: false }) { status = "Ledger save pending"; statusColor = UiTheme.Gold; }
        else if (_guildFellBack != null) { status = GuildServiceLine(); statusColor = UiTheme.Gold; }
        else { status = why ?? (t?.Kind == RaidTargetKind.Snapshot ? "Snapshot raid target" : "Province raid target"); statusColor = UiTheme.Dim; }
        if (_raidStatusLabel.Text != status) _raidStatusLabel.Text = status;
        _raidStatusLabel.AddThemeColorOverride("font_color", statusColor);
        _raidStatusLabel.TooltipText = marching != null
            ? $"{marching.TargetName}\nDeclared {ClockTime(marching.DeclaredAtUnixMs)} · arrives {ClockTime(marching.ArrivesAtUnixMs)} (service clock)\n{LocalDeadline(marching.ArrivesAtUnixMs)}"
            : status + (why != null && why != status ? $"\n{why}" : "");
        _raidStatusLabel.TooltipText += $"\n{GuildConnectionDetails()}";
        _raidBar.Value = marching == null ? 0 : System.Math.Clamp(1000 * (now - marching.DeclaredAtUnixMs) / System.Math.Max(1, marching.ArrivesAtUnixMs - marching.DeclaredAtUnixMs), 0, 1000);

        var shown = ShownRaid;
        ((Control)_raidResultLabel.GetParent()).Visible = shown?.Result != null;
        var lines = new List<string>();
        if (shown?.Result is { } res)
            RefreshRaidResult(shown, res, lines);
        else if (marching != null)
            lines.Add($"[color=#{gold}]Raid confirmed · {EscapeBbcode(marching.TargetName)}[/color]\nThe service resolves it on arrival.");
        else if (t != null)
        {
            lines.Add($"[b]{EscapeBbcode(t.Holder)}[/b] [color=#{dim}]· {t.Defender.Line}[/color]");
            lines.Add(t.Kind == RaidTargetKind.Snapshot ? "Visit stays read-only while the service resolves the raid." : $"Stores · {Stores(t.Stores)}");
        }
        string text = string.Join("\n", lines);
        if (_raidText.Text != text)
        {
            _raidText.Text = text;
            _raidText.ScrollToLine(0);
        }
    }

    private void RefreshRaidResult(RaidRecord raid, RaidResult result, List<string> lines)
    {
        _raidResultLabel.Text = $"{result.Outcome} · {raid.TargetName}";
        _raidResultLabel.AddThemeColorOverride("font_color", result.Victory ? GameHud.GainColor : GameHud.RefuseColor);
        _raidResultLabel.TooltipText = $"Confirmed · {raid.TargetName}\n{result.Summary}\n" +
            $"Declared {ClockTime(raid.DeclaredAtUnixMs, "yyyy-MM-dd HH:mm:ss zzz")}\n" +
            $"Arrived {ClockTime(raid.ArrivesAtUnixMs, "yyyy-MM-dd HH:mm:ss zzz")}";
        _raidReplayButton.Text = _raidReplayOpen ? "Result" : "Replay";
        _raidReplayButton.TooltipText = _raidReplayOpen ? "Show the confirmed result." : "Read the recorded events. Times are elapsed since declaration.";
        if (_raidReplayOpen)
        {
            string gold = UiTheme.Hex(UiTheme.Gold);
            foreach (var entry in result.Replay)
            {
                long elapsed = System.Math.Max(0, entry.AtUnixMs - raid.DeclaredAtUnixMs);
                lines.Add($"[color=#{gold}]+{elapsed / 60_000:00}:{elapsed / 1000 % 60:00}.{elapsed / 100 % 10}[/color] {EscapeBbcode(entry.Text)}");
            }
            return;
        }

        string loot = raid.LootClaimed ? "Loot collected" : raid.Unclaimed ? "Loot pending" : "No loot";
        string spoils = string.Join(" ", GameHud.StoreNames.Where(result.Loot.ContainsKey)
            .Select(s => $"[color=#{UiTheme.Hex(GameHud.StoreColor(s))}]{s[0]}+{result.Loot[s]:N0}[/color]"));
        lines.Add(result.Loot.Count > 0 ? $"{loot} · {spoils}" : loot);
        lines.Add(result.Damaged is { } tile ? $"{EscapeBbcode(RaidRules.Label(tile))} · {tile.State.ToString().ToLowerInvariant()}" : "No building damage");
        lines.Add($"Arrived {ClockTime(raid.ArrivesAtUnixMs)} · {result.Exchanges} exchanges");
    }

    /// <summary>The service's ledger for the snapshot you are visiting, for the visit card (null when it has none).</summary>
    private string RaidLedgerLine()
    {
        if (VisitRaidTarget() is not { } v || HasSavedDefenderMismatch(v) || _raids?.Target(v.Id) is not { } t) return null;
        var raid = _raids.Raids.FirstOrDefault(r => r.TargetId == t.Id);
        string state = raid?.Marching == true ? "Marching" : raid?.Result is { } result ? result.Outcome.ToString() : $"{t.Fallen} fallen · {t.Held} held";
        return $"[color=#{RaidHex}]Service raid · {state}[/color]";
    }
}
