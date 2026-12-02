using Godot;

namespace SecondCrownShell;

/// <summary>
/// Combat previews a background and shows planned features. Check sign-in uses the login token to ask the server
/// about the account. Selecting a backdrop changes only the local preview.
/// </summary>
public partial class CombatPanel : PlaceholderPanel
{
    private Button _forest, _mountain, _refresh;
    private Label _zone, _confirmed, _readStatus;

    public CombatPanel() : base("Combat", "Preview a zone while combat is in development.",
        new[] { ("Hero", "Attack, Strength, Defence, Hitpoints"), ("Expeditions", "Timed trips on the server clock"), ("Raids", "Asynchronous raids on other holds") }) { }

    protected override string Note => "";

    public static string ZoneName(BackdropZone zone) => zone == BackdropZone.Mountain ? "Mountain pass" : "Forest";

    protected override void Build()
    {
        var (card, body) = Card("Zone preview");
        card.Name = "CombatStatus";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(card);

        var head = ShellTheme.RowBox(10);
        _zone = ShellTheme.Text("", "Value");
        _zone.Name = "CombatZone";
        _zone.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _zone.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(_zone);
        var row = ShellTheme.RowBox(8);
        row.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var group = new ButtonGroup();
        _forest = ShellTheme.Btn("Forest", () => SetZone(BackdropZone.Forest), "ZoneButton", "Preview the forest backdrop");
        _mountain = ShellTheme.Btn("Mountain pass", () => SetZone(BackdropZone.Mountain), "ZoneButton", "Preview the mountain pass backdrop");
        _forest.Name = "ZoneForest";
        _mountain.Name = "ZoneMountain";
        foreach (var b in new[] { _forest, _mountain })
        {
            b.ToggleMode = true;
            b.ButtonGroup = group;
            b.CustomMinimumSize = new Vector2(130f, 38f);
            row.AddChild(b);
        }
        head.AddChild(row);
        body.AddChild(head);

        body.AddChild(new HSeparator());
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "CombatConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshCombat(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "CombatRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        body.AddChild(foot);

        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "CombatReadStatus";
        body.AddChild(_readStatus);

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
        _forest.SetPressedNoSignal(zone == BackdropZone.Forest);
        _mountain.SetPressedNoSignal(zone == BackdropZone.Mountain);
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
        _confirmed.Text = v.HasView
            ? $"Sign-in confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Last sign-in check · —";
        var last = Shell.LastCombatRead;
        _readStatus.ThemeTypeVariation = Shell.CombatRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.CombatRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
