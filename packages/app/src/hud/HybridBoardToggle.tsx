import React from "react";
import "./hybrid-board.css";

/**
 * Compact 2.5D / 3D toggle button in `.sc-map-controls`.
 * Hides cleanly when `hybridBoardSnapshot(state)` is null (`living_hybrid_board` off)
 * or outside the board camera band.
 */
export const HybridBoardToggle: React.FC<{
  available: boolean;
  enabled: boolean;
  onToggle: () => void;
}> = ({ available, enabled, onToggle }) => {
  if (!available) return null;

  return (
    <button
      type="button"
      className="sc-hybrid-toggle"
      aria-pressed={enabled}
      data-hybrid-mode={enabled ? "3d" : "2.5d"}
      onClick={onToggle}
      title={enabled ? "Switch back to 2.5D Pixi board" : "Switch to 3D isometric board"}
      aria-label={enabled ? "Switch back to 2.5D Pixi board" : "Switch to 3D isometric board"}
    >
      <span className={`sc-hybrid-seg ${!enabled ? "is-on" : ""}`} aria-hidden="true">
        2.5D
      </span>
      <span className={`sc-hybrid-seg ${enabled ? "is-on" : ""}`} aria-hidden="true">
        3D
      </span>
    </button>
  );
};
