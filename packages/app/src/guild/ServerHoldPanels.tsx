// Guild and Research panels for the web client, backed by the same server endpoints the Godot prototype uses
// (server/guildhttp.mjs). Everything shown is the server's last confirmed reply; buttons ask the server and wait.
// Lives in its own Cloud tab, in normal page flow (never over the board). Chrome palette → Dusk / Night / Parchment.
// The hook stays mounted on every tab: it keeps the defender inbox and reports the local stores in the background.

import React from "react";
import { Fold } from "../hud/Fold";
import { STORES, formatRemaining, noticeKey, noticeLine, remainingMs, safeName, safeToken, type StoreName } from "../net/guildApi";
import { CLOUD_SESSION_EVENT, cloudUrl } from "../net/cloud";
import { useServerHold, type ServerHoldState } from "./useServerHold";
import type { LocalStores } from "./storeSync";
import researchTree from "../../../../godot/core/Game.Core/research.json";
import "./server-hold.css";

interface TechDef {
  id: string;
  name: string;
  needs: string[];
  cost: Partial<Record<StoreName, number>>;
  durationMs: number;
  summary: string;
}
/** Display data only (names, costs, durations); the server checks every rule. One file, shared with Godot. */
export const TECHS: TechDef[] = (researchTree as { techs: TechDef[] }).techs;
const techName = (id: string) => TECHS.find((t) => t.id === id)?.name ?? id;

/** Hall ids and names for labels (rules and costs live on the server: server/guildrules.mjs). */
export const HALL_LABELS: Record<string, string> = {
  war_hall: "War Hall",
  sanctum: "Sanctum",
  hospice: "Hospice",
  bastion: "Bastion",
  caravanserai: "Caravanserai",
  storehouse: "Storehouse",
};

const costText = (c: Partial<Record<StoreName, number>>) =>
  STORES.filter((s) => (c[s] ?? 0) > 0).map((s) => `${c[s]} ${s}`).join(" · ") || "free";

/** Ticks once a second while something is counting down. */
function useNow(active: boolean): number {
  const [now, setNow] = React.useState(() => Date.now());
  React.useEffect(() => {
    if (!active) return;
    const id = setInterval(() => setNow(Date.now()), 1000);
    return () => clearInterval(id);
  }, [active]);
  return now;
}

const BANNER_HEADING = {
  ok: "Confirmed",
  refused: "Action declined",
  signin: "Sign-in needed",
  unavailable: "Server unavailable",
};

function Banner({ state, onClose }: { state: ServerHoldState; onClose: () => void }) {
  const b = state.banner;
  if (!b) return null;
  const showingSaved = (b.kind === "signin" || b.kind === "unavailable")
    && (state.loaded || state.research !== null || state.stores !== null);
  return (
    <div className={`sc-srv-banner is-${b.kind}`} role={b.kind === "ok" ? "status" : "alert"}>
      <div className="sc-srv-message">
        <strong>{BANNER_HEADING[b.kind]}</strong>
        <span>{b.text}{showingSaved ? " Showing the last confirmed data." : ""}</span>
      </div>
      {b.kind !== "signin" && (
        <button type="button" className="sc-srv-x" onClick={onClose} aria-label="Dismiss server message">×</button>
      )}
    </div>
  );
}

function StoreLine({ stores }: { stores: ServerHoldState["stores"] }) {
  if (!stores) return <p className="sc-srv-muted">Waiting for the first confirmed balance.</p>;
  return (
    <div className="sc-srv-stores" aria-label="Confirmed server stores">
      {STORES.map((s) => (
        <span key={s} className="sc-srv-store">
          <b>{s}</b> {stores[s].toLocaleString()}
        </span>
      ))}
    </div>
  );
}

function StoreSyncSummary({ state }: { state: ServerHoldState }) {
  const text = state.banner?.kind === "signin" ? "Sync paused for sign-in."
    : state.storeSync === "awaiting" ? "Loot confirmed. Refresh to get the updated balance."
    : state.storeSync === "limited" ? "The server capped reported growth. Your strip will reconcile after a confirmed store action."
    : state.storeSync === "retry" ? "Store report delayed. The next automatic report will retry."
    : state.storeSync === "confirmed" ? "Store report confirmed."
    : "Changed balances report every five seconds while this page is visible.";
  return (
    <section className="sc-srv-balances" aria-label="Store sync">
      <h3>Server stores</h3>
      <StoreLine stores={state.stores} />
      <p role="status" className={state.storeSync === "limited" || state.storeSync === "awaiting" ? "sc-srv-sync-note" : "sc-srv-muted"}>{text}</p>
    </section>
  );
}

function Notices({ state, dismiss }: { state: ServerHoldState; dismiss: (n: ServerHoldState["notices"][number]) => void }) {
  if (state.notices.length === 0) return null;
  return (
    <section className="sc-srv-inbox" aria-label="Defender notices">
      <h3>Defender notices <span>· {state.notices.length}</span></h3>
      <ul className="sc-srv-notices">
        {state.notices.map((n) => (
          <li key={noticeKey(n)} className={n.outcome === "Victory" ? "is-lost" : "is-held"}>
            <div className="sc-srv-message">
              <strong>{n.title ?? (n.outcome === "Victory" ? "Your hold was raided" : "Raid repelled")}</strong>
              <span>{noticeLine(n)}</span>
              <time className="sc-srv-muted" dateTime={new Date(n.atUnixMs).toISOString()}>
                {new Date(n.atUnixMs).toLocaleString()}
              </time>
            </div>
            <button type="button" className="sc-srv-x" onClick={() => dismiss(n)} aria-label="Dismiss defender notice">×</button>
          </li>
        ))}
      </ul>
    </section>
  );
}

function GuildBody({ hold }: { hold: ReturnType<typeof useServerHold> }) {
  const { state, actions } = hold;
  const [store, setStore] = React.useState<StoreName>("Wood");
  const [amount, setAmount] = React.useState(25);
  const [guildName, setGuildName] = React.useState("");
  const view = state.guild;
  const now = useNow(Boolean(view && Object.values(view.guild.halls).some((h) => h.buildDoneUnixMs > 0)));

  if (!state.loaded) return <p className="sc-srv-muted">{state.busy ? "Loading guild…" : "No confirmed guild view yet."}</p>;

  if (state.noGuild || !view) {
    return (
      <div className="sc-srv-col">
        <p className="sc-srv-muted">No guild on this server yet. Found one (one guild per server for now).</p>
        <div className="sc-srv-row">
          <input
            className="sc-srv-input"
            value={guildName}
            maxLength={32}
            placeholder="Guild name"
            onChange={(e) => setGuildName(e.target.value)}
            aria-label="Guild name"
          />
          <button
            type="button"
            className="sc-srv-btn"
            disabled={state.busy || state.banner?.kind === "signin" || !guildName.trim()}
            onClick={() => actions.found(safeName() || "You", guildName.trim())}
          >
            Found guild
          </button>
        </div>
      </div>
    );
  }

  const g = view.guild;
  return (
    <div className="sc-srv-col">
      <div className="sc-srv-head">
        <b>{g.name}</b> · tier {g.tier} · {g.members.length} members
      </div>
      <div className="sc-srv-label">Treasury (confirmed)</div>
      <div className="sc-srv-stores">
        {STORES.map((s) => (
          <span key={s} className="sc-srv-store"><b>{s}</b> {(g.treasury[s] ?? 0).toLocaleString()}</span>
        ))}
      </div>
      <div className="sc-srv-row">
        <select className="sc-srv-input" value={store} onChange={(e) => setStore(e.target.value as StoreName)} aria-label="Store to donate">
          {STORES.map((s) => <option key={s} value={s}>{s}</option>)}
        </select>
        <input
          className="sc-srv-input sc-srv-num"
          type="number"
          min={1}
          max={10000}
          value={amount}
          onChange={(e) => setAmount(Math.max(1, Math.min(10000, Math.trunc(Number(e.target.value) || 1))))}
          aria-label="Amount to donate"
        />
        <button type="button" className="sc-srv-btn" disabled={state.busy || state.banner?.kind === "signin" || state.storeSync === "awaiting" || !state.stores} onClick={() => actions.donate(store, amount)}>
          {state.busy ? "Waiting…" : "Donate"}
        </button>
      </div>
      <div className="sc-srv-label">Halls</div>
      <div className="sc-srv-grid">
        {Object.entries(g.halls).map(([id, h]) => {
          const building = h.buildDoneUnixMs > 0;
          const left = building ? remainingMs(h.buildDoneUnixMs, view.serverUnixMs, state.guildAtLocalMs, now) : 0;
          return (
            <div key={id} className={`sc-srv-card${building ? " is-active" : ""}`}>
              <div className="sc-srv-card-head"><b>{HALL_LABELS[id] ?? id}</b><span>T{h.tier}</span></div>
              {building ? (
                <span className="sc-srv-muted">Building · {formatRemaining(left)}</span>
              ) : (
                <button type="button" className="sc-srv-btn sc-srv-small" disabled={state.busy || state.banner?.kind === "signin"} onClick={() => actions.build(id)}>
                  Raise to T{h.tier + 1}
                </button>
              )}
            </div>
          );
        })}
      </div>
      <div className="sc-srv-row">
        <button type="button" className="sc-srv-btn sc-srv-small" disabled={state.busy || state.banner?.kind === "signin"} onClick={() => actions.tier()}>
          Unlock guild tier {g.tier + 1}
        </button>
      </div>
      <details className="sc-srv-details">
        <summary>Members and recent log</summary>
        <ul className="sc-srv-list">
          {g.members.map((m) => {
            const p = view.presence.find((x) => x.id === m.id);
            return (
              <li key={m.id}>
                <b>{m.name}</b> · {m.rank} · donated {m.donated.toLocaleString()}
                {p?.action ? <span className="sc-srv-muted"> · {p.action}</span> : null}
              </li>
            );
          })}
        </ul>
        <ul className="sc-srv-list sc-srv-muted">
          {g.log.slice(-6).reverse().map((line, i) => <li key={i}>{line}</li>)}
        </ul>
      </details>
    </div>
  );
}

function ResearchBody({ hold }: { hold: ReturnType<typeof useServerHold> }) {
  const { state, actions } = hold;
  const r = state.research;
  const active = r?.progress.active ?? null;
  const now = useNow(Boolean(active));
  if (!r) return <p className="sc-srv-muted">{state.busy ? "Loading research…" : "No confirmed research view yet."}</p>;
  const done = new Set(r.progress.completed);
  const left = active ? remainingMs(active.finishesAtUnixMs, r.serverUnixMs, r.receivedAtLocalMs, now) : 0;
  const total = active ? Math.max(1, active.finishesAtUnixMs - active.startedAtUnixMs) : 1;
  const pct = active ? Math.max(0, Math.min(100, Math.round(100 * (1 - left / total)))) : 0;

  return (
    <div className="sc-srv-col">
      {active ? (
        <div className="sc-srv-active">
          <div className="sc-srv-card-head">
            <b>{techName(active.id)}</b>
            <span>{left > 0 ? `${formatRemaining(left)} left` : "ready to claim"}</span>
          </div>
          <div className="sc-srv-bar" role="progressbar" aria-label="Research progress" aria-valuemin={0} aria-valuemax={100} aria-valuenow={pct}>
            <div style={{ width: `${pct}%` }} />
          </div>
          {left <= 0 ? (
            <button type="button" className="sc-srv-btn" disabled={state.busy || state.banner?.kind === "signin"} onClick={() => actions.claimResearch(active.id)}>
              Claim {techName(active.id)}
            </button>
          ) : (
            <span className="sc-srv-muted">Timed on the server clock. The claim is confirmed by the server.</span>
          )}
        </div>
      ) : (
        <p className="sc-srv-muted">No research under way. Costs are paid from your stores on the server.</p>
      )}
      <div className="sc-srv-grid">
        {TECHS.map((t) => {
          const isDone = done.has(t.id);
          const isActive = active?.id === t.id;
          const missing = t.needs.filter((n) => !done.has(n));
          return (
            <div key={t.id} className={`sc-srv-card${isDone ? " is-done" : ""}${isActive ? " is-active" : ""}`}>
              <div className="sc-srv-card-head"><b>{t.name}</b><span>{formatRemaining(t.durationMs)}</span></div>
              <span>{t.summary}</span>
              <span className="sc-srv-muted">{costText(t.cost)}</span>
              {isDone ? (
                <span className="sc-srv-ok">Researched</span>
              ) : isActive ? (
                <span className="sc-srv-muted">Under way</span>
              ) : missing.length > 0 ? (
                <span className="sc-srv-muted">Needs {missing.map(techName).join(" and ")}</span>
              ) : (
                <button type="button" className="sc-srv-btn sc-srv-small" disabled={state.busy || state.banner?.kind === "signin" || state.storeSync === "awaiting" || Boolean(active) || !state.stores} onClick={() => actions.startResearch(t.id)}>
                  Start
                </button>
              )}
            </div>
          );
        })}
      </div>
    </div>
  );
}

const readCloudScope = () => JSON.stringify([cloudUrl(), safeToken()]);

function subscribeCloudScope(onChange: () => void) {
  window.addEventListener(CLOUD_SESSION_EVENT, onChange);
  window.addEventListener("storage", onChange);
  return () => {
    window.removeEventListener(CLOUD_SESSION_EVENT, onChange);
    window.removeEventListener("storage", onChange);
  };
}

/** The inbox and confirmed views survive tab changes. Changing the server or token starts a fresh view. */
export interface ServerHoldPanelsProps {
  /** True while the Cloud tab is open: the panels render and poll. */
  active: boolean;
  /** Bridge to the local stores strip. Without it the panels never report or change local stores. */
  local?: LocalStores;
  /** Unread defender notices, for the Cloud tab badge. */
  onNoticeCount?: (count: number) => void;
}

export function ServerHoldPanels({ active, local, onNoticeCount }: ServerHoldPanelsProps) {
  const scope = React.useSyncExternalStore(subscribeCloudScope, readCloudScope, readCloudScope);
  const [baseUrl, token] = JSON.parse(scope) as [string, string];
  return <ServerHoldContent key={scope} active={active} baseUrl={baseUrl} token={token} local={local} onNoticeCount={onNoticeCount} />;
}

function ServerHoldContent({ active, baseUrl, token, local, onNoticeCount }: ServerHoldPanelsProps & { baseUrl: string; token: string }) {
  const hold = useServerHold(baseUrl, token, active, local);
  const { state, actions } = hold;
  const noticeCount = state.notices.length;
  React.useEffect(() => { onNoticeCount?.(noticeCount); }, [noticeCount, onNoticeCount]);
  if (!active) return null;
  const signedIn = Boolean(token);
  const research = state.research?.progress.active;
  const guildSummary = state.guild ? `${state.guild.guild.name} · T${state.guild.guild.tier}` : state.noGuild ? "no guild yet" : "";
  const researchSummary = research ? techName(research.id) : state.research ? `${state.research.progress.completed.length}/${TECHS.length} done` : "";

  return (
    <section className="sc-srv" aria-label="Cloud guild and research">
      <h2 className="sc-srv-title">Cloud</h2>
      {!signedIn ? (
        <p className="sc-srv-muted">Using this browser’s profile. Sign in from Show tools → Cloud to see your account’s server stores and research.</p>
      ) : null}
      <Banner state={state} onClose={actions.dismissBanner} />
      <StoreSyncSummary state={state} />
      <Notices state={state} dismiss={actions.dismissNotice} />
      <Fold id="server-guild" title="Guild (server)" summary={guildSummary}>
        <GuildBody hold={hold} />
        <RaidClaims hold={hold} />
      </Fold>
      <Fold id="server-research" title="Research (server)" summary={researchSummary}>
        <ResearchBody hold={hold} />
      </Fold>
      <div className="sc-srv-row">
        <button type="button" className="sc-srv-btn sc-srv-small" disabled={state.busy} onClick={() => void actions.refresh()}>
          {state.busy ? "Waiting for server…" : "Refresh from server"}
        </button>
      </div>
    </section>
  );
}

function RaidClaims({ hold }: { hold: ReturnType<typeof useServerHold> }) {
  const { state, actions } = hold;
  const claimable = state.raids.filter(
    (r) => r.status === "Resolved" && r.result?.outcome === "Victory" && !r.claimed &&
      STORES.some((s) => (r.result?.loot?.[s] ?? 0) > 0),
  );
  if (claimable.length === 0) return null;
  return (
    <div className="sc-srv-col">
      <div className="sc-srv-label">Raid loot to claim</div>
      {claimable.map((r) => (
        <div key={r.id} className="sc-srv-row">
          <span>{r.targetName}: {costText(r.result?.loot ?? {})}</span>
          <button type="button" className="sc-srv-btn sc-srv-small" disabled={state.busy || state.banner?.kind === "signin" || state.storeSync === "awaiting"} onClick={() => actions.claimRaid(r.id)}>
            Claim
          </button>
        </div>
      ))}
    </div>
  );
}
