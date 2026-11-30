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
///   Offline       on open, the time since the last save (capped at 1 hour) runs through <see cref="Offline.Run"/> —
///                 the same Tick as live play — and the "While you were away" card lists what happened.
/// Batch runs (other than `-- --hero`) leave the hero still and never touch hero.json. `-- --hero` checks all of it.
/// </summary>
public partial class Main
{
    private const string DefaultHeroPath = "user://hero.json";
    private const float HeroSaveEvery = 15f;
    /// <summary>Time away shorter than this opens no summary card (the catch-up still runs).</summary>
    private const long HeroSummaryMinMs = 60_000;
    private const int HeroLogLines = 6;
    private const float HeroLineHeight = 16f;

    private string _heroPath = DefaultHeroPath;
    private GameCore.Hero _hero;
    private bool _heroLive;            // ticks in real time and saves to disk (off in batch runs except --hero)
    private double _heroAccumMs;
    private float _heroSaveTimer;
    private readonly List<string> _heroLog = new();   // newest first, BBCode lines
    private OfflineSummary _lastOffline;

    private VBoxContainer _heroPage;
    private Label _heroHeader;
    private readonly Label[] _skillLabels = new Label[4];
    private readonly ProgressBar[] _skillBars = new ProgressBar[4];
    private RichTextLabel _gearText, _heroLogText;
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
        _heroHeader = UiTheme.Caption("", UiTheme.Small);
        _heroHeader.Name = "HeroHeader";
        _heroHeader.ClipText = true;
        _heroHeader.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        page.AddChild(_heroHeader);

        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 2);
        page.AddChild(grid);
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

        _gearText = SmallRich("HeroGear", 2);
        page.AddChild(_gearText);

        var styleRow = GameHud.Row(page);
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

        var foeRow = GameHud.Row(page);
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

        var hpRow = GameHud.Row(page);
        hpRow.AddThemeConstantOverride("separation", 6);
        (_heroHpLabel, _heroHpBar) = HpCell(hpRow, GameHud.GainColor);
        (_foeHpLabel, _foeHpBar) = HpCell(hpRow, GameHud.RefuseColor);

        _heroLogText = SmallRich("HeroLog", HeroLogLines);
        page.AddChild(_heroLogText);

        BuildHeroSummaryCard();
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

    private static RichTextLabel SmallRich(string name, int lines)
    {
        var r = new RichTextLabel
        {
            Name = name,
            BbcodeEnabled = true,
            FitContent = false,
            ScrollActive = false,
            AutowrapMode = TextServer.AutowrapMode.Off,
            ClipContents = true,
            MouseFilter = Control.MouseFilterEnum.Ignore,
            CustomMinimumSize = new Vector2(GameHud.DockWidth - 2 * UiTheme.Pad, lines * HeroLineHeight + 4f),
        };
        r.AddThemeFontSizeOverride("normal_font_size", UiTheme.Small);
        r.AddThemeFontSizeOverride("bold_font_size", UiTheme.Small);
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
        col.AddThemeConstantOverride("separation", 8);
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
            CombatEventKind.LevelUp or CombatEventKind.Loot or CombatEventKind.Equipped or CombatEventKind.Gold => UiTheme.Hex(UiTheme.Gold),
            _ => UiTheme.Hex(UiTheme.Dim),
        };
        AddHeroLog($"[color=#{color}]{e.Describe()}[/color]");
        switch (e.Kind)
        {
            case CombatEventKind.Gold: _hud.Change("Gold", e.Amount); break;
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
        string state = h.Down ? "knocked down" : !h.Fighting ? "resting" : h.FoePresent ? $"fighting {h.Foe.Name}" : "looking for a foe";
        _heroHeader.Text = $"Total level {h.Skills.TotalLevel()} · {h.Kills} slain · {state}";
        for (int i = 0; i < SkillSet.All.Length; i++)
        {
            var s = SkillSet.All[i];
            _skillLabels[i].Text = $"{s} {h.Skills.Level(s)}  ·  {h.Skills.Xp(s):N0} xp";
            _skillBars[i].Value = XpTable.ProgressPermille(h.Skills.Xp(s));
        }
        string dim = UiTheme.Hex(UiTheme.Dim), gold = UiTheme.Hex(UiTheme.Gold);
        string Slot(EquipSlot slot) => h.Gear[slot] is { } item
            ? $"[color=#{dim}]{slot}:[/color] {item.Name}"
            : $"[color=#{dim}]{slot}: —[/color]";
        _gearText.Text =
            $"{Slot(EquipSlot.Weapon)}  ·  {Slot(EquipSlot.Shield)}\n{Slot(EquipSlot.Head)}  ·  {Slot(EquipSlot.Body)}\n" +
            $"[color=#{gold}]Atk +{h.Gear.Attack} · Str +{h.Gear.Strength} · Def +{h.Gear.Defence} · max hit {h.MaxHit} · " +
            $"hit {h.HitChance / 10}%[/color]";
        _gearText.CustomMinimumSize = new Vector2(GameHud.DockWidth - 2 * UiTheme.Pad, 3 * HeroLineHeight + 4f);
        for (int i = 0; i < _styleButtons.Length; i++) _styleButtons[i].SetPressedNoSignal((int)h.Style == i);
        _foeButton.Text = $"{h.Foe.Name} (lv {h.Foe.Level}) ▸";
        _fightButton.Text = h.Fighting ? "Rest" : "Fight";
        _fightButton.TooltipText = h.Fighting ? "Stop fighting and heal faster" : "Go back to fighting";
        _heroHpLabel.Text = $"You {h.Hp}/{h.MaxHp}";
        _heroHpBar.Value = h.MaxHp == 0 ? 0 : h.Hp * 1000 / h.MaxHp;
        bool foeShown = h.FoePresent && h.Fighting;
        _foeHpLabel.Text = foeShown ? $"{h.Foe.Name} {h.FoeHp}/{h.Foe.Hp}" : "No foe yet";
        _foeHpBar.Value = foeShown ? h.FoeHp * 1000 / h.Foe.Hp : 0;
        if (_heroLog.Count == 0) _heroLogText.Text = $"[color=#{dim}]The log fills as the hero fights.[/color]";
    }

    // ---------------------------------------------------------------- save / load / offline

    private string HeroFileOnDisk => ProjectSettings.GlobalizePath(_heroPath);

    /// <summary>Writes the hero with the given wall-clock time (temp file, then swap). False if the write failed.</summary>
    private bool SaveHero(long nowUnixMs)
    {
        if (_hero == null) return false;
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
            if (System.IO.File.Exists(tmp)) System.IO.File.Delete(tmp);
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
            GD.PushWarning($"Hero file not loaded ({path}): {e.Message}");
            _hud.Toast("Hero file not loaded", "Starting a new hero for this session", false);
            return false;
        }
        _hero = loaded;
        _heroAccumMs = 0;
        _heroLog.Clear();
        _lastOffline = Offline.Run(_hero, nowUnixMs - savedAt);
        if (_lastOffline.Gold > 0) _hud.Change("Gold", (int)System.Math.Min(_lastOffline.Gold, int.MaxValue));
        if (!_lastOffline.Empty)
            AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Gold)}]Back after {OfflineSummary.Duration(_lastOffline.AwayMs)}: " +
                       $"{_lastOffline.Kills} slain, +{_lastOffline.Gold} gold.[/color]");
        if (_lastOffline.AwayMs >= HeroSummaryMinMs) ShowHeroSummary(_lastOffline);
        RefreshHeroUi();
        return true;
    }

    private void ShowHeroSummary(OfflineSummary s)
    {
        var lines = s.Lines();
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim);
        var text = new System.Text.StringBuilder($"[color=#{dim}]{lines[0]}[/color]\n");
        foreach (var line in lines.Skip(1))
            text.Append(line.StartsWith("Level up") || line.StartsWith("Equipped") ? $"[color=#{gold}]{line}[/color]\n" : $"{line}\n");
        text.Append($"[color=#{dim}]Counted with the same combat ticks as live play (at most {OfflineSummary.Duration(Offline.DefaultCapMs)}).[/color]");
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
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = true });
            GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = at, Pressed = false });
        }

        // Fixed start: a known seed, no real-time ticking during the check (AdvanceHero is driven by hand).
        _heroLive = false;
        _hero = new GameCore.Hero(2026);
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
        Check(_gearText.Text.Contains("Wool Hood") && _gearText.Text.Contains("Quilted Tunic"), "starting gear shows");
        string Widest() => string.Join(", ", _heroPage.GetChildren().OfType<Control>()
            .Append((Control)_hud.Root.FindChild("PlayerTabs", owned: false))
            .Select(c => $"{c.Name}={c.GetCombinedMinimumSize().X:0}"));
        Check(_hud.Dock.Size.X <= GameHud.DockWidth + 1, $"the Hero tab keeps the dock width (dock {_hud.Dock.Size.X:0}: {Widest()})");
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

        // ---- save, then come back two hours later: one hour is counted, the same way as the pure core
        long now = UnixMsNow();
        long twoHours = 2L * 60 * 60 * 1000;
        Check(SaveHero(now - twoHours), "save the hero");
        string savedJson = System.IO.File.ReadAllText(HeroFileOnDisk);
        var expected = HeroSave.FromJson(savedJson, out _);
        var expectedSummary = Offline.Run(expected, twoHours);
        Check(LoadHero(now), "load the hero");
        Check(_lastOffline.Capped && _lastOffline.Ticks == Offline.DefaultCapMs / GameCore.Hero.TickMs, $"two hours away count one hour ({_lastOffline.Ticks} ticks)");
        Check(HeroSave.ToJson(_hero, 0) == HeroSave.ToJson(expected, 0), "offline catch-up on the board matches the pure core");
        Check(_lastOffline.Kills == expectedSummary.Kills && _lastOffline.Gold == expectedSummary.Gold, "the summary numbers match");
        Check(HeroSummaryOpen && _heroSummaryText.Text.Contains("cap") && _heroSummaryText.Text.Contains("Foes slain"), "the away card shows what happened");
        await Frames(4);
        Check(_hud.Dock.Size.X <= GameHud.DockWidth + 1, "high levels keep the dock width");
        await Shot("offline");
        KeyPress(Key.Escape);
        await Frames(2);
        Check(!HeroSummaryOpen, "Esc closes the away card");

        // A short absence: catch-up runs, but no card.
        Check(SaveHero(now - 20_000) && LoadHero(now), "save and load 20 s apart");
        Check(!HeroSummaryOpen && _lastOffline.Ticks == 20_000 / GameCore.Hero.TickMs, "20 s away catches up quietly");
        // A clock set back counts as nothing.
        Check(SaveHero(now + 60_000) && LoadHero(now) && _lastOffline.Empty, "a save from the future catches up nothing");

        // ---- refusals keep the current hero
        string before = HeroSave.ToJson(_hero, 0);
        System.IO.File.WriteAllText(HeroFileOnDisk, "{ damaged");
        Check(!LoadHero(now) && HeroSave.ToJson(_hero, 0) == before, "a damaged file is refused and the hero stays");
        System.IO.File.WriteAllText(HeroFileOnDisk, savedJson.Replace("\"version\": 1", "\"version\": 9"));
        Check(!LoadHero(now) && HeroSave.ToJson(_hero, 0) == before, "a newer file is refused");
        System.IO.File.Delete(HeroFileOnDisk);
        Check(!LoadHero(now), "no file: nothing to load");

        // ---- the board still answers its keys with the Hero tab open
        foreach (var key in new[] { Key.Tab, Key.Q, Key.E, Key.Home, Key.H, Key.H, Key.F2, Key.F2 })
        {
            int routed = _keysRouted;
            KeyPress(key);
            await Frames(1);
            Check(_keysRouted == routed + 1, $"shortcut {key} reaches the board with the Hero tab open");
        }
        _hud.ShowTab(_storesPage);
        await Frames(1);
        Check(_storesPage.Visible && !_heroPage.Visible, "other tabs still open");

        GD.Print(passed ? "Hero check passed" : "Hero check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
