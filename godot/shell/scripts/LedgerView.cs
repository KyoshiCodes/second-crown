using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace SecondCrownShell;

/// <summary>One confirmed ledger line for the Bank panel. <see cref="SeenAtMs"/> is the server time (HTTP Date) of the
/// first confirmed read that showed this entry in its current state: the ledger itself stores no times.
/// <see cref="Kind"/>, <see cref="Title"/> and <see cref="Amount"/> are the card's wording, derived from the same confirmed
/// listing as <see cref="Text"/> (<see cref="LedgerView.Entry"/>).</summary>
public sealed record LedgerEntry(string Id, string Status, string Text, bool Mine, long SeenAtMs)
{
    /// <summary>The entry type the card's living icon shows.</summary>
    public LedgerKind Kind { get; init; } = Status switch { "open" => LedgerKind.Listing, "sold" => LedgerKind.MarketSale, _ => LedgerKind.Withdrawal };
    /// <summary>The card title, such as "Sale · Iron".</summary>
    public string Title { get; init; } = "";
    /// <summary>The short amount line, such as "2 Iron for 15 gold".</summary>
    public string Amount { get; init; } = "";
}

/// <summary>
/// The last confirmed practice ledger (GET /auction, server/ledger.mjs) for the signed-in account: the practice
/// vault balances and the recent listings. <see cref="Apply"/> checks a whole reply (mode, the token's own account
/// id, every balance and listing, and the server's Date header) before it replaces anything; anything else keeps
/// the last confirmed view. Nothing here is computed locally except the wording and the order.
/// </summary>
public sealed class LedgerView
{
    public static readonly string[] VaultNames = { "gold", "iron", "banners", "relics" };
    private static readonly string[] Items = { "iron", "banners", "relics" };
    private static readonly string[] Statuses = { "open", "sold", "cancelled" };
    private static readonly Regex Whole = new(@"\A(?:0|[1-9][0-9]{0,9})\z", RegexOptions.CultureInvariant);

    /// <summary>Server time of the last confirmed read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>Practice vault balances, or null when the account has not enrolled in the practice exchange.</summary>
    public IReadOnlyDictionary<string, string> Vault { get; private set; }
    /// <summary>Newest first.</summary>
    public IReadOnlyList<LedgerEntry> Entries { get; private set; } = Array.Empty<LedgerEntry>();
    /// <summary>Changes when confirmed listing cards change, even when two reads share a server time.</summary>
    public int Revision { get; private set; }

    private Dictionary<string, long> _seen = new();

    public bool Apply(ApiResult result, string accountId)
    {
        var reply = result?.Body;
        long server = result?.ServerDateMs ?? 0;
        if (result == null || !result.IsOk || result.Http != 200 || reply == null || string.IsNullOrEmpty(accountId) ||
            server <= 0 || server > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
            ShellApi.Str(reply, "mode") != "practice" || ShellApi.Str(reply, "userId") != accountId ||
            !reply.ContainsKey("account") || reply["listings"] is not JsonArray listings) return false;

        Dictionary<string, string> vault = null;
        if (reply["account"] != null)
        {
            if (reply["account"] is not JsonObject account) return false;
            vault = new Dictionary<string, string>();
            foreach (var name in VaultNames)
            {
                string amount = ShellApi.Str(account, name);
                if (amount == null || !Whole.IsMatch(amount)) return false;
                vault[name] = amount;
            }
        }

        var rows = new List<LedgerEntry>();
        var ids = new HashSet<string>();
        foreach (var node in listings)
        {
            if (node is not JsonObject l) return false;
            string id = ShellApi.Str(l, "id"), seller = ShellApi.Str(l, "sellerId"), sellerName = ShellApi.Str(l, "sellerName");
            string item = ShellApi.Str(l, "item"), quantity = ShellApi.Str(l, "quantity"), price = ShellApi.Str(l, "price");
            string status = ShellApi.Str(l, "status"), buyer = ShellApi.Str(l, "buyerId");
            if (string.IsNullOrWhiteSpace(id) || !ids.Add(id) || string.IsNullOrWhiteSpace(seller) || sellerName == null ||
                !Items.Contains(item) || quantity == null || !Whole.IsMatch(quantity) || quantity == "0" ||
                price == null || !Whole.IsMatch(price) || price == "0" || !Statuses.Contains(status) ||
                (status == "sold" && string.IsNullOrWhiteSpace(buyer))) return false;
            rows.Add(Entry(accountId, id, seller, sellerName, item, quantity, price, status, buyer, 0));
        }

        // The server lists this account's open listings first (oldest first), then the recent ones newest first.
        int lead = 0;
        while (lead < rows.Count && rows[lead].Status == "open" && ShellApi.Str(listings[lead] as JsonObject, "sellerId") == accountId) lead++;
        rows.Reverse(0, lead);

        var seen = new Dictionary<string, long>();
        var entries = new List<LedgerEntry>(rows.Count);
        foreach (var row in rows)
        {
            string key = row.Id + "|" + row.Status;
            long at = _seen.TryGetValue(key, out var first) ? first : server;
            seen[key] = at;
            entries.Add(row with { SeenAtMs = at });
        }
        // Stable: entries first confirmed by a later read come first; within one read the server's order stands.
        entries = entries.OrderByDescending(e => e.SeenAtMs).ToList();

        ConfirmedAtMs = server;
        Vault = vault;
        if (!Entries.SequenceEqual(entries))
        {
            Entries = entries;
            Revision++;
        }
        _seen = seen;
        return true;
    }

    public static string ItemName(string item) => item switch
    {
        "gold" => "Gold",
        "iron" => "Iron",
        "banners" => "Banners",
        "relics" => "Relics",
        _ => item,
    };

    /// <summary>Card wording for each entry type: the title word and the status badge.</summary>
    public static string KindName(LedgerKind kind) => kind switch
    {
        LedgerKind.Listing => "Listing",
        LedgerKind.Sale => "Sale",
        LedgerKind.Purchase => "Purchase",
        LedgerKind.MarketSale => "Market sale",
        _ => "Withdrawal",
    };

    /// <summary>
    /// One ledger entry from one already-validated listing, as seen by account <paramref name="me"/>: its type (your
    /// listing or another player's is a Listing; a sold lot is your Sale, your Purchase, or a Market sale between
    /// others; a cancelled lot is a Withdrawal), a title, a short amount line and the full sentence. Wording only:
    /// every number comes from the listing as the server sent it.
    /// </summary>
    public static LedgerEntry Entry(string me, string id, string seller, string sellerName, string item, string quantity,
        string price, string status, string buyer, long seenAtMs)
    {
        string lot = quantity == "1" ? $"1 {ItemName(item).TrimEnd('s')}" : $"{quantity} {ItemName(item)}";
        string who = seller == me ? "You" : string.IsNullOrWhiteSpace(sellerName) ? "A player" : sellerName.Trim();
        string gold = price == "1" ? "1 gold" : $"{price} gold";
        var kind = status switch
        {
            "open" => LedgerKind.Listing,
            "cancelled" => LedgerKind.Withdrawal,
            _ when buyer == me => LedgerKind.Purchase,
            _ when seller == me => LedgerKind.Sale,
            _ => LedgerKind.MarketSale,
        };
        string text = kind switch
        {
            LedgerKind.Listing => $"{who} listed {lot} for {gold}.",
            LedgerKind.Withdrawal => $"{who} withdrew {lot}.",
            LedgerKind.Purchase => $"You bought {lot} from {who} for {gold}.",
            LedgerKind.Sale => $"Your {lot} sold for {gold}.",
            _ => $"{who} sold {lot} for {gold}.",
        };
        string amount = kind switch
        {
            LedgerKind.Listing => $"{lot} · asking {gold}",
            LedgerKind.Withdrawal => $"{lot} · was {gold}",
            _ => $"{lot} for {gold}",
        };
        return new LedgerEntry(id, status, text, seller == me || buyer == me, seenAtMs)
        {
            Kind = kind,
            Title = $"{KindName(kind)} · {ItemName(item)}",
            Amount = amount,
        };
    }
}
