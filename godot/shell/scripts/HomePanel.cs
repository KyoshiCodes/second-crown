using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Home: the last stores the server confirmed for this account as four Melvor-style resource cards (Food, Wood,
/// Stone, Gold), each with a living <see cref="ResourceIcon"/>, the confirmed amount and a short status line, plus
/// research at a glance and the account. "Refresh stores" (here and in the bottom bar) runs POST /api/research/fetch
/// with the login token as the Bearer identity: a read-only call whose reply carries the server's store copy. The
/// cards are drawn only from the confirmed <see cref="ServerView"/>, so a pending, refused or failed read leaves them
/// as they were. Nothing here is computed locally except the change between two confirmed reads.
/// </summary>
public partial class HomePanel : ShellPanel
{
    public const int Columns = 2;

    private readonly Dictionary<string, Label> _values = new();
    private readonly Dictionary<string, Label> _status = new();
    private readonly StoreTrend _trend = new();
    private Label _confirmed, _storesNote, _research, _account;
    private Button _refresh;

    public override string Title => "Home";
    public override string Subtitle => "Your hold as the server last confirmed it.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        // ---- the stores: a header line, the card grid, then the note and Refresh
        var head = ShellTheme.RowBox(10);
        var heading = ShellTheme.Text("Last confirmed stores", "Subheading");
        heading.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        head.AddChild(heading);
        _confirmed = ShellTheme.Text("Not confirmed yet", "Dim");
        _confirmed.Name = "StoresConfirmed";
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(_confirmed);
        page.AddChild(head);

        var grid = new GridContainer { Name = "ResourceGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        foreach (var name in ServerView.StoreNames) grid.AddChild(ResourceCard(name));

        var foot = ShellTheme.RowBox(12);
        _refresh = ShellTheme.Btn("Refresh stores", () => _ = Shell.Refresh(), "Primary", "Ask the server for the latest confirmed balances");
        _refresh.Name = "HomeRefresh";
        _refresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _refresh.CustomMinimumSize = new Vector2(140f, 36f);
        foot.AddChild(_refresh);
        _storesNote = ShellTheme.Text("", "Dim", wrap: true);
        _storesNote.Name = "StoresNote";
        _storesNote.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _storesNote.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_storesNote);
        page.AddChild(foot);

        // ---- research and account side by side under the cards
        var cols = ShellTheme.RowBox(12);
        cols.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        page.AddChild(cols);
        var (researchCard, research) = Card("Research");
        researchCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cols.AddChild(researchCard);
        _research = ShellTheme.Text("", null, wrap: true);
        research.AddChild(_research);
        var open = ShellTheme.Btn("Open Research", () => Shell.Open("research"));
        open.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        research.AddChild(open);

        var (accountCard, account) = Card("Account");
        accountCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cols.AddChild(accountCard);
        _account = ShellTheme.Text("", "Dim", wrap: true);
        account.AddChild(_account);
    }

    private Control ResourceCard(string store)
    {
        var box = new PanelContainer
        {
            Name = "ResourceCard_" + store,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = $"{store} as the server last confirmed it",
        };
        var row = ShellTheme.RowBox(12);
        row.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(row);
        row.AddChild(new ResourceIcon(store) { Name = "ResourceIcon_" + store, Mode = () => Shell.App.Mode });

        var col = ShellTheme.Column(0);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);

        var top = ShellTheme.RowBox(8);
        top.MouseFilter = MouseFilterEnum.Ignore;
        var name = ShellTheme.Text(store, "TechTitle");
        name.Name = "ResourceName_" + store;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        top.AddChild(name);
        var value = ShellTheme.Text("—", "Value");
        value.Name = "Home" + store;
        value.HorizontalAlignment = HorizontalAlignment.Right;
        _values[store] = value;
        top.AddChild(value);
        col.AddChild(top);

        var status = ShellTheme.Text("Not confirmed yet", "Dim");
        status.Name = "Home" + store + "Status";
        status.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _status[store] = status;
        col.AddChild(status);

        foreach (var l in new Control[] { name, value, status }) l.MouseFilter = MouseFilterEnum.Ignore;
        return box;
    }

    public override void OnShown()
    {
        Shell.SetPrimary(null, null);
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.View;
        _trend.Observe(v);
        _refresh.Disabled = Shell.Busy;
        foreach (var name in ServerView.StoreNames)
        {
            _values[name].Text = v.Stores == null ? "—" : v.Have(name).ToString("N0");
            _status[name].Text = _trend.Line(v, name, Shell.Busy);
        }
        _confirmed.Text = !v.HasView ? (Shell.Busy ? "Asking the server…" : "Not confirmed yet. Press Refresh.")
            : $"Server confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}";
        _storesNote.Text = !v.HasView ? "" : v.Stores == null
            ? "The server has no stores for this account yet. They appear once the Godot test bench or the web game reports them."
            : "Research costs are paid from these balances.";

        if (!v.HasView) _research.Text = "—";
        else
        {
            string active = v.ActiveId == null ? "Nothing researching."
                : v.RemainingMs > 0 ? $"Researching {ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} · {ShellTheme.Duration(v.RemainingMs)} left"
                : $"{ResearchTree.Find(v.ActiveId)?.Name ?? v.ActiveId} is ready to claim.";
            _research.Text = $"{v.Completed.Count} of {ResearchTree.Techs.Count} techs complete.\n{active}";
        }
        var s = Shell.App.Session;
        _account.Text = $"{s.Name}\n{(s.Kind.Length > 0 ? s.Kind : "account")} · {s.AccountId}\nServer: {Shell.App.Api.BaseUrl}";
    }

    private double _tick;

    public override void _Process(double delta)
    {
        if (!Visible || Shell?.View.ActiveId == null) return;
        _tick += delta;
        if (_tick < 0.5) return;
        _tick = 0;
        OnViewChanged();
    }
}

/// <summary>
/// The status line under each Home resource card. It compares the two most recent confirmed store copies (the server
/// sends no production rate), so the line only moves when a new confirmed view is applied.
/// </summary>
public sealed class StoreTrend
{
    private long _seenAt, _prevAt;
    private Dictionary<string, long> _seen, _prev;

    /// <summary>Records a newly confirmed view; repeated calls with the same confirmed view change nothing.</summary>
    public void Observe(ServerView v)
    {
        if (!v.HasView || v.ConfirmedAtMs == _seenAt) return;
        _prev = _seen;
        _prevAt = _seenAt;
        _seen = v.Stores == null ? null : new Dictionary<string, long>(v.Stores);
        _seenAt = v.ConfirmedAtMs;
    }

    public string Line(ServerView v, string store, bool busy)
    {
        if (!v.HasView) return busy ? "Asking the server…" : "Not confirmed yet";
        if (v.Stores == null) return "No server stores yet";
        if (_prev == null || _prevAt == 0) return "First confirmed read";
        long delta = v.Have(store) - (_prev.TryGetValue(store, out var before) ? before : 0);
        return delta == 0 ? "No change since last read"
            : delta > 0 ? $"+{delta:N0} since last read"
            : $"−{-delta:N0} since last read";
    }
}
