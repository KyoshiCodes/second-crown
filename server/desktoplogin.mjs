// Discord sign-in for the Godot desktop client. Memory only: a restart forgets pending logins and codes.
//
//   1. The shell opens GET /auth/discord/desktop in the player's browser. The server makes the login nonce itself
//      (start), stores it here and in the usual sc_login cookie, and sends the browser to Discord.
//   2. Discord returns to the same /auth/discord/callback the web client uses. A state this module issued
//      (claimStart) gets a page with a short one-time code instead of the web redirect. Nothing is written yet:
//      the code holds only the Discord identity. The callback does not ask for the sc_login cookie here: the
//      server made this state itself, it works once and expires, and the code page only shows the code to
//      whoever approved on Discord. A browser that lost the cookie (the shell opened the server on one address,
//      Discord came back on another; a private window; strict cookie settings) can still finish.
//   3. The shell posts the code to POST /auth/discord/desktop (redeem). Only then is the account written and its
//      login token handed back. A code works once and expires after DESKTOP_CODE_TTL_MS.
//
// It never reads or writes a save and never runs the sim.

import crypto from "node:crypto";
import { NONCE_MAX_AGE_S } from "./nonce.mjs";

// No 0/O or 1/I: easy to read off a page and type. 32 symbols × 8 = 40 bits, and a byte % 32 has no bias.
export const DESKTOP_CODE_ALPHABET = "23456789ABCDEFGHJKLMNPQRSTUVWXYZ";
const ALPHABET = DESKTOP_CODE_ALPHABET;
export const DESKTOP_CODE_LENGTH = 8;
export const DESKTOP_CODE_TTL_MS = 5 * 60 * 1000;
export const DESKTOP_START_TTL_MS = NONCE_MAX_AGE_S * 1000;
// Pending starts and codes held at once. When full, the oldest expired entries go first; then a new one is refused.
export const MAX_PENDING = 2000;
// Wrong codes one address may send per window before it is told to wait.
export const MAX_BAD_CODES = 10;
export const BAD_CODE_WINDOW_MS = 10 * 60 * 1000;

export const BAD_CODE = "That sign-in code is not valid or has expired. Press Sign in with Discord to get a new one.";
export const TOO_MANY_CODES = "Too many wrong sign-in codes from this address. Wait a few minutes, then start again.";
export const DESKTOP_START_EXPIRED = "This Discord sign-in link is too old or was already used. Press Sign in with Discord in the desktop client to start again.";
export const DESKTOP_BUSY = "Too many Discord sign-ins are waiting on this server. Try again in a few minutes.";

/** Uppercase, spaces and dashes dropped. "" when it cannot be a code. */
export function normalizeCode(raw) {
  if (typeof raw !== "string") return "";
  const code = raw.toUpperCase().replace(/[\s-]/g, "");
  if (code.length !== DESKTOP_CODE_LENGTH) return "";
  for (const ch of code) if (!ALPHABET.includes(ch)) return "";
  return code;
}

/** "ABCD-EFGH": how the code is shown on the page. */
export function formatCode(code) {
  return `${code.slice(0, 4)}-${code.slice(4)}`;
}

export function createDesktopLogins({ now = Date.now, randomBytes = crypto.randomBytes } = {}) {
  const starts = new Map(); // state -> expiresAt
  const spent = new Map(); // claimed state -> when it would have expired, so a replay never falls through to the web login
  const codes = new Map(); // code -> { identity, expiresAt }
  const misses = new Map(); // address -> { start, n }

  function prune(map, at) {
    for (const [k, v] of map) if ((typeof v === "number" ? v : v.expiresAt) <= at) map.delete(k);
  }
  function room(map, at) {
    if (map.size >= MAX_PENDING) prune(map, at);
    return map.size < MAX_PENDING;
  }
  function newCode() {
    const bytes = randomBytes(DESKTOP_CODE_LENGTH);
    let out = "";
    for (let i = 0; i < DESKTOP_CODE_LENGTH; i++) out += ALPHABET[bytes[i] % ALPHABET.length];
    return out;
  }

  function claimStart(state) {
    if (typeof state !== "string") return "none";
    const at = now();
    if (spent.has(state)) return spent.get(state) > at ? "expired" : "none";
    const exp = starts.get(state);
    if (exp === undefined) return "none";
    starts.delete(state);
    if (exp <= at) return "expired";
    if (room(spent, at)) spent.set(state, exp);
    return "live";
  }

  return {
    /** A new login nonce for the desktop flow, or null when the table is full. */
    start() {
      const at = now();
      if (!room(starts, at)) return null;
      const state = randomBytes(24).toString("base64url"); // 32 chars, matches NONCE_RE
      starts.set(state, at + DESKTOP_START_TTL_MS);
      return state;
    },
    /**
     * "live" once for a state start() issued that has not expired; "expired" for one that has, or that was already
     * claimed (until its time would have run out); "none" for anything else (web nonces are never here).
     */
    claimStart,
    /** True once for a state start() issued and that has not expired. */
    takeStart(state) {
      return claimStart(state) === "live";
    },
    /** A one-time code for this Discord identity ({ discordId, name }), or null when the table is full. */
    issue(identity) {
      const at = now();
      if (!room(codes, at)) return null;
      let code;
      do code = newCode(); while (codes.has(code));
      codes.set(code, { identity: { ...identity }, expiresAt: at + DESKTOP_CODE_TTL_MS });
      return code;
    },
    /**
     * { identity } for a live code (and the code is gone), { error: BAD_CODE } for a wrong or old one,
     * { error: TOO_MANY_CODES, limited: true } once this address has sent too many wrong codes.
     */
    redeem(raw, address = "") {
      const at = now();
      const addr = typeof address === "string" ? address : "";
      let rec = misses.get(addr);
      if (rec && at - rec.start >= BAD_CODE_WINDOW_MS) { misses.delete(addr); rec = undefined; }
      if (rec && rec.n >= MAX_BAD_CODES) return { error: TOO_MANY_CODES, limited: true };
      const code = normalizeCode(raw);
      const hit = code ? codes.get(code) : undefined;
      if (hit) codes.delete(code);
      if (hit && hit.expiresAt > at) return { identity: hit.identity };
      if (!rec) {
        if (misses.size >= MAX_PENDING) prune(misses, at - BAD_CODE_WINDOW_MS);
        rec = { start: at, n: 0 };
        misses.set(addr, rec);
      }
      rec.n++;
      return { error: BAD_CODE };
    },
    get pending() {
      return { starts: starts.size, codes: codes.size };
    },
  };
}

function escapeHtml(s) {
  return String(s).replace(/[&<>"']/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);
}

/** The page Discord's callback shows for a desktop login: the code, big, and what to do with it. */
export function desktopCodePage(code, name) {
  const shown = formatCode(code);
  const minutes = Math.round(DESKTOP_CODE_TTL_MS / 60000);
  return `<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Second Crown · Desktop sign-in code</title>
<style>
body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;background:#1b1a17;color:#efe6d2;font:16px/1.5 system-ui,sans-serif}
main{max-width:30rem;padding:2rem;text-align:center}
h1{font-size:1.3rem;margin:0 0 .5rem}
.code{font:700 2.6rem/1.2 ui-monospace,Consolas,monospace;letter-spacing:.18em;background:#2a2823;border:1px solid #6b5a3a;border-radius:8px;padding:.6rem 1rem;margin:1.2rem 0;user-select:all}
p{margin:.4rem 0;color:#cfc4ab}
</style></head>
<body><main>
<h1>Signed in to Discord as ${escapeHtml(name)}</h1>
<p>Type this code into the Second Crown desktop client:</p>
<div class="code" id="code">${shown}</div>
<p>It works once and expires in ${minutes} minutes. You can close this tab afterwards.</p>
<p>Did not start a desktop sign-in? Close this tab; nothing has changed.</p>
</main></body></html>`;
}
