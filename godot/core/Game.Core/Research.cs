using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GameCore;

/// <summary>What one finished research gives (whole numbers; <see cref="Library"/> is an unlock).</summary>
public sealed record ResearchEffect(
    int AttackBonus, int StrengthBonus, int DefenceBonus, int MaxHpBonus, int XpBonusPercent, long OfflineCapBonusMs, bool Library);

/// <summary>
/// One technology. <see cref="Cost"/> is paid from the service's copy of the player's home stores when the research
/// starts; <see cref="DurationMs"/> is wall-clock time on the service clock; <see cref="Needs"/> must be researched
/// (claimed) first.
/// </summary>
public sealed record ResearchTech(
    string Id, string Name, IReadOnlyList<string> Needs, IReadOnlyDictionary<string, long> Cost, long DurationMs,
    ResearchEffect Effect, string Summary)
{
    /// <summary>"60 Food · 40 Wood" in store order.</summary>
    public string CostText => string.Join(" · ", Guild.Stores.Where(Cost.ContainsKey).Select(s => $"{Cost[s].ToString("N0", CultureInfo.InvariantCulture)} {s}"));
}

/// <summary>
/// The research tree, read from <c>research.json</c> (embedded in Game.Core). The Node server reads the very same file
/// (server/researchrules.mjs), so both sides use one set of definitions. Display order = file order.
/// </summary>
public static class ResearchTree
{
    /// <summary>The raw definitions file (for parity checks).</summary>
    public static string Json { get; } = ReadEmbedded();

    public static IReadOnlyList<ResearchTech> Techs { get; } = Parse(Json);

    public static ResearchTech? Find(string? id) => Techs.FirstOrDefault(t => t.Id == id);

    private static string ReadEmbedded()
    {
        using var s = typeof(ResearchTree).Assembly.GetManifestResourceStream("GameCore.research.json")
            ?? throw new InvalidOperationException("research.json is not embedded in Game.Core");
        using var r = new StreamReader(s);
        return r.ReadToEnd();
    }

    /// <summary>Reads a definitions file. Anything malformed throws <see cref="FormatException"/>.</summary>
    public static IReadOnlyList<ResearchTech> Parse(string json)
    {
        try
        {
            var o = JsonNode.Parse(json)?.AsObject() ?? throw new FormatException("research tree is empty");
            if ((o["wire"]?.GetValue<int>() ?? 0) != 1) throw new FormatException("research tree wire must be 1");
            var list = new List<ResearchTech>();
            foreach (var n in o["techs"]?.AsArray() ?? throw new FormatException("research tree has no techs"))
            {
                var t = n?.AsObject() ?? throw new FormatException("empty tech");
                string id = t["id"]?.GetValue<string>() ?? "";
                if (id.Length == 0 || list.Any(x => x.Id == id)) throw new FormatException($"bad or repeated tech id '{id}'");
                var needs = (t["needs"]?.AsArray() ?? new JsonArray()).Select(x => x?.GetValue<string>() ?? "").ToList();
                foreach (var need in needs)
                    if (list.All(x => x.Id != need)) throw new FormatException($"{id} needs '{need}', which must come earlier");
                var cost = new Dictionary<string, long>();
                foreach (var (k, v) in t["cost"]?.AsObject() ?? new JsonObject())
                {
                    if (!Guild.Stores.Contains(k)) throw new FormatException($"{id} costs an unknown store '{k}'");
                    long amount = v?.GetValue<long>() ?? 0;
                    if (amount <= 0) throw new FormatException($"{id} cost {k} must be positive");
                    cost[k] = amount;
                }
                long duration = t["durationMs"]?.GetValue<long>() ?? 0;
                if (duration <= 0) throw new FormatException($"{id} needs a positive durationMs");
                var e = t["effect"]?.AsObject() ?? new JsonObject();
                int I(string key) => e[key]?.GetValue<int>() ?? 0;
                var effect = new ResearchEffect(I("attackBonus"), I("strengthBonus"), I("defenceBonus"), I("maxHpBonus"),
                    I("xpBonusPercent"), e["offlineCapBonusMs"]?.GetValue<long>() ?? 0, e["library"]?.GetValue<bool>() ?? false);
                list.Add(new ResearchTech(id, t["name"]?.GetValue<string>() ?? id, needs, cost, duration, effect,
                    t["summary"]?.GetValue<string>() ?? ""));
            }
            return list;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            throw new FormatException($"research tree is not valid: {e.Message}", e);
        }
    }
}

/// <summary>Where one tech stands for one player.</summary>
public enum ResearchStatus
{
    /// <summary>A prerequisite is not researched yet.</summary>
    Locked,
    /// <summary>Can be started (if the stores cover the cost and nothing else is under way).</summary>
    Available,
    /// <summary>Under way: finishes at <see cref="ResearchActive.FinishesAtUnixMs"/> on the service clock.</summary>
    Researching,
    /// <summary>Finished on the service clock, waiting for the claim.</summary>
    Ready,
    /// <summary>Claimed: its effect applies.</summary>
    Done,
}

/// <summary>The research under way. Both times come from the service clock (Unix ms); the client never sends one.</summary>
public sealed record ResearchActive(string TechId, long StartedAtUnixMs, long FinishesAtUnixMs)
{
    public bool Done(long nowUnixMs) => nowUnixMs >= FinishesAtUnixMs;
    public long LeftMs(long nowUnixMs) => Math.Max(0, FinishesAtUnixMs - nowUnixMs);
    /// <summary>0…1000 of the way through.</summary>
    public long Permille(long nowUnixMs) => Math.Clamp(1000 * (nowUnixMs - StartedAtUnixMs) / Math.Max(1, FinishesAtUnixMs - StartedAtUnixMs), 0, 1000);
}

/// <summary>
/// One player's research: what is claimed (<see cref="Completed"/>, tree order) and what is under way
/// (<see cref="Active"/>, at most one). The rules are the same on the Node server (server/researchrules.mjs), message
/// for message. Pure: the caller passes the service clock; stores are checked with <see cref="Shortfall"/>.
/// </summary>
public sealed class ResearchProgress
{
    private readonly HashSet<string> _done = new();

    public ResearchActive? Active { get; private set; }

    /// <summary>Claimed techs, in tree order.</summary>
    public IReadOnlyList<string> Completed => ResearchTree.Techs.Where(t => _done.Contains(t.Id)).Select(t => t.Id).ToList();

    public bool IsDone(string id) => _done.Contains(id);

    public ResearchProgress Clone()
    {
        var c = new ResearchProgress { Active = Active };
        c._done.UnionWith(_done);
        return c;
    }

    public ResearchStatus Status(string id, long nowUnixMs)
    {
        if (_done.Contains(id)) return ResearchStatus.Done;
        if (Active?.TechId == id) return Active.Done(nowUnixMs) ? ResearchStatus.Ready : ResearchStatus.Researching;
        var t = ResearchTree.Find(id);
        return t != null && t.Needs.All(_done.Contains) ? ResearchStatus.Available : ResearchStatus.Locked;
    }

    /// <summary>Why <paramref name="id"/> cannot start now, before stores are checked (null = it can).</summary>
    public string? CanStart(string? id, long nowUnixMs)
    {
        if (ResearchTree.Find(id) is not { } t) return "No such research";
        if (_done.Contains(t.Id)) return $"{t.Name} is already researched";
        if (Active is { } a)
        {
            string name = ResearchTree.Find(a.TechId)?.Name ?? a.TechId;
            if (a.TechId == t.Id) return $"{t.Name} is already under way";
            return a.Done(nowUnixMs) ? $"Claim {name} first" : $"{name} is still under way";
        }
        var missing = t.Needs.Where(n => !_done.Contains(n)).Select(n => ResearchTree.Find(n)?.Name ?? n).ToList();
        return missing.Count > 0 ? $"Needs {string.Join(" and ", missing)}" : null;
    }

    /// <summary>
    /// Why the stores cannot pay for <paramref name="t"/> (null = they can). <paramref name="stores"/> null = the
    /// service has no copy yet. Same text as the Node server.
    /// </summary>
    public static string? Shortfall(IReadOnlyDictionary<string, long>? stores, ResearchTech t, out string? shortStore)
    {
        shortStore = null;
        if (stores == null) return "The server has no record of your stores yet. Wait a moment for the store sync and retry.";
        foreach (var s in Guild.Stores)
        {
            if (!t.Cost.TryGetValue(s, out long need)) continue;
            long have = stores.TryGetValue(s, out long h) ? h : 0;
            if (have >= need) continue;
            shortStore = s;
            return $"Not enough {s} on the server: you have {N(have)}, {t.Name} needs {N(need)}. Nothing changed.";
        }
        return null;
    }

    /// <summary>Starts a research (the caller has checked <see cref="CanStart"/> and paid). Returns the Ok message.</summary>
    public string Start(string id, long nowUnixMs)
    {
        var t = ResearchTree.Find(id) ?? throw new ArgumentException($"no research {id}");
        Active = new ResearchActive(t.Id, nowUnixMs, nowUnixMs + t.DurationMs);
        return $"{t.Name} started · ready in {WallTimer.Countdown(t.DurationMs)}";
    }

    /// <summary>Why <paramref name="id"/> cannot be claimed now (null = it can).</summary>
    public string? CanClaim(string? id, long nowUnixMs)
    {
        if (ResearchTree.Find(id) is not { } t) return "No such research";
        if (_done.Contains(t.Id)) return $"{t.Name} is already researched";
        if (Active?.TechId != t.Id) return $"{t.Name} is not under way";
        return Active.Done(nowUnixMs) ? null : $"{t.Name} finishes in {WallTimer.Countdown(Active.LeftMs(nowUnixMs))}";
    }

    /// <summary>Claims the finished research (the caller has checked <see cref="CanClaim"/>). Returns the Ok message.</summary>
    public string Claim(string id)
    {
        var t = ResearchTree.Find(id) ?? throw new ArgumentException($"no research {id}");
        _done.Add(t.Id);
        Active = null;
        return $"{t.Name} researched · {t.Summary}";
    }

    /// <summary>What the claimed research gives the hero (added with <see cref="KingdomModifierSnapshot.WithResearch"/>).</summary>
    public KingdomModifierSnapshot Snapshot()
    {
        int att = 0, str = 0, def = 0, hp = 0, xp = 0;
        long cap = 0;
        bool library = false;
        foreach (var t in ResearchTree.Techs.Where(t => _done.Contains(t.Id)))
        {
            att += t.Effect.AttackBonus;
            str += t.Effect.StrengthBonus;
            def += t.Effect.DefenceBonus;
            hp += t.Effect.MaxHpBonus;
            xp += t.Effect.XpBonusPercent;
            cap += t.Effect.OfflineCapBonusMs;
            library |= t.Effect.Library;
        }
        return new KingdomModifierSnapshot
        {
            AttackBonus = Math.Min(att, KingdomModifierSnapshot.MaxStatBonus),
            StrengthBonus = Math.Min(str, KingdomModifierSnapshot.MaxStatBonus),
            DefenceBonus = Math.Min(def, KingdomModifierSnapshot.MaxStatBonus),
            MaxHpBonus = Math.Min(hp, KingdomModifierSnapshot.MaxHpBonusCap),
            XpBonusPercent = Math.Min(xp, KingdomModifierSnapshot.MaxXpBonusPercent),
            OfflineCapBonusMs = Math.Min(cap, KingdomModifierSnapshot.MaxOfflineCapBonusMs),
            Library = library,
        };
    }

    // ---------------------------------------------------------------- JSON (wire and save share one shape)

    /// <summary>{ "completed": ["field_drills"], "active": { "id", "startedAtUnixMs", "finishesAtUnixMs" } | null }</summary>
    public JsonObject ToJsonObject() => new()
    {
        ["completed"] = new JsonArray(Completed.Select(c => (JsonNode)JsonValue.Create(c)!).ToArray()),
        ["active"] = Active == null ? null : new JsonObject
        {
            ["id"] = Active.TechId,
            ["startedAtUnixMs"] = Active.StartedAtUnixMs,
            ["finishesAtUnixMs"] = Active.FinishesAtUnixMs,
        },
    };

    /// <summary>Reads <see cref="ToJsonObject"/>. Unknown tech ids are dropped (a newer tree); bad shapes throw FormatException.</summary>
    public static ResearchProgress FromJsonObject(JsonObject? o)
    {
        var p = new ResearchProgress();
        if (o == null) return p;
        try
        {
            foreach (var n in o["completed"]?.AsArray() ?? new JsonArray())
            {
                string id = n?.GetValue<string>() ?? throw new FormatException("empty completed entry");
                if (ResearchTree.Find(id) != null) p._done.Add(id);
            }
            if (o["active"] is JsonObject a)
            {
                string id = a["id"]?.GetValue<string>() ?? "";
                long start = a["startedAtUnixMs"]?.GetValue<long>() ?? 0, end = a["finishesAtUnixMs"]?.GetValue<long>() ?? 0;
                if (start <= 0 || end < start) throw new FormatException("research times are not valid");
                if (ResearchTree.Find(id) != null && !p._done.Contains(id)) p.Active = new ResearchActive(id, start, end);
            }
            return p;
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException)
        {
            throw new FormatException($"research progress is not valid: {e.Message}", e);
        }
    }

    private static string N(long v) => v.ToString("N0", CultureInfo.InvariantCulture);
}
