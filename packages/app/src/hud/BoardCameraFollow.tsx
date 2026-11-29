import React from "react";
import { CANVAS_W, CANVAS_H } from "@second-crown/render";

/** Board camera as emitted by packages/render on every board-band transform. */
export interface BoardCameraDetail {
  zoomRatio: number;
  panX: number;
  panY: number;
}

export const BOARD_CAMERA_EVENT = "sc-board-camera";
const IDENTITY: BoardCameraDetail = { zoomRatio: 1, panX: 0, panY: 0 };

/**
 * SVG transform that maps the default-fit board overlay onto the live Pixi camera.
 * Pixi places the board at pan + C/2 + r * (fit - C/2), scaled by r * fit.scale,
 * so the outer step is translate(pan + C/2 * (1 - r)) scale(r).
 */
export function boardCameraTransform(cam: BoardCameraDetail): string {
  const r = Number.isFinite(cam.zoomRatio) && cam.zoomRatio > 0 ? cam.zoomRatio : 1;
  const tx = (Number.isFinite(cam.panX) ? cam.panX : 0) + (CANVAS_W / 2) * (1 - r);
  const ty = (Number.isFinite(cam.panY) ? cam.panY : 0) + (CANVAS_H / 2) * (1 - r);
  return `translate(${tx.toFixed(2)}, ${ty.toFixed(2)}) scale(${r.toFixed(4)})`;
}

/**
 * Keeps the BoardLiving world overlay glued to the Pixi board when the player
 * zooms or pans, so it never floats above the board as a second ghost copy.
 */
export const BoardCameraFollow: React.FC<{ children?: React.ReactNode }> = ({ children }) => {
  const [cam, setCam] = React.useState<BoardCameraDetail>(IDENTITY);
  React.useEffect(() => {
    if (typeof window === "undefined") return;
    const onCam = (ev: Event) => {
      const d = (ev as CustomEvent<BoardCameraDetail>).detail;
      if (d && typeof d.zoomRatio === "number") setCam({ zoomRatio: d.zoomRatio, panX: d.panX, panY: d.panY });
    };
    window.addEventListener(BOARD_CAMERA_EVENT, onCam);
    return () => window.removeEventListener(BOARD_CAMERA_EVENT, onCam);
  }, []);
  return (
    <g className="sc-board-camera-follow" transform={boardCameraTransform(cam)} style={{ pointerEvents: "none" }}>
      {children}
    </g>
  );
};
