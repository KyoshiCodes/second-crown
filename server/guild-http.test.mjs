// The guild / raid endpoints on the real server process, next to the existing routes.
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import { handleGuildApi, GUILD_API_PATHS } from "./guildhttp.mjs";

async function startServer(t) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-guild-http-"));
  fs.writeFileSync(path.join(dir, "users.json"), JSON.stringify({
    discord_a: { id: "discord_a", token: "alice", kind: "discord", name: "Alice" },
  }));
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const start = () => {
    const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
      env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: path.join(dir, "no-dist") },
      stdio: ["ignore", "pipe", "pipe"], windowsHide: true,
    });
    return new Promise((resolve, reject) => {
      const timeout = setTimeout(() => reject(new Error("Server startup timed out")), 10000);
      child.stdout.once("data", () => { clearTimeout(timeout); resolve(child); });
      child.once("exit", (code) => { clearTimeout(timeout); reject(new Error("Server exited: " + code)); });
    });
  };
  let child = await start();
  const stop = async () => { if (child.exitCode === null) { child.kill(); await once(child, "exit"); } };
  t.after(async () => {
    await stop();
    assert.ok(path.resolve(dir).startsWith(path.resolve(os.tmpdir()) + path.sep + "sc-guild-http-"));
    fs.rmSync(dir, { recursive: true, force: true });
  });
  return { base: `http://127.0.0.1:${port}`, dir, restart: async () => { await stop(); child = await start(); } };
}

test("guild + raid endpoints on the live server", async (t) => {
  const { base, dir, restart } = await startServer(t);
  const post = async (p, body, headers = {}) => {
    const res = await fetch(base + p, { method: "POST", headers: { "Content-Type": "application/json", ...headers },
      body: typeof body === "string" ? body : JSON.stringify(body) });
    const text = await res.text();
    let json = null;
    try { json = JSON.parse(text); } catch { /* plain text */ }
    return { status: res.status, json, text };
  };

  // existing routes still answer
  assert.equal((await fetch(base + "/health")).status, 200);
  assert.equal((await fetch(base + "/board")).status, 200);

  const index = await fetch(base + "/api");
  assert.equal(index.status, 200);
  const indexText = await index.text();
  for (const p of GUILD_API_PATHS) assert.ok(indexText.includes(p), p);
  assert.equal((await post("/api/guild/nope", { wire: 1 })).status, 404);
  assert.equal((await fetch(base + "/api/guild/fetch")).status, 405);

  const bad = await post("/api/guild/fetch", "not json");
  assert.equal(bad.status, 400);
  assert.equal(bad.json.status, "Refused");
  assert.equal((await post("/api/guild/fetch", { wire: 2, actor: "me" })).json.message, "Bad request: wire 2 is not supported");
  assert.equal((await post("/api/guild/donate", { wire: 1, actor: "me", store: "Wood", amount: "25" })).status, 400);
  const badRaid = await post("/api/raids/declare", { wire: 1, actor: "me", attacker: {} });
  assert.deepEqual([badRaid.status, badRaid.json.status, badRaid.json.serverUnixMs], [400, "Refused", 0]);

  assert.equal((await post("/api/guild/fetch", { wire: 1, actor: "me" })).json.status, "NoGuild");
  const before = Date.now();
  // a client-sent time is ignored: the server stamps its own
  const found = await post("/api/guild/found", { wire: 1, actor: "me", name: "Aster", guild: "Crown", serverUnixMs: 1 });
  assert.equal(found.json.status, "Ok");
  assert.ok(found.json.view.serverUnixMs >= before);
  for (const s of ["Food", "Wood", "Stone", "Gold"]) {
    assert.equal((await post("/api/guild/donate", { wire: 1, actor: "me", store: s, amount: 300 })).json.status, "Ok");
  }
  const build = await post("/api/guild/build", { wire: 1, actor: "me", hall: "war_hall", buildDoneUnixMs: 1 });
  const hall = build.json.view.guild.halls.war_hall;
  assert.equal(hall.buildDoneUnixMs - hall.buildStartUnixMs, 20_000);
  assert.ok(hall.buildStartUnixMs >= before);

  // a signed-in token names the player; a bad token is refused
  assert.equal((await post("/api/guild/presence", { wire: 1, actor: "me", name: "X", action: "y" }, { Authorization: "Bearer nope" })).status, 401);
  const asAlice = await post("/api/guild/donate", { wire: 1, actor: "me", store: "Wood", amount: 5 }, { Authorization: "Bearer alice" });
  assert.equal(asAlice.json.message, "Not a guild member");

  const raids = await post("/api/raids/fetch", { wire: 1, actor: "me" });
  assert.equal(raids.json.targets.length, 3);
  const declare = await post("/api/raids/declare", { wire: 1, actor: "me",
    attacker: { name: "Aster", att: 20, str: 20, def: 20, hp: 60, attB: 5, strB: 5, defB: 5, speed: 4, style: "Attack" },
    target: raids.json.targets[0] });
  assert.equal(declare.json.status, "Ok");
  const r = declare.json.raids[0];
  assert.equal(r.arrivesAtUnixMs - r.declaredAtUnixMs, 30_000);

  // state is on disk and survives a restart
  assert.ok(fs.existsSync(path.join(dir, "guild", "guild.json")));
  assert.ok(fs.existsSync(path.join(dir, "guild", "raids.json")));
  const rev = (await post("/api/guild/fetch", { wire: 1, actor: "me" })).json.view.revision;
  await restart();
  const after = await post("/api/guild/fetch", { wire: 1, actor: "me" });
  assert.equal(after.json.view.revision, rev);
  assert.equal(after.json.view.guild.treasury.Gold, 300 - 20); // War Hall I costs 20 Gold
  assert.equal((await post("/api/raids/fetch", { wire: 1, actor: "me" })).json.raids[0].id, r.id);
});

test("handleGuildApi routes without a socket", () => {
  const calls = [];
  const svc = new Proxy({}, { get: (_, name) => (...args) => { calls.push([name, ...args]); return { wire: 1, status: "Ok" }; } });
  assert.equal(handleGuildApi(svc, "POST", "/api/guild/build/", '{"wire":1,"actor":" p-1 ","hall":"sanctum"}').status, 200);
  assert.deepEqual(calls.pop(), ["startBuild", "p-1", "sanctum"]);
  handleGuildApi(svc, "POST", "/api/raids/claim", '{"wire":1,"actor":"p-1","raid":"raid-3"}', "discord_a");
  assert.deepEqual(calls.pop(), ["claimRaid", "discord_a", "raid-3"]);
  assert.equal(handleGuildApi(svc, "POST", "/api/guild/fetch", "[]").status, 400);
});
