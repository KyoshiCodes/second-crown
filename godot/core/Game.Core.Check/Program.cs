using System;
using System.Collections.Generic;
using System.Linq;
using GameCore;

// Game.Core self-check and offline-summary runner (no Godot needed).
//   dotnet run --project godot/core/Game.Core.Check                  run every check (exit code 1 on a failure)
//   dotnet run --project godot/core/Game.Core.Check -- offline 3600   one offline summary for 3600 s away (seed 7)
//   dotnet run --project godot/core/Game.Core.Check -- offline 900 42 the same for 900 s with seed 42

if (args.Length > 0 && args[0] == "offline")
{
    long seconds = args.Length > 1 && long.TryParse(args[1], out long s) ? s : 3600;
    ulong seed = args.Length > 2 && ulong.TryParse(args[2], out ulong sd) ? sd : 7;
    var hero = new Hero(seed);
    var summary = Offline.Run(hero, seconds * 1000);
    Console.WriteLine($"Offline summary (seed {seed}, {Hero.TickMs} ms per tick, cap {OfflineSummary.Duration(Offline.DefaultCapMs)})");
    foreach (var line in summary.Lines()) Console.WriteLine("  " + line);
    Console.WriteLine($"  Now: {string.Join(" · ", SkillSet.All.Select(k => $"{k} {hero.Skills.Level(k)}"))} · HP {hero.Hp}/{hero.MaxHp}");
    Console.WriteLine($"  Gear: {string.Join(" · ", Equipment.Slots.Select(k => $"{k}: {hero.Gear[k]?.Name ?? "—"}"))}");
    return 0;
}

int failures = 0;
void Check(bool ok, string what)
{
    Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {what}");
    if (!ok) failures++;
}

// ---- rng
{
    var a = new Rng(123);
    var b = new Rng(123);
    bool same = true;
    for (int i = 0; i < 1000; i++) same &= a.Next(1000) == b.Next(1000);
    Check(same, "same seed gives the same numbers");
    var c = new Rng(124);
    Check(Enumerable.Range(0, 20).Select(_ => c.Next(1000)).SequenceEqual(Enumerable.Range(0, 20).Select(_ => new Rng(123).Next(1000))) == false,
        "a different seed gives different numbers");
    var r = new Rng(9);
    bool inRange = true;
    for (int i = 0; i < 10000; i++) { int v = r.Range(3, 7); inRange &= v >= 3 && v <= 7; }
    Check(inRange, "Range stays inside its bounds");
    // A known value pins the generator: if this changes, every save's future changes.
    Check(new Rng(1).NextU64() == 0x910A2DEC89025CC1UL, "SplitMix64 reference value");
}

// ---- xp table
{
    Check(XpTable.LevelFor(0) == 1 && XpTable.XpForLevel(1) == 0, "0 xp is level 1");
    Check(XpTable.LevelFor(XpTable.XpForLevel(2)) == 2 && XpTable.LevelFor(XpTable.XpForLevel(2) - 1) == 1, "level 2 starts exactly at its xp");
    bool rising = true;
    for (int l = 2; l <= XpTable.MaxLevel; l++) rising &= XpTable.XpForLevel(l) > XpTable.XpForLevel(l - 1);
    Check(rising, "the curve always rises");
    Check(XpTable.LevelFor(long.MaxValue / 2) == XpTable.MaxLevel, "the level caps at MaxLevel");
    Check(XpTable.ProgressPermille(XpTable.XpForLevel(5)) == 0, "progress is 0 at the start of a level");
}

// ---- equipment
{
    var g = new Equipment();
    Check(g.Speed == Equipment.UnarmedSpeed && g.Attack == 0, "bare hands");
    g.Equip(Items.Find("shortsword")!);
    g.Equip(Items.Find("round_shield")!);
    Check(g.Attack == 6 && g.Strength == 5 && g.Defence == 7, "bonuses add up across slots");
    Check(!g.IsUpgrade(Items.Find("cudgel")!) && g.IsUpgrade(Items.Find("longsword")!), "upgrade test compares within the slot");
    var old = g.Equip(Items.Find("longsword")!);
    Check(old?.Id == "shortsword" && g.Speed == 5, "equip returns the old item and sets weapon speed");
}

// ---- determinism: same seed + same ticks = same hero, however the ticks are split
{
    string Run(ulong seed, params int[] chunks)
    {
        var h = new Hero(seed);
        foreach (int c in chunks) h.Run(c, null);
        return HeroSave.ToJson(h, 0);
    }
    string whole = Run(77, 5000);
    Check(whole == Run(77, 5000), "two runs with the same seed match");
    Check(whole == Run(77, 1, 999, 2500, 1500), "ticks split into chunks match one long run");
    Check(whole != Run(78, 5000), "another seed differs");

    // Online (tick by tick, with a log) vs offline (Offline.Run) give the same hero.
    var online = new Hero(5);
    var log = new List<CombatEvent>();
    for (int i = 0; i < 6000; i++) online.Tick(log.Add);
    var offline = new Hero(5);
    var replay = new List<CombatEvent>();
    var sum = Offline.Run(offline, 6000L * Hero.TickMs, onEvent: replay.Add);
    Check(HeroSave.ToJson(online, 0) == HeroSave.ToJson(offline, 0), "online ticks and offline catch-up end identical");
    Check(log.SequenceEqual(replay), "online and offline emit the same combat events in order");
    Check(sum.Kills == online.Kills && sum.Kills == log.Count(e => e.Kind == CombatEventKind.FoeSlain), "summary kills match the event log");
    Check(sum.DamageDealt == log.Where(e => e.Kind == CombatEventKind.HeroHit).Sum(e => e.Amount), "summary damage matches the log");
    long styleXp = sum.DamageDealt * CombatRules.StyleXpPerDamage;
    Check(sum.XpGained[SkillId.Attack] == styleXp, "Attack style: 4 xp per damage");
    Check(sum.XpGained[SkillId.Vitality] == sum.DamageDealt * CombatRules.VitalityXpPerDamage, "Vitality: 2 xp per damage");
    Check(sum.Kills > 50 && online.Skills.Level(SkillId.Attack) > 1, $"an hour of fighting makes progress ({sum.Kills} kills, Attack {online.Skills.Level(SkillId.Attack)})");
}

// ---- offline cap and edge cases
{
    var h = new Hero(1);
    var capped = Offline.Run(h, 5L * 60 * 60 * 1000);
    Check(capped.Capped && capped.SimulatedMs == Offline.DefaultCapMs && capped.Ticks == Offline.DefaultCapMs / Hero.TickMs, "five hours away counts one hour");
    Check(h.TickCount == capped.Ticks, "the hero moved exactly the capped ticks");
    var back = Offline.Run(new Hero(1), -10_000);
    Check(back.Empty && !back.Capped && back.AwayMs == 0, "a clock set back counts as zero");
    var tiny = Offline.Run(new Hero(1), Hero.TickMs - 1);
    Check(tiny.Empty && !tiny.Capped, "less than one tick does nothing and does not count as capped");
    var partial = Offline.Run(new Hero(1), Hero.TickMs + 1, capMs: Hero.TickMs + 1);
    Check(partial.Ticks == 1 && !partial.Capped, "rounding at the cap does not report time cut off");
    Check(capped.Lines()[0].Contains("cap"), "the summary says when the cap applied");
}

// ---- resting, styles, foe switch, death
{
    var h = new Hero(3) { Fighting = false };
    h.Run(500, null);
    Check(h.Kills == 0 && h.Skills.Xp(SkillId.Attack) == 0, "resting earns nothing");
    h.Fighting = true;
    h.Style = Style.Defence;
    var s = Offline.Run(h, 1200L * Hero.TickMs);
    Check(s.XpGained[SkillId.Defence] > 0 && s.XpGained[SkillId.Attack] == 0, "Defence style trains Defence only");

    var weak = new Hero(4);
    weak.SetFoe("barrow_wight");
    Check(!weak.FoePresent && weak.RespawnWait == Hero.RespawnTicks, "switching foe waits for it to arrive");
    var events = new List<CombatEvent>();
    weak.Run(3000, events.Add);
    Check(weak.Deaths > 0 && events.Any(e => e.Kind == CombatEventKind.HeroDown) && events.Any(e => e.Kind == CombatEventKind.HeroUp),
        "a level-1 hero is knocked down by a Barrow Wight and gets back up");
    Check(weak.Hp >= 0 && weak.Hp <= weak.MaxHp, "hp stays in range");
}

// ---- save round trip and refusals
{
    var h = new Hero(99);
    h.Run(4321, null);
    h.Style = Style.Strength;
    h.SetFoe("grey_wolf");
    string json = HeroSave.ToJson(h, 1_700_000_000_000);
    var back = HeroSave.FromJson(json, out long at);
    Check(at == 1_700_000_000_000 && HeroSave.ToJson(back, at) == json, "save → load → save is identical");
    h.Run(800, null);
    back.Run(800, null);
    Check(HeroSave.ToJson(h, 0) == HeroSave.ToJson(back, 0), "a loaded hero continues exactly like the original");
    bool Refused(string text)
    {
        try { HeroSave.FromJson(text, out _); return false; }
        catch (FormatException) { return true; }
    }
    Check(Refused("{ not json"), "damaged text is refused");
    Check(Refused(json.Replace($"\"version\": {HeroSave.Version}", $"\"version\": {HeroSave.Version + 1}")), "a newer version is refused");
    Check(Refused(json.Replace("\"grey_wolf\"", "\"dragon\"")), "an unknown foe is refused");
    Check(Refused(json.Replace("\"Strength\",", "\"Magic\",")), "an unknown style is refused");
}

// ---- kingdom modifier snapshot: the board's layout → numbers
{
    KingdomBuilding B(string kind, BuildingState state = BuildingState.Ready) => new(kind, state);
    var none = KingdomModifierSnapshot.FromBuildings(Array.Empty<KingdomBuilding>());
    Check(none.IsEmpty && none.SameEffect(KingdomModifierSnapshot.None) && !none.ExpeditionsOpen, "no buildings: no modifiers");
    var k = KingdomModifierSnapshot.FromBuildings(new[]
    {
        B("Academy"), B("Chapel", BuildingState.Worn), B("Barracks"), B("ArcheryRange", BuildingState.Damaged),
        B("Watchtower"), B("Granary"), B("Infirmary", BuildingState.Building), B("Farm"), B("Stables"),
    });
    Check(k.XpBonusPercent == 12, $"Academy +10% and a worn Chapel +2% (got {k.XpBonusPercent})");
    Check(k.AttackBonus == 0 && k.StrengthBonus == 4 && k.DefenceBonus == 3, "a damaged Archery Range gives nothing; Barracks Str +4; Watchtower Def +3");
    Check(k.MaxHpBonus == 0 && k.OfflineCapBonusMs == 30L * 60 * 1000, "an Infirmary still being built gives nothing; Granary +30 min");
    Check(k.ExpeditionsOpen && k.ExpeditionTicksSaved == 30 && Expedition.Ticks(k) == 70, "Barracks opens expeditions; Stables makes them 70 ticks");
    Check(k.Sources.Count == 8 && k.Sources.All(src => src.Kind != "Farm"), "sources list every bonus building and skip the rest");
    var many = KingdomModifierSnapshot.FromBuildings(Enumerable.Repeat(B("Academy"), 30));
    Check(many.XpBonusPercent == KingdomModifierSnapshot.MaxXpBonusPercent, "bonuses are capped");
    var reordered = KingdomModifierSnapshot.FromBuildings(new[] { B("Stables"), B("Granary"), B("Watchtower"), B("Barracks"), B("Academy"), B("Chapel", BuildingState.Worn) });
    Check(reordered.SameEffect(k) && !reordered.SameEffect(none), "order does not change the effect");
    var wornCottage = KingdomModifierSnapshot.FromBuildings(new[] { B("Cottage", BuildingState.Worn) });
    Check(wornCottage.OfflineCapBonusMs == 450_000 && wornCottage.Sources[0].Effect.Contains("+7m 30s")
        && OfflineSummary.Duration(Offline.DefaultCapMs + wornCottage.OfflineCapBonusMs) == "1h 07m 30s",
        "duration text retains the worn Cottage's half minute");

    // The hero applies it: combat bonuses, max hp, xp, offline cap.
    var bare = new Hero(11);
    var ruled = new Hero(11);
    var strong = KingdomModifierSnapshot.FromBuildings(new[] { B("Academy"), B("ArcheryRange"), B("Barracks"), B("Watchtower"), B("Infirmary"), B("Granary") });
    ruled.SetKingdom(strong);
    Check(ruled.AttackBonus == bare.AttackBonus + 4 && ruled.DefenceBonus == bare.DefenceBonus + 3 && ruled.MaxHit >= bare.MaxHit,
        "kingdom stats add to the gear bonuses");
    Check(ruled.HitChance > bare.HitChance && ruled.FoeHitChance < bare.FoeHitChance, "better odds both ways");
    Check(ruled.MaxHp == bare.MaxHp + 6 && ruled.OfflineCapMs == Offline.DefaultCapMs + 30L * 60 * 1000, "max hp and offline cap");
    Check(ruled.Gear.Attack == bare.Gear.Attack && ruled.Skills.Xp(SkillId.Attack) == 0, "the snapshot never changes gear or xp by itself");
    var ev = new List<CombatEvent>();
    ruled.Run(3000, ev.Add);
    long expectXp = ev.Where(e => e.Kind == CombatEventKind.HeroHit).Sum(e => (long)e.Amount * CombatRules.StyleXpPerDamage * 110 / 100);
    Check(expectXp > 0 && ruled.Skills.Xp(SkillId.Attack) == expectXp, $"Academy: +10% on every xp gain ({ruled.Skills.Xp(SkillId.Attack)} xp)");
    ruled.SetKingdom(KingdomModifierSnapshot.None);
    Check(ruled.Hp <= ruled.MaxHp && ruled.MaxHp == Hero.BaseHp + Hero.HpPerVitality * ruled.Skills.Level(SkillId.Vitality),
        "dropping the kingdom trims hp to the new maximum");

    var longAway = new Hero(12);
    longAway.SetKingdom(strong);
    var capped = Offline.Run(longAway, 5L * 60 * 60 * 1000);
    Check(capped.Capped && capped.SimulatedMs == 90L * 60 * 1000, "a Granary lets offline catch-up count 1h 30m");

    // Expedition: needs a Gate or Barracks; runs inside the tick; online and offline agree.
    var lone = new Hero(13);
    Check(!lone.StartExpedition() && !lone.ExpeditionOut, "no Gate or Barracks: no expedition");
    var gate = KingdomModifierSnapshot.FromBuildings(new[] { B("Gate"), B("Academy") });
    var a = new Hero(13);
    a.SetKingdom(gate);
    var evs = new List<CombatEvent>();
    Check(a.StartExpedition(evs.Add) && a.ExpeditionWait == Expedition.BaseTicks && !a.StartExpedition(), "an expedition sets out; only one at a time");
    long goldBefore = a.Gold, vitBefore = a.Skills.Xp(SkillId.Vitality);
    a.Fighting = false;
    a.Run(Expedition.BaseTicks - 1, evs.Add);
    Check(a.ExpeditionOut && a.Expeditions == 0, "still out one tick before it is due");
    a.Run(1, evs.Add);
    var back = evs.LastOrDefault(e => e.Kind == CombatEventKind.ExpeditionBack);
    long tripXp = Expedition.XpBase + Expedition.XpPerTotalLevel * 4;
    Check(!a.ExpeditionOut && a.Expeditions == 1 && back.Amount > 0 && a.Gold == goldBefore + back.Amount,
        $"it comes back on time with gold (+{back.Amount}) while the hero rests");
    Check(a.Skills.Xp(SkillId.Attack) == tripXp * 110 / 100 && a.Skills.Xp(SkillId.Vitality) - vitBefore == tripXp / 2 * 110 / 100,
        "the reward is style xp + half to Vitality, both with the Academy bonus");
    var stables = KingdomModifierSnapshot.FromBuildings(new[] { B("Barracks"), B("Stables") });
    var fast = new Hero(14);
    fast.SetKingdom(stables);
    fast.StartExpedition();
    Check(fast.ExpeditionWait == 70, "Stables shorten the trip");

    var on = new Hero(15);
    var off = new Hero(15);
    on.SetKingdom(gate);
    off.SetKingdom(gate);
    on.StartExpedition();
    off.StartExpedition();
    var onLog = new List<CombatEvent>();
    var offLog = new List<CombatEvent>();
    for (int i = 0; i < 2500; i++) on.Tick(onLog.Add);
    var offSum = Offline.Run(off, 2500L * Hero.TickMs, onEvent: offLog.Add);
    Check(HeroSave.ToJson(on, 0) == HeroSave.ToJson(off, 0) && onLog.SequenceEqual(offLog), "expedition + kingdom: online and offline end identical");
    Check(offSum.Expeditions == 1 && offSum.Lines().Any(l => l.Contains("Expeditions returned: 1")), "the offline summary counts the expedition");

    // Save v2 carries the kingdom and the trip; v1 files still load.
    var mid = new Hero(16);
    mid.SetKingdom(strong);
    mid.StartExpedition();
    mid.Run(40, null);
    string json = HeroSave.ToJson(mid, 5);
    var loaded = HeroSave.FromJson(json, out _);
    Check(loaded.Kingdom.SameEffect(strong) && loaded.ExpeditionWait == mid.ExpeditionWait && HeroSave.ToJson(loaded, 5) == json,
        "the kingdom and the expedition survive a save");
    mid.Run(300, null);
    loaded.Run(300, null);
    Check(HeroSave.ToJson(mid, 0) == HeroSave.ToJson(loaded, 0), "a loaded hero with a kingdom continues exactly like the original");
    var v1 = new Hero(17);
    v1.Run(500, null);
    var v1Node = System.Text.Json.Nodes.JsonNode.Parse(HeroSave.ToJson(v1, 0))!.AsObject();
    v1Node["version"] = 1;
    foreach (var key in new[] { "expeditionWait", "expeditionLength", "expeditions", "kingdom" }) v1Node.Remove(key);
    string v1Json = v1Node.ToJsonString();
    var fromV1 = HeroSave.FromJson(v1Json, out _);
    Check(!v1Json.Contains("kingdom") && fromV1.Kingdom.IsEmpty && !fromV1.ExpeditionOut && fromV1.TickCount == 500, "a version 1 save loads with no kingdom");
    string greedy = json.Replace("\"xpBonusPercent\": 10", "\"xpBonusPercent\": 9999");
    Check(greedy != json && HeroSave.FromJson(greedy, out _).Kingdom.XpBonusPercent == KingdomModifierSnapshot.MaxXpBonusPercent,
        "a hand-edited kingdom is trimmed to the caps");
}

Console.WriteLine(failures == 0 ? "Game.Core check passed" : $"Game.Core check FAILED ({failures})");
return failures == 0 ? 0 : 1;
