import React from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";
import { SystemUpgradeNotice } from "./SystemUpgradeNotice";

describe("SystemUpgradeNotice", () => {
  it("renders a non-blocking status with a hide button", () => {
    const html = renderToStaticMarkup(<SystemUpgradeNotice initiallyHidden={false} />);
    expect(html).toContain("System upgrade in progress");
    expect(html).toContain('role="status"');
    expect(html).toContain("Hide upgrade notice");
  });

  it("renders nothing once hidden", () => {
    expect(renderToStaticMarkup(<SystemUpgradeNotice initiallyHidden />)).toBe("");
  });
});
