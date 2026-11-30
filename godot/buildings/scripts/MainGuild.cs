using System.Collections.Generic;
using System.Linq;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The local guild kingdom (partial <see cref="Main"/>): a thin shell around <see cref="GameCore.Guild"/> in the pure core.
///
///   State      one guild in user://guild.json (own file, like hero.json). No file = no guild until you press
///              Found guild. Saved after every action, every 15 s and on Menu / quit. Builds in flight keep running
///              while the game is closed: on load the time since the save is passed to <see cref="Guild.Advance"/>.
///   Ranks      you are the Guild Master; Bryn (Officer) and Odo (Member) are local stand-ins so ranked actions can be
///              tried on one machine. "Act as" picks who presses the buttons; the core decides what each rank may do.
///   Treasury   Donate moves 25 of a store from your board's strip into the treasury (your stores pay, the guild
///              records the donor). Halls and tiers are paid from the treasury only.
///   Modifiers  the guild's own <see cref="KingdomModifierSnapshot"/> (<see cref="Guild.Snapshot"/>) is combined with the
///              board's in <see cref="PublishKingdom"/> (<see cref="KingdomModifierSnapshot.Combine"/>), so the hero gets
///              one snapshot; Hero ▸ Kingdom lists the guild part in teal.
///   Hold       Halls ▸ View guild hold draws the guild kingdom on its own board (MainVisit), with tier pips.
/// Batch runs (other than `-- --guild`) never read or write guild.json, so their numbers stay the board's alone.
/// </summary>
public partial class Main
{
    private const string DefaultGuildPath = "user://guild.json";
    private const float GuildSaveEvery = 15f;
    /// <summary>Guild text: light teal, readable on the walnut day card and the slate night card.</summary>
    internal static readonly Color GuildColor = new(0.55f, 0.90f, 0.84f);

    private string _guildPath = DefaultGuildPath;
    private bool _guildLive;                // reads / writes guild.json (off in batch runs except --guild)
    private bool _guildSaveBlocked;
    private GameCore.Guild _guild;
    private string _guildActor;             // member id pressing the buttons
    private int _guildHall;                 // index into Guild.Halls (Halls view)
    private float _guildSaveTimer;
    private string _guildNote = "";

    private VBoxContainer _guildPage, _guildMainView, _guildHallsView, _visitView;
    private Button _guildFoundButton, _guildActorButton, _guildTierButton, _guildHallButton, _guildBuildButton, _guildHoldButton;
    private readonly Button[] _donateButtons = new Button[4];
    private Label _guildHeader, _guildTierLabel, _guildBuildLabel, _guildBonus;
    private RichTextLabel _guildTreasury, _guildText, _guildHallText;
    private ProgressBar _guildBuildBar;

    private string GuildFileOnDisk => ProjectSettings.GlobalizePath(_guildPath);
    private string GuildHex => UiTheme.Hex(GuildColor);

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

        if (_guildLive) LoadGuild(UnixMsNow());
        RefreshGuildUi();
    }

    // ---------------------------------------------------------------- live time and saving

    /// <summary>
    /// Called every frame from _Process: builds finish at their absolute real-world time on the shared clock;
    /// finished halls republish the kingdom.
    /// </summary>
    private void UpdateGuild(double delta)
    {
        if (_guild == null) return;
        var done = _guild.Update(ClockNow);
        if (done.Count > 0) OnGuildChanged($"{string.Join(", ", done)} finished", true);
        if (_guildLive)
        {
            _guildSaveTimer += (float)delta;
            if (_guildSaveTimer >= GuildSaveEvery)
            {
                _guildSaveTimer = 0f;
                SaveGuild(UnixMsNow());
            }
        }
        if (_guild.Building != null && _guildPage.Visible) RefreshGuildUi();
    }

    private bool SaveGuild(long nowUnixMs)
    {
        if (_guild == null || _guildSaveBlocked) return false;
        string path = GuildFileOnDisk, tmp = $"{path}.{System.Guid.NewGuid():N}.tmp";
        try
        {
            System.IO.Directory.CreateDirectory(path.GetBaseDir());
            System.IO.File.WriteAllText(tmp, GuildSave.ToJson(_guild, nowUnixMs));
            System.IO.File.Move(tmp, path, overwrite: true);
            return true;
        }
        catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the guild to {path}: {e.Message}");
            return false;
        }
        finally
        {
            if (FileAccess.FileExists(tmp)) DirAccess.RemoveAbsolute(tmp);
        }
    }

    /// <summary>Reads guild.json and runs the time since the save through the builds. A bad file is kept and not overwritten.</summary>
    private bool LoadGuild(long nowUnixMs)
    {
        string path = GuildFileOnDisk;
        if (!System.IO.File.Exists(path)) return false;
        long savedAt;
        try
        {
            _guild = GuildSave.FromJson(System.IO.File.ReadAllText(path), out savedAt);
        }
        catch (System.Exception e) when (e is System.FormatException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            _guildSaveBlocked = true;
            GD.PushWarning($"Guild file not loaded ({path}): {e.Message}");
            _hud.Toast("Guild file not loaded", "Keeping the existing file. Guild saving is paused for this session.", false);
            return false;
        }
        _guildSaveBlocked = false;
        // Builds keep running while the game is closed: their finish times are absolute. A clock set back since the
        // save moves running builds back with it, so they keep their time left.
        if (savedAt > 0 && nowUnixMs < savedAt) _guild.Rebase(nowUnixMs - savedAt);
        _guild.Update(nowUnixMs);
        SyncGuildMaster();
        _guildActor = _guild.Master?.Id;
        PublishKingdom(force: true);
        return true;
    }

    /// <summary>Menu and quit: keep the guild (live runs only).</summary>
    private void SaveGuildOnLeave()
    {
        if (_guildLive) SaveGuild(UnixMsNow());
    }

    /// <summary>The master's name follows your profile name; your id is the master id.</summary>
    private void SyncGuildMaster()
    {
        if (_guild?.Master is { } m && _player != null && m.Id == _player.Id) _guild.Rename(m.Id, _player.Name);
    }

    // ---------------------------------------------------------------- actions (the core decides; this only asks)

    private void FoundGuild()
    {
        if (_guild != null || _guildSaveBlocked) return;
        string me = _player?.Name ?? "You";
        _guild = GameCore.Guild.Founded($"{me}'s Guild", _player?.Id ?? "me", me);
        _guildActor = _guild.Master!.Id;
        OnGuildChanged("Guild founded", true);
    }

    private void CycleGuildActor()
    {
        if (_guild == null || _guild.Members.Count == 0) return;
        int i = _guild.Members.ToList().FindIndex(m => m.Id == _guildActor);
        _guildActor = _guild.Members[(i + 1) % _guild.Members.Count].Id;
        _guildNote = "";
        RefreshGuildUi();
    }

    private void DonateToGuild(string store)
    {
        if (_guild == null) return;
        int amount = GameCore.Guild.DonateStep;
        if (_guild.Can(_guildActor, GuildAction.Donate) is { } why) { GuildRefused(why); return; }
        if (!_hud.Change(store, -amount)) { GuildRefused($"Your {store} store is short"); return; }
        var r = _guild.Donate(_guildActor, store, amount);
        if (!r.Ok) { _hud.Change(store, amount); GuildRefused(r.Message); return; } // put it back
        OnGuildChanged(r.Message, false);
    }

    private void StartGuildBuild()
    {
        if (_guild == null) return;
        var r = _guild.StartBuild(_guildActor, GameCore.Guild.Halls[_guildHall].Id, ClockNow);
        if (!r.Ok) { GuildRefused(r.Message); return; }
        OnGuildChanged(r.Message, true);
    }

    private void UnlockGuildTier()
    {
        if (_guild == null) return;
        var r = _guild.UnlockTier(_guildActor);
        if (!r.Ok) { GuildRefused(r.Message); return; }
        OnGuildChanged(r.Message, true);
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

    /// <summary>After any change: save, republish the hero's snapshot, redraw the hold if it is open.</summary>
    private void OnGuildChanged(string note, bool toast)
    {
        _guildNote = note;
        if (_guildLive && !SaveGuild(UnixMsNow()))
            _hud.Toast("Guild changes pending", "Could not save guild.json. Changes will be retried.", false);
        else if (toast) _hud.Toast("Guild", note, true);
        PublishKingdom();
        RefreshGuildHold(); // MainVisit
        RefreshGuildUi();
    }

    // ---------------------------------------------------------------- view

    /// <summary>Compact cost for one line ("F120 W120 S160 G250", ✗ after a store the treasury cannot cover).</summary>
    private static string CostLine(IReadOnlyDictionary<string, int> cost, GameCore.Guild g) =>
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
            string.Join("\n", g.Members.Select(m => $"{m.Name} · {GameCore.Guild.RankName(m.Rank)} · {m.Donated:N0} donated"));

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

    private string HallList(GameCore.Guild g)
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
