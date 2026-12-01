using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GameCore;

/// <summary>
/// Raid JSON: the reply a raid server sends (<see cref="ToJson(RaidReply)"/> / <see cref="FromJson"/>), the declaration
/// a client posts (<see cref="DeclarationToJson"/> / <see cref="DeclarationFromJson"/>), and the stub's stored ledger
/// (raids.json). One set of field names for all three, so swapping the stub for the Oracle server is a transport change.
///
/// <code>
/// declare → { "wire": 1, "attacker": { "name": "Aster", "att": 12, "str": 10, "def": 9, "hp": 34, "attB": 6, "strB": 4,
///                                      "defB": 3, "speed": 4, "style": "Attack" },
///             "target": { "kind": "Province", "id": "province:greywater", ... } }
/// reply   ← { "wire": 1, "status": "Ok", "message": "Raid on Greywater Ford declared", "revision": 12,
///             "serverUnixMs": 1764500000000, "persisted": true, "targets": [ ... ], "raids": [ ... ],
///             "claimed": { "Food": 50 }, "resolved": [ "raid-3" ] }
/// </code>
/// Anything malformed throws <see cref="FormatException"/>.
/// </summary>
public static class RaidWire
{
    public const int Version = 1;

    // ---------------------------------------------------------------- reply

    public static string ToJson(RaidReply r) => new JsonObject
    {
        ["wire"] = Version,
        ["status"] = r.Status.ToString(),
        ["message"] = r.Message,
        ["revision"] = r.Revision,
        ["serverUnixMs"] = r.ServerUnixMs,
        ["persisted"] = r.Persisted,
        ["targets"] = Arr(r.Targets.Select(TargetNode)),
        ["raids"] = Arr(r.Raids.Select(RecordNode)),
        ["claimed"] = StoresNode(r.Claimed),
        ["resolved"] = Arr(r.Resolved.Select(s => (JsonNode)JsonValue.Create(s)!)),
    }.ToJsonString();

    public static RaidReply FromJson(string json) => Parse(json, "raid reply", o =>
    {
        Wire(o, "raid reply");
        if (!Enum.TryParse(Str(o, "status"), out GuildReplyStatus status) || !Enum.IsDefined(status))
            throw new FormatException("raid reply has no valid status");
        return new RaidReply(status, Str(o, "message", ""),
            List(o, "targets").Select(TargetFrom).ToList().AsReadOnly(),
            List(o, "raids").Select(RecordFrom).ToList().AsReadOnly(),
            Long(o, "revision", 0), Long(o, "serverUnixMs", 0), StoresFrom(o["claimed"]),
            List(o, "resolved").Select(n => n.GetValue<string>()).ToList().AsReadOnly(),
            o["persisted"]?.GetValue<bool>() ?? true);
    });

    // ---------------------------------------------------------------- declaration

    public static string DeclarationToJson(RaidFighter attacker, RaidTarget target) => new JsonObject
    {
        ["wire"] = Version,
        ["attacker"] = FighterNode(attacker),
        ["target"] = TargetNode(target),
    }.ToJsonString();

    public static (RaidFighter Attacker, RaidTarget Target) DeclarationFromJson(string json) => Parse(json, "raid declaration", o =>
    {
        Wire(o, "raid declaration");
        return (FighterFrom(Obj(o, "attacker")), TargetFrom(Obj(o, "target")));
    });

    // ---------------------------------------------------------------- ledger (raids.json)

    public static string LedgerToJson(RaidLedger l, long savedAtUnixMs) => new JsonObject
    {
        ["kind"] = "second-crown-raids",
        ["version"] = Version,
        ["savedAtUnixMs"] = savedAtUnixMs,
        ["revision"] = l.Revision,
        ["nextId"] = l.NextId,
        ["targets"] = Arr(l.Targets.Select(TargetNode)),
        ["raids"] = Arr(l.Raids.Select(RecordNode)),
    }.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    public static RaidLedger LedgerFromJson(string json) => Parse(json, "raid ledger", o =>
    {
        if (Str(o, "kind", "") != "second-crown-raids") throw new FormatException("not a raid ledger");
        int v = (int)Long(o, "version", 0);
        if (v < 1 || v > Version) throw new FormatException($"raid ledger version {v} is not supported");
        return new RaidLedger(Long(o, "revision", 1), (int)Long(o, "nextId", 1),
            List(o, "targets").Select(TargetFrom).ToList(), List(o, "raids").Select(RecordFrom).ToList());
    });

    // ---------------------------------------------------------------- pieces

    private static JsonNode FighterNode(RaidFighter f) => new JsonObject
    {
        ["name"] = f.Name, ["att"] = f.AttackLevel, ["str"] = f.StrengthLevel, ["def"] = f.DefenceLevel, ["hp"] = f.MaxHp,
        ["attB"] = f.AttackBonus, ["strB"] = f.StrengthBonus, ["defB"] = f.DefenceBonus, ["speed"] = f.Speed, ["style"] = f.Style.ToString(),
    };

    private static RaidFighter FighterFrom(JsonObject o)
    {
        if (!Enum.TryParse(Str(o, "style", "Attack"), out Style style)) style = Style.Attack;
        return new RaidFighter(Str(o, "name", "Raider"), (int)Long(o, "att", 1), (int)Long(o, "str", 1), (int)Long(o, "def", 1),
            (int)Long(o, "hp", 1), (int)Long(o, "attB", 0), (int)Long(o, "strB", 0), (int)Long(o, "defB", 0),
            (int)Long(o, "speed", 4), style).Sane();
    }

    private static JsonNode TileNode(VisitTile t) => new JsonObject
    {
        ["kind"] = t.Kind, ["row"] = t.Row, ["col"] = t.Col, ["state"] = t.State.ToString(), ["tier"] = t.Tier, ["label"] = t.Label,
    };

    private static VisitTile TileFrom(JsonObject o)
    {
        if (!Enum.TryParse(Str(o, "state", "Ready"), out BuildingState state) || !Enum.IsDefined(state)) state = BuildingState.Ready;
        return new VisitTile(Str(o, "kind"), Math.Clamp((int)Long(o, "row", 0), 0, 5), Math.Clamp((int)Long(o, "col", 0), 0, 5),
            state, Math.Clamp((int)Long(o, "tier", 0), 0, Guild.MaxTier), Str(o, "label", ""));
    }

    private static JsonNode TargetNode(RaidTarget t)
    {
        var o = new JsonObject
        {
            ["kind"] = t.Kind.ToString(), ["id"] = t.Id, ["name"] = t.Name, ["holder"] = t.Holder,
            ["defender"] = FighterNode(t.Defender), ["stores"] = StoresNode(t.Stores),
            ["tiles"] = Arr(t.Tiles.Select(TileNode)), ["revision"] = t.Revision, ["fallen"] = t.Fallen, ["held"] = t.Held,
        };
        if (t.HolderId.Length > 0) o["holderId"] = t.HolderId; // left out when unknown (provinces, old cards)
        return o;
    }

    private static RaidTarget TargetFrom(JsonNode n)
    {
        var o = n.AsObject();
        if (!Enum.TryParse(Str(o, "kind"), out RaidTargetKind kind) || !Enum.IsDefined(kind)) throw new FormatException("raid target has no valid kind");
        string id = Str(o, "id");
        if (id.Length == 0) throw new FormatException("raid target has no id");
        return RaidTarget.Create(kind, id, Str(o, "name", ""), Str(o, "holder", ""), FighterFrom(Obj(o, "defender")),
            StoresFrom(o["stores"]), List(o, "tiles").Select(x => TileFrom(x.AsObject())),
            Long(o, "revision", 1), (int)Long(o, "fallen", 0), (int)Long(o, "held", 0), Str(o, "holderId", ""));
    }

    private static JsonNode ResultNode(RaidResult r) => new JsonObject
    {
        ["outcome"] = r.Outcome.ToString(),
        ["seed"] = r.Seed.ToString(CultureInfo.InvariantCulture), // a ulong does not fit a JSON number safely
        ["exchanges"] = r.Exchanges, ["attackerHits"] = r.AttackerHits, ["defenderHits"] = r.DefenderHits,
        ["attackerHp"] = r.AttackerHpLeft, ["defenderHp"] = r.DefenderHpLeft,
        ["loot"] = StoresNode(r.Loot),
        ["damaged"] = r.Damaged is { } d ? TileNode(d) : null,
        ["replay"] = Arr(r.Replay.Select(l => (JsonNode)new JsonObject { ["at"] = l.AtUnixMs, ["text"] = l.Text })),
        ["endedAtUnixMs"] = r.EndedAtUnixMs,
    };

    private static RaidResult ResultFrom(JsonObject o)
    {
        if (!Enum.TryParse(Str(o, "outcome"), out RaidOutcome outcome) || !Enum.IsDefined(outcome)) throw new FormatException("raid result has no valid outcome");
        ulong.TryParse(Str(o, "seed", "0"), NumberStyles.None, CultureInfo.InvariantCulture, out ulong seed);
        return new RaidResult
        {
            Outcome = outcome, Seed = seed,
            Exchanges = (int)Long(o, "exchanges", 0), AttackerHits = (int)Long(o, "attackerHits", 0), DefenderHits = (int)Long(o, "defenderHits", 0),
            AttackerHpLeft = (int)Long(o, "attackerHp", 0), DefenderHpLeft = (int)Long(o, "defenderHp", 0),
            Loot = StoresFrom(o["loot"]),
            Damaged = o["damaged"] is JsonObject d ? TileFrom(d) : null,
            Replay = List(o, "replay").Select(x => new RaidReplayLine(Long(x.AsObject(), "at", 0), Str(x.AsObject(), "text", ""))).ToList().AsReadOnly(),
            EndedAtUnixMs = Long(o, "endedAtUnixMs", 0),
        };
    }

    private static JsonNode RecordNode(RaidRecord r)
    {
        var o = new JsonObject
        {
            ["id"] = r.Id, ["attackerId"] = r.AttackerId, ["attackerName"] = r.AttackerName, ["attacker"] = FighterNode(r.Attacker),
            ["targetId"] = r.TargetId, ["targetName"] = r.TargetName, ["holder"] = r.TargetHolder, ["kind"] = r.Kind.ToString(),
            ["targetRevision"] = r.TargetRevision, ["declaredAtUnixMs"] = r.DeclaredAtUnixMs, ["arrivesAtUnixMs"] = r.ArrivesAtUnixMs,
            ["status"] = r.Status.ToString(), ["result"] = r.Result is { } res ? ResultNode(res) : null, ["claimed"] = r.LootClaimed,
        };
        if (r.TargetHolderId.Length > 0) o["holderId"] = r.TargetHolderId;
        return o;
    }

    private static RaidRecord RecordFrom(JsonNode n)
    {
        var o = n.AsObject();
        if (!Enum.TryParse(Str(o, "status"), out RaidStatus status) || !Enum.IsDefined(status)) throw new FormatException("raid has no valid status");
        Enum.TryParse(Str(o, "kind", "Province"), out RaidTargetKind kind);
        var result = o["result"] is JsonObject ro ? ResultFrom(ro) : null;
        if (status == RaidStatus.Resolved && result == null) throw new FormatException("a resolved raid has no result");
        return new RaidRecord
        {
            Id = Str(o, "id"), AttackerId = Str(o, "attackerId"), AttackerName = Str(o, "attackerName", ""),
            Attacker = FighterFrom(Obj(o, "attacker")), TargetId = Str(o, "targetId"), TargetName = Str(o, "targetName", ""),
            TargetHolder = Str(o, "holder", ""), TargetHolderId = DefenderMatch.Clean(Str(o, "holderId", "")), Kind = kind, TargetRevision = Long(o, "targetRevision", 1),
            DeclaredAtUnixMs = Long(o, "declaredAtUnixMs", 0), ArrivesAtUnixMs = Long(o, "arrivesAtUnixMs", 0),
            Status = status, Result = result, LootClaimed = o["claimed"]?.GetValue<bool>() ?? false,
        };
    }

    private static JsonNode StoresNode(IReadOnlyDictionary<string, int> stores)
    {
        var o = new JsonObject();
        foreach (var s in Guild.Stores) if (stores.TryGetValue(s, out int v)) o[s] = v;
        return o;
    }

    private static IReadOnlyDictionary<string, int> StoresFrom(JsonNode? n)
    {
        var d = new Dictionary<string, int>();
        if (n is JsonObject o)
            foreach (var s in Guild.Stores)
                if (o[s] is { } v) d[s] = Math.Max(0, v.GetValue<int>());
        return d.AsReadOnly();
    }

    // ---------------------------------------------------------------- json helpers

    private static T Parse<T>(string json, string what, Func<JsonObject, T> read)
    {
        try
        {
            var o = JsonNode.Parse(json)?.AsObject() ?? throw new FormatException($"{what} is empty");
            return read(o);
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or NullReferenceException)
        {
            throw new FormatException($"{what} is not valid: {e.Message}", e);
        }
    }

    private static void Wire(JsonObject o, string what)
    {
        int wire = (int)Long(o, "wire", 0);
        if (wire < 1 || wire > Version) throw new FormatException($"{what} wire {wire} is not supported");
    }

    private static JsonArray Arr(IEnumerable<JsonNode> nodes) => new(nodes.ToArray());
    private static IEnumerable<JsonNode> List(JsonObject o, string key) => (o[key] as JsonArray ?? new JsonArray()).Where(n => n != null).Select(n => n!);
    private static JsonObject Obj(JsonObject o, string key) => o[key] as JsonObject ?? throw new FormatException($"missing {key}");
    private static string Str(JsonObject o, string key, string? fallback = null) =>
        o[key]?.GetValue<string>() ?? fallback ?? throw new FormatException($"missing {key}");
    private static long Long(JsonObject o, string key, long fallback) => o[key]?.GetValue<long>() ?? fallback;
}
