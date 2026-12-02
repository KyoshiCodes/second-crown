using System;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Map shows placeholder overworld region cards (each with a living <see cref="RegionIcon"/>). Refresh confirms the
/// account through read-only <c>GET /me</c> (see <see cref="MapView"/>); the regions wait for a map route.
/// </summary>
public partial class MapPanel : ShellPanel
{
    public const int Columns = 3;

    /// <summary>One placeholder region: an id, its title, a short status line and the icon drawn on the card.</summary>
    public readonly record struct RegionSlot(string Id, string Title, string Status, RegionKind Icon);

    /// <summary>Placeholder regions. Fixed text: none of it comes from or goes to the server.</summary>
    public static readonly RegionSlot[] Regions =
    {
        new("hold", "Hold", "Your walled keep. Safe ground.", RegionKind.Hold),
        new("forest", "Forest", "Timber and game. Not yet scouted.", RegionKind.Forest),
        new("hills", "Hills", "Stone and ore. Not yet scouted.", RegionKind.Hills),
    };

    private Button _refresh;
    private Label _confirmed, _readStatus;

    public override string Title => "Map";

    protected override void Build()
    {
        var (status, statusBody) = Card("Account check");
        status.Name = "MapStatus";
        status.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(status);
        var foot = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "MapConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh", () => _ = Shell.RefreshMap(),
            tooltip: "Verify this account with the server");
        _refresh.Name = "MapRefresh";
        _refresh.CustomMinimumSize = new Vector2(138f, 36f);
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foot.AddChild(_refresh);
        statusBody.AddChild(foot);
        _readStatus = ShellTheme.Text("", "Bad", wrap: true);
        _readStatus.Name = "MapReadStatus";
        statusBody.AddChild(_readStatus);

        var (board, boardBody) = Card("Overworld preview");
        board.Name = "MapBoard";
        board.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        AddChild(board);
        boardBody.AddChild(ShellTheme.Text("Region travel and scouting are unavailable in the shell.", "Dim", wrap: true));
        var grid = new GridContainer { Name = "MapGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 10);
        grid.AddThemeConstantOverride("v_separation", 10);
        boardBody.AddChild(grid);
        // Identity comes from the login token's account (the session), never from a typed name.
        string account = Shell.App.Session.AccountId;
        foreach (var r in Regions) grid.AddChild(RegionCard(r, account, () => Shell.App.Mode));
    }

    /// <summary>One placeholder region card with a living icon, title and status line.</summary>
    public static Control RegionCard(RegionSlot r, string account, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Region_" + r.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        line.AddChild(new RegionIcon(r.Icon, (account ?? "") + ":" + r.Id) { Name = "RegionIcon_" + r.Id, Mode = mode });
        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        line.AddChild(col);
        var title = ShellTheme.Text(r.Title, "TechTitle", wrap: true);
        title.Name = "RegionTitle_" + r.Id;
        var text = ShellTheme.Text(r.Status, wrap: true);
        text.Name = "RegionStatus_" + r.Id;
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
        var v = Shell.Map;
        _refresh.Disabled = Shell.Busy;
        _confirmed.Text = v.HasView
            ? $"Signed in as {v.AccountName} · checked at {ShellTheme.Clock(v.ConfirmedAtMs)}"
            : "Sign-in not checked yet";
        var last = Shell.LastMapRead;
        _readStatus.ThemeTypeVariation = Shell.MapRefreshing ? "Dim" : "Bad";
        _readStatus.Text = Shell.MapRefreshing ? "Checking sign-in with the server…"
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed sign-in time." : "")
            : "";
        _readStatus.Visible = _readStatus.Text.Length > 0;
    }
}
