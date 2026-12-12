// ADR-012 stub: POST /intent exists, refuses without a live Bearer token, answers 400 to a malformed body and 501 to the
// locked build request or the train request, and writes nothing in any case.
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";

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

test("live server: POST /intent is a stub — 401 without a live token, 400 for a bad body, 501 for a good build or train body, and it writes nothing", async (t) => {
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
  const base = "http://127.0.0.1:" + port;
  const body = JSON.stringify({ action: "build", args: { typeId: "farm", x: 3, y: 4 }, baseSavedAt: 1 });
  const NO_BODY = Symbol("no body");
  const intent = (token, method = "POST", sent = body) => fetch(base + "/intent", {
    method,
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    ...(method === "POST" && sent !== NO_BODY ? { body: sent } : {}),
  });

  const none = await intent();
  assert.equal(none.status, 401, "no token, no intent");
  assert.equal(none.headers.get("www-authenticate"), "Bearer");
  assert.equal(none.headers.get("cache-control"), "no-store");
  assert.ok(none.headers.get("date"), "401 reply includes Date");
  assert.equal((await none.json()).ok, false);
  assert.equal((await intent("not-a-real-token")).status, 401, "an unknown token is refused");

  const guest = await (await fetch(base + "/guest?name=Intender", { method: "POST" })).json();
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
  const stub = await intent(guest.token);
  assert.equal(stub.status, 501, "a signed-in intent is not implemented yet");
  assert.equal(stub.headers.get("cache-control"), "no-store");
  assert.ok(stub.headers.get("date"), "501 reply includes Date");
  assert.deepEqual(await stub.json(), { ok: false, error: "intent not implemented" });
  const good = { action: "build", args: { typeId: "farm", x: 0, y: 12 }, baseSavedAt: 1765500000000 };
  const goodReply = await intent(guest.token, "POST", JSON.stringify(good));
  assert.equal(goodReply.status, 501, "the locked request shape is accepted, then not implemented");
  assert.deepEqual(await goodReply.json(), { ok: false, error: "intent not implemented" });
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
