using System.Text.Json.Nodes;

namespace SecondCrownShell;

/// <summary>
/// Guild's last confirmed account name and sign-in check time from read-only <c>GET /me</c>, plus the guild presence
/// that same reply carries, if any. The presence comes from an optional <c>guild</c> key on the <c>/me</c> reply:
///   · key missing (today's server)         → <see cref="PresenceKnown"/> false: "Guild data not available yet"
///   · <c>"guild": null</c>                   → known, not in a guild
///   · <c>"guild": { "name": "…", "members": 4, "online": 2 }</c> → known, in that guild; both counts optional
/// Anything else under <c>guild</c> (a blank name, a number, a negative count) counts as not available. Presence is
/// read only after the account itself is confirmed, and only a confirmed reply replaces it.
/// </summary>
public sealed class GuildView : IAccountCheck
{
    public const string NotAvailable = "Not available from the server yet";

    /// <summary>Server time (HTTP Date) of the last confirmed check (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    public bool HasView => ConfirmedAtMs > 0;
    /// <summary>The account name from the last confirmed reply.</summary>
    public string AccountName { get; private set; } = "";

    /// <summary>True when the last confirmed reply carried readable guild data.</summary>
    public bool PresenceKnown { get; private set; }
    public bool InGuild { get; private set; }
    public string GuildName { get; private set; } = "";
    /// <summary>Member count from the server (-1 = not sent).</summary>
    public long Members { get; private set; } = -1;
    /// <summary>Members the server counts as present (-1 = not sent).</summary>
    public long Online { get; private set; } = -1;

    /// <summary>Validates the whole reply before replacing the view; anything else keeps the last confirmed check.</summary>
    public bool Apply(ApiResult result, string accountId)
    {
        long server = CombatView.ConfirmedTime(result, accountId);
        if (server <= 0) return false;
        string name = ShellApi.Str(result.Body, "name");
        if (string.IsNullOrWhiteSpace(name)) return false;
        ConfirmedAtMs = server;
        AccountName = name.Trim();
        ReadPresence(result.Body);
        return true;
    }

    private void ReadPresence(JsonObject body)
    {
        PresenceKnown = InGuild = false;
        GuildName = "";
        Members = Online = -1;
        if (body == null || !body.ContainsKey("guild")) return;
        var g = body["guild"];
        if (g == null)
        {
            PresenceKnown = true;
            return;
        }
        if (g is not JsonObject o) return;
        string guild = ShellApi.Str(o, "name");
        long members = ShellApi.Long(o, "members", -1), online = ShellApi.Long(o, "online", -1);
        if (string.IsNullOrWhiteSpace(guild) || (o.ContainsKey("members") && members < 0) ||
            (o.ContainsKey("online") && online < 0) || (members >= 0 && online > members)) return;
        PresenceKnown = InGuild = true;
        GuildName = guild.Trim();
        Members = members;
        Online = online;
    }

    /// <summary>The one-line Guild presence indicator, as Guild and Home's multiplayer tooltip show it.</summary>
    public string PresenceLine =>
        !HasView ? "not checked yet"
        : !PresenceKnown ? NotAvailable
        : !InGuild ? "Not in a guild"
        : $"In {GuildName}" + (Members >= 0 ? $" · {Members} {(Members == 1 ? "member" : "members")}" : "")
            + (Online >= 0 ? $" · {Online} online" : "");
}
