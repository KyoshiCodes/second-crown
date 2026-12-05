// Hold summary for GET /hold/summary: a short, read-only digest of the signed-in player's own saved hold (the save the
// web game last sent with PUT /save). It only reads fields the save already has: resources, buildings, prestige,
// tick and settlement name. It never runs packages/sim, never applies offline progress and never writes anything, so
// the numbers are the hold as it was last saved, not a live projection. No game rule lives here.

/** Resource ids listed first, in this order; any other resource in the save follows alphabetically. */
export const RESOURCE_ORDER = ["food", "wood", "stone", "gold", "mana"];
/** At most this many building types are listed (most common first); total still counts every building. */
export const MAX_BUILDING_TYPES = 20;
const AMOUNT = /^-?\d+(\.\d+)?(e[+-]?\d+)?$/i;
const isObject = (v) => v !== null && typeof v === "object" && !Array.isArray(v);

export class HoldSummaryError extends Error {}

/**
 * @param {string} raw the saved hold JSON text
 * @param {number} savedAt server time (ms) the save was accepted
 * @returns {{ name: string|null, tick: number, prestige: number, savedAt: number,
 *   resources: Record<string, string>, buildings: { total: number, building: number, types: { type: string, count: number }[] } }}
 */
export function holdSummaryFromSave(raw, savedAt) {
  let s;
  try { s = JSON.parse(raw); } catch { throw new HoldSummaryError("Your saved hold could not be read."); }
  if (!isObject(s)) throw new HoldSummaryError("Your saved hold could not be read.");
  const flags = isObject(s.flags) ? s.flags : {};
  const tick = Number.isSafeInteger(s.meta?.tick) && s.meta.tick >= 0 ? s.meta.tick : 0;

  const resources = {};
  const stores = isObject(s.resources) ? s.resources : {};
  const ids = Object.keys(stores).filter((k) => typeof stores[k] === "string" && AMOUNT.test(stores[k]));
  const rank = (k) => { const i = RESOURCE_ORDER.indexOf(k); return i < 0 ? RESOURCE_ORDER.length : i; };
  ids.sort((a, b) => rank(a) - rank(b) || a.localeCompare(b));
  for (const k of ids.slice(0, 64)) resources[k] = stores[k];

  // The player's own buildings: realmId "player", or none (older saves).
  const own = (Array.isArray(s.buildings) ? s.buildings : [])
    .filter((b) => isObject(b) && typeof b.typeId === "string" && b.typeId.length > 0 && (b.realmId == null || b.realmId === "player"));
  const counts = new Map();
  let building = 0;
  for (const b of own) {
    counts.set(b.typeId, (counts.get(b.typeId) ?? 0) + 1);
    if (typeof b.completesAtTick === "number" && b.completesAtTick > tick) building++;
  }
  const types = [...counts].map(([type, count]) => ({ type, count }))
    .sort((a, b) => b.count - a.count || a.type.localeCompare(b.type))
    .slice(0, MAX_BUILDING_TYPES);

  const prestige = Number(flags.prestige_level);
  const name = typeof flags.settlement_name === "string" && flags.settlement_name.trim().length > 0
    ? flags.settlement_name.trim().slice(0, 60) : null;
  return {
    name,
    tick,
    prestige: Number.isFinite(prestige) && prestige >= 0 ? Math.floor(prestige) : 0,
    savedAt: Number.isFinite(savedAt) ? Math.floor(savedAt) : 0,
    resources,
    buildings: { total: own.length, building, types },
  };
}
