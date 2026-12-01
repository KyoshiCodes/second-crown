// Typed client for the server-authoritative guild / raid / research endpoints (server/guildhttp.mjs).
// The Godot prototype speaks the same protocol (godot/core/Game.Core/GuildHttp.cs). The server owns every rule,
// time and balance: this module only sends requests and reads the replies. No packages/sim here.
//
// Identity: the login token (Authorization: Bearer) when one is present — the server then ignores body ids.
// Without a token the body carries a stable local fallback id ("accountId"/"localId"), the same rule Godot uses.
//
// Every call resolves (never throws) to an ApiResult: { ok, status, message, body? }.
//   ok:true          the server answered "Ok" (or "NoGuild" for guild fetch) and body is the confirmed reply
//   status "Refused" a rules refusal or a 4xx — body is present when the server sent a wire envelope
//   status "SignIn"  401: the token was refused (the caller should ask the player to sign in again)
//   status "Unavailable"  5xx, a network failure, or the server's own "Unavailable" reply
// Callers keep their last confirmed view on any non-ok result.

import { cloudName, cloudToken, cloudUrl } from "./cloud";

export const WIRE = 1;
export const STORES = ["Food", "Wood", "Stone", "Gold"] as const;
export type StoreName = (typeof STORES)[number];
export type Stores = Record<StoreName, number>;

export type WireStatus = "Ok" | "Refused" | "Unavailable" | "NoGuild" | string;

/** Fields every reply carries. */
export interface WireBase {
  wire: number;
  status: WireStatus;
  message: string;
  persisted: boolean;
}

/** One raid-defender notice (server/notices.mjs noticeFor). */
export interface DefenderNotice {
  id?: string;
  raidId: string;
  atUnixMs: number;
  raider: string;
  target: string;
  title?: string;
  outcome: "Victory" | "Repelled" | string;
  lootTaken: boolean;
  loot: Partial<Stores>;
  damaged: { label: string; state: string } | null;
  text?: string;
}

export interface GuildMember { id: string; name: string; rank: string; donated: number }
export interface GuildHall { tier: number; buildStartUnixMs: number; buildDoneUnixMs: number }
export interface GuildSave {
  version: number;
  savedAtUnixMs: number;
  name: string;
  tier: number;
  treasury: Stores;
  members: GuildMember[];
  halls: Record<string, GuildHall>;
  log: string[];
}
export interface GuildPresence { id: string; accountId: string; name: string; lastActiveUnixMs: number; action: string }
export interface GuildView { revision: number; serverUnixMs: number; guild: GuildSave; presence: GuildPresence[] }

export interface GuildWire extends WireBase {
  finished: string[];
  view?: GuildView;
  stores?: Stores;
  notifications?: DefenderNotice[];
  clamped?: string[];
  storesNote?: string;
}

export interface RaidEntry {
  id: string;
  kind: string;
  status: "Marching" | "Resolved" | string;
  targetId: string;
  targetName: string;
  holder?: string;
  declaredAtUnixMs: number;
  arrivesAtUnixMs: number;
  claimed?: boolean;
  result?: { outcome: string; loot?: Partial<Stores> } | null;
}
export interface RaidWire extends WireBase {
  revision: number;
  serverUnixMs: number;
  targets: unknown[];
  raids: RaidEntry[];
  claimed: Partial<Stores>;
  resolved: string[];
  notifications?: DefenderNotice[];
}

export interface ActiveResearch { id: string; startedAtUnixMs: number; finishesAtUnixMs: number }
export interface ResearchProgress { completed: string[]; active: ActiveResearch | null }
export interface ResearchWire extends WireBase {
  serverUnixMs: number;
  research?: ResearchProgress;
  stores?: Stores;
  shortStore?: string;
  claimed?: string;
}

export type ApiStatus = "Ok" | "Refused" | "SignIn" | "Unavailable";
export interface ApiResult<T extends WireBase> {
  ok: boolean;
  status: ApiStatus;
  message: string;
  body?: T;
}

// ------------------------------------------------------------------ identity

const LOCAL_ID_KEY = "sc-guild-local-id";

/** This browser's stable fallback id, used only when no login token is present. */
export function localPlayerId(): string {
  try {
    let id = localStorage.getItem(LOCAL_ID_KEY);
    if (!id) {
      const rand = typeof crypto !== "undefined" && "randomUUID" in crypto
        ? crypto.randomUUID().slice(0, 12)
        : Math.random().toString(36).slice(2, 14);
      id = `web-${rand}`;
      localStorage.setItem(LOCAL_ID_KEY, id);
    }
    return id;
  } catch {
    return "web-guest";
  }
}

// ------------------------------------------------------------------ transport

export interface Transport {
  baseUrl: () => string;
  token: () => string;
  localId: () => string;
  fetch: typeof fetch;
}

/** Reads that never throw (no localStorage in tests, private mode, or server render). */
export function safeToken(): string {
  try {
    return cloudToken();
  } catch {
    return "";
  }
}
export function safeName(): string {
  try {
    return cloudName();
  } catch {
    return "";
  }
}

const defaultTransport: Transport = {
  baseUrl: cloudUrl,
  token: safeToken,
  localId: localPlayerId,
  fetch: (...args) => fetch(...args),
};

const REQUEST_TIMEOUT_MS = 10_000;

/** Reads a server status into the client's four outcomes. */
function classify(wireStatus: string): ApiStatus {
  if (wireStatus === "Ok" || wireStatus === "NoGuild") return "Ok";
  if (wireStatus === "Unavailable") return "Unavailable";
  return "Refused";
}

/** POSTs one wire request. Never throws. */
export async function post<T extends WireBase>(
  path: string,
  payload: Record<string, unknown> = {},
  t: Transport = defaultTransport,
): Promise<ApiResult<T>> {
  const token = t.token();
  const localId = t.localId();
  const headers: Record<string, string> = { "Content-Type": "application/json" };
  if (token) headers.Authorization = `Bearer ${token}`;
  // With a token the server ignores body ids; they are still sent so local notices can be matched (localId).
  const body = JSON.stringify({ wire: WIRE, actor: localId, accountId: token ? undefined : localId, localId, ...payload });

  const ctrl = typeof AbortController !== "undefined" ? new AbortController() : null;
  const timer = ctrl ? setTimeout(() => ctrl.abort(), REQUEST_TIMEOUT_MS) : null;
  let res: Response;
  try {
    res = await t.fetch(`${t.baseUrl()}${path}`, { method: "POST", headers, body, signal: ctrl?.signal });
  } catch {
    return { ok: false, status: "Unavailable", message: "Could not reach the server. Showing the last confirmed view." };
  } finally {
    if (timer) clearTimeout(timer);
  }

  let parsed: T | undefined;
  try {
    parsed = (await res.json()) as T;
  } catch {
    parsed = undefined;
  }

  if (res.status === 401) {
    return { ok: false, status: "SignIn", message: parsed?.message || "Sign-in was refused. Sign in again on Crown → Cloud.", body: parsed };
  }
  if (!parsed || typeof parsed !== "object" || typeof parsed.status !== "string") {
    return {
      ok: false,
      status: res.status >= 500 || res.status === 0 ? "Unavailable" : "Refused",
      message: `The server sent an unexpected reply (HTTP ${res.status}).`,
    };
  }
  const status = res.ok ? classify(parsed.status) : res.status >= 500 ? "Unavailable" : "Refused";
  return { ok: status === "Ok", status, message: parsed.message ?? "", body: parsed };
}

// ------------------------------------------------------------------ endpoints

export const guildApi = {
  fetch: (t?: Transport) => post<GuildWire>("/api/guild/fetch", {}, t),
  found: (name: string, guild: string, t?: Transport) => post<GuildWire>("/api/guild/found", { name, guild }, t),
  donate: (store: StoreName, amount: number, t?: Transport) => post<GuildWire>("/api/guild/donate", { store, amount }, t),
  build: (hall: string, t?: Transport) => post<GuildWire>("/api/guild/build", { hall }, t),
  tier: (t?: Transport) => post<GuildWire>("/api/guild/tier", {}, t),
  presence: (name: string, action: string, t?: Transport) => post<GuildWire>("/api/guild/presence", { name, action }, t),
  /** Reports home stores. The server clamps growth; the web client does not call this automatically (see DEV-NOTES). */
  stores: (stores: Stores, t?: Transport) => post<GuildWire>("/api/guild/stores", { stores }, t),
};

export const raidApi = {
  fetch: (t?: Transport) => post<RaidWire>("/api/raids/fetch", {}, t),
  declare: (attacker: unknown, target: unknown, t?: Transport) => post<RaidWire>("/api/raids/declare", { attacker, target }, t),
  claim: (raid: string, t?: Transport) => post<RaidWire>("/api/raids/claim", { raid }, t),
};

export const researchApi = {
  fetch: (t?: Transport) => post<ResearchWire>("/api/research/fetch", {}, t),
  start: (tech: string, t?: Transport) => post<ResearchWire>("/api/research/start", { tech }, t),
  claim: (tech: string, t?: Transport) => post<ResearchWire>("/api/research/claim", { tech }, t),
};

// ------------------------------------------------------------------ helpers

/** Wall-clock time left, from the server's own clock reading plus local time elapsed since that reply. */
export function remainingMs(finishesAtUnixMs: number, serverUnixMs: number, receivedAtLocalMs: number, nowLocalMs: number): number {
  const serverNow = serverUnixMs + Math.max(0, nowLocalMs - receivedAtLocalMs);
  return Math.max(0, finishesAtUnixMs - serverNow);
}

export function formatRemaining(ms: number): string {
  if (ms <= 0) return "ready";
  const s = Math.ceil(ms / 1000);
  const h = Math.floor(s / 3600);
  const m = Math.floor((s % 3600) / 60);
  const sec = s % 60;
  if (h > 0) return `${h}h ${String(m).padStart(2, "0")}m`;
  if (m > 0) return `${m}m ${String(sec).padStart(2, "0")}s`;
  return `${sec}s`;
}

/** Plain sentence for a notice when the server sent no text. */
export function noticeLine(n: DefenderNotice): string {
  if (n.text) return n.text;
  const head = n.outcome === "Victory" ? `${n.raider} raided ${n.target}. Your defenders fell.` : `${n.raider} raided ${n.target}. Your defenders held.`;
  const lootKeys = STORES.filter((s) => (n.loot?.[s] ?? 0) > 0);
  const loot = n.lootTaken && lootKeys.length > 0 ? ` Taken: ${lootKeys.map((s) => `${n.loot[s]} ${s}`).join(", ")}.` : " No loot was taken.";
  const dmg = n.damaged ? ` ${n.damaged.label} was left ${n.damaged.state}.` : "";
  return head + loot + dmg;
}

/** Merges new notices into a seen list by notice id (the server may resend one after a failed "read" write). */
export function mergeNotices(seen: DefenderNotice[], incoming: DefenderNotice[] | undefined, keep = 12): DefenderNotice[] {
  if (!incoming || incoming.length === 0) return seen;
  const key = (n: DefenderNotice) => n.id ?? `${n.raidId}@${n.atUnixMs}`;
  const have = new Set(seen.map(key));
  const fresh = incoming.filter((n) => !have.has(key(n)));
  return fresh.length === 0 ? seen : [...fresh, ...seen].slice(0, keep);
}
