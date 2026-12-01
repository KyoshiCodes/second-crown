// One hook that owns the web client's last confirmed server views: guild, research, home-store copy, raids and
// defender notices. Every view is replaced only by a server reply that carries it; a failed call (Unavailable,
// SignIn, network) leaves the last confirmed view in place and sets a banner instead.
// Read-only toward packages/sim: nothing here changes the local game state.

import React from "react";
import {
  guildApi,
  mergeNotices,
  raidApi,
  researchApi,
  type ApiResult,
  type DefenderNotice,
  type GuildView,
  type RaidEntry,
  type ResearchProgress,
  type Stores,
  type StoreName,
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

/** Folds one reply into state. Exported for tests. */
export function applyReply(s: ServerHoldState, r: ApiResult<WireBase>, nowLocalMs: number): ServerHoldState {
  const b = r.body as (WireBase & Record<string, unknown>) | undefined;
  if (!b || r.status === "Unavailable" || r.status === "SignIn") return s;
  let next = { ...s, loaded: true };
  // Guild replies: "view" is the confirmed guild (present on Ok and on rules refusals).
  if ("view" in b && b.view) next = { ...next, guild: b.view as GuildView, guildAtLocalMs: nowLocalMs, noGuild: false };
  if (b.status === "NoGuild") next = { ...next, guild: null, noGuild: true };
  if ("stores" in b && b.stores) next = { ...next, stores: b.stores as Stores };
  if ("research" in b && b.research) {
    next = {
      ...next,
      research: { progress: b.research as ResearchProgress, serverUnixMs: Number(b.serverUnixMs) || 0, receivedAtLocalMs: nowLocalMs },
    };
  }
  if ("raids" in b && Array.isArray(b.raids) && r.ok) next = { ...next, raids: b.raids as RaidEntry[] };
  if ("notifications" in b) next = { ...next, notices: mergeNotices(next.notices, b.notifications as DefenderNotice[]) };
  return next;
}

export function useServerHold(opts: { poll?: boolean } = {}) {
  const { poll = true } = opts;
  const [state, setState] = React.useState<ServerHoldState>(EMPTY);
  const alive = React.useRef(true);
  React.useEffect(() => {
    alive.current = true;
    return () => {
      alive.current = false;
    };
  }, []);

  const take = React.useCallback((results: ApiResult<WireBase>[], okText?: string, quietOk = false) => {
    if (!alive.current) return;
    const now = Date.now();
    setState((s) => {
      let next = s;
      for (const r of results) next = applyReply(next, r, now);
      // Show the first failure; otherwise the action's own message.
      const bad = results.find((r) => !r.ok);
      const banner = bad ? bannerFor(bad) : quietOk ? next.banner && next.banner.kind === "ok" ? next.banner : null : bannerFor(results[0], okText);
      return { ...next, banner, busy: false };
    });
  }, []);

  const refresh = React.useCallback(async () => {
    const results = await Promise.all([guildApi.fetch(), researchApi.fetch(), raidApi.fetch()]);
    // Research "Unavailable" with a bare reply means this server offers no research; it should not hide the guild.
    take(results as ApiResult<WireBase>[], undefined, true);
  }, [take]);

  const run = React.useCallback(
    async (call: () => Promise<ApiResult<WireBase>>, okText?: string, alsoResearch = false) => {
      setState((s) => ({ ...s, busy: true }));
      const r = await call();
      const extra = alsoResearch && r.ok ? [await researchApi.fetch()] : [];
      take([r, ...extra] as ApiResult<WireBase>[], okText);
    },
    [take],
  );

  React.useEffect(() => {
    void refresh();
    if (!poll) return;
    const id = setInterval(() => {
      if (typeof document === "undefined" || document.visibilityState === "visible") void refresh();
    }, POLL_MS);
    return () => clearInterval(id);
  }, [refresh, poll]);

  const actions = React.useMemo(
    () => ({
      refresh,
      found: (name: string, guild: string) => run(() => guildApi.found(name, guild)),
      // Donations pay from the server's store copy; refresh research too so its store line matches.
      donate: (store: StoreName, amount: number) => run(() => guildApi.donate(store, amount), undefined, true),
      build: (hall: string) => run(() => guildApi.build(hall)),
      tier: () => run(() => guildApi.tier()),
      startResearch: (tech: string) => run(() => researchApi.start(tech)),
      claimResearch: (tech: string) => run(() => researchApi.claim(tech)),
      claimRaid: (raid: string) => run(() => raidApi.claim(raid), "Loot claimed into your store copy.", true),
      dismissNotice: (n: DefenderNotice) =>
        setState((s) => ({ ...s, notices: s.notices.filter((x) => x !== n) })),
      dismissBanner: () => setState((s) => ({ ...s, banner: null })),
    }),
    [refresh, run],
  );

  return { state, actions };
}
