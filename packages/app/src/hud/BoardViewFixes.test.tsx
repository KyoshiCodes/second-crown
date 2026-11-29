import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import { CANVAS_W, CANVAS_H, clampZoomForBand, HOLD_MIN_ZOOM, MIN_CAMERA_ZOOM, MAX_CAMERA_ZOOM, ZOOM_THRESHOLD } from "@second-crown/render";
import { BoardCameraFollow, boardCameraTransform } from "./BoardCameraFollow";
import { isMusicBoardFocused, setMusicBoardFocus } from "../music";

describe("board view fixes: hum, floating overlay, zoom band", () => {
  it("zoom stays inside the current band (Board zoom-in never flips to Hold, Hold zoom-out never flips to Board)", () => {
    expect(clampZoomForBand(1.4, "board")).toBe(1.4);
    expect(clampZoomForBand(0.1, "board")).toBe(MIN_CAMERA_ZOOM);
    expect(clampZoomForBand(9, "board")).toBe(MAX_CAMERA_ZOOM);
    expect(HOLD_MIN_ZOOM).toBeGreaterThan(ZOOM_THRESHOLD);
    expect(clampZoomForBand(0.5, "hold")).toBe(HOLD_MIN_ZOOM);
    expect(clampZoomForBand(1.25, "hold")).toBe(1.25);
    expect(clampZoomForBand(9, "hold")).toBe(MAX_CAMERA_ZOOM);
  });

  it("BoardLiving overlay follows the Pixi board camera instead of floating at the default fit", () => {
    expect(boardCameraTransform({ zoomRatio: 1, panX: 0, panY: 0 })).toBe("translate(0.00, 0.00) scale(1.0000)");
    const t = boardCameraTransform({ zoomRatio: 2, panX: 10, panY: -5 });
    expect(t).toBe(`translate(${(10 - CANVAS_W / 2).toFixed(2)}, ${(-5 - CANVAS_H / 2).toFixed(2)}) scale(2.0000)`);
    expect(boardCameraTransform({ zoomRatio: Number.NaN, panX: 0, panY: 0 })).toContain("scale(1.0000)");
    const html = renderToStaticMarkup(
      <svg>
        <BoardCameraFollow>
          <circle r={1} />
        </BoardCameraFollow>
      </svg>,
    );
    expect(html).toContain("sc-board-camera-follow");
  });

  it("board focus toggles the music drone guard", () => {
    setMusicBoardFocus(true);
    expect(isMusicBoardFocused()).toBe(true);
    setMusicBoardFocus(false);
    expect(isMusicBoardFocused()).toBe(false);
  });
});
