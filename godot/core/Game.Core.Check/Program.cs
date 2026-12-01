using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GameCore;

// Game.Core self-check and offline-summary runner (no Godot needed).
//   dotnet run --project godot/core/Game.Core.Check                  run every check (exit code 1 on a failure)
//   dotnet run --project godot/core/Game.Core.Check -- offline 3600   one offline summary for 3600 s away (seed 7)
//   dotnet run --project godot/core/Game.Core.Check -- offline 900 42 the same for 900 s with seed 42
//   dotnet run --project godot/core/Game.Core.Check -- balance        idle script vs an active player, one hour each
//                                                                    (last column: mastery pool after the hour, mean of 5 seeds)

// A stand-in for a player at the skill bar: heal when low, guard when hurt, otherwise strike early.
static ActiveSkill ActivePlayer(Hero h)
{
    if (!h.FoePresent || h.Queued != ActiveSkill.None) return ActiveSkill.None;
    if (h.Hp * 100 < h.MaxHp * 45 && h.CanQueue(ActiveSkill.SecondWind)) return ActiveSkill.SecondWind;
    if (h.Hp * 100 < h.MaxHp * 75 && !h.Guarding && h.CanQueue(ActiveSkill.Guard)) return ActiveSkill.Guard;
    return h.CanQueue(ActiveSkill.QuickStrike) ? ActiveSkill.QuickStrike : ActiveSkill.None;
}

// One hour of play against a foe: the idle script alone, or with ActivePlayer pressing the bar between ticks.
static (long Kills, long Deaths, long Xp, long Taken, long Used) Hour(Hero h, bool active, int ticks = 6000)
{
    long taken = 0, xp0 = SkillSet.All.Sum(s => h.Skills.Xp(s)), k0 = h.Kills, d0 = h.Deaths;
    for (int i = 0; i < ticks; i++)
    {
        if (active) h.QueueSkill(ActivePlayer(h));
        h.Tick(e => { if (e.Kind == CombatEventKind.FoeHit) taken += e.Amount; });
    }
    return (h.Kills - k0, h.Deaths - d0, SkillSet.All.Sum(s => h.Skills.Xp(s)) - xp0, taken, h.SkillsUsed);
}

// Balance scenarios: (label, foe, skill level, weapon, shield, body).
var scenarios = new (string Label, string Foe, int Level, string? Weapon, string? Shield, string? Body)[]
{
    ("fresh vs Hedge Thief", "hedge_thief", 1, null, null, null),
    ("fresh vs Grey Wolf", "grey_wolf", 1, null, null, null),
    ("lv 10 vs Road Bandit", "road_bandit", 10, "shortsword", "buckler", "gambeson"),
    ("lv 20 vs Bog Lurker", "bog_lurker", 20, "shortsword", "round_shield", "gambeson"),
    ("lv 30 vs Deserter", "deserter", 30, "longsword", "round_shield", "mail"),
};
Hero Prepared((string Label, string Foe, int Level, string? Weapon, string? Shield, string? Body) sc, ulong seed)
{
    var h = new Hero(seed);
    foreach (var sk in SkillSet.All) h.Skills.Set(sk, XpTable.XpForLevel(sc.Level));
    foreach (var id in new[] { sc.Weapon, sc.Shield, sc.Body }) if (id != null) h.Gear.Equip(Items.Find(id)!);
    h.SetFoe(sc.Foe);
    h.Run(Hero.RespawnTicks, null);
    return h;
}

if (args.Length > 0 && args[0] == "balance")
{
    Console.WriteLine("One hour (6000 ticks), seeds 1-5 summed. Idle = the default script; active = a player at the skill bar.");
    Console.WriteLine($"{"scenario",-24}{"mode",-8}{"kills",8}{"downs",8}{"xp",10}{"taken",8}{"skills",8}{"pool/seed",11}");
    foreach (var sc in scenarios)
        foreach (bool active in new[] { false, true })
        {
            long k = 0, d = 0, x = 0, t = 0, u = 0, pool = 0;
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var hero = Prepared(sc, seed);
                var r = Hour(hero, active);
                k += r.Kills; d += r.Deaths; x += r.Xp; t += r.Taken; u += r.Used; pool += hero.MasteryPool;
            }
            Console.WriteLine($"{sc.Label,-24}{(active ? "active" : "idle"),-8}{k,8}{d,8}{x,10}{t,8}{u,8}{OfflineSummary.MasteryText(pool / 5),11}");
        }
    return 0;
}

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

// ---- active skill bar: queue rules, each skill, no permanent power
{
    var h = new Hero(21);
    h.Run(4, null); // the first foe is present and the weapon has just swung
    Check(h.NextAction == "Swing" && h.Queued == ActiveSkill.None, "the idle script's next action is a swing");
    Check(h.QueueSkill(ActiveSkill.Guard) && h.Queued == ActiveSkill.Guard && h.NextAction == "Guard", "a skill queues and becomes the next action");
    Check(h.QueueSkill(ActiveSkill.QuickStrike) && h.Queued == ActiveSkill.QuickStrike, "a newer press replaces the queued skill");
    Check(h.QueueSkill(ActiveSkill.QuickStrike) && h.Queued == ActiveSkill.None, "pressing the queued skill again cancels it");
    Check(!h.QueueSkill(ActiveSkill.None), "None is not a skill");

    // Quick Strike: swings on the very next tick even though the weapon is not ready, then the timer restarts.
    while (h.HeroWait < 2 || !h.FoePresent) h.Tick(null);
    int bonusA = h.AttackBonus, bonusD = h.DefenceBonus, maxHp = h.MaxHp;
    var ev = new List<CombatEvent>();
    h.QueueSkill(ActiveSkill.QuickStrike);
    h.Tick(ev.Add);
    Check(ev.Count >= 2 && ev[0].Kind == CombatEventKind.SkillUsed && ev[0].Action == ActiveSkill.QuickStrike
          && ev[1].Kind is CombatEventKind.HeroHit or CombatEventKind.HeroMiss, "Quick Strike: the log shows the skill, then the swing, on the next tick");
    Check(h.Queued == ActiveSkill.None && h.Cooldown(ActiveSkill.QuickStrike) == ActiveSkills.All[0].Cooldown && !h.CanQueue(ActiveSkill.QuickStrike),
        "the skill is spent and cools down");
    Check(ev[0].Describe().Contains("Quick Strike"), "the log line names the skill");
    h.Run(ActiveSkills.All[0].Cooldown, null);
    Check(h.CanQueue(ActiveSkill.QuickStrike), "the cooldown ends");
    Check(h.AttackBonus == bonusA && h.DefenceBonus == bonusD && h.MaxHp >= maxHp && h.SkillsUsed == 1, "skills never change bonuses");

    // Guard: blows that land are blocked for GuardTicks, and it costs the swing.
    var tank = new Hero(22);
    tank.SetFoe("deserter");
    tank.Run(Hero.RespawnTicks, null);
    var gev = new List<CombatEvent>();
    long blocked = 0, hurt = 0;
    for (int round = 0; round < 40; round++)
    {
        while (!tank.CanQueue(ActiveSkill.Guard) || !tank.FoePresent) tank.Tick(null);
        tank.QueueSkill(ActiveSkill.Guard);
        for (int i = 0; i < ActiveSkills.GuardTicks; i++)
            tank.Tick(e =>
            {
                gev.Add(e);
                if (e.Kind == CombatEventKind.Blocked) blocked++;
                if (e.Kind == CombatEventKind.FoeHit) hurt++;
            });
    }
    Check(blocked > 0 && hurt == 0, $"Guard blocks every landing blow while it lasts ({blocked} blocked)");
    var guardTicks = gev.Where(e => e.Kind == CombatEventKind.SkillUsed).Select(e => e.Tick).ToHashSet();
    Check(guardTicks.Count == 40 && !gev.Any(e => e.Kind is CombatEventKind.HeroHit or CombatEventKind.HeroMiss && guardTicks.Contains(e.Tick)),
        "Guard replaces the swing (no swing on the Guard tick)");

    // Second Wind: heals 35% of max HP (never past the maximum).
    var low = new Hero(23);
    low.SetFoe("road_bandit");
    while (low.Down || low.Hp * 2 > low.MaxHp || !low.FoePresent) low.Tick(null);
    int hpLow = low.Hp, heal = ActiveSkills.Heal(low.MaxHp);
    var sev = new List<CombatEvent>();
    low.QueueSkill(ActiveSkill.SecondWind);
    low.Tick(sev.Add);
    Check(sev[0].Action == ActiveSkill.SecondWind && sev[0].Amount == heal && sev[0].Describe().Contains($"{heal} HP"),
        $"Second Wind heals {heal} HP from {hpLow}");
    var full = new Hero(23);
    full.Run(4, null);
    full.QueueSkill(ActiveSkill.SecondWind);
    var fev = new List<CombatEvent>();
    full.Tick(fev.Add);
    Check(fev[0].Amount == 0 && full.Hp <= full.MaxHp, "at full HP Second Wind heals nothing");

    // No queuing while resting or knocked down; a queued skill is dropped when the hero rests.
    var rest = new Hero(24) { Fighting = false };
    Check(!rest.QueueSkill(ActiveSkill.Guard), "no skills while resting");
    var drop = new Hero(24);
    drop.QueueSkill(ActiveSkill.Guard);
    drop.Fighting = false;
    drop.Tick(null);
    Check(drop.Queued == ActiveSkill.None && drop.Cooldown(ActiveSkill.Guard) == 0, "resting drops the queued skill unspent");
    var down = new Hero(25);
    down.SetFoe("barrow_wight");
    while (!down.Down) down.Tick(null);
    Check(!down.QueueSkill(ActiveSkill.SecondWind), "no skills while knocked down");

    // Same seed + same presses on the same ticks = the same hero (inputs, like the style).
    string Pressed(ulong seed)
    {
        var p = new Hero(seed);
        p.SetFoe("grey_wolf");
        for (int i = 0; i < 3000; i++) { p.QueueSkill(ActivePlayer(p)); p.Tick(null); }
        return HeroSave.ToJson(p, 0);
    }
    Check(Pressed(31) == Pressed(31), "an active run with the same presses replays exactly");

    // Save v3 keeps the queue, cooldowns, Guard and the switch; v2 loads with skills ready and Offline Combat on.
    var mid = new Hero(26);
    mid.SetFoe("road_bandit");
    mid.Run(20, null);
    mid.QueueSkill(ActiveSkill.Guard);
    mid.Tick(null);
    mid.QueueSkill(ActiveSkill.QuickStrike);
    mid.OfflineCombat = false;
    string json = HeroSave.ToJson(mid, 9);
    var back = HeroSave.FromJson(json, out _);
    Check(back.Queued == ActiveSkill.QuickStrike && back.Guarding && back.Cooldown(ActiveSkill.Guard) > 0 && !back.OfflineCombat
          && HeroSave.ToJson(back, 9) == json, "the skill bar and Offline Combat survive a save");
    mid.Run(400, null);
    back.Run(400, null);
    Check(HeroSave.ToJson(mid, 0) == HeroSave.ToJson(back, 0), "a loaded hero with a queued skill continues exactly like the original");
    var v2Node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    v2Node["version"] = 2;
    foreach (var key in new[] { "offlineCombat", "queued", "cooldowns", "guardWait", "skillsUsed" }) v2Node.Remove(key);
    var fromV2 = HeroSave.FromJson(v2Node.ToJsonString(), out _);
    Check(fromV2.OfflineCombat && fromV2.Queued == ActiveSkill.None && ActiveSkills.All.All(d => fromV2.Cooldown(d.Id) == 0),
        "a version 2 save loads with Offline Combat on and every skill ready");
    bool Refused(string text)
    {
        try { HeroSave.FromJson(text, out _); return false; }
        catch (FormatException) { return true; }
    }
    Check(Refused(json.Replace("\"queued\": \"QuickStrike\"", "\"queued\": \"Fireball\"")), "an unknown queued skill is refused");
    var guardNode = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    guardNode["guardWait"] = 99;
    guardNode["readyAtUnixMs"]!["SecondWind"] = 9_999_999_999_999; // far in the future
    var trimmed = HeroSave.FromJson(guardNode.ToJsonString(), out _);
    Check(trimmed.GuardWait == ActiveSkills.GuardTicks && trimmed.Cooldown(ActiveSkill.SecondWind) == ActiveSkills.All[2].Cooldown,
        "a hand-edited Guard or cooldown is trimmed");
}

// ---- Offline Combat switch: off rests through the same tick; on fights with the idle script only
{
    var gate = KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Gate", BuildingState.Ready) });
    Hero Start(bool offlineCombat)
    {
        var x = new Hero(41) { OfflineCombat = offlineCombat };
        x.SetKingdom(gate);
        x.Run(200, null);
        x.StartExpedition();
        return x;
    }
    var off = Start(false);
    var offEvents = new List<CombatEvent>();
    var sOff = Offline.Run(off, 30L * 60 * 1000, onEvent: offEvents.Add);
    Check(sOff.CombatSkipped && sOff.Kills == 0 && sOff.DamageDealt == 0 && sOff.DamageTaken == 0 && sOff.Deaths == 0,
        "Offline Combat off: no fighting while away");
    Check(off.Fighting && off.Hp == off.MaxHp, "the hero rested to full and is back in the fight afterwards");
    Check(sOff.Expeditions == 1 && sOff.Gold > 0, "expeditions still travel while the hero rests");
    Check(sOff.Lines().Any(l => l.Contains("Offline combat was off")), "the summary says combat was off");
    Check(!offEvents.Any(e => e.Kind == CombatEventKind.SkillUsed), "offline never presses a skill");

    // Off is exactly online resting for the same ticks (one tick logic).
    var twin = Start(false);
    twin.Fighting = false;
    var restingEvents = new List<CombatEvent>();
    twin.Run(sOff.Ticks, restingEvents.Add);
    twin.Fighting = true;
    Check(HeroSave.ToJson(twin, 0) == HeroSave.ToJson(off, 0) && offEvents.SequenceEqual(restingEvents),
        "offline with combat off matches the state and events of resting online");

    var on = Start(true);
    var sOn = Offline.Run(on, 30L * 60 * 1000);
    Check(!sOn.CombatSkipped && sOn.Kills > 0 && sOn.XpGained.Values.Sum() > 0 && sOn.Expeditions == 1,
        "Offline Combat on: the idle script fights while away");
    var resting = new Hero(42) { Fighting = false, OfflineCombat = false };
    Check(!Offline.Run(resting, 60_000).CombatSkipped, "a hero already resting does not report combat as skipped");

    var queued = new Hero(43);
    queued.QueueSkill(ActiveSkill.Guard);
    string savedQueue = HeroSave.ToJson(queued, 0);
    var onlineEvents = new List<CombatEvent>();
    queued.Tick(onlineEvents.Add);
    var resumed = HeroSave.FromJson(savedQueue, out _);
    var resumedEvents = new List<CombatEvent>();
    Offline.Run(resumed, Hero.TickMs, onEvent: resumedEvents.Add);
    Check(resumed.Guarding && HeroSave.ToJson(queued, 0) == HeroSave.ToJson(resumed, 0)
        && onlineEvents.SequenceEqual(resumedEvents), "offline combat on honors a saved queue through the same tick");
    var noFight = HeroSave.FromJson(savedQueue, out _);
    noFight.OfflineCombat = false;
    var noFightEvents = new List<CombatEvent>();
    Offline.Run(noFight, Hero.TickMs, onEvent: noFightEvents.Add);
    Check(noFight.Queued == ActiveSkill.None && noFight.Fighting && !noFightEvents.Any(e => e.Kind == CombatEventKind.SkillUsed),
        "offline combat off clears the saved queue through a resting tick and restores live fighting");

    var interrupted = Start(false);
    bool callbackThrew = false;
    try { Offline.Run(interrupted, 60_000, onEvent: _ => throw new OperationCanceledException()); }
    catch (OperationCanceledException) { callbackThrew = true; }
    Check(callbackThrew && interrupted.Fighting, "an interrupted catch-up restores the live fight setting");
}

// ---- gear sets, sidegrades and the stash
{
    // Data: every set piece exists, belongs to its set, one per slot; every special item is beaten on raw numbers by
    // plain gear of its slot, so older gear stays useful.
    foreach (var set in GearSets.All)
    {
        var pieces = set.Pieces.Select(Items.Find).ToList();
        Check(pieces.All(p => p != null && p.Set == set.Id) && pieces.Select(p => p!.Slot).Distinct().Count() == pieces.Count,
            $"{set.Name}: {pieces.Count} pieces, one per slot");
        Check(Items.ExpeditionFinds.Intersect(set.Pieces).Count() == set.Pieces.Length, $"{set.Name}: every piece can be found on expeditions");
    }
    foreach (var special in Items.All.Where(i => i.Special))
    {
        int bestPlain = Items.All.Where(i => !i.Special && i.Slot == special.Slot).Max(i => i.Score);
        Check(bestPlain > special.Score, $"{special.Name} is a sidegrade: plain {special.Slot} gear still scores higher ({bestPlain} > {special.Score})");
    }
    Check(Items.All.Count(i => i.Perk != GearPerk.None) == 3 && GearSets.All.Length == 3, "three sets and three sidegrades");

    // Auto-equip only swaps plain gear for better plain gear.
    var g = new Equipment();
    g.Equip(Items.Find("hood")!);
    Check(!g.IsUpgrade(Items.Find("warden_hat")!), "a set piece never goes on by itself");
    Check(g.IsUpgrade(Items.Find("cap")!), "plain upgrades still go on by themselves");
    g.Equip(Items.Find("pilgrim_cowl")!);
    Check(!g.IsUpgrade(Items.Find("helm")!), "a worn set piece is never swapped out for plain loot");
    Check(g.Owns("hood") && g.Owns("pilgrim_cowl") && g.OwnedFor(EquipSlot.Head).Count == 2, "the stash keeps the old hood");

    // Set progress and the bonus.
    var warden = GearSets.Find("warden")!;
    Check(g.Pieces(warden) == 0 && !g.Has(SetBonus.ScriptGuard), "no Warden pieces");
    g.Equip(Items.Find("warden_hat")!);
    Check(g.Pieces(warden) == 1 && !g.Complete(warden) && !g.Has(SetBonus.ScriptGuard), "one of two pieces: no bonus yet");
    g.Equip(Items.Find("warden_pavise")!);
    Check(g.Complete(warden) && g.Has(SetBonus.ScriptGuard), "both pieces: Script guards is on");
    g.Equip(Items.Find("helm")!);
    Check(!g.Has(SetBonus.ScriptGuard), "swapping a piece out turns the bonus off");

    // Wear: only from the stash.
    var h = new Hero(5);
    Check(!h.Wear("warden_hat") && h.Gear[EquipSlot.Head]?.Id == "hood", "Wear refuses an item that is not owned");
    h.Gear.Own(Items.Find("outrider_sabre")!);
    h.Gear.Own(Items.Find("outrider_leathers")!);
    Check(h.Wear("outrider_sabre") && h.Wear("outrider_leathers") && h.CooldownFor(ActiveSkill.QuickStrike) == 5,
        "Outrider's Kit: Quick Strike recharges in 3 s");
    Check(h.Wear("tunic") && h.CooldownFor(ActiveSkill.QuickStrike) == 10 && h.Gear.Owns("outrider_leathers"),
        "the old tunic goes back on and the set bonus ends");
    h.Gear.Own(Items.Find("pilgrim_cowl")!);
    h.Gear.Own(Items.Find("pilgrim_habit")!);
    h.Wear("pilgrim_cowl");
    h.Wear("pilgrim_habit");
    Check(h.CooldownFor(ActiveSkill.SecondWind) == GearSets.PilgrimSecondWindCooldown && h.SecondWindHeal == h.MaxHp / 2,
        "Pilgrim's Vestments: Second Wind heals half and recharges faster");
    Check(h.AttackBonus == 8 && h.DefenceBonus == 8, "set bonuses change behaviour, not the combat bonuses (only the pieces' own numbers count)");

    // Warden's Watch changes the idle script: Guard when hurt, also offline.
    Hero Wolf(ulong seed, params string[] gear)
    {
        var x = new Hero(seed);
        foreach (var id in gear) { x.Gear.Own(Items.Find(id)!); x.Wear(id); }
        x.SetFoe("grey_wolf");
        return x;
    }
    var wardenHero = Wolf(11, "warden_hat", "warden_pavise");
    var wardenEvents = new List<CombatEvent>();
    var wardenSummary = Offline.Run(wardenHero, 30L * 60 * 1000, onEvent: wardenEvents.Add);
    var autoGuards = wardenEvents.Where(e => e.Kind == CombatEventKind.SkillUsed).ToList();
    Check(autoGuards.Count > 0 && autoGuards.All(e => e.Auto && e.Action == ActiveSkill.Guard) && wardenSummary.ScriptSkills == autoGuards.Count,
        $"Warden's Watch: the script guards by itself offline ({autoGuards.Count} guards)");
    Check(wardenEvents.Any(e => e.Kind == CombatEventKind.Blocked) && wardenSummary.Lines().Any(l => l.StartsWith("Script skills used")),
        "the script's guards block blows and the away summary counts them");
    var plainHero = Wolf(11, "helm", "round_shield");
    var plainEvents = new List<CombatEvent>();
    Offline.Run(plainHero, 30L * 60 * 1000, onEvent: plainEvents.Add);
    Check(!plainEvents.Any(e => e.Kind == CombatEventKind.SkillUsed), "without the set the script only swings");

    // Sidegrades.
    var staff = Wolf(12, "quarterstaff");
    staff.Run(3000, null);
    Check(staff.Skills.Xp(SkillId.Defence) > 0 && staff.Skills.Xp(SkillId.Strength) == 0
        && Math.Abs(staff.Skills.Xp(SkillId.Attack) - staff.Skills.Xp(SkillId.Defence)) <= staff.Skills.Xp(SkillId.Attack) / 10 + 10,
        "Quarterstaff: Attack style trains Attack and Defence evenly");
    var staffDef = Wolf(12, "quarterstaff");
    staffDef.Style = Style.Defence;
    staffDef.Run(1500, null);
    Check(staffDef.Skills.Xp(SkillId.Attack) > 0 && staffDef.Skills.Xp(SkillId.Defence) > 0, "Quarterstaff: Defence style also trains Attack");

    var cloak = Wolf(13, "herb_cloak");
    var bare = Wolf(13, "tunic");
    var cloakEvents = new List<CombatEvent>();
    cloak.Run(6000, cloakEvents.Add);
    bare.Run(6000, null);
    Check(cloakEvents.Any(e => e.Kind == CombatEventKind.SteppedBack) && cloakEvents.Any(e => e.Kind == CombatEventKind.SteppedIn),
        "Herbalist's Cloak: steps back when low and back in when whole");
    Check(cloak.Deaths < bare.Deaths && cloak.Kills > 0, $"the cloak removes the Rest switch: {cloak.Deaths} vs {bare.Deaths} knock-downs, still {cloak.Kills} kills");
    bool hitWhileBack = false, back = false;
    foreach (var e in cloakEvents)
    {
        if (e.Kind == CombatEventKind.SteppedBack) back = true;
        else if (e.Kind == CombatEventKind.SteppedIn) back = false;
        else if (back && e.Kind is CombatEventKind.FoeHit or CombatEventKind.HeroHit) hitWhileBack = true;
    }
    Check(!hitWhileBack, "no blows are traded while stepped back");

    var dagger = Wolf(14, "parry_dagger");
    dagger.Run(Hero.RespawnTicks + 2, null);
    while (!dagger.FoePresent) dagger.Tick(null);
    dagger.QueueSkill(ActiveSkill.Guard);
    var daggerEvents = new List<CombatEvent>();
    dagger.Tick(daggerEvents.Add);
    Check(daggerEvents.Count >= 2 && daggerEvents[0].Action == ActiveSkill.Guard && daggerEvents[1].Kind is CombatEventKind.HeroHit or CombatEventKind.HeroMiss,
        "Parrying Dagger: Guard keeps the swing");

    // Determinism with sets and perks worn: split ticks agree.
    var a1 = Wolf(15, "warden_hat", "warden_pavise", "herb_cloak");
    var a2 = Wolf(15, "warden_hat", "warden_pavise", "herb_cloak");
    a1.Run(4000, null);
    a2.Run(1234, null); a2.Run(2766, null);
    Check(HeroSave.ToJson(a1, 0) == HeroSave.ToJson(a2, 0), "sets and perks stay deterministic");

    // Expedition finds favour pieces not owned yet.
    var finder = new Hero(16);
    finder.SetKingdom(KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Gate", BuildingState.Ready) }));
    finder.Fighting = false;
    var found = new List<string>();
    for (int i = 0; i < 80 && found.Count < Items.ExpeditionFinds.Length; i++)
    {
        finder.StartExpedition();
        finder.Run(Expedition.BaseTicks, e => { if (e.Kind == CombatEventKind.Loot && Items.ExpeditionFinds.Contains(e.ItemId)) found.Add(e.ItemId!); });
    }
    Check(found.Count == Items.ExpeditionFinds.Length && found.Distinct().Count() == found.Count,
        $"expeditions bring back every set piece and sidegrade without repeats ({found.Count} finds)");
    Check(!finder.Gear.Owned.Any(i => i.Special && finder.Gear[i.Slot] == i), "finds wait in the stash; none is put on by itself");
}

// ---- mastery pool and checkpoints
{
    Hero WithPool(long pool, KingdomModifierSnapshot? k = null, ulong seed = 21)
    {
        var x = new Hero(seed);
        var node = System.Text.Json.Nodes.JsonNode.Parse(HeroSave.ToJson(x, 0))!.AsObject();
        node["masteryPool"] = pool;
        x = HeroSave.FromJson(node.ToJsonString(), out _);
        x.SetKingdom(k);
        return x;
    }
    KingdomModifierSnapshot Board(params (string Kind, BuildingState State)[] b) =>
        KingdomModifierSnapshot.FromBuildings(b.Select(x => new KingdomBuilding(x.Kind, x.State)));

    Check(Mastery.All.Select(c => c.Percent).SequenceEqual(new[] { 10, 25, 50, 95 }), "checkpoints at 10, 25, 50 and 95%");

    var fresh = new Hero(22);
    fresh.Run(3000, null);
    Check(fresh.MasteryPool > 0 && fresh.MasteryPool <= Mastery.Max, $"combat fills the pool ({OfflineSummary.MasteryText(fresh.MasteryPool)} after 30 min)");
    var near = WithPool(990);
    var nearEvents = new List<CombatEvent>();
    near.Run(200, nearEvents.Add);
    Check(nearEvents.Any(e => e.Kind == CombatEventKind.CheckpointReached && e.Amount == 10) && near.MasteryOn(MasteryCheckpoint.QuickRecovery),
        "crossing 10% is announced and turns Quick recovery on");

    // Quick recovery (10%): knock-downs recover faster; a knock-down that drains below 10% turns it off.
    var hi = WithPool(2_000);
    Check(hi.MasteryOn(MasteryCheckpoint.QuickRecovery) && !hi.MasteryOn(MasteryCheckpoint.Quartermaster), "20%: Quick recovery on, Quartermaster off");
    var edge = WithPool(1_100);
    edge.SetFoe("deserter");
    var edgeEvents = new List<CombatEvent>();
    while (edge.Deaths == 0) edge.Tick(edgeEvents.Add);
    Check(edge.MasteryPool < Mastery.Threshold(MasteryCheckpoint.QuickRecovery) && !edge.MasteryOn(MasteryCheckpoint.QuickRecovery)
        && edgeEvents.Any(e => e.Kind == CombatEventKind.CheckpointLost && e.Amount == 10) && edge.DownWait == Hero.RecoverTicks - 0,
        "a knock-down drains the pool below 10%: the bonus turns off at once (normal recovery)");
    var safe = WithPool(5_000);
    safe.SetFoe("deserter");
    while (safe.Deaths == 0) safe.Tick(null);
    Check(safe.DownWait == Mastery.QuickRecoverTicks, "above 10% after the drain: quick recovery");

    // Drilled (50%) needs a working Barracks.
    var noYard = WithPool(6_000, Board(("Academy", BuildingState.Ready)));
    Check(noYard.MasteryReached(MasteryCheckpoint.Drilled) && !noYard.MasteryOn(MasteryCheckpoint.Drilled)
        && noYard.CooldownFor(ActiveSkill.Guard) == 20, "50% without a Barracks: reached but off");
    var yard = WithPool(6_000, Board(("Barracks", BuildingState.Worn)));
    Check(yard.MasteryOn(MasteryCheckpoint.Drilled) && yard.CooldownFor(ActiveSkill.Guard) == 15, "50% with a worn Barracks: cooldowns 25% shorter");
    yard.SetKingdom(Board(("Barracks", BuildingState.Damaged)));
    Check(!yard.MasteryOn(MasteryCheckpoint.Drilled), "a damaged Barracks turns Drilled off");

    // Veteran (95%) needs a clean Academy; it widens the script.
    var vet = WithPool(9_600, Board(("Academy", BuildingState.Ready), ("Barracks", BuildingState.Ready)));
    Check(vet.MasteryOn(MasteryCheckpoint.Veteran), "95% with a clean Academy: Veteran on");
    vet.SetKingdom(Board(("Academy", BuildingState.Worn), ("Barracks", BuildingState.Ready)));
    Check(!vet.MasteryOn(MasteryCheckpoint.Veteran), "a worn Academy keeps Veteran off");
    vet.SetKingdom(Board(("Academy", BuildingState.Ready), ("Barracks", BuildingState.Ready)));
    var vetEvents = new List<CombatEvent>();
    vet.Run(300, vetEvents.Add);
    Check(vetEvents.Any(e => e.Kind == CombatEventKind.SkillUsed && e.Auto && e.Action == ActiveSkill.QuickStrike), "Veteran: the script uses Quick Strike");

    // Rally spends the pool and can drop below a checkpoint.
    var rally = WithPool(5_400, Board(("Barracks", BuildingState.Ready)));
    Check(!rally.Rally(), "Rally needs a skill on cooldown");
    while (!rally.FoePresent) rally.Tick(null);
    rally.QueueSkill(ActiveSkill.Guard);
    rally.Tick(null);
    var rallyEvents = new List<CombatEvent>();
    long poolBefore = rally.MasteryPool;
    Check(rally.Cooldown(ActiveSkill.Guard) > 0 && rally.CanRally && rally.Rally(rallyEvents.Add), "Rally works with Guard cooling down");
    Check(rally.Cooldown(ActiveSkill.Guard) == 0 && rally.MasteryPool == poolBefore - Mastery.RallyCost
        && rallyEvents.Any(e => e.Kind == CombatEventKind.CheckpointLost && e.Amount == 50) && !rally.MasteryOn(MasteryCheckpoint.Drilled),
        "Rally refreshes every skill, spends 10% and drops Drilled when it crosses 50%");
    var poor = WithPool(900);
    Check(!poor.CanRally, "Rally needs 10% of the pool");

    // Save v4 round trip and older files.
    var saved = WithPool(3_333);
    saved.Gear.Own(Items.Find("herb_cloak")!);
    saved.Wear("herb_cloak");
    string json = HeroSave.ToJson(saved, 0);
    var back = HeroSave.FromJson(json, out _);
    Check(HeroSave.ToJson(back, 0) == json && back.MasteryPool == 3_333 && back.Gear.Owns("tunic") && back.Gear.Owns("herb_cloak"),
        "v4 keeps the stash and the pool");
    var v3 = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    v3["version"] = 3;
    v3.Remove("stash");
    v3.Remove("masteryPool");
    v3.Remove("steppedBack");
    var old = HeroSave.FromJson(v3.ToJsonString(), out _);
    Check(old.MasteryPool == 0 && old.Gear.Owns("herb_cloak") && old.Gear.Owns("hood") && !old.Gear.Owns("tunic"),
        "a v3 file loads with its worn gear as the stash and an empty pool");
    var bad = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    bad["stash"]![0] = "excalibur";
    bool refused;
    try { HeroSave.FromJson(bad.ToJsonString(), out _); refused = false; } catch (FormatException) { refused = true; }
    Check(refused, "an unknown stash item is refused");
    var huge = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    huge["masteryPool"] = 99_999_999;
    Check(HeroSave.FromJson(huge.ToJsonString(), out _).MasteryPool == Mastery.Max, "a hand-edited pool is trimmed");
}

// ---- balance sketch: skills buy speed and safety; the idle script still progresses
foreach (var sc in scenarios)
{
    var idle = Hour(Prepared(sc, 3), active: false);
    var act = Hour(Prepared(sc, 3), active: true);
    Check(idle.Kills > 0 && idle.Xp > 0, $"{sc.Label}: idle progresses ({idle.Kills} kills, {idle.Xp:N0} xp)");
    Check(act.Kills >= idle.Kills && act.Deaths <= idle.Deaths && act.Taken <= idle.Taken,
        $"{sc.Label}: active is faster and safer ({act.Kills} vs {idle.Kills} kills, {act.Deaths} vs {idle.Deaths} downs)");
}
{
    var wolfIdle = Hour(Prepared(scenarios[1], 3), active: false);
    var wolfActive = Hour(Prepared(scenarios[1], 3), active: true);
    Check(wolfActive.Deaths * 2 < wolfIdle.Deaths && wolfActive.Kills > wolfIdle.Kills, "fresh vs Grey Wolf: the bar halves knock-downs and speeds kills");
    Check(wolfActive.Xp < wolfIdle.Xp * 3 / 2, "the bar is not a raw power multiplier (xp under +50%)");
}

// ---- guild kingdom: ranks, treasury, builds and tiers, the guild snapshot, combine, save
{
    long now = 1_700_000_000_000; // the shared clock for this block (builds store absolute finish times)
    var g = Guild.Founded("Crownwardens", "me", "Aster");
    Check(g.Members.Count == 3 && g.Master?.Id == "me" && g.Member("local-officer")!.Rank == GuildRank.Officer
          && g.Member("local-member")!.Rank == GuildRank.Member, "a founded guild has a master, an officer and a member");
    Check(g.Snapshot().IsEmpty && g.Tiles().Count == 1, "an empty guild gives nothing and shows only its Guildhall");
    Check(!g.Donate("stranger", "Wood", 25).Ok && !g.Donate("me", "Mana", 25).Ok && !g.Donate("me", "Wood", 0).Ok,
        "strangers, unknown stores and empty donations are refused");
    foreach (var s in Guild.Stores) Check(g.Donate("local-member", s, 200).Ok, $"a member donates 200 {s}");
    Check(g.Treasury("Gold") == 200 && g.Member("local-member")!.Donated == 800, "the treasury and the donor's tally rise");

    Check(g.StartBuild("local-member", "war_hall", now).Ok == false && g.Can("local-member", GuildAction.StartBuild, "war_hall")!.Contains("Officers"),
        "a member cannot start a build");
    Check(g.Can("local-officer", GuildAction.StartBuild, "caravanserai")!.Contains("tier 2"), "the Caravanserai needs guild tier 2");
    var warCost = Guild.BuildCost(Guild.Hall("war_hall")!, 1);
    long wood0 = g.Treasury("Wood");
    Check(g.StartBuild("local-officer", "war_hall", now).Ok && g.Treasury("Wood") == wood0 - warCost["Wood"], "an officer starts the War Hall, paid from the treasury");
    Check(g.Building == "war_hall" && !g.StartBuild("me", "sanctum", now).Ok, "one build at a time");
    Check(g.HallState("war_hall").Build == new WallTimer(now, now + Guild.BuildMsPerTier) && g.HallState("war_hall").LeftMs(now + 5_000) == Guild.BuildMsPerTier - 5_000,
        "the build stores its real-world start and finish");
    var mid = g.Snapshot();
    Check(mid.IsEmpty && mid.Sources.Single().State == BuildingState.Building && g.Tiles().Count == 2, "a hall under construction gives nothing yet");
    now += Guild.BuildMsPerTier;
    Check(g.Update(now - 1).Count == 0 && g.Update(now).SequenceEqual(new[] { "War Hall I" }), "the build finishes on time, to the millisecond");
    var s1 = g.Snapshot();
    Check(s1.AttackBonus == 1 && s1.StrengthBonus == 2 && s1.Sources.Single().Kind == "War Hall I", "War Hall I: Atk +1 · Str +2");
    Check(g.Can("me", GuildAction.StartBuild, "war_hall")!.Contains("tier 2"), "halls cannot pass the guild tier");

    Check(!g.UnlockTier("local-officer").Ok && g.Can("local-officer", GuildAction.UnlockTier)!.Contains("Guild Master"), "only the master unlocks tiers");
    foreach (var s in Guild.Stores) g.Donate("me", s, 400);
    Check(g.UnlockTier("me").Ok && g.Tier == 2, "the master unlocks tier 2");
    Check(g.StartBuild("local-officer", "war_hall", now).Ok && g.Snapshot().StrengthBonus == 2, "an upgrade keeps the finished tier's bonus while it runs");
    now += Guild.BuildMsPerTier * 2;
    g.Update(now);
    Check(g.HallState("war_hall").Tier == 2 && g.Snapshot().StrengthBonus == 4, "War Hall II doubles it");
    Check(g.StartBuild("me", "sanctum", now).Ok, "the master can build too");
    now += Guild.BuildMsPerTier;
    g.Update(now);
    var gs = g.Snapshot();
    Check(gs.XpBonusPercent == 5 && gs.EffectText().Contains("+5% skill xp") && !gs.ExpeditionsOpen && !gs.DrillYard,
        "the guild snapshot carries the Sanctum's xp; it opens no expeditions or mastery gates");

    // Combine: sums, the board's caps, flags or-ed, the guild part kept for display.
    var board = KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Barracks", BuildingState.Ready), new KingdomBuilding("Academy", BuildingState.Ready) });
    var both = KingdomModifierSnapshot.Combine(board, gs);
    Check(both.XpBonusPercent == 15 && both.StrengthBonus == 8 && both.AttackBonus == 2 && both.ExpeditionsOpen && both.DrillYard && both.Library,
        "combine adds the guild to the board");
    Check(both.Sources.SequenceEqual(board.Sources) && both.Guild == gs && !both.SameEffect(board), "combine keeps the board's sources and the guild part");
    Check(KingdomModifierSnapshot.Combine(board, null) == board && KingdomModifierSnapshot.Combine(board, KingdomModifierSnapshot.None).SameEffect(board),
        "no guild changes nothing");
    var huge = new KingdomModifierSnapshot { XpBonusPercent = 98, StrengthBonus = 29, MaxHpBonus = 39 };
    var capped = KingdomModifierSnapshot.Combine(huge, gs);
    Check(capped.XpBonusPercent == KingdomModifierSnapshot.MaxXpBonusPercent && capped.StrengthBonus == KingdomModifierSnapshot.MaxStatBonus,
        "combined bonuses respect the board's caps");
    var hero = new Hero(9);
    hero.SetKingdom(both);
    Check(hero.StrengthBonus == hero.Gear.Strength + 8 && hero.Kingdom.ScaleXp(100) == 115, "the hero reads the combined snapshot");
    var reloaded = HeroSave.FromJson(HeroSave.ToJson(hero, 0), out _);
    Check(reloaded.Kingdom.SameEffect(both), "the hero save keeps the combined effect for offline catch-up");

    // Save round trip, an in-flight build that finishes on load, and refusals.
    Check(g.StartBuild("local-officer", "bastion", now).Ok, "a build is under way at save time");
    string gj = GuildSave.ToJson(g, now);
    var back = GuildSave.FromJson(gj, out long at);
    Check(at == now && GuildSave.ToJson(back, now) == gj && back.Building == "bastion" && back.Member("local-member")!.Donated == 800,
        "guild save round-trips (tier, treasury, roster, halls, the build in flight)");
    Check(back.HallState("bastion").Build == g.HallState("bastion").Build && gj.Contains("buildDoneUnixMs") && !gj.Contains("buildLeftMs"),
        "version 2 keeps the build's absolute finish time");
    Check(back.Update(now + Guild.BuildMsPerTier - 1).Count == 0 && back.Update(now + Guild.BuildMsPerTier * 10).Count == 1
          && back.HallState("bastion").Tier == 1 && back.Building == null, "wall-clock time away finishes the build at its finish time");
    var v1Guild = System.Text.Json.Nodes.JsonNode.Parse(gj)!.AsObject();
    v1Guild["version"] = 1;
    v1Guild["halls"]!["bastion"]!.AsObject().Remove("buildDoneUnixMs");
    v1Guild["halls"]!["bastion"]!.AsObject().Remove("buildStartUnixMs");
    v1Guild["halls"]!["bastion"]!["buildLeftMs"] = 4_000;
    var fromV1Guild = GuildSave.FromJson(v1Guild.ToJsonString(), out _);
    Check(fromV1Guild.HallState("bastion").LeftMs(now) == 4_000 && fromV1Guild.HallState("bastion").Build.EndUnixMs == now + 4_000,
        "a version 1 guild save counts its time left from the save time");
    var rewound = GuildSave.FromJson(gj, out _);
    rewound.Rebase(-60_000);
    Check(rewound.HallState("bastion").LeftMs(now - 60_000) == Guild.BuildMsPerTier, "a clock set back keeps the build's time left");
    var badRank = System.Text.Json.Nodes.JsonNode.Parse(gj)!.AsObject();
    badRank["members"]![0]!["rank"] = "Emperor";
    bool refusedRank;
    try { GuildSave.FromJson(badRank.ToJsonString(), out _); refusedRank = false; } catch (FormatException) { refusedRank = true; }
    Check(refusedRank, "an unknown rank is refused");
    var cheat = System.Text.Json.Nodes.JsonNode.Parse(gj)!.AsObject();
    cheat["halls"]!["war_hall"]!["tier"] = 9;
    cheat["tier"] = 1;
    var trimmed = GuildSave.FromJson(cheat.ToJsonString(), out _);
    Check(trimmed.HallState("war_hall").Tier == 1 && trimmed.Snapshot().StrengthBonus == 2, "hand-edited tiers are trimmed to the guild tier");
}

// Home stores a check reports before donating (the service pays donations from its copy of them).
static IReadOnlyDictionary<string, long> Funds(long each) => Guild.Stores.ToDictionary(s => s, _ => each);

// ---- guild service: the service owns the guild; clients get read-only views; the service clock times builds
{
    long clock = 1_700_000_000_000;
    var store = new MemoryGuildStore();
    var svc = new LocalGuildService(store, () => clock);
    GuildReply Run(System.Threading.Tasks.Task<GuildReply> t)
    {
        Check(t.IsCompleted, "the local stub answers synchronously");
        return t.Result;
    }
    var none = Run(svc.Fetch("me"));
    Check(none.Status == GuildReplyStatus.NoGuild && none.View == null && store.Text == null, "no guild: Fetch says NoGuild and stores nothing");
    Check(Run(svc.Donate("me", "Wood", 25)).Status == GuildReplyStatus.NoGuild, "mutations without a guild are refused");
    var founded = Run(svc.Found("me", "Aster", "Crownwardens"));
    Check(founded.Ok && founded.View!.Master!.Id == "me" && founded.View.Revision == 1 && store.Writes == 1, "Found makes a guild, stores it and returns revision 1");
    Check(!Run(svc.Found("me", "Aster", "Again")).Ok, "a second Found is refused");
    var view = founded.View!;
    Check(view.Members is System.Collections.Generic.IList<GuildMember> { IsReadOnly: true }
          && view.Log is System.Collections.Generic.IList<string> { IsReadOnly: true }, "guild view roster and log are read-only collections");
    var unreported = Run(svc.Donate("me", "Wood", 25));
    Check(unreported.Status == GuildReplyStatus.Refused && unreported.Message.Contains("no record of your stores") && unreported.View!.Treasury("Wood") == 0
          && unreported.Stores == null, "a donation before any store report is refused; nothing changes");
    var reported = Run(svc.ReportStores("me", Funds(40)));
    Check(reported.Ok && reported.View!.Revision == 1 && reported.Store("Wood") == 40, "a store report answers like Fetch, with the service's copy");
    var don = Run(svc.Donate("me", "Wood", 25));
    Check(don.Store("Wood") == 15 && don.Store("Food") == 40, "the stub deducts the donation from its copy of the donor's stores");
    var shortWood = Run(svc.Donate("me", "Wood", 25));
    Check(shortWood.Status == GuildReplyStatus.Refused && shortWood.Store("Wood") == 15 && shortWood.View!.Treasury("Wood") == 25
          && shortWood.Message == "Not enough Wood on the server: you have 15, the donation needs 25. Nothing changed.",
        "a donation the copy cannot cover is refused with the server's count; nothing changes");
    Check(!Run(svc.ReportStores("me", new Dictionary<string, long> { ["Wood"] = 5 })).Ok
          && !Run(svc.ReportStores("me", Funds(-1))).Ok && !Run(svc.ReportStores("", Funds(1))).Ok,
        "a store report must name all four stores, 0 or more, for a signed-in actor");
    Check(GuildWire.FromJson(GuildWire.ToJson(shortWood)).Stores!.SequenceEqual(shortWood.Stores!), "stores survive the wire");
    Run(svc.ReportStores("me", Funds(1_000)));
    Check(don.Ok && don.View!.Treasury("Wood") == 25 && view.Treasury("Wood") == 0 && don.View.Revision == 2,
        "a confirmed donation arrives in a new view; the old view is a copy and does not change");
    var visitor = Run(svc.Donate("visitor", "Wood", 25));
    Check(visitor.Status == GuildReplyStatus.Refused && visitor.Message == "Not a guild member" && visitor.View!.Revision == 2 && visitor.View.Treasury("Wood") == 25,
        "a visitor (not on the roster) cannot donate; nothing changes");
    Check(!Run(svc.StartBuild("visitor", "war_hall")).Ok && !Run(svc.UnlockTier("visitor")).Ok && !Run(svc.ReportPresence("visitor", "V", "looking")).Ok,
        "a visitor cannot build, unlock or post presence");
    var peek = Run(svc.Fetch("visitor"));
    Check(peek.Ok && peek.View!.Revision == 2, "a visitor may read the guild (read-only view)");
    Check(!Run(svc.StartBuild("local-member", "war_hall")).Ok, "the service applies rank rules (member cannot build)");
    Run(svc.ReportStores("local-member", Funds(10_000)));
    foreach (var s in Guild.Stores) Run(svc.Donate("local-member", s, 400));
    clock += 1_234;
    var build = Run(svc.StartBuild("local-officer", "war_hall"));
    Check(build.Ok && build.View!.HallState("war_hall").Build == WallTimer.Start(clock, Guild.BuildMsPerTier),
        "the build starts on the service clock (absolute start and finish)");
    int reads = 0;
    var advancing = new LocalGuildService(new MemoryGuildStore(view.StateJson()), () => clock + reads++);
    Run(advancing.ReportStores("me", Funds(1_000)));
    Run(advancing.Donate("me", "Food", 60)); Run(advancing.Donate("me", "Wood", 60));
    Run(advancing.Donate("me", "Stone", 60)); Run(advancing.Donate("me", "Gold", 60));
    reads = 0;
    var stamped = Run(advancing.StartBuild("me", "war_hall"));
    Check(reads == 1 && stamped.View!.HallState("war_hall").Build.StartUnixMs == stamped.View.ServerUnixMs,
        "one service sample stamps the hall deadline, presence, and reply");
    clock += Guild.BuildMsPerTier - 1;
    Check(Run(svc.Fetch("me")).View!.Building == "war_hall", "still building 1 ms before the deadline");
    clock += 1;
    var done = Run(svc.Fetch("me"));
    Check(done.Finished.SequenceEqual(new[] { "War Hall I" }) && done.View!.HallState("war_hall").Tier == 1 && done.View.Snapshot().StrengthBonus == 2,
        "Fetch at the deadline finishes the hall on the service");
    Check(store.Text!.Contains("\"war_hall\"") && GuildSave.FromJson(store.Text, out _).HallState("war_hall").Tier == 1, "the finished hall is stored");
    var pres = Run(svc.ReportPresence("me", "Aster the Bold", "in the guild hold"));
    Check(pres.Ok && pres.View!.PresenceOf("me")!.Action == "in the guild hold" && pres.View.PresenceOf("me")!.LastActiveUnixMs == clock
          && pres.View.Master!.Name == "Aster the Bold", "presence carries last active and action; a new name renames the member");
    Check(pres.View.PresenceOf("local-officer")!.Action == "building the War Hall" && pres.View.PresenceOf("local-member")!.Action == "donating Gold",
        "mutations update the actor's presence");
    Check(pres.View.PresenceOf("local-officer")!.Line(clock + 120_000) == "Bryn · building the War Hall · 2m ago", "presence line");

    // The wire format a server will send round-trips into the same view.
    string wire = GuildWire.ToJson(pres);
    var back = GuildWire.FromJson(wire);
    Check(back.Ok && back.View!.StateJson() == pres.View.StateJson() && back.View.Revision == pres.View.Revision
          && back.View.Presence.SequenceEqual(pres.View.Presence) && back.View.ServerUnixMs == clock, "a reply survives the wire");
    bool badWire;
    try { GuildWire.FromJson("{\"wire\":9}"); badWire = false; } catch (FormatException) { badWire = true; }
    Check(badWire, "an unknown wire version is refused");

    // Restart: a new service reads the store; a build in flight keeps its absolute finish time.
    Check(Run(svc.StartBuild("me", "sanctum")).Ok, "start a Sanctum");
    long due = clock + Guild.BuildMsPerTier;
    var again = new LocalGuildService(store, () => clock + 5_000);
    var reread = Run(again.Fetch("me"));
    Check(reread.View!.HallState("sanctum").Build.EndUnixMs == due && reread.View.Presence.All(p => p.LastActiveUnixMs == 0),
        "a restarted service resumes the build; presence starts empty");
    var lateStore = new MemoryGuildStore(store.Text);
    var late = new LocalGuildService(lateStore, () => due);
    Check(Run(late.Fetch("me")).Persisted && GuildSave.FromJson(lateStore.Text!, out _).HallState("sanctum").Tier == 1,
        "the first fetch persists a hall that became due while the service was closed");

    // A store that fails to write: the change is kept, reported unpersisted, and retried on the next request.
    Run(again.ReportStores("me", Funds(1_000)));
    store.FailWrites = true;
    var kept = Run(again.Donate("me", "Food", 25));
    Check(kept.Ok && !kept.Persisted, "a write failure keeps the change and says it is not stored yet");
    store.FailWrites = false;
    Check(Run(again.Fetch("me")).Persisted && GuildSave.FromJson(store.Text!, out _).Treasury("Food") == kept.View!.Treasury("Food"), "the next Fetch stores it");

    // An unreadable store: everything is refused and nothing is overwritten.
    var broken = new MemoryGuildStore("{ not json");
    var blocked = new LocalGuildService(broken, () => clock);
    Check(blocked.UnavailableReason != null && Run(blocked.Fetch("me")).Status == GuildReplyStatus.Unavailable
          && Run(blocked.Found("me", "Aster", "X")).Status == GuildReplyStatus.Unavailable && broken.Writes == 0 && broken.Text == "{ not json",
        "an unreadable store makes the service unavailable and it never overwrites the store");
}

// ---- store growth cap: the Node server's rule (server/playerstores.mjs); the stub applies it only when asked
{
    long t0 = 1_764_500_000_000;
    Dictionary<string, long> S(long f, long w, long s, long g) => new() { ["Food"] = f, ["Wood"] = w, ["Stone"] = s, ["Gold"] = g };
    var (first, firstClamped) = StoreGrowth.Cap(null, null, S(StoreGrowth.FirstReportMax + 1, 100, 0, 0), t0);
    Check(first["Food"] == StoreGrowth.FirstReportMax && firstClamped.SequenceEqual(new[] { "Food" }), "a first report holds at most FirstReportMax per store");
    var (later, laterClamped) = StoreGrowth.Cap(S(0, 100, 5, 0), t0, S(0, 2_000_000_000, 0, 61), t0 + 11_000);
    Check(later["Wood"] == 100 + 11 * StoreGrowth.PerSecond && later["Stone"] == 0 && later["Gold"] == 61 && laterClamped.SequenceEqual(new[] { "Wood" }),
        "a rise is capped at PerSecond per elapsed second; drops are taken");
    Check(StoreGrowth.Cap(S(10, 10, 10, 10), t0, S(11, 10, 10, 10), t0 - 5_000).Clamped.SequenceEqual(new[] { "Food" })
          && StoreGrowth.Cap(S(0, 0, 0, 0), t0, S(0, 0, 0, 2_000_000_000), t0 + 10 * StoreGrowth.WindowMs).Stores["Gold"] == StoreGrowth.PerSecond * StoreGrowth.WindowMs / 1000,
        "a clock set back allows no rise; a long absence counts at most the window");
    Check(StoreGrowth.Note(new[] { "Wood", "Gold" }, S(0, 760, 0, 60)) == "Server cap: Wood 760, Gold 60. Stores grow at most 60 per second since your last report.",
        "the note text matches the Node server");

    long now = t0;
    var trusting = new LocalGuildService(new MemoryGuildStore(), () => now);
    Check(!trusting.CapStoreGrowth && trusting.ReportStores("me", S(0, 2_000_000_000, 0, 0)).Result is { WasClamped: false } r0 && r0.Store("Wood") == 2_000_000_000,
        "the local stub trusts reports by default (no growth cap)");
    var capped = new LocalGuildService(new MemoryGuildStore(), () => now) { CapStoreGrowth = true };
    capped.ReportStores("me", S(0, 100, 0, 0)).Wait();
    now += 1_000;
    var clampedReply = capped.ReportStores("me", S(0, 100, 0, 5_000)).Result;
    Check(clampedReply.Clamped!.SequenceEqual(new[] { "Gold" }) && clampedReply.Store("Gold") == 60 && clampedReply.StoresNote!.StartsWith("Server cap: Gold 60."),
        "with CapStoreGrowth on the stub clamps like the server");
    now = t0 - 60_000;
    Check(capped.ReportStores("me", S(0, 80, 0, 60)).Result.Store("Wood") == 80, "a rollback still allows spending");
    now = t0 + 2_000;
    Check(capped.ReportStores("me", S(0, 80, 0, 5_000)).Result.Store("Gold") == 120,
        "a drop during a rollback keeps the previous growth time");
    var wire = GuildWire.FromJson(GuildWire.ToJson(clampedReply));
    Check(wire.Clamped!.SequenceEqual(new[] { "Gold" }) && wire.StoresNote == clampedReply.StoresNote && wire.Store("Gold") == 60
          && GuildWire.FromJson("{\"wire\":1,\"status\":\"Ok\",\"finished\":[],\"clamped\":[\"Mana\",\"Gold\",\"Gold\"]}").Clamped!.SequenceEqual(new[] { "Gold" })
          && !GuildWire.FromJson("{\"wire\":1,\"status\":\"Ok\",\"finished\":[]}").WasClamped,
        "clamped and storesNote travel on the wire; unknown stores are dropped");
}

// ---- kingdom visit: a read-only snapshot with a presence line
{
    var tiles = new List<VisitTile> { new("Keep", 2, 2, BuildingState.Ready), new("Barracks", 2, 3, BuildingState.Worn) };
    long saved = 1_000_000_000_000;
    var h = new Hero(4, saved);
    h.SetKingdom(KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Gate", BuildingState.Ready) }));
    Check(h.StartExpedition(), "the visited hero has a party out");
    var v = KingdomVisit.Create(" Rowan ", "hero save", saved, tiles, null, h.Kingdom, HeroGlance.From(h));
    tiles.Add(new VisitTile("Mint", 0, 0, BuildingState.Ready));
    Check(v.Owner == "Rowan" && v.Tiles.Count == 2, "the snapshot copies its tiles (later changes to the source list do not leak in)");
    Check(v.Tiles is not List<VisitTile> && v.Units.Count == 0 && v.Stores is not Dictionary<string, int>, "its lists are read-only collections");
    bool threw;
    try { ((IList<VisitTile>)v.Tiles).Add(new VisitTile("Mint", 0, 0, BuildingState.Ready)); threw = false; } catch (NotSupportedException) { threw = true; }
    Check(threw, "adding to a visited hold's tiles throws");
    h.Run(5, null);
    Check(v.Hero!.ExpeditionDueUnixMs == saved + (long)Expedition.BaseTicks * Hero.TickMs, "the glance does not follow the live hero");
    Check(v.Presence(saved + 30_000) == "Saved just now · expedition due in ~30s · hero was fighting Hedge Thief",
        $"presence line: {v.Presence(saved + 30_000)}");
    Check(v.Presence(saved + 2 * 3_600_000).Contains("expedition due home") && v.Presence(saved + 2 * 3_600_000).Contains("2h 00m ago"),
        "the expedition returns at its absolute real-world time");
    Check(KingdomVisit.Ago(0, saved) == "unknown" && KingdomVisit.Ago(saved, saved + 3 * 86_400_000L) == "3d ago", "ages read naturally");
}

// ---- wall-clock timers: absolute timestamps, the shared clock, offline from real time
{
    // WallTimer: pure, absolute, deterministic.
    var w = WallTimer.Start(10_000, 42_000);
    Check(w.Active && w.DurationMs == 42_000 && w.LeftMs(10_000) == 42_000 && w.LeftMs(31_000) == 21_000 && w.Permille(31_000) == 500
          && !w.Done(51_999) && w.Done(52_000) && w.LeftMs(99_000) == 0, "a wall timer counts down from its absolute end");
    Check(w.LeftMs(0) == 42_000 && !WallTimer.None.Active && WallTimer.None.LeftMs(5) == 0, "a clock before the start never adds time; None is idle");
    Check(WallTimer.Countdown(21_000) == "21s" && WallTimer.Countdown(20_001) == "21s" && WallTimer.Countdown(65_000) == "1m 05s" && WallTimer.Countdown(0) == "0s",
        "countdowns round up to whole seconds");

    // The shared clock: one sample per frame, never backwards, server offset and skip.
    long local = 5_000_000;
    var clock = new ServerClock(() => local);
    Check(clock.NowUnixMs == 5_000_000 && clock.Source == TimeSource.Local && clock.Describe() == "LOCAL", "the clock starts on the local time");
    local += 250;
    Check(clock.NowUnixMs == 5_000_000 && clock.Sample() == 5_000_250 && clock.NowUnixMs == 5_000_250, "now changes only when sampled (one value per frame)");
    local -= 10_000;
    Check(clock.Sample() == 5_000_250, "a local clock set back holds still instead of running backwards");
    local += 10_000;
    clock.Skip(600_000);
    Check(clock.NowUnixMs == 5_600_250 && clock.Describe() == "LOCAL +10m 00s", "skip moves time forward and says so");
    clock.ApplyServerTime(serverUnixMs: 9_000_000, sentLocalUnixMs: local - 200, receivedLocalUnixMs: local);
    Check(clock.Source == TimeSource.Server && clock.OffsetMs == 9_000_000 - (local - 100) && clock.LastRoundTripMs == 200
          && clock.NowUnixMs == 9_000_100, "a server sample sets the offset from the round trip's midpoint");
    clock.UseLocal();
    Check(clock.Source == TimeSource.Local && clock.NowUnixMs == 9_000_100, "back to local: time never runs back");
    clock.Skip(60_000);
    Check(clock.NowUnixMs == 9_060_100 && clock.Sample() == 9_060_100,
        "a staff skip advances the shared clock even while it is held after a backwards correction");
    var manual = ServerClock.ManualAt(1_000);
    Check(manual.Manual && manual.Sample() == 1_000 && manual.Sample() == 1_000, "a manual clock stands still");
    manual.Skip(600);
    manual.SetManual(500);
    Check(manual.NowUnixMs == 500, "a manual clock can be set back for tests");

    // The hero: ticks are pinned to the wall clock; the same start and duration give the same result.
    long start = 1_750_000_000_000;
    Hero Played(long at, long ms)
    {
        var x = new Hero(31, at);
        x.SetKingdom(KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Barracks", BuildingState.Ready) }));
        x.StartExpedition();
        x.CatchUp(at + ms, null);
        return x;
    }
    var p1 = Played(start, 95_000);
    var p2 = Played(start, 95_000);
    Check(HeroSave.ToJson(p1, 0) == HeroSave.ToJson(p2, 0), "the same start timestamp and duration give the same hero");
    var later = Played(start + 86_400_000, 95_000);
    Check(later.Kills == p1.Kills && later.Gold == p1.Gold && later.Skills.Xp(SkillId.Attack) == p1.Skills.Xp(SkillId.Attack) && later.Expeditions == 1,
        "a different start with the same duration plays out the same way");
    Check(p1.TickCount == 95_000 / Hero.TickMs && p1.ClockUnixMs == start + p1.TickCount * Hero.TickMs, "catch-up runs whole ticks and keeps the remainder");
    Check(p1.CatchUp(p1.ClockUnixMs + Hero.TickMs - 1, null) == 0 && p1.CatchUp(start, null) == 0, "a partial tick or a clock behind the hero runs nothing");

    // The expedition returns at an absolute time.
    var e = new Hero(32, start);
    e.SetKingdom(KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Gate", BuildingState.Ready) }));
    e.StartExpedition();
    long due = start + (long)Expedition.BaseTicks * Hero.TickMs;
    Check(e.ExpeditionTrip == new WallTimer(start, due) && e.ExpeditionLeftMs == due - start, "the expedition stores its real-world return time");
    e.CatchUp(due - 1, null);
    Check(e.ExpeditionOut && e.ExpeditionLeftMs == due - e.ClockUnixMs, "still out a moment before it is due");
    e.CatchUp(due, null);
    Check(!e.ExpeditionOut && e.Expeditions == 1, "home at its return time");

    var between = new Hero(32, start);
    between.SetKingdom(e.Kingdom);
    long departingAt = start + 275;
    between.StartExpedition(departingAt);
    long offGridDue = departingAt + (long)Expedition.BaseTicks * Hero.TickMs;
    string betweenSave = HeroSave.ToJson(between, departingAt);
    var inOneBatch = HeroSave.FromJson(betweenSave, out _);
    var sealedAway = HeroSave.FromJson(betweenSave, out _);
    Check(inOneBatch.ExpeditionTrip == new WallTimer(departingAt, offGridDue), "an off-grid departure keeps its full timer through a save");
    var splitEvents = new List<CombatEvent>();
    var batchEvents = new List<CombatEvent>();
    between.CatchUp(offGridDue - 1, splitEvents.Add);
    Check(between.ExpeditionOut, "an off-grid expedition is still out one millisecond before its deadline");
    Check(between.CatchUp(offGridDue, splitEvents.Add) == 0 && between.Expeditions == 1,
        "crossing an off-grid deadline returns the expedition without advancing another combat tick");
    long nextTick = start + (Expedition.BaseTicks + 1L) * Hero.TickMs;
    between.CatchUp(nextTick, splitEvents.Add);
    inOneBatch.CatchUp(nextTick, batchEvents.Add);
    Check(HeroSave.ToJson(between, 0) == HeroSave.ToJson(inOneBatch, 0) && splitEvents.SequenceEqual(batchEvents),
        "sampling an off-grid return between ticks preserves the same state and event order");
    var sealedSummary = Offline.CatchUp(sealedAway, offGridDue, capMs: 0);
    Check(!sealedSummary.Empty && sealedSummary.Ticks == 0 && sealedSummary.Expeditions == 1,
        "offline catch-up records an off-grid return even with no counted combat ticks");

    // Cooldowns are absolute ready times.
    var c = new Hero(33, start);
    while (!c.FoePresent) c.Tick(null);
    c.QueueSkill(ActiveSkill.Guard);
    c.Tick(null);
    long readyAt = c.ReadyAtUnixMs(ActiveSkill.Guard);
    Check(readyAt == c.ClockUnixMs + (long)c.CooldownFor(ActiveSkill.Guard) * Hero.TickMs && c.CooldownMs(ActiveSkill.Guard) == readyAt - c.ClockUnixMs,
        "a used skill stores the real time it is ready again");
    c.CatchUp(readyAt, null);
    Check(c.CooldownMs(ActiveSkill.Guard) == 0 && c.Cooldown(ActiveSkill.Guard) == 0, "ready at that time");

    // Offline from wall-clock time: the cap limits fighting, not the clock; absolute timers still finish.
    var away = new Hero(34, start);
    away.SetKingdom(KingdomModifierSnapshot.FromBuildings(new[] { new KingdomBuilding("Gate", BuildingState.Ready) }));
    away.StartExpedition();
    var json = HeroSave.ToJson(away, start);
    var loaded = HeroSave.FromJson(json, out _);
    var sum = Offline.CatchUp(loaded, start + 3L * 60 * 60 * 1000, capMs: 30_000);
    Check(sum.Capped && sum.Ticks == 50 && loaded.TickCount == 50, "three hours away, a 30 s cap: 50 ticks of fighting");
    Check(loaded.ClockUnixMs == start + 3L * 60 * 60 * 1000 && sum.Expeditions == 1 && !loaded.ExpeditionOut,
        "the hero's clock lands on now and the expedition due past the cap still came home");
    var rewind = HeroSave.FromJson(json, out _);
    var none = Offline.CatchUp(rewind, start - 60_000);
    Check(none.Empty && rewind.ClockUnixMs == start - 60_000 && rewind.ExpeditionLeftMs == due - start,
        "a clock set back runs nothing and keeps the expedition's time left");

    // Version 5 stores timestamps; version 4 files turn their ticks into the same real-world times.
    Check(json.Contains("\"clockUnixMs\"") && json.Contains("\"expeditionDueUnixMs\"") && json.Contains("\"readyAtUnixMs\"")
          && !json.Contains("expeditionWait") && !json.Contains("\"cooldowns\""), "version 5 saves absolute timestamps");
    var v4 = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    v4["version"] = 4;
    v4.Remove("clockUnixMs"); v4.Remove("expeditionStartUnixMs"); v4.Remove("expeditionDueUnixMs"); v4.Remove("readyAtUnixMs");
    v4["expeditionWait"] = 30;
    v4["expeditionLength"] = 100;
    v4["cooldowns"] = new System.Text.Json.Nodes.JsonObject { ["Guard"] = 5 };
    var fromV4 = HeroSave.FromJson(v4.ToJsonString(), out _);
    Check(fromV4.ClockUnixMs == start && fromV4.ExpeditionTrip == new WallTimer(start - 70L * Hero.TickMs, start + 30L * Hero.TickMs)
          && fromV4.ReadyAtUnixMs(ActiveSkill.Guard) == start + 5L * Hero.TickMs, "a version 4 save counts its ticks from the save time");
    var far = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
    far["expeditionDueUnixMs"] = start + 99L * 60 * 60 * 1000;
    Check(HeroSave.FromJson(far.ToJsonString(), out _).ExpeditionLeftMs == (long)Expedition.BaseTicks * Hero.TickMs, "a hand-edited return time is trimmed");
}

// ---- asynchronous PvP: raids declared through the guild service, resolved offline with the hero's maths
{
    long t0 = 1_800_000_000_000;
    Hero Veteran(int level, ulong seed = 9)
    {
        var h = new Hero(seed, t0);
        foreach (var sk in SkillSet.All) h.Skills.Set(sk, XpTable.XpForLevel(level));
        foreach (var id in new[] { "longsword", "round_shield", "mail" }) h.Gear.Equip(Items.Find(id)!);
        return h;
    }
    var vet = RaidFighter.FromHero("Aster", Veteran(30));
    var fresh = RaidFighter.FromHero("Aster", new Hero(1, t0));
    var provinces = LocalGuildService.SeedProvinces();
    var ford = provinces.First(p => p.Id == "province:greywater");
    var cairn = provinces.First(p => p.Id == "province:high_cairn");

    var h30 = Veteran(30);
    Check(vet.MaxHit == h30.MaxHit && vet.EffectiveAttack == h30.EffectiveAttack && vet.MaxHp == h30.MaxHp && vet.Speed == h30.Gear.Speed,
        "a raider's numbers are the hero's own (max hit, effective attack, max HP, weapon speed)");
    string Fingerprint(RaidResult r) => $"{r.Seed}|{r.Summary}|{r.AttackerHpLeft}|{r.DefenderHpLeft}|{r.Damaged}|{string.Join("/", r.Replay.Select(l => $"{l.AtUnixMs}:{l.Text}"))}";
    var a = RaidRules.Resolve("me", vet, ford, t0, t0 + RaidRules.MarchMs);
    var b = RaidRules.Resolve("me", vet, ford, t0, t0 + RaidRules.MarchMs);
    Check(Fingerprint(a) == Fingerprint(b), "the same declaration resolves to the same result, replay and timestamps");
    Check(RaidRules.Seed("me", ford.Id, 1, t0) != RaidRules.Seed("me", ford.Id, 1, t0 + 1) && RaidRules.Seed("me", ford.Id, 1, t0) != RaidRules.Seed("me", ford.Id, 2, t0),
        "the seed follows the declaration time and the target revision");
    Check(RaidRules.Hash("") == 0xcbf29ce484222325UL, "FNV-1a 64 offset basis (machine-independent seed)");
    int vetWins = 0, freshWins = 0;
    for (long i = 0; i < 20; i++)
    {
        if (RaidRules.Resolve("me", vet, ford, t0 + i, t0 + i + RaidRules.MarchMs).Victory) vetWins++;
        if (RaidRules.Resolve("me", fresh, cairn, t0 + i, t0 + i + RaidRules.MarchMs).Victory) freshWins++;
    }
    Check(vetWins >= 18 && freshWins == 0, $"a level-30 raider beats Greywater Ford ({vetWins}/20); a fresh hero never takes High Cairn ({freshWins}/20)");
    Check(a.Victory && a.Loot["Food"] == ford.Stores["Food"] * RaidRules.LootPercent / 100 && a.Damaged is { State: BuildingState.Worn },
        $"victory takes {RaidRules.LootPercent}% of each store and wears one building ({a.Summary})");
    Check(a.Replay.Count <= RaidRules.ReplayLines && a.Replay[0].AtUnixMs == t0 && a.Replay[1].AtUnixMs == t0 + RaidRules.MarchMs
          && a.Replay.Last().Text.StartsWith("Victory") && a.Replay.Zip(a.Replay.Skip(1)).All(p => p.First.AtUnixMs <= p.Second.AtUnixMs),
        $"the replay is short, in time order, and ends with the outcome ({a.Replay.Count} lines)");
    var applied = RaidRules.Apply(ford, a);
    Check(applied.Stores["Food"] == ford.Stores["Food"] - a.Loot["Food"] && applied.Revision == ford.Revision + 1 && applied.Fallen == 1
          && ford.Stores["Food"] == 420, "Apply returns a new target (stores less loot, revision + 1); the old one is untouched");
    var lost = RaidRules.Resolve("me", fresh, cairn, t0, t0 + RaidRules.MarchMs);
    Check(!lost.Victory && lost.Loot.Count == 0 && lost.Damaged == null && RaidRules.Apply(cairn, lost).Stores["Gold"] == cairn.Stores["Gold"],
        "a repelled raid takes nothing and damages nothing");
    Check(RaidRules.Label(new VisitTile("LumberCamp", 0, 0, BuildingState.Ready)) == "Lumber Camp" && RaidRules.Label(new VisitTile("WallsCorner", 0, 0, BuildingState.Ready)) == "Walls"
          && RaidRules.Label(new VisitTile("Keep", 2, 2, BuildingState.Ready, 1, "Guildhall")) == "Guildhall", "tile names read as words");

    // The service: declare → march → resolve on the service clock → confirmed result → loot handed over once.
    long now = t0;
    var guildStore = new MemoryGuildStore();
    var raidStore = new MemoryGuildStore();
    var svc = new LocalGuildService(guildStore, () => now, raidStore);
    IGuildService asGuild = svc;
    Check(asGuild is IRaidService, "every guild service is a raid service (thin extension)");
    var first = svc.FetchRaids("me").Result;
    Check(first.Ok && first.Targets.Count == 3 && first.Raids.Count == 0 && first.Target(ford.Id)!.Stores["Food"] == 420, "the stub starts with three held provinces");
    Check(!svc.DeclareRaid("me", vet, RaidTarget.Create(RaidTargetKind.Province, "province:nowhere", "x", "y", vet, null, null)).Result.Ok, "an unknown province is refused");
    var declared = svc.DeclareRaid("me", vet, ford).Result;
    var raid = declared.Raids.Single();
    Check(declared.Ok && raid.Marching && raid.ArrivesAtUnixMs == t0 + RaidRules.MarchMs && raid.DeclaredAtUnixMs == t0
          && declared.Target(ford.Id)!.Stores["Food"] == 420, "a declared raid marches on the service clock; the defender is unchanged");
    Check(svc.DeclareRaid("me", vet, cairn).Result.Message == "Your raiders are already marching", "one raid at a time per raider");
    Check(svc.DeclareRaid("rival", vet with { Name = "Rival" }, ford).Result.Message == "Greywater Ford is already under attack", "a target under attack is refused to others");
    var cheat = vet with { AttackLevel = 9999, MaxHp = 99999, Speed = 0 };
    Check(cheat.Sane().AttackLevel == RaidFighter.MaxLevel && cheat.Sane().MaxHp == RaidFighter.MaxHpCap && cheat.Sane().Speed == RaidFighter.MinSpeed,
        "the service clamps a client's numbers");
    now = t0 + RaidRules.MarchMs - 1;
    var early = svc.FetchRaids("me").Result;
    Check(early.Raids.Single().Marching && early.Resolved.Count == 0 && early.Target(ford.Id)!.Revision == 1, "not resolved one millisecond before arrival");
    Check(!svc.ClaimRaid("me", raid.Id).Result.Ok, "nothing to collect while marching");
    now = t0 + RaidRules.MarchMs;
    var arrived = svc.FetchRaids("me").Result;
    var done = arrived.Raids.Single();
    Check(arrived.Resolved.SequenceEqual(new[] { raid.Id }) && done.Result != null && Fingerprint(done.Result!) == Fingerprint(a),
        "on arrival the service resolves it exactly as RaidRules.Resolve would offline");
    Check(arrived.Target(ford.Id)!.Stores["Food"] == 420 - a.Loot["Food"] && arrived.Target(ford.Id)!.Revision == 2
          && arrived.Target(ford.Id)!.Tiles.Any(t => t.State == BuildingState.Worn), "the defender changes only with the confirmed result");
    Check(svc.FetchRaids("me").Result.Resolved.Count == 0, "a raid resolves once");
    Check(svc.FetchRaids("rival").Result.Raids.Count == 0 && svc.FetchRaids("rival").Result.Target(ford.Id)!.Revision == 2,
        "others see the defender's new state but not your raid list");
    raidStore.FailWrites = true;
    var failedClaim = svc.ClaimRaid("me", raid.Id).Result;
    Check(!failedClaim.Ok && !failedClaim.Persisted && failedClaim.Claimed.Count == 0 && failedClaim.Raid(raid.Id)!.Unclaimed,
        "a failed ledger write leaves the raid claimable without releasing a payout");
    var beforeRetry = new LocalGuildService(guildStore, () => now, raidStore).FetchRaids("me").Result;
    Check(beforeRetry.Raid(raid.Id)!.Unclaimed, "a restarted service still sees the unclaimed payout after a failed write");
    raidStore.FailWrites = false;
    Check(svc.FetchRaids("me").Result.Persisted, "fetch retries the ledger write even without a new resolution");
    var claim = svc.ClaimRaid("me", raid.Id).Result;
    Check(claim.Ok && claim.Claimed["Food"] == a.Loot["Food"] && claim.Raid(raid.Id)!.LootClaimed, "the loot is handed over");
    var again = svc.ClaimRaid("me", raid.Id).Result;
    Check(!again.Ok && again.Claimed.Count == 0 && again.Message == "Loot already collected", "and only once");
    Check(!svc.ClaimRaid("rival", raid.Id).Result.Ok, "nobody else can collect it");
    var cool = svc.DeclareRaid("me", vet, ford).Result;
    Check(!cool.Ok && cool.Message.StartsWith("Raid Greywater Ford again in"), $"a cooldown per target ({cool.Message})");
    now = t0 + RaidRules.CooldownMs;
    Check(svc.DeclareRaid("me", vet, ford).Result.Ok, "after the cooldown the raider may return");
    now += RaidRules.MarchMs;
    var second = svc.FetchRaids("me").Result;
    Check(second.Raids.Count == 2 && second.Raids[0].Result!.Seed != a.Seed && second.Target(ford.Id)!.Revision == 3,
        "a second raid has its own seed (new time, new revision)");

    // Snapshots: the visit is never changed; the service keeps the raided state.
    var victimHero = new Hero(5, t0);
    var visit = KingdomVisit.Create("Rowan", "visit card", t0 - 60_000,
        new[] { new VisitTile("Keep", 2, 2, BuildingState.Ready), new VisitTile("Mint", 1, 4, BuildingState.Ready), new VisitTile("Grove", 5, 5, BuildingState.Ready) },
        null, KingdomModifierSnapshot.None, HeroGlance.From(victimHero), new Dictionary<string, int> { ["Gold"] = 500, ["Food"] = 100 });
    var snapTarget = RaidTarget.FromVisit(visit);
    Check(snapTarget.Id == RaidTarget.FromVisit(visit).Id && snapTarget.Kind == RaidTargetKind.Snapshot && snapTarget.Defender.MaxHp == victimHero.MaxHp
          && snapTarget.Defender.Name == "Rowan", "a snapshot has a stable target id and its saved hero defends it");
    Check(!svc.DeclareRaid("me", vet with { Name = "Rowan" }, snapTarget).Result.Ok, "you cannot raid your own hold");

    // Account-based defender identity: a card's account id rides on the target and the raid record; names are only
    // the fallback for old cards without one.
    var idVisit = KingdomVisit.Create("Rowan", "visit card", t0 - 60_000, visit.Tiles, null, KingdomModifierSnapshot.None,
        visit.Hero, visit.Stores, ownerId: " acct-rowan ");
    var idTarget = RaidTarget.FromVisit(idVisit);
    Check(idVisit.OwnerId == "acct-rowan" && idTarget.HolderId == "acct-rowan" && idTarget.Id == snapTarget.Id && snapTarget.HolderId == "",
        "a visit card's account id rides on its raid target (the target key is unchanged)");
    Check(RaidTarget.Create(RaidTargetKind.Province, "province:x", "X", "Y", vet, null, null, holderId: "z").HolderId == "",
        "provinces carry no account id");
    Check(DefenderMatch.AddressedTo("acct-rowan", "Someone", new[] { "acct-rowan" }, Array.Empty<string>())
          && !DefenderMatch.AddressedTo("acct-rowan", "Rowan", new[] { "acct-other" }, new[] { "Rowan" })
          && DefenderMatch.AddressedTo("", "ROWAN", Array.Empty<string>(), new[] { "rowan" })
          && !DefenderMatch.AddressedTo("", "Unknown", Array.Empty<string>(), new[] { "Unknown" }),
        "defender match: the account id decides; display names only for cards without one");
    var svcId = new LocalGuildService(new MemoryGuildStore(), () => now, null);
    Check(!svcId.DeclareRaid("acct-rowan", vet, idTarget).Result.Ok, "your own hold is found by account id");
    var sameName = svcId.DeclareRaid("acct-other", vet with { Name = "Rowan" }, idTarget).Result;
    Check(sameName.Ok && sameName.Raids[0].TargetHolderId == "acct-rowan",
        "a same-named stranger may raid it; the raid record keeps the holder's account id");
    foreach (var conflicting in new[] { snapTarget, idTarget with { HolderId = "acct-other-rowan" } })
    {
        var refused = svcId.DeclareRaid("other-raider", vet, conflicting).Result;
        Check(!refused.Ok && refused.Message.Contains("freshly shared visit card")
              && refused.Target(idTarget.Id)!.HolderId == "acct-rowan",
            "a reused snapshot key with a different defender is refused and the saved target keeps its holder");
    }
    var idWire = RaidWire.FromJson(RaidWire.ToJson(sameName));
    Check(idWire.Raids[0].TargetHolderId == "acct-rowan" && idWire.Target(idTarget.Id)!.HolderId == "acct-rowan"
          && !RaidWire.DeclarationToJson(vet, snapTarget).Contains("holderId"),
        "holderId survives the wire, and is left out when unknown (old shapes unchanged)");
    var svc2 = new LocalGuildService(new MemoryGuildStore(), () => now, null);
    Check(svc2.DeclareRaid("me", vet, snapTarget).Result.Ok, "raid a visited snapshot");
    now += RaidRules.MarchMs;
    var snapDone = svc2.FetchRaids("me").Result;
    var snapResult = snapDone.Raids.Single().Result!;
    Check(snapResult.Victory && snapDone.Target(snapTarget.Id)!.Stores["Gold"] == 500 - snapResult.Loot["Gold"] && visit.Stores["Gold"] == 500
          && visit.Tiles.All(t => t.State == BuildingState.Ready) && snapResult.Damaged is { Kind: not "Grove" },
        "the service ledger holds the raided state; the visit snapshot stays as it was read (groves never damaged)");
    now += RaidRules.CooldownMs;
    var tampered = snapTarget with { Stores = new Dictionary<string, int> { ["Gold"] = 99_999 } };
    svc2.DeclareRaid("me", vet, tampered).Wait();
    Check(svc2.FetchRaids("me").Result.Target(snapTarget.Id)!.Stores["Gold"] == 500 - snapResult.Loot["Gold"],
        "after first sight the ledger is authoritative (a re-sent snapshot cannot refill it)");

    // Persistence and the wire.
    Check(raidStore.Text != null && raidStore.Text.Contains("second-crown-raids"), "the stub stores the raid ledger");
    var reopened = new LocalGuildService(guildStore, () => now, raidStore);
    var back = reopened.FetchRaids("me").Result;
    Check(back.Raids.Count == 2 && back.Target(ford.Id)!.Revision == 3 && back.Raids.All(r => r.Result != null)
          && Fingerprint(back.Raids.Last().Result!) == Fingerprint(a) && back.Raids.Last().LootClaimed, "a restarted stub has the same raids, results and claims");
    var wire = RaidWire.FromJson(RaidWire.ToJson(claim));
    Check(wire.Ok && wire.Claimed["Food"] == claim.Claimed["Food"] && wire.Targets.Count == claim.Targets.Count && wire.Revision == claim.Revision
          && Fingerprint(wire.Raid(raid.Id)!.Result!) == Fingerprint(a), "a reply survives the wire (what an Oracle client would parse)");
    var (wa, wt) = RaidWire.DeclarationFromJson(RaidWire.DeclarationToJson(vet, ford));
    Check(wa == vet && wt.Id == ford.Id && wt.Stores["Food"] == 420, "a declaration survives the wire");
    bool threw;
    try { RaidWire.FromJson("{ \"wire\": 9 }"); threw = false; } catch (FormatException) { threw = true; }
    Check(threw, "an unsupported wire version is refused");
    var bad = new MemoryGuildStore("{ not json");
    var blocked = new LocalGuildService(new MemoryGuildStore(), () => now, bad);
    Check(blocked.FetchRaids("me").Result.Status == GuildReplyStatus.Unavailable && blocked.DeclareRaid("me", vet, ford).Result.Status == GuildReplyStatus.Unavailable
          && bad.Text == "{ not json" && !blocked.FlushRaids(), "an unreadable raid ledger makes raids unavailable and is never overwritten");
    Check(blocked.Fetch("me").Result.Status == GuildReplyStatus.NoGuild, "the guild half still works when the raid ledger is unavailable");
    Check(svc.Fetch("me").Result.Status == GuildReplyStatus.NoGuild && guildStore.Text == null, "raids never create or write a guild");
}

// ---- HTTP adapter: RemoteGuildService over GuildApi, the same replies as the stub, no client clock, clear failures
{
    long now = 1_900_000_000_000;
    var server = new LocalGuildService(new MemoryGuildStore(), () => now, new MemoryGuildStore());
    var sent = new List<GuildHttpRequest>();
    var loop = new FuncTransport("http://loopback.test", async r => { sent.Add(r); return await GuildApi.Handle(server, r.Path, r.Body); });
    var remote = new RemoteGuildService(loop);
    IGuildService asService = remote;
    Check(asService.Remote && remote.Endpoint == "http://loopback.test" && !remote.EverConnected, "the HTTP client is a remote IGuildService");
    Check(remote.Fetch("me").Result.Status == GuildReplyStatus.NoGuild && sent.Single().Path == GuildApi.FetchPath, "Fetch posts to /api/guild/fetch and parses NoGuild");
    var founded = remote.Found("me", "Aster", "Crownwardens").Result;
    Check(founded.Ok && founded.View!.Master!.Id == "me" && founded.View.Revision == 1 && remote.EverConnected && !remote.Unreachable,
        "Found over HTTP returns the server's view");
    var reportOverHttp = remote.ReportStores("me", Funds(1_000)).Result;
    Check(reportOverHttp.Ok && reportOverHttp.Store("Gold") == 1_000 && sent.Last().Path == GuildApi.StoresPath,
        "a store report posts to /api/guild/stores and comes back with the server's copy");
    var badStores = GuildApi.Handle(server, GuildApi.StoresPath, "{\"wire\":1,\"actor\":\"me\",\"stores\":{\"Wood\":1}}").Result;
    Check(badStores.Status == 400 && GuildWire.FromJson(badStores.Body).Status == GuildReplyStatus.Refused, "an incomplete store report is a 400 refusal");
    foreach (var s in Guild.Stores) remote.Donate("me", s, 400).Wait();
    var paid = remote.Donate("me", "Gold", 400).Result;
    Check(paid.Ok && paid.Store("Gold") == 200, "donations over HTTP are paid from the server's copy");
    var unpaid = remote.Donate("me", "Gold", 400).Result;
    Check(unpaid.Status == GuildReplyStatus.Refused && unpaid.Store("Gold") == 200 && unpaid.View!.Treasury("Gold") == 800,
        "a short donation over HTTP is refused with the server's count");
    var refused = remote.Donate("visitor", "Wood", 25).Result;
    Check(refused.Status == GuildReplyStatus.Refused && refused.Message == "Not a guild member" && refused.View!.Treasury("Wood") == 400,
        "a refusal comes back as the server's Refused with its current view");
    now += 777;
    var build = remote.StartBuild("me", "war_hall").Result;
    Check(build.Ok && build.View!.HallState("war_hall").Build == WallTimer.Start(now, Guild.BuildMsPerTier) && build.View.ServerUnixMs == now,
        "a build started over HTTP is timed on the server clock");
    Check(sent.All(r => !r.Body.Contains("UnixMs") && !r.Body.Contains("\"now\"") && !r.Body.Contains("\"time\"")),
        "no request body carries a client time");
    now += Guild.BuildMsPerTier;
    var done = remote.Fetch("me").Result;
    Check(done.Finished.SequenceEqual(new[] { "War Hall I" }) && done.View!.HallState("war_hall").Tier == 1, "a due build finishes on the server's next request");
    var pres = remote.ReportPresence("me", "Aster the Bold", "in the guild hold").Result;
    Check(pres.Ok && pres.View!.PresenceOf("me")!.Action == "in the guild hold" && pres.View.Master!.Name == "Aster the Bold", "presence over HTTP");
    var local = server.Fetch("me").Result;
    Check(remote.Fetch("me").Result.View!.StateJson() == local.View!.StateJson(), "the client's view is exactly the server's guild");
    Check(remote.UnlockTier("local-member").Result.Status == GuildReplyStatus.Refused, "rank rules are the server's (a member cannot unlock)");

    // Raids over the same transport.
    var hero = new Hero(3, now);
    foreach (var sk in SkillSet.All) hero.Skills.Set(sk, XpTable.XpForLevel(30));
    foreach (var id in new[] { "longsword", "round_shield", "mail" }) hero.Gear.Equip(Items.Find(id)!);
    var vet = RaidFighter.FromHero("Aster", hero);
    var targets = remote.FetchRaids("me").Result;
    var ford = targets.Target("province:greywater")!;
    Check(targets.Ok && targets.Targets.Count == 3, "raid targets come from the server");
    var declared = remote.DeclareRaid("me", vet, ford).Result;
    var marching = declared.Raids.Single();
    Check(declared.Ok && marching.DeclaredAtUnixMs == now && marching.ArrivesAtUnixMs == now + RaidRules.MarchMs && sent.Last().Path == GuildApi.DeclarePath,
        "a raid declared over HTTP marches on the server clock");
    now += RaidRules.MarchMs;
    var resolved = remote.FetchRaids("me").Result;
    Check(resolved.Resolved.SequenceEqual(new[] { marching.Id }) && resolved.Raid(marching.Id)!.Result != null, "the server resolves the raid after arrival");
    var claim = remote.ClaimRaid("me", marching.Id).Result;
    Check(claim.Ok == resolved.Raid(marching.Id)!.Unclaimed && !remote.ClaimRaid("me", marching.Id).Result.Ok, "loot is handed over once");

    // The protocol's own refusals.
    Check(GuildApi.Handle(server, "/api/guild/nope", "{}").Result.Status == 404, "an unknown path is 404");
    var badWire = GuildApi.Handle(server, GuildApi.FetchPath, "{\"wire\":9,\"actor\":\"me\"}").Result;
    Check(badWire.Status == 400 && GuildWire.FromJson(badWire.Body).Status == GuildReplyStatus.Refused, "an unsupported wire is 400 with a Refused reply");
    Check(GuildApi.Handle(server, GuildApi.ClaimPath, "{ not json").Result.Status == 400, "a malformed body is 400");

    // Failures: nothing usable → Unavailable with a reason, then recovery.
    bool down = true;
    var flaky = new RemoteGuildService(new FuncTransport("http://down.test", r => down
        ? throw new System.Net.Http.HttpRequestException("No connection could be made")
        : GuildApi.Handle(server, r.Path, r.Body)));
    var off = flaky.Fetch("me").Result;
    Check(off.Status == GuildReplyStatus.Unavailable && off.View == null && flaky.Unreachable && flaky.LastError!.Contains("http://down.test"),
        "an unreachable server gives Unavailable, no view, and names the endpoint");
    Check(flaky.FetchRaids("me").Result.Status == GuildReplyStatus.Unavailable, "raids are Unavailable too");
    down = false;
    Check(flaky.Fetch("me").Result.Ok && !flaky.Unreachable && flaky.LastError == null, "the next good reply clears the failure");
    var html = new RemoteGuildService(new FuncTransport("http://oracle.test", _ => System.Threading.Tasks.Task.FromResult(new GuildHttpResponse(404, "<html>Not found</html>"))));
    var notThere = html.Donate("me", "Wood", 25).Result;
    Check(notThere.Status == GuildReplyStatus.Unavailable && notThere.Message.Contains("HTTP 404") && html.Unreachable,
        "a server without these endpoints (HTTP 404, no wire body) is Unavailable");
    var garbled = new RemoteGuildService(new FuncTransport("http://garbled.test", _ => System.Threading.Tasks.Task.FromResult(new GuildHttpResponse(200, "{\"wire\":1}"))));
    Check(garbled.Fetch("me").Result.Status == GuildReplyStatus.Unavailable && garbled.LastError!.Contains("cannot read"), "an unreadable 200 is Unavailable");
    var error = new RemoteGuildService(new FuncTransport("http://error.test", r => Task.FromResult(new GuildHttpResponse(503,
        r.Path == GuildApi.DonatePath ? GuildWire.ToJson(founded) : RaidWire.ToJson(declared)))));
    Check(error.Donate("me", "Wood", 25).Result is { Status: GuildReplyStatus.Unavailable, View: null }
        && error.DeclareRaid("me", vet, ford).Result is { Status: GuildReplyStatus.Unavailable }
        && error.FailureCaption == "HTTP 503", "HTTP failures cannot confirm guild or raid changes even with an Ok wire body");
    var protocolRefusal = new RemoteGuildService(new FuncTransport("http://refused.test", _ => Task.FromResult(badWire)));
    Check(protocolRefusal.Fetch("me").Result.Status == GuildReplyStatus.Refused && protocolRefusal.EverConnected
        && !protocolRefusal.Unreachable, "a protocol 400 with a wire refusal stays distinct from a failed exchange");
    var tooLarge = new RemoteGuildService(new FuncTransport("http://limit.test", _ => Task.FromResult(new GuildHttpResponse(413,
        RaidWire.ToJson(RaidReply.Unavailable("The JSON body exceeds the 32 KiB limit.") with { Status = GuildReplyStatus.Refused })))));
    Check(tooLarge.DeclareRaid("me", vet, ford).Result is { Status: GuildReplyStatus.Refused, Message: "The JSON body exceeds the 32 KiB limit." }
        && !tooLarge.Unreachable, "a wire 413 names the size limit without treating it as a lost connection");
    var partial = new RemoteGuildService(new FuncTransport("http://partial.test", _ => Task.FromResult(new GuildHttpResponse(200,
        "{\"wire\":1,\"status\":\"Ok\"}"))));
    Check(partial.Donate("me", "Wood", 25).Result.Status == GuildReplyStatus.Unavailable
        && partial.FetchRaids("me").Result.Status == GuildReplyStatus.Unavailable, "partial Ok replies cannot confirm changes without a guild view or raid clock");
    var noBalance = new RemoteGuildService(new FuncTransport("http://no-balance.test", _ => Task.FromResult(
        new GuildHttpResponse(200, GuildWire.ToJson(founded)))));
    Check(noBalance.Donate("me", "Wood", 25).Result is { Status: GuildReplyStatus.Unavailable, View: null },
        "HTTP donation success requires the saved post-deduction store copy");
    // Game login token: sent as the request's Bearer on every guild and raid call, none when unset; 401 = sign-in refused.
    var bearers = new List<string?>();
    var signedIn = new RemoteGuildService(new FuncTransport("http://token.test", async r =>
    {
        bearers.Add(r.Bearer);
        return r.Bearer == "bad" ? new GuildHttpResponse(401, "{\"wire\":1,\"status\":\"Refused\",\"message\":\"Game sign-in was refused.\"}")
            : await GuildApi.Handle(server, r.Path, r.Body);
    }));
    signedIn.Fetch("me").Wait();
    signedIn.AccessToken = "tok-1";
    signedIn.Fetch("me").Wait();
    signedIn.FetchRaids("me").Wait();
    signedIn.ClaimRaid("me", "raid-none").Wait();
    Check(bearers.SequenceEqual(new string?[] { null, "tok-1", "tok-1", "tok-1" }), "the token rides on every guild and raid request once set, and is absent before");
    signedIn.AccessToken = "bad";
    var refusedToken = signedIn.Fetch("me").Result;
    Check(refusedToken.Status == GuildReplyStatus.Unavailable && signedIn.SignInRefused && signedIn.FailureCaption == "Sign-in refused (401)"
          && signedIn.FetchRaids("me").Result.Status == GuildReplyStatus.Unavailable, "a refused token (401) never confirms a change and says sign-in was refused");
    signedIn.AccessToken = null;
    Check(signedIn.Fetch("me").Result.Ok && !signedIn.SignInRefused && bearers.Last() == null, "clearing the token goes back to the actor field");
    // Account ids on the wire: presence names the account; LocalId rides on every body; Handle prefers accountId.
    var bodies = new List<string>();
    var withLocal = new RemoteGuildService(new FuncTransport("http://local.test", async r =>
    {
        bodies.Add(r.Body);
        return await GuildApi.Handle(server, r.Path, r.Body);
    })) { LocalId = "profile-1" };
    withLocal.ReportPresence("me", "Aster", "idle").Wait();
    withLocal.FetchRaids("me").Wait();
    Check(bodies.Count == 2 && bodies[0].Contains("\"accountId\":\"me\"") && bodies.All(b => b.Contains("\"localId\":\"profile-1\"")),
        "presence reports carry the account id; every request carries the local fallback id");
    var picked = GuildApi.Handle(server, GuildApi.FetchPath, "{\"wire\":1,\"actor\":\"nobody\",\"accountId\":\"me\"}").Result;
    Check(GuildWire.FromJson(picked.Body).View?.PresenceOf("me")?.Account == "me" && picked.Status == 200,
        "the body's account id is the identity when no token is sent");
    var timeout = new RemoteGuildService(new FuncTransport("http://slow.test", _ => throw new TaskCanceledException()));
    Check(timeout.Fetch("me").Result.Status == GuildReplyStatus.Unavailable
        && timeout.FailureCaption == "Connection timed out", "a timeout can be shown separately from a refused connection");
}

// ---- research trees: shared definitions, service clock, store-copy payment, confirm-before-apply (same text as Node)
{
    Check(ResearchTree.Techs.Count is >= 4 and <= 6 && ResearchTree.Techs.All(t => t.Cost.Count > 0 && t.DurationMs > 0 && t.Summary.Length > 0),
        $"research tree: {ResearchTree.Techs.Count} techs, each with a cost, a duration and an effect");
    string repoFile = System.IO.Path.GetFullPath(System.IO.Path.Combine(AppContext.BaseDirectory, "../../../../Game.Core/research.json"));
    Check(System.IO.File.Exists(repoFile) && System.IO.File.ReadAllText(repoFile).ReplaceLineEndings() == ResearchTree.Json.ReplaceLineEndings(),
        "the embedded tree is the research.json the Node server reads");

    var p = new ResearchProgress();
    const long t0 = 1000;
    Check(p.CanStart("nope", t0) == "No such research" && p.CanStart("tempered_steel", t0) == "Needs Field Drills"
        && p.CanStart("royal_library", t0) == "Needs Scribes' Ledger and Tempered Steel", "locked techs name what they need (Node text)");
    Check(p.Start("field_drills", t0) == "Field Drills started · ready in 30s" && p.Active == new ResearchActive("field_drills", t0, t0 + 30_000),
        "a start stamps the service clock and the tech's duration");
    Check(p.CanStart("herb_lore", t0) == "Field Drills is still under way" && p.CanStart("herb_lore", t0 + 30_000) == "Claim Field Drills first"
        && p.CanClaim("field_drills", t0 + 29_001) == "Field Drills finishes in 1s" && p.CanClaim("herb_lore", t0) == "Herb Lore is not under way",
        "one research at a time; the claim waits for the finish time");
    Check(p.CanClaim("field_drills", t0 + 30_000) == null && p.Claim("field_drills") == "Field Drills researched · +2 Attack"
        && p.CanClaim("field_drills", t0 + 30_000) == "Field Drills is already researched" && p.Status("tempered_steel", t0) == ResearchStatus.Available,
        "a claim completes the tech once and opens the next");
    var poor = new Dictionary<string, long> { ["Food"] = 80, ["Wood"] = 0, ["Stone"] = 0, ["Gold"] = 19 };
    Check(ResearchProgress.Shortfall(poor, ResearchTree.Find("herb_lore")!, out string? shortStore)
        == "Not enough Gold on the server: you have 19, Herb Lore needs 20. Nothing changed." && shortStore == "Gold", "short stores: Node text");
    Check(p.Snapshot().AttackBonus == 2 && !p.Snapshot().Library, "the claimed tech's effect is in the snapshot");

    var board = new KingdomModifierSnapshot { AttackBonus = 4, Sources = new[] { new KingdomSource("ArcheryRange", BuildingState.Ready, "Atk +4") } };
    var guildPart = new KingdomModifierSnapshot { AttackBonus = 1 };
    var all = KingdomModifierSnapshot.Combine(KingdomModifierSnapshot.WithResearch(board, p.Snapshot()), guildPart);
    Check(all.AttackBonus == 7 && all.Research?.AttackBonus == 2 && all.Guild?.AttackBonus == 1 && all.Sources.Count == 1,
        "board + research + guild add up; the research part is kept for display");
    var lib = new ResearchProgress();
    foreach (var id in new[] { "field_drills", "herb_lore", "tempered_steel", "scribes_ledger", "royal_library" }) { lib.Start(id, 1); lib.Claim(id); }
    Check(KingdomModifierSnapshot.WithResearch(KingdomModifierSnapshot.None, lib.Snapshot()).Opens("Academy"),
        "Royal Library unlocks the mastery 95% checkpoint without an Academy");

    // The stub: same rules, the stub clock, the in-memory store copy, research.json written before Ok.
    long now = 1_764_500_000_000;
    var file = new MemoryGuildStore();
    var stub = new LocalGuildService(new MemoryGuildStore(), () => now) { ResearchStore = file };
    var unreported = stub.StartResearch("me", "field_drills").Result;
    Check(unreported.Status == GuildReplyStatus.Refused && unreported.Message.Contains("no record of your stores") && file.Writes == 0,
        "the stub refuses a start before the stores were reported");
    stub.ReportStores("me", new Dictionary<string, long> { ["Food"] = 1000, ["Wood"] = 1000, ["Stone"] = 1000, ["Gold"] = 1000 }).Wait();
    var started = stub.StartResearch("me", "field_drills").Result;
    Check(started.Ok && started.Stores?["Food"] == 940 && started.Stores["Wood"] == 960 && started.View?.Active?.FinishesAtUnixMs == now + 30_000
        && file.Writes == 1, "a stub start pays from the store copy and is stored before Ok");
    var early = stub.ClaimResearch("me", "field_drills").Result;
    Check(early.Status == GuildReplyStatus.Refused && early.Claimed == null && early.Message == "Field Drills finishes in 30s", "an early claim is refused");
    now += 30_000;
    file.FailWrites = true;
    var unsaved = stub.ClaimResearch("me", "field_drills").Result;
    file.FailWrites = false;
    Check(unsaved.Status == GuildReplyStatus.Unavailable && stub.FetchResearch("me").Result.View?.IsDone("field_drills") == false,
        "a claim that cannot be stored is not applied");
    var claimed = stub.ClaimResearch("me", "field_drills").Result;
    Check(claimed.Ok && claimed.Claimed == "field_drills" && claimed.View!.IsDone("field_drills"), "a due claim is confirmed with the tech named");
    var reloaded = new LocalGuildService(new MemoryGuildStore(), () => now) { ResearchStore = new MemoryGuildStore(file.Text) };
    Check(reloaded.FetchResearch("me").Result.View?.IsDone("field_drills") == true, "research.json round trip");
    Check(new LocalGuildService(new MemoryGuildStore(), () => now) { ResearchStore = new MemoryGuildStore("{ nope") }
        .FetchResearch("me").Result.Status == GuildReplyStatus.Unavailable, "a damaged research file pauses research");
    file.FailWrites = true;
    var noSave = stub.StartResearch("me", "herb_lore").Result;
    file.FailWrites = false;
    Check(noSave.Status == GuildReplyStatus.Unavailable && stub.FetchResearch("me").Result.Stores?["Food"] == 940
        && stub.FetchResearch("me").Result.View?.Active == null, "a start that cannot be stored refunds and starts nothing");

    // Over HTTP: wire round trip, token identity, and the remote client's confirmation rule.
    var wire = ResearchWire.FromJson(ResearchWire.ToJson(claimed));
    Check(wire.Ok && wire.Claimed == "field_drills" && wire.View!.StateJson() == claimed.View.StateJson() && wire.Stores!["Food"] == 940, "research wire round trip");
    var remote = new RemoteGuildService(new FuncTransport("http://local.test", r => GuildApi.Handle(stub, r.Path, r.Body, r.Bearer == "tok" ? "me" : null)))
        { AccessToken = "tok" };
    var viaHttp = remote.StartResearch("someone", "herb_lore").Result;
    Check(viaHttp.Ok && viaHttp.View?.Active?.TechId == "herb_lore" && viaHttp.Stores?["Gold"] == 980, "the token's account starts research over HTTP");
    var forged = new RemoteGuildService(new FuncTransport("http://bad.test", _ => System.Threading.Tasks.Task.FromResult(new GuildHttpResponse(200,
        "{\"wire\":1,\"status\":\"Ok\",\"message\":\"\",\"persisted\":true,\"serverUnixMs\":5,\"research\":{\"completed\":[],\"active\":null}}"))));
    Check(forged.ClaimResearch("me", "herb_lore").Result.Status == GuildReplyStatus.Unavailable && forged.FailureCaption == "Research unconfirmed",
        "an Ok claim that does not name a completed tech is not applied");
    using var mismatched = new RemoteGuildService(new FuncTransport("http://local.test", r => System.Threading.Tasks.Task.FromResult(
        new GuildHttpResponse(200, ResearchWire.ToJson(r.Path == GuildApi.ResearchStartPath ? started : claimed)))));
    Check(mismatched.StartResearch("me", "herb_lore").Result.Status == GuildReplyStatus.Unavailable
        && mismatched.ClaimResearch("me", "herb_lore").Result.Status == GuildReplyStatus.Unavailable,
        "a stored result for a different tech cannot confirm the requested start or claim");
    var missingPersistence = System.Text.Json.Nodes.JsonNode.Parse(ResearchWire.ToJson(claimed))!.AsObject();
    missingPersistence.Remove("persisted");
    Check(!ResearchWire.FromJson(missingPersistence.ToJsonString()).ConfirmsClaim("field_drills"),
        "a claim without explicit persistence confirmation stays unconfirmed");
    var bad = GuildApi.Handle(stub, GuildApi.ResearchStartPath, "[]").Result;
    Check(bad.Status == 400 && ResearchWire.FromJson(bad.Body).Status == GuildReplyStatus.Refused, "a malformed research request is a 400 research envelope");
}

Console.WriteLine(failures == 0 ? "Game.Core check passed" : $"Game.Core check FAILED ({failures})");
return failures == 0 ? 0 : 1;

/// <summary>An <see cref="IGuildTransport"/> from a function (loopback to a stub, or a failing network).</summary>
sealed class FuncTransport(string endpoint, Func<GuildHttpRequest, System.Threading.Tasks.Task<GuildHttpResponse>> send) : IGuildTransport
{
    public string Endpoint => endpoint;
    public System.Threading.Tasks.Task<GuildHttpResponse> Send(GuildHttpRequest request) => send(request);
}
