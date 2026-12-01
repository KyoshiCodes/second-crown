// Raid rules (raidrules.mjs) against results exported from the C# core (godot/core/Game.Core).
// The same attacker, target revision and times must give the same fight, loot, damage and replay in both.
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import {
  fnv1a64, Rng, resolveRaid, applyRaid, fighterFrom, targetFrom, seedProvinces, saneFighter, tileLabel, MARCH_MS,
  ledgerToJson, ledgerFromJson, WireError,
} from "./raidrules.mjs";

const fixtures = JSON.parse(fs.readFileSync(new URL("./raid-parity.fixtures.json", import.meta.url), "utf8"));

test("FNV-1a 64 and SplitMix64 match their reference values", () => {
  assert.equal(fnv1a64(""), 0xcbf29ce484222325n);
  assert.equal(fnv1a64("a"), 0xaf63dc4c8601ec8cn);
  const rng = new Rng(0n);
  assert.equal(rng.nextU64(), 0xe220a8397b1dcdafn);
  assert.equal(rng.next(1), 0); // draws nothing
  assert.equal(rng.range(5, 5), 5);
});

test("every exported C# raid resolves to the same result here", () => {
  assert.ok(fixtures.cases.length >= 8);
  const outcomes = new Set();
  for (const c of fixtures.cases) {
    const attacker = fighterFrom(c.attacker);
    const target = targetFrom(c.target);
    const result = resolveRaid(c.attackerId, attacker, target, c.declared, c.declared + MARCH_MS);
    assert.deepEqual(result, c.result, `${c.attackerId} on ${c.target.id}`);
    assert.deepEqual(applyRaid(target, result), c.after);
    outcomes.add(result.outcome);
  }
  assert.deepEqual([...outcomes].sort(), ["Repelled", "Victory"]);
});

test("the same inputs always give the same result", () => {
  const [ford] = seedProvinces();
  const a = { name: "Aster", att: 30, str: 30, def: 30, hp: 80, attB: 10, strB: 10, defB: 10, speed: 4, style: "Strength" };
  const one = resolveRaid("p-1", a, ford, 1764500000000, 1764500030000);
  assert.deepEqual(resolveRaid("p-1", structuredClone(a), structuredClone(ford), 1764500000000, 1764500030000), one);
  assert.notEqual(resolveRaid("p-1", a, ford, 1764500000001, 1764500030001).seed, one.seed);
});

test("seeded provinces match the C# seed", () => {
  const fromCs = new Map(fixtures.cases.filter((c) => c.target.kind === "Province").map((c) => [c.target.id, { ...c.target, revision: 1 }]));
  for (const p of seedProvinces()) if (fromCs.has(p.id)) assert.deepEqual(p, fromCs.get(p.id));
  assert.equal(fromCs.size, 3);
});

test("client numbers are clamped; malformed wire is refused", () => {
  const f = saneFighter({ name: "  ", att: 500, str: -4, def: 2.7, hp: 0, attB: 9999, strB: -9999, speed: 99, style: "Magic" });
  assert.deepEqual(f, { name: "Raider", att: 99, str: 1, def: 2, hp: 1, attB: 300, strB: -300, defB: 0, speed: 8, style: "Attack" });
  assert.throws(() => targetFrom({ kind: "Castle", id: "x", defender: {} }), WireError);
  assert.throws(() => targetFrom({ kind: "Province", id: "", defender: {} }), WireError);
  assert.throws(() => targetFrom({ kind: "Province", id: "p" }), WireError);
  assert.throws(() => fighterFrom({ att: "12" }), WireError);
  assert.equal(tileLabel({ kind: "LumberCamp", label: "" }), "Lumber Camp");
  assert.equal(tileLabel({ kind: "WallsCorner", label: "" }), "Walls");
});

test("the ledger round-trips", () => {
  const targets = seedProvinces();
  const text = ledgerToJson({ revision: 7, nextId: 3, targets, raids: [] }, 1764500000000);
  const back = ledgerFromJson(text);
  assert.deepEqual(back, { revision: 7, nextId: 3, targets, raids: [] });
  assert.throws(() => ledgerFromJson("{}"), WireError);
});
