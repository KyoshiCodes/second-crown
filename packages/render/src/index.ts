import { Application, Graphics, Container } from "pixi.js";
import type { GameState } from "@second-crown/shared";
import { currentSeason } from "@second-crown/sim";
import * as sim from "@second-crown/sim";

// Re-export Camera & Projection
export * from "./camera.js";

// Re-export Tiles & Terrain & Height Faces & Fog
export * from "./tiles.js";

// Re-export Buildings & Culture Kits
export * from "./buildings.js";

// Re-export Tokens & Miniature Keeps & Board Marches
export * from "./tokens.js";

// Re-export Walkers & Citizen Roles
export * from "./walkers.js";

// Re-export Weather & Precipitation Particles
export * from "./weather.js";
// Re-export the board almanac (weather + season corner marker)
export * from "./almanac.js";
import { paintBoardAlmanac } from "./almanac.js";
// Re-export the province hover tooltip (stock / owner / status card)
export * from "./hover.js";
import { paintBoardHoverTooltip } from "./hover.js";

import {
  type WeatherKind,
  type WeatherParticle,
  resolveWeatherKind,
  resolveWeatherFromState,
  createWeatherParticles,
  paintWeatherParticles,
} from "./weather.js";

import {
  DAY_CYCLE_TICKS,
  drawAtmosphere,
  drawBoardWeather,
  paintBoardWeatherGlyph,
  drawBoardWeatherEmblem,
  BOARD_WEATHER_INK,
  BOARD_WEATHER_INK_ALPHA,
  resolveAtmosphereWeather,
  weatherForState,
  resolveDayPhase,
  dayPhaseForState,
  resolveSunMoonPosition,
  sunMoonPositionForState,
  celestialScreenPoint,
  resolveDayNightCycle,
  resolveWindStrength,
  type AtmosphereWeather,
  type DayPhase,
  type DayNightVisuals,
  type SunMoonPosition,
} from "./atmosphere.js";

import {
  type CameraBand,
  ZOOM_THRESHOLD,
  BOARD_DEFAULT_ZOOM,
  HOLD_DEFAULT_ZOOM,
  CANVAS_W,
  CANVAS_H,
  ORIGIN_X,
  ORIGIN_Y,
  ORIGIN_BOARD_X,
  ORIGIN_BOARD_Y,
  CHIP_W,
  CHIP_H,
  GAP_X,
  GAP_Y,
  RIM_SIZE,
  HALF_W,
  HALF_H,
  clampZoomForBand,
  boardCameraFit,
  provinceTokenBounds,
  hitTestProvince,
  calculateMarchProgress,
  gridToWorld,
  worldToGrid,
  paintTableRim,
} from "./camera.js";

import {
  GRID_W,
  GRID_H,
  isRimTile,
  type ThemeVisuals,
  type RimFort,
  type RimNeighbors,
  rimWalkIndex,
  listRimFortsPresentation,
  paintIsometricGround,
  paintBoardBackdrop,
  paintEmptyPlotStakes,
  paintMissingRimSegments,
  drawRimGapMark,
  isMissingRimSegment,
  listMissingRimSegments,
} from "./tiles.js";

import {
  getThemeVisuals,
  drawIsometricBuilding,
  drawKeepPlayerCulture,
  drawKeepMist,
  drawKeepGlen,
  drawKeepSalt,
  drawKeepFen,
  drawKeepPeak,
  getWallHpStatus,
  isWallHpLow,
  isWallRingClosed,
  holdHasPeople,
  isBuildingStaffed,
  isHoldBreached,
  isHoldFull,
  hasFreeBed,
} from "./buildings.js";

import {
  drawMiniatureKeep,
  computeBoardStaticCacheKey,
  paintBoardStaticTiles,
  paintBoardDynamicTokens,
  paintBoardNodePiles,
  paintBoardFogEdge,
  paintBoardRoads,
  paintBoardRoadTraffic,
  drawBoardRoadTraffic,
  listBoardRoads,
  drawBoardRoad,
  BOARD_ROAD_TRAFFIC_SHADOW,
  BOARD_ROAD_TRAFFIC_CART,
  BOARD_ROAD_TRAFFIC_CROWN,
  BOARD_ROAD_TRAFFIC_WANDERER,
  BOARD_ROAD_TRAFFIC_DUST,
  BOARD_ROAD_TRAFFIC_DUST_ALPHA,
  BOARD_ROAD_INK,
  BOARD_ROAD_INK_ALPHA,
  BOARD_ROAD_INK_WIDTH,
  BOARD_ROAD_BED,
  BOARD_ROAD_BED_ALPHA,
  BOARD_ROAD_BED_WIDTH,
  BOARD_ROAD_CROWN,
  BOARD_ROAD_CROWN_ALPHA,
  BOARD_ROAD_CROWN_WIDTH,
  BOARD_PATH_INK_WIDTH,
  BOARD_PATH_BED_WIDTH,
  BOARD_PATH_DASH,
  BOARD_PATH_GAP,
  type BoardRoad,
  type BoardRoadKind,
  drawBoardNodePile,
  drawNodePileInkPlinth,
  isStockPileNode,
  NODE_PILE_INK,
  NODE_PILE_INK_ALPHA,
  NODE_PILE_RIM,
  NODE_PILE_RIM_ALPHA,
  paintBoardOutpostMarks,
  paintBoardStatusMarks,
  listBoardStatusMarks,
  drawBoardStatusPlinth,
  drawBoardStatusEmblem,
  drawBoardStatusLivingEffect,
  boardStatusPlinthRadius,
  BOARD_STATUS_INK,
  BOARD_STATUS_INK_ALPHA,
  BOARD_STATUS_RIM_WIDTH,
  BOARD_STATUS_RIM_ALPHA,
  BOARD_STATUS_PLINTH_R,
  BOARD_STATUS_PLINTH_R_BY_KIND,
  BOARD_STATUS_RIM_COLORS,
  BOARD_STATUS_OFFSETS,
  type BoardStatusMark,
  type BoardStatusMarkKind,
  paintBoardKeeps,
  drawBoardKeep,
  drawBoardKeepPlinth,
  boardKeepRimColor,
  isBoardKeepProvince,
  BOARD_KEEP_INK,
  BOARD_KEEP_INK_ALPHA,
  BOARD_KEEP_PLINTH_RX,
  BOARD_KEEP_PLINTH_RY,
  BOARD_KEEP_PLINTH_DY,
  BOARD_KEEP_RIM_WIDTH,
  BOARD_KEEP_RIM_ALPHA,
  BOARD_KEEP_RIM_COLORS,
  drawBoardOutpostMark,
  drawOutpostMarkPlinth,
  getPostedGarrison,
  OUTPOST_MARK_INK,
  OUTPOST_MARK_INK_ALPHA,
  OUTPOST_MARK_RIM_OUTPOST,
  OUTPOST_MARK_RIM_CAMP,
  OUTPOST_MARK_RIM_ALPHA,
  createBoardStaticLayerCache,
  type BoardStaticLayerCache,
  paintBoardProvinces,
  paintBoardMarches,
  paintBoardUnitLabels,
  type BoardUnitLabelOptions,
  listBoardUnitLabels,
  drawBoardUnitLabel,
  boardUnitLabelWidth,
  BOARD_UNIT_LABEL_INK,
  BOARD_UNIT_LABEL_HALO,
  BOARD_UNIT_LABEL_TEXT,
  BOARD_UNIT_LABEL_LIFT,
  BOARD_UNIT_LABEL_H,
  boardMarchRole,
  listMarchChevrons,
  drawMarchPathLine,
  drawMarchMeepleRing,
  drawMarchMeepleAura,
  drawMarchWakeTrail,
  drawPostedGarrisonAura,
  BOARD_MARCH_ROLE_COLORS,
  BOARD_MARCH_INK,
  BOARD_MARCH_INK_ALPHA,
  BOARD_MARCH_INK_WIDTH,
  BOARD_MARCH_LINE_ALPHA,
  BOARD_MARCH_LINE_WIDTH,
  BOARD_MARCH_CHEVRON_SPACING,
  BOARD_MARCH_CHEVRON_SIZE,
  BOARD_MARCH_RING_RX,
  BOARD_MARCH_RING_RY,
  BOARD_MARCH_RING_FILL_ALPHA,
  paintBoardHighlight,
  paintBoardLivingHoverRim,
  BOARD_HOVER_RIM_INK,
  BOARD_HOVER_RIM_INK_ALPHA,
  BOARD_HOVER_RIM_HALO,
  BOARD_HOVER_RIM_PALE,
  BOARD_HOVER_RIM_GOLD,
  BOARD_HOVER_RIM_FOG,
  paintBoardSelectionRim,
  drawBoardSelectionBrackets,
  SELECT_RIM_INK,
  SELECT_RIM_INK_ALPHA,
  SELECT_RIM_INK_WIDTH,
  SELECT_RIM_HALO,
  SELECT_RIM_HALO_ALPHA,
  SELECT_RIM_HALO_WIDTH,
  SELECT_RIM_GOLD,
  SELECT_RIM_GOLD_ALPHA,
  SELECT_RIM_BRACKET_PAD,
  SELECT_RIM_BRACKET_ARM,
  drawMarchEtaBadge,
  MARCH_ETA_GLYPHS_3X5,
  resolveBoardThemeVisuals,
  resolveBoardSeasonTint,
  resolveBoardSeasonWash,
  type BoardSeasonWash,
  drawRealmCrestAboveKeep,
  buildMarchDestinationMap,
  getTileMarchDestination,
  paintBoardDestinationRing,
  resolveGatherLoadInfo,
  drawGatherColumnMeeple,
  drawRangerMeeple,
  drawBannerMeeple,
  drawOutriderMeeple,
  drawWardenMeeple,
  drawLancerMeeple,
  drawRuinedKeep,
  drawShoreTile,
  drawWoodTile,
  drawPeakTile,
  drawHillRise,
  drawHillTile,
  drawWasteCrag,
  drawWasteTile,
  drawPlainMeadow,
  drawPlainTile,
  drawStockBadge,
  formatStockBadgeText,
  STOCK_BADGE_GLYPHS_3X5,
  drawClashMark,
  hasProvinceClash,
  drawIncomingMark,
  hasProvinceIncoming,
  drawTrailMark,
  hasProvinceTrail,
  drawOutpostMark,
  resolveProvinceOutpostMark,
  type OutpostMarkKind,
  drawSeasonMark,
  resolveBoardSeasonMark,
  resolveProvinceSeasonMark,
  type SeasonMarkKind,
  drawGarrisonMark,
  hasProvinceGarrison,
  drawScoutMark,
  hasProvinceScout,
  drawGatherMark,
  hasProvinceGather,
  drawOwnerMark,
  resolveProvinceOwnerMark,
  hasProvinceOwner,
  drawHoldMark,
  hasProvinceHold,
  drawBuildingMark,
  hasProvinceBuilding,
  drawStaffedMark,
  hasProvinceStaffed,
  drawFogEdgeMark,
  hasProvinceFogEdge,
  drawNightMarchLantern,
} from "./tokens.js";

import {
  type Walker,
  type WalkerJobTool,
  roleForCitizenJob,
  toolForCitizen,
  createWalker,
  drawWalkerFrame,
  pickDestination,
  isFoodStoresEmptyOrLow,
} from "./walkers.js";

export interface MapRenderer {
  sync(
    state: GameState,
    selectedProvinceId?: string | null,
    hintPlot?: string | { x: number; y: number } | null
  ): void;
  setTheme(themeId: string, holidayId: string): void;
  destroy(): void;
  onTileClick(cb: (x: number, y: number) => void): void;
  onProvinceClick(cb: (provinceId: string) => void): void;
  setSelectedProvince(provinceId: string | null): void;
  getSelectedProvince(): string | null;
  setHintPlot(hintPlot: string | { x: number; y: number } | null): void;
  getHintPlot(): string | { x: number; y: number } | null;
  zoomIn(): void;
  zoomOut(): void;
  resetView(): void;
  getBand(): CameraBand;
  setBand(band: CameraBand): void;
  onBandChange(cb: (band: CameraBand) => void): void;
}

// -------------------------------------------------------------
// Main Map Renderer Factory (Two-Band Camera: Hold vs Board)
// -------------------------------------------------------------
/** Board march paint options: the unit label layer shows ETAs, so the meeples skip their own pills. */
const BOARD_MARCH_PAINT = { etaBadges: false } as const;

export type { BoardUnitLabel, BoardUnitLabelKind, BoardMarchPaintOptions, BoardUnitLabelOptions } from "./tokens.js";

export async function createMapRenderer(canvas: HTMLCanvasElement): Promise<MapRenderer> {
  const app = new Application();
  canvas.style.width = "100%";
  canvas.style.height = "auto";
  await app.init({
    canvas,
    width: CANVAS_W,
    height: CANVAS_H,
    backgroundColor: 0x0a0c10,
    antialias: false,
    resolution: window.devicePixelRatio || 1,
    autoDensity: true,
  });
  canvas.style.width = "100%";
  canvas.style.height = "auto";

  // Root containers
  // 1. worldContainer: scales with zoom and translates with pan
  const worldContainer = new Container();
  app.stage.addChild(worldContainer);

  // 2. Viewport mask: cleanly clips the diorama inside the wooden tabletop rim
  const boardMask = new Graphics();
  boardMask.rect(RIM_SIZE, RIM_SIZE, CANVAS_W - 2 * RIM_SIZE, CANVAS_H - 2 * RIM_SIZE);
  boardMask.fill({ color: 0xffffff });
  app.stage.addChild(boardMask);
  worldContainer.mask = boardMask;

  // Two camera bands inside worldContainer:
  // Band 1: Hold Container (16x10 isometric turf, buildings, walkers, fog, particles)
  const holdContainer = new Container();
  worldContainer.addChild(holdContainer);

  // Band 2: Board Container (8x6 tabletop province tokens, routes, march pawns)
  const boardContainer = new Container();
  boardContainer.visible = false;
  worldContainer.addChild(boardContainer);

  // Hold layers inside holdContainer
  const groundLayer = new Graphics();
  holdContainer.addChild(groundLayer);

  const rimGapLayer = new Graphics();
  rimGapLayer.eventMode = "none";
  holdContainer.addChild(rimGapLayer);

  const plotStakesLayer = new Graphics();
  plotStakesLayer.eventMode = "none";
  holdContainer.addChild(plotStakesLayer);

  const entitiesLayer = new Container();
  entitiesLayer.sortableChildren = true;
  entitiesLayer.eventMode = "none";
  holdContainer.addChild(entitiesLayer);

  const fogLayer = new Graphics();
  fogLayer.eventMode = "none";
  holdContainer.addChild(fogLayer);

  const ambientOverlay = new Graphics();
  ambientOverlay.eventMode = "none";
  holdContainer.addChild(ambientOverlay);

  const particlesGraphic = new Graphics();
  particlesGraphic.eventMode = "none";
  holdContainer.addChild(particlesGraphic);

  const hoverGraphic = new Graphics();
  hoverGraphic.eventMode = "none";
  hoverGraphic.poly([
    0, -HALF_H,
    HALF_W, 0,
    0, HALF_H,
    -HALF_W, 0,
  ]);
  hoverGraphic.stroke({ width: 1.8, color: 0xfef08a, alpha: 0.85 });
  hoverGraphic.fill({ color: 0xffffff, alpha: 0.12 });
  hoverGraphic.visible = false;
  holdContainer.addChild(hoverGraphic);

  // Board layers inside boardContainer
  const boardBackdropLayer = new Graphics();
  boardBackdropLayer.eventMode = "none";
  boardContainer.addChild(boardBackdropLayer);

  // Cached static tile layer (terrain, height faces, fog veil): only repaints when camera band or seen/unseen set changes
  const boardStaticTilesLayer = new Graphics();
  boardStaticTilesLayer.eventMode = "none";
  boardContainer.addChild(boardStaticTilesLayer);
  const boardStaticCache = createBoardStaticLayerCache(boardStaticTilesLayer);

  // Roads + paths between neighbouring provinces. Just ABOVE the static terrain + fog veil,
  // BELOW province marks, fog edge, weather, marches, keeps, piles, camps, select rim and hover.
  // Ink underlay + pale bed keep them readable through all of those. Repaints with the static key.
  const boardRoadsLayer = new Graphics();
  boardRoadsLayer.eventMode = "none";
  boardContainer.addChild(boardRoadsLayer);

  // Living road traffic & dust layer: sits right on top of the road bed,
  // below marks, fog edge, weather, marches, keeps, piles, camps, select rim and hover.
  const boardRoadsTrafficLayer = new Graphics();
  boardRoadsTrafficLayer.eventMode = "none";
  boardContainer.addChild(boardRoadsTrafficLayer);

  // Static tiles + fog edge repaint together, only when the seen set or layout changes.
  function updateBoardStatic(state: GameState | null): void {
    boardStaticCache.update(state, currentBand, visuals);
    if (currentBand !== "board" || !state) return;
    const key = computeBoardStaticCacheKey(state, "board");
    if (key === boardFogEdgeKey) return;
    boardFogEdgeKey = key;
    paintBoardFogEdge(boardFogEdgeLayer, state);
    paintBoardRoads(boardRoadsLayer, state);
    paintBoardRoadTraffic(boardRoadsTrafficLayer, state, phase);
  }

  // Dynamic token/mark layer (moving marks, ruins, rims, status marks): redraws every frame. Keeps, piles and camps have their own layers.
  const boardProvincesLayer = new Graphics();
  boardProvincesLayer.eventMode = "none";
  boardContainer.addChild(boardProvincesLayer);

  // Steady fog edge where seen meets unseen. Above the fog veil and tokens;
  // BELOW marches, weather, node piles, outpost / camp marks, the select rim and hover.
  const boardFogEdgeLayer = new Graphics();
  boardFogEdgeLayer.eventMode = "none";
  boardContainer.addChild(boardFogEdgeLayer);
  let boardFogEdgeKey: string | null = null;

  const boardWeatherGraphic = new Graphics();
  boardWeatherGraphic.eventMode = "none";
  boardContainer.addChild(boardWeatherGraphic);

  // March routes + meeples sit ABOVE the fog edge and weather so rain, snow, storm dim
  // and the fog line never hide a column. Piles, camps, select rim and hover stay on top.
  const boardRoutesLayer = new Graphics();
  boardRoutesLayer.eventMode = "none";
  boardContainer.addChild(boardRoutesLayer);

  // Miniature keeps (ink plinth + owner rim) sit ABOVE the fog edge, weather and march
  // routes so rain, snow, storm dim, the fog line and route lines never hide a hold.
  // March meeples, piles, camps, select rim and hover stay on top.
  const boardKeepsLayer = new Graphics();
  boardKeepsLayer.eventMode = "none";
  boardContainer.addChild(boardKeepsLayer);

  const boardPawnsLayer = new Graphics();
  boardPawnsLayer.eventMode = "none";
  boardContainer.addChild(boardPawnsLayer);

  // Node stock piles (+ stock badges) sit ABOVE weather + the static fog veil so rain,
  // snow, storm dim and sun/moon glow never wash them out. Select rim + hover stay on top.
  const boardNodePilesLayer = new Graphics();
  boardNodePilesLayer.eventMode = "none";
  boardContainer.addChild(boardNodePilesLayer);

  // Outpost flag + rival camp marks sit ABOVE weather + the static fog veil (with the
  // node piles) so rain, snow, storm dim and sun/moon glow never wash them out.
  const boardOutpostMarksLayer = new Graphics();
  boardOutpostMarksLayer.eventMode = "none";
  boardContainer.addChild(boardOutpostMarksLayer);

  // Selected-province rim sits ABOVE weather + the static fog veil so rain, snow,
  // storm dim and sun/moon glow never wash it out. Hover highlight stays on top.
  const boardSelectionLayer = new Graphics();
  boardSelectionLayer.eventMode = "none";
  boardSelectionLayer.visible = false;
  boardContainer.addChild(boardSelectionLayer);

  const boardHighlightLayer = new Graphics();
  boardHighlightLayer.eventMode = "none";
  boardHighlightLayer.visible = false;
  boardContainer.addChild(boardHighlightLayer);

  // Effect + status marks (clash, incoming, trail, season, garrison, scout, gather, owner,
  // hold, building, staffed, fog edge). Each sits on a steady ink plinth with a kind rim.
  // ABOVE weather, fog edge, roads, marches, keeps, meeples, piles, camps, the select rim and
  // hover so none of them hide a mark; BELOW the unit labels. Repaints with the outpost marks.
  const boardStatusMarksLayer = new Graphics();
  boardStatusMarksLayer.eventMode = "none";
  boardContainer.addChild(boardStatusMarksLayer);

  // Weather + season almanac plaque (top-left board corner, off the diamond). Steady ink
  // plaque with a season rim: weather (sun/moon when clear) over the season pip. ABOVE
  // weather, fog, roads, marches, keeps, units, piles, camps, effects, the select rim and
  // hover so none of them can cover it; repaints with the board weather every frame.
  const boardAlmanacLayer = new Graphics();
  boardAlmanacLayer.eventMode = "none";
  boardContainer.addChild(boardAlmanacLayer);

  // Unit + march labels (count, power, ETA). TOP of the board: above weather, fog,
  // roads, marches, keeps, piles, camps, the select rim and hover, so nothing covers them.
  // Repaints every frame next to the marches; the meeples' own ETA pills are off on the board.
  const boardUnitLabelsLayer = new Graphics();
  boardUnitLabelsLayer.eventMode = "none";
  boardContainer.addChild(boardUnitLabelsLayer);

  // Province hover tooltip (stock, owner, status). The VERY TOP board layer: above
  // weather, fog, roads, marches, keeps, units, piles, camps, effects, the select rim,
  // the hover rim, the almanac and the unit labels, so nothing can cover the card.
  const boardHoverTipLayer = new Graphics();
  boardHoverTipLayer.eventMode = "none";
  boardHoverTipLayer.visible = false;
  boardContainer.addChild(boardHoverTipLayer);

  function renderBoardHoverTip(state: GameState | null): void {
    if (currentBand !== "board" || !hoveredProvinceCoord || !state) {
      boardHoverTipLayer.clear();
      boardHoverTipLayer.visible = false;
      return;
    }
    boardHoverTipLayer.visible = true;
    paintBoardHoverTooltip(boardHoverTipLayer, state, hoveredProvinceCoord);
  }

  // 3. Tabletop Hardwood Rim (rendered on top of world and mask)
  const tableRimLayer = new Graphics();
  tableRimLayer.eventMode = "none";
  app.stage.addChild(tableRimLayer);
  paintTableRim(tableRimLayer);

  // State management
  const buildingGraphics = new Map<string, Graphics>();
  let lastState: GameState | null = null;
  let clickCb: ((x: number, y: number) => void) | null = null;
  let provinceClickCb: ((provinceId: string) => void) | null = null;
  let bandChangeCb: ((band: CameraBand) => void) | null = null;
  let phase = 0;
  let currentSeasonName = "Spring";
  let currentHolidayId = "none";
  let visuals = getThemeVisuals(currentSeasonName, currentHolidayId);
  let hoveredProvinceCoord: { bx: number; by: number } | null = null;
  let selectedProvinceCoord: { bx: number; by: number } | null = null;
  let selectedProvinceId: string | null = null;
  let currentHintPlot: string | { x: number; y: number } | null = null;

  function setHintPlot(hintPlot: string | { x: number; y: number } | null): void {
    currentHintPlot = hintPlot;
    if (lastState && currentBand === "hold") {
      paintEmptyPlotStakes(plotStakesLayer, lastState, phase, visuals, false, currentHintPlot);
    }
  }

  function getHintPlot(): string | { x: number; y: number } | null {
    return currentHintPlot;
  }

  const onHintPlotChange = (ev: Event) => {
    const custom = ev as CustomEvent<string | { x: number; y: number } | null>;
    setHintPlot(custom.detail);
  };
  window.addEventListener("sc-hint-plot-change", onHintPlotChange);

  function renderBoardSelection(state: GameState | null): void {
    if (!selectedProvinceCoord || !state) {
      boardSelectionLayer.clear();
      boardSelectionLayer.visible = false;
      return;
    }
    boardSelectionLayer.clear();
    boardSelectionLayer.visible = true;
    paintBoardSelectionRim(boardSelectionLayer, selectedProvinceCoord.bx, selectedProvinceCoord.by, state, phase);
  }

  // Zoom & Pan State (two zoom bands: Hold vs Board)
  let zoom = HOLD_DEFAULT_ZOOM;
  let panX = 0;
  let panY = 0;
  let currentBand: CameraBand = "hold";

  // Readability: unit labels read the board zoom (never write it) so zoomed-out views can
  // drop the seconds on non-critical labels. Camera math and hit-testing are unchanged.
  function boardLabelOptions(): BoardUnitLabelOptions {
    return { zoomRatio: zoom / BOARD_DEFAULT_ZOOM };
  }

  function updateBand(nextBand: CameraBand): void {
    if (currentBand !== nextBand) {
      currentBand = nextBand;
      updateBoardStatic(lastState);
      if (currentBand === "board" && lastState) {
        paintBoardRoadTraffic(boardRoadsTrafficLayer, lastState, phase);
        paintBoardDynamicTokens(boardProvincesLayer, lastState, phase, selectedProvinceId, visuals);
        paintBoardNodePiles(boardNodePilesLayer, lastState, phase);
        paintBoardOutpostMarks(boardOutpostMarksLayer, lastState, phase);
        paintBoardStatusMarks(boardStatusMarksLayer, lastState, phase);
        paintBoardKeeps(boardKeepsLayer, lastState, phase);
        paintBoardMarches(boardRoutesLayer, boardPawnsLayer, lastState, phase, BOARD_MARCH_PAINT);
        paintBoardUnitLabels(boardUnitLabelsLayer, lastState, boardLabelOptions());
        renderBoardSelection(lastState);
        updateBoardWeather(phase);
      }
      bandChangeCb?.(currentBand);
      window.dispatchEvent(new CustomEvent("sc-camera-band-change", { detail: currentBand }));
    }
  }

  function applyTransform(): void {
    // The band is explicit state; zoom never picks it.
    zoom = clampZoomForBand(zoom, currentBand);

    if (currentBand === "hold") {
      holdContainer.visible = true;
      boardContainer.visible = false;
      holdContainer.scale.set(zoom);
      holdContainer.position.set(panX, panY);
    } else {
      holdContainer.visible = false;
      boardContainer.visible = true;
      const fit = boardCameraFit();
      const zoomRatio = zoom / BOARD_DEFAULT_ZOOM;
      const boardScale = zoomRatio * fit.scale;
      const boardOriginX = panX + CANVAS_W / 2 + zoomRatio * (fit.offsetX - CANVAS_W / 2);
      const boardOriginY = panY + CANVAS_H / 2 + zoomRatio * (fit.offsetY - CANVAS_H / 2);
      boardContainer.scale.set(boardScale);
      boardContainer.position.set(boardOriginX, boardOriginY);
      // Let DOM overlays (BoardLiving SVG) follow the live board camera instead of floating at the default fit.
      if (typeof window !== "undefined" && typeof window.dispatchEvent === "function") {
        window.dispatchEvent(new CustomEvent("sc-board-camera", { detail: { zoomRatio, panX, panY } }));
      }
    }
  }
  applyTransform();

  function setZoomCentered(newZoom: number, cx: number, cy: number): void {
    const clamped = clampZoomForBand(newZoom, currentBand);
    if (Math.abs(clamped - zoom) < 0.001) return;
    const wx = (cx - panX) / zoom;
    const wy = (cy - panY) / zoom;
    zoom = clamped;
    panX = cx - wx * zoom;
    panY = cy - wy * zoom;

    const maxPanX = CANVAS_W * 0.85;
    const maxPanY = CANVAS_H * 0.85;
    panX = Math.max(-maxPanX, Math.min(maxPanX, panX));
    panY = Math.max(-maxPanY, Math.min(maxPanY, panY));
    applyTransform();
  }

  function setBand(targetBand: CameraBand): void {
    updateBand(targetBand);
    if (targetBand === "hold") {
      zoom = HOLD_DEFAULT_ZOOM;
      panX = 0;
      panY = 0;
    } else {
      zoom = BOARD_DEFAULT_ZOOM;
      panX = 0;
      panY = 0;
    }
    applyTransform();
  }

  // Paint ground and board backdrop initially
  paintIsometricGround(groundLayer, visuals);
  paintMissingRimSegments(rimGapLayer, lastState, phase, visuals);
  paintEmptyPlotStakes(plotStakesLayer, lastState, phase, visuals, false, currentHintPlot);
  paintBoardBackdrop(boardBackdropLayer, visuals);

  // Living Walkers presentation pool (8 citizens)
  const WALKERS_COUNT = 8;
  const walkers: Walker[] = [];
  for (let i = 0; i < WALKERS_COUNT; i++) {
    const w = createWalker(i, 7 + (i % 3), 4 + Math.floor(i / 3));
    walkers.push(w);
    entitiesLayer.addChild(w.graphics);
  }

  // Drifting Fog banks for All Hallows
  const FOG_COUNT = 8;
  const fogBanks = Array.from({ length: FOG_COUNT }, (_, i) => ({
    x: 80 + (i * 55) % 400,
    y: 60 + (i * 38) % 240,
    vx: 0.12 + (i % 3) * 0.05,
    vy: 0.04 + (i % 2) * 0.03,
    rx: 40 + (i % 4) * 12,
    ry: 18 + (i % 3) * 6,
    alpha: 0.14 + (i % 3) * 0.05,
    phase: i * 1.2,
  }));

  // Weather precipitation particle pools (rain in autumn-ish wet seasons, snow in winter, clear otherwise)
  const PARTICLE_COUNT = 32;
  const particles = createWeatherParticles(PARTICLE_COUNT, CANVAS_W, CANVAS_H);
  const boardParticles = createWeatherParticles(PARTICLE_COUNT, CANVAS_W, CANVAS_H);

  app.canvas.style.cursor = "grab";

  // Coordinate Conversion with Zoom & Pan inversion
  function getCanvasCoords(ev: PointerEvent | MouseEvent): { px: number; py: number } {
    const rect = app.canvas.getBoundingClientRect();
    const scaleX = CANVAS_W / rect.width;
    const scaleY = CANVAS_H / rect.height;
    return {
      px: (ev.clientX - rect.left) * scaleX,
      py: (ev.clientY - rect.top) * scaleY,
    };
  }

  function getWorldCoords(ev: PointerEvent | MouseEvent): { wx: number; wy: number } {
    const { px, py } = getCanvasCoords(ev);
    return {
      wx: (px - panX) / zoom,
      wy: (py - panY) / zoom,
    };
  }

  function getGridFromEvent(ev: PointerEvent | MouseEvent): { gx: number; gy: number } {
    const { wx, wy } = getWorldCoords(ev);
    return worldToGrid(wx, wy);
  }

  function getBoardCoords(ev: PointerEvent | MouseEvent): { bx: number; by: number } {
    const { px, py } = getCanvasCoords(ev);
    const fit = boardCameraFit();
    const zoomRatio = zoom / BOARD_DEFAULT_ZOOM;
    const boardScale = zoomRatio * fit.scale;
    const boardOriginX = panX + CANVAS_W / 2 + zoomRatio * (fit.offsetX - CANVAS_W / 2);
    const boardOriginY = panY + CANVAS_H / 2 + zoomRatio * (fit.offsetY - CANVAS_H / 2);
    return {
      bx: (px - boardOriginX) / boardScale,
      by: (py - boardOriginY) / boardScale,
    };
  }

  // Pointer drag panning and click detection
  let isDragging = false;
  let dragStartX = 0;
  let dragStartY = 0;
  let initialPanX = 0;
  let initialPanY = 0;
  let dragMoved = 0;

  app.canvas.addEventListener("pointerdown", (ev) => {
    isDragging = true;
    app.canvas.style.cursor = "grabbing";
    dragStartX = ev.clientX;
    dragStartY = ev.clientY;
    initialPanX = panX;
    initialPanY = panY;
    dragMoved = 0;
  });

  app.canvas.addEventListener("pointermove", (ev) => {
    const { px, py } = getCanvasCoords(ev);

    if (isDragging) {
      const dx = (ev.clientX - dragStartX) * (CANVAS_W / app.canvas.clientWidth);
      const dy = (ev.clientY - dragStartY) * (CANVAS_H / app.canvas.clientHeight);
      dragMoved += Math.hypot(dx, dy);
      const maxPanX = CANVAS_W * 0.85;
      const maxPanY = CANVAS_H * 0.85;
      panX = Math.max(-maxPanX, Math.min(maxPanX, initialPanX + dx));
      panY = Math.max(-maxPanY, Math.min(maxPanY, initialPanY + dy));
      applyTransform();
    }

    if (currentBand === "hold") {
      boardHighlightLayer.visible = false;
      if (hoveredProvinceCoord) {
        hoveredProvinceCoord = null;
        renderBoardHoverTip(null);
      }
      const { gx, gy } = getGridFromEvent(ev);
      if (
        px >= RIM_SIZE && px <= CANVAS_W - RIM_SIZE &&
        py >= RIM_SIZE && py <= CANVAS_H - RIM_SIZE &&
        gx >= 0 && gy >= 0 && gx < GRID_W && gy < GRID_H
      ) {
        const { wx, wy } = gridToWorld(gx, gy);
        hoverGraphic.visible = true;
        hoverGraphic.x = wx;
        hoverGraphic.y = wy;
      } else {
        hoverGraphic.visible = false;
      }
    } else {
      hoverGraphic.visible = false;
      const { bx, by } = getBoardCoords(ev);
      const hit = hitTestProvince(bx, by);
      if (
        hit &&
        px >= RIM_SIZE && px <= CANVAS_W - RIM_SIZE &&
        py >= RIM_SIZE && py <= CANVAS_H - RIM_SIZE
      ) {
        hoveredProvinceCoord = hit;
        boardHighlightLayer.visible = true;
        paintBoardHighlight(boardHighlightLayer, hit.bx, hit.by, lastState, phase, selectedProvinceId);
        renderBoardHoverTip(lastState);
      } else {
        hoveredProvinceCoord = null;
        boardHighlightLayer.visible = false;
        renderBoardHoverTip(null);
      }
    }
  });

  window.addEventListener("pointerup", (ev) => {
    if (!isDragging) return;
    isDragging = false;
    app.canvas.style.cursor = "grab";

    if (dragMoved < 6) {
      const { px, py } = getCanvasCoords(ev);
      if (
        px >= RIM_SIZE && px <= CANVAS_W - RIM_SIZE &&
        py >= RIM_SIZE && py <= CANVAS_H - RIM_SIZE
      ) {
        if (currentBand === "hold" && clickCb) {
          const { gx, gy } = getGridFromEvent(ev);
          if (gx >= 0 && gy >= 0 && gx < GRID_W && gy < GRID_H) {
            clickCb(gx, gy);
          }
        } else if (currentBand === "board" && lastState) {
          const { bx, by } = getBoardCoords(ev);
          const hit = hitTestProvince(bx, by);
          if (hit) {
            const p = lastState.board?.provinces?.find((pr) => pr.x === hit.bx && pr.y === hit.by);
            if (p) {
              selectedProvinceId = p.id;
              selectedProvinceCoord = { bx: p.x, by: p.y };
              renderBoardSelection(lastState);
              if (provinceClickCb) {
                provinceClickCb(p.id);
              }
            }
          }
        }
      }
    }
  });

  app.canvas.addEventListener("pointerleave", () => {
    hoverGraphic.visible = false;
    boardHighlightLayer.visible = false;
    hoveredProvinceCoord = null;
    renderBoardHoverTip(null);
  });

  // Mouse wheel zoom centered at cursor
  app.canvas.addEventListener("wheel", (ev) => {
    ev.preventDefault();
    const { px, py } = getCanvasCoords(ev);
    const zoomDelta = ev.deltaY < 0 ? 1.15 : 0.87;
    setZoomCentered(zoom * zoomDelta, px, py);
  }, { passive: false });

  function updateWalkers(dt: number, state: GameState | null): void {
    const isTired = isFoodStoresEmptyOrLow(state ?? lastState);
    const playerWorkers = state?.citizens?.filter(
      (c) => c.realmId === "player" && c.tile != null
    ) ?? [];
    const playerMilitia = state?.units?.find(
      (u) => u.realmId === "player" && u.typeId === "militia" && (u.armyId == null)
    );
    const hasHomeMilitia = Boolean(playerMilitia && Number(playerMilitia.count) > 0);

    for (const w of walkers) {
      const isMilitiaSlot = hasHomeMilitia && (playerWorkers.length === 0 || w.id % 2 === 0);
      if (isMilitiaSlot) {
        w.role = "militia";
        w.tool = undefined;
      } else if (playerWorkers.length > 0) {
        const worker = playerWorkers[w.id % playerWorkers.length];
        w.role = roleForCitizenJob(worker.job);
        const b = state?.buildings?.find(
          (bld) => bld.x === worker.tile!.x && bld.y === worker.tile!.y
        );
        w.tool = toolForCitizen(worker.job, b?.typeId, w.id);
      }

      if (w.state === "idle") {
        w.idleTime -= dt;
        w.idlePhase += dt;
        if (w.idleTime <= 0) {
          pickDestination(w, state);
        }
      } else {
        const dx = w.targetX - w.x;
        const dy = w.targetY - w.y;
        const dist = Math.sqrt(dx * dx + dy * dy);

        if (dist < 0.08) {
          w.x = w.targetX;
          w.y = w.targetY;
          w.state = "idle";
          w.idleTime = 2 + Math.random() * 4;
        } else {
          const move = (w.speed * dt) / Math.max(0.1, dist);
          w.x += dx * move;
          w.y += dy * move;
          w.facing = dx >= 0 ? 1 : -1;
          w.walkDist += move * 12;
        }
      }

      let frame: 0 | 1 | 2 = 0;
      if (w.state === "walking") {
        const cycle = Math.floor(w.walkDist) % 4;
        if (cycle === 1) frame = 1;
        else if (cycle === 3) frame = 2;
        else frame = 0;
      }

      const { wx, wy } = gridToWorld(w.x, w.y);
      w.graphics.x = wx;
      w.graphics.y = wy;
      w.graphics.zIndex = Math.floor((w.x + w.y) * 100) + 40;

      const cultId = lastState && sim.playerCultureId ? sim.playerCultureId(lastState) : undefined;
      drawWalkerFrame(w.graphics, w.role, w.facing, frame, cultId, w.tool, isTired);
    }
  }

  function updateFog(t: number): void {
    fogLayer.clear();
    const dec = visuals.decorations;

    let outerColor = 0x3b244d;
    let innerColor = 0x241433;
    let alphaMult = 1.0;

    if (dec === "halloween") {
      outerColor = 0x3b244d;
      innerColor = 0x241433;
      alphaMult = 1.0;
    } else if (dec === "midwinter") {
      outerColor = 0xbae6fd;
      innerColor = 0xe0f2fe;
      alphaMult = 1.15;
    } else if (dec === "easter") {
      outerColor = 0xf3e8ff;
      innerColor = 0xfdf4ff;
      alphaMult = 0.85;
    } else if (dec === "harvest") {
      outerColor = 0x78350f;
      innerColor = 0x92400e;
      alphaMult = 0.95;
    } else if (dec === "midsummer") {
      outerColor = 0xfde047;
      innerColor = 0xfef08a;
      alphaMult = 0.75;
    } else if (dec === "spring") {
      outerColor = 0xdcfce7;
      innerColor = 0xf0fdf4;
      alphaMult = 0.50;
    } else if (dec === "summer") {
      outerColor = 0xfef9c3;
      innerColor = 0xfef08a;
      alphaMult = 0.40;
    } else if (dec === "autumn") {
      outerColor = 0x78350f;
      innerColor = 0xb45309;
      alphaMult = 0.60;
    } else if (dec === "winter") {
      outerColor = 0xe2e8f0;
      innerColor = 0xf1f5f9;
      alphaMult = 0.70;
    } else {
      return;
    }

    for (const f of fogBanks) {
      f.x += f.vx;
      f.y += f.vy;
      if (f.x > CANVAS_W + 50) f.x = -50;
      if (f.y > CANVAS_H + 30) f.y = -30;

      const pulse = Math.sin(t + f.phase) * 0.08 + 1.0;
      fogLayer.ellipse(f.x, f.y, f.rx * pulse, f.ry * pulse);
      fogLayer.fill({ color: outerColor, alpha: f.alpha * alphaMult });
      fogLayer.ellipse(f.x + 4, f.y - 2, f.rx * 0.65 * pulse, f.ry * 0.6 * pulse);
      fogLayer.fill({ color: innerColor, alpha: f.alpha * 0.7 * alphaMult });
    }
  }

  function updateParticles(t: number): void {
    if (lastState) {
      drawAtmosphere(lastState, particlesGraphic, t, CANVAS_W, CANVAS_H);
    } else {
      const weather = resolveWeatherFromState(lastState, visuals);
      paintWeatherParticles(particlesGraphic, weather, particles, t, CANVAS_W, CANVAS_H);
    }
  }

  function updateBoardWeather(t: number): void {
    drawBoardWeather(lastState, boardWeatherGraphic, t, CANVAS_W, CANVAS_H, selectedProvinceId);
    paintBoardAlmanac(boardAlmanacLayer, lastState, t);
  }

  function paintAmbientLighting(): void {
    ambientOverlay.clear();
    if (visuals.tintAlpha > 0) {
      ambientOverlay.rect(-CANVAS_W, -CANVAS_H, CANVAS_W * 3, CANVAS_H * 3);
      ambientOverlay.fill({ color: visuals.tintColor, alpha: visuals.tintAlpha });
    }
  }

  function paintBuildings(state: GameState, t: number): void {
    const seen = new Set<string>();
    const rimForts = listRimFortsPresentation(state);
    const rimFortMap = new Map<number, RimFort>();
    for (const f of rimForts) {
      rimFortMap.set(rimWalkIndex(f.x, f.y), f);
    }

    const cultId = state && sim.playerCultureId ? sim.playerCultureId(state) : undefined;
    const wallStatus = getWallHpStatus(state);
    const isWallLow = wallStatus.hasWallHp && wallStatus.isLow;
    const isRingClosed = isWallRingClosed(state);
    const hasPeople = holdHasPeople(state);
    const isBreached = isHoldBreached(state);
    const isFull = isHoldFull(state);
    const buildingOptions = {
      isWallLow,
      wallHpRatio: wallStatus.ratio,
      isRingClosed,
      state,
      hasPeople,
      isBreached,
      breached: isBreached,
      isFull,
      isHoldFull: isFull,
      isPacked: isFull,
      hasFreeBed: !isFull,
    };

    for (const b of state.buildings) {
      seen.add(b.id);
      let g = buildingGraphics.get(b.id);
      if (!g) {
        g = new Graphics();
        g.eventMode = "none";
        buildingGraphics.set(b.id, g);
        entitiesLayer.addChild(g);
      }

      const complete = b.completesAtTick === null;
      const gx = ((b.x % GRID_W) + GRID_W) % GRID_W;
      const gy = ((b.y % GRID_H) + GRID_H) % GRID_H;
      const { wx, wy } = gridToWorld(gx, gy);

      g.x = wx;
      g.y = wy;
      g.zIndex = Math.floor((gx + gy) * 100) + 50;

      let rimNeighbors: RimNeighbors | undefined;
      if (isRimTile(gx, gy) && (b.typeId === "walls" || b.typeId === "gate")) {
        const idx = rimWalkIndex(gx, gy);
        const prevIdx = (idx - 1 + 48) % 48;
        const nextIdx = (idx + 1) % 48;
        const prevFort = rimFortMap.get(prevIdx);
        const nextFort = rimFortMap.get(nextIdx);
        rimNeighbors = {
          hasPrev: prevFort != null,
          hasNext: nextFort != null,
          prevKind: prevFort?.kind,
          nextKind: nextFort?.kind,
        };
      }

      const bRealm = b.realmId || "player";
      const bCultId = (bRealm !== "player" && sim.cultureOfRealm)
        ? sim.cultureOfRealm(state, bRealm)
        : cultId;
      const bHasPeople = holdHasPeople(state, bRealm);
      const bIsStaffed = isBuildingStaffed(state, b, gx, gy);
      const bIsBreached = isHoldBreached(state, buildingOptions, bRealm);
      const bIsFull = isHoldFull(state, buildingOptions, bRealm);
      const bOptions = bRealm !== "player"
        ? { ...buildingOptions, hasPeople: bHasPeople, isStaffed: bIsStaffed, hasWorker: bIsStaffed, isBreached: bIsBreached, breached: bIsBreached, isFull: bIsFull, isHoldFull: bIsFull, isPacked: bIsFull, hasFreeBed: !bIsFull }
        : { ...buildingOptions, isStaffed: bIsStaffed, hasWorker: bIsStaffed, isBreached: bIsBreached, breached: bIsBreached, isFull: bIsFull, isHoldFull: bIsFull, isPacked: bIsFull, hasFreeBed: !bIsFull };

      drawIsometricBuilding(
        g,
        b.typeId,
        b.level,
        complete,
        t + gx * 0.35,
        visuals,
        gx,
        gy,
        rimNeighbors,
        bCultId,
        bOptions
      );
    }

    for (const [id, g] of buildingGraphics) {
      if (!seen.has(id)) {
        entitiesLayer.removeChild(g);
        g.destroy();
        buildingGraphics.delete(id);
      }
    }
  }

  function sync(
    state: GameState,
    selectId?: string | null,
    hintPlot?: string | { x: number; y: number } | null
  ): void {
    lastState = state;
    if (selectId !== undefined) {
      selectedProvinceId = selectId;
    }
    if (hintPlot !== undefined) {
      currentHintPlot = hintPlot;
    }
    if (selectedProvinceId && state.board?.provinces) {
      const p = state.board.provinces.find((pr) => pr.id === selectedProvinceId);
      selectedProvinceCoord = p ? { bx: p.x, by: p.y } : null;
    }
    const season = currentSeason(state);
    if (season !== currentSeasonName) {
      currentSeasonName = season;
      visuals = getThemeVisuals(currentSeasonName, currentHolidayId);
      boardStaticCache.invalidate();
      paintIsometricGround(groundLayer, visuals);
      paintAmbientLighting();
      paintBoardBackdrop(boardBackdropLayer, visuals);
    }
    paintMissingRimSegments(rimGapLayer, state, phase, visuals);
    paintEmptyPlotStakes(plotStakesLayer, state, phase, visuals, false, currentHintPlot);
    paintBuildings(state, phase);
    updateBoardStatic(state);
    if (currentBand === "board") {
      paintBoardRoadTraffic(boardRoadsTrafficLayer, state, phase);
      paintBoardDynamicTokens(boardProvincesLayer, state, phase, selectedProvinceId, visuals);
      paintBoardNodePiles(boardNodePilesLayer, state, phase);
      paintBoardOutpostMarks(boardOutpostMarksLayer, state, phase);
      paintBoardStatusMarks(boardStatusMarksLayer, state, phase);
      paintBoardKeeps(boardKeepsLayer, state, phase);
      paintBoardMarches(boardRoutesLayer, boardPawnsLayer, state, phase, BOARD_MARCH_PAINT);
      paintBoardUnitLabels(boardUnitLabelsLayer, state, boardLabelOptions());
      renderBoardSelection(state);
      updateBoardWeather(phase);
      if (hoveredProvinceCoord) {
        paintBoardHighlight(boardHighlightLayer, hoveredProvinceCoord.bx, hoveredProvinceCoord.by, state, phase, selectedProvinceId);
      }
      renderBoardHoverTip(state);
    }
  }

  function setTheme(themeId: string, holidayId: string): void {
    currentHolidayId = holidayId;
    visuals = getThemeVisuals(currentSeasonName, holidayId);
    boardStaticCache.invalidate();
    paintIsometricGround(groundLayer, visuals);
    paintAmbientLighting();
    paintBoardBackdrop(boardBackdropLayer, visuals);
    updateParticles(phase);
    updateBoardWeather(phase);
    if (lastState) {
      paintMissingRimSegments(rimGapLayer, lastState, phase, visuals);
      paintEmptyPlotStakes(plotStakesLayer, lastState, phase, visuals, false, currentHintPlot);
      paintBuildings(lastState, phase);
      updateBoardStatic(lastState);
      if (currentBand === "board") {
        paintBoardDynamicTokens(boardProvincesLayer, lastState, phase, selectedProvinceId, visuals);
        paintBoardNodePiles(boardNodePilesLayer, lastState, phase);
        paintBoardOutpostMarks(boardOutpostMarksLayer, lastState, phase);
        paintBoardStatusMarks(boardStatusMarksLayer, lastState, phase);
        paintBoardKeeps(boardKeepsLayer, lastState, phase);
        paintBoardMarches(boardRoutesLayer, boardPawnsLayer, lastState, phase, BOARD_MARCH_PAINT);
        paintBoardUnitLabels(boardUnitLabelsLayer, lastState, boardLabelOptions());
        renderBoardSelection(lastState);
      }
    }
  }

  let lastTickTime = performance.now();

  app.ticker.add(() => {
    const now = performance.now();
    const dt = Math.min(0.1, (now - lastTickTime) / 1000);
    lastTickTime = now;

    phase += dt * 2.5;

    if (currentBand === "hold") {
      updateWalkers(dt, lastState);
      updateFog(phase);
      updateParticles(phase);
      if (lastState) {
        paintBuildings(lastState, phase);
        paintMissingRimSegments(rimGapLayer, lastState, phase, visuals);
        paintEmptyPlotStakes(plotStakesLayer, lastState, phase, visuals, false, currentHintPlot);
      }
    } else {
      updateBoardWeather(phase);
      if (lastState) {
        updateBoardStatic(lastState);
        paintBoardRoadTraffic(boardRoadsTrafficLayer, lastState, phase);
        paintBoardDynamicTokens(boardProvincesLayer, lastState, phase, selectedProvinceId, visuals);
        paintBoardNodePiles(boardNodePilesLayer, lastState, phase);
        paintBoardOutpostMarks(boardOutpostMarksLayer, lastState, phase);
        paintBoardStatusMarks(boardStatusMarksLayer, lastState, phase);
        paintBoardKeeps(boardKeepsLayer, lastState, phase);
        paintBoardMarches(boardRoutesLayer, boardPawnsLayer, lastState, phase, BOARD_MARCH_PAINT);
        paintBoardUnitLabels(boardUnitLabelsLayer, lastState, boardLabelOptions());
        renderBoardSelection(lastState);
        renderBoardHoverTip(lastState);
      }
    }
  });

  return {
    sync,
    setTheme,
    setHintPlot,
    getHintPlot,
    destroy() {
      window.removeEventListener("sc-hint-plot-change", onHintPlotChange);
      app.destroy(true);
      buildingGraphics.clear();
      walkers.length = 0;
    },
    onTileClick(cb) {
      clickCb = cb;
    },
    onProvinceClick(cb) {
      provinceClickCb = cb;
    },
    setSelectedProvince(provinceId: string | null) {
      selectedProvinceId = provinceId;
      if (!provinceId || !lastState?.board?.provinces) {
        selectedProvinceCoord = null;
      } else {
        const p = lastState.board.provinces.find((pr) => pr.id === provinceId);
        selectedProvinceCoord = p ? { bx: p.x, by: p.y } : null;
      }
      renderBoardSelection(lastState);
    },
    getSelectedProvince() {
      return selectedProvinceId;
    },
    zoomIn() {
      setZoomCentered(zoom * 1.25, CANVAS_W / 2, CANVAS_H / 2);
    },
    zoomOut() {
      setZoomCentered(zoom * 0.8, CANVAS_W / 2, CANVAS_H / 2);
    },
    resetView() {
      if (currentBand === "hold") {
        zoom = HOLD_DEFAULT_ZOOM;
      } else {
        zoom = BOARD_DEFAULT_ZOOM;
      }
      panX = 0;
      panY = 0;
      applyTransform();
    },
    getBand() {
      return currentBand;
    },
    setBand(band: CameraBand) {
      setBand(band);
    },
    onBandChange(cb) {
      bandChangeCb = cb;
    },
  };
}

export {
  computeBoardStaticCacheKey,
  paintBoardStaticTiles,
  paintBoardDynamicTokens,
  paintBoardNodePiles,
  paintBoardFogEdge,
  paintBoardRoads,
  drawBoardNodePile,
  drawNodePileInkPlinth,
  isStockPileNode,
  NODE_PILE_INK,
  NODE_PILE_INK_ALPHA,
  NODE_PILE_RIM,
  NODE_PILE_RIM_ALPHA,
  paintBoardOutpostMarks,
  paintBoardStatusMarks,
  listBoardStatusMarks,
  drawBoardStatusPlinth,
  drawBoardStatusEmblem,
  drawBoardStatusLivingEffect,
  boardStatusPlinthRadius,
  BOARD_STATUS_INK,
  BOARD_STATUS_INK_ALPHA,
  BOARD_STATUS_RIM_WIDTH,
  BOARD_STATUS_RIM_ALPHA,
  BOARD_STATUS_PLINTH_R,
  BOARD_STATUS_PLINTH_R_BY_KIND,
  BOARD_STATUS_RIM_COLORS,
  BOARD_STATUS_OFFSETS,
  type BoardStatusMark,
  type BoardStatusMarkKind,
  paintBoardKeeps,
  drawBoardKeep,
  drawBoardKeepPlinth,
  boardKeepRimColor,
  isBoardKeepProvince,
  BOARD_KEEP_INK,
  BOARD_KEEP_INK_ALPHA,
  BOARD_KEEP_PLINTH_RX,
  BOARD_KEEP_PLINTH_RY,
  BOARD_KEEP_PLINTH_DY,
  BOARD_KEEP_RIM_WIDTH,
  BOARD_KEEP_RIM_ALPHA,
  BOARD_KEEP_RIM_COLORS,
  drawBoardOutpostMark,
  drawOutpostMarkPlinth,
  getPostedGarrison,
  OUTPOST_MARK_INK,
  OUTPOST_MARK_INK_ALPHA,
  OUTPOST_MARK_RIM_OUTPOST,
  OUTPOST_MARK_RIM_CAMP,
  OUTPOST_MARK_RIM_ALPHA,
  createBoardStaticLayerCache,
  type BoardStaticLayerCache,
  paintBoardProvinces,
  paintBoardMarches,
  paintBoardUnitLabels,
  listBoardUnitLabels,
  drawBoardUnitLabel,
  boardUnitLabelWidth,
  BOARD_UNIT_LABEL_INK,
  BOARD_UNIT_LABEL_HALO,
  BOARD_UNIT_LABEL_TEXT,
  BOARD_UNIT_LABEL_LIFT,
  BOARD_UNIT_LABEL_H,
  boardMarchRole,
  listMarchChevrons,
  drawMarchPathLine,
  drawMarchMeepleRing,
  drawMarchMeepleAura,
  drawMarchWakeTrail,
  drawPostedGarrisonAura,
  BOARD_MARCH_ROLE_COLORS,
  BOARD_MARCH_INK,
  BOARD_MARCH_INK_ALPHA,
  BOARD_MARCH_INK_WIDTH,
  BOARD_MARCH_LINE_ALPHA,
  BOARD_MARCH_LINE_WIDTH,
  BOARD_MARCH_CHEVRON_SPACING,
  BOARD_MARCH_CHEVRON_SIZE,
  BOARD_MARCH_RING_RX,
  BOARD_MARCH_RING_RY,
  BOARD_MARCH_RING_FILL_ALPHA,
  paintBoardHighlight,
  paintBoardLivingHoverRim,
  BOARD_HOVER_RIM_INK,
  BOARD_HOVER_RIM_INK_ALPHA,
  BOARD_HOVER_RIM_HALO,
  BOARD_HOVER_RIM_PALE,
  BOARD_HOVER_RIM_GOLD,
  BOARD_HOVER_RIM_FOG,
  paintBoardSelectionRim,
  drawBoardSelectionBrackets,
  SELECT_RIM_INK,
  SELECT_RIM_INK_ALPHA,
  SELECT_RIM_INK_WIDTH,
  SELECT_RIM_HALO,
  SELECT_RIM_HALO_ALPHA,
  SELECT_RIM_HALO_WIDTH,
  SELECT_RIM_GOLD,
  SELECT_RIM_GOLD_ALPHA,
  SELECT_RIM_BRACKET_PAD,
  SELECT_RIM_BRACKET_ARM,
  drawMarchEtaBadge,
  MARCH_ETA_GLYPHS_3X5,
  resolveBoardThemeVisuals,
  resolveBoardSeasonTint,
  resolveBoardSeasonWash,
  type BoardSeasonWash,
  drawRealmCrestAboveKeep,
  buildMarchDestinationMap,
  getTileMarchDestination,
  paintBoardDestinationRing,
  resolveWeatherKind,
  resolveWeatherFromState,
  createWeatherParticles,
  paintWeatherParticles,
  resolveGatherLoadInfo,
  drawGatherColumnMeeple,
  isMissingRimSegment,
  listMissingRimSegments,
  drawRimGapMark,
  paintMissingRimSegments,
  drawIsometricBuilding,
  drawMiniatureKeep,
  drawKeepPlayerCulture,
  drawKeepMist,
  drawKeepGlen,
  drawKeepSalt,
  drawKeepFen,
  drawKeepPeak,
  drawRangerMeeple,
  drawBannerMeeple,
  drawOutriderMeeple,
  drawWardenMeeple,
  drawLancerMeeple,
  drawRuinedKeep,
  drawShoreTile,
  drawWoodTile,
  drawPeakTile,
  drawHillRise,
  drawHillTile,
  drawWasteCrag,
  drawWasteTile,
  drawPlainMeadow,
  drawPlainTile,
  drawStockBadge,
  formatStockBadgeText,
  STOCK_BADGE_GLYPHS_3X5,
  drawClashMark,
  hasProvinceClash,
  drawIncomingMark,
  hasProvinceIncoming,
  drawTrailMark,
  hasProvinceTrail,
  drawOutpostMark,
  resolveProvinceOutpostMark,
  type OutpostMarkKind,
  drawSeasonMark,
  resolveBoardSeasonMark,
  resolveProvinceSeasonMark,
  type SeasonMarkKind,
  drawGarrisonMark,
  hasProvinceGarrison,
  drawScoutMark,
  hasProvinceScout,
  drawGatherMark,
  hasProvinceGather,
  drawOwnerMark,
  resolveProvinceOwnerMark,
  hasProvinceOwner,
  drawHoldMark,
  hasProvinceHold,
  drawBuildingMark,
  hasProvinceBuilding,
  drawStaffedMark,
  hasProvinceStaffed,
  drawFogEdgeMark,
  hasProvinceFogEdge,
  drawNightMarchLantern,
  drawAtmosphere,
  drawBoardWeather,
  paintBoardWeatherGlyph,
  drawBoardWeatherEmblem,
  BOARD_WEATHER_INK,
  BOARD_WEATHER_INK_ALPHA,
  resolveAtmosphereWeather,
  weatherForState,
  DAY_CYCLE_TICKS,
  resolveDayPhase,
  dayPhaseForState,
  resolveSunMoonPosition,
  sunMoonPositionForState,
  celestialScreenPoint,
  resolveDayNightCycle,
  resolveWindStrength,
  type AtmosphereWeather,
  type DayPhase,
  type DayNightVisuals,
  type SunMoonPosition,
};

