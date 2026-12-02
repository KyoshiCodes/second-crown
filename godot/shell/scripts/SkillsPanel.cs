using Godot;

namespace SecondCrownShell;

/// <summary>
/// Skills previews training with a grid of living icons. Check sign-in reads the account independently of the cards.
/// </summary>
public partial class SkillsPanel : ShellPanel
{
    public const int Columns = 3;

    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Skills";
    public override string Subtitle => "Preview the skills planned for training.";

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
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshSkills(),
            tooltip: "Verify this account with the server");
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
        var name = ShellTheme.Text(skill.Name, "Heading");
        name.Name = "SkillName" + skill.Kind;
        text.AddChild(name);
        var blurb = ShellTheme.Text(skill.Blurb, "Dim", wrap: true);
        text.AddChild(blurb);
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
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Sign-in confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Last sign-in check · —";
        var last = Shell.LastSkillsRead;
        _readStatus.ThemeTypeVariation = Shell.SkillsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SkillsRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
