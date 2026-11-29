import type { HybridBoardProvince } from "@second-crown/sim";
import { computeHybridTileBox, type HybridBoardBounds } from "./hybridBoardModel";

// ---------------------------------------------------------------------------
// Deeper visual direction, step 1: low-poly building shapes, light rig, weather fx
// for the flagged Three.js hybrid board. Presentation only: every helper here is a
// pure read of data the client already has. No rules, no state writes.
// ---------------------------------------------------------------------------

export type HybridRoofKind = "gable" | "pyramid" | "lean" | "none";
export type HybridBuildingExtra = "field" | "logs" | "steps" | "merlons" | null;
export type HybridBuildingKind = "farm" | "cottage" | "lumber_camp" | "quarry" | "keep" | "generic";

export interface HybridBuildingShape {
  kind: HybridBuildingKind;
  /** Body footprint and height, in tile units (a tile is 0.92 wide). */
  bodyW: number;
  bodyD: number;
  bodyH: number;
  bodyColor: number;
  roof: HybridRoofKind;
  roofH: number;
  roofColor: number;
  extra: HybridBuildingExtra;
  extraColor: number;
}

/**
 * One calm, readable silhouette per main building type: different roof pitch,
 * height, and colour family so they read apart at a glance.
 */
export const HYBRID_BUILDING_SHAPES: Readonly<Record<HybridBuildingKind, HybridBuildingShape>> = {
  // Long low barn, shallow straw roof, a strip of tilled field beside it.
  farm: {
    kind: "farm", bodyW: 0.5, bodyD: 0.3, bodyH: 0.18, bodyColor: 0x9a4b32,
    roof: "gable", roofH: 0.1, roofColor: 0xd6b45a, extra: "field", extraColor: 0x8a7a3a,
  },
  // Small cream house, steep dark roof.
  cottage: {
    kind: "cottage", bodyW: 0.26, bodyD: 0.26, bodyH: 0.2, bodyColor: 0xe8dcc0,
    roof: "gable", roofH: 0.22, roofColor: 0x5a3a28, extra: null, extraColor: 0,
  },
  // Open timber shed with a one-sided lean-to roof and a log pile.
  lumber_camp: {
    kind: "lumber_camp", bodyW: 0.34, bodyD: 0.24, bodyH: 0.16, bodyColor: 0x7a5530,
    roof: "lean", roofH: 0.1, roofColor: 0x4e3720, extra: "logs", extraColor: 0xa77b4a,
  },
  // Grey stepped stone blocks, no roof.
  quarry: {
    kind: "quarry", bodyW: 0.46, bodyD: 0.4, bodyH: 0.1, bodyColor: 0x8d9096,
    roof: "none", roofH: 0, roofColor: 0, extra: "steps", extraColor: 0xb3b6bb,
  },
  // Tall slate-stone tower with crenellations.
  keep: {
    kind: "keep", bodyW: 0.36, bodyD: 0.36, bodyH: 0.62, bodyColor: 0x6e7787,
    roof: "none", roofH: 0, roofColor: 0, extra: "merlons", extraColor: 0x8a93a3,
  },
  // Neutral tan block with a hipped (pyramid) roof.
  generic: {
    kind: "generic", bodyW: 0.3, bodyD: 0.3, bodyH: 0.2, bodyColor: 0xb59a74,
    roof: "pyramid", roofH: 0.14, roofColor: 0x6b5440, extra: null, extraColor: 0,
  },
};

export function hybridBuildingShape(typeId: string | null | undefined): HybridBuildingShape {
  switch (typeId) {
    case "farm":
    case "cottage":
    case "lumber_camp":
    case "quarry":
    case "keep":
      return HYBRID_BUILDING_SHAPES[typeId];
    default:
      return HYBRID_BUILDING_SHAPES.generic;
  }
}

/** The fields the 3D view needs from a building. A subset of `BuildingInstance`. */
export interface HybridBuildingInput {
  id: string;
  typeId: string;
  realmId: string;
  x: number;
  y: number;
  completesAtTick: number | null;
}

export interface HybridBuildingPlacement {
  id: string;
  /** Province the building stands on; clicks on it select this province. */
  provinceId: string;
  shape: HybridBuildingShape;
  /** World position of the building's base centre (on top of its tile). */
  x: number;
  y: number;
  z: number;
  /** 1 alone on a tile, smaller when several share it. */
  scale: number;
  /** Unfinished buildings draw as a half-height shell with no roof. */
  underConstruction: boolean;
}

export const HYBRID_MAX_BUILDINGS_PER_TILE = 4;

/**
 * Places one realm's buildings (the player's by default) on top of their province
 * tiles. Up to four share a tile on a 2x2 grid; more than four are skipped so the
 * tile stays readable. Deterministic: input order decides slots.
 */
export function computeHybridBuildingPlacements(
  provinces: readonly HybridBoardProvince[],
  buildings: readonly HybridBuildingInput[] | null | undefined,
  bounds: HybridBoardBounds,
  realmId = "player",
): HybridBuildingPlacement[] {
  if (!Array.isArray(buildings) || buildings.length === 0) return [];
  const byTile = new Map<string, HybridBoardProvince>();
  for (const p of provinces) byTile.set(`${p.x},${p.y}`, p);

  const groups = new Map<string, HybridBuildingInput[]>();
  for (const b of buildings) {
    if (!b || b.realmId !== realmId) continue;
    const key = `${b.x},${b.y}`;
    if (!byTile.has(key)) continue;
    const list = groups.get(key);
    if (list) list.push(b);
    else groups.set(key, [b]);
  }

  const out: HybridBuildingPlacement[] = [];
  for (const [key, list] of groups) {
    const tile = computeHybridTileBox(byTile.get(key)!, bounds);
    const shown = list.slice(0, HYBRID_MAX_BUILDINGS_PER_TILE);
    const crowded = shown.length > 1;
    shown.forEach((b, i) => {
      const ox = crowded ? (i % 2 === 0 ? -0.21 : 0.21) : 0;
      const oz = crowded ? (i < 2 ? -0.21 : 0.21) : 0;
      out.push({
        id: b.id,
        provinceId: tile.id,
        shape: hybridBuildingShape(b.typeId),
        x: tile.x + ox,
        y: tile.tileHeight,
        z: tile.z + oz,
        scale: crowded ? 0.55 : 1,
        underConstruction: b.completesAtTick !== null && b.completesAtTick !== undefined,
      });
    });
  }
  return out;
}

/** Linear blend of two 0xRRGGBB colours. t is clamped to 0..1. */
export function lerpHex(a: number, b: number, t: number): number {
  const k = Math.min(1, Math.max(0, Number.isFinite(t) ? t : 0));
  const ch = (c: number, s: number) => (c >> s) & 0xff;
  const mix = (s: number) => Math.round(ch(a, s) + (ch(b, s) - ch(a, s)) * k);
  return (mix(16) << 16) | (mix(8) << 8) | mix(0);
}

/** The fields of `LightingSnapshot` the rig reads. */
export interface HybridLightingInput {
  timeOfDay: "dawn" | "day" | "dusk" | "night";
  weatherTint: "clear" | "rain" | "storm" | "snow";
  intensity: number;
}

export interface HybridLightRig {
  ambientColor: number;
  ambientIntensity: number;
  hemiSky: number;
  hemiGround: number;
  hemiIntensity: number;
  dirColor: number;
  dirIntensity: number;
  /** Sun direction: low at dawn and dusk, high at midday, a pale moon at night. */
  dirPosition: readonly [number, number, number];
}

/** The rig before this slice; used when living_lighting is off. */
export const HYBRID_BASE_LIGHT_RIG: HybridLightRig = {
  ambientColor: 0xffffff,
  ambientIntensity: 0.72,
  hemiSky: 0xfef3c7,
  hemiGround: 0x1e293b,
  hemiIntensity: 0.55,
  dirColor: 0xfffbeb,
  dirIntensity: 0.9,
  dirPosition: [10, 18, 6],
};

interface PhaseLight {
  ambient: number;
  sky: number;
  dir: number;
  pos: readonly [number, number, number];
}

const PHASE_LIGHT: Readonly<Record<HybridLightingInput["timeOfDay"], PhaseLight>> = {
  dawn: { ambient: 0xffe4cc, sky: 0xffd6a8, dir: 0xffc28f, pos: [16, 7, 4] },
  day: { ambient: 0xffffff, sky: 0xfef3c7, dir: 0xfffbeb, pos: [10, 18, 6] },
  dusk: { ambient: 0xf0c2a8, sky: 0xf4a37a, dir: 0xff9a60, pos: [-14, 7, 6] },
  night: { ambient: 0x8090c8, sky: 0x5a6aa8, dir: 0xa8bce8, pos: [-6, 16, -8] },
};

const WEATHER_GREY: Readonly<Record<HybridLightingInput["weatherTint"], number>> = {
  clear: 0xffffff,
  rain: 0x9aa8b8,
  storm: 0x7a8494,
  snow: 0xdfe8f2,
};

/**
 * Tints the Three.js lights from the lighting snapshot. Null keeps the base rig.
 * Phase picks the colour family and sun angle; intensity dims; weather pulls
 * colours toward grey.
 */
export function computeHybridLightRig(lighting: HybridLightingInput | null | undefined): HybridLightRig {
  if (!lighting) return HYBRID_BASE_LIGHT_RIG;
  const phase = PHASE_LIGHT[lighting.timeOfDay] ?? PHASE_LIGHT.day;
  const k = Math.min(1, Math.max(0, Number.isFinite(lighting.intensity) ? lighting.intensity : 0));
  const grey = WEATHER_GREY[lighting.weatherTint] ?? WEATHER_GREY.clear;
  const greyMix = lighting.weatherTint === "clear" ? 0 : 0.25 + 0.35 * k;
  const r3 = (n: number) => Number(n.toFixed(3));
  return {
    ambientColor: lerpHex(phase.ambient, grey, greyMix),
    ambientIntensity: r3(HYBRID_BASE_LIGHT_RIG.ambientIntensity * (1 - 0.4 * k)),
    hemiSky: lerpHex(phase.sky, grey, greyMix),
    hemiGround: HYBRID_BASE_LIGHT_RIG.hemiGround,
    hemiIntensity: r3(HYBRID_BASE_LIGHT_RIG.hemiIntensity * (1 - 0.35 * k)),
    dirColor: lerpHex(phase.dir, grey, greyMix),
    dirIntensity: r3(HYBRID_BASE_LIGHT_RIG.dirIntensity * (1 - 0.55 * k)),
    dirPosition: phase.pos,
  };
}

/** The fields of `WeatherParticleSnapshot` the fx read. */
export interface HybridWeatherInput {
  kind: "rain" | "mist" | "none";
  intensity: number;
}

export interface HybridWeatherFx {
  kind: "rain" | "mist" | "none";
  /** Rain streaks or mist puffs to draw. Zero when kind is "none". */
  particleCount: number;
  /** World units per second: rain falls, mist drifts sideways. */
  speed: number;
  particleColor: number;
  particleOpacity: number;
  /** How much the far edge of the board is veiled, 0..0.4. Zero means no fog. */
  fogAmount: number;
  fogColor: number;
}

export const HYBRID_NO_WEATHER_FX: HybridWeatherFx = {
  kind: "none",
  particleCount: 0,
  speed: 0,
  particleColor: 0xffffff,
  particleOpacity: 0,
  fogAmount: 0,
  fogColor: 0x10161f,
};

/** Very light rain streaks or mist puffs plus a soft fog. Null or "none" draws nothing. */
export function computeHybridWeatherFx(weather: HybridWeatherInput | null | undefined): HybridWeatherFx {
  if (!weather || weather.kind === "none") return HYBRID_NO_WEATHER_FX;
  const k = Math.min(1, Math.max(0, Number.isFinite(weather.intensity) ? weather.intensity : 0));
  if (k === 0) return HYBRID_NO_WEATHER_FX;
  if (weather.kind === "rain") {
    return {
      kind: "rain",
      particleCount: Math.round(120 + 220 * k),
      speed: Number((7 + 5 * k).toFixed(2)),
      particleColor: 0xb4c8dc,
      particleOpacity: Number((0.22 + 0.18 * k).toFixed(3)),
      fogAmount: Number((0.12 * k).toFixed(3)),
      fogColor: 0x3a4452,
    };
  }
  return {
    kind: "mist",
    particleCount: Math.round(24 + 36 * k),
    speed: Number((0.25 + 0.2 * k).toFixed(2)),
    particleColor: 0xdfe6ee,
    particleOpacity: Number((0.08 + 0.08 * k).toFixed(3)),
    fogAmount: Number((0.18 + 0.2 * k).toFixed(3)),
    fogColor: 0x7d8896,
  };
}

/** Linear fog range: nearest board point stays clear, farthest gets `fogAmount`. */
export function computeHybridFogRange(
  cameraDistance: number,
  boardRadius: number,
  fogAmount: number,
): { near: number; far: number } | null {
  if (!(fogAmount > 0) || !(boardRadius > 0) || !(cameraDistance > 0)) return null;
  const near = Math.max(0.1, cameraDistance - boardRadius);
  return { near, far: near + (2 * boardRadius) / fogAmount };
}

/** Stable key so the 3D scene rebuilds only when the board or the buildings change. */
export function hybridSceneKey(
  provinces: readonly HybridBoardProvince[],
  buildings: readonly HybridBuildingInput[] | null | undefined,
  realmId = "player",
): string {
  const tiles = provinces.map((p) => `${p.id}:${p.x},${p.y}:${p.terrain}`).join("|");
  const builds = (Array.isArray(buildings) ? buildings : [])
    .filter((b) => b && b.realmId === realmId)
    .map((b) => `${b.id}:${b.typeId}:${b.x},${b.y}:${b.completesAtTick === null ? 1 : 0}`)
    .join("|");
  return `${tiles}#${builds}`;
}
