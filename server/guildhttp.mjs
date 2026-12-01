// The guild / raid HTTP protocol the Godot prototype's RemoteGuildService speaks (GuildApi in
// godot/core/Game.Core/GuildHttp.cs). Pure routing: it reads a request body, calls the guild service and returns
// { status, body } — no sockets, so index.mjs only moves the strings and the tests can call it directly.
//
//   POST /api/guild/fetch     { "wire": 1, "actor": "p-1" }
//   POST /api/guild/found     { "wire": 1, "actor": "p-1", "name": "Aster", "guild": "The Second Crown" }
//   POST /api/guild/donate    { "wire": 1, "actor": "p-1", "store": "Wood", "amount": 25 }
//   POST /api/guild/build     { "wire": 1, "actor": "p-1", "hall": "war_hall" }
//   POST /api/guild/tier      { "wire": 1, "actor": "p-1" }
//   POST /api/guild/presence  { "wire": 1, "actor": "p-1", "accountId": "p-1", "name": "Aster", "action": "in the guild hold" }
//   POST /api/guild/stores    { "wire": 1, "actor": "p-1", "stores": { "Food": 120, "Wood": 75, "Stone": 0, "Gold": 10 } }
//   POST /api/raids/fetch     { "wire": 1, "actor": "p-1" }
//   POST /api/raids/declare   { "wire": 1, "actor": "p-1", "attacker": { ...fighter }, "target": { ...target } }
//   POST /api/raids/claim     { "wire": 1, "actor": "p-1", "raid": "raid-3" }
//   POST /api/research/fetch  { "wire": 1, "actor": "p-1" }
//   POST /api/research/start  { "wire": 1, "actor": "p-1", "tech": "field_drills" }
//   POST /api/research/claim  { "wire": 1, "actor": "p-1", "tech": "field_drills" }
//
// /api/research/* answers with a ResearchWire body (research.mjs): a start is paid from the store copy and timed on
// the server clock; a claim succeeds only once that finish time has passed.
//
// /api/guild/fetch, /api/guild/stores and /api/raids/fetch replies may carry "notifications": unread raid-defender
// notices for the caller (notices.mjs), marked read once sent. Presence is kept in presence.json (presence.mjs).
//
// /api/guild/stores reports the player's home stores (the server keeps a copy; see playerstores.mjs). Donations are
// paid from that copy, and the donate and stores replies carry it as "stores".
//
// Service results use HTTP 200 with a GuildWire / RaidWire body, including rules refusals. HTTP request errors also
// use the corresponding wire envelope, with "Refused" for 4xx and "Unavailable" for 5xx.
// No request carries a time. Identity, strongest first: a valid game token (Authorization: Bearer) gives the token's
// account id and the body's ids are ignored; else the body's "accountId" (the client's stable account id: the server
// account when signed in, a local fallback id when offline); else "actor" (older clients). "localId" (optional) is the
// client's local fallback id; a signed-in caller also receives raid notices addressed to it (notices.mjs).

import { WireError, fighterFrom, targetFrom } from "./raidrules.mjs";
import { storesFrom } from "./playerstores.mjs";

export const WIRE = 1;
export const GUILD_API_PATHS = Object.freeze([
  "/api/guild/fetch", "/api/guild/found", "/api/guild/donate", "/api/guild/build", "/api/guild/tier",
  "/api/guild/presence", "/api/guild/stores", "/api/raids/fetch", "/api/raids/declare", "/api/raids/claim",
  "/api/research/fetch", "/api/research/start", "/api/research/claim",
]);
/** Largest request body accepted (a declaration with a full 6x6 board is about 4 KB). */
export const MAX_GUILD_BODY = 32 * 1024;
const MAX_ACTOR = 64;

/** True for any path this module answers (the thirteen endpoints and anything else under them). */
export const isGuildApiPath = (p) => p === "/api" || p === "/api/" || /^\/api\/(?:guild|raids|research)(?:\/|$)/.test(p);

export const INDEX_TEXT = "Second Crown guild, raid and research API (wire 1)\n" +
  "Use this server's origin as the Godot base URL. Leave /api off the base URL.\n" +
  "POST application/json to:\n" + GUILD_API_PATHS.join("\n") + "\n";

export function guildApiError(path, status, message, allow) {
  const envelope = { wire: WIRE, status: status >= 500 ? "Unavailable" : "Refused", message, persisted: status < 500 };
  const body = path === "/api/raids" || path.startsWith("/api/raids/")
    ? { ...envelope, revision: 0, serverUnixMs: 0, targets: [], raids: [], claimed: {}, resolved: [] }
    : path === "/api/research" || path.startsWith("/api/research/") ? { ...envelope, serverUnixMs: 0 }
    : { ...envelope, finished: [] };
  return { status, body, allow };
}

function str(o, key) {
  const v = o[key];
  if (v === undefined || v === null) return "";
  if (typeof v !== "string") throw new WireError(`${key} must be text`);
  return v;
}

function int(o, key) {
  const v = o[key];
  if (v === undefined || v === null) return 0;
  if (!Number.isInteger(v) || v < -2147483648 || v > 2147483647) throw new WireError(`${key} must be a whole number`);
  return v;
}

/**
 * Answers one API request. method: "GET" / "POST" / ...; path: URL path; bodyText: the raw body;
 * accountId: the signed-in account (from a bearer token) or null; research: the research service (research.mjs) or
 * null when this server offers none.
 * Returns { status, body } where body is an object (JSON) or a string (plain text).
 */
export function handleGuildApi(service, method, rawPath, bodyText, accountId = null, research = null) {
  const path = rawPath.length > 1 ? rawPath.replace(/\/+$/, "") : rawPath;
  if (path === "/api") return method === "GET" ? { status: 200, body: INDEX_TEXT }
    : guildApiError(path, 405, "Use GET to list the guild, raid and research endpoints.", "GET");
  if (!GUILD_API_PATHS.includes(path)) return guildApiError(path, 404, "Unknown endpoint. See GET /api for the available routes.");
  if (method !== "POST") return guildApiError(path, 405, "Use POST with a JSON body.", "POST");

  try {
    let o;
    try { o = JSON.parse(bodyText ?? ""); } catch { throw new WireError("the body is not valid JSON"); }
    if (o === null || typeof o !== "object" || Array.isArray(o)) throw new WireError("the body must be a JSON object");
    const wire = o.wire ?? 0;
    if (!Number.isInteger(wire)) throw new WireError("wire must be a whole number");
    if (wire !== WIRE) throw new WireError(`wire ${wire} is not supported`);

    const actor = accountId ?? (str(o, "accountId").trim() || str(o, "actor").trim()).slice(0, MAX_ACTOR);
    const localId = str(o, "localId").trim().slice(0, MAX_ACTOR);
    let reply;
    switch (path) {
      case "/api/guild/fetch": reply = service.fetch(actor, accountId !== null, localId); break;
      case "/api/guild/found": reply = service.found(actor, str(o, "name"), str(o, "guild")); break;
      case "/api/guild/donate": reply = service.donate(actor, str(o, "store"), int(o, "amount")); break;
      case "/api/guild/build": reply = service.startBuild(actor, str(o, "hall")); break;
      case "/api/guild/tier": reply = service.unlockTier(actor); break;
      case "/api/guild/presence": reply = service.reportPresence(actor, str(o, "name"), str(o, "action"), accountId !== null); break;
      case "/api/guild/stores": {
        if (o.stores == null) throw new WireError("missing stores");
        reply = service.reportStores(actor, storesFrom(o.stores), accountId !== null, localId);
        break;
      }
      case "/api/raids/fetch": reply = service.fetchRaids(actor, accountId !== null, localId); break;
      case "/api/raids/claim": reply = service.claimRaid(actor, str(o, "raid")); break;
      case "/api/research/fetch":
      case "/api/research/start":
      case "/api/research/claim": {
        if (!research) { reply = { wire: WIRE, status: "Unavailable", message: "Research is not offered by this server", persisted: true, serverUnixMs: 0 }; break; }
        if (path === "/api/research/fetch") reply = research.fetch(actor);
        else if (path === "/api/research/start") reply = research.start(actor, str(o, "tech"));
        else reply = research.claim(actor, str(o, "tech"));
        break;
      }
      default: { // /api/raids/declare
        if (o.attacker == null) throw new WireError("missing attacker");
        if (o.target == null) throw new WireError("missing target");
        reply = service.declareRaid(actor, fighterFrom(o.attacker), targetFrom(o.target), localId);
      }
    }
    return { status: 200, body: reply };
  } catch (e) {
    if (e instanceof WireError) return guildApiError(path, 400, `Bad request: ${e.message}`);
    throw e;
  }
}
