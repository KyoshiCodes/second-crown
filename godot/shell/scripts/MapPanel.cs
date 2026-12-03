using System;
using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Map: a Survey log card (last confirmed time, who is signed in and a green "Refresh map" button), then a realm atlas
/// of location cards. Each card shows a living <see cref="RegionIcon"/> (hold, forest, hills, mountain, coast or
/// marsh), a gold title with its location type chip, a short description, a "Found here" inset and a status line.
///
/// The server has no map route yet, so Refresh map (here and in the bottom bar) is the read-only <c>GET /me</c> with
/// the login token (<see cref="AppShell.RefreshMap"/>, <see cref="MapView"/>). The log says it is waiting and nothing on
/// the panel changes until the shell applies a confirmed reply for this account; a refused or failed read keeps the
/// last confirmed check and says why. Titles, types, descriptions and finds are fixed preview text: none of it comes
/// from or goes to the server, and the status line never claims a location is explored or owned.
/// </summary>
public partial class MapPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One preview location card: an id, title, type chip, description, "found here" line and the icon drawn on it.</summary>
    public readonly record struct RegionSlot(string Id, string Title, string Type, string Blurb, string Finds, RegionKind Icon);

    /// <summary>Preview locations. Fixed display text, not rules: none of it comes from or goes to the server.</summary>
    public static readonly RegionSlot[] Regions =
    {
        new("hold", "The Hold", "Settlement", "Your keep within stone walls, where the realm is run.",
            "Stores, research, the bank", RegionKind.Hold),
        new("forest", "Greenwood", "Woodland", "Old trees crowd the valley floor. Hunters and woodcutters work its edge.",
            "Timber and game", RegionKind.Forest),
        new("hills", "Barrow Hills", "Highland", "Rocky slopes cut by old trails, with stone close to the surface.",
            "Stone and ore", RegionKind.Hills),
        new("mountain", "Greyspire", "Peak", "A snow-capped peak above the passes. Few roads climb this high.",
            "Iron, crystal and passes", RegionKind.Mountain),
        new("coast", "Saltmere Coast", "Shore", "Boats put out from a sandy spit into cold blue water.",
            "Fish, salt and trade", RegionKind.Coast),
        new("marsh", "Mirefen", "Wetland", "Still pools and reed beds where lights drift after dusk.",
            "Reeds, herbs and peat", RegionKind.Marsh),
    };

    /// <summary>The card status line before any confirmed read for this account.</summary>
    public const string StatusUnconfirmed = "Account unconfirmed";
    /// <summary>The card status line once the server has confirmed the account (locations themselves are not on the server).</summary>
    public const string StatusPreview = "Preview only";

    private readonly Dictionary<string, Label> _status = new();
    private Button _refresh;
    private Label _confirmed, _summary, _readStatus;
    private PanelContainer _readFeedback;

    public override string Title => "Map";
    public override string Subtitle => "Preview the lands around your hold.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "MapScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the survey log: last confirmed time, account, Refresh map and the read status
        var (status, statusBody) = Card("Survey log");
        status.Name = "MapStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(status);
        var check = ShellTheme.RowBox(10);
        var lines = ShellTheme.Column(2);
        lines.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        lines.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _confirmed = ShellTheme.Text("", "HudValue", wrap: true);
        _confirmed.Name = "MapConfirmed";
        lines.AddChild(_confirmed);
        _summary = ShellTheme.Text("", wrap: true);
        _summary.Name = "MapSummary";
        lines.AddChild(_summary);
        check.AddChild(lines);
        _refresh = ShellTheme.Btn("Refresh map", () => _ = Shell.RefreshMap(), "Primary",
            "Confirm this account with the server (read-only)");
        _refresh.Name = "MapRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        check.AddChild(_refresh);
        statusBody.AddChild(check);
        _readFeedback = new PanelContainer { Name = "MapReadFeedback", Visible = false };
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "MapReadStatus";
        _readFeedback.AddChild(_readStatus);
        statusBody.AddChild(_readFeedback);

        // ---- the atlas
        var (board, boardBody) = Card("Realm atlas");
        board.Name = "MapBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(board);
        boardBody.AddChild(ShellTheme.Text("Region travel and scouting are unavailable in the shell.", wrap: true));
        var grid = new GridContainer { Name = "MapGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var r in Regions)
        {
            var card = RegionCard(r, account, () => Shell.App.Mode);
            grid.AddChild(card);
            _status[r.Id] = (Label)card.FindChild("RegionStatus_" + r.Id, recursive: true, owned: false);
        }
    }

    /// <summary>One location card: a living icon, a gold title with its type chip, the description, a "found here"
    /// inset and the status line (which <see cref="OnViewChanged"/> fills from the confirmed check).</summary>
    public static Control RegionCard(RegionSlot r, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Region_" + r.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var col = ShellTheme.Column(7);
        col.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(col);
        var head = ShellTheme.RowBox(10);
        head.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(head);
        head.AddChild(new RegionIcon(r.Icon, (account ?? "") + ":" + r.Id) { Name = "RegionIcon_" + r.Id, Mode = mode });
        var names = ShellTheme.Column(2);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        names.MouseFilter = MouseFilterEnum.Ignore;
        head.AddChild(names);
        var title = ShellTheme.Text(r.Title, "TechTitle", wrap: true);
        title.Name = "RegionTitle_" + r.Id;
        names.AddChild(title);
        var chip = new PanelContainer { Name = "RegionTypeChip_" + r.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        var type = ShellTheme.Text(r.Type, "FieldLabel");
        type.Name = "RegionType_" + r.Id;
        chip.AddChild(type);
        names.AddChild(chip);

        var blurb = ShellTheme.Text(r.Blurb, wrap: true);
        blurb.Name = "RegionBlurb_" + r.Id;
        col.AddChild(blurb);
        col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        var findsInset = new PanelContainer { Name = "RegionFindsInset_" + r.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var findsCol = ShellTheme.Column(0);
        findsCol.MouseFilter = MouseFilterEnum.Ignore;
        var findsLabel = ShellTheme.Text("FOUND HERE", "Caption");
        findsLabel.MouseFilter = MouseFilterEnum.Ignore;
        findsCol.AddChild(findsLabel);
        var finds = ShellTheme.Text(r.Finds, "HudValue", wrap: true);
        finds.Name = "RegionFinds_" + r.Id;
        findsCol.AddChild(finds);
        findsInset.AddChild(findsCol);
        col.AddChild(findsInset);
        var status = ShellTheme.Text(StatusUnconfirmed, "Dim", wrap: true);
        status.Name = "RegionStatus_" + r.Id;
        col.AddChild(status);
        foreach (var l in new Control[] { title, type, blurb, finds, status }) l.MouseFilter = MouseFilterEnum.Ignore;
        card.TooltipText = $"{r.Title} · {r.Type}\n{r.Blurb}\nFound here · {r.Finds}";
        return card;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    /// <summary>Drawn from the confirmed check plus the shell's last Map read; never from a pending one.</summary>
    public override void OnViewChanged()
    {
        if (Shell == null || _refresh == null) return;
        var v = Shell.Map;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.MapRefreshing ? "Refreshing…" : "Refresh map";
        _confirmed.Text = v.HasView ? $"Last confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Awaiting server confirmation";
        _summary.Text = v.HasView
            ? $"Signed in as {v.AccountName}"
            : "Refresh to confirm which account is signed in.";
        foreach (var label in _status.Values)
            label.Text = v.HasView ? StatusPreview : StatusUnconfirmed;

        var last = Shell.LastMapRead;
        _readStatus.Text = Shell.MapRefreshing ? "Checking your account…"
            : last is { IsOk: false } ? (last.Outcome == ApiOutcome.Refused ? "Refresh refused. " : "Refresh unavailable. ") + last.Message +
                (v.HasView ? "\nShowing the last confirmed account and time." : "")
            : "";
        _readFeedback.ThemeTypeVariation = Shell.MapRefreshing ? "Chip" : "ErrorBox";
        _readStatus.ThemeTypeVariation = Shell.MapRefreshing ? "HudValue" : "Bad";
        _readFeedback.Visible = _readStatus.Text.Length > 0;
    }
}
