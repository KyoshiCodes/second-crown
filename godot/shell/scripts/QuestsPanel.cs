using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Quests shows placeholder quest cards (each with a living <see cref="QuestScroll"/>). Refresh quests confirms the
/// account through read-only <c>GET /me</c> (see <see cref="QuestsView"/>); the cards wait for a quest route.
/// </summary>
public partial class QuestsPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One placeholder quest card: an id, its title, a short status line and the scroll's seal colour.</summary>
    public readonly record struct QuestSlot(string Id, string Title, string Status, Color Seal);

    /// <summary>Placeholder quest cards. Fixed text: none of it comes from or goes to the server.</summary>
    public static readonly QuestSlot[] Quests =
    {
        new("tutorial", "Tutorial", "First steps in the hold. Progress is not tracked yet.", new Color(0.81f, 0.37f, 0.33f)),
        new("daily", "Daily", "Daily tasks will reset each day. None are offered yet.", new Color(0.38f, 0.50f, 0.80f)),
        new("story", "Story", "The realm's chapters are planned. Chapter I is locked.", new Color(0.32f, 0.56f, 0.40f)),
    };

    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Quests";
    public override string Subtitle => "Preview the quest board. Quest progress arrives with a server quest route.";

    protected override void Build()
    {
        var (status, statusBody) = Card("Account check");
        status.Name = "QuestsStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "QuestsConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh quests", () => _ = Shell.RefreshQuests(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "QuestsRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "QuestsReadStatus";
        statusBody.AddChild(_readStatus);

        var (board, boardBody) = Card("Quest board preview");
        board.Name = "QuestsBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(board);
        var grid = new GridContainer { Name = "QuestsGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var q in Quests) grid.AddChild(QuestCard(q, account, () => Shell.App.Mode));
        boardBody.AddChild(ShellTheme.Text("Placeholder cards: the server has no quest route yet.", "Dim", wrap: true));
    }

    /// <summary>One placeholder quest card with a living scroll, title and status line.</summary>
    public static Control QuestCard(QuestSlot q, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Quest_" + q.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        line.AddChild(new QuestScroll(q.Seal, (account ?? "") + ":" + q.Id) { Name = "QuestScroll_" + q.Id, Mode = mode });
        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(col);
        var title = ShellTheme.Text(q.Title, "TechTitle", wrap: true);
        title.Name = "QuestTitle_" + q.Id;
        var text = ShellTheme.Text(q.Status, wrap: true);
        text.Name = "QuestStatus_" + q.Id;
        foreach (var l in new[] { title, text })
        {
            l.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            l.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(l);
        }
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
        var v = Shell.Quests;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Signed in as {v.AccountName} · checked at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Quests not checked yet";
        var last = Shell.LastQuestsRead;
        _readStatus.ThemeTypeVariation = Shell.QuestsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.QuestsRefreshing ? "Checking with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed check." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
