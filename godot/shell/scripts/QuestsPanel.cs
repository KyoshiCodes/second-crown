using System;
using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Quests: a Quest log card (last confirmed time, who is signed in and a green "Refresh quests" button), then a quest
/// board of Melvor-style quest cards. Each card shows a living <see cref="QuestIcon"/> (scroll, banner, chest, sword,
/// map or crown), a gold title with its quest type chip, a short description, a dark goal inset and a status line.
///
/// The server has no quest route yet, so Refresh quests (here and in the bottom bar) is the read-only <c>GET /me</c>
/// with the login token (<see cref="AppShell.RefreshQuests"/>, <see cref="QuestsView"/>). The log says it is waiting
/// and nothing on the panel changes until the shell applies a confirmed reply for this account; a refused or failed
/// read keeps the last confirmed check and says why. Titles, types, descriptions and goals are fixed preview text:
/// none of it comes from or goes to the server, and the status line never claims progress the server does not track.
/// </summary>
public partial class QuestsPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One preview quest card: an id, title, type chip, description, goal, icon motif and tint.</summary>
    public readonly record struct QuestSlot(string Id, string Title, string Type, string Blurb, string Goal, QuestKind Kind, Color Tint);

    /// <summary>Preview quest cards. Fixed display text, not rules: none of it comes from or goes to the server.</summary>
    public static readonly QuestSlot[] Quests =
    {
        new("first_steps", "First Steps", "Tutorial", "Learn the hold: gather stores and start your first research.",
            "Goal · 3 steps", QuestKind.Scroll, new Color(0.81f, 0.37f, 0.33f)),
        new("daily_muster", "Daily Muster", "Daily", "Raise the banner and drill the garrison before dusk.",
            "Goal · resets each day", QuestKind.Banner, new Color(0.38f, 0.50f, 0.80f)),
        new("supply_cache", "Supply Cache", "Reward", "Fill the hold's coffers to open the quartermaster's chest.",
            "Goal · fill the coffers", QuestKind.Chest, new Color(0.86f, 0.62f, 0.22f)),
        new("wolf_bounty", "Wolf Bounty", "Bounty", "Clear the wolves that stalk the forest road.",
            "Goal · 5 wolves", QuestKind.Sword, new Color(0.78f, 0.30f, 0.28f)),
        new("old_roads", "The Old Roads", "Journey", "Chart the roads beyond the walls for the realm's scouts.",
            "Goal · 3 regions", QuestKind.Map, new Color(0.80f, 0.26f, 0.24f)),
        new("second_crown", "The Second Crown", "Story", "Chapters from the realm's story, told one crown at a time.",
            "Goal · chapter one", QuestKind.Crown, new Color(0.32f, 0.56f, 0.40f)),
    };

    /// <summary>The card status line before any confirmed read for this account.</summary>
    public const string StatusUnconfirmed = "Awaiting the first confirmed read";
    /// <summary>The card status line once the server has confirmed the account (progress itself is not on the server).</summary>
    public const string StatusPreview = "Preview · progress not tracked by the server yet";

    private readonly Dictionary<string, Label> _status = new();
    private Button _refresh;
    private Label _confirmed, _summary, _readStatus;
    private PanelContainer _readFeedback;

    public override string Title => "Quests";
    public override string Subtitle => "Preview quests for your hold. Refresh confirms your account with the server.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "QuestsScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the quest log: last confirmed time, account, Refresh quests and the read status
        var (status, statusBody) = Card("Quest log");
        status.Name = "QuestsStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(status);
        var check = ShellTheme.RowBox(10);
        var lines = ShellTheme.Column(2);
        lines.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        lines.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _confirmed = ShellTheme.Text("", "HudValue", wrap: true);
        _confirmed.Name = "QuestsConfirmed";
        lines.AddChild(_confirmed);
        _summary = ShellTheme.Text("", wrap: true);
        _summary.Name = "QuestsSummary";
        lines.AddChild(_summary);
        check.AddChild(lines);
        _refresh = ShellTheme.Btn("Refresh quests", () => _ = Shell.RefreshQuests(), "Primary",
            "Confirm this account with the server (read-only)");
        _refresh.Name = "QuestsRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        check.AddChild(_refresh);
        statusBody.AddChild(check);
        _readFeedback = new PanelContainer { Name = "QuestsReadFeedback", Visible = false };
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "QuestsReadStatus";
        _readFeedback.AddChild(_readStatus);
        statusBody.AddChild(_readFeedback);

        // ---- the board
        var (board, boardBody) = Card("Quest board");
        board.Name = "QuestsBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(board);
        boardBody.AddChild(ShellTheme.Text("Quest progress is not on the server yet; these cards are a preview.", "Dim", wrap: true));
        var grid = new GridContainer { Name = "QuestsGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var q in Quests)
        {
            var card = QuestCard(q, account, () => Shell.App.Mode);
            grid.AddChild(card);
            _status[q.Id] = (Label)card.FindChild("QuestStatus_" + q.Id, recursive: true, owned: false);
        }
    }

    /// <summary>One quest card: a living icon, a gold title with its type chip, the description, a dark goal inset and
    /// the status line (which <see cref="OnViewChanged"/> fills from the confirmed check).</summary>
    public static Control QuestCard(QuestSlot q, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Quest_" + q.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        var icon = new QuestIcon(q.Kind, q.Tint, (account ?? "") + ":" + q.Id) { Name = "QuestIcon_" + q.Id, Mode = mode };
        icon.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        line.AddChild(icon);

        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        line.AddChild(col);
        var head = ShellTheme.RowBox(6);
        head.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(head);
        var title = ShellTheme.Text(q.Title, "TechTitle", wrap: true);
        title.Name = "QuestTitle_" + q.Id;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(title);
        var chip = new PanelContainer { Name = "QuestTypeChip_" + q.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var type = ShellTheme.Text(q.Type, "FieldLabel");
        type.Name = "QuestType_" + q.Id;
        chip.AddChild(type);
        head.AddChild(chip);

        var blurb = ShellTheme.Text(q.Blurb, "Dim", wrap: true);
        blurb.Name = "QuestBlurb_" + q.Id;
        col.AddChild(blurb);
        var goalInset = new PanelContainer { Name = "QuestGoalInset_" + q.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var goal = ShellTheme.Text(q.Goal, "HudValue", wrap: true);
        goal.Name = "QuestGoal_" + q.Id;
        goalInset.AddChild(goal);
        col.AddChild(goalInset);
        var status = ShellTheme.Text(StatusUnconfirmed, "Dim", wrap: true);
        status.Name = "QuestStatus_" + q.Id;
        col.AddChild(status);
        foreach (var l in new Control[] { title, type, blurb, goal, status })
        {
            l.SizeFlagsHorizontal = l == type ? SizeFlags.ShrinkCenter : SizeFlags.ExpandFill;
            l.MouseFilter = MouseFilterEnum.Ignore;
        }
        card.TooltipText = $"{q.Title} · {q.Type}\n{q.Blurb}\n{q.Goal} · preview only";
        return card;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    /// <summary>Drawn from the confirmed check plus the shell's last Quests read; never from a pending one.</summary>
    public override void OnViewChanged()
    {
        if (Shell == null || _refresh == null) return;
        var v = Shell.Quests;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.QuestsRefreshing ? "Refreshing…" : "Refresh quests";
        _confirmed.Text = v.HasView ? $"Last confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Awaiting server confirmation";
        _summary.Text = v.HasView
            ? $"Signed in as {v.AccountName} · {Quests.Length} quests in preview"
            : "Cards show their status after a confirmed read.";
        foreach (var label in _status.Values)
        {
            label.Text = v.HasView ? StatusPreview : StatusUnconfirmed;
            label.ThemeTypeVariation = v.HasView ? "Warn" : "Dim";
        }

        var last = Shell.LastQuestsRead;
        _readStatus.Text = Shell.QuestsRefreshing ? "Refreshing quests…"
            : last is { IsOk: false } ? (last.Outcome == ApiOutcome.Refused ? "Refresh refused. " : "Refresh unavailable. ") + last.Message +
                (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readFeedback.ThemeTypeVariation = Shell.QuestsRefreshing ? "Chip" : "ErrorBox";
        _readStatus.ThemeTypeVariation = Shell.QuestsRefreshing ? "HudValue" : "Bad";
        _readFeedback.Visible = _readStatus.Text.Length > 0;
    }
}
