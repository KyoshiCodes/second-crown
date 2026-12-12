// ADR-012 stub: POST /intent exists, refuses without a live Bearer token, answers 501 with one, and writes nothing.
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

test("live server: POST /intent is a stub — 401 without a live token, 501 with one, and it writes nothing", async (t) => {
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
  const intent = (token, method = "POST") => fetch(base + "/intent", {
    method,
    headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
    ...(method === "POST" ? { body } : {}),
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
  const wrongMethod = await intent(guest.token, "GET");
  assert.equal(wrongMethod.status, 405, "only POST is routed");
  assert.equal(wrongMethod.headers.get("allow"), "POST");
  assert.equal(wrongMethod.headers.get("cache-control"), "no-store");
  assert.deepEqual(await wrongMethod.json(), { ok: false, error: "method not allowed" });
  assert.equal((await intent()).status, 401);
  assert.deepEqual(snapshot(dir), before, "no save, users.json or any other file changed");
});
