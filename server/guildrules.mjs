// Guild rules for the Godot prototype's guild service (POST /api/guild/*).
// A line-for-line port of godot/core/Game.Core/Guild.cs and GuildSave.cs. Pure: no clock, no I/O, no
// packages/sim. The caller passes "now" (the server's clock) into every timed rule. Whole numbers only.
// If these rules move to a shared package later, this file moves as it is: nothing here imports the server.

export const MAX_TIER = 3;
/** A build or upgrade takes this long per target tier (tier 2 = 2x). */
export const BUILD_MS_PER_TIER = 20_000;
export const DONATE_STEP = 25;
export const MAX_DONATION = 10_000;
export const MAX_MEMBERS = 12;
export const MAX_NAME_LENGTH = 24;
export const MAX_ACTION_LENGTH = 40;
const LOG_LINES = 8;
export const SAVE_VERSION = 2;

/** Treasury stores, in display order (the same four as the board's strip). */
export const STORES = Object.freeze(["Food", "Wood", "Stone", "Gold"]);

/** Ranks, lowest first. The index is the rank's order. */
export const RANKS = Object.freeze(["Member", "Officer", "GuildMaster"]);
const rankOrder = (r) => RANKS.indexOf(r);

const QUARTER_HOUR_MS = 15 * 60 * 1000;

function cost(food, wood, stone, gold) {
  const d = {};
  if (food > 0) d.Food = food;
  if (wood > 0) d.Wood = wood;
  if (stone > 0) d.Stone = stone;
  if (gold > 0) d.Gold = gold;
  return d;
}

/** The halls, in display order (Guild.Halls). perTier is what each finished tier gives. */
export const HALLS = Object.freeze([
  { id: "war_hall", name: "War Hall", model: "Barracks", perTier: { attackBonus: 1, strengthBonus: 2 }, costPerTier: cost(20, 40, 30, 20), minGuildTier: 1, row: 2, col: 3 },
  { id: "sanctum", name: "Sanctum", model: "Chapel", perTier: { xpBonusPercent: 5 }, costPerTier: cost(0, 20, 40, 30), minGuildTier: 1, row: 1, col: 1 },
  { id: "hospice", name: "Hospice", model: "Infirmary", perTier: { maxHpBonus: 4 }, costPerTier: cost(40, 30, 10, 10), minGuildTier: 1, row: 3, col: 1 },
  { id: "bastion", name: "Bastion", model: "Watchtower", perTier: { defenceBonus: 2 }, costPerTier: cost(0, 30, 50, 10), minGuildTier: 1, row: 1, col: 3 },
  { id: "caravanserai", name: "Caravanserai", model: "Stables", perTier: { expeditionTicksSaved: 10 }, costPerTier: cost(40, 40, 0, 30), minGuildTier: 2, row: 3, col: 3 },
  { id: "storehouse", name: "Storehouse", model: "Granary", perTier: { offlineCapBonusMs: QUARTER_HOUR_MS }, costPerTier: cost(60, 30, 20, 0), minGuildTier: 2, row: 4, col: 2 },
]);

export const hall = (id) => HALLS.find((h) => h.id === id) || null;

/** What unlocking tier 2 / tier 3 costs. */
export function tierCost(target) {
  if (target === 2) return cost(60, 60, 80, 100);
  if (target === 3) return cost(120, 120, 160, 250);
  return {};
}

export function buildCost(def, targetTier) {
  const out = {};
  for (const [k, v] of Object.entries(def.costPerTier)) out[k] = v * targetTier;
  return out;
}

export const roman = (tier) => ({ 1: "I", 2: "II", 3: "III" })[tier] || "—";

function allows(rank, action) {
  if (action === "Donate") return true;
  if (action === "StartBuild") return rankOrder(rank) >= rankOrder("Officer");
  if (action === "UnlockTier") return rank === "GuildMaster";
  return false;
}

/** Trims a display name; blank gives the fallback, long names are cut to MAX_NAME_LENGTH. */
export function trimName(s, fallback) {
  s = String(s ?? "").trim();
  if (s.length === 0) return fallback;
  return s.length > MAX_NAME_LENGTH ? s.slice(0, MAX_NAME_LENGTH) : s;
}

// ---------------------------------------------------------------- state
// A guild is a plain object, so it clones with structuredClone and saves with JSON:
// { name, tier, treasury: { Food, Wood, Stone, Gold }, members: [{ id, name, rank, donated }],
//   halls: { [id]: { tier, start, end } }, log: [newest first] }
// A hall's build is { start, end } in Unix ms; end > start while a build is set (WallTimer.Active).

const NO_BUILD = Object.freeze({ start: 0, end: 0 });
const active = (h) => h.end > h.start;

export function newGuild(name) {
  const halls = {};
  for (const h of HALLS) halls[h.id] = { tier: 0, ...NO_BUILD };
  const treasury = {};
  for (const s of STORES) treasury[s] = 0;
  return { name: trimName(name, "Guild"), tier: 1, treasury, members: [], halls, log: [] };
}

export const member = (g, id) => g.members.find((m) => m.id === id) || null;
export const master = (g) => g.members.find((m) => m.rank === "GuildMaster") || null;

/** The hall being built (only one at a time), or null. */
export function building(g) {
  for (const h of HALLS) if (active(g.halls[h.id])) return h.id;
  return null;
}

export function note(g, line) {
  g.log.unshift(line);
  if (g.log.length > LOG_LINES) g.log.length = LOG_LINES;
}

/** Adds someone, or returns the existing member with that id. Only one guild master. */
export function addMember(g, id, name, rank) {
  const existing = member(g, id);
  if (existing) return existing;
  if (g.members.length >= MAX_MEMBERS) throw new Error("guild roster is full");
  if (rank === "GuildMaster" && master(g)) rank = "Officer";
  const m = { id, name: trimName(name, "member"), rank, donated: 0 };
  g.members.push(m);
  return m;
}

export function renameMember(g, id, name) {
  const m = member(g, id);
  if (m) m.name = trimName(name, m.name);
}

/** A new guild: the founder as guild master plus two stand-ins, as the prototype's stub does. */
export function foundGuild(name, masterId, masterName) {
  const g = newGuild(name);
  addMember(g, masterId, masterName, "GuildMaster");
  addMember(g, "local-officer", "Bryn", "Officer");
  addMember(g, "local-member", "Odo", "Member");
  note(g, `${g.name} founded by ${trimName(masterName, "you")}.`);
  return g;
}

// ---------------------------------------------------------------- checks

function short(g, c) {
  const missing = Object.entries(c)
    .filter(([k, v]) => (g.treasury[k] ?? 0) < v)
    .map(([k, v]) => `${v - (g.treasury[k] ?? 0)} ${k}`);
  return missing.length === 0 ? null : `Treasury short: ${missing.join(", ")}`;
}

/** Why memberId cannot do action now, or null when they can. */
export function can(g, memberId, action, hallId = null) {
  const m = member(g, memberId);
  if (!m) return "Not a guild member";
  if (!allows(m.rank, action)) return action === "UnlockTier" ? "Only the Guild Master unlocks tiers" : "Officers and the Guild Master build";
  if (action === "StartBuild") {
    const def = hall(hallId);
    if (!def) return "Unknown hall";
    const busy = building(g);
    if (busy) return `${hall(busy).name} is already being built`;
    const st = g.halls[def.id];
    if (g.tier < def.minGuildTier) return `Needs guild tier ${def.minGuildTier}`;
    if (st.tier >= MAX_TIER) return `${def.name} is at its highest tier`;
    if (st.tier >= g.tier) return `Unlock guild tier ${g.tier + 1} first`;
    return short(g, buildCost(def, st.tier + 1));
  }
  if (action === "UnlockTier") {
    if (g.tier >= MAX_TIER) return "Guild is at its highest tier";
    return short(g, tierCost(g.tier + 1));
  }
  return null;
}

function pay(g, c) {
  for (const [k, v] of Object.entries(c)) g.treasury[k] -= v;
}

// ---------------------------------------------------------------- actions (each returns { ok, message })

const no = (message) => ({ ok: false, message });
const done = (message) => ({ ok: true, message });

export function donate(g, memberId, store, amount) {
  const why = can(g, memberId, "Donate");
  if (why) return no(why);
  if (!STORES.includes(store)) return no(`Unknown store '${store}'`);
  if (!Number.isInteger(amount) || amount <= 0 || amount > MAX_DONATION) return no(`Donate 1–${MAX_DONATION}`);
  const m = member(g, memberId);
  g.treasury[store] += amount;
  m.donated += amount;
  note(g, `${m.name} donated ${amount} ${store}.`);
  return done(`+${amount} ${store} to the treasury`);
}

/** Starts a hall build or upgrade. It finishes at nowMs + BUILD_MS_PER_TIER x target tier (server time). */
export function startBuild(g, memberId, hallId, nowMs) {
  const why = can(g, memberId, "StartBuild", hallId);
  if (why) return no(why);
  const def = hall(hallId);
  const st = g.halls[hallId];
  const target = st.tier + 1;
  pay(g, buildCost(def, target));
  g.halls[hallId] = { tier: st.tier, start: nowMs, end: nowMs + Math.max(1, BUILD_MS_PER_TIER * target) };
  const verb = st.tier === 0 ? "started the" : "began upgrading the";
  note(g, `${member(g, memberId).name} ${verb} ${def.name} (tier ${target}).`);
  return done(`${def.name} tier ${target} under way`);
}

export function unlockTier(g, memberId) {
  const why = can(g, memberId, "UnlockTier");
  if (why) return no(why);
  pay(g, tierCost(g.tier + 1));
  g.tier++;
  note(g, `${member(g, memberId).name} raised the guild to tier ${g.tier}.`);
  return done(`Guild tier ${g.tier} unlocked`);
}

/** Finishes every build due at nowMs. Returns the names of halls that finished ("War Hall I"). */
export function update(g, nowMs) {
  const finished = [];
  for (const def of HALLS) {
    const st = g.halls[def.id];
    if (!(active(st) && nowMs >= st.end)) continue;
    const tier = st.tier + 1;
    g.halls[def.id] = { tier, ...NO_BUILD };
    finished.push(`${def.name} ${roman(tier)}`);
    note(g, `${def.name} reached tier ${tier}.`);
  }
  return finished;
}

/** The clock went back by -shiftMs: moves running builds back with it so their time left is kept. */
export function rebase(g, shiftMs) {
  if (shiftMs >= 0) return;
  for (const def of HALLS) {
    const st = g.halls[def.id];
    if (active(st)) g.halls[def.id] = { tier: st.tier, start: st.start + shiftMs, end: st.end + shiftMs };
  }
}

// ---------------------------------------------------------------- save format (GuildSave version 2)

/** The guild in the GuildSave JSON shape the Godot client reads (also the server's file format). */
export function guildToSave(g, savedAtMs) {
  const treasury = {};
  for (const s of STORES) treasury[s] = g.treasury[s] ?? 0;
  const halls = {};
  for (const def of HALLS) {
    const st = g.halls[def.id];
    halls[def.id] = { tier: st.tier, buildStartUnixMs: st.start, buildDoneUnixMs: st.end };
  }
  return {
    version: SAVE_VERSION,
    savedAtUnixMs: savedAtMs,
    name: g.name,
    tier: g.tier,
    treasury,
    members: g.members.map((m) => ({ id: m.id, name: m.name, rank: m.rank, donated: m.donated })),
    halls,
    log: [...g.log],
  };
}

export class GuildSaveError extends Error {}

const num = (v, fallback = 0) => (typeof v === "number" && Number.isFinite(v) ? Math.trunc(v) : fallback);
const clamp = (v, lo, hi) => Math.min(hi, Math.max(lo, v));

/** Reads a GuildSave object. Trims values out of range; refuses unknown halls, stores and ranks. */
export function guildFromSave(dto) {
  if (!dto || typeof dto !== "object" || Array.isArray(dto)) throw new GuildSaveError("guild save is empty");
  const version = num(dto.version);
  if (version < 1 || version > SAVE_VERSION) throw new GuildSaveError(`guild save version ${version} is not supported`);
  const savedAt = num(dto.savedAtUnixMs);
  const g = newGuild(typeof dto.name === "string" ? dto.name : "");
  g.tier = clamp(num(dto.tier, 1), 1, MAX_TIER);
  for (const [store, amount] of Object.entries(dto.treasury || {})) {
    if (!STORES.includes(store)) throw new GuildSaveError(`unknown treasury store '${store}'`);
    g.treasury[store] = Math.max(0, num(amount));
  }
  const members = Array.isArray(dto.members) ? dto.members : [];
  if (members.length === 0) throw new GuildSaveError("guild has no members");
  for (const m of members.slice(0, MAX_MEMBERS)) {
    if (!RANKS.includes(m?.rank)) throw new GuildSaveError(`unknown rank '${m?.rank}'`);
    if (typeof m.id !== "string" || m.id.trim() === "") throw new GuildSaveError("guild member without an id");
    const added = addMember(g, m.id, m.name, m.rank);
    added.donated = Math.max(0, num(m.donated));
  }
  if (!master(g)) g.members[0].rank = "GuildMaster";
  let busy = false;
  for (const [id, h] of Object.entries(dto.halls || {})) {
    const def = hall(id);
    if (!def) throw new GuildSaveError(`unknown guild hall '${id}'`);
    const tier = clamp(num(h?.tier), 0, Math.min(MAX_TIER, g.tier));
    const longest = BUILD_MS_PER_TIER * (tier + 1);
    let build = NO_BUILD;
    if (tier < g.tier && !busy) {
      if (version >= 2) {
        // Trimmed, never trusted: a build lasts exactly its tier's length.
        let doneAt = Math.max(0, num(h?.buildDoneUnixMs));
        if (savedAt > 0) doneAt = Math.min(doneAt, savedAt + longest);
        if (doneAt > 0 && num(h?.buildStartUnixMs) < doneAt) build = { start: doneAt - longest, end: doneAt };
      } else {
        const left = clamp(num(h?.buildLeftMs), 0, longest);
        if (left > 0) build = { start: savedAt + left - longest, end: savedAt + left };
      }
    }
    busy ||= active(build);
    g.halls[def.id] = { tier, ...build };
  }
  g.log = (Array.isArray(dto.log) ? dto.log : []).filter((l) => typeof l === "string").slice(0, LOG_LINES);
  return { guild: g, savedAt };
}

// ---------------------------------------------------------------- text helpers (Offline.cs / Clock.cs)

/** "42s", "1m 05s", "2h 10m" (OfflineSummary.Duration). */
export function durationText(ms) {
  const s = Math.max(0, Math.trunc(ms / 1000));
  if (s < 60) return `${s}s`;
  const m = Math.trunc(s / 60);
  const two = (n) => String(n).padStart(2, "0");
  if (m < 60) return `${m}m ${two(s % 60)}s`;
  const hours = `${Math.trunc(m / 60)}h ${two(m % 60)}m`;
  return s % 60 === 0 ? hours : `${hours} ${two(s % 60)}s`;
}

/** Time left rounded up to whole seconds (WallTimer.Countdown). */
export const countdown = (leftMs) => durationText(leftMs <= 0 ? 0 : leftMs + 999);
