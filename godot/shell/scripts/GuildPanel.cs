using Godot;

namespace SecondCrownShell;

/// <summary>
/// Guild shows a status line, the member list and the planned guild features. Refresh confirms the account through
/// read-only <c>GET /me</c> (see <see cref="GuildView"/>). The member list shows an empty state until the server
/// offers a read-only roster; the shell never guesses members.
/// </summary>
public partial class GuildPanel : ShellPanel
{
    private Button _refresh;
    private Label _confirmed, _readStatus, _memberCount;

    public override string Title => "Guild";
    public override string Subtitle => "Your guild hall. The roster, treasury and halls will appear here.";

    protected override void Build()
    {
        var (status, statusBody) = Card(null);
        status.Name = "GuildStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "GuildConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh", () => _ = Shell.RefreshGuild(),
            tooltip: "Confirm this account with the server");
        _refresh.Name = "GuildRefresh";
        _refresh.CustomMinimumSize = new Vector2(110f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "GuildReadStatus";
        statusBody.AddChild(_readStatus);

        var (members, membersBody) = Card(null);
        members.Name = "GuildMembers";
        members.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(members);
        var head = ShellTheme.RowBox(10);
        var title = ShellTheme.Text("Members", "Subheading");
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(title);
        _memberCount = ShellTheme.Text("—", "Caption");
        _memberCount.Name = "GuildMemberCount";
        head.AddChild(_memberCount);
        membersBody.AddChild(head);
        var empty = new PanelContainer { Name = "GuildEmpty", ThemeTypeVariation = "Row" };
        var emptyText = ShellTheme.Text("No members to show yet. The server has no read-only guild roster, " +
            "so this list stays empty instead of guessing.", "Dim", wrap: true);
        emptyText.Name = "GuildEmptyText";
        empty.AddChild(emptyText);
        membersBody.AddChild(empty);

        var (planned, plannedBody) = Card("Planned");
        planned.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(planned);
        foreach (var (name, note) in new[]
        {
            ("Ranks", "Leader, officers and members, with last seen"),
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

    public override void OnShown()
    {
        base.OnShown();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Guild;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Signed in as {(v.AccountName.Length > 0 ? v.AccountName : "this account")} · confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Last guild check · —";
        _memberCount.Text = v.HasView ? "0 shown" : "—";
        var last = Shell.LastGuildRead;
        _readStatus.ThemeTypeVariation = Shell.GuildRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.GuildRefreshing ? "Asking the server to confirm…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed guild check." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
