using System;
using System.Collections.Generic;
using System.Linq;
using GameCore;

// Game.Core self-check and offline-summary runner (no Godot needed).
//   dotnet run --project godot/core/Game.Core.Check                  run every check (exit code 1 on a failure)
//   dotnet run --project godot/core/Game.Core.Check -- offline 3600   one offline summary for 3600 s away (seed 7)
//   dotnet run --project godot/core/Game.Core.Check -- offline 900 42 the same for 900 s with seed 42
//   dotnet run --project godot/core/Game.Core.Check -- balance        idle script vs an active player, one hour each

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
    Console.WriteLine($"{"scenario",-24}{"mode",-8}{"kills",8}{"downs",8}{"xp",10}{"taken",8}{"skills",8}");
    foreach (var sc in scenarios)
        foreach (bool active in new[] { false, true })
        {
            long k = 0, d = 0, x = 0, t = 0, u = 0;
            for (ulong seed = 1; seed <= 5; seed++)
            {
                var r = Hour(Prepared(sc, seed), active);
                k += r.Kills; d += r.Deaths; x += r.Xp; t += r.Taken; u += r.Used;
            }
            Console.WriteLine($"{sc.Label,-24}{(active ? "active" : "idle"),-8}{k,8}{d,8}{x,10}{t,8}{u,8}");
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
    guardNode["cooldowns"]!["SecondWind"] = 9999;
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

Console.WriteLine(failures == 0 ? "Game.Core check passed" : $"Game.Core check FAILED ({failures})");
return failures == 0 ? 0 : 1;
