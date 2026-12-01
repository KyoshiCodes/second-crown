// Raid-defender notifications (DATA_DIR/guild/notices.json). When a raid on someone's hold is resolved, the defender
// gets one short notice: who raided, the result, whether loot was taken and which building was damaged. Written
// whole through createTextFileStore (temp file + rename), the same as guild.json.
//
// Who is the defender: a snapshot target only knows its holder's display name (visit cards carry no account id yet),
// so a notice is addressed to that name, compared without case. A province's holder is a rival house, not a player,
// so province raids make no notice. The first account whose known name matches (token account name, guild member
// name or last presence name) receives it on its next guild or raid fetch; it is then marked read and never sent
// again. If the "read" write fails, a restart can send the notice again. The client skips IDs it has already shown.
//
// A notice is keyed by its raid (id + declaration time), so a raid that is resolved again after a restart (its
// raids.json write had failed) never makes a second one. No game rule lives here; the text follows the raid result.

import { tileLabel } from "./raidrules.mjs";
import { STORES } from "./guildrules.mjs";

export const NOTICES_VERSION = 1;
/** Notices kept on disk (read ones are dropped first). */
export const MAX_NOTICES = 200;
/** Unread notices handed out in one reply (the rest come with the next fetch). */
export const NOTICES_PER_REPLY = 8;

export const defenderKey = (name) => String(name ?? "").trim().toLowerCase();
const NOBODY = new Set(["", "unknown"]);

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
      if (NOBODY.has(defender)) return false;
      if (notices.some((n) => n.raidId === raid.id && n.declaredAtUnixMs === raid.declaredAtUnixMs)) return false;
      notices.push({ id: `notice-${nextId++}`, defender, read: false, readAtUnixMs: 0, ...noticeFor(raid) });
      trim();
      dirty = true;
      return true;
    },

    /**
     * Unread notices addressed to any of names (oldest first, at most NOTICES_PER_REPLY), marked read and written.
     * A failed write still returns them (at-least-once) and leaves the ledger dirty for the next call.
     */
    take(names, now) {
      if (unavailableReason !== null) return [];
      if (dirty && !save(now)) return [];
      const keys = new Set([...names].map(defenderKey).filter((k) => !NOBODY.has(k)));
      if (keys.size === 0) return [];
      const mine = notices.filter((n) => !n.read && keys.has(n.defender)).slice(0, NOTICES_PER_REPLY);
      for (const n of mine) { n.read = true; n.readAtUnixMs = now; }
      if (mine.length > 0) save(now);
      return mine.map(wireNotice);
    },

    save,
  };
}
