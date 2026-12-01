using Godot;

namespace SecondCrownShell;

/// <summary>
/// Combat placeholder, plus a zone preview for its living background. The zone is only a look for now: there are no
/// combat zones on the server yet, so the choice is not saved and nothing is sent anywhere.
/// </summary>
public partial class CombatPanel : PlaceholderPanel
{
    private Button _forest, _mountain;

    public CombatPanel() : base("Combat", "Hero fights, expeditions and raids will live here.",
        new[] { ("Hero", "Attack, Strength, Defence, Hitpoints"), ("Expeditions", "Timed trips on the server clock"), ("Raids", "Asynchronous raids on other holds") }) { }

    protected override void Build()
    {
        base.Build();
        var (card, body) = Card("Zone background");
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(card);
        var row = ShellTheme.RowBox(8);
        var group = new ButtonGroup();
        _forest = ShellTheme.Btn("Forest", () => Shell.App.SetScene(BackdropScene.Combat, BackdropZone.Forest), tooltip: "Preview the forest zone");
        _mountain = ShellTheme.Btn("Mountain pass", () => Shell.App.SetScene(BackdropScene.Combat, BackdropZone.Mountain), tooltip: "Preview the mountain zone");
        _forest.Name = "ZoneForest";
        _mountain.Name = "ZoneMountain";
        foreach (var b in new[] { _forest, _mountain })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.CustomMinimumSize = new Vector2(140f, 34f);
            row.AddChild(b);
        }
        body.AddChild(row);
        body.AddChild(ShellTheme.Text("Preview only. The background will follow the zone you fight in once combat exists.", "Dim", wrap: true));
    }

    public override void OnShown()
    {
        base.OnShown();
        (Shell.App.Backdrop.Zone == BackdropZone.Mountain ? _mountain : _forest).SetPressedNoSignal(true);
    }
}
