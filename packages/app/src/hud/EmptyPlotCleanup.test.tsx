import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import {
  getThemeVisuals,
  paintEmptyPlotStakes,
  paintMissingRimSegments,
  paintTileHeightFace,
  provinceTokenBounds,
  resolveTerrainDepthStyle,
  terrainChipPalette,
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

function makeMockGraphics() {
  const calls: Array<{ op: string; args: unknown[] }> = [];
  const state: Record<string, unknown> = { eventMode: "auto" };
  const proxy: unknown = new Proxy(state, {
    get(target, prop) {
      if (prop in target) return target[prop as string];
      return (...args: unknown[]) => {
        calls.push({ op: String(prop), args });
        return proxy;
      };
    },
    set(target, prop, value) {
      target[prop as string] = value;
      return true;
    },
  });
  return { g: proxy as never, calls };
}

function freshState(tick = NIGHT_TICK, seed = 1): GameState {
  const s = createGameState({ seed, now: 1, withStarterBuildings: false });
  s.meta.tick = tick;
  return s;
}

describe("Route B visual cleanup: empty-plot and unused-tile markers", () => {
  it("leaves Hold empty rim tiles and unhinted empty work plots bare (no perimeter stakes or idle candles)", () => {
    const s = freshState();
    const visuals = getThemeVisuals("autumn");

    const rimG = makeMockGraphics();
    paintMissingRimSegments(rimG.g, s, 0.5, visuals);
    expect(rimG.calls.map((c) => c.op)).toEqual(["clear"]);

    const plotG = makeMockGraphics();
    paintEmptyPlotStakes(plotG.g, s, 0.5, visuals, false, null);
    expect(plotG.calls.map((c) => c.op)).toEqual(["clear"]);
  });

  it("loads isolated empty-plot-cleanup.css from BoardLiving to hide unused-tile circles/motes/glints and soften level-tile outlines", () => {
    const boardLivingSrc = readTextFile("../BoardLiving.tsx");
    expect(boardLivingSrc).toContain('import "./hud/empty-plot-cleanup.css";');

    const css = readTextFile("./empty-plot-cleanup.css");
    expect(css).toContain("pointer-events: none !important;");
    expect(css).toContain("@media (prefers-reduced-motion: reduce)");

    // Unused-tile glowing circles / motes / glints hidden
    for (const sel of [
      ".sc-board-accent-terrain",
      ".sc-board-accent-terrain-mote",
      ".sc-board-wood-mote",
      ".sc-board-peak-glint",
      ".sc-board-shore-glint",
      ".sc-board-living-terrain-glyphs",
      ".sc-bsurf-contour.is-level",
    ]) {
      expect(css).toContain(sel);
    }

    // Real buildings, keeps, marches, fog, selection rims, and Route B layers stay untouched
    for (const preserved of [
      ".sc-board-living-keeps",
      ".sc-board-accent-keeps",
      ".sc-bsurf-keep",
      ".sc-bsurf-march",
      ".sc-board-living-fog",
      ".sc-bsurf-veiled",
      ".sc-board-select-",
      ".sc-btint-overlay",
      ".sc-bwpart-overlay",
      ".sc-bdepth-overlay",
      ".sc-hybrid-board",
    ]) {
      expect(css).not.toContain(preserved);
    }
  });

  it("keeps keeps, fog, selection feedback, terrain height faces, and Route B overlays intact on BoardLiving", () => {
    const s = freshState();
    const home = s.board.provinces.find((p) => p.id === s.board.homeProvinceId)!;
    const html = renderToStaticMarkup(
      <BoardLiving visible state={s} selectedId={home.id} />
    );

    expect(html).toContain("sc-board-living-keeps");
    expect(html).toContain("sc-board-living-fog");
    expect(html).toContain("sc-bsurf-keep");
    expect(html).toContain("sc-btint-overlay");
    expect(html).toContain("sc-bdepth-overlay");
    expect(html).toContain("sc-baudio-bridge");

    // Terrain height faces continue to paint for elevated terrain
    const b = provinceTokenBounds(home.x, home.y);
    const pal = terrainChipPalette("peak");
    const faceG = makeMockGraphics();
    paintTileHeightFace(faceG.g, b, "peak", pal, 0, null, resolveTerrainDepthStyle(s));
    expect(faceG.calls.filter((c) => c.op === "fill").length).toBeGreaterThan(0);
  });
});
