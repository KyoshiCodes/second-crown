// Persistent presence (presence.mjs) and raid-defender notices (notices.mjs) through the guild service and the HTTP
// router, on a fake clock and memory stores that survive a "restart" (a new service over the same stores).
import { test } from "node:test";
import assert from "node:assert/strict";
import { createGuildService } from "./guildservice.mjs";
import { handleGuildApi } from "./guildhttp.mjs";
import { createPlayerStores } from "./playerstores.mjs";
import { MARCH_MS, COOLDOWN_MS, seedProvinces } from "./raidrules.mjs";
import { createPresenceLedger, PRESENCE_WRITE_EVERY_MS } from "./presence.mjs";
import { noticeFor, NOTICES_PER_REPLY } from "./notices.mjs";

const T0 = 1764500000000;

function memStore(text = null) {
  return {
    text, fail: false, writes: 0,
    read() { return this.text; },
    write(t) { if (this.fail) throw new Error("disk full"); this.text = t; this.writes++; },
  };
}

function setup({ names = {} } = {}) {
  const clock = { now: T0 };
  const s = { guildStore: memStore(), raidStore: memStore(), storesStore: memStore(), presenceStore: memStore(), noticeStore: memStore() };
  const make = () => createGuildService({
    guildStore: s.guildStore, raidStore: s.raidStore, presenceStore: s.presenceStore, noticeStore: s.noticeStore,
    playerStores: createPlayerStores({ store: s.storesStore }), clock: () => clock.now, nameOf: (id) => names[id],
  });
  return { clock, ...s, svc: make(), make };
}

const STRONG = { name: "Aster", att: 60, str: 60, def: 60, hp: 200, attB: 50, strB: 50, defB: 50, speed: 4, style: "Strength" };
const WEAK = { name: "Aster", att: 1, str: 1, def: 1, hp: 10, attB: 0, strB: 0, defB: 0, speed: 8, style: "Attack" };
const beaHold = (id = "snap:00000000000000be") => ({
  ...seedProvinces()[0], kind: "Snapshot", id, name: "Bea's hold", holder: "Bea",
  stores: { Food: 500, Wood: 400, Stone: 300, Gold: 200 },
});

// ---------------------------------------------------------------- presence

test("presence: written to presence.json and restored after a restart", () => {
  const { svc, make, clock, presenceStore } = setup();
  svc.found("me", "Aster", "G");
  clock.now += 5000;
  svc.reportPresence("me", "Aster", "in the guild hold", true);
  const saved = JSON.parse(presenceStore.text);
  assert.equal(saved.version, 1);
  assert.deepEqual(saved.entries.find((e) => e.id === "me"),
    { id: "me", accountId: "me", name: "Aster", lastActiveUnixMs: T0 + 5000, action: "in the guild hold", signedIn: true });
  clock.now += 60_000;
  const after = make().fetch("me").view.presence.find((p) => p.id === "me");
  assert.deepEqual(after, { id: "me", accountId: "me", name: "Aster", lastActiveUnixMs: T0 + 5000, action: "in the guild hold" },
    "last seen and activity survive the restart (wall-clock ms)");
});

test("presence: repeats are coalesced, flush writes them, changes are written at once", () => {
  const { svc, clock, presenceStore, make } = setup();
  svc.found("me", "Aster", "G");
  svc.reportPresence("me", "Aster", "idle");
  const writes = presenceStore.writes;
  clock.now += 1000;
  svc.reportPresence("me", "Aster", "idle");
  assert.equal(presenceStore.writes, writes, "the same action a second later waits");
  assert.equal(JSON.parse(presenceStore.text).entries[0].lastActiveUnixMs, T0);
  assert.ok(svc.flushPresence());
  assert.equal(JSON.parse(presenceStore.text).entries[0].lastActiveUnixMs, T0 + 1000, "flush writes the pending time");
  clock.now += 1000;
  svc.reportPresence("me", "Aster", "on their board");
  assert.equal(JSON.parse(presenceStore.text).entries[0].action, "on their board", "a new action is written at once");
  clock.now += PRESENCE_WRITE_EVERY_MS;
  svc.reportPresence("me", "Aster", "on their board");
  assert.equal(JSON.parse(presenceStore.text).entries[0].lastActiveUnixMs, clock.now, "a repeat after the window is written");
  // a failed write keeps it in memory and retries
  presenceStore.fail = true;
  clock.now += 1;
  svc.reportPresence("me", "Aster", "raiding");
  assert.equal(svc.fetch("me").view.presence[0].action, "raiding");
  assert.equal(svc.flushPresence(), false);
  presenceStore.fail = false;
  assert.ok(svc.flushPresence());
  assert.equal(make().fetch("me").view.presence[0].action, "raiding");
});

test("presence: an unreadable presence.json is never overwritten; a clock set back clamps last seen", () => {
  const bad = memStore("{not json");
  const p = createPresenceLedger({ store: bad, clock: () => T0 });
  assert.match(p.unavailableReason, /JSON|Unexpected|token/i);
  p.touch("me", "Aster", "idle", T0, false);
  assert.equal(p.get("me").action, "idle", "still works in memory");
  assert.equal(bad.writes, 0);
  assert.equal(bad.text, "{not json");
  const future = memStore(JSON.stringify({ version: 1, entries: [{ id: "me", name: "A", lastActiveUnixMs: T0 + 99_999, action: "x" }] }));
  assert.equal(createPresenceLedger({ store: future, clock: () => T0 }).get("me").lastActiveUnixMs, T0);
});

test("presence: repeated activity stays coalesced across a restart", () => {
  const { svc, clock, presenceStore, make } = setup();
  svc.found("me", "Aster", "G");
  svc.reportPresence("me", "Aster", "idle");
  const writes = presenceStore.writes;
  clock.now += 1000;
  const restarted = make();
  restarted.reportPresence("me", "Aster", "idle");
  assert.equal(presenceStore.writes, writes);
  assert.equal(restarted.fetch("me").view.presence[0].lastActiveUnixMs, T0 + 1000);
  assert.ok(restarted.flushPresence());
  assert.equal(make().fetch("me").view.presence[0].lastActiveUnixMs, T0 + 1000);
});

test("presence: founding a new guild clears the saved roster", () => {
  const { svc, presenceStore } = setup();
  svc.found("me", "Aster", "G");
  svc.reportPresence("me", "Aster", "idle");
  assert.equal(JSON.parse(presenceStore.text).entries.length, 1);
});

test("presence over HTTP: a token request is the token's account and is marked signed in", () => {
  const { svc, presenceStore } = setup();
  svc.found("acct-1", "Aster", "G");
  const body = JSON.stringify({ wire: 1, actor: "spoofed", name: "Aster", action: "in the guild hold" });
  const r = handleGuildApi(svc, "POST", "/api/guild/presence", body, "acct-1");
  assert.equal(r.body.status, "Ok");
  const e = JSON.parse(presenceStore.text).entries.find((x) => x.id === "acct-1");
  assert.deepEqual([e.signedIn, e.action], [true, "in the guild hold"]);
  assert.equal(JSON.parse(presenceStore.text).entries.some((x) => x.id === "spoofed"), false);
  handleGuildApi(svc, "POST", "/api/guild/presence", JSON.stringify({ wire: 1, actor: "acct-1", action: "idle" }));
  assert.equal(JSON.parse(presenceStore.text).entries.find((x) => x.id === "acct-1").signedIn, false);
});

// ---------------------------------------------------------------- defender notices

test("notices: a resolved snapshot raid notifies the defender once, on their next fetch", () => {
  const { svc, clock, noticeStore, make } = setup({ names: { "acct-bea": "Bea" } });
  const d = svc.declareRaid("me", STRONG, beaHold());
  assert.equal(d.status, "Ok");
  assert.equal(svc.fetch("acct-bea", true).notifications, undefined, "nothing while the raid marches");
  clock.now = T0 + MARCH_MS;
  const attackerView = svc.fetchRaids("me");
  assert.equal(attackerView.notifications, undefined, "the raider gets no defender notice");
  const raid = attackerView.raids[0];
  assert.equal(raid.result.outcome, "Victory");
  const stored = JSON.parse(noticeStore.text);
  assert.equal(stored.notices.length, 1);
  assert.deepEqual([stored.notices[0].defender, stored.notices[0].read], ["bea", false], "persisted before anyone reads it");

  // a restart before Bea signs in keeps the notice
  const svc2 = make();
  const got = svc2.fetch("acct-bea", true);
  assert.equal(got.status, "NoGuild", "no guild needed to receive a notice");
  assert.equal(got.notifications.length, 1);
  const n = got.notifications[0];
  assert.equal(n.raider, "Aster");
  assert.equal(n.outcome, "Victory");
  assert.equal(n.raidId, raid.id);
  assert.equal(n.lootTaken, true);
  assert.deepEqual(n.loot, Object.fromEntries(Object.entries(raid.result.loot).filter(([, v]) => v > 0)));
  assert.equal(n.title, "Your hold was raided");
  assert.match(n.text, /^Aster raided Bea's hold\. Your defenders fell\. Taken: /);
  if (raid.result.damaged) assert.match(n.text, / was left (worn|damaged)\.$/);
  assert.equal(n.atUnixMs, raid.result.endedAtUnixMs);
  assert.equal("defender" in n, false, "the reply carries no addressing fields");

  assert.equal(svc2.fetch("acct-bea", true).notifications, undefined, "marked read: never sent twice");
  assert.equal(svc2.fetchRaids("acct-bea", true).notifications, undefined);
  assert.equal(make().fetch("acct-bea", true).notifications, undefined, "read survives a restart");
  assert.equal(JSON.parse(noticeStore.text).notices[0].read, true);
});

test("notices: a repelled raid, delivered on a raid fetch to a guild member by name", () => {
  const { svc, clock } = setup();
  svc.found("p-bea", "Bea", "G");
  svc.declareRaid("me", WEAK, beaHold());
  clock.now = T0 + MARCH_MS;
  const r = svc.fetchRaids("p-bea"); // the defender's own fetch resolves the raid and delivers the notice
  assert.deepEqual(r.resolved.length, 1);
  assert.equal(r.notifications.length, 1);
  const n = r.notifications[0];
  assert.deepEqual([n.outcome, n.lootTaken, n.damaged, n.title], ["Repelled", false, null, "Raid repelled"]);
  assert.equal(n.text, "Aster raided Bea's hold. Your defenders held. No loot was taken.");
});

test("notices: provinces and unknown holders make none; names match without case", () => {
  const { svc, clock } = setup({ names: { a: "BEA" } });
  svc.declareRaid("me", STRONG, svc.fetchRaids("me").targets[0]); // a province
  svc.declareRaid("you", { ...STRONG, name: "Cole" }, { ...beaHold("snap:0000000000000002"), holder: "Unknown" });
  clock.now = T0 + MARCH_MS;
  svc.fetchRaids("me");
  assert.equal(svc.notices().length, 0);
  clock.now = T0 + COOLDOWN_MS;
  svc.declareRaid("me", STRONG, beaHold());
  clock.now += MARCH_MS;
  assert.equal(svc.fetch("a", true).notifications.length, 1);
});

test("notices: a failed notice write is retried; a failed read-mark still delivers (at least once)", () => {
  const { svc, clock, noticeStore, make } = setup({ names: { b: "Bea" } });
  svc.declareRaid("me", STRONG, beaHold());
  clock.now = T0 + MARCH_MS;
  noticeStore.fail = true;
  svc.fetchRaids("me");
  assert.equal(noticeStore.text, null, "not on disk yet");
  assert.equal(svc.fetch("b", true).notifications, undefined, "delivery waits for the notice write");
  noticeStore.fail = false;
  svc.fetchRaids("me"); // any later take() retries the write
  assert.equal(svc.notices().length, 1);
  assert.equal(JSON.parse(noticeStore.text).notices.length, 1);
  noticeStore.fail = true;
  assert.equal(svc.fetch("b", true).notifications.length, 1, "sent even though the read mark could not be written");
  noticeStore.fail = false;
  assert.equal(make().fetch("b", true).notifications.length, 1, "after a restart it may come once more; the client drops a repeat id");
});

test("notices: delivery waits for the raid ledger to confirm the resolution", () => {
  const { svc, clock, raidStore, noticeStore, make } = setup({ names: { b: "Bea" } });
  svc.declareRaid("me", STRONG, beaHold());
  clock.now = T0 + MARCH_MS;
  raidStore.fail = true; // the raid resolves in memory; raids.json still says Marching
  svc.fetchRaids("me");
  assert.equal(noticeStore.text, null);
  assert.equal(svc.fetch("b", true).notifications, undefined, "an uncommitted raid result stays out of the inbox");
  raidStore.fail = false;
  const again = make(); // restart: the raid is resolved again from the same inputs
  again.fetchRaids("me");
  assert.equal(again.notices().length, 1);
  assert.equal(again.fetch("b", true).notifications.length, 1);
});

test("notices: a resolved raid whose notice never reached the disk gets it on restart", () => {
  const { svc, clock, noticeStore, make } = setup({ names: { b: "Bea" } });
  svc.declareRaid("me", STRONG, beaHold());
  clock.now = T0 + MARCH_MS;
  noticeStore.fail = true;
  svc.fetchRaids("me");
  noticeStore.fail = false;
  assert.equal(noticeStore.text, null, "the first notice file never reached disk");
  assert.equal(make().fetch("b", true).notifications.length, 1);
  assert.equal(make().fetch("b", true).notifications, undefined, "the pending ID never creates a duplicate");
});

test("notices: an unreadable notices.json is left alone and notices are off", () => {
  const { clock, raidStore, guildStore, storesStore } = setup();
  const bad = memStore("[]");
  const svc = createGuildService({ guildStore, raidStore, noticeStore: bad, clock: () => clock.now,
    playerStores: createPlayerStores({ store: storesStore }), nameOf: () => "Bea" });
  assert.match(svc.noticesUnavailableReason, /notices list/);
  svc.declareRaid("me", STRONG, beaHold());
  clock.now += MARCH_MS;
  assert.equal(svc.fetchRaids("me").status, "Ok", "raids still work");
  assert.equal(svc.fetch("b").notifications, undefined);
  assert.equal(bad.writes, 0);
});

test("notices over HTTP: the token's account name finds the notice; the body actor cannot claim it", () => {
  const { svc, clock } = setup({ names: { "acct-bea": "Bea" } });
  svc.declareRaid("me", STRONG, beaHold());
  clock.now = T0 + MARCH_MS;
  const spoof = handleGuildApi(svc, "POST", "/api/raids/fetch", JSON.stringify({ wire: 1, actor: "Bea" }));
  assert.equal(spoof.body.notifications, undefined, "a bare actor string is not a name");
  const impersonated = handleGuildApi(svc, "POST", "/api/guild/fetch", JSON.stringify({ wire: 1, actor: "acct-bea" }));
  assert.equal(impersonated.body.notifications, undefined, "a registered account's inbox requires its token");
  const r = handleGuildApi(svc, "POST", "/api/guild/fetch", JSON.stringify({ wire: 1, actor: "x" }), "acct-bea");
  assert.equal(r.status, 200);
  assert.equal(r.body.notifications.length, 1);
  assert.equal(r.body.notifications[0].raider, "Aster");
});

test("notices: at most NOTICES_PER_REPLY per reply, oldest first; the rest come next time", () => {
  const { svc, clock } = setup({ names: { b: "Bea" } });
  const total = NOTICES_PER_REPLY + 2;
  for (let i = 0; i < total; i++) {
    svc.declareRaid(`r${i}`, { ...STRONG, name: `R${i}` }, beaHold(`snap:${String(i).padStart(16, "0")}`));
  }
  clock.now = T0 + MARCH_MS;
  const first = svc.fetch("b", true).notifications;
  assert.equal(first.length, NOTICES_PER_REPLY);
  assert.equal(first[0].raider, "R0");
  assert.equal(svc.fetch("b", true).notifications.length, 2);
});

test("noticeFor: wording for a victory with no loot and a worn building", () => {
  const n = noticeFor({
    id: "raid-1", declaredAtUnixMs: T0, arrivesAtUnixMs: T0 + MARCH_MS, attackerName: "Cole", targetName: "Bea's hold", holder: "Bea",
    result: { outcome: "Victory", loot: {}, damaged: { kind: "LumberCamp", row: 1, col: 2, state: "Worn" }, endedAtUnixMs: T0 + MARCH_MS + 900 },
  });
  assert.equal(n.text, "Cole raided Bea's hold. Your defenders fell. No loot was taken. Lumber Camp was left worn.");
  assert.deepEqual(n.damaged, { label: "Lumber Camp", state: "worn" });
  assert.equal(n.atUnixMs, T0 + MARCH_MS + 900);
});

test("notices: the raider's own guild sync never steals the raid's \"resolved\" report", () => {
  const { svc, clock } = setup({ names: { me: "Aster" } });
  svc.found("me", "Aster", "G");
  const d = svc.declareRaid("me", STRONG, beaHold());
  clock.now = T0 + MARCH_MS;
  svc.fetch("me"); // the raider's 5 s guild sync lands first
  assert.deepEqual(svc.fetchRaids("me").resolved, [d.raids[0].id], "the raid fetch still reports it resolved");
});
