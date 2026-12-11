using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;

namespace SecondCrownShell;

/// <summary>
/// Bank: the server's practice ledger (GET /auction, read-only) as the server last confirmed it for this account.
/// A vault card holds the practice balances; below it a Melvor-style grid of small ledger cards, newest first: each
/// shows a living <see cref="LedgerIcon"/> for its type (listing, sale, purchase, market sale, withdrawal), a title,
/// the status, a short amount line, the entry text and the time it was first confirmed. "Refresh ledger" (here and in the bottom bar) asks the server again; the cards change only after a
/// confirmed reply (<see cref="LedgerView.Apply"/>). The server allows the ledger only for Discord accounts, so a
/// guest sees the server's refusal in the empty state. Card wording is derived from the confirmed listings.
/// With no cards to show, the listings card shows a calm empty-state inset (<c>BankEmptyState</c>): a dimmed living
/// listing icon, a short title (<see cref="EmptyTitle"/>) and the hint line. The inset has no actions and sends nothing;
/// if it cannot be created, the plain <c>BankEmpty</c> line stands in as before.
/// </summary>
public partial class BankPanel : ShellPanel
{
    public const int MaxCards = 60;
    public const int Columns = 2;

    private readonly Dictionary<string, Label> _vault = new();
    private readonly Dictionary<LedgerEntry, Control> _visibleEntries = new();
    private Label _confirmed, _readStatus, _vaultNote, _empty, _count;
    // Polished, optional empty state. Null when it could not be created; the plain _empty line stands in.
    private Control _emptyBox;
    private Label _emptyTitle, _emptyHint;

    /// <summary>Empty-state titles for the listings inset. Wording only.</summary>
    public const string EmptyTitleUnread = "No listings read yet";
    public const string EmptyTitleNone = "No recent listings";
    public const string EmptyTitleGuest = "Listings unavailable";

    /// <summary>The empty-state title for the current view.</summary>
    public static string EmptyTitle(bool hasView, bool guestRefused) =>
        hasView ? EmptyTitleNone : guestRefused ? EmptyTitleGuest : EmptyTitleUnread;
    private GridContainer _entries;
    private Button _refresh;
    private int _shownRevision = -1;

    public override string Title => "Bank";

    private static Color VaultColor(string name) => name switch
    {
        "gold" => ShellTheme.StoreColor("Gold"),
        "iron" => new Color(0.62f, 0.66f, 0.72f),
        "banners" => new Color(0.78f, 0.30f, 0.28f),
        _ => new Color(0.66f, 0.52f, 0.86f),
    };

    protected override void Build()
    {
        var scroll = new ScrollContainer { Name = "BankScroll", SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        AddChild(scroll);
        var col = ShellTheme.Column(12);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        scroll.AddChild(col);

        var (vaultCard, vault) = Card("Practice vault");
        vaultCard.Name = "BankVault";
        col.AddChild(vaultCard);
        var check = ShellTheme.RowBox(10);
        _confirmed = ShellTheme.Text("", wrap: true);
        _confirmed.Name = "BankConfirmed";
        _confirmed.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _confirmed.VerticalAlignment = VerticalAlignment.Center;
        check.AddChild(_confirmed);
        _refresh = ShellTheme.Btn("Refresh ledger", () => _ = Shell.RefreshLedger(), "Primary",
            "Fetch the confirmed practice ledger from the server");
        _refresh.Name = "BankRefresh";
        _refresh.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _refresh.CustomMinimumSize = new Vector2(150f, 36f);
        check.AddChild(_refresh);
        vault.AddChild(check);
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

        var (ledgerCard, ledger) = Card("Recent listings");
        ledgerCard.Name = "BankLedger";
        ledgerCard.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        col.AddChild(ledgerCard);
        _count = ShellTheme.Text("", "Dim");
        ledger.AddChild(_count);
        _empty = ShellTheme.Text("", "Dim", wrap: true);
        _empty.Name = "BankEmpty";
        ledger.AddChild(_empty);
        BuildEmptyState(ledger);
        _entries = new GridContainer { Name = "BankEntries", Columns = Columns, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _entries.AddThemeConstantOverride("h_separation", 10);
        _entries.AddThemeConstantOverride("v_separation", 10);
        ledger.AddChild(_entries);
    }

    /// <summary>The calm empty-state inset: a dimmed listing icon beside a title and the hint. Optional.</summary>
    private void BuildEmptyState(VBoxContainer ledger)
    {
        PanelContainer box = null;
        try
        {
            box = new PanelContainer { Name = "BankEmptyState", ThemeTypeVariation = "Chip", Visible = false, MouseFilter = MouseFilterEnum.Ignore };
            var row = ShellTheme.RowBox(12);
            row.MouseFilter = MouseFilterEnum.Ignore;
            box.AddChild(row);
            var icon = new LedgerIcon(LedgerKind.Listing, "empty") { Name = "BankEmptyIcon", Mode = () => Shell.App.Mode };
            icon.Modulate = new Color(1f, 1f, 1f, 0.55f);
            icon.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            icon.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(icon);
            var col = ShellTheme.Column(2);
            col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            col.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            col.MouseFilter = MouseFilterEnum.Ignore;
            row.AddChild(col);
            var title = ShellTheme.Text(EmptyTitleUnread, "FieldLabel", wrap: true);
            title.Name = "BankEmptyTitle";
            title.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(title);
            var hint = ShellTheme.Text("", "Dim", wrap: true);
            hint.Name = "BankEmptyHint";
            hint.MouseFilter = MouseFilterEnum.Ignore;
            col.AddChild(hint);
            ledger.AddChild(box);
            _emptyBox = box;
            _emptyTitle = title;
            _emptyHint = hint;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not show the Bank empty state ({ex.Message}).");
            if (box != null && IsInstanceValid(box)) box.QueueFree();
            _emptyBox = null;
            _emptyTitle = _emptyHint = null;
        }
    }

    /// <summary>Fills the empty-state inset. False when it is missing or could not be drawn (the plain line stands in).</summary>
    private bool FillEmptyState(bool empty, string title, string hint)
    {
        if (_emptyBox == null || !IsInstanceValid(_emptyBox)) return false;
        if (_emptyTitle == null || !IsInstanceValid(_emptyTitle) || _emptyHint == null || !IsInstanceValid(_emptyHint))
        {
            _emptyBox.Visible = false;
            return false;
        }
        try
        {
            _emptyTitle.Text = title ?? "";
            _emptyHint.Text = hint ?? "";
            _emptyBox.Visible = empty;
            return true;
        }
        catch (Exception ex)
        {
            GD.PushWarning($"Could not update the Bank empty state ({ex.Message}).");
            if (IsInstanceValid(_emptyBox)) _emptyBox.Visible = false;
            return false;
        }
    }

    /// <summary>Self-check hook: drop the empty-state inset so the plain line must stand in. Returns the old inset.</summary>
    internal Control SetEmptyStateForCheck(Control box)
    {
        var old = _emptyBox;
        if (box == null && old != null && IsInstanceValid(old)) old.Visible = false;
        _emptyBox = box;
        return old;
    }

    public override void OnShown()
    {
        base.OnShown();
        if (!Shell.Busy) Shell.SetStatus("");
        OnViewChanged();
    }

    public override void OnViewChanged()
    {
        var v = Shell.Ledger;
        _refresh.Disabled = Shell.Busy;
        foreach (var name in LedgerView.VaultNames)
            _vault[name].Text = v.Vault != null ? long.Parse(v.Vault[name], CultureInfo.InvariantCulture).ToString("N0") : "—";
        _confirmed.Text = v.HasView ? $"Last confirmed at {ShellTheme.Clock(v.ConfirmedAtMs)}" : "Awaiting the first confirmed read";
        _vaultNote.Text = v.HasView && v.Vault == null
            ? "Enroll from the web game's auction panel to open a practice vault." : "";

        _vaultNote.Visible = _vaultNote.Text.Length > 0;

        var last = Shell.LastLedgerRead;
        bool guestRefused = last is { Outcome: ApiOutcome.Refused, Http: 403 } && Shell.App.Session.Kind == "guest";
        _readStatus.Text = Shell.LedgerRefreshing ? "Refreshing ledger…"
            : guestRefused
                ? last.Message + " Sign in with a game token from a Discord-linked account."
            : last is { IsOk: false } ? last.Message + (v.HasView ? " Showing the last confirmed ledger." : "")
            : "";
        _readStatus.ThemeTypeVariation = Shell.LedgerRefreshing ? "Dim" : "Bad";
        _readStatus.Visible = _readStatus.Text.Length > 0;
        bool empty = v.Entries.Count == 0;
        _empty.Text = v.HasView ? "No recent listings in the confirmed ledger."
            : guestRefused ? "Listings are unavailable for a guest account."
            : "Confirmed listings appear here after a refresh.";
        // The polished inset shows the empty state; the plain line shows only when the inset is missing.
        bool insetDrawn = FillEmptyState(empty, EmptyTitle(v.HasView, guestRefused), _empty.Text);
        _empty.Visible = empty && !insetDrawn;
        _count.Text = !v.HasView || v.Entries.Count == 0 ? ""
            : v.Entries.Count > MaxCards ? $"Showing the newest {MaxCards} of {v.Entries.Count} confirmed entries."
            : $"{v.Entries.Count} confirmed {(v.Entries.Count == 1 ? "entry" : "entries")}";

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

    /// <summary>One ledger card: a living <see cref="LedgerIcon"/> for the entry type, a gold title ("Sale · Iron")
    /// with the status badge, a short amount line, then the entry sentence and its first-confirmed time.
    /// Built only from a confirmed <see cref="LedgerEntry"/>; the shell check also builds sample cards to measure them.</summary>
    public static Control EntryCard(LedgerEntry e, Func<ShellMode> mode)
    {
        var card = new PanelContainer { Name = "Entry" + e.Id, ThemeTypeVariation = "Card", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var line = ShellTheme.RowBox(12);
        line.MouseFilter = MouseFilterEnum.Ignore;
        card.AddChild(line);
        var icon = new LedgerIcon(e.Kind, e.Id) { Name = "LedgerIcon_" + e.Id, Mode = mode };
        icon.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        line.AddChild(icon);

        var col = ShellTheme.Column(4);
        col.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.MouseFilter = MouseFilterEnum.Ignore;
        line.AddChild(col);
        var head = ShellTheme.RowBox(6);
        head.MouseFilter = MouseFilterEnum.Ignore;
        col.AddChild(head);
        var title = ShellTheme.Text(e.Title, "TechTitle", wrap: true);
        title.Name = "EntryTitle_" + e.Id;
        title.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        title.VerticalAlignment = VerticalAlignment.Center;
        head.AddChild(title);
        var (statusText, statusTone) = StatusWord(e.Status);
        var badge = new PanelContainer { ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var status = ShellTheme.Text(statusText, statusTone);
        status.Name = "EntryStatus_" + e.Id;
        badge.AddChild(status);
        head.AddChild(badge);

        var amount = ShellTheme.Text(e.Amount, "HudValue", wrap: true);
        amount.Name = "EntryAmount_" + e.Id;
        var amountInset = new PanelContainer { Name = "EntryDetails_" + e.Id, ThemeTypeVariation = "Chip", MouseFilter = MouseFilterEnum.Ignore };
        amountInset.AddChild(amount);
        col.AddChild(amountInset);
        var text = ShellTheme.Text(e.Text, e.Mine ? "Subheading" : "Dim", wrap: true);
        text.Name = "EntryText_" + e.Id;
        text.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        col.AddChild(text);
        var when = ShellTheme.Text($"First seen {ShellTheme.Clock(e.SeenAtMs)}", "Dim", wrap: true);
        when.Name = "EntryTime_" + e.Id;
        col.AddChild(when);
        foreach (var l in new Control[] { title, status, amount, text, when }) l.MouseFilter = MouseFilterEnum.Ignore;

        var seen = DateTimeOffset.FromUnixTimeMilliseconds(e.SeenAtMs).ToLocalTime();
        card.TooltipText = $"{e.Title} · {e.Amount}\nFirst seen in a confirmed read at {seen:g}" + (e.Mine ? " · involves you" : "");
        return card;
    }

    /// <summary>The status badge's word and label style.</summary>
    public static (string Text, string Tone) StatusWord(string status) => status switch
    {
        "open" => ("Open", "FieldLabel"),
        "sold" => ("Sold", "Good"),
        _ => ("Withdrawn", "Dim"),
    };
}
