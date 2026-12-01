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
    private bool _raidBusy, _raidUnavailable;
    private string _raidTargetId;             // selected target
    private string _raidShownId;              // raid whose replay is shown
    private string _raidStatus = "", _raidPending = "";
    private Color _raidStatusColor;
    private float _raidSyncTimer;
    private long _raidDueRetryAt;
    private string _visitRaidId;              // province being scouted (redrawn from confirmed replies)
    private int _raidLootApplied;             // claims applied to the strip (checked by -- --raid)
    private readonly Dictionary<string, int> _raidLootTotals = new(); // what confirmed claims added, per store

    private VBoxContainer _raidView;
    private Button _raidPrevButton, _raidTargetButton, _raidScoutButton, _raidDeclareButton, _raidViewButton, _visitRaidButton;
    private Label _raidStatusLabel;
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
        if (VisitRaidTarget() is { } v) list.Add(_raids?.Target(v.Id) ?? v); // the ledger's copy wins once the service has one
        if (_raids != null)
            list.AddRange(_raids.Targets.Where(t => list.All(x => x.Id != t.Id)));
        return list;
    }

    /// <summary>The snapshot you are visiting as a raid target (null at home, in the guild hold or scouting a province).</summary>
    private RaidTarget VisitRaidTarget() => Visiting && !_visitIsGuild && _visitRaidId == null ? RaidTarget.FromVisit(_visit) : null;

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

    /// <summary>A new guild service came in (OpenGuild): forget the old ledger and fetch from the new one.</summary>
    private void OnRaidServiceChanged()
    {
        _raids = null;
        _raidBusy = _raidUnavailable = false;
        _raidStatus = _raidPending = "";
        _raidDueRetryAt = 0;
        _raidSyncTimer = 0;
        SyncRaids();
    }

    private async void SyncRaids() => await RaidCall(s => s.FetchRaids(MyGuildId));

    /// <summary>
    /// Sends one raid request and applies what the service confirmed. Loot in a confirmed claim is added to the strip
    /// (once: the service hands it over once). Replies older than the ledger we show are otherwise ignored.
    /// Returns null when nothing was received.
    /// </summary>
    private async Task<RaidReply> RaidCall(System.Func<IRaidService, Task<RaidReply>> request, string pending = "")
    {
        if (_raidBusy || _guildService == null) return null;
        var service = _guildService;
        _raidBusy = true;
        _raidPending = pending;
        if (pending.Length > 0) RefreshRaidUi();
        try
        {
            var r = await request(service);
            if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return null;
            if (r.Status == GuildReplyStatus.Unavailable)
            {
                _raidUnavailable = true;
                SetRaidStatus("Unavailable", r.Message, GameHud.RefuseColor);
                return r;
            }
            _raidUnavailable = false;
            if (r.Ok && r.Claimed.Count > 0)
            {
                foreach (var (store, amount) in r.Claimed)
                {
                    if (amount <= 0) continue;
                    _hud.Change(store, amount);
                    _raidLootTotals[store] = _raidLootTotals.GetValueOrDefault(store) + amount;
                }
                _raidLootApplied++;
                RefreshStoresUi();
            }
            if (_raids != null && r.Revision < _raids.Revision) return r;
            _raids = r;
            _raidsReceivedAt = ClockNow;
            foreach (var id in r.Resolved)
                if (r.Raid(id) is { Result: { } res } done)
                {
                    _raidShownId = done.Id;
                    SetRaidStatus(res.Victory ? "Victory" : "Repelled", $"{done.TargetName} · {res.Exchanges} exchanges",
                        res.Victory ? GameHud.GainColor : GameHud.RefuseColor);
                    _hud.Toast($"Raid · {(res.Victory ? "Victory" : "Repelled")}", $"{done.TargetName}: {res.Summary}", res.Victory);
                }
            RefreshScoutedProvince();
            return r;
        }
        catch (System.Exception e)
        {
            if (!ReferenceEquals(service, _guildService) || !IsInsideTree()) return null;
            GD.PushWarning($"Raid service: {e.Message}");
            SetRaidStatus("Unavailable", "No reply. Showing the last confirmed raids", GameHud.RefuseColor);
            return null;
        }
        finally
        {
            if (ReferenceEquals(service, _guildService) && IsInsideTree())
            {
                _raidBusy = false;
                _raidPending = "";
                RefreshRaidUi();
                if (Visiting && !_visitIsGuild) RefreshVisitPanel();
            }
        }
    }

    /// <summary>
    /// Every frame from _Process: asks the service once a marching raid's arrival time has passed (then every second
    /// until it answers with a result), refreshes every 5 s while the Raid view is open, and collects won loot.
    /// </summary>
    private void UpdateRaids(double delta)
    {
        if (_guildService == null) return;
        if (_raidBusy)
        {
            if (MarchingRaid != null && _raidView.IsVisibleInTree()) RefreshRaidUi(); // the countdown keeps moving while we wait
            return;
        }
        _raidSyncTimer += (float)delta;
        bool due = MarchingRaid is { } m && RaidNow >= m.ArrivesAtUnixMs && ClockNow >= _raidDueRetryAt;
        if (due || (_raidSyncTimer >= GuildSyncEvery && _raidView.IsVisibleInTree()))
        {
            _raidSyncTimer = 0;
            if (due) _raidDueRetryAt = ClockNow + 1_000;
            SyncRaids();
        }
        else if (!_raidUnavailable && _raids?.Raids.FirstOrDefault(r => r.Unclaimed) is { } won) ClaimRaidLoot(won.Id);
        else if (MarchingRaid != null && _raidView.IsVisibleInTree()) RefreshRaidUi();
    }

    private async void DeclareRaid()
    {
        if (_raidBusy || _guildService == null || _hero == null || MarchingRaid != null || SelectedRaidTarget() is not { } target) return;
        var attacker = RaidFighter.FromHero(_player?.Name ?? "You", _hero);
        var r = await RaidCall(s => s.DeclareRaid(MyGuildId, attacker, target), $"Declaring raid on {target.Name}");
        if (r == null || !IsInsideTree()) return;
        if (r.Ok)
        {
            _raidTargetId = target.Id;
            _raidShownId = r.Raids.FirstOrDefault()?.Id;
            SetRaidStatus("Marching", r.Message, UiTheme.Gold);
            _hud.Toast("Raid declared", $"{target.Name} · the raiders arrive in {WallTimer.Countdown(RaidRules.MarchMs)}", true);
        }
        else if (r.Status == GuildReplyStatus.Refused) SetRaidStatus("Declined", r.Message, GameHud.RefuseColor);
        RefreshRaidUi();
    }

    private async void ClaimRaidLoot(string raidId)
    {
        var r = await RaidCall(s => s.ClaimRaid(MyGuildId, raidId), "Collecting loot");
        if (r is { Ok: true })
        {
            string loot = string.Join(" ", r.Claimed.Where(kv => kv.Value > 0).Select(kv => $"+{kv.Value} {kv.Key}"));
            SetRaidStatus("Loot", loot, GameHud.GainColor);
        }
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

    private void RefreshRaidUi()
    {
        if (_raidText == null) return;
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        if (_visitRaidButton != null)
        {
            bool canRaidVisit = VisitRaidTarget() != null;
            _visitRaidButton.Disabled = !canRaidVisit;
            _visitRaidButton.TooltipText = canRaidVisit ? "Declare a raid on this hold (Guild ▸ Raid). The snapshot itself stays read-only."
                : "Open a snapshot first, then raid it from here.";
        }
        var list = RaidTargets();
        var t = SelectedRaidTarget();
        if (t != null) _raidTargetId = t.Id;
        int idx = t == null ? 0 : list.FindIndex(x => x.Id == t.Id) + 1;
        string pickText = t == null ? (_raidUnavailable ? "Raids unavailable" : "No targets yet") : $"{t.Name} ({idx}/{list.Count}) ▸";
        if (_raidTargetButton.Text != pickText) _raidTargetButton.Text = pickText;
        _raidTargetButton.TooltipText = t == null ? "" : $"{t.Name} · held by {t.Holder}\n{(t.Kind == RaidTargetKind.Province ? "Province (the service owns it)" : "Kingdom snapshot (the service keeps its raided state)")}";
        _raidPrevButton.Disabled = _raidTargetButton.Disabled = list.Count <= 1;
        _raidScoutButton.Text = _visitRaidId != null ? "Leave" : "Scout";
        _raidScoutButton.Disabled = _visitRaidId == null && t?.Kind != RaidTargetKind.Province;
        _raidScoutButton.TooltipText = _visitRaidId != null ? "Stop scouting and go home." : "Look at this province (read-only).";

        var marching = MarchingRaid;
        long now = RaidNow;
        string why = _raidUnavailable ? "Raid service unavailable" : _raidBusy ? "Waiting for a reply" : _hero == null ? "No hero"
            : marching != null ? "Your raiders are already marching" : t == null ? "Pick a target" : null;
        var last = t == null ? null : _raids?.Raids.Where(r => r.TargetId == t.Id).OrderByDescending(r => r.DeclaredAtUnixMs).FirstOrDefault();
        long coolLeft = last == null ? 0 : RaidRules.CooldownMs - (now - last.DeclaredAtUnixMs);
        if (why == null && coolLeft > 0) why = $"Raid again in {WallTimer.Countdown(coolLeft)}";
        _raidDeclareButton.Disabled = why != null;
        _raidDeclareButton.Text = marching != null ? "Marching…" : "Declare raid";
        var me = _hero == null ? null : RaidFighter.FromHero(_player?.Name ?? "You", _hero);
        _raidDeclareButton.TooltipText = why ?? $"Send a raid with your hero's numbers now ({me?.Line}).\nThe service resolves it on arrival; your live hero keeps fighting.";

        string status;
        Color statusColor;
        if (_raidPending.Length > 0) { status = $"Waiting · {_raidPending}"; statusColor = UiTheme.Gold; }
        else if (marching != null)
        {
            long left = marching.ArrivesAtUnixMs - now;
            status = left > 0 ? $"Marching · {WallTimer.Countdown(left)} · {ClockTime(marching.ArrivesAtUnixMs)}" : "Arrived · awaiting the service";
            statusColor = UiTheme.Gold;
        }
        else if (_raidStatus.Length > 0) { status = _raidStatus; statusColor = _raidStatusColor; }
        else { status = _guildService?.Remote == true ? "Raid service · Connected" : "Raid service · Local"; statusColor = UiTheme.Dim; }
        if (_raidStatusLabel.Text != status) _raidStatusLabel.Text = status;
        _raidStatusLabel.AddThemeColorOverride("font_color", statusColor);
        _raidStatusLabel.TooltipText = marching != null
            ? $"{marching.TargetName}\nDeclared {ClockTime(marching.DeclaredAtUnixMs)} · arrives {ClockTime(marching.ArrivesAtUnixMs)} (service clock)\n{LocalDeadline(marching.ArrivesAtUnixMs)}"
            : why ?? status;
        _raidBar.Value = marching == null ? 0 : System.Math.Clamp(1000 * (now - marching.DeclaredAtUnixMs) / System.Math.Max(1, marching.ArrivesAtUnixMs - marching.DeclaredAtUnixMs), 0, 1000);

        var lines = new List<string>();
        if (t != null)
        {
            string record = t.Fallen + t.Held > 0 ? $" · fell {t.Fallen} · held {t.Held}" : "";
            lines.Add($"[b]{EscapeBbcode(t.Holder)}[/b] [color=#{dim}]· {t.Defender.Line}{record}[/color]");
            lines.Add($"{Stores(t.Stores)}" + (t.Tiles.Any(x => x.State == BuildingState.Damaged || x.State == BuildingState.Worn)
                ? $"  [color=#{dim}]· {string.Join(", ", t.Tiles.Where(x => x.State is BuildingState.Worn or BuildingState.Damaged).Select(x => $"{RaidRules.Label(x)} {x.State.ToString().ToLower()}").Take(3))}[/color]" : ""));
        }
        var shown = _raids?.Raid(_raidShownId) ?? _raids?.Raids.FirstOrDefault(r => r.Result != null);
        if (shown?.Result is { } res)
        {
            string color = res.Victory ? UiTheme.Hex(GameHud.GainColor) : UiTheme.Hex(GameHud.RefuseColor);
            lines.Add($"[color=#{color}][b]{EscapeBbcode(res.Summary)}[/b][/color] [color=#{dim}]· {EscapeBbcode(shown.TargetName)}{(shown.LootClaimed ? " · collected" : shown.Unclaimed ? " · collecting" : "")}[/color]");
            foreach (var l in res.Replay) lines.Add($"[color=#{dim}]{ClockTime(l.AtUnixMs)}[/color] {EscapeBbcode(l.Text)}");
        }
        else if (marching != null)
            lines.Add($"[color=#{gold}]The raid on {EscapeBbcode(marching.TargetName)} is on the road. The service will fight it out on arrival.[/color]");
        else lines.Add($"[color=#{dim}]Declare a raid. The service resolves it on arrival and returns a replay.[/color]");
        string text = string.Join("\n", lines);
        if (_raidText.Text != text) _raidText.Text = text;
    }

    /// <summary>The service's ledger for the snapshot you are visiting, for the visit card (null when it has none).</summary>
    private string RaidLedgerLine()
    {
        if (VisitRaidTarget() is not { } v || _raids?.Target(v.Id) is not { } t) return null;
        var marching = MarchingRaid;
        string head = marching?.TargetId == t.Id ? "Raid marching" : $"Raided · fell {t.Fallen} · held {t.Held}";
        var damaged = t.Tiles.Where(x => x.State is BuildingState.Worn or BuildingState.Damaged && v.Tiles.Any(o => o.Row == x.Row && o.Col == x.Col && o.State != x.State))
            .Select(x => $"{RaidRules.Label(x)} {x.State.ToString().ToLower()}").Take(2);
        return $"[color=#{RaidHex}]{head}[/color] · {Stores(t.Stores)}{(damaged.Any() ? $" · {string.Join(", ", damaged)}" : "")} [color=#{HudPanel.Hex(HudPanel.Dim)}](service)[/color]";
    }
}
