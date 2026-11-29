import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import { createGameState, type GameState } from "@second-crown/sim";
import { BoardLiving } from "../BoardLiving";
import { BoardStatus } from "../BoardStatus";
import { BoardInfoFold, BoardMarchTag, boardMarchView } from "./BoardInfo";
import { WarTab } from "../tabs/WarTab";
import { CrownTab } from "../tabs/CrownTab";

function freshState(): GameState {
  return createGameState({ seed: 1, now: 1, withStarterBuildings: false });
}

const WIDE_NOTES = ["sc-bscale-note", "sc-benv-note", "sc-bmood-pill", "sc-bwind-pill"];

describe("Main-screen cleanup (presentation only)", () => {
  it("drops wide-board notes from the floating overlay when floatingNotes is off, keeping the selection note", () => {
    const s = freshState();
    const home = s.board.homeProvinceId;
    const on = renderToStaticMarkup(<BoardLiving visible state={s} selectedId={home} />);
    const off = renderToStaticMarkup(<BoardLiving visible state={s} selectedId={home} floatingNotes={false} />);
    expect(WIDE_NOTES.some((c) => on.includes(c))).toBe(true);
    for (const c of WIDE_NOTES) expect(off).not.toContain(c);
    expect(off).not.toContain("sc-board-status-tether");
    expect(off).toContain("sc-sel-fb-note-bar");
  });

  it("lists the wide-board notes inside the Board info fold", () => {
    const s = freshState();
    const html = renderToStaticMarkup(<BoardInfoFold state={s} visible />);
    expect(html).toContain('data-fold="board-info"');
    expect(html).toContain("Board info");
    expect(renderToStaticMarkup(<BoardInfoFold state={s} visible={false} />)).toBe("");
  });

  it("shows the march tag only when a column moves", () => {
    const s = freshState();
    expect(boardMarchView(s)).toBeNull();
    expect(renderToStaticMarkup(<BoardMarchTag state={s} visible />)).toBe("");
  });

  it("renders the inline status row without owner/stock (the inspect card already shows them)", () => {
    const s = freshState();
    const html = renderToStaticMarkup(<BoardStatus state={s} selectedId={s.board.homeProvinceId} visible inline />);
    expect(html).toContain("sc-board-status is-inline");
    expect(html).toContain("Garrison");
    expect(html).not.toContain("is-owner");
  });

  it("moves Decrees from the Crown tab into the War tab", () => {
    const s = freshState();
    const war = renderToStaticMarkup(
      <WarTab state={s} act={() => ({ ok: true })} rivalOp={0} playerOp={0} battleSnap={null} setBattleSnap={() => {}} />,
    );
    expect(war).toContain('data-fold="war-decrees"');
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
    expect(crown).not.toContain('data-fold="war-decrees"');
  });
});
