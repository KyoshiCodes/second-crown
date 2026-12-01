// The guild + raid service (guildservice.mjs) on a fake clock and memory stores.
import { test } from "node:test";
import assert from "node:assert/strict";
import { createGuildService, SAVE_FAILED_GUILD, SAVE_FAILED_RAID } from "./guildservice.mjs";
import { BUILD_MS_PER_TIER } from "./guildrules.mjs";
import { MARCH_MS, COOLDOWN_MS, seedProvinces } from "./raidrules.mjs";

const T0 = 1764500000000;

function memStore(text = null) {
  return {
    text, fail: false, writes: 0,
    read() { return this.text; },
    write(t) { if (this.fail) throw new Error("disk full"); this.text = t; this.writes++; },
  };
}

function setup({ guildText = null, raidText = null } = {}) {
  const clock = { now: T0 };
  const guildStore = memStore(guildText), raidStore = memStore(raidText);
  const make = () => createGuildService({ guildStore, raidStore, clock: () => clock.now });
  return { clock, guildStore, raidStore, svc: make(), make };
}

const fund = (svc, actor) => { for (const s of ["Food", "Wood", "Stone", "Gold"]) assert.equal(svc.donate(actor, s, 500).status, "Ok"); };

test("found, donate, build on the server clock, finish when due", () => {
  const { svc, clock } = setup();
  assert.equal(svc.fetch("me").status, "NoGuild");
  const f = svc.found("me", "Aster", "The Second Crown");
  assert.equal(f.status, "Ok");
  assert.equal(f.view.guild.members[0].rank, "GuildMaster");
  assert.equal(f.view.serverUnixMs, T0);
  assert.equal(svc.found("you", "B", "Other").message, "Already in a guild");
  assert.equal(svc.donate("stranger", "Wood", 25).message, "Not a guild member");
  assert.equal(svc.donate("me", "Wood", 0).status, "Refused");
  fund(svc, "me");
  assert.equal(svc.startBuild("local-member", "war_hall").message, "Officers and the Guild Master build");
  clock.now += 1234;
  const b = svc.startBuild("me", "war_hall");
  assert.equal(b.status, "Ok");
  assert.deepEqual(b.view.guild.halls.war_hall, { tier: 0, buildStartUnixMs: T0 + 1234, buildDoneUnixMs: T0 + 1234 + BUILD_MS_PER_TIER });
  assert.match(svc.startBuild("me", "sanctum").message, /already being built/);
  clock.now += BUILD_MS_PER_TIER - 1;
  assert.deepEqual(svc.fetch("me").finished, []);
  clock.now += 1;
  const done = svc.fetch("me");
  assert.deepEqual(done.finished, ["War Hall I"]);
  assert.equal(done.view.guild.halls.war_hall.tier, 1);
  assert.ok(done.view.revision > b.view.revision);
});

test("a failed write undoes the change and answers Unavailable", () => {
  const { svc, guildStore } = setup();
  svc.found("me", "Aster", "G");
  const before = svc.fetch("me").view;
  guildStore.fail = true;
  const r = svc.donate("me", "Gold", 100);
  assert.equal(r.status, "Unavailable");
  assert.equal(r.message, SAVE_FAILED_GUILD);
  assert.equal(r.view, undefined);
  guildStore.fail = false;
  const after = svc.fetch("me").view;
  assert.equal(after.guild.treasury.Gold, 0);
  assert.equal(after.revision, before.revision);
});

test("a failed write while founding leaves no guild", () => {
  const { svc, guildStore } = setup();
  guildStore.fail = true;
  assert.equal(svc.found("me", "Aster", "G").status, "Unavailable");
  guildStore.fail = false;
  assert.equal(svc.fetch("me").status, "NoGuild");
});

test("a restart keeps the guild, its revision and running builds", () => {
  const s = setup();
  s.svc.found("me", "Aster", "G");
  fund(s.svc, "me");
  const b = s.svc.startBuild("me", "bastion");
  s.clock.now += BUILD_MS_PER_TIER + 5; // the build finishes while the server is down
  const again = s.make();
  const r = again.fetch("me");
  assert.equal(r.view.guild.halls.bastion.tier, 1);
  assert.ok(r.view.revision > b.view.revision);
  assert.equal(r.view.guild.treasury.Wood, 500 - 30);
});

test("an unreadable guild file is never overwritten", () => {
  const { svc, guildStore } = setup({ guildText: "{ not json" });
  for (const r of [svc.fetch("me"), svc.found("me", "A", "G"), svc.donate("me", "Wood", 5)]) assert.equal(r.status, "Unavailable");
  assert.equal(guildStore.text, "{ not json");
  assert.equal(guildStore.writes, 0);
});

test("presence and rename", () => {
  const { svc } = setup();
  svc.found("me", "Aster", "G");
  const p = svc.reportPresence("me", "Aster the Bold", "  in the guild hold  ");
  assert.equal(p.status, "Ok");
  const mine = p.view.presence.find((x) => x.id === "me");
  assert.deepEqual(mine, { id: "me", name: "Aster the Bold", lastActiveUnixMs: T0, action: "in the guild hold" });
  assert.equal(p.view.presence.find((x) => x.id === "local-member").lastActiveUnixMs, 0);
  const rev = p.view.revision;
  assert.equal(svc.reportPresence("me", "Aster the Bold", "idle").view.revision, rev);
  assert.equal(svc.reportPresence("nobody", "X", "y").message, "Not a guild member");
});

test("raids: declare on the server clock, resolve on arrival, claim once", () => {
  const { svc, clock } = setup();
  const start = svc.fetchRaids("me");
  assert.equal(start.targets.length, 3);
  const ford = start.targets[0];
  const attacker = { name: "Aster", att: 50, str: 50, def: 50, hp: 150, attB: 40, strB: 40, defB: 40, speed: 4, style: "Strength" };
  const d = svc.declareRaid("me", attacker, ford);
  assert.equal(d.status, "Ok");
  assert.deepEqual([d.raids[0].declaredAtUnixMs, d.raids[0].arrivesAtUnixMs], [T0, T0 + MARCH_MS]);
  assert.equal(svc.declareRaid("me", attacker, start.targets[1]).message, "Your raiders are already marching");
  assert.equal(svc.declareRaid("you", attacker, ford).message, "Greywater Ford is already under attack");
  assert.equal(svc.claimRaid("me", d.raids[0].id).message, "The raid has not returned yet");
  clock.now = T0 + MARCH_MS;
  const r = svc.fetchRaids("me");
  assert.deepEqual(r.resolved, [d.raids[0].id]);
  const raid = r.raids[0];
  assert.equal(raid.result.outcome, "Victory");
  const c = svc.claimRaid("me", raid.id);
  assert.equal(c.status, "Ok");
  assert.deepEqual(c.claimed, raid.result.loot);
  assert.equal(svc.claimRaid("me", raid.id).message, "Loot already collected");
  assert.equal(svc.claimRaid("you", raid.id).message, "No such raid");
  assert.match(svc.declareRaid("me", attacker, ford).message, /^Raid Greywater Ford again in /);
  clock.now = T0 + COOLDOWN_MS;
  assert.equal(svc.declareRaid("me", attacker, ford).status, "Ok");
});

test("raids: a client-made province is refused; a snapshot registers once; own hold refused", () => {
  const { svc } = setup();
  const attacker = { name: "Aster", att: 10, str: 10, def: 10, hp: 30, attB: 0, strB: 0, defB: 0, speed: 4, style: "Attack" };
  const fake = { ...seedProvinces()[0], id: "province:mine", stores: { Gold: 99999 } };
  assert.equal(svc.declareRaid("me", attacker, fake).message, "No such province");
  const own = { ...seedProvinces()[0], kind: "Snapshot", id: "snap:0000000000000001", holder: "aster" };
  assert.equal(svc.declareRaid("me", attacker, own).message, "You cannot raid your own hold");
  const snap = { ...own, holder: "Bea" };
  assert.equal(svc.declareRaid("me", attacker, snap).status, "Ok");
  assert.equal(svc.fetchRaids("me").targets.length, 4);
});

test("raids: a failed write undoes a declaration and holds back a claim", () => {
  const { svc, raidStore, clock, make } = setup();
  const ford = svc.fetchRaids("me").targets[0];
  const attacker = { name: "Aster", att: 60, str: 60, def: 60, hp: 200, attB: 50, strB: 50, defB: 50, speed: 4, style: "Strength" };
  raidStore.fail = true;
  const d = svc.declareRaid("me", attacker, ford);
  assert.deepEqual([d.status, d.message], ["Unavailable", SAVE_FAILED_RAID]);
  raidStore.fail = false;
  assert.equal(svc.fetchRaids("me").raids.length, 0);
  const ok = svc.declareRaid("me", attacker, ford);
  clock.now += MARCH_MS;
  svc.fetchRaids("me");
  raidStore.fail = true;
  const c = svc.claimRaid("me", ok.raids[0].id);
  assert.deepEqual([c.status, c.message, c.persisted, c.claimed], ["Refused", "Loot save pending", false, {}]);
  raidStore.fail = false;
  assert.equal(svc.claimRaid("me", ok.raids[0].id).status, "Ok");
  // and the claim survives a restart
  assert.equal(make().claimRaid("me", ok.raids[0].id).message, "Loot already collected");
});

test("an unreadable raid ledger is never overwritten", () => {
  const { svc, raidStore } = setup({ raidText: "[]" });
  assert.equal(svc.fetchRaids("me").status, "Unavailable");
  assert.equal(raidStore.writes, 0);
});
