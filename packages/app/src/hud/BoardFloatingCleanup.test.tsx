import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import {
  HOLD_MIN_ZOOM,
  MAX_CAMERA_ZOOM,
  MIN_CAMERA_ZOOM,
  ZOOM_THRESHOLD,
  clampZoomForBand,
} from "@second-crown/render";
import { createGameState, type GameState } from "@second-crown/sim";
import { BoardLiving } from "../BoardLiving";

const NIGHT_TICK = 7 * 3600 + 3000;

function readTextFile(relativePath: string): string {
  const proc = (globalThis as {
    process?: { getBuiltinModule?: (id: string) => { readFileSync: (path: URL, encoding: string) => string } };
  }).process;
  const fsMod = proc?.getBuiltinModule?.("node:fs");
  if (!fsMod) throw new Error("node:fs unavailable in test runner");
  return fsMod.readFileSync(new URL(relativePath, import.meta.url), "utf8");
}

function freshState(tick = NIGHT_TICK, seed = 1): GameState {
  const s = createGameState({ seed, now: 1, withStarterBuildings: false });
  s.meta.tick = tick;
  return s;
}

describe("Floating translucent board overlay cleanup & button-only band switching", () => {
  it("loads board-floating-cleanup.css from BoardLiving to hide translucent washes and flat ghost grids without touching keeps, marches, fog, selection, or Route B", () => {
    const boardLivingSrc = readTextFile("../BoardLiving.tsx");
    expect(boardLivingSrc).toContain('import "./hud/board-floating-cleanup.css";');

    const css = readTextFile("./board-floating-cleanup.css");
    expect(css).toContain("pointer-events: none !important;");
    expect(css).toContain("@media (prefers-reduced-motion: reduce)");

    for (const hidden of [
      ".sc-board-season-wash-ambient",
      ".sc-board-day-night-wash",
      ".sc-board-music-ambient",
      ".sc-board-music-halo",
      ".sc-board-season-wash-tile",
      ".sc-board-day-night-tile",
      ".sc-board-living-terrain-shading",
      ".sc-board-living-sky-light",
      ".sc-bwenv-mist",
    ]) {
      expect(css).toContain(hidden);
    }

    for (const preserved of [
      ".sc-board-living-keeps",
      ".sc-board-day-night-lanterns",
      ".sc-bsurf-keep",
      ".sc-bsurf-march",
      ".sc-bpol-march",
      ".sc-board-living-fog",
      ".sc-bsurf-veiled",
      ".sc-board-select-",
      ".sc-bwpart-overlay",
      ".sc-btint-overlay",
      ".sc-bdepth-overlay",
      ".sc-hybrid-board",
    ]) {
      expect(css).not.toContain(preserved);
    }
  });

  it("ensures zoom, pan, and province clicks never force a switch between Board and Hold (only Hold/Board buttons switch)", () => {
    // Clamping keeps Board zoom inside [MIN_CAMERA_ZOOM, MAX_CAMERA_ZOOM] and Hold >= HOLD_MIN_ZOOM
    expect(clampZoomForBand(ZOOM_THRESHOLD + 0.4, "board")).toBe(ZOOM_THRESHOLD + 0.4);
    expect(clampZoomForBand(0.2, "board")).toBe(MIN_CAMERA_ZOOM);
    expect(clampZoomForBand(4, "board")).toBe(MAX_CAMERA_ZOOM);
    expect(clampZoomForBand(0.4, "hold")).toBe(HOLD_MIN_ZOOM);

    const renderIndex = readTextFile("../../../render/src/index.ts");
    // No bandForZoom auto-switching or home-province click snapping back to Hold
    expect(renderIndex).not.toContain("bandForZoom(");
    expect(renderIndex).not.toContain("snaps back to Hold");
    expect(renderIndex).not.toContain('setBand("hold")');

    const engineHook = readTextFile("../game/useGameEngine.ts");
    // onProvinceClick must not force Hold band; only toggleCameraBand / setCameraBandExplicit switches view
    expect(engineHook).not.toContain('setBand("hold")');
    expect(engineHook).not.toContain('setCameraBand("hold")');
    expect(engineHook).toContain("toggleCameraBand");
  });

  it("keeps keeps, fog, selection, terrain depth, lighting tint, and weather layers intact in BoardLiving SSR", () => {
    const s = freshState();
    const home = s.board.provinces.find((p) => p.id === s.board.homeProvinceId)!;
    const html = renderToStaticMarkup(
      <BoardLiving visible state={s} selectedId={home.id} />,
    );

    expect(html).toContain("sc-board-camera-follow");
    expect(html).toContain("sc-board-living-keeps");
    expect(html).toContain("sc-board-living-fog");
    expect(html).toContain("sc-bsurf-keep");
    expect(html).toContain("sc-bdepth-overlay");
    expect(html).toContain("sc-btint-overlay");
  });
});
