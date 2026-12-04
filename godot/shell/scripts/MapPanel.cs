using System;
using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Map: a Survey log card (last confirmed time, who is signed in and a green "Refresh map" button), then a realm atlas
/// of location cards. Each card shows a living <see cref="RegionIcon"/> (hold, forest, hills, mountain, coast or
/// marsh), a gold title with its location type chip, a short description, a location features inset and a status line.
///
/// The server has no map route yet, so Refresh map (here and in the bottom bar) is the read-only <c>GET /me</c> with
/// the login token (<see cref="AppShell.RefreshMap"/>, <see cref="MapView"/>). The log shows pending and failure
/// feedback separately from the confirmed account check. Titles, types, descriptions and features are fixed preview
/// text. The status line indicates whether the account was confirmed.
///
/// Below the log, the Board presence indicator (<c>BoardPresenceInset</c>) has its own <b>Check board</b> button: one
/// read-only <c>GET /board</c> with the login token (<see cref="AppShell.RefreshBoard"/>, <see cref="BoardView"/>). It
/// moves only after a dated server reply; a server with no board data shows "Board presence not available yet" and the
/// rest of the panel is untouched. Refresh map never calls /board. Under the presence line, the shared board presence
/// count (<c>BoardCount</c>, <see cref="BoardView.CountLine"/>) reads the same confirmed reply: "7 realms on the board",
/// "No realms on the board yet" when empty, or "Not available from the server yet" when board data is missing or
/// unreadable. It sends no request of its own.
///
/// Under the count, the shared hold presence line (<c>HoldPresence</c>, <see cref="AppShell.HoldPresenceLine"/>) has
/// its own <b>Who's here</b> button (<c>HoldCheck</c>): one read-only <c>GET /hold/presence</c> with the login token
/// (<see cref="AppShell.RefreshHoldPresence"/>, <see cref="HoldPresenceView"/>). It reads "Hold presence: You are alone" or
/// "Hold presence: 3 other players here" after a dated reply, and "Sign in to see who else is here" without a login token.
/// </summary>
public partial class MapPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One preview location card: an id, title, type chip, description, "found here" line and the icon drawn on it.</summary>
    public readonly record struct RegionSlot(string Id, string Title, string Type, string Blurb, string Finds, RegionKind Icon);

    /// <summary>Preview locations. Fixed display text, not rules: none of it comes from or goes to the server.</summary>
    public static readonly RegionSlot[] Regions =
    {
        new("hold", "The Hold", "Settlement", "Your keep within stone walls, where the realm is run.",
            "Stores, research, the bank", RegionKind.Hold),
        new("forest", "Greenwood", "Woodland", "Old trees crowd the valley floor. Hunters and woodcutters work its edge.",
            "Timber and game", RegionKind.Forest),
        new("hills", "Barrow Hills", "Highland", "Rocky slopes cut by old trails, with stone close to the surface.",
            "Stone and ore", RegionKind.Hills),
        new("mountain", "Greyspire", "Peak", "A snow-capped peak above the passes. Few roads climb this high.",
            "Iron, crystal and passes", RegionKind.Mountain),
        new("coast", "Saltmere Coast", "Shore", "Boats put out from a sandy spit into cold blue water.",
            "Fish, salt and trade", RegionKind.Coast),
        new("marsh", "Mirefen", "Wetland", "Still pools and reed beds where lights drift after dusk.",
            "Reeds, herbs and peat", RegionKind.Marsh),
    };

    /// <summary>The card status line before any confirmed read for this account.</summary>
    public const string StatusUnconfirmed = "Account unconfirmed";
    /// <summary>The card status line once the server has confirmed the account (locations themselves are not on the server).</summary>
    public const string StatusPreview = "Preview only";

    private readonly Dictionary<string, Label> _status = new();
    private Button _refresh;
    private Label _confirmed, _summary, _readStatus;
    private PanelContainer _readFeedback, _boardInset;
    private ColorRect _boardDot;
    private Label _board, _boardCount;
    private Button _boardCheck, _holdCheck;
    private Label _hold;
    private static readonly Color Waiting = new(0.55f, 0.55f, 0.58f);

    public override string Title => "Map";
    public override string Subtitle => "Locations around your hold.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "MapScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the survey log: last confirmed time, account, Refresh map and the read status
        var (status, statusBody) = Card("Survey log");
        status.Name = "MapStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(status);
        var check = ShellTheme.RowBox(10);
        var lines = ShellTheme.Column(2);
        lines.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        lines.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _confirmed = ShellTheme.Text("", "HudValue", wrap: true);
        _confirmed.Name = "MapConfirmed";
        lines.AddChild(_confirmed);
        _summary = ShellTheme.Text("", wrap: true);
        _summary.Name = "MapSummary";
        lines.AddChild(_summary);
        check.AddChild(lines);
        _refresh = ShellTheme.Btn("Refresh map", () => _ = Shell.RefreshMap(), "Primary",
            "Confirm this account with the server (read-only)");
        _refresh.Name = "MapRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        check.AddChild(_refresh);
        statusBody.AddChild(check);
        _readFeedback = new PanelContainer { Name = "MapReadFeedback", Visible = false };
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "MapReadStatus";
        _readFeedback.AddChild(_readStatus);
        statusBody.AddChild(_readFeedback);

        // ---- Board presence: moves only when a dated GET /board reply replaced BoardView.
        _boardInset = new PanelContainer { Name = "BoardPresenceInset", ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Pass };
        var boardCol = ShellTheme.Column(4);
        boardCol.MouseFilter = MouseFilterEnum.Pass;
        _boardInset.AddChild(boardCol);
        var boardRow = ShellTheme.RowBox(8);
        boardRow.MouseFilter = MouseFilterEnum.Pass;
        boardCol.AddChild(boardRow);
        _boardDot = ShellTheme.Swatch(Waiting, 8f);
        _boardDot.Name = "BoardPresenceDot";
        _boardDot.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        boardRow.AddChild(_boardDot);
        _board = ShellTheme.Text("", "Dim", wrap: true);
        _board.Name = "BoardPresence";
        _board.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _board.VerticalAlignment = VerticalAlignment.Center;
        _board.MouseFilter = MouseFilterEnum.Ignore;
        boardRow.AddChild(_board);
        _boardCheck = ShellTheme.Btn("Check board", () => _ = Shell.RefreshBoard(), null,
            "Read your place on the server's standings board (read-only GET /board)");
        _boardCheck.Name = "BoardCheck";
        _boardCheck.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        boardRow.AddChild(_boardCheck);
        // Shared board presence count: the same confirmed GET /board reply, no request of its own.
        _boardCount = ShellTheme.Text("", "Dim", wrap: true);
        _boardCount.Name = "BoardCount";
        _boardCount.MouseFilter = MouseFilterEnum.Ignore;
        boardCol.AddChild(_boardCount);
        // Shared hold presence: its own read-only GET /hold/presence; moves only after a dated server reply.
        var holdRow = ShellTheme.RowBox(8);
        holdRow.MouseFilter = MouseFilterEnum.Pass;
        boardCol.AddChild(holdRow);
        _hold = ShellTheme.Text("", "Dim", wrap: true);
        _hold.Name = "HoldPresence";
        _hold.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _hold.VerticalAlignment = VerticalAlignment.Center;
        _hold.MouseFilter = MouseFilterEnum.Ignore;
        holdRow.AddChild(_hold);
        _holdCheck = ShellTheme.Btn("Who's here", () => _ = Shell.RefreshHoldPresence(), null,
            "Count the other signed-in players looking at the shared hold now (read-only GET /hold/presence)");
        _holdCheck.Name = "HoldCheck";
        _holdCheck.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        holdRow.AddChild(_holdCheck);
        statusBody.AddChild(_boardInset);

        // ---- the atlas
        var (board, boardBody) = Card("Realm atlas");
        board.Name = "MapBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(board);
        boardBody.AddChild(ShellTheme.Text("Location previews. Travel and scouting are unavailable.", wrap: true));
        var grid = new GridContainer { Name = "MapGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var r in Regions)
        {
            var card = RegionCard(r, account, () => Shell.App.Mode);
            grid.AddChild(card);
            _status[r.Id] = (Label)card.FindChild("RegionStatus_" + r.Id, recursive: true, owned: false);
        }
    }

    /// <summary>One location card: a living icon, a gold title with its type chip, the description, a location features
    /// inset and the status line (which <see cref="OnViewChanged"/> fills from the confirmed check).</summary>
    public static Control RegionCard(RegionSlot r, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Region_" + r.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var col = ShellTheme.Column(7);
        col.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(col);
        var head = ShellTheme.RowBox(10);
        head.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(head);
        head.AddChild(new RegionIcon(r.Icon, (account ?? "") + ":" + r.Id) { Name = "RegionIcon_" + r.Id, Mode = mode });
        var names = ShellTheme.Column(2);
        names.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        names.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        names.MouseFilter = MouseFilterEnum.Ignore;
        head.AddChild(names);
        var title = ShellTheme.Text(r.Title, "TechTitle", wrap: true);
        title.Name = "RegionTitle_" + r.Id;
        names.AddChild(title);
        var chip = new PanelContainer { Name = "RegionTypeChip_" + r.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        var type = ShellTheme.Text(r.Type, "FieldLabel");
        type.Name = "RegionType_" + r.Id;
        chip.AddChild(type);
        names.AddChild(chip);

        var blurb = ShellTheme.Text(r.Blurb, wrap: true);
        blurb.Name = "RegionBlurb_" + r.Id;
        col.AddChild(blurb);
        col.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
        var findsInset = new PanelContainer { Name = "RegionFindsInset_" + r.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var findsCol = ShellTheme.Column(0);
        findsCol.MouseFilter = MouseFilterEnum.Ignore;
        var findsLabel = ShellTheme.Text("Location features", "FieldLabel");
        findsLabel.MouseFilter = MouseFilterEnum.Ignore;
        findsCol.AddChild(findsLabel);
        var finds = ShellTheme.Text(r.Finds, "HudValue", wrap: true);
        finds.Name = "RegionFinds_" + r.Id;
        findsCol.AddChild(finds);
        findsInset.AddChild(findsCol);
        col.AddChild(findsInset);
        var status = ShellTheme.Text(StatusUnconfirmed, "Dim", wrap: true);
        status.Name = "RegionStatus_" + r.Id;
        col.AddChild(status);
        foreach (var l in new Control[] { title, type, blurb, finds, status }) l.MouseFilter = MouseFilterEnum.Ignore;
        card.TooltipText = $"{r.Title} · {r.Type}\n{r.Blurb}\nLocation features · {r.Finds}";
        return card;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    /// <summary>Drawn from the confirmed check plus the shell's last Map read; never from a pending one.</summary>
    public override void OnViewChanged()
    {
        if (Shell == null || _refresh == null) return;
        var v = Shell.Map;
        _refresh.Disabled = Shell.Busy;
        _refresh.Text = Shell.MapRefreshing ? "Refreshing…" : "Refresh map";
        _confirmed.Text = v.HasView ? $"Account confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Account awaiting confirmation";
        _summary.Text = v.HasView
            ? $"Signed in as {v.AccountName}"
            : "Refresh map checks your sign-in.";
        foreach (var label in _status.Values)
            label.Text = v.HasView ? StatusPreview : StatusUnconfirmed;

        var last = Shell.LastMapRead;
        _readStatus.Text = Shell.MapRefreshing ? "Checking your account…"
            : last is { IsOk: false } ? (last.Outcome == ApiOutcome.Refused ? "Refresh refused. " : "Refresh unavailable. ") + last.Message +
                (v.HasView ? "\nShowing the last confirmed account and time." : "")
            : "";
        _readFeedback.ThemeTypeVariation = Shell.MapRefreshing ? "Chip" : "ErrorBox";
        _readStatus.ThemeTypeVariation = Shell.MapRefreshing ? "HudValue" : "Bad";
        _readFeedback.Visible = _readStatus.Text.Length > 0;

        var b = Shell.Board;
        _boardCheck.Disabled = Shell.Busy;
        _boardCheck.Text = Shell.BoardRefreshing ? "Checking…" : "Check board";
        _board.Text = "Board presence: " + b.PresenceLine;
        _board.ThemeTypeVariation = !b.HasView || !b.Known ? "Dim" : b.OnBoard ? "Good" : "";
        _boardCount.Text = "Board count: " + b.CountLine;
        _boardCount.ThemeTypeVariation = b.HasView && b.Known && b.Total > 0 ? "" : "Dim";
        _boardDot.Color = !b.HasView || !b.Known ? Waiting : b.OnBoard ? ShellTheme.Good : ShellTheme.DeepGold;
        var lastBoard = Shell.LastBoardRead;
        string tip = Shell.BoardRefreshing ? "Checking the board with the server…"
            : !b.HasView ? "Press Check board to read your place and the shared board count via read-only GET /board (login token)."
            : !b.Known ? $"Confirmed at {ShellTheme.Clock(b.ConfirmedAtMs)} via read-only GET /board. This server does not share board presence yet."
            : $"Confirmed at {ShellTheme.Clock(b.ConfirmedAtMs)} via read-only GET /board (login token). Board presence and count update together only after a confirmed reply.";
        if (!Shell.BoardRefreshing && lastBoard is { IsOk: false } && lastBoard.Outcome != ApiOutcome.Refused)
            tip += $"\nLast check unavailable: {lastBoard.Message}" + (b.HasView ? " Showing the last confirmed board presence." : "");

        var h = Shell.HoldPresence;
        bool signedIn = Shell.App.Session.HasToken;
        _hold.Text = Shell.HoldPresenceLine;
        _hold.ThemeTypeVariation = signedIn && h.HasView && h.Known ? (h.Others > 0 ? "Good" : "") : "Dim";
        _holdCheck.Visible = signedIn;
        _holdCheck.Disabled = Shell.Busy;
        _holdCheck.Text = Shell.HoldPresenceRefreshing ? "Checking…" : "Who's here";
        var lastHold = Shell.LastHoldPresenceRead;
        tip += "\n" + (!signedIn ? HoldPresenceView.SignedOut + "."
            : Shell.HoldPresenceRefreshing ? "Checking who else is in the hold…"
            : !h.HasView ? "Press Who's here to count other signed-in players looking at the shared hold (read-only GET /hold/presence)."
            : !h.Known ? $"Hold presence confirmed at {ShellTheme.Clock(h.ConfirmedAtMs)}. This server does not share hold presence yet."
            : $"Hold presence confirmed at {ShellTheme.Clock(h.ConfirmedAtMs)}: players who looked in the last {(h.WindowSeconds > 0 ? h.WindowSeconds : 60)} s.");
        if (!Shell.HoldPresenceRefreshing && lastHold is { IsOk: false } && lastHold.Outcome != ApiOutcome.Refused)
            tip += $"\nLast hold check unavailable: {lastHold.Message}" + (h.HasView ? " Showing the last confirmed hold presence." : "");
        _boardInset.TooltipText = tip;
    }
}
