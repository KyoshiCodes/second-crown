using Godot;

namespace SecondCrownShell;

/// <summary>
/// Combat: the current zone, a short fight status and the zone switcher for the living background, above the planned
/// features. The zone is only a look for now: there are no combat zones on the server yet, so switching is not saved
/// and sends nothing. "Refresh status" (here and in the bottom bar) runs the read-only GET /me with the login token
/// (<see cref="AppShell.RefreshCombat"/>); the status line changes only after a confirmed reply
/// (<see cref="CombatView.Apply"/>).
/// </summary>
public partial class CombatPanel : PlaceholderPanel
{
    private Button _forest, _mountain, _refresh;
    private Label _zone, _fight, _confirmed, _readStatus;

    public CombatPanel() : base("Combat", "Hero fights, expeditions and raids will live here.",
        new[] { ("Hero", "Attack, Strength, Defence, Hitpoints"), ("Expeditions", "Timed trips on the server clock"), ("Raids", "Asynchronous raids on other holds") }) { }

    protected override string Note => "Planned only: these are not on the server yet.";

    public static string ZoneName(BackdropZone zone) => zone == BackdropZone.Mountain ? "Mountain pass" : "Forest";

    protected override void Build()
    {
        var (card, body) = Card("");
        card.Name = "CombatStatus";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(card);

        var head = ShellTheme.RowBox(10);
        var zoneCol = ShellTheme.Column(0);
        zoneCol.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        zoneCol.AddChild(ShellTheme.Text("Current zone", "Dim"));
        _zone = ShellTheme.Text("", "Value");
        _zone.Name = "CombatZone";
        zoneCol.AddChild(_zone);
        head.AddChild(zoneCol);
        var row = ShellTheme.RowBox(8);
        row.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var group = new ButtonGroup();
        _forest = ShellTheme.Btn("Forest", () => SetZone(BackdropZone.Forest), tooltip: "Show the forest zone (look only, not saved)");
        _mountain = ShellTheme.Btn("Mountain pass", () => SetZone(BackdropZone.Mountain), tooltip: "Show the mountain zone (look only, not saved)");
        _forest.Name = "ZoneForest";
        _mountain.Name = "ZoneMountain";
        foreach (var b in new[] { _forest, _mountain })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.CustomMinimumSize = new Vector2(130f, 34f);
            row.AddChild(b);
        }
        head.AddChild(row);
        body.AddChild(head);

        body.AddChild(new HSeparator());
        _fight = ShellTheme.Text("", "Subheading", wrap: true);
        _fight.Name = "CombatFight";
        body.AddChild(_fight);
        _confirmed = ShellTheme.Text("", "Dim");
        _confirmed.Name = "CombatConfirmed";
        body.AddChild(_confirmed);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "CombatReadStatus";
        body.AddChild(_readStatus);
        var foot = ShellTheme.RowBox(10);
        _refresh = ShellTheme.Btn("Refresh status", () => _ = Shell.RefreshCombat(), "Primary",
            "Ask the server to confirm your combat status");
        _refresh.Name = "CombatRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        foot.AddChild(_refresh);
        var hint = ShellTheme.Text("The zone switch only changes the background. It is not saved and sends nothing.", "Dim", wrap: true);
        hint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hint.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(hint);
        body.AddChild(foot);

        base.Build();
    }

    /// <summary>Purely visual: changes the living background and the zone label. No request, no confirmed state.</summary>
    private void SetZone(BackdropZone zone)
    {
        Shell.App.SetScene(BackdropScene.Combat, zone);
        ShowZone();
    }

    private void ShowZone()
    {
        var zone = Shell.App.Backdrop.Zone;
        _zone.Text = ZoneName(zone);
        (zone == BackdropZone.Mountain ? _mountain : _forest).SetPressedNoSignal(true);
        (zone == BackdropZone.Mountain ? _forest : _mountain).SetPressedNoSignal(false);
    }

    public override void OnShown()
    {
        base.OnShown();
        ShowZone();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Combat;
        _refresh.Disabled = Shell.Busy;
        _fight.Text = v.HasView ? "No fight in progress." : Shell.CombatRefreshing ? "Asking the server…" : "Status not confirmed yet.";
        _confirmed.Text = v.HasView
            ? $"Server confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}. Combat is not on the server yet."
            : "Press Refresh status to confirm with the server.";
        var last = Shell.LastCombatRead;
        _readStatus.Text = !Shell.CombatRefreshing && last is { IsOk: false }
            ? last.Message + (v.HasView ? " Showing the last confirmed status." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
