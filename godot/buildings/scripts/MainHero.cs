using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// The hero (partial <see cref="Main"/>): a thin Godot shell around the pure character core in godot/core/Game.Core.
/// Every number here (skill xp and levels, gear bonuses, hit chance, the combat tick, offline catch-up) comes from
/// <see cref="GameCore.Hero"/> and <see cref="GameCore.Offline"/>; this file only shows them and decides when to tick.
///
///   Hero tab      skills (level, xp bar), gear (bonuses per slot), training style, foe picker, Fight / Rest,
///                 both hit-point bars and the idle combat log (newest line first).
///   Live ticks    every frame the core runs each whole tick between the hero's clock and the shared real-time clock
///                 (<see cref="ClockNow"/>, MainTime). Gold from kills goes to the Gold store on the strip; level-ups and
///                 new gear show a toast. A gap of 10 s or more (window frozen, PC asleep, staff skip) is time away.
///   Saving        user://hero.json (own file, separate from the F5 board save), written every 15 s, on Menu and on
///                 quit. The file holds the hero's own clock and absolute timestamps for the expedition and cooldowns.
///   Offline       on open, the real time from the hero's saved clock to now (fighting capped at 1 hour plus the
///                 kingdom's bonus) runs through <see cref="Offline.CatchUp"/> — the same Tick as live play, with the
///                 kingdom saved in the file; past the cap expeditions and cooldowns still finish on time — and the
///                 "While you were away" card lists what happened.
///   Kingdom       the third view (MainKingdom): bonuses the board publishes to the core, and the expedition.
///   Gear          Skills & gear (MainGear): slot buttons that wear stash items, gear-set progress and the active
///                 bonus, sidegrade perks.
///   Mastery       the fourth view (MainGear): the pool with its 10 / 25 / 50 / 95% checkpoints, their building gates and
///                 Rally (0).
///   Overlay       a card at the bottom centre while Hero ▸ Combat is open: three skill slots (7 Quick Strike · 8 Guard
///                 · 9 Second Wind) and the next action, plus the "Offline combat" switch and its risk line. The idle
///                 script keeps swinging; a press queues the skill in the core and it replaces the script's next action
///                 on the next tick. Cooldowns and the switch live in the core (saved in hero.json). With the switch off,
///                 offline catch-up rests instead of fighting; live play is the same either way.
/// Batch runs (other than `-- --hero`) leave the hero still and never touch hero.json. `-- --hero` checks all of it.
/// </summary>
public partial class Main
{
    private const string DefaultHeroPath = "user://hero.json";
    private const float HeroSaveEvery = 15f;
    /// <summary>Time away shorter than this opens no summary card (the catch-up still runs).</summary>
    private const long HeroSummaryMinMs = 60_000;
    private const int HeroLogLines = 12;

    private string _heroPath = DefaultHeroPath;
    private GameCore.Hero _hero;
    private bool _heroLive;            // ticks in real time and saves to disk (off in batch runs except --hero)
    private bool _heroSaveBlocked;
    private float _heroSaveTimer;
    private readonly List<string> _heroLog = new();   // newest first, BBCode lines
    private OfflineSummary _lastOffline;

    private VBoxContainer _heroPage;
    private Label _heroHeader;
    private readonly Label[] _skillLabels = new Label[4];
    private readonly ProgressBar[] _skillBars = new ProgressBar[4];
    private RichTextLabel _heroBonuses, _heroLogText;
    private readonly Button[] _styleButtons = new Button[3];
    private Button _foeButton, _fightButton;
    private ProgressBar _heroHpBar, _foeHpBar;
    private Label _heroHpLabel, _foeHpLabel;
    private readonly Button[] _skillButtons = new Button[3];
    private Label _nextActionLabel, _offlineWarning;
    private Button _offlineToggle;
    private PanelContainer _skillOverlay;
    private StyleBoxFlat _skillOverlayStyle;
    private VBoxContainer _heroCombatView;
    private PanelContainer _heroSummaryCard;
    private RichTextLabel _heroSummaryText;

    private bool HeroSummaryOpen => _heroSummaryCard?.Visible == true;

    // ---------------------------------------------------------------- setup

    /// <summary>A new hero's seed: stable per player id (FNV-1a), so the same profile starts the same way.</summary>
    private ulong HeroSeed()
    {
        ulong h = 14695981039346656037UL;
        foreach (char c in _player?.Id ?? "hero") { h ^= c; h *= 1099511628211UL; }
        return h;
    }

    /// <summary>Called from BuildUi (after the Server tab, so the staff tab order stays the same).</summary>
    private void BuildHeroUi()
    {
        var args = OS.GetCmdlineUserArgs();
        _heroLive = !MainMenu.IsBoardBatch(args) || args.Contains("--hero");
        _hero = new GameCore.Hero(HeroSeed(), ClockNow);

        var page = _heroPage = _hud.AddTab("Hero");
        page.Name = "HeroPage";
        var views = GameHud.Row(page);
        var combat = new VBoxContainer { Name = "HeroCombat" };
        var skills = new VBoxContainer { Name = "HeroSkills", Visible = false };
        var mastery = new VBoxContainer { Name = "HeroMasteryPage", Visible = false };
        var kingdom = BuildKingdomView();
        var all = new[] { combat, skills, mastery, kingdom };
        var viewGroup = new ButtonGroup();
        Button ViewButton(string title, VBoxContainer show)
        {
            var button = UiTheme.Button(views, title, () =>
            {
                foreach (var v in all) v.Visible = v == show;
            }, fill: true);
            button.Alignment = HorizontalAlignment.Center;
            button.ToggleMode = true;
            button.ButtonGroup = viewGroup;
            button.SetPressedNoSignal(show == combat);
            button.AddThemeFontSizeOverride("font_size", UiTheme.Small); // four views share the 292 px dock
            CompactButton(button);
            return button;
        }
        views.AddThemeConstantOverride("separation", 2);
        ViewButton("Combat", combat).Name = "HeroCombatView";
        ViewButton("Skills & gear", skills).Name = "HeroSkillsView";
        ViewButton("Mastery", mastery).Name = "HeroMasteryView";
        ViewButton("Kingdom", kingdom).Name = "HeroKingdomView";
        foreach (var view in all)
        {
            view.AddThemeConstantOverride("separation", view == skills ? 2 : 3);
            page.AddChild(view);
        }

        _heroHeader = UiTheme.Caption("", UiTheme.Small);
        _heroHeader.Name = "HeroHeader";
        _heroHeader.ClipText = true;
        _heroHeader.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        mastery.AddChild(_heroHeader); // total level and kills head the Mastery view (Skills & gear is full)

        // One row of four (Atk · Str · Def · Vit): the xp numbers live in each cell's tooltip, so the gear and mastery rows
        // below still leave the board's west corner clear.
        var grid = new GridContainer { Columns = 4, Name = "HeroSkillGrid" };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 2);
        skills.AddChild(grid);
        for (int i = 0; i < SkillSet.All.Length; i++)
        {
            var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cell.AddThemeConstantOverride("separation", 1);
            grid.AddChild(cell);
            _skillLabels[i] = UiTheme.Caption("", UiTheme.Small);
            _skillLabels[i].AddThemeColorOverride("font_color", UiTheme.Text);
            _skillLabels[i].ClipText = true; // long numbers never widen the dock
            _skillLabels[i].TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            _skillLabels[i].MouseFilter = Control.MouseFilterEnum.Pass;
            cell.AddChild(_skillLabels[i]);
            _skillBars[i] = Bar(UiTheme.Gold, 5f);
            cell.AddChild(_skillBars[i]);
        }

        BuildGearRows(skills); // MainGear: slot buttons (wear from the stash) and the sets line
        _heroBonuses = HeroText("HeroBonuses", 0f);
        _heroBonuses.FitContent = true;
        _heroBonuses.MouseFilter = Control.MouseFilterEnum.Pass;
        _heroBonuses.TooltipText = "Combat totals include gear and Kingdom modifiers. Set and sidegrade effects are listed above.";
        skills.AddChild(_heroBonuses);
        BuildMasteryRows(mastery); // MainGear: pool, checkpoint ticks, Rally, the Barracks / Academy gates

        var styleRow = GameHud.Row(combat);
        var group = new ButtonGroup();
        foreach (var style in new[] { Style.Attack, Style.Strength, Style.Defence })
        {
            var s = style;
            var b = Btn(styleRow, () => SetHeroStyle(s), "button only", s.ToString());
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.Alignment = HorizontalAlignment.Center;
            b.TooltipText = $"Train {s} (plus Vitality) with every blow that lands";
            _styleButtons[(int)s] = b;
        }

        var foeRow = GameHud.Row(combat);
        var prevFoe = UiTheme.Button(foeRow, "◂", () => CycleHeroFoe(-1), "button only");
        prevFoe.Alignment = HorizontalAlignment.Center;
        prevFoe.CustomMinimumSize = new Vector2(26f, 0f);
        prevFoe.TooltipText = "Previous foe";
        _foeButton = Btn(foeRow, () => CycleHeroFoe(1), "button only");
        _foeButton.Alignment = HorizontalAlignment.Center;
        _foeButton.TooltipText = "Next foe ▸ (the fight restarts with the new foe)";
        _fightButton = Btn(foeRow, ToggleHeroFight, "button only");
        _fightButton.SizeFlagsStretchRatio = 0.42f;
        _fightButton.Alignment = HorizontalAlignment.Center;

        var hpRow = GameHud.Row(combat);
        hpRow.AddThemeConstantOverride("separation", 6);
        (_heroHpLabel, _heroHpBar) = HpCell(hpRow, GameHud.GainColor);
        (_foeHpLabel, _foeHpBar) = HpCell(hpRow, GameHud.RefuseColor);

        _heroCombatView = combat;
        BuildSkillOverlay();

        _heroLogText = HeroText("HeroLog", 38f);
        _heroLogText.ScrollActive = true;
        _heroLogText.MouseFilter = Control.MouseFilterEnum.Stop;
        _heroLogText.MouseForcePassScrollEvents = false;
        _heroLogText.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        combat.AddChild(_heroLogText);

        BuildHeroSummaryCard();
        ResetKingdomFor(_hero);
        RefreshHeroUi();
    }

    /// <summary>Skill lines and slot text: light blue, readable on the dark card by day and by night.</summary>
    private static readonly Color SkillColor = new(0.62f, 0.84f, 1f);
    private static readonly Color RiskColor = new(1f, 0.72f, 0.5f);
    private const float SkillSlotWidth = 124f;

    /// <summary>
    /// The active combat overlay: a small card at the bottom centre, under the board's south tip, shown while
    /// Hero ▸ Combat is open (and the dock is shown). Left: the three skill slots and the next-action line. Right: the
    /// Offline combat switch and its risk line. The dock itself keeps its old height, so the board stays clear.
    /// </summary>
    private void BuildSkillOverlay()
    {
        _skillOverlay = new PanelContainer
        {
            Name = "HeroSkillOverlay", MouseFilter = Control.MouseFilterEnum.Stop, MouseForcePassScrollEvents = false,
            Visible = false, ZIndex = 4,
        };
        var card = _skillOverlayStyle = (StyleBoxFlat)UiTheme.Card.Duplicate();
        card.ContentMarginTop = card.ContentMarginBottom = 4f; // slim, so it sits under the board's south tip
        _skillOverlay.AddThemeStyleboxOverride("panel", card);
        _hud.Root.AddChild(_skillOverlay);
        var columns = new HBoxContainer();
        columns.AddThemeConstantOverride("separation", 10);
        _skillOverlay.AddChild(columns);

        var left = new VBoxContainer();
        left.AddThemeConstantOverride("separation", 2);
        columns.AddChild(left);
        var bar = GameHud.Row(left);
        bar.Name = "HeroSkillBar";
        foreach (var def in ActiveSkills.All)
        {
            var d = def;
            int slot = ActiveSkills.Slot(d.Id);
            string key = (slot + 7).ToString();
            var b = Btn(bar, () => PressHeroSkill(d.Id), key, d.Name);
            b.Name = $"HeroSkill{d.Id}";
            b.ToggleMode = true;
            b.Alignment = HorizontalAlignment.Center;
            b.CustomMinimumSize = new Vector2(SkillSlotWidth, 0f);
            b.AddThemeFontSizeOverride("font_size", UiTheme.Small);
            b.AddThemeColorOverride("font_color", SkillColor);
            b.AddThemeColorOverride("font_disabled_color", UiTheme.Dim);
            b.AddThemeColorOverride("font_pressed_color", UiTheme.Gold);
            b.AddThemeColorOverride("font_hover_pressed_color", UiTheme.Gold);
            _skillButtons[slot] = b;
        }
        _nextActionLabel = UiTheme.Caption("", UiTheme.Small);
        _nextActionLabel.Name = "HeroNextAction";
        left.AddChild(_nextActionLabel);

        columns.AddChild(new VSeparator());
        var right = new VBoxContainer();
        right.AddThemeConstantOverride("separation", 2);
        columns.AddChild(right);
        var toggleRow = GameHud.Row(right);
        _offlineToggle = Btn(toggleRow, ToggleOfflineCombat, "button only");
        _offlineToggle.Name = "HeroOfflineCombat";
        _offlineToggle.ToggleMode = true;
        _offlineToggle.Alignment = HorizontalAlignment.Center;
        _offlineToggle.CustomMinimumSize = new Vector2(236f, 0f);
        _offlineToggle.AddThemeFontSizeOverride("font_size", UiTheme.Small);
        _offlineToggle.TooltipText = "On continues a fight while the game is closed. Automatic swings can get you knocked down.\n" +
                                     "Off spends that time resting. Expeditions still return and grant rewards.";
        _offlineWarning = UiTheme.Caption("", UiTheme.Small);
        _offlineWarning.Name = "HeroOfflineWarning";
        _offlineWarning.HorizontalAlignment = HorizontalAlignment.Center;
        _offlineWarning.MouseFilter = Control.MouseFilterEnum.Pass;
        _offlineWarning.TooltipText = _offlineToggle.TooltipText;
        right.AddChild(_offlineWarning);
    }

    /// <summary>Shows the overlay with the Combat view and keeps it at the bottom centre (called every frame).</summary>
    private void PlaceSkillOverlay()
    {
        if (_skillOverlay == null) return;
        bool show = _heroCombatView.IsVisibleInTree() && !LoginOpen && !_hud.HelpOpen && !HeroSummaryOpen;
        if (_skillOverlay.Visible != show) _skillOverlay.Visible = show;
        if (!show) return;
        if (_skillOverlayStyle.BgColor != UiTheme.Card.BgColor) _skillOverlayStyle.BgColor = UiTheme.Card.BgColor;
        if (_skillOverlayStyle.BorderColor != UiTheme.Card.BorderColor) _skillOverlayStyle.BorderColor = UiTheme.Card.BorderColor;
        _skillOverlay.ResetSize();
        var screen = GetViewport().GetVisibleRect().Size;
        _skillOverlay.Position = new Vector2(Mathf.Round((screen.X - _skillOverlay.Size.X) * 0.5f),
            screen.Y - _skillOverlay.Size.Y - 4f);
    }

    private static ProgressBar Bar(Color fill, float height)
    {
        var bar = new ProgressBar
        {
            ShowPercentage = false,
            MinValue = 0,
            MaxValue = 1000,
            CustomMinimumSize = new Vector2(0f, height),
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        bar.AddThemeStyleboxOverride("background", new StyleBoxFlat { BgColor = new Color(0f, 0f, 0f, 0.45f), CornerDetail = 2 });
        bar.AddThemeStyleboxOverride("fill", new StyleBoxFlat { BgColor = fill, CornerDetail = 2 });
        return bar;
    }

    private static (Label, ProgressBar) HpCell(HBoxContainer row, Color fill)
    {
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 1);
        row.AddChild(cell);
        var label = UiTheme.Caption("", UiTheme.Small);
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        cell.AddChild(label);
        var bar = Bar(fill, 6f);
        cell.AddChild(bar);
        return (label, bar);
    }

    private static RichTextLabel HeroText(string name, float height)
    {
        var r = new RichTextLabel
        {
            Name = name,
            BbcodeEnabled = true,
            FitContent = false,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(0f, height),
        };
        r.AddThemeColorOverride("default_color", UiTheme.Text);
        r.AddThemeFontSizeOverride("normal_font_size", UiTheme.Body);
        r.AddThemeFontSizeOverride("bold_font_size", UiTheme.Body);
        r.AddThemeConstantOverride("line_separation", -1);
        return r;
    }

    /// <summary>"While you were away" card (centred, under the Sign in panel so it waits until after sign-in).</summary>
    private void BuildHeroSummaryCard()
    {
        var center = new CenterContainer { Name = "HeroSummaryCenter", MouseFilter = Control.MouseFilterEnum.Ignore, ZIndex = 10 };
        center.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        _hud.Root.AddChild(center);
        _heroSummaryCard = new PanelContainer { Name = "HeroSummaryCard", MouseFilter = Control.MouseFilterEnum.Stop, Visible = false };
        _heroSummaryCard.AddThemeStyleboxOverride("panel", UiTheme.ModalCard);
        center.AddChild(_heroSummaryCard);
        var col = new VBoxContainer { CustomMinimumSize = new Vector2(380f, 0f) };
        col.AddThemeConstantOverride("separation", 10);
        _heroSummaryCard.AddChild(col);
        var head = new HBoxContainer();
        head.AddThemeConstantOverride("separation", UiTheme.Gap);
        head.AddChild(UiTheme.Crest());
        head.AddChild(UiTheme.Heading("While you were away", 20));
        col.AddChild(head);
        col.AddChild(new HSeparator());
        _heroSummaryText = new RichTextLabel
        {
            Name = "HeroSummaryText",
            BbcodeEnabled = true,
            FitContent = true,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(380f, 0f),
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        _heroSummaryText.AddThemeFontSizeOverride("normal_font_size", UiTheme.Body);
        _heroSummaryText.AddThemeFontSizeOverride("bold_font_size", UiTheme.Body);
        _heroSummaryText.AddThemeConstantOverride("line_separation", 2);
        _heroSummaryText.AddThemeColorOverride("default_color", UiTheme.Text);
        col.AddChild(_heroSummaryText);
        var row = new HBoxContainer();
        col.AddChild(row);
        row.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
        var ok = UiTheme.Button(row, "Continue", CloseHeroSummary, "Esc");
        ok.Name = "HeroSummaryContinue";
        ok.Alignment = HorizontalAlignment.Center;
        ok.CustomMinimumSize = new Vector2(120f, 0f);
        UiTheme.AccentButton(ok);
    }

    /// <summary>After the UI and sign-in are set up: load the hero and catch up the time away (live runs only).</summary>
    private void InitHero()
    {
        if (!_heroLive || OS.GetCmdlineUserArgs().Contains("--hero")) return;
        LoadHero(UnixMsNow());
    }

    // ---------------------------------------------------------------- actions

    private void SetHeroStyle(Style s)
    {
        _hero.Style = s;
        RefreshHeroUi();
    }

    private void CycleHeroFoe(int step)
    {
        int n = Foes.All.Length;
        int i = (Foes.IndexOf(_hero.FoeId) + step % n + n) % n;
        _hero.SetFoe(Foes.All[i].Id);
        AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Dim)}]You go looking for a {Foes.All[i].Name}.[/color]");
        RefreshHeroUi();
    }

    private void ToggleHeroFight()
    {
        _hero.Fighting = !_hero.Fighting;
        AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Dim)}]{(_hero.Fighting ? "You return to the fight." : "You sit down to rest.")}[/color]");
        RefreshHeroUi();
    }

    /// <summary>
    /// A skill-bar press (button or 7 / 8 / 9): the core queues it and it replaces the idle script's next action on the
    /// next tick. Pressing the queued skill again cancels it. Refused presses say why in the log.
    /// </summary>
    private void PressHeroSkill(ActiveSkill skill)
    {
        if (_hero == null || ActiveSkills.Find(skill) is not { } def) return;
        string dim = UiTheme.Hex(UiTheme.Dim), sky = UiTheme.Hex(SkillColor);
        string previous = ActiveSkills.Find(_hero.Queued)?.Name;
        if (_hero.QueueSkill(skill))
        {
            if (_hero.Queued != skill)
                AddHeroLog($"[color=#{dim}]{def.Name} cancelled · Next: {_hero.NextAction}[/color]");
            else
            {
                string status = _hero.FoePresent ? "next action" : "waiting for foe";
                string message = previous == null ? $"[b]Queued: {def.Name}[/b] · {status}" : $"[b]{def.Name}[/b] replaces {previous}";
                AddHeroLog($"[color=#{sky}]{message}[/color]");
            }
        }
        else
        {
            string why = !_hero.Fighting ? "you are resting" : _hero.Down ? "you are down" : _hero.SteppedBack ? "recovering after stepping back"
                : $"ready in {WallTimer.Countdown(_hero.CooldownMs(skill))}";
            AddHeroLog($"[color=#{dim}]{def.Name} not ready · {why}[/color]");
        }
        RefreshHeroUi();
    }

    private void ToggleOfflineCombat()
    {
        _hero.OfflineCombat = !_hero.OfflineCombat;
        AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Text)}]Offline combat {(_hero.OfflineCombat ? "on · continue current plan" : "off · rest while away")}[/color]");
        RefreshHeroUi();
    }

    private static int CooldownSeconds(int ticks) => (ticks * GameCore.Hero.TickMs + 999) / 1000;

    // ---------------------------------------------------------------- ticking

    /// <summary>
    /// Called every frame from _Process: the hero catches up to the shared clock (whole ticks), then a periodic save.
    /// A long gap is handled as time away: the offline cap and the "While you were away" card.
    /// </summary>
    private void UpdateHero(double delta)
    {
        PlaceSkillOverlay();
        if (!_heroLive || _hero == null) return;
        if (ClockNow - _hero.ClockUnixMs >= LiveGapMs) CatchUpAway(ClockNow);
        else CatchUpHero();
        _heroSaveTimer += (float)delta;
        if (_heroSaveTimer >= HeroSaveEvery && !OS.GetCmdlineUserArgs().Contains("--hero"))
        {
            _heroSaveTimer = 0f;
            SaveHero(UnixMsNow());
        }
    }

    /// <summary>Checks: moves the shared clock on by <paramref name="ms"/> and catches the hero up. Returns ticks run.</summary>
    private int AdvanceHero(double ms)
    {
        SkipClock((long)ms);
        return CatchUpHero();
    }

    /// <summary>Runs every whole tick between the hero's clock and the shared clock. Returns ticks run.</summary>
    private int CatchUpHero()
    {
        bool wasOut = _hero.ExpeditionOut;
        int ticks = (int)_hero.CatchUp(ClockNow, OnHeroEvent);
        if (ticks > 0 || wasOut != _hero.ExpeditionOut) RefreshHeroUi();
        return ticks;
    }

    /// <summary>A live event: log line, plus the strip / toast for the ones the board cares about.</summary>
    private void OnHeroEvent(CombatEvent e)
    {
        string color = GearEventColor(e.Kind) ?? e.Kind switch
        {
            CombatEventKind.HeroHit or CombatEventKind.Blocked => UiTheme.Hex(GameHud.GainColor),
            CombatEventKind.SkillUsed => UiTheme.Hex(SkillColor),
            CombatEventKind.FoeHit or CombatEventKind.HeroDown => UiTheme.Hex(GameHud.RefuseColor),
            CombatEventKind.FoeSlain or CombatEventKind.LevelUp or CombatEventKind.Loot or CombatEventKind.Equipped or CombatEventKind.Gold
                or CombatEventKind.ExpeditionOut or CombatEventKind.ExpeditionBack => UiTheme.Hex(UiTheme.Gold),
            _ => UiTheme.Hex(UiTheme.Text),
        };
        string line = e.Describe();
        AddHeroLog(e.Kind == CombatEventKind.SkillUsed ? $"[color=#{color}][b]{line}[/b][/color]" : $"[color=#{color}]{line}[/color]");
        switch (e.Kind)
        {
            case CombatEventKind.Gold: _hud.Change("Gold", e.Amount); break;
            case CombatEventKind.ExpeditionBack:
                _lastExpeditionGold = e.Amount;
                _hud.Change("Gold", e.Amount);
                _hud.Toast("Expedition returned", $"+{e.Amount} Gold · {_hero.Style} and Vitality XP", true);
                break;
            case CombatEventKind.LevelUp: _hud.Toast($"{e.Skill} level {e.Amount}", "Hero", true); break;
            case CombatEventKind.Equipped: _hud.Toast($"Equipped {Items.Find(e.ItemId)?.Name}", Items.Find(e.ItemId)?.BonusText ?? "", true); break;
            default: OnGearEvent(e); break;
        }
    }

    private void AddHeroLog(string bbcode)
    {
        _heroLog.Insert(0, bbcode);
        if (_heroLog.Count > HeroLogLines) _heroLog.RemoveAt(_heroLog.Count - 1);
        if (_heroLogText != null) _heroLogText.Text = string.Join("\n", _heroLog);
    }

    // ---------------------------------------------------------------- view

    private void RefreshHeroUi()
    {
        if (_heroHeader == null || _hero == null) return;
        var h = _hero;
        _heroHeader.Text = $"Total level {h.Skills.TotalLevel()} · {h.Kills:N0} slain";
        for (int i = 0; i < SkillSet.All.Length; i++)
        {
            var s = SkillSet.All[i];
            int permille = XpTable.ProgressPermille(h.Skills.Xp(s));
            _skillLabels[i].Text = $"{SkillShort(s)} {h.Skills.Level(s)}";
            _skillLabels[i].TooltipText = $"{s} level {h.Skills.Level(s)} · {h.Skills.Xp(s):N0} xp · {permille / 10}% to the next level";
            _skillBars[i].Value = permille;
        }
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        RefreshGearUi(h);
        RefreshMasteryUi(h);
        _heroBonuses.Text =
            $"[color=#{gold}]Atk +{h.AttackBonus} · Str +{h.StrengthBonus} · Def +{h.DefenceBonus} · Hit {h.HitChance / 10}% · Max {h.MaxHit}[/color]";
        for (int i = 0; i < _styleButtons.Length; i++) _styleButtons[i].SetPressedNoSignal((int)h.Style == i);
        _foeButton.Text = $"{h.Foe.Name} (lv {h.Foe.Level}) ▸";
        _fightButton.Text = h.Fighting ? "Rest" : "Fight";
        _fightButton.TooltipText = h.Fighting ? "Stop fighting and heal faster" : "Go back to fighting";
        _heroHpLabel.Text = h.Down ? "Knocked down" : $"You {h.Hp}/{h.MaxHp} HP";
        _heroHpBar.Value = h.MaxHp == 0 ? 0 : h.Hp * 1000 / h.MaxHp;
        bool foeShown = h.FoePresent && h.Fighting;
        _foeHpLabel.Text = !h.Fighting ? "Resting" : foeShown ? $"{h.Foe.Name} {h.FoeHp}/{h.Foe.Hp}" : "Waiting for foe";
        _foeHpBar.Value = foeShown ? h.FoeHp * 1000 / h.Foe.Hp : 0;
        RefreshSkillBar(h);
        if (_heroLog.Count == 0) _heroLogText.Text = $"[color=#{dim}]The log fills as the hero fights.[/color]";
        RefreshKingdomUi();
    }

    private static string SkillShort(SkillId s) => s switch
    {
        SkillId.Attack => "Atk",
        SkillId.Strength => "Str",
        SkillId.Defence => "Def",
        _ => "Vit",
    };

    private void RefreshSkillBar(GameCore.Hero h)
    {
        foreach (var def in ActiveSkills.All)
        {
            int slot = ActiveSkills.Slot(def.Id);
            var b = _skillButtons[slot];
            long readyAt = h.ReadyAtUnixMs(def.Id);
            long cd = System.Math.Max(0, readyAt - ClockNow);
            bool available = h.CanQueue(def.Id);
            bool queued = available && h.Queued == def.Id;
            b.Text = cd > 0 ? $"{def.Name} · {WallTimer.Countdown(cd)}"
                : $"{slot + 7} · {(queued ? "▶ " : "")}{def.Name}";
            b.SetPressedNoSignal(queued);
            b.Disabled = !available;
            b.AddThemeColorOverride("font_disabled_color", cd > 0 ? UiTheme.Gold : UiTheme.Dim);
            string effect = def.Id switch
            {
                ActiveSkill.Guard when h.Gear.Has(GearPerk.GuardKeepsSwing) => $"Block blows for {ActiveSkills.GuardTicks * GameCore.Hero.TickMs / 1000.0:0.#}s and keep your swing",
                ActiveSkill.SecondWind => $"Recover up to {h.SecondWindHeal} HP (costs this swing)",
                _ => def.Effect,
            };
            b.TooltipText = $"{def.Name} [{slot + 7}] · {effect}. Cooldown {h.CooldownFor(def.Id) * GameCore.Hero.TickMs / 1000.0:0.#}s.\n" +
                            (cd > 0 ? $"Ready in {WallTimer.Countdown(cd)}\n{LocalDeadline(readyAt)}\n" : "") +
                            "Takes the next action once a foe is present. Press again to cancel.";
        }
        _nextActionLabel.Text = h.Down ? "Knocked down · skills unavailable"
            : !h.Fighting ? "Resting · resume fighting to use skills"
            : h.SteppedBack ? "Stepped back · returns at full HP"
            : h.Queued != ActiveSkill.None ? $"Queued: {h.NextAction} · {(h.FoePresent ? "next action" : "waiting for a foe")}"
            : $"Next: {h.NextAction}{(h.Guarding ? $" · Guard active {CooldownSeconds(h.GuardWait)}s" : "")}";
        _nextActionLabel.AddThemeColorOverride("font_color", h.Queued != ActiveSkill.None ? UiTheme.Gold : UiTheme.Text);
        _offlineToggle.SetPressedNoSignal(h.OfflineCombat);
        _offlineToggle.Text = h.OfflineCombat ? "Offline combat: On" : "Offline combat: Off";
        bool risk = h.OfflineCombat && h.Fighting;
        _offlineWarning.Text = !h.OfflineCombat ? "Rests · expeditions still return"
            : risk ? "Fights while away · knock-down risk" : "Already resting · no offline fights";
        _offlineWarning.AddThemeColorOverride("font_color", risk ? RiskColor : UiTheme.Text);
    }

    // ---------------------------------------------------------------- save / load / offline

    private string HeroFileOnDisk => ProjectSettings.GlobalizePath(_heroPath);

    /// <summary>Writes the hero with the given wall-clock time (temp file, then swap). False if the write failed.</summary>
    private bool SaveHero(long nowUnixMs)
    {
        if (_hero == null || _heroSaveBlocked) return false;
        PublishKingdom();
        string path = HeroFileOnDisk, tmp = $"{path}.{System.Guid.NewGuid():N}.tmp";
        try
        {
            System.IO.Directory.CreateDirectory(path.GetBaseDir());
            System.IO.File.WriteAllText(tmp, HeroSave.ToJson(_hero, nowUnixMs));
            System.IO.File.Move(tmp, path, overwrite: true);
            return true;
        }
        catch (System.Exception e) when (e is System.IO.IOException or System.UnauthorizedAccessException)
        {
            GD.PushWarning($"Could not save the hero to {path}: {e.Message}");
            return false;
        }
        finally
        {
            if (FileAccess.FileExists(tmp)) DirAccess.RemoveAbsolute(tmp);
        }
    }

    /// <summary>
    /// Reads the hero file and catches up the time since it was saved (capped). No file: a new hero. A damaged or newer
    /// file: keeps the current hero, warns, and leaves the file alone. Returns true when a saved hero was loaded.
    /// </summary>
    private bool LoadHero(long nowUnixMs)
    {
        string path = HeroFileOnDisk;
        if (!System.IO.File.Exists(path)) return false;
        GameCore.Hero loaded;
        long savedAtUnixMs;
        try { loaded = HeroSave.FromJson(System.IO.File.ReadAllText(path), out savedAtUnixMs); }
        catch (System.Exception e) when (e is System.FormatException or System.IO.IOException or System.UnauthorizedAccessException)
        {
            _heroSaveBlocked = true;
            GD.PushWarning($"Hero file not loaded ({path}): {e.Message}");
            _hud.Toast("Hero file not loaded", "Keeping the existing file. Hero saving is paused for this session.", false);
            return false;
        }
        _heroSaveBlocked = false;
        CloseHeroSummary();
        _hero = loaded;
        _heroLog.Clear();
        _heroLogText.Text = "";
        CatchUpAway(nowUnixMs, savedAtUnixMs);
        ResetKingdomFor(_hero); // catch-up used the kingdom saved in the file; from now on the board's own layout counts
        RefreshHeroUi();
        return true;
    }

    /// <summary>
    /// Time away on the shared clock (from the hero's own clock to <paramref name="nowUnixMs"/>): offline catch-up with
    /// the cap, the log line and, for a minute or more, the "While you were away" card. Used on load and for a long
    /// live gap.
    /// </summary>
    private void CatchUpAway(long nowUnixMs, long savedAtUnixMs = 0)
    {
        long realAwayMs = System.Math.Max(0, nowUnixMs - (savedAtUnixMs > 0 ? savedAtUnixMs : _hero.ClockUnixMs));
        _lastOffline = Offline.CatchUp(_hero, nowUnixMs);
        if (_lastOffline.Gold > 0) _hud.Change("Gold", (int)System.Math.Min(_lastOffline.Gold, int.MaxValue));
        if (!_lastOffline.Empty)
        {
            string result = _lastOffline.CombatSkipped ? "Rested offline" : $"Offline · {_lastOffline.Kills} slain";
            if (_lastOffline.Gold > 0) result += $" · +{_lastOffline.Gold} Gold";
            AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Gold)}]{result}[/color]");
        }
        if (realAwayMs >= HeroSummaryMinMs) ShowHeroSummary(_lastOffline, realAwayMs, nowUnixMs);
        RefreshHeroUi();
    }

    private void ShowHeroSummary(OfflineSummary s, long realAwayMs, long returnedAtUnixMs)
    {
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim);
        var text = new System.Text.StringBuilder($"[b]Real time away[/b]  [color=#{gold}]{OfflineSummary.Duration(realAwayMs)}[/color]");
        text.AppendLine().Append($"[color=#{dim}]Returned {ClockTime(returnedAtUnixMs, "yyyy-MM-dd HH:mm:ss")} local time[/color]");
        if (s.Capped)
            text.AppendLine().Append($"[b]{(_hero.Fighting && !s.CombatSkipped ? "Combat" : "Rest")} counted[/b]  {OfflineSummary.Duration(s.SimulatedMs)} [color=#{dim}]· offline limit[/color]");
        if (s.CombatSkipped) text.AppendLine().Append("[b]Offline combat was off. Your hero rested.[/b]");
        text.AppendLine().AppendLine();
        text.AppendLine($"[b]Foes slain[/b] {s.Kills:N0}   ·   [b]Knocked down[/b] {s.Deaths:N0}");
        text.AppendLine($"[color=#{gold}][b]Gold[/b] +{s.Gold:N0}[/color]");
        if (s.Expeditions > 0) text.AppendLine($"[b]Expeditions returned[/b] {s.Expeditions:N0}");
        text.AppendLine($"[color=#{dim}]Damage {s.DamageDealt:N0} dealt · {s.DamageTaken:N0} taken[/color]");
        if (s.XpGained.Values.Any(xp => xp > 0))
        {
            text.AppendLine().AppendLine($"[color=#{gold}][b]Skill progress[/b][/color]");
            foreach (var skill in SkillSet.All)
            {
                if (!s.XpGained.TryGetValue(skill, out long xp) || xp <= 0) continue;
                text.Append($"{skill}  +{xp:N0} XP");
                foreach (var (leveled, from, to) in s.Levels)
                    if (leveled == skill) text.Append($"  [color=#{gold}]· Level {from} → {to}[/color]");
                text.AppendLine();
            }
        }
        if (s.ItemsFound.Count > 0)
            text.AppendLine().Append($"[b]Gear found[/b]  {OfflineSummary.Grouped(s.ItemsFound).Replace(" ×", "\u00A0×")}");
        if (s.ItemsEquipped.Count > 0)
            text.AppendLine().Append($"[color=#{gold}][b]Equipped[/b][/color]  {OfflineSummary.Grouped(s.ItemsEquipped)}");
        if (!s.CombatSkipped && s.Kills == 0 && s.DamageDealt == 0 && s.DamageTaken == 0)
            text.Append("No combat recorded.");
        _heroSummaryText.Text = text.ToString();
        _heroSummaryCard.Visible = true;
    }

    private void CloseHeroSummary()
    {
        if (_heroSummaryCard != null) _heroSummaryCard.Visible = false;
    }

    /// <summary>Menu button and quitting: keep the hero (live runs only).</summary>
    private void SaveHeroOnLeave()
    {
        if (_heroLive && !OS.GetCmdlineUserArgs().Contains("--hero")) SaveHero(UnixMsNow());
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest)
        {
            SaveHeroOnLeave();
            SaveGuildOnLeave();
        }
    }

    // ---------------------------------------------------------------- batch check

    /// <summary>
    /// `-- --hero`: the Hero tab reads the core, real time turns into whole ticks, the log and the Gold store move, style /
    /// foe / rest buttons reach the core, the save round trip, offline catch-up (capped at one hour) matches the pure
    /// core tick for tick, a damaged file is refused, Esc closes the card and board shortcuts still work.
    /// Saves hero_tab.png and hero_offline.png. Needs a window.
    /// </summary>
    private async void BatchHero()
    {
        string dir = ExportDir();
        _heroPath = $"{dir}/hero_check_{System.Guid.NewGuid():N}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Hero check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/hero_{name}.png";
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
        void ScrollDown(Control control)
        {
            Vector2 at = control.GetGlobalRect().GetCenter();
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelDown, Position = at, Pressed = false });
        }
        T Find<T>(string name) where T : Node => (T)_hud.Root.FindChild(name, recursive: true, owned: false);
        // The overlay must clear the board (top face plus its earth side), the dock and both board cards.
        bool OverlayClear()
        {
            if (!_skillOverlay.Visible) return false;
            float h = TileSize * 0.5f;
            Vector2 n = Screen(TileCenter(0, 0) + new Vector3(-h, 0f, -h)), e = Screen(TileCenter(0, Cols - 1) + new Vector3(h, 0f, -h));
            Vector2 s = Screen(TileCenter(Rows - 1, Cols - 1) + new Vector3(h, 0f, h)), w = Screen(TileCenter(Rows - 1, 0) + new Vector3(-h, 0f, h));
            var side = new Vector2(0f, 28f);
            var board = new[] { n, e, e + side, s + side, w + side, w };
            var r = _skillOverlay.GetGlobalRect();
            var rect = new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) };
            return GetViewport().GetVisibleRect().Encloses(r) && Geometry2D.IntersectPolygons(rect, board).Count == 0
                && !r.Intersects(_hud.Dock.GetGlobalRect()) && !r.Intersects(_selectionPanel.Panel.GetGlobalRect())
                && !r.Intersects(_encounterPanel.Panel.GetGlobalRect());
        }
        Vector2 Screen(Vector3 point) => _camera.UnprojectPosition(point);
        bool DockClear()
        {
            float h = TileSize * 0.5f;
            var board = new[]
            {
                Screen(TileCenter(0, 0) + new Vector3(-h, 0f, -h)),
                Screen(TileCenter(0, Cols - 1) + new Vector3(h, 0f, -h)),
                Screen(TileCenter(Rows - 1, Cols - 1) + new Vector3(h, 0f, h)),
                Screen(TileCenter(Rows - 1, 0) + new Vector3(-h, 0f, h)),
            };
            var dock = _hud.Dock.GetGlobalRect();
            return dock.Size.X <= GameHud.DockWidth + 1 && Geometry2D.IntersectPolygons(new[]
            {
                dock.Position, new Vector2(dock.End.X, dock.Position.Y), dock.End, new Vector2(dock.Position.X, dock.End.Y),
            }, board).Count == 0;
        }

        // Fixed start: a known seed at the (manual) shared clock's now; AdvanceHero moves that clock by hand.
        _heroLive = false;
        long heroStart = ClockNow;
        _hero = new GameCore.Hero(2026, heroStart);
        ResetKingdomFor(_hero);
        _heroLog.Clear();
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        _hud.ShowTab(_heroPage);
        RefreshHeroUi();
        await Frames(10);

        // ---- the tab reads the core
        Check(_heroPage.Visible && _hud.CurrentPage == _heroPage, "the Hero tab opens");
        Check(_hud.IsStaffPage(_heroPage) == false, "the Hero tab is a player tab");
        Check(_skillLabels[0].Text == "Atk 1" && _skillLabels[3].Text == "Vit 1" && _skillLabels[0].TooltipText.StartsWith("Attack level 1"), "skills start at level 1");
        Check(_gearButtons[(int)EquipSlot.Head].Text.Contains("Wool Hood") && _gearButtons[(int)EquipSlot.Body].Text.Contains("Quilted Tunic"), "starting gear shows");
        string Widest() => string.Join(", ", _heroPage.GetChildren().OfType<Control>()
            .Append((Control)_hud.Root.FindChild("PlayerTabs", owned: false))
            .Select(c => $"{c.Name}={c.GetCombinedMinimumSize().X:0}"));
        Check(DockClear(), $"the Combat view clears the board (dock {_hud.Dock.GetGlobalRect()}: {Widest()})");
        Check(_styleButtons[0].ButtonPressed && _foeButton.Text.StartsWith("Hedge Thief") && _fightButton.Text == "Rest", "style, foe and fight buttons show the core state");

        // ---- real time → whole ticks (600 ms each); remainder carries over
        int ran = AdvanceHero(599);
        Check(ran == 0 && _hero.TickCount == 0, "599 ms is not a tick yet");
        ran = AdvanceHero(1);
        Check(ran == 1 && _hero.TickCount == 1, "600 ms makes one tick");
        int gold = _hud.Get("Gold");
        ran = AdvanceHero(120_000);
        Check(ran == 200 && _hero.TickCount == 201, $"two minutes make 200 ticks (got {ran})");
        Check(_heroLog.Count == HeroLogLines && _heroLogText.Text.Length > 0, "the combat log fills");
        Check(_hero.Kills > 0 && _hud.Get("Gold") >= gold + (int)_hero.Gold - 2, $"kills pay into the Gold store ({_hero.Gold} gold)");
        Check(_heroHeader.Text.Contains($"{_hero.Kills} slain"), "the header shows kills");

        // Same seed in the pure core, no Godot: identical after the same ticks.
        var pure = new GameCore.Hero(2026, heroStart);
        pure.SetKingdom(ReadKingdom()); // the board only publishes a snapshot: the pure core given the same one agrees
        pure.Run(201, null);
        Check(HeroSave.ToJson(pure, 0) == HeroSave.ToJson(_hero, 0), "the board's hero matches the pure core tick for tick");

        // ---- buttons reach the core
        Click(_styleButtons[(int)Style.Strength]);
        await Frames(2);
        Check(_hero.Style == Style.Strength && _styleButtons[1].ButtonPressed, "Strength style button");
        long strXp = _hero.Skills.Xp(SkillId.Strength);
        AdvanceHero(60_000);
        Check(_hero.Skills.Xp(SkillId.Strength) > strXp, "Strength style trains Strength");
        Click(_foeButton);
        await Frames(2);
        Check(_hero.FoeId == "grey_wolf" && _foeButton.Text.StartsWith("Grey Wolf"), "the foe button picks the next foe");
        CycleHeroFoe(-1);
        Click(_fightButton);
        await Frames(2);
        Check(!_hero.Fighting && _fightButton.Text == "Fight", "Rest stops the fight");
        long kills = _hero.Kills;
        AdvanceHero(90_000);
        Check(_hero.Kills == kills && _hero.Hp == _hero.MaxHp, "resting heals and kills nothing");
        Click(_fightButton);
        await Frames(2);
        Check(_hero.Fighting, "Fight resumes");
        AdvanceHero(30_000);

        // ---- active skill bar: a press queues in the core and replaces the script's next action on the next tick
        await Frames(2);
        Check(_skillOverlay.Visible && _skillButtons.All(b => !b.Disabled && b.IsVisibleInTree())
            && _skillButtons.Select(b => b.Text).SequenceEqual(new[] { "7 · Quick Strike", "8 · Guard", "9 · Second Wind" }),
            "the combat overlay shows three ready slots");
        Check(_skillButtons.All(b => b.GetCombinedMinimumSize().X <= b.Size.X + 0.5f) && _offlineToggle.GetCombinedMinimumSize().X <= _offlineToggle.Size.X + 0.5f,
            "slot and switch labels fit without clipping");
        Check(OverlayClear(), $"the overlay clears the board, dock and cards in daylight ({_skillOverlay.GetGlobalRect()})");
        Check(_nextActionLabel.Text == "Next: Swing", "the script's swing is the next action");
        Rect2 readyOverlay = _skillOverlay.GetGlobalRect();
        while (!_hero.FoePresent) AdvanceHero(GameCore.Hero.TickMs);
        var skillTwin = HeroSave.FromJson(HeroSave.ToJson(_hero, 0), out _);
        Click(_skillButtons[1]);
        await Frames(2);
        Check(_hero.Queued == ActiveSkill.Guard && _skillButtons[1].ButtonPressed && _skillButtons[1].Text == "8 · ▶ Guard"
              && _nextActionLabel.Text == "Queued: Guard · next action" && _heroLog[0].Contains("Queued: Guard"), "clicking Guard queues it and the log says so");
        KeyPress(Key.Key9);
        await Frames(2);
        Check(_hero.Queued == ActiveSkill.SecondWind && _skillButtons[2].ButtonPressed && !_skillButtons[1].ButtonPressed
              && _heroLog[0].Contains("replaces Guard"), "pressing a different slot replaces the queue");
        Click(_skillButtons[1]);
        await Frames(2);
        Click(_skillButtons[1]);
        await Frames(2);
        Check(_hero.Queued == ActiveSkill.None && _heroLog[0].Contains("cancelled"), "clicking it again cancels");
        Click(_skillButtons[1]);
        await Frames(2);
        skillTwin.QueueSkill(ActiveSkill.Guard);
        var skillEvents = new List<CombatEvent>();
        skillTwin.Run(AdvanceHero(GameCore.Hero.TickMs), skillEvents.Add);
        Check(skillEvents.Count > 0 && skillEvents[0].Kind == CombatEventKind.SkillUsed && _heroLog.Any(l => l.Contains("▶ Guard")),
            "Guard fires on the next tick and the log shows it");
        Check(_hero.Guarding && _skillButtons[1].Disabled && _skillButtons[1].Text == "Guard · 12s"
              && _nextActionLabel.Text.Contains("Guard active 3s"),
            "Guard is up and its slot shows the cooldown");
        int routedSkill = _keysRouted;
        KeyPress(Key.Key7);
        await Frames(1);
        Check(_keysRouted == routedSkill + 1 && _hero.Queued == ActiveSkill.QuickStrike, "7 queues Quick Strike");
        skillTwin.QueueSkill(ActiveSkill.QuickStrike);
        skillEvents.Clear();
        skillTwin.Run(AdvanceHero(GameCore.Hero.TickMs), skillEvents.Add);
        Check(skillEvents.Count >= 2 && skillEvents[0].Action == ActiveSkill.QuickStrike
              && skillEvents[1].Kind is CombatEventKind.HeroHit or CombatEventKind.HeroMiss, "Quick Strike swings at once");
        KeyPress(Key.Key8);
        await Frames(1);
        Check(_hero.Queued == ActiveSkill.None && _heroLog[0].Contains("not ready"), "8 during the Guard cooldown is refused with a reason");
        while (!_hero.FoePresent) skillTwin.Run(AdvanceHero(GameCore.Hero.TickMs), null);
        KeyPress(Key.Key9);
        await Frames(1);
        Check(_hero.Queued == ActiveSkill.SecondWind, "9 queues Second Wind");
        skillTwin.QueueSkill(ActiveSkill.SecondWind);
        skillTwin.Run(AdvanceHero(GameCore.Hero.TickMs), null);
        Check(HeroSave.ToJson(skillTwin, 0) == HeroSave.ToJson(_hero, 0), "the board's skill presses match the pure core tick for tick");
        Check(_heroLogText.Text.Contains("▶ Second Wind"), "Second Wind shows in the log");
        await Frames(2);
        Check(_skillOverlay.GetGlobalRect().IsEqualApprox(readyOverlay) && OverlayClear(), "queued skills and cooldowns keep the overlay footprint");
        await Shot("active_cooldowns");
        AdvanceHero(30_000);
        Check(_skillButtons.All(b => !b.Disabled) && _nextActionLabel.Text.StartsWith("Next: Swing"), "every slot is ready again after its cooldown");
        Click(_fightButton);
        await Frames(2);
        Check(_skillButtons.All(b => b.Disabled) && _nextActionLabel.Text.StartsWith("Resting")
              && _offlineWarning.Text.StartsWith("Already resting"), "resting disables the bar and clarifies the offline plan");
        Click(_fightButton);
        await Frames(2);

        // ---- Offline combat switch: on by default, with a visible risk line
        Check(_hero.OfflineCombat && _offlineToggle.ButtonPressed && _offlineToggle.Text.EndsWith("On") && _offlineWarning.Text.Contains("knock-down risk"),
            "Offline combat starts on and warns about the risk");
        Click(_offlineToggle);
        await Frames(2);
        Check(!_hero.OfflineCombat && !_offlineToggle.ButtonPressed && _offlineWarning.Text.Contains("expeditions still return")
              && _heroLog[0].Contains("Offline combat off") && _skillOverlay.GetGlobalRect().IsEqualApprox(readyOverlay) && OverlayClear(),
            "clicking turns it off");
        Click(_offlineToggle);
        await Frames(2);
        Check(_hero.OfflineCombat, "and back on");
        Check(_offlineWarning.GetCombinedMinimumSize().X <= _offlineWarning.Size.X + 0.5f, "the risk line is not clipped");
        KeyPress(Key.Key8);
        await Frames(1);
        await Frames(3);
        await Shot("tab");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(4);
        Check(DockClear(), "Combat clears the board at night");
        Check(OverlayClear(), "the skill overlay clears the board and cards at night");
        await Shot("tab_night");
        KeyPress(Key.F1);
        await Frames(2);
        Check(_hud.HelpOpen && !_skillOverlay.Visible && _hud.HelpText.Contains("Quick Strike"), "Keys lists the skill bindings and hides the overlay");
        KeyPress(Key.Escape);
        await Frames(2);
        Check(_skillOverlay.Visible, "closing Keys restores the overlay");
        Click(Find<Button>("HeroSkillsView"));
        await Frames(3);
        Check(Find<Control>("HeroSkills").Visible && !Find<Control>("HeroCombat").Visible, "Skills & gear opens");
        Check(!_skillOverlay.Visible, "the skill overlay belongs to the Combat view");
        Check(DockClear(), "Skills & gear clears the board at night");
        await Shot("skills_night");
        Click(Find<Button>("HeroCombatView"));
        await Frames(3);
        Check(Find<Control>("HeroCombat").Visible && _skillOverlay.Visible, "Combat reopens with its overlay");
        _hud.ToggleDock();
        await Frames(2);
        Check(!_skillOverlay.Visible, "hiding the dock (H) hides the overlay");
        _hud.ToggleDock();
        await Frames(2);
        float cameraSize = _camera.Size;
        ScrollDown(_heroLogText);
        await Frames(2);
        Check(_heroLogText.GetVScrollBar().Value > 0 && _camera.Size == cameraSize, "the combat log scrolls without zooming the camera");
        _heroLogText.ScrollToLine(0);
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (row, col) == (r, c),
                $"free tile {TileName(row, col)} is reachable with Combat open");


        // ---- kingdom snapshot: the default board's buildings, published to the core
        var board = ReadKingdom();
        Check(_hero.Kingdom.SameEffect(board), "the hero holds the board's snapshot");
        Check(board.XpBonusPercent == 15 && board.AttackBonus == 4 && board.StrengthBonus == 4 && board.DefenceBonus == 5
              && board.MaxHpBonus == 6 && board.OfflineCapBonusMs == 45L * 60 * 1000 && board.ExpeditionsOpen && board.ExpeditionTicksSaved == 30,
            $"default board: Academy + Chapel, Archery Range, Barracks, Watchtower + Gate, Infirmary, Granary + Cottage, Stables ({board.EffectText()})");
        Check(_hero.MaxHp == GameCore.Hero.BaseHp + GameCore.Hero.HpPerVitality * _hero.Skills.Level(SkillId.Vitality) + 6, "the Infirmary raises max hp");
        Click(Find<Button>("HeroKingdomView"));
        await Frames(3);
        Check(_kingdomView.Visible && !Find<Control>("HeroCombat").Visible, "the Kingdom view opens");
        Check(_kingdomTotal.Text.Contains("+15%") && _kingdomTotal.Text.Contains("1h 45m")
            && _kingdomSources.Text.Contains("Academy") && _kingdomSources.Text.Contains("Stables"),
            "the Kingdom view lists the total and each building");
        Check(DockClear(), "the Kingdom view clears the board at night");
        await Shot("kingdom_night");
        cameraSize = _camera.Size;
        ScrollDown(_kingdomSources);
        await Frames(2);
        Check(_kingdomSources.GetVScrollBar().Value > 0 && _camera.Size == cameraSize, "the building list scrolls without zooming the camera");
        _kingdomSources.ScrollToLine(0);
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(4);
        Check(DockClear(), "the Kingdom view clears the board in daylight");
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (row, col) == (r, c),
                $"free tile {TileName(row, col)} is reachable with Kingdom open");
        await Shot("kingdom_day");

        // The board's wear reaches the hero only through a new snapshot; skills and gear stay as they are.
        var expectedWear = HeroSave.FromJson(HeroSave.ToJson(_hero, 0), out _);
        _selected = _placed.FindIndex(p => p.Node.Name == "Keep");
        _unitSelected = false;
        CycleWearAll();
        Check(SaveHero(0), "saving publishes the changed layout immediately");
        var wornSnapshot = ReadKingdom();
        expectedWear.SetKingdom(wornSnapshot);
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(expectedWear, 0)
            && System.IO.File.ReadAllText(HeroFileOnDisk) == HeroSave.ToJson(expectedWear, 0), "the saved hero only reflects the core applying the worn snapshot");
        Check(_hero.Kingdom.XpBonusPercent == 7 && _hero.Kingdom.DefenceBonus == 2 && _hero.Kingdom.ExpeditionsOpen,
            $"worn buildings give half ({_hero.Kingdom.EffectText()})");
        Check(_kingdomTotal.Text.Contains("1h 22m 30s"), "the worn offline limit shows the remaining seconds");
        Check(_heroLog[0].Contains("Kingdom:"), "a kingdom change is logged");
        CycleWearAll();
        PublishKingdom();
        expectedWear.SetKingdom(ReadKingdom());
        Check(_hero.Kingdom.IsEmpty && !_hero.Kingdom.ExpeditionsOpen, "damaged buildings give nothing");
        await Frames(2);
        Check(_expeditionButton.Disabled && _kingdomTotal.Text.Contains("No kingdom bonuses") && _kingdomSources.Text.Contains("damaged"),
            "the Kingdom view shows the loss and closes expeditions");
        Check(!SendExpedition() && !_hero.ExpeditionOut, "no expedition without a working Barracks or Gate");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(expectedWear, 0), "the damaged layout only changes state through the core snapshot");
        await Shot("kingdom_damaged");
        CycleWearAll();
        PublishKingdom();
        expectedWear.SetKingdom(board);
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(expectedWear, 0), "the repaired layout only changes state through the core snapshot");

        // ---- the active interaction: an expedition from the Barracks card, rewarded through the core
        _selected = _placed.FindIndex(p => p.Node.Name == "Barracks");
        RefreshStoresUi();
        await Frames(2);
        Check(_panelActions[0].Visible && !_panelActions[0].Disabled && _panelActions[0].Text.StartsWith("Expedition"), "the Barracks card offers an Expedition");
        var twin = HeroSave.FromJson(HeroSave.ToJson(_hero, 0), out _);
        KeyPress(Key.Key5);
        await Frames(2);
        Check(_hero.ExpeditionOut && _hero.ExpeditionWait == 70 && _heroLog[0].Contains("sets out"), "5 on the Barracks sends a 42 s expedition (Stables)");
        RefreshStoresUi();
        Check(_panelActions[0].Disabled && _panelActions[0].TooltipText.Contains(_expeditionLabel.Text), "the Selected card and Kingdom view agree on the trip deadline");
        Check(_expeditionButton.Disabled && _expeditionLabel.Text == $"42s left · {ClockTime(ClockNow + 42_000)}"
              && _hero.ExpeditionTrip == WallTimer.Start(ClockNow, 42_000) && _expeditionLabel.TooltipText.Contains("local time"),
            "the Kingdom view shows the trip and its real return time");
        Check(twin.StartExpedition(), "the pure core accepts the same request");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(twin, 0), "sending only starts the expedition in the core");
        var tripEvents = new List<CombatEvent>();
        int firstHalf = AdvanceHero(35L * GameCore.Hero.TickMs);
        twin.Run(firstHalf, tripEvents.Add);
        RefreshStoresUi();
        Check(_expeditionLabel.Text == $"21s left · {ClockTime(_hero.ExpeditionTrip.EndUnixMs)}" && _expeditionBar.Value == 500
              && _panelActions[0].TooltipText.Contains(_expeditionLabel.Text), "the countdown and bar follow the core halfway");
        await Shot("kingdom_expedition");
        int goldBeforeReturn = _hud.Get("Gold");
        tripEvents.Clear();
        twin.Run(AdvanceHero(35L * GameCore.Hero.TickMs), tripEvents.Add);
        Check(!_hero.ExpeditionOut && _hero.Expeditions == 1, "the expedition comes back after 70 ticks");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(twin, 0), "the board's expedition matches the pure core tick for tick");
        int tripGold = tripEvents.FirstOrDefault(e => e.Kind == CombatEventKind.ExpeditionBack).Amount;
        Check(tripGold > 0 && _hud.Get("Gold") - goldBeforeReturn == tripEvents.Where(e => e.Kind is CombatEventKind.Gold or CombatEventKind.ExpeditionBack).Sum(e => e.Amount)
            && _expeditionLabel.Text == $"Returned · +{tripGold} Gold" && !_expeditionButton.Disabled, "the strip receives the core reward and Kingdom shows it");
        await Shot("kingdom_returned");
        SkipClock(250);
        Click(_expeditionButton);
        await Frames(2);
        Check(_hero.ExpeditionTrip.StartUnixMs == ClockNow && _hero.ClockUnixMs == ClockNow - 250,
            "the Kingdom button starts the next trip on the shared frame timestamp between combat ticks");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(4);
        Check(DockClear() && _expeditionLabel.GetThemeFont("font").GetStringSize(_expeditionLabel.Text,
            fontSize: _expeditionLabel.GetThemeFontSize("font_size")).X <= _expeditionLabel.Size.X,
            "the active deadline fits in the Kingdom dock at night");
        await Shot("kingdom_expedition_night");
        Click(Find<Button>("HeroCombatView"));
        await Frames(2);

        // ---- save, then come back two hours later on the shared clock: the capped part is counted, like the pure core
        long twoHours = 2L * 60 * 60 * 1000;
        Check(SaveHero(ClockNow), "save the hero");
        string savedJson = System.IO.File.ReadAllText(HeroFileOnDisk);
        Check(savedJson.Contains($"\"clockUnixMs\": {_hero.ClockUnixMs}") && savedJson.Contains("\"expeditionDueUnixMs\""), "hero.json keeps the hero's clock and absolute timers");
        var expected = HeroSave.FromJson(savedJson, out _);
        SkipClock(twoHours);
        long now = ClockNow;
        var expectedSummary = Offline.CatchUp(expected, now);
        Check(LoadHero(now), "load the hero");
        Check(_lastOffline.Capped && _lastOffline.Ticks == expected.OfflineCapMs / GameCore.Hero.TickMs
              && expected.OfflineCapMs == Offline.DefaultCapMs + 45L * 60 * 1000,
            $"two hours away count 1h 45m with the Granary and Cottage ({_lastOffline.Ticks} ticks)");
        Check(_lastOffline.Expeditions == 1 && _heroSummaryText.Text.Contains("Expeditions returned"), "the expedition out at save time returns offline");
        Check(_lastOffline.AwayMs == twoHours + 250 && _hero.ClockUnixMs == now - 250
              && _heroSummaryText.GetParsedText().Contains("Real time away  2h 00m")
              && _heroSummaryText.GetParsedText().Contains("Combat counted  1h 45m"),
            "the recap separates time away since saving from the counted combat window and carries the partial tick");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(expected, 0), "offline catch-up on the board matches the pure core");
        Check(_lastOffline.Lines().SequenceEqual(expectedSummary.Lines()), "the summary numbers and drops match");
        Check(HeroSummaryOpen && _heroSummaryText.Text.Contains("offline limit") && _heroSummaryText.Text.Contains("Foes slain"), "the away card shows what happened");
        await Frames(4);
        var summaryRect = _heroSummaryCard.GetGlobalRect();
        Check(GetViewport().GetVisibleRect().Encloses(summaryRect)
            && !summaryRect.Intersects(_hud.Dock.GetGlobalRect())
            && !summaryRect.Intersects(_selectionPanel.Panel.GetGlobalRect())
            && !summaryRect.Intersects(_encounterPanel.Panel.GetGlobalRect()), "the summary clears the dock and board cards");
        await Shot("offline_night");
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(4);
        await Shot("offline");
        KeyPress(Key.Escape);
        await Frames(2);
        Check(!HeroSummaryOpen, "Esc closes the away card");

        // Offline combat off: the same away time is spent resting; the card says so.
        Click(_offlineToggle);
        await Frames(2);
        Check(SaveHero(ClockNow), "save with Offline combat off");
        var restingTwin = HeroSave.FromJson(System.IO.File.ReadAllText(HeroFileOnDisk), out _);
        SkipClock(10L * 60 * 1000);
        now = ClockNow;
        var restingSummary = Offline.CatchUp(restingTwin, now);
        Check(LoadHero(now) && !_hero.OfflineCombat && !_offlineToggle.ButtonPressed, "the switch survives the save");
        Check(_lastOffline.CombatSkipped && _lastOffline.Kills == 0 && _lastOffline.DamageTaken == 0 && _hero.Fighting,
            "with Offline combat off the hero rested while away and is back in the fight");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(restingTwin, 0) && _lastOffline.Lines().SequenceEqual(restingSummary.Lines()),
            "resting offline on the board matches the pure core");
        Check(HeroSummaryOpen && _heroSummaryText.Text.Contains("Offline combat was off")
            && _heroLog[0].Contains("Rested offline"), "the away card and log say the hero rested");
        await Frames(4);
        Check(!_skillOverlay.Visible, "the overlay hides during the away summary");
        await Shot("offline_resting");
        KeyPress(Key.Escape);
        await Frames(2);
        _hero.OfflineCombat = true;

        // A short absence: catch-up runs, but no card.
        Check(SaveHero(ClockNow), "save before a short absence");
        SkipClock(20_001);
        now = ClockNow;
        Check(LoadHero(now), "save and load with a partial tick");
        Check(!HeroSummaryOpen && !_lastOffline.Capped && _lastOffline.Ticks == 20_001 / GameCore.Hero.TickMs, "20 s away catches up quietly");
        // A live gap of 10 s or more is time away too (window frozen, PC asleep, staff skip), with the same cap.
        _heroLive = true;
        SkipClock(90_000);
        await Frames(2);
        _heroLive = false;
        Check(_lastOffline.AwayMs >= 90_000 && _hero.ClockUnixMs > ClockNow - GameCore.Hero.TickMs && HeroSummaryOpen,
            "a long live gap runs as time away and opens the card");
        KeyPress(Key.Escape);
        await Frames(2);
        // A clock set back counts as nothing and keeps the timers' time left.
        now = ClockNow;
        Check(SaveHero(now), "save before the clock goes back");
        _serverTime.SetManual(now - 60_000);
        Check(LoadHero(ClockNow) && _lastOffline.Empty && _hero.ClockUnixMs == ClockNow, "a save from the future catches up nothing");
        _serverTime.SetManual(now);
        _hero.CatchUp(now, null);
        now = ClockNow;

        // ---- refusals keep the current hero
        string before = HeroSave.ToJson(_hero, 0);
        System.IO.File.WriteAllText(HeroFileOnDisk, "{ damaged");
        Check(!LoadHero(now) && HeroSave.ToJson(_hero, 0) == before, "a damaged file is refused and the hero stays");
        Check(!SaveHero(now) && System.IO.File.ReadAllText(HeroFileOnDisk) == "{ damaged", "autosave preserves the refused hero file");
        System.IO.File.WriteAllText(HeroFileOnDisk, savedJson.Replace($"\"version\": {HeroSave.Version}", "\"version\": 9"));
        Check(!LoadHero(now) && HeroSave.ToJson(_hero, 0) == before, "a newer file is refused");
        System.IO.File.Delete(HeroFileOnDisk);
        Check(!LoadHero(now), "no file: nothing to load");

        // ---- the board still answers its keys with the Hero tab open
        foreach (var key in new[] { Key.Tab, Key.Q, Key.E, Key.Home, Key.H, Key.H, Key.F2, Key.F2, Key.W, Key.N, Key.Key7 })
        {
            int routed = _keysRouted;
            KeyPress(key);
            await Frames(1);
            Check(_keysRouted == routed + 1, $"shortcut {key} reaches the board with the Hero tab open");
        }
        Click(Find<Button>("StaffTab"));
        await Frames(2);
        Check(_hud.StaffBarVisible, "the staff tools open from Hero");
        Click(Find<Button>("StaffBack"));
        await Frames(2);
        Check(_heroPage.Visible && !_hud.StaffBarVisible, "leaving staff tools returns to the Hero tab");
        _hud.ShowTab(_storesPage);
        await Frames(1);
        Check(_storesPage.Visible && !_heroPage.Visible, "other tabs still open");

        GD.Print(passed ? "Hero check passed" : "Hero check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
