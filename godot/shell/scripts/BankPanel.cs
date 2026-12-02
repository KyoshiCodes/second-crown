using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Bank: the server's practice ledger (GET /auction, read-only) as the server last confirmed it for this account.
/// A vault card holds the practice balances; below it a Melvor-style grid of small ledger cards, newest first: each
/// shows the time the entry was first confirmed, its status, the entry text and a living <see cref="InkPip"/> whose
/// ink takes the status tint. "Refresh ledger" (here and in the bottom bar) asks the server again; the cards change only after a
/// confirmed reply (<see cref="LedgerView.Apply"/>). The server allows the ledger only for Discord accounts, so a
/// guest sees the server's refusal in the empty state. Nothing here is computed locally.
/// </summary>
public partial class BankPanel : ShellPanel
{
    public const int MaxCards = 60;
    public const int Columns = 2;

    private readonly Dictionary<string, Label> _vault = new();
    private readonly Dictionary<LedgerEntry, Control> _visibleEntries = new();
    private Label _confirmed, _readStatus, _vaultNote, _empty, _count;
    private GridContainer _entries;
    private Button _refresh;
    private int _shownRevision = -1;

    public override string Title => "Bank";
    public override string Subtitle => "Practice exchange balances and recent listings.";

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
        vaultCard.Name = "BankVault";
        col.AddChild(vaultCard);
        _confirmed = ShellTheme.Text("", "Dim");
        _confirmed.Name = "BankConfirmed";
        vault.AddChild(_confirmed);
        var balances = ShellTheme.RowBox(10);
        vault.AddChild(balances);
        foreach (var name in LedgerView.VaultNames)
        {
            var row = new PanelContainer { ThemeTypeVariation = "Row", SizeFlagsHorizontal = SizeFlags.ExpandFill };
            var line = ShellTheme.RowBox(8);
            line.AddChild(ShellTheme.Swatch(VaultColor(name), 12f));
            var label = ShellTheme.Text(LedgerView.ItemName(name));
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
        _readStatus = ShellTheme.Text("", "Dim", wrap: true);
        _readStatus.Name = "BankStatus";
        vault.AddChild(_readStatus);
        _refresh = ShellTheme.Btn("Refresh ledger", () => _ = Shell.RefreshLedger(), "Primary",
            "Fetch the confirmed practice ledger from the server");
        _refresh.Name = "BankRefresh";
        _refresh.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        vault.AddChild(_refresh);

        var (ledgerCard, ledger) = Card("Recent listings");
        ledgerCard.Name = "BankLedger";
        ledgerCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        col.AddChild(ledgerCard);
        _count = ShellTheme.Text("", "Dim");
        ledger.AddChild(_count);
        _empty = ShellTheme.Text("", "Dim", wrap: true);
        _empty.Name = "BankEmpty";
        ledger.AddChild(_empty);
        _entries = new GridContainer { Name = "BankEntries", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _entries.AddThemeConstantOverride("h_separation", 10);
        _entries.AddThemeConstantOverride("v_separation", 10);
        ledger.AddChild(_entries);
    }

    public override void OnShown()
    {
        base.OnShown();
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Ledger;
        _refresh.Disabled = Shell.Busy;
        foreach (var name in LedgerView.VaultNames)
            _vault[name].Text = v.Vault != null ? long.Parse(v.Vault[name], CultureInfo.InvariantCulture).ToString("N0") : "—";
        _confirmed.Text = v.HasView ? $"Last confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Awaiting the first confirmed read";
        _vaultNote.Text = !v.HasView ? "" : v.Vault == null
            ? "Enroll from the web game's auction panel to open a practice vault."
            : "These balances belong to the practice exchange.";

        _vaultNote.Visible = _vaultNote.Text.Length > 0;

        var last = Shell.LastLedgerRead;
        _readStatus.Text = Shell.LedgerRefreshing ? "Refreshing ledger…"
            : last is { Outcome: ApiOutcome.Refused, Http: 403 } && Shell.App.Session.Kind == "guest"
                ? last.Message + " Sign in with a game token from a Discord-linked account."
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed ledger." : "")
            : "";
        _readStatus.ThemeTypeVariation = Shell.LedgerRefreshing ? "Dim" : "Bad";
        _readStatus.Visible = _readStatus.Text.Length > 0;
        _empty.Visible = v.Entries.Count == 0;
        _empty.Text = v.HasView
            ? "The server returned an empty list of recent listings."
            : "Confirmed listings appear here after a refresh.";
        _count.Text = !v.HasView || v.Entries.Count == 0 ? ""
            : v.Entries.Count > MaxCards ? $"Showing the newest {MaxCards} of {v.Entries.Count} confirmed entries."
            : $"{v.Entries.Count} confirmed {(v.Entries.Count == 1 ? "entry" : "entries")} · First seen times";

        _count.Visible = _count.Text.Length > 0;

        if (_shownRevision == v.Revision) return;
        _shownRevision = v.Revision;
        UpdateEntryCards(v.Entries.Take(MaxCards).ToArray());
    }

    private void UpdateEntryCards(LedgerEntry[] entries)
    {
        var visible = entries.ToHashSet();
        foreach (var entry in _visibleEntries.Keys.Where(entry => !visible.Contains(entry)).ToArray())
        {
            var card = _visibleEntries[entry];
            _entries.RemoveChild(card);
            card.QueueFree();
            _visibleEntries.Remove(entry);
        }
        for (int i = 0; i < entries.Length; i++)
        {
            var entry = entries[i];
            if (!_visibleEntries.TryGetValue(entry, out var card))
            {
                card = EntryCard(entry, () => Shell.App.Mode);
                _visibleEntries.Add(entry, card);
                _entries.AddChild(card);
            }
            if (card.GetIndex() != i) _entries.MoveChild(card, i);
        }
    }

    /// <summary>One ledger card: a living ink pip, the first-confirmed time and status, then the entry text.
    /// Built only from a confirmed <see cref="LedgerEntry"/>; the shell check also builds one to measure the pip.</summary>
    public static Control EntryCard(LedgerEntry e, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Entry" + e.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(10);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        line.AddChild(new InkPip(e.Status, e.Id) { Name = "InkPip_" + e.Id, Mode = mode });

        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        line.AddChild(col);
        var head = ShellTheme.RowBox(6);
        head.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(head);
        var when = ShellTheme.Text($"First seen {ShellTheme.Clock(e.SeenAtMs)}", "Dim", wrap: true);
        when.Name = "EntryTime_" + e.Id;
        when.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        when.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(when);
        var (statusText, statusTone) = e.Status switch
        {
            "open" => ("Open", "FieldLabel"),
            "sold" => ("Sold", "Good"),
            _ => ("Withdrawn", "Dim"),
        };
        var badge = new PanelContainer { ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        var status = ShellTheme.Text(statusText, statusTone);
        status.Name = "EntryStatus_" + e.Id;
        status.MouseFilter = MouseFilterEnum.Ignore;
        badge.AddChild(status);
        head.AddChild(badge);
        var text = ShellTheme.Text(e.Text, e.Mine ? "Subheading" : null, wrap: true);
        text.Name = "EntryText_" + e.Id;
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(text);
        foreach (var l in new Control[] { when, text }) l.MouseFilter = MouseFilterEnum.Ignore;

        var seen = DateTimeOffset.FromUnixTimeMilliseconds(e.SeenAtMs).ToLocalTime();
        card.TooltipText = $"First seen in a confirmed read at {seen:g}" + (e.Mine ? " · involves you" : "");
        return card;
    }
}
