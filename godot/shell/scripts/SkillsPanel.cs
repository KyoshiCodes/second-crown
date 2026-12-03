using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Skills, top to bottom:
///   · Account check — "Last confirmed sign-in" and a Refresh button.
///   · Skill cards (Farming, Woodcutting, Mining, Fishing, Combat, Research) in a grid — a living <see cref="SkillIcon"/>,
///     the skill title, a short description, "Level —" with an empty XP bar and "— XP", and a dark inset whose status line
///     names the last confirmed check.
/// Refresh (here or in the footer) sends one read-only <c>GET /me</c> with the login token through <see cref="SkillsView"/>.
/// Only a confirmed same-account reply changes the confirmed time and the inset lines; pending and failed reads keep the
/// last confirmation. The server keeps no skill XP yet, so level and XP stay "—".
/// </summary>
public partial class SkillsPanel : ShellPanel
{
    public const int Columns = 3;
    public const float IconEdge = SkillIcon.Side;

    private sealed class SkillUi
    {
        public Label Level, Status, Xp;
        public ProgressBar Bar;
    }

    private readonly Dictionary<SkillsView.Kind, SkillUi> _cards = new();
    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Skills";
    public override string Subtitle => "Train the hold's skills. Skill XP is not kept on the server yet.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- account check: last confirmed time and Refresh
        var (card, body) = Card("Account check");
        card.Name = "SkillsStatus";
        card.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(card);
        var foot = ShellTheme.RowBox(10);
        var checkRow = ShellTheme.RowBox(8);
        checkRow.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        checkRow.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        checkRow.AddChild(ShellTheme.Text("Last confirmed sign-in", "Dim"));
        _confirmed = ShellTheme.Text("Not checked yet");
        _confirmed.Name = "SkillsConfirmed";
        checkRow.AddChild(_confirmed);
        foot.AddChild(checkRow);
        _refresh = ShellTheme.Btn("Refresh", () => _ = Shell.RefreshSkills(), "Primary",
            "Confirm this account with the server (read-only)");
        _refresh.Name = "SkillsRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        body.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "SkillsReadStatus";
        body.AddChild(_readStatus);

        // ---- skill cards
        page.AddChild(ShellTheme.Text("Skills", "Subheading"));
        var grid = new GridContainer { Name = "SkillGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        foreach (var skill in SkillsView.All) grid.AddChild(SkillCard(skill));
    }

    private Control SkillCard(SkillsView.Skill skill)
    {
        var card = new PanelContainer
        {
            Name = "Skill" + skill.Kind,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"{skill.Name} · {skill.Blurb}",
        };
        var row = ShellTheme.RowBox(12);
        row.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(row);
        var icon = new SkillIcon(skill.Kind) { Name = "SkillIcon" + skill.Kind, Mode = () => Shell.App.Mode };
        icon.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        row.AddChild(icon);

        var text = ShellTheme.Column(4);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        text.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(text);

        var name = ShellTheme.Text(skill.Name, "TechTitle");
        name.Name = "SkillName" + skill.Kind;
        text.AddChild(name);
        var description = ShellTheme.Text(skill.Description, "Dim", wrap: true);
        description.Name = "SkillDescription" + skill.Kind;
        text.AddChild(description);

        // Level, XP bar and XP figure on one line.
        var xpRow = ShellTheme.RowBox(8);
        var level = ShellTheme.Text(SkillsView.LevelLine, "HudValue");
        level.Name = "SkillLevel" + skill.Kind;
        level.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        xpRow.AddChild(level);
        var bar = new ProgressBar
        {
            Name = "SkillXp" + skill.Kind,
            ThemeTypeVariation = "XpBar",
            MinValue = 0, MaxValue = 1, Step = 0,
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0f, 12f),
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter,
            TooltipText = $"{skill.Name} XP is not kept on the server yet.",
        };
        xpRow.AddChild(bar);
        var xp = ShellTheme.Text(SkillsView.XpCaption, "HudValue");
        xp.Name = "SkillXpText" + skill.Kind;
        xp.CustomMinimumSize = new Vector2(48f, 0f);
        xp.HorizontalAlignment = HorizontalAlignment.Right;
        xp.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        xpRow.AddChild(xp);
        text.AddChild(xpRow);

        // The status inset: the only line that follows the confirmed check.
        var chip = new PanelContainer { Name = "SkillDetails" + skill.Kind, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var status = ShellTheme.Text(SkillsView.Unconfirmed, "Dim", wrap: true);
        status.Name = "SkillProgress" + skill.Kind;
        status.MouseFilter = MouseFilterEnum.Ignore;
        chip.AddChild(status);
        text.AddChild(chip);
        foreach (var l in new Control[] { name, description, level, xp }) l.MouseFilter = MouseFilterEnum.Ignore;

        _cards[skill.Kind] = new SkillUi { Level = level, Status = status, Xp = xp, Bar = bar };
        return card;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Skills;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView ? ShellTheme.Clock(v.ConfirmedAtMs) : "Not checked yet";
        string line = SkillsView.StatusLine(v);
        foreach (var (kind, ui) in _cards)
        {
            ui.Level.Text = SkillsView.LevelLine;
            ui.Xp.Text = SkillsView.XpCaption;
            ui.Bar.Value = SkillsView.XpFraction(kind);
            ui.Status.Text = line;
        }
        var last = Shell.LastSkillsRead;
        _readStatus.ThemeTypeVariation = Shell.SkillsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.SkillsRefreshing ? "Checking sign-in with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
