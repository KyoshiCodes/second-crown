// Raid-defender notifications (DATA_DIR/guild/notices.json). When a raid on someone's hold is resolved, the defender
// gets one short notice: who raided, the result, whether loot was taken and which building was damaged. Written
// whole through createTextFileStore (temp file + rename), the same as guild.json.
//
// Who is the defender: the raided hold's account id (raid.holderId, copied from the visit card the raider saw). A
// notice with an account id ("defenderId") goes only to the caller whose identity is that id: the login token's
// account when signed in, else the request's account id (the client's stable local fallback id). Display names are
// not used for it, so two players with the same name never get each other's notices.
// Fallback for old visit cards that carry no account id: the notice is addressed to the holder's display name,
// compared without case, and the first account whose known name matches (token account name, guild member name or
// last presence name) receives it. A province's holder is a rival house, not a player, so province raids make no
// notice. A notice is sent once on the defender's next guild or raid fetch and then marked read. If the "read" write
// fails, a restart can send it again; the client skips IDs it has already shown.
//
// A notice is keyed by its raid (id + declaration time), so a raid that is resolved again after a restart (its
// raids.json write had failed) never makes a second one. No game rule lives here; the text follows the raid result.

import { tileLabel, accountIdText } from "./raidrules.mjs";
import { STORES } from "./guildrules.mjs";

export const NOTICES_VERSION = 1;
/** Notices kept on disk (read ones are dropped first). */
export const MAX_NOTICES = 200;
/** Unread notices handed out in one reply (the rest come with the next fetch). */
export const NOTICES_PER_REPLY = 8;

export const defenderKey = (name) => String(name ?? "").trim().toLowerCase();
const NOBODY = new Set(["", "unknown"]);

/**
 * The matching rule (one place for notices and for the guild service's "is this raid on the caller's hold"):
 * a hold with an account id matches only that id; a hold without one (old visit card) matches by display name.
 * ids: the caller's account ids; names: the caller's known display names.
 */
export function addressedTo(holderId, holderName, ids, names) {
  const id = accountIdText(holderId);
  if (id) return ids.has(id);
  const key = defenderKey(holderName);
  if (NOBODY.has(key)) return false;
  for (const n of names) if (defenderKey(n) === key) return true;
  return false;
}

/** The notice text for a resolved raid (the Godot stub builds the same text in DefenderNotice.cs). */
export function noticeFor(raid) {
  const r = raid.result;
  const lootKeys = STORES.filter((s) => (r.loot?.[s] ?? 0) > 0);
  const lootTaken = r.outcome === "Victory" && lootKeys.length > 0;
  const damaged = r.outcome === "Victory" && r.damaged
    ? { label: tileLabel(r.damaged), state: r.damaged.state === "Damaged" ? "damaged" : "worn" } : null;
  const raider = raid.attackerName || "A raider";
  const parts = [r.outcome === "Victory"
    ? `${raider} raided ${raid.targetName}. Your defenders fell.`
    : `${raider} raided ${raid.targetName}. Your defenders held.`];
  parts.push(lootTaken ? `Taken: ${lootKeys.map((s) => `${r.loot[s]} ${s}`).join(", ")}.` : "No loot was taken.");
  if (damaged) parts.push(`${damaged.label} was left ${damaged.state}.`);
  return {
    raidId: raid.id, declaredAtUnixMs: raid.declaredAtUnixMs, atUnixMs: r.endedAtUnixMs || raid.arrivesAtUnixMs,
    raider, target: raid.targetName, holder: raid.holder, outcome: r.outcome,
    lootTaken, loot: lootTaken ? Object.fromEntries(lootKeys.map((s) => [s, r.loot[s]])) : {}, damaged,
    title: r.outcome === "Victory" ? "Your hold was raided" : "Raid repelled",
    text: parts.join(" "),
  };
}

/** What a reply carries for one notice (no addressing or bookkeeping fields). */
const wireNotice = (n) => ({
  id: n.id, raidId: n.raidId, atUnixMs: n.atUnixMs, raider: n.raider, target: n.target, outcome: n.outcome,
  lootTaken: n.lootTaken, loot: { ...n.loot }, damaged: n.damaged ? { ...n.damaged } : null, title: n.title, text: n.text,
});

/**
 * @param {{ store: { read(): string|null, write(text: string): void } }} deps
 */
export function createNoticeLedger({ store }) {
  let notices = []; // oldest first
  let nextId = 1;
  let unavailableReason = null;
  let loadedFromFile = false;
  let dirty = false;

  (function load() {
    let raw;
    try { raw = store.read(); } catch (e) { unavailableReason = e.message; return; }
    if (raw === null || raw === undefined) return;
    try {
      const dto = JSON.parse(raw);
      if (dto === null || typeof dto !== "object" || !Array.isArray(dto.notices)) throw new Error("notices.json has no notices list");
      if (dto.version !== NOTICES_VERSION) throw new Error(`notices.json version ${dto.version} is not supported`);
      notices = dto.notices.filter((n) => n && typeof n.id === "string" && typeof n.raidId === "string" && typeof n.defender === "string");
      nextId = Math.max(Number.isSafeInteger(dto.nextId) ? dto.nextId : 1, notices.length + 1);
      loadedFromFile = true;
    } catch (e) {
      unavailableReason = e.message; // the file is left as it is
      notices = [];
    }
  })();

  function save(now) {
    if (unavailableReason !== null) return false;
    try {
      store.write(JSON.stringify({ version: NOTICES_VERSION, nextId, savedAtUnixMs: now, notices }, null, 2));
      dirty = false;
      return true;
    } catch {
      dirty = true;
      return false;
    }
  }

  function trim() {
    while (notices.length > MAX_NOTICES) {
      const i = notices.findIndex((n) => n.read);
      notices.splice(i >= 0 ? i : 0, 1);
    }
  }

  return {
    get unavailableReason() { return unavailableReason; },
    get loadedFromFile() { return loadedFromFile; },
    get dirty() { return dirty; },
    flush(now) { return unavailableReason === null && (!dirty || save(now)); },
    /** Every notice (tests and diagnostics). */
    all: () => structuredClone(notices),

    /**
     * Records the defender notice for a resolved snapshot raid (once per raid). Returns true when one was added.
     * Not written here: call save() (the guild service does after a batch of resolutions).
     */
    record(raid) {
      if (unavailableReason !== null || raid?.status !== "Resolved" || !raid.result || raid.kind !== "Snapshot") return false;
      const defender = defenderKey(raid.holder);
      const defenderId = accountIdText(raid.holderId);
      if (!defenderId && NOBODY.has(defender)) return false;
      if (notices.some((n) => n.raidId === raid.id && n.declaredAtUnixMs === raid.declaredAtUnixMs)) return false;
      notices.push({ id: `notice-${nextId++}`, defender, ...(defenderId ? { defenderId } : {}), read: false, readAtUnixMs: 0,
        ...noticeFor(raid) });
      trim();
      dirty = true;
      return true;
    },

    /**
     * Unread notices for the caller (oldest first, at most NOTICES_PER_REPLY), marked read and written. ids: the
     * caller's account ids; names: their display names (used only for notices without a defenderId).
     * A failed write still returns them (at-least-once) and leaves the ledger dirty for the next call.
     */
    take({ ids = new Set(), names = [] }, now) {
      if (unavailableReason !== null) return [];
      if (dirty && !save(now)) return [];
      if (ids.size === 0 && [...names].every((n) => NOBODY.has(defenderKey(n)))) return [];
      const mine = notices.filter((n) => !n.read && addressedTo(n.defenderId, n.defender, ids, names)).slice(0, NOTICES_PER_REPLY);
      for (const n of mine) { n.read = true; n.readAtUnixMs = now; }
      if (mine.length > 0) save(now);
      return mine.map(wireNotice);
    },

    save,
  };
}
