using Godot;

namespace SecondCrownShell;

/// <summary>
/// Guild, top to bottom:
///   · Account check — the confirmed account and time, a Check sign-in button, and the Guild presence indicator.
///   · Roster preview — one card per role with a living <see cref="RosterIcon"/> and an inset role description.
///   · Planned guild features.
/// Check sign-in sends read-only <c>GET /me</c> with the login token. A confirmed same-account reply updates
/// <see cref="GuildView"/>, including the presence line read from that same reply (the server's optional <c>guild</c>
/// key; until it sends one the line says "Guild data not available yet"). Pending or failed reads preserve the account
/// check and the presence line. The role previews stay fixed.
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

    private Button _refresh;
    private Label _confirmed, _presence, _readStatus;
    private PanelContainer _presenceInset;
    private ColorRect _presenceDot;

    public override string Title => "Guild";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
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

        // ---- roster cards
        var (members, membersBody) = Card("Roster preview");
        members.Name = "GuildMembers";
        members.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        page.AddChild(members);
        var availability = ShellTheme.Text("Member lists are unavailable in the shell.", "Dim", wrap: true);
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
    }
}
