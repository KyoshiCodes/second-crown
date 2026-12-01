using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GameCore;

/// <summary>
/// The JSON a guild server sends back for every request: what a future HTTP / socket <see cref="IGuildService"/> parses
/// into a <see cref="GuildReply"/>. The guild itself travels in the <see cref="GuildSave"/> format (stamped with the
/// server's time), so the client gets the same trimming and checks as a loaded file.
///
/// <code>
/// { "wire": 1, "status": "Ok", "message": "+25 Wood to the treasury", "finished": ["War Hall I"], "persisted": true,
///   "stores": { "Food": 120, "Wood": 50, "Stone": 0, "Gold": 10 },
///   "clamped": ["Gold"], "storesNote": "Server cap: Gold 10. Stores grow at most 60 per second since your last report.",
///   "view": { "revision": 7, "serverUnixMs": 1764500000000,
///             "guild": { ...GuildSave JSON... },
///             "presence": [ { "id": "me", "name": "Aster", "lastActiveUnixMs": 1764500000000, "action": "donating Wood" } ] } }
/// </code>
/// </summary>
public static class GuildWire
{
    public const int Version = 1;

    public static string ToJson(GuildReply r)
    {
        var o = new JsonObject
        {
            ["wire"] = Version,
            ["status"] = r.Status.ToString(),
            ["message"] = r.Message,
            ["finished"] = new JsonArray(r.Finished.Select(f => (JsonNode)JsonValue.Create(f)!).ToArray()),
            ["persisted"] = r.Persisted,
        };
        if (r.Stores is { } stores)
        {
            var so = new JsonObject();
            foreach (var s in Guild.Stores) if (stores.TryGetValue(s, out long amount)) so[s] = amount;
            o["stores"] = so;
        }
        if (r.ShortStore != null) o["shortStore"] = r.ShortStore;
        if (r.WasClamped) o["clamped"] = new JsonArray(r.Clamped!.Select(c => (JsonNode)JsonValue.Create(c)!).ToArray());
        if (r.StoresNote != null) o["storesNote"] = r.StoresNote;
        if (r.View is { } v)
        {
            o["view"] = new JsonObject
            {
                ["revision"] = v.Revision,
                ["serverUnixMs"] = v.ServerUnixMs,
                ["guild"] = JsonNode.Parse(GuildSave.ToJson(v.State, v.ServerUnixMs)),
                ["presence"] = new JsonArray(v.Presence.Select(p => (JsonNode)new JsonObject
                {
                    ["id"] = p.MemberId,
                    ["accountId"] = p.Account,
                    ["name"] = p.Name,
                    ["lastActiveUnixMs"] = p.LastActiveUnixMs,
                    ["action"] = p.Action,
                }).ToArray()),
            };
        }
        return o.ToJsonString();
    }

    /// <summary>Parses a server reply. Anything malformed throws <see cref="FormatException"/>.</summary>
    public static GuildReply FromJson(string json)
    {
        try
        {
            var o = JsonNode.Parse(json)?.AsObject() ?? throw new FormatException("guild reply is empty");
            int wire = o["wire"]?.GetValue<int>() ?? 0;
            if (wire < 1 || wire > Version) throw new FormatException($"guild reply wire {wire} is not supported");
            if (!Enum.TryParse(o["status"]?.GetValue<string>(), out GuildReplyStatus status) || !Enum.IsDefined(status))
                throw new FormatException("guild reply has no valid status");
            var finished = (o["finished"]?.AsArray() ?? new JsonArray())
                .Select(n => n?.GetValue<string>() ?? throw new FormatException("guild reply has an empty finished entry")).ToList();
            GuildView? view = null;
            if (o["view"] is JsonObject vo)
            {
                long revision = vo["revision"]?.GetValue<long>() ?? 0, at = vo["serverUnixMs"]?.GetValue<long>() ?? 0;
                var guild = GuildSave.FromJson(vo["guild"]?.ToJsonString() ?? throw new FormatException("guild reply view has no guild"), out _);
                var presence = new List<GuildPresence>();
                foreach (var n in vo["presence"]?.AsArray() ?? new JsonArray())
                {
                    string id = n?["id"]?.GetValue<string>() ?? "";
                    if (guild.Member(id) is not { } m) continue; // presence only for members on the roster
                    string action = n!["action"]?.GetValue<string>() ?? "";
                    if (action.Length > GuildPresence.MaxActionLength) action = action[..GuildPresence.MaxActionLength];
                    string account = DefenderMatch.Clean(n["accountId"]?.GetValue<string>());
                    presence.Add(new GuildPresence(id, m.Name, Math.Max(0, n["lastActiveUnixMs"]?.GetValue<long>() ?? 0), action,
                        account.Length > 0 ? account : id));
                }
                view = new GuildView(guild, revision, at, presence);
            }
            Dictionary<string, long>? stores = null;
            if (o["stores"] is JsonObject so)
            {
                stores = new Dictionary<string, long>();
                foreach (var (key, value) in so)
                {
                    if (!Guild.Stores.Contains(key)) continue; // a newer server may count more stores
                    long v = value?.GetValue<long>() ?? throw new FormatException($"guild reply store {key} is empty");
                    if (v < 0 || v > int.MaxValue) throw new FormatException($"guild reply store {key} is out of range");
                    stores[key] = v;
                }
            }
            List<string>? clamped = null;
            if (o["clamped"] is JsonArray ca)
                clamped = ca.Select(n => n?.GetValue<string>() ?? "").Where(Guild.Stores.Contains).Distinct().ToList();
            return new GuildReply(status, o["message"]?.GetValue<string>() ?? "", view, finished,
                o["persisted"]?.GetValue<bool>() ?? true, stores, o["shortStore"]?.GetValue<string>(),
                clamped is { Count: > 0 } ? clamped : null, o["storesNote"]?.GetValue<string>());
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            throw new FormatException($"guild reply is not valid: {e.Message}", e);
        }
    }
}
