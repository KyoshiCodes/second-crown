// The server's copy of each player's home stores (Food, Wood, Stone, Gold) for the Godot prototype.
//
// The economy still runs in the Godot client (no sim runs on the server for solo play), so income reaches this copy
// through POST /api/guild/stores: the client reports its four totals. The copy takes them, but only within the growth
// cap (see capGrowth below): a store may rise by at most STORE_GROWTH_PER_SECOND for each second of server wall-clock
// time since the copy was last written by a report, counting at most STORE_GROWTH_WINDOW_MS. A rise above that is
// clamped to the allowed maximum and the reply names the clamped stores, so a modified client cannot invent resources.
// Drops are always taken (the player spent). Raid loot the server confirmed is credited to the copy directly.
// Spending that the guild confirms happens here: a donation is checked against this copy and deducted
// from it before the reply says "Ok", and the client only debits its strip after that reply.
//
// Kept in DATA_DIR/guild/stores.json, written whole through the same temp-file-and-rename store as guild.json.
// A donation also writes a pending marker with the pre-spend balance. On startup, the guild file's lastDonationId
// tells us whether to keep the deducted balance or restore it. A research start does the same with its own marker
// (pendingResearch: the four balances before the cost) and research.json's lastSpendId (research.mjs).
//
// stores.json: { "wire": 1, "players": { "<player id>": { "Food": 120, "Wood": 75, "Stone": 0, "Gold": 10,
//                                                          "reportedAtUnixMs": 1764500000000 } } }

import { STORES } from "./guildrules.mjs";
import { WireError } from "./raidrules.mjs";

export { STORES };
/** The largest amount one store may hold (the Godot strip counts in 32-bit whole units). */
export const MAX_STORE_AMOUNT = 2147483647;
/** Players the copy remembers. A full copy refuses reports from new players (existing ones still update). */
export const MAX_STORE_PLAYERS = 5000;
const MAX_PLAYER_ID = 64;

/** Growth cap: whole units each store may gain per second of server wall-clock time since the last report. */
export const STORE_GROWTH_PER_SECOND = 60;
/** Growth cap: at most this much elapsed time counts (12 hours), so a long absence cannot bank an unlimited rise. */
export const STORE_GROWTH_WINDOW_MS = 12 * 60 * 60 * 1000;
/** Growth cap: the most one store may hold in a player's first report (no earlier copy to grow from). */
export const FIRST_REPORT_MAX = 20000;

export const SAVE_FAILED_STORES = "The server could not save your stores, so nothing changed. Try again.";

/** Reads a request's "stores" object: all four stores, whole numbers from 0 to MAX_STORE_AMOUNT. Throws WireError. */
export function storesFrom(o) {
  if (o === null || typeof o !== "object" || Array.isArray(o)) throw new WireError("stores must be an object");
  for (const key of Object.keys(o)) if (!STORES.includes(key)) throw new WireError(`unknown store '${key}'`);
  const out = {};
  for (const s of STORES) {
    const v = o[s];
    if (!Number.isInteger(v) || v < 0 || v > MAX_STORE_AMOUNT) throw new WireError(`stores.${s} must be a whole number from 0 to ${MAX_STORE_AMOUNT}`);
    out[s] = v;
  }
  return out;
}

/**
 * The growth cap. old: the saved copy ({ Food, Wood, Stone, Gold, reportedAtUnixMs }) or null for a first report;
 * reported: the client's four totals; now: the server clock (Unix ms).
 * Returns { stores, clamped }: the totals the server accepts and the names of the stores it lowered (display order).
 * A copy with no time stamp (written before the cap existed) counts the whole window.
 */
export function capGrowth(old, reported, now) {
  const stores = {}, clamped = [];
  let elapsedMs = STORE_GROWTH_WINDOW_MS;
  if (old && old.reportedAtUnixMs > 0) elapsedMs = Math.min(STORE_GROWTH_WINDOW_MS, Math.max(0, now - old.reportedAtUnixMs));
  const rise = Math.floor((STORE_GROWTH_PER_SECOND * elapsedMs) / 1000);
  for (const s of STORES) {
    const max = old ? Math.min(MAX_STORE_AMOUNT, old[s] + rise) : FIRST_REPORT_MAX;
    if (reported[s] > max && reported[s] > (old?.[s] ?? 0)) {
      stores[s] = Math.max(max, old?.[s] ?? 0);
      clamped.push(s);
    } else stores[s] = reported[s];
  }
  return { stores, clamped };
}

/** The reply note for clamped stores (the Godot client shows it as is). */
export function growthNote(clamped, stores) {
  const list = clamped.map((s) => `${s} ${stores[s].toLocaleString("en-US")}`).join(", ");
  return `Server cap: ${list}. Stores grow at most ${STORE_GROWTH_PER_SECOND} per second since your last report.`;
}

const only = (row) => Object.fromEntries(STORES.map((s) => [s, row[s]]));

/** @param {{ store: { read(): string|null, write(text: string): void } }} deps */
export function createPlayerStores({ store }) {
  let players = Object.create(null); // id -> { Food, Wood, Stone, Gold, reportedAtUnixMs }
  let dirty = false;
  let unavailableReason = null;
  let pendingDonation = null;
  let pendingResearch = null; // { id, actor, before: { Food, Wood, Stone, Gold } }

  (function load() {
    let text;
    try { text = store.read(); } catch (e) { unavailableReason = e.message; return; }
    if (text === null || text === undefined) return;
    try {
      const dto = JSON.parse(text);
      if (dto?.wire !== 1 || typeof dto.players !== "object" || dto.players === null || Array.isArray(dto.players))
        throw new Error("Expected a version 1 stores file with a players object");
      for (const [id, row] of Object.entries(dto.players)) {
        if (id.length === 0 || id.length > MAX_PLAYER_ID) throw new Error("Invalid player id in stores file");
        const clean = {};
        for (const s of STORES) {
          const value = row?.[s];
          if (!Number.isInteger(value) || value < 0 || value > MAX_STORE_AMOUNT) throw new Error(`Invalid ${s} balance in stores file`);
          clean[s] = value;
        }
        clean.reportedAtUnixMs = Number.isSafeInteger(row?.reportedAtUnixMs) ? row.reportedAtUnixMs : 0;
        players[id] = clean;
      }
      if (dto.pendingDonation != null) {
        const { id, actor, store, before } = dto.pendingDonation;
        if (typeof id !== "string" || !id || typeof actor !== "string" || !players[actor]
            || !STORES.includes(store) || !Number.isInteger(before)
            || before > MAX_STORE_AMOUNT || before <= players[actor][store])
          throw new Error("Invalid pending donation in stores file");
        pendingDonation = { id, actor, store, before };
      }
      if (dto.pendingResearch != null) {
        const { id, actor, before } = dto.pendingResearch;
        if (typeof id !== "string" || !id || typeof actor !== "string" || !players[actor] || typeof before !== "object" || before === null
            || !STORES.every((st) => Number.isInteger(before[st]) && before[st] >= players[actor][st] && before[st] <= MAX_STORE_AMOUNT))
          throw new Error("Invalid pending research in stores file");
        pendingResearch = { id, actor, before: only(before) };
      }
    } catch (e) {
      unavailableReason = e.message; // the file is left as it is
      players = Object.create(null);
    }
  })();

  function save() {
    try {
      store.write(JSON.stringify({ wire: 1, players, ...(pendingDonation ? { pendingDonation } : {}),
        ...(pendingResearch ? { pendingResearch } : {}) }, null, 2));
      dirty = false;
      return true;
    } catch {
      dirty = true;
      return false;
    }
  }

  return {
    get unavailableReason() { return unavailableReason; },

    recoverDonation(lastDonationId, guildReadable) {
      if (!pendingDonation) return;
      if (!guildReadable) {
        unavailableReason = "The guild file is needed to recover a pending donation";
        return;
      }
      const { id, actor, store, before } = pendingDonation;
      if (lastDonationId !== id) players[actor][store] = before;
      pendingDonation = null;
      save();
    },

    /**
     * Startup: research.json's lastSpendId says whether a research start that wrote stores.json also reached
     * research.json. If not, the pre-spend balances come back. researchReadable false: research.json could not be read,
     * so the copy is left alone and paused until it can be.
     */
    recoverResearch(lastSpendId, researchReadable) {
      if (!pendingResearch) return;
      if (!researchReadable) {
        unavailableReason = "The research file is needed to recover a pending research payment";
        return;
      }
      const { id, actor, before } = pendingResearch;
      if (lastSpendId !== id) Object.assign(players[actor], before);
      pendingResearch = null;
      save();
    },

    /** The player's copy ({ Food, Wood, Stone, Gold }) or null when they never reported. */
    get(id) {
      const row = players[id];
      return row ? only(row) : null;
    },

    /**
     * Takes a client report as the player's copy, within the growth cap, and writes it with the report time.
     * Unchanged numbers write nothing (and keep the earlier time stamp, so the allowance keeps growing).
     * Returns { ok: true, clamped: [store names], note } or { ok: false, message } (nothing changed).
     */
    report(id, reported, now) {
      if (String(id ?? "").trim() === "" || id.length > MAX_PLAYER_ID) return { ok: false, message: "Sign in first" };
      const old = players[id];
      if (!old && Object.keys(players).length >= MAX_STORE_PLAYERS) return { ok: false, message: "The store ledger is full" };
      const { stores, clamped } = capGrowth(old ?? null, reported, now);
      const accepted = clamped.length === 0 ? { ok: true, clamped } : { ok: true, clamped, note: growthNote(clamped, stores) };
      if (old && STORES.every((s) => old[s] === stores[s])) {
        return !dirty || save() ? accepted : { ok: false, unavailable: true, message: SAVE_FAILED_STORES };
      }
      const wasDirty = dirty;
      players[id] = { ...only(stores), reportedAtUnixMs: Math.max(now, old?.reportedAtUnixMs ?? 0) };
      if (save()) return accepted;
      if (old) players[id] = old; else delete players[id];
      dirty = wasDirty; // the failed write left the file as it was, so memory matches it again
      return { ok: false, unavailable: true, message: SAVE_FAILED_STORES };
    },

    /**
     * Why the player cannot spend `amount` of `store` (null = they can). Never changes anything.
     */
    shortfall(id, store, amount) {
      const row = players[id];
      if (!row) return "The server has no record of your stores yet. Open the guild again and retry.";
      if (row[store] < amount) return `Not enough ${store} on the server: you have ${row[store].toLocaleString("en-US")}, the donation needs ${amount.toLocaleString("en-US")}. Nothing changed.`;
      return null;
    },

    /** Deducts in memory and stages the recovery marker. The caller writes with save(). */
    spend(actor, store, amount, id) {
      const row = players[actor];
      const before = row[store];
      row[store] = before - amount;
      pendingDonation = { id, actor, store, before };
      return () => {
        row[store] = before;
        pendingDonation = null;
      };
    },

    /**
     * Adds loot the server confirmed (a claimed raid) to the copy, so the client's next report may include it without
     * hitting the growth cap. The report time stamp is kept. No copy yet: nothing to credit. A failed write is retried.
     */
    credit(id, loot) {
      const row = players[id];
      if (!row || !loot) return;
      let changed = false;
      for (const s of STORES) {
        const v = loot[s];
        if (Number.isInteger(v) && v > 0) { row[s] = Math.min(MAX_STORE_AMOUNT, row[s] + v); changed = true; }
      }
      if (changed) save();
    },

    /**
     * Deducts a research cost ({ Wood: 40, ... }) in memory and stages the recovery marker. The caller checked the
     * balance and writes with save(). Returns the undo.
     */
    spendCost(actor, cost, id) {
      const row = players[actor];
      const before = only(row);
      for (const s of STORES) if (Number.isInteger(cost[s]) && cost[s] > 0) row[s] -= cost[s];
      pendingResearch = { id, actor, before };
      return () => {
        Object.assign(row, before);
        pendingResearch = null;
      };
    },

    // research.json now records this payment. The next stores write can omit the marker.
    confirmResearch() { pendingResearch = null; },

    // The guild file now records this donation. The next stores write can omit the marker.
    confirmDonation() { pendingDonation = null; },

    save,

    /** Writes an owed change (an undo whose write failed). True when nothing is owed now. */
    retry() { return !dirty || save(); },
  };
}
