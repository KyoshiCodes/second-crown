using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;

namespace GameCore;

/// <summary>
/// One side of a raid, as plain combat numbers: the same inputs the hero's own fight reads (skill levels, the trained
/// style's +3, gear + kingdom bonuses, max HP and weapon speed in ticks). A copy, never a live hero: the attacker is
/// frozen when the raid is declared, so later play cannot change a raid already marching.
/// </summary>
public sealed record RaidFighter(
    string Name, int AttackLevel, int StrengthLevel, int DefenceLevel, int MaxHp,
    int AttackBonus, int StrengthBonus, int DefenceBonus, int Speed, Style Style)
{
    public const int MaxLevel = 99, MaxBonus = 300, MaxHpCap = 999, MinSpeed = 2, MaxSpeed = 8;

    public int EffectiveAttack => AttackLevel + 8 + (Style == Style.Attack ? CombatRules.StyleBoost : 0);
    public int EffectiveStrength => StrengthLevel + 8 + (Style == Style.Strength ? CombatRules.StyleBoost : 0);
    public int EffectiveDefence => DefenceLevel + 8 + (Style == Style.Defence ? CombatRules.StyleBoost : 0);
    public int MaxHit => CombatRules.MaxHit(EffectiveStrength, StrengthBonus);
    public long AttackRoll => CombatRules.Roll(EffectiveAttack, AttackBonus);
    public long DefenceRoll => CombatRules.Roll(EffectiveDefence, DefenceBonus);

    /// <summary>Per-mille chance that this fighter's swing lands on <paramref name="other"/> (the hero's formula).</summary>
    public int HitChanceOn(RaidFighter other) => CombatRules.HitChancePermille(AttackRoll, other.DefenceRoll);

    /// <summary>A short strength line ("Atk 12 · Str 10 · Def 9 · 34 HP").</summary>
    public string Line => $"Atk {AttackLevel} · Str {StrengthLevel} · Def {DefenceLevel} · {MaxHp} HP";

    /// <summary>
    /// The hero's combat numbers right now: skill levels, gear + kingdom (and guild) bonuses, max HP, weapon speed and
    /// style. Reads the hero; never changes it.
    /// </summary>
    public static RaidFighter FromHero(string name, Hero h) => new RaidFighter(
        name, h.Skills.Level(SkillId.Attack), h.Skills.Level(SkillId.Strength), h.Skills.Level(SkillId.Defence), h.MaxHp,
        h.AttackBonus, h.StrengthBonus, h.DefenceBonus, h.Gear.Speed, h.Style).Sane();

    /// <summary>
    /// A garrison captain for a hold with no hero on record: every skill at <paramref name="level"/>, the hold's kingdom
    /// bonuses, +1 Defence per unit standing there (capped), HP from the same base as a hero, Defence style.
    /// </summary>
    public static RaidFighter Garrison(string name, int level, KingdomModifierSnapshot? kingdom, int units = 0)
    {
        var k = kingdom ?? KingdomModifierSnapshot.None;
        level = Math.Clamp(level, 1, MaxLevel);
        return new RaidFighter(name, level, level, level, Hero.BaseHp + Hero.HpPerVitality * level + k.MaxHpBonus,
            k.AttackBonus, k.StrengthBonus, k.DefenceBonus + Math.Clamp(units, 0, 10), 5, Style.Defence).Sane();
    }

    /// <summary>Clamps every number into range (a service never trusts a client's numbers as they come).</summary>
    public RaidFighter Sane() => this with
    {
        Name = string.IsNullOrWhiteSpace(Name) ? "Raider" : Name.Trim().Length > 32 ? Name.Trim()[..32] : Name.Trim(),
        AttackLevel = Math.Clamp(AttackLevel, 1, MaxLevel),
        StrengthLevel = Math.Clamp(StrengthLevel, 1, MaxLevel),
        DefenceLevel = Math.Clamp(DefenceLevel, 1, MaxLevel),
        MaxHp = Math.Clamp(MaxHp, 1, MaxHpCap),
        AttackBonus = Math.Clamp(AttackBonus, -MaxBonus, MaxBonus),
        StrengthBonus = Math.Clamp(StrengthBonus, -MaxBonus, MaxBonus),
        DefenceBonus = Math.Clamp(DefenceBonus, -MaxBonus, MaxBonus),
        Speed = Math.Clamp(Speed, MinSpeed, MaxSpeed),
        Style = Enum.IsDefined(Style) ? Style : Style.Attack,
    };
}

/// <summary>What a raid is aimed at.</summary>
public enum RaidTargetKind
{
    /// <summary>A province held by another guild or house; the service owns it.</summary>
    Province,
    /// <summary>Someone's kingdom snapshot (a visit card or save). The snapshot itself is never changed; the service
    /// keeps the raided state of that hold in its own ledger.</summary>
    Snapshot,
}

/// <summary>
/// A raid target as the service holds it (read-only for clients). <see cref="Revision"/> goes up each time a confirmed
/// raid changes it. <see cref="Stores"/> is what a raid can carry off; <see cref="Tiles"/> show any damage.
/// </summary>
public sealed record RaidTarget
{
    public RaidTargetKind Kind { get; init; }
    /// <summary>Stable key ("province:greywater", "snap:1a2b…").</summary>
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    /// <summary>Who holds it ("the Ashen Banner", or the snapshot's owner).</summary>
    public string Holder { get; init; } = "";
    /// <summary>The snapshot owner's account id from the visit card ("" for provinces and old cards without one).</summary>
    public string HolderId { get; init; } = "";
    public RaidFighter Defender { get; init; } = RaidFighter.Garrison("Garrison", 1, null);
    public IReadOnlyDictionary<string, int> Stores { get; init; } = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>());
    public IReadOnlyList<VisitTile> Tiles { get; init; } = Array.Empty<VisitTile>();
    public long Revision { get; init; }
    /// <summary>Raids this target has suffered / turned back (service record).</summary>
    public int Fallen { get; init; }
    public int Held { get; init; }

    public static RaidTarget Create(RaidTargetKind kind, string id, string name, string holder, RaidFighter defender,
        IReadOnlyDictionary<string, int>? stores, IEnumerable<VisitTile>? tiles,
        long revision = 1, int fallen = 0, int held = 0, string holderId = "") => new()
    {
        Kind = kind,
        Id = id,
        Name = string.IsNullOrWhiteSpace(name) ? "Unknown hold" : name.Trim(),
        Holder = string.IsNullOrWhiteSpace(holder) ? "Unknown" : holder.Trim(),
        HolderId = kind == RaidTargetKind.Snapshot ? DefenderMatch.Clean(holderId) : "",
        Defender = defender.Sane(),
        Stores = new ReadOnlyDictionary<string, int>(Guild.Stores.ToDictionary(s => s,
            s => Math.Max(0, stores != null && stores.TryGetValue(s, out int v) ? v : 0))),
        Tiles = new ReadOnlyCollection<VisitTile>((tiles ?? Array.Empty<VisitTile>()).ToList()),
        Revision = Math.Max(1, revision),
        Fallen = Math.Max(0, fallen),
        Held = Math.Max(0, held),
    };

    /// <summary>
    /// The raid target for a visited snapshot. The key comes from the owner, the source and the save time, so the same
    /// card always names the same hold (the account id is not part of the key, so old and new cards keep their keys).
    /// The defender is the saved hero when there is one, else a garrison sized by the hold's units. The holder's
    /// account id (<see cref="KingdomVisit.OwnerId"/>) rides along for the defender notice. The snapshot is only read.
    /// </summary>
    public static RaidTarget FromVisit(KingdomVisit v)
    {
        string id = "snap:" + RaidRules.Hash($"{v.Owner}|{v.Source}|{v.LastActiveUnixMs}").ToString("x16");
        var defender = v.Hero?.Fighter is { } f ? f with { Name = v.Owner }
            : RaidFighter.Garrison($"{v.Owner}'s garrison", 4 + 2 * v.Units.Count, v.Modifiers, v.Units.Count);
        return Create(RaidTargetKind.Snapshot, id, $"{v.Owner}'s hold", v.Owner, defender, v.Stores, v.Tiles, holderId: v.OwnerId);
    }
}

/// <summary>One line of a raid replay, at its wall-clock moment on the service clock.</summary>
public readonly record struct RaidReplayLine(long AtUnixMs, string Text);

public enum RaidOutcome
{
    /// <summary>The raiders broke the defender: loot taken, one building damaged.</summary>
    Victory,
    /// <summary>The defender held (the raiders fell, or the fight ran out of time).</summary>
    Repelled,
}

/// <summary>
/// A resolved raid. Every field follows from the inputs to <see cref="RaidRules.Resolve"/>: the same attacker,
/// defender, target revision and timestamps always give the same result on every machine.
/// </summary>
public sealed record RaidResult
{
    public RaidOutcome Outcome { get; init; }
    public ulong Seed { get; init; }
    public int Exchanges { get; init; }
    public int AttackerHits { get; init; }
    public int DefenderHits { get; init; }
    public int AttackerHpLeft { get; init; }
    public int DefenderHpLeft { get; init; }
    /// <summary>What the raiders carried off (Victory only; empty otherwise).</summary>
    public IReadOnlyDictionary<string, int> Loot { get; init; } = new ReadOnlyDictionary<string, int>(new Dictionary<string, int>());
    /// <summary>The building the raid damaged, as it stands after the raid (null = none).</summary>
    public VisitTile? Damaged { get; init; }
    public IReadOnlyList<RaidReplayLine> Replay { get; init; } = Array.Empty<RaidReplayLine>();
    /// <summary>When the last blow fell (service clock).</summary>
    public long EndedAtUnixMs { get; init; }

    public bool Victory => Outcome == RaidOutcome.Victory;
    public int LootTotal => Loot.Values.Sum();

    /// <summary>"Victory · 14 exchanges · +32 Food +20 Wood" / "Repelled · 18 exchanges".</summary>
    public string Summary
    {
        get
        {
            string loot = Loot.Count == 0 ? "" : " · " + string.Join(" ", Guild.Stores.Where(s => Loot.TryGetValue(s, out int v) && v > 0).Select(s => $"+{Loot[s]} {s}"));
            return $"{(Victory ? "Victory" : "Repelled")} · {Exchanges} exchanges{loot}";
        }
    }
}

/// <summary>
/// The raid rules. Pure and deterministic: no clock, no I/O. The fight is the hero's own maths (hit chance from attack
/// and defence rolls, a max hit from strength, weapon speed in 0.6 s ticks), run tick by tick on a seeded
/// <see cref="Rng"/> whose seed is a stable hash (FNV-1a) of who raids, what, the target's revision and when.
/// </summary>
public static class RaidRules
{
    /// <summary>The raiding party marches this long before the fight is resolved (service clock).</summary>
    public const long MarchMs = 30_000;
    /// <summary>A raider must wait this long before raiding the same target again.</summary>
    public const long CooldownMs = 5 * 60_000;
    /// <summary>A fight lasts at most this many ticks; if both still stand, the defender holds.</summary>
    public const int MaxTicks = 150;
    /// <summary>A victory carries off this share of each store, capped per store.</summary>
    public const int LootPercent = 12, LootCapPerStore = 250;
    /// <summary>Lines kept in a replay (the opening, the turning points and the end).</summary>
    public const int ReplayLines = 9;

    /// <summary>FNV-1a 64 over UTF-8 (string.GetHashCode is randomised per process, so never use it for a seed).</summary>
    public static ulong Hash(string text)
    {
        ulong h = 0xcbf29ce484222325UL;
        foreach (byte b in Encoding.UTF8.GetBytes(text))
        {
            h ^= b;
            h *= 0x100000001b3UL;
        }
        return h;
    }

    public static ulong Seed(string attackerId, string targetId, long targetRevision, long declaredAtUnixMs) =>
        Hash($"raid|{attackerId}|{targetId}|{targetRevision}|{declaredAtUnixMs}");

    /// <summary>
    /// Resolves a raid that set out at <paramref name="declaredAtUnixMs"/> and reached the target at
    /// <paramref name="arrivesAtUnixMs"/>. The raiders swing first on a shared tick (as the hero does). Victory
    /// takes <see cref="LootPercent"/>% of each store (capped) and wears one building down one step.
    /// </summary>
    public static RaidResult Resolve(string attackerId, RaidFighter attacker, RaidTarget target,
        long declaredAtUnixMs, long arrivesAtUnixMs)
    {
        attacker = attacker.Sane();
        var defender = target.Defender.Sane();
        ulong seed = Seed(attackerId, target.Id, target.Revision, declaredAtUnixMs);
        var rng = new Rng(seed);
        int aHp = attacker.MaxHp, dHp = defender.MaxHp;
        int aWait = 1, dWait = Math.Max(1, defender.Speed / 2); // raiders strike first; the garrison is a beat behind
        int aChance = attacker.HitChanceOn(defender), dChance = defender.HitChanceOn(attacker);
        int exchanges = 0, aHits = 0, dHits = 0;
        bool aHalf = false, dHalf = false;
        var notable = new List<(int Tick, string Text, int Rank)>();
        int tick = 0;
        for (tick = 1; tick <= MaxTicks && aHp > 0 && dHp > 0; tick++)
        {
            if (--aWait <= 0)
            {
                aWait = attacker.Speed;
                exchanges++;
                if (rng.Chance(aChance))
                {
                    int dmg = Math.Min(rng.Range(1, attacker.MaxHit), dHp);
                    dHp -= dmg;
                    if (aHits++ == 0) notable.Add((tick, $"{attacker.Name} draws first blood: {dmg} damage.", 1));
                    if (!dHalf && dHp * 2 <= defender.MaxHp && dHp > 0)
                    {
                        dHalf = true;
                        notable.Add((tick, $"{defender.Name} is down to {dHp}/{defender.MaxHp} HP.", 2));
                    }
                    if (dHp <= 0)
                    {
                        notable.Add((tick, $"{attacker.Name} breaks {defender.Name} with a {dmg}-point blow.", 0));
                        break;
                    }
                }
            }
            if (--dWait <= 0)
            {
                dWait = defender.Speed;
                exchanges++;
                if (rng.Chance(dChance))
                {
                    int dmg = Math.Min(rng.Range(1, defender.MaxHit), aHp);
                    aHp -= dmg;
                    if (dHits++ == 0) notable.Add((tick, $"{defender.Name} strikes back: {dmg} damage.", 1));
                    if (!aHalf && aHp * 2 <= attacker.MaxHp && aHp > 0)
                    {
                        aHalf = true;
                        notable.Add((tick, $"{attacker.Name} is down to {aHp}/{attacker.MaxHp} HP.", 2));
                    }
                    if (aHp <= 0)
                    {
                        notable.Add((tick, $"{defender.Name} drives the raiders off; {attacker.Name} falls back.", 0));
                        break;
                    }
                }
            }
        }
        int lastTick = Math.Min(tick, MaxTicks);
        bool victory = dHp <= 0;
        if (!victory && aHp > 0) notable.Add((lastTick, $"Night falls with both sides standing; {defender.Name} holds.", 0));

        var loot = new Dictionary<string, int>();
        VisitTile? damaged = null;
        if (victory)
        {
            foreach (var s in Guild.Stores)
            {
                int have = target.Stores.TryGetValue(s, out int v) ? v : 0;
                int take = Math.Min(have * LootPercent / 100, LootCapPerStore);
                if (take > 0) loot[s] = take;
            }
            var candidates = target.Tiles.Where(t => t.State is BuildingState.Ready or BuildingState.Worn && Wearable(t.Kind)).ToList();
            if (candidates.Count > 0)
            {
                var hit = candidates[rng.Next(candidates.Count)];
                damaged = hit with { State = hit.State == BuildingState.Ready ? BuildingState.Worn : BuildingState.Damaged };
            }
        }

        long At(int t) => arrivesAtUnixMs + (long)t * Hero.TickMs;
        var replay = new List<RaidReplayLine>
        {
            new(declaredAtUnixMs, $"{attacker.Name} declares a raid on {target.Name} ({target.Holder})."),
            new(arrivesAtUnixMs, $"The raiders reach the walls: {attacker.Line} against {defender.Name}, {defender.Line}."),
        };
        // Keep the turning points in order: the ending always, then first blood and the half-way marks while room lasts.
        var keep = notable.OrderBy(n => n.Rank).Take(ReplayLines - 3).OrderBy(n => n.Tick).ThenBy(n => n.Rank == 0 ? 1 : 0);
        foreach (var n in keep) replay.Add(new RaidReplayLine(At(n.Tick), n.Text));
        string spoils = victory
            ? (loot.Count == 0 ? "The stores are bare." : "Carried off: " + string.Join(", ", Guild.Stores.Where(loot.ContainsKey).Select(s => $"{loot[s]} {s}")) + ".")
              + (damaged is { } d ? $" {Label(d)} is left {(d.State == BuildingState.Damaged ? "damaged" : "worn")}." : "")
            : "Nothing is taken.";
        replay.Add(new RaidReplayLine(At(lastTick), $"{(victory ? "Victory" : "Repelled")} after {exchanges} exchanges. {spoils}"));

        return new RaidResult
        {
            Outcome = victory ? RaidOutcome.Victory : RaidOutcome.Repelled,
            Seed = seed,
            Exchanges = exchanges,
            AttackerHits = aHits,
            DefenderHits = dHits,
            AttackerHpLeft = aHp,
            DefenderHpLeft = Math.Max(0, dHp),
            Loot = new ReadOnlyDictionary<string, int>(loot),
            Damaged = damaged,
            Replay = new ReadOnlyCollection<RaidReplayLine>(replay),
            EndedAtUnixMs = At(lastTick),
        };
    }

    /// <summary>
    /// The target after a confirmed raid: stores less the loot, the damaged tile replaced, revision + 1. A repelled raid
    /// only counts the defence. Only the service calls this, and only when it confirms the result.
    /// </summary>
    public static RaidTarget Apply(RaidTarget t, RaidResult r)
    {
        if (!r.Victory) return t with { Revision = t.Revision + 1, Held = t.Held + 1 };
        var stores = t.Stores.ToDictionary(kv => kv.Key, kv => Math.Max(0, kv.Value - (r.Loot.TryGetValue(kv.Key, out int v) ? v : 0)));
        var tiles = t.Tiles.Select(x => r.Damaged is { } d && x.Row == d.Row && x.Col == d.Col ? d : x).ToList();
        return RaidTarget.Create(t.Kind, t.Id, t.Name, t.Holder, t.Defender, stores, tiles, t.Revision + 1, t.Fallen + 1, t.Held, t.HolderId);
    }

    /// <summary>Only buildings take raid damage (groves, meadows and fields do not).</summary>
    private static bool Wearable(string kind) => kind is not ("Grove" or "Meadow" or "Field" or "Road" or "");

    /// <summary>A tile's display name: its label, else the kind with spaces ("LumberCamp" → "Lumber Camp").</summary>
    public static string Label(VisitTile t)
    {
        if (!string.IsNullOrEmpty(t.Label)) return t.Label;
        string kind = t.Kind == "WallsCorner" ? "Walls" : t.Kind ?? "";
        var sb = new StringBuilder();
        for (int i = 0; i < kind.Length; i++)
        {
            if (i > 0 && char.IsUpper(kind[i]) && !char.IsUpper(kind[i - 1])) sb.Append(' ');
            sb.Append(kind[i]);
        }
        return sb.ToString();
    }
}

/// <summary>
/// Who a raid on a snapshot hold is addressed to (the same rule as server/notices.mjs addressedTo). A hold with an
/// account id matches only that id, so two players with the same display name never get each other's notices. A hold
/// without one (an old visit card) falls back to its display name, compared without case; "Unknown" matches nobody.
/// </summary>
public static class DefenderMatch
{
    public const int MaxAccountId = 64;

    /// <summary>An account id as stored: trimmed, at most <see cref="MaxAccountId"/> characters, "" when missing.</summary>
    public static string Clean(string? id)
    {
        string t = (id ?? "").Trim();
        return t.Length > MaxAccountId ? t[..MaxAccountId] : t;
    }

    /// <summary>True when a hold (account id, display name) belongs to a player with these account ids and names.</summary>
    public static bool AddressedTo(string? holderId, string? holderName, IEnumerable<string?> ids, IEnumerable<string?> names)
    {
        string id = Clean(holderId);
        if (id.Length > 0) return ids.Any(x => Clean(x) == id);
        string name = (holderName ?? "").Trim();
        if (name.Length == 0 || name.Equals("unknown", StringComparison.OrdinalIgnoreCase)) return false;
        return names.Any(n => string.Equals((n ?? "").Trim(), name, StringComparison.OrdinalIgnoreCase));
    }
}
