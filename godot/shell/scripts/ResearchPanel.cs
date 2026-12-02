using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Research panel: the six techs from research.json as a grid of tech cards. Each card shows a living
/// <see cref="TechIcon"/>, name, bonus, requirements, cost, time, status and a Start or Claim button when applicable.
/// Selecting a card fills the right detail panel and the bottom bar's green action.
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

    private enum State { Unconfirmed, Complete, InProgress, Claimable, Ready, Waiting, Locked, NoStores, ShortOnStores }

    private sealed class CardUi
    {
        public Tech Tech;
        public PanelContainer Box;
        public Label Status, Needs, Cost;
        public Button Action;
    }

    private readonly List<CardUi> _cards = new();
    private string _selected = ResearchTree.Techs[0].Id;
    private double _tick;

    public override string Title => "Research";
    public override string Subtitle => "Research one tech at a time. Claim it when the server timer finishes.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var grid = new GridContainer { Name = "TechGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        scroll.AddChild(grid);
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
            TooltipText = $"Show requirements and costs for {tech.Name}",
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
        var names = ShellTheme.Column(0);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        names.MouseFilter = MouseFilterEnum.Ignore;
        var name = ShellTheme.Text(tech.Name, "TechTitle", wrap: true);
        name.Name = "TechName_" + tech.Id;
        names.AddChild(name);
        names.AddChild(ShellTheme.Text(tech.Summary, "Dim", wrap: true));
        head.AddChild(names);
        col.AddChild(head);

        ui.Needs = ShellTheme.Text(NeedsText(tech), "Dim", wrap: true);
        ui.Needs.Name = "TechNeeds_" + tech.Id;
        col.AddChild(ui.Needs);
        ui.Cost = ShellTheme.Text("", wrap: true);
        ui.Cost.Name = "TechCost_" + tech.Id;
        col.AddChild(ui.Cost);
        col.AddChild(ShellTheme.Text($"Time · {ShellTheme.Duration(tech.DurationMs)}", "Dim", wrap: true));
        col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });

        var foot = ShellTheme.RowBox(8);
        foot.CustomMinimumSize = new Vector2(0f, 32f);
        foot.MouseFilter = MouseFilterEnum.Ignore;
        ui.Status = ShellTheme.Text("Checking research", "Dim", wrap: true);
        ui.Status.Name = "TechStatus_" + tech.Id;
        ui.Status.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        ui.Status.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(ui.Status);
        ui.Action = ShellTheme.Btn("", () => Act(tech.Id));
        ui.Action.Name = "TechAction_" + tech.Id;
        ui.Action.CustomMinimumSize = new Vector2(76f, 32f);
        ui.Action.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        ui.Action.Visible = false;
        foot.AddChild(ui.Action);
        col.AddChild(foot);

        foreach (var l in new Control[] { name, ui.Needs, ui.Cost, ui.Status }) l.MouseFilter = MouseFilterEnum.Ignore;
        _cards.Add(ui);
        return ui.Box;
    }

    public override void OnShown()
    {
        OnViewChanged();
        if (!Shell.View.HasView && !Shell.Busy) _ = Shell.Refresh();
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
                _ => Shell.Busy ? "Checking research" : "Awaiting server data",
            };
            ui.Status.ThemeTypeVariation = s switch
            {
                State.Complete or State.Claimable or State.Ready => "Good",
                State.InProgress => "Warn",
                State.NoStores or State.ShortOnStores => "Bad",
                _ => "Dim",
            };
            ui.Needs.ThemeTypeVariation = s == State.Locked ? "Bad" : "Dim";
            string amounts = string.Join(" · ", ui.Tech.Cost.Select(c => $"{c.amount:N0} {c.store}"));
            ui.Cost.Text = $"{(IsPaid(s) ? "Paid" : "Cost")} · {amounts}";
            ui.Cost.ThemeTypeVariation = s == State.ShortOnStores ? "Bad" : "";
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

    private void UpdateDetail()
    {
        var t = ResearchTree.Find(_selected);
        var v = Shell.View;
        var s = StateOf(t);

        var col = ShellTheme.Column(8);
        col.Name = "ResearchDetail";
        col.AddChild(ShellTheme.Text(t.Name, "Heading"));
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
