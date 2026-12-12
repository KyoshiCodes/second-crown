using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Guild, top to bottom:
///   · Account check — the confirmed account and time, a Check sign-in button, and the Guild presence indicator.
///   · Guild roster — a Load roster button and one row per member of your guild from read-only <c>GET /guild</c>.
///   · Roster preview — one card per role with a living <see cref="RosterIcon"/> and an inset role description.
///   · Planned guild features.
/// Check sign-in sends read-only <c>GET /me</c> with the login token. A confirmed same-account reply updates
/// <see cref="GuildView"/>, including the presence line read from that same reply (the server's optional <c>guild</c>
/// key; until it sends one the line says "Guild data not available yet"). Pending or failed reads preserve the account
/// check and the presence line. Load roster sends read-only <c>GET /guild</c> with the login token; only a confirmed
/// server reply replaces <see cref="RosterView"/> and the member rows, and a pending or failed read keeps the last
/// list. Not in a guild, or a server without the route, shows a plain fallback line. The role previews stay fixed.
/// While the roster has no member rows, a calm empty-state inset (<c>GuildRosterEmptyState</c>) sits under that line:
/// a dimmed living recruit icon, a short title (<see cref="EmptyTitle"/>) and a hint (<see cref="EmptyHint"/>). The
/// inset has no actions and sends nothing; if it cannot be created, the card shows its plain line alone, as before.
/// The Planned card opens with its own calm inset (<c>GuildPlannedEmptyState</c>): a dimmed living officer icon, a short
/// title (<see cref="PlannedEmptyTitle"/>) and a hint (<see cref="PlannedEmptyHint"/>) above the Treasury and Halls rows.
/// It has no actions and sends nothing; if it cannot be created or drawn, the card shows its plain rows alone, as before.
/// </summary>
public partial class GuildPanel : ShellPanel
{
    public const int Columns = 2;
    public const float IconEdge = RosterIcon.Side;

    /// <summary>One roster card: an id, its role, title and short role line. Fixed text: none of it comes from the server.</summary>
    public readonly record struct RosterSlot(string Id, RosterRole Role, string Title, string Line);

    public static readonly RosterSlot[] Roster =
    {
        new("leader", RosterRole.Leader, "Leader", "Sets the guild's course and calls the raids."),
        new("officer", RosterRole.Officer, "Officer", "Keeps the treasury and welcomes recruits."),
        new("member", RosterRole.Member, "Member", "Builds the halls and rides on raids."),
        new("recruit", RosterRole.Recruit, "Recruit", "New arrivals serving their trial."),
    };

    /// <summary>The planned guild features: name and a short note. Fixed text, not rules.</summary>
    public static readonly (string Name, string Note)[] PlannedFeatures =
    {
        ("Treasury", "Donations paid from your server stores"),
        ("Halls", "War Hall, Sanctum, Hospice, Bastion"),
    };

    /// <summary>Empty-state wording for the Planned inset. Wording only: the server has no treasury or hall route.</summary>
    public const string PlannedEmptyTitle = "No guild halls yet";
    public const string PlannedEmptyHint = "The treasury and guild halls will appear here once the server shares them.";

    public const string RolePreviewNote = "Role previews. Your guild's real members are listed under Guild roster.";

    private Button _refresh;
    private Label _confirmed, _presence, _readStatus;
    private PanelContainer _presenceInset;
    private ColorRect _presenceDot;
    private Button _loadRoster;
    private Label _rosterLine, _rosterStatus;
    private VBoxContainer _rosterList;
    private long _rosterShownAtMs = -1;
    // Polished, optional empty state. Null when it could not be created; the plain roster line stands alone.
    private Control _emptyBox;
    private Label _emptyTitle, _emptyHint;
    // Polished, optional Planned inset. Null when it could not be created; the plain planned rows stand alone.
    private Control _plannedEmptyBox;
    private Label _plannedEmptyTitle, _plannedEmptyHint;

    /// <summary>Empty-state titles for the roster inset. Wording only.</summary>
    public const string EmptyTitleUnread = "No roster read yet";
    public const string EmptyTitleUnavailable = "Roster unavailable";
    public const string EmptyTitleNoGuild = "No guild yet";
    public const string EmptyTitleNoMembers = "No members listed";

    /// <summary>Empty-state hints for the roster inset. Wording only.</summary>
    public const string EmptyHintUnread = "Your guildmates are listed here after Load roster.";
    public const string EmptyHintUnavailable = "This server does not share a guild roster yet.";
    public const string EmptyHintNoGuild = "Once you join or found a guild, your guildmates are listed here.";
    public const string EmptyHintNoMembers = "The server listed no members for your guild.";

    /// <summary>The empty-state title for the current confirmed roster.</summary>
    public static string EmptyTitle(RosterView r) =>
        r == null || !r.HasView ? EmptyTitleUnread : !r.Known ? EmptyTitleUnavailable : !r.InGuild ? EmptyTitleNoGuild : EmptyTitleNoMembers;

    /// <summary>The empty-state hint for the current confirmed roster.</summary>
    public static string EmptyHint(RosterView r) =>
        r == null || !r.HasView ? EmptyHintUnread : !r.Known ? EmptyHintUnavailable : !r.InGuild ? EmptyHintNoGuild : EmptyHintNoMembers;

    public override string Title => "Guild";

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "GuildScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- account check: confirmed account and Check sign-in
        var (status, statusBody) = Card("Account check");
        status.Name = "GuildStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", wrap: true);
        _confirmed.Name = "GuildConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshGuild(), "Primary",
            "Verify this account with the server");
        _refresh.Name = "GuildRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        // Guild presence: moves only when a confirmed GET /me reply replaced GuildView.
        _presenceInset = new PanelContainer
        {
            Name = "GuildPresenceInset",
            ThemeTypeVariation = "Chip",
            MouseFilter = MouseFilterEnum.Pass,
        };
        var presenceRow = ShellTheme.RowBox(8);
        presenceRow.MouseFilter = MouseFilterEnum.Ignore;
        _presenceInset.AddChild(presenceRow);
        _presenceDot = ShellTheme.Swatch(new Color(0.55f, 0.55f, 0.58f), 8f);
        _presenceDot.Name = "GuildPresenceDot";
        presenceRow.AddChild(_presenceDot);
        _presence = ShellTheme.Text("", "Dim", wrap: true);
        _presence.Name = "GuildPresence";
        _presence.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _presence.VerticalAlignment = VerticalAlignment.Center;
        _presence.MouseFilter = MouseFilterEnum.Ignore;
        presenceRow.AddChild(_presence);
        statusBody.AddChild(_presenceInset);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "GuildReadStatus";
        statusBody.AddChild(_readStatus);

        // ---- guild roster: the live member list from read-only GET /guild
        var (list, listBody) = Card("Guild roster");
        list.Name = "GuildRosterCard";
        list.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(list);
        var listFoot = ShellTheme.RowBox(10);
        _rosterLine = ShellTheme.Text("", "Dim", wrap: true);
        _rosterLine.Name = "GuildRosterLine";
        _rosterLine.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _rosterLine.VerticalAlignment = VerticalAlignment.Center;
        listFoot.AddChild(_rosterLine);
        _loadRoster = ShellTheme.Btn("Load roster", () => _ = Shell.RefreshRoster(), null,
            "Read your guild's members from the server (read-only GET /guild, login token)");
        _loadRoster.Name = "GuildRosterLoad";
        _loadRoster.CustomMinimumSize = new Vector2(150f, 36f);
        _loadRoster.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        listFoot.AddChild(_loadRoster);
        listBody.AddChild(listFoot);
        _rosterList = ShellTheme.Column(6);
        _rosterList.Name = "GuildRosterList";
        _rosterList.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        listBody.AddChild(_rosterList);
        BuildEmptyState(listBody);
        _rosterStatus = ShellTheme.Text("", "Bad", wrap: true);
        _rosterStatus.Name = "GuildRosterStatus";
        listBody.AddChild(_rosterStatus);

        // ---- roster cards
        var (members, membersBody) = Card("Roster preview");
        members.Name = "GuildMembers";
        members.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(members);
        var availability = ShellTheme.Text(RolePreviewNote, "Dim", wrap: true);
        availability.Name = "GuildRosterAvailability";
        membersBody.AddChild(availability);
        var roster = new GridContainer { Name = "GuildRoster", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        roster.AddThemeConstantOverride("h_separation", 12);
        roster.AddThemeConstantOverride("v_separation", 12);
        membersBody.AddChild(roster);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var r in Roster) roster.AddChild(RosterCard(r, account));

        // ---- planned features
        var (planned, plannedBody) = Card("Planned");
        planned.Name = "GuildPlanned";
        planned.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(planned);
        BuildPlannedEmptyState(plannedBody);
        foreach (var (name, note) in PlannedFeatures)
        {
            var row = new PanelContainer { Name = "GuildPlanned_" + name, ThemeTypeVariation = "Row" };
            var line = ShellTheme.RowBox(10);
            var n = ShellTheme.Text(name, "Subheading");
            n.CustomMinimumSize = new Vector2(150f, 0f);
            line.AddChild(n);
            var d = ShellTheme.Text(note, "Dim");
            d.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(d);
            line.AddChild(ShellTheme.Text("Soon", "Caption"));
            row.AddChild(line);
            plannedBody.AddChild(row);
        }
    }

    /// <summary>The calm empty-state inset: a dimmed recruit icon beside a title and a hint. Optional.</summary>
    private void BuildEmptyState(VBoxContainer listBody)
    {
        PanelContainer box = null;
        try
        {
            box = new PanelContainer { Name = "GuildRosterEmptyState", ThemeTypeVariation = "Chip", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            var row = ShellTheme.RowBox(12);
            row.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(row);
            var icon = new RosterIcon(RosterRole.Recruit, "empty") { Name = "GuildRosterEmptyIcon", Mode = () => Shell.App.Mode };
            icon.Modulate = new Color(1f, 1f, 1f, 0.55f);
            icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            icon.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(icon);
            var col = ShellTheme.Column(2);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            col.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(col);
            var title = ShellTheme.Text(EmptyTitleUnread, "FieldLabel", wrap: true);
            title.Name = "GuildRosterEmptyTitle";
            title.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(title);
            var hint = ShellTheme.Text(EmptyHintUnread, "Dim", wrap: true);
            hint.Name = "GuildRosterEmptyHint";
            hint.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(hint);
            listBody.AddChild(box);
            _emptyBox = box;
            _emptyTitle = title;
            _emptyHint = hint;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not show the Guild roster empty state ({ex.Message}).");
            if (box != null && IsInstanceValid(box)) box.QueueFree();
            _emptyBox = null;
            _emptyTitle = _emptyHint = null;
        }
    }

    /// <summary>The calm Planned inset: a dimmed officer icon beside a title and a hint. Optional.</summary>
    private void BuildPlannedEmptyState(VBoxContainer plannedBody)
    {
        PanelContainer box = null;
        try
        {
            box = new PanelContainer { Name = "GuildPlannedEmptyState", ThemeTypeVariation = "Chip", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            var row = ShellTheme.RowBox(12);
            row.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(row);
            var icon = new RosterIcon(RosterRole.Officer, "planned") { Name = "GuildPlannedEmptyIcon", Mode = () => Shell.App.Mode };
            icon.Modulate = new Color(1f, 1f, 1f, 0.55f);
            icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            icon.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(icon);
            var col = ShellTheme.Column(2);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            col.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(col);
            var title = ShellTheme.Text(PlannedEmptyTitle, "FieldLabel", wrap: true);
            title.Name = "GuildPlannedEmptyTitle";
            title.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(title);
            var hint = ShellTheme.Text(PlannedEmptyHint, "Dim", wrap: true);
            hint.Name = "GuildPlannedEmptyHint";
            hint.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(hint);
            plannedBody.AddChild(box);
            _plannedEmptyBox = box;
            _plannedEmptyTitle = title;
            _plannedEmptyHint = hint;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not show the Guild planned empty state ({ex.Message}).");
            if (box != null && IsInstanceValid(box)) box.QueueFree();
            _plannedEmptyBox = null;
            _plannedEmptyTitle = _plannedEmptyHint = null;
        }
    }

    /// <summary>Shows the Planned inset when it is whole, else hides it so the plain rows stand alone. Never throws.</summary>
    private void FillPlannedEmptyState()
    {
        if (_plannedEmptyBox == null || !IsInstanceValid(_plannedEmptyBox)) return;
        try
        {
            _plannedEmptyBox.Visible = _plannedEmptyTitle != null && IsInstanceValid(_plannedEmptyTitle) &&
                _plannedEmptyHint != null && IsInstanceValid(_plannedEmptyHint);
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not update the Guild planned empty state ({ex.Message}).");
            if (IsInstanceValid(_plannedEmptyBox)) _plannedEmptyBox.Visible = false;
        }
    }

    /// <summary>Self-check hook: drop the Planned inset so the plain rows must stand alone. Returns the old inset.</summary>
    internal Control SetPlannedEmptyStateForCheck(Control box)
    {
        var old = _plannedEmptyBox;
        if (box == null && old != null && IsInstanceValid(old)) old.Visible = false;
        _plannedEmptyBox = box;
        return old;
    }

    /// <summary>Fills the empty-state inset. Never throws: a missing or broken inset leaves the plain line alone.</summary>
    private void FillEmptyState(RosterView r)
    {
        if (_emptyBox == null || !IsInstanceValid(_emptyBox)) return;
        if (r == null || _emptyTitle == null || !IsInstanceValid(_emptyTitle) || _emptyHint == null || !IsInstanceValid(_emptyHint))
        {
            _emptyBox.Visible = false;
            return;
        }
        try
        {
            _emptyTitle.Text = EmptyTitle(r);
            _emptyHint.Text = EmptyHint(r);
            _emptyBox.Visible = r.Members.Count == 0;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not update the Guild roster empty state ({ex.Message}).");
            if (IsInstanceValid(_emptyBox)) _emptyBox.Visible = false;
        }
    }

    /// <summary>Self-check hook: drop the empty-state inset so the plain line must stand alone. Returns the old inset.</summary>
    internal Control SetEmptyStateForCheck(Control box)
    {
        var old = _emptyBox;
        if (box == null && old != null && IsInstanceValid(old)) old.Visible = false;
        _emptyBox = box;
        return old;
    }

    /// <summary>One roster card with a living role icon, title and inset description.</summary>
    private Control RosterCard(RosterSlot r, string account)
    {
        var card = new PanelContainer
        {
            Name = "Roster_" + r.Id,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"{r.Title} · {r.Line}",
        };
        var row = ShellTheme.RowBox(12);
        row.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(row);
        var icon = new RosterIcon(r.Role, (account ?? "") + ":" + r.Id) { Name = "RosterIcon_" + r.Id, Mode = () => Shell.App.Mode };
        icon.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        row.AddChild(icon);

        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);
        var title = ShellTheme.Text(r.Title, "TechTitle");
        title.Name = "RosterTitle_" + r.Id;
        col.AddChild(title);
        var text = ShellTheme.Text(r.Line, "Dim", wrap: true);
        text.Name = "RosterLine_" + r.Id;
        var chip = new PanelContainer { Name = "RosterDetails_" + r.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        chip.AddChild(text);
        col.AddChild(chip);
        title.MouseFilter = text.MouseFilter = MouseFilterEnum.Ignore;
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
        var v = Shell.Guild;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Signed in as {v.AccountName} · checked at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Sign-in not checked yet";
        _presence.Text = "Guild presence: " + v.PresenceLine;
        _presence.ThemeTypeVariation = !v.HasView || !v.PresenceKnown ? "Dim" : v.InGuild ? "Good" : "";
        _presenceDot.Color = !v.HasView || !v.PresenceKnown ? new Color(0.55f, 0.55f, 0.58f)
            : v.InGuild ? ShellTheme.Good : ShellTheme.DeepGold;
        string presenceTip = !v.HasView
            ? "Press Check sign-in to check your account and guild presence via read-only GET /me (login token)."
            : !v.PresenceKnown
                ? $"Confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)} via read-only GET /me (login token). This server's /me reply has no guild data (older server, or guild data not loaded)."
                : $"Confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)} via read-only GET /me (login token). Updates only after the server confirms a reply.";
        _presenceInset.TooltipText = presenceTip;
        _presence.TooltipText = presenceTip;
        var last = Shell.LastGuildRead;
        _readStatus.ThemeTypeVariation = Shell.GuildRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.GuildRefreshing ? "Checking sign-in with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
        ShowRoster();
    }

    /// <summary>The Guild roster card: the summary line always follows <see cref="RosterView"/>; the member rows are
    /// rebuilt only when a newer confirmed reply replaced it.</summary>
    private void ShowRoster()
    {
        var r = Shell.Roster;
        _loadRoster.Disabled = Shell.Busy;
        _loadRoster.Text = Shell.RosterRefreshing ? "Loading…" : "Load roster";
        _rosterLine.Text = !r.HasView ? "Roster not loaded yet. Press Load roster to read your guild's members."
            : !r.Known ? RosterView.NotAvailable + "."
            : !r.InGuild ? "You are not in a guild yet. Join or found a guild, then press Load roster to see your guildmates here."
            : $"{r.Line} · confirmed at {ShellTheme.Clock(r.ConfirmedAtMs)}";
        _rosterLine.ThemeTypeVariation = r.HasView && r.InGuild ? "" : "Dim";
        _rosterLine.TooltipText = r.HasView
            ? $"Confirmed at {ShellTheme.Clock(r.ConfirmedAtMs)} via read-only GET /guild (login token). Updates only after the server confirms a reply."
            : "Load roster reads your guild's members via read-only GET /guild (login token). It changes nothing on the server.";
        var last = Shell.LastRosterRead;
        _rosterStatus.ThemeTypeVariation = Shell.RosterRefreshing ? "Dim" : "Bad";
        _rosterStatus.Text = Shell.RosterRefreshing ? "Loading the guild roster from the server…"
            : last is { IsOk: false } && !(r.HasView && r.ConfirmedAtMs == last.ServerDateMs && !r.Known)
                ? last.Message + (r.HasView ? " Showing the last confirmed roster." : "")
            : "";
        _rosterStatus.Visible = _rosterStatus.Text.Length > 0;
        FillEmptyState(r);
        FillPlannedEmptyState();
        if (_rosterShownAtMs == r.ConfirmedAtMs) return;
        _rosterShownAtMs = r.ConfirmedAtMs;
        foreach (var child in _rosterList.GetChildren()) { _rosterList.RemoveChild(child); child.QueueFree(); }
        for (int i = 0; i < r.Members.Count; i++) _rosterList.AddChild(MemberRow(r.Members[i], i));
        _rosterList.Visible = r.Members.Count > 0;
    }

    /// <summary>One member row: online dot (when the server sent one), name (marked "you"), rank and status.</summary>
    private static Control MemberRow(RosterView.Member m, int index)
    {
        var row = new PanelContainer
        {
            Name = "RosterMember_" + index,
            ThemeTypeVariation = "Row",
            MouseFilter = MouseFilterEnum.Pass,
            TooltipText = $"{m.Name} · {m.RankTitle}" + (m.Online is bool on ? (on ? " · online now" : " · not seen in the last 5 minutes") : ""),
        };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(line);
        if (m.Online is bool online)
        {
            var dot = ShellTheme.Swatch(online ? ShellTheme.Good : new Color(0.55f, 0.55f, 0.58f), 8f);
            dot.Name = "RosterMemberDot_" + index;
            dot.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            line.AddChild(dot);
        }
        var name = ShellTheme.Text(m.IsYou ? m.Name + " (you)" : m.Name, "Subheading", wrap: true);
        name.Name = "RosterMemberName_" + index;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        line.AddChild(name);
        var rank = ShellTheme.Text(m.RankTitle, "Dim");
        rank.Name = "RosterMemberRank_" + index;
        line.AddChild(rank);
        if (m.Online is bool seen)
        {
            var status = ShellTheme.Text(seen ? "Online" : "Away", seen ? "Good" : "Dim");
            status.Name = "RosterMemberStatus_" + index;
            status.CustomMinimumSize = new Vector2(56f, 0f);
            status.HorizontalAlignment = HorizontalAlignment.Right;
            line.AddChild(status);
        }
        foreach (var c in line.GetChildren()) if (c is Control ctl) ctl.MouseFilter = MouseFilterEnum.Ignore;
        return row;
    }
}
