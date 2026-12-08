import { describe, expect, it } from "vitest";

function readTextFile(relativePath: string): string {
  const proc = (globalThis as {
    process?: { getBuiltinModule?: (id: string) => { readFileSync: (path: URL, encoding: string) => string } };
  }).process;
  const fsMod = proc?.getBuiltinModule?.("node:fs");
  if (!fsMod) throw new Error("node:fs unavailable in test runner");
  return fsMod.readFileSync(new URL(relativePath, import.meta.url), "utf8");
}

describe("Chrome picker active glow (presentation only)", () => {
  const css = readTextFile("./chrome-pick-glow.css");
  const dock = readTextFile("../ThemeDock.tsx");
  const theme = readTextFile("../theme.css");

  it("wires the dedicated CSS into the theme picker's active button", () => {
    expect(dock).toContain('import "./hud/chrome-pick-glow.css";');
    expect(dock).toContain('"sc-chrome-pick is-active"');
    expect(theme).not.toContain("sc-chrome-pick");
  });

  it("is click-transparent and only moves when motion is allowed", () => {
    expect(css).toContain("pointer-events: none;");
    expect(css).toContain("user-select: none;");
    expect(css).toContain("@media (prefers-reduced-motion: no-preference)");
    const outside = css.split("@media")[0];
    expect(outside).not.toContain("animation:");
  });
});
