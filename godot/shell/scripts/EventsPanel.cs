using System;
using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Events: an Event log card (last confirmed time, who is signed in and a green "Refresh events" button), then an event
/// board of event cards. Each card shows a living <see cref="EventOmen"/> (storm, festival, raid, comet,
/// harvest or blood moon), a gold title with its event type chip, a short description, an example timing inset and a
/// status line.
///
/// The server has no events route yet, so Refresh events (here and in the bottom bar) is the read-only <c>GET /me</c>
/// with the login token (<see cref="AppShell.RefreshEvents"/>, <see cref="EventsView"/>). The log says it is waiting
/// and nothing on the panel changes until the shell applies a confirmed reply for this account; a refused or failed
/// read keeps the last confirmed check and says why. Titles, types, descriptions and times are fixed preview text:
/// none of it comes from or goes to the server, and the status line never claims an event is scheduled.
/// </summary>
public partial class EventsPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One preview event card: an id, title, type chip, description, time line and the omen drawn on it.</summary>
    public readonly record struct NoticeSlot(string Id, string Title, string Type, string Blurb, string When, OmenKind Omen);

    /// <summary>Preview event cards. Fixed display text, not rules: none of it comes from or goes to the server.</summary>
    public static readonly NoticeSlot[] Notices =
    {
        new("storm", "Gathering Storm", "Weather", "Dark clouds roll in over the hold. Fields and roads may suffer.",
            "Sudden, lasts a few hours", OmenKind.Storm),
        new("festival", "Harvest Festival", "Festival", "Fires are lit in the square and the hold celebrates together.",
            "Once each season", OmenKind.Festival),
        new("raid", "Border Raid", "Threat", "Raiders have been seen near the walls. The garrison stands ready.",
            "Without warning", OmenKind.Raid),
        new("comet", "Red Comet", "Omen", "A burning star crosses the night sky. The seers argue over what it means.",
            "Rare, lasts a few nights", OmenKind.Comet),
        new("harvest", "Golden Harvest", "Season", "The fields ripen early and the granaries fill fast.",
            "Late summer", OmenKind.Harvest),
        new("blood_moon", "Blood Moon", "Omen", "The moon turns crimson and the beasts beyond the walls grow bold.",
            "One night", OmenKind.BloodMoon),
    };

    /// <summary>The card status line before any confirmed read for this account.</summary>
    public const string StatusUnconfirmed = "Account unconfirmed";
    /// <summary>The card status line once the server has confirmed the account (events themselves are not on the server).</summary>
    public const string StatusPreview = "Preview only";

    private readonly Dictionary<string, Label> _status = new();
    private Button _refresh;
    private Label _confirmed, _summary, _readStatus;
    private PanelContainer _readFeedback;

    public override string Title => "Events";
    public override string Subtitle => "Preview events and omens for your hold.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "EventsScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the event log: last confirmed time, account, Refresh events and the read status
        var (status, statusBody) = Card("Event log");
        status.Name = "EventsStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(status);
        var check = ShellTheme.RowBox(10);
        var lines = ShellTheme.Column(2);
        lines.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        lines.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _confirmed = ShellTheme.Text("", "HudValue", wrap: true);
        _confirmed.Name = "EventsConfirmed";
        lines.AddChild(_confirmed);
        _summary = ShellTheme.Text("", wrap: true);
        _summary.Name = "EventsSummary";
        lines.AddChild(_summary);
        check.AddChild(lines);
        _refresh = ShellTheme.Btn("Refresh events", () => _ = Shell.RefreshEvents(), "Primary",
            "Confirm this account with the server (read-only)");
        _refresh.Name = "EventsRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        check.AddChild(_refresh);
        statusBody.AddChild(check);
        _readFeedback = new PanelContainer { Name = "EventsReadFeedback", Visible = false };
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "EventsReadStatus";
        _readFeedback.AddChild(_readStatus);
        statusBody.AddChild(_readFeedback);

        // ---- the board
        var (board, boardBody) = Card("Event board");
        board.Name = "EventsBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(board);
        boardBody.AddChild(ShellTheme.Text("Live events are unavailable.", wrap: true));
        var grid = new GridContainer { Name = "EventsGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var n in Notices)
        {
            var card = NoticeCard(n, account, () => Shell.App.Mode);
            grid.AddChild(card);
            _status[n.Id] = (Label)card.FindChild("NoticeStatus_" + n.Id, recursive: true, owned: false);
        }
    }

    /// <summary>One event card: a living omen, a gold title with its type chip, the description, an example timing inset
    /// and the status line (which <see cref="OnViewChanged"/> fills from the confirmed check).</summary>
    public static Control NoticeCard(NoticeSlot n, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Notice_" + n.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var col = ShellTheme.Column(7);
        col.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(col);
        var head = ShellTheme.RowBox(10);
        head.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(head);
        head.AddChild(new EventOmen(n.Omen, (account ?? "") + ":" + n.Id) { Name = "EventOmen_" + n.Id, Mode = mode });
        var names = ShellTheme.Column(2);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        names.MouseFilter = MouseFilterEnum.Ignore;
        head.AddChild(names);
        var title = ShellTheme.Text(n.Title, "TechTitle", wrap: true);
        title.Name = "NoticeTitle_" + n.Id;
        names.AddChild(title);
        var chip = new PanelContainer { Name = "NoticeTypeChip_" + n.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        var type = ShellTheme.Text(n.Type, "FieldLabel");
        type.Name = "NoticeType_" + n.Id;
        chip.AddChild(type);
        names.AddChild(chip);

        var blurb = ShellTheme.Text(n.Blurb, wrap: true);
        blurb.Name = "NoticeBlurb_" + n.Id;
        col.AddChild(blurb);
        col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        var whenInset = new PanelContainer { Name = "NoticeWhenInset_" + n.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var timing = ShellTheme.Column(0);
        timing.MouseFilter = MouseFilterEnum.Ignore;
        var timingLabel = ShellTheme.Text("EXAMPLE TIMING", "Caption");
        timingLabel.MouseFilter = MouseFilterEnum.Ignore;
        timing.AddChild(timingLabel);
        var when = ShellTheme.Text(n.When, "HudValue", wrap: true);
        when.Name = "NoticeWhen_" + n.Id;
        timing.AddChild(when);
        whenInset.AddChild(timing);
        col.AddChild(whenInset);
        var status = ShellTheme.Text(StatusUnconfirmed, "Dim", wrap: true);
        status.Name = "NoticeStatus_" + n.Id;
        col.AddChild(status);
        foreach (var l in new Control[] { title, type, blurb, when, status }) l.MouseFilter = MouseFilterEnum.Ignore;
        card.TooltipText = $"{n.Title} · {n.Type}\n{n.Blurb}\nExample timing · {n.When}";
        return card;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    /// <summary>Drawn from the confirmed check plus the shell's last Events read; never from a pending one.</summary>
    public override void OnViewChanged()
    {
        if (Shell == null || _refresh == null) return;
        var v = Shell.Events;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.EventsRefreshing ? "Refreshing…" : "Refresh events";
        _confirmed.Text = v.HasView ? $"Last confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Awaiting server confirmation";
        _summary.Text = v.HasView
            ? $"Signed in as {v.AccountName}"
            : "Refresh to confirm which account is signed in.";
        foreach (var label in _status.Values)
            label.Text = v.HasView ? StatusPreview : StatusUnconfirmed;

        var last = Shell.LastEventsRead;
        _readStatus.Text = Shell.EventsRefreshing ? "Checking your account…"
            : last is { IsOk: false } ? (last.Outcome == ApiOutcome.Refused ? "Refresh refused. " : "Refresh unavailable. ") + last.Message +
                (v.HasView ? "\nShowing the last confirmed account and time." : "")
            : "";
        _readFeedback.ThemeTypeVariation = Shell.EventsRefreshing ? "Chip" : "ErrorBox";
        _readStatus.ThemeTypeVariation = Shell.EventsRefreshing ? "HudValue" : "Bad";
        _readFeedback.Visible = _readStatus.Text.Length > 0;
    }
}
