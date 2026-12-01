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
  notices?: DefenderNotice[];
}

// ------------------------------------------------------------------ identity

const LOCAL_ID_KEY = "sc-guild-local-id";
let temporaryPlayerId: string | undefined;

/** This browser's stable fallback id, used only when no login token is present. */
export function localPlayerId(): string {
  const createId = () => `web-${globalThis.crypto?.randomUUID?.() ?? Math.random().toString(36).slice(2)}`;
  try {
    const saved = localStorage.getItem(LOCAL_ID_KEY);
    if (saved) return saved;
    const id = temporaryPlayerId ??= createId();
    localStorage.setItem(LOCAL_ID_KEY, id);
    return id;
  } catch {
    return temporaryPlayerId ??= createId();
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

/** Capture the URL, token and fallback ID once for every request in a refresh or action. */
export function serverTransport(baseUrl: string, token: string): Transport {
  const id = localPlayerId();
  return { ...defaultTransport, baseUrl: () => baseUrl, token: () => token, localId: () => id };
}

const REQUEST_TIMEOUT_MS = 10_000;
const isRecord = (value: unknown): value is Record<string, unknown> =>
  value !== null && typeof value === "object" && !Array.isArray(value);
const isText = (value: unknown): value is string => typeof value === "string";
const isCount = (value: unknown): value is number => typeof value === "number" && Number.isSafeInteger(value) && value >= 0;
const isTime = (value: unknown): value is number => isCount(value) && value > 0 && value <= 8.64e15;
const isStores = (value: unknown) => isRecord(value) && STORES.every((key) => isCount(value[key]));
const isTextList = (value: unknown) => Array.isArray(value) && value.every(isText);

function isGuildView(value: unknown): boolean {
  if (!isRecord(value) || !isTime(value.serverUnixMs) || !isCount(value.revision) || !isRecord(value.guild)) return false;
  const g = value.guild;
  return isText(g.name) && isCount(g.tier) && isStores(g.treasury) && isTextList(g.log)
    && isRecord(g.halls) && Object.values(g.halls).every((h) => isRecord(h) && isCount(h.tier)
      && isCount(h.buildStartUnixMs) && isCount(h.buildDoneUnixMs))
    && Array.isArray(g.members) && g.members.every((m) => isRecord(m) && isText(m.id) && isText(m.name)
      && isText(m.rank) && isCount(m.donated))
    && Array.isArray(value.presence) && value.presence.every((p) => isRecord(p) && isText(p.id) && isText(p.action));
}

function isNotice(value: unknown): value is DefenderNotice {
  return isRecord(value) && (value.id === undefined || isText(value.id)) && isText(value.raidId) && isTime(value.atUnixMs)
    && isText(value.raider) && isText(value.target) && (value.title === undefined || isText(value.title))
    && (value.text === undefined || isText(value.text)) && (value.outcome === "Victory" || value.outcome === "Repelled")
    && typeof value.lootTaken === "boolean" && isRecord(value.loot) && Object.values(value.loot).every(isCount)
    && (value.damaged === null || (isRecord(value.damaged) && isText(value.damaged.label) && isText(value.damaged.state)));
}

/** Check the parts the panels consume and the receipt required by the requested mutation. */
function confirms(path: string, b: Record<string, unknown>, payload: Record<string, unknown>): boolean {
  if (b.persisted !== true || (b.stores !== undefined && !isStores(b.stores))) return false;
  if (path.startsWith("/api/research/")) {
    const r = b.research;
    if (!isTime(b.serverUnixMs) || !isRecord(r) || !isTextList(r.completed)) return false;
    const a = r.active;
    if (a !== null && (!isRecord(a) || !isText(a.id) || !isTime(a.startedAtUnixMs)
      || !isTime(a.finishesAtUnixMs) || a.finishesAtUnixMs <= a.startedAtUnixMs)) return false;
    if (path === "/api/research/start") return isRecord(a) && a.id === payload.tech && isStores(b.stores);
    if (path === "/api/research/claim") return b.claimed === payload.tech
      && (r.completed as string[]).includes(payload.tech as string);
    return true;
  }
  if (path.startsWith("/api/raids/")) {
    if (!isTime(b.serverUnixMs) || !Array.isArray(b.raids) || !b.raids.every((raid) => isRecord(raid)
      && isText(raid.id) && isText(raid.targetName) && isText(raid.status) && typeof raid.claimed === "boolean"
      && (raid.result === null || (isRecord(raid.result) && isText(raid.result.outcome)
        && isRecord(raid.result.loot) && Object.values(raid.result.loot).every(isCount))))) return false;
    return path !== "/api/raids/claim" || (isRecord(b.claimed) && Object.values(b.claimed).some((v) => isCount(v) && v > 0)
      && b.raids.some((raid) => raid.id === payload.raid && raid.claimed === true));
  }
  return (b.status === "NoGuild" ? b.view === undefined : isGuildView(b.view))
    && (!["/api/guild/donate", "/api/guild/stores"].includes(path) || isStores(b.stores));
}

/** POSTs one wire request. The timeout covers both the headers and the JSON body. */
export async function post<T extends WireBase>(
  path: string,
  payload: Record<string, unknown> = {},
  t: Transport = defaultTransport,
): Promise<ApiResult<T>> {
  const ctrl = new AbortController();
  const timer = setTimeout(() => ctrl.abort(), REQUEST_TIMEOUT_MS);
  try {
    const token = t.token();
    const localId = t.localId();
    const headers: Record<string, string> = { "Content-Type": "application/json" };
    if (token) headers.Authorization = `Bearer ${token}`;
    const body = JSON.stringify({ ...payload, wire: WIRE, actor: localId, accountId: token ? undefined : localId, localId });
    const res = await t.fetch(`${t.baseUrl().replace(/\/+$/, "")}${path}`, {
      method: "POST", headers, body, signal: ctrl.signal, redirect: "error",
    });
    if (res.status === 401) return { ok: false, status: "SignIn", message: "Sign in again from Show tools → Cloud." };
    if (res.status >= 500 || res.status === 404 || res.status === 0) {
      return { ok: false, status: "Unavailable", message: res.status === 404
        ? "This server does not offer this panel." : `The server could not answer (HTTP ${res.status}).` };
    }

    const b: unknown = await res.json().catch((error: unknown) => {
      if (ctrl.signal.aborted) throw error;
      return null;
    });
    const message = isRecord(b) && isText(b.message) ? b.message : "";
    if (!res.ok) return { ok: false, status: "Refused", message: message || `The server refused this request (HTTP ${res.status}).` };
    if (!isRecord(b) || b.wire !== WIRE) {
      return { ok: false, status: "Unavailable", message: "The server returned an unreadable reply." };
    }
    if (b.status === "Unavailable") return { ok: false, status: "Unavailable", message };
    const noGuild = b.status === "NoGuild";
    if (b.status === "Refused" || (noGuild && path !== "/api/guild/fetch" && path !== "/api/guild/stores")) {
      return { ok: false, status: "Refused", message };
    }
    if (b.status !== "Ok" && !noGuild) {
      return { ok: false, status: "Unavailable", message: "The server returned an unknown reply status." };
    }
    // A delivered defender notice is backed by its own ledger, even if a guild or raid snapshot is still saving.
    const notices = Array.isArray(b.notifications) ? b.notifications.filter(isNotice) : undefined;
    if (!confirms(path, b, payload)) {
      return { ok: false, status: "Unavailable", message: "The server did not confirm the saved result. Refresh to check its status.", notices };
    }
    return { ok: true, status: "Ok", message, body: b as unknown as T, notices };
  } catch {
    return { ok: false, status: "Unavailable", message: ctrl.signal.aborted
      ? "The server took too long to reply." : "Could not reach the server." };
  } finally {
    clearTimeout(timer);
  }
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
export const noticeKey = (n: DefenderNotice) => n.id ?? `${n.raidId}@${n.atUnixMs}`;

export function mergeNotices(seen: DefenderNotice[], incoming: DefenderNotice[] | undefined, keep = 12): DefenderNotice[] {
  if (!incoming || incoming.length === 0) return seen;
  const have = new Set(seen.map(noticeKey));
  const fresh = incoming.filter((n) => {
    const key = noticeKey(n);
    if (have.has(key)) return false;
    have.add(key);
    return true;
  });
  return fresh.length === 0 ? seen : [...fresh, ...seen].sort((a, b) => b.atUnixMs - a.atUnixMs).slice(0, keep);
}
