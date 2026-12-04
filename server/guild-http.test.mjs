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
import { createGuildService } from "./guildservice.mjs";
import { MARCH_MS, seedProvinces } from "./raidrules.mjs";
import { createTextFileStore } from "./guildstore.mjs";

async function startServer(t, seed) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-guild-http-"));
  fs.writeFileSync(path.join(dir, "users.json"), JSON.stringify({
    discord_a: { id: "discord_a", token: "alice", kind: "discord", name: "Alice" },
  }));
  const dist = path.join(dir, "dist");
  fs.mkdirSync(dist);
  fs.writeFileSync(path.join(dist, "index.html"), "<main>Second Crown test app</main>");
  seed?.(dir);
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const stderr = [];
  const start = () => {
    const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
      env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: dist,
        DISCORD_CLIENT_ID: "test-client", DISCORD_REDIRECT: `http://localhost:${port}/auth/discord/callback` },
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
    assert.ok(path.resolve(dir).startsWith(path.resolve(os.tmpdir()) + path.sep + "sc-guild-http-"));
    fs.rmSync(dir, { recursive: true, force: true });
    assert.equal(stderr.join(""), "", "Node must log no unexpected errors");
  });
  return { base: `http://127.0.0.1:${port}`, dir, restart: async () => { await stop(); child = await start(); } };
}

test("guild + raid endpoints on the live server", async (t) => {
  const { base, dir, restart } = await startServer(t);
  const post = async (p, body, headers = {}) => {
    const res = await fetch(base + p, { method: "POST", headers: { "Content-Type": "application/json", ...headers },
      body: typeof body === "string" ? body : JSON.stringify(body) });
    return { status: res.status, json: await res.json(), headers: res.headers };
  };

  // existing routes still answer
  assert.deepEqual(await (await fetch(base + "/health")).json(), { ok: true, discord: true });
  assert.equal((await fetch(base + "/board")).status, 200);
  assert.match(await (await fetch(base + "/")).text(), /Second Crown test app/);
  assert.match(await (await fetch(base + "/api/guild-notes")).text(), /Second Crown test app/);
  const me = await fetch(base + "/me", { headers: { Authorization: "Bearer alice" } });
  // the old fields are unchanged; guild is null until the account is in a guild
  assert.ok(Date.parse(me.headers.get("date")) > 0, "GET /me includes HTTP Date");
  assert.deepEqual(await me.json(), { id: "discord_a", name: "Alice", kind: "discord", watchCode: null, motto: "", crest: "sun", guild: null });
  assert.equal((await fetch(base + "/me")).status, 401);
  assert.equal((await fetch(base + "/me", { headers: { Authorization: "Bearer not-a-token" } })).status, 401);
  // GET /guild: the read-only roster for the login token's account; null until it is in a guild
  const roster = await fetch(base + "/guild", { headers: { Authorization: "Bearer alice" } });
  assert.equal(roster.status, 200);
  assert.ok(Date.parse(roster.headers.get("date")) > 0, "GET /guild includes HTTP Date");
  assert.deepEqual(await roster.json(), { guild: null });
  assert.equal((await fetch(base + "/guild")).status, 401);
  assert.equal((await fetch(base + "/guild", { headers: { Authorization: "Bearer not-a-token" } })).status, 401);
  const nonce = "m6cvGsDFwnzrpxi-UF_CPA";
  const login = await fetch(base + "/auth/discord?state=" + nonce, { redirect: "manual" });
  assert.equal(login.status, 302);
  const discord = new URL(login.headers.get("location"));
  assert.equal(discord.origin, "https://discord.com");
  assert.equal(discord.searchParams.get("state"), nonce);
  assert.match(login.headers.get("set-cookie"), /sc_login=.*HttpOnly/);
  assert.equal((await fetch(base + "/auth/discord/callback?state=" + nonce)).status, 400);

  const index = await fetch(base + "/api");
  assert.equal(index.status, 200);
  const indexText = await index.text();
  for (const p of GUILD_API_PATHS) assert.ok(indexText.includes(p), p);
  const unknown = await post("/api/guild/nope", { wire: 1 });
  assert.deepEqual([unknown.status, unknown.json.wire, unknown.json.status], [404, 1, "Refused"]);
  const wrongMethod = await fetch(base + "/api/raids/fetch");
  assert.deepEqual([wrongMethod.status, wrongMethod.headers.get("allow"), (await wrongMethod.json()).raids], [405, "POST", []]);
  assert.equal((await post("/api", { wire: 1 })).headers.get("allow"), "GET");

  const bad = await post("/api/guild/fetch", "not json");
  assert.equal(bad.status, 400);
  assert.deepEqual([bad.json.status, bad.json.message], ["Refused", "Bad request: the body is not valid JSON"]);
  assert.equal((await post("/api/guild/fetch", { wire: 2, actor: "me" })).json.message, "Bad request: wire 2 is not supported");
  assert.equal((await post("/api/guild/donate", { wire: 1, actor: "me", store: "Wood", amount: "25" })).status, 400);
  const badRaid = await post("/api/raids/declare", { wire: 1, actor: "me", attacker: {} });
  assert.deepEqual([badRaid.status, badRaid.json.status, badRaid.json.serverUnixMs], [400, "Refused", 0]);
  const oversized = await post("/api/raids/declare", { wire: 1, padding: "a".repeat(33 * 1024) });
  assert.deepEqual([oversized.status, oversized.json.status, oversized.json.raids, oversized.headers.get("connection")],
    [413, "Refused", [], "close"]);

  assert.equal((await post("/api/guild/fetch", { wire: 1, actor: "me" })).json.status, "NoGuild");
  const before = Date.now();
  // a client-sent time is ignored: the server stamps its own
  const found = await post("/api/guild/found", { wire: 1, actor: "me", name: "Aster", guild: "Crown", serverUnixMs: 1 });
  assert.equal(found.json.status, "Ok");
  assert.ok(found.json.view.serverUnixMs >= before);
  // donations are paid from the server's copy of the player's stores
  const noCopy = await post("/api/guild/donate", { wire: 1, actor: "me", store: "Wood", amount: 25 });
  assert.deepEqual([noCopy.json.status, noCopy.json.view.guild.treasury.Wood], ["Refused", 0]);
  assert.match(noCopy.json.message, /no record of your stores/);
  for (const bad of [{}, { Food: 1, Wood: 1, Stone: 1 }, { Food: 1, Wood: 1, Stone: 1, Gold: -1 }, { Food: 1, Wood: 1, Stone: 1, Gold: 1, Mana: 1 },
    { Food: 1.5, Wood: 1, Stone: 1, Gold: 1 }, [1, 2, 3, 4]]) {
    const res = await post("/api/guild/stores", { wire: 1, actor: "me", stores: bad });
    assert.deepEqual([res.status, res.json.status], [400, "Refused"], JSON.stringify(bad));
  }
  assert.equal((await post("/api/guild/stores", { wire: 1, actor: "me" })).json.message, "Bad request: missing stores");
  const report = await post("/api/guild/stores", { wire: 1, actor: "me", stores: { Food: 1000, Wood: 1000, Stone: 1000, Gold: 320 } });
  assert.deepEqual([report.status, report.json.status, report.json.stores.Gold, report.json.view.guild.name], [200, "Ok", 320, "Crown"]);
  for (const s of ["Food", "Wood", "Stone", "Gold"]) {
    const d = await post("/api/guild/donate", { wire: 1, actor: "me", store: s, amount: 300 });
    assert.deepEqual([d.json.status, d.json.stores[s]], ["Ok", s === "Gold" ? 20 : 700]);
  }
  const short = await post("/api/guild/donate", { wire: 1, actor: "me", store: "Gold", amount: 25 });
  assert.deepEqual([short.json.status, short.json.stores.Gold, short.json.view.guild.treasury.Gold], ["Refused", 20, 300]);
  assert.match(short.json.message, /^Not enough Gold on the server: you have 20/);
  assert.equal(JSON.parse(fs.readFileSync(path.join(dir, "guild", "stores.json"), "utf8")).players.me.Gold, 20);
  const tier = await post("/api/guild/tier", { wire: 1, actor: "me" });
  assert.deepEqual([tier.status, tier.json.status, tier.json.view.guild.tier], [200, "Ok", 2]);
  const build = await post("/api/guild/build", { wire: 1, actor: "me", hall: "war_hall", buildDoneUnixMs: 1 });
  const hall = build.json.view.guild.halls.war_hall;
  assert.equal(hall.buildDoneUnixMs - hall.buildStartUnixMs, 20_000);
  assert.equal(hall.buildStartUnixMs, build.json.view.serverUnixMs);
  assert.ok(hall.buildStartUnixMs >= before);

  // a signed-in token names the player; a bad token is refused
  const rejected = await post("/api/guild/presence", { wire: 1, actor: "me", name: "X", action: "y" }, { Authorization: "Bearer nope" });
  assert.deepEqual([rejected.status, rejected.json.status, rejected.headers.get("www-authenticate")], [401, "Refused", "Bearer"]);
  const presence = await post("/api/guild/presence", { wire: 1, actor: "me", name: "Aster", action: "in the guild hold", lastActiveUnixMs: 1 });
  const member = presence.json.view.presence.find((p) => p.id === "me");
  assert.deepEqual([presence.json.status, member.action, member.lastActiveUnixMs], ["Ok", "in the guild hold", presence.json.view.serverUnixMs]);
  const asAlice = await post("/api/guild/donate", { wire: 1, actor: "me", store: "Wood", amount: 5 }, { Authorization: "Bearer alice" });
  assert.equal(asAlice.json.message, "Not a guild member");
  // the token, not "actor", names whose stores a report sets
  const aliceStores = await post("/api/guild/stores", { wire: 1, actor: "me", stores: { Food: 9, Wood: 9, Stone: 9, Gold: 9 } },
    { Authorization: "Bearer alice" });
  assert.deepEqual([aliceStores.status, aliceStores.json.stores.Gold, aliceStores.json.clamped], [200, 9, undefined]);
  const onDisk = JSON.parse(fs.readFileSync(path.join(dir, "guild", "stores.json"), "utf8")).players;
  assert.deepEqual([onDisk.discord_a.Gold, onDisk.me.Gold], [9, 20]);
  assert.ok(onDisk.discord_a.reportedAtUnixMs > 0, "the report time is saved with the copy");
  // the growth cap: an invented jump is clamped to the server's count and the reply says so
  const inflated = await post("/api/guild/stores", { wire: 1, actor: "me", stores: { Food: 9, Wood: 9, Stone: 9, Gold: 2_000_000_000 } },
    { Authorization: "Bearer alice" });
  assert.equal(inflated.json.status, "Ok");
  assert.deepEqual(inflated.json.clamped, ["Gold"]);
  const elapsedMs = inflated.json.view.serverUnixMs - onDisk.discord_a.reportedAtUnixMs;
  assert.ok(inflated.json.stores.Gold <= 9 + Math.floor(60 * elapsedMs / 1000), `clamped Gold ${inflated.json.stores.Gold}`);
  const clampedOnDisk = JSON.parse(fs.readFileSync(path.join(dir, "guild", "stores.json"), "utf8")).players;
  assert.deepEqual([clampedOnDisk.discord_a.Gold, clampedOnDisk.me.Gold], [inflated.json.stores.Gold, 20]);
  assert.match(inflated.json.storesNote, /^Server cap: Gold /);

  // the Godot sign-in path: POST /guest hands out a token; guild and raid calls carry it and play as that account
  const guest = await (await fetch(base + "/guest?name=Wren", { method: "POST" })).json();
  assert.match(guest.id, /^guest_[0-9a-f]+$/);
  const guestMe = await (await fetch(base + "/me", { headers: { Authorization: `Bearer ${guest.token}` } })).json();
  assert.deepEqual([guestMe.id, guestMe.name, guestMe.kind], [guest.id, "Wren", "guest"]);
  const asGuest = await post("/api/guild/fetch", { wire: 1, actor: "me" }, { Authorization: `Bearer ${guest.token}` });
  assert.deepEqual([asGuest.status, asGuest.json.status, asGuest.json.view.guild.members.some((m) => m.id === guest.id)], [200, "Ok", false]);
  const guestRaids = await post("/api/raids/fetch", { wire: 1, actor: "me" }, { Authorization: `Bearer ${guest.token}` });
  assert.deepEqual([guestRaids.status, guestRaids.json.status, guestRaids.json.raids.length], [200, "Ok", 0]);
  const woodBefore = (await post("/api/guild/fetch", { wire: 1, actor: "me" })).json.view.guild.treasury.Wood;
  // refused tokens and malformed headers are 401 on both halves, with the matching wire envelope; nothing is applied
  for (const [p, auth] of [["/api/raids/fetch", "Bearer nope"], ["/api/raids/claim", "Bearer "], ["/api/guild/donate", "Basic YTpi"],
    ["/api/guild/donate", `Bearer ${guest.token} extra`]]) {
    const res = await post(p, { wire: 1, actor: "me", store: "Wood", amount: 1, raid: "raid-1" }, { Authorization: auth });
    assert.deepEqual([res.status, res.json.status, res.headers.get("www-authenticate")], [401, "Refused", "Bearer"], p);
    assert.ok(p.startsWith("/api/raids/") ? Array.isArray(res.json.raids) : Array.isArray(res.json.finished));
  }
  const unchanged = await post("/api/guild/fetch", { wire: 1, actor: "me" });
  assert.equal(unchanged.json.view.guild.treasury.Wood, woodBefore);

  const raids = await post("/api/raids/fetch", { wire: 1, actor: "me" });
  assert.equal(raids.json.targets.length, 3);
  const declare = await post("/api/raids/declare", { wire: 1, actor: "me",
    attacker: { name: "Aster", att: 20, str: 20, def: 20, hp: 60, attB: 5, strB: 5, defB: 5, speed: 4, style: "Attack" },
    target: raids.json.targets[0], declaredAtUnixMs: 1, arrivesAtUnixMs: 2 });
  assert.equal(declare.json.status, "Ok");
  const r = declare.json.raids[0];
  assert.equal(r.declaredAtUnixMs, declare.json.serverUnixMs);
  assert.equal(r.arrivesAtUnixMs - r.declaredAtUnixMs, 30_000);
  const asGuestAfterDeclaration = await post("/api/raids/fetch", { wire: 1, actor: "me" }, { Authorization: `Bearer ${guest.token}` });
  assert.deepEqual([asGuestAfterDeclaration.status, asGuestAfterDeclaration.json.status, asGuestAfterDeclaration.json.raids], [200, "Ok", []]);
  const asProfile = await post("/api/raids/fetch", { wire: 1, actor: "me" });
  assert.equal(asProfile.json.raids[0].id, r.id);
  const claim = await post("/api/raids/claim", { wire: 1, actor: "me", raid: r.id });
  assert.deepEqual([claim.status, claim.json.status, claim.json.message, claim.json.claimed],
    [200, "Refused", "The raid has not returned yet", {}]);

  // state is on disk and survives a restart
  assert.ok(fs.existsSync(path.join(dir, "guild", "guild.json")));
  assert.ok(fs.existsSync(path.join(dir, "guild", "raids.json")));
  const rev = (await post("/api/guild/fetch", { wire: 1, actor: "me" })).json.view.revision;
  await restart();
  const after = await post("/api/guild/fetch", { wire: 1, actor: "me" });
  assert.equal(after.json.view.revision, rev);
  assert.equal(after.json.view.guild.treasury.Gold, 300 - 100 - 20); // Tier 2 and War Hall I
  assert.equal((await post("/api/raids/fetch", { wire: 1, actor: "me" })).json.raids[0].id, r.id);
});

test("a signed-in donation spends the token owner's stores and keeps the shortfall after restart", async (t) => {
  const { base, dir, restart } = await startServer(t);
  const guest = await (await fetch(base + "/guest?name=Donor", { method: "POST" })).json();
  const actor = "other-player";
  const post = async (route, fields, authenticated = true) => {
    const response = await fetch(base + "/api/guild/" + route, {
      method: "POST",
      headers: { "Content-Type": "application/json", ...(authenticated ? { Authorization: `Bearer ${guest.token}` } : {}) },
      body: JSON.stringify({ wire: 1, actor, ...fields }),
    });
    assert.equal(response.status, 200);
    return response.json();
  };

  const before = Date.now();
  const founded = await post("found", { name: "Donor", guild: "Test Hold" });
  assert.equal(founded.view.guild.members[0].id, guest.id);
  const meInGuild = await (await fetch(base + "/me", { headers: { Authorization: `Bearer ${guest.token}` } })).json();
  assert.deepEqual([meInGuild.id, meInGuild.kind, meInGuild.guild], [guest.id, "guest", { name: "Test Hold", members: 3, online: 1 }]);
  const outsider = await (await fetch(base + "/guest?name=Outsider", { method: "POST" })).json();
  const meOutsider = await (await fetch(base + "/me", { headers: { Authorization: `Bearer ${outsider.token}` } })).json();
  assert.deepEqual(meOutsider, { id: outsider.id, name: "Outsider", kind: "guest", watchCode: null, motto: "", crest: "sun", guild: null });
  const rosterReply = await fetch(base + "/guild", { headers: { Authorization: `Bearer ${guest.token}` } });
  assert.equal(rosterReply.headers.get("cache-control"), "no-store");
  const { guild: roster } = await rosterReply.json();
  assert.equal(roster.name, "Test Hold");
  assert.deepEqual(roster.members.map((m) => m.id), founded.view.guild.members.map((m) => m.id));
  assert.deepEqual(roster.members[0], { id: guest.id, name: "Donor", rank: "GuildMaster", online: true });
  assert.deepEqual(await (await fetch(base + "/guild", { headers: { Authorization: `Bearer ${outsider.token}` } })).json(), { guild: null });
  const posted = await fetch(base + "/guild", { method: "POST", headers: { Authorization: `Bearer ${guest.token}` } });
  assert.ok(!(await posted.text()).includes("Test Hold"), "only GET answers the roster");
  await post("stores", { stores: { Food: 0, Wood: 900, Stone: 0, Gold: 0 } }, false);
  await post("stores", { stores: { Food: 0, Wood: 30, Stone: 0, Gold: 0 } });
  const paid = await post("donate", { store: "Wood", amount: 25 });
  assert.deepEqual([paid.status, paid.persisted, paid.stores.Wood, paid.view.guild.treasury.Wood], ["Ok", true, 5, 25]);
  assert.ok(paid.view.serverUnixMs >= before);

  await restart();
  const short = await post("donate", { store: "Wood", amount: 25 });
  assert.deepEqual([short.status, short.shortStore, short.stores.Wood, short.view.guild.treasury.Wood],
    ["Refused", "Wood", 5, 25]);
  const saved = JSON.parse(fs.readFileSync(path.join(dir, "guild", "stores.json"), "utf8"));
  assert.equal(saved.players[guest.id].Wood, 5);
  assert.equal(saved.players[actor].Wood, 900);
  assert.equal(saved.pendingDonation, undefined);
});

test("the Node server restores presence and delivers a saved raid notice to its account after restart", async (t) => {
  const { base, dir, restart } = await startServer(t, (data) => {
    const writes = { read: () => null, write() {} };
    const fixture = createGuildService({ guildStore: writes, raidStore: createTextFileStore(path.join(data, "guild", "raids.json")),
      clock: () => Date.now() - MARCH_MS - 1000 });
    const declared = fixture.declareRaid("attacker", seedProvinces()[0].defender, {
      ...seedProvinces()[0], kind: "Snapshot", id: "snap:alice", name: "Alice's hold", holder: "Alice", holderId: "discord_a",
    });
    assert.equal(declared.status, "Ok");
  });
  const post = async (route, fields, token = "alice") => {
    const response = await fetch(base + "/api/" + route, {
      method: "POST",
      headers: { "Content-Type": "application/json", ...(token ? { Authorization: `Bearer ${token}` } : {}) },
      body: JSON.stringify({ wire: 1, actor: "different-profile", ...fields }),
    });
    assert.equal(response.status, 200);
    return response.json();
  };
  const before = Date.now();
  assert.equal((await post("guild/found", { name: "Alice", guild: "Crown" })).status, "Ok");
  const marked = await post("guild/presence", { name: "Alice", action: "visiting the coast" });
  const seen = marked.view.presence.find((p) => p.id === "discord_a");
  assert.equal(seen.accountId, "discord_a");
  assert.ok(seen.lastActiveUnixMs >= before);
  assert.equal(seen.action, "visiting the coast");
  const attack = await post("raids/fetch", { actor: "attacker" }, null);
  assert.equal(attack.raids[0].status, "Resolved");
  assert.equal(attack.raids[0].holderId, "discord_a");
  const saved = JSON.parse(fs.readFileSync(path.join(dir, "guild", "notices.json"), "utf8")).notices[0];
  assert.equal(saved.read, false);
  assert.equal(saved.defenderId, "discord_a");

  await restart();
  const anonymous = await post("guild/fetch", { actor: "discord_a" }, null);
  assert.deepEqual(anonymous.view.presence.find((p) => p.id === "discord_a"), seen);
  assert.equal(anonymous.notifications, undefined);
  const otherAlice = await (await fetch(base + "/guest?name=Alice", { method: "POST" })).json();
  assert.equal(otherAlice.name, "Alice");
  assert.notEqual(otherAlice.id, seen.accountId);
  assert.equal((await post("guild/fetch", {}, otherAlice.token)).notifications, undefined);
  const defender = await post("guild/fetch", { accountId: otherAlice.id });
  assert.deepEqual(defender.view.presence.find((p) => p.id === "discord_a"), seen);
  assert.deepEqual(defender.notifications.map((n) => n.id), [saved.id]);
  assert.equal(defender.notifications[0].atUnixMs, attack.raids[0].result.endedAtUnixMs);
  await restart();
  assert.equal((await post("guild/fetch", {})).notifications, undefined);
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
