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
        var snap = ReadKingdom();
        string key = SourcesKey(snap);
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
        if (hero == _hero) PublishKingdom(force: true);
    }

    // ---------------------------------------------------------------- expedition

    private static string TripTime(int ticks) => $"{(ticks * GameCore.Hero.TickMs + 999) / 1000}s";

    /// <summary>Why no expedition can set out right now (null when one can).</summary>
    private string ExpeditionBlock()
    {
        if (_hero == null) return "No hero yet.";
        if (_hero.ExpeditionOut) return $"Expedition out · back in {TripTime(_hero.ExpeditionWait)}";
        if (!_hero.Kingdom.ExpeditionsOpen) return "Needs a working Barracks or Gate";
        return null;
    }

    /// <summary>Asks the core to send an expedition (the board passes the request on; the core decides).</summary>
    private bool SendExpedition()
    {
        if (_hero == null) return false;
        PublishKingdom(); // the very latest layout decides whether the gates are open
        bool ok = _hero.StartExpedition(OnHeroEvent);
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
        var cell = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        cell.AddThemeConstantOverride("separation", 1);
        row.AddChild(cell);
        _expeditionLabel = UiTheme.Caption("", UiTheme.Small);
        _expeditionLabel.ClipText = true;
        _expeditionLabel.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        cell.AddChild(_expeditionLabel);
        _expeditionBar = Bar(UiTheme.Gold, 6f);
        cell.AddChild(_expeditionBar);
        return view;
    }

    private static string StateWord(BuildingState s) => s switch
    {
        BuildingState.Worn => "worn, half",
        BuildingState.Damaged => "damaged",
        BuildingState.Building => "being built",
        _ => "",
    };

    /// <summary>Called from RefreshHeroUi.</summary>
    private void RefreshKingdomUi()
    {
        if (_kingdomTotal == null || _hero == null) return;
        var k = _hero.Kingdom;
        string gold = UiTheme.Hex(UiTheme.Gold), dim = UiTheme.Hex(UiTheme.Dim);
        _kingdomTotal.Text = k.IsEmpty
            ? $"[color=#{dim}]No kingdom bonuses · repair or build an Academy, Barracks …[/color]"
            : $"[color=#{gold}][b]Kingdom[/b] {k.EffectText()}[/color]";
        var lines = new List<string>();
        foreach (var s in k.Sources)
        {
            string name = BuildingFactory.Display(s.Kind);
            string state = StateWord(s.State);
            lines.Add(s.Effect == "nothing"
                ? $"[color=#{dim}]{name} · {state}: nothing[/color]"
                : $"{name} · {s.Effect}{(state.Length > 0 ? $" [color=#{dim}]({state})[/color]" : "")}");
        }
        string text = lines.Count == 0 ? $"[color=#{dim}]No building on the board gives the hero anything.[/color]" : string.Join("\n", lines);
        if (_kingdomSources.Text != text) _kingdomSources.Text = text;

        int length = Expedition.Ticks(k);
        if (_hero.ExpeditionOut)
        {
            _expeditionButton.Text = "Out";
            _expeditionButton.Disabled = true;
            _expeditionLabel.Text = $"Expedition back in {TripTime(_hero.ExpeditionWait)}";
            int total = System.Math.Max(1, _hero.ExpeditionLength);
            _expeditionBar.Value = (total - _hero.ExpeditionWait) * 1000 / total;
        }
        else
        {
            _expeditionButton.Text = "Send expedition";
            _expeditionButton.Disabled = !k.ExpeditionsOpen;
            _expeditionLabel.Text = k.ExpeditionsOpen
                ? $"{TripTime(length)} · xp + gold · {_hero.Expeditions} back"
                : "Needs Barracks or Gate";
            _expeditionBar.Value = 0;
        }
        _expeditionButton.TooltipText = k.ExpeditionsOpen
            ? $"Send a party out from the Barracks or Gate ({TripTime(length)}). It returns with xp for the trained style, half as much Vitality, gold and sometimes gear."
            : "Repair or build a Barracks or the Gate to send expeditions.";
    }
}
