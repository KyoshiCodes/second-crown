using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace SecondCrownShell;

/// <summary>The two halves of one Inventory read: the store copy (POST /api/research/fetch) and the practice vault
/// (GET /auction). <see cref="Vault"/> is null when the stores half sent the player back to sign-in.</summary>
public sealed record InventoryRead(ApiResult Stores, ApiResult Vault);

/// <summary>
/// Inventory: a Melvor-style grid of item cards. Each card has a living <see cref="ResourceIcon"/>, the item name with a
/// Store or Vault badge, a short description of what the item is for, the confirmed amount and a status line. When a
/// fresh confirmed snapshot changes an item, its icon rim glows (green for a gain, amber for spending). Food, Wood, Stone and Gold come from the confirmed store copy (<see cref="ServerView"/>);
/// Banners and Relics come from the confirmed practice vault (<see cref="LedgerView.Vault"/>). "Refresh inventory"
/// (here and in the bottom bar) runs <see cref="AppShell.RefreshInventory"/>: both reads use the login token as the
/// Bearer identity, and each card draws from its own confirmed source.
/// </summary>
public partial class InventoryPanel : ShellPanel
{
    public const int Columns = 3;
    /// <summary>Inventory's icon well: a little larger than before so the item reads at a glance, still smaller than Home's.</summary>
    public const float IconEdge = 60f;

    /// <summary>Item cards in display order, with where each one's amount comes from.</summary>
    public static readonly (string Item, bool FromVault)[] Items =
    {
        ("Food", false), ("Wood", false), ("Stone", false), ("Gold", false), ("Banners", true), ("Relics", true),
    };

    /// <summary>The short description under each item's name.</summary>
    public static readonly IReadOnlyDictionary<string, string> Descriptions = new Dictionary<string, string>
    {
        ["Food"] = "Provisions for your hold and army.",
        ["Wood"] = "Timber for halls, carts and bows.",
        ["Stone"] = "Blocks for walls, towers and roads.",
        ["Gold"] = "Coin for research, trade and wages.",
        ["Banners"] = "War standards.",
        ["Relics"] = "Rare heirlooms.",
    };

    private readonly Dictionary<string, Label> _amounts = new();
    private readonly Dictionary<string, ResourceIcon> _icons = new();
    private readonly Dictionary<string, Label> _status = new();
    private readonly StoreTrend _stores = new();
    private readonly VaultTrend _vault = new();
    private Label _confirmed, _note;
    private Button _refresh;

    public override string Title => "Inventory";
    public override string Subtitle => "Hold stores and practice vault balances.";

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var page = ShellTheme.Column(12);
        page.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(page);

        _confirmed = ShellTheme.Text("", "Dim", wrap: true);
        _confirmed.Name = "InventoryConfirmed";
        page.AddChild(_confirmed);

        var grid = new GridContainer { Name = "InventoryGrid", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 12);
        grid.AddThemeConstantOverride("v_separation", 12);
        page.AddChild(grid);
        foreach (var (item, fromVault) in Items) grid.AddChild(ItemCard(item, fromVault));

        var foot = ShellTheme.RowBox(12);
        _refresh = ShellTheme.Btn("Refresh inventory", () => _ = Shell.RefreshInventory(), "Primary",
            "Ask the server for the confirmed stores and practice vault");
        _refresh.Name = "InventoryRefresh";
        _refresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _refresh.CustomMinimumSize = new Vector2(178f, 36f);
        foot.AddChild(_refresh);
        _note = ShellTheme.Text("", "Dim", wrap: true);
        _note.Name = "InventoryNote";
        _note.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _note.VerticalAlignment = VerticalAlignment.Center;
        foot.AddChild(_note);
        page.AddChild(foot);
    }

    private Control ItemCard(string item, bool fromVault)
    {
        var box = new PanelContainer
        {
            Name = "InventoryCard_" + item,
            ThemeTypeVariation = "Card",
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            TooltipText = (fromVault ? $"{item} in the practice vault, as the server last confirmed it"
                : $"{item} in your stores, as the server last confirmed it") + $"\n{Descriptions[item]}",
        };
        var row = ShellTheme.RowBox(10);
        row.MouseFilter = MouseFilterEnum.Ignore;
        box.AddChild(row);
        var icon = new ResourceIcon(item) { Name = "InventoryIcon_" + item, Edge = IconEdge, Mode = () => Shell.App.Mode };
        _icons[item] = icon;
        row.AddChild(icon);

        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        col.MouseFilter = MouseFilterEnum.Ignore;
        row.AddChild(col);

        var top = ShellTheme.RowBox(6);
        top.MouseFilter = MouseFilterEnum.Ignore;
        var name = ShellTheme.Text(item, "TechTitle");
        name.Name = "InventoryName_" + item;
        name.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        name.VerticalAlignment = VerticalAlignment.Center;
        top.AddChild(name);
        var badge = new PanelContainer { ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var source = ShellTheme.Text(fromVault ? "Vault" : "Store", "Dim");
        badge.AddChild(source);
        top.AddChild(badge);
        col.AddChild(top);

        var description = ShellTheme.Text(Descriptions[item], "Dim", wrap: true);
        description.Name = "InventoryDescription_" + item;
        col.AddChild(description);

        var balance = new PanelContainer
        {
            Name = "InventoryBalance_" + item,
            ThemeTypeVariation = "Chip",
            MouseFilter = MouseFilterEnum.Ignore,
        };
        col.AddChild(balance);
        var balanceBody = ShellTheme.Column(0);
        balanceBody.MouseFilter = MouseFilterEnum.Ignore;
        balance.AddChild(balanceBody);

        var amount = ShellTheme.Text("—", "ResourceAmount");
        amount.Name = "InventoryAmount_" + item;
        _amounts[item] = amount;
        balanceBody.AddChild(amount);

        var status = ShellTheme.Text("Not confirmed yet", "Dim", wrap: true);
        status.Name = "InventoryStatus_" + item;
        _status[item] = status;
        balanceBody.AddChild(status);

        foreach (var l in new Control[] { name, source, description, amount, status }) l.MouseFilter = MouseFilterEnum.Ignore;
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
        var ledger = Shell.Ledger;
        bool guest = Shell.App.Session.Kind == "guest";
        // Only a fresh confirmed snapshot lights an icon; redraws and pending reads keep the same snapshot objects.
        bool freshStores = _stores.Observe(v);
        bool freshVault = _vault.Observe(ledger);
        _refresh.Disabled = Shell.Busy;

        foreach (var (item, fromVault) in Items)
        {
            long? amount = fromVault ? VaultAmount(ledger, item) : v.Stores == null ? null : v.Have(item);
            _amounts[item].Text = amount?.ToString("N0") ?? "—";
            long? change = fromVault ? _vault.Change(item) : _stores.Change(item);
            if (fromVault ? freshVault : freshStores) _icons[item].Pulse(change ?? 0);
            string idle = fromVault ? VaultIdle(ledger, guest)
                : v.Stores != null ? "First confirmed update" : v.HasView ? "No server stores yet" : "Not confirmed yet";
            (_status[item].Text, _status[item].ThemeTypeVariation) = change switch
            {
                > 0 and var gain => ($"+{gain:N0} since last update", "Good"),
                < 0 and var spent => ($"−{-spent:N0} since last update", "Warn"),
                0 => ("No change since last update", "Dim"),
                _ => (idle, "Dim"),
            };
        }

        string stores = v.HasView ? $"Stores confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Stores awaiting confirmation";
        string vault = ledger.HasView ? $"Vault confirmed at {ShellTheme.Clock(ledger.ConfirmedAtMs)}"
            : guest ? "Vault requires Discord" : "Vault awaiting confirmation";
        _confirmed.Text = $"{stores}  ·  {vault}";

        var last = Shell.LastInventoryRead;
        bool vaultNeedsDiscord = guest && last?.Vault is { Outcome: ApiOutcome.Refused, Http: 403 };
        bool incomplete = last != null && (!last.Stores.IsOk || (last.Vault is { IsOk: false } && !vaultNeedsDiscord));
        _note.ThemeTypeVariation = incomplete && !Shell.InventoryRefreshing ? "Warn" : "Dim";
        _note.Text = Shell.InventoryRefreshing ? "Checking stores and vault balances…"
            : incomplete ? "Refresh incomplete. Showing the last confirmed balances where available."
            : guest ? "The practice vault requires a Discord-linked game token."
            : "Vault balances come from the practice exchange.";
    }

    /// <summary>The vault item's confirmed amount, or null while the vault is unconfirmed or not enrolled.</summary>
    public static long? VaultAmount(LedgerView ledger, string item) =>
        ledger.Vault != null && ledger.Vault.TryGetValue(item.ToLowerInvariant(), out var text) &&
        long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var n) ? n : null;

    private static string VaultIdle(LedgerView ledger, bool guest) =>
        ledger.HasView ? ledger.Vault == null ? "No practice vault yet" : "First confirmed update"
        : guest ? "Requires Discord" : "Not confirmed yet";
}

/// <summary>Compares the two latest confirmed vault snapshots (Inventory's Banners and Relics change labels).</summary>
public sealed class VaultTrend
{
    private IReadOnlyDictionary<string, string> _latest, _previous;

    /// <summary>
    /// Each confirmed read gives the ledger a new vault dictionary, so its reference marks a new snapshot. Returns true
    /// only when a new confirmed snapshot arrived.
    /// </summary>
    public bool Observe(LedgerView ledger)
    {
        if (ReferenceEquals(ledger.Vault, _latest)) return false;
        _previous = _latest;
        _latest = ledger.Vault;
        return true;
    }

    public long? Change(string item)
    {
        string key = item.ToLowerInvariant();
        if (_latest == null || _previous == null || !_latest.TryGetValue(key, out var now) || !_previous.TryGetValue(key, out var then) ||
            !long.TryParse(now, NumberStyles.None, CultureInfo.InvariantCulture, out var a) ||
            !long.TryParse(then, NumberStyles.None, CultureInfo.InvariantCulture, out var b)) return null;
        return a - b;
    }
}
