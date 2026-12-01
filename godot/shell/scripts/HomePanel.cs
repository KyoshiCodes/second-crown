using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Home: the last stores the server confirmed for this account (an OSRS-style resource list), when it confirmed
/// them, research at a glance, and the account. "Refresh" (here and in the bottom bar) runs POST /api/research/fetch,
/// a read-only call whose reply carries the server's store copy. Nothing here is computed locally.
/// </summary>
public partial class HomePanel : ShellPanel
{
    private readonly Dictionary<string, Label> _values = new();
    private Label _confirmed, _storesNote, _research, _account;
    private Button _refresh;

    public override string Title => "Home";
    public override string Subtitle => "Your hold as the server last confirmed it.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var cols = ShellTheme.RowBox(12);
        cols.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(cols);

        var (storesCard, stores) = Card("Last confirmed stores");
        storesCard.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        storesCard.SizeFlagsStretchRatio = 1.2f;
        storesCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        cols.AddChild(storesCard);
        _confirmed = ShellTheme.Text("Not confirmed yet", "Dim");
        _confirmed.Name = "StoresConfirmed";
        stores.AddChild(_confirmed);
        foreach (var name in ServerView.StoreNames)
        {
            var row = new PanelContainer { ThemeTypeVariation = "Row" };
            var line = ShellTheme.RowBox(10);
            line.AddChild(ShellTheme.Swatch(ShellTheme.StoreColor(name), 14f));
            var label = ShellTheme.Text(name, "Subheading");
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(label);
            var value = ShellTheme.Text("—", "Value");
            value.Name = "Home" + name;
            value.HorizontalAlignment = HorizontalAlignment.Right;
            _values[name] = value;
            line.AddChild(value);
            row.AddChild(line);
            stores.AddChild(row);
        }
        _storesNote = ShellTheme.Text("", "Dim", wrap: true);
        stores.AddChild(_storesNote);
        _refresh = ShellTheme.Btn("Refresh stores", () => _ = Shell.Refresh(), "Primary", "Fetch the latest confirmed balances");
        _refresh.Name = "HomeRefresh";
        _refresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _refresh.CustomMinimumSize = new Vector2(140f, 36f);
        stores.AddChild(_refresh);

        var side = ShellTheme.Column(12);
        side.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cols.AddChild(side);
        var (researchCard, research) = Card("Research");
        side.AddChild(researchCard);
        _research = ShellTheme.Text("", null, wrap: true);
        research.AddChild(_research);
        research.AddChild(ShellTheme.Btn("Open Research", () => Shell.Open("research")));

        var (accountCard, account) = Card("Account");
        side.AddChild(accountCard);
        _account = ShellTheme.Text("", "Dim", wrap: true);
        account.AddChild(_account);
    }

    public override void OnShown()
    {
        Shell.SetPrimary(null, null);
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.View;
        _refresh.Disabled = Shell.Busy;
        foreach (var name in ServerView.StoreNames)
            _values[name].Text = v.Stores == null ? "—" : v.Have(name).ToString("N0");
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
