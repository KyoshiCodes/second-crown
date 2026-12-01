// Raid rules for the Godot prototype's raid service (POST /api/raids/*).
// A port of godot/core/Game.Core/Raid.cs, Rng.cs and the combat formulas in Combat.cs, plus the RaidWire
// field names (RaidWire.cs). Pure and deterministic: no clock, no I/O, no packages/sim.
// The same attacker, defender, target revision and timestamps give the same result here and in the C# core:
// 64-bit maths (FNV-1a seed, SplitMix64) runs on BigInt, every division truncates like C#.
// raid.test.mjs pins results produced by the C# core, so a drift fails `npm test`.

import { STORES, MAX_TIER } from "./guildrules.mjs";

export const MARCH_MS = 30_000;
export const COOLDOWN_MS = 5 * 60_000;
export const MAX_TICKS = 150;
export const LOOT_PERCENT = 12;
export const LOOT_CAP_PER_STORE = 250;
export const REPLAY_LINES = 9;
export const TICK_MS = 600; // Hero.TickMs
const BASE_HP = 20, HP_PER_VITALITY = 2; // Hero.BaseHp, Hero.HpPerVitality
const STYLE_BOOST = 3; // CombatRules.StyleBoost

export const STYLES = Object.freeze(["Attack", "Strength", "Defence"]);
export const TILE_STATES = Object.freeze(["Ready", "Worn", "Damaged", "Building"]);
export const TARGET_KINDS = Object.freeze(["Province", "Snapshot"]);
export const OUTCOMES = Object.freeze(["Victory", "Repelled"]);
export const RAID_STATUSES = Object.freeze(["Marching", "Resolved"]);

const MAX_LEVEL = 99, MAX_BONUS = 300, MAX_HP_CAP = 999, MIN_SPEED = 2, MAX_SPEED = 8;
const MASK = (1n << 64n) - 1n;
const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));
const div = (a, b) => Math.trunc(a / b); // C# integer division

// ---------------------------------------------------------------- hashing and random numbers

/** FNV-1a 64 over UTF-8, as a BigInt (RaidRules.Hash). */
export function fnv1a64(text) {
  let h = 0xcbf29ce484222325n;
  for (const b of Buffer.from(String(text), "utf8")) {
    h ^= BigInt(b);
    h = (h * 0x100000001b3n) & MASK;
  }
  return h;
}

export const raidSeed = (attackerId, targetId, targetRevision, declaredAtMs) =>
  fnv1a64(`raid|${attackerId}|${targetId}|${targetRevision}|${declaredAtMs}`);

/** SplitMix64 (Rng.cs). The whole state is one 64-bit number. */
export class Rng {
  constructor(seed) { this.state = BigInt.asUintN(64, BigInt(seed)); }
  nextU64() {
    this.state = (this.state + 0x9e3779b97f4a7c15n) & MASK;
    let z = this.state;
    z = ((z ^ (z >> 30n)) * 0xbf58476d1ce4e5b9n) & MASK;
    z = ((z ^ (z >> 27n)) * 0x94d049bb133111ebn) & MASK;
    return z ^ (z >> 31n);
  }
  /** [0, maxExclusive) without modulo bias. Draws nothing when maxExclusive <= 1. */
  next(maxExclusive) {
    if (maxExclusive <= 1) return 0;
    const bound = BigInt(maxExclusive);
    const limit = MASK - (MASK % bound);
    let v;
    do v = this.nextU64(); while (v >= limit);
    return Number(v % bound);
  }
  range(min, max) { return max <= min ? min : min + this.next(max - min + 1); }
  chance(permille) { return this.next(1000) < permille; }
}

// ---------------------------------------------------------------- fighters
// A fighter is the RaidWire shape: { name, att, str, def, hp, attB, strB, defB, speed, style }.

/** Clamps every number into range (RaidFighter.Sane). A service never trusts a client's numbers as they come. */
export function saneFighter(f) {
  const name = String(f?.name ?? "").trim();
  const int = (v, d) => (Number.isFinite(v) ? Math.trunc(v) : d);
  return {
    name: name.length === 0 ? "Raider" : name.length > 32 ? name.slice(0, 32) : name,
    att: clamp(int(f?.att, 1), 1, MAX_LEVEL),
    str: clamp(int(f?.str, 1), 1, MAX_LEVEL),
    def: clamp(int(f?.def, 1), 1, MAX_LEVEL),
    hp: clamp(int(f?.hp, 1), 1, MAX_HP_CAP),
    attB: clamp(int(f?.attB, 0), -MAX_BONUS, MAX_BONUS),
    strB: clamp(int(f?.strB, 0), -MAX_BONUS, MAX_BONUS),
    defB: clamp(int(f?.defB, 0), -MAX_BONUS, MAX_BONUS),
    speed: clamp(int(f?.speed, 4), MIN_SPEED, MAX_SPEED),
    style: STYLES.includes(f?.style) ? f.style : "Attack",
  };
}

const eff = (level, f, style) => level + 8 + (f.style === style ? STYLE_BOOST : 0);
const roll = (effective, bonus) => effective * (bonus + 64);
const maxHit = (f) => 1 + div(eff(f.str, f, "Strength") * (f.strB + 32), 256);
const attackRoll = (f) => roll(eff(f.att, f, "Attack"), f.attB);
const defenceRoll = (f) => roll(eff(f.def, f, "Defence"), f.defB);

function hitChancePermille(attRoll, defRoll) {
  if (attRoll <= 0) return 50;
  return clamp(div(1000 * attRoll, attRoll + Math.max(1, defRoll)), 50, 950);
}

const fighterLine = (f) => `Atk ${f.att} · Str ${f.str} · Def ${f.def} · ${f.hp} HP`;

/** The combat part of a kingdom from Ready buildings (KingdomModifierSnapshot.FromBuildings), for garrisons. */
const PER_BUILDING = {
  ArcheryRange: { attackBonus: 4 }, Barracks: { strengthBonus: 4 }, Watchtower: { defenceBonus: 3 },
  Infirmary: { maxHpBonus: 6 }, Gate: { defenceBonus: 2 },
};
export function kingdomCombat(kinds) {
  const k = { attackBonus: 0, strengthBonus: 0, defenceBonus: 0, maxHpBonus: 0 };
  for (const kind of kinds) for (const [key, v] of Object.entries(PER_BUILDING[kind] || {})) k[key] += v;
  return {
    attackBonus: Math.min(k.attackBonus, 30), strengthBonus: Math.min(k.strengthBonus, 30),
    defenceBonus: Math.min(k.defenceBonus, 30), maxHpBonus: Math.min(k.maxHpBonus, 40),
  };
}

/** A garrison captain for a hold with no hero (RaidFighter.Garrison). */
export function garrison(name, level, kingdom, units = 0) {
  const k = kingdom || { attackBonus: 0, strengthBonus: 0, defenceBonus: 0, maxHpBonus: 0 };
  level = clamp(level, 1, MAX_LEVEL);
  return saneFighter({
    name, att: level, str: level, def: level, hp: BASE_HP + HP_PER_VITALITY * level + k.maxHpBonus,
    attB: k.attackBonus, strB: k.strengthBonus, defB: k.defenceBonus + clamp(units, 0, 10), speed: 5, style: "Defence",
  });
}

// ---------------------------------------------------------------- tiles and targets
// A tile is { kind, row, col, state, tier, label }. A target is the RaidWire shape:
// { kind, id, name, holder, holderId?, defender, stores, tiles, revision, fallen, held }.
// holderId is the holder's account id (a snapshot from a visit card that carries one); it is left out when unknown
// (provinces, old cards), so targets without one stay byte-identical to the C# parity fixtures.

export const tile = (kind, row, col, state = "Ready", tier = 0, label = "") => ({ kind, row, col, state, tier, label });

export function saneTile(t) {
  return tile(String(t.kind), clamp(Math.trunc(t.row) || 0, 0, 5), clamp(Math.trunc(t.col) || 0, 0, 5),
    TILE_STATES.includes(t.state) ? t.state : "Ready", clamp(Math.trunc(t.tier) || 0, 0, MAX_TIER), String(t.label ?? ""));
}

/** RaidTarget.Create: trims names, sanitises the defender, fills every store, floors the counters. */
export const MAX_ACCOUNT_ID = 64;
/** An account id as text: trimmed, at most MAX_ACCOUNT_ID characters, "" when missing. */
export const accountIdText = (v) => (typeof v === "string" ? v.trim().slice(0, MAX_ACCOUNT_ID) : "");

export function createTarget(kind, id, name, holder, defender, stores, tiles, revision = 1, fallen = 0, held = 0, holderId = "") {
  const all = {};
  for (const s of STORES) all[s] = Math.max(0, stores && Number.isFinite(stores[s]) ? Math.trunc(stores[s]) : 0);
  name = String(name ?? "").trim();
  holder = String(holder ?? "").trim();
  return {
    kind, id,
    name: name.length === 0 ? "Unknown hold" : name,
    holder: holder.length === 0 ? "Unknown" : holder,
    ...(kind === "Snapshot" && accountIdText(holderId) ? { holderId: accountIdText(holderId) } : {}),
    defender: saneFighter(defender),
    stores: all,
    tiles: (tiles || []).map(saneTile),
    revision: Math.max(1, revision), fallen: Math.max(0, fallen), held: Math.max(0, held),
  };
}

const WEARABLE_NOT = new Set(["Grove", "Meadow", "Field", "Road", ""]);
const wearable = (kind) => !WEARABLE_NOT.has(kind);

/** A tile's display name: its label, else the kind with spaces ("LumberCamp" -> "Lumber Camp"). */
export function tileLabel(t) {
  if (t.label) return t.label;
  const kind = t.kind === "WallsCorner" ? "Walls" : t.kind ?? "";
  const upper = (c) => c !== c.toLowerCase() && c === c.toUpperCase();
  let out = "";
  for (let i = 0; i < kind.length; i++) {
    if (i > 0 && upper(kind[i]) && !upper(kind[i - 1])) out += " ";
    out += kind[i];
  }
  return out;
}

// ---------------------------------------------------------------- the fight

/**
 * Resolves a raid that set out at declaredAtMs and reached the target at arrivesAtMs (RaidRules.Resolve).
 * Returns the RaidWire result shape; seed is a decimal string (a 64-bit number does not fit a JSON number).
 */
export function resolveRaid(attackerId, attackerIn, target, declaredAtMs, arrivesAtMs) {
  const attacker = saneFighter(attackerIn);
  const defender = saneFighter(target.defender);
  const seed = raidSeed(attackerId, target.id, target.revision, declaredAtMs);
  const rng = new Rng(seed);
  let aHp = attacker.hp, dHp = defender.hp;
  let aWait = 1, dWait = Math.max(1, div(defender.speed, 2)); // raiders strike first; the garrison is a beat behind
  const aChance = hitChancePermille(attackRoll(attacker), defenceRoll(defender));
  const dChance = hitChancePermille(attackRoll(defender), defenceRoll(attacker));
  const aMax = maxHit(attacker), dMax = maxHit(defender);
  let exchanges = 0, aHits = 0, dHits = 0;
  let aHalf = false, dHalf = false;
  const notable = []; // { tick, text, rank }
  let tick;
  for (tick = 1; tick <= MAX_TICKS && aHp > 0 && dHp > 0; tick++) {
    if (--aWait <= 0) {
      aWait = attacker.speed;
      exchanges++;
      if (rng.chance(aChance)) {
        const dmg = Math.min(rng.range(1, aMax), dHp);
        dHp -= dmg;
        if (aHits++ === 0) notable.push({ tick, text: `${attacker.name} draws first blood: ${dmg} damage.`, rank: 1 });
        if (!dHalf && dHp * 2 <= defender.hp && dHp > 0) {
          dHalf = true;
          notable.push({ tick, text: `${defender.name} is down to ${dHp}/${defender.hp} HP.`, rank: 2 });
        }
        if (dHp <= 0) {
          notable.push({ tick, text: `${attacker.name} breaks ${defender.name} with a ${dmg}-point blow.`, rank: 0 });
          break;
        }
      }
    }
    if (--dWait <= 0) {
      dWait = defender.speed;
      exchanges++;
      if (rng.chance(dChance)) {
        const dmg = Math.min(rng.range(1, dMax), aHp);
        aHp -= dmg;
        if (dHits++ === 0) notable.push({ tick, text: `${defender.name} strikes back: ${dmg} damage.`, rank: 1 });
        if (!aHalf && aHp * 2 <= attacker.hp && aHp > 0) {
          aHalf = true;
          notable.push({ tick, text: `${attacker.name} is down to ${aHp}/${attacker.hp} HP.`, rank: 2 });
        }
        if (aHp <= 0) {
          notable.push({ tick, text: `${defender.name} drives the raiders off; ${attacker.name} falls back.`, rank: 0 });
          break;
        }
      }
    }
  }
  const lastTick = Math.min(tick, MAX_TICKS);
  const victory = dHp <= 0;
  if (!victory && aHp > 0) notable.push({ tick: lastTick, text: `Night falls with both sides standing; ${defender.name} holds.`, rank: 0 });

  const loot = {};
  let damaged = null;
  if (victory) {
    for (const s of STORES) {
      const take = Math.min(div((target.stores[s] ?? 0) * LOOT_PERCENT, 100), LOOT_CAP_PER_STORE);
      if (take > 0) loot[s] = take;
    }
    const candidates = target.tiles.filter((t) => (t.state === "Ready" || t.state === "Worn") && wearable(t.kind));
    if (candidates.length > 0) {
      const hit = candidates[rng.next(candidates.length)];
      damaged = { ...hit, state: hit.state === "Ready" ? "Worn" : "Damaged" };
    }
  }

  const at = (t) => arrivesAtMs + t * TICK_MS;
  const replay = [
    { at: declaredAtMs, text: `${attacker.name} declares a raid on ${target.name} (${target.holder}).` },
    { at: arrivesAtMs, text: `The raiders reach the walls: ${fighterLine(attacker)} against ${defender.name}, ${fighterLine(defender)}.` },
  ];
  // The ending always, then first blood and the half-way marks while room lasts; shown in tick order.
  // Array.prototype.sort is stable, like LINQ OrderBy.
  const keep = [...notable].sort((a, b) => a.rank - b.rank).slice(0, REPLAY_LINES - 3)
    .sort((a, b) => a.tick - b.tick || (a.rank === 0 ? 1 : 0) - (b.rank === 0 ? 1 : 0));
  for (const n of keep) replay.push({ at: at(n.tick), text: n.text });
  const lootKeys = STORES.filter((s) => s in loot);
  const spoils = victory
    ? (lootKeys.length === 0 ? "The stores are bare." : "Carried off: " + lootKeys.map((s) => `${loot[s]} ${s}`).join(", ") + ".")
      + (damaged ? ` ${tileLabel(damaged)} is left ${damaged.state === "Damaged" ? "damaged" : "worn"}.` : "")
    : "Nothing is taken.";
  replay.push({ at: at(lastTick), text: `${victory ? "Victory" : "Repelled"} after ${exchanges} exchanges. ${spoils}` });

  return {
    outcome: victory ? "Victory" : "Repelled",
    seed: seed.toString(),
    exchanges, attackerHits: aHits, defenderHits: dHits,
    attackerHp: aHp, defenderHp: Math.max(0, dHp),
    loot, damaged, replay, endedAtUnixMs: at(lastTick),
  };
}

/** The target after a confirmed raid (RaidRules.Apply). Only the service calls this. */
export function applyRaid(t, r) {
  if (r.outcome !== "Victory") return { ...t, revision: t.revision + 1, held: t.held + 1 };
  const stores = {};
  for (const [k, v] of Object.entries(t.stores)) stores[k] = Math.max(0, v - (r.loot[k] ?? 0));
  const d = r.damaged;
  const tiles = t.tiles.map((x) => (d && x.row === d.row && x.col === d.col ? d : x));
  return createTarget(t.kind, t.id, t.name, t.holder, t.defender, stores, tiles, t.revision + 1, t.fallen + 1, t.held, t.holderId);
}

export const lootTotal = (r) => Object.values(r?.loot || {}).reduce((a, b) => a + b, 0);

// ---------------------------------------------------------------- the provinces every server starts with

/** Three holds held by rival guilds, weakest first (LocalGuildService.SeedProvinces). */
export function seedProvinces() {
  const P = (id, name, holder, level, units, [food, wood, stone, gold], tiles) => {
    const list = tiles.map(([kind, row, col]) => tile(kind, row, col));
    const k = kingdomCombat(list.map((t) => (t.kind === "WallsCorner" ? "Walls" : t.kind)));
    return createTarget("Province", `province:${id}`, name, holder, garrison(`${name} garrison`, level, k, units),
      { Food: food, Wood: wood, Stone: stone, Gold: gold }, list);
  };
  return [
    P("greywater", "Greywater Ford", "the Ashen Banner", 4, 1, [420, 300, 140, 90],
      [["Keep", 2, 2], ["Farm", 4, 1], ["Granary", 4, 0], ["Cottage", 1, 2], ["LumberCamp", 1, 5]]),
    P("thornfield", "Thornfield March", "House Varr", 14, 3, [900, 700, 560, 380],
      [["Keep", 2, 2], ["Gate", 1, 0], ["Walls", 0, 1], ["Walls", 0, 2], ["Barracks", 2, 3], ["Market", 2, 4],
        ["Stables", 4, 2], ["Farm", 4, 1]]),
    P("high_cairn", "High Cairn", "the Iron Pact", 30, 6, [1500, 1200, 1500, 1100],
      [["Keep", 2, 2], ["WallsCorner", 0, 0], ["Walls", 0, 1], ["Walls", 0, 2], ["Gate", 1, 0], ["Watchtower", 0, 5],
        ["Barracks", 2, 3], ["ArcheryRange", 4, 3], ["Mint", 1, 4], ["Infirmary", 3, 0]]),
  ];
}

// ---------------------------------------------------------------- reading RaidWire JSON (strict, like RaidWire.cs)

export class WireError extends Error {}

const isObj = (v) => v !== null && typeof v === "object" && !Array.isArray(v);
export function wStr(o, key, fallback) {
  const v = o[key];
  if (v === undefined || v === null) {
    if (fallback === undefined) throw new WireError(`missing ${key}`);
    return fallback;
  }
  if (typeof v !== "string") throw new WireError(`${key} must be text`);
  return v;
}
export function wLong(o, key, fallback) {
  const v = o[key];
  if (v === undefined || v === null) return fallback;
  if (!Number.isSafeInteger(v)) throw new WireError(`${key} must be a whole number`);
  return v;
}
const wInt = (o, key, fallback) => clamp(wLong(o, key, fallback), -2147483648, 2147483647);
const wObj = (o, key) => {
  if (!isObj(o[key])) throw new WireError(`missing ${key}`);
  return o[key];
};
const wList = (o, key, max = Infinity) => (Array.isArray(o[key]) ? o[key].filter((n) => n !== null && n !== undefined) : []).slice(0, max);
const wEnum = (value, names, fallback) => (names.includes(value) ? value : fallback);

export function fighterFrom(o) {
  if (!isObj(o)) throw new WireError("fighter is not an object");
  return saneFighter({
    name: wStr(o, "name", "Raider"), att: wInt(o, "att", 1), str: wInt(o, "str", 1), def: wInt(o, "def", 1),
    hp: wInt(o, "hp", 1), attB: wInt(o, "attB", 0), strB: wInt(o, "strB", 0), defB: wInt(o, "defB", 0),
    speed: wInt(o, "speed", 4), style: wEnum(wStr(o, "style", "Attack"), STYLES, "Attack"),
  });
}

export function storesFrom(n) {
  const d = {};
  if (isObj(n)) for (const s of STORES) if (n[s] !== undefined && n[s] !== null) d[s] = Math.max(0, wInt(n, s, 0));
  return d;
}

function tileFrom(o) {
  if (!isObj(o)) throw new WireError("tile is not an object");
  return saneTile({
    kind: wStr(o, "kind"), row: wInt(o, "row", 0), col: wInt(o, "col", 0),
    state: wEnum(wStr(o, "state", "Ready"), TILE_STATES, "Ready"), tier: wInt(o, "tier", 0), label: wStr(o, "label", ""),
  });
}

/** The most tiles a target may carry (a hold board is 6 x 6). */
export const MAX_TILES = 36;

export function targetFrom(o) {
  if (!isObj(o)) throw new WireError("target is not an object");
  const kind = wStr(o, "kind");
  if (!TARGET_KINDS.includes(kind)) throw new WireError("raid target has no valid kind");
  const id = wStr(o, "id");
  if (id.length === 0) throw new WireError("raid target has no id");
  return createTarget(kind, id, wStr(o, "name", ""), wStr(o, "holder", ""), fighterFrom(wObj(o, "defender")),
    storesFrom(o.stores), wList(o, "tiles", MAX_TILES).map(tileFrom),
    wLong(o, "revision", 1), wInt(o, "fallen", 0), wInt(o, "held", 0), wStr(o, "holderId", ""));
}

function resultFrom(o) {
  const outcome = wStr(o, "outcome");
  if (!OUTCOMES.includes(outcome)) throw new WireError("raid result has no valid outcome");
  const seed = wStr(o, "seed", "0");
  return {
    outcome, seed: /^\d+$/.test(seed) ? BigInt.asUintN(64, BigInt(seed)).toString() : "0",
    exchanges: wInt(o, "exchanges", 0), attackerHits: wInt(o, "attackerHits", 0), defenderHits: wInt(o, "defenderHits", 0),
    attackerHp: wInt(o, "attackerHp", 0), defenderHp: wInt(o, "defenderHp", 0),
    loot: storesFrom(o.loot),
    damaged: isObj(o.damaged) ? tileFrom(o.damaged) : null,
    replay: wList(o, "replay").map((x) => ({ at: wLong(x, "at", 0), text: wStr(x, "text", "") })),
    endedAtUnixMs: wLong(o, "endedAtUnixMs", 0),
  };
}

export function recordFrom(o) {
  if (!isObj(o)) throw new WireError("raid is not an object");
  const status = wStr(o, "status");
  if (!RAID_STATUSES.includes(status)) throw new WireError("raid has no valid status");
  const result = isObj(o.result) ? resultFrom(o.result) : null;
  if (status === "Resolved" && !result) throw new WireError("a resolved raid has no result");
  return {
    id: wStr(o, "id"), attackerId: wStr(o, "attackerId"), attackerName: wStr(o, "attackerName", ""),
    attacker: fighterFrom(wObj(o, "attacker")), targetId: wStr(o, "targetId"), targetName: wStr(o, "targetName", ""),
    holder: wStr(o, "holder", ""),
    ...(accountIdText(wStr(o, "holderId", "")) ? { holderId: accountIdText(wStr(o, "holderId", "")) } : {}),
    kind: wEnum(wStr(o, "kind", "Province"), TARGET_KINDS, "Province"),
    targetRevision: wLong(o, "targetRevision", 1), declaredAtUnixMs: wLong(o, "declaredAtUnixMs", 0),
    arrivesAtUnixMs: wLong(o, "arrivesAtUnixMs", 0), status, result, claimed: o.claimed === true,
  };
}

/** The stored ledger (raids.json, RaidWire.LedgerToJson). */
export const LEDGER_KIND = "second-crown-raids";

export function ledgerToJson({ revision, nextId, targets, raids, pendingNoticeRaidIds }, savedAtMs) {
  return JSON.stringify({ kind: LEDGER_KIND, version: 1, savedAtUnixMs: savedAtMs, revision, nextId, targets, raids,
    pendingNoticeRaidIds }, null, 2);
}

export function ledgerFromJson(text) {
  let o;
  try { o = JSON.parse(text); } catch (e) { throw new WireError(`raid ledger is not valid: ${e.message}`); }
  if (!isObj(o)) throw new WireError("raid ledger is empty");
  if (wStr(o, "kind", "") !== LEDGER_KIND) throw new WireError("not a raid ledger");
  const v = wLong(o, "version", 0);
  if (v < 1 || v > 1) throw new WireError(`raid ledger version ${v} is not supported`);
  return {
    revision: wLong(o, "revision", 1), nextId: wLong(o, "nextId", 1),
    targets: wList(o, "targets").map(targetFrom), raids: wList(o, "raids").map(recordFrom),
    ...(Array.isArray(o.pendingNoticeRaidIds) ? { pendingNoticeRaidIds: o.pendingNoticeRaidIds.filter((id) => typeof id === "string") } : {}),
  };
}
