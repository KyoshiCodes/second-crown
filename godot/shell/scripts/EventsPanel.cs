using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Events shows placeholder notice cards (each with a living <see cref="EventOmen"/>). Refresh confirms the account
/// through read-only <c>GET /me</c> (see <see cref="EventsView"/>); the notices wait for an events route.
/// </summary>
public partial class EventsPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One placeholder notice: an id, its title, a short status line and the omen drawn on the card.</summary>
    public readonly record struct NoticeSlot(string Id, string Title, string Status, OmenKind Omen);

    /// <summary>Placeholder notices. Fixed text: none of it comes from or goes to the server.</summary>
    public static readonly NoticeSlot[] Notices =
    {
        new("storm", "Storm", "Dark clouds gather over the hills.", OmenKind.Storm),
        new("festival", "Festival", "The hold lights its harvest fires.", OmenKind.Festival),
        new("raid", "Raid", "War banners seen on the border.", OmenKind.Raid),
    };

    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Events";

    protected override void Build()
    {
        var (status, statusBody) = Card("Account check");
        status.Name = "EventsStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "EventsConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh", () => _ = Shell.RefreshEvents(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "EventsRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "EventsReadStatus";
        statusBody.AddChild(_readStatus);

        var (board, boardBody) = Card("Notice board preview");
        board.Name = "EventsBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(board);
        boardBody.AddChild(ShellTheme.Text("Live events are unavailable in the shell.", "Dim", wrap: true));
        var grid = new GridContainer { Name = "EventsGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var n in Notices) grid.AddChild(NoticeCard(n, account, () => Shell.App.Mode));
    }

    /// <summary>One placeholder notice card with a living omen, title and status line.</summary>
    public static Control NoticeCard(NoticeSlot n, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Notice_" + n.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        line.AddChild(new EventOmen(n.Omen, (account ?? "") + ":" + n.Id) { Name = "EventOmen_" + n.Id, Mode = mode });
        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(col);
        var title = ShellTheme.Text(n.Title, "TechTitle", wrap: true);
        title.Name = "NoticeTitle_" + n.Id;
        var text = ShellTheme.Text(n.Status, wrap: true);
        text.Name = "NoticeStatus_" + n.Id;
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
        var v = Shell.Events;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Signed in as {v.AccountName} · checked at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Sign-in not checked yet";
        var last = Shell.LastEventsRead;
        _readStatus.ThemeTypeVariation = Shell.EventsRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.EventsRefreshing ? "Checking sign-in with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
