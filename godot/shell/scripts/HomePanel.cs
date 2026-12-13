using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Home: the last stores the server confirmed for this account as four Melvor-style resource cards (Food, Wood,
/// Stone, Gold). Each card shows a large living <see cref="ResourceIcon"/>, the store's name and what it is for, the
/// confirmed amount in an inset balance well and a short status line. A fresh confirmed change shown on Home briefly
/// lights the icon rim (green gain, amber spend). Plus
/// research at a glance and the account. Before the server confirms a view, the Research card shows a calm empty-state
/// inset (<c>HomeResearchEmptyState</c>: dimmed tech icon, title, hint; no buttons, no request) in place of the plain
/// "—" line; if the inset cannot be created, the plain "—" line stands in as before. "Refresh stores" (here and in the bottom bar) runs POST /api/research/fetch
/// with the login token as the Bearer identity: a read-only call whose reply carries the server's store copy. The
/// cards are drawn only from the confirmed <see cref="ServerView"/>, so a pending, refused or failed read leaves them
/// as they were. The delta compares the two latest confirmed store snapshots, including Research replies. A fixed
/// <see cref="NewClientBanner"/> sits at the top of the page.
/// Under the stores, the <b>Your hold</b> card (<c>HoldSummaryCard</c>) digests the player's own saved hold from
/// read-only <c>GET /hold/summary</c> (<see cref="AppShell.RefreshHold"/>, <see cref="HoldSummaryView"/>): a headline
/// with name and prestige, a <b>Stores</b> grid (one chip per resource: swatch, name, amount), a <b>Buildings</b>
/// section (count caption plus one chip per type, or a calm empty state with no buildings), a dim read-only
/// <b>Army: not loaded yet</b> line, a dim read-only <b>Research: not part of the hold summary yet</b> line
/// (<c>HoldSummaryResearch</c>), a dim read-only <b>Culture: not part of the hold summary yet</b> line
/// (<c>HoldSummaryCulture</c>), a dim read-only <b>Walls: not part of the hold summary yet</b> line
/// (<c>HoldSummaryWalls</c>), a dim read-only <b>Vision: not part of the hold summary yet</b> line
/// (<c>HoldSummaryVision</c>), a dim read-only <b>Recent activity</b> line (<c>HoldSummaryRecent</c>: the newest
/// ledger entry if the summary ever carries one, else "not part of the hold summary yet") and when it was saved. Each of those extras is optional: if one cannot be created
/// the card falls back to the plain resources / buildings lines and keeps working. <b>Refresh hold</b>
/// (<c>HoldSummaryRefresh</c>) sends one read. <b>Build farm</b> (<c>HoldBuildFarm</c>) sits beside it: enabled only
/// with a confirmed hold that has a server savedAt, it sends one POST /intent farm build (<see cref="AppShell.BuildFarm"/>)
/// and is disabled while that is in flight; a 200 redraws the card from the reply. Without a login token the card shows only
/// "Sign in to see your hold".
/// </summary>
public partial class HomePanel : ShellPanel
{
    public const int Columns = 2;
    /// <summary>Home's icons are a little larger than Inventory's so the card reads at a glance.</summary>
    public const float IconEdge = 64f;

    /// <summary>The plain-words line under each store's name.</summary>
    public static readonly IReadOnlyDictionary<string, string> Roles = new Dictionary<string, string>
    {
        ["Food"] = "Feeds your people and soldiers",
        ["Wood"] = "Timber for halls, carts and bows",
        ["Stone"] = "Raises walls, towers and roads",
        ["Gold"] = "Coin for research, trade and wages",
    };

    private readonly Dictionary<string, Label> _values = new();
    private readonly Dictionary<string, Label> _status = new();
    private readonly Dictionary<string, ResourceIcon> _icons = new();
    private readonly StoreTrend _trend = new();
    private Label _confirmed, _storesNote, _research, _account, _link;
    private Label _holdHeadline, _holdResources, _holdBuildings, _holdHint, _holdNote, _holdConfirmed;
    private Button _holdRefresh, _holdBuildFarm;
    // Polished, optional parts of the Your hold card. Null when they could not be created; the plain lines stand in.
    private Control _holdStoresBox, _holdBuildingsBox;
    private GridContainer _holdStoresGrid;
    private HFlowContainer _holdTypesFlow;
    private Label _holdBuildingsTitle, _holdBuildingsEmpty, _holdArmy, _holdResearch, _holdCulture, _holdWalls, _holdVision, _holdRecent;
    private string _holdStoresKey = "", _holdTypesKey = "";
    // Polished, optional Research card empty state. Null when it could not be created; the plain "—" line stands in.
    private Control _researchEmptyBox;
    private Label _researchEmptyTitle, _researchEmptyHint;
    /// <summary>The Research card's empty-state title before the server has confirmed a view.</summary>
    public const string ResearchEmptyTitle = "No research read yet";
    /// <summary>The Research card's empty-state hint. Points at the existing controls; the inset itself has none.</summary>
    public const string ResearchEmptyHint = "Press Refresh stores and your tech progress shows here once the server confirms it. Open Research to see the whole tree.";
    private PanelContainer _linkBox;
    private ColorRect _linkDot;
    private Button _refresh;

    public override string Title => "Home";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the New client banner: fixed text, no server reply involved
        page.AddChild(new NewClientBanner());

        // ---- the multiplayer status line: which server, live or local, and its last confirmed reply
        var link = new PanelContainer { Name = "ServerLink", ThemeTypeVariation = "Chip", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var linkRow = ShellTheme.RowBox(8);
        linkRow.MouseFilter = MouseFilterEnum.Ignore;
        link.AddChild(linkRow);
        _linkDot = ShellTheme.Swatch(ShellTheme.DeepGold, 8f);
        _linkDot.Name = "ServerLinkDot";
        linkRow.AddChild(_linkDot);
        var linkCaption = ShellTheme.Text("Multiplayer", "Subheading");
        linkCaption.VerticalAlignment = VerticalAlignment.Center;
        linkCaption.MouseFilter = MouseFilterEnum.Ignore;
        linkRow.AddChild(linkCaption);
        _link = ShellTheme.Text("", "Dim");
        _link.Name = "ServerLinkLine";
        _link.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _link.VerticalAlignment = VerticalAlignment.Center;
        _link.ClipText = true;
        _link.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _link.MouseFilter = MouseFilterEnum.Ignore;
        linkRow.AddChild(_link);
        _linkBox = link;
        page.AddChild(link);

        // ---- the stores: a header line, the card grid, then the note and Refresh
        var head = ShellTheme.RowBox(10);
        var heading = ShellTheme.Text("Last confirmed stores", "Subheading");
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(heading);
        _confirmed = ShellTheme.Text("Not confirmed yet", "Dim");
        _confirmed.Name = "StoresConfirmed";
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(_confirmed);
        page.AddChild(head);

        var grid = new GridContainer { Name = "ResourceGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        foreach (var name in ServerView.StoreNames) grid.AddChild(ResourceCard(name));

        var foot = ShellTheme.RowBox(12);
        _refresh = ShellTheme.Btn("Refresh stores", () => _ = Shell.Refresh(), "Primary", "Ask the server for the latest confirmed balances");
        _refresh.Name = "HomeRefresh";
        _refresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _refresh.CustomMinimumSize = new Vector2(140f, 36f);
        foot.AddChild(_refresh);
        _storesNote = ShellTheme.Text("", "Dim", wrap: true);
        _storesNote.Name = "StoresNote";
        _storesNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _storesNote.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_storesNote);
        page.AddChild(foot);

        // ---- Your hold: the player's own saved hold, read-only GET /hold/summary
        page.AddChild(BuildHoldCard());

        // ---- research and account side by side under the cards
        var cols = ShellTheme.RowBox(12);
        cols.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        page.AddChild(cols);
        var (researchCard, research) = Card("Research");
        researchCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cols.AddChild(researchCard);
        _research = ShellTheme.Text("", null, wrap: true);
        _research.Name = "HomeResearchSummary";
        research.AddChild(_research);
        BuildResearchEmptyState(research);
        var open = ShellTheme.Btn("Open Research", () => Shell.Open("research"));
        open.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        research.AddChild(open);

        var (accountCard, account) = Card("Account");
        accountCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cols.AddChild(accountCard);
        _account = ShellTheme.Text("", "Dim", wrap: true);
        _account.Name = "HomeAccountSummary";
        account.AddChild(_account);
    }

    /// <summary>The calm Research empty-state inset: a dimmed tech icon beside a title and a hint. No buttons. Optional.</summary>
    private void BuildResearchEmptyState(VBoxContainer research)
    {
        PanelContainer box = null;
        try
        {
            box = new PanelContainer { Name = "HomeResearchEmptyState", ThemeTypeVariation = "Chip", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            var row = ShellTheme.RowBox(12);
            row.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(row);
            var icon = new TechIcon("") { Name = "HomeResearchEmptyIcon", Mode = () => Shell.App.Mode };
            icon.Modulate = new Color(1f, 1f, 1f, 0.55f);
            icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            icon.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(icon);
            var col = ShellTheme.Column(2);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            col.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(col);
            var title = ShellTheme.Text(ResearchEmptyTitle, "FieldLabel", wrap: true);
            title.Name = "HomeResearchEmptyTitle";
            title.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(title);
            var hint = ShellTheme.Text(ResearchEmptyHint, "Dim", wrap: true);
            hint.Name = "HomeResearchEmptyHint";
            hint.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(hint);
            research.AddChild(box);
            // Sit right under the summary line, above Open Research.
            research.MoveChild(box, _research.GetIndex() + 1);
            _researchEmptyBox = box;
            _researchEmptyTitle = title;
            _researchEmptyHint = hint;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the Home research empty state ({ex.Message}).");
            if (box != null && IsInstanceValid(box)) box.QueueFree();
            _researchEmptyBox = null;
            _researchEmptyTitle = _researchEmptyHint = null;
        }
    }

    /// <summary>Fills the Research card. Before a confirmed view the calm inset shows when it is whole; otherwise the
    /// plain "—" line stands in as before. Never throws because of the inset.</summary>
    private void UpdateResearch(ServerView v)
    {
        bool insetShown = false;
        if (!v.HasView)
        {
            _research.Text = "—";
            if (_researchEmptyBox != null && IsInstanceValid(_researchEmptyBox))
            {
                try
                {
                    insetShown = _researchEmptyTitle != null && IsInstanceValid(_researchEmptyTitle) &&
                        _researchEmptyHint != null && IsInstanceValid(_researchEmptyHint);
                    _researchEmptyBox.Visible = insetShown;
                }
                catch (System.Exception ex)
                {
                    GD.PushWarning($"Could not update the Home research empty state ({ex.Message}).");
                    insetShown = false;
                    if (IsInstanceValid(_researchEmptyBox)) _researchEmptyBox.Visible = false;
                }
            }
        }
        else
        {
            string active = v.ActiveId == null ? "Nothing researching."
                : v.RemainingMs > 0 ? $"Researching {ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} · {ShellTheme.Duration(v.RemainingMs)} left"
                : $"{ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} is ready to claim.";
            _research.Text = $"{v.Completed.Count} of {ResearchTree.Techs.Count} techs complete.\n{active}";
            if (_researchEmptyBox != null && IsInstanceValid(_researchEmptyBox))
            {
                try { _researchEmptyBox.Visible = false; }
                catch (System.Exception ex) { GD.PushWarning($"Could not hide the Home research empty state ({ex.Message})."); }
            }
        }
        // The plain line hides only while the whole inset is drawn in its place.
        _research.Visible = !insetShown;
    }

    /// <summary>Self-check hook: draw the Research card from <paramref name="v"/> (for example a fresh, unconfirmed view).</summary>
    internal void ShowResearchForCheck(ServerView v) => UpdateResearch(v ?? Shell.View);

    /// <summary>Self-check hook: drop the Research inset so the plain line must stand alone. Returns the old inset.</summary>
    internal Control SetResearchEmptyStateForCheck(Control box)
    {
        var old = _researchEmptyBox;
        if (box == null && old != null && IsInstanceValid(old)) old.Visible = false;
        _researchEmptyBox = box;
        return old;
    }

    private Control BuildHoldCard()
    {
        var (card, body) = Card(null);
        card.Name = "HoldSummaryCard";
        card.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        card.TooltipText = "Your own hold as the web game last saved it on the server (read-only GET /hold/summary).";
        var head = ShellTheme.RowBox(10);
        var title = ShellTheme.Text("Your hold", "Subheading");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(title);
        _holdConfirmed = ShellTheme.Text("Not confirmed yet", "Dim");
        _holdConfirmed.Name = "HoldSummaryConfirmed";
        _holdConfirmed.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(_holdConfirmed);
        body.AddChild(head);
        _holdHeadline = ShellTheme.Text("", "TechTitle", wrap: true);
        _holdHeadline.Name = "HoldSummaryHeadline";
        body.AddChild(_holdHeadline);
        // Plain one-line fallbacks: shown only when the matching polished section could not be created.
        _holdResources = ShellTheme.Text("", null, wrap: true);
        _holdResources.Name = "HoldSummaryResources";
        body.AddChild(_holdResources);
        BuildHoldStores(body);
        _holdBuildings = ShellTheme.Text("", null, wrap: true);
        _holdBuildings.Name = "HoldSummaryBuildings";
        body.AddChild(_holdBuildings);
        BuildHoldBuildings(body);
        try
        {
            _holdArmy = ShellTheme.Text(HoldSummaryView.ArmyLine, "Dim", wrap: true);
            _holdArmy.Name = "HoldSummaryArmy";
            _holdArmy.TooltipText = "Read-only placeholder. Armies are not part of the hold summary yet.";
            _holdArmy.MouseFilter = MouseFilterEnum.Pass;
            _holdArmy.Visible = false;
            body.AddChild(_holdArmy);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold army line ({ex.Message}).");
            _holdArmy = null;
        }
        // Research: one calm read-only placeholder line, no button. Optional: the card works without it.
        Label research = null;
        try
        {
            research = ShellTheme.Text(HoldSummaryView.ResearchLine, "Dim", wrap: true);
            research.Name = "HoldSummaryResearch";
            research.TooltipText = HoldSummaryView.ResearchTooltip;
            research.MouseFilter = MouseFilterEnum.Pass;
            research.Visible = false;
            body.AddChild(research);
            _holdResearch = research;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold research line ({ex.Message}).");
            if (research != null && IsInstanceValid(research)) research.QueueFree();
            _holdResearch = null;
        }
        // Culture: one calm read-only placeholder line, no button. Optional: the card works without it.
        Label culture = null;
        try
        {
            culture = ShellTheme.Text(HoldSummaryView.CultureLine, "Dim", wrap: true);
            culture.Name = "HoldSummaryCulture";
            culture.TooltipText = HoldSummaryView.CultureTooltip;
            culture.MouseFilter = MouseFilterEnum.Pass;
            culture.Visible = false;
            body.AddChild(culture);
            _holdCulture = culture;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold culture line ({ex.Message}).");
            if (culture != null && IsInstanceValid(culture)) culture.QueueFree();
            _holdCulture = null;
        }
        // Walls: one calm read-only placeholder line, no button. Optional: the card works without it.
        Label walls = null;
        try
        {
            walls = ShellTheme.Text(HoldSummaryView.WallsLine, "Dim", wrap: true);
            walls.Name = "HoldSummaryWalls";
            walls.TooltipText = HoldSummaryView.WallsTooltip;
            walls.MouseFilter = MouseFilterEnum.Pass;
            walls.Visible = false;
            body.AddChild(walls);
            _holdWalls = walls;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold walls line ({ex.Message}).");
            if (walls != null && IsInstanceValid(walls)) walls.QueueFree();
            _holdWalls = null;
        }
        // Vision: one calm read-only placeholder line, no button. Optional: the card works without it.
        Label vision = null;
        try
        {
            vision = ShellTheme.Text(HoldSummaryView.VisionLine, "Dim", wrap: true);
            vision.Name = "HoldSummaryVision";
            vision.TooltipText = HoldSummaryView.VisionTooltip;
            vision.MouseFilter = MouseFilterEnum.Pass;
            vision.Visible = false;
            body.AddChild(vision);
            _holdVision = vision;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold vision line ({ex.Message}).");
            if (vision != null && IsInstanceValid(vision)) vision.QueueFree();
            _holdVision = null;
        }
        // Recent activity: one calm read-only line, no button. Optional: the card works without it.
        try
        {
            _holdRecent = ShellTheme.Text(HoldSummaryView.RecentPending, "Dim", wrap: true);
            _holdRecent.Name = "HoldSummaryRecent";
            _holdRecent.TooltipText = HoldSummaryView.RecentTooltip;
            _holdRecent.MouseFilter = MouseFilterEnum.Pass;
            _holdRecent.Visible = false;
            body.AddChild(_holdRecent);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold recent-activity line ({ex.Message}).");
            _holdRecent = null;
        }
        try
        {
            _holdHint = ShellTheme.Text("", "Dim", wrap: true);
            _holdHint.Name = "HoldSummaryHint";
            _holdHint.Visible = false;
            body.AddChild(_holdHint);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold list hint ({ex.Message}).");
            _holdHint = null;
        }
        var foot = ShellTheme.RowBox(12);
        _holdRefresh = ShellTheme.Btn(HoldSummaryView.RefreshLabel, () => _ = Shell.RefreshHold(), null,
            HoldSummaryView.RefreshTooltip);
        _holdRefresh.Name = "HoldSummaryRefresh";
        _holdRefresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _holdRefresh.CustomMinimumSize = new Vector2(140f, 36f);
        foot.AddChild(_holdRefresh);
        // Build farm: enabled only with a confirmed hold that has a server savedAt; one POST /intent per press (AppShell.BuildFarm).
        try
        {
            _holdBuildFarm = ShellTheme.Btn(HoldSummaryView.BuildFarmLabel, () => _ = Shell.BuildFarm(), null,
                HoldSummaryView.BuildFarmNeedsHoldTooltip);
            _holdBuildFarm.Name = "HoldBuildFarm";
            _holdBuildFarm.Disabled = true;
            _holdBuildFarm.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
            _holdBuildFarm.CustomMinimumSize = new Vector2(120f, 36f);
            foot.AddChild(_holdBuildFarm);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the Build farm button ({ex.Message}).");
            _holdBuildFarm = null;
        }
        try
        {
            _holdNote = ShellTheme.Text("", "Dim", wrap: true);
            _holdNote.Name = "HoldSummaryNote";
            _holdNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _holdNote.VerticalAlignment = VerticalAlignment.Center;
            foot.AddChild(_holdNote);
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the refresh hold note ({ex.Message}).");
            _holdNote = null;
        }
        body.AddChild(foot);
        foreach (var l in new Control[] { title, _holdConfirmed, _holdHeadline, _holdResources, _holdBuildings, _holdHint, _holdNote,
                     _holdStoresBox, _holdBuildingsBox })
            if (l != null) l.MouseFilter = MouseFilterEnum.Ignore;
        return card;
    }

    /// <summary>The Stores section: a "Stores" caption over a four-column grid of chips (filled in <see cref="FillHoldStores"/>).</summary>
    private void BuildHoldStores(VBoxContainer body)
    {
        try
        {
            var box = ShellTheme.Column(6);
            box.Name = "HoldSummaryStoresBox";
            box.Visible = false;
            var caption = ShellTheme.Text(HoldSummaryView.StoresTitle, "FieldLabel");
            caption.Name = "HoldSummaryStoresTitle";
            caption.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(caption);
            var grid = new GridContainer { Name = "HoldSummaryStoresGrid", Columns = 4, SizeFlagsHorizontal = SizeFlags.ExpandFill };
            grid.AddThemeConstantOverride("h_separation", 8);
            grid.AddThemeConstantOverride("v_separation", 8);
            grid.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(grid);
            body.AddChild(box);
            _holdStoresBox = box;
            _holdStoresGrid = grid;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold stores grid ({ex.Message}).");
            _holdStoresBox = null;
            _holdStoresGrid = null;
        }
    }

    /// <summary>The Buildings section: a caption with the count, a flow of "2× Farm" chips, or the calm empty state.</summary>
    private void BuildHoldBuildings(VBoxContainer body)
    {
        try
        {
            var box = ShellTheme.Column(6);
            box.Name = "HoldSummaryBuildingsBox";
            box.Visible = false;
            _holdBuildingsTitle = ShellTheme.Text(HoldSummaryView.BuildingsTitle, "FieldLabel");
            _holdBuildingsTitle.Name = "HoldSummaryBuildingsTitle";
            _holdBuildingsTitle.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(_holdBuildingsTitle);
            var flow = new HFlowContainer { Name = "HoldSummaryBuildingsFlow", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            flow.AddThemeConstantOverride("h_separation", 8);
            flow.AddThemeConstantOverride("v_separation", 8);
            flow.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(flow);
            _holdBuildingsEmpty = ShellTheme.Text(HoldSummaryView.BuildingsEmpty, "Dim", wrap: true);
            _holdBuildingsEmpty.Name = "HoldSummaryBuildingsEmpty";
            _holdBuildingsEmpty.MouseFilter = MouseFilterEnum.Ignore;
            _holdBuildingsEmpty.Visible = false;
            box.AddChild(_holdBuildingsEmpty);
            body.AddChild(box);
            _holdBuildingsBox = box;
            _holdTypesFlow = flow;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not show the hold buildings section ({ex.Message}).");
            _holdBuildingsBox = null;
            _holdTypesFlow = null;
            _holdBuildingsTitle = _holdBuildingsEmpty = null;
        }
    }

    /// <summary>One chip: optional swatch, a dim name and a bright value, the value label named for the check.</summary>
    private static PanelContainer HoldChip(string name, Color? swatch, string first, string firstVariation, string second, string secondVariation)
    {
        // Store chips fill their grid cell; building chips stay compact and wrap in the flow.
        var chip = new PanelContainer
        {
            Name = name, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = swatch != null ? SizeFlags.ExpandFill : SizeFlags.ShrinkBegin,
            CustomMinimumSize = swatch != null ? Vector2.Zero : new Vector2(130f, 0f),
        };
        var row = ShellTheme.RowBox(8);
        row.MouseFilter = MouseFilterEnum.Ignore;
        chip.AddChild(row);
        if (swatch is Color c) row.AddChild(ShellTheme.Swatch(c, 10f));
        var a = ShellTheme.Text(first, firstVariation);
        a.Name = "First";
        a.VerticalAlignment = VerticalAlignment.Center;
        a.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(a);
        if (swatch != null) row.AddChild(ShellTheme.Spacer());
        var b = ShellTheme.Text(second, secondVariation);
        b.Name = "Second";
        b.VerticalAlignment = VerticalAlignment.Center;
        b.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(b);
        return chip;
    }

    private static void ClearChildren(Node parent)
    {
        foreach (var child in parent.GetChildren())
        {
            parent.RemoveChild(child);
            child.QueueFree();
        }
    }

    /// <summary>Fills the stores grid; rebuilt only when the shown stores change. False if it could not be drawn.</summary>
    private bool FillHoldStores(HoldSummaryView h, bool show)
    {
        if (_holdStoresBox == null || !IsInstanceValid(_holdStoresBox) || _holdStoresGrid == null || !IsInstanceValid(_holdStoresGrid)) return false;
        try
        {
            var cells = h.StoreCells;
            show = show && cells.Count > 0;
            string key = show ? string.Join("|", cells.Select(c => c.Name + "=" + c.Value)) : "";
            if (key != _holdStoresKey)
            {
                ClearChildren(_holdStoresGrid);
                if (show)
                    foreach (var (name, value) in cells)
                        _holdStoresGrid.AddChild(HoldChip("HoldStore_" + name, ShellTheme.StoreColor(name), name, "Dim", value, "HudValue"));
                _holdStoresKey = key;
            }
            _holdStoresBox.Visible = show;
            return true;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not update the hold stores grid ({ex.Message}).");
            return false;
        }
    }

    /// <summary>Fills the buildings section: count caption, type chips or the empty state. False if it could not be drawn.</summary>
    private bool FillHoldBuildings(HoldSummaryView h, bool show)
    {
        if (_holdBuildingsBox == null || !IsInstanceValid(_holdBuildingsBox) || _holdTypesFlow == null || !IsInstanceValid(_holdTypesFlow)) return false;
        try
        {
            var cells = h.BuildingCells;
            bool empty = show && h.BuildingsTotal == 0;
            string key = show ? string.Join("|", cells.Select(c => c.Count + c.Name)) : "";
            if (key != _holdTypesKey)
            {
                ClearChildren(_holdTypesFlow);
                if (show)
                    foreach (var (count, name) in cells)
                        _holdTypesFlow.AddChild(HoldChip("HoldBuilding_" + name, null, count, "HudValue", name, null));
                _holdTypesKey = key;
            }
            if (_holdBuildingsTitle != null && IsInstanceValid(_holdBuildingsTitle)) _holdBuildingsTitle.Text = show ? h.BuildingsHeading : HoldSummaryView.BuildingsTitle;
            _holdTypesFlow.Visible = show && cells.Count > 0;
            if (_holdBuildingsEmpty != null && IsInstanceValid(_holdBuildingsEmpty)) _holdBuildingsEmpty.Visible = empty;
            _holdBuildingsBox.Visible = show;
            return true;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not update the hold buildings section ({ex.Message}).");
            return false;
        }
    }

    private void SetHoldArmy(bool show)
    {
        if (_holdArmy == null || !IsInstanceValid(_holdArmy)) return;
        try { _holdArmy.Visible = show; }
        catch (System.Exception ex) { GD.PushWarning($"Could not update the hold army line ({ex.Message})."); }
    }

    /// <summary>Self-check hook: drop the polished stores / buildings sections so the plain lines must stand in.</summary>
    internal (Control Stores, Control Buildings) SetHoldSectionsForCheck(Control stores, Control buildings)
    {
        var old = (_holdStoresBox, _holdBuildingsBox);
        if (stores == null && _holdStoresBox != null && IsInstanceValid(_holdStoresBox)) _holdStoresBox.Visible = false;
        if (buildings == null && _holdBuildingsBox != null && IsInstanceValid(_holdBuildingsBox)) _holdBuildingsBox.Visible = false;
        _holdStoresBox = stores;
        _holdBuildingsBox = buildings;
        return old;
    }
    internal void SetHoldArmyForCheck(Label label) => _holdArmy = label;
    internal void SetHoldResearchForCheck(Label label) => _holdResearch = label;

    private void SetHoldResearch(bool show)
    {
        if (_holdResearch == null || !IsInstanceValid(_holdResearch)) return;
        try { _holdResearch.Visible = show; }
        catch (System.Exception ex) { GD.PushWarning($"Could not update the hold research line ({ex.Message})."); }
    }
    internal void SetHoldCultureForCheck(Label label) => _holdCulture = label;

    private void SetHoldCulture(bool show)
    {
        if (_holdCulture == null || !IsInstanceValid(_holdCulture)) return;
        try { _holdCulture.Visible = show; }
        catch (System.Exception ex) { GD.PushWarning($"Could not update the hold culture line ({ex.Message})."); }
    }
    internal void SetHoldWallsForCheck(Label label) => _holdWalls = label;

    private void SetHoldWalls(bool show)
    {
        if (_holdWalls == null || !IsInstanceValid(_holdWalls)) return;
        try { _holdWalls.Visible = show; }
        catch (System.Exception ex) { GD.PushWarning($"Could not update the hold walls line ({ex.Message})."); }
    }
    internal void SetHoldVisionForCheck(Label label) => _holdVision = label;

    private void SetHoldVision(bool show)
    {
        if (_holdVision == null || !IsInstanceValid(_holdVision)) return;
        try { _holdVision.Visible = show; }
        catch (System.Exception ex) { GD.PushWarning($"Could not update the hold vision line ({ex.Message})."); }
    }
    internal void SetHoldRecentForCheck(Label label) => _holdRecent = label;

    private void SetHoldRecent(string text)
    {
        if (_holdRecent == null || !IsInstanceValid(_holdRecent)) return;
        try
        {
            string shown = text ?? "";
            _holdRecent.Text = shown;
            _holdRecent.Visible = shown.Length > 0;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not update the hold recent-activity line ({ex.Message}).");
        }
    }

    internal void SetHoldHintForCheck(Label label) => _holdHint = label;
    internal void SetHoldNoteForCheck(Label label) => _holdNote = label;
    internal void SetHoldBuildFarmForCheck(Button button) => _holdBuildFarm = button;

    private ulong _holdRefreshStartedMs;
    private double _holdPulse;

    /// <summary>A soft breathing fade on Refresh hold while it reads; full strength again once the reply lands.</summary>
    private void PulseHoldRefresh(double delta)
    {
        if (_holdRefresh == null || !IsInstanceValid(_holdRefresh)) return;
        if (!Shell.HoldRefreshing)
        {
            _holdPulse = 0;
            if (_holdRefresh.Modulate.A < 1f) _holdRefresh.Modulate = Colors.White;
            return;
        }
        _holdPulse += delta;
        float a = 0.8f + 0.2f * Mathf.Cos((float)(_holdPulse * Mathf.Tau / 1.6));
        _holdRefresh.Modulate = new Color(1f, 1f, 1f, a);
        if (_holdRefreshStartedMs > 0 && (Time.GetTicksMsec() - _holdRefreshStartedMs) >= 3000)
            SetHoldNote(HoldSummaryView.RefreshSlow, failed: false);
    }

    private void SetHoldHint(string text)
    {
        if (_holdHint == null || !IsInstanceValid(_holdHint)) return;
        try
        {
            _holdHint.Text = text;
            _holdHint.Visible = text.Length > 0;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not update the hold list hint ({ex.Message}).");
        }
    }

    private void SetHoldNote(string text, bool failed)
    {
        if (_holdNote == null || !IsInstanceValid(_holdNote)) return;
        try
        {
            _holdNote.Text = text;
            _holdNote.ThemeTypeVariation = failed ? "Bad" : "Dim";
            _holdNote.Visible = text.Length > 0;
        }
        catch (System.Exception ex)
        {
            GD.PushWarning($"Could not update the refresh hold note ({ex.Message}).");
        }
    }

    /// <summary>Draws the Your hold card from the last confirmed <see cref="HoldSummaryView"/> only.</summary>
    private void UpdateHold()
    {
        var h = Shell.Hold;
        bool signedIn = Shell.App.Session.HasToken;
        _holdHeadline.Text = h.Headline(signedIn);
        _holdHeadline.ThemeTypeVariation = signedIn && h.HasHold ? "TechTitle" : "Dim";
        bool showHold = signedIn && h.HasHold;
        // The polished sections draw the hold; the plain lines keep their text and show only if a section is missing.
        bool storesDrawn = FillHoldStores(h, showHold) && showHold && h.StoreCells.Count > 0;
        bool buildingsDrawn = FillHoldBuildings(h, showHold) && showHold;
        _holdResources.Text = signedIn ? h.ResourcesLine : "";
        _holdResources.Visible = _holdResources.Text.Length > 0 && !storesDrawn;
        _holdBuildings.Text = signedIn ? h.BuildingsLine : "";
        _holdBuildings.Visible = _holdBuildings.Text.Length > 0 && !buildingsDrawn;
        SetHoldArmy(showHold);
        SetHoldResearch(showHold);
        SetHoldCulture(showHold);
        SetHoldWalls(showHold);
        SetHoldVision(showHold);
        SetHoldRecent(showHold ? h.RecentLine : "");
        _holdConfirmed.Visible = signedIn;
        // The calm list hint: a loading line while Refresh hold waits, else unread / empty-list wording.
        SetHoldHint(h.ListHint(signedIn, Shell.HoldRefreshing));
        _holdConfirmed.Text = !h.HasView ? "Not confirmed yet" : $"Server confirmed at {ShellTheme.Clock(h.ConfirmedAtMs)}";
        _holdRefresh.Visible = signedIn;
        _holdRefresh.Disabled = Shell.Busy;
        _holdRefresh.Text = Shell.HoldRefreshing ? HoldSummaryView.RefreshBusyLabel : HoldSummaryView.RefreshLabel;
        if (_holdBuildFarm != null && IsInstanceValid(_holdBuildFarm))
        {
            bool ready = signedIn && h.CanBuildFarm;
            _holdBuildFarm.Visible = signedIn;
            _holdBuildFarm.Disabled = !ready || Shell.Busy;
            _holdBuildFarm.Text = Shell.HoldBuilding ? HoldSummaryView.BuildFarmBusyLabel : HoldSummaryView.BuildFarmLabel;
            _holdBuildFarm.TooltipText = ready ? HoldSummaryView.BuildFarmTooltip : HoldSummaryView.BuildFarmNeedsHoldTooltip;
        }
        if (Shell.HoldRefreshing && _holdRefreshStartedMs == 0) _holdRefreshStartedMs = Time.GetTicksMsec();
        else if (!Shell.HoldRefreshing) _holdRefreshStartedMs = 0;
        double waited = _holdRefreshStartedMs == 0 ? 0 : (Time.GetTicksMsec() - _holdRefreshStartedMs) / 1000.0;
        var last = Shell.LastHoldRead;
        bool failed = !Shell.HoldRefreshing && last is { IsOk: false } && last.Outcome != ApiOutcome.Refused;
        string buildNote = Shell.HoldBuildNote;
        if (signedIn && !Shell.HoldBuilding && !Shell.HoldRefreshing && buildNote != null) failed = Shell.HoldBuildNoteBad;
        string noteText = !signedIn ? ""
            : Shell.HoldBuilding ? HoldSummaryView.BuildFarmStarted
            : Shell.HoldRefreshing ? HoldSummaryView.RefreshProgress(waited)
            : buildNote != null ? buildNote
            : failed ? "Could not read your hold right now." + (h.HasHold ? " Showing the last confirmed hold." : h.HasView ? " Keeping the last confirmed status." : "")
            : h.HasHold ? h.SavedLine
            : "";
        SetHoldNote(noteText, failed);
    }

    private Control ResourceCard(string store)
    {
        string role = Roles.TryGetValue(store, out var r) ? r : "";
        var box = new PanelContainer
        {
            Name = "ResourceCard_" + store,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"{store}: {role}. Shown as the server last confirmed it.",
        };
        var row = ShellTheme.RowBox(14);
        row.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(row);
        var icon = new ResourceIcon(store) { Name = "ResourceIcon_" + store, Edge = IconEdge, Mode = () => Shell.App.Mode };
        _icons[store] = icon;
        row.AddChild(icon);

        // Left: the name, what the store is for, and the change since the last confirmed copy.
        var col = ShellTheme.Column(2);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);
        var name = ShellTheme.Text(store, "TechTitle");
        name.Name = "ResourceName_" + store;
        col.AddChild(name);
        var purpose = ShellTheme.Text(role, "Dim", wrap: true);
        purpose.Name = "ResourceRole_" + store;
        col.AddChild(purpose);
        var status = ShellTheme.Text("Not confirmed yet", "Dim", wrap: true);
        status.Name = "Home" + store + "Status";
        _status[store] = status;
        col.AddChild(status);

        // Right: the confirmed amount in a dark inset.
        var balance = new PanelContainer
        {
            Name = "ResourceBalance_" + store,
            ThemeTypeVariation = "Chip",
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        row.AddChild(balance);
        var amount = ShellTheme.Column(0);
        amount.MouseFilter = MouseFilterEnum.Ignore;
        balance.AddChild(amount);
        var caption = ShellTheme.Text("In store", "Dim");
        caption.Name = "ResourceCaption_" + store;
        caption.HorizontalAlignment = HorizontalAlignment.Right;
        amount.AddChild(caption);
        var value = ShellTheme.Text("—", "ResourceAmount");
        value.Name = "Home" + store;
        value.HorizontalAlignment = HorizontalAlignment.Right;
        value.CustomMinimumSize = new Vector2(84f, 0f);
        _values[store] = value;
        amount.AddChild(value);

        foreach (var l in new Control[] { name, purpose, status, caption, value }) l.MouseFilter = MouseFilterEnum.Ignore;
        return box;
    }

    public override void OnShown()
    {
        Shell.SetPrimary(null, null);
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.View;
        // Only a fresh confirmed snapshot lights an icon; redraws and pending reads keep the same Stores object.
        bool fresh = _trend.Observe(v);
        _refresh.Disabled = Shell.Busy;
        foreach (var name in ServerView.StoreNames)
        {
            long? change = _trend.Change(name);
            if (fresh) _icons[name].Pulse(change ?? 0);
            _values[name].Text = v.Stores == null ? "—" : v.Have(name).ToString("N0");
            (_status[name].Text, _status[name].ThemeTypeVariation) = change switch
            {
                > 0 and var gain => ($"+{gain:N0} since last update", "Good"),
                < 0 and var spent => ($"−{-spent:N0} since last update", "Warn"),
                0 => ("No change since last update", "Dim"),
                _ => (v.Stores != null ? "First confirmed update"
                    : v.HasView ? "No server stores yet" : "Not confirmed yet", "Dim"),
            };
        }
        _confirmed.Text = !v.HasView ? "Not confirmed yet"
            : $"Server confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}";
        _storesNote.Text = Shell.Busy ? "Waiting for the server…" : !v.HasView ? "Refresh stores to check with the server." : v.Stores == null
            ? "The server has no stores for this account yet. They appear once the Godot test bench or the web game reports them."
            : "Research costs are paid from these balances.";

        UpdateResearch(v);
        var s = Shell.App.Session;
        // The line moves only when ServerLink.Confirm ran for a confirmed reply; a pending or failed call keeps it.
        var link = Shell.Link;
        _linkDot.Color = !link.HasReply ? new Color(0.55f, 0.55f, 0.58f)
            : ShellServer.IsLive(link.Url) ? ShellTheme.Good
            : ShellServer.IsLocal(link.Url) ? ShellTheme.DeepGold : ShellTheme.Warn;
        _link.Text = link.Line(s.BaseUrl);
        _link.ThemeTypeVariation = link.HasReply ? "Good" : "Dim";
        _linkBox.TooltipText = $"{link.Tooltip(s.BaseUrl)}\nGuild presence: {Shell.Guild.PresenceLine}\nBoard presence: {Shell.Board.PresenceLine}\nBoard count: {Shell.Board.CountLine}\n{Shell.HoldPresenceLine}";
        UpdateHold();
        _account.Text = $"{s.Name}\n{(s.Kind.Length > 0 ? s.Kind : "account")} · {s.AccountId}\n{ShellServer.Label(s.BaseUrl)}{(ShellServer.IsLive(s.BaseUrl) ? "" : $" · Server: {s.BaseUrl}")}";
    }

    private double _tick;

    public override void _Process(double delta)
    {
        if (!Visible || Shell == null) return;
        PulseHoldRefresh(delta);
        if (Shell.View.ActiveId == null) return;
        _tick += delta;
        if (_tick < 0.5) return;
        _tick = 0;
        OnViewChanged();
    }
}

/// <summary>
/// Compares the two latest confirmed store snapshots for Home's change labels.
/// </summary>
public sealed class StoreTrend
{
    private IReadOnlyDictionary<string, long> _latest, _previous;

    /// <summary>
    /// Apply replaces the snapshot even when replies share a server timestamp. Returns true only when a new confirmed
    /// snapshot arrived (the same object seen again returns false).
    /// </summary>
    public bool Observe(ServerView v)
    {
        if (ReferenceEquals(v.Stores, _latest)) return false;
        _previous = _latest;
        _latest = v.Stores;
        return true;
    }

    public long? Change(string store) =>
        _latest == null || _previous == null ? null : _latest[store] - _previous[store];
}
