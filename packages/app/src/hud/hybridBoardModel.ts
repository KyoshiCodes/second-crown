import {
  hybridBoardSnapshot,
  type GameState,
  type HybridBoardProvince,
  type HybridBoardSnapshot,
} from "@second-crown/sim";
import type { TerrainId } from "@second-crown/shared";

/**
 * Pure wrapper around `hybridBoardSnapshot(state)` with safe guards.
 * Returns `null` when the snapshot is null (`living_hybrid_board` off) or state is missing.
 */
export function resolveHybridBoard(
  state: GameState | null | undefined,
): HybridBoardSnapshot | null {
  if (!state?.flags || !Array.isArray(state.board?.provinces)) return null;
  return hybridBoardSnapshot(state);
}

export const HYBRID_TERRAIN_COLORS: Readonly<Record<TerrainId, number>> = {
  plain: 0x3b6e35,
  wood: 0x225128,
  hill: 0x7d6950,
  waste: 0x4d3427,
  shore: 0x266587,
  peak: 0x687385,
};

export interface HybridBoardBounds {
  minX: number;
  maxX: number;
  minY: number;
  maxY: number;
  width: number;
  height: number;
  centerX: number;
  centerZ: number;
}

export function computeHybridBoardBounds(
  provinces: readonly HybridBoardProvince[],
): HybridBoardBounds {
  if (provinces.length === 0) {
    return {
      minX: 0,
      maxX: 0,
      minY: 0,
      maxY: 0,
      width: 1,
      height: 1,
      centerX: 0,
      centerZ: 0,
    };
  }
  let minX = provinces[0].x;
  let maxX = provinces[0].x;
  let minY = provinces[0].y;
  let maxY = provinces[0].y;
  for (let i = 1; i < provinces.length; i++) {
    const p = provinces[i];
    if (p.x < minX) minX = p.x;
    if (p.x > maxX) maxX = p.x;
    if (p.y < minY) minY = p.y;
    if (p.y > maxY) maxY = p.y;
  }
  const width = Math.max(1, maxX - minX + 1);
  const height = Math.max(1, maxY - minY + 1);
  return {
    minX,
    maxX,
    minY,
    maxY,
    width,
    height,
    centerX: (minX + maxX) / 2,
    centerZ: (minY + maxY) / 2,
  };
}

export interface HybridTileBox {
  id: string;
  x: number;
  y: number;
  z: number;
  width: number;
  depth: number;
  tileHeight: number;
  color: number;
}

export function computeHybridTileBox(
  p: HybridBoardProvince,
  bounds: HybridBoardBounds,
): HybridTileBox {
  const h = Number.isFinite(p.height) ? Math.min(1, Math.max(0, p.height)) : 0;
  const tileHeight = Number((0.24 + h * 1.15).toFixed(3));
  return {
    id: p.id,
    x: p.x - bounds.centerX,
    y: tileHeight / 2,
    z: p.y - bounds.centerZ,
    width: 0.92,
    depth: 0.92,
    tileHeight,
    color: HYBRID_TERRAIN_COLORS[p.terrain] ?? HYBRID_TERRAIN_COLORS.plain,
  };
}

export interface HybridIsometricCameraSpec {
  left: number;
  right: number;
  top: number;
  bottom: number;
  near: number;
  far: number;
  position: readonly [number, number, number];
  target: readonly [number, number, number];
  locked: true;
}

export function computeHybridIsometricCamera(
  bounds: HybridBoardBounds,
  aspect: number,
): HybridIsometricCameraSpec {
  const safeAspect = Number.isFinite(aspect) && aspect > 0 ? aspect : 560 / 360;
  const span = Math.max(bounds.width, bounds.height) * 0.84;
  const halfH = Math.max(4.5, span * 0.62);
  const halfW = halfH * safeAspect;
  const dist = Math.max(18, span * 1.9);

  return {
    left: -halfW,
    right: halfW,
    top: halfH,
    bottom: -halfH,
    near: 0.1,
    far: 120,
    position: [dist, dist, dist],
    target: [0, 0, 0],
    locked: true,
  };
}
