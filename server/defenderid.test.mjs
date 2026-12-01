// Account-based defender identity: a visit card's account id travels to the raid target (holderId), the raid record
// and the defender notice (defenderId); the notice reaches that account only. Display names are a fallback for old
// cards without an account id.
import { test } from "node:test";
import assert from "node:assert/strict";
import { createGuildService } from "./guildservice.mjs";
import { handleGuildApi } from "./guildhttp.mjs";
import { createPlayerStores } from "./playerstores.mjs";
import { MARCH_MS, seedProvinces, targetFrom, ledgerFromJson } from "./raidrules.mjs";
import { addressedTo } from "./notices.mjs";

const T0 = 1764500000000;

function memStore(text = null) {
  return { text, read() { return this.text; }, write(t) { this.text = t; } };
}

function setup(names = {}) {
  const clock = { now: T0 };
  const s = { guildStore: memStore(), raidStore: memStore(), storesStore: memStore(), presenceStore: memStore(), noticeStore: memStore() };
  const make = () => createGuildService({
    guildStore: s.guildStore, raidStore: s.raidStore, presenceStore: s.presenceStore, noticeStore: s.noticeStore,
    playerStores: createPlayerStores({ store: s.storesStore }), clock: () => clock.now, nameOf: (id) => names[id],
  });
  return { clock, ...s, svc: make(), make };
}

const STRONG = { name: "Cole", att: 60, str: 60, def: 60, hp: 200, attB: 50, strB: 50, defB: 50, speed: 4, style: "Strength" };
const hold = (holder, holderId, id = "snap:00000000000000be") => ({
  ...seedProvinces()[0], kind: "Snapshot", id, name: `${holder}'s hold`, holder,
  ...(holderId ? { holderId } : {}), stores: { Food: 500, Wood: 400, Stone: 300, Gold: 200 },
});

const post = (svc, path, body, token = null) => handleGuildApi(svc, "POST", path, JSON.stringify({ wire: 1, ...body }), token).body;

test("matching rule: an account id beats the name; names only for cards without one", () => {
  const ids = new Set(["acct-bea"]);
  assert.ok(addressedTo("acct-bea", "Someone else", ids, []));
  assert.ok(!addressedTo("acct-other", "Bea", ids, ["Bea"]), "same name, different account: no match");
  assert.ok(addressedTo("", "BEA", new Set(), ["bea"]), "old card: name without case");
  assert.ok(!addressedTo("", "Unknown", new Set(), ["Unknown"]));
});

test("holderId travels on the wire and survives the ledger; provinces carry none", () => {
  assert.equal(targetFrom(hold("Bea", "acct-bea")).holderId, "acct-bea");
  assert.equal("holderId" in targetFrom(hold("Bea", "")), false);
  assert.equal("holderId" in targetFrom({ ...seedProvinces()[0], holderId: "x" }), false, "a province has no account");
  const { svc, raidStore } = setup();
  assert.equal(svc.declareRaid("cole", STRONG, hold("Bea", "acct-bea")).status, "Ok");
  const ledger = ledgerFromJson(raidStore.text);
  assert.equal(ledger.raids[0].holderId, "acct-bea");
  assert.equal(ledger.targets.find((t) => t.id === "snap:00000000000000be").holderId, "acct-bea");
});

test("the notice goes to the card's account, not to another player with the same name", () => {
  const { svc, clock } = setup({ "acct-bea": "Bea", "acct-imposter": "Bea" });
  svc.declareRaid("cole", STRONG, hold("Bea", "acct-bea"));
  clock.now = T0 + MARCH_MS;
  assert.equal(svc.fetch("acct-imposter", true).notifications, undefined, "a same-named account gets nothing");
  const mine = svc.fetch("acct-bea", true).notifications;
  assert.equal(mine.length, 1);
  assert.equal(mine[0].raider, "Cole");
  assert.equal(svc.notices()[0].defenderId, "acct-bea");
  assert.equal(svc.fetch("acct-bea", true).notifications, undefined, "sent once");
});

test("a saved snapshot key keeps its defender when another visit card reuses the key", () => {
  const { svc, clock, make } = setup({ "acct-bea": "Bea", "acct-other": "Bea" });
  const original = hold("Bea", "acct-bea");
  assert.equal(svc.declareRaid("cole", STRONG, original).status, "Ok");
  clock.now += MARCH_MS;
  const restarted = make();
  for (const card of [hold("Bea", "acct-other"), hold("Bea", "")]) {
    const refused = restarted.declareRaid("different-raider", STRONG, card);
    assert.equal(refused.status, "Refused");
    assert.match(refused.message, /freshly shared visit card/);
    assert.equal(refused.targets.find((target) => target.id === original.id).holderId, "acct-bea");
  }
  assert.equal(restarted.fetch("acct-other", true).notifications, undefined);
  assert.equal(restarted.fetch("acct-bea", true).notifications.length, 1);
});

test("the defender's next sync fights the raid out and delivers, even after a restart", () => {
  const { svc, clock, make } = setup({ "acct-bea": "Bea" });
  svc.declareRaid("cole", STRONG, hold("Bea", "acct-bea"));
  clock.now = T0 + MARCH_MS + 1;
  const restarted = make(); // nobody fetched raids: the raid is still marching on disk
  const reply = post(restarted, "/api/raids/fetch", { actor: "ignored" }, "acct-bea");
  assert.equal(reply.notifications.length, 1);
  assert.equal(make().notices()[0].read, true);
});

test("old cards without an account id still use display-name matching", () => {
  const { svc, clock } = setup({ "acct-bea": "Bea" });
  svc.declareRaid("cole", STRONG, hold("Bea", ""));
  clock.now = T0 + MARCH_MS;
  assert.equal(svc.fetch("acct-bea", true).notifications.length, 1);
  assert.equal("defenderId" in svc.notices()[0], false);
  assert.equal(svc.notices()[0].defender, "bea");
});

test("the token wins over body ids; an unsigned request cannot claim a token account", () => {
  const { svc, clock } = setup({ "acct-bea": "Bea" });
  svc.declareRaid("cole", STRONG, hold("Bea", "acct-bea"));
  clock.now = T0 + MARCH_MS;
  assert.equal(post(svc, "/api/guild/fetch", { accountId: "acct-bea" }).notifications, undefined, "no token, token account");
  assert.equal(post(svc, "/api/guild/fetch", { accountId: "acct-bea" }, "acct-other").notifications, undefined, "token is someone else");
  assert.equal(post(svc, "/api/guild/fetch", { accountId: "nobody" }, "acct-bea").notifications.length, 1);
});

test("offline: the local fallback id is the account; signed in later, the local id still reaches you", () => {
  const { svc, clock } = setup({ "acct-bea": "Bea" });
  svc.declareRaid("cole", STRONG, hold("Bea", "local-bea-1"));
  clock.now = T0 + MARCH_MS;
  // Signed in now, sending the profile id the card was shared under.
  assert.equal(post(svc, "/api/guild/fetch", { accountId: "acct-bea", localId: "local-bea-1" }, "acct-bea").notifications.length, 1);

  svc.declareRaid("cole", STRONG, hold("Bea", "local-bea-1", "snap:00000000000000bf"));
  clock.now += MARCH_MS;
  assert.equal(post(svc, "/api/guild/fetch", { accountId: "local-bea-1" }).notifications.length, 1, "still offline: body account id");
});

test("a signed-in caller cannot claim another token account as its local id", () => {
  const { svc, clock } = setup({ "acct-bea": "Bea", "acct-cole": "Cole" });
  svc.declareRaid("x", { ...STRONG, name: "X" }, hold("Bea", "acct-bea"));
  clock.now = T0 + MARCH_MS;
  assert.equal(post(svc, "/api/guild/fetch", { localId: "acct-bea" }, "acct-cole").notifications, undefined);
});

test("own hold is refused by account id (also the local id); a same-named stranger may be raided", () => {
  const { svc } = setup();
  assert.equal(svc.declareRaid("acct-cole", STRONG, hold("Cole", "acct-cole")).message, "You cannot raid your own hold");
  assert.equal(svc.declareRaid("acct-cole", STRONG, hold("Cole", "local-cole", "snap:00000000000000c1"), "local-cole").message,
    "You cannot raid your own hold");
  assert.equal(svc.declareRaid("acct-cole", STRONG, hold("Cole", "acct-other-cole", "snap:00000000000000c2")).status, "Ok");
  const { svc: old } = setup();
  assert.equal(old.declareRaid("acct-cole", STRONG, hold("Cole", "")).message, "You cannot raid your own hold", "old card: by name");
});

test("presence records carry the account id; the token is the identity", () => {
  const { svc } = setup({ "acct-bea": "Bea" });
  svc.found("acct-bea", "Bea", "G");
  const r = post(svc, "/api/guild/presence", { accountId: "spoof", name: "Bea", action: "idle" }, "acct-bea");
  assert.equal(r.status, "Ok");
  const p = r.view.presence.find((x) => x.id === "acct-bea");
  assert.equal(p.accountId, "acct-bea");
  assert.equal(p.action, "idle");
});
