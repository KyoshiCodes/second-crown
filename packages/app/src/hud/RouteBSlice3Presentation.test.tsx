import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import {
  createGameState,
  hybridBoardSnapshot,
  setLivingSwitch,
  type GameState,
  type HybridBoardProvince,
} from "@second-crown/sim";
import { BoardLiving } from "../BoardLiving";
import {
  HYBRID_TERRAIN_COLORS,
  computeHybridBoardBounds,
  computeHybridIsometricCamera,
  computeHybridTileBox,
  resolveHybridBoard,
} from "./hybridBoardModel";
import { HybridBoardToggle } from "./HybridBoardToggle";
import { HybridBoardView } from "./HybridBoardView";

function readTextFile(relativePath: string): string {
  const proc = (globalThis as {
    process?: { getBuiltinModule?: (id: string) => { readFileSync: (path: URL, encoding: string) => string } };
  }).process;
  const fsMod = proc?.getBuiltinModule?.("node:fs");
  if (!fsMod) throw new Error("node:fs unavailable in test runner");
  return fsMod.readFileSync(new URL(relativePath, import.meta.url), "utf8");
}

function freshState(seed = 1): GameState {
  return createGameState({ seed, now: 1, withStarterBuildings: false });
}

describe("Route B Slice 3: flagged Three.js hybrid isometric board", () => {
  it("resolves hybridBoardSnapshot accurately, builds deterministic tile boxes and locked isometric camera, and hides when flag is off", () => {
    expect(resolveHybridBoard(undefined)).toBeNull();

    const s = freshState();
    const snap = resolveHybridBoard(s)!;
    expect(snap).toEqual(hybridBoardSnapshot(s));
    expect(snap.cameraLocked).toBe(true);
    expect(snap.provinces.length).toBe(s.board.provinces.length);

    const bounds = computeHybridBoardBounds(snap.provinces);
    expect(bounds.width).toBeGreaterThan(0);
    expect(bounds.height).toBeGreaterThan(0);

    const plainBox = computeHybridTileBox(
      { id: "p-plain", x: 0, y: 0, terrain: "plain", height: 0 },
      bounds,
    );
    const hillBox = computeHybridTileBox(
      { id: "p-hill", x: 1, y: 0, terrain: "hill", height: 0.65 },
      bounds,
    );
    const peakBox = computeHybridTileBox(
      { id: "p-peak", x: 2, y: 0, terrain: "peak", height: 1 },
      bounds,
    );
    expect(peakBox.tileHeight).toBeGreaterThan(hillBox.tileHeight);
    expect(hillBox.tileHeight).toBeGreaterThan(plainBox.tileHeight);
    expect(plainBox.color).toBe(HYBRID_TERRAIN_COLORS.plain);
    expect(peakBox.color).toBe(HYBRID_TERRAIN_COLORS.peak);

    // Works for a 12x8 province grid too
    const grid12x8: HybridBoardProvince[] = [];
    for (let y = 0; y < 8; y++) {
      for (let x = 0; x < 12; x++) {
        grid12x8.push({ id: `p_${x}_${y}`, x, y, terrain: "plain", height: 0 });
      }
    }
    const bounds12x8 = computeHybridBoardBounds(grid12x8);
    expect(bounds12x8.width).toBe(12);
    expect(bounds12x8.height).toBe(8);
    const cam = computeHybridIsometricCamera(bounds12x8, 560 / 360);
    expect(cam.locked).toBe(true);
    expect(cam.position[0]).toBe(cam.position[1]);
    expect(cam.position[1]).toBe(cam.position[2]);
    expect(cam.position[0]).toBeGreaterThan(0);

    // Flag off returns null
    setLivingSwitch(s, "hybridBoard", false);
    expect(resolveHybridBoard(s)).toBeNull();
  });

  it("renders HybridBoardToggle and HybridBoardView safely in SSR and hides toggle when unavailable", () => {
    expect(renderToStaticMarkup(<HybridBoardToggle available={false} enabled={false} onToggle={() => {}} />)).toBe("");

    const offHtml = renderToStaticMarkup(<HybridBoardToggle available enabled={false} onToggle={() => {}} />);
    expect(offHtml).toContain("sc-hybrid-toggle");
    expect(offHtml).toContain('aria-pressed="false"');
    expect(offHtml).toContain('data-hybrid-mode="2.5d"');

    const onHtml = renderToStaticMarkup(<HybridBoardToggle available enabled={true} onToggle={() => {}} />);
    expect(onHtml).toContain('aria-pressed="true"');
    expect(onHtml).toContain('data-hybrid-mode="3d"');

    const s = freshState();
    const snap = resolveHybridBoard(s)!;
    const viewHtml = renderToStaticMarkup(<HybridBoardView snapshot={snap} selectedId={s.board.homeProvinceId} />);
    expect(viewHtml).toContain("sc-hybrid-board-layer");
    expect(viewHtml).toContain('data-hybrid-locked="true"');
    expect(viewHtml).toContain(`data-hybrid-count="${snap.provinces.length}"`);
    expect(viewHtml).toContain("3D Isometric");
  });

  it("wires HybridBoardToggle and lazy HybridBoardView into AppShell without mutating state or breaking Slice 0/1/2", () => {
    const shell = readTextFile("../AppShell.tsx");
    expect(shell).toContain("HybridBoardToggle");
    expect(shell).toContain("HybridBoardView");
    expect(shell).toContain("resolveHybridBoard");

    const s = freshState();
    const before = JSON.stringify(s);
    resolveHybridBoard(s);
    const boardHtml = renderToStaticMarkup(<BoardLiving visible state={s} selectedId={null} />);
    expect(JSON.stringify(s)).toBe(before);
    expect(boardHtml).toContain("sc-bdepth-overlay");
    expect(boardHtml).toContain("sc-btint-overlay");
    expect(boardHtml).toContain("sc-baudio-bridge");

    setLivingSwitch(s, "hybridBoard", false);
    const beforeOff = JSON.stringify(s);
    const boardHtmlFlagOff = renderToStaticMarkup(<BoardLiving visible state={s} selectedId={null} />);
    expect(boardHtmlFlagOff).toContain("sc-bdepth-overlay");
    expect(boardHtmlFlagOff).toContain("sc-btint-overlay");
    expect(boardHtmlFlagOff).toContain("sc-baudio-bridge");
    expect(JSON.stringify(s)).toBe(beforeOff);
  });

  it("isolates hybrid-board.css with Dusk/Night/Parchment tokens, pointer-events: none on badge, reduced motion, and zero forbidden selectors", () => {
    const css = readTextFile("./hybrid-board.css");
    expect(css).toContain(':root[data-chrome="dusk"]');
    expect(css).toContain(':root[data-chrome="night"]');
    expect(css).toContain(':root[data-chrome="parchment"]');
    expect(css).toContain("pointer-events: none !important;");
    expect(css).toContain("@media (prefers-reduced-motion: reduce)");

    const forbidden = [
      ".sc-ledger-cell::before",
      ".sc-ledger-cell::after",
      ".sc-board",
      ".sc-chat-float",
      ".sc-admin-float",
      ".sc-theme-dock",
    ];
    for (const token of forbidden) {
      expect(css).not.toContain(token);
    }
  });
});
