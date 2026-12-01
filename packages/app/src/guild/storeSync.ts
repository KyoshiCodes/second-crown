// Store sync between the web economy (packages/sim resources, lower-case DecimalStrings) and the server's copy of the
// player's home stores (POST /api/guild/stores, Food/Wood/Stone/Gold integers 0..2147483647).
//
// Flow (see useServerHold): the web client reports its four totals on a short interval and just before a donation,
// research start or raid claim. Once the server confirms that spend, the local strip is moved onto the server's
// number, keeping whatever the local economy earned or spent while the request was in flight:
//   local = server + (localNow - reported)
// Pure functions only; no React, no I/O.

import { STORES, type StoreName, type Stores } from "../net/guildApi";

/** Largest store the wire accepts (server/playerstores.mjs). */
export const WIRE_STORE_MAX = 2_147_483_647;
/** How often the web client reports its stores while the page is visible. Godot uses the same 5 s. */
export const STORE_REPORT_MS = 5_000;
/** After a failed background report, wait this long before trying again. */
export const STORE_REPORT_BACKOFF_MS = 30_000;

/** Wire store name → web resource key. */
export const RESOURCE_KEY: Record<StoreName, string> = { Food: "food", Wood: "wood", Stone: "stone", Gold: "gold" };

/** Bridge from the server panels to the local game. AppShell supplies it; tests can fake it. */
export interface LocalStores {
  /** The current local totals as wire stores, or null while the game has not loaded. */
  read(): Stores | null;
  /** Moves the local totals onto the server's confirmed stores (see matchServer). */
  match(server: Stores, reported: Stores): void;
}

function wireValue(raw: string | undefined): number {
  const n = Number(raw ?? "0");
  if (Number.isNaN(n) || n <= 0) return 0;
  return Math.min(WIRE_STORE_MAX, Math.floor(n));
}

/** Local resources → the four wire stores: whole numbers, clamped to the wire range. */
export function toWireStores(resources: Record<string, string> | undefined | null): Stores | null {
  if (!resources) return null;
  const out = {} as Stores;
  for (const s of STORES) out[s] = wireValue(resources[RESOURCE_KEY[s]]);
  return out;
}

export const sameStores = (a: Stores | null, b: Stores | null) =>
  Boolean(a && b) && STORES.every((s) => a![s] === b![s]);

/**
 * New local resource strings after a confirmed spend. For each store:
 * server + (localNow - reported), never below 0. A store whose local value cannot be read as a finite number
 * (beyond 1e308) is left unchanged. Values above the wire maximum keep their excess, because the report sent
 * the maximum and the difference is added back.
 */
export function matchServer(
  resources: Record<string, string>,
  server: Stores,
  reported: Stores,
): Record<string, string> {
  const next: Record<string, string> = {};
  for (const s of STORES) {
    const key = RESOURCE_KEY[s];
    const now = Number(resources[key] ?? "0");
    if (!Number.isFinite(now)) continue;
    const value = Math.max(0, server[s] + (now - reported[s]));
    next[key] = String(Number.isInteger(value) ? value : Math.round(value * 1000) / 1000);
  }
  return next;
}

/** The parts of GameState the match touches (structural, so this file needs no sim import). */
export interface MatchTarget {
  meta: { tick: number };
  resources: Record<string, string>;
  inputLog: { tick: number; type: string; payload?: unknown; issuerId?: string }[];
}

/**
 * Applies matchServer to the game state and records it as a player input (INVARIANTS #3: no out-of-band
 * mutation). Returns the status line for the shell.
 */
export function applyServerMatch(st: MatchTarget, server: Stores, reported: Stores): string {
  const next = matchServer(st.resources, server, reported);
  const before: Record<string, string> = {};
  for (const key of Object.keys(next)) before[key] = st.resources[key] ?? "0";
  Object.assign(st.resources, next);
  st.inputLog.push({
    tick: st.meta.tick,
    type: "server_stores_match",
    payload: { server, reported, before, after: next },
    issuerId: "player",
  });
  return "Stores now match the server's confirmed count.";
}
