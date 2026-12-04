// The guild + raid service (guildservice.mjs) on a fake clock and memory stores.
import { test } from "node:test";
import assert from "node:assert/strict";
import { createGuildService, SAVE_FAILED_GUILD, SAVE_FAILED_RAID, ONLINE_WINDOW_MS } from "./guildservice.mjs";
import { BUILD_MS_PER_TIER } from "./guildrules.mjs";
import { MARCH_MS, COOLDOWN_MS, seedProvinces } from "./raidrules.mjs";
import { createPlayerStores, SAVE_FAILED_STORES } from "./playerstores.mjs";

const T0 = 1764500000000;

function memStore(text = null) {
  return {
    text, fail: false, writes: 0,
    read() { return this.text; },
    write(t) { if (this.fail) throw new Error("disk full"); this.text = t; this.writes++; },
  };
}

import { STORE_GROWTH_PER_SECOND, STORE_GROWTH_WINDOW_MS, FIRST_REPORT_MAX, capGrowth } from "./playerstores.mjs";

function setup({ guildText = null, raidText = null, storesText = null, presenceText = null } = {}) {
  const clock = { now: T0 };
  const guildStore = memStore(guildText), raidStore = memStore(raidText), storesStore = memStore(storesText), presenceStore = memStore(presenceText);
  const make = () => createGuildService({ guildStore, raidStore, clock: () => clock.now,
    playerStores: createPlayerStores({ store: storesStore }), presenceStore });
  return { clock, guildStore, raidStore, storesStore, presenceStore, svc: make(), make };
}

const RICH = { Food: 10000, Wood: 10000, Stone: 10000, Gold: 10000 };
const fund = (svc, actor) => {
  assert.equal(svc.reportStores(actor, RICH).stores.Wood, 10000);
  for (const s of ["Food", "Wood", "Stone", "Gold"]) assert.equal(svc.donate(actor, s, 500).status, "Ok");
};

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
  svc.reportStores("me", RICH);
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
  assert.equal(svc.reportStores("me", RICH).stores.Gold, 10000, "the server copy is refunded too");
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

test("a donation is deducted from the server's copy of the donor's stores", () => {
  const { svc, make, storesStore } = setup();
  svc.found("me", "Aster", "G");
  const unknown = svc.donate("me", "Wood", 25);
  assert.equal(unknown.status, "Refused");
  assert.match(unknown.message, /no record of your stores/);
  assert.equal(unknown.view.guild.treasury.Wood, 0);

  const rep = svc.reportStores("me", { Food: 5, Wood: 60, Stone: 0, Gold: 1 });
  assert.equal(rep.status, "Ok");
  assert.deepEqual(rep.stores, { Food: 5, Wood: 60, Stone: 0, Gold: 1 });
  assert.equal(rep.view.guild.name, "G", "a report answers like fetch");
  const writes = storesStore.writes;
  svc.reportStores("me", { Food: 5, Wood: 60, Stone: 0, Gold: 1 });
  assert.equal(storesStore.writes, writes, "an unchanged report writes nothing");

  const ok = svc.donate("me", "Wood", 25);
  assert.equal(ok.status, "Ok");
  assert.deepEqual(ok.stores, { Food: 5, Wood: 35, Stone: 0, Gold: 1 });
  assert.equal(ok.view.guild.treasury.Wood, 25);
  assert.equal(svc.donate("me", "Wood", 25).stores.Wood, 10);

  const short = svc.donate("me", "Wood", 25);
  assert.equal(short.status, "Refused");
  assert.equal(short.shortStore, "Wood");
  assert.equal(short.message, "Not enough Wood on the server: you have 10, the donation needs 25. Nothing changed.");
  assert.deepEqual([short.stores.Wood, short.view.guild.treasury.Wood, short.view.guild.members[0].donated], [10, 50, 50]);
  // rules still come first: a non-member hears that, not about stores
  svc.reportStores("stranger", RICH);
  const outsider = svc.donate("stranger", "Wood", 25);
  assert.equal(outsider.message, "Not a guild member");
  assert.equal(outsider.shortStore, undefined);
  assert.equal(svc.reportStores("stranger", RICH).stores.Wood, 10000);

  // the copy survives a restart
  const again = make();
  assert.equal(again.donate("me", "Wood", 25).message, short.message);
  assert.equal(JSON.parse(storesStore.text).players.me.Wood, 10);
});

test("startup reconciles a persisted deduction on either side of the treasury write", () => {
  const { svc, guildStore, storesStore } = setup();
  svc.found("me", "Aster", "G");
  svc.reportStores("me", { Food: 0, Wood: 30, Stone: 0, Gold: 0 });
  const guildBefore = guildStore.text;
  assert.equal(svc.donate("me", "Wood", 25).stores.Wood, 5);
  const storesAfter = storesStore.text;
  const saved = JSON.parse(storesAfter);
  assert.equal(saved.pendingDonation.id, JSON.parse(guildStore.text).lastDonationId);
  const beforeCommit = setup({ guildText: guildBefore, storesText: storesAfter });
  assert.equal(beforeCommit.svc.fetch("me").view.guild.treasury.Wood, 0);
  assert.equal(JSON.parse(beforeCommit.storesStore.text).players.me.Wood, 30);
  assert.equal(beforeCommit.svc.donate("me", "Wood", 25).stores.Wood, 5);
  const afterCommit = setup({ guildText: guildStore.text, storesText: storesAfter });
  assert.equal(afterCommit.svc.fetch("me").view.guild.treasury.Wood, 25);
  assert.equal(afterCommit.svc.donate("me", "Wood", 25).shortStore, "Wood");
  assert.equal(JSON.parse(afterCommit.storesStore.text).players.me.Wood, 5);
  assert.equal(JSON.parse(afterCommit.storesStore.text).pendingDonation, undefined);
});

test("a failed stores write undoes the donation; a failed guild write refunds the copy", () => {
  const { svc, guildStore, storesStore, clock } = setup();
  svc.found("me", "Aster", "G");
  svc.reportStores("me", { Food: 0, Wood: 100, Stone: 0, Gold: 0 });
  storesStore.fail = true;
  const a = svc.donate("me", "Wood", 25);
  assert.deepEqual([a.status, a.message, a.view], ["Unavailable", SAVE_FAILED_GUILD, undefined]);
  storesStore.fail = false;
  let f = svc.reportStores("me", { Food: 0, Wood: 100, Stone: 0, Gold: 0 });
  assert.deepEqual([f.stores.Wood, f.view.guild.treasury.Wood], [100, 0]);
  assert.equal(JSON.parse(storesStore.text).players.me.Wood, 100);

  guildStore.fail = true;
  const b = svc.donate("me", "Wood", 25);
  assert.equal(b.status, "Unavailable");
  guildStore.fail = false;
  f = svc.fetch("me");
  assert.equal(f.view.guild.treasury.Wood, 0);
  assert.equal(JSON.parse(storesStore.text).players.me.Wood, 100);
  assert.equal(svc.donate("me", "Wood", 25).stores.Wood, 75);

  // a report that cannot be written changes nothing
  clock.now += 10 * 60 * 1000; // enough time for the rise to fit under the growth cap
  storesStore.fail = true;
  const r = svc.reportStores("me", { Food: 0, Wood: 9999, Stone: 0, Gold: 0 });
  assert.deepEqual([r.status, r.message], ["Unavailable", SAVE_FAILED_STORES]);
  storesStore.fail = false;
  assert.equal(svc.donate("me", "Wood", 25).stores.Wood, 50);
});

test("an unreadable stores file is never overwritten and blocks donations", () => {
  const { svc, storesStore } = setup({ storesText: "{ nope" });
  svc.found("me", "Aster", "G");
  assert.equal(svc.reportStores("me", RICH).status, "Unavailable");
  assert.equal(svc.donate("me", "Wood", 25).status, "Unavailable");
  assert.equal(svc.fetch("me").status, "Ok", "the rest of the guild still works");
  assert.deepEqual([storesStore.text, storesStore.writes], ["{ nope", 0]);
  assert.ok(svc.storesUnavailableReason.length > 0);
});

test("growth cap: a rise is limited by server time since the last report and clamped with a note", () => {
  const { svc, clock, make, storesStore } = setup();
  svc.found("me", "Aster", "G");
  const first = svc.reportStores("me", { Food: FIRST_REPORT_MAX + 1, Wood: 100, Stone: 0, Gold: 0 });
  assert.deepEqual([first.status, first.stores.Food, first.clamped], ["Ok", FIRST_REPORT_MAX, ["Food"]]);
  assert.match(first.storesNote, /^Server cap: Food 20,000\. Stores grow at most 60 per second/);
  assert.equal(JSON.parse(storesStore.text).players.me.reportedAtUnixMs, T0, "the report time is kept with the copy");

  clock.now += 10_000; // 10 s -> at most +600 per store
  const ok = svc.reportStores("me", { Food: FIRST_REPORT_MAX, Wood: 100 + 10 * STORE_GROWTH_PER_SECOND, Stone: 5, Gold: 0 });
  assert.deepEqual([ok.stores.Wood, ok.clamped, ok.storesNote], [700, undefined, undefined], "a rise inside the cap is taken as is");

  clock.now += 1_000; // +60 allowed
  const cheat = svc.reportStores("me", { Food: 0, Wood: 2_000_000_000, Stone: 5, Gold: 61 });
  assert.equal(cheat.status, "Ok");
  assert.deepEqual(cheat.stores, { Food: 0, Wood: 760, Stone: 5, Gold: 60 }, "drops are taken, rises clamped");
  assert.deepEqual(cheat.clamped, ["Wood", "Gold"]);
  assert.equal(cheat.storesNote, "Server cap: Wood 760, Gold 60. Stores grow at most 60 per second since your last report.");
  assert.equal(cheat.view.guild.name, "G");

  // the same claim again with no time passed changes nothing and still says so
  const again = svc.reportStores("me", { Food: 0, Wood: 2_000_000_000, Stone: 5, Gold: 60 });
  assert.deepEqual([again.stores.Wood, again.clamped], [760, ["Wood"]]);

  // donations are checked against the clamped copy
  assert.equal(svc.donate("me", "Wood", 1000).shortStore, "Wood");
  assert.equal(svc.donate("me", "Wood", 25).stores.Wood, 735);

  // the time stamp survives a restart; a long absence counts at most the window
  clock.now += 3 * STORE_GROWTH_WINDOW_MS;
  const later = make().reportStores("me", { Food: 0, Wood: 2_000_000_000, Stone: 5, Gold: 0 });
  assert.equal(later.stores.Wood, 735 + STORE_GROWTH_PER_SECOND * STORE_GROWTH_WINDOW_MS / 1000);
  assert.deepEqual(later.clamped, ["Wood"]);
});

test("growth cap: a clock set back allows no rise; an old copy without a time counts the whole window", () => {
  const old = { Food: 10, Wood: 10, Stone: 10, Gold: 10, reportedAtUnixMs: T0 };
  assert.deepEqual(capGrowth(old, { Food: 11, Wood: 10, Stone: 0, Gold: 10 }, T0 - 60_000),
    { stores: { Food: 10, Wood: 10, Stone: 0, Gold: 10 }, clamped: ["Food"] });
  const legacy = { ...old, reportedAtUnixMs: 0 };
  assert.deepEqual(capGrowth(legacy, { Food: 100000, Wood: 10, Stone: 10, Gold: 10 }, T0).clamped, []);
});

test("growth cap: spending during a clock rollback preserves the saved growth time", () => {
  const { svc, storesStore, clock, make } = setup();
  const initial = { Food: 100, Wood: 100, Stone: 0, Gold: 0 };
  svc.reportStores("me", initial);
  clock.now = T0 - 60_000;
  assert.equal(make().reportStores("me", { ...initial, Food: 80 }).stores.Food, 80);
  assert.equal(JSON.parse(storesStore.text).players.me.reportedAtUnixMs, T0);
  clock.now = T0 + 1000;
  const later = make().reportStores("me", { ...initial, Food: 80, Wood: 10_000 });
  assert.deepEqual([later.stores.Wood, later.clamped], [160, ["Wood"]]);
});

test("growth cap: claimed raid loot is credited to the server copy", () => {
  const { svc, clock } = setup();
  svc.reportStores("me", { Food: 0, Wood: 0, Stone: 0, Gold: 0 });
  const ford = svc.fetchRaids("me").targets[0];
  const attacker = { name: "Aster", att: 50, str: 50, def: 50, hp: 150, attB: 40, strB: 40, defB: 40, speed: 4, style: "Strength" };
  const d = svc.declareRaid("me", attacker, ford);
  clock.now += MARCH_MS;
  const loot = svc.claimRaid("me", d.raids[0].id).claimed;
  assert.ok(Object.values(loot).some((v) => v > 0));
  const rise = Math.floor(STORE_GROWTH_PER_SECOND * MARCH_MS / 1000);
  const big = Object.fromEntries(["Food", "Wood", "Stone", "Gold"].map((s) => [s, (loot[s] ?? 0) + rise]));
  const r = svc.reportStores("me", big);
  assert.deepEqual([r.stores, r.clamped], [big, undefined], "loot plus the time allowance fits");
});

test("presence and rename", () => {
  const { svc } = setup();
  svc.found("me", "Aster", "G");
  const p = svc.reportPresence("me", "Aster the Bold", "  in the guild hold  ");
  assert.equal(p.status, "Ok");
  const mine = p.view.presence.find((x) => x.id === "me");
  assert.deepEqual(mine, { id: "me", accountId: "me", name: "Aster the Bold", lastActiveUnixMs: T0, action: "in the guild hold" });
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

test("membershipOf: GET /me guild summary is read-only", () => {
  const { svc, clock, guildStore, make } = setup();
  assert.equal(svc.membershipOf("me"), null, "no guild yet");
  svc.found("me", "Aster", "The Second Crown");
  assert.deepEqual(svc.membershipOf("me"), { name: "The Second Crown", members: 3, online: 1 });
  assert.equal(svc.membershipOf("stranger"), null);
  assert.equal(svc.membershipOf(""), null);
  assert.equal(svc.membershipOf(undefined), null);
  svc.reportPresence("local-member", "Odo", "idle", false);
  assert.equal(svc.membershipOf("local-officer").online, 2, "any member sees the counts");
  // a build that comes due is not settled and nothing is written by the read
  fund(svc, "me");
  svc.startBuild("me", "war_hall");
  const writes = guildStore.writes;
  clock.now += BUILD_MS_PER_TIER + ONLINE_WINDOW_MS;
  assert.deepEqual(svc.membershipOf("me"), { name: "The Second Crown", members: 3, online: 0 }, "presence goes stale");
  assert.deepEqual(svc.membershipOf("local-member"), { name: "The Second Crown", members: 3, online: 0 }, "reading membershipOf does not bump online");
  assert.equal(guildStore.writes, writes);
  assert.ok(svc.membershipOf("me").online <= svc.membershipOf("me").members);
  assert.equal(make().membershipOf("me").members, 3, "survives a restart");
  assert.equal(setup({ guildText: "not json" }).svc.membershipOf("me"), undefined, "unreadable guild.json: omitted");
  const badPresence = setup({ guildText: guildStore.text, presenceText: "not json" }).svc;
  assert.deepEqual(badPresence.membershipOf("me"), { name: "The Second Crown", members: 3 }, "unreadable presence.json: omits online");
});

test("rosterOf: GET /guild roster is read-only", () => {
  const { svc, clock, guildStore, presenceStore, make } = setup();
  assert.equal(svc.rosterOf("me"), null, "no guild yet");
  svc.found("me", "Aster", "The Second Crown");
  const roster = svc.rosterOf("me");
  assert.equal(roster.name, "The Second Crown");
  assert.deepEqual(roster.members.map((m) => [m.id, m.rank, m.online]),
    svc.fetch("me").view.guild.members.map((m) => [m.id, m.rank, m.id === "me"]), "guild order, the founder is online");
  assert.ok(roster.members.every((m) => typeof m.name === "string" && Object.keys(m).length === 4));
  assert.equal(svc.rosterOf("stranger"), null);
  assert.equal(svc.rosterOf(""), null);
  assert.equal(svc.rosterOf(undefined), null);
  assert.deepEqual(svc.rosterOf("local-member"), svc.rosterOf("me"), "any member sees the same roster");
  // a build that comes due is not settled, presence is not touched and nothing is written by the read
  fund(svc, "me");
  svc.startBuild("me", "war_hall");
  const writes = guildStore.writes, presenceWrites = presenceStore.writes;
  clock.now += BUILD_MS_PER_TIER + ONLINE_WINDOW_MS;
  assert.ok(svc.rosterOf("me").members.every((m) => m.online === false), "presence goes stale");
  assert.ok(svc.rosterOf("local-member").members.every((m) => m.online === false), "reading the roster does not mark anyone online");
  assert.equal(guildStore.writes, writes);
  assert.equal(presenceStore.writes, presenceWrites);
  assert.equal(svc.rosterOf("me").members.length, svc.membershipOf("me").members, "roster length matches the /me count");
  const copy = svc.rosterOf("me");
  copy.members.pop();
  assert.equal(svc.rosterOf("me").members.length, 3, "rosterOf returns a fresh copy");
  assert.deepEqual(svc.notices(), [], "rosterOf marks or creates no notices");
  assert.equal(make().rosterOf("me").members.length, 3, "survives a restart");
  assert.equal(setup({ guildText: "not json" }).svc.rosterOf("me"), undefined, "unreadable guild.json: unavailable");
  const badPresence = setup({ guildText: guildStore.text, presenceText: "not json" }).svc;
  assert.ok(badPresence.rosterOf("me").members.every((m) => !("online" in m)), "unreadable presence.json: omits online");
});
