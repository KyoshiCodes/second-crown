using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Research panel: the six techs from research.json as a grid of tech cards. Each card shows a living
/// <see cref="TechIcon"/>, the tech name and bonus, a requirement line, a cost/time line, a status (Locked, Ready,
/// Waiting, In progress, Claimable, Complete) and, when it applies, a Start or Claim button. Selecting a card fills
/// the right detail panel and the bottom bar's green action.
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

    private enum State { Complete, InProgress, Claimable, Ready, Waiting, Locked }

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
        var name = ShellTheme.Text(tech.Name, "Subheading", wrap: true);
        name.Name = "TechName_" + tech.Id;
        names.AddChild(name);
        names.AddChild(ShellTheme.Text(tech.Summary, "Good", wrap: true));
        head.AddChild(names);
        col.AddChild(head);

        ui.Needs = ShellTheme.Text(NeedsText(tech), "Dim", wrap: true);
        ui.Needs.Name = "TechNeeds_" + tech.Id;
        col.AddChild(ui.Needs);
        ui.Cost = ShellTheme.Text(CostText(tech), "Dim", wrap: true);
        ui.Cost.Name = "TechCost_" + tech.Id;
        col.AddChild(ui.Cost);

        var foot = ShellTheme.RowBox(8);
        foot.CustomMinimumSize = new Vector2(0f, 32f);
        foot.MouseFilter = MouseFilterEnum.Ignore;
        ui.Status = ShellTheme.Text("—", "Dim");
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
        if (v.Completed.Contains(t.Id)) return State.Complete;
        if (v.ActiveId == t.Id) return v.RemainingMs > 0 ? State.InProgress : State.Claimable;
        if (t.Needs.Any(n => !v.Completed.Contains(n))) return State.Locked;
        return v.ActiveId != null ? State.Waiting : State.Ready;
    }

    private void Act(string techId)
    {
        Select(techId);
        var t = ResearchTree.Find(techId);
        switch (StateOf(t))
        {
            case State.Ready: _ = Shell.StartResearch(techId); break;
            case State.Claimable: _ = Shell.ClaimResearch(techId); break;
        }
    }

    private static string NeedsText(Tech t) =>
        t.Needs.Length == 0 ? "No requirements" : "Needs " + string.Join(", ", t.Needs.Select(n => ResearchTree.Find(n)?.Name ?? n));

    private static string CostText(Tech t) =>
        string.Join(" · ", t.Cost.Select(c => $"{c.amount:N0} {c.store}")) + " · " + ShellTheme.Duration(t.DurationMs);

    public override void OnViewChanged()
    {
        // Hidden: OnShown redraws; drawing now would take over the shared detail panel and bottom action.
        if (Shell == null || _cards.Count == 0 || !Visible) return;
        var v = Shell.View;
        bool known = v.HasView;
        foreach (var ui in _cards)
        {
            var s = StateOf(ui.Tech);
            ui.Box.ThemeTypeVariation = ui.Tech.Id == _selected ? "CardSelected" : "Card";
            ui.Status.Text = !known ? "—" : s switch
            {
                State.Complete => "Complete",
                State.InProgress => "In progress · " + ShellTheme.Duration(v.RemainingMs),
                State.Claimable => "Claimable",
                State.Ready => "Ready",
                State.Waiting => "Waiting",
                _ => "Locked",
            };
            ui.Status.ThemeTypeVariation = !known ? "Dim" : s switch
            {
                State.Complete or State.Claimable or State.Ready => "Good",
                State.InProgress => "Warn",
                _ => "Dim",
            };
            ui.Needs.ThemeTypeVariation = known && s == State.Locked ? "Bad" : "Dim";
            bool short_ = v.Stores != null && ui.Tech.Cost.Any(c => v.Have(c.store) < c.amount);
            ui.Cost.ThemeTypeVariation = known && s == State.Ready && short_ ? "Bad" : "Dim";
            (ui.Action.Text, ui.Action.Visible) = !known ? ("", false) : s switch
            {
                State.Ready => ("Start", true),
                State.Claimable => ("Claim", true),
                _ => ("", false),
            };
            ui.Action.ThemeTypeVariation = ui.Action.Visible ? "Primary" : "";
            ui.Action.TooltipText = s == State.Claimable ? "POST /api/research/claim" : "POST /api/research/start";
            ui.Action.Disabled = Shell.Busy || !known;
        }
        UpdateDetail();
    }

    private void UpdateDetail()
    {
        var t = ResearchTree.Find(_selected);
        var v = Shell.View;
        var s = StateOf(t);
        bool known = v.HasView;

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

        col.AddChild(ShellTheme.Text(s is State.Complete or State.Claimable or State.InProgress ? "COST PAID" : "COST", "Caption"));
        foreach (var (store, amount) in t.Cost)
        {
            var line = ShellTheme.RowBox(8);
            line.AddChild(ShellTheme.Swatch(ShellTheme.StoreColor(store), 10f));
            var label = ShellTheme.Text($"{amount} {store}");
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(label);
            if (v.Stores != null && s is State.Ready or State.Locked or State.Waiting)
                line.AddChild(ShellTheme.Text($"have {v.Have(store):N0}", v.Have(store) >= amount ? "Good" : "Bad"));
            col.AddChild(line);
        }

        col.AddChild(ShellTheme.Text("TIME", "Caption"));
        col.AddChild(ShellTheme.Text(ShellTheme.Duration(t.DurationMs) + " on the server clock"));

        col.AddChild(ShellTheme.Text("STATUS", "Caption"));
        string status = !known ? "Not confirmed yet. Press Refresh." : s switch
        {
            State.Complete => "Complete. The bonus is yours.",
            State.InProgress => $"In progress · {ShellTheme.Duration(v.RemainingMs)} left\nFinishes at {ShellTheme.Clock(v.ActiveFinishesMs)}",
            State.Claimable => "Claimable. The bonus applies after the server confirms.",
            State.Ready => v.Stores == null ? "The server has no stores for this account yet."
                : t.Cost.Any(c => v.Have(c.store) < c.amount) ? "Ready, but your server stores are short." : "Ready to start.",
            State.Waiting => $"Waiting: {ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} is in progress. One at a time.",
            _ => "Locked: finish the required techs first.",
        };
        col.AddChild(ShellTheme.Text(status, s == State.InProgress ? "Warn" : null, wrap: true));
        Shell.SetDetail(col);

        string id = t.Id;
        if (known && s == State.Ready)
            Shell.SetPrimary($"Start {t.Name}", () => _ = Shell.StartResearch(id), !Shell.Busy, "POST /api/research/start");
        else if (known && s == State.Claimable)
            Shell.SetPrimary($"Claim {t.Name}", () => _ = Shell.ClaimResearch(id), !Shell.Busy, "POST /api/research/claim");
        else if (known && s == State.InProgress)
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
