// Research tree rules for the Godot prototype (POST /api/research/*).
// The definitions are NOT copied here: this module reads godot/core/Game.Core/research.json, the same file Game.Core
// embeds (Research.cs). The rule functions are a line-for-line port of ResearchProgress in Research.cs, message for
// message. Pure: no clock, no I/O after the one-time read, no packages/sim. The caller passes "now" (the server clock).
//
// A player's progress is a plain object: { completed: ["field_drills"], active: { id, startedAtUnixMs, finishesAtUnixMs } | null }.

import fs from "node:fs";
import { fileURLToPath } from "node:url";
import { STORES, countdown } from "./guildrules.mjs";

/** The shared definitions file (also embedded in Game.Core). */
export const RESEARCH_FILE = fileURLToPath(new URL("../godot/core/Game.Core/research.json", import.meta.url));

/** Reads and checks a definitions file's text (same checks as ResearchTree.Parse). Throws Error. */
export function parseTree(text) {
  const o = JSON.parse(text);
  if (o?.wire !== 1) throw new Error("research tree wire must be 1");
  if (!Array.isArray(o.techs)) throw new Error("research tree has no techs");
  const list = [];
  for (const t of o.techs) {
    const id = typeof t?.id === "string" ? t.id : "";
    if (id === "" || list.some((x) => x.id === id)) throw new Error(`bad or repeated tech id '${id}'`);
    const needs = Array.isArray(t.needs) ? t.needs.map(String) : [];
    for (const n of needs) if (!list.some((x) => x.id === n)) throw new Error(`${id} needs '${n}', which must come earlier`);
    const cost = {};
    for (const [k, v] of Object.entries(t.cost ?? {})) {
      if (!STORES.includes(k)) throw new Error(`${id} costs an unknown store '${k}'`);
      if (!Number.isInteger(v) || v <= 0) throw new Error(`${id} cost ${k} must be positive`);
      cost[k] = v;
    }
    if (!Number.isInteger(t.durationMs) || t.durationMs <= 0) throw new Error(`${id} needs a positive durationMs`);
    const e = t.effect ?? {};
    const int = (k) => (Number.isInteger(e[k]) ? e[k] : 0);
    list.push(Object.freeze({
      id, name: typeof t.name === "string" ? t.name : id, needs: Object.freeze(needs), cost: Object.freeze(cost),
      durationMs: t.durationMs, summary: typeof t.summary === "string" ? t.summary : "",
      effect: Object.freeze({
        attackBonus: int("attackBonus"), strengthBonus: int("strengthBonus"), defenceBonus: int("defenceBonus"),
        maxHpBonus: int("maxHpBonus"), xpBonusPercent: int("xpBonusPercent"),
        offlineCapBonusMs: Number.isSafeInteger(e.offlineCapBonusMs) ? e.offlineCapBonusMs : 0, library: e.library === true,
      }),
    }));
  }
  return Object.freeze(list);
}

/** The research tree, in display order. */
export const TECHS = parseTree(fs.readFileSync(RESEARCH_FILE, "utf8"));

export const tech = (id) => TECHS.find((t) => t.id === id) || null;
const nameOf = (id) => tech(id)?.name ?? id;

export const emptyProgress = () => ({ completed: [], active: null });

/** "1,234" (C# "N0" with the invariant culture). */
const n0 = (v) => v.toLocaleString("en-US");

/** Why `id` cannot start now, before stores are checked (null = it can). ResearchProgress.CanStart. */
export function canStart(p, id, now) {
  const t = tech(id);
  if (!t) return "No such research";
  if (p.completed.includes(t.id)) return `${t.name} is already researched`;
  if (p.active) {
    const name = nameOf(p.active.id);
    if (p.active.id === t.id) return `${t.name} is already under way`;
    return now >= p.active.finishesAtUnixMs ? `Claim ${name} first` : `${name} is still under way`;
  }
  const missing = t.needs.filter((n) => !p.completed.includes(n)).map(nameOf);
  return missing.length > 0 ? `Needs ${missing.join(" and ")}` : null;
}

/**
 * Why the stores cannot pay for `t` (null = they can). stores null = the server has no copy yet.
 * Returns { message, shortStore } or null. ResearchProgress.Shortfall.
 */
export function shortfall(stores, t) {
  if (!stores) return { message: "The server has no record of your stores yet. Wait a moment for the store sync and retry.", shortStore: null };
  for (const s of STORES) {
    const need = t.cost[s];
    if (!need) continue;
    const have = stores[s] ?? 0;
    if (have >= need) continue;
    return { message: `Not enough ${s} on the server: you have ${n0(have)}, ${t.name} needs ${n0(need)}. Nothing changed.`, shortStore: s };
  }
  return null;
}

/** Starts (the caller checked canStart and paid). Returns the Ok message. */
export function start(p, id, now) {
  const t = tech(id);
  p.active = { id: t.id, startedAtUnixMs: now, finishesAtUnixMs: now + t.durationMs };
  return `${t.name} started · ready in ${countdown(t.durationMs)}`;
}

/** Why `id` cannot be claimed now (null = it can). ResearchProgress.CanClaim. */
export function canClaim(p, id, now) {
  const t = tech(id);
  if (!t) return "No such research";
  if (p.completed.includes(t.id)) return `${t.name} is already researched`;
  if (p.active?.id !== t.id) return `${t.name} is not under way`;
  return now >= p.active.finishesAtUnixMs ? null : `${t.name} finishes in ${countdown(p.active.finishesAtUnixMs - now)}`;
}

/** Claims the finished research (the caller checked canClaim). Returns the Ok message. */
export function claim(p, id) {
  const t = tech(id);
  p.completed = TECHS.filter((x) => x.id === t.id || p.completed.includes(x.id)).map((x) => x.id);
  p.active = null;
  return `${t.name} researched · ${t.summary}`;
}

/** Reads one player's saved progress (ResearchProgress.FromJsonObject): unknown ids dropped, bad shapes throw. */
export function progressFrom(o) {
  if (o === null || o === undefined) return emptyProgress();
  if (typeof o !== "object" || Array.isArray(o)) throw new Error("research progress must be an object");
  const done = new Set();
  for (const id of Array.isArray(o.completed) ? o.completed : []) {
    if (typeof id !== "string") throw new Error("empty completed entry");
    if (tech(id)) done.add(id);
  }
  let active = null;
  if (o.active != null) {
    const { id, startedAtUnixMs: start, finishesAtUnixMs: end } = o.active;
    if (!Number.isSafeInteger(start) || !Number.isSafeInteger(end) || start <= 0 || end < start) throw new Error("research times are not valid");
    if (typeof id === "string" && tech(id) && !done.has(id)) active = { id, startedAtUnixMs: start, finishesAtUnixMs: end };
  }
  return { completed: TECHS.filter((t) => done.has(t.id)).map((t) => t.id), active };
}

/** The wire / save shape (ResearchProgress.ToJsonObject). */
export const progressJson = (p) => ({ completed: [...p.completed], active: p.active ? { ...p.active } : null });
