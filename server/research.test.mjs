// Research trees: the shared definitions, the rules, the service (server clock, store-copy payment, safe writes,
// crash recovery) and the HTTP routes, including a real server process across a restart.
import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import * as R from "./researchrules.mjs";
import { createResearchService } from "./research.mjs";
import { createPlayerStores } from "./playerstores.mjs";
import { createGuildService } from "./guildservice.mjs";
import { handleGuildApi, GUILD_API_PATHS } from "./guildhttp.mjs";

const memory = (text = null) => {
  const s = { text, writes: 0, fail: false };
  s.read = () => s.text;
  s.write = (t) => { if (s.fail) throw new Error("disk full"); s.text = t; s.writes++; };
  return s;
};
const FULL = { Food: 1000, Wood: 1000, Stone: 1000, Gold: 1000 };

function setup({ storesText = null, researchText = null, report = FULL } = {}) {
  let now = 1_764_500_000_000;
  const storesFile = memory(storesText), researchFile = memory(researchText);
  const stores = createPlayerStores({ store: storesFile });
  if (report) stores.report("p-1", report, now);
  const research = createResearchService({ store: researchFile, playerStores: stores, clock: () => now });
  return { stores, research, storesFile, researchFile, advance: (ms) => { now += ms; }, now: () => now };
}

test("the tree is the shared Game.Core file", () => {
  assert.ok(R.RESEARCH_FILE.endsWith(path.join("godot", "core", "Game.Core", "research.json")));
  const raw = JSON.parse(fs.readFileSync(R.RESEARCH_FILE, "utf8"));
  assert.deepEqual(R.TECHS.map((t) => t.id), raw.techs.map((t) => t.id));
  assert.ok(R.TECHS.length >= 4 && R.TECHS.length <= 6);
  for (const t of R.TECHS) {
    assert.ok(Object.keys(t.cost).length > 0 && t.durationMs > 0 && t.summary.length > 0, t.id);
    for (const n of t.needs) assert.ok(R.TECHS.indexOf(R.tech(n)) < R.TECHS.indexOf(t), `${t.id} needs an earlier tech`);
  }
  assert.throws(() => R.parseTree(JSON.stringify({ wire: 1, techs: [{ id: "a", needs: ["b"], cost: { Food: 1 }, durationMs: 1 }] })), /must come earlier/);
  assert.throws(() => R.parseTree(JSON.stringify({ wire: 1, techs: [{ id: "a", cost: { Mana: 1 }, durationMs: 1 }] })), /unknown store/);
});

test("rules: prerequisites, one at a time, server time decides the claim (same text as Research.cs)", () => {
  const p = R.emptyProgress();
  const t0 = 1000;
  assert.equal(R.canStart(p, "nope", t0), "No such research");
  assert.equal(R.canStart(p, "tempered_steel", t0), "Needs Field Drills");
  assert.equal(R.canStart(p, "royal_library", t0), "Needs Scribes' Ledger and Tempered Steel");
  assert.equal(R.canStart(p, "field_drills", t0), null);
  assert.equal(R.start(p, "field_drills", t0), "Field Drills started · ready in 30s");
  assert.deepEqual(p.active, { id: "field_drills", startedAtUnixMs: t0, finishesAtUnixMs: t0 + 30_000 });
  assert.equal(R.canStart(p, "field_drills", t0), "Field Drills is already under way");
  assert.equal(R.canStart(p, "herb_lore", t0), "Field Drills is still under way");
  assert.equal(R.canClaim(p, "field_drills", t0 + 29_001), "Field Drills finishes in 1s");
  assert.equal(R.canClaim(p, "herb_lore", t0), "Herb Lore is not under way");
  assert.equal(R.canStart(p, "herb_lore", t0 + 30_000), "Claim Field Drills first");
  assert.equal(R.canClaim(p, "field_drills", t0 + 30_000), null);
  assert.equal(R.claim(p, "field_drills"), "Field Drills researched · +2 Attack");
  assert.equal(R.canClaim(p, "field_drills", t0 + 30_000), "Field Drills is already researched");
  assert.equal(R.canStart(p, "tempered_steel", t0), null);
  assert.deepEqual(R.shortfall(null, R.tech("herb_lore")).shortStore, null);
  assert.deepEqual(R.shortfall({ Food: 80, Wood: 0, Stone: 0, Gold: 19 }, R.tech("herb_lore")),
    { message: "Not enough Gold on the server: you have 19, Herb Lore needs 20. Nothing changed.", shortStore: "Gold" });
  assert.equal(R.shortfall({ Food: 80, Wood: 0, Stone: 0, Gold: 20 }, R.tech("herb_lore")), null);
  assert.deepEqual(R.progressFrom({ completed: ["field_drills", "gone"], active: null }), { completed: ["field_drills"], active: null });
  assert.throws(() => R.progressFrom({ completed: [], active: { id: "herb_lore", startedAtUnixMs: 5, finishesAtUnixMs: 4 } }));
});

test("start pays from the server copy and stamps server time; claim only after it", () => {
  const { research, stores, advance, now } = setup();
  const started = now();
  const r = research.start("p-1", "field_drills");
  assert.equal(r.status, "Ok");
  assert.equal(r.serverUnixMs, started);
  assert.deepEqual(r.research.active, { id: "field_drills", startedAtUnixMs: started, finishesAtUnixMs: started + 30_000 });
  assert.deepEqual(r.stores, { Food: 940, Wood: 960, Stone: 1000, Gold: 1000 });
  assert.deepEqual(stores.get("p-1"), r.stores);

  const early = research.claim("p-1", "field_drills");
  assert.equal(early.status, "Refused");
  assert.equal(early.message, "Field Drills finishes in 30s");
  assert.equal(early.claimed, undefined);
  advance(29_999);
  assert.equal(research.claim("p-1", "field_drills").status, "Refused");
  advance(1);
  const done = research.claim("p-1", "field_drills");
  assert.equal(done.status, "Ok");
  assert.equal(done.claimed, "field_drills");
  assert.deepEqual(done.research, { completed: ["field_drills"], active: null });
  assert.equal(research.claim("p-1", "field_drills").status, "Refused", "a claim is handed over once");
  assert.deepEqual(stores.get("p-1"), { Food: 940, Wood: 960, Stone: 1000, Gold: 1000 }, "claiming costs nothing");
});

test("refusals change nothing: unreported, short, locked, busy", () => {
  const unreported = setup({ report: null });
  const r0 = unreported.research.start("p-1", "field_drills");
  assert.equal(r0.status, "Refused");
  assert.match(r0.message, /no record of your stores/);
  assert.equal(unreported.researchFile.writes, 0);

  const poor = setup({ report: { Food: 80, Wood: 0, Stone: 0, Gold: 19 } });
  const r1 = poor.research.start("p-1", "herb_lore");
  assert.equal(r1.status, "Refused");
  assert.equal(r1.shortStore, "Gold");
  assert.deepEqual(r1.stores, { Food: 80, Wood: 0, Stone: 0, Gold: 19 });
  assert.equal(r1.research.active, null);

  const { research, stores } = setup();
  assert.equal(research.start("p-1", "watch_rota").message, "Needs Tempered Steel");
  assert.equal(research.start("p-1", "herb_lore").status, "Ok");
  const before = stores.get("p-1");
  assert.equal(research.start("p-1", "field_drills").message, "Herb Lore is still under way");
  assert.deepEqual(stores.get("p-1"), before);
  assert.equal(research.start("", "field_drills").message, "Sign in first");
});

test("failed writes undo the payment and the start", () => {
  const a = setup();
  a.researchFile.fail = true;
  const r = a.research.start("p-1", "field_drills");
  assert.equal(r.status, "Unavailable");
  assert.equal(r.persisted, false);
  assert.deepEqual(a.stores.get("p-1"), FULL, "the cost came back");
  assert.equal(JSON.parse(a.storesFile.text).pendingResearch, undefined, "the marker is gone from stores.json");
  a.researchFile.fail = false;
  assert.equal(a.research.fetch("p-1").research.active, null);

  const b = setup();
  b.storesFile.fail = true;
  assert.equal(b.research.start("p-1", "field_drills").status, "Unavailable");
  assert.deepEqual(b.stores.get("p-1"), FULL);
  assert.equal(b.researchFile.writes, 0);

  const c = setup();
  assert.equal(c.research.start("p-1", "field_drills").status, "Ok");
  c.advance(30_000);
  c.researchFile.fail = true;
  const claim = c.research.claim("p-1", "field_drills");
  assert.equal(claim.status, "Unavailable");
  c.researchFile.fail = false;
  assert.equal(c.research.fetch("p-1").research.active?.id, "field_drills", "an unsaved claim is not applied");
});

test("restart: progress survives; a payment whose research write never happened is restored", () => {
  const a = setup();
  a.research.start("p-1", "field_drills");
  const again = createResearchService({ store: a.researchFile, playerStores: createPlayerStores({ store: a.storesFile }), clock: () => a.now() + 31_000 });
  assert.equal(again.fetch("p-1").research.active.id, "field_drills");
  assert.equal(again.claim("p-1", "field_drills").status, "Ok");

  // stores.json carries the deducted copy and its marker; research.json never got the start (crash in between).
  const b = setup();
  // Simulate the crash: stage the spend and write stores.json only.
  b.stores.spendCost("p-1", R.tech("field_drills").cost, "spend-1");
  b.stores.save();
  const onDisk = JSON.parse(b.storesFile.text);
  assert.equal(onDisk.pendingResearch.id, "spend-1");
  assert.equal(onDisk.players["p-1"].Food, 940);
  const restored = createPlayerStores({ store: memory(b.storesFile.text) });
  createResearchService({ store: memory(null), playerStores: restored, clock: () => 1 });
  assert.deepEqual(restored.get("p-1"), FULL, "the unrecorded payment is refunded");

  const kept = createPlayerStores({ store: memory(b.storesFile.text) });
  createResearchService({ store: memory(JSON.stringify({ wire: 1, lastSpendId: "spend-1", players: {} })), playerStores: kept, clock: () => 1 });
  assert.equal(kept.get("p-1").Food, 940, "a recorded payment stays paid");

  const damaged = createPlayerStores({ store: memory(b.storesFile.text) });
  const broken = createResearchService({ store: memory("{ not json"), playerStores: damaged, clock: () => 1 });
  assert.ok(broken.unavailableReason);
  assert.equal(broken.fetch("p-1").status, "Unavailable");
  assert.ok(damaged.unavailableReason, "the copy waits for the research file instead of guessing");
});

test("HTTP routes: token identity, no client time, research envelopes", () => {
  const { research, now } = setup();
  const guild = createGuildService({ guildStore: memory(), raidStore: memory(), clock: now });
  const call = (p, body, account = null) => handleGuildApi(guild, "POST", p, JSON.stringify(body), account, research);
  for (const p of ["/api/research/fetch", "/api/research/start", "/api/research/claim"]) assert.ok(GUILD_API_PATHS.includes(p));

  // The token's account wins over the body; a client "finishesAtUnixMs" is ignored.
  const r = call("/api/research/start", { wire: 1, actor: "someone-else", tech: "field_drills", finishesAtUnixMs: 1 }, "p-1");
  assert.equal(r.status, 200);
  assert.equal(r.body.status, "Ok");
  assert.equal(r.body.research.active.finishesAtUnixMs, now() + 30_000);
  assert.equal(call("/api/research/fetch", { wire: 1, actor: "someone-else" }).body.research.active, null);
  assert.equal(call("/api/research/fetch", { wire: 1, accountId: "p-1", actor: "x" }).body.research.active.id, "field_drills");

  const bad = handleGuildApi(guild, "POST", "/api/research/start", "[]", null, research);
  assert.equal(bad.status, 400);
  assert.deepEqual(Object.keys(bad.body).sort(), ["message", "persisted", "serverUnixMs", "status", "wire"]);
  assert.equal(handleGuildApi(guild, "POST", "/api/research/nope", "{}", null, research).status, 404);
  assert.equal(handleGuildApi(guild, "GET", "/api/research/fetch", "", null, research).status, 405);
  assert.equal(call("/api/research/fetch", { wire: 1, actor: "p-1" }, null).body.status, "Ok");
  const none = handleGuildApi(guild, "POST", "/api/research/fetch", JSON.stringify({ wire: 1, actor: "p-1" }));
  assert.equal(none.body.status, "Unavailable");
});

async function startServer(t) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-research-http-"));
  fs.writeFileSync(path.join(dir, "users.json"), JSON.stringify({
    discord_a: { id: "discord_a", token: "alice", kind: "discord", name: "Alice" },
  }));
  const dist = path.join(dir, "dist");
  fs.mkdirSync(dist);
  fs.writeFileSync(path.join(dist, "index.html"), "<main>test</main>");
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const stderr = [];
  const start = () => {
    const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
      env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: dist },
      stdio: ["ignore", "pipe", "pipe"], windowsHide: true,
    });
    child.stderr.setEncoding("utf8").on("data", (chunk) => stderr.push(chunk));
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
    assert.ok(path.resolve(dir).startsWith(path.resolve(os.tmpdir()) + path.sep + "sc-research-http-"));
    fs.rmSync(dir, { recursive: true, force: true });
    assert.equal(stderr.join(""), "", "Node must log no unexpected errors");
  });
  return { base: `http://127.0.0.1:${port}`, dir, restart: async () => { await stop(); child = await start(); } };
}

test("research on the live server: token, store copy, persistence across a restart", async (t) => {
  const { base, dir, restart } = await startServer(t);
  const post = async (p, body, token) => {
    const res = await fetch(base + p, { method: "POST", body: JSON.stringify(body),
      headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) } });
    return { status: res.status, json: await res.json() };
  };
  assert.match(await (await fetch(base + "/api")).text(), /\/api\/research\/start/);
  assert.equal((await post("/api/research/fetch", { wire: 1 }, "wrong")).status, 401);

  // No store copy yet: refused. Report, then start with the token (the body's actor is ignored).
  assert.match((await post("/api/research/start", { wire: 1, tech: "herb_lore" }, "alice")).json.message, /no record of your stores/);
  const report = await post("/api/guild/stores", { wire: 1, stores: { Food: 100, Wood: 0, Stone: 0, Gold: 100 } }, "alice");
  assert.deepEqual(report.json.stores, { Food: 100, Wood: 0, Stone: 0, Gold: 100 });
  const started = await post("/api/research/start", { wire: 1, actor: "mallory", tech: "herb_lore" }, "alice");
  assert.equal(started.json.status, "Ok");
  assert.deepEqual(started.json.stores, { Food: 20, Wood: 0, Stone: 0, Gold: 80 });
  const finishes = started.json.research.active.finishesAtUnixMs;
  assert.equal(finishes - started.json.research.active.startedAtUnixMs, 30_000);
  assert.equal((await post("/api/research/claim", { wire: 1, tech: "herb_lore" }, "alice")).json.status, "Refused");

  const onDisk = JSON.parse(fs.readFileSync(path.join(dir, "guild", "research.json"), "utf8"));
  assert.equal(onDisk.players.discord_a.active.finishesAtUnixMs, finishes);
  assert.equal(onDisk.players.mallory, undefined);
  // The recovery marker stays until the next stores write; research.json's lastSpendId confirms it, so a restart keeps the payment.
  assert.equal(JSON.parse(fs.readFileSync(path.join(dir, "guild", "stores.json"), "utf8")).pendingResearch.id, onDisk.lastSpendId);

  await restart();
  const back = await post("/api/research/fetch", { wire: 1 }, "alice");
  assert.equal(back.json.research.active.finishesAtUnixMs, finishes, "the finish time is kept across a restart");
  assert.deepEqual(back.json.stores, { Food: 20, Wood: 0, Stone: 0, Gold: 80 });
});
