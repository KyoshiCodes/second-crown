using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Research panel: a Research desk card (last confirmed time, progress and a "Refresh research" button), then the six
/// techs from research.json as a grid of Melvor-style research cards. Each card shows a living <see cref="TechIcon"/>,
/// a gold title with its research type chip (Drill, Herbal, Smithing, Scholar, Watch, Lore), a short description, the
/// bonus, requirements, an inset cost line (Cost or Paid, plus time), a status badge and a Start or Claim button when
/// applicable. Selecting a card fills the right detail panel and the bottom bar's green action.
///
/// Refresh research (here and in the bottom bar) is the read-only POST /api/research/fetch with the login token
/// (<see cref="AppShell.RefreshResearch"/>); the desk says it is waiting, and nothing on the cards changes until the
/// shell applies a confirmed reply. A refused or failed read keeps the last confirmed research and says why. The type
/// chips and descriptions are fixed display text; costs, statuses and times come from research.json and the server.
///
/// Start = POST /api/research/start { tech }; Claim = POST /api/research/claim { tech }, both with the login token
/// as the Bearer identity (through <see cref="AppShell"/>). The server checks the prerequisites, the one-at-a-time
/// rule and the cost against its store copy, and stamps the times. The cards are drawn only from the confirmed
/// <see cref="ServerView"/>: while a request is in flight they keep their last confirmed status with the buttons
/// disabled, and they change only when the shell applies a confirmed reply. The countdown uses the server timestamp
/// plus local monotonic elapsed time.
/// </summary>
public partial class ResearchPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>Fixed display text per tech: the research type chip and a one-line description. Not rules.</summary>
    public static readonly IReadOnlyDictionary<string, (string Type, string Blurb)> Flavor = new Dictionary<string, (string, string)>
    {
        ["field_drills"] = ("Drill", "Daily drills on the muster field sharpen every blade."),
        ["herb_lore"] = ("Herbal", "Healers press herbs into tonics for the long march."),
        ["tempered_steel"] = ("Smithing", "Smiths quench and fold steel for heavier blows."),
        ["scribes_ledger"] = ("Scholar", "Scribes record each lesson so skills grow faster."),
        ["watch_rota"] = ("Watch", "Lookouts with lenses keep the walls watched while you rest."),
        ["royal_library"] = ("Lore", "A hall of tomes for the realm's deepest mastery."),
    };

    public static (string Type, string Blurb) FlavorOf(Tech t) =>
        Flavor.TryGetValue(t.Id, out var f) ? f : ("Study", t.Summary);

    private enum State { Unconfirmed, Complete, InProgress, Claimable, Ready, Waiting, Locked, NoStores, ShortOnStores }

    private sealed class CardUi
    {
        public Tech Tech;
        public PanelContainer Box;
        public Label Status, Needs, Cost;
        public PanelContainer Badge;
        public Button Action;
    }

    private readonly List<CardUi> _cards = new();
    private string _selected = ResearchTree.Techs[0].Id;
    private double _tick;
    private Label _confirmed, _progress, _readStatus;
    private PanelContainer _readFeedback;
    private Button _refresh;

    public override string Title => "Research";
    public override string Subtitle => "Research one tech at a time. Claim it when the server timer finishes.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "ResearchScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the desk: last confirmed time, progress, Refresh research and the read status
        var (deskCard, desk) = Card("Research desk");
        deskCard.Name = "ResearchDesk";
        page.AddChild(deskCard);
        var check = ShellTheme.RowBox(10);
        var lines = ShellTheme.Column(2);
        lines.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        lines.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _confirmed = ShellTheme.Text("", "HudValue", wrap: true);
        _confirmed.Name = "ResearchConfirmed";
        lines.AddChild(_confirmed);
        _progress = ShellTheme.Text("", wrap: true);
        _progress.Name = "ResearchProgress";
        lines.AddChild(_progress);
        check.AddChild(lines);
        _refresh = ShellTheme.Btn("Refresh research", () => _ = Shell.RefreshResearch(), "Primary",
            "Fetch your confirmed research and stores from the server");
        _refresh.Name = "ResearchRefresh";
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _refresh.CustomMinimumSize = new Vector2(160f, 36f);
        check.AddChild(_refresh);
        desk.AddChild(check);
        _readFeedback = new PanelContainer { Name = "ResearchReadFeedback", Visible = false };
        _readStatus = ShellTheme.Text("", "Dim", wrap: true);
        _readStatus.Name = "ResearchReadStatus";
        _readFeedback.AddChild(_readStatus);
        desk.AddChild(_readFeedback);

        var grid = new GridContainer { Name = "TechGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        foreach (var tech in ResearchTree.Techs) grid.AddChild(TechCard(tech));
    }

    private Control TechCard(Tech tech)
    {
        var ui = new CardUi { Tech = tech };
        ui.Box = new PanelContainer
        {
            Name = "TechCard_" + tech.Id,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            MouseFilter = MouseFilterEnum.Stop,
            FocusMode = FocusModeEnum.All,
        };
        ui.Box.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept"))
            {
                ui.Box.GrabFocus();
                Select(tech.Id);
                ui.Box.AcceptEvent();
            }
        };
        ui.Box.FocusEntered += () => Select(tech.Id);

        var col = ShellTheme.Column(6);
        col.MouseFilter = MouseFilterEnum.Ignore;
        ui.Box.AddChild(col);

        var head = ShellTheme.RowBox(10);
        head.MouseFilter = MouseFilterEnum.Ignore;
        head.AddChild(new TechIcon(tech.Id) { Name = "TechIcon_" + tech.Id, Mode = () => Shell.App.Mode });
        var names = ShellTheme.Column(2);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        names.MouseFilter = MouseFilterEnum.Ignore;
        var name = ShellTheme.Text(tech.Name, "TechTitle", wrap: true);
        name.Name = "TechName_" + tech.Id;
        names.AddChild(name);
        var (type, blurb) = FlavorOf(tech);
        var typeChip = new PanelContainer { Name = "TechType_" + tech.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        var typeLabel = ShellTheme.Text(type, "FieldLabel");
        typeLabel.MouseFilter = MouseFilterEnum.Ignore;
        typeChip.AddChild(typeLabel);
        names.AddChild(typeChip);
        head.AddChild(names);
        col.AddChild(head);

        var about = ShellTheme.Text(blurb, null, wrap: true);
        about.Name = "TechBlurb_" + tech.Id;
        about.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(about);
        var bonus = ShellTheme.Text("Bonus · " + tech.Summary, "Good", wrap: true);
        bonus.Name = "TechBonus_" + tech.Id;
        bonus.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(bonus);

        ui.Needs = ShellTheme.Text(NeedsText(tech), "Dim", wrap: true);
        ui.Needs.Name = "TechNeeds_" + tech.Id;
        col.AddChild(ui.Needs);
        var costInset = new PanelContainer { Name = "TechDetails_" + tech.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var costCol = ShellTheme.Column(0);
        costCol.MouseFilter = MouseFilterEnum.Ignore;
        ui.Cost = ShellTheme.Text("", "HudValue", wrap: true);
        ui.Cost.Name = "TechCost_" + tech.Id;
        costCol.AddChild(ui.Cost);
        var time = ShellTheme.Text($"Time · {ShellTheme.Duration(tech.DurationMs)}", wrap: true);
        time.MouseFilter = MouseFilterEnum.Ignore;
        costCol.AddChild(time);
        costInset.AddChild(costCol);
        col.AddChild(costInset);
        col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        var foot = ShellTheme.RowBox(8);
        foot.CustomMinimumSize = new Vector2(0f, 32f);
        foot.MouseFilter = MouseFilterEnum.Ignore;
        ui.Badge = new PanelContainer { Name = "TechBadge_" + tech.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore,
            SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        ui.Status = ShellTheme.Text("Awaiting server data", "Dim", wrap: true);
        ui.Status.Name = "TechStatus_" + tech.Id;
        ui.Status.VerticalAlignment = VerticalAlignment.Center;
        ui.Badge.AddChild(ui.Status);
        foot.AddChild(ui.Badge);
        ui.Action = ShellTheme.Btn("", () => Act(tech.Id));
        ui.Action.Name = "TechAction_" + tech.Id;
        ui.Action.CustomMinimumSize = new Vector2(76f, 32f);
        ui.Action.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        ui.Action.Visible = false;
        foot.AddChild(ui.Action);
        col.AddChild(foot);

        foreach (var l in new Control[] { name, ui.Needs, ui.Cost, ui.Status }) l.MouseFilter = MouseFilterEnum.Ignore;
        ui.Box.TooltipText = $"{tech.Name} · {type}\n{blurb}\nShow requirements and costs";
        _cards.Add(ui);
        return ui.Box;
    }

    public override void OnShown()
    {
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
        if (!Shell.View.HasView && !Shell.Busy) _ = Shell.RefreshResearch();
    }

    public void Select(string techId)
    {
        _selected = techId;
        OnViewChanged();
    }

    private State StateOf(Tech t)
    {
        var v = Shell.View;
        if (!v.HasView) return State.Unconfirmed;
        if (v.Completed.Contains(t.Id)) return State.Complete;
        if (v.ActiveId == t.Id) return v.RemainingMs > 0 ? State.InProgress : State.Claimable;
        if (t.Needs.Any(n => !v.Completed.Contains(n))) return State.Locked;
        if (v.ActiveId != null) return State.Waiting;
        if (v.Stores == null) return State.NoStores;
        return t.Cost.Any(c => v.Have(c.store) < c.amount) ? State.ShortOnStores : State.Ready;
    }

    private void Act(string techId)
    {
        if (Shell.Busy) return;
        if (_selected != techId) Select(techId);
        var t = ResearchTree.Find(techId);
        switch (StateOf(t))
        {
            case State.Ready: _ = Shell.StartResearch(techId); break;
            case State.Claimable: _ = Shell.ClaimResearch(techId); break;
        }
    }

    private static string NeedsText(Tech t) =>
        t.Needs.Length == 0 ? "No requirements" : "Needs " + string.Join(", ", t.Needs.Select(n => ResearchTree.Find(n)?.Name ?? n));

    private static bool IsPaid(State state) => state is State.Complete or State.InProgress or State.Claimable;

    private static string StartHint(State state) => state switch
    {
        State.NoStores => "This account has no stores on the server yet.",
        State.ShortOnStores => "Your confirmed stores are short. Refresh after updating them.",
        _ => "Send a start request to the server.",
    };

    public override void OnViewChanged()
    {
        // Hidden: OnShown redraws; drawing now would take over the shared detail panel and bottom action.
        if (Shell == null || _cards.Count == 0 || !Visible) return;
        var v = Shell.View;
        UpdateDesk();
        foreach (var ui in _cards)
        {
            var s = StateOf(ui.Tech);
            ui.Box.ThemeTypeVariation = ui.Tech.Id == _selected ? "CardSelected" : "Card";
            ui.Status.Text = s switch
            {
                State.Complete => "Complete",
                State.InProgress => "In progress · " + ShellTheme.Duration(v.RemainingMs),
                State.Claimable => "Claimable",
                State.Ready => "Ready",
                State.Waiting => "Waiting",
                State.Locked => "Locked",
                State.NoStores => "No server stores",
                State.ShortOnStores => "Stores short",
                _ => "Awaiting server data",
            };
            ui.Status.ThemeTypeVariation = s switch
            {
                State.Complete or State.Claimable or State.Ready => "Good",
                State.InProgress => "Warn",
                State.NoStores or State.ShortOnStores => "Bad",
                _ => "Dim",
            };
            ui.Needs.ThemeTypeVariation = s == State.Locked ? "Bad" : "Dim";
            ui.Box.TooltipText = $"{ui.Tech.Name} · {FlavorOf(ui.Tech).Type} · {ui.Status.Text}\n{FlavorOf(ui.Tech).Blurb}\nShow requirements and costs";
            // Keep wrapped costs readable by keeping each amount with its resource.
            string amounts = string.Join(", ", ui.Tech.Cost.Select(c => $"{c.amount:N0}\u00a0{c.store}"));
            ui.Cost.Text = $"{(IsPaid(s) ? "Paid" : "Cost")} · {amounts}";
            ui.Cost.ThemeTypeVariation = s == State.ShortOnStores ? "Bad" : "HudValue";
            (ui.Action.Text, ui.Action.Visible) = s switch
            {
                State.Ready or State.NoStores or State.ShortOnStores => ("Start", true),
                State.Claimable => ("Claim", true),
                _ => ("", false),
            };
            ui.Action.ThemeTypeVariation = "Primary";
            ui.Action.TooltipText = s == State.Claimable ? "Send a claim request to the server." : StartHint(s);
            ui.Action.Disabled = Shell.Busy || s is not (State.Ready or State.Claimable);
        }
        UpdateDetail();
    }

    /// <summary>The desk: drawn from the confirmed view plus the shell's last Research read; never from a pending one.</summary>
    private void UpdateDesk()
    {
        var v = Shell.View;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.ResearchRefreshing ? "Refreshing…" : "Refresh research";
        _confirmed.Text = v.HasView ? $"Last confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Awaiting server confirmation";
        string active = v.ActiveId == null ? "No research in progress."
            : v.RemainingMs > 0 ? $"{ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} in progress · {ShellTheme.Duration(v.RemainingMs)} left."
            : $"{ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} is ready to claim.";
        _progress.Text = v.HasView ? $"{v.Completed.Count} of {ResearchTree.Techs.Count} complete · {active}" : "Cards show their status after a confirmed read.";
        var last = Shell.LastResearchRead;
        _readStatus.Text = Shell.ResearchRefreshing ? "Refreshing research…"
            : last is { IsOk: false } ? (last.Outcome == ApiOutcome.Refused ? "Refresh refused. " : "Refresh unavailable. ") + last.Message +
                (v.HasView ? " Showing the last confirmed research." : "")
            : "";
        _readFeedback.ThemeTypeVariation = Shell.ResearchRefreshing ? "Chip" : "ErrorBox";
        _readStatus.ThemeTypeVariation = Shell.ResearchRefreshing ? "HudValue" : "Bad";
        _readFeedback.Visible = _readStatus.Text.Length > 0;
    }

    private void UpdateDetail()
    {
        var t = ResearchTree.Find(_selected);
        var v = Shell.View;
        var s = StateOf(t);

        var col = ShellTheme.Column(8);
        col.Name = "ResearchDetail";
        col.AddChild(ShellTheme.Text(t.Name, "Heading"));
        col.AddChild(ShellTheme.Text($"{FlavorOf(t).Type} · {FlavorOf(t).Blurb}", "Dim", wrap: true));
        col.AddChild(ShellTheme.Text(t.Summary, "Good", wrap: true));
        col.AddChild(new HSeparator());

        col.AddChild(ShellTheme.Text("REQUIRES", "Caption"));
        if (t.Needs.Length == 0) col.AddChild(ShellTheme.Text("None", "Dim"));
        foreach (var need in t.Needs)
        {
            bool done = v.Completed.Contains(need);
            col.AddChild(ShellTheme.Text($"{(done ? "Done" : "Not yet")} · {ResearchTree.Find(need)?.Name ?? need}", done ? "Good" : "Bad"));
        }

        col.AddChild(ShellTheme.Text(IsPaid(s) ? "COST PAID" : "COST", "Caption"));
        foreach (var (store, amount) in t.Cost)
        {
            var line = ShellTheme.RowBox(8);
            line.AddChild(ShellTheme.Swatch(ShellTheme.StoreColor(store), 10f));
            var label = ShellTheme.Text($"{amount} {store}");
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(label);
            if (v.Stores != null && !IsPaid(s))
                line.AddChild(ShellTheme.Text($"have {v.Have(store):N0}", v.Have(store) >= amount ? "Good" : "Bad"));
            col.AddChild(line);
        }

        col.AddChild(ShellTheme.Text("TIME", "Caption"));
        col.AddChild(ShellTheme.Text(ShellTheme.Duration(t.DurationMs) + " on the server clock"));

        col.AddChild(ShellTheme.Text("STATUS", "Caption"));
        string status = s switch
        {
            State.Complete => "Complete. The bonus is yours.",
            State.InProgress => $"In progress · {ShellTheme.Duration(v.RemainingMs)} left\nFinishes at {ShellTheme.Clock(v.ActiveFinishesMs)}",
            State.Claimable => "Claimable. The bonus applies after the server confirms.",
            State.Ready => "Ready to start.",
            State.NoStores or State.ShortOnStores => StartHint(s),
            State.Waiting => $"Finish and claim {ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} first.",
            State.Locked => "Finish the required techs first.",
            _ => "Waiting for confirmed research. Use Refresh to check again.",
        };
        col.AddChild(ShellTheme.Text(status, s == State.InProgress ? "Warn" : null, wrap: true));
        Shell.SetDetail(col);

        string id = t.Id;
        if (s is State.Ready or State.NoStores or State.ShortOnStores)
            Shell.SetPrimary($"Start {t.Name}", () => Act(id), !Shell.Busy && s == State.Ready, StartHint(s));
        else if (s == State.Claimable)
            Shell.SetPrimary($"Claim {t.Name}", () => Act(id), !Shell.Busy, "Send a claim request to the server.");
        else if (s == State.InProgress)
            Shell.SetPrimary($"Claim in {ShellTheme.Duration(v.RemainingMs)}", null, false);
        else
            Shell.SetPrimary(null, null);
    }

    public override void _Process(double delta)
    {
        if (!Visible || Shell?.View.ActiveId == null) return;
        _tick += delta;
        if (_tick < 1) return;
        _tick = 0;
        OnViewChanged();
    }
}
