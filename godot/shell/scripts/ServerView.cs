using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.Json.Nodes;

namespace SecondCrownShell;

public sealed record Tech(string Id, string Name, string[] Needs, (string store, int amount)[] Cost, long DurationMs, string Summary);

/// <summary>
/// The six techs, read from <c>godot/core/Game.Core/research.json</c> (embedded at build time, see the .csproj).
/// Display only: the server checks prerequisites, cost and timing.
/// </summary>
public static class ResearchTree
{
    public static IReadOnlyList<Tech> Techs { get; } = Load();

    public static Tech Find(string id) => Techs.FirstOrDefault(t => t.Id == id);

    private static List<Tech> Load()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("research.json")
            ?? throw new InvalidOperationException("research.json is not embedded; check SecondCrownShell.csproj.");
        using var reader = new StreamReader(stream);
        var root = JsonNode.Parse(reader.ReadToEnd())!.AsObject();
        var list = new List<Tech>();
        foreach (var node in root["techs"]!.AsArray())
        {
            var o = node!.AsObject();
            var needs = o["needs"]!.AsArray().Select(n => n!.GetValue<string>()).ToArray();
            var cost = o["cost"]!.AsObject().Select(kv => (kv.Key, kv.Value!.GetValue<int>())).ToArray();
            list.Add(new Tech(o["id"]!.GetValue<string>(), o["name"]!.GetValue<string>(), needs, cost,
                o["durationMs"]!.GetValue<long>(), o["summary"]!.GetValue<string>()));
        }
        return list;
    }
}

/// <summary>
/// The last confirmed stores, research progress and server clock for the signed-in account.
/// </summary>
public sealed class ServerView
{
    public static readonly string[] StoreNames = { "Food", "Wood", "Stone", "Gold" };

    /// <summary>Null until the server has a store copy for this account.</summary>
    public IReadOnlyDictionary<string, long> Stores { get; private set; }
    public IReadOnlySet<string> Completed { get; private set; } = new HashSet<string>();
    public string ActiveId { get; private set; }
    public long ActiveStartedMs { get; private set; }
    public long ActiveFinishesMs { get; private set; }
    /// <summary>Server time of the last confirmed reply (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    private long _confirmedAtTick;

    public bool HasView => ConfirmedAtMs > 0;

    public long ServerNowMs => ConfirmedAtMs + (long)Godot.Time.GetTicksMsec() - _confirmedAtTick;

    public long RemainingMs => ActiveId == null ? 0 : Math.Max(0, ActiveFinishesMs - ServerNowMs);

    public long Have(string store) => Stores != null && Stores.TryGetValue(store, out var v) ? v : 0;

    /// <summary>Validates the complete research snapshot and the requested action before replacing the view.</summary>
    public bool Apply(ApiResult result, string path, string tech)
    {
        var reply = result.Body;
        long server = ShellApi.Long(reply, "serverUnixMs");
        if (!result.IsOk || ShellApi.Long(reply, "wire") != ShellApi.WireVersion ||
            reply?["persisted"] is not JsonValue persisted || !persisted.TryGetValue<bool>(out var saved) || !saved ||
            server <= 0 || server > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
            reply["research"] is not JsonObject research || research["completed"] is not JsonArray done ||
            !research.ContainsKey("active")) return false;

        var completed = new HashSet<string>();
        foreach (var node in done)
        {
            if (node is not JsonValue value || !value.TryGetValue<string>(out var id) || string.IsNullOrWhiteSpace(id))
                return false;
            completed.Add(id);
        }

        string activeId = null;
        long started = 0, finishes = 0;
        if (research["active"] != null)
        {
            if (research["active"] is not JsonObject active) return false;
            activeId = ShellApi.Str(active, "id");
            started = ShellApi.Long(active, "startedAtUnixMs");
            finishes = ShellApi.Long(active, "finishesAtUnixMs");
            if (string.IsNullOrWhiteSpace(activeId) || completed.Contains(activeId) || started <= 0 ||
                finishes <= started || finishes > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds())
                return false;
        }

        Dictionary<string, long> stores = null;
        if (reply.ContainsKey("stores"))
        {
            if (reply["stores"] is not JsonObject balances) return false;
            stores = new Dictionary<string, long>();
            foreach (var name in StoreNames)
            {
                long amount = ShellApi.Long(balances, name, fallback: -1);
                if (amount < 0 || amount > int.MaxValue) return false;
                stores[name] = amount;
            }
        }
        bool confirmed = path switch
        {
            "/api/research/fetch" => true,
            "/api/research/start" => tech != null && activeId == tech && stores != null,
            "/api/research/claim" => tech != null && ShellApi.Str(reply, "claimed") == tech && completed.Contains(tech),
            _ => false,
        };
        if (!confirmed) return false;

        ConfirmedAtMs = server;
        _confirmedAtTick = (long)Godot.Time.GetTicksMsec();
        Stores = stores;
        Completed = completed;
        ActiveId = activeId;
        ActiveStartedMs = started;
        ActiveFinishesMs = finishes;
        return true;
    }
}
