// Personal research trees for the Godot prototype (POST /api/research/fetch, /start, /claim).
//
// The tree comes from godot/core/Game.Core/research.json through researchrules.mjs (the same file Game.Core embeds).
// Time comes only from the injected server clock: a start stamps startedAtUnixMs = now and finishesAtUnixMs = now +
// the tech's duration; a claim is refused until the server clock reaches that finish time. No request carries a time.
//
// Paying: a start checks the tree rules, then the server's copy of the player's home stores (playerstores.mjs, the
// same copy donations are paid from). The cost is deducted from that copy and written to stores.json together with a
// pendingResearch marker, then the research is written to research.json with lastSpendId. Only after both writes does
// the reply say "Ok"; a failed write undoes both and answers "Unavailable". On startup, a marker whose id is not
// research.json's lastSpendId means the second write never happened, so the balances are restored.
//
// research.json (DATA_DIR/guild/research.json), written whole through a temp file and a rename (guildstore.mjs):
//   { "wire": 1, "lastSpendId": "…", "players": { "<player id>": { "completed": ["herb_lore"],
//       "active": { "id": "field_drills", "startedAtUnixMs": 1764500000000, "finishesAtUnixMs": 1764500030000 } } } }
//
// Replies (ResearchWire in godot/core/Game.Core/ResearchService.cs):
//   { wire, status, message, persisted, serverUnixMs, research: { completed, active }, stores?, shortStore?, claimed? }

import { randomUUID } from "node:crypto";
import * as R from "./researchrules.mjs";

/** Players the research ledger remembers. A full ledger refuses new players' starts (existing ones still work). */
export const MAX_RESEARCH_PLAYERS = 5000;
const MAX_PLAYER_ID = 64;

export const SAVE_FAILED_RESEARCH = "The research service could not save that, so nothing changed. Try again.";
export const SAVE_FAILED_CLAIM = "The research service could not save that claim. Try again.";

/**
 * @param {{ store: { read(): string|null, write(text: string): void },
 *           playerStores: ReturnType<import("./playerstores.mjs").createPlayerStores>,
 *           clock: () => number,
 *           onActivity?: (actorId: string, action: string, now: number) => void }} deps
 * onActivity: called after a confirmed start (the guild service uses it for presence: "researching Field Drills").
 */
export function createResearchService({ store, playerStores, clock, onActivity }) {
  let players = Object.create(null); // id -> { completed, active }
  let lastSpendId = null;
  let unavailableReason = null;

  (function load() {
    let text;
    try { text = store.read(); } catch (e) { unavailableReason = e.message; return; }
    if (text === null || text === undefined) return;
    try {
      const dto = JSON.parse(text);
      if (dto?.wire !== 1 || typeof dto.players !== "object" || dto.players === null || Array.isArray(dto.players))
        throw new Error("Expected a version 1 research file with a players object");
      for (const [id, row] of Object.entries(dto.players)) {
        if (id.length === 0 || id.length > MAX_PLAYER_ID) throw new Error("Invalid player id in research file");
        players[id] = R.progressFrom(row);
      }
      lastSpendId = typeof dto.lastSpendId === "string" ? dto.lastSpendId : null;
    } catch (e) {
      unavailableReason = e.message; // the file is left as it is
      players = Object.create(null);
    }
  })();
  playerStores.recoverResearch(lastSpendId, unavailableReason === null);

  function save() {
    try {
      const out = {};
      for (const id of Object.keys(players).sort()) {
        const p = players[id];
        if (p.active || p.completed.length > 0) out[id] = R.progressJson(p);
      }
      store.write(JSON.stringify({ wire: 1, ...(lastSpendId ? { lastSpendId } : {}), players: out }, null, 2));
      return true;
    } catch {
      return false;
    }
  }

  const progressOf = (id) => players[id] ?? R.emptyProgress();

  function reply(status, message, actorId, now, extra = {}) {
    const copy = playerStores.get(actorId);
    return {
      wire: 1, status, message, persisted: true, serverUnixMs: now,
      research: R.progressJson(progressOf(actorId)), ...(copy ? { stores: copy } : {}), ...extra,
    };
  }
  const bare = (status, message, persisted = true) => ({ wire: 1, status, message, persisted, serverUnixMs: 0 });
  const blocked = () => (unavailableReason !== null ? bare("Unavailable", "Research file not loaded on the server")
    : playerStores.unavailableReason !== null ? bare("Unavailable", "Store ledger not loaded on the server") : null);

  return {
    get unavailableReason() { return unavailableReason; },
    /** One player's progress (tests). */
    progress: (id) => R.progressJson(progressOf(id)),

    fetch(actorId) {
      const no = blocked();
      if (no) return no;
      return reply("Ok", "", actorId, clock());
    },

    /** Rules, then the store copy; deduct + write stores, then write research; "Ok" only after both. */
    start(actorId, techId) {
      const no = blocked();
      if (no) return no;
      const now = clock();
      if (String(actorId ?? "").trim() === "" || actorId.length > MAX_PLAYER_ID) return bare("Refused", "Sign in first");
      const p = progressOf(actorId);
      const why = R.canStart(p, techId, now);
      if (why) return reply("Refused", why, actorId, now);
      if (!players[actorId] && Object.keys(players).length >= MAX_RESEARCH_PLAYERS) return reply("Refused", "The research ledger is full", actorId, now);
      const t = R.tech(techId);
      const short = R.shortfall(playerStores.get(actorId), t);
      if (short) return reply("Refused", short.message, actorId, now, short.shortStore ? { shortStore: short.shortStore } : {});

      const spendId = randomUUID();
      const undoSpend = playerStores.spendCost(actorId, t.cost, spendId);
      if (!playerStores.save()) {
        undoSpend(); // the failed write left stores.json as it was
        playerStores.retry();
        return bare("Unavailable", SAVE_FAILED_RESEARCH, false);
      }
      const before = { had: actorId in players, progress: R.progressJson(p), lastSpendId };
      const next = R.progressJson(p);
      const message = R.start(next, t.id, now);
      players[actorId] = next;
      lastSpendId = spendId;
      if (!save()) {
        if (before.had) players[actorId] = before.progress; else delete players[actorId];
        lastSpendId = before.lastSpendId;
        undoSpend();
        playerStores.save(); // put the copy back; if this write fails too the copy stays dirty and is retried
        return bare("Unavailable", SAVE_FAILED_RESEARCH, false);
      }
      playerStores.confirmResearch();
      onActivity?.(actorId, `researching ${t.name}`, now);
      return reply("Ok", message, actorId, now);
    },

    /** Finishes a research whose finish time has passed on the server clock. "Ok" only after research.json is written. */
    claim(actorId, techId) {
      const no = blocked();
      if (no) return no;
      const now = clock();
      const p = progressOf(actorId);
      const why = R.canClaim(p, techId, now);
      if (why) return reply("Refused", why, actorId, now);
      const before = R.progressJson(p);
      const next = R.progressJson(p);
      const message = R.claim(next, techId);
      players[actorId] = next;
      if (!save()) {
        players[actorId] = before;
        return bare("Unavailable", SAVE_FAILED_CLAIM, false);
      }
      return reply("Ok", message, actorId, now, { claimed: techId });
    },
  };
}
