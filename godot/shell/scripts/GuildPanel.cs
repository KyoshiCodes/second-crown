using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Guild shows placeholder roster cards (each with a living <see cref="GuildBanner"/>) and planned features. Check sign-in confirms the account through read-only
/// <c>GET /me</c> (see <see cref="GuildView"/>).
/// </summary>
public partial class GuildPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One placeholder roster card: an id, its title, a short line and the banner's cloth colour.</summary>
    public readonly record struct RosterSlot(string Id, string Title, string Line, Color Cloth);

    /// <summary>Placeholder roster cards. Fixed text: none of it comes from or goes to the server.</summary>
    public static readonly RosterSlot[] Roster =
    {
        new("roster", "Members", "Member names and activity are unavailable.", new Color(0.81f, 0.37f, 0.33f)),
        new("invite", "Invitations", "Invitations are unavailable in the shell.", new Color(0.38f, 0.50f, 0.80f)),
        new("ranks", "Member ranks", "Planned roles include Leader, Officer and Member.", new Color(0.32f, 0.56f, 0.40f)),
    };

    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Guild";
    public override string Subtitle => "Preview the roster and planned guild features.";

    protected override void Build()
    {
        var (status, statusBody) = Card("Account check");
        status.Name = "GuildStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "GuildConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Check sign-in", () => _ = Shell.RefreshGuild(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "GuildRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "GuildReadStatus";
        statusBody.AddChild(_readStatus);

        var (members, membersBody) = Card("Roster preview");
        members.Name = "GuildMembers";
        members.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(members);
        var roster = new GridContainer { Name = "GuildRoster", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        roster.AddThemeConstantOverride("h_separation", 10);
        roster.AddThemeConstantOverride("v_separation", 10);
        membersBody.AddChild(roster);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var r in Roster) roster.AddChild(RosterCard(r, account, () => Shell.App.Mode));

        var (planned, plannedBody) = Card("Planned");
        planned.Name = "GuildPlanned";
        planned.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(planned);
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

    /// <summary>One placeholder roster card with a living banner, title and description.</summary>
    public static Control RosterCard(RosterSlot r, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Roster_" + r.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        line.AddChild(new GuildBanner(r.Cloth, (account ?? "") + ":" + r.Id) { Name = "GuildBanner_" + r.Id, Mode = mode });
        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(col);
        var title = ShellTheme.Text(r.Title, "TechTitle", wrap: true);
        title.Name = "RosterTitle_" + r.Id;
        var text = ShellTheme.Text(r.Line, wrap: true);
        text.Name = "RosterLine_" + r.Id;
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
        var v = Shell.Guild;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Signed in as {v.AccountName} · checked at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Sign-in not checked yet";
        var last = Shell.LastGuildRead;
        _readStatus.ThemeTypeVariation = Shell.GuildRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.GuildRefreshing ? "Checking sign-in…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
