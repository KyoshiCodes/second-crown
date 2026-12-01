// The guild / raid HTTP protocol the Godot prototype's RemoteGuildService speaks (GuildApi in
// godot/core/Game.Core/GuildHttp.cs). Pure routing: it reads a request body, calls the guild service and returns
// { status, body } — no sockets, so index.mjs only moves the strings and the tests can call it directly.
//
//   POST /api/guild/fetch     { "wire": 1, "actor": "p-1" }
//   POST /api/guild/found     { "wire": 1, "actor": "p-1", "name": "Aster", "guild": "The Second Crown" }
//   POST /api/guild/donate    { "wire": 1, "actor": "p-1", "store": "Wood", "amount": 25 }
//   POST /api/guild/build     { "wire": 1, "actor": "p-1", "hall": "war_hall" }
//   POST /api/guild/tier      { "wire": 1, "actor": "p-1" }
//   POST /api/guild/presence  { "wire": 1, "actor": "p-1", "name": "Aster", "action": "in the guild hold" }
//   POST /api/raids/fetch     { "wire": 1, "actor": "p-1" }
//   POST /api/raids/declare   { "wire": 1, "actor": "p-1", "attacker": { ...fighter }, "target": { ...target } }
//   POST /api/raids/claim     { "wire": 1, "actor": "p-1", "raid": "raid-3" }
//
// Every answer to a readable request is 200 with a GuildWire / RaidWire body, refusals included. A malformed body or
// an unsupported wire is 400 with a "Refused" wire body; an unknown path under the API is 404 (plain text).
// No request carries a time. "actor" is the prototype's stand-in for a signed-in player; when the request carries a
// valid game token (Authorization: Bearer) the token's account id is used instead and "actor" is ignored.

import { WireError, fighterFrom, targetFrom } from "./raidrules.mjs";

export const WIRE = 1;
export const GUILD_API_PATHS = Object.freeze([
  "/api/guild/fetch", "/api/guild/found", "/api/guild/donate", "/api/guild/build", "/api/guild/tier",
  "/api/guild/presence", "/api/raids/fetch", "/api/raids/declare", "/api/raids/claim",
]);
/** Largest request body accepted (a declaration with a full 6x6 board is about 4 KB). */
export const MAX_GUILD_BODY = 32 * 1024;
const MAX_ACTOR = 64;

/** True for any path this module answers (the nine endpoints and anything else under them). */
export const isGuildApiPath = (p) => p === "/api" || p === "/api/" || p.startsWith("/api/guild") || p.startsWith("/api/raids");

export const INDEX_TEXT = "Second Crown guild server (Node)\nPOST JSON to:\n" + GUILD_API_PATHS.join("\n") + "\n";

const isRaid = (p) => p.startsWith("/api/raids/");

function refusedBody(path, message) {
  return isRaid(path)
    ? { wire: WIRE, status: "Refused", message, revision: 0, serverUnixMs: 0, persisted: true, targets: [], raids: [], claimed: {}, resolved: [] }
    : { wire: WIRE, status: "Refused", message, finished: [], persisted: true };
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
 * accountId: the signed-in account (from a bearer token) or null.
 * Returns { status, body } where body is an object (JSON) or a string (plain text).
 */
export function handleGuildApi(service, method, rawPath, bodyText, accountId = null) {
  const path = rawPath.length > 1 ? rawPath.replace(/\/+$/, "") : rawPath;
  if (method === "GET" && (path === "/api" || path === "/" || path === "")) return { status: 200, body: INDEX_TEXT };
  if (!GUILD_API_PATHS.includes(path)) return { status: 404, body: `unknown endpoint ${path}` };
  if (method !== "POST") return { status: 405, body: "use POST" };

  let o;
  try {
    try { o = JSON.parse(bodyText ?? ""); } catch (e) { throw new WireError(e.message); }
    if (o === null || typeof o !== "object" || Array.isArray(o)) throw new WireError("the body must be a JSON object");
    const wire = o.wire ?? 0;
    if (!Number.isInteger(wire) || wire < 1 || wire > WIRE) throw new WireError(`wire ${wire} is not supported`);
  } catch (e) {
    if (e instanceof WireError) return { status: 400, body: refusedBody(path, `Bad request: ${e.message}`) };
    throw e;
  }

  try {
    const actor = accountId ?? str(o, "actor").trim().slice(0, MAX_ACTOR);
    let reply;
    switch (path) {
      case "/api/guild/fetch": reply = service.fetch(actor); break;
      case "/api/guild/found": reply = service.found(actor, str(o, "name"), str(o, "guild")); break;
      case "/api/guild/donate": reply = service.donate(actor, str(o, "store"), int(o, "amount")); break;
      case "/api/guild/build": reply = service.startBuild(actor, str(o, "hall")); break;
      case "/api/guild/tier": reply = service.unlockTier(actor); break;
      case "/api/guild/presence": reply = service.reportPresence(actor, str(o, "name"), str(o, "action")); break;
      case "/api/raids/fetch": reply = service.fetchRaids(actor); break;
      case "/api/raids/claim": reply = service.claimRaid(actor, str(o, "raid")); break;
      default: { // /api/raids/declare
        const attacker = fighterFrom(o.attacker ?? (() => { throw new WireError("missing attacker"); })());
        const target = targetFrom(o.target ?? (() => { throw new WireError("missing target"); })());
        reply = service.declareRaid(actor, attacker, target);
      }
    }
    return { status: 200, body: reply };
  } catch (e) {
    if (e instanceof WireError) return { status: 400, body: refusedBody(path, `Bad request: ${e.message}`) };
    throw e;
  }
}
