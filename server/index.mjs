import http from "node:http";
import https from "node:https";
import fs from "node:fs";
import path from "node:path";
import crypto from "node:crypto";
import { fileURLToPath } from "node:url";
import { createLedgerHandler } from "./ledger.mjs";
import { gateSave, SaveGateError, MAX_SAVE_BYTES } from "./savegate.mjs";
import { createRealmClocks } from "./realmclock.mjs";
import { HoldError, loadSimFromSource, STORES } from "./hold.mjs";
import { createJoinableHolds } from "./join.mjs";
import { createHoldStore } from "./keep.mjs";
import { createAddressCap, MAX_GUESTS_PER_ADDRESS, MAX_NEW_HOLDS_PER_ADDRESS, GUEST_CAP } from "./cap.mjs";
import { isNonce, nonceCookie, clearNonceCookie, stateMatches, callbackHash, BAD_STATE } from "./nonce.mjs";
import { safeDecode, guardRoute, BAD_ADDRESS, ROUTE_FAILED } from "./guard.mjs";
import { claimGuestId, GUEST_ID_TAKEN } from "./guestid.mjs";
import { createStaticServer } from "./static.mjs";
import { createGuildService } from "./guildservice.mjs";
import { guildApiError, handleGuildApi, isGuildApiPath, MAX_GUILD_BODY } from "./guildhttp.mjs";
import { createTextFileStore, monotonicClock } from "./guildstore.mjs";
import { createPlayerStores } from "./playerstores.mjs";
import { createResearchService } from "./research.mjs";
import { createHoldPresence, HOLD_PRESENCE_WINDOW_MS } from "./holdpresence.mjs";
import { holdSummaryFromSave, HoldSummaryError } from "./holdsummary.mjs";
import { CLIENT_NOTICE } from "./clientnotice.mjs";
import { createDesktopLogins, desktopCodePage, DESKTOP_BUSY, DESKTOP_START_EXPIRED } from "./desktoplogin.mjs";
import { findToken, issueToken, migrateTokens, refusal, revokeToken, tokenTtlFrom, touchToken } from "./session.mjs";
import { clientAddressOf, listenOptions, secureCookies, tlsFiles } from "./transport.mjs";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const PORT = Number(process.env.PORT || 8787);
const DATA = process.env.DATA_DIR || path.join(__dirname, "data");
const ORIGIN = process.env.CORS_ORIGIN || "*";
const DISCORD_CLIENT_ID = process.env.DISCORD_CLIENT_ID || "";
const DISCORD_CLIENT_SECRET = process.env.DISCORD_CLIENT_SECRET || "";
const DISCORD_REDIRECT = process.env.DISCORD_REDIRECT || `http://localhost:${PORT}/auth/discord/callback`;
// Discord's API base. Only tests point it elsewhere (a fake Discord on localhost).
const DISCORD_API = (process.env.DISCORD_API_BASE || "https://discord.com/api").replace(/\/+$/, "");
const PUBLIC_APP = process.env.PUBLIC_APP_URL || `http://localhost:${PORT}`;
const DIST = process.env.APP_DIST || path.join(__dirname, "../packages/app/dist");
// Login tokens stop working this long after their last use (session.mjs). Default 30 days.
const TOKEN_TTL_MS = tokenTtlFrom(process.env);
// HTTPS: behind a reverse proxy (docs/HTTPS.md; later HOST=127.0.0.1) or with TLS_CERT_FILE / TLS_KEY_FILE (transport.mjs).
const LISTEN = listenOptions(process.env);
const TLS = tlsFiles(process.env);
const SECURE_COOKIES = secureCookies(process.env, TLS);

const USERS = path.join(DATA, "users.json");
const SAVES = path.join(DATA, "saves");
const WATCH = path.join(DATA, "watch");

fs.mkdirSync(SAVES, { recursive: true });
fs.mkdirSync(WATCH, { recursive: true });
if (!fs.existsSync(USERS)) fs.writeFileSync(USERS, "{}");
{
  // Tokens issued before tokens expired get a full lifetime from this start, once.
  const users = JSON.parse(fs.readFileSync(USERS, "utf8"));
  if (migrateTokens(users, Date.now(), TOKEN_TTL_MS) > 0) fs.writeFileSync(USERS, JSON.stringify(users, null, 2));
}

const serveStatic = createStaticServer({ dist: DIST });

function readUsers() {
  return JSON.parse(fs.readFileSync(USERS, "utf8"));
}
function writeUsers(u) {
  fs.writeFileSync(USERS, JSON.stringify(u, null, 2));
}
function json(res, code, body, headers) {
  const data = JSON.stringify(body);
  res.writeHead(code, {
    "Content-Type": "application/json",
    "Access-Control-Allow-Origin": ORIGIN,
    "Access-Control-Allow-Headers": "Content-Type, Authorization, X-Hold-Key",
    "Access-Control-Allow-Methods": "GET,POST,PUT,OPTIONS",
    ...headers,
  });
  res.end(data);
}
function text(res, code, body, type = "text/plain") {
  res.writeHead(code, {
    "Content-Type": type,
    "Access-Control-Allow-Origin": ORIGIN,
  });
  res.end(body);
}
function bearer(req) {
  const h = req.headers.authorization || "";
  return h.startsWith("Bearer ") ? h.slice(7) : "";
}
/** The account for a live token, or null (missing, unknown, expired or signed out). Slides the expiry on use. */
function userFromToken(token) {
  if (!token) return null;
  const users = readUsers();
  const now = Date.now();
  const { user, state } = findToken(users, token, now);
  if (state !== "live") return null;
  if (touchToken(user, now, TOKEN_TTL_MS)) writeUsers(users);
  return user;
}
/** 401 for a request whose Bearer token was refused: { error, reason: "expired" | "unknown" }. */
function refuse(res, req) {
  const { state } = findToken(readUsers(), bearer(req), Date.now());
  return json(res, 401, refusal(state), { "Cache-Control": "no-store", "WWW-Authenticate": "Bearer" });
}
/** What GET /me says about an account. POST /auth/renew answers the same, plus the new token. */
function accountReply(u) {
  // guild: { name, members, online } or null (not in a guild); left out when guild.json is not loaded. Read-only.
  const guild = guilds.membershipOf(u.id);
  return { id: u.id, name: u.name, kind: u.kind, watchCode: u.watchCode || null, motto: u.motto || "", crest: u.crest || "sun",
    ...(guild !== undefined ? { guild } : {}) };
}
function holdKey(req) {
  const k = req.headers["x-hold-key"];
  return typeof k === "string" ? k.trim() : "";
}
// The network address of the caller, for the guest cap and the wrong-code limit. X-Forwarded-For is read only from a
// request that came from this machine (the reverse proxy); a request from the internet uses its socket address.
function clientAddress(req) {
  return clientAddressOf(req, LISTEN.trustProxy);
}
function newCode() {
  return crypto.randomBytes(3).toString("hex");
}
/** POST /intent (ADR-012 stub) reads at most this many body bytes; the locked request is well under it. */
const MAX_INTENT_BODY = 1024;
/** Only own, plain keys, exactly the ones named. */
function hasExactKeys(o, keys) {
  if (o === null || typeof o !== "object" || Array.isArray(o)) return false;
  const own = Object.keys(o);
  return own.length === keys.length && keys.every((k) => Object.hasOwn(o, k));
}
const isTileCoord = (n) => Number.isSafeInteger(n) && n >= 0;
/**
 * The ADR-012 locked request, checked for shape only (no save, no sim, no rules):
 * exactly { action: "build", args: { typeId: "farm", x, y }, baseSavedAt } with x, y whole tile numbers ≥ 0 and
 * baseSavedAt a whole number ≥ 0. Whether the tile is free or the save is current is the sim's and the route's job later.
 */
function isBuildIntentBody(b) {
  return hasExactKeys(b, ["action", "args", "baseSavedAt"]) &&
    b.action === "build" &&
    hasExactKeys(b.args, ["typeId", "x", "y"]) &&
    b.args.typeId === "farm" && isTileCoord(b.args.x) && isTileCoord(b.args.y) &&
    Number.isSafeInteger(b.baseSavedAt) && b.baseSavedAt >= 0;
}
/**
 * The second shape the ADR-012 stub accepts, checked for shape only (no save, no sim, no rules):
 * exactly { action: "train", args: { typeId: "militia" }, baseSavedAt } with baseSavedAt a whole number ≥ 0.
 * Whether the hold can pay or the queue has room is the sim's and the route's job later.
 */
function isTrainIntentBody(b) {
  return hasExactKeys(b, ["action", "args", "baseSavedAt"]) &&
    b.action === "train" &&
    hasExactKeys(b.args, ["typeId"]) &&
    b.args.typeId === "militia" &&
    Number.isSafeInteger(b.baseSavedAt) && b.baseSavedAt >= 0;
}
/**
 * The third shape the ADR-012 stub accepts, checked for shape only (no save, no sim, no rules):
 * exactly { action: "trade", args: { give, get, amount }, baseSavedAt } with give and get two different store ids
 * (hold.mjs STORES: food, wood, stone, gold), amount a whole number ≥ 1 and baseSavedAt a whole number ≥ 0.
 * Which trades exist and what they pay is the sim's job (its market offers); none of it is checked here.
 */
const isStoreId = (v) => typeof v === "string" && STORES.includes(v);
function isTradeIntentBody(b) {
  return hasExactKeys(b, ["action", "args", "baseSavedAt"]) &&
    b.action === "trade" &&
    hasExactKeys(b.args, ["give", "get", "amount"]) &&
    isStoreId(b.args.give) && isStoreId(b.args.get) && b.args.give !== b.args.get &&
    Number.isSafeInteger(b.args.amount) && b.args.amount >= 1 &&
    Number.isSafeInteger(b.baseSavedAt) && b.baseSavedAt >= 0;
}
const isIntentBody = (b) => isBuildIntentBody(b) || isTrainIntentBody(b) || isTradeIntentBody(b);
/** packages/sim for POST /intent build, loaded once on the first well-formed build (hold.mjs loadSimFromSource). */
let intentSim = null;
function simForIntent() {
  intentSim ??= loadSimFromSource().catch((e) => { intentSim = null; throw e; });
  return intentSim;
}

function readBody(req, limit = MAX_SAVE_BYTES, destroyOnOverflow = true) {
  return new Promise((resolve, reject) => {
    const chunks = [];
    let size = 0;
    req.on("data", (c) => {
      size += c.length;
      if (size > limit) {
        reject(new SaveGateError(413, "Request is too large."));
        if (destroyOnOverflow) req.destroy();
        else req.pause(); // The caller sends Connection: close after the error reply.
        return;
      }
      chunks.push(c);
    });
    req.on("end", () => resolve(Buffer.concat(chunks).toString("utf8")));
    req.on("error", reject);
  });
}
function mirrorWatch(u, body) {
  if (u.watchCode) fs.writeFileSync(path.join(WATCH, `${u.watchCode}.json`), body);
}
/**
 * The one way an accepted solo save is written: the save file, the board stats, the accepted time (saveAt, which
 * GET /hold/summary reports as savedAt) and the watch mirror. PUT /save and POST /intent both call it after gateSave.
 */
function storeSave(users, id, rec, file, body, now) {
  fs.writeFileSync(file, body);
  rec.stats = statsFromSave(body);
  rec.saveAt = now;
  users[id] = rec;
  writeUsers(users);
  mirrorWatch(rec, body);
}
/** The accepted time of a solo save, as GET /hold/summary reports it (whole ms). */
function savedAtOf(rec, file) {
  return Math.floor(Number.isFinite(rec.saveAt) ? rec.saveAt : fs.statSync(file).mtimeMs);
}
function statsFromSave(raw) {
  try {
    const s = typeof raw === "string" ? JSON.parse(raw) : raw;
    const flags = s.flags || {};
    return {
      prestige: Number(flags.prestige_level || 0),
      wins: Number(flags.wars_won || 0),
      tick: Number(s.meta?.tick || 0),
      buildings: Array.isArray(s.buildings) ? s.buildings.length : 0,
    };
  } catch {
    return { prestige: 0, wins: 0, tick: 0, buildings: 0 };
  }
}
function boardRow(u, stats) {
  return {
    id: u.id,
    name: u.name,
    kind: u.kind || "guest",
    motto: u.motto || "",
    crest: u.crest || "sun",
    prestige: stats.prestige || 0,
    wins: stats.wins || 0,
    tick: stats.tick || 0,
    buildings: stats.buildings || 0,
  };
}
function buildBoard() {
  const users = readUsers();
  const rows = [];
  for (const u of Object.values(users)) {
    const file = path.join(SAVES, `${u.id}.json`);
    let stats = u.stats || { prestige: 0, wins: 0, tick: 0, buildings: 0 };
    if (fs.existsSync(file)) stats = statsFromSave(fs.readFileSync(file, "utf8"));
    else if (!u.stats) continue;
    rows.push(boardRow(u, stats));
  }
  rows.sort((a, b) => b.prestige - a.prestige || b.wins - a.wins || b.tick - a.tick);
  return rows.slice(0, 50);
}

async function discordToken(code) {
  const body = new URLSearchParams({
    client_id: DISCORD_CLIENT_ID,
    client_secret: DISCORD_CLIENT_SECRET,
    grant_type: "authorization_code",
    code,
    redirect_uri: DISCORD_REDIRECT,
  });
  const res = await fetch(`${DISCORD_API}/oauth2/token`, {
    method: "POST",
    headers: { "Content-Type": "application/x-www-form-urlencoded" },
    body,
  });
  if (!res.ok) throw new Error("discord token failed");
  return res.json();
}
async function discordMe(access) {
  const res = await fetch(`${DISCORD_API}/users/@me`, {
    headers: { Authorization: `Bearer ${access}` },
  });
  if (!res.ok) throw new Error("discord me failed");
  return res.json();
}
/** Writes (or refreshes) the Discord account and returns its record. Every Discord sign-in (web or desktop) issues a
 * fresh token, so the account's previous token stops working. */
function saveDiscordUser(discordId, name) {
  const users = readUsers();
  const id = `discord_${discordId}`;
  users[id] = {
    ...users[id],
    id,
    name,
    kind: "discord",
    discordId,
    watchCode: users[id]?.watchCode,
  };
  issueToken(users[id], Date.now(), TOKEN_TTL_MS);
  writeUsers(users);
  return users[id];
}
// Desktop (Godot shell) Discord sign-in: pending logins and one-time codes, memory only. See desktoplogin.mjs.
const desktopLogins = createDesktopLogins();

const handleLedger = createLedgerHandler(DATA, {
  findUser: (id) => Object.values(readUsers()).find((u) => u.id === id),
  readSave: (id) => {
    if (!/^[a-zA-Z0-9_-]+$/.test(id)) return null;
    const file = path.join(SAVES, id + ".json");
    return fs.existsSync(file) ? fs.readFileSync(file, "utf8") : null;
  },
});
// Godot prototype guild + raids + research (POST /api/guild/*, /api/raids/*, /api/research/*). One guild per server;
// state in DATA/guild/ (guild.json, raids.json, stores.json, presence.json, notices.json, research.json).
// Times come from this clock only. Never runs packages/sim.
const GUILD_DIR = path.join(DATA, "guild");
// Each player's home stores (Food, Wood, Stone, Gold): donations and research costs are deducted from this copy before "Ok".
const clock = monotonicClock(); // one server clock for guild builds, raids and research
const playerStores = createPlayerStores({ store: createTextFileStore(path.join(GUILD_DIR, "stores.json")) });
const guilds = createGuildService({
  guildStore: createTextFileStore(path.join(GUILD_DIR, "guild.json")),
  raidStore: createTextFileStore(path.join(GUILD_DIR, "raids.json")),
  playerStores,
  // Who was last seen doing what (restored on start) and raid-defender notices (sent once, then marked read).
  presenceStore: createTextFileStore(path.join(GUILD_DIR, "presence.json")),
  noticeStore: createTextFileStore(path.join(GUILD_DIR, "notices.json")),
  // Registered account names identify token accounts and match notices from legacy name-only visit cards.
  nameOf: (id) => readUsers()[id]?.name,
  clock,
});
// Personal research trees (research.json): paid from the same store copy, timed on the same clock.
const research = createResearchService({
  store: createTextFileStore(path.join(GUILD_DIR, "research.json")),
  playerStores,
  clock,
  onActivity: (actorId, action) => guilds.noteActivity(actorId, action),
});
if (research.unavailableReason) console.error(`research.json not loaded: ${research.unavailableReason} (research is paused; the file is left as it is)`);
if (guilds.unavailableReason) console.error(`guild.json not loaded: ${guilds.unavailableReason} (the file is left as it is)`);
if (guilds.raidUnavailableReason) console.error(`raids.json not loaded: ${guilds.raidUnavailableReason} (the file is left as it is)`);
if (guilds.storesUnavailableReason) console.error(`stores.json not loaded: ${guilds.storesUnavailableReason} (the file is left as it is)`);
if (guilds.presenceUnavailableReason) console.error(`presence.json not loaded: ${guilds.presenceUnavailableReason} (presence runs in memory only; the file is left as it is)`);
if (guilds.noticesUnavailableReason) console.error(`notices.json not loaded: ${guilds.noticesUnavailableReason} (raid notices are off; the file is left as it is)`);
// Repeated presence reports are written at most every 15 s; this writes what is left, and shutdown writes the rest.
setInterval(() => guilds.flushPresence(), 15_000).unref();
for (const signal of ["SIGINT", "SIGTERM"]) {
  process.once(signal, () => {
    try { guilds.flushPresence(); } finally { process.exit(0); }
  });
}
const realmClocks = createRealmClocks();
// GET /hold/presence: memory-only count of other signed-in players looking at the shared hold view (holdpresence.mjs).
const holdViewers = createHoldPresence({ clock });
// REALTIME.md Phase 2: account ids whose save is a shared realm. The browser cannot replace
// a shared save; GET /save still serves it. Empty: no realm is shared. Owner decision to add one.
const SHARED_SAVES = new Set();
// REALTIME.md Phase 3 (ADR-011): realm ids that get a shared hold, the only place the server runs
// packages/sim. Empty: no realm is shared, so the sim is never loaded. Owner decision to add one.
const SHARED_REALMS = new Set();
// Opt-in joins: a player types a realm id and gets a hold under "join-<id>". The hold is kept in
// SAVES as "<realmId>.json" (never an account id), so it survives a restart.
// The first join hands back a hold key once; later joins, reads, and intents send it as X-Hold-Key.
// A join never touches SHARED_SAVES, a solo save, or applyOfflineProgress.
// wave/realtime-cap: one address may make only a few guests and new holds a day. When the hold table
// is full an idle hold is dropped from memory only; its file stays and its key opens it again.
const guestCap = createAddressCap({ max: MAX_GUESTS_PER_ADDRESS });
const joinable = createJoinableHolds({
  clocks: realmClocks,
  isShared: (id) => SHARED_REALMS.has(id),
  store: createHoldStore(SAVES),
  holdCap: createAddressCap({ max: MAX_NEW_HOLDS_PER_ADDRESS }),
});

async function serveGuildApi(req, res, pathname) {
  const headers = { "Cache-Control": "no-store" };
  let reply;
  try {
    const authorization = req.headers.authorization;
    const token = /^Bearer (\S+)$/i.exec(authorization ?? "")?.[1];
    const account = token ? userFromToken(token) : null;
    if (authorization !== undefined && !account) {
      // reason: "expired" | "unknown", as on every other route, so a client can say which.
      const { reason } = refusal(findToken(readUsers(), token, Date.now()).state);
      return json(res, 401, { ...guildApiError(pathname, 401, "Game sign-in was refused. Check the bearer token.").body, reason },
        { ...headers, "WWW-Authenticate": "Bearer" });
    }
    const body = req.method === "POST" ? await readBody(req, MAX_GUILD_BODY, false) : "";
    reply = handleGuildApi(guilds, req.method, pathname, body, account?.id ?? null, research);
  } catch (e) {
    if (res.destroyed) return;
    if (e instanceof SaveGateError && e.status === 413) {
      return json(res, 413, guildApiError(pathname, 413, "The JSON body exceeds the 32 KiB limit.").body,
        { ...headers, Connection: "close" });
    }
    console.error(`Guild API failed (${req.method} ${pathname}):`, e);
    reply = guildApiError(pathname, 500, ROUTE_FAILED);
  }
  if (typeof reply.body === "string") return text(res, reply.status, reply.body, "text/plain; charset=utf-8");
  if (reply.allow) headers.Allow = reply.allow;
  return json(res, reply.status, reply.body, headers);
}

// Plain HTTP unless TLS_CERT_FILE and TLS_KEY_FILE name a certificate (local HTTPS, e.g. from mkcert). In production
// a reverse proxy (Caddy, nginx) holds the certificate and talks plain HTTP to this server on 127.0.0.1.
function createServer(handler) {
  if (!TLS) return http.createServer(handler);
  return https.createServer({ key: fs.readFileSync(TLS.key), cert: fs.readFileSync(TLS.cert) }, handler);
}

// wave/realtime-guard: a route that throws or rejects is answered 500 by guardRoute, not left to end the process.
const server = createServer(guardRoute(async (req, res) => {
  let url;
  try { url = new URL(req.url || "/", `http://localhost:${PORT}`); } catch { return json(res, 400, { error: BAD_ADDRESS }); }
  if (req.method === "OPTIONS") return json(res, 204, {});

  if (req.method === "GET" && url.pathname === "/health") {
    return json(res, 200, { ok: true, discord: Boolean(DISCORD_CLIENT_ID) });
  }

  if (req.method === "GET" && url.pathname === "/client/notice") {
    // Old-client sunset notice (server/clientnotice.mjs): public, read-only, no token, writes nothing.
    return json(res, 200, CLIENT_NOTICE, { "Cache-Control": "no-store" });
  }

  if (isGuildApiPath(url.pathname)) return serveGuildApi(req, res, url.pathname);

  if (req.method === "GET" && url.pathname === "/board") {
    return json(res, 200, { board: buildBoard() });
  }

  if (url.pathname === "/auction" || url.pathname === "/pvp") {
    return handleLedger(req, res, url.pathname.slice(1), userFromToken(bearer(req)), json);
  }
  if (req.method === "GET" && url.pathname.startsWith("/profile/")) {
    const id = safeDecode(url.pathname.slice("/profile/".length));
    if (id === null) return json(res, 400, { error: BAD_ADDRESS });
    const users = readUsers();
    const u = users[id];
    if (!u) return json(res, 404, { error: "no profile" });
    const file = path.join(SAVES, `${u.id}.json`);
    const stats = fs.existsSync(file) ? statsFromSave(fs.readFileSync(file, "utf8")) : u.stats || {};
    return json(res, 200, boardRow(u, stats));
  }

  if (req.method === "PUT" && url.pathname === "/profile") {
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const users = readUsers();
    const rec = users[u.id];
    if (!rec) return refuse(res, req);
    try {
      const body = JSON.parse(await readBody(req));
      if (typeof body.motto === "string") rec.motto = String(body.motto).slice(0, 80);
      if (typeof body.crest === "string") rec.crest = String(body.crest).slice(0, 16);
      writeUsers(users);
      return json(res, 200, { ok: true });
    } catch {
      return json(res, 400, { error: "bad profile" });
    }
  }

  if (req.method === "POST" && url.pathname === "/guest") {
    if (!guestCap.take(clientAddress(req))) return json(res, 429, { error: GUEST_CAP });
    const users = readUsers();
    // An id already issued, or one with a save file, is refused: a new guest never opens another's save.
    const id = claimGuestId((taken) => Object.hasOwn(users, taken) || fs.existsSync(path.join(SAVES, `${taken}.json`)));
    if (!id) return json(res, 503, { error: GUEST_ID_TAKEN });
    users[id] = { id, name: url.searchParams.get("name") || "Guest", kind: "guest" };
    const token = issueToken(users[id], Date.now(), TOKEN_TTL_MS);
    writeUsers(users);
    return json(res, 200, { id, token, name: users[id].name }, { "Cache-Control": "no-store" });
  }

  if (req.method === "GET" && url.pathname === "/auth/discord") {
    if (!DISCORD_CLIENT_ID) return text(res, 501, "Discord is not configured on this server.");
    // The app makes the nonce before it leaves. No nonce, no login.
    const state = url.searchParams.get("state");
    if (!isNonce(state)) return text(res, 400, "Start Discord login from the game.");
    const qs = new URLSearchParams({
      client_id: DISCORD_CLIENT_ID,
      redirect_uri: DISCORD_REDIRECT,
      response_type: "code",
      scope: "identify",
      state,
    });
    res.writeHead(302, { Location: `https://discord.com/oauth2/authorize?${qs}`, "Set-Cookie": nonceCookie(state, SECURE_COOKIES) });
    return res.end();
  }

  // Desktop Discord sign-in, step 1: the shell opens this in the player's browser. The server makes the nonce
  // (the browser has no game page to make one) and sends it to Discord. The sc_login cookie is still set, but the
  // callback does not require it for a desktop state.
  if (req.method === "GET" && url.pathname === "/auth/discord/desktop") {
    if (!DISCORD_CLIENT_ID) return text(res, 501, "Discord sign-in is not set up on this server. Switch to Live, paste a game token, or play as a guest.");
    const state = desktopLogins.start();
    if (!state) return text(res, 503, DESKTOP_BUSY);
    const qs = new URLSearchParams({
      client_id: DISCORD_CLIENT_ID,
      redirect_uri: DISCORD_REDIRECT,
      response_type: "code",
      scope: "identify",
      state,
    });
    res.writeHead(302, { Location: `https://discord.com/oauth2/authorize?${qs}`, "Set-Cookie": nonceCookie(state, SECURE_COOKIES) });
    return res.end();
  }

  // Desktop Discord sign-in, step 3: { code } from the callback page -> { id, token, name, kind }. The account is
  // written only here, after a live one-time code; a wrong or old code changes nothing.
  if (url.pathname === "/auth/discord/desktop") {
    if (req.method !== "POST") return json(res, 405, { error: "method not allowed" }, { Allow: "GET, POST" });
    if (!DISCORD_CLIENT_ID) return json(res, 501, { error: "Discord sign-in is not set up on this server. Switch to Live, paste a game token, or play as a guest." });
    let body;
    try { body = JSON.parse(await readBody(req, 256)); } catch { return json(res, 400, { error: "Send the sign-in code from the Discord page." }); }
    const got = desktopLogins.redeem(body?.code, clientAddress(req));
    if (got.limited) return json(res, 429, { error: got.error });
    if (got.error) return json(res, 400, { error: got.error });
    const rec = saveDiscordUser(got.identity.discordId, got.identity.name);
    return json(res, 200, { id: rec.id, token: rec.token, name: rec.name, kind: rec.kind }, { "Cache-Control": "no-store" });
  }

  if (req.method === "GET" && url.pathname === "/auth/discord/callback") {
    try {
      const state = url.searchParams.get("state");
      // A desktop state is one the server made itself (GET /auth/discord/desktop): single-use, short-lived, and it
      // ends on a code page, not a token. It needs no cookie, so any browser window that reaches here can finish.
      const started = isNonce(state) ? desktopLogins.claimStart(state) : "none";
      if (started === "expired") {
        res.writeHead(400, { "Content-Type": "text/plain; charset=utf-8", "Cache-Control": "no-store", "Set-Cookie": clearNonceCookie(SECURE_COOKIES) });
        return res.end(DESKTOP_START_EXPIRED);
      }
      const desktop = started === "live";
      // Web login: refuse a callback whose state is not the nonce this browser stored. Drop the nonce either way.
      if (!desktop && !stateMatches(state, req.headers.cookie)) {
        res.writeHead(400, { "Content-Type": "text/plain; charset=utf-8", "Set-Cookie": clearNonceCookie(SECURE_COOKIES) });
        return res.end(BAD_STATE);
      }
      const code = url.searchParams.get("code");
      if (!code) {
        if (!desktop) return text(res, 400, "missing code");
        res.writeHead(400, { "Content-Type": "text/plain; charset=utf-8", "Cache-Control": "no-store", "Set-Cookie": clearNonceCookie(SECURE_COOKIES) });
        return res.end("Discord sign-in was cancelled or did not return a code. Press Sign in with Discord in the desktop client to try again.");
      }
      const tok = await discordToken(code);
      const me = await discordMe(tok.access_token);
      const name = me.global_name || me.username;
      if (desktop) {
        // Desktop sign-in, step 2: show a one-time code. Nothing is written until the shell redeems it.
        const oneTime = desktopLogins.issue({ discordId: me.id, name });
        if (!oneTime) return text(res, 503, DESKTOP_BUSY);
        res.writeHead(200, { "Content-Type": "text/html; charset=utf-8", "Cache-Control": "no-store", "Set-Cookie": clearNonceCookie(SECURE_COOKIES) });
        return res.end(desktopCodePage(oneTime, name));
      }
      const rec = saveDiscordUser(me.id, name);
      const back = new URL(PUBLIC_APP);
      back.hash = callbackHash(rec.token, rec.name, state);
      res.writeHead(302, { Location: back.toString(), "Set-Cookie": clearNonceCookie(SECURE_COOKIES) });
      return res.end();
    } catch (e) {
      console.error("Discord callback failed:", e);
      return text(res, 500, "Discord sign-in failed on the server. Close this tab and try again.");
    }
  }

  if (req.method === "GET" && url.pathname === "/me") {
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    return json(res, 200, accountReply(u));
  }

  // Sign in with a pasted token: swaps a live token for a fresh one (the pasted one stops working) and answers like
  // GET /me plus { token }. An expired or unknown token is 401 and changes nothing.
  if (url.pathname === "/auth/renew") {
    if (req.method !== "POST") return json(res, 405, { error: "method not allowed" }, { Allow: "POST" });
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const users = readUsers();
    const rec = users[u.id];
    if (!rec) return refuse(res, req);
    const token = issueToken(rec, Date.now(), TOKEN_TTL_MS);
    writeUsers(users);
    return json(res, 200, { ...accountReply(rec), token }, { "Cache-Control": "no-store" });
  }

  // Sign out: ends the Bearer token (live or expired) so a copy of it no longer works. The account and save stay.
  // 401 for a token the server does not know (already signed out or replaced), which a client can treat as done.
  if (url.pathname === "/auth/logout") {
    if (req.method !== "POST") return json(res, 405, { error: "method not allowed" }, { Allow: "POST" });
    const users = readUsers();
    const { user } = findToken(users, bearer(req), Date.now());
    if (!user) return refuse(res, req);
    revokeToken(users[user.id]);
    writeUsers(users);
    return json(res, 200, { ok: true }, { "Cache-Control": "no-store" });
  }

  if (req.method === "GET" && url.pathname === "/hold/presence") {
    // Shared hold presence: { others, windowSeconds }. others = other signed-in accounts that asked within the window.
    // Notes the caller in a memory-only table; writes no file and touches no save, board, guild or presence.json.
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const { others } = holdViewers.see(u.id);
    return json(res, 200, { others, windowSeconds: HOLD_PRESENCE_WINDOW_MS / 1000 }, { "Cache-Control": "no-store" });
  }

  if (req.method === "GET" && url.pathname === "/hold/summary") {
    // Read-only digest of the token account's own saved hold (holdsummary.mjs): { hold: null } before any save, else
    // { hold: { name, tick, prestige, savedAt, resources, buildings: { total, building, types } } }. Reads the save
    // file only: never runs the sim, applies no offline progress and writes nothing.
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const file = path.join(SAVES, `${u.id}.json`);
    if (!fs.existsSync(file)) return json(res, 200, { hold: null }, { "Cache-Control": "no-store" });
    try {
      const savedAt = Number.isFinite(u.saveAt) ? u.saveAt : fs.statSync(file).mtimeMs;
      return json(res, 200, { hold: holdSummaryFromSave(fs.readFileSync(file, "utf8"), savedAt) }, { "Cache-Control": "no-store" });
    } catch (e) {
      if (e instanceof HoldSummaryError) return json(res, 503, { error: e.message });
      throw e;
    }
  }

  if (req.method === "GET" && url.pathname === "/guild") {
    // Read-only guild roster for the login token's account: { guild: null } (not in a guild) or
    // { guild: { name, members: [{ id, name, rank, online }] } }. 503 when guild.json is not loaded.
    // Settles no build or raid, touches no presence, marks no notice read, writes nothing.
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const guild = guilds.rosterOf(u.id);
    if (guild === undefined) return json(res, 503, { error: "Guild data is not loaded on this server." });
    return json(res, 200, { guild }, { "Cache-Control": "no-store" });
  }

  if (req.method === "POST" && url.pathname === "/watch") {
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const users = readUsers();
    const rec = users[u.id];
    if (!rec) return refuse(res, req);
    rec.watchCode = rec.watchCode || newCode();
    writeUsers(users);
    const saveFile = path.join(SAVES, `${u.id}.json`);
    if (fs.existsSync(saveFile)) {
      fs.copyFileSync(saveFile, path.join(WATCH, `${rec.watchCode}.json`));
    }
    return json(res, 200, {
      code: rec.watchCode,
      url: `${PUBLIC_APP}/#watch=${rec.watchCode}`,
    });
  }

  // REALTIME.md Phase 1: memory-only tick count per realm. Never touches a save.
  // A read never starts a clock (0 when none runs); only a keyed hold that is joined does.
  const realmTick = /^\/realm\/([^/]+)\/tick$/.exec(url.pathname);
  if (req.method === "GET" && realmTick) {
    const realmId = realmTick[1];
    const tick = realmClocks.peek(realmId);
    if (tick === null) return json(res, 400, { error: "bad realm" });
    return json(res, 200, { realmId, tick });
  }

  // Opt-in join: body is exactly { realm: "<typed id>" }, key in X-Hold-Key. Answers with the shared
  // hold view, plus { key } the one time a first join makes the hold.
  if (url.pathname === "/join") {
    if (req.method !== "POST") return json(res, 405, { error: "method not allowed" });
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    try {
      let body;
      try { body = JSON.parse(await readBody(req, 1024)); } catch { return json(res, 400, { error: "Send a realm id to join, not a state." }); }
      return json(res, 200, await joinable.join(body, holdKey(req), u.id, clientAddress(req)));
    } catch (e) {
      if (e instanceof HoldError) return json(res, e.status, { error: e.message });
      return json(res, 500, { error: "join failed" });
    }
  }

  // REALTIME.md Phase 3: a shared hold. Readers see one tick; intents land on a tick boundary.
  const realmHold = /^\/realm\/([^/]+)\/(hold|intent)$/.exec(url.pathname);
  if (realmHold) {
    const realmId = realmHold[1];
    try {
      if (req.method === "GET" && realmHold[2] === "hold") {
        const u = userFromToken(bearer(req));
        const view = await joinable.read(realmId, holdKey(req), u?.id);
        return view ? json(res, 200, view) : json(res, 404, { error: "not a shared realm" });
      }
      if (req.method === "POST" && realmHold[2] === "intent") {
        const u = userFromToken(bearer(req));
        if (!u) return refuse(res, req);
        let body;
        try { body = JSON.parse(await readBody(req, 1024)); } catch { return json(res, 400, { error: "Send one intent, not a state." }); }
        const view = await joinable.intent(realmId, u.id, body, holdKey(req), u.id);
        return view ? json(res, 200, view) : json(res, 404, { error: "not a shared realm" });
      }
      return json(res, 405, { error: "method not allowed" });
    } catch (e) {
      if (e instanceof HoldError) return json(res, e.status, { error: e.message });
      return json(res, 500, { error: "hold failed" });
    }
  }

  // ADR-012 first step, built on the owner's instruction of 2026-12-12: POST /intent. A missing, unknown or expired Bearer token gets 401 (the
  // body is not read). With a live token the body must be one of three shapes (isIntentBody): the locked build request,
  // { action: "train", args: { typeId: "militia" }, baseSavedAt } or { action: "trade", args: { give, get, amount },
  // baseSavedAt }. Anything else — empty, not JSON, over 1 KiB, extra or missing keys, wrong types — gets 400
  // { ok: false, error: "bad request" }. Train and trade are still stubs: 501 { ok: false, error: "intent not
  // implemented" }, with no save read, no sim and no write.
  // Build (farm) is real: load the account's solo save; 409 { ok: false, error: "stale" } when there is none or
  // baseSavedAt is not its savedAt; run the sim's own tryBuild at the saved tick (no offline settle), 400 "bad request"
  // when the sim refuses (tile, plot or cost); then the save gate (gateSave, same as PUT /save) and storeSave.
  // Success: 200 { ok: true, savedAt, hold: <GET /hold/summary shape> }. Every refusal or error writes nothing.
  // The Godot shell does not call it yet; Build farm stays disabled.
  if (url.pathname === "/intent") {
    const noStore = { "Cache-Control": "no-store" };
    if (req.method !== "POST") return json(res, 405, { ok: false, error: "method not allowed" }, { Allow: "POST", ...noStore });
    const { state } = findToken(readUsers(), bearer(req), Date.now());
    if (state !== "live") {
      return json(res, 401, { ok: false, ...refusal(state) }, { ...noStore, "WWW-Authenticate": "Bearer" });
    }
    let body;
    try {
      body = JSON.parse(await readBody(req, MAX_INTENT_BODY, false));
    } catch (e) {
      if (res.destroyed) return;
      // An over-long body is paused, not drained, so the reply closes the connection.
      const close = e instanceof SaveGateError ? { Connection: "close" } : {};
      return json(res, 400, { ok: false, error: "bad request" }, { ...noStore, ...close });
    }
    if (!isIntentBody(body)) return json(res, 400, { ok: false, error: "bad request" }, noStore);
    if (!isBuildIntentBody(body)) return json(res, 501, { ok: false, error: "intent not implemented" }, noStore);

    let sim;
    try { sim = await simForIntent(); } catch {
      return json(res, 503, { ok: false, error: "intent unavailable" }, noStore);
    }
    // From here to the write nothing awaits, so no PUT /save can land between the stale check and the write.
    const users = readUsers();
    const { user, state: tokenState } = findToken(users, bearer(req), Date.now());
    if (tokenState !== "live") return json(res, 401, { ok: false, ...refusal(tokenState) }, { ...noStore, "WWW-Authenticate": "Bearer" });
    const rec = users[user.id] || user;
    const file = path.join(SAVES, `${user.id}.json`);
    if (!fs.existsSync(file)) return json(res, 409, { ok: false, error: "stale" }, noStore);
    if (body.baseSavedAt !== savedAtOf(rec, file)) return json(res, 409, { ok: false, error: "stale" }, noStore);
    const prevRaw = fs.readFileSync(file, "utf8");
    // Always later than the base, so a second intent on the same base is stale even within one millisecond.
    const now = Math.max(Date.now(), body.baseSavedAt + 1);
    let next;
    try {
      const prev = JSON.parse(prevRaw);
      const state = sim.deserializeState(prevRaw);
      // The sim decides: inside the hold, open tile, free work plot, enough wood. It records the input-log entry.
      if (!sim.tryBuild(state, { typeId: body.args.typeId, x: body.args.x, y: body.args.y })) {
        return json(res, 400, { ok: false, error: "bad request" }, noStore);
      }
      next = sim.serializeState(state);
      gateSave(next, prev, now - savedAtOf(rec, file), false, SHARED_SAVES.has(user.id));
    } catch (e) {
      // A gate conflict (a shared save, a newer hold) is stale; any other gate refusal or an unreadable save is 400.
      const stale = e instanceof SaveGateError && e.conflict;
      return json(res, stale ? 409 : 400, { ok: false, error: stale ? "stale" : "bad request" }, noStore);
    }
    storeSave(users, user.id, rec, file, next, now);
    return json(res, 200, { ok: true, savedAt: Math.floor(now), hold: holdSummaryFromSave(next, now) }, noStore);
  }

  if (req.method === "GET" && url.pathname.startsWith("/watch/")) {
    const code = url.pathname.slice("/watch/".length).replace(/[^a-z0-9]/gi, "");
    const file = path.join(WATCH, `${code}.json`);
    if (!fs.existsSync(file)) return json(res, 404, { error: "no watch" });
    return text(res, 200, fs.readFileSync(file, "utf8"), "application/json");
  }

  if (url.pathname === "/save") {
    const u = userFromToken(bearer(req));
    if (!u) return refuse(res, req);
    const file = path.join(SAVES, `${u.id}.json`);
    if (req.method === "GET") {
      if (!fs.existsSync(file)) return json(res, 404, { error: "no save" });
      return text(res, 200, fs.readFileSync(file, "utf8"), "application/json");
    }
    if (req.method === "PUT") {
      const users = readUsers();
      const rec = users[u.id] || u;
      const now = Date.now();
      let body;
      try {
        body = await readBody(req);
        let prev = null;
        let prevAt = now;
        if (fs.existsSync(file)) {
          try { prev = JSON.parse(fs.readFileSync(file, "utf8")); } catch { prev = null; }
          prevAt = Number.isFinite(rec.saveAt) ? rec.saveAt : fs.statSync(file).mtimeMs;
        }
        gateSave(body, prev, now - prevAt, url.searchParams.get("replace") === "1", SHARED_SAVES.has(u.id));
      } catch (e) {
        if (e instanceof SaveGateError && e.conflict) {
          // Hand back the cloud hold so the client can load it instead of overwriting it.
          const cloud = fs.existsSync(file) ? fs.readFileSync(file, "utf8") : null;
          return json(res, 409, { error: e.message, conflict: true, save: cloud });
        }
        if (e instanceof SaveGateError) return json(res, e.status, { error: e.message });
        return json(res, 400, { error: "bad save" });
      }
      storeSave(users, u.id, rec, file, body, now);
      return json(res, 200, { ok: true });
    }
    return json(res, 405, { error: "Saves are replaced whole with PUT." });
  }

  if (req.method === "GET") {
    if (serveStatic(url.pathname, res, json)) return;
  }

  return json(res, 404, { error: "not found" });
}));

server.listen(PORT, LISTEN.host, () => {
  const port = server.address().port;
  const scheme = TLS ? "https" : "http";
  console.log(`second-crown cloud on ${LISTEN.host}:${port} ${scheme} discord=${Boolean(DISCORD_CLIENT_ID)} dist=${fs.existsSync(DIST)} trustProxy=${LISTEN.trustProxy}`);
  console.log(`Godot guild base URL: ${scheme}://localhost:${port} (endpoint list: /api)`);
});
