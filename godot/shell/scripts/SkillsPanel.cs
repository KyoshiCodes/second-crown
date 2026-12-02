using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Skills previews training with a grid of cards: a living icon, the name, a blurb, a progress line and a simple XP bar.
/// The bars are an empty preview until the server supplies skill data. "Check sign-in" keeps its own confirmation
/// in <see cref="SkillsView"/>, based on a same-account <c>GET /me</c> reply.
/// </summary>
public partial class SkillsPanel : ShellPanel
{
    public const int Columns = 3;

    private sealed class SkillUi
    {
        public Label Progress, Xp;
        public ProgressBar Bar;
    }

    private readonly Dictionary<SkillsView.Kind, SkillUi> _cards = new();
    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Skills";
    public override string Subtitle => "Preview the training skills. Skill XP is unavailable in the shell.";

    protected override void Build()
    {
        var grid = new GridContainer { Name = "SkillGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        AddChild(grid);
        foreach (var skill in SkillsView.All) grid.AddChild(SkillCard(skill));

        var (card, body) = Card("Account check");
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
        var text = ShellTheme.Column(4);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        var name = ShellTheme.Text(skill.Name, "Heading");
        name.Name = "SkillName" + skill.Kind;
        text.AddChild(name);
        var blurb = ShellTheme.Text(skill.Blurb, "Dim", wrap: true);
        text.AddChild(blurb);
        var progress = ShellTheme.Text("", wrap: true);
        progress.Name = "SkillProgress" + skill.Kind;
        text.AddChild(progress);

        var xpRow = ShellTheme.RowBox(8);
        var bar = new ProgressBar
        {
            Name = "SkillXp" + skill.Kind,
            ThemeTypeVariation = "XpBar",
            MinValue = 0, MaxValue = 1, Step = 0,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0f, 12f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = $"{skill.Name} XP is unavailable in this preview.",
        };
        xpRow.AddChild(bar);
        var xp = ShellTheme.Text("", "HudValue");
        xp.Name = "SkillXpText" + skill.Kind;
        xp.CustomMinimumSize = new Vector2(48f, 0f);
        xp.HorizontalAlignment = HorizontalAlignment.Right;
        xpRow.AddChild(xp);
        text.AddChild(xpRow);
        row.AddChild(text);

        _cards[skill.Kind] = new SkillUi { Progress = progress, Xp = xp, Bar = bar };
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
            : "Sign-in not checked yet";
        foreach (var (kind, ui) in _cards)
        {
            ui.Progress.Text = SkillsView.ProgressLine;
            ui.Xp.Text = SkillsView.XpCaption;
            ui.Bar.Value = SkillsView.XpFraction(kind);
        }
        var last = Shell.LastSkillsRead;
        _readStatus.ThemeTypeVariation = Shell.SkillsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SkillsRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
