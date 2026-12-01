using System.Collections.Generic;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Research test panel: the six techs from research.json as clickable rows (state · name · bonus · cost · time ·
/// action). Selecting a row fills the right detail panel and the bottom bar's green action.
///
/// Start = POST /api/research/start { tech }; Claim = POST /api/research/claim { tech }. The server checks the
/// prerequisites, the one-at-a-time rule and the cost against its store copy, and stamps the times; the panel shows
/// its confirmed reply. The countdown uses the server timestamp plus local monotonic elapsed time.
/// </summary>
public partial class ResearchPanel : ShellPanel
{
    private enum State { Complete, Running, Ready, Available, Waiting, Locked }

    private sealed class RowUi
    {
        public Tech Tech;
        public PanelContainer Box;
        public Label State, Cost;
        public Button Action;
    }

    private readonly List<RowUi> _rows = new();
    private string _selected = ResearchTree.Techs[0].Id;
    private double _tick;

    public override string Title => "Research";
    public override string Subtitle => "Research one tech at a time. Claim it when the server timer finishes.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var list = ShellTheme.Column(6);
        list.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(list);

        foreach (var tech in ResearchTree.Techs)
        {
            var ui = new RowUi { Tech = tech };
            ui.Box = new PanelContainer
            {
                Name = "Tech_" + tech.Id,
                ThemeTypeVariation = "Row",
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
            var line = ShellTheme.RowBox(12);
            line.MouseFilter = MouseFilterEnum.Ignore;
            ui.State = ShellTheme.Text("", "Dim");
            ui.State.CustomMinimumSize = new Vector2(78f, 0f);
            ui.State.VerticalAlignment = VerticalAlignment.Center;
            line.AddChild(ui.State);
            var names = ShellTheme.Column(0);
            names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            names.MouseFilter = MouseFilterEnum.Ignore;
            names.AddChild(ShellTheme.Text(tech.Name, "Subheading"));
            names.AddChild(ShellTheme.Text(tech.Summary, "Dim", wrap: true));
            line.AddChild(names);
            ui.Cost = ShellTheme.Text("", null);
            ui.Cost.CustomMinimumSize = new Vector2(118f, 0f);
            ui.Cost.VerticalAlignment = VerticalAlignment.Center;
            line.AddChild(ui.Cost);
            var time = ShellTheme.Text(ShellTheme.Duration(tech.DurationMs), "Dim");
            time.CustomMinimumSize = new Vector2(44f, 0f);
            time.VerticalAlignment = VerticalAlignment.Center;
            line.AddChild(time);
            ui.Action = ShellTheme.Btn("", () => Act(tech.Id));
            ui.Action.CustomMinimumSize = new Vector2(70f, 34f);
            ui.Action.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var actionSlot = new CenterContainer { CustomMinimumSize = new Vector2(70f, 0f), MouseFilter = MouseFilterEnum.Ignore };
            actionSlot.AddChild(ui.Action);
            line.AddChild(actionSlot);
            foreach (var l in new Control[] { ui.State, ui.Cost, time }) l.MouseFilter = MouseFilterEnum.Ignore;
            ui.Box.AddChild(line);
            list.AddChild(ui.Box);
            _rows.Add(ui);
        }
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
        if (v.ActiveId == t.Id) return v.RemainingMs > 0 ? State.Running : State.Ready;
        if (t.Needs.Any(n => !v.Completed.Contains(n))) return State.Locked;
        return v.ActiveId != null ? State.Waiting : State.Available;
    }

    private void Act(string techId)
    {
        Select(techId);
        var t = ResearchTree.Find(techId);
        switch (StateOf(t))
        {
            case State.Available: _ = Shell.StartResearch(techId); break;
            case State.Ready: _ = Shell.ClaimResearch(techId); break;
        }
    }

    private string CostText(Tech t) => string.Join("\n", t.Cost.Select(c => $"{c.amount:N0} {c.store}"));

    public override void OnViewChanged()
    {
        // Hidden: OnShown redraws; drawing now would take over the shared detail panel and bottom action.
        if (Shell == null || _rows.Count == 0 || !Visible) return;
        bool known = Shell.View.HasView;
        foreach (var ui in _rows)
        {
            var s = StateOf(ui.Tech);
            ui.Box.ThemeTypeVariation = ui.Tech.Id == _selected ? "RowSelected" : "Row";
            ui.State.Text = !known ? "—" : s switch
            {
                State.Complete => "Complete",
                State.Running => ShellTheme.Duration(Shell.View.RemainingMs) + " left",
                State.Ready => "Ready",
                State.Available => "Available",
                State.Waiting => "Waiting",
                _ => "Locked",
            };
            ui.State.ThemeTypeVariation = !known ? "Dim" : s switch
            {
                State.Complete or State.Ready => "Good",
                State.Running => "Warn",
                State.Available => "",
                _ => "Dim",
            };
            bool short_ = Shell.View.Stores != null && ui.Tech.Cost.Any(c => Shell.View.Have(c.store) < c.amount);
            ui.Cost.Text = CostText(ui.Tech);
            ui.Cost.ThemeTypeVariation = s is State.Available && short_ ? "Bad" : s is State.Complete ? "Dim" : "";
            (ui.Action.Text, ui.Action.Visible) = s switch
            {
                State.Available => ("Start", true),
                State.Ready => ("Claim", true),
                _ => ("", false),
            };
            ui.Action.ThemeTypeVariation = s is State.Available or State.Ready ? "Primary" : "";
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

        col.AddChild(ShellTheme.Text(s is State.Complete or State.Ready or State.Running ? "COST PAID" : "COST", "Caption"));
        foreach (var (store, amount) in t.Cost)
        {
            var line = ShellTheme.RowBox(8);
            line.AddChild(ShellTheme.Swatch(ShellTheme.StoreColor(store), 10f));
            var label = ShellTheme.Text($"{amount} {store}");
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(label);
            if (v.Stores != null && s is State.Available or State.Locked or State.Waiting)
                line.AddChild(ShellTheme.Text($"have {v.Have(store):N0}", v.Have(store) >= amount ? "Good" : "Bad"));
            col.AddChild(line);
        }

        col.AddChild(ShellTheme.Text("TIME", "Caption"));
        col.AddChild(ShellTheme.Text(ShellTheme.Duration(t.DurationMs) + " on the server clock"));

        col.AddChild(ShellTheme.Text("STATUS", "Caption"));
        string status = !known ? "Not confirmed yet. Press Refresh." : s switch
        {
            State.Complete => "Complete. The bonus is yours.",
            State.Running => $"Researching · {ShellTheme.Duration(v.RemainingMs)} left\nFinishes at {ShellTheme.Clock(v.ActiveFinishesMs)}",
            State.Ready => "Ready to claim. The bonus applies after the server confirms.",
            State.Available => v.Stores == null ? "The server has no stores for this account yet."
                : t.Cost.Any(c => v.Have(c.store) < c.amount) ? "Available, but your server stores are short." : "Available to start.",
            State.Waiting => $"Waiting: {ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} is researching. One at a time.",
            _ => "Locked: finish the required techs first.",
        };
        col.AddChild(ShellTheme.Text(status, s == State.Running ? "Warn" : null, wrap: true));
        Shell.SetDetail(col);

        string id = t.Id;
        if (known && s == State.Available)
            Shell.SetPrimary($"Start {t.Name}", () => _ = Shell.StartResearch(id), !Shell.Busy, "POST /api/research/start");
        else if (known && s == State.Ready)
            Shell.SetPrimary($"Claim {t.Name}", () => _ = Shell.ClaimResearch(id), !Shell.Busy, "POST /api/research/claim");
        else if (known && s == State.Running)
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
