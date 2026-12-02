using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Combat: a grid of zone cards (Forest, Mountain pass), each with a living <see cref="ZoneIcon"/>, the zone name, a
/// short description, a status line and a Preview button. Preview changes only the local background.
/// The sign-in status lines come only from <see cref="CombatView"/>,
/// which a confirmed read-only <c>GET /me</c> with the login token fills ("Refresh status" here and in the bottom bar).
/// The panel keeps its last confirmed status while the request runs and if it fails.
/// </summary>
public partial class CombatPanel : PlaceholderPanel
{
    /// <summary>The zones shown as cards, in grid order, with a one-line description.</summary>
    public static readonly (BackdropZone Zone, string Blurb)[] Zones =
    {
        (BackdropZone.Forest, "Pine trails and campfires under the canopy."),
        (BackdropZone.Mountain, "Snowy peaks and a high switchback pass."),
    };

    private sealed class ZoneUi
    {
        public PanelContainer Box;
        public Label Status;
        public Button Select;
    }

    private readonly Dictionary<BackdropZone, ZoneUi> _cards = new();
    private Button _refresh;
    private Label _readStatus;

    public CombatPanel() : base("Combat", "Choose a zone to preview its scenery.",
        new[] { ("Hero", "Attack, Strength, Defence, Hitpoints"), ("Expeditions", "Timed trips on the server clock"), ("Raids", "Asynchronous raids on other holds") }) { }

    protected override string Note => "";

    public static string ZoneName(BackdropZone zone) => zone == BackdropZone.Mountain ? "Mountain pass" : "Forest";

    /// <summary>A zone card's status line for the given confirmed view (never for a pending or failed read).</summary>
    public static string StatusLine(CombatView v) =>
        v.HasView ? $"Sign-in confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Sign-in not checked yet";

    protected override void Build()
    {
        // ---- zone cards
        var grid = new GridContainer { Name = "CombatZones", Columns = Zones.Length, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        AddChild(grid);
        var group = new ButtonGroup();
        foreach (var (zone, blurb) in Zones) grid.AddChild(ZoneCard(zone, blurb, group));

        // ---- account check
        var (card, body) = Card("Account check");
        card.Name = "CombatStatus";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(card);

        var foot = ShellTheme.RowBox(10);
        var note = ShellTheme.Text("Refresh status verifies your sign-in. Zone previews are available locally.", "Dim", wrap: true);
        note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(note);
        _refresh = ShellTheme.Btn("Refresh status", () => _ = Shell.RefreshCombat(), "Primary",
            "Verify your sign-in with the server");
        _refresh.Name = "CombatRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        body.AddChild(foot);

        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "CombatReadStatus";
        body.AddChild(_readStatus);

        base.Build();
    }

    private Control ZoneCard(BackdropZone zone, string blurb, ButtonGroup group)
    {
        string name = ZoneName(zone);
        var box = new PanelContainer
        {
            Name = "ZoneCard_" + zone,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = blurb,
        };
        var row = ShellTheme.RowBox(12);
        row.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(row);
        row.AddChild(new ZoneIcon(zone) { Name = "ZoneIcon_" + zone, Mode = () => Shell.App.Mode });

        var col = ShellTheme.Column(5);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);

        var title = ShellTheme.Text(name, "TechTitle");
        title.Name = "ZoneName_" + zone;
        col.AddChild(title);
        var about = ShellTheme.Text(blurb, "Dim", wrap: true);
        col.AddChild(about);
        var status = ShellTheme.Text("", "Dim", wrap: true);
        status.Name = "ZoneStatus_" + zone;
        col.AddChild(status);
        foreach (var l in new Control[] { title, about, status }) l.MouseFilter = MouseFilterEnum.Ignore;

        var select = ShellTheme.Btn("Preview", () => SetZone(zone), "ZoneButton", $"Preview the {name.ToLowerInvariant()} backdrop");
        // Keep the original button names so the zone switch stays addressable.
        select.Name = zone == BackdropZone.Mountain ? "ZoneMountain" : "ZoneForest";
        select.ToggleMode = true;
        select.ButtonGroup = group;
        select.CustomMinimumSize = new Vector2(116f, 34f);
        select.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        col.AddChild(select);

        _cards[zone] = new ZoneUi { Box = box, Status = status, Select = select };
        return box;
    }

    /// <summary>Changes the local background and card selection.</summary>
    private void SetZone(BackdropZone zone)
    {
        Shell.App.SetScene(BackdropScene.Combat, zone);
        ShowZone();
    }

    private void ShowZone()
    {
        var zone = Shell.App.Backdrop.Zone;
        foreach (var (z, ui) in _cards)
        {
            bool on = z == zone;
            ui.Select.SetPressedNoSignal(on);
            ui.Select.Text = on ? "Previewing" : "Preview";
            ui.Box.ThemeTypeVariation = on ? "CardSelected" : "Card";
        }
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        ShowZone();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Combat;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.CombatRefreshing ? "Refreshing…" : "Refresh status";
        string line = StatusLine(v);
        foreach (var ui in _cards.Values)
        {
            ui.Status.Text = line;
            ui.Status.ThemeTypeVariation = v.HasView ? "Good" : "Dim";
        }
        var last = Shell.LastCombatRead;
        _readStatus.ThemeTypeVariation = Shell.CombatRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.CombatRefreshing ? "Checking sign-in with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
