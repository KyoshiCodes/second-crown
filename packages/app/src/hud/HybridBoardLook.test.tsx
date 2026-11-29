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
import { computeHybridBoardBounds, computeHybridTileBox } from "./hybridBoardModel";
import {
  HYBRID_BASE_LIGHT_RIG,
  HYBRID_BUILDING_SHAPES,
  HYBRID_NO_WEATHER_FX,
  computeHybridBuildingPlacements,
  computeHybridFogRange,
  computeHybridLightRig,
  computeHybridWeatherFx,
  hybridBuildingShape,
  hybridSceneKey,
  lerpHex,
  type HybridBuildingInput,
} from "./hybridBoardLook";
import { HybridBoardView } from "./HybridBoardView";

function freshState(seed = 1): GameState {
  return createGameState({ seed, now: 1, withStarterBuildings: true });
}

function hybridOn(): GameState {
  const s = freshState();
  setLivingSwitch(s, "hybridBoard", true);
  return s;
}

describe("Deeper visual direction step 1: hybrid board buildings, light, weather", () => {
  it("gives each main building type a distinct silhouette and a generic fallback", () => {
    const kinds = ["farm", "cottage", "lumber_camp", "quarry", "keep"] as const;
    for (const k of kinds) expect(hybridBuildingShape(k).kind).toBe(k);
    expect(hybridBuildingShape("gold_mine").kind).toBe("generic");
    expect(hybridBuildingShape(undefined).kind).toBe("generic");

    const signatures = Object.values(HYBRID_BUILDING_SHAPES).map(
      (s) => `${s.roof}:${s.bodyH}:${s.bodyColor}:${s.extra}`,
    );
    expect(new Set(signatures).size).toBe(signatures.length);
    // The keep stands tallest; the quarry sits lowest.
    const heights = Object.values(HYBRID_BUILDING_SHAPES).map((s) => s.bodyH + s.roofH);
    expect(HYBRID_BUILDING_SHAPES.keep.bodyH).toBe(Math.max(...heights));
  });

  it("places only the player's buildings on their tile tops, shrinking shared tiles", () => {
    const snap = hybridBoardSnapshot(hybridOn())!;
    const bounds = computeHybridBoardBounds(snap.provinces);
    const p0 = snap.provinces[0];
    const buildings: HybridBuildingInput[] = [
      { id: "a", typeId: "farm", realmId: "player", x: p0.x, y: p0.y, completesAtTick: null },
      { id: "b", typeId: "cottage", realmId: "player", x: p0.x, y: p0.y, completesAtTick: 40 },
      { id: "c", typeId: "keep", realmId: "npc_1", x: p0.x, y: p0.y, completesAtTick: null },
      { id: "d", typeId: "keep", realmId: "player", x: 999, y: 999, completesAtTick: null },
    ];
    const placed = computeHybridBuildingPlacements(snap.provinces, buildings, bounds);
    expect(placed.map((p) => p.id)).toEqual(["a", "b"]);
    const tile = computeHybridTileBox(p0, bounds);
    for (const p of placed) {
      expect(p.provinceId).toBe(p0.id);
      expect(p.y).toBe(tile.tileHeight);
      expect(p.scale).toBeLessThan(1);
    }
    expect(placed[0].underConstruction).toBe(false);
    expect(placed[1].underConstruction).toBe(true);
    expect(computeHybridBuildingPlacements(snap.provinces, null, bounds)).toEqual([]);
  });

  it("keeps today's rig with living_lighting off, and tints by phase and weather when on", () => {
    expect(computeHybridLightRig(null)).toBe(HYBRID_BASE_LIGHT_RIG);

    const day = computeHybridLightRig({ timeOfDay: "day", weatherTint: "clear", intensity: 0 });
    expect(day.ambientIntensity).toBe(HYBRID_BASE_LIGHT_RIG.ambientIntensity);
    expect(day.dirColor).toBe(HYBRID_BASE_LIGHT_RIG.dirColor);

    const night = computeHybridLightRig({ timeOfDay: "night", weatherTint: "clear", intensity: 0.6 });
    expect(night.dirIntensity).toBeLessThan(day.dirIntensity);
    expect(night.ambientColor & 0xff).toBeGreaterThan((night.ambientColor >> 16) & 0xff); // bluer

    const dusk = computeHybridLightRig({ timeOfDay: "dusk", weatherTint: "clear", intensity: 0.35 });
    expect((dusk.dirColor >> 16) & 0xff).toBeGreaterThan(dusk.dirColor & 0xff); // warmer

    const storm = computeHybridLightRig({ timeOfDay: "day", weatherTint: "storm", intensity: 0.35 });
    expect(storm.dirColor).not.toBe(day.dirColor);
    expect(storm.dirIntensity).toBeLessThan(day.dirIntensity);

    expect(lerpHex(0x000000, 0xffffff, 0.5)).toBe(0x808080);
    expect(lerpHex(0x123456, 0xabcdef, 0)).toBe(0x123456);
  });

  it("draws light rain or mist with soft fog only when the weather snapshot says so", () => {
    expect(computeHybridWeatherFx(null)).toBe(HYBRID_NO_WEATHER_FX);
    expect(computeHybridWeatherFx({ kind: "none", intensity: 0 })).toBe(HYBRID_NO_WEATHER_FX);

    const rain = computeHybridWeatherFx({ kind: "rain", intensity: 0.6 });
    const storm = computeHybridWeatherFx({ kind: "rain", intensity: 1 });
    expect(rain.kind).toBe("rain");
    expect(storm.particleCount).toBeGreaterThan(rain.particleCount);
    expect(storm.particleOpacity).toBeLessThanOrEqual(0.4);

    const mist = computeHybridWeatherFx({ kind: "mist", intensity: 0.5 });
    expect(mist.kind).toBe("mist");
    expect(mist.fogAmount).toBeGreaterThan(rain.fogAmount);
    expect(mist.fogAmount).toBeLessThanOrEqual(0.4);

    expect(computeHybridFogRange(30, 6, 0)).toBeNull();
    const range = computeHybridFogRange(30, 6, 0.2)!;
    expect(range.near).toBe(24);
    expect(range.far).toBeCloseTo(84);
  });

  it("rebuild key ignores ticks but follows tiles and the player's buildings", () => {
    const s = hybridOn();
    const snap = hybridBoardSnapshot(s)!;
    const k1 = hybridSceneKey(snap.provinces, s.buildings);
    expect(hybridSceneKey(hybridBoardSnapshot(s)!.provinces, [...s.buildings])).toBe(k1);
    const finished = s.buildings.map((b) => ({ ...b, completesAtTick: null }));
    expect(hybridSceneKey(snap.provinces, finished)).not.toBe(k1);
  });

  it("view renders the existing layer plus phase and weather data attributes", () => {
    const s = hybridOn();
    const snap = hybridBoardSnapshot(s)!;
    setLivingSwitch(s, "lighting", false);
    setLivingSwitch(s, "weatherParticles", false);
    expect(lightingSnapshot(s)).toBeNull();
    expect(weatherParticleSnapshot(s)).toBeNull();
    const off = renderToStaticMarkup(
      <HybridBoardView snapshot={snap} buildings={s.buildings} lighting={lightingSnapshot(s)} weather={weatherParticleSnapshot(s)} />,
    );
    expect(off).toContain("sc-hybrid-board-layer");
    expect(off).toContain('data-hybrid-phase="off"');
    expect(off).toContain('data-hybrid-weather="none"');

    setLivingSwitch(s, "lighting", true);
    setLivingSwitch(s, "weatherParticles", true);
    const on = renderToStaticMarkup(
      <HybridBoardView
        snapshot={snap}
        buildings={s.buildings}
        lighting={lightingSnapshot(s)}
        weather={weatherParticleSnapshot(s)}
      />,
    );
    expect(on).toContain(`data-hybrid-phase="${lightingSnapshot(s)!.timeOfDay}"`);
    expect(on).toContain(`data-hybrid-weather="${weatherParticleSnapshot(s)!.kind}"`);
  });
});
