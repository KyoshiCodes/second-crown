// ADR-012: POST /intent refuses without a live Bearer token and answers 400 to a malformed body. Train and trade are
// stubs (501, nothing read or written). A farm build is real: 409 "stale" on a wrong baseSavedAt, 400 when the sim
// refuses the tile, and on success one save write through the save gate with the full GET /hold/summary in the reply.
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import { loadSimFromSource } from "./hold.mjs";

/** Every file under dir with its bytes, so a test can prove a request wrote nothing. */
function snapshot(dir) {
  const out = {};
  const walk = (d) => {
    for (const e of fs.readdirSync(d, { withFileTypes: true })) {
      const p = path.join(d, e.name);
      if (e.isDirectory()) walk(p);
      else out[path.relative(dir, p)] = fs.readFileSync(p, "utf8");
    }
  };
  walk(dir);
  return out;
}

/** A live server on a free port with its own data folder. Returns { dir, base }. */
async function startServer(t) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-intent-"));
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
  return { dir, base: "http://127.0.0.1:" + port };
}

const NO_BODY = Symbol("no body");
function intentClient(base) {
  return (token, method = "POST", sent) => fetch(base + "/intent", {
    method,
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    ...(method === "POST" && sent !== NO_BODY && sent !== undefined ? { body: sent } : {}),
  });
}

test("live server: POST /intent — 401 without a live token, 400 for a bad body, 501 for train or trade, 409 for a stale build, and none of it writes", async (t) => {
  const { dir, base } = await startServer(t);
  const post = intentClient(base);
  const body = JSON.stringify({ action: "build", args: { typeId: "farm", x: 3, y: 4 }, baseSavedAt: 1 });
  const intent = (token, method = "POST", sent = body) => post(token, method, sent);

  const none = await intent();
  assert.equal(none.status, 401, "no token, no intent");
  assert.equal(none.headers.get("www-authenticate"), "Bearer");
  assert.equal(none.headers.get("cache-control"), "no-store");
  assert.ok(none.headers.get("date"), "401 reply includes Date");
  assert.equal((await none.json()).ok, false);
  assert.equal((await intent("not-a-real-token")).status, 401, "an unknown token is refused");

  const guest = await (await fetch(base + "/guest?name=Intender", { method: "POST" })).json();
  const noSave = await intent(guest.token);
  assert.equal(noSave.status, 409, "a build with no saved hold has no current savedAt, so it is stale");
  assert.deepEqual(await noSave.json(), { ok: false, error: "stale" });
  assert.equal(fs.existsSync(path.join(dir, "saves", `${guest.id}.json`)), false, "a refused build makes no save");
  const put = await fetch(base + "/save", {
    method: "PUT",
    headers: { Authorization: `Bearer ${guest.token}`, "Content-Type": "application/json" },
    body: JSON.stringify({
      meta: { version: 1, seed: 7, tick: 10, lastRealTime: Date.now(), playTimeMs: 1000 },
      resources: { food: "10", wood: "10" }, buildings: [], units: [], citizens: [], realms: [], characters: [],
      opinions: [], wars: [], factions: [], inputLog: [], unlocks: [], flags: {}, board: {},
    }),
  });
  assert.equal(put.status, 200, "a save exists, so the stub has something it must leave alone");

  const before = snapshot(dir);
  const stale = await intent(guest.token);
  assert.equal(stale.status, 409, "a build whose baseSavedAt is not the save's savedAt is stale");
  assert.equal(stale.headers.get("cache-control"), "no-store");
  assert.ok(stale.headers.get("date"), "409 reply includes Date");
  assert.deepEqual(await stale.json(), { ok: false, error: "stale" });
  const good = { action: "build", args: { typeId: "farm", x: 0, y: 12 }, baseSavedAt: 1765500000000 };
  const goodReply = await intent(guest.token, "POST", JSON.stringify(good));
  assert.equal(goodReply.status, 409, "the locked request shape is accepted, then refused as stale");
  assert.deepEqual(await goodReply.json(), { ok: false, error: "stale" });
  const trade = { action: "trade", args: { give: "food", get: "gold", amount: 20 }, baseSavedAt: 1765500000000 };
  for (const sent of [trade, { ...trade, baseSavedAt: 0 }, { ...trade, args: { give: "gold", get: "stone", amount: 1 } }]) {
    const tradeReply = await intent(guest.token, "POST", JSON.stringify(sent));
    assert.equal(tradeReply.status, 501, "the trade request shape is accepted, then not implemented");
    assert.equal(tradeReply.headers.get("cache-control"), "no-store");
    assert.ok(tradeReply.headers.get("date"), "501 trade reply includes Date");
    assert.deepEqual(await tradeReply.json(), { ok: false, error: "intent not implemented" });
  }
  const train = { action: "train", args: { typeId: "militia" }, baseSavedAt: 1765500000000 };
  for (const sent of [train, { ...train, baseSavedAt: 0 }]) {
    const trainReply = await intent(guest.token, "POST", JSON.stringify(sent));
    assert.equal(trainReply.status, 501, "the train request shape is accepted, then not implemented");
    assert.equal(trainReply.headers.get("cache-control"), "no-store");
    assert.ok(trainReply.headers.get("date"), "501 train reply includes Date");
    assert.deepEqual(await trainReply.json(), { ok: false, error: "intent not implemented" });
  }

  const without = (k) => { const o = structuredClone(good); delete o[k]; return o; };
  const withArgs = (patch) => ({ ...good, args: { ...good.args, ...patch } });
  const bad = [
    ["no body", NO_BODY],
    ["empty body", ""],
    ["not JSON", "{ action: build"],
    ["JSON null", "null"],
    ["a JSON array", JSON.stringify([good])],
    ["a JSON string", JSON.stringify("build")],
    ["no action", JSON.stringify(without("action"))],
    ["no args", JSON.stringify(without("args"))],
    ["no baseSavedAt", JSON.stringify(without("baseSavedAt"))],
    ["another action", JSON.stringify({ ...good, action: "demolish" })],
    ["train with build args", JSON.stringify({ ...good, action: "train" })],
    ["build with train args", JSON.stringify({ ...train, action: "build" })],
    ["train with no args", JSON.stringify({ action: "train", baseSavedAt: 1 })],
    ["train with no baseSavedAt", JSON.stringify({ action: "train", args: { typeId: "militia" } })],
    ["train args not an object", JSON.stringify({ ...train, args: "militia" })],
    ["train args an array", JSON.stringify({ ...train, args: ["militia"] })],
    ["train args empty", JSON.stringify({ ...train, args: {} })],
    ["train another typeId", JSON.stringify({ ...train, args: { typeId: "archer" } })],
    ["train typeId not a string", JSON.stringify({ ...train, args: { typeId: 1 } })],
    ["train with a count", JSON.stringify({ ...train, args: { typeId: "militia", count: 5 } })],
    ["train an extra top-level key", JSON.stringify({ ...train, state: {} })],
    ["train baseSavedAt a string", JSON.stringify({ ...train, baseSavedAt: "1" })],
    ["train baseSavedAt negative", JSON.stringify({ ...train, baseSavedAt: -1 })],
    ["train baseSavedAt fractional", JSON.stringify({ ...train, baseSavedAt: 2.5 })],
    ["train action capitalised", JSON.stringify({ ...train, action: "Train" })],
    ["trade with no args", JSON.stringify({ action: "trade", baseSavedAt: 1 })],
    ["trade with no baseSavedAt", JSON.stringify({ action: "trade", args: trade.args })],
    ["trade args not an object", JSON.stringify({ ...trade, args: "food" })],
    ["trade args an array", JSON.stringify({ ...trade, args: ["food", "gold", 20] })],
    ["trade args empty", JSON.stringify({ ...trade, args: {} })],
    ["trade give missing", JSON.stringify({ ...trade, args: { get: "gold", amount: 20 } })],
    ["trade get missing", JSON.stringify({ ...trade, args: { give: "food", amount: 20 } })],
    ["trade amount missing", JSON.stringify({ ...trade, args: { give: "food", get: "gold" } })],
    ["trade unknown give", JSON.stringify({ ...trade, args: { ...trade.args, give: "mana" } })],
    ["trade unknown get", JSON.stringify({ ...trade, args: { ...trade.args, get: "diamonds" } })],
    ["trade give equals get", JSON.stringify({ ...trade, args: { ...trade.args, get: "food" } })],
    ["trade give not a string", JSON.stringify({ ...trade, args: { ...trade.args, give: 1 } })],
    ["trade amount zero", JSON.stringify({ ...trade, args: { ...trade.args, amount: 0 } })],
    ["trade amount negative", JSON.stringify({ ...trade, args: { ...trade.args, amount: -20 } })],
    ["trade amount fractional", JSON.stringify({ ...trade, args: { ...trade.args, amount: 2.5 } })],
    ["trade amount a string", JSON.stringify({ ...trade, args: { ...trade.args, amount: "20" } })],
    ["trade an extra args key", JSON.stringify({ ...trade, args: { ...trade.args, offerId: "food_gold" } })],
    ["trade an extra top-level key", JSON.stringify({ ...trade, state: {} })],
    ["trade baseSavedAt a string", JSON.stringify({ ...trade, baseSavedAt: "1" })],
    ["trade baseSavedAt negative", JSON.stringify({ ...trade, baseSavedAt: -1 })],
    ["trade baseSavedAt fractional", JSON.stringify({ ...trade, baseSavedAt: 2.5 })],
    ["trade with build args", JSON.stringify({ ...good, action: "trade" })],
    ["build with trade args", JSON.stringify({ ...trade, action: "build" })],
    ["trade action capitalised", JSON.stringify({ ...trade, action: "Trade" })],
    ["an extra top-level key", JSON.stringify({ ...good, state: {} })],
    ["args not an object", JSON.stringify({ ...good, args: "farm" })],
    ["args an array", JSON.stringify({ ...good, args: ["farm", 1, 2] })],
    ["another typeId", JSON.stringify(withArgs({ typeId: "cottage" }))],
    ["x missing", JSON.stringify({ ...good, args: { typeId: "farm", y: 1 } })],
    ["x a string", JSON.stringify(withArgs({ x: "3" }))],
    ["y fractional", JSON.stringify(withArgs({ y: 1.5 }))],
    ["x negative", JSON.stringify(withArgs({ x: -1 }))],
    ["an extra args key", JSON.stringify(withArgs({ count: 2 }))],
    ["baseSavedAt a string", JSON.stringify({ ...good, baseSavedAt: "1" })],
    ["baseSavedAt null", JSON.stringify({ ...good, baseSavedAt: null })],
    ["baseSavedAt negative", JSON.stringify({ ...good, baseSavedAt: -5 })],
    ["baseSavedAt fractional", JSON.stringify({ ...good, baseSavedAt: 1.5 })],
    ["over 1 KiB", JSON.stringify({ ...good, pad: "x".repeat(2048) })],
  ];
  for (const [why, sent] of bad) {
    const r = await intent(guest.token, "POST", sent);
    assert.equal(r.status, 400, `${why} is a bad request`);
    assert.equal(r.headers.get("cache-control"), "no-store", `${why}: no-store`);
    assert.deepEqual(await r.json(), { ok: false, error: "bad request" }, `${why}: refusal body`);
  }
  const badNoToken = await intent(undefined, "POST", "not json");
  assert.equal(badNoToken.status, 401, "the token is checked before the body");

  const wrongMethod = await intent(guest.token, "GET");
  assert.equal(wrongMethod.status, 405, "only POST is routed");
  assert.equal(wrongMethod.headers.get("allow"), "POST");
  assert.equal(wrongMethod.headers.get("cache-control"), "no-store");
  assert.deepEqual(await wrongMethod.json(), { ok: false, error: "method not allowed" });
  assert.equal((await intent()).status, 401);
  assert.deepEqual(snapshot(dir), before, "no save, users.json or any other file changed");
});

test("live server: POST /intent builds a farm through packages/sim and the save gate, and refuses stale or invalid builds without writing", async (t) => {
  const sim = await loadSimFromSource();
  const { dir, base } = await startServer(t);
  const post = intentClient(base);
  const guest = await (await fetch(base + "/guest?name=Farmer", { method: "POST" })).json();
  const auth = { Authorization: `Bearer ${guest.token}` };
  const saveFile = path.join(dir, "saves", `${guest.id}.json`);

  // A real new game, as the web game makes it, plus one finished cottage so a farm has a free work plot.
  const state = sim.createGameState({ seed: 11, now: Date.now(), withStarterBuildings: true });
  state.buildings.push({ id: "b_test_cottage", typeId: "cottage", realmId: "player", x: 5, y: 5, level: 1, completesAtTick: null });
  state.resources.wood = "100";
  let tile = null;
  for (let y = 0; y < 64 && !tile; y++) for (let x = 0; x < 64 && !tile; x++) if (sim.canPlaceType(state, "farm", x, y)) tile = { x, y };
  assert.ok(tile, "the test hold has a free farm tile");
  const put = await fetch(base + "/save", { method: "PUT", headers: { ...auth, "Content-Type": "application/json" }, body: sim.serializeState(state) });
  assert.equal(put.status, 200, "the web game's save is accepted");

  const summary = async () => (await (await fetch(base + "/hold/summary", { headers: auth })).json()).hold;
  const first = await summary();
  const farmsIn = (hold) => hold.buildings.types.find((b) => b.type === "farm")?.count ?? 0;
  const build = (args, baseSavedAt) => post(guest.token, "POST", JSON.stringify({ action: "build", args: { typeId: "farm", ...args }, baseSavedAt }));

  // Stale: any baseSavedAt other than the summary's savedAt. Nothing is written.
  let before = snapshot(dir);
  for (const baseSavedAt of [first.savedAt - 1, first.savedAt + 1, 0]) {
    const r = await build(tile, baseSavedAt);
    assert.equal(r.status, 409, `baseSavedAt ${baseSavedAt} is stale`);
    assert.equal(r.headers.get("cache-control"), "no-store");
    assert.ok(r.headers.get("date"), "409 reply includes Date");
    assert.deepEqual(await r.json(), { ok: false, error: "stale" });
  }
  assert.deepEqual(snapshot(dir), before, "a stale build writes nothing");

  // Invalid: a tile the sim refuses (taken by the cottage, or outside the hold). Nothing is written.
  for (const bad of [{ x: 5, y: 5 }, { x: 9999, y: 9999 }]) {
    const r = await build(bad, first.savedAt);
    assert.equal(r.status, 400, `tile ${bad.x},${bad.y} is refused by the sim`);
    assert.equal(r.headers.get("cache-control"), "no-store");
    assert.deepEqual(await r.json(), { ok: false, error: "bad request" });
  }
  assert.deepEqual(snapshot(dir), before, "an invalid build writes nothing");

  // Success: one farm, paid for by the sim, recorded in the input log, saved, and summarised in the reply.
  const ok = await build(tile, first.savedAt);
  assert.equal(ok.status, 200, "a current, valid farm build is performed");
  assert.equal(ok.headers.get("cache-control"), "no-store");
  assert.ok(ok.headers.get("date"), "200 reply includes Date");
  const reply = await ok.json();
  assert.deepEqual(Object.keys(reply).sort(), ["hold", "ok", "savedAt"], "the locked success shape");
  assert.equal(reply.ok, true);
  assert.ok(Number.isSafeInteger(reply.savedAt) && reply.savedAt > first.savedAt, "savedAt moves on");
  assert.equal(reply.hold.savedAt, reply.savedAt);
  assert.equal(farmsIn(reply.hold), farmsIn(first) + 1, "one more farm");
  assert.equal(reply.hold.buildings.building, first.buildings.building + 1, "the new farm is under construction");
  assert.ok(Number(reply.hold.resources.wood) < Number(first.resources.wood), "the sim took the cost");
  assert.deepEqual(reply.hold, await summary(), "the reply's hold is exactly what GET /hold/summary now says");
  const saved = JSON.parse(fs.readFileSync(saveFile, "utf8"));
  const last = saved.inputLog.at(-1);
  assert.equal(last.type, "build", "the build is a recorded input");
  assert.deepEqual([last.payload.typeId, last.payload.x, last.payload.y], ["farm", tile.x, tile.y]);
  assert.equal(last.tick, saved.meta.tick, "applied at the saved tick");
  assert.equal(saved.meta.tick, state.meta.tick, "no offline settle: the tick does not move");
  assert.ok(saved.buildings.some((b) => b.typeId === "farm" && b.x === tile.x && b.y === tile.y));

  // The old base is now stale, the same tile is now taken, and neither writes.
  before = snapshot(dir);
  const again = await build(tile, first.savedAt);
  assert.equal(again.status, 409, "the base the build used is stale once it lands");
  assert.deepEqual(await again.json(), { ok: false, error: "stale" });
  const taken = await build(tile, reply.savedAt);
  assert.equal(taken.status, 400, "the tile is taken now");
  assert.deepEqual(await taken.json(), { ok: false, error: "bad request" });
  assert.deepEqual(snapshot(dir), before, "refusals after a build write nothing");

  // The web game's next upload from the pre-build copy meets the newer-hold conflict, as before.
  const oldTab = await fetch(base + "/save", { method: "PUT", headers: { ...auth, "Content-Type": "application/json" }, body: sim.serializeState(state) });
  assert.equal(oldTab.status, 409, "a tab holding the pre-build save cannot overwrite the build");
  assert.equal((await oldTab.json()).conflict, true);

  // Train and trade stay stubs on a hold with a save: 501 and nothing written.
  before = snapshot(dir);
  for (const sent of [
    { action: "train", args: { typeId: "militia" }, baseSavedAt: reply.savedAt },
    { action: "trade", args: { give: "food", get: "gold", amount: 20 }, baseSavedAt: reply.savedAt },
  ]) {
    const r = await post(guest.token, "POST", JSON.stringify(sent));
    assert.equal(r.status, 501, `${sent.action} is not implemented`);
    assert.deepEqual(await r.json(), { ok: false, error: "intent not implemented" });
  }
  assert.deepEqual(snapshot(dir), before, "train and trade write nothing");

  // Rule violation on a valid open tile (not enough wood) is refused with 400 and writes nothing.
  const broke = await (await fetch(base + "/guest?name=BrokeFarmer", { method: "POST" })).json();
  const brokeAuth = { Authorization: `Bearer ${broke.token}` };
  const brokeState = sim.createGameState({ seed: 11, now: Date.now(), withStarterBuildings: true });
  brokeState.buildings.push({ id: "b_test_cottage", typeId: "cottage", realmId: "player", x: 5, y: 5, level: 1, completesAtTick: null });
  brokeState.resources.wood = "0";
  const brokePut = await fetch(base + "/save", { method: "PUT", headers: { ...brokeAuth, "Content-Type": "application/json" }, body: sim.serializeState(brokeState) });
  assert.equal(brokePut.status, 200);
  const brokeHold = (await (await fetch(base + "/hold/summary", { headers: brokeAuth })).json()).hold;
  before = snapshot(dir);
  const noWood = await post(broke.token, "POST", JSON.stringify({ action: "build", args: { typeId: "farm", ...tile }, baseSavedAt: brokeHold.savedAt }));
  assert.equal(noWood.status, 400, "insufficient wood on a valid tile is refused by the sim");
  assert.equal(noWood.headers.get("cache-control"), "no-store");
  assert.deepEqual(await noWood.json(), { ok: false, error: "bad request" });
  assert.deepEqual(snapshot(dir), before, "an insufficient-wood refusal writes nothing");
});
