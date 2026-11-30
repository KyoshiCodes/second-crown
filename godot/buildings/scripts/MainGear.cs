using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Gear sets, sidegrades and the mastery pool on the Hero ▸ Skills & gear view (partial <see cref="Main"/>). Every rule
/// lives in the pure core (godot/core/Game.Core: Equipment.cs, Mastery.cs, Hero.cs); this file only shows it and passes
/// the player's choices in.
///
///   Gear slots   four buttons (Weapon · Shield / Head · Body). A click puts on the next item of that slot from the stash
///                (<see cref="GameCore.Hero.Wear"/>). Set pieces show their set, sidegrades their perk, in the tooltip.
///   Sets          all three counts, active effects and worn sidegrade perks. The tooltip lists pieces and full effects.
///   Mastery      the pool percent, the next checkpoint, a bar with four ticks (10 · 25 · 50 · 95) and checkpoint statuses.
///                Rally (0) spends 10% to make every skill ready. The 25% checkpoint (Quartermaster) feeds the board: building actions recharge
///                in 1.5 s instead of 2.5 s. The 50% / 95% checkpoints need a working Barracks / a clean Academy.
/// `-- --gear` checks all of it against the pure core, in day and night.
/// </summary>
public partial class Main
{
    private static readonly Color SetColor = new(0.66f, 0.92f, 0.62f);
    private const float RallyWidth = 78f;

    private readonly Button[] _gearButtons = new Button[4];
    private RichTextLabel _setText, _checkpointText;
    private Label _masteryLabel, _masteryHint;
    private Button _rallyButton;
    private ProgressBar _masteryBar;
    private readonly ColorRect[] _masteryTicks = new ColorRect[4];

    /// <summary>Building actions recharge time: the Quartermaster checkpoint (character → board) shortens it.</summary>
    private float ActionCooldownNow => _hero != null && _hero.MasteryOn(MasteryCheckpoint.Quartermaster)
        ? Mastery.QuartermasterActionSeconds : ActionCooldown;

    // ---------------------------------------------------------------- build

    /// <summary>Gear buttons and the sets line (called from BuildHeroUi, where the old gear labels were).</summary>
    private void BuildGearRows(VBoxContainer skills)
    {
        var gear = new GridContainer { Columns = 2, Name = "HeroGear" };
        gear.AddThemeConstantOverride("h_separation", 3);
        gear.AddThemeConstantOverride("v_separation", 2);
        skills.AddChild(gear);
        foreach (var slot in Equipment.Slots)
        {
            var s = slot;
            var b = Btn(gear, () => CycleGear(s), "button only");
            b.Name = $"HeroGear{slot}";
            b.AddThemeFontSizeOverride("font_size", UiTheme.Small);
            CompactButton(b);
            _gearButtons[(int)slot] = b;
        }
        // Set counts, active effects and sidegrades stay in the same footprint as gear changes.
        _setText = HeroText("HeroSets", 3f * (UiTheme.Small + 4));
        _setText.FitContent = false;
        _setText.MouseFilter = Control.MouseFilterEnum.Pass;
        _setText.AddThemeFontSizeOverride("normal_font_size", UiTheme.Small);
        _setText.AddThemeFontSizeOverride("bold_font_size", UiTheme.Small);
        skills.AddChild(_setText);
    }

    /// <summary>The mastery block under the combat totals.</summary>
    private void BuildMasteryRows(VBoxContainer skills)
    {
        var row = GameHud.Row(skills);
        row.AddThemeConstantOverride("separation", 4);
        _masteryLabel = UiTheme.Caption("", UiTheme.Small);
        _masteryLabel.Name = "HeroMastery";
        _masteryLabel.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _masteryLabel.SizeFlagsStretchRatio = 1f;
        _masteryLabel.VerticalAlignment = VerticalAlignment.Center;
        _masteryLabel.ClipText = true;
        _masteryLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _masteryLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        row.AddChild(_masteryLabel);
        _rallyButton = UiTheme.Button(row, $"0 · Rally −{Mastery.RallyCost * 100 / Mastery.Max}%", RallyHero, "0");
        _rallyButton.Name = "HeroRally";
        _rallyButton.Alignment = HorizontalAlignment.Center;
        _rallyButton.CustomMinimumSize = new Vector2(RallyWidth, 0f);
        _rallyButton.AddThemeFontSizeOverride("font_size", UiTheme.Small);
        _rallyButton.AddThemeColorOverride("font_color", SkillColor);
        _rallyButton.AddThemeColorOverride("font_disabled_color", UiTheme.Dim);
        CompactButton(_rallyButton);

        _masteryBar = Bar(UiTheme.Gold, 7f);
        _masteryBar.Name = "HeroMasteryBar";
        _masteryBar.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _masteryBar.SizeFlagsStretchRatio = 0.9f;
        row.AddChild(_masteryBar);
        row.MoveChild(_rallyButton, -1);
        foreach (var def in Mastery.All)
        {
            float at = def.Percent / 100f;
            var tick = new ColorRect
            {
                Name = $"Tick{def.Percent}",
                AnchorLeft = at, AnchorRight = at, AnchorTop = 0f, AnchorBottom = 1f,
                OffsetLeft = -1f, OffsetRight = 1f, OffsetTop = -2f, OffsetBottom = 2f,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            };
            _masteryBar.AddChild(tick);
            _masteryTicks[(int)def.Id] = tick;
        }

        _checkpointText = HeroText("HeroCheckpoints", 0f);
        _checkpointText.FitContent = true;
        _checkpointText.MouseFilter = Control.MouseFilterEnum.Pass;
        _checkpointText.AddThemeFontSizeOverride("normal_font_size", UiTheme.Small);
        _checkpointText.AddThemeFontSizeOverride("bold_font_size", UiTheme.Small);
        skills.AddChild(_checkpointText);
        string tip = "Mastery pool · fills from combat: +" + Mastery.PerDamage + " per damage landed, +" + Mastery.PerKill +
                     " per foe slain, +" + Mastery.PerSkill + " per skill used.\nA knock-down drains " +
                     $"{Mastery.DownLoss * 100.0 / Mastery.Max:0.#}%. A bonus is on only while the pool is at or above its checkpoint.\n" +
                     string.Join("\n", Mastery.All.Select(d => $"{d.Percent}% {d.Name}: {d.Effect}{(d.Need != null ? $" (needs {d.Need})" : "")}"));
        _masteryLabel.TooltipText = _checkpointText.TooltipText = tip;
        _masteryHint = UiTheme.Caption();
        _masteryHint.Name = "HeroMasteryHow";
        _masteryHint.ClipText = true;
        _masteryHint.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _masteryHint.MouseFilter = Control.MouseFilterEnum.Pass;
        _masteryHint.TooltipText = tip;
        skills.AddChild(_masteryHint);
    }

    /// <summary>Slimmer buttons for the packed Skills & gear view (same theme, less padding).</summary>
    private static void CompactButton(Button b)
    {
        foreach (var state in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed" })
        {
            if (b.GetThemeStylebox(state) is not StyleBoxFlat box) continue;
            var slim = (StyleBoxFlat)box.Duplicate();
            slim.ContentMarginTop = slim.ContentMarginBottom = 1f;
            slim.ContentMarginLeft = slim.ContentMarginRight = 5f;
            b.AddThemeStyleboxOverride(state, slim);
        }
    }

    // ---------------------------------------------------------------- actions

    /// <summary>A gear button: puts on the next item of that slot from the stash (the core decides).</summary>
    private void CycleGear(EquipSlot slot)
    {
        if (_hero == null) return;
        var owned = _hero.Gear.OwnedFor(slot);
        string dim = UiTheme.Hex(UiTheme.Dim);
        if (owned.Count == 0 || (owned.Count == 1 && _hero.Gear[slot] == owned[0]))
        {
            AddHeroLog($"[color=#{dim}]No other {slot.ToString().ToLower()} gear in the stash yet · expeditions find set pieces and sidegrades.[/color]");
            RefreshHeroUi();
            return;
        }
        int at = owned.IndexOf(_hero.Gear[slot]);
        var next = owned[(at + 1) % owned.Count];
        if (_hero.Wear(next.Id))
        {
            string extra = next.Special ? $" · {(next.Perk != GearPerk.None ? GearSets.PerkShort(next.Perk) : GearSets.Find(next.Set)!.Name)}" : "";
            AddHeroLog($"[color=#{UiTheme.Hex(next.Special ? SetColor : UiTheme.Text)}]You put on the {next.Name} ({next.BonusText}){extra}.[/color]");
            foreach (var set in GearSets.All)
                if (next.Set == set.Id && _hero.Gear.Complete(set))
                    _hud.Toast($"{set.Name} complete", $"{set.BonusName}: {set.BonusText}", true);
        }
        RefreshHeroUi();
    }

    /// <summary>The Rally button and key 0.</summary>
    private void RallyHero()
    {
        if (_hero == null) return;
        if (!_hero.Rally(OnHeroEvent))
        {
            AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Dim)}]Rally unavailable · {RallyBlock(_hero)}[/color]");
        }
        RefreshHeroUi();
    }

    private static string RallyBlock(GameCore.Hero h) => h.MasteryPool < Mastery.RallyCost ? $"needs {Mastery.RallyCost * 100 / Mastery.Max}% of the pool"
        : !h.Fighting || h.Down || h.SteppedBack ? "only while fighting" : "every skill is ready";

    /// <summary>Gear, sets and mastery parts of <see cref="OnHeroEvent"/>: toasts for the moments worth a glance.</summary>
    private void OnGearEvent(CombatEvent e)
    {
        switch (e.Kind)
        {
            case CombatEventKind.Loot when Items.Find(e.ItemId) is { Special: true } item:
                _hud.Toast($"Found {item.Name}", $"{(item.Perk != GearPerk.None ? "Sidegrade" : "Set piece")} added to the stash", true);
                break;
            case CombatEventKind.CheckpointReached:
                var def = Mastery.Def(e.Checkpoint);
                _hud.Toast($"Mastery {def.Percent}% · {def.Name}",
                    _hero.MasteryOn(def.Id) ? def.Effect : $"Needs {def.Need} on the board", true);
                break;
            case CombatEventKind.CheckpointLost:
                _hud.Toast($"Mastery below {e.Amount}%", $"{Mastery.Def(e.Checkpoint).Name} is off until the pool refills", false);
                break;
        }
    }

    /// <summary>Log colour for the new event kinds (null = not one of them).</summary>
    private static string GearEventColor(CombatEventKind kind) => kind switch
    {
        CombatEventKind.CheckpointReached => UiTheme.Hex(UiTheme.Gold),
        CombatEventKind.CheckpointLost => UiTheme.Hex(GameHud.RefuseColor),
        CombatEventKind.Rally => UiTheme.Hex(SkillColor),
        CombatEventKind.SteppedBack or CombatEventKind.SteppedIn => UiTheme.Hex(SetColor),
        _ => null,
    };

    // ---------------------------------------------------------------- view

    private void RefreshGearUi(GameCore.Hero h)
    {
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim), green = UiTheme.Hex(SetColor);
        string blue = UiTheme.Hex(SkillColor);
        foreach (var slot in Equipment.Slots)
        {
            var b = _gearButtons[(int)slot];
            var worn = h.Gear[slot];
            var owned = h.Gear.OwnedFor(slot);
            bool more = owned.Count > 1 || (owned.Count == 1 && worn == null);
            string text = worn?.Name ?? $"{slot} · empty";
            if (b.Text != text) b.Text = text;
            Color tint = worn is { Perk: not GearPerk.None } ? SkillColor : worn?.Set != null ? SetColor : UiTheme.Text;
            b.AddThemeColorOverride("font_color", tint);
            b.AddThemeColorOverride("font_hover_color", tint);
            var tip = new System.Text.StringBuilder($"{slot} · {owned.Count} in the stash");
            if (more)
            {
                var next = owned[(owned.IndexOf(worn) + 1) % owned.Count];
                tip.Append($"\nClick to wear {next.Name}");
            }
            foreach (var item in owned)
            {
                string kind = item.Perk != GearPerk.None ? "Sidegrade" : item.Set != null ? "Set piece" : h.Gear.IsUpgrade(item) ? "Upgrade" : "Plain gear";
                tip.Append($"\n{(item == worn ? "Worn · " : "")}{kind}  {item.Name} · {item.BonusText}");
                if (item.Speed > 0) tip.Append($" · swing every {item.Speed * GameCore.Hero.TickMs / 1000.0:0.#}s");
                if (item.SpecialText is { } special) tip.Append($"\n      {special}");
            }
            b.TooltipText = tip.ToString();
        }

        string line = "Sets " + string.Join(" · ", GearSets.All.Select(set =>
        {
            int worn = h.Gear.Pieces(set);
            bool active = h.Gear.Complete(set);
            return $"[color=#{(active ? gold : worn > 0 ? green : dim)}]{SetShort(set)} {worn}/{set.Pieces.Length}{(active ? "✓" : "")}[/color]";
        }));
        string[] effects = GearSets.All.Where(h.Gear.Complete).Select(set => set.Bonus switch
        {
            SetBonus.ScriptGuard => $"Auto Guard below {GearSets.ScriptGuardBelowPercent}% HP",
            SetBonus.SwiftStrike => $"Quick Strike {h.CooldownFor(ActiveSkill.QuickStrike) * GameCore.Hero.TickMs / 1000.0:0.#}s",
            SetBonus.Pilgrimage => $"Second Wind heals {GearSets.PilgrimHealPercent}% · {h.CooldownFor(ActiveSkill.SecondWind) * GameCore.Hero.TickMs / 1000.0:0.#}s recharge",
            _ => set.BonusName,
        }).ToArray();
        line += effects.Length > 0 ? $"\n[color=#{gold}]{string.Join(" · ", effects)}[/color]"
            : $"\n[color=#{dim}]Wear both pieces to activate a set[/color]";
        string[] perks = Equipment.Slots.Select(s => h.Gear[s]).Where(i => i is { Perk: not GearPerk.None })
            .Select(i => i!.Perk switch
            {
                GearPerk.AutoRest => $"Rest below {GearSets.AutoRestBelowPercent}% HP",
                GearPerk.GuardKeepsSwing => "Guard keeps swing",
                _ => "Split training XP",
            }).ToArray();
        if (perks.Length > 0) line += $"\n[color=#{blue}]Sidegrade · {string.Join(" · ", perks)}[/color]";
        if (_setText.Text != line) _setText.Text = line;
        _setText.TooltipText = string.Join("\n", GearSets.All.Select(set =>
                $"{set.Name} ({h.Gear.Pieces(set)}/{set.Pieces.Length}{(h.Gear.Complete(set) ? " · active" : "")}): {set.BonusName} — {set.BonusText}\n   " +
                string.Join(" + ", set.Pieces.Select(id => $"{Items.Find(id)!.Name}{(h.Gear.Owns(id) ? "" : " (not found yet)")}"))))
            + "\nPlain gear stays in the stash for its stats. Sidegrades give the perks shown on the slot tooltip.";
    }

    private void RefreshMasteryUi(GameCore.Hero h)
    {
        if (_masteryLabel == null) return;
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim), amber = UiTheme.Hex(GameHud.SpendColor);
        string label = $"Mastery {OfflineSummary.MasteryText(h.MasteryPool)}";
        if (_masteryLabel.Text != label) _masteryLabel.Text = label;
        _masteryBar.Value = Mastery.Permille(h.MasteryPool);
        var cells = new List<string>();
        foreach (var def in Mastery.All)
        {
            var tick = _masteryTicks[(int)def.Id];
            bool on = h.MasteryOn(def.Id), reached = h.MasteryReached(def.Id);
            tick.Color = on ? UiTheme.Gold : reached ? GameHud.SpendColor : new Color(UiTheme.Text, 0.7f);
            string status = on ? $"[color=#{gold}][b]Active[/b][/color]"
                : reached ? $"[color=#{amber}]Needs {def.Need}[/color]" : $"[color=#{dim}]Below threshold[/color]";
            cells.Add($"{def.Percent}% {def.Name}  ·  {status}");
        }
        string text = string.Join("\n", cells);
        if (_checkpointText.Text != text) _checkpointText.Text = text;
        _rallyButton.Disabled = !h.CanRally;
        _rallyButton.TooltipText = "Refresh every active skill. Spending pool can turn checkpoints off." +
                                  (_rallyButton.Disabled ? $"\nUnavailable · {RallyBlock(h)}." : "");
        var next = Mastery.All.FirstOrDefault(def => !h.MasteryReached(def.Id));
        string loss = $"Knock-down −{Mastery.DownLoss * 100.0 / Mastery.Max:0.#}%";
        _masteryHint.Text = next != null ? $"Next {next.Percent}% · {next.Short}  |  {loss}" : loss;
    }

    /// <summary>"Warden" for "Warden's Watch".</summary>
    private static string SetShort(GearSetDef set) => set.Name.Split(' ')[0].Replace("'s", "");

    /// <summary>Mastery gates for the Kingdom view's building list (the board → character direction).</summary>
    private string KingdomMasteryLines(KingdomModifierSnapshot k)
    {
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim);
        return string.Join("\n", Mastery.All.Where(d => d.Building != null).Select(d =>
            $"Mastery {d.Percent}% {d.Name} · needs {d.Need} · " +
            (k.Opens(d.Building) ? $"[color=#{gold}]open[/color]" : $"[color=#{dim}]closed[/color]")));
    }

    // ---------------------------------------------------------------- batch check

    /// <summary>
    /// `-- --gear`: the Skills & gear view against the pure core — gear buttons wear stash items, set progress and the
    /// active bonus, a sidegrade line, the mastery pool with its four ticks and checkpoint row, the Barracks / Academy
    /// gates, Quartermaster's faster building actions, Rally dropping below a checkpoint, the Kingdom view's gate lines,
    /// the save round trip, day and night clearance of the 6×6 board, and the existing hero features still answering.
    /// Saves gear_*.png. Needs a window.
    /// </summary>
    private async void BatchGear()
    {
        string dir = ExportDir();
        _heroPath = $"{dir}/gear_check_{System.Guid.NewGuid():N}.json";
        bool passed = true;
        void Check(bool condition, string description)
        {
            if (condition) return;
            GD.PushError($"Gear check failed: {description}");
            passed = false;
        }
        async Task Frames(int n)
        {
            for (int i = 0; i < n; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
        async Task Shot(string name)
        {
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            string path = $"{dir}/gear_{name}.png";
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
        Vector2[] BoardPolygon(float side)
        {
            float half = TileSize * 0.5f;
            Vector2 n = Screen(TileCenter(0, 0) + new Vector3(-half, 0f, -half)), e = Screen(TileCenter(0, Cols - 1) + new Vector3(half, 0f, -half));
            Vector2 s = Screen(TileCenter(Rows - 1, Cols - 1) + new Vector3(half, 0f, half)), w = Screen(TileCenter(Rows - 1, 0) + new Vector3(-half, 0f, half));
            var down = new Vector2(0f, side);
            return side == 0f ? new[] { n, e, s, w } : new[] { n, e, e + down, s + down, w + down, w };
        }
        Vector2[] Corners(Rect2 r) => new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) };
        bool DockClear()
        {
            var dock = _hud.Dock.GetGlobalRect();
            return dock.Size.X <= GameHud.DockWidth + 1 && GetViewport().GetVisibleRect().Encloses(dock)
                && Geometry2D.IntersectPolygons(Corners(dock), BoardPolygon(0f)).Count == 0;
        }
        bool OverlayClear()
        {
            var r = _skillOverlay.GetGlobalRect();
            return _skillOverlay.Visible && GetViewport().GetVisibleRect().Encloses(r)
                && Geometry2D.IntersectPolygons(Corners(r), BoardPolygon(28f)).Count == 0 && !r.Intersects(_hud.Dock.GetGlobalRect());
        }
        bool Fits(Control c) => c.GetCombinedMinimumSize().X <= c.Size.X + 0.5f;
        bool GearTextFits() => _setText.GetContentHeight() <= _setText.Size.Y + 1f && DockClear();
        bool CheckpointShows(MasteryCheckpoint id, string status)
        {
            var def = Mastery.Def(id);
            return _checkpointText.GetParsedText().Contains($"{def.Percent}% {def.Name}  ·  {status}");
        }
        bool SameAsTwin(GameCore.Hero twin) => HeroSave.ToJson(twin, 0) == HeroSave.ToJson(_hero, 0);
        GameCore.Hero WithPool(GameCore.Hero from, long pool)
        {
            var node = System.Text.Json.Nodes.JsonNode.Parse(HeroSave.ToJson(from, 0))!.AsObject();
            node["masteryPool"] = pool;
            return HeroSave.FromJson(node.ToJsonString(), out _);
        }
        void UseHero(GameCore.Hero h)
        {
            _hero = h;
            ResetKingdomFor(_hero);
            RefreshHeroUi();
        }

        _heroLive = false;
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        UseHero(new GameCore.Hero(2026, ClockNow));
        _heroLog.Clear();
        _hud.ShowTab(_heroPage);
        await Frames(10);
        Click(Find<Button>("HeroSkillsView"));
        await Frames(6);

        // ---- the view reads the core: starting gear, no sets, an empty pool
        Check(Find<Control>("HeroSkills").Visible, "Skills & gear opens");
        Check(_gearButtons[(int)EquipSlot.Head].Text == "Wool Hood" && _gearButtons[(int)EquipSlot.Body].Text == "Quilted Tunic"
              && _gearButtons[(int)EquipSlot.Weapon].Text == "Weapon · empty", "gear buttons show the worn gear");
        Check(_setText.Text.Contains("Warden 0/2") && _setText.Text.Contains("Outrider 0/2") && _setText.Text.Contains("Pilgrim 0/2"),
            "all three sets show empty progress");
        Check(_masteryLabel.Text == "Mastery 0.0%" && _masteryBar.Value == 0, "an empty pool");
        Check(Mastery.All.All(def => CheckpointShows(def.Id, "Below threshold")), "the checkpoint rows list all four as below threshold");
        Click(Find<Button>("HeroMasteryView"));
        await Frames(3);
        Check(Find<Control>("HeroMasteryPage").Visible && !Find<Control>("HeroSkills").Visible && _heroHeader.IsVisibleInTree(), "the Mastery view opens");
        Check(DockClear(), $"the Mastery view clears the board ({_hud.Dock.GetGlobalRect()})");
        Check(_masteryTicks.All(t => t.IsVisibleInTree()) && _masteryTicks.Select(t => t.AnchorLeft).SequenceEqual(new[] { 0.10f, 0.25f, 0.50f, 0.95f }),
            "four ticks mark 10 · 25 · 50 · 95 on the bar");
        Check(_rallyButton.Disabled, "Rally waits for 10% and a cooldown");
        Check(Fits(_rallyButton) && new[] { "HeroCombatView", "HeroSkillsView", "HeroMasteryView", "HeroKingdomView" }.All(n => Fits(Find<Button>(n))),
            "the four view buttons and Rally fit");
        Click(Find<Button>("HeroSkillsView"));
        await Frames(3);
        Check(DockClear(), $"Skills & gear clears the 6×6 board (dock {_hud.Dock.GetGlobalRect()}, board {string.Join(" ", BoardPolygon(0f))})");
        Check(_gearButtons.All(Fits), "slot buttons fit");

        // ---- stash and set pieces: a click wears the next owned item; progress and the bonus show; the core agrees
        var twin = HeroSave.FromJson(HeroSave.ToJson(_hero, 0), out _);
        foreach (var id in new[] { "warden_hat", "warden_pavise", "herb_cloak", "cap" })
        {
            _hero.Gear.Own(Items.Find(id)!);
            twin.Gear.Own(Items.Find(id)!);
        }
        RefreshHeroUi();
        string headTip = _gearButtons[(int)EquipSlot.Head].TooltipText;
        Check(headTip.Contains("Click to wear Boiled-leather Cap") && headTip.Contains("Upgrade  Boiled-leather Cap")
              && headTip.Contains("Set piece  Warden's Kettle Hat"), "the slot preview distinguishes a plain upgrade from a set piece");
        Click(_gearButtons[(int)EquipSlot.Head]);
        await Frames(2);
        Check(_hero.Gear[EquipSlot.Head]?.Id == "cap", "the first click wears the next head item in stash order (cap)");
        Click(_gearButtons[(int)EquipSlot.Head]);
        await Frames(2);
        twin.Wear("warden_hat");
        Check(_hero.Gear[EquipSlot.Head]?.Id == "warden_hat" && SameAsTwin(twin), "the next click wears the Warden's Kettle Hat, as in the core");
        Check(_setText.Text.Contains("Warden 1/2") && !_setText.Text.Contains("✓"), "set progress 1/2, no bonus yet");
        Click(_gearButtons[(int)EquipSlot.Shield]);
        await Frames(2);
        twin.Wear("warden_pavise");
        Check(_hero.Gear.Has(SetBonus.ScriptGuard) && SameAsTwin(twin), "the Pavise completes the set in the core");
        Check(_setText.Text.Contains("Warden 2/2✓") && _setText.Text.Contains("Auto Guard below 50% HP"), "the sets line shows the active effect");
        Check(_heroLog.Any(l => l.Contains("Warden's Pavise")), "the log names the piece put on");
        Click(_gearButtons[(int)EquipSlot.Body]);
        await Frames(2);
        twin.Wear("herb_cloak");
        Check(_hero.Gear[EquipSlot.Body]?.Id == "herb_cloak" && SameAsTwin(twin) && _setText.Text.Contains("Sidegrade · Rest below 25% HP")
              && _gearButtons[(int)EquipSlot.Body].TooltipText.Contains("Click to wear Quilted Tunic"),
            "a sidegrade shows its perk and the earlier armor stays selectable");
        Check(GearTextFits(), "the set and sidegrade lines keep the board clear");
        await Shot("sets_day");
        // Two active sets and mixed pieces from three sets keep the same dock footprint.
        var crowded = HeroSave.FromJson(HeroSave.ToJson(_hero, 0), out _);
        foreach (var id in new[] { "outrider_sabre", "outrider_leathers" }) { crowded.Gear.Own(Items.Find(id)!); crowded.Wear(id); }
        crowded.Wear("warden_hat");
        var keep = _hero;
        _hero = crowded;
        RefreshHeroUi();
        await Frames(3);
        Check(_setText.Text.Contains("Warden 2/2✓") && _setText.Text.Contains("Outrider 2/2✓") && _setText.GetLineCount() == 2 && GearTextFits(),
            $"two full sets fit on two lines ({_setText.GetLineCount()} lines)");
        Check(_skillButtons[ActiveSkills.Slot(ActiveSkill.QuickStrike)].TooltipText.Contains("Cooldown 3s"), "Quick Strike shows Outrider's effective cooldown");
        await Shot("two_sets");
        foreach (string id in new[] { "pilgrim_cowl", "pilgrim_habit" })
        {
            crowded.Gear.Own(Items.Find(id)!);
            crowded.Wear(id);
        }
        RefreshHeroUi();
        await Frames(3);
        Check(_setText.Text.Contains("Warden 1/2") && _setText.Text.Contains("Outrider 1/2")
              && _setText.Text.Contains("Pilgrim 2/2✓") && _setText.GetLineCount() == 2 && GearTextFits(),
            "pieces from three sets show distinct progress");
        Check(_skillButtons[ActiveSkills.Slot(ActiveSkill.SecondWind)].TooltipText.Contains("Cooldown 16.2s")
              && _skillButtons[ActiveSkills.Slot(ActiveSkill.SecondWind)].TooltipText.Contains($"Recover up to {_hero.SecondWindHeal} HP"),
            "Second Wind shows Pilgrim's effective heal and cooldown");
        _hero = keep;
        RefreshHeroUi();

        // The script guards by itself with the set worn, tick for tick like the core.
        _hero.SetFoe("grey_wolf");
        twin.SetFoe("grey_wolf");
        var events = new List<CombatEvent>();
        twin.Run(AdvanceHero(400L * GameCore.Hero.TickMs), events.Add);
        Check(SameAsTwin(twin), "the board's hero with a set matches the pure core");
        Check(events.Any(e => e.Kind == CombatEventKind.SkillUsed && e.Auto) && _heroLog.Count > 0, "Warden's script guard fires during idle combat");

        // Older gear stays useful: switching back is one click and the bonus ends.
        Click(_gearButtons[(int)EquipSlot.Head]);
        await Frames(2);
        Check(_hero.Gear[EquipSlot.Head]?.Id == "hood" && !_hero.Gear.Has(SetBonus.ScriptGuard) && _setText.Text.Contains("Warden 1/2")
              && !_setText.Text.Contains("Auto Guard"),
            "the old hood goes back on and the set bonus turns off");
        twin.Wear("hood");
        Check(SameAsTwin(twin), "still in step with the core");
        _hud.ShowTab(_storesPage);
        _hud.ShowTab(_heroPage);
        Click(Find<Button>("HeroMasteryView"));
        await Frames(3);

        // ---- mastery: checkpoints, the Barracks / Academy gates, Quartermaster on the board, Rally
        UseHero(WithPool(_hero, 6_000));
        await Frames(2);
        Check(_masteryLabel.Text == "Mastery 60.0%" && _masteryBar.Value == 600, "the pool reads 60%");
        Check(CheckpointShows(MasteryCheckpoint.QuickRecovery, "Active") && CheckpointShows(MasteryCheckpoint.Quartermaster, "Active")
              && CheckpointShows(MasteryCheckpoint.Drilled, "Active"), "10, 25 and 50% are active with the default board's Barracks");
        Check(_masteryTicks[2].Color == UiTheme.Gold && _masteryTicks[3].Color != UiTheme.Gold, "ticks: 50 gold, 95 not reached");
        Check(_hero.CooldownFor(ActiveSkill.Guard) == 15, "Drilled shortens Guard's cooldown in the core");
        Check(_kingdomSources.Text.Contains("Mastery 50% Drilled · needs a working Barracks · ") && _kingdomSources.Text.Contains("open"),
            "the Kingdom view shows the Barracks gate open");
        Check(CheckpointShows(MasteryCheckpoint.Veteran, "Below threshold") && _masteryHint.Text.Contains("Next 95%")
              && DockClear(), "mastery at 60% shows the next threshold and keeps the board clear");
        await Shot("mastery_day");

        // Quartermaster (25%) feeds the board: the Farm's action recharges in 1.5 s.
        _selected = _placed.FindIndex(p => p.Node.Name == "Farm");
        _unitSelected = false;
        RefreshStoresUi();
        double pressed = Now;
        KeyPress(Key.Key5);
        await Frames(2);
        var farm = _placed[_selected].Node;
        double wait = _lastAction[farm].ReadyAt - pressed;
        Check(wait >= Mastery.QuartermasterActionSeconds - 0.01 && wait < ActionCooldown - 0.1, $"Quartermaster: building actions recharge in 1.5 s ({wait:0.00}s)");

        // A damaged Barracks closes the 50% gate (reached but off); repaired, it opens again.
        _selected = _placed.FindIndex(p => p.Node.Name == "Barracks");
        var barracks = _placed[_selected].Node;
        Wear.Apply(barracks, WearStage.Damaged);
        PublishKingdom();
        _hud.ShowTab(_heroPage);
        await Frames(2);
        Check(_hero.MasteryReached(MasteryCheckpoint.Drilled) && !_hero.MasteryOn(MasteryCheckpoint.Drilled)
              && CheckpointShows(MasteryCheckpoint.Drilled, "Needs a working Barracks") && _masteryTicks[2].Color == GameHud.SpendColor,
            "a damaged Barracks: 50% reached but off, shown in amber");
        Check(_hero.CooldownFor(ActiveSkill.Guard) == 20 && _kingdomSources.Text.Contains("closed"), "Drilled is off in the core and the Kingdom view");
        Wear.Apply(barracks, WearStage.Clean);
        PublishKingdom();
        await Frames(2);
        Check(_hero.MasteryOn(MasteryCheckpoint.Drilled), "repaired, Drilled is back on");

        // Rally: spends 10% and drops below 50%, turning Drilled off; the core agrees.
        UseHero(WithPool(_hero, 5_300));
        _hud.ShowTab(_heroPage);
        Click(Find<Button>("HeroCombatView"));
        await Frames(2);
        while (!_hero.FoePresent) AdvanceHero(GameCore.Hero.TickMs);
        KeyPress(Key.Key8);
        await Frames(1);
        AdvanceHero(GameCore.Hero.TickMs);
        Check(_hero.Cooldown(ActiveSkill.Guard) > 0, "Guard is cooling down");
        Check(OverlayClear(), "the skill overlay still clears the board and the dock");
        var rallyTwin = HeroSave.FromJson(HeroSave.ToJson(_hero, 0), out _);
        Click(Find<Button>("HeroMasteryView"));
        await Frames(2);
        Check(!_rallyButton.Disabled, "Rally is ready with a skill cooling down");
        long before = _hero.MasteryPool;
        int routed = _keysRouted;
        KeyPress(Key.Key0);
        await Frames(2);
        rallyTwin.Rally();
        Check(_keysRouted == routed + 1 && _hero.MasteryPool == before - Mastery.RallyCost && _hero.Cooldown(ActiveSkill.Guard) == 0 && SameAsTwin(rallyTwin),
            "0 rallies: every skill ready, 10% spent, as in the core");
        Check(!_hero.MasteryOn(MasteryCheckpoint.Drilled) && _heroLog.Any(l => l.Contains("fell below 50%"))
              && CheckpointShows(MasteryCheckpoint.Drilled, "Below threshold")
              && _skillButtons[ActiveSkills.Slot(ActiveSkill.Guard)].TooltipText.Contains("Cooldown 12s"), "dropping below 50% clears the Drilled cooldown");
        Check(_rallyButton.Disabled, "Rally waits again");

        // Veteran (95%) needs a clean Academy; a worn one leaves it reached but off.
        UseHero(WithPool(_hero, 9_700));
        await Frames(2);
        Check(CheckpointShows(MasteryCheckpoint.Veteran, "Active") && _masteryLabel.Text == "Mastery 97.0%", "95% with a clean Academy: Veteran on");
        var academy = _placed.First(p => p.Node.Name == "Academy").Node;
        Wear.Apply(academy, WearStage.Worn);
        PublishKingdom();
        await Frames(2);
        Check(!_hero.MasteryOn(MasteryCheckpoint.Veteran) && CheckpointShows(MasteryCheckpoint.Veteran, "Needs a clean Academy"), "a worn Academy: Veteran off");
        _sky.JumpTo(DayPhase.Night);
        _sky.SetWeather(Weather.Snow);
        await Frames(4);
        Check(DockClear(), "the Mastery view clears the board at night");
        await Shot("mastery_night");
        Click(Find<Button>("HeroSkillsView"));
        await Frames(3);
        Check(GearTextFits(), "Skills & gear clears the board at night");
        await Shot("sets_night");
        Wear.Apply(academy, WearStage.Clean);
        PublishKingdom();

        // ---- save round trip keeps the stash, the worn set and the pool
        Check(SaveHero(UnixMsNow()), "save the hero");
        string json = System.IO.File.ReadAllText(HeroFileOnDisk);
        Check(json.Contains("\"stash\"") && json.Contains("warden_pavise") && json.Contains("\"masteryPool\": 9700") && json.Contains($"\"version\": {HeroSave.Version}") && json.Contains("\"clockUnixMs\""),
            "hero.json holds the stash, the pool and the hero's clock");
        Check(LoadHero(UnixMsNow()) && _hero.Gear.Owns("warden_hat") && _hero.MasteryPool >= 9_700, "loading restores them");
        CloseHeroSummary();
        await Frames(2);
        _sky.JumpTo(DayPhase.Day);
        _sky.SetWeather(Weather.Clear);
        await Frames(4);

        // ---- the rest still works: free tiles, skills, offline switch, expeditions, staff tools, keys
        foreach (var (row, col) in new[] { (3, 3), (3, 4), (5, 0), (5, 2), (5, 3), (5, 4) })
            Check(PlacementTileAt(Screen(TileCenter(row, col)), out int r, out int c) && (row, col) == (r, c),
                $"free tile {TileName(row, col)} is reachable with Skills & gear open");
        Click(Find<Button>("HeroCombatView"));
        await Frames(2);
        Check(_skillOverlay.Visible && _skillButtons.Length == 3 && OverlayClear(), "the combat overlay is still there");
        bool offline = _hero.OfflineCombat;
        Click(_offlineToggle);
        await Frames(2);
        Check(_hero.OfflineCombat != offline, "the Offline combat switch still flips");
        Click(_offlineToggle);
        await Frames(2);
        while (_hero.ExpeditionOut) AdvanceHero(GameCore.Hero.TickMs);
        Check(SendExpedition() && _hero.ExpeditionOut, "expeditions still set out");
        Click(Find<Button>("HeroKingdomView"));
        await Frames(2);
        Check(_kingdomView.Visible && _kingdomTotal.Text.Contains("Skill XP") && DockClear(), "the Kingdom view still reads the board");
        foreach (var key in new[] { Key.Tab, Key.Q, Key.E, Key.Home, Key.Key7, Key.Key0 })
        {
            int before2 = _keysRouted;
            KeyPress(key);
            await Frames(1);
            Check(_keysRouted == before2 + 1, $"shortcut {key} still reaches the board");
        }
        _hud.ShowTab(_storesPage);
        await Frames(1);
        Check(_storesPage.Visible, "other tabs still open");
        if (System.IO.File.Exists(HeroFileOnDisk)) System.IO.File.Delete(HeroFileOnDisk);

        GD.Print(passed ? "Gear check passed" : "Gear check FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
