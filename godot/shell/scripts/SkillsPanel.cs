using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Skills: a Melvor-style grid of skill cards, each with a living <see cref="SkillIcon"/>, its name and a short
/// status line. The status lines come only from <see cref="AppShell.Skills"/>, the last confirmed skills check:
/// they wait until the server answers, and a pending or failed check keeps the last confirmed lines.
/// <b>Refresh skills</b> (here or in the footer) runs <see cref="AppShell.RefreshSkills"/>.
/// </summary>
public partial class SkillsPanel : ShellPanel
{
    public const int Columns = 3;

    private readonly Dictionary<SkillsView.Kind, Label> _status = new();
    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Skills";
    public override string Subtitle => "Train gathering, craft and study skills. Progress will be kept by the server.";

    protected override void Build()
    {
        var grid = new GridContainer { Name = "SkillGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        AddChild(grid);
        foreach (var skill in SkillsView.All) grid.AddChild(SkillCard(skill));

        var (card, body) = Card(null);
        card.Name = "SkillsStatus";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(card);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "SkillsConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh skills", () => _ = Shell.RefreshSkills(),
            tooltip: "Ask the server to confirm your skills");
        _refresh.Name = "SkillsRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        body.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "SkillsReadStatus";
        body.AddChild(_readStatus);
    }

    private Control SkillCard(SkillsView.Skill skill)
    {
        var card = new PanelContainer { Name = "Skill" + skill.Kind, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        card.TooltipText = skill.Blurb;
        var row = ShellTheme.RowBox(12);
        card.AddChild(row);
        var icon = new SkillIcon(skill.Kind) { Name = "SkillIcon" + skill.Kind, Mode = () => Shell.App.Mode };
        row.AddChild(icon);
        var text = ShellTheme.Column(2);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        text.AddChild(ShellTheme.Text(skill.Name, "Subheading"));
        var blurb = ShellTheme.Text(skill.Blurb, "Dim", wrap: true);
        text.AddChild(blurb);
        var status = ShellTheme.Text("", "Caption");
        status.Name = "SkillStatus" + skill.Kind;
        _status[skill.Kind] = status;
        text.AddChild(status);
        row.AddChild(text);
        return card;
    }

    public override void OnShown()
    {
        base.OnShown();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Skills;
        foreach (var label in _status.Values) label.Text = v.Status;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Skills confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Last skills check · —";
        var last = Shell.LastSkillsRead;
        _readStatus.ThemeTypeVariation = Shell.SkillsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SkillsRefreshing ? "Asking the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed skills." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
