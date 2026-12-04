using System.Collections.Generic;
using System.Text.Json.Nodes;

namespace SecondCrownShell;

/// <summary>
/// The Guild roster list: the members of the signed-in account's guild, from read-only <c>GET /guild</c> (sent with the
/// login token; the server settles nothing, touches no presence and marks no notice read). The server answers
/// <c>{ "guild": null }</c> or <c>{ "guild": { "name", "members": [ { "id", "name", "rank", "online" } ] } }</c>.
/// Identity is the token-confirmed session account id, matched against each row's <c>id</c>; a typed name never decides it.
///   · a dated reply with <c>"guild": null</c>                → known, <see cref="NotInGuild"/>
///   · a dated reply with a readable roster that lists you  → known, one row per member (online is optional)
///   · a dated reply without a readable roster (no <c>guild</c> key, a row without an id or name, a roster that does
///     not list this account, or a server that answers 404 / a web page for <c>/guild</c>) → <see cref="NotAvailable"/>
/// Undated replies, outages and 5xx (including 503, guild data not loaded) never move it: the last confirmed list stays.
/// </summary>
public sealed class RosterView
{
    public const string NotAvailable = "Guild roster not available from this server yet";
    public const string NotInGuild = "Not in a guild";

    /// <summary>One roster row. <see cref="Online"/> is null when the server did not say.</summary>
    public readonly record struct Member(string Id, string Name, string Rank, bool? Online, bool IsYou)
    {
        public string RankTitle => RosterView.RankTitle(Rank);
    }

    private readonly List<Member> _members = new();

    /// <summary>Server time (HTTP Date) of the last confirmed roster read (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>True when the last confirmed reply carried readable guild data (a roster or "not in a guild").</summary>
    public bool Known { get; private set; }
    public bool InGuild { get; private set; }
    public string GuildName { get; private set; } = "";
    public IReadOnlyList<Member> Members => _members;
    /// <summary>Members the server marked online (-1 when it sent no online flags).</summary>
    public int OnlineCount { get; private set; } = -1;

    /// <summary>Replaces the view only for a dated server reply: a roster (Ok) or a server without the route
    /// (Refused, HTTP 404 or 200 page). Anything else keeps the last confirmed list.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        if (result == null || result.ServerDateMs <= 0 || string.IsNullOrWhiteSpace(accountId)) return false;
        bool missingRoute = result.Outcome == ApiOutcome.Refused && result.Http is 404 or 200;
        if (!result.IsOk && !missingRoute) return false;
        ConfirmedAtMs = result.ServerDateMs;
        Known = InGuild = false;
        GuildName = "";
        OnlineCount = -1;
        _members.Clear();
        if (result.IsOk) Read(result.Body, accountId);
        return true;
    }

    private void Read(JsonObject body, string accountId)
    {
        if (body == null || !body.ContainsKey("guild")) return;
        var g = body["guild"];
        if (g == null)
        {
            Known = true;
            return;
        }
        if (g is not JsonObject o || o["members"] is not JsonArray rows) return;
        string guild = ShellApi.Str(o, "name");
        if (string.IsNullOrWhiteSpace(guild)) return;
        var members = new List<Member>();
        bool listed = false, anyOnline = false;
        int online = 0;
        foreach (var node in rows)
        {
            if (node is not JsonObject row) return;
            string id = ShellApi.Str(row, "id"), name = ShellApi.Str(row, "name");
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name)) return;
            bool? on = row["online"] is JsonValue v && v.TryGetValue<bool>(out var b) ? b : null;
            if (on != null) anyOnline = true;
            if (on == true) online++;
            bool you = id == accountId;
            listed |= you;
            members.Add(new Member(id, name.Trim(), (ShellApi.Str(row, "rank") ?? "").Trim(), on, you));
        }
        if (!listed) return; // a roster for this token's account always lists it
        Known = InGuild = true;
        GuildName = guild.Trim();
        _members.AddRange(members);
        OnlineCount = anyOnline ? online : -1;
    }

    /// <summary>"GuildMaster" → "Guild Master"; other server ranks as sent; blank → "Member".</summary>
    public static string RankTitle(string rank) => rank switch
    {
        "GuildMaster" => "Guild Master",
        null or "" => "Member",
        _ => rank,
    };

    /// <summary>The one-line roster summary shown above the list and in the footer.</summary>
    public string Line =>
        !HasView ? "not loaded yet"
        : !Known ? NotAvailable
        : !InGuild ? NotInGuild
        : $"{GuildName} · {_members.Count} {(_members.Count == 1 ? "member" : "members")}"
            + (OnlineCount >= 0 ? $" · {OnlineCount} online" : "");
}
