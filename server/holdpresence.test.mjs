import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import { createHoldPresence, HOLD_PRESENCE_WINDOW_MS } from "./holdpresence.mjs";

test("hold presence counts other accounts in the window, never the caller", () => {
  let now = 1_000;
  const hp = createHoldPresence({ clock: () => now });
  assert.deepEqual(hp.see("ann"), { others: 0 }, "the first viewer is alone");
  assert.deepEqual(hp.see("ann"), { others: 0 }, "asking again does not count yourself twice");
  now += 10_000;
  assert.deepEqual(hp.see("ben"), { others: 1 });
  assert.deepEqual(hp.see("cat"), { others: 2 });
  assert.deepEqual(hp.see("ann"), { others: 2 });
  now += HOLD_PRESENCE_WINDOW_MS + 1; // everyone's last sighting is now outside the window
  assert.deepEqual(hp.see("ben"), { others: 0 }, "viewers who stopped asking drop out of the window");
  assert.equal(hp.size, 1);
});

test("hold presence keeps at most max accounts, dropping the oldest sighting", () => {
  let now = 0;
  const hp = createHoldPresence({ clock: () => now, max: 3 });
  for (const id of ["a", "b", "c"]) { now += 1; hp.see(id); }
  now += 1;
  assert.deepEqual(hp.see("a"), { others: 2 }, "a re-sighting moves to the newest place");
  now += 1;
  assert.deepEqual(hp.see("d"), { others: 2 }, "a fourth account drops the oldest (b)");
  assert.equal(hp.size, 3);
});

test("live server: GET /hold/presence needs a token and counts other signed-in viewers", async (t) => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-holdpresence-"));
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
  const guest = async () => (await fetch(base + "/guest?name=Viewer", { method: "POST" })).json();
  const look = (token) => fetch(base + "/hold/presence", token ? { headers: { Authorization: `Bearer ${token}` } } : {});

  assert.equal((await look()).status, 401, "no token, no count");
  assert.equal((await look("not-a-real-token")).status, 401);

  const ann = await guest();
  const ben = await guest();
  const first = await look(ann.token);
  assert.equal(first.status, 200);
  assert.equal(first.headers.get("cache-control"), "no-store");
  assert.deepEqual(await first.json(), { others: 0, windowSeconds: HOLD_PRESENCE_WINDOW_MS / 1000 });
  assert.equal((await (await look(ben.token)).json()).others, 1, "ben sees ann");
  assert.equal((await (await look(ann.token)).json()).others, 1, "ann sees ben, and is never counted in the reply");
  assert.ok(!fs.existsSync(path.join(dir, "saves", `${ann.id}.json`)), "a presence read writes no save");
});
