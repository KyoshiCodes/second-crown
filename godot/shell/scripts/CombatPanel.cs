using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Combat, top to bottom:
///   · Account check — the last confirmed sign-in time and "Check sign-in".
///   · Zone cards (Forest, Mountain pass) — a living <see cref="ZoneIcon"/>, the zone name, a short description
///     and a Preview button. Preview changes only the local background.
///   · Fight cards (Training duel, Hold defence, Banner raid) — a living <see cref="CombatIcon"/> (sword, shield,
///     banner), the fight name, a short description and a "Soon" status chip. Fights are not open yet; nothing here
///     sends a fight request.
/// The account check uses <see cref="CombatView"/> and a confirmed read-only <c>GET /me</c> with the login token.
/// Pending and failed checks preserve the last confirmed time. Zone descriptions and fight availability stay fixed.
/// </summary>
public partial class CombatPanel : ShellPanel
{
    public const float FightIconEdge = 56f;

    /// <summary>The zones shown as cards, in grid order, with a one-line description.</summary>
    public static readonly (BackdropZone Zone, string Blurb)[] Zones =
    {
        (BackdropZone.Forest, "Pine trails and campfires under the canopy."),
        (BackdropZone.Mountain, "Snowy peaks and a high switchback pass."),
    };

    /// <summary>The fight cards in display order: id (also the <see cref="CombatIcon"/> motif), title and description.</summary>
    public static readonly (string Id, string Title, string Description)[] Fights =
    {
        ("Duel", "Training duel", "Spar a champion to sharpen Attack and Strength."),
        ("Defence", "Hold defence", "Man the walls when raiders reach your gates."),
        ("Raid", "Banner raid", "March on another hold and plant your banner."),
    };

    private sealed class ZoneUi
    {
        public PanelContainer Box;
        public Button Select;
    }

    private readonly Dictionary<BackdropZone, ZoneUi> _cards = new();
    private Button _refresh;
    private Label _readStatus, _confirmed;

    public override string Title => "Combat";

    public static string ZoneName(BackdropZone zone) => zone == BackdropZone.Mountain ? "Mountain pass" : "Forest";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- account check: last confirmed time and refresh
        var (card, body) = Card("Account check");
        card.Name = "CombatStatus";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(card);

        var foot = ShellTheme.RowBox(10);
        var checkRow = ShellTheme.RowBox(8);
        checkRow.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        checkRow.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        checkRow.AddChild(ShellTheme.Text("Last confirmed sign-in", "Dim"));
        _confirmed = ShellTheme.Text("Not checked yet");
        _confirmed.Name = "CombatConfirmed";
        checkRow.AddChild(_confirmed);
        foot.AddChild(checkRow);
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshCombat(), "Primary",
            "Verify your sign-in with the server");
        _refresh.Name = "CombatRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        body.AddChild(foot);

        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "CombatReadStatus";
        body.AddChild(_readStatus);

        // ---- zone cards
        page.AddChild(ShellTheme.Text("Zone previews", "Subheading"));
        var grid = new GridContainer { Name = "CombatZones", Columns = Zones.Length, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        var group = new ButtonGroup();
        foreach (var (zone, blurb) in Zones) grid.AddChild(ZoneCard(zone, blurb, group));

        // ---- fight cards
        page.AddChild(ShellTheme.Text("Fights", "Subheading"));
        var fights = new GridContainer { Name = "CombatFights", Columns = Fights.Length, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        fights.AddThemeConstantOverride("h_separation", 12);
        fights.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(fights);
        foreach (var (id, title, description) in Fights) fights.AddChild(FightCard(id, title, description));
    }

    private static PanelContainer DetailChip(string name, string labelName, string text)
    {
        var chip = new PanelContainer { Name = name, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var line = ShellTheme.Text(text, "Dim", wrap: true);
        line.Name = labelName;
        line.MouseFilter = MouseFilterEnum.Ignore;
        chip.AddChild(line);
        return chip;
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
        title.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(DetailChip("ZoneDetails_" + zone, "ZoneDescription_" + zone, blurb));

        var select = ShellTheme.Btn("Preview", () => SetZone(zone), "ZoneButton", $"Preview the {name.ToLowerInvariant()} scenery locally");
        // Keep the original button names so the zone switch stays addressable.
        select.Name = zone == BackdropZone.Mountain ? "ZoneMountain" : "ZoneForest";
        select.ToggleMode = true;
        select.ButtonGroup = group;
        select.CustomMinimumSize = new Vector2(116f, 34f);
        select.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        col.AddChild(select);

        _cards[zone] = new ZoneUi { Box = box, Select = select };
        return box;
    }

    private Control FightCard(string id, string title, string description)
    {
        var box = new PanelContainer
        {
            Name = "FightCard_" + id,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"{title} · not open yet\n{description}",
        };
        var row = ShellTheme.RowBox(10);
        row.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(row);
        row.AddChild(new CombatIcon(id) { Name = "CombatIcon_" + id, Edge = FightIconEdge, Mode = () => Shell.App.Mode });

        var col = ShellTheme.Column(3);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);

        var name = ShellTheme.Text(title, "TechTitle");
        name.Name = "FightTitle_" + id;
        col.AddChild(name);
        var desc = ShellTheme.Text(description, "Dim", wrap: true);
        desc.Name = "FightDescription_" + id;
        col.AddChild(desc);
        col.AddChild(DetailChip("FightDetails_" + id, "FightStatus_" + id, "Soon"));
        foreach (var l in new Control[] { name, desc }) l.MouseFilter = MouseFilterEnum.Ignore;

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
        _confirmed.Text = v.HasView ? ShellTheme.Clock(v.ConfirmedAtMs) : "Not checked yet";
        var last = Shell.LastCombatRead;
        _readStatus.ThemeTypeVariation = Shell.CombatRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.CombatRefreshing ? "Checking sign-in with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
