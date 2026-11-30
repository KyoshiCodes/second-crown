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
///   Service    <see cref="CreateGuildService"/> is the swap point. Today: <see cref="LocalGuildService"/> in-process,
///              on user://guild.json (live) or in memory (batch runs). Later: an Oracle client speaking
///              <see cref="GuildWire"/> JSON.
///   Time       the service stamps builds with its own clock (absolute Unix ms). When a build's finish time passes on
///              the shared clock, this asks the service, which finishes it; otherwise it fetches every 5 s.
///   Presence   the service keeps each member's last active time and current action; this reports yours (on your
///              board, in the guild hold, visiting someone) and shows the others' in the hold card and roster tooltip.
///   Ranks      you are the Guild Master; Bryn (Officer) and Odo (Member) are local stand-ins so ranked actions can be
///              tried on one machine. "Act as" picks who presses the buttons; the service decides what each rank may
///              do. A real server takes the actor from the session instead.
///   Treasury   Donate sets 25 of a store aside from your board's strip and asks the service; a refusal gives it back.
///              Halls and tiers are paid from the treasury only.
///   Visits     while you look around another kingdom, guild changes are refused here, and the service refuses any
///              actor who is not on the roster.
///   Modifiers  the guild's own <see cref="KingdomModifierSnapshot"/> (<see cref="Guild.Snapshot"/>) is combined with the
///              board's in <see cref="PublishKingdom"/> (<see cref="KingdomModifierSnapshot.Combine"/>), so the hero gets
///              one snapshot; Hero ▸ Kingdom lists the guild part in teal.
///   Hold       Halls ▸ View guild hold draws the guild kingdom on its own board (MainVisit), with tier pips.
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
    private bool _guildSaveBlocked;         // the service could not load the guild (Unavailable)
    private IGuildService _guildService;
    private GuildView _guild;               // last view the service confirmed (null = no guild)
    private bool _guildBusy;                // a request is in flight
    private long _guildDueRetryAt;          // shared-clock ms before asking again about a due build
    private string _guildPresence = "on their board";
    private string _guildActor;             // member id pressing the buttons
    private int _guildHall;                 // index into Guild.Halls (Halls view)
    private float _guildSyncTimer;
    private string _guildNote = "";

    private VBoxContainer _guildPage, _guildMainView, _guildHallsView, _visitView;
    private Button _guildFoundButton, _guildActorButton, _guildTierButton, _guildHallButton, _guildBuildButton, _guildHoldButton;
    private readonly Button[] _donateButtons = new Button[4];
    private Label _guildHeader, _guildTierLabel, _guildBuildLabel, _guildBonus;
    private RichTextLabel _guildTreasury, _guildText, _guildHallText;
    private ProgressBar _guildBuildBar;

    private string GuildFileOnDisk => ProjectSettings.GlobalizePath(_guildPath);
    private string GuildHex => UiTheme.Hex(GuildColor);

    /// <summary>Your id on the guild roster (the profile id).</summary>
    private string MyGuildId => _player?.Id ?? "me";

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
        var all = new[] { _guildMainView, _guildHallsView, _visitView };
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
                RefreshGuildUi();
            }, fill: true);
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

        _guildText = HeroText("GuildText", 18f);
        _guildText.ScrollActive = true;
        _guildText.MouseFilter = Control.MouseFilterEnum.Stop;
        _guildText.MouseForcePassScrollEvents = false;
        _guildText.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        main.AddChild(_guildText);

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

        _guildHallText = HeroText("GuildHallText", 52f);
        _guildHallText.ScrollActive = true;
        _guildHallText.MouseFilter = Control.MouseFilterEnum.Stop;
        _guildHallText.MouseForcePassScrollEvents = false;
        _guildHallText.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        halls.AddChild(_guildHallText);

        _ = OpenGuild(CreateGuildService()); // the stub answers at once; a server reply would land a few frames later
    }

    // ---------------------------------------------------------------- the service (swap point), syncing and saving

    /// <summary>
    /// SWAP POINT: the only line that picks the guild service. Today the in-process stub, stored in guild.json for live
    /// runs and in memory for batch runs. Later: a client for the Oracle server that implements <see cref="IGuildService"/>
    /// over HTTP or a socket and parses replies with <see cref="GuildWire.FromJson"/>. Nothing else in the shell changes.
    /// </summary>
    private IGuildService CreateGuildService() => _guildLive
        ? FileGuildService()
        : new LocalGuildService(new MemoryGuildStore(), () => ClockNow);

    /// <summary>The stub on guild.json (or the check's file). <paramref name="clock"/> defaults to the shared clock.</summary>
    private LocalGuildService FileGuildService(System.Func<long> clock = null) =>
        new(new GuildFileStore(GuildFileOnDisk), clock ?? (() => ClockNow));

    /// <summary>Uses <paramref name="service"/> from now on and fetches the guild from it. True when there is a guild.</summary>
    private async Task<bool> OpenGuild(IGuildService service)
    {
        bool hadGuild = _guild != null;
        _guildService = service;
        _guild = null;               // a new service starts its own revision count
        _guildSaveBlocked = false;
        _guildBusy = false;
        _guildDueRetryAt = 0;
        var r = await GuildCall(service.Fetch(MyGuildId));
        if (r?.Status == GuildReplyStatus.Unavailable)
        {
            string why = (service as LocalGuildService)?.UnavailableReason ?? r.Message;
            GD.PushWarning($"Guild file not loaded ({GuildFileOnDisk}): {why}");
            _hud.Toast("Guild file not loaded", "Keeping the existing file. Guild saving is paused for this session.", false);
        }
        if (_guild != null) _guildActor = _guild.Member(MyGuildId) != null ? MyGuildId : _guild.Master?.Id;
        if (_guild != null || hadGuild) PublishKingdom(force: true);
        RefreshGuildHold(); // MainVisit
        RefreshGuildUi();
        if (_guild != null) ReportGuildPresence(Visiting ? null : "on their board");
        return _guild != null;
    }

    /// <summary>
    /// Sends one request and applies what the service confirmed: the reply's view replaces ours when it is at least as
    /// new. Returns null when the service could not be reached (nothing applied).
    /// </summary>
    private async Task<GuildReply> GuildCall(Task<GuildReply> call)
    {
        _guildBusy = true;
        try
        {
            var r = await call;
            _guildSaveBlocked = r.Status == GuildReplyStatus.Unavailable;
            if (r.View != null && (_guild == null || r.View.Revision >= _guild.Revision)) _guild = r.View;
            else if (r.Status == GuildReplyStatus.NoGuild) _guild = null;
            return r;
        }
        catch (System.Exception e)
        {
            GD.PushWarning($"Guild service: {e.Message}");
            _hud.Toast("Guild", "Guild service unreachable. Nothing changed.", false);
            return null;
        }
        finally
        {
            _guildBusy = false;
        }
    }

    /// <summary>
    /// Called every frame from _Process. A build whose absolute finish time has passed on the shared clock asks the
    /// service (which finishes it); otherwise the guild is fetched every <see cref="GuildSyncEvery"/> seconds.
    /// </summary>
    private void UpdateGuild(double delta)
    {
        if (_guildService == null) return;
        _guildSyncTimer += (float)delta;
        bool due = _guild?.Building is { } b && _guild.HallState(b).Build.Done(ClockNow) && ClockNow >= _guildDueRetryAt;
        if (!_guildBusy && (due || _guildSyncTimer >= GuildSyncEvery))
        {
            _guildSyncTimer = 0f;
            if (due) _guildDueRetryAt = ClockNow + 1_000; // the service's clock may lag ours: ask again in a second
            SyncGuild();
        }
        if (_guild?.Building != null && _guildPage.Visible) RefreshGuildUi();
    }

    private async void SyncGuild()
    {
        var r = await GuildCall(_guildService.Fetch(MyGuildId));
        if (r == null) return;
        if (r.Finished.Count > 0) OnGuildChanged(r, $"{string.Join(", ", r.Finished)} finished", true);
        else RefreshGuildUi();
    }

    /// <summary>Stores the guild now (stub only; a server stores its own). False when it could not.</summary>
    private bool FlushGuild() => _guildService is LocalGuildService local && local.Flush();

    /// <summary>Menu and quit: keep the guild.</summary>
    private void SaveGuildOnLeave() => FlushGuild();

    /// <summary>
    /// Tells the service where you are ("in the guild hold", "visiting Rowan", "on their board"; null keeps the last
    /// one) and your current profile name, which the service copies onto your roster entry.
    /// </summary>
    private async void ReportGuildPresence(string action)
    {
        if (action != null) _guildPresence = action;
        if (_guildService == null || _guild?.Member(MyGuildId) == null || _guildBusy) return;
        var r = await GuildCall(_guildService.ReportPresence(MyGuildId, _player?.Name ?? "", _guildPresence));
        if (r == null) return;
        RefreshGuildUi();
        if (_visitIsGuild) RefreshGuildHold();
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

    private async void FoundGuild()
    {
        if (_guild != null || _guildSaveBlocked || _guildBusy || _guildService == null || GuildBlockedByVisit()) return;
        string me = _player?.Name ?? "You";
        var r = await GuildCall(_guildService.Found(MyGuildId, me, $"{me}'s Guild"));
        if (r == null) return;
        if (!r.Ok) { GuildRefused(r.Message); return; }
        _guildActor = MyGuildId;
        OnGuildChanged(r, "Guild founded", true);
    }

    private void CycleGuildActor()
    {
        if (_guild == null || _guild.Members.Count == 0) return;
        int i = _guild.Members.ToList().FindIndex(m => m.Id == _guildActor);
        _guildActor = _guild.Members[(i + 1) % _guild.Members.Count].Id;
        _guildNote = "";
        RefreshGuildUi();
    }

    /// <summary>
    /// Sets the stores aside from your strip, asks the service, and gives them back if it refuses. The treasury only
    /// changes in the view the service returns.
    /// </summary>
    private async void DonateToGuild(string store)
    {
        if (_guild == null || _guildBusy || GuildBlockedByVisit()) return;
        int amount = GameCore.Guild.DonateStep;
        if (!_hud.Change(store, -amount)) { GuildRefused($"Your {store} store is short"); return; }
        var r = await GuildCall(_guildService.Donate(_guildActor, store, amount));
        if (r is not { Ok: true })
        {
            _hud.Change(store, amount); // put it back
            if (r != null) GuildRefused(r.Message);
            return;
        }
        OnGuildChanged(r, r.Message, false);
    }

    private async void StartGuildBuild()
    {
        if (_guild == null || _guildBusy || GuildBlockedByVisit()) return;
        var r = await GuildCall(_guildService.StartBuild(_guildActor, GameCore.Guild.Halls[_guildHall].Id));
        if (r == null) return;
        if (!r.Ok) { GuildRefused(r.Message); return; }
        OnGuildChanged(r, r.Message, true);
    }

    private async void UnlockGuildTier()
    {
        if (_guild == null || _guildBusy || GuildBlockedByVisit()) return;
        var r = await GuildCall(_guildService.UnlockTier(_guildActor));
        if (r == null) return;
        if (!r.Ok) { GuildRefused(r.Message); return; }
        OnGuildChanged(r, r.Message, true);
    }

    private void CycleGuildHall(int dir)
    {
        _guildHall = (_guildHall + dir + GameCore.Guild.Halls.Length) % GameCore.Guild.Halls.Length;
        _guildNote = "";
        RefreshGuildUi();
    }

    private void GuildRefused(string why)
    {
        _guildNote = why;
        _hud.Toast("Guild", why, false);
        RefreshGuildUi();
    }

    /// <summary>After a confirmed change: republish the hero's snapshot, redraw the hold if it is open, refresh the tab.</summary>
    private void OnGuildChanged(GuildReply r, string note, bool toast)
    {
        if (r.Finished.Count > 0 && !note.Contains("finished")) note = $"{note} · {string.Join(", ", r.Finished)} finished";
        _guildNote = note;
        if (!r.Persisted) _hud.Toast("Guild changes pending", "Could not save guild.json. Changes will be retried.", false);
        else if (toast) _hud.Toast("Guild", note, true);
        PublishKingdom();
        RefreshGuildHold(); // MainVisit
        RefreshGuildUi();
    }

    // ---------------------------------------------------------------- view

    /// <summary>Compact cost for one line ("F120 W120 S160 G250", ✗ after a store the treasury cannot cover).</summary>
    private static string CostLine(IReadOnlyDictionary<string, int> cost, GuildView g) =>
        string.Join(" ", GameCore.Guild.Stores.Where(cost.ContainsKey).Select(s =>
            $"{s[0]}{cost[s]}{(g.Treasury(s) >= cost[s] ? "" : "✗")}"));

    private void RefreshGuildUi()
    {
        if (_guildText == null) return;
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        bool has = _guild != null;
        _guildFoundButton.Visible = !has;
        _guildFoundButton.Disabled = _guildSaveBlocked;
        _guildActorButton.Visible = has;
        RefreshGuildDonations();
        _guildTreasury.Visible = _guildBonus.Visible = has;
        _guildTierButton.Disabled = !has;
        _guildBuildButton.Disabled = !has;
        _guildHoldButton.Disabled = !has;
        if (!has)
        {
            _guildHeader.Text = _guildSaveBlocked ? "Guild save unavailable" : "No guild yet";
            _guildText.Text = _guildSaveBlocked ? $"[color=#{dim}]Existing guild file kept[/color]"
                : $"[color=#{dim}]Pool stores and build halls[/color]";
            _guildTierLabel.Text = "";
            _guildTierButton.Text = "Unlock tier 2";
            _guildHallButton.Text = GameCore.Guild.Halls[_guildHall].Name;
            _guildBuildLabel.Text = "Found a guild first";
            _guildBuildBar.Value = 0;
            _guildHallText.Text = HallList(null);
            return;
        }
        var g = _guild;
        SyncGuildMaster();
        if (g.Member(_guildActor) == null) _guildActor = g.Master?.Id;
        var actor = g.Member(_guildActor);
        string hdr = $"{g.Name} · Tier {g.Tier}";
        if (_guildHeader.Text != hdr) _guildHeader.Text = hdr;
        _guildHeader.TooltipText = $"{hdr} · {g.Members.Count} members";
        string act = actor == null ? "Act as ▸" : $"{GameCore.Guild.RankName(actor.Rank)} · {actor.Name} ▸";
        if (_guildActorButton.Text != act) _guildActorButton.Text = act;
        _guildActorButton.TooltipText = "Act as a local guild member. Click to switch roles.\n" +
            "Member · Donate\nOfficer · Donate, build and upgrade\nGuild Master · Donate, build, upgrade and unlock tiers\n\n" +
            string.Join("\n", g.Members.Select(m => $"{m.Name} · {GameCore.Guild.RankName(m.Rank)} · {m.Donated:N0} donated · {PresenceText(g, m.Id)}"));

        var snap = g.Snapshot();
        string treasury = "[b]Treasury[/b]  " + string.Join(" · ", GameCore.Guild.Stores.Select(s =>
            $"{s[0]} [color=#{UiTheme.Hex(GameHud.StoreColor(s))}]{g.Treasury(s):N0}[/color]"));
        if (_guildTreasury.Text != treasury) _guildTreasury.Text = treasury;
        _guildTreasury.TooltipText = string.Join("\n", GameCore.Guild.Stores.Select(s => $"{s} · {g.Treasury(s):N0}"));
        _guildBonus.Text = snap.IsEmpty ? "Guild bonus · Finish a hall" : $"Guild bonus · {snap.EffectText()}";
        _guildBonus.TooltipText = _guildBonus.Text + "\nFinished hall bonuses contribute to Hero ▸ Kingdom.";
        var lines = new List<string>();
        if (_guildNote.Length > 0) lines.Add($"[color=#{gold}]{_guildNote}[/color]");
        lines.AddRange(g.Log.Select(l => $"[color=#{dim}]{EscapeBbcode(l)}[/color]"));
        string text = string.Join("\n", lines);
        if (_guildText.Text != text) _guildText.Text = text;

        bool maxed = g.Tier >= GameCore.Guild.MaxTier;
        _guildTierButton.Text = maxed ? "Tier 3 reached" : $"Unlock tier {g.Tier + 1}";
        string tierWhy = g.Can(_guildActor, GuildAction.UnlockTier);
        _guildTierButton.Disabled = maxed || tierWhy != null;
        _guildTierLabel.Text = maxed ? "Every hall can reach tier III" : tierWhy?.StartsWith("Only") == true ? tierWhy
            : CostLine(GameCore.Guild.TierCost(g.Tier + 1), g);
        _guildTierLabel.TooltipText = maxed ? "" : $"Tier {g.Tier + 1} costs {GameCore.Guild.CostText(GameCore.Guild.TierCost(g.Tier + 1))} from the treasury.\n" +
                                                 $"It lets halls reach tier {Mathf.Min(g.Tier + 1, GameCore.Guild.MaxTier)} and opens tier-{g.Tier + 1} halls.\n{tierWhy ?? "Ready."}";
        _guildTierButton.TooltipText = _guildTierLabel.TooltipText;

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
            _guildBuildLabel.Text = TimerCaption(st.Build);
            _guildBuildBar.Value = st.Build.Permille(ClockNow);
        }
        else
        {
            _guildBuildButton.Text = st.Tier == 0 ? "Build" : st.Tier >= GameCore.Guild.MaxTier ? "Highest" : "Upgrade";
            _guildBuildButton.Disabled = why != null;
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
        _guildBuildButton.TooltipText = _guildBuildLabel.TooltipText;
        string hallText = HallList(g);
        if (_guildHallText.Text != hallText) _guildHallText.Text = hallText;
        _guildHoldButton.Text = _visitIsGuild ? "Leave hold" : "View hold";
    }

    /// <summary>"in the guild hold, just now" or "not seen yet" (the service's presence for one member).</summary>
    private string PresenceText(GuildView g, string memberId) => g.PresenceOf(memberId) is { LastActiveUnixMs: > 0 } p
        ? $"{p.Action}, {KingdomVisit.Ago(p.LastActiveUnixMs, ClockNow)}"
        : "not seen yet";

    /// <summary>The most recently active member other than you, as one line for the guild hold card (null if nobody).</summary>
    private string LatestGuildPresence() => _guild?.Presence
        .Where(p => p.MemberId != MyGuildId && p.LastActiveUnixMs > 0)
        .OrderByDescending(p => p.LastActiveUnixMs)
        .FirstOrDefault()?.Line(ClockNow);

    private void RefreshGuildDonations()
    {
        if (_guildActorButton == null) return;
        for (int i = 0; i < _donateButtons.Length; i++)
        {
            string store = GameCore.Guild.Stores[i];
            int stock = _hud.Get(store), amount = GameCore.Guild.DonateStep;
            var b = _donateButtons[i];
            b.Disabled = _guild == null || stock < amount;
            b.TooltipText = $"Donate {amount} {store} from your stores. Every rank can donate.\nYour {store} · {stock:N0}";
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
