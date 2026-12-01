// Store sync between the web economy (packages/sim resources, lower-case DecimalStrings) and the server's copy of the
// player's home stores (POST /api/guild/stores, Food/Wood/Stone/Gold integers 0..2147483647).
//
// Flow (see useServerHold): the web client reports its four totals on a short interval and just before a donation,
// research start or raid claim. Once the server confirms that spend, the local strip is moved onto the server's
// number, keeping whatever the local economy earned or spent while the request was in flight:
//   local = server + (localNow - reported)
// Pure functions only; no React, no I/O.

import { D, toDecimalString } from "@second-crown/sim";
import { STORES, type StoreName, type Stores } from "../net/guildApi";

/** Largest store the wire accepts (server/playerstores.mjs). */
export const WIRE_STORE_MAX = 2_147_483_647;
/** How often the web client reports its stores while the page is visible. Godot uses the same 5 s. */
export const STORE_REPORT_MS = 5_000;
/** After a failed background report, wait this long before trying again. */
export const STORE_REPORT_BACKOFF_MS = 30_000;

/** Wire store name → web resource key. */
export const RESOURCE_KEY: Record<StoreName, string> = { Food: "food", Wood: "wood", Stone: "stone", Gold: "gold" };

export interface StoreReport {
  hold: object;
  stores: Stores;
}

/** Bridge from the server panels to the local game. AppShell supplies it; tests can fake it. */
export interface LocalStores {
  /** The loaded hold and its current wire balances, or null while loading. */
  read(): StoreReport | null;
  /** Apply a post-action balance only to the hold that made the report. */
  match(server: Stores, report: StoreReport): boolean;
}

function localAmount(raw: string | undefined) {
  if (raw === undefined) return D(0);
  const amount = D(raw);
  return Number.isFinite(amount.mantissa) && Number.isFinite(amount.exponent) ? amount : null;
}

/** Local resources → the four wire stores: whole numbers, clamped to the wire range. */
export function toWireStores(resources: Record<string, string> | undefined | null): Stores | null {
  if (!resources) return null;
  const out = {} as Stores;
  for (const s of STORES) {
    const amount = localAmount(resources[RESOURCE_KEY[s]]);
    out[s] = amount?.gte(WIRE_STORE_MAX) ? WIRE_STORE_MAX : Math.floor(amount?.max(0).toNumber() ?? 0);
  }
  return out;
}

export const sameStores = (a: Stores | null, b: Stores | null) =>
  Boolean(a && b) && STORES.every((s) => a![s] === b![s]);

/**
 * New local resource strings after a confirmed spend. For each store:
 * Apply the difference between the confirmed balance and the report, preserving the local economy's movement.
 * Use the same decimal precision as the economy and keep any excess above the wire maximum.
 */
export function matchServer(
  resources: Record<string, string>,
  server: Stores,
  reported: Stores,
): Record<string, string> {
  const next: Record<string, string> = {};
  for (const s of STORES) {
    const key = RESOURCE_KEY[s];
    const now = localAmount(resources[key]);
    if (now === null) continue;
    const change = server[s] - reported[s]; // both fit the wire range and are exact integers
    next[key] = change === 0 && now.gte(0) ? resources[key] ?? "0" : toDecimalString(now.add(change).max(0));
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
  for (const key of Object.keys(next)) {
    const previous = st.resources[key] ?? "0";
    if (next[key] === previous) delete next[key];
    else before[key] = previous;
  }
  if (Object.keys(next).length === 0) return "Server stores confirmed.";
  Object.assign(st.resources, next);
  st.inputLog.push({
    tick: st.meta.tick,
    type: "server_stores_match",
    payload: { server, reported, before, after: next },
    issuerId: "player",
  });
  return "Stores now match the server's confirmed count.";
}
