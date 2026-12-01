using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Research trees (partial <see cref="Main"/>): a thin client of the server-authoritative <see cref="IResearchService"/>.
///
///   Tree      <see cref="ResearchTree"/> (godot/core/Game.Core/research.json, the same file the Node server reads):
///             six techs with a cost, a wall-clock duration and a bonus or unlock. One research runs at a time.
///   Authority the guild service answers research too (<see cref="LocalGuildService"/> in-process on user://research.json,
///             or <see cref="RemoteGuildService"/> → POST /api/research/*). This shell keeps only the last
///             <see cref="ResearchView"/> the service confirmed and draws from it.
///   Paying    Start reports the strip first when it changed (so the service counts the current stores), then asks.
///             The service deducts the cost from its store copy and stores the research before it answers Ok; only then
///             does this debit the strip. A refusal debits nothing.
///   Time      the service stamps start and finish (its clock + the tech's duration). The countdown runs on the
///             service clock estimate (<see cref="ResearchNow"/>); Claim works only once the service agrees.
///   Bonuses   only claimed techs in a confirmed view count: <see cref="ResearchSnapshot"/> joins the board's snapshot
///             in <see cref="PublishKingdom"/> (<see cref="KingdomModifierSnapshot.WithResearch"/>), and Hero ▸ Kingdom
///             lists the research part.
/// </summary>
public partial class Main
{
    private const string DefaultResearchPath = "user://research.json";
    /// <summary>Research text: soft violet, readable on the walnut day card and the slate night card.</summary>
    internal static readonly Color ResearchColor = new(0.80f, 0.72f, 1.0f);

    private string _researchPath = DefaultResearchPath;
    private ResearchView _research;            // last view the service confirmed (null = none yet)
    private long _researchReceivedAt;
    private bool _researchBusy, _researchUnavailable, _researchSpending;
    private int _researchPick;                 // index into ResearchTree.Techs
    private string _researchStatus = "", _researchPending = "";
    private Color _researchStatusColor;
    private float _researchSyncTimer;
    private long _researchUiSecond = -1;
    private string _researchReadyToasted;      // the finished research we already announced
    private int _researchClaimsApplied;        // confirmed claims applied (checked by -- --research)

    private VBoxContainer _researchPage;
    private Button _researchPrevButton, _researchPickButton, _researchActionButton;
    private Label _researchStatusLabel, _researchCost, _researchDetail, _researchBonus;
    private ProgressBar _researchBar;
    private RichTextLabel _researchList;

    private string ResearchFileOnDisk => ProjectSettings.GlobalizePath(_researchPath);
    private string ResearchHex => UiTheme.Hex(ResearchColor);
    private IResearchService ResearchService => _guildService as IResearchService;
    /// <summary>The service clock, estimated from the last confirmed view.</summary>
    private long ResearchNow => _research == null ? ClockNow : _research.ServerUnixMs + (ClockNow - _researchReceivedAt);
    private ResearchTech PickedTech => ResearchTree.Techs[System.Math.Clamp(_researchPick, 0, ResearchTree.Techs.Count - 1)];

    /// <summary>What confirmed research gives the hero (null before the first confirmed view).</summary>
    private KingdomModifierSnapshot ResearchSnapshot() => _research?.Snapshot();

    // ---------------------------------------------------------------- UI (its own dock tab)

    /// <summary>Called from BuildUi after the Guild tab (the last player tab, so earlier tab indices stay).</summary>
    private void BuildResearchUi()
    {
        var page = _researchPage = _hud.AddTab("Research");
        page.Name = "ResearchPage";
        page.AddThemeConstantOverride("separation", 1);

        var pick = GameHud.Row(page);
        _researchPrevButton = UiTheme.Button(pick, "◂", () => CycleResearch(-1), "button only");
        _researchPrevButton.Alignment = HorizontalAlignment.Center;
        _researchPrevButton.CustomMinimumSize = new Vector2(26f, 0f);
        _researchPrevButton.TooltipText = "Previous technology";
        _researchPickButton = Btn(pick, () => CycleResearch(1), "button only");
        _researchPickButton.Name = "ResearchPick";
        _researchPickButton.Alignment = HorizontalAlignment.Center;

        var row = GameHud.Row(page);
        row.AddThemeConstantOverride("separation", 6);
        _researchActionButton = Btn(row, OnResearchAction, "button only", "Start");
        _researchActionButton.Name = "ResearchAction";
        _researchActionButton.Alignment = HorizontalAlignment.Center;
        _researchActionButton.CustomMinimumSize = new Vector2(96f, 0f);
        _researchActionButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        UiTheme.AccentButton(_researchActionButton);
        CompactButton(_researchActionButton);
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 1);
        row.AddChild(cell);
        _researchStatusLabel = UiTheme.Caption("", UiTheme.Small);
        _researchStatusLabel.Name = "ResearchStatus";
        _researchStatusLabel.ClipText = true;
        _researchStatusLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _researchStatusLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        cell.AddChild(_researchStatusLabel);
        _researchBar = Bar(ResearchColor, 6f);
        cell.AddChild(_researchBar);

        _researchCost = UiTheme.Caption("", 13);
        _researchCost.Name = "ResearchCost";
        _researchCost.AddThemeColorOverride("font_color", UiTheme.Text);
        _researchDetail = UiTheme.Caption("", 13);
        _researchDetail.Name = "ResearchDetail";
        _researchDetail.AddThemeColorOverride("font_color", ResearchColor);
        foreach (var label in new[] { _researchCost, _researchDetail })
        {
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.MouseFilter = Control.MouseFilterEnum.Pass;
            page.AddChild(label);
        }

        _researchList = HeroText("ResearchList", 42f);
        _researchList.ScrollActive = true;
        _researchList.MouseFilter = Control.MouseFilterEnum.Stop;
        _researchList.MouseForcePassScrollEvents = false;
        _researchList.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        page.AddChild(_researchList);

        _researchBonus = UiTheme.Caption();
        _researchBonus.Name = "ResearchBonus";
        _researchBonus.ClipText = true;
        _researchBonus.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _researchBonus.MouseFilter = Control.MouseFilterEnum.Pass;
        _researchBonus.AddThemeColorOverride("font_color", ResearchColor);
        page.AddChild(_researchBonus);
        RefreshResearchUi();
    }

    private void CycleResearch(int dir)
    {
        int n = ResearchTree.Techs.Count;
        _researchPick = ((_researchPick + dir) % n + n) % n;
        if (!_researchUnavailable) _researchStatus = ""; // the last reply was about another tech
        RefreshResearchUi();
    }

    // ---------------------------------------------------------------- service calls

    /// <summary>Clears the old research view as soon as a new guild service starts opening (MainGuild.OpenGuild).</summary>
    private void ResetResearchView()
    {
        bool had = _research != null;
        _research = null;
        _researchBusy = _researchUnavailable = _researchSpending = false;
        _researchStatus = _researchPending = "";
        _researchSyncTimer = 0;
        _researchReadyToasted = null;
        if (had) PublishKingdom(force: true);
        RefreshResearchUi();
    }

    private async void SyncResearch()
    {
        if (!_researchSpending) await ResearchCall(s => s.FetchResearch(MyGuildId));
    }

    /// <summary>
    /// Sends one research request and applies what the service confirmed: a view at least as new as ours replaces it
    /// (bonuses follow through <see cref="PublishKingdom"/>), and the service's store count is remembered. Returns null
    /// when nothing was received or the reply was for another service or player.
    /// </summary>
    private async Task<ResearchReply> ResearchCall(System.Func<IResearchService, Task<ResearchReply>> request, string pending = "",
        System.Func<ResearchReply, bool> confirms = null)
    {
        if (_researchBusy || ResearchService is not { } service || _guildOpening || GameTokenRefused
            || (pending.Length > 0 && _gameSigningIn)) return null;
        var owner = _guildService;
        string actor = MyGuildId;
        _researchBusy = true;
        _researchPending = pending;
        if (pending.Length > 0) RefreshResearchUi();
        try
        {
            var r = await request(service);
            if (!ReferenceEquals(owner, _guildService) || !IsInsideTree() || actor != MyGuildId) return null;
            NoteGuildAuth(owner); // MainAccount: a 401 marks the token refused
            if (r.Ok && (!r.Confirmed || confirms?.Invoke(r) == false))
                r = ResearchReply.Unavailable("The service did not confirm this research request.");
            if (r.Status == GuildReplyStatus.Unavailable)
            {
                _researchUnavailable = true;
                SetResearchStatus("Unavailable", GuildRetryNote(owner, r.Message), GameHud.RefuseColor);
                return r;
            }
            if (r.Status == GuildReplyStatus.Refused && r.ServerUnixMs == 0) return r; // a request-level refusal
            if (_researchUnavailable) _researchStatus = "";
            _researchUnavailable = false;
            if (r.Persisted) NoteServerStores(actor, r.Stores); // MainGuild: what the service counts now
            if (r.Confirmed && (_research == null || r.View.ServerUnixMs >= _research.ServerUnixMs))
            {
                _research = r.View;
                _researchReceivedAt = ClockNow;
                PublishKingdom(); // only confirmed (claimed) techs count
            }
            return r;
        }
        catch (System.Exception e)
        {
            if (!ReferenceEquals(owner, _guildService) || !IsInsideTree()) return null;
            GD.PushWarning($"Research service: {e.Message}");
            _researchUnavailable = true;
            SetResearchStatus("Unavailable", "No reply. Showing the last confirmed research", GameHud.RefuseColor);
            return null;
        }
        finally
        {
            if (ReferenceEquals(owner, _guildService) && IsInsideTree())
            {
                _researchBusy = false;
                _researchPending = "";
                RefreshResearchUi();
            }
        }
    }

    /// <summary>Every frame from _Process: a 1 s redraw while the tab shows, a fetch every 5 s while it shows, a ready toast.</summary>
    private void UpdateResearch(double delta)
    {
        if (_researchPage == null || _guildService == null || _guildOpening) return;
        long now = ResearchNow;
        if (_research?.Active is { } a && a.Done(now) && _researchReadyToasted != a.TechId)
        {
            _researchReadyToasted = a.TechId;
            string name = ResearchTree.Find(a.TechId)?.Name ?? a.TechId;
            _hud.Toast("Research ready", $"{name} · claim it in the Research tab", true);
            _researchPick = Index(a.TechId);
            RefreshResearchUi();
        }
        if (!_researchPage.IsVisibleInTree()) return;
        if (now / 1000 != _researchUiSecond)
        {
            _researchUiSecond = now / 1000;
            RefreshResearchUi();
        }
        _researchSyncTimer += (float)delta;
        if (_researchSyncTimer >= GuildSyncEvery && !_researchBusy && !GameTokenRefused)
        {
            _researchSyncTimer = 0;
            SyncResearch();
        }
    }

    private static int Index(string techId) => System.Math.Max(0, ResearchTree.Techs.ToList().FindIndex(t => t.Id == techId));

    // ---------------------------------------------------------------- actions (the service decides; this only asks)

    private void OnResearchAction()
    {
        var t = PickedTech;
        if (_research?.Status(t.Id, ResearchNow) == ResearchStatus.Ready) ClaimResearchTech(t);
        else StartResearchTech(t);
    }

    /// <summary>Why no research request can be sent now (null = it can).</summary>
    private string ResearchRestriction => Visiting && !_visitIsGuild ? "Return home to research"
        : GameTokenRefused ? "Server sign-in paused · open You" : _gameSigningIn ? "Checking server sign-in"
        : ResearchService == null ? "Research needs a game service"
        : _researchUnavailable ? "Research service unavailable"
        : _researchBusy || _researchSpending || _guildOpening || _guildBusy || _guildDonating || _raidClaimingLoot ? "Waiting for a reply"
        : _research == null ? "Loading research" : null;

    /// <summary>
    /// Asks the service to start <paramref name="t"/>. The cost is held on the strip (not taken) while the request is out;
    /// when the strip changed since the service last counted it, the strip is reported first. Only an Ok, saved reply
    /// with the service's new balances takes the cost off the strip.
    /// </summary>
    private async void StartResearchTech(ResearchTech t)
    {
        if (ResearchRestriction != null || _research?.CanStart(t.Id, ResearchNow) != null) return;
        var held = new List<(string Store, int Amount)>();
        foreach (var (store, cost) in t.Cost)
        {
            int amount = (int)cost;
            if (!_hud.ReserveDonation(store, amount))
            {
                foreach (var (s, a) in held) _hud.SettleDonation(s, a, false);
                _hud.Refuse(store);
                SetResearchStatus("Declined", $"Need {amount:N0} {store} · you have {_hud.Available(store):N0}", GameHud.RefuseColor);
                return;
            }
            held.Add((store, amount));
        }
        string me = MyGuildId;
        var owner = _guildService;
        ResearchReply r = null;
        _researchSpending = true;
        RefreshGuildDonations();
        RefreshResearchUi();
        try
        {
            if (StoresChangedFor(me))
            {
                var stores = HomeStores();
                var report = await GuildCall(s => s.ReportStores(me, stores)); // MainGuild: the service counts the strip first
                if (!ReferenceEquals(owner, _guildService) || !IsInsideTree()) return;
                ApplyStoreCap(report, stores, report);
                NoteServerStores(me, report);
                if (report is not { Status: GuildReplyStatus.Ok or GuildReplyStatus.NoGuild })
                {
                    SetResearchStatus("Waiting", report?.Message is { Length: > 0 } m ? m : "Could not report your stores; try again", GameHud.RefuseColor);
                    return;
                }
            }
            r = await ResearchCall(s => s.StartResearch(me, t.Id), $"Starting {t.Name}", reply => reply.ConfirmsStart(t.Id));
        }
        finally
        {
            bool confirmed = r?.ConfirmsStart(t.Id) == true && IsInsideTree() && ReferenceEquals(owner, _guildService) && me == MyGuildId;
            foreach (var (s, a) in held) _hud.SettleDonation(s, a, confirmed);
            _researchSpending = false;
            RefreshGuildDonations();
            RefreshResearchUi();
        }
        if (r == null || !IsInsideTree()) return;
        if (r.Ok)
        {
            if (r.Stores != null) NoteServerStores(me, r.Stores); // the strip now matches the service's count
            _hud.Toast("Research started", $"{t.Name} · ready at {ClockTime(r.View?.Active?.FinishesAtUnixMs ?? 0)}", true);
            SetResearchStatus("Confirmed", r.Message, GameHud.GainColor);
            RefreshStoresUi();
        }
        else if (r.Status == GuildReplyStatus.Refused && r.ShortStore is { } store && t.Cost.TryGetValue(store, out long cost)
            && r.Stores != null && r.Stores.TryGetValue(store, out long counted))
            SetResearchStatus("Declined", $"Need {cost:N0} {store} · server counts {counted:N0}", GameHud.RefuseColor);
        else if (r.Status == GuildReplyStatus.Refused) SetResearchStatus("Declined", r.Message, GameHud.RefuseColor);
    }

    /// <summary>Asks the service to claim <paramref name="t"/>. Its bonus applies only once the reply confirms the claim.</summary>
    private async void ClaimResearchTech(ResearchTech t)
    {
        if (ResearchRestriction != null) return;
        var r = await ResearchCall(s => s.ClaimResearch(MyGuildId, t.Id), $"Claiming {t.Name}", reply => reply.ConfirmsClaim(t.Id));
        if (r == null || !IsInsideTree()) return;
        if (r.ConfirmsClaim(t.Id) && _research?.IsDone(t.Id) == true)
        {
            _researchClaimsApplied++;
            _hud.Toast("Research complete", $"{t.Name} · {t.Summary}", true);
            SetResearchStatus("Confirmed", r.Message, GameHud.GainColor);
            AddHeroLog($"[color=#{ResearchHex}]Research: {EscapeBbcode(t.Name)} · {EscapeBbcode(t.Summary)}.[/color]");
        }
        else if (r.Status == GuildReplyStatus.Refused)
        {
            SetResearchStatus("Claim declined", r.Message, GameHud.RefuseColor);
            _hud.Toast("Claim declined", r.Message, false);
        }
    }

    /// <summary>"Atk +2 · Str +3 · Library": the effect text plus the Library unlock (which EffectText leaves out).</summary>
    private static string ResearchEffectText(KingdomModifierSnapshot k)
    {
        string fx = k.EffectText();
        if (!k.Library) return fx;
        return fx == "nothing" ? "Library unlocked" : $"{fx} · Library";
    }

    private void SetResearchStatus(string status, string note, Color color)
    {
        _researchStatus = $"{status} · {note}";
        _researchStatusColor = color;
        RefreshResearchUi();
    }

    // ---------------------------------------------------------------- drawing (from the confirmed view only)

    private void RefreshResearchUi()
    {
        if (_researchList == null) return;
        long now = ResearchNow;
        var t = PickedTech;
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold), violet = ResearchHex;
        string pickText = $"{t.Name} ({_researchPick + 1}/{ResearchTree.Techs.Count}) ▸";
        if (_researchPickButton.Text != pickText) _researchPickButton.Text = pickText;
        _researchPickButton.TooltipText = $"{t.Name}\n{t.Summary}\nCost {t.CostText} · {OfflineSummary.Duration(t.DurationMs)}" +
            (t.Needs.Count > 0 ? $"\nNeeds {string.Join(" and ", t.Needs.Select(n => ResearchTree.Find(n)?.Name ?? n))}" : "");

        var state = _research?.Status(t.Id, now);
        string restriction = ResearchRestriction;
        string why = restriction ?? state switch
        {
            ResearchStatus.Done => "Already researched",
            ResearchStatus.Ready => null,
            _ => _research.CanStart(t.Id, now),
        };
        string shortStore = why == null && state != ResearchStatus.Ready
            ? GameCore.Guild.Stores.FirstOrDefault(s => t.Cost.TryGetValue(s, out long c) && _hud.Available(s) < c) : null;
        if (shortStore != null) why = $"Need {t.Cost[shortStore]:N0} {shortStore} · you have {_hud.Available(shortStore):N0}";
        _researchActionButton.Text = state switch
        {
            ResearchStatus.Ready => "Claim",
            ResearchStatus.Researching => "Under way",
            ResearchStatus.Done => "Researched",
            ResearchStatus.Locked => "Locked",
            _ => "Start",
        };
        _researchActionButton.Disabled = why != null;
        _researchActionButton.TooltipText = why ?? (state == ResearchStatus.Ready
            ? $"Claim {t.Name}: the service confirms it, then {t.Summary} applies."
            : $"Start {t.Name}: {t.CostText} from your stores (taken once the service confirms). Ready in {OfflineSummary.Duration(t.DurationMs)} of real time.");

        string status;
        Color statusColor;
        var active = _research?.Active;
        if (_researchPending.Length > 0) { status = $"Waiting · {_researchPending}"; statusColor = UiTheme.Gold; }
        else if (_researchUnavailable && _researchStatus.Length > 0) { status = _researchStatus; statusColor = _researchStatusColor; }
        else if (active != null && active.TechId == t.Id)
        {
            status = active.Done(now) ? "Ready · press Claim" : $"{WallTimer.Countdown(active.LeftMs(now))} left";
            statusColor = active.Done(now) ? GameHud.GainColor : UiTheme.Gold;
        }
        else if (_researchStatus.Length > 0) { status = _researchStatus; statusColor = _researchStatusColor; }
        else if (why != null) { status = why; statusColor = UiTheme.Dim; }
        else { status = $"{WallTimer.Countdown(t.DurationMs)} · real time"; statusColor = UiTheme.Text; }
        if (_researchStatusLabel.Text != status) _researchStatusLabel.Text = status;
        _researchStatusLabel.AddThemeColorOverride("font_color", statusColor);
        _researchStatusLabel.TooltipText = (active != null
            ? $"{ResearchTree.Find(active.TechId)?.Name}\nStarted {ClockTime(active.StartedAtUnixMs)} · ready {ClockTime(active.FinishesAtUnixMs)} (service clock)\n{LocalDeadline(active.FinishesAtUnixMs)}"
            : status) + $"\n{GuildConnectionDetails()}";
        _researchBar.Value = active != null && active.TechId == t.Id ? active.Permille(now) : state == ResearchStatus.Done ? 1000 : 0;

        string costText = $"Start cost · {t.CostText}";
        if (_researchCost.Text != costText) _researchCost.Text = costText;
        _researchCost.TooltipText = costText + $"\nDuration · {WallTimer.Countdown(t.DurationMs)} of real time";
        string detail = $"Reward · {t.Summary}";
        if (_researchDetail.Text != detail) _researchDetail.Text = detail;
        _researchDetail.TooltipText = detail;

        var lines = new List<string>();
        for (int i = 0; i < ResearchTree.Techs.Count; i++)
        {
            var x = ResearchTree.Techs[i];
            var s = _research?.Status(x.Id, now) ?? ResearchStatus.Locked;
            string name = i == _researchPick ? $"[b]{EscapeBbcode(x.Name)}[/b]" : EscapeBbcode(x.Name);
            lines.Add(s switch
            {
                ResearchStatus.Done => $"[color=#{violet}]✓ {name} · {EscapeBbcode(x.Summary)}[/color]",
                ResearchStatus.Ready => $"[color=#{gold}]★ {name} · ready to claim[/color]",
                ResearchStatus.Researching => $"[color=#{gold}]◷ {name} · {WallTimer.Countdown(_research.Active!.LeftMs(now))} left[/color]",
                ResearchStatus.Available => $"• {name} · [color=#{dim}]{x.CostText} · {OfflineSummary.Duration(x.DurationMs)}[/color]",
                _ => $"[color=#{dim}]○ {name} · needs {string.Join(", ", x.Needs.Where(n => _research?.IsDone(n) != true).Select(n => EscapeBbcode(ResearchTree.Find(n)?.Name ?? n)))}[/color]",
            });
        }
        string text = _research == null
            ? $"[color=#{dim}]{(_researchUnavailable ? "Research service unavailable." : "Loading research from the service…")}[/color]"
            : string.Join("\n", lines);
        if (_researchList.Text != text)
        {
            _researchList.Text = text;
            _researchList.ScrollToLine(System.Math.Max(0, _researchPick - 1)); // keep the picked tech in view
        }

        var bonus = _research?.Snapshot();
        string bonusText = bonus == null || bonus.IsEmpty ? "Research bonus · none claimed yet" : $"Research bonus · {ResearchEffectText(bonus)}";
        if (_researchBonus.Text != bonusText) _researchBonus.Text = bonusText;
        _researchBonus.TooltipText = bonusText + "\nClaimed research adds to your hero (Hero ▸ Kingdom).";
    }
}
