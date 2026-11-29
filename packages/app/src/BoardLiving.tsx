import React from "react";
import {
  GATHER_NODES,
  getProvince,
  isProvinceSeen,
  nodeStock,
  nodeStockMax,
  type GameState,
  type Province,
} from "@second-crown/sim";
import { boardStatusAnchor } from "./BoardStatus";
import { BoardCameraFollow } from "./hud/BoardCameraFollow";
import {
  BoardRoads,
  BoardRoadLiving,
  BoardRoutes,
  listBoardConnectedRoads,
  listBoardRoadJunctions,
  boardTerrainElevation,
  boardTileTop,
  pointsToSvgPath,
  type BoardConnectedRoad,
  type BoardRoadKind,
  type BoardRoadJunction,
} from "./hud/BoardRoads";
import {
  BoardBanners,
  BoardKeepBanners,
  resolveBannerRealmColors,
  type BannerRealmColors,
} from "./hud/BoardBanners";
import {
  BoardDayNight,
  listFinishedBuildingLanterns,
  resolveDayNightDescriptor,
  type BoardDayNightPhase,
  type BuildingLanternPoint,
  type DayNightWashDescriptor,
} from "./hud/BoardDayNight";
import {
  BoardSeasonWash,
  normalizeBoardSeason,
  resolveSeasonWashDescriptor,
  type BoardSeasonKey,
  type SeasonWashDescriptor,
} from "./hud/BoardSeasonWash";
import {
  BoardMusicLighting,
  readBoardMusicSeason,
  resolveBoardMusicLighting,
  type BoardMusicLightingDescriptor,
  type BoardMusicLightingProps,
} from "./hud/BoardMusicLighting";
import {
  BoardLivingAccents,
  listKeepAccents,
  listTerrainAccents,
  readAccentDayPhase,
  resolveAccentMusicTint,
  resolveProvinceSelectionFeedback,
  type AccentDayPhase,
  type AccentMusicTint,
  type BoardLivingAccentsProps,
  type KeepAccentPoint,
  type ProvinceSelectionFeedback,
  type SelectionFeedbackTone,
  type TerrainAccentPoint,
} from "./hud/BoardLivingAccents";
import {
  CultureCrestPip,
  HomeKeepCultureCrest,
  type CultureCrestPipProps,
  type HomeKeepCultureCrestProps,
} from "./hud/CultureCrestPip";
import {
  HomeKeepStampPip,
  LivingStampPip,
  countActiveStamps,
  type HomeKeepStampPipProps,
  type LivingStampPipProps,
} from "./hud/LivingStampPip";
import {
  HomeKeepDecreePip,
  LivingDecreePip,
  countActiveDecrees,
  firstActiveDecreeId,
  type HomeKeepDecreePipProps,
  type LivingDecreePipProps,
} from "./hud/LivingDecreePip";
import {
  HomeKeepOmenPip,
  LivingEventOmenPip,
  activePeriodEvent,
  resolveActiveOmenPalette,
  type HomeKeepOmenPipProps,
  type LivingEventOmenPipProps,
  type ActiveOmenPalette,
} from "./hud/LivingEventOmenPip";
import {
  HomeKeepQuestScrollPip,
  LivingQuestScrollPip,
  summarizeActiveQuests,
  type HomeKeepQuestScrollPipProps,
  type LivingQuestScrollPipProps,
  type ActiveQuestsSummary,
} from "./hud/LivingQuestScrollPip";
import {
  HomeKeepLecternPip,
  LivingLecternPip,
  summarizeActiveStudy,
  type HomeKeepLecternPipProps,
  type LivingLecternPipProps,
  type ActiveStudySummary,
} from "./hud/LivingLecternPip";
import {
  HomeKeepAgeSeal,
  LivingAgeSeal,
  readAgeSealState,
  resolveAgeSealDescriptor,
  type HomeKeepAgeSealProps,
  type LivingAgeSealProps,
  type AgeSealDescriptor,
  type AgeSealTier,
} from "./hud/LivingAgeSeal";
import {
  HomeKeepCultureBanner,
  LivingCultureBanner,
  readCultureBannerState,
  resolveCultureBannerDescriptor,
  type HomeKeepCultureBannerProps,
  type LivingCultureBannerProps,
  type CultureBannerDescriptor,
  type CultureBannerPattern,
} from "./hud/LivingCultureBanner";
import {
  HomeKeepCrownPip,
  PrestigeCrownPip,
  resolvePrestigeCrownDescriptor,
  type PrestigeCrownDescriptor,
  type PrestigeTier,
} from "./hud/PrestigeCrownPip";
import {
  BoardCampTierAccents,
  listBoardCampTierAccents,
  type BoardCampTierPoint,
} from "./hud/BoardCampTierAccents";
import {
  BoardLivingRealm,
  listBoardCaravanTrails,
  listBoardUnitTasks,
  listBoardWarPhaseArcs,
  listBoardWorkerFigures,
  type BoardCaravanTrail,
  type BoardUnitTaskPoint,
  type BoardWarPhaseArc,
  type BoardWorkerFigure,
} from "./hud/BoardLivingRealm";
import {
  BoardNpcActivity,
  listBoardNpcAccents,
  type BoardNpcAccentPoint,
} from "./hud/BoardNpcActivity";
import {
  BoardFlagContests,
  listBoardFlagContests,
  listBoardFlagCooldowns,
  type BoardFlagContestPoint,
  type BoardFlagCooldownPoint,
} from "./hud/BoardFlagContests";
import {
  BoardWarLossAndRaid,
  listBoardNpcWarLosses,
  resolveBoardHomeRaid,
  type BoardNpcWarLossPoint,
  type BoardHomeRaidAccent,
} from "./hud/BoardWarLossAndRaid";
import {
  BoardWarImagery,
  listBoardWarImagery,
  type BoardWarImageryItem,
} from "./hud/BoardWarImagery";
import {
  BoardJoinedOutcome,
  resolveBoardJoinedOutcome,
  type BoardJoinedOutcomePoint,
} from "./hud/JoinedWarOutcomeCue";
import {
  BoardJoinedFormations,
  listBoardJoinedFormations,
  type BoardJoinedFormationPoint,
} from "./hud/BoardJoinedFormations";
import {
  BoardColumnMarks,
  COLUMN_MARK_LABEL,
  resolveBoardColumnMark,
  type BoardColumnMarkView,
} from "./hud/BoardColumnMarks";
import {
  BoardColumnRanks,
  resolveBoardColumnRanks,
  type BoardColumnRanksView,
} from "./hud/BoardColumnRanks";
import {
  BoardFriendlyPresence,
  listBoardFriendlyPresence,
  type BoardFriendlyPresenceItem,
} from "./hud/BoardFriendlyPresence";
import {
  BoardFriendlyRoutes,
  listBoardFriendlyRoutes,
  type BoardFriendlyRouteItem,
} from "./hud/BoardFriendlyRoutes";
import {
  BoardFeedbackLayer,
  resolveBoardFeedback,
  type BoardFeedbackView,
} from "./hud/BoardFeedbackLayer";
import {
  BoardUnitWaitingLayer,
  resolveBoardUnitWaiting,
  type BoardUnitWaitingView,
} from "./hud/BoardUnitWaitingLayer";
import {
  BoardSurfaceLayer,
  resolveBoardSurface,
  type BoardSurfaceView,
} from "./hud/BoardSurfaceLayer";
import {
  BoardSelectionFeedbackMark,
  BoardSelectionFeedbackNote,
  resolveSelectionFeedback,
  type BoardSelectionFeedbackView,
  type BoardSelectionTone,
} from "./hud/BoardSelectionFeedback";
import {
  BoardBattleFeedbackMark,
  BoardBattleFeedbackNote,
  resolveBoardBattleFeedback,
  type BoardBattleFeedbackView,
  type BoardBattleMarkKind,
} from "./hud/BoardBattleFeedback";
import {
  BoardPolishLayer,
  resolveBoardPolish,
  type BoardPolishView,
} from "./hud/BoardPolishLayer";
import {
  BoardScaleHorizon,
  BoardScaleNote,
  resolveBoardScale,
  type BoardScaleBand,
  type BoardScaleView,
} from "./hud/BoardScaleTag";
import {
  BoardExpansionRim,
  BoardExpansionBadge,
  resolveBoardExpansion,
  type BoardExpansionBand,
  type BoardExpansionStage,
  type BoardExpansionView,
} from "./hud/BoardExpansionBackdrop";
import {
  BoardWideEnvironment,
  resolveBoardViewportFit,
  type BoardViewportFit,
} from "./hud/BoardWideEnvironment";
import {
  BoardEnvironmentLayer,
  BoardEnvironmentNote,
  resolveBoardEnvironment,
  type BoardEnvironmentTerrain,
  type BoardEnvironmentAmbient,
  type BoardEnvironmentView,
} from "./hud/BoardEnvironmentMarks";
import {
  BoardEnvironmentMoodPill,
  resolveBoardEnvironmentMood,
  type BoardEnvironmentMoodKind,
  type BoardEnvironmentMoodView,
} from "./hud/BoardEnvironmentMood";
import {
  BoardEnvironmentSeasonNotePill,
  resolveBoardEnvironmentSeasonNote,
  type BoardEnvironmentSeasonKind,
  type BoardEnvironmentSeasonNoteView,
} from "./hud/BoardEnvironmentSeasonNote";
import {
  BoardEnvironmentWeatherMarkPill,
  resolveBoardEnvironmentWeatherMark,
  type BoardEnvironmentWeatherKind,
  type BoardEnvironmentWeatherMarkView,
} from "./hud/BoardEnvironmentWeatherMark";
import {
  BoardEnvironmentLightMarkPill,
  resolveBoardEnvironmentLightMark,
  type BoardEnvironmentLightKind,
  type BoardEnvironmentLightMarkView,
} from "./hud/BoardEnvironmentLightMark";
import {
  BoardEnvironmentWindMarkPill,
  resolveBoardEnvironmentWindMark,
  type BoardEnvironmentWindKind,
  type BoardEnvironmentWindMarkView,
} from "./hud/BoardEnvironmentWindMark";
import {
  BoardAudioBridge,
  BoardAmbientAudioEngine,
  boardAmbientAudio,
  resolveBoardAudio,
} from "./hud/BoardAmbientAudio";
import {
  BoardWeatherParticles,
  resolveBoardWeatherParticles,
  type BoardWeatherParticle,
  type BoardWeatherParticlesView,
} from "./hud/BoardWeatherParticles";
import {
  BoardLightingTint,
  resolveBoardLighting,
  type BoardLightingView,
} from "./hud/BoardLightingTint";
import {
  BoardTerrainDepth,
  resolveBoardTerrainDepth,
  type BoardTerrainDepthView,
} from "./hud/BoardTerrainDepth";
import "./board-living.css";
import "./hud/empty-plot-cleanup.css";
import "./hud/board-floating-cleanup.css";

/** Canvas viewport dimensions from packages/render/src/camera.ts */
export const CANVAS_W = 560;
export const CANVAS_H = 360;

/** Isometric board grid origins and tile radii */
export const BOARD_ORIGIN_X = 236;
export const BOARD_ORIGIN_Y = 56;
export const BOARD_HALF_W = 22;
export const BOARD_HALF_H = 11;

/** Converts board grid coordinates (x, y) to canvas isometric pixel center (wx, wy). */
export function boardGridToWorld(bx: number, by: number): { wx: number; wy: number } {
  return {
    wx: BOARD_ORIGIN_X + (bx - by) * BOARD_HALF_W,
    wy: BOARD_ORIGIN_Y + (bx + by) * BOARD_HALF_H,
  };
}

/** Palette mapping for living terrain pulses */
export const TERRAIN_PULSE_COLORS: Record<string, { stroke: string; fill: string; aura: string }> = {
  plain: { stroke: "#4ade80", fill: "#22c55e", aura: "rgba(74, 222, 128, 0.45)" },
  sand: { stroke: "#fbbf24", fill: "#d97706", aura: "rgba(251, 191, 36, 0.45)" },
  crag: { stroke: "#94a3b8", fill: "#64748b", aura: "rgba(148, 163, 184, 0.45)" },
  waste: { stroke: "#94a3b8", fill: "#64748b", aura: "rgba(148, 163, 184, 0.45)" },
  shore: { stroke: "#38bdf8", fill: "#0284c7", aura: "rgba(56, 189, 248, 0.45)" },
  peak: { stroke: "#c084fc", fill: "#9333ea", aura: "rgba(192, 132, 252, 0.45)" },
  wood: { stroke: "#a3e635", fill: "#65a30d", aura: "rgba(163, 230, 53, 0.45)" },
  hill: { stroke: "#facc15", fill: "#ca8a04", aura: "rgba(250, 204, 21, 0.45)" },
};

/** Resource palette mapping for gather node pile living glyphs */
export type BoardDayPhase = "dawn" | "day" | "dusk" | "night";

export const BOARD_DAY_CYCLE_TICKS = 3600;

export interface BoardLightDescriptor {
  phase: BoardDayPhase;
  isNight: boolean;
  ambientColor: string;
  sunwardStroke: string;
  shadowStroke: string;
  lanternOpacity: number;
  skyGradientId: string;
  beamOpacity: number;
}

export function resolveBoardLightPhase(state?: GameState | null): BoardDayPhase {
  if (!state) return "day";
  const explicit =
    (state as any).dayPhase ??
    (state as any).flags?.dayPhase ??
    (state as any).flags?.day_phase;
  if (typeof explicit === "string") {
    const norm = explicit.toLowerCase().trim();
    if (norm === "dawn" || norm === "day" || norm === "dusk" || norm === "night") {
      return norm;
    }
  }
  const rawTick = typeof state.meta?.tick === "number" ? state.meta.tick : 0;
  const t = ((Math.floor(rawTick) % BOARD_DAY_CYCLE_TICKS) + BOARD_DAY_CYCLE_TICKS) % BOARD_DAY_CYCLE_TICKS;
  if (t < 540) return "dawn";
  if (t < 1980) return "day";
  if (t < 2520) return "dusk";
  return "night";
}

export function resolveBoardLight(state?: GameState | null): BoardLightDescriptor {
  const phase = resolveBoardLightPhase(state);
  switch (phase) {
    case "dawn":
      return {
        phase,
        isNight: false,
        ambientColor: "rgba(251, 191, 36, 0.12)",
        sunwardStroke: "rgba(253, 230, 138, 0.35)",
        shadowStroke: "rgba(120, 53, 15, 0.22)",
        lanternOpacity: 0.35,
        skyGradientId: "sc-board-sky-dawn",
        beamOpacity: 0.14,
      };
    case "dusk":
      return {
        phase,
        isNight: false,
        ambientColor: "rgba(249, 115, 22, 0.14)",
        sunwardStroke: "rgba(253, 186, 116, 0.32)",
        shadowStroke: "rgba(88, 28, 135, 0.26)",
        lanternOpacity: 0.65,
        skyGradientId: "sc-board-sky-dusk",
        beamOpacity: 0.15,
      };
    case "night":
      return {
        phase,
        isNight: true,
        ambientColor: "rgba(56, 189, 248, 0.08)",
        sunwardStroke: "rgba(186, 230, 253, 0.26)",
        shadowStroke: "rgba(2, 6, 23, 0.32)",
        lanternOpacity: 0.85,
        skyGradientId: "sc-board-sky-night",
        beamOpacity: 0.10,
      };
    case "day":
    default:
      return {
        phase: "day",
        isNight: false,
        ambientColor: "rgba(254, 240, 138, 0.07)",
        sunwardStroke: "rgba(255, 255, 255, 0.28)",
        shadowStroke: "rgba(15, 23, 42, 0.20)",
        lanternOpacity: 0.10,
        skyGradientId: "sc-board-sky-day",
        beamOpacity: 0.12,
      };
  }
}

export const NODE_GLYPH_COLORS: Record<string, { rim: string; mote: string }> = {
  woodcut: { rim: "#f59e0b", mote: "#fde68a" },
  field: { rim: "#eab308", mote: "#fef08a" },
  quarry: { rim: "#94a3b8", mote: "#e2e8f0" },
};

export interface BoardLivingProps {
  state: GameState | undefined;
  selectedId: string | null;
  lastInspectedId?: string | null;
  visible: boolean;
  /**
   * Wide-board notes (scale, expansion, environment, mood/season/weather/light/wind pills,
   * last-battle note) and the status-stack tether floating over the map. Defaults on for
   * older callers; AppShell passes false and shows those notes in BoardInfoFold instead.
   */
  floatingNotes?: boolean;
}

function safeNodeStock(state: GameState, p: Province): number {
  if (!state.flags) return nodeStockMax(p.node);
  return nodeStock(state, p.id);
}

function tileDelayStyle(x: number, y: number): React.CSSProperties {
  const delaySec = (((x * 3 + y * 5) % 7) * 0.42).toFixed(2);
  return { pointerEvents: "none", animationDelay: `${delaySec}s` };
}

/**
 * Living board animations positioned directly under the status overlay:
 * 1. Soft fog drift: ethereal floating mist veils gently drifting across unseen areas
 * 2. Living terrain glyphs: subtle alpine shimmer on peaks, sylvan canopy drift on woods, and tidal ripples on shores
 * 3. Selected terrain pulse: living isometric diamond and breathing aura under selected province
 * 4. Living structure glyphs: watchfire & smoke wisp on camps/outposts, and stock-reactive gleam on gather node piles
 * 5. Keep glow: warm volumetric hearth aura and beacon illumination on player & visible rival holds
 * 6. Status overlay tether: subtle atmospheric light line anchoring the status chips to the province
 */
export function BoardLiving({ state, selectedId, lastInspectedId = null, visible, floatingNotes = true }: BoardLivingProps) {
  if (!visible || !state) return null;

  const provinces = state.board?.provinces ?? [];
  const homeId = state.board?.homeProvinceId;

  // Selected province for terrain pulse
  const selProv = selectedId ? getProvince(state, selectedId) : null;
  const selCoords = selProv ? boardGridToWorld(selProv.x, selProv.y) : null;
  const terrainColors = selProv ? (TERRAIN_PULSE_COLORS[selProv.terrain] ?? TERRAIN_PULSE_COLORS.plain) : null;

  // Seen provinces partitioned into holds, terrain glyphs (peaks, woods, shores), camps, and node piles
    const light = resolveBoardLight(state);
  const seenProvs: Province[] = [];
  const holds: Array<{ id: string; p: Province; isPlayer: boolean; wx: number; wy: number }> = [];
  const terrainGlyphs: Array<{
    id: string;
    p: Province;
    terrain: "peak" | "wood" | "shore";
    wx: number;
    wy: number;
  }> = [];
  const campGlyphs: Array<{
    id: string;
    p: Province;
    isPlayer: boolean;
    wx: number;
    wy: number;
  }> = [];
  const nodeGlyphs: Array<{
    id: string;
    p: Province;
    node: keyof typeof GATHER_NODES;
    stocked: boolean;
    wx: number;
    wy: number;
  }> = [];

  for (const p of provinces) {
    const isPlayer = p.id === homeId;
    const isSeen = isPlayer || isProvinceSeen(state, p.id);
    if (!isSeen) continue;
    seenProvs.push(p);

    const { wx, wy } = boardGridToWorld(p.x, p.y);

    if (isPlayer || p.occupantRealmId) {
      holds.push({ id: p.id, p, isPlayer, wx, wy });
    }

    if (p.node !== "hold" && (p.terrain === "peak" || p.terrain === "wood" || p.terrain === "shore")) {
      terrainGlyphs.push({ id: p.id, p, terrain: p.terrain, wx, wy });
    }

    if (p.node === "camp" || (Boolean(p.occupantRealmId) && !isPlayer && p.node !== "hold")) {
      campGlyphs.push({
        id: p.id,
        p,
        isPlayer: p.occupantRealmId === "player",
        wx,
        wy,
      });
    }

    if (p.node in GATHER_NODES) {
      const stock = safeNodeStock(state, p);
      nodeGlyphs.push({
        id: p.id,
        p,
        node: p.node as keyof typeof GATHER_NODES,
        stocked: stock > 0,
        wx,
        wy,
      });
    }
  }

  // Unseen provinces for soft fog drift clusters
  const unseenProvs = provinces.filter((p) => p.id !== homeId && !isProvinceSeen(state, p.id));
  const fogClusters: Array<{ key: string; cx: number; cy: number; isAlt: boolean }> = [];
  // Sample up to 9 distinct fog cluster points across the wider unseen frontier
  for (let i = 0; i < unseenProvs.length && fogClusters.length < 9; i += Math.max(1, Math.floor(unseenProvs.length / 9))) {
    const p = unseenProvs[i];
    const { wx, wy } = boardGridToWorld(p.x, p.y);
    fogClusters.push({
      key: `fog-${p.id}`,
      cx: wx,
      cy: wy,
      isAlt: fogClusters.length % 2 === 1,
    });
  }

  const viewportFit = resolveBoardViewportFit(state);

  // Anchor coords for status overlay tether
  const anchor = selProv && selCoords ? boardStatusAnchor(state, selProv.id) : null;
  const tetherTargetX = anchor ? (anchor.side === "left" ? 28 : CANVAS_W - 28) : 0;
  const tetherTargetY = anchor ? (anchor.topPct / 100) * CANVAS_H : 0;

  return (
    <div
      className="sc-board-living"
      aria-hidden="true"
      style={{ pointerEvents: "none" }}
      data-testid="sc-board-living"
    >
      <svg
        viewBox={`0 0 ${CANVAS_W} ${CANVAS_H}`}
        className="sc-board-living-svg"
        aria-hidden="true"
        style={{ pointerEvents: "none" }}
      >
        <defs>
                    {/* Time-of-day sky horizon radial gradients */}
          <radialGradient id="sc-board-sky-dawn" cx="50%" cy="0%" r="80%">
            <stop offset="0%" stopColor="#fbbf24" stopOpacity="0.22" />
            <stop offset="45%" stopColor="#f472b6" stopOpacity="0.10" />
            <stop offset="100%" stopColor="#7c3aed" stopOpacity="0" />
          </radialGradient>
          <radialGradient id="sc-board-sky-day" cx="50%" cy="0%" r="80%">
            <stop offset="0%" stopColor="#fef08a" stopOpacity="0.16" />
            <stop offset="40%" stopColor="#38bdf8" stopOpacity="0.08" />
            <stop offset="100%" stopColor="#0284c7" stopOpacity="0" />
          </radialGradient>
          <radialGradient id="sc-board-sky-dusk" cx="50%" cy="0%" r="80%">
            <stop offset="0%" stopColor="#f97316" stopOpacity="0.24" />
            <stop offset="45%" stopColor="#c084fc" stopOpacity="0.12" />
            <stop offset="100%" stopColor="#312e81" stopOpacity="0" />
          </radialGradient>
          <radialGradient id="sc-board-sky-night" cx="50%" cy="0%" r="80%">
            <stop offset="0%" stopColor="#60a5fa" stopOpacity="0.14" />
            <stop offset="40%" stopColor="#818cf8" stopOpacity="0.08" />
            <stop offset="100%" stopColor="#0f172a" stopOpacity="0" />
          </radialGradient>

          {/* Soft building foundation occlusion shadow gradient */}
          <radialGradient id="sc-board-bldg-shadow-grad" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="#090d16" stopOpacity="0.32" />
            <stop offset="65%" stopColor="#0f172a" stopOpacity="0.16" />
            <stop offset="100%" stopColor="#0f172a" stopOpacity="0" />
          </radialGradient>

          {/* Radial hearth gradients for keep glow */}
          <radialGradient id="sc-board-hearth-gold" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="#fef08a" stopOpacity="0.8" />
            <stop offset="45%" stopColor="#f59e0b" stopOpacity="0.45" />
            <stop offset="100%" stopColor="#78350f" stopOpacity="0" />
          </radialGradient>
          <radialGradient id="sc-board-hearth-rival" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="#fca5a5" stopOpacity="0.8" />
            <stop offset="45%" stopColor="#ef4444" stopOpacity="0.4" />
            <stop offset="100%" stopColor="#7f1d1d" stopOpacity="0" />
          </radialGradient>
          <linearGradient id="sc-board-beacon-ray-gold" x1="50%" y1="100%" x2="50%" y2="0%">
            <stop offset="0%" stopColor="#fde047" stopOpacity="0.6" />
            <stop offset="100%" stopColor="#fef08a" stopOpacity="0" />
          </linearGradient>
          <linearGradient id="sc-board-beacon-ray-rival" x1="50%" y1="100%" x2="50%" y2="0%">
            <stop offset="0%" stopColor="#f87171" stopOpacity="0.5" />
            <stop offset="100%" stopColor="#fca5a5" stopOpacity="0" />
          </linearGradient>

          {/* Fog puff gradient */}
          <radialGradient id="sc-board-fog-grad" cx="50%" cy="50%" r="50%">
            <stop offset="0%" stopColor="#f1f5f9" stopOpacity="0.45" />
            <stop offset="60%" stopColor="#94a3b8" stopOpacity="0.22" />
            <stop offset="100%" stopColor="#475569" stopOpacity="0" />
          </radialGradient>
        </defs>

                {/* 0. Time-of-Day Sky Horizon Glow & Celestial Light Shafts */}
        <g className={`sc-board-living-sky-light is-${light.phase}`} style={{ pointerEvents: "none" }}>
          <ellipse
            cx={CANVAS_W / 2}
            cy={36}
            rx={CANVAS_W * 0.46}
            ry={48}
            fill={`url(#${light.skyGradientId})`}
            className="sc-board-sky-horizon-glow"
          />
          <g className="sc-board-celestial-beams" opacity={light.beamOpacity}>
            <polygon
              points={`${CANVAS_W * 0.44},0 ${CANVAS_W * 0.47},0 ${CANVAS_W * 0.58},${CANVAS_H * 0.65} ${CANVAS_W * 0.52},${CANVAS_H * 0.65}`}
              fill={light.ambientColor}
              className="sc-board-celestial-beam"
            />
            <polygon
              points={`${CANVAS_W * 0.50},0 ${CANVAS_W * 0.53},0 ${CANVAS_W * 0.68},${CANVAS_H * 0.75} ${CANVAS_W * 0.63},${CANVAS_H * 0.75}`}
              fill={light.ambientColor}
              className="sc-board-celestial-beam is-alt"
            />
            <polygon
              points={`${CANVAS_W * 0.36},0 ${CANVAS_W * 0.39},0 ${CANVAS_W * 0.44},${CANVAS_H * 0.58} ${CANVAS_W * 0.39},${CANVAS_H * 0.58}`}
              fill={light.ambientColor}
              className="sc-board-celestial-beam is-soft"
            />
          </g>
        </g>

        {/* 0.2. Settled Perimeter Frontier Mist & Horizon (16x10) */}
        <BoardWideEnvironment state={state} />

        {/* 0.25. Living Realm Environment Silhouettes & Ambient Marks (Slice 31) */}
        <BoardEnvironmentLayer state={state} />

        {/* World-coordinate layers scaled & centered to match render boardCameraFit */}
        <BoardCameraFollow>
        <g
          className="sc-board-world-fit"
          data-board-fit-scale={viewportFit.scale}
          transform={`translate(${viewportFit.offsetX}, ${viewportFit.offsetY}) scale(${viewportFit.scale})`}
          style={{ pointerEvents: "none" }}
        >
        {/* 0.5. Subtle Isometric Terrain Facet Shading & Specular Accents */}
        <g className="sc-board-living-terrain-shading" style={{ pointerEvents: "none" }}>
          {seenProvs.map((p) => {
            const { wx, wy } = boardGridToWorld(p.x, p.y);
            const delay = tileDelayStyle(p.x, p.y);
            return (
              <g key={`tshade-${p.id}`} className="sc-board-tile-shading" data-province-id={p.id} style={{ pointerEvents: "none" }}>
                {/* Sunward Top-Left & Top-Right Edge Highlight */}
                <polyline
                  points={`${wx - BOARD_HALF_W},${wy} ${wx},${wy - BOARD_HALF_H} ${wx + BOARD_HALF_W},${wy}`}
                  fill="none"
                  stroke={light.sunwardStroke}
                  strokeWidth="0.85"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  className="sc-board-tile-sun-rim"
                  style={delay}
                />
                {/* Leeward Bottom-Left & Bottom-Right Edge Bevel Shadow */}
                <polyline
                  points={`${wx - BOARD_HALF_W},${wy} ${wx},${wy + BOARD_HALF_H} ${wx + BOARD_HALF_W},${wy}`}
                  fill="none"
                  stroke={light.shadowStroke}
                  strokeWidth="0.9"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                  className="sc-board-tile-bevel-shadow"
                  style={delay}
                />
              </g>
            );
          })}
        </g>

        {/* 0.6. Living Realm Board Surface Polish (terrain, elevation, fog, keep, marches) */}
        <BoardSurfaceLayer state={state} />

        {/* 0.65. Living Realm Board Polish Badges (keeps, marches, fog) */}
        <BoardPolishLayer state={state} />

        {/* 0.8. Living Roads, Trails, and Connected Route Marks */}
        <BoardRoads state={state} selectedId={selectedId} />

        {/* 0.9. Living Season Wash (tints tiles & softens fog by season) */}
        <BoardSeasonWash state={state} />

        {/* 0.95. Living Day-Night Wash & Night Building Lanterns */}
        <BoardDayNight state={state} />

        {/* 0.98. Living Source-Based Board Music Lighting */}
        <BoardMusicLighting state={state} />

        {/* 1. Soft Fog Drift Layer (under keeps and status) */}
        {fogClusters.length > 0 && (
          <g className="sc-board-living-fog" style={{ pointerEvents: "none" }}>
            {fogClusters.map((fc) => (
              <g
                key={fc.key}
                className={`sc-board-fog-cloud${fc.isAlt ? " is-alt" : ""}`}
                style={{ pointerEvents: "none" }}
              >
                <ellipse
                  cx={fc.cx}
                  cy={fc.cy}
                  rx={32}
                  ry={16}
                  fill="url(#sc-board-fog-grad)"
                  className="sc-board-fog-puff"
                />
                <ellipse
                  cx={fc.cx + 8}
                  cy={fc.cy - 3}
                  rx={22}
                  ry={11}
                  fill="url(#sc-board-fog-grad)"
                  className="sc-board-fog-puff"
                />
              </g>
            ))}
          </g>
        )}

        {/* 2. Living Terrain Glyphs Layer (peaks, woods, shores on seen tiles) */}
        {terrainGlyphs.length > 0 && (
          <g className="sc-board-living-terrain-glyphs" style={{ pointerEvents: "none" }}>
            {terrainGlyphs.map((tg) => {
              const delay = tileDelayStyle(tg.p.x, tg.p.y);
              if (tg.terrain === "peak") {
                return (
                  <g
                    key={`tglyph-${tg.id}`}
                    className="sc-board-glyph-peak"
                    data-province-id={tg.id}
                    style={{ pointerEvents: "none" }}
                  >
                    <polyline
                      points={`${tg.wx - 5.5},${tg.wy - 2.5} ${tg.wx},${tg.wy - 9.2} ${tg.wx + 5.5},${tg.wy - 2.5}`}
                      fill="none"
                      stroke="#e2e8f0"
                      strokeWidth="0.9"
                      strokeLinecap="round"
                      strokeLinejoin="round"
                      className="sc-board-peak-ridge"
                      style={delay}
                    />
                    <ellipse
                      cx={tg.wx + 2.2}
                      cy={tg.wy - 7}
                      rx={6.2}
                      ry={2}
                      fill="#f1f5f9"
                      className="sc-board-peak-mist"
                      style={delay}
                    />
                    <circle
                      cx={tg.wx}
                      cy={tg.wy - 9.4}
                      r={1.05}
                      fill="#ffffff"
                      className="sc-board-peak-glint"
                      style={delay}
                    />
                  </g>
                );
              }
              if (tg.terrain === "wood") {
                return (
                  <g
                    key={`tglyph-${tg.id}`}
                    className="sc-board-glyph-wood"
                    data-province-id={tg.id}
                    style={{ pointerEvents: "none" }}
                  >
                    <ellipse
                      cx={tg.wx - 3.5}
                      cy={tg.wy - 1.5}
                      rx={4.4}
                      ry={2.1}
                      fill="none"
                      stroke="#86efac"
                      strokeWidth="0.75"
                      className="sc-board-wood-bough"
                      style={delay}
                    />
                    <ellipse
                      cx={tg.wx + 3.2}
                      cy={tg.wy - 0.5}
                      rx={3.8}
                      ry={1.8}
                      fill="none"
                      stroke="#a3e635"
                      strokeWidth="0.7"
                      className="sc-board-wood-bough"
                      style={delay}
                    />
                    <circle
                      cx={tg.wx - 1.8}
                      cy={tg.wy - 4.2}
                      r={0.9}
                      fill="#bef264"
                      className="sc-board-wood-mote"
                      style={delay}
                    />
                    <circle
                      cx={tg.wx + 2.6}
                      cy={tg.wy - 3.2}
                      r={0.75}
                      fill="#bbf7d0"
                      className="sc-board-wood-mote"
                      style={delay}
                    />
                  </g>
                );
              }
              return (
                <g
                  key={`tglyph-${tg.id}`}
                  className="sc-board-glyph-shore"
                  data-province-id={tg.id}
                  style={{ pointerEvents: "none" }}
                >
                  <path
                    d={`M ${tg.wx - 7} ${tg.wy + 1.8} Q ${tg.wx} ${tg.wy + 4.8} ${tg.wx + 7} ${tg.wy + 1.8}`}
                    fill="none"
                    stroke="#7dd3fc"
                    strokeWidth="0.85"
                    strokeLinecap="round"
                    className="sc-board-shore-ripple"
                    style={delay}
                  />
                  <path
                    d={`M ${tg.wx - 4.5} ${tg.wy + 3.8} Q ${tg.wx} ${tg.wy + 6} ${tg.wx + 4.5} ${tg.wy + 3.8}`}
                    fill="none"
                    stroke="#bae6fd"
                    strokeWidth="0.7"
                    strokeLinecap="round"
                    className="sc-board-shore-ripple is-outer"
                    style={delay}
                  />
                  <circle
                    cx={tg.wx + 2.4}
                    cy={tg.wy + 2.2}
                    r={0.85}
                    fill="#e0f2fe"
                    className="sc-board-shore-glint"
                    style={delay}
                  />
                </g>
              );
            })}
          </g>
        )}

        {/* 3. Terrain Pulse Layer (for selected province) */}
        {selProv && selCoords && terrainColors && (
          <g
            className="sc-board-living-terrain sc-board-terrain-group"
            data-terrain={selProv.terrain}
            style={{ pointerEvents: "none" }}
          >
            {/* Breathing terrain aura */}
            <ellipse
              cx={selCoords.wx}
              cy={selCoords.wy}
              rx={28}
              ry={14}
              fill={terrainColors.aura}
              className="sc-board-terrain-aura"
            />
            {/* Expanding resonance ripple */}
            <ellipse
              cx={selCoords.wx}
              cy={selCoords.wy}
              rx={32}
              ry={16}
              fill="none"
              stroke={terrainColors.stroke}
              strokeWidth="0.85"
              strokeDasharray="3 2"
              className="sc-board-terrain-ring"
            />
            {/* Pulsing isometric diamond contour */}
            <polygon
              points={`${selCoords.wx},${selCoords.wy - BOARD_HALF_H} ${selCoords.wx + BOARD_HALF_W},${selCoords.wy} ${selCoords.wx},${selCoords.wy + BOARD_HALF_H} ${selCoords.wx - BOARD_HALF_W},${selCoords.wy}`}
              fill={terrainColors.fill}
              stroke={terrainColors.stroke}
              strokeWidth="1.2"
              className="sc-board-terrain-diamond"
            />
          </g>
        )}

        {/* 3.2. Living Ambient Accents & Tactile Province Selection */}
        <BoardLivingAccents state={state} selectedId={selectedId} dayPhase={light.phase} />

        {/* 4. Living Structure Glyphs Layer (camps/outposts and gather node piles on seen tiles) */}
        {(campGlyphs.length > 0 || nodeGlyphs.length > 0) && (
          <g className="sc-board-living-structures" style={{ pointerEvents: "none" }}>
            {nodeGlyphs.map((ng) => {
              const pal = NODE_GLYPH_COLORS[ng.node] ?? NODE_GLYPH_COLORS.woodcut;
              const delay = tileDelayStyle(ng.p.x, ng.p.y);
              return (
                <g
                  key={`nglyph-${ng.id}`}
                  className={`sc-board-glyph-node is-${ng.node} ${ng.stocked ? "is-stocked" : "is-dry"}`}
                  data-province-id={ng.id}
                  data-node={ng.node}
                  style={{ pointerEvents: "none" }}
                >
                  <ellipse
                    cx={ng.wx}
                    cy={ng.wy + 1.4}
                    rx={7.2}
                    ry={3.3}
                    fill="none"
                    stroke={ng.stocked ? pal.rim : "#64748b"}
                    strokeWidth="0.8"
                    strokeDasharray={ng.stocked ? undefined : "2 2"}
                    className={ng.stocked ? "sc-board-node-gleam" : "sc-board-node-dry"}
                    style={delay}
                  />
                  {ng.stocked && (
                    <>
                      <circle
                        cx={ng.wx + 2.2}
                        cy={ng.wy - 3.2}
                        r={0.95}
                        fill={pal.mote}
                        className="sc-board-node-mote"
                        style={delay}
                      />
                      <circle
                        cx={ng.wx - 2.4}
                        cy={ng.wy - 2.1}
                        r={0.75}
                        fill={pal.mote}
                        className="sc-board-node-mote is-alt"
                        style={delay}
                      />
                    </>
                  )}
                </g>
              );
            })}
            {campGlyphs.map((cg) => {
              const delay = tileDelayStyle(cg.p.x, cg.p.y);
              const emberStroke = cg.isPlayer ? "#60a5fa" : "#fb923c";
              const emberCore = cg.isPlayer ? "#fde047" : "#fca5a5";
              return (
                <g
                  key={`cglyph-${cg.id}`}
                  className={`sc-board-glyph-camp ${cg.isPlayer ? "is-player" : "is-hostile"}`}
                  data-province-id={cg.id}
                  style={{ pointerEvents: "none" }}
                >
                  <ellipse
                    cx={cg.wx - 0.8}
                    cy={cg.wy + 1.8}
                    rx={6.8}
                    ry={3.1}
                    fill="none"
                    stroke={emberStroke}
                    strokeWidth="0.8"
                    className="sc-board-camp-ember"
                    style={delay}
                  />
                  <circle
                    cx={cg.wx - 1.5}
                    cy={cg.wy + 0.6}
                    r={1.05}
                    fill={emberCore}
                    className="sc-board-camp-spark"
                    style={delay}
                  />
                  <path
                    d={`M ${cg.wx - 1.5} ${cg.wy - 1.2} Q ${cg.wx - 3.2} ${cg.wy - 5.2} ${cg.wx - 0.8} ${cg.wy - 8.6}`}
                    fill="none"
                    stroke="#cbd5e1"
                    strokeWidth="0.75"
                    strokeLinecap="round"
                    className="sc-board-camp-smoke"
                    style={delay}
                  />
                </g>
              );
            })}
          </g>
        )}

                {/* 4.5. Structure Foundation Shading & Window Lantern Glows */}
        <g className="sc-board-living-structure-light" style={{ pointerEvents: "none" }}>
          {/* Holds foundation ground shadow & window lantern sparks */}
          {holds.map((h) => {
            const delay = tileDelayStyle(h.p.x, h.p.y);
            return (
              <g key={`bldg-light-${h.id}`} className="sc-board-bldg-light is-hold" style={{ pointerEvents: "none" }}>
                <ellipse
                  cx={h.wx}
                  cy={h.wy + 2}
                  rx={16}
                  ry={7.5}
                  fill="url(#sc-board-bldg-shadow-grad)"
                  className="sc-board-bldg-ground-shadow"
                  style={delay}
                />
                {/* Keep window lantern soft warm sparks */}
                <circle
                  cx={h.wx - 4.5}
                  cy={h.wy - 7.5}
                  r={1.1}
                  fill="#fef08a"
                  opacity={light.lanternOpacity}
                  className="sc-board-keep-window-lantern"
                  style={delay}
                />
                <circle
                  cx={h.wx + 4.5}
                  cy={h.wy - 7.5}
                  r={1.1}
                  fill="#fef08a"
                  opacity={light.lanternOpacity}
                  className="sc-board-keep-window-lantern"
                  style={delay}
                />
                <circle
                  cx={h.wx}
                  cy={h.wy - 10.5}
                  r={0.9}
                  fill="#fde047"
                  opacity={light.lanternOpacity * 0.9}
                  className="sc-board-keep-window-lantern"
                  style={delay}
                />
              </g>
            );
          })}

          {/* Camps foundation shadow & campfire soft glow */}
          {campGlyphs.map((cg) => {
            const delay = tileDelayStyle(cg.p.x, cg.p.y);
            return (
              <g key={`camp-light-${cg.id}`} className="sc-board-bldg-light is-camp" style={{ pointerEvents: "none" }}>
                <ellipse
                  cx={cg.wx - 0.8}
                  cy={cg.wy + 3.2}
                  rx={11}
                  ry={5.2}
                  fill="url(#sc-board-bldg-shadow-grad)"
                  className="sc-board-bldg-ground-shadow"
                  style={delay}
                />
                <ellipse
                  cx={cg.wx - 1.2}
                  cy={cg.wy + 1.2}
                  rx={7.5}
                  ry={3.4}
                  fill="rgba(245, 158, 11, 0.16)"
                  className="sc-board-camp-lantern-bloom"
                  style={delay}
                />
              </g>
            );
          })}

          {/* Node pile contact ground shadows */}
          {nodeGlyphs.map((ng) => {
            const delay = tileDelayStyle(ng.p.x, ng.p.y);
            return (
              <ellipse
                key={`node-light-${ng.id}`}
                cx={ng.wx}
                cy={ng.wy + 2.8}
                rx={9.5}
                ry={4.2}
                fill="url(#sc-board-bldg-shadow-grad)"
                className="sc-board-node-ground-shadow"
                style={delay}
              />
            );
          })}
        </g>

        {/* 5. Keep Glow Layer (volumetric hearth and beacon illumination) */}
        {holds.length > 0 && (
          <g className="sc-board-living-keeps" style={{ pointerEvents: "none" }}>
            {holds.map((h) => (
              <g
                key={`keep-${h.id}`}
                className={`sc-board-keep-group ${h.isPlayer ? "is-player" : "is-rival"}`}
                style={{ pointerEvents: "none" }}
              >
                {/* Volumetric hearth breathing aura */}
                <ellipse
                  cx={h.wx}
                  cy={h.wy - 3}
                  rx={24}
                  ry={13}
                  fill={h.isPlayer ? "url(#sc-board-hearth-gold)" : "url(#sc-board-hearth-rival)"}
                  className="sc-board-keep-hearth-glow"
                />
                {/* Upward beacon ray flare */}
                <polygon
                  points={`${h.wx - 3.5},${h.wy - 4} ${h.wx},${h.wy - 20} ${h.wx + 3.5},${h.wy - 4}`}
                  fill={h.isPlayer ? "url(#sc-board-beacon-ray-gold)" : "url(#sc-board-beacon-ray-rival)"}
                  className="sc-board-keep-beacon-ray"
                />
                {/* Radiant hearth core spark */}
                <circle
                  cx={h.wx}
                  cy={h.wy - 5}
                  r={2.2}
                  fill={h.isPlayer ? "#fef08a" : "#fca5a5"}
                  className="sc-board-keep-light"
                />
              </g>
            ))}
          </g>
        )}

        {/* 5.5. Living Keep Banners & Outpost Flags (fluttering realm heraldry) */}
        <BoardBanners state={state} />

        {/* 5.55. Living Camp Tier Accents (safe lean-to vs fair camp vs hard stockade) */}
        <BoardCampTierAccents state={state} />

        {/* 5.58. Living Realm Workers, Unit Tasks, War Phase Arcs & Caravan Trails */}
        <BoardLivingRealm state={state} />

        {/* 5.59. Living Realm NPC Board Activity (claims, camp marches, foraging gathers) */}
        <BoardNpcActivity state={state} />

        {/* 5.595. Living Realm Contested Flag Accents (pulsing ring + culture seal) */}
        <BoardFlagContests state={state} />

        {/* 5.596. Living Realm NPC War Loss Aftermath & Home-Raid Timing Accents */}
        <BoardWarLossAndRaid state={state} />

        {/* 5.597. Living Realm War Imagery (opposing culture banners & short phase line) */}
        <BoardWarImagery state={state} />

        {/* 5.598. Living Realm Joined-War Outcome Ribbon (short-lived aftermath) */}
        <BoardJoinedOutcome state={state} />

        {/* 5.5975. Living Realm Friendly Routes (quiet arcs between friendly holds) */}
        <BoardFriendlyRoutes state={state} />

        {/* 5.598. Living Realm Friendly Presence Marks (peace / pact / trade) */}
        <BoardFriendlyPresence state={state} />

        {/* 5.599. Living Realm Joined-War Formation Marks (opposing standards & phase mark) */}
        <BoardJoinedFormations state={state} />

        {/* 5.5995. Living Realm Joined-War Column Marks (opposing column standards & phase mark) */}
        <BoardColumnMarks state={state} />

        {/* 5.5996. Living Realm Joined-War Column Unit Ranks (1-3 rank marks) */}
        <BoardColumnRanks state={state} />

        {/* 5.5997. Living Realm Selection, Last Inspected & Pending March Feedback */}
        <BoardFeedbackLayer state={state} selectedId={selectedId} lastInspectedId={lastInspectedId} />

        {/* 5.5998. Living Realm Posted Garrison & Waiting Unit Marks */}
        <BoardUnitWaitingLayer state={state} />

        {/* 5.5999. Living Realm Calmer Selection Mark */}
        <BoardSelectionFeedbackMark state={state} selectedId={selectedId} />

        {/* 5.6000. Living Realm Quiet Battle Feedback Mark */}
        <BoardBattleFeedbackMark state={state} />

        {/* 5.6. Living Prestige Crown Seal on Home Keep */}
        <HomeKeepCrownPip state={state} />

        {/* 5.7. Living Culture Crest Pip on Home Keep */}
        <HomeKeepCultureCrest state={state} />

        {/* 5.8. Living Stamp Pip on Home Keep */}
        <HomeKeepStampPip state={state} />

        {/* 5.9. Living Decree Seal Pip on Home Keep */}
        <HomeKeepDecreePip state={state} />

        {/* 5.10. Living Omen Pip on Home Keep */}
        <HomeKeepOmenPip state={state} />

        {/* 5.11. Living Quest Scroll Pip on Home Keep */}
        <HomeKeepQuestScrollPip state={state} />

        {/* 5.12. Living Lectern Pip on Home Keep */}
        <HomeKeepLecternPip state={state} />

        {/* 5.13. Living Age Seal on Home Keep */}
        <HomeKeepAgeSeal state={state} />

        {/* 5.14. Living Culture Banner on Home Keep */}
        <HomeKeepCultureBanner state={state} />

        {/* 6. Atmospheric Status Overlay Tether (connects selected tile to status stack) */}
        {floatingNotes && selProv && selCoords && anchor && (
          <g className="sc-board-living-status-tether" style={{ pointerEvents: "none" }}>
            <line
              x1={selCoords.wx}
              y1={selCoords.wy}
              x2={tetherTargetX}
              y2={tetherTargetY}
              stroke="#fbbf24"
              strokeWidth="0.8"
              strokeDasharray="2 3"
              strokeOpacity="0.45"
              className="sc-board-status-tether"
            />
            {/* Soft ambient anchor glow under the status stack */}
            <circle
              cx={tetherTargetX}
              cy={tetherTargetY}
              r={14}
              fill="rgba(250, 204, 21, 0.18)"
              className="sc-board-status-tether"
            />
          </g>
        )}
        </g>
        </BoardCameraFollow>
        <BoardScaleHorizon state={state} />
        <BoardExpansionRim state={state} />
      </svg>
      <BoardTerrainDepth state={state} />
      <BoardLightingTint state={state} />
      <BoardWeatherParticles state={state} />
      <BoardSelectionFeedbackNote state={state} selectedId={selectedId} />
      {floatingNotes ? <BoardWideNotes state={state} /> : null}
      <BoardAudioBridge state={state} active={visible} />
    </div>
  );
}

/**
 * The wide-board notes as one group. BoardLiving floats them over the map when
 * `floatingNotes` is on; BoardInfoFold lists the same group under the board.
 */
export function BoardWideNotes({ state }: { state: GameState }) {
  return (
    <>
      <BoardBattleFeedbackNote state={state} />
      <BoardScaleNote state={state} />
      <BoardExpansionBadge state={state} />
      <BoardEnvironmentNote state={state} />
      <BoardEnvironmentMoodPill state={state} />
      <BoardEnvironmentSeasonNotePill state={state} />
      <BoardEnvironmentWeatherMarkPill state={state} />
      <BoardEnvironmentLightMarkPill state={state} />
      <BoardEnvironmentWindMarkPill state={state} />
    </>
  );
}

export const BoardLight = BoardLiving;
export const BoardRoadsLiving = BoardRoads;
export {
  BoardRoads,
  BoardRoadLiving,
  BoardRoutes,
  listBoardConnectedRoads,
  listBoardRoadJunctions,
  boardTerrainElevation,
  boardTileTop,
  pointsToSvgPath,
  type BoardConnectedRoad,
  type BoardRoadKind,
  type BoardRoadJunction,
  BoardBanners,
  BoardKeepBanners,
  resolveBannerRealmColors,
  type BannerRealmColors,
  BoardSeasonWash,
  normalizeBoardSeason,
  resolveSeasonWashDescriptor,
  type BoardSeasonKey,
  type SeasonWashDescriptor,
  BoardMusicLighting,
  readBoardMusicSeason,
  resolveBoardMusicLighting,
  type BoardMusicLightingDescriptor,
  type BoardMusicLightingProps,
  BoardLivingAccents,
  listKeepAccents,
  listTerrainAccents,
  readAccentDayPhase,
  resolveAccentMusicTint,
  resolveProvinceSelectionFeedback,
  type AccentDayPhase,
  type AccentMusicTint,
  type BoardLivingAccentsProps,
  type KeepAccentPoint,
  type ProvinceSelectionFeedback,
  type SelectionFeedbackTone,
  type TerrainAccentPoint,
  HomeKeepCrownPip,
  PrestigeCrownPip,
  resolvePrestigeCrownDescriptor,
  type PrestigeCrownDescriptor,
  type PrestigeTier,
  CultureCrestPip,
  HomeKeepCultureCrest,
  type CultureCrestPipProps,
  type HomeKeepCultureCrestProps,
  BoardDayNight,
  listFinishedBuildingLanterns,
  resolveDayNightDescriptor,
  type BoardDayNightPhase,
  type BuildingLanternPoint,
  type DayNightWashDescriptor,
  HomeKeepStampPip,
  LivingStampPip,
  countActiveStamps,
  type HomeKeepStampPipProps,
  type LivingStampPipProps,
  HomeKeepDecreePip,
  LivingDecreePip,
  countActiveDecrees,
  firstActiveDecreeId,
  type HomeKeepDecreePipProps,
  type LivingDecreePipProps,
  HomeKeepOmenPip,
  LivingEventOmenPip,
  activePeriodEvent,
  resolveActiveOmenPalette,
  type HomeKeepOmenPipProps,
  type LivingEventOmenPipProps,
  type ActiveOmenPalette,
  HomeKeepQuestScrollPip,
  LivingQuestScrollPip,
  summarizeActiveQuests,
  type HomeKeepQuestScrollPipProps,
  type LivingQuestScrollPipProps,
  type ActiveQuestsSummary,
  HomeKeepLecternPip,
  LivingLecternPip,
  summarizeActiveStudy,
  type HomeKeepLecternPipProps,
  type LivingLecternPipProps,
  type ActiveStudySummary,
  HomeKeepAgeSeal,
  LivingAgeSeal,
  readAgeSealState,
  resolveAgeSealDescriptor,
  type HomeKeepAgeSealProps,
  type LivingAgeSealProps,
  type AgeSealDescriptor,
  type AgeSealTier,
  HomeKeepCultureBanner,
  LivingCultureBanner,
  readCultureBannerState,
  resolveCultureBannerDescriptor,
  type HomeKeepCultureBannerProps,
  type LivingCultureBannerProps,
  type CultureBannerDescriptor,
  type CultureBannerPattern,
  BoardCampTierAccents,
  listBoardCampTierAccents,
  type BoardCampTierPoint,
  BoardLivingRealm,
  listBoardCaravanTrails,
  listBoardUnitTasks,
  listBoardWarPhaseArcs,
  listBoardWorkerFigures,
  type BoardCaravanTrail,
  type BoardUnitTaskPoint,
  type BoardWarPhaseArc,
  type BoardWorkerFigure,
  BoardNpcActivity,
  listBoardNpcAccents,
  type BoardNpcAccentPoint,
  BoardFlagContests,
  listBoardFlagContests,
  listBoardFlagCooldowns,
  type BoardFlagContestPoint,
  type BoardFlagCooldownPoint,
  BoardWarLossAndRaid,
  listBoardNpcWarLosses,
  resolveBoardHomeRaid,
  type BoardNpcWarLossPoint,
  type BoardHomeRaidAccent,
  BoardWarImagery,
  listBoardWarImagery,
  type BoardWarImageryItem,
  BoardJoinedOutcome,
  resolveBoardJoinedOutcome,
  type BoardJoinedOutcomePoint,
  BoardJoinedFormations,
  listBoardJoinedFormations,
  type BoardJoinedFormationPoint,
  BoardColumnMarks,
  COLUMN_MARK_LABEL,
  resolveBoardColumnMark,
  type BoardColumnMarkView,
  BoardColumnRanks,
  resolveBoardColumnRanks,
  type BoardColumnRanksView,
  BoardFriendlyPresence,
  listBoardFriendlyPresence,
  type BoardFriendlyPresenceItem,
  BoardFriendlyRoutes,
  listBoardFriendlyRoutes,
  type BoardFriendlyRouteItem,
  BoardFeedbackLayer,
  resolveBoardFeedback,
  type BoardFeedbackView,
  BoardUnitWaitingLayer,
  resolveBoardUnitWaiting,
  type BoardUnitWaitingView,
  BoardSurfaceLayer,
  resolveBoardSurface,
  type BoardSurfaceView,
  BoardSelectionFeedbackMark,
  BoardSelectionFeedbackNote,
  resolveSelectionFeedback,
  type BoardSelectionFeedbackView,
  type BoardSelectionTone,
  BoardBattleFeedbackMark,
  BoardBattleFeedbackNote,
  resolveBoardBattleFeedback,
  type BoardBattleFeedbackView,
  type BoardBattleMarkKind,
  BoardPolishLayer,
  resolveBoardPolish,
  type BoardPolishView,
  BoardScaleHorizon,
  BoardScaleNote,
  resolveBoardScale,
  type BoardScaleBand,
  type BoardScaleView,
  BoardExpansionRim,
  BoardExpansionBadge,
  resolveBoardExpansion,
  type BoardExpansionBand,
  type BoardExpansionStage,
  type BoardExpansionView,
  BoardWideEnvironment,
  resolveBoardViewportFit,
  type BoardViewportFit,
  BoardEnvironmentLayer,
  BoardEnvironmentNote,
  resolveBoardEnvironment,
  type BoardEnvironmentTerrain,
  type BoardEnvironmentAmbient,
  type BoardEnvironmentView,
  BoardEnvironmentMoodPill,
  resolveBoardEnvironmentMood,
  type BoardEnvironmentMoodKind,
  type BoardEnvironmentMoodView,
  BoardEnvironmentSeasonNotePill,
  resolveBoardEnvironmentSeasonNote,
  type BoardEnvironmentSeasonKind,
  type BoardEnvironmentSeasonNoteView,
  BoardEnvironmentWeatherMarkPill,
  resolveBoardEnvironmentWeatherMark,
  type BoardEnvironmentWeatherKind,
  type BoardEnvironmentWeatherMarkView,
  BoardEnvironmentLightMarkPill,
  resolveBoardEnvironmentLightMark,
  type BoardEnvironmentLightKind,
  type BoardEnvironmentLightMarkView,
  BoardEnvironmentWindMarkPill,
  resolveBoardEnvironmentWindMark,
  type BoardEnvironmentWindKind,
  type BoardEnvironmentWindMarkView,
  BoardAudioBridge,
  BoardAmbientAudioEngine,
  boardAmbientAudio,
  resolveBoardAudio,
  BoardWeatherParticles,
  resolveBoardWeatherParticles,
  type BoardWeatherParticle,
  type BoardWeatherParticlesView,
  BoardLightingTint,
  resolveBoardLighting,
  type BoardLightingView,
  BoardTerrainDepth,
  resolveBoardTerrainDepth,
  type BoardTerrainDepthView,
};
