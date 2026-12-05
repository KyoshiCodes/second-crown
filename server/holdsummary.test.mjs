import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import { holdSummaryFromSave, HoldSummaryError, MAX_BUILDING_TYPES } from "./holdsummary.mjs";

function save(extra = {}) {
  return {
    meta: { version: 1, seed: 7, tick: 100, lastRealTime: Date.now(), playTimeMs: 10_000 },
    resources: { gold: "300", mana: "2", food: "1200.5", stone: "40", wood: "75", banners: "3" },
    buildings: [
      { id: "b1", typeId: "farm", realmId: "player", x: 1, y: 1, level: 1, completesAtTick: null },
      { id: "b2", typeId: "farm", realmId: "player", x: 2, y: 1, level: 1, completesAtTick: 50 },
      { id: "b3", typeId: "cottage", realmId: "player", x: 3, y: 1, level: 1, completesAtTick: 140 },
      { id: "b4", typeId: "keep", x: 0, y: 0, level: 1, completesAtTick: null },
      { id: "r1", typeId: "barracks", realmId: "rival", x: 9, y: 9, level: 1, completesAtTick: null },
    ],
    units: [], citizens: [], realms: [], characters: [], opinions: [], wars: [], factions: [], inputLog: [], unlocks: [],
    flags: { prestige_level: 2, settlement_name: "  Ashford  " },
    board: {},
    ...extra,
  };
}

test("hold summary reads resources, the player's buildings, prestige and name from the save", () => {
  const h = holdSummaryFromSave(JSON.stringify(save()), 1234.7);
  assert.deepEqual(Object.keys(h.resources), ["food", "wood", "stone", "gold", "mana", "banners"], "known stores first, then the rest");
  assert.equal(h.resources.food, "1200.5", "amounts stay as the save's number strings");
  assert.deepEqual(h.buildings, {
    total: 4,
    building: 1,
    types: [{ type: "farm", count: 2 }, { type: "cottage", count: 1 }, { type: "keep", count: 1 }],
  }, "rival buildings are left out; only a completesAtTick after the save's tick counts as still building");
  assert.equal(h.name, "Ashford");
  assert.equal(h.prestige, 2);
  assert.equal(h.tick, 100);
  assert.equal(h.savedAt, 1234);
});

test("hold summary tolerates missing fields and refuses unreadable text", () => {
  const h = holdSummaryFromSave(JSON.stringify({ meta: {}, resources: { gold: "lots", food: "5" } }), 0);
  assert.deepEqual(h, { name: null, tick: 0, prestige: 0, savedAt: 0, resources: { food: "5" }, buildings: { total: 0, building: 0, types: [] } });
  assert.throws(() => holdSummaryFromSave("{not json", 0), HoldSummaryError);
  assert.throws(() => holdSummaryFromSave("[]", 0), HoldSummaryError);
  const many = Array.from({ length: MAX_BUILDING_TYPES + 5 }, (_, i) => ({ id: `b${i}`, typeId: `t${String(i).padStart(2, "0")}` }));
  const capped = holdSummaryFromSave(JSON.stringify(save({ buildings: many })), 0);
  assert.equal(capped.buildings.types.length, MAX_BUILDING_TYPES);
  assert.equal(capped.buildings.total, MAX_BUILDING_TYPES + 5, "the total still counts every building");
});

test("live server: GET /hold/summary needs a token, reads only the caller's save and writes nothing", async (t) => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-holdsummary-"));
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
    env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: path.join(dir, "no-dist") },
    stdio: ["ignore", "pipe", "pipe"], windowsHide: true,
  });
  t.after(async () => {
    if (child.exitCode === null) { child.kill(); await once(child, "exit"); }
    fs.rmSync(dir, { recursive: true, force: true });
  });
  await new Promise((resolve, reject) => {
    const timeout = setTimeout(() => reject(new Error("Server startup timed out")), 10000);
    child.stdout.once("data", () => { clearTimeout(timeout); resolve(); });
    child.once("exit", (code) => { clearTimeout(timeout); reject(new Error("Server exited: " + code)); });
  });
  const base = "http://127.0.0.1:" + port;
  const guest = async () => (await fetch(base + "/guest?name=Holder", { method: "POST" })).json();
  const summary = (token) => fetch(base + "/hold/summary", token ? { headers: { Authorization: `Bearer ${token}` } } : {});

  assert.equal((await summary()).status, 401, "no token, no summary");
  assert.equal((await summary("not-a-real-token")).status, 401);

  const ann = await guest();
  const ben = await guest();
  const empty = await summary(ann.token);
  assert.equal(empty.status, 200);
  assert.equal(empty.headers.get("cache-control"), "no-store");
  assert.deepEqual(await empty.json(), { hold: null }, "no save yet");
  assert.ok(!fs.existsSync(path.join(dir, "saves", `${ann.id}.json`)), "a summary read writes no save");

  const put = await fetch(base + "/save", {
    method: "PUT", headers: { Authorization: `Bearer ${ann.token}`, "Content-Type": "application/json" }, body: JSON.stringify(save()),
  });
  assert.equal(put.status, 200);
  const file = path.join(dir, "saves", `${ann.id}.json`);
  const before = fs.readFileSync(file, "utf8");
  const mtime = fs.statSync(file).mtimeMs;

  const mine = await (await summary(ann.token)).json();
  assert.equal(mine.hold.name, "Ashford");
  assert.equal(mine.hold.resources.gold, "300");
  assert.equal(mine.hold.buildings.total, 4);
  assert.ok(mine.hold.savedAt > 0, "savedAt is when the server accepted the save");
  assert.equal(fs.readFileSync(file, "utf8"), before, "the save is unchanged");
  assert.equal(fs.statSync(file).mtimeMs, mtime);
  assert.deepEqual(await (await summary(ben.token)).json(), { hold: null }, "another account never sees ann's hold");

  fs.writeFileSync(file, "{broken");
  const bad = await summary(ann.token);
  assert.equal(bad.status, 503, "an unreadable save is a server problem, not an empty hold");
  assert.equal((await bad.json()).error, "Your saved hold could not be read.");
});
