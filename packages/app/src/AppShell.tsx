import React from "react";
import { formatLetterSuffix, settlementName, currentSeason, playerCultureId, activeWarFor, lightingSnapshot, weatherParticleSnapshot } from "@second-crown/sim";
import { useGameEngine, type Tab } from "./game/useGameEngine";
import { CultureContext } from "./UnitIcon";
import { ResourceHud } from "./hud/ResourceHud";
import { SlotPips } from "./hud/SlotPip";
import { SpeedControls } from "./HudControls";
import { TutorialBanner } from "./TutorialBanner";
import { SystemUpgradeNotice } from "./hud/SystemUpgradeNotice";
import { ProvinceInspect } from "./ProvinceInspect";
import { BoardLiving } from "./BoardLiving";
import { BoardInfoFold, BoardMarchTag } from "./hud/BoardInfo";
import { KeepInterior } from "./KeepInterior";
import { detectCurrentHoliday, getHolidayMeta, type HolidayId } from "./seasons/holidays";
import { resolveActiveThemePack } from "./themes/packs";
import { audioManager } from "./themes/audioManager";
import { WeatherOverlay } from "./seasons/WeatherOverlay";
import { ThemeStage } from "./seasons/ThemeStage";
import { type SeasonName } from "./music";
import { sfx } from "./sfx";
import { ActionFlash } from "./hud/ActionFlash";
import { MusicReactiveLayer } from "./hud/MusicReactiveLayer";
import { BoardFocusFrame } from "./hud/BoardFocus";
import { BandToggle, HoldFocusTag } from "./hud/HoldDensity";
import { SharedRealmSeal } from "./hud/SharedRealmSeal";
import { NewsUnreadBadge } from "./news/NewsUnreadBadge";
import { GlobalChatPanel } from "./chat/GlobalChatPanel";
import { AdminPanel } from "./admin/AdminPanel";
import { AwaySummaryBanner } from "./hud/AwaySummary";
import { HybridBoardToggle } from "./hud/HybridBoardToggle";
import { resolveHybridBoard } from "./hud/hybridBoardModel";
import { applyServerMatch, toWireStores, type LocalStores } from "./guild/storeSync";

// Tab panels load in their own chunks so the board paints first.
const HybridBoardView = React.lazy(() => import("./hud/HybridBoardView").then((m) => ({ default: m.HybridBoardView })));
const KingdomTab = React.lazy(() => import("./tabs/KingdomTab").then((m) => ({ default: m.KingdomTab })));
const ServerHoldPanels = React.lazy(() => import("./guild/ServerHoldPanels").then((m) => ({ default: m.ServerHoldPanels })));
const ArmyTab = React.lazy(() => import("./tabs/ArmyTab").then((m) => ({ default: m.ArmyTab })));
const WarTab = React.lazy(() => import("./tabs/WarTab").then((m) => ({ default: m.WarTab })));
const WorldTab = React.lazy(() => import("./tabs/WorldTab").then((m) => ({ default: m.WorldTab })));
const CrownTab = React.lazy(() => import("./tabs/CrownTab").then((m) => ({ default: m.CrownTab })));
const OverworldAtlas = React.lazy(() => import("./OverworldAtlas").then((m) => ({ default: m.OverworldAtlas })));

const TabLoading = () => <div className="sc-tab-loading" style={{ padding: 12, opacity: 0.7, fontSize: 13 }}>Loading…</div>;

const TAB_LABEL: Record<Tab, string> = {
  kingdom: "Kingdom",
  army: "Army",
  war: "War",
  world: "World",
  crown: "Crown",
  cloud: "Cloud",
};
const TAB_ICON: Record<Tab, string> = {
  kingdom: "🏰",
  army: "⚔",
  war: "🔥",
  world: "🧭",
  crown: "👑",
  cloud: "☁",
};

export function AppShell() {
  const engine = useGameEngine();
  const {
    tab, setTab,
    tick, resources, income,
    status, awaySummary, dismissAway,
    power, prestige,
    ascendReady, ascendNeed,
    selectedBuild, setSelectedBuild,
    selectedProvinceId, setSelectedProvinceId,
    lastInspectedProvinceId,
    trainQty, setTrainQty,
    lastEvent, lastEventTick, eventLog, worldLog,
    speed, setSpeed, paused, setPaused,
    rivalOp, playerOp, title,
    battleSnap, setBattleSnap,
    canvasRef,
    setMapTheme,
    zoomIn,
    zoomOut,
    resetView,
    cameraBand,
    toggleCameraBand,
    state,
    act, readState,
    tapHoldTile,
    saveNow, exportSave, importSaveFile, newGame,
  } = engine;

  const activeWar = (state ? activeWarFor(state) : undefined);
  const hold = state ? settlementName(state) : "Your Hold";
  const season = (state ? currentSeason(state) : "Spring") as SeasonName;
  const [holidayId, setHolidayId] = React.useState<HolidayId>(() => detectCurrentHoliday());
  const holiday = holidayId !== "none" ? getHolidayMeta(holidayId) : null;
  const activePack = resolveActiveThemePack(season, holidayId);
  const prevSeasonRef = React.useRef(season);
  const [keepOpen, setKeepOpen] = React.useState(false);
  const closeKeep = React.useCallback(() => setKeepOpen(false), []);
  const [hybrid3d, setHybrid3d] = React.useState(false);
  const hybridSnap = cameraBand === "board" ? resolveHybridBoard(state) : null;
  const hybridActive = Boolean(hybridSnap && hybrid3d);
  const [cloudNotices, setCloudNotices] = React.useState(0);

  // Bridge between the Cloud tab and the local stores strip. Reads the live state; writes only through act,
  // and only after the server confirmed a spend (see guild/storeSync.ts).
  const localStores = React.useMemo<LocalStores>(() => ({
    read: () => {
      const hold = readState();
      return hold ? { hold, stores: toWireStores(hold.resources)! } : null;
    },
    match: (server, report) => {
      if (readState() !== report.hold) return false;
      act((st) => applyServerMatch(st, server, report.stores));
      return true;
    },
  }), [act, readState]);

  React.useEffect(() => {
    document.title = hold + " - Second Crown";
  }, [hold]);

  React.useEffect(() => {
    const onHolidayChange = () => {
      setHolidayId(detectCurrentHoliday());
    };
    window.addEventListener("sc-holiday-change", onHolidayChange);
    return () => window.removeEventListener("sc-holiday-change", onHolidayChange);
  }, []);

  React.useEffect(() => {
    setMapTheme(activePack.id, holidayId);
  }, [activePack.id, holidayId, setMapTheme]);

  React.useEffect(() => {
    if (prevSeasonRef.current !== season) {
      sfx.seasonShift(season);
      prevSeasonRef.current = season;
    }
    audioManager.sync(activePack, season, !!activeWar);
  }, [activePack, season, activeWar]);

  return (
    <div
      className={`sc-shell sc-band-${cameraBand} theme-${tab} season-${season.toLowerCase()} pack-${activePack.id} ${holiday ? holiday.themeClass : ""}`}
      style={{ background: activePack.backgroundCss }}
    >
      <ThemeStage season={season} holiday={holidayId} />
      <MusicReactiveLayer />
      <ActionFlash />
      <WeatherOverlay season={season} holiday={holidayId} />
      <div className="sc-panel">
        {/* Above the board: upgrade notice, one header row, the stores strip, the primer (foldable), status, tabs. */}
        <SystemUpgradeNotice />
        <div className="sc-head-row">
          <h1 className="sc-title">Second Crown</h1>
          <SpeedControls paused={paused} speed={speed} onPauseToggle={() => setPaused((p) => !p)} onSpeed={(n) => { setPaused(false); setSpeed(n); }} />
        </div>
        <div style={{ fontSize: 13, opacity: 0.85 }} className="sc-subtitle">
          {hold} · {title} · {activePack.propEmoji} {activePack.name} · Tick {formatLetterSuffix(tick)}
          {prestige > 0 ? ` · Prestige ${prestige}` : ""} · Power {power.player} vs {power.rival}
        </div>

        <AwaySummaryBanner summary={awaySummary} onDismiss={dismissAway} />
        <ResourceHud resources={resources} income={income} state={state} />
        <TutorialBanner state={state} act={act} />
        {status ? <div className="sc-status-banner" style={{ marginBottom: 8 }}>{status}</div> : null}
        <CultureContext.Provider value={state ? playerCultureId(state) : "western"}>
        {keepOpen && tab === "kingdom" ? (
          <KeepInterior
            state={state}
            selectedBuild={selectedBuild}
            setSelectedBuild={setSelectedBuild}
            onTap={tapHoldTile}
            onClose={closeKeep}
          />
        ) : null}
        <div className="sc-tabs-bar" style={{ display: "flex", gap: 8, marginBottom: 14, flexWrap: "wrap" }}>
          {(["kingdom", "army", "war", "world", "crown", "cloud"] as Tab[]).map((id) => {
            const isActive = tab === id;
            return (
              <button
                key={id}
                type="button"
                className={`sc-tab tab-${id} ${isActive ? "active" : ""}`}
                aria-current={isActive ? "page" : undefined}
                onClick={() => setTab(id)}
              >
                <span className="sc-tab-icon">{TAB_ICON[id]}</span>
                <span>{TAB_LABEL[id]}</span>
                {id === "war" && <SlotPips state={state} compact />}
                {id === "crown" && <NewsUnreadBadge />}
                {id === "cloud" && cloudNotices > 0 ? (
                  <span className="sc-cloud-badge" aria-label={`${cloudNotices} unread defender notice${cloudNotices === 1 ? "" : "s"}`}>{cloudNotices}</span>
                ) : null}
                {isActive && (
                  <span className="sc-tab-lantern" title="Active lantern tick" aria-hidden="true">
                    <svg
                      width="13"
                      height="15"
                      viewBox="0 0 14 16"
                      fill="none"
                      style={{ verticalAlign: "middle", overflow: "visible" }}
                    >
                      {/* Lantern top cap & ring */}
                      <path d="M7 1v2M4.5 3h5l1 2.5h-7L4.5 3z" stroke="#d4a359" strokeWidth="1.2" strokeLinecap="round" />
                      {/* Glass cage & corner ribs */}
                      <rect x="3.5" y="5.5" width="7" height="6.5" rx="1" stroke="#d4a359" strokeWidth="1" fill="rgba(245, 158, 11, 0.2)" />
                      <line x1="7" y1="5.5" x2="7" y2="12" stroke="#d4a359" strokeWidth="0.8" />
                      {/* Dancing lantern flame */}
                      <circle cx="7" cy="8.8" r="2.2" fill="#fef08a" />
                      <circle cx="7" cy="8.8" r="1.1" fill="#ffffff" />
                      {/* Brass pedestal base */}
                      <path d="M5 12h4l1 2.5H4L5 12z" fill="#b45309" stroke="#d4a359" strokeWidth="0.8" />
                    </svg>
                  </span>
                )}
                {id === "war" && activeWar ? <span className="sc-war-badge"> *</span> : null}
              </button>
            );
          })}
        </div>
        <div
          className="sc-map-canvas-container"
          style={{
            display: tab === "kingdom" || tab === "world" ? "flex" : "none",
            position: "relative",
            flexDirection: "column",
            alignItems: "center",
          }}
        >
          <div className="sc-board-frame" style={{ position: "relative", width: "100%" }}>
            <canvas
              ref={canvasRef}
              className="sc-map-canvas"
              style={{ borderColor: activePack.chrome.borderColor }}
            />
            <BoardLiving
              state={state}
              selectedId={selectedProvinceId}
              lastInspectedId={lastInspectedProvinceId}
              visible={cameraBand === "board"}
              floatingNotes={false}
            />
            {hybridActive && hybridSnap ? (
              <React.Suspense fallback={null}>
                <HybridBoardView
                  snapshot={hybridSnap}
                  buildings={state?.buildings ?? null}
                  lighting={state ? lightingSnapshot(state) : null}
                  weather={state ? weatherParticleSnapshot(state) : null}
                  cultureId={state ? playerCultureId(state) : null}
                  selectedId={selectedProvinceId}
                  onSelectProvince={setSelectedProvinceId}
                />
              </React.Suspense>
            ) : null}
            <BoardMarchTag state={state} visible={cameraBand === "board"} />
            <BoardFocusFrame visible={cameraBand === "board"} />
            <HoldFocusTag visible={cameraBand === "hold"} />
            <div
              className="sc-map-controls"
              style={{
                position: "absolute",
                bottom: 22,
                right: 22,
                display: "flex",
                gap: 5,
                background: "rgba(18, 12, 8, 0.88)",
                border: "1px solid #78531e",
                borderRadius: 6,
                padding: "3px 6px",
                boxShadow: "0 2px 8px rgba(0,0,0,0.6)",
                zIndex: 5,
              }}
            >
              <button type="button" onClick={zoomIn} title="Zoom In" style={{ padding: "1px 8px", fontSize: 14, fontWeight: 700, background: "#2a1a10", color: "#fef08a", border: "1px solid #c8963e", borderRadius: 4, cursor: "pointer" }}>+</button>
              <button type="button" onClick={zoomOut} title="Zoom Out" style={{ padding: "1px 8px", fontSize: 14, fontWeight: 700, background: "#2a1a10", color: "#fef08a", border: "1px solid #c8963e", borderRadius: 4, cursor: "pointer" }}>−</button>
              <button type="button" onClick={resetView} title="Reset View" style={{ padding: "1px 6px", fontSize: 12, background: "#2a1a10", color: "#fef08a", border: "1px solid #c8963e", borderRadius: 4, cursor: "pointer" }}>⟲</button>
              <BandToggle band={cameraBand} onToggle={toggleCameraBand} />
              <HybridBoardToggle
                available={Boolean(hybridSnap)}
                enabled={hybridActive}
                onToggle={() => setHybrid3d((v) => !v)}
              />
              <SharedRealmSeal state={state} includeHoldWatch={false} compact />
              <button type="button" onClick={() => setKeepOpen(true)} title="Enter the keep" style={{ padding: "1px 8px", fontSize: 12, fontWeight: 600, background: "#2a1a10", color: "#fef08a", border: "1px solid #c8963e", borderRadius: 4, cursor: "pointer" }}>
                Enter the keep
              </button>
            </div>
          </div>
        </div>
        {/* Below the board: the inspected province, a folded Board info, then the tab body.
            Long panels (studies, stores, court, charter, realm notes) live inside their tab. */}
        <div className="sc-below-board">
        {tab === "kingdom" ? (
          <ProvinceInspect
            state={state}
            selectedId={selectedProvinceId}
            onClear={() => setSelectedProvinceId(null)}
            act={act}
            onEnterKeep={() => setKeepOpen(true)}
          />
        ) : null}
        {tab === "kingdom" || tab === "world" ? (
          <BoardInfoFold state={state} visible={cameraBand === "board"} />
        ) : null}
          <React.Suspense fallback={<TabLoading />}>
          {tab === "kingdom" && <KingdomTab state={state} act={act} selectedBuild={selectedBuild} setSelectedBuild={setSelectedBuild} />}
          {tab === "army" && <ArmyTab state={state} act={act} trainQty={trainQty} setTrainQty={setTrainQty} />}
          {tab === "war" && <WarTab state={state} act={act} rivalOp={rivalOp} playerOp={playerOp} battleSnap={battleSnap} setBattleSnap={setBattleSnap} />}
          {tab === "world" && (
            <>
              <OverworldAtlas
                state={state}
                selectedId={selectedProvinceId}
                onSelect={(id) => setSelectedProvinceId(id)}
              />
              <WorldTab state={state} act={act} worldLog={worldLog} />
            </>
          )}
          {tab === "crown" && (
            <CrownTab
              state={state}
              act={act}
              lastEvent={lastEvent}
              lastEventTick={lastEventTick}
              eventLog={eventLog}
              ascendReady={ascendReady}
              ascendNeed={ascendNeed}
              saveNow={saveNow}
              exportSave={exportSave}
              importSaveFile={importSaveFile}
              newGame={newGame}
            />
          )}
          {/* Always mounted: keeps the defender inbox and the background store report alive on every tab. */}
          <ServerHoldPanels active={tab === "cloud"} local={localStores} onNoticeCount={setCloudNotices} />
          </React.Suspense>
        </div>
        </CultureContext.Provider>
      </div>
      <GlobalChatPanel />
      <AdminPanel />
    </div>
  );
}
