// The server's copy of each player's home stores (Food, Wood, Stone, Gold) for the Godot prototype.
//
// The economy still runs in the Godot client (no sim runs on the server for solo play), so income reaches this copy
// through POST /api/guild/stores: the client reports its four totals and the copy takes them (prototype trust, like a
// raid snapshot). Spending that the guild confirms happens here: a donation is checked against this copy and deducted
// from it before the reply says "Ok", and the client only debits its strip after that reply.
//
// Kept in DATA_DIR/guild/stores.json, written whole through the same temp-file-and-rename store as guild.json.
// A change that cannot be written is undone, so the reply never confirms what a restart would forget. When a later
// write fails after memory moved on (a donation whose guild write failed), the copy stays "dirty" and is written again
// on the next request. No game rule lives here beyond "you cannot spend what the
// copy does not hold".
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

const only = (row) => Object.fromEntries(STORES.map((s) => [s, row[s]]));

/** @param {{ store: { read(): string|null, write(text: string): void } }} deps */
export function createPlayerStores({ store }) {
  let players = Object.create(null); // id -> { Food, Wood, Stone, Gold, reportedAtUnixMs }
  let dirty = false;
  let unavailableReason = null;

  (function load() {
    let text;
    try { text = store.read(); } catch (e) { unavailableReason = e.message; return; }
    if (text === null || text === undefined) return;
    try {
      const dto = JSON.parse(text);
      if (dto === null || typeof dto !== "object" || typeof dto.players !== "object" || dto.players === null)
        throw new Error("stores.json has no players object");
      for (const [id, row] of Object.entries(dto.players)) {
        if (id.length === 0 || id.length > MAX_PLAYER_ID) continue;
        const clean = {};
        for (const s of STORES) clean[s] = Number.isInteger(row?.[s]) ? Math.min(MAX_STORE_AMOUNT, Math.max(0, row[s])) : 0;
        clean.reportedAtUnixMs = Number.isSafeInteger(row?.reportedAtUnixMs) ? row.reportedAtUnixMs : 0;
        players[id] = clean;
      }
    } catch (e) {
      unavailableReason = e.message; // the file is left as it is
      players = Object.create(null);
    }
  })();

  function save() {
    try {
      store.write(JSON.stringify({ wire: 1, players }, null, 2));
      dirty = false;
      return true;
    } catch {
      dirty = true;
      return false;
    }
  }

  return {
    get unavailableReason() { return unavailableReason; },
    get dirty() { return dirty; },

    /** The player's copy ({ Food, Wood, Stone, Gold }) or null when they never reported. */
    get(id) {
      const row = players[id];
      return row ? only(row) : null;
    },

    /**
     * Takes a client report as the player's copy and writes it. Unchanged numbers write nothing.
     * Returns { ok: true } or { ok: false, message } (nothing changed).
     */
    report(id, stores, now) {
      if (String(id ?? "").trim() === "" || id.length > MAX_PLAYER_ID) return { ok: false, message: "Sign in first" };
      const old = players[id];
      if (!old && Object.keys(players).length >= MAX_STORE_PLAYERS) return { ok: false, message: "The store ledger is full" };
      if (old && STORES.every((s) => old[s] === stores[s])) return { ok: true, persisted: !dirty || save() };
      const wasDirty = dirty;
      players[id] = { ...only(stores), reportedAtUnixMs: now };
      if (save()) return { ok: true, persisted: true };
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

    /** Deducts in memory only (check shortfall first). Returns an undo function. The caller writes with save(). */
    spend(id, store, amount) {
      const row = players[id];
      const before = row[store];
      row[store] = before - amount;
      return () => { row[store] = before; };
    },

    save,

    /** Writes an owed change (an undo whose write failed). True when nothing is owed now. */
    retry() { return !dirty || save(); },
  };
}
