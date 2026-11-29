import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import {
  createGameState,
  hybridBoardSnapshot,
  lightingSnapshot,
  setLivingSwitch,
  weatherParticleSnapshot,
  type GameState,
} from "@second-crown/sim";
import { HYBRID_BUILDING_SHAPES, computeHybridLightRig } from "./hybridBoardLook";
import {
  applyCultureToBuildingColors,
  computeBuildingWindowEmissive,
  computeHybridContactShadow,
  computeHybridTileTint,
  computeHybridVolumetricFog,
  hybridLightRigClose,
  interpolateHybridLightRig,
  parseHexColor,
  resolveHybridCulturePalette,
} from "./hybridBoardPolish";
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
  const s = createGameState({ seed, now: 1, withStarterBuildings: true });
  setLivingSwitch(s, "hybridBoard", true);
  return s;
}

describe("Hybrid 3D board visual polish: building details, culture cues, shadows, smooth atmosphere & volumetric fog", () => {
  it("applies calm culture-kit color cues while keeping every building silhouette distinct", () => {
    expect(parseHexColor("#1e40af", 0)).toBe(0x1e40af);
    expect(parseHexColor("bad", 0x123456)).toBe(0x123456);

    const western = resolveHybridCulturePalette("western");
    const desert = resolveHybridCulturePalette("desert");
    const woodland = resolveHybridCulturePalette("woodland");
    const unknown = resolveHybridCulturePalette("nonexistent_culture");

    expect(unknown).toEqual(western);
    expect(desert.tabard).not.toBe(western.tabard);
    expect(desert.stone).not.toBe(western.stone);
    expect(woodland.timber).not.toBe(western.timber);

    const keepWestern = applyCultureToBuildingColors(HYBRID_BUILDING_SHAPES.keep, western);
    const keepDesert = applyCultureToBuildingColors(HYBRID_BUILDING_SHAPES.keep, desert);
    expect(keepWestern.bannerColor).toBe(western.tabard);
    expect(keepDesert.bannerColor).toBe(desert.tabard);
    expect(keepDesert.bodyColor).not.toBe(keepWestern.bodyColor);

    const cottageWood = applyCultureToBuildingColors(HYBRID_BUILDING_SHAPES.cottage, woodland);
    const cottageWestern = applyCultureToBuildingColors(HYBRID_BUILDING_SHAPES.cottage, western);
    expect(cottageWood.roofColor).not.toBe(cottageWestern.roofColor);
  });

  it("computes footprint-fitted ground contact shadows and subtle bounded tile shading variation", () => {
    const farmBuilt = computeHybridContactShadow(HYBRID_BUILDING_SHAPES.farm, false);
    const farmScaff = computeHybridContactShadow(HYBRID_BUILDING_SHAPES.farm, true);
    expect(farmBuilt.width).toBeGreaterThan(HYBRID_BUILDING_SHAPES.farm.bodyW);
    expect(farmBuilt.depth).toBeGreaterThan(HYBRID_BUILDING_SHAPES.farm.bodyD);
    expect(farmScaff.opacity).toBeLessThan(farmBuilt.opacity);
    expect(farmScaff.width).toBeLessThan(farmBuilt.width);

    const tints = new Set<number>();
    for (let y = 0; y < 4; y++) {
      for (let x = 0; x < 4; x++) {
        tints.add(computeHybridTileTint(0x3b6e35, x, y));
      }
    }
    expect(tints.size).toBeGreaterThan(1);
    expect(computeHybridTileTint(0x3b6e35, 3, 2)).toBe(computeHybridTileTint(0x3b6e35, 3, 2));
  });

  it("smoothly interpolates day-phase/weather light rigs and detects convergence", () => {
    const dawn = computeHybridLightRig({ timeOfDay: "dawn", weatherTint: "clear", intensity: 0.3 });
    const night = computeHybridLightRig({ timeOfDay: "night", weatherTint: "storm", intensity: 0.95 });

    expect(interpolateHybridLightRig(dawn, night, 0)).toEqual(dawn);
    expect(interpolateHybridLightRig(dawn, night, 1)).toEqual(night);

    const mid = interpolateHybridLightRig(dawn, night, 0.5);
    expect(mid.ambientIntensity).toBeCloseTo((dawn.ambientIntensity + night.ambientIntensity) / 2, 5);
    expect(mid.dirPosition[0]).toBeCloseTo((dawn.dirPosition[0] + night.dirPosition[0]) / 2, 5);
    expect(hybridLightRigClose(dawn, night)).toBe(false);
    expect(hybridLightRigClose(night, interpolateHybridLightRig(dawn, night, 0.999))).toBe(true);
  });

  it("enables layered volumetric fog for mist/rain/twilight and keeps daytime clear off", () => {
    expect(computeHybridVolumetricFog(null, null).enabled).toBe(false);
    expect(
      computeHybridVolumetricFog(
        { timeOfDay: "day", weatherTint: "clear", intensity: 0 },
        { kind: "none", intensity: 0 },
      ).enabled,
    ).toBe(false);

    const mist = computeHybridVolumetricFog(
      { timeOfDay: "dusk", weatherTint: "snow", intensity: 0.5 },
      { kind: "mist", intensity: 0.5 },
    );
    expect(mist.enabled).toBe(true);
    expect(mist.layerCount).toBe(3);
    expect(mist.opacity).toBeLessThanOrEqual(0.16);
    expect(mist.driftSpeed).toBeGreaterThan(0);

    const rain = computeHybridVolumetricFog(
      { timeOfDay: "day", weatherTint: "rain", intensity: 0.2 },
      { kind: "rain", intensity: 0.6 },
    );
    expect(rain.enabled).toBe(true);
    expect(rain.layerCount).toBe(2);

    const nightHaze = computeHybridVolumetricFog(
      { timeOfDay: "night", weatherTint: "clear", intensity: 0.6 },
      null,
    );
    expect(nightHaze.enabled).toBe(true);

    expect(computeBuildingWindowEmissive(null)).toBe(0);
    expect(computeBuildingWindowEmissive({ timeOfDay: "day", weatherTint: "clear", intensity: 0 })).toBe(0);
    expect(computeBuildingWindowEmissive({ timeOfDay: "night", weatherTint: "clear", intensity: 0.6 })).toBeGreaterThan(
      computeBuildingWindowEmissive({ timeOfDay: "dusk", weatherTint: "clear", intensity: 0.35 }),
    );
  });

  it("wires cultureId into AppShell and HybridBoardView SSR without breaking existing slices or audio", () => {
    const shell = readTextFile("../AppShell.tsx");
    expect(shell).toContain("cultureId={state ? playerCultureId(state) : null}");

    const css = readTextFile("./hybrid-board.css");
    expect(css).toContain('[data-hybrid-phase="dawn"]');
    expect(css).toContain('[data-hybrid-phase="night"]');
    expect(css).toContain("@media (prefers-reduced-motion: reduce)");
    expect(css).not.toContain(".sc-board,");
    expect(css).not.toContain(".sc-board ");

    const s = freshState();
    const snap = hybridBoardSnapshot(s)!;
    const html = renderToStaticMarkup(
      <HybridBoardView
        snapshot={snap}
        buildings={s.buildings}
        lighting={lightingSnapshot(s)}
        weather={weatherParticleSnapshot(s)}
        cultureId="desert"
      />,
    );
    expect(html).toContain('data-hybrid-culture="desert"');
    expect(html).toContain("data-hybrid-fog-layers=");
    expect(html).not.toContain("<audio");
  });
});
