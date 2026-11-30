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
///   Live ticks    one core tick per <see cref="GameCore.Hero.TickMs"/> of real time (_Process). Gold from kills goes
///                 to the Gold store on the strip; level-ups and new gear show a toast.
///   Saving        user://hero.json (own file, separate from the F5 board save), written every 15 s, on Menu and on
///                 quit, with the wall-clock time. The core never reads the clock: this file passes the time in.
///   Offline       on open, the time since the last save (capped at 1 hour plus the kingdom's bonus) runs through
///                 <see cref="Offline.Run"/> — the same Tick as live play, with the kingdom saved in the file — and the
///                 "While you were away" card lists what happened.
///   Kingdom       the third view (MainKingdom): bonuses the board publishes to the core, and the expedition.
/// Batch runs (other than `-- --hero`) leave the hero still and never touch hero.json. `-- --hero` checks all of it.
/// </summary>
public partial class Main
{
    private const string DefaultHeroPath = "user://hero.json";
    private const float HeroSaveEvery = 15f;
    /// <summary>Time away shorter than this opens no summary card (the catch-up still runs).</summary>
    private const long HeroSummaryMinMs = 60_000;
    private const int HeroLogLines = 6;

    private string _heroPath = DefaultHeroPath;
    private GameCore.Hero _hero;
    private bool _heroLive;            // ticks in real time and saves to disk (off in batch runs except --hero)
    private bool _heroSaveBlocked;
    private double _heroAccumMs;
    private float _heroSaveTimer;
    private readonly List<string> _heroLog = new();   // newest first, BBCode lines
    private OfflineSummary _lastOffline;

    private VBoxContainer _heroPage;
    private Label _heroHeader;
    private readonly Label[] _skillLabels = new Label[4];
    private readonly ProgressBar[] _skillBars = new ProgressBar[4];
    private readonly Label[] _gearLabels = new Label[4];
    private RichTextLabel _heroBonuses, _heroLogText;
    private readonly Button[] _styleButtons = new Button[3];
    private Button _foeButton, _fightButton;
    private ProgressBar _heroHpBar, _foeHpBar;
    private Label _heroHpLabel, _foeHpLabel;
    private PanelContainer _heroSummaryCard;
    private RichTextLabel _heroSummaryText;

    private bool HeroSummaryOpen => _heroSummaryCard?.Visible == true;

    private static long UnixMsNow() => (long)(Time.GetUnixTimeFromSystem() * 1000.0);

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
        _hero = new GameCore.Hero(HeroSeed());

        var page = _heroPage = _hud.AddTab("Hero");
        page.Name = "HeroPage";
        var views = GameHud.Row(page);
        var combat = new VBoxContainer { Name = "HeroCombat" };
        var skills = new VBoxContainer { Name = "HeroSkills", Visible = false };
        var kingdom = BuildKingdomView();
        var all = new[] { combat, skills, kingdom };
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
            return button;
        }
        ViewButton("Combat", combat).Name = "HeroCombatView";
        ViewButton("Skills & gear", skills).Name = "HeroSkillsView";
        ViewButton("Kingdom", kingdom).Name = "HeroKingdomView";
        foreach (var view in all)
        {
            view.AddThemeConstantOverride("separation", 3);
            page.AddChild(view);
        }

        _heroHeader = UiTheme.Caption("", UiTheme.Small);
        _heroHeader.Name = "HeroHeader";
        _heroHeader.ClipText = true;
        _heroHeader.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        skills.AddChild(_heroHeader);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 2);
        skills.AddChild(grid);
        for (int i = 0; i < SkillSet.All.Length; i++)
        {
            var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cell.AddThemeConstantOverride("separation", 1);
            grid.AddChild(cell);
            _skillLabels[i] = UiTheme.Caption("", UiTheme.Small);
            _skillLabels[i].AddThemeColorOverride("font_color", UiTheme.Text);
            _skillLabels[i].ClipText = true; // long xp numbers never widen the dock
            _skillLabels[i].TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            cell.AddChild(_skillLabels[i]);
            _skillBars[i] = Bar(UiTheme.Gold, 5f);
            cell.AddChild(_skillBars[i]);
        }

        var gear = new GridContainer { Columns = 2 };
        gear.AddThemeConstantOverride("h_separation", 8);
        gear.AddThemeConstantOverride("v_separation", 0);
        skills.AddChild(gear);
        foreach (var slot in System.Enum.GetValues<EquipSlot>())
        {
            var label = UiTheme.Caption();
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            label.ClipText = true;
            label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            label.MouseFilter = Control.MouseFilterEnum.Pass;
            _gearLabels[(int)slot] = label;
            gear.AddChild(label);
        }
        _heroBonuses = HeroText("HeroBonuses", 20f);
        _heroBonuses.MouseFilter = Control.MouseFilterEnum.Pass;
        _heroBonuses.TooltipText = "Combat totals include gear and active Kingdom modifiers.";
        skills.AddChild(_heroBonuses);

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

    // ---------------------------------------------------------------- ticking

    /// <summary>Called every frame from _Process: real time → whole core ticks, then a periodic save.</summary>
    private void UpdateHero(double delta)
    {
        if (!_heroLive || _hero == null) return;
        AdvanceHero(delta * 1000.0);
        _heroSaveTimer += (float)delta;
        if (_heroSaveTimer >= HeroSaveEvery && !OS.GetCmdlineUserArgs().Contains("--hero"))
        {
            _heroSaveTimer = 0f;
            SaveHero(UnixMsNow());
        }
    }

    /// <summary>Adds <paramref name="ms"/> of real time and runs every whole tick it completes. Returns ticks run.</summary>
    private int AdvanceHero(double ms)
    {
        _heroAccumMs += ms;
        int ticks = 0;
        while (_heroAccumMs >= GameCore.Hero.TickMs)
        {
            _heroAccumMs -= GameCore.Hero.TickMs;
            _hero.Tick(OnHeroEvent);
            ticks++;
        }
        if (ticks > 0) RefreshHeroUi();
        return ticks;
    }

    /// <summary>A live event: log line, plus the strip / toast for the ones the board cares about.</summary>
    private void OnHeroEvent(CombatEvent e)
    {
        string color = e.Kind switch
        {
            CombatEventKind.HeroHit => UiTheme.Hex(GameHud.GainColor),
            CombatEventKind.FoeHit or CombatEventKind.HeroDown => UiTheme.Hex(GameHud.RefuseColor),
            CombatEventKind.FoeSlain or CombatEventKind.LevelUp or CombatEventKind.Loot or CombatEventKind.Equipped or CombatEventKind.Gold
                or CombatEventKind.ExpeditionOut or CombatEventKind.ExpeditionBack => UiTheme.Hex(UiTheme.Gold),
            _ => UiTheme.Hex(UiTheme.Text),
        };
        AddHeroLog($"[color=#{color}]{e.Describe()}[/color]");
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
            _skillLabels[i].Text = $"{s} {h.Skills.Level(s)}  ·  {h.Skills.Xp(s):N0} xp";
            _skillBars[i].Value = XpTable.ProgressPermille(h.Skills.Xp(s));
        }
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        for (int i = 0; i < _gearLabels.Length; i++)
        {
            var slot = (EquipSlot)i;
            _gearLabels[i].Text = $"{slot} · {h.Gear[slot]?.Name ?? "—"}";
            _gearLabels[i].TooltipText = _gearLabels[i].Text;
        }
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
        if (_heroLog.Count == 0) _heroLogText.Text = $"[color=#{dim}]The log fills as the hero fights.[/color]";
        RefreshKingdomUi();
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
        long savedAt;
        try { loaded = HeroSave.FromJson(System.IO.File.ReadAllText(path), out savedAt); }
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
        _heroAccumMs = 0;
        _heroLog.Clear();
        _heroLogText.Text = "";
        _lastOffline = Offline.Run(_hero, nowUnixMs - savedAt);
        if (_lastOffline.Gold > 0) _hud.Change("Gold", (int)System.Math.Min(_lastOffline.Gold, int.MaxValue));
        if (!_lastOffline.Empty)
            AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Gold)}]Back after {OfflineSummary.Duration(_lastOffline.AwayMs)}: " +
                       $"{_lastOffline.Kills} slain, +{_lastOffline.Gold} gold.[/color]");
        if (_lastOffline.AwayMs >= HeroSummaryMinMs) ShowHeroSummary(_lastOffline);
        ResetKingdomFor(_hero); // catch-up used the kingdom saved in the file; from now on the board's own layout counts
        RefreshHeroUi();
        return true;
    }

    private void ShowHeroSummary(OfflineSummary s)
    {
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim);
        var text = new System.Text.StringBuilder($"[color=#{dim}]Away {OfflineSummary.Duration(s.AwayMs)}[/color]");
        if (s.Capped) text.Append($"  [color=#{dim}]· Counted {OfflineSummary.Duration(s.SimulatedMs)} (offline cap)[/color]");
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
        if (s.Kills == 0 && s.DamageDealt == 0 && s.DamageTaken == 0)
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
        if (what == NotificationWMCloseRequest) SaveHeroOnLeave();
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

        // Fixed start: a known seed, no real-time ticking during the check (AdvanceHero is driven by hand).
        _heroLive = false;
        _hero = new GameCore.Hero(2026);
        ResetKingdomFor(_hero);
        _heroLog.Clear();
        _heroAccumMs = 0;
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        _hud.ShowTab(_heroPage);
        RefreshHeroUi();
        await Frames(10);

        // ---- the tab reads the core
        Check(_heroPage.Visible && _hud.CurrentPage == _heroPage, "the Hero tab opens");
        Check(_hud.IsStaffPage(_heroPage) == false, "the Hero tab is a player tab");
        Check(_skillLabels[0].Text.StartsWith("Attack 1") && _skillLabels[3].Text.StartsWith("Vitality 1"), "skills start at level 1");
        Check(_gearLabels[(int)EquipSlot.Head].Text.Contains("Wool Hood") && _gearLabels[(int)EquipSlot.Body].Text.Contains("Quilted Tunic"), "starting gear shows");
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
        var pure = new GameCore.Hero(2026);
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
        await Frames(3);
        await Shot("tab");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(4);
        Check(DockClear(), "Combat clears the board at night");
        await Shot("tab_night");
        Click(Find<Button>("HeroSkillsView"));
        await Frames(3);
        Check(Find<Control>("HeroSkills").Visible && !Find<Control>("HeroCombat").Visible, "Skills & gear opens");
        Check(DockClear(), "Skills & gear clears the board at night");
        await Shot("skills_night");
        Click(Find<Button>("HeroCombatView"));
        await Frames(3);
        Check(Find<Control>("HeroCombat").Visible, "Combat reopens");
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
        Check(_panelActions[0].Disabled && _panelActions[0].TooltipText.Contains("back in"), "the card waits while the expedition is out");
        Check(_expeditionButton.Disabled && _expeditionLabel.Text == "Back in 42s", "the Kingdom view shows the trip");
        Check(twin.StartExpedition(), "the pure core accepts the same request");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(twin, 0), "sending only starts the expedition in the core");
        var tripEvents = new List<CombatEvent>();
        int firstHalf = AdvanceHero(35L * GameCore.Hero.TickMs);
        twin.Run(firstHalf, tripEvents.Add);
        Check(_expeditionLabel.Text == "Back in 21s" && _expeditionBar.Value == 500, "the countdown and bar follow the core halfway");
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
        Click(_expeditionButton);
        await Frames(2);
        Check(_hero.ExpeditionOut, "the Kingdom button can send the next one");
        _hud.ShowTab(_heroPage);
        Click(Find<Button>("HeroCombatView"));
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(4);

        // ---- save, then come back two hours later: the capped part is counted, the same way as the pure core
        long now = UnixMsNow();
        long twoHours = 2L * 60 * 60 * 1000;
        Check(SaveHero(now - twoHours), "save the hero");
        string savedJson = System.IO.File.ReadAllText(HeroFileOnDisk);
        var expected = HeroSave.FromJson(savedJson, out _);
        var expectedSummary = Offline.Run(expected, twoHours);
        Check(LoadHero(now), "load the hero");
        Check(_lastOffline.Capped && _lastOffline.Ticks == expected.OfflineCapMs / GameCore.Hero.TickMs
              && expected.OfflineCapMs == Offline.DefaultCapMs + 45L * 60 * 1000,
            $"two hours away count 1h 45m with the Granary and Cottage ({_lastOffline.Ticks} ticks)");
        Check(_lastOffline.Expeditions == 1 && _heroSummaryText.Text.Contains("Expeditions returned"), "the expedition out at save time returns offline");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(expected, 0), "offline catch-up on the board matches the pure core");
        Check(_lastOffline.Lines().SequenceEqual(expectedSummary.Lines()), "the summary numbers and drops match");
        Check(HeroSummaryOpen && _heroSummaryText.Text.Contains("cap") && _heroSummaryText.Text.Contains("Foes slain"), "the away card shows what happened");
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

        // A short absence: catch-up runs, but no card.
        Check(SaveHero(now - 20_001) && LoadHero(now), "save and load with a partial tick");
        Check(!HeroSummaryOpen && !_lastOffline.Capped && _lastOffline.Ticks == 20_001 / GameCore.Hero.TickMs, "20 s away catches up quietly");
        // A clock set back counts as nothing.
        Check(SaveHero(now + 60_000) && LoadHero(now) && _lastOffline.Empty, "a save from the future catches up nothing");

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
        foreach (var key in new[] { Key.Tab, Key.Q, Key.E, Key.Home, Key.H, Key.H, Key.F2, Key.F2, Key.W, Key.N })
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
