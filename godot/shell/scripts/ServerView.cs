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
/// The last view the server confirmed: home stores, research progress and the server clock. Only a reply that carries
/// a "research" block and a server time replaces it; failures keep the old view.
/// </summary>
public sealed class ServerView
{
    public static readonly string[] StoreNames = { "Food", "Wood", "Stone", "Gold" };

    /// <summary>Null until the server has a store copy for this account.</summary>
    public Dictionary<string, long> Stores { get; private set; }
    public HashSet<string> Completed { get; } = new();
    public string ActiveId { get; private set; }
    public long ActiveStartedMs { get; private set; }
    public long ActiveFinishesMs { get; private set; }
    /// <summary>Server time of the last confirmed reply (0 = never).</summary>
    public long ConfirmedAtMs { get; private set; }
    /// <summary>server clock − local clock, measured when the last reply arrived.</summary>
    public long ClockOffsetMs { get; private set; }

    public bool HasView => ConfirmedAtMs > 0;

    public long ServerNowMs => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() + ClockOffsetMs;

    public long RemainingMs => ActiveId == null ? 0 : Math.Max(0, ActiveFinishesMs - ServerNowMs);

    public long Have(string store) => Stores != null && Stores.TryGetValue(store, out var v) ? v : 0;

    /// <summary>Takes a ResearchWire reply. Returns false (and changes nothing) when it carries no confirmed view.</summary>
    public bool Apply(JsonObject reply)
    {
        long server = ShellApi.Long(reply, "serverUnixMs");
        if (server <= 0 || reply?["research"] is not JsonObject research) return false;
        ConfirmedAtMs = server;
        ClockOffsetMs = server - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

        Completed.Clear();
        if (research["completed"] is JsonArray done)
            foreach (var n in done)
                if (n is JsonValue v && v.TryGetValue<string>(out var id)) Completed.Add(id);

        ActiveId = null;
        if (research["active"] is JsonObject a && ShellApi.Str(a, "id") is { } activeId)
        {
            ActiveId = activeId;
            ActiveStartedMs = ShellApi.Long(a, "startedAtUnixMs");
            ActiveFinishesMs = ShellApi.Long(a, "finishesAtUnixMs");
        }

        if (reply["stores"] is JsonObject s)
        {
            Stores = new Dictionary<string, long>();
            foreach (var name in StoreNames) Stores[name] = ShellApi.Long(s, name);
        }
        return true;
    }
}
