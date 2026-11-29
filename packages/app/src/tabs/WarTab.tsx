import React from "react";
import type { GameState } from "@second-crown/sim";
import { WarRoom } from "../WarRoom";
import type { BattleSnap } from "../BattleVisual";
import type { ActFn } from "../game/useGameEngine";
import { DecreesPanel } from "../DecreesPanel";
import { Fold } from "../hud/Fold";

export function WarTab(props: {
  state: GameState | undefined;
  act: ActFn;
  rivalOp: number;
  playerOp: number;
  battleSnap: BattleSnap | null;
  setBattleSnap: (snap: BattleSnap | null) => void;
}) {
  // Columns, incoming, scouts, gathers, garrisons and the last battle live in WarRoom.
  // Decrees moved here from the Crown tab (main-screen cleanup), folded.
  return (
    <>
      <WarRoom {...props} />
      <Fold id="war-decrees" noisy title="Decrees" summary="Wartime and realm decrees">
        <DecreesPanel state={props.state} act={props.act} />
      </Fold>
    </>
  );
}
