import { getCulture } from "@second-crown/sim";
import {
  lerpHex,
  type HybridBuildingShape,
  type HybridLightRig,
  type HybridLightingInput,
  type HybridWeatherInput,
} from "./hybridBoardLook";

// ---------------------------------------------------------------------------
// Hybrid 3D Board Visual Polish (presentation only)
// Pure helpers for culture-kit building palettes, ground contact shadows,
// subtle tile shading variation, smooth light-rig interpolation, and a
// layered volumetric fog / atmospheric veil pass. Zero rules, no audio.
// ---------------------------------------------------------------------------

export interface HybridCulturePalette {
  id: string;
  tabard: number;
  timber: number;
  stone: number;
}

export interface HybridBuildingPalette {
  bodyColor: number;
  roofColor: number;
  trimColor: number;
  extraColor: number;
  bannerColor: number;
  plinthColor: number;
  windowGlowColor: number;
}

export interface HybridContactShadowSpec {
  width: number;
  depth: number;
  opacity: number;
}

export interface HybridVolumetricFogSpec {
  enabled: boolean;
  layerCount: number;
  color: number;
  opacity: number;
  driftSpeed: number;
  baseY: number;
}

/** Parses `#rrggbb` strings cleanly with a numeric fallback. */
export function parseHexColor(hex: string | null | undefined, fallback: number): number {
  if (typeof hex !== "string") return fallback;
  const cleaned = hex.trim().replace(/^#/, "");
  if (!/^[0-9a-fA-F]{6}$/.test(cleaned)) return fallback;
  const parsed = Number.parseInt(cleaned, 16);
  return Number.isFinite(parsed) ? parsed : fallback;
}

/** Reads culture palette colors from `@second-crown/sim` (`getCulture`). */
export function resolveHybridCulturePalette(cultureId?: string | null): HybridCulturePalette {
  const def = getCulture(cultureId ?? undefined);
  return {
    id: def.id,
    tabard: parseHexColor(def.palette?.tabard, 0x1e40af),
    timber: parseHexColor(def.palette?.timber, 0x5c3818),
    stone: parseHexColor(def.palette?.stone, 0x64748b),
  };
}

/**
 * Applies calm culture-kit color cues while keeping every building kind's
 * signature color family and silhouette immediately recognizable.
 */
export function applyCultureToBuildingColors(
  shape: HybridBuildingShape,
  palette: HybridCulturePalette,
): HybridBuildingPalette {
  switch (shape.kind) {
    case "keep": {
      const bodyColor = lerpHex(shape.bodyColor, palette.stone, 0.24);
      return {
        bodyColor,
        roofColor: lerpHex(shape.roofColor || bodyColor, palette.stone, 0.35),
        trimColor: lerpHex(bodyColor, 0xffffff, 0.16),
        extraColor: lerpHex(shape.extraColor, palette.stone, 0.24),
        bannerColor: palette.tabard,
        plinthColor: lerpHex(bodyColor, 0x1f2937, 0.28),
        windowGlowColor: 0xfef08a,
      };
    }
    case "farm": {
      const bodyColor = lerpHex(shape.bodyColor, palette.timber, 0.18);
      return {
        bodyColor,
        roofColor: shape.roofColor,
        trimColor: lerpHex(palette.timber, 0x2b1b0e, 0.25),
        extraColor: shape.extraColor,
        bannerColor: palette.tabard,
        plinthColor: lerpHex(palette.stone, 0x2c251d, 0.35),
        windowGlowColor: 0xfde68a,
      };
    }
    case "cottage": {
      const bodyColor = lerpHex(shape.bodyColor, palette.stone, 0.14);
      const roofColor = lerpHex(shape.roofColor, palette.timber, 0.22);
      return {
        bodyColor,
        roofColor,
        trimColor: lerpHex(roofColor, 0x1f140c, 0.28),
        extraColor: lerpHex(palette.stone, 0x475569, 0.25),
        bannerColor: palette.tabard,
        plinthColor: lerpHex(palette.stone, 0x1e293b, 0.32),
        windowGlowColor: 0xfef08a,
      };
    }
    case "lumber_camp": {
      const bodyColor = lerpHex(shape.bodyColor, palette.timber, 0.22);
      const roofColor = lerpHex(shape.roofColor, palette.timber, 0.2);
      return {
        bodyColor,
        roofColor,
        trimColor: lerpHex(palette.timber, 0x291a0d, 0.3),
        extraColor: lerpHex(shape.extraColor, palette.timber, 0.18),
        bannerColor: palette.tabard,
        plinthColor: lerpHex(palette.timber, 0x1c140c, 0.42),
        windowGlowColor: 0xfde68a,
      };
    }
    case "quarry": {
      const bodyColor = lerpHex(shape.bodyColor, palette.stone, 0.28);
      return {
        bodyColor,
        roofColor: lerpHex(bodyColor, palette.timber, 0.5),
        trimColor: lerpHex(palette.timber, 0x3b2714, 0.22),
        extraColor: lerpHex(shape.extraColor, palette.stone, 0.26),
        bannerColor: palette.tabard,
        plinthColor: lerpHex(bodyColor, 0x111827, 0.45),
        windowGlowColor: 0xfde68a,
      };
    }
    case "generic":
    default: {
      const bodyColor = lerpHex(shape.bodyColor, palette.stone, 0.14);
      const roofColor = lerpHex(shape.roofColor, palette.timber, 0.2);
      return {
        bodyColor,
        roofColor,
        trimColor: lerpHex(roofColor, 0x231911, 0.25),
        extraColor: lerpHex(bodyColor, palette.stone, 0.2),
        bannerColor: palette.tabard,
        plinthColor: lerpHex(palette.stone, 0x1f2937, 0.32),
        windowGlowColor: 0xfef08a,
      };
    }
  }
}

/** Footprint-fitted soft ground contact shadow for a low-poly building. */
export function computeHybridContactShadow(
  shape: HybridBuildingShape,
  underConstruction: boolean,
): HybridContactShadowSpec {
  const extraW = shape.kind === "lumber_camp" ? 0.16 : 0;
  const extraD = shape.kind === "farm" ? 0.18 : 0;
  const scale = underConstruction ? 0.88 : 1;
  return {
    width: Number(((shape.bodyW * 1.42 + extraW) * scale).toFixed(3)),
    depth: Number(((shape.bodyD * 1.42 + extraD) * scale).toFixed(3)),
    opacity: underConstruction ? 0.22 : 0.34,
  };
}

/** Subtle deterministic luminance variation across tiles so neighbors read as crafted stone/turf. */
export function computeHybridTileTint(baseColor: number, x: number, y: number): number {
  const h = (((x * 73856093) ^ (y * 19349663)) >>> 0) % 7;
  const offset = (h - 3) / 3; // -1..+1
  if (offset === 0) return baseColor;
  if (offset > 0) return lerpHex(baseColor, 0xf8fafc, offset * 0.045);
  return lerpHex(baseColor, 0x0f172a, Math.abs(offset) * 0.055);
}

/** Smoothly interpolates between two light rigs (colors, intensities, and sun direction). */
export function interpolateHybridLightRig(
  current: HybridLightRig,
  target: HybridLightRig,
  alpha: number,
): HybridLightRig {
  const k = Math.min(1, Math.max(0, Number.isFinite(alpha) ? alpha : 1));
  if (k <= 0) return current;
  if (k >= 1) return target;
  const lerpNum = (a: number, b: number) => a + (b - a) * k;
  return {
    ambientColor: lerpHex(current.ambientColor, target.ambientColor, k),
    ambientIntensity: lerpNum(current.ambientIntensity, target.ambientIntensity),
    hemiSky: lerpHex(current.hemiSky, target.hemiSky, k),
    hemiGround: lerpHex(current.hemiGround, target.hemiGround, k),
    hemiIntensity: lerpNum(current.hemiIntensity, target.hemiIntensity),
    dirColor: lerpHex(current.dirColor, target.dirColor, k),
    dirIntensity: lerpNum(current.dirIntensity, target.dirIntensity),
    dirPosition: [
      lerpNum(current.dirPosition[0], target.dirPosition[0]),
      lerpNum(current.dirPosition[1], target.dirPosition[1]),
      lerpNum(current.dirPosition[2], target.dirPosition[2]),
    ],
  };
}

function hexClose(a: number, b: number, tol = 2): boolean {
  return (
    Math.abs(((a >> 16) & 0xff) - ((b >> 16) & 0xff)) <= tol &&
    Math.abs(((a >> 8) & 0xff) - ((b >> 8) & 0xff)) <= tol &&
    Math.abs((a & 0xff) - (b & 0xff)) <= tol
  );
}

/** Checks whether two light rigs have converged within perceptible tolerance. */
export function hybridLightRigClose(a: HybridLightRig, b: HybridLightRig): boolean {
  return (
    hexClose(a.ambientColor, b.ambientColor) &&
    hexClose(a.hemiSky, b.hemiSky) &&
    hexClose(a.hemiGround, b.hemiGround) &&
    hexClose(a.dirColor, b.dirColor) &&
    Math.abs(a.ambientIntensity - b.ambientIntensity) < 0.005 &&
    Math.abs(a.hemiIntensity - b.hemiIntensity) < 0.005 &&
    Math.abs(a.dirIntensity - b.dirIntensity) < 0.005 &&
    Math.abs(a.dirPosition[0] - b.dirPosition[0]) < 0.03 &&
    Math.abs(a.dirPosition[1] - b.dirPosition[1]) < 0.03 &&
    Math.abs(a.dirPosition[2] - b.dirPosition[2]) < 0.03
  );
}

const VOLUMETRIC_PHASE_TINT: Readonly<Record<HybridLightingInput["timeOfDay"], number>> = {
  dawn: 0xfbd5a8,
  day: 0xe6edf5,
  dusk: 0xe8a888,
  night: 0x5c72a6,
};

/**
 * Computes calm translucent volumetric fog veil layers when weather or lighting snapshots
 * call for atmospheric mist, rain haze, dawn/dusk sheen, or night gloom.
 */
export function computeHybridVolumetricFog(
  lighting: HybridLightingInput | null | undefined,
  weather: HybridWeatherInput | null | undefined,
): HybridVolumetricFogSpec {
  const phaseTint = VOLUMETRIC_PHASE_TINT[lighting?.timeOfDay ?? "day"] ?? VOLUMETRIC_PHASE_TINT.day;
  const wKind = weather?.kind ?? "none";
  const wInt = weather && Number.isFinite(weather.intensity)
    ? Math.min(1, Math.max(0, weather.intensity))
    : 0;

  if (wKind === "mist" && wInt > 0) {
    return {
      enabled: true,
      layerCount: 3,
      color: lerpHex(0xd8e3ef, phaseTint, 0.28),
      opacity: Number((0.07 + 0.08 * wInt).toFixed(3)),
      driftSpeed: Number((0.14 + 0.1 * wInt).toFixed(3)),
      baseY: 0.72,
    };
  }

  if (wKind === "rain" && wInt > 0) {
    return {
      enabled: true,
      layerCount: 2,
      color: lerpHex(0x889cb3, phaseTint, 0.25),
      opacity: Number((0.045 + 0.065 * wInt).toFixed(3)),
      driftSpeed: Number((0.24 + 0.14 * wInt).toFixed(3)),
      baseY: 0.85,
    };
  }

  if (lighting) {
    const lInt = Number.isFinite(lighting.intensity)
      ? Math.min(1, Math.max(0, lighting.intensity))
      : 0;
    if (lInt > 0 && (lighting.timeOfDay !== "day" || lighting.weatherTint !== "clear")) {
      return {
        enabled: true,
        layerCount: 2,
        color: phaseTint,
        opacity: Number((0.03 + 0.04 * lInt).toFixed(3)),
        driftSpeed: 0.08,
        baseY: 0.78,
      };
    }
  }

  return {
    enabled: false,
    layerCount: 0,
    color: phaseTint,
    opacity: 0,
    driftSpeed: 0,
    baseY: 0.75,
  };
}

/** Subtle warm hearth window emissive intensity at twilight/night; 0 in daytime or lighting off. */
export function computeBuildingWindowEmissive(lighting: HybridLightingInput | null | undefined): number {
  if (!lighting) return 0;
  const k = Number.isFinite(lighting.intensity) ? Math.min(1, Math.max(0, lighting.intensity)) : 0;
  if (lighting.timeOfDay === "night") return Number((0.45 + 0.2 * k).toFixed(3));
  if (lighting.timeOfDay === "dusk") return Number((0.3 + 0.18 * k).toFixed(3));
  if (lighting.timeOfDay === "dawn") return Number((0.16 + 0.08 * k).toFixed(3));
  return 0;
}
