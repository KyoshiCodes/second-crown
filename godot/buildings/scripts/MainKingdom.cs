using System.Collections.Generic;
using System.Linq;
using GameCore;
using Godot;

namespace SecondCrownBuildings;

/// <summary>
/// Kingdom → hero (partial <see cref="Main"/>). The board reads its own building layout into a
/// <see cref="KingdomModifierSnapshot"/> (pure C#, godot/core/Game.Core/Kingdom.cs) and publishes it to the hero with
/// <see cref="GameCore.Hero.SetKingdom"/>. That is the only way the board reaches the character: it never changes
/// skills, gear, hp or gold itself. The core applies the snapshot inside its tick (xp bonus, combat stats, max hp,
/// offline cap, expedition length).
///
///   Guild      the local guild kingdom's snapshot (MainGuild) is added with KingdomModifierSnapshot.Combine before
///              publishing; its part is listed first in Hero ▸ Kingdom, in teal.
///   Read       every 0.25 s: each placed building → (kind, Ready / Worn / Damaged / Building). Construction sites and
///              damaged buildings give nothing, worn ones half. A new snapshot is published only when it differs.
///   Show       Hero ▸ Kingdom: the total effect, one line per contributing building, and the expedition.
///   Expedition the active interaction: Barracks or Gate Selected card (5) or Hero ▸ Kingdom ▸ Send expedition asks the
///              core to start one; it comes back through the core's tick with xp, gold and sometimes gear.
/// </summary>
public partial class Main
{
    private const float KingdomEvery = 0.25f;

    private float _kingdomTimer;
    private string _kingdomKey = "";
    private bool _kingdomAnnounce;     // log changes only after the first publish for this hero
    private int _kingdomPublishes;

    private VBoxContainer _kingdomView;
    private RichTextLabel _kingdomTotal, _kingdomSources;
    private Button _expeditionButton;
    private ProgressBar _expeditionBar;
    private Label _expeditionLabel;
    private int? _lastExpeditionGold;

    // ---------------------------------------------------------------- read and publish

    /// <summary>How one placed building stands for the snapshot.</summary>
    private BuildingState KingdomState(Node3D b)
    {
        if (_sites.ContainsKey(b)) return BuildingState.Building;
        return Wear.Get(b) switch
        {
            WearStage.Damaged => BuildingState.Damaged,
            WearStage.Worn => BuildingState.Worn,
            _ => BuildingState.Ready,
        };
    }

    /// <summary>The board's current layout as a snapshot (reads only; publishes nothing).</summary>
    private KingdomModifierSnapshot ReadKingdom() => KingdomModifierSnapshot.FromBuildings(
        _placed.Where(p => IsInstanceValid(p.Node))
            .OrderBy(p => p.Row).ThenBy(p => p.Col)
            .Select(p => new KingdomBuilding(p.Node.Name, KingdomState(p.Node))));

    private static string SourcesKey(KingdomModifierSnapshot k) => string.Join("|", k.Sources.Select(s => $"{s.Kind}:{s.State}"));

    /// <summary>Called every frame from _Process (also in batch runs, so the Selected card and Hero tab agree).</summary>
    private void UpdateKingdom(double delta)
    {
        _kingdomTimer -= (float)delta;
        if (_kingdomTimer > 0f) return;
        _kingdomTimer = KingdomEvery;
        PublishKingdom();
    }

    /// <summary>
    /// Reads the board and hands the snapshot to the hero when anything changed (or <paramref name="force"/>).
    /// Returns true when a snapshot was published.
    /// </summary>
    private bool PublishKingdom(bool force = false)
    {
        if (_hero == null) return false;
        // The board's own snapshot plus claimed research (MainResearch) plus the guild kingdom's (MainGuild); the hero
        // only ever sees the combined one.
        var snap = KingdomModifierSnapshot.Combine(KingdomModifierSnapshot.WithResearch(ReadKingdom(), ResearchSnapshot()), GuildSnapshot());
        string key = SourcesKey(snap) + (snap.Guild == null ? "" : "#" + SourcesKey(snap.Guild))
            + (_research == null ? "" : "@" + string.Join(",", _research.Completed));
        bool effectChanged = !snap.SameEffect(_hero.Kingdom);
        if (!force && !effectChanged && key == _kingdomKey) return false;
        _hero.SetKingdom(snap);
        _kingdomKey = key;
        _kingdomPublishes++;
        if (effectChanged && _kingdomAnnounce)
            AddHeroLog($"[color=#{UiTheme.Hex(UiTheme.Dim)}]Kingdom: {snap.EffectText()}.[/color]");
        _kingdomAnnounce = true;
        RefreshHeroUi();
        return true;
    }

    /// <summary>A freshly made or loaded hero: the next publish sets its kingdom quietly.</summary>
    private void ResetKingdomFor(GameCore.Hero hero)
    {
        _kingdomAnnounce = false;
        _kingdomKey = "";
        _lastExpeditionGold = null;
        if (hero == _hero) PublishKingdom(force: true);
    }

    // ---------------------------------------------------------------- expedition

    private static string TripTime(int ticks) => $"{(ticks * GameCore.Hero.TickMs + 999) / 1000}s";

    /// <summary>Why no expedition can set out right now (null when one can).</summary>
    private string ExpeditionBlock()
    {
        if (_hero == null) return "No hero yet.";
        if (_hero.ExpeditionOut) return $"Party out · {TimerCaption(_hero.ExpeditionTrip)}";
        if (!_hero.Kingdom.ExpeditionsOpen) return "Needs a working Barracks or Gate";
        return null;
    }

    /// <summary>Asks the core to send an expedition (the board passes the request on; the core decides).</summary>
    private bool SendExpedition()
    {
        if (_hero == null) return false;
        PublishKingdom(); // the very latest layout decides whether the gates are open
        bool ok = _hero.StartExpedition(ClockNow, OnHeroEvent);
        RefreshHeroUi();
        return ok;
    }

    private void OnExpeditionButton()
    {
        if (!SendExpedition()) _hud.Toast("No expedition", ExpeditionBlock() ?? "", false);
    }

    // ---------------------------------------------------------------- Hero ▸ Kingdom view

    /// <summary>Builds the Kingdom view inside the Hero page (called from BuildHeroUi).</summary>
    private VBoxContainer BuildKingdomView()
    {
        var view = _kingdomView = new VBoxContainer { Name = "HeroKingdom", Visible = false };

        _kingdomTotal = HeroText("KingdomTotal", 0f);
        _kingdomTotal.FitContent = true;
        view.AddChild(_kingdomTotal);
        view.AddChild(new HSeparator());

        _kingdomSources = HeroText("KingdomSources", 38f);
        _kingdomSources.ScrollActive = true;
        _kingdomSources.MouseFilter = Control.MouseFilterEnum.Stop;
        _kingdomSources.MouseForcePassScrollEvents = false;
        _kingdomSources.GetVScrollBar().FocusMode = Control.FocusModeEnum.None;
        view.AddChild(_kingdomSources);

        var row = GameHud.Row(view);
        row.AddThemeConstantOverride("separation", 6);
        _expeditionButton = Btn(row, OnExpeditionButton, "button only", "Send expedition");
        _expeditionButton.Name = "HeroExpedition";
        _expeditionButton.Alignment = HorizontalAlignment.Center;
        _expeditionButton.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        _expeditionButton.CustomMinimumSize = new Vector2(134f, 0f);
        UiTheme.AccentButton(_expeditionButton);
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 1);
        row.AddChild(cell);
        _expeditionLabel = UiTheme.Caption("", UiTheme.Small);
        _expeditionLabel.ClipText = true;
        _expeditionLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _expeditionLabel.MouseFilter = Control.MouseFilterEnum.Pass;
        cell.AddChild(_expeditionLabel);
        _expeditionBar = Bar(UiTheme.Gold, 6f);
        cell.AddChild(_expeditionBar);
        return view;
    }

    /// <summary>Called from RefreshHeroUi.</summary>
    private void RefreshKingdomUi()
    {
        if (_kingdomTotal == null || _hero == null) return;
        var k = _hero.Kingdom;
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim);
        string amber = UiTheme.Hex(GameHud.SpendColor), red = UiTheme.Hex(GameHud.RefuseColor);
        string Bonus(string label, string value) => $"{label} [color=#{gold}][b]{value}[/b][/color]";
        string offline = Bonus("Offline limit", OfflineSummary.Duration(_hero.OfflineCapMs));
        if (k.ExpeditionTicksSaved > 0) offline += $"  ·  {Bonus("Trips", $"−{TripTime(k.ExpeditionTicksSaved)}")}";
        string modifierText = k.IsEmpty
            ? $"[color=#{dim}]No kingdom bonuses[/color]\n{offline}"
            : $"{Bonus("Skill XP", $"+{k.XpBonusPercent}%")}  ·  {Bonus("Max HP", $"+{k.MaxHpBonus}")}\n" +
              $"{Bonus("Attack", $"+{k.AttackBonus}")}  ·  {Bonus("Strength", $"+{k.StrengthBonus}")}  ·  {Bonus("Defence", $"+{k.DefenceBonus}")}\n{offline}";
        if (_kingdomTotal.Text != modifierText) _kingdomTotal.Text = modifierText;
        _kingdomTotal.TooltipText = (k.Guild is { IsEmpty: false } gp
            ? $"Totals include your guild: {gp.EffectText()}" : "Totals come from your board" + (k.Guild != null ? " (no guild bonus yet)" : ""))
            + (k.Research is { IsEmpty: false } rp ? $"\nResearch adds: {ResearchEffectText(rp)}" : "");
        var lines = new List<string>();
        foreach (var s in k.Sources.OrderBy(s => s.State).ThenBy(s => s.Kind, System.StringComparer.Ordinal))
        {
            string name = BuildingFactory.Display(s.Kind);
            lines.Add(s.State switch
            {
                BuildingState.Worn => $"{name} · {s.Effect} [color=#{amber}](worn)[/color]",
                BuildingState.Damaged => $"[color=#{dim}]{name}[/color] · [color=#{red}]damaged, inactive[/color]",
                BuildingState.Building => $"[color=#{dim}]{name}[/color] · [color=#{amber}]under construction[/color]",
                _ => $"{name} · [color=#{gold}]{s.Effect}[/color]",
            });
        }
        string text = lines.Count == 0 ? $"[color=#{dim}]No modifier sources on the board.[/color]" : string.Join("\n", lines);
        if (k.Guild is { } guild)
        {
            // Guild first (it is the newer, easily missed part): its total, then one line per finished hall.
            string teal = GuildHex;
            var g = new List<string>
            {
                guild.IsEmpty
                    ? $"[color=#{teal}]Guild bonus · Finish a hall[/color]"
                    : $"[color=#{teal}][b]Guild bonus[/b] · {guild.EffectText()}[/color]",
            };
            foreach (var s in guild.Sources)
                g.Add(s.State == BuildingState.Building
                    ? $"[color=#{dim}]{s.Kind}[/color] · [color=#{amber}]under construction[/color]"
                    : $"{s.Kind} · [color=#{teal}]{s.Effect}[/color]");
            text = string.Join("\n", g) + "\n[b]Personal hold[/b]\n" + text;
        }
        if (k.Research is { IsEmpty: false } research)
            text = $"[color=#{ResearchHex}][b]Research[/b] · {ResearchEffectText(research)}[/color]\n" + text; // MainResearch
        text += "\n" + KingdomMasteryLines(k); // MainGear: the Barracks / Academy gates on the mastery pool
        if (_kingdomSources.Text != text) _kingdomSources.Text = text;
        RefreshExpeditionTimer();
    }

    private void RefreshExpeditionTimer()
    {
        var k = _hero.Kingdom;
        int length = Expedition.Ticks(k);
        if (_hero.ExpeditionOut)
        {
            _expeditionButton.Text = "Party out";
            _expeditionButton.Disabled = true;
            // The trip counts down on the shared real-time clock from its absolute return time.
            _expeditionLabel.Text = TimerCaption(_hero.ExpeditionTrip);
            _expeditionBar.Value = _hero.ExpeditionTrip.Permille(ClockNow);
        }
        else
        {
            _expeditionButton.Text = "Send expedition";
            _expeditionButton.Disabled = !k.ExpeditionsOpen;
            _expeditionLabel.Text = !k.ExpeditionsOpen ? "Needs Barracks or Gate"
                : _lastExpeditionGold is int goldReturned ? $"Returned · +{goldReturned} Gold" : $"{TripTime(length)} · XP + Gold";
            _expeditionBar.Value = k.ExpeditionsOpen && _lastExpeditionGold.HasValue ? 1000 : 0;
        }
        bool highlighted = _hero.ExpeditionOut || (k.ExpeditionsOpen && _lastExpeditionGold.HasValue);
        _expeditionLabel.AddThemeColorOverride("font_color", highlighted ? UiTheme.Gold : UiTheme.Text);
        _expeditionButton.TooltipText = _hero.ExpeditionOut
            ? $"{_expeditionLabel.Text}\n{LocalDeadline(_hero.ExpeditionTrip.EndUnixMs)}"
            : k.ExpeditionsOpen
            ? $"Trip time {TripTime(length)} · {_hero.Expeditions} returned\nRewards: training XP, Vitality XP, Gold and sometimes gear."
            : "Repair or build a Barracks or the Gate to send expeditions.";
        _expeditionLabel.TooltipText = _expeditionButton.TooltipText;
    }
}
