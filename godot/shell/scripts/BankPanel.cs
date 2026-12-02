using System.Collections.Generic;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Bank: the server's practice ledger (GET /auction, read-only) as the server last confirmed it for this account.
/// A vault card holds the practice balances; below it each ledger entry is a small card with its time and text,
/// newest first. "Refresh ledger" (here and in the bottom bar) asks the server again; the cards change only after a
/// confirmed reply (<see cref="LedgerView.Apply"/>). The server allows the ledger only for Discord accounts, so a
/// guest sees the server's refusal in the empty state. Nothing here is computed locally.
/// </summary>
public partial class BankPanel : ShellPanel
{
    public const int MaxCards = 60;

    private readonly Dictionary<string, Label> _vault = new();
    private Label _confirmed, _vaultNote, _empty, _count;
    private VBoxContainer _entries;
    private Button _refresh;
    private int _shownRevision = -1;

    public override string Title => "Bank";
    public override string Subtitle => "The counting house: your practice ledger as the server last confirmed it.";

    private static Color VaultColor(string name) => name switch
    {
        "gold" => ShellTheme.StoreColor("Gold"),
        "iron" => new Color(0.62f, 0.66f, 0.72f),
        "banners" => new Color(0.78f, 0.30f, 0.28f),
        _ => new Color(0.66f, 0.52f, 0.86f),
    };

    protected override void Build()
    {
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var col = ShellTheme.Column(12);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(col);

        var (vaultCard, vault) = Card("Practice vault");
        col.AddChild(vaultCard);
        _confirmed = ShellTheme.Text("Not confirmed yet", "Dim");
        _confirmed.Name = "BankConfirmed";
        vault.AddChild(_confirmed);
        var balances = ShellTheme.RowBox(10);
        vault.AddChild(balances);
        foreach (var name in LedgerView.VaultNames)
        {
            var row = new PanelContainer { ThemeTypeVariation = "Row", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var line = ShellTheme.RowBox(8);
            line.AddChild(ShellTheme.Swatch(VaultColor(name), 12f));
            var label = ShellTheme.Text(LedgerView.ItemName(name), "Dim");
            label.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            line.AddChild(label);
            var value = ShellTheme.Text("—", "HudValue");
            value.Name = "Bank" + name;
            _vault[name] = value;
            line.AddChild(value);
            row.AddChild(line);
            balances.AddChild(row);
        }
        _vaultNote = ShellTheme.Text("", "Dim", wrap: true);
        vault.AddChild(_vaultNote);
        _refresh = ShellTheme.Btn("Refresh ledger", () => _ = Shell.RefreshLedger(), "Primary",
            "Ask the server for the ledger again. Nothing changes until the server confirms it.");
        _refresh.Name = "BankRefresh";
        _refresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        vault.AddChild(_refresh);

        var (ledgerCard, ledger) = Card("Ledger · newest first");
        ledgerCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        col.AddChild(ledgerCard);
        _count = ShellTheme.Text("", "Dim");
        ledger.AddChild(_count);
        _empty = ShellTheme.Text("", "Dim", wrap: true);
        _empty.Name = "BankEmpty";
        ledger.AddChild(_empty);
        _entries = ShellTheme.Column(6);
        _entries.Name = "BankEntries";
        ledger.AddChild(_entries);
    }

    public override void OnShown()
    {
        Shell.SetPrimary("Refresh ledger", () => _ = Shell.RefreshLedger(), !Shell.Busy, "Fetch the confirmed ledger from the server");
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Ledger;
        _refresh.Disabled = Shell.Busy;
        if (Shell.Current == this)
            Shell.SetPrimary("Refresh ledger", () => _ = Shell.RefreshLedger(), !Shell.Busy, "Fetch the confirmed ledger from the server");

        foreach (var name in LedgerView.VaultNames)
            _vault[name].Text = v.Vault != null && v.Vault.TryGetValue(name, out var amount) ? amount : "—";
        _confirmed.Text = !v.HasView ? (Shell.Busy ? "Asking the server…" : "Not confirmed yet. Press Refresh ledger.")
            : $"Server confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}";
        _vaultNote.Text = !v.HasView ? "" : v.Vault == null
            ? "This account has not enrolled in the practice exchange. Enroll from the web game's auction panel."
            : "Practice balances only. They are separate from your hold's stores.";

        _vaultNote.Visible = _vaultNote.Text.Length > 0;

        var last = Shell.LastLedgerRead;
        _empty.Visible = v.Entries.Count == 0;
        _empty.ThemeTypeVariation = !v.HasView && last != null && !last.IsOk ? "Warn" : "Dim";
        _empty.Text = v.HasView
            ? "The ledger has no entries yet. Listings from the web game's practice exchange appear here once the server confirms them."
            : Shell.Busy ? "Asking the server for the ledger…"
            : last?.Outcome == ApiOutcome.Refused
                ? $"The server refused the ledger read: {last.Message}\nThe practice ledger is kept for Discord accounts. Guest accounts have none."
            : last != null && !last.IsOk ? $"No confirmed ledger yet. {last.Message}"
            : "No confirmed ledger yet. Press Refresh ledger to ask the server.";
        _count.Text = !v.HasView || v.Entries.Count == 0 ? ""
            : v.Entries.Count > MaxCards ? $"Showing the newest {MaxCards} of {v.Entries.Count} confirmed entries."
            : $"{v.Entries.Count} confirmed {(v.Entries.Count == 1 ? "entry" : "entries")}.";

        _count.Visible = _count.Text.Length > 0;

        if (_shownRevision == v.Revision) return;
        _shownRevision = v.Revision;
        foreach (var child in _entries.GetChildren()) { _entries.RemoveChild(child); child.QueueFree(); }
        for (int i = 0; i < v.Entries.Count && i < MaxCards; i++) _entries.AddChild(EntryCard(v.Entries[i]));
    }

    private static Control EntryCard(LedgerEntry e)
    {
        var card = new PanelContainer { Name = "Entry" + e.Id, ThemeTypeVariation = "Row" };
        var line = ShellTheme.RowBox(12);
        card.AddChild(line);
        var when = ShellTheme.Column(0);
        when.CustomMinimumSize = new Vector2(78f, 0f);
        when.AddChild(ShellTheme.Text(ShellTheme.Clock(e.SeenAtMs), "HudValue"));
        var status = ShellTheme.Text(e.Status switch { "open" => "OPEN", "sold" => "SOLD", _ => "WITHDRAWN" }, "Caption");
        when.AddChild(status);
        line.AddChild(when);
        var text = ShellTheme.Text(e.Text, e.Mine ? "Subheading" : null, wrap: true);
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        text.VerticalAlignment = VerticalAlignment.Center;
        line.AddChild(text);
        card.TooltipText = $"Confirmed by the server at {ShellTheme.Clock(e.SeenAtMs)}" + (e.Mine ? " · involves you" : "");
        return card;
    }
}
