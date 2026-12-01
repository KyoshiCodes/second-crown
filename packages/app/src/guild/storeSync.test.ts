import { describe, expect, it } from "vitest";
import { WIRE_STORE_MAX, applyServerMatch, matchServer, sameStores, toWireStores } from "./storeSync";

describe("store sync", () => {
  it("turns local resources into whole wire stores within the wire range", () => {
    expect(toWireStores({ food: "120.9", wood: "75", stone: "-3", gold: "1e12" })).toEqual({
      Food: 120, Wood: 75, Stone: 0, Gold: WIRE_STORE_MAX,
    });
    expect(toWireStores({})).toEqual({ Food: 0, Wood: 0, Stone: 0, Gold: 0 });
    expect(toWireStores(null)).toBeNull();
  });

  it("compares stores", () => {
    const a = { Food: 1, Wood: 2, Stone: 3, Gold: 4 };
    expect(sameStores(a, { ...a })).toBe(true);
    expect(sameStores(a, { ...a, Gold: 5 })).toBe(false);
    expect(sameStores(a, null)).toBe(false);
  });

  it("sets the strip to the server's count, keeping changes made while the request was in flight", () => {
    const reported = { Food: 100, Wood: 50, Stone: 10, Gold: 5 };
    // Server confirmed a 25 Wood donation; meanwhile the local economy earned 3 Food.
    const server = { Food: 100, Wood: 25, Stone: 10, Gold: 5 };
    expect(matchServer({ food: "103", wood: "50", stone: "10", gold: "5" }, server, reported)).toEqual({
      food: "103", wood: "25", stone: "10", gold: "5",
    });
  });

  it("drops growth the server did not accept, never goes below zero, and keeps excess above the wire maximum", () => {
    const reported = { Food: 20_000, Wood: 0, Stone: 0, Gold: WIRE_STORE_MAX };
    const server = { Food: 5_000, Wood: 0, Stone: 0, Gold: WIRE_STORE_MAX - 100 };
    const next = matchServer({ food: "20000", wood: "-5", stone: "0", gold: "3000000000" }, server, reported);
    expect(next.food).toBe("5000");
    expect(next.wood).toBe("0");
    expect(Number(next.gold)).toBe(3_000_000_000 - 100);
  });

  it("leaves a store it cannot read as a finite number unchanged", () => {
    const s = { Food: 0, Wood: 0, Stone: 0, Gold: 0 };
    expect(matchServer({ food: "1e400", wood: "0", stone: "0", gold: "0" }, s, s)).not.toHaveProperty("food");
  });

  it("records the match as a player input", () => {
    const st = { meta: { tick: 42 }, resources: { food: "10", wood: "50", stone: "0", gold: "0", mana: "7" }, inputLog: [] as never[] };
    const reported = { Food: 10, Wood: 50, Stone: 0, Gold: 0 };
    applyServerMatch(st, { ...reported, Wood: 25 }, reported);
    expect(st.resources).toEqual({ food: "10", wood: "25", stone: "0", gold: "0", mana: "7" });
    expect(st.inputLog).toHaveLength(1);
    expect(st.inputLog[0]).toMatchObject({ tick: 42, type: "server_stores_match", issuerId: "player" });
  });
});
