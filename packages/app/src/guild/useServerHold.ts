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
import { STORE_REPORT_BACKOFF_MS, STORE_REPORT_MS, sameStores, type LocalStores } from "./storeSync";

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

const storesOf = (r: ApiResult<WireBase> | undefined) => (r?.body as { stores?: Stores } | undefined)?.stores;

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
  const transport = React.useMemo(() => serverTransport(baseUrl, token), [baseUrl, token]);

  React.useEffect(() => {
    alive.current = true;
    return () => { alive.current = false; };
  }, []);

  // Hold the same lock for background reads, store reports, manual refresh and writes. An older poll or report
  // cannot land after a write, and a second click cannot start another write before React renders.
  const execute = React.useCallback(async (load: () => Promise<Batch>, mode: Mode, okText?: string) => {
    if (inFlight.current || (mode !== "refresh" && signInRequired.current)) return;
    inFlight.current = true;
    if (mode !== "background") setState((s) => ({ ...s, busy: true }));
    try {
      const { results, main = results[0] } = await load();
      if (!alive.current) return;
      const authFailure = results.find((r) => r.status === "SignIn");
      signInRequired.current = Boolean(authFailure);
      const problem = authFailure ?? results.find((r) => !r.ok);
      if (mode === "background" && problem) reportPausedUntil.current = Date.now() + STORE_REPORT_BACKOFF_MS;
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
        if (mode === "background") {
          banner = authFailure ? bannerFor(authFailure) : s.banner;
        } else if (problem) {
          banner = bannerFor(problem);
          if (mode === "action" && main?.ok && problem !== main && banner) {
            banner = { ...banner, text: `${okText ?? main.message} ${banner.text}`.trim() };
          }
        } else {
          banner = mode === "refresh" ? (s.banner?.kind === "ok" ? s.banner : null) : bannerFor(main, okText);
        }
        return { ...next, banner, busy: mode === "background" ? s.busy : false };
      });
    } catch {
      if (alive.current && mode !== "background") setState((s) => ({ ...s, busy: false,
        banner: { kind: "unavailable", text: "Could not finish the server request. Refresh to try again." } }));
    } finally {
      inFlight.current = false;
    }
  }, []);

  const refresh = React.useCallback(() => execute(
    async () => ({ results: await Promise.all([guildApi.fetch(transport), researchApi.fetch(transport), raidApi.fetch(transport)]) }),
    "refresh",
  ), [execute, transport]);

  React.useEffect(() => {
    if (!active) return;
    const poll = () => {
      if (document.visibilityState === "visible" && !signInRequired.current) void refresh();
    };
    poll();
    const id = window.setInterval(poll, POLL_MS);
    document.addEventListener("visibilitychange", poll);
    return () => {
      window.clearInterval(id);
      document.removeEventListener("visibilitychange", poll);
    };
  }, [active, refresh]);

  // Background store report: every few seconds while the page is visible, only when the totals changed.
  // Runs on every tab, so the server copy follows the strip.
  React.useEffect(() => {
    if (!hasLocal) return;
    const report = () => {
      if (document.visibilityState !== "visible" || signInRequired.current || inFlight.current) return;
      if (Date.now() < reportPausedUntil.current) return;
      const stores = localRef.current?.read() ?? null;
      if (!stores || sameStores(stores, lastReported.current)) return;
      void execute(async () => {
        const r = await guildApi.stores(stores, transport);
        if (r.ok) lastReported.current = stores;
        return { results: [r] };
      }, "background");
    };
    const id = window.setInterval(report, STORE_REPORT_MS);
    return () => window.clearInterval(id);
  }, [hasLocal, execute, transport]);

  /**
   * Runs one write. With `spend`, the current local stores are reported first (a failed report stops the write),
   * and once the server confirms the write, the local strip is matched to the server's stores.
   */
  const run = React.useCallback((
    call: (t: Transport) => Promise<ApiResult<WireBase>>,
    okText?: string,
    opts: { spend?: boolean; refreshStores?: boolean } = {},
  ) => execute(async () => {
    const bridge = opts.spend ? localRef.current : undefined;
    const reported = bridge?.read() ?? null;
    const results: ApiResult<WireBase>[] = [];
    if (reported) {
      const report = await guildApi.stores(reported, transport);
      results.push(report);
      if (!report.ok) return { results, main: report };
    }
    const result = await call(transport);
    results.push(result);
    if (result.ok && opts.refreshStores) results.push(await researchApi.fetch(transport));
    // Match the strip inside the lock, so the next report already carries the confirmed spend.
    const server = result.ok ? storesOf([...results].reverse().find((r) => r.ok && storesOf(r))) : undefined;
    if (bridge && reported && server) {
      bridge.match(server, reported);
      lastReported.current = bridge.read();
    }
    return { results, main: result };
  }, "action", okText), [execute, transport]);

  const actions = React.useMemo(
    () => ({
      refresh,
      found: (name: string, guild: string) => run((t) => guildApi.found(name, guild, t)),
      donate: (store: StoreName, amount: number) => run((t) => guildApi.donate(store, amount, t), undefined, { spend: true }),
      build: (hall: string) => run((t) => guildApi.build(hall, t)),
      tier: () => run((t) => guildApi.tier(t)),
      startResearch: (tech: string) => run((t) => researchApi.start(tech, t), undefined, { spend: true }),
      claimResearch: (tech: string) => run((t) => researchApi.claim(tech, t)),
      claimRaid: (raid: string) => run((t) => raidApi.claim(raid, t), "Loot claimed into your stores.", { spend: true, refreshStores: true }),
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
