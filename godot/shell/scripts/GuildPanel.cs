using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Guild, top to bottom:
///   · Account check — the confirmed account and time, and a Refresh roster button.
///   · Roster — one card per role (Leader, Officer, Member, Recruit): a living <see cref="RosterIcon"/>, the role title,
///     a short role line and a dark status inset.
///   · Planned guild features.
/// Refresh roster (panel or footer) sends one read-only <c>GET /me</c> with the login token (see <see cref="GuildView"/>).
/// Only a confirmed same-account reply changes the account line and the cards' status insets; pending reads, refusals
/// and outages keep the last confirmed text. The server has no roster route yet, so no names are listed.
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

    public const string StatusUnchecked = "Not checked yet";

    /// <summary>A roster card's status line for the last confirmed read. Depends only on the confirmed view, so it
    /// changes only when the server confirms a refresh.</summary>
    public static string RosterStatus(GuildView v) =>
        v.HasView ? $"No names listed yet · checked {ShellTheme.Clock(v.ConfirmedAtMs)}" : StatusUnchecked;

    private Button _refresh;
    private Label _confirmed, _readStatus;
    private readonly List<Label> _statuses = new();

    public override string Title => "Guild";
    public override string Subtitle => "Your guild roster and planned guild features.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- account check: confirmed account and Refresh roster
        var (status, statusBody) = Card("Account check");
        status.Name = "GuildStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "GuildConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh roster", () => _ = Shell.RefreshGuild(), "Primary",
            "Confirm this account and the roster with the server");
        _refresh.Name = "GuildRefresh";
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "GuildReadStatus";
        statusBody.AddChild(_readStatus);

        // ---- roster cards
        var (members, membersBody) = Card("Roster");
        members.Name = "GuildMembers";
        members.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(members);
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
        foreach (var (name, note) in new[]
        {
            ("Treasury", "Donations paid from your server stores"),
            ("Halls", "War Hall, Sanctum, Hospice, Bastion"),
        })
        {
            var row = new PanelContainer { ThemeTypeVariation = "Row" };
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

    /// <summary>One roster card: a living role icon, the role title, its role line and a status inset.</summary>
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
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(text);

        var chip = new PanelContainer { Name = "RosterDetails_" + r.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        col.AddChild(chip);
        var status = ShellTheme.Text(StatusUnchecked, "HudValue", wrap: true);
        status.Name = "RosterStatus_" + r.Id;
        chip.AddChild(status);
        _statuses.Add(status);
        foreach (var l in new Control[] { title, text, status }) l.MouseFilter = MouseFilterEnum.Ignore;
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
        string line = RosterStatus(v);
        foreach (var s in _statuses) s.Text = line;
        var last = Shell.LastGuildRead;
        _readStatus.ThemeTypeVariation = Shell.GuildRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.GuildRefreshing ? "Refreshing the roster with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed roster check." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
