// Guild presence that survives a restart (DATA_DIR/guild/presence.json): who was last seen, when (server wall clock,
// Unix ms) and doing what. Written whole through createTextFileStore (temp file + rename), the same as guild.json.
//
// Identity is the actor id the HTTP layer resolved: the login token's account id when the request carried a valid
// bearer token, else the body's "accountId" (or "actor"). Each entry carries that id as "accountId" (the same value
// as "id": presence is keyed by account, never by display name). An entry remembers whether its last report came
// with a token ("signedIn").
//
// Writes are coalesced: a new member, a changed action or name, or a token change is written at once; a repeat of
// the same action is written at most every PRESENCE_WRITE_EVERY_MS (flush() writes anything still pending, and
// index.mjs calls it on a timer and on shutdown). A failed write keeps the entry in memory and is retried.
// An unreadable file is never overwritten: presence then runs in memory only and unavailableReason says why.
// No game rule lives here, and presence never blocks a guild change.

export const PRESENCE_VERSION = 1;
export const PRESENCE_WRITE_EVERY_MS = 15_000;
/** Entries kept (the oldest last-seen is dropped first). One guild per server, so this is generous. */
export const MAX_PRESENCE = 500;
const MAX_ID = 64, MAX_NAME = 48, MAX_ACTION = 64;

const text = (v, max) => (typeof v === "string" ? v.trim().slice(0, max) : "");

/**
 * @param {{ store: { read(): string|null, write(text: string): void }, clock: () => number }} deps
 */
export function createPresenceLedger({ store, clock }) {
  const entries = new Map(); // id -> { id, accountId, name, lastActiveUnixMs, action, signedIn }
  let unavailableReason = null;
  let dirty = false;
  let lastWriteMs = 0;
  let loadedFromFile = false;

  (function load() {
    let raw;
    try { raw = store.read(); } catch (e) { unavailableReason = e.message; return; }
    if (raw === null || raw === undefined) return;
    try {
      const dto = JSON.parse(raw);
      if (dto === null || typeof dto !== "object" || !Array.isArray(dto.entries)) throw new Error("presence.json has no entries list");
      if (dto.version !== PRESENCE_VERSION) throw new Error(`presence.json version ${dto.version} is not supported`);
      const now = clock();
      lastWriteMs = Number.isSafeInteger(dto.savedAtUnixMs) ? Math.max(0, Math.min(dto.savedAtUnixMs, now)) : 0;
      for (const e of dto.entries) {
        const id = text(e?.id, MAX_ID);
        if (!id) continue;
        let at = Number.isSafeInteger(e.lastActiveUnixMs) && e.lastActiveUnixMs > 0 ? e.lastActiveUnixMs : 0;
        if (at > now) at = now; // the OS clock was set back since the save: never "seen in the future"
        entries.set(id, { id, accountId: id, name: text(e.name, MAX_NAME), lastActiveUnixMs: at, action: text(e.action, MAX_ACTION), signedIn: e.signedIn === true });
      }
      trim();
      loadedFromFile = true;
    } catch (e) {
      unavailableReason = e.message; // the file is left as it is
      entries.clear();
    }
  })();

  function save(now) {
    if (unavailableReason !== null) return false;
    try {
      const list = [...entries.values()].sort((a, b) => b.lastActiveUnixMs - a.lastActiveUnixMs || (a.id < b.id ? -1 : 1));
      store.write(JSON.stringify({ version: PRESENCE_VERSION, savedAtUnixMs: now, entries: list }, null, 2));
      dirty = false;
      lastWriteMs = now;
      return true;
    } catch {
      dirty = true;
      return false;
    }
  }

  function trim() {
    while (entries.size > MAX_PRESENCE) {
      let oldest = null;
      for (const e of entries.values()) if (!oldest || e.lastActiveUnixMs < oldest.lastActiveUnixMs) oldest = e;
      entries.delete(oldest.id);
    }
  }

  return {
    get unavailableReason() { return unavailableReason; },
    get loadedFromFile() { return loadedFromFile; },
    get dirty() { return dirty; },

    /** The entry for id, or undefined. */
    get(id) {
      const e = entries.get(id);
      return e ? { ...e } : undefined;
    },

    /**
     * Records that id was seen now doing action. signedIn: true / false when the caller knows how the request was
     * identified; undefined keeps the last known value.
     */
    touch(id, name, action, now, signedIn) {
      id = text(id, MAX_ID);
      if (!id) return;
      const before = entries.get(id);
      const next = {
        id, accountId: id, name: text(name, MAX_NAME) || before?.name || "", lastActiveUnixMs: Math.max(now, before?.lastActiveUnixMs ?? 0),
        action: text(action, MAX_ACTION) || "active",
        signedIn: signedIn === undefined ? before?.signedIn === true : signedIn === true,
      };
      entries.set(id, next);
      trim();
      const changed = !before || before.action !== next.action || before.name !== next.name || before.signedIn !== next.signedIn;
      if (changed || now - lastWriteMs >= PRESENCE_WRITE_EVERY_MS) save(now);
      else dirty = true;
    },

    /** Forgets everyone (a new guild was founded). */
    clear() {
      entries.clear();
      dirty = true;
    },

    /** Writes anything still pending. True when nothing is left to write. */
    flush(now = clock()) {
      return !dirty || save(now);
    },
  };
}
