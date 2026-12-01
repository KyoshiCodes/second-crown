// One hook that owns the web client's last confirmed server views: guild, research, home-store copy, raids and
// defender notices. Every view is replaced only by a server reply that carries it; a failed call (Unavailable,
// SignIn, network) leaves the last confirmed view in place and sets a banner instead.
// Read-only toward packages/sim: nothing here changes the local game state.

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

export function useServerHold(baseUrl: string, token: string, active: boolean) {
  const [state, setState] = React.useState<ServerHoldState>(EMPTY);
  const alive = React.useRef(true);
  const inFlight = React.useRef(false);
  const signInRequired = React.useRef(false);
  const dismissed = React.useRef(new Set<string>());
  const transport = React.useMemo(() => serverTransport(baseUrl, token), [baseUrl, token]);

  React.useEffect(() => {
    alive.current = true;
    return () => { alive.current = false; };
  }, []);

  // Hold the same lock for background reads, manual refresh and writes. An older poll cannot
  // land after a write, and a second click cannot start another write before React renders.
  const execute = React.useCallback(async (
    load: () => Promise<ApiResult<WireBase>[]>,
    refresh = false,
    okText?: string,
  ) => {
    if (inFlight.current || (!refresh && signInRequired.current)) return;
    inFlight.current = true;
    setState((s) => ({ ...s, busy: true }));
    try {
      const results = await load();
      if (!alive.current) return;
      const authFailure = results.find((r) => r.status === "SignIn");
      signInRequired.current = Boolean(authFailure);
      const problem = authFailure ?? results.find((r) => !r.ok);
      const now = Date.now();
      setState((s) => {
        // A refresh that hits 401 retains the views from the last verified session.
        let next = s;
        if (!refresh || !authFailure) {
          for (const r of results) {
            next = applyReply(next, { ...r, notices: r.notices?.filter((n) => !dismissed.current.has(noticeKey(n))) }, now);
          }
        }
        let banner = problem ? bannerFor(problem) : refresh
          ? (s.banner?.kind === "ok" ? s.banner : null)
          : bannerFor(results[0], okText);
        if (problem && !refresh && results[0]?.ok && banner) {
          banner = { ...banner, text: `${okText ?? results[0].message} ${banner.text}`.trim() };
        }
        return { ...next, banner, busy: false };
      });
    } catch {
      if (alive.current) setState((s) => ({ ...s, busy: false,
        banner: { kind: "unavailable", text: "Could not finish the server request. Refresh to try again." } }));
    } finally {
      inFlight.current = false;
    }
  }, []);

  const refresh = React.useCallback(() => execute(
    () => Promise.all([guildApi.fetch(transport), researchApi.fetch(transport), raidApi.fetch(transport)]),
    true,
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

  const run = React.useCallback((
    call: (t: Transport) => Promise<ApiResult<WireBase>>, okText?: string, refreshStores = false,
  ) => execute(async () => {
    const result = await call(transport);
    return refreshStores && result.ok && alive.current
      ? [result, await researchApi.fetch(transport)] : [result];
  }, false, okText), [execute, transport]);

  const actions = React.useMemo(
    () => ({
      refresh,
      found: (name: string, guild: string) => run((t) => guildApi.found(name, guild, t)),
      donate: (store: StoreName, amount: number) => run((t) => guildApi.donate(store, amount, t)),
      build: (hall: string) => run((t) => guildApi.build(hall, t)),
      tier: () => run((t) => guildApi.tier(t)),
      startResearch: (tech: string) => run((t) => researchApi.start(tech, t)),
      claimResearch: (tech: string) => run((t) => researchApi.claim(tech, t)),
      claimRaid: (raid: string) => run((t) => raidApi.claim(raid, t), "Loot claimed into your server stores.", true),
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
