// Login tokens: one live token per account, an expiry, and a way to end it (logout).
//
//   * issueToken  gives the account a fresh token and forgets the old one. Every sign-in calls it (guest, Discord on
//                 either client, a pasted token swapped through POST /auth/renew), so signing in again ends the
//                 previous token for that account.
//   * findToken   says whether a token is live, expired (kept until replaced, so the reply can say "expired"), or unknown.
//   * touchToken  slides the expiry: a token used within TOKEN_TTL_MS keeps working. It moves at most once per
//                 TOKEN_RENEW_STEP_MS, so a busy account does not rewrite users.json on every request.
//   * revokeToken drops the token (POST /auth/logout). The account and its save stay.
//   * migrateTokens gives tokens issued before expiry existed a full lifetime from now, once, at start.
//
// Pure: no files, no clock of its own. index.mjs reads and writes users.json around these.

import crypto from "node:crypto";

export const DAY_MS = 24 * 60 * 60 * 1000;
/** A token stops working this long after it was last used. */
export const DEFAULT_TOKEN_TTL_MS = 30 * DAY_MS;
/** The expiry is pushed forward at most this often per account. */
export const TOKEN_RENEW_STEP_MS = DAY_MS;

export const TOKEN_EXPIRED = "Your sign-in has expired. Sign in again to continue.";
export const TOKEN_UNKNOWN = "unauthorized";

/** TOKEN_TTL_MS from the environment when it is a positive whole number of ms, else 30 days. */
export function tokenTtlFrom(env = process.env) {
  const n = Number(env.TOKEN_TTL_MS);
  return Number.isInteger(n) && n > 0 ? n : DEFAULT_TOKEN_TTL_MS;
}

export function newToken(randomBytes = crypto.randomBytes) {
  return randomBytes(16).toString("hex");
}

/** Gives rec a fresh token that expires ttl from now. The old token stops working. Returns the new token. */
export function issueToken(rec, now, ttl, make = newToken) {
  rec.token = make();
  rec.tokenExpiresAt = now + ttl;
  return rec.token;
}

/** Ends rec's token. True when there was one. */
export function revokeToken(rec) {
  const had = typeof rec?.token === "string" && rec.token.length > 0;
  if (rec) {
    delete rec.token;
    delete rec.tokenExpiresAt;
  }
  return had;
}

function sameToken(a, b) {
  if (typeof a !== "string" || typeof b !== "string" || a.length === 0 || a.length !== b.length) return false;
  return crypto.timingSafeEqual(Buffer.from(a), Buffer.from(b));
}

/** { user, state: "live" | "expired" } for the account holding this token, or { user: null, state: "unknown" }. */
export function findToken(users, token, now) {
  if (typeof token !== "string" || token.length === 0) return { user: null, state: "unknown" };
  for (const u of Object.values(users)) {
    if (!sameToken(u?.token, token)) continue;
    const live = !Number.isFinite(u.tokenExpiresAt) || u.tokenExpiresAt > now;
    return { user: u, state: live ? "live" : "expired" };
  }
  return { user: null, state: "unknown" };
}

/** Slides rec's expiry to ttl from now when it last moved at least TOKEN_RENEW_STEP_MS ago. True when it changed. */
export function touchToken(rec, now, ttl) {
  if (!rec?.token) return false;
  const next = now + ttl;
  if (Number.isFinite(rec.tokenExpiresAt) && next - rec.tokenExpiresAt < TOKEN_RENEW_STEP_MS) return false;
  rec.tokenExpiresAt = next;
  return true;
}

/** Gives every token without an expiry a full lifetime from now. Returns how many changed. */
export function migrateTokens(users, now, ttl) {
  let changed = 0;
  for (const u of Object.values(users)) {
    if (u?.token && !Number.isFinite(u.tokenExpiresAt)) {
      u.tokenExpiresAt = now + ttl;
      changed++;
    }
  }
  return changed;
}

/** The body of a 401 for this token state. `reason` lets a client say "expired" instead of a plain refusal. */
export function refusal(state) {
  return state === "expired" ? { error: TOKEN_EXPIRED, reason: "expired" } : { error: TOKEN_UNKNOWN, reason: "unknown" };
}
