using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using GameCore;

namespace SecondCrownBuildings;

/// <summary>
/// One raid-defender notification: who raided which hold, the result, whether loot was taken and which building was
/// damaged. A server sends these as "notifications" in /api/guild/fetch, /api/guild/stores and /api/raids/fetch
/// replies (server/notices.mjs), once each; <see cref="HttpGuildTransport"/> picks them out of the reply body.
/// The local stub has no other players, so when one of your raids on a snapshot resolves, <see cref="FromRaid"/>
/// builds the notice that hold's owner would get from a server (same fields and text) and marks it
/// <see cref="Local"/>. <see cref="DefenderId"/> is the account it is addressed to (the hold's account id from the
/// visit card); "" for an older card, which is addressed by <see cref="Holder"/> name instead.
/// </summary>
public sealed record DefenderNotice(
    string Id, string RaidId, long AtUnixMs, string Raider, string Target, string Holder, RaidOutcome Outcome,
    bool LootTaken, IReadOnlyDictionary<string, int> Loot, string DamagedLabel, string DamagedState,
    string Title, string Text, bool Local, string DefenderId = "")
{
    public bool Victory => Outcome == RaidOutcome.Victory;

    /// <summary>The notices in a server reply body (none when it has no "notifications" or cannot be read).</summary>
    public static List<DefenderNotice> FromReply(string body)
    {
        var list = new List<DefenderNotice>();
        if (string.IsNullOrEmpty(body) || !body.Contains("\"notifications\"")) return list;
        try
        {
            if (JsonNode.Parse(body) is not JsonObject o || Str(o, "status") is not ("Ok" or "NoGuild")
                || o["notifications"] is not JsonArray items) return list;
            foreach (var item in items)
            {
                if (item is not JsonObject n) continue;
                string id = Str(n, "id");
                string text = Str(n, "text");
                string outcome = Str(n, "outcome");
                if (id.Length == 0 || text.Length == 0 || outcome is not ("Victory" or "Repelled")) continue;
                var loot = new Dictionary<string, int>();
                if (n["loot"] is JsonObject lo)
                    foreach (string s in GameCore.Guild.Stores)
                        if (lo[s] is JsonValue v && v.TryGetValue(out int amount) && amount > 0) loot[s] = amount;
                var damaged = n["damaged"] as JsonObject;
                list.Add(new DefenderNotice(
                    id, Str(n, "raidId"), n["atUnixMs"] is JsonValue at && at.TryGetValue(out long ms)
                        && ms is > 0 and <= 253402300799999 ? ms : 0,
                    Clip(Str(n, "raider"), 32), Clip(Str(n, "target"), 48), "",
                    outcome == "Victory" ? RaidOutcome.Victory : RaidOutcome.Repelled,
                    n["lootTaken"] is JsonValue lt && lt.TryGetValue(out bool taken) && taken, loot,
                    damaged == null ? null : Clip(Str(damaged, "label"), 32), damaged == null ? null : Clip(Str(damaged, "state"), 12),
                    Clip(Str(n, "title"), 40), Clip(text, 240), Local: false));
            }
        }
        catch (System.Text.Json.JsonException)
        {
            // a reply the core cannot read is reported by RemoteGuildService; there are simply no notices in it
        }
        return list;
    }

    /// <summary>
    /// The notice a server would record for a resolved raid on a snapshot (server/notices.mjs noticeFor). Null for a
    /// province (its holder is a rival house, not a player), a raid with no result, or a hold with neither an account
    /// id nor a known holder name.
    /// </summary>
    public static DefenderNotice FromRaid(RaidRecord raid)
    {
        if (raid?.Result is not { } r || raid.Kind != RaidTargetKind.Snapshot) return null;
        string defenderId = DefenderMatch.Clean(raid.TargetHolderId);
        if (defenderId.Length == 0 && (string.IsNullOrWhiteSpace(raid.TargetHolder)
            || raid.TargetHolder.Trim().Equals("unknown", System.StringComparison.OrdinalIgnoreCase))) return null;
        var loot = GameCore.Guild.Stores.Where(s => r.Victory && r.Loot.TryGetValue(s, out int v) && v > 0).ToDictionary(s => s, s => r.Loot[s]);
        bool lootTaken = loot.Count > 0;
        string damagedLabel = r.Victory && r.Damaged is { } tile ? RaidRules.Label(tile) : null;
        string damagedState = damagedLabel == null ? null : r.Damaged!.Value.State == BuildingState.Damaged ? "damaged" : "worn";
        string raider = string.IsNullOrWhiteSpace(raid.AttackerName) ? "A raider" : raid.AttackerName;
        var parts = new List<string>
        {
            $"{raider} raided {raid.TargetName}. Your defenders {(r.Victory ? "fell" : "held")}.",
            lootTaken ? $"Taken: {string.Join(", ", loot.Select(kv => $"{kv.Value} {kv.Key}"))}." : "No loot was taken.",
        };
        if (damagedLabel != null) parts.Add($"{damagedLabel} was left {damagedState}.");
        return new DefenderNotice(
            $"local:{raid.Id}:{raid.DeclaredAtUnixMs}", raid.Id, r.EndedAtUnixMs > 0 ? r.EndedAtUnixMs : raid.ArrivesAtUnixMs,
            raider, raid.TargetName, raid.TargetHolder, r.Outcome, lootTaken, loot, damagedLabel, damagedState,
            r.Victory ? "Your hold was raided" : "Raid repelled", string.Join(" ", parts), Local: true, DefenderId: defenderId);
    }

    /// <summary>True when this notice is for the player with these account ids / names (the server's rule).</summary>
    public bool For(IEnumerable<string> accountIds, IEnumerable<string> names) =>
        DefenderMatch.AddressedTo(DefenderId, Holder, accountIds, names);

    private static string Str(JsonObject o, string key) =>
        o[key] is JsonValue v && v.TryGetValue(out string s) ? s.Trim() : "";

    private static string Clip(string s, int max) => s.Length > max ? s[..max] : s;
}
