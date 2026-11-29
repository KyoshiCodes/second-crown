import React from "react";
import {
  tryFoundGuild,
  tryGiftGold,
  giftOffer,
  tryJoinFaction,
  tryLeaveFaction,
  tryKingdomTrade,
  activeClash,
  tryJoinClash,
  tryScout,
  incomingOnHome,
  watchtowerWarning,
  peaceTicksRemaining,
  opinionOfPlayerFromRealm,
  getCultureNews,
  type GameState,
  type WorldEvent,
} from "@second-crown/sim";
import { realmTokenPalette } from "@second-crown/render";
import { WorldPanel } from "../WorldPanel";
import { MarketPanel } from "../MarketPanel";
import { AuctionPanel } from "../AuctionPanel";
import { RealmCrestPip } from "../hud/RealmCrestPip";
import { realmStance, type RealmStance } from "../hud/RealmCard";
import type { ActFn } from "../game/useGameEngine";
import { getGiftThanks } from "../content/flavor";
import { flashAction } from "../hud/ActionFlash";
import { giftRefusal } from "../hud/GiftLine";
import { Fold } from "../hud/Fold";
import { CultureWhispersCard } from "../hud/CultureWhispersCard";
import { NextWhisperHintLine } from "../hud/NextWhisperHintLine";
import { LastWhisperSummaryLine } from "../hud/LastWhisperSummaryLine";
import { RealmRelationshipCard } from "../hud/RealmRelationshipCard";

type LogFilter = "all" | "claim" | "trade" | "war" | "levy";

function getEventBadge(id: string): { icon: string; label: string; bg: string; border: string; color: string } {
  switch (id) {
    case "claim":
      return { icon: "🚩", label: "Claim", bg: "#2a1c08", border: "#b45309", color: "#fbbf24" };
    case "trade":
      return { icon: "⚖️", label: "Trade", bg: "#06281e", border: "#059669", color: "#34d399" };
    case "declare":
      return { icon: "⚔️", label: "War", bg: "#380d0d", border: "#dc2626", color: "#f87171" };
    case "battle":
      return { icon: "💥", label: "Battle", bg: "#301308", border: "#ea580c", color: "#fb923c" };
    case "raid":
      return { icon: "🐎", label: "Raid", bg: "#280f38", border: "#9333ea", color: "#c084fc" };
    case "levy":
      return { icon: "🛡️", label: "Muster", bg: "#101e38", border: "#3b82f6", color: "#93c5fd" };
    case "loot":
      return { icon: "💰", label: "Spoils", bg: "#2b2207", border: "#eab308", color: "#fde047" };
    case "faction_sour":
    case "faction_cold":
      return { icon: "❄️", label: "Faction", bg: "#0c2838", border: "#0284c7", color: "#38bdf8" };
    default:
      return { icon: "📜", label: "Dispatch", bg: "#1e1812", border: "#78531e", color: "#fef08a" };
  }
}

export function WorldTab(props: {
  state: GameState | undefined;
  act: ActFn;
  worldLog: WorldEvent[];
}) {
  const { state, act, worldLog } = props;
  const [filter, setFilter] = React.useState<LogFilter>("all");
  const worldEntries = [...worldLog].reverse();
  const clash = state ? activeClash(state) : null;
  const nameOf = (id: string) => state?.realms.find((r) => r.id === id)?.name ?? id;
  const holds = state?.board.provinces.filter((p) => p.node === "hold") ?? [];
  const incoming = state ? incomingOnHome(state) : [];
  const seen = state ? watchtowerWarning(state) : undefined;

  const filteredEntries = worldEntries.filter((e) => {
    if (filter === "all") return true;
    if (filter === "claim") return e.id === "claim";
    if (filter === "trade") return e.id === "trade";
    if (filter === "war") return e.id === "declare" || e.id === "battle" || e.id === "raid";
    if (filter === "levy") return e.id === "levy" || e.id === "loot";
    return true;
  });

  const claimCount = worldEntries.filter((e) => e.id === "claim").length;
  const tradeCount = worldEntries.filter((e) => e.id === "trade").length;
  const warCount = worldEntries.filter((e) => e.id === "declare" || e.id === "battle" || e.id === "raid").length;
  const levyCount = worldEntries.filter((e) => e.id === "levy" || e.id === "loot").length;
  const cultureNews = state ? getCultureNews(state) : [];
  const whisperCount = cultureNews.filter((n) => n.kind === "whisper").length;
  const caravanCount = cultureNews.filter((n) => n.kind === "caravan").length;
  const newsSummary =
    cultureNews.length === 0
      ? "quiet"
      : [
          whisperCount > 0 ? `${whisperCount} ${whisperCount === 1 ? "whisper" : "whispers"}` : "",
          caravanCount > 0 ? `${caravanCount} ${caravanCount === 1 ? "caravan" : "caravans"}` : "",
        ]
          .filter(Boolean)
          .join(" · ");

  return (
    <>
      {incoming.length > 0 ? (
        <div className="sc-realm-card" style={{ marginBottom: 12, border: "1px solid #dc2626", display: "flex", alignItems: "center", gap: 10 }}>
          {seen ? <RealmCrestPip realmId={seen.realmId} size={28} stance="war" /> : null}
          <div style={{ flex: 1 }}>
            <strong style={{ color: "#f87171" }}>{seen ? "Watchtower Warning" : "Dust on the road"}</strong>
            <p style={{ fontSize: 13, margin: "4px 0 0" }}>
              {seen
                ? `${nameOf(seen.realmId)} is ${Math.max(0, Math.ceil((seen.arrivesTick - (state?.meta.tick ?? 0)) / 10))}s from the gates.`
                : "A host is moving. Build a Watchtower to name them."}
            </p>
          </div>
        </div>
      ) : null}

      <Fold
        id="world-chronicle"
        noisy
        title="Crown Chronicle & World Dispatches"
        summary={`${worldEntries.length} ${worldEntries.length === 1 ? "dispatch" : "dispatches"}`}
      >
      <div
        className="sc-realm-card"
        style={{
          marginBottom: 0,
          background: "#14100c",
          border: "1px solid #78531e",
          borderRadius: 8,
          padding: "12px 14px",
        }}
      >
        <div style={{ display: "flex", alignItems: "center", justifyContent: "space-between", flexWrap: "wrap", gap: 8, marginBottom: 8 }}>
          <div>
            <h3 style={{ margin: 0, fontSize: 16, color: "#fef08a", display: "flex", alignItems: "center", gap: 6 }}>
              <span>📜</span> Crown Chronicle & World Dispatches
            </h3>
            <p style={{ margin: "2px 0 0", fontSize: 12, opacity: 0.75 }}>
              Live record of claims, trade caravans, and wars between realms across the board.
            </p>
          </div>
          <div style={{ display: "flex", gap: 4, flexWrap: "wrap" }}>
            <button
              type="button"
              onClick={() => setFilter("all")}
              style={{
                fontSize: 11,
                padding: "2px 8px",
                background: filter === "all" ? "#3b2a1a" : "#1a1410",
                color: filter === "all" ? "#fef08a" : "#d4a72c",
                border: filter === "all" ? "1px solid #d4a72c" : "1px solid #5a4520",
                borderRadius: 4,
                cursor: "pointer",
              }}
            >
              All ({worldEntries.length})
            </button>
            <button
              type="button"
              onClick={() => setFilter("claim")}
              style={{
                fontSize: 11,
                padding: "2px 8px",
                background: filter === "claim" ? "#2a1c08" : "#1a1410",
                color: filter === "claim" ? "#fbbf24" : "#b45309",
                border: filter === "claim" ? "1px solid #fbbf24" : "1px solid #5a4520",
                borderRadius: 4,
                cursor: "pointer",
              }}
            >
              Claims 🚩 ({claimCount})
            </button>
            <button
              type="button"
              onClick={() => setFilter("trade")}
              style={{
                fontSize: 11,
                padding: "2px 8px",
                background: filter === "trade" ? "#06281e" : "#1a1410",
                color: filter === "trade" ? "#34d399" : "#059669",
                border: filter === "trade" ? "1px solid #34d399" : "1px solid #5a4520",
                borderRadius: 4,
                cursor: "pointer",
              }}
            >
              Trades ⚖️ ({tradeCount})
            </button>
            <button
              type="button"
              onClick={() => setFilter("war")}
              style={{
                fontSize: 11,
                padding: "2px 8px",
                background: filter === "war" ? "#380d0d" : "#1a1410",
                color: filter === "war" ? "#f87171" : "#dc2626",
                border: filter === "war" ? "1px solid #f87171" : "1px solid #5a4520",
                borderRadius: 4,
                cursor: "pointer",
              }}
            >
              Wars ⚔️ ({warCount})
            </button>
            <button
              type="button"
              onClick={() => setFilter("levy")}
              style={{
                fontSize: 11,
                padding: "2px 8px",
                background: filter === "levy" ? "#101e38" : "#1a1410",
                color: filter === "levy" ? "#93c5fd" : "#3b82f6",
                border: filter === "levy" ? "1px solid #93c5fd" : "1px solid #5a4520",
                borderRadius: 4,
                cursor: "pointer",
              }}
            >
              Musters 🛡️ ({levyCount})
            </button>
          </div>
        </div>

        <div
          style={{
            maxHeight: 260,
            overflowY: "auto",
            display: "flex",
            flexDirection: "column",
            gap: 6,
            paddingRight: 4,
          }}
        >
          {filteredEntries.length === 0 ? (
            <div style={{ fontSize: 13, opacity: 0.6, fontStyle: "italic", padding: "12px 0", textAlign: "center" }}>
              {worldEntries.length === 0 ? "The world is quiet — for now." : "No dispatches match this category."}
            </div>
          ) : (
            filteredEntries.map((e, i) => {
              const badge = getEventBadge(e.id);
              const isLatest = i === 0 && filter === "all";
              return (
                <div
                  key={`${e.tick}-${e.id}-${i}`}
                  style={{
                    display: "flex",
                    alignItems: "center",
                    gap: 8,
                    padding: "5px 8px",
                    background: isLatest ? "rgba(42, 26, 16, 0.7)" : "rgba(22, 18, 14, 0.5)",
                    border: isLatest ? "1px solid #b45309" : "1px solid rgba(120, 83, 30, 0.3)",
                    borderRadius: 5,
                    fontSize: 12.5,
                  }}
                >
                  <span
                    style={{
                      display: "inline-flex",
                      alignItems: "center",
                      gap: 4,
                      fontSize: 10.5,
                      fontWeight: 700,
                      padding: "1px 6px",
                      borderRadius: 3,
                      background: badge.bg,
                      border: `1px solid ${badge.border}`,
                      color: badge.color,
                      flexShrink: 0,
                    }}
                  >
                    <span>{badge.icon}</span>
                    <span>{badge.label}</span>
                  </span>
                  <span style={{ fontSize: 11, opacity: 0.5, flexShrink: 0, fontFamily: "monospace" }}>
                    T{e.tick}
                  </span>
                  <span style={{ color: isLatest ? "#fef08a" : "#e8dcc8", flex: 1 }}>
                    {e.text}
                  </span>
                </div>
              );
            })
          )}
        </div>
      </div>
      </Fold>

      <Fold id="world-culture-whispers" title="Realm Whispers & Caravans" summary={newsSummary}>
        <NextWhisperHintLine state={state} />
        <LastWhisperSummaryLine state={state} />
        <CultureWhispersCard state={state} act={act} />
      </Fold>

      <RealmRelationshipCard state={state} />

      {clash ? (
        <div className="sc-realm-card" style={{ marginBottom: 12, border: "1px solid #b45309" }}>
          <div style={{ display: "flex", alignItems: "center", gap: 8, marginBottom: 6, flexWrap: "wrap" }}>
            <span style={{ display: "inline-flex", alignItems: "center", gap: 6 }}>
              <RealmCrestPip realmId={clash.a} size={28} stance="war" />
              <strong style={{ color: "#fbbf24" }}>{nameOf(clash.a)}</strong>
            </span>
            <span style={{ fontSize: 13, color: "#f87171", fontWeight: 700 }}>⚔️ vs ⚔️</span>
            <span style={{ display: "inline-flex", alignItems: "center", gap: 6 }}>
              <RealmCrestPip realmId={clash.b} size={28} stance="war" />
              <strong style={{ color: "#fbbf24" }}>{nameOf(clash.b)}</strong>
            </span>
          </div>
          <p style={{ fontSize: 13, margin: "4px 0 8px" }}>
            War rages on the board — {Math.ceil((clash.until - (state?.meta.tick ?? 0)) / 10)}s until decisive clash.
          </p>
          <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
            <button
              type="button"
              disabled={Boolean(state?.flags.world_side)}
              style={{ display: "inline-flex", alignItems: "center", gap: 6 }}
              onClick={() => act((st) => (tryJoinClash(st, clash.a) ? `Levy sent to ${nameOf(clash.a)}.` : "Need 20 gold or already pledged."))}
            >
              <RealmCrestPip realmId={clash.a} size={28} stance="war" />
              <span>Send levy to {nameOf(clash.a)} (20 gold)</span>
            </button>
            <button
              type="button"
              disabled={Boolean(state?.flags.world_side)}
              style={{ display: "inline-flex", alignItems: "center", gap: 6 }}
              onClick={() => act((st) => (tryJoinClash(st, clash.b) ? `Levy sent to ${nameOf(clash.b)}.` : "Need 20 gold or already pledged."))}>
              <RealmCrestPip realmId={clash.b} size={28} stance="war" />
              <span>Send levy to {nameOf(clash.b)} (20 gold)</span>
            </button>
          </div>
        </div>
      ) : (
        <div style={{ marginBottom: 12, fontSize: 12.5, opacity: 0.7 }}>
          No foreign war right now. Crowns clash about every 30 seconds of open play.
        </div>
      )}

      <Fold id="world-holds" noisy title="Holds on the Board" summary={`${holds.length} holds`}>
      <div className="sc-realm-card" style={{ marginBottom: 8 }}>
        <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fill, minmax(200px, 1fr))", gap: 8 }}>
          {holds.map((p) => {
            const occupantId = p.occupantRealmId;
            const isPlayer = occupantId === "player" || p.id === state?.board.homeProvinceId;
            const targetRealmId = isPlayer ? "player" : occupantId;
            const pal = targetRealmId ? realmTokenPalette(targetRealmId) : null;
            const borderCol = isPlayer ? "#ca8a04" : pal ? pal.accentColor : "#3a3228";
            const bgCol = isPlayer ? "rgba(35, 28, 15, 0.8)" : pal ? "rgba(22, 18, 14, 0.8)" : "rgba(18, 14, 10, 0.5)";
            const atWar = targetRealmId && targetRealmId !== "player" && state
              ? Boolean(state.wars.find((w) => w.status === "active" && ((w.attackerRealmId === targetRealmId && w.defenderRealmId === "player") || (w.attackerRealmId === "player" && w.defenderRealmId === targetRealmId))))
              : false;
            const left = targetRealmId && targetRealmId !== "player" && state ? peaceTicksRemaining(state, "player", targetRealmId) : 0;
            const isRival = targetRealmId === "rival";
            const op = targetRealmId && targetRealmId !== "player" && state
              ? (isRival ? (state.opinions.find((o) => o.from === "char_rival" && o.to === "char_player")?.value ?? 0) : opinionOfPlayerFromRealm(state, targetRealmId))
              : 0;
            const stance: RealmStance | undefined = targetRealmId && targetRealmId !== "player" ? realmStance(atWar, left, op) : undefined;
            return (
              <div
                key={p.id}
                style={{
                  display: "flex",
                  alignItems: "center",
                  gap: 8,
                  padding: "6px 10px",
                  background: bgCol,
                  border: `1px solid ${borderCol}`,
                  borderRadius: 6,
                  fontSize: 12,
                }}
              >
                {targetRealmId ? (
                  <RealmCrestPip realmId={targetRealmId} stance={stance} size={28} />
                ) : (
                  <span
                    style={{
                      display: "inline-flex",
                      alignItems: "center",
                      justifyContent: "center",
                      width: 28,
                      height: 28,
                      borderRadius: 4,
                      background: "rgba(100, 116, 139, 0.2)",
                      border: "1px dashed #64748b",
                      fontSize: 12,
                      flexShrink: 0,
                      pointerEvents: "none",
                    }}
                  >
                    🏰
                  </span>
                )}
                <div style={{ overflow: "hidden" }}>
                  <div style={{ fontWeight: 600, color: isPlayer ? "#fef08a" : "#e8dcc8", whiteSpace: "nowrap", overflow: "hidden", textOverflow: "ellipsis" }}>
                    {isPlayer ? "Your Hold" : occupantId ? nameOf(occupantId) : "Empty Keep"}
                  </div>
                  <div style={{ fontSize: 11, opacity: 0.6 }}>
                    ({p.x}, {p.y}) · {p.terrain}
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      </div>
      </Fold>

      <Fold id="world-market" noisy title="Market & auction">
        <MarketPanel state={state} act={act} />
        <AuctionPanel state={state} />
      </Fold>

      <WorldPanel
        state={state}
        onFoundGuild={() => act((st) => (tryFoundGuild(st) ? "Guild founded." : "You already lead a guild."))}
        onJoin={(id) => act((st) => (tryJoinFaction(st, id) ? "Joined the faction." : "Cannot join."))}
        onLeave={(id) => act((st) => (tryLeaveFaction(st, id) ? "Left the faction." : "Not a member."))}
        onGift={(id) => act((st) => {
          const offer = giftOffer(st, id);
          return tryGiftGold(st, offer.cost, id) ? getGiftThanks(id) : giftRefusal(offer);
        })}
        onTrade={(realmId, offerId) => act((st) => {
          if (!tryKingdomTrade(st, realmId, offerId)) return "Cannot make that trade.";
          flashAction("trade");
          return "Trade complete.";
        })}
        onScout={(id) => act((st) => (tryScout(st, id) ? `Scouts ride to ${nameOf(id)}.` : "Need 10 gold."))}
      />
    </>
  );
}
