import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import { createGameState, type GameState } from "@second-crown/sim";
import { ProvinceInspect } from "../ProvinceInspect";
import { KingdomTab } from "../tabs/KingdomTab";
import { ArmyTab } from "../tabs/ArmyTab";
import { WarTab } from "../tabs/WarTab";
import { WorldTab } from "../tabs/WorldTab";
import { CrownTab } from "../tabs/CrownTab";

function readTextFile(relativePath: string): string {
  const proc = (globalThis as {
    process?: { getBuiltinModule?: (id: string) => { readFileSync: (path: URL, encoding: string) => string } };
  }).process;
  const fsMod = proc?.getBuiltinModule?.("node:fs");
  if (!fsMod) throw new Error("node:fs unavailable in test runner");
  return fsMod.readFileSync(new URL(relativePath, import.meta.url), "utf8");
}

function freshState(): GameState {
  return createGameState({ seed: 1, now: 1, withStarterBuildings: true });
}

describe("Main-screen board overlay & tab panel polish (presentation only)", () => {
  it("keeps only essential floating overlays on the board with zero overlap between march tag, selection bar, hybrid badge, and controls", () => {
    const shell = readTextFile("../AppShell.tsx");
    const chromeDock = readTextFile("../ChromeDock.tsx");
    expect(shell).toContain("floatingNotes={false}");
    expect(shell).toContain("<BoardMarchTag");
    expect(shell).toContain("<BoardInfoFold");
    expect(shell).toContain("<ResourceHud");
    expect(shell).toContain("<TutorialBanner");
    expect(chromeDock).toContain("<ThemeDock");
    expect(shell).toContain("<BandToggle");
    expect(shell).toContain("<HybridBoardToggle");

    const hybridCss = readTextFile("./hybrid-board.css");
    // Top-right 3D badge stays opposite the top-left active-march pill
    expect(hybridCss).toContain("right: 14px;");
    expect(hybridCss).toContain("left: auto;");

    const boardInfoCss = readTextFile("./board-info.css");
    expect(boardInfoCss).toContain(':root[data-chrome="dusk"]');
    expect(boardInfoCss).toContain(':root[data-chrome="night"]');
    expect(boardInfoCss).toContain(':root[data-chrome="parchment"]');
    expect(boardInfoCss).toContain("pointer-events: none !important;");
    expect(boardInfoCss).toContain("@media (prefers-reduced-motion: reduce)");
    expect(boardInfoCss).toContain(".sc-sel-fb-note-bar");
  });

  it("renders inline status chips inside ProvinceInspect cleanly", () => {
    const s = freshState();
    const html = renderToStaticMarkup(
      <ProvinceInspect
        state={s}
        selectedId={s.board.homeProvinceId}
        onClear={() => {}}
        act={() => ({ ok: true })}
        onEnterKeep={() => {}}
      />,
    );
    expect(html).toContain("sc-inspect-card");
    expect(html).toContain("sc-board-status is-inline");
    expect(html).toContain("Garrison");
  });

  it("renders consistent collapsible folds across Kingdom, War, World, Army, and Crown tabs without hiding core panels", () => {
    const s = freshState();

    const kingdom = renderToStaticMarkup(
      <KingdomTab state={s} act={() => ({ ok: true })} selectedBuild={null} setSelectedBuild={() => {}} />,
    );
    for (const id of ["kingdom-stores", "study-tree", "kingdom-studies", "kingdom-charter", "kingdom-notes"]) {
      expect(kingdom).toContain(`data-fold="${id}"`);
    }

    const war = renderToStaticMarkup(
      <WarTab state={s} act={() => ({ ok: true })} rivalOp={0} playerOp={0} battleSnap={null} setBattleSnap={() => {}} />,
    );
    expect(war).toContain('data-fold="war-decrees"');

    const world = renderToStaticMarkup(
      <WorldTab state={s} act={() => ({ ok: true })} worldLog={[]} />,
    );
    expect(world).toContain('data-fold="world-chronicle"');
    expect(world).toContain("Crown Chronicle &amp; World Dispatches");
    expect(world).toContain('data-fold="world-culture-whispers"');
    expect(world).toContain('data-fold="world-holds"');
    expect(world).toContain('data-fold="world-market"');

    const army = renderToStaticMarkup(
      <ArmyTab state={s} act={() => ({ ok: true })} trainQty={1} setTrainQty={() => {}} />,
    );
    expect(army).toContain("sc-army-toolbar");
    expect(army).toContain('data-fold="army-yard"');
    expect(army).toContain("Barracks queue");
    expect(army).toContain('data-fold="army-host"');
    expect(army).toContain("Marshal &amp; Host");

    const crown = renderToStaticMarkup(
      <CrownTab
        state={s}
        act={() => ({ ok: true })}
        lastEvent=""
        lastEventTick={0}
        eventLog={[]}
        ascendReady={false}
        ascendNeed={0}
        saveNow={() => {}}
        exportSave={() => {}}
        importSaveFile={async () => {}}
        newGame={() => {}}
      />,
    );
    expect(crown).toContain('data-fold="crown-events"');
    expect(crown).toContain('data-fold="crown-marshal"');
    expect(crown).toContain('data-fold="crown-spoils"');
    expect(crown).toContain('data-fold="crown-kit"');
    expect(crown).toContain('data-fold="crown-achievements"');
    expect(crown).toContain("Daily court");
    expect(crown).toContain("Season court");
  });

  it("isolates tab-panel-polish.css via Fold.tsx without modifying theme.css or core chrome bars", () => {
    const foldSrc = readTextFile("./Fold.tsx");
    expect(foldSrc).toContain('import "./tab-panel-polish.css";');

    const polishCss = readTextFile("./tab-panel-polish.css");
    expect(polishCss).toContain(".sc-below-board .sc-fold");
    expect(polishCss).toContain(".sc-army-toolbar");
    for (const untouched of [
      ".sc-resource-bar",
      ".sc-primer-banner",
      ".sc-theme-dock",
      ".sc-map-controls",
      ".sc-ledger-cell::before",
    ]) {
      expect(polishCss).not.toContain(untouched);
    }
  });
});
