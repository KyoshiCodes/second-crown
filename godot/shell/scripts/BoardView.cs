using System.Text.Json.Nodes;

namespace SecondCrownShell;

/// <summary>
/// The Board presence indicator: where the signed-in account stands on the server's public standings board, from
/// read-only <c>GET /board</c> (sent with the login token). The server lists the top 50 realms by prestige, wins and
/// tick as <c>{ "board": [ { "id", "name", "prestige", … } ] }</c>. Identity is the token-confirmed session account
/// id, matched against each row's <c>id</c>; a typed name never decides it.
///   · a dated reply with a readable board, account listed → "Rank N of M on the board · P prestige"
///   · a dated reply with a readable board, account absent → "Not on the board yet · M realms listed"
///   · a dated reply without a readable board (no <c>board</c> key, a row without an id, or a server that answers
///     404 / a web page for <c>/board</c>) → <see cref="NotAvailable"/>
/// Undated replies, outages and 5xx never move it: the last confirmed line stays.
/// </summary>
public sealed class BoardView
{
    public const string NotAvailable = "Not available from the server yet";

    /// <summary>Server time (HTTP Date) of the last confirmed board read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>True when the last confirmed reply carried a readable board.</summary>
    public bool Known { get; private set; }
    /// <summary>Realms the board lists (the server caps it at 50).</summary>
    public int Total { get; private set; }
    /// <summary>This account's 1-based place on the board (0 = not listed).</summary>
    public int Rank { get; private set; }
    public bool OnBoard => Rank > 0;
    /// <summary>This account's prestige as the board reports it (-1 = not listed or not sent).</summary>
    public long Prestige { get; private set; } = -1;

    /// <summary>Replaces the view only for a dated server reply: a board (Ok) or a server without the route
    /// (Refused, HTTP 404 or 200 page). Anything else keeps the last confirmed line.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        if (result == null || result.ServerDateMs <= 0 || string.IsNullOrWhiteSpace(accountId)) return false;
        bool missingRoute = result.Outcome == ApiOutcome.Refused && result.Http is 404 or 200;
        if (!result.IsOk && !missingRoute) return false;
        ConfirmedAtMs = result.ServerDateMs;
        Known = false;
        Total = Rank = 0;
        Prestige = -1;
        if (result.IsOk) Read(result.Body, accountId);
        return true;
    }

    private void Read(JsonObject body, string accountId)
    {
        if (body?["board"] is not JsonArray rows) return;
        int rank = 0;
        long prestige = -1;
        for (int i = 0; i < rows.Count; i++)
        {
            if (rows[i] is not JsonObject row) return;
            string id = ShellApi.Str(row, "id");
            if (string.IsNullOrWhiteSpace(id)) return;
            if (rank == 0 && id == accountId)
            {
                rank = i + 1;
                prestige = ShellApi.Long(row, "prestige", -1);
            }
        }
        Known = true;
        Total = rows.Count;
        Rank = rank;
        Prestige = rank > 0 && prestige >= 0 ? prestige : -1;
    }

    /// <summary>The one-line Board presence indicator, as Map and Home's multiplayer tooltip show it.</summary>
    public string PresenceLine =>
        !HasView ? "not checked yet"
        : !Known ? NotAvailable
        : OnBoard ? $"Rank {Rank} of {Total} on the board" + (Prestige >= 0 ? $" · {Prestige} prestige" : "")
        : Total == 0 ? "Not on the board yet · no realms listed yet"
        : $"Not on the board yet · {Total} {(Total == 1 ? "realm" : "realms")} listed";

    public const string NoRealms = "No realms on the board yet";

    /// <summary>The shared board presence count, from the same confirmed GET /board read as <see cref="PresenceLine"/>
    /// (no extra request): "7 realms on the board", <see cref="NoRealms"/> when the confirmed board list is empty, or
    /// <see cref="NotAvailable"/> when the reply carried no readable board list. Like the presence line it moves only
    /// when <see cref="Apply"/> accepted a dated server reply.</summary>
    public string CountLine =>
        !HasView ? "not checked yet"
        : !Known ? NotAvailable
        : Total == 0 ? NoRealms
        : $"{Total} {(Total == 1 ? "realm" : "realms")} on the board";
}
