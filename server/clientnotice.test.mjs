import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import { CLIENT_NOTICE } from "./clientnotice.mjs";

test("client notice starts with the web client open and no sunset date", () => {
  assert.equal(CLIENT_NOTICE.preferred, "desktop");
  assert.ok(["open", "grace", "closed"].includes(CLIENT_NOTICE.web));
  assert.equal(CLIENT_NOTICE.web, "open");
  assert.equal(CLIENT_NOTICE.sunsetDate, null);
  assert.ok(Object.isFrozen(CLIENT_NOTICE));
});

test("live server: GET /client/notice is public, read-only and leaves /health unchanged", async (t) => {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-clientnotice-"));
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
    env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: path.join(dir, "no-dist"), DISCORD_CLIENT_ID: "" },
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
  const before = fs.readdirSync(dir).sort();

  const res = await fetch(base + "/client/notice");
  assert.equal(res.status, 200, "no token needed");
  assert.equal(res.headers.get("cache-control"), "no-store");
  assert.deepEqual(await res.json(), { ...CLIENT_NOTICE });

  assert.deepEqual(await (await fetch(base + "/health")).json(), { ok: true, discord: false }, "/health is unchanged");
  assert.notEqual((await fetch(base + "/client/notice", { method: "POST" })).status, 200, "only GET is answered");
  assert.deepEqual(fs.readdirSync(dir).sort(), before, "reading the notice writes no file");
});
