// One hook that owns the web client's last confirmed server views: guild, research, home-store copy, raids and
// defender notices. Every view is replaced only by a server reply that carries it; a failed call (Unavailable,
// SignIn, network) leaves the last confirmed view in place and sets a banner instead.
// Store sync: with a LocalStores bridge, the hook reports the web client's Food/Wood/Stone/Gold every few seconds
// and right before a donation, research start or raid claim (all under the same lock). After the server confirms
// that spend, the bridge moves the local strip onto the server's number. Nothing else touches local game state.

import React from "react";
import {
  guildApi,
  mergeNotices,
  noticeKey,
  serverTransport,
  safeToken,
  raidApi,
  researchApi,
  type ApiResult,
  type DefenderNotice,
  type GuildView,
  type RaidEntry,
  type ResearchProgress,
  type Stores,
  type StoreName,
  type Transport,
  type WireBase,
} from "../net/guildApi";
import { cloudUrl } from "../net/cloud";
import { STORE_REPORT_BACKOFF_MS, STORE_REPORT_MS, sameStores, type LocalStores, type StoreReport } from "./storeSync";

export interface ServerBanner {
  kind: "ok" | "refused" | "signin" | "unavailable";
  text: string;
}

export interface ResearchView {
  progress: ResearchProgress;
  serverUnixMs: number;
  /** Local Date.now() when the reply arrived (to count the wall clock forward between replies). */
  receivedAtLocalMs: number;
}

export interface ServerHoldState {
  loaded: boolean;
  noGuild: boolean;
  guild: GuildView | null;
  /** Local Date.now() when the guild view arrived. */
  guildAtLocalMs: number;
  research: ResearchView | null;
  stores: Stores | null;
  raids: RaidEntry[];
  notices: DefenderNotice[];
  banner: ServerBanner | null;
  busy: boolean;
  storeSync?: "confirmed" | "limited" | "retry" | "awaiting";
}

const EMPTY: ServerHoldState = {
  loaded: false,
  noGuild: false,
  guild: null,
  guildAtLocalMs: 0,
  research: null,
  stores: null,
  raids: [],
  notices: [],
  banner: null,
  busy: false,
};

/** Refresh period while the panels are mounted and the page is visible. */
export const POLL_MS = 30_000;

function bannerFor(r: ApiResult<WireBase>, okText?: string): ServerBanner | null {
  if (r.ok) return okText || r.message ? { kind: "ok", text: okText || r.message } : null;
  if (r.status === "SignIn") return { kind: "signin", text: r.message };
  if (r.status === "Unavailable") return { kind: "unavailable", text: r.message || "The server is unavailable. Showing the last confirmed view." };
  return { kind: "refused", text: r.message || "The server refused that." };
}

/** Applies persisted snapshots. Defender notices come from their own confirmed ledger. */
export function applyReply(s: ServerHoldState, r: ApiResult<WireBase>, nowLocalMs: number): ServerHoldState {
  const notices = mergeNotices(s.notices, r.notices);
  const next = notices === s.notices ? s : { ...s, notices };
  const b = r.body as (WireBase & Record<string, unknown>) | undefined;
  if (!r.ok || b?.persisted !== true) return next;

  const guild = b.view as GuildView | undefined;
  const progress = b.research as ResearchProgress | undefined;
  return {
    ...next,
    loaded: s.loaded || Boolean(guild) || b.status === "NoGuild",
    guild: guild ?? (b.status === "NoGuild" ? null : s.guild),
    guildAtLocalMs: guild ? nowLocalMs : s.guildAtLocalMs,
    noGuild: b.status === "NoGuild" || (!guild && s.noGuild),
    stores: (b.stores as Stores | undefined) ?? (progress ? null : s.stores),
    research: progress ? { progress, serverUnixMs: Number(b.serverUnixMs), receivedAtLocalMs: nowLocalMs } : s.research,
    raids: Array.isArray(b.raids) ? b.raids as RaidEntry[] : s.raids,
  };
}

/** How a locked request reports back: an action sets the banner, a refresh keeps an earlier confirmation, a
 *  background store report stays quiet unless sign-in is needed. */
type Mode = "action" | "refresh" | "background";

interface Batch {
  /** Replies in the order they are applied (later replies win). */
  results: ApiResult<WireBase>[];
  /** The reply the banner describes; defaults to the first. */
  main?: ApiResult<WireBase>;
}

function storesOf(r?: ApiResult<WireBase>): Stores | undefined {
  return r?.ok && r.body?.persisted === true ? (r.body as WireBase & { stores?: Stores }).stores : undefined;
}

/** A preflight report is never a receipt for the action that follows it. */
export function confirmedActionStores(action: ApiResult<WireBase>, followup?: ApiResult<WireBase>) {
  return action.ok ? storesOf(action) ?? storesOf(followup) : undefined;
}

export function useServerHold(baseUrl: string, token: string, active: boolean, local?: LocalStores) {
  const [state, setState] = React.useState<ServerHoldState>(EMPTY);
  const alive = React.useRef(true);
  const inFlight = React.useRef(false);
  const signInRequired = React.useRef(false);
  const dismissed = React.useRef(new Set<string>());
  const localRef = React.useRef(local);
  localRef.current = local;
  const hasLocal = Boolean(local);
  /** Last stores the server holds for this client; a background report is skipped while the strip still matches. */
  const lastReported = React.useRef<Stores | null>(null);
  const reportPausedUntil = React.useRef(0);
  const awaitingBalance = React.useRef<StoreReport | null>(null);
  const transport = React.useMemo(() => serverTransport(baseUrl, token), [baseUrl, token]);
  const isCurrent = React.useCallback(() => alive.current && baseUrl === cloudUrl() && token === safeToken(), [baseUrl, token]);

  const reportStores = React.useCallback(async (report: StoreReport) => {
    const result = await guildApi.stores(report.stores, transport);
    if (isCurrent()) {
      const stores = storesOf(result);
      if (stores) {
        lastReported.current = report.stores;
        reportPausedUntil.current = 0;
      } else {
        reportPausedUntil.current = Date.now() + STORE_REPORT_BACKOFF_MS;
      }
      setState((s) => ({ ...s, storeSync: !stores ? "retry" : sameStores(stores, report.stores) ? "confirmed" : "limited" }));
    }
    return result;
  }, [isCurrent, transport]);

  const matchStores = React.useCallback((stores: Stores, report: StoreReport) => {
    if (!isCurrent() || !localRef.current?.match(stores, report)) return;
    // If the economy moved while the request was pending, a later report can send that delta.
    lastReported.current = stores;
    setState((s) => ({ ...s, storeSync: "confirmed" }));
  }, [isCurrent]);

  React.useEffect(() => {
    alive.current = true;
    return () => { alive.current = false; };
  }, []);

  // Hold the same lock for background reads, store reports, manual refresh and writes. An older poll or report
  // cannot land after a write, and a second click cannot start another write before React renders.
  const execute = React.useCallback(async (load: () => Promise<Batch>, mode: Mode, okText?: string) => {
    if (!isCurrent() || inFlight.current || (mode !== "refresh" && signInRequired.current)) return;
    inFlight.current = true;
    setState((s) => ({ ...s, busy: true }));
    try {
      const { results, main = results[0] } = await load();
      if (!isCurrent()) return;
      const authFailure = results.find((r) => r.status === "SignIn");
      if (authFailure || results.some((r) => r.ok)) signInRequired.current = Boolean(authFailure);
      const problem = authFailure ?? results.find((r) => !r.ok);
      const now = Date.now();
      setState((s) => {
        // A refresh or report that hits 401 retains the views from the last verified session.
        let next = s;
        if (mode === "action" || !authFailure) {
          for (const r of results) {
            next = applyReply(next, { ...r, notices: r.notices?.filter((n) => !dismissed.current.has(noticeKey(n))) }, now);
          }
        }
        let banner: ServerBanner | null;
        if (signInRequired.current && !authFailure && s.banner?.kind === "signin") {
          banner = s.banner;
        } else if (mode === "background") {
          banner = authFailure ? bannerFor(authFailure) : s.banner;
        } else if (problem) {
          banner = bannerFor(problem);
          if (mode === "action" && main?.ok && problem !== main && banner) {
            banner = { ...banner, text: `${okText ?? main.message} ${banner.text}`.trim() };
          }
        } else {
          banner = mode === "refresh" ? (s.banner?.kind === "ok" ? s.banner : null) : bannerFor(main, okText);
        }
        return { ...next, banner, busy: false };
      });
    } catch {
      if (isCurrent()) setState((s) => ({ ...s, busy: false, banner: mode === "background" ? s.banner
        : { kind: "unavailable", text: "Could not finish the server request. Refresh to try again." } }));
    } finally {
      inFlight.current = false;
    }
  }, [isCurrent]);

  const refresh = React.useCallback(() => execute(async () => {
    const results = await Promise.all([guildApi.fetch(transport), researchApi.fetch(transport), raidApi.fetch(transport)]);
    const pending = awaitingBalance.current;
    const stores = storesOf(results[1]);
    if (pending && stores && !results.some((r) => r.status === "SignIn") && isCurrent()) {
      awaitingBalance.current = null;
      matchStores(stores, pending);
      setState((s) => ({ ...s, storeSync: "confirmed" }));
    }
    return { results };
  }, "refresh"), [execute, isCurrent, matchStores, transport]);

  React.useEffect(() => {
    const poll = () => {
      if (document.visibilityState !== "visible" || signInRequired.current) return;
      if (active) void refresh();
      else void execute(async () => ({ results: [await guildApi.fetch(transport)] }), "background");
    };
    if (active) poll();
    const id = window.setInterval(poll, POLL_MS);
    document.addEventListener("visibilitychange", poll);
    return () => {
      window.clearInterval(id);
      document.removeEventListener("visibilitychange", poll);
    };
  }, [active, execute, refresh, transport]);

  // Background store report: every few seconds while the page is visible, only when the totals changed.
  // Runs on every tab, so the server copy follows the strip.
  React.useEffect(() => {
    if (!hasLocal) return;
    const report = () => {
      if (document.visibilityState !== "visible" || signInRequired.current || inFlight.current) return;
      if (awaitingBalance.current || Date.now() < reportPausedUntil.current) return;
      const report = localRef.current?.read();
      if (!report || sameStores(report.stores, lastReported.current)) return;
      void execute(async () => ({ results: [await reportStores(report)] }), "background");
    };
    const id = window.setInterval(report, STORE_REPORT_MS);
    return () => window.clearInterval(id);
  }, [hasLocal, execute, reportStores]);

  /** Reports the loaded hold before spending. Matches only a confirmed post-action balance. */
  const run = React.useCallback((
    call: (t: Transport) => Promise<ApiResult<WireBase>>,
    okText?: string,
    opts: { spend?: boolean; refreshStores?: boolean } = {},
  ) => execute(async () => {
    const bridge = opts.spend ? localRef.current : undefined;
    const reported = bridge?.read() ?? null;
    const results: ApiResult<WireBase>[] = [];
    if (bridge && (!reported || awaitingBalance.current)) {
      return { results: [{ ok: false, status: "Refused", message: reported
        ? "Refresh the confirmed loot balance before starting another store action." : "Wait for your hold to load." }] };
    }
    if (reported) {
      const report = await reportStores(reported);
      results.push(report);
      if (!report.ok || !isCurrent()) return { results, main: report };
      if (bridge?.read()?.hold !== reported.hold) {
        results.push({ ok: false, status: "Refused", message: "Your hold changed. Review its stores and try again." });
        return { results, main: results[1] };
      }
    }
    const result = await call(transport);
    results.push(result);
    if (!result.ok || !isCurrent()) return { results, main: result };

    let followup: ApiResult<WireBase> | undefined;
    if (opts.refreshStores && !storesOf(result)) {
      followup = await researchApi.fetch(transport);
      results.push(followup);
    }
    if (reported && isCurrent()) {
      const stores = confirmedActionStores(result, followup);
      if (stores) matchStores(stores, reported);
      else if (bridge?.read()?.hold === reported.hold) {
        awaitingBalance.current = reported;
        setState((s) => ({ ...s, storeSync: "awaiting" }));
        if (followup?.ok) results.push({ ok: false, status: "Unavailable", message: "Refresh to confirm the updated balance." });
      }
    }
    return { results, main: result };
  }, "action", okText), [execute, isCurrent, matchStores, reportStores, transport]);

  const actions = React.useMemo(
    () => ({
      refresh,
      found: (name: string, guild: string) => run((t) => guildApi.found(name, guild, t)),
      donate: (store: StoreName, amount: number) => run((t) => guildApi.donate(store, amount, t), undefined, { spend: true }),
      build: (hall: string) => run((t) => guildApi.build(hall, t)),
      tier: () => run((t) => guildApi.tier(t)),
      startResearch: (tech: string) => run((t) => researchApi.start(tech, t), undefined, { spend: true }),
      claimResearch: (tech: string) => run((t) => researchApi.claim(tech, t)),
      claimRaid: (raid: string) => run((t) => raidApi.claim(raid, t), "Loot claim confirmed.", { spend: true, refreshStores: true }),
      dismissNotice: (n: DefenderNotice) => {
        const key = noticeKey(n);
        dismissed.current.add(key);
        setState((s) => ({ ...s, notices: s.notices.filter((x) => noticeKey(x) !== key) }));
      },
      dismissBanner: () => setState((s) => ({ ...s, banner: null })),
    }),
    [refresh, run],
  );

  return { state, actions };
}
