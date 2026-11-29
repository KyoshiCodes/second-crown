import React from "react";
import {
  getProvince,
  incomingOnHome,
  incomingOnPlayerFlags,
  listMarches,
  type GameState,
} from "@second-crown/sim";
import { TICKS_PER_SECOND } from "@second-crown/shared";
import { BoardWideNotes } from "../BoardLiving";
import { Fold } from "./Fold";
import "./board-info.css";

/**
 * Main-screen cleanup: the board keeps three short floating labels (selected province,
 * active march, fog on the selected tile via the selection note). Everything else lives
 * in BoardInfoFold under the board. Display only: reads existing sim helpers.
 */

export type BoardMarchView = { tone: "warn" | "you"; text: string };

function secsUntil(state: GameState, tick: number): number {
  return Math.max(0, Math.ceil((tick - state.meta.tick) / TICKS_PER_SECOND));
}

/** One line: a hostile column on your ground beats your own columns. Null when nothing is moving. */
export function boardMarchView(state: GameState): BoardMarchView | null {
  const hostile = [...incomingOnHome(state), ...incomingOnPlayerFlags(state)].sort((a, b) => a.arrivesTick - b.arrivesTick);
  if (hostile.length > 0) {
    const first = hostile[0];
    const home = first.toId === state.board.homeProvinceId;
    const dest = getProvince(state, first.toId);
    const where = home ? "your gates" : dest ? `flag ${dest.x},${dest.y}` : "a flag";
    const more = hostile.length > 1 ? ` · +${hostile.length - 1}` : "";
    return { tone: "warn", text: `Hostile column to ${where} · ${secsUntil(state, first.arrivesTick)}s${more}` };
  }
  const mine = listMarches(state)
    .filter((m) => m.realmId === "player")
    .sort((a, b) => a.arrivesTick - b.arrivesTick);
  if (mine.length === 0) return null;
  const first = mine[0];
  const dest = getProvince(state, first.toId);
  const where = dest ? `${dest.x},${dest.y}` : "the road";
  const label = mine.length === 1 ? "1 column out" : `${mine.length} columns out`;
  return { tone: "you", text: `${label} · next at ${where} in ${secsUntil(state, first.arrivesTick)}s` };
}

/** Short floating tag (top-left of the board) for the active march. Hidden when no column moves. */
export function BoardMarchTag(props: { state: GameState | undefined; visible: boolean }) {
  const { state, visible } = props;
  if (!visible || !state) return null;
  const v = boardMarchView(state);
  if (!v) return null;
  return (
    <div className={`sc-board-march-tag is-${v.tone}`} role="status" aria-label="Active march">
      <span className="sc-board-march-pip" aria-hidden="true" />
      <span>{v.text}</span>
    </div>
  );
}

/** Collapsible "Board info": the wide-board notes that used to float over the map. */
export function BoardInfoFold(props: { state: GameState | undefined; visible: boolean }) {
  const { state, visible } = props;
  if (!visible || !state) return null;
  return (
    <Fold id="board-info" noisy defaultOpen={false} className="sc-board-info" title="Board info" summary="Scale, terrain, weather, light, last battle">
      <div className="sc-board-info-list">
        <BoardWideNotes state={state} />
      </div>
    </Fold>
  );
}
