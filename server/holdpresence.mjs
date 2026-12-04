// Shared hold presence for GET /hold/presence: how many OTHER signed-in players are looking at the shared hold view
// right now. "Right now" means the account asked this route within the last HOLD_PRESENCE_WINDOW_MS (server clock).
//
// Memory only: nothing is written to disk, no save, presence.json, guild or board entry is read or changed, and a
// restart starts the table empty. Identity is the login token's account id (the HTTP layer resolves it); the caller
// is never counted in its own reply. No game rule lives here: it only counts who asked.

export const HOLD_PRESENCE_WINDOW_MS = 60_000;
/** Accounts remembered at once; the oldest sighting is dropped first. */
export const MAX_HOLD_VIEWERS = 1000;

/**
 * @param {{ clock: () => number, windowMs?: number, max?: number }} deps
 */
export function createHoldPresence({ clock, windowMs = HOLD_PRESENCE_WINDOW_MS, max = MAX_HOLD_VIEWERS }) {
  const seen = new Map(); // accountId -> last sighting (ms), oldest first (Map keeps insertion order)

  function prune(now) {
    for (const [id, at] of seen) {
      if (now - at <= windowMs) break; // insertion order = sighting order, so the rest are newer
      seen.delete(id);
    }
  }

  return {
    /** Notes accountId as looking at the hold now and answers { others }: the other accounts seen in the window. */
    see(accountId) {
      const now = clock();
      prune(now);
      seen.delete(accountId);
      seen.set(accountId, now);
      while (seen.size > max) seen.delete(seen.keys().next().value);
      return { others: seen.size - 1 };
    },
    /** Accounts currently in the window (tests). */
    get size() { prune(clock()); return seen.size; },
  };
}
