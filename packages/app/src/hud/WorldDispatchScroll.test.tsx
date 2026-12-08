import { describe, expect, it } from "vitest";

function readTextFile(relativePath: string): string {
  const proc = (globalThis as {
    process?: { getBuiltinModule?: (id: string) => { readFileSync: (path: URL, encoding: string) => string } };
  }).process;
  const fsMod = proc?.getBuiltinModule?.("node:fs");
  if (!fsMod) throw new Error("node:fs unavailable in test runner");
  return fsMod.readFileSync(new URL(relativePath, import.meta.url), "utf8");
}

describe("World dispatch scroll sway (presentation only)", () => {
  const css = readTextFile("./world-dispatch-scroll.css");
  const dock = readTextFile("../ChromeDock.tsx");
  const theme = readTextFile("../theme.css");

  it("wires the dedicated CSS into the chrome dock's World dispatch chip", () => {
    expect(dock).toContain('import "./hud/world-dispatch-scroll.css";');
    expect(dock).toContain('className="sc-world-dispatch-scroll"');
    expect(theme).not.toContain("sc-world-dispatch");
  });

  it("is click-transparent and only moves when motion is allowed", () => {
    expect(css).toContain("pointer-events: none;");
    expect(css).toContain("user-select: none;");
    expect(css).toContain("@media (prefers-reduced-motion: no-preference)");
    const outside = css.split("@media")[0];
    expect(outside).not.toContain("animation:");
  });
});
