// The guild + raid authority for the Godot prototype (a port of LocalGuildService in
// godot/core/Game.Core/GuildService.cs and RaidService.cs, run on the server).
//
// It owns the only guild and raid ledger. Every time comes from the injected server clock: build starts and
// finishes, raid declarations and arrivals. No request carries a time. A client-initiated change is applied,
// written to disk, and only then answered "Ok"; when the write fails the change is undone and the reply is
// "Unavailable", so a client never sees a success the server could forget on restart.
// Builds that come due and raids that arrive are finished from the clock alone, so if their write fails they are
// kept in memory (persisted: false) and retried: a restart recomputes the same result from the same inputs.
//
// Donations are paid from the server's copy of the donor's home stores (playerstores.mjs): checked, deducted and
// written together with the treasury before the reply says "Ok". The reply carries the donor's copy as "stores".
//
// Presence (presence.mjs) is written to presence.json and restored on start, so "last seen" survives a restart.
// Raid-defender notices (notices.mjs) are recorded when a snapshot raid resolves, written to notices.json, and handed to
// the defender as "notifications" on their next fetch / raid fetch (then marked read). The defender is found by
// account id (the hold's holderId from the visit card); display names are only a fallback for old cards without one.
//
// Replies are already in the GuildWire / RaidWire JSON shape.
// One guild per server, as in the stub: the protocol carries no guild id yet.

import * as G from "./guildrules.mjs";
import * as R from "./raidrules.mjs";
import { randomUUID } from "node:crypto";
import { createPlayerStores } from "./playerstores.mjs";
import { createPresenceLedger } from "./presence.mjs";
import { createNoticeLedger, addressedTo } from "./notices.mjs";

export const MAX_RAIDS_KEPT = 40;
export const RAIDS_PER_REPLY = 8;
/** Snapshot holds the ledger remembers (provinces are not counted). A full ledger refuses new snapshots. */
export const MAX_SNAPSHOT_TARGETS = 200;
const MAX_TARGET_ID = 64, MAX_TARGET_TEXT = 48;

/** A member counts as "online" in GET /me and GET /guild when presence saw them within this window (server wall clock). */
export const ONLINE_WINDOW_MS = 5 * 60 * 1000;
export const SAVE_FAILED_GUILD = "The guild server could not save that change, so nothing changed. Try again.";
export const SAVE_FAILED_RAID = "The raid server could not save that raid, so it was not declared. Try again.";

/**
 * @param {{ guildStore: { read(): string|null, write(text: string): void },
 *           raidStore: { read(): string|null, write(text: string): void },
 *           playerStores?: ReturnType<typeof createPlayerStores>,
 *           presenceStore?: { read(): string|null, write(text: string): void },
 *           noticeStore?: { read(): string|null, write(text: string): void },
 *           nameOf?: (actorId: string) => string|undefined,
 *           clock: () => number }} deps
 * Without playerStores / presenceStore / noticeStore those live in memory only (tests). nameOf gives a signed-in
 * account's display name (index.mjs: the login token's account), or undefined for an id that is not a token account.
 * It is used to find old, name-addressed raid notices and to keep unsigned requests from claiming a token account.
 *
 * localId (fetch, reportStores, fetchRaids, declareRaid): the client's stable local fallback id (its profile id). A
 * signed-in caller also receives notices for holds shared under that id while it was offline.
 */
export function createGuildService({ guildStore, raidStore, clock, playerStores, presenceStore, noticeStore, nameOf }) {
  const stores = playerStores ?? createPlayerStores({ store: { read: () => null, write() {} } });
  const memory = () => ({ read: () => null, write() {} });
  const presence = createPresenceLedger({ store: presenceStore ?? memory(), clock });
  const notices = createNoticeLedger({ store: noticeStore ?? memory() });
  let guild = null;
  let revision = 1;
  let lastDonationId = null;
  let dirty = false;
  let unavailableReason = null;

  let targets = [];
  let raids = []; // newest first
  let raidRevision = 1;
  let nextRaidId = 1;
  let raidDirty = false;
  let raidUnavailableReason = null;
  const pendingNoticeRaidIds = new Set();

  // ---------------------------------------------------------------- load

  (function loadGuild() {
    let text;
    try { text = guildStore.read(); } catch (e) { unavailableReason = e.message; return; }
    if (text === null || text === undefined) return;
    let savedAt;
    try {
      const dto = JSON.parse(text);
      ({ guild, savedAt } = G.guildFromSave(dto));
      revision = Number.isSafeInteger(dto.revision) && dto.revision > 0 ? dto.revision : 1;
      lastDonationId = typeof dto.lastDonationId === "string" ? dto.lastDonationId : null;
    } catch (e) {
      unavailableReason = e.message; // the file is left as it is
      guild = null;
      return;
    }
    const now = clock();
    // Builds keep running while the server is down: finish times are absolute. A clock set back since the save
    // moves running builds back with it, so they keep their time left.
    if (savedAt > 0 && now < savedAt) {
      G.rebase(guild, now - savedAt);
      dirty = true;
    }
    if (G.update(guild, now).length > 0) {
      revision++;
      dirty = true;
    }
  })();
  stores.recoverDonation(lastDonationId, unavailableReason === null);

  (function loadRaids() {
    targets = R.seedProvinces();
    let text;
    try { text = raidStore.read(); } catch (e) { raidUnavailableReason = e.message; return; }
    if (text === null || text === undefined) return;
    try {
      const ledger = R.ledgerFromJson(text);
      for (const t of ledger.targets) {
        const i = targets.findIndex((x) => x.id === t.id);
        if (i >= 0) targets[i] = t;
        else if (t.kind === "Snapshot") targets.push(t); // a province no longer seeded is dropped
      }
      raids = ledger.raids.slice(0, MAX_RAIDS_KEPT);
      raidRevision = Math.max(1, ledger.revision);
      nextRaidId = Math.max(ledger.nextId, raids.length + 1);
      const pending = ledger.pendingNoticeRaidIds ?? (notices.loadedFromFile
        ? raids.filter((r) => r.status === "Resolved" && r.kind === "Snapshot").map((r) => r.id) : []);
      for (const id of pending) pendingNoticeRaidIds.add(id);
    } catch (e) {
      raidUnavailableReason = e.message;
      targets = [];
      raids = [];
    }
  })();
  // Pending notice IDs on disk identify resolutions committed before an interrupted notice write.
  if (pendingNoticeRaidIds.size > 0) saveConfirmedNotices(clock());

  // ---------------------------------------------------------------- guild internals

  function saveGuild(now) {
    if (!guild) return true;
    try {
      guildStore.write(JSON.stringify({ ...G.guildToSave(guild, now), revision,
        ...(lastDonationId ? { lastDonationId } : {}) }, null, 2));
      dirty = false;
      return true;
    } catch {
      dirty = true;
      return false;
    }
  }

  function advance(now) {
    if (!guild) return [];
    const finished = G.update(guild, now);
    if (finished.length > 0) {
      revision++;
      dirty = true;
    }
    return finished;
  }

  function touch(actorId, action, now, signedIn) {
    const m = guild && G.member(guild, actorId);
    if (!m) return;
    action = String(action ?? "").trim();
    if (action.length === 0) action = "active";
    if (action.length > G.MAX_ACTION_LENGTH) action = action.slice(0, G.MAX_ACTION_LENGTH);
    presence.touch(m.id, m.name, action, now, signedIn);
  }

  /**
   * Who the caller is for raid notices: { ids, names }. ids: the actor's account id (the login token's account when
   * signedIn, else the request's account id) plus, when signed in, its local fallback id. names: token account,
   * guild member and last presence name (used only for old visit cards with no account id). An unsigned request for
   * an id that belongs to a token account gets nothing: only the token proves that account.
   */
  function callerOf(actorId, signedIn, localId = "") {
    const ids = new Set();
    const names = new Set();
    const who = { ids, names };
    const add = (n) => { if (typeof n === "string" && n.trim() !== "") names.add(n); };
    const id = R.accountIdText(actorId);
    if (id === "") return who;
    let accountName;
    try { accountName = nameOf?.(id); } catch { return who; }
    const lastSeen = presence.get(id);
    if (!signedIn && (accountName || lastSeen?.signedIn)) return who;
    ids.add(id);
    const local = R.accountIdText(localId);
    if (signedIn && local !== "" && local !== id) {
      let localIsAccount;
      try { localIsAccount = Boolean(nameOf?.(local)); } catch { localIsAccount = true; }
      if (!localIsAccount && presence.get(local)?.signedIn !== true) ids.add(local);
    }
    if (signedIn) add(accountName);
    add(guild && G.member(guild, id)?.name);
    add(lastSeen?.name);
    return who;
  }

  /** Adds the actor's unread raid notices to a reply (and marks them read). */
  function withNotices(reply, actorId, now, signedIn, localId) {
    const who = callerOf(actorId, signedIn, localId);
    // A raid on the caller's own hold that has arrived is fought out first (from the clock alone, as on a raid fetch),
    // so a defender who only syncs the guild still hears about it when the raider has gone offline. Other raids are
    // left for the raider's own raid fetch, which reports them as "resolved".
    if (raidUnavailableReason === null && (who.ids.size > 0 || who.names.size > 0)) {
      const addressedToCaller = (r) => r.kind === "Snapshot" && addressedTo(r.holderId, r.holder, who.ids, who.names);
      advanceRaids(now, addressedToCaller);
      if (raidDirty && raids.some((r) => pendingNoticeRaidIds.has(r.id) && addressedToCaller(r))) saveRaids(now);
    }
    const list = notices.take(who, now);
    return list.length > 0 ? { ...reply, notifications: list } : reply;
  }

  function guildReply(status, message, now, finished, persisted = true) {
    let view;
    if (guild) {
      view = {
        revision,
        serverUnixMs: now,
        guild: G.guildToSave(guild, now),
        presence: guild.members.map((m) => {
          const p = presence.get(m.id);
          return p ? { id: m.id, accountId: p.accountId || m.id, name: m.name, lastActiveUnixMs: Math.min(p.lastActiveUnixMs, now), action: p.action }
            : { id: m.id, accountId: m.id, name: m.name, lastActiveUnixMs: 0, action: "" };
        }),
      };
    }
    return { wire: 1, status, message, finished: [...finished], persisted, ...(view ? { view } : {}) };
  }

  const blocked = () => (unavailableReason === null ? null
    : { wire: 1, status: "Unavailable", message: "Guild file not loaded on the server", finished: [], persisted: true });
  const saveFailed = (finished) => ({ wire: 1, status: "Unavailable", message: SAVE_FAILED_GUILD, finished: [...finished], persisted: false });
  const keepOrRetry = (now, finished) => (finished.length > 0 || dirty ? saveGuild(now) : true);

  /** Runs a client-initiated change: applied, written, and only then confirmed. Undone when the write fails. */
  function mutate(actorId, presenceText, op) {
    const no = blocked();
    if (no) return no;
    const now = clock();
    const finished = advance(now);
    if (!guild) return guildReply("NoGuild", "No guild yet", now, finished, keepOrRetry(now, finished));
    const before = structuredClone(guild);
    const r = op(guild, now);
    if (!r.ok) return guildReply("Refused", r.message, now, finished, keepOrRetry(now, finished));
    revision++;
    if (!saveGuild(now)) {
      guild = before;
      revision--;
      dirty = true; // finished builds (if any) still need a write
      return saveFailed(finished);
    }
    touch(actorId, presenceText, now);
    return guildReply("Ok", r.message, now, finished, true);
  }

  // ---------------------------------------------------------------- raid internals

  function saveRaids(now) {
    const pending = [...pendingNoticeRaidIds].filter((id) => raids.some((r) => r.id === id));
    try {
      raidStore.write(R.ledgerToJson({ revision: raidRevision, nextId: nextRaidId, targets, raids, pendingNoticeRaidIds: pending }, now));
      raidDirty = false;
    } catch {
      raidDirty = true;
      return false;
    }
    pendingNoticeRaidIds.clear();
    for (const id of pending) pendingNoticeRaidIds.add(id);
    saveConfirmedNotices(now);
    return true;
  }

  function saveConfirmedNotices(now) {
    if (pendingNoticeRaidIds.size === 0) return;
    for (const id of pendingNoticeRaidIds) notices.record(raids.find((r) => r.id === id));
    if (notices.flush(now)) pendingNoticeRaidIds.clear();
  }

  /** Fights out every raid that has arrived, oldest arrival first, and applies the confirmed results. */
  function advanceRaids(now, includes = () => true) {
    const resolved = [];
    const due = raids.filter((r) => r.status === "Marching" && now >= r.arrivesAtUnixMs && includes(r))
      .sort((a, b) => a.arrivesAtUnixMs - b.arrivesAtUnixMs || (a.id < b.id ? -1 : a.id > b.id ? 1 : 0));
    for (const raid of due) {
      const ti = targets.findIndex((t) => t.id === raid.targetId);
      const ri = raids.indexOf(raid);
      let result;
      if (ti < 0) {
        result = {
          outcome: "Repelled", seed: "0", exchanges: 0, attackerHits: 0, defenderHits: 0, attackerHp: 0, defenderHp: 0,
          loot: {}, damaged: null, endedAtUnixMs: raid.arrivesAtUnixMs,
          replay: [{ at: raid.arrivesAtUnixMs, text: `${raid.targetName} is gone; the raiders turn home.` }],
        };
      } else {
        // The target cannot change while a raid on it marches, so its revision is still the declared one.
        const target = { ...targets[ti], revision: raid.targetRevision };
        result = R.resolveRaid(raid.attackerId, raid.attacker, target, raid.declaredAtUnixMs, raid.arrivesAtUnixMs);
        targets[ti] = R.applyRaid(targets[ti], result);
      }
      raids[ri] = { ...raid, status: "Resolved", result };
      raidRevision++;
      raidDirty = true;
      resolved.push(raid.id);
      if (raid.kind === "Snapshot") pendingNoticeRaidIds.add(raid.id);
    }
    return resolved;
  }

  const unclaimed = (r) => r.result?.outcome === "Victory" && R.lootTotal(r.result) > 0 && !r.claimed;

  function trimRaids() {
    const lastIndex = (pred) => { for (let i = raids.length - 1; i >= 0; i--) if (pred(raids[i])) return i; return -1; };
    while (raids.length > MAX_RAIDS_KEPT) {
      let drop = lastIndex((r) => r.status !== "Marching" && !unclaimed(r));
      if (drop < 0) drop = lastIndex((r) => r.status !== "Marching");
      if (drop < 0) break;
      raids.splice(drop, 1);
    }
  }

  function raidReply(actorId, status, message, now, resolved, claimed, persisted) {
    const mine = raids.filter((r) => r.attackerId === actorId)
      .sort((a, b) => b.declaredAtUnixMs - a.declaredAtUnixMs).slice(0, RAIDS_PER_REPLY);
    return {
      wire: 1, status, message, revision: raidRevision, serverUnixMs: now, persisted,
      targets: structuredClone(targets), raids: structuredClone(mine),
      claimed: { ...(claimed || {}) }, resolved: [...resolved],
    };
  }

  const raidUnavailable = (message) => ({
    wire: 1, status: "Unavailable", message, revision: 0, serverUnixMs: 0, persisted: true,
    targets: [], raids: [], claimed: {}, resolved: [],
  });
  const raidBlocked = () => (raidUnavailableReason === null ? null : raidUnavailable("Raid ledger not loaded on the server"));

  // ---------------------------------------------------------------- player stores

  const storesBlocked = () => (stores.unavailableReason === null ? null
    : { wire: 1, status: "Unavailable", message: "Store ledger not loaded on the server", finished: [], persisted: true });
  const withStores = (reply, actorId) => {
    const copy = stores.get(actorId);
    return copy ? { ...reply, stores: copy } : reply;
  };

  // ---------------------------------------------------------------- read-only views (GET /me, GET /guild)

  /** { name } when accountId is a member of a loaded, named guild; null when not a member; undefined when not loaded. */
  function ownGuild(accountId) {
    if (unavailableReason !== null) return undefined;
    const id = R.accountIdText(accountId);
    if (!guild || id === "" || !G.member(guild, id)) return null;
    const name = typeof guild.name === "string" ? guild.name.trim() : "";
    return name ? { name } : undefined;
  }

  /** True when presence saw this member within ONLINE_WINDOW_MS of now. Reads only. */
  function seenRecently(id, now) {
    const p = presence.get(id);
    return p !== undefined && p.lastActiveUnixMs > 0 && now - Math.min(p.lastActiveUnixMs, now) < ONLINE_WINDOW_MS;
  }

  // ---------------------------------------------------------------- the contract (IGuildService)

  const api = {
    get unavailableReason() { return unavailableReason; },
    get raidUnavailableReason() { return raidUnavailableReason; },
    get storesUnavailableReason() { return stores.unavailableReason; },
    get presenceUnavailableReason() { return presence.unavailableReason; },
    get noticesUnavailableReason() { return notices.unavailableReason; },
    /** Writes presence still waiting in memory (coalesced repeats). index.mjs calls it on a timer and on shutdown. */
    flushPresence() { return presence.flush(clock()); },
    /** Every recorded defender notice (tests and diagnostics). */
    notices: () => notices.all(),
    /**
     * Read-only guild summary for GET /me: { name, members, online } when accountId is a member (omitting online when
     * presence.json failed to load), null when it is not (or there is no guild), undefined when guild.json is not
     * loaded or has a blank name (the caller then omits the key). online counts members presence saw within
     * ONLINE_WINDOW_MS. Settles no build or raid, touches no presence, marks no notice read.
     */
    membershipOf(accountId) {
      const own = ownGuild(accountId);
      if (!own) return own;
      if (presence.unavailableReason !== null) return { name: own.name, members: guild.members.length };
      const now = clock();
      const online = guild.members.filter((m) => seenRecently(m.id, now)).length;
      return { name: own.name, members: guild.members.length, online };
    },
    /**
     * Read-only guild roster for GET /guild: { name, members: [{ id, name, rank, online }] } when accountId is a
     * member (members in guild order; online is left out of every row when presence.json failed to load), null when
     * it is not (or there is no guild), undefined when guild.json is not loaded or has a blank name (the caller then
     * answers 503). Same rules as membershipOf: settles no build or raid, touches no presence, marks no notice read,
     * writes nothing.
     */
    rosterOf(accountId) {
      const own = ownGuild(accountId);
      if (!own) return own;
      const known = presence.unavailableReason === null;
      const now = clock();
      const members = guild.members.map((m) => ({ id: m.id, name: m.name, rank: m.rank,
        ...(known ? { online: seenRecently(m.id, now) } : {}) }));
      return { name: own.name, members };
    },
    /** Records activity from another service (research.mjs: "researching Field Drills") for a guild member. */
    noteActivity(actorId, action) { touch(actorId, action, clock()); },

    fetch(actorId, signedIn = false, localId = "") {
      const no = blocked();
      if (no) return no;
      const now = clock();
      const finished = advance(now);
      if (!guild) return withNotices(guildReply("NoGuild", "No guild yet", now, finished), actorId, now, signedIn, localId);
      return withNotices(guildReply("Ok", "", now, finished, keepOrRetry(now, finished)), actorId, now, signedIn, localId);
    },

    found(actorId, actorName, guildName) {
      const no = blocked();
      if (no) return no;
      const now = clock();
      if (guild) {
        const finished = advance(now);
        return guildReply("Refused", "Already in a guild", now, finished, keepOrRetry(now, finished));
      }
      if (String(actorId ?? "").trim() === "") return guildReply("Refused", "Sign in first", now, []);
      guild = G.foundGuild(guildName, actorId, actorName);
      revision++;
      if (!saveGuild(now)) {
        guild = null;
        revision--;
        dirty = false;
        return saveFailed([]);
      }
      presence.clear();
      touch(actorId, "founding the guild", now);
      return guildReply("Ok", "Guild founded", now, [], true);
    },

    /**
     * Pays a donation from the actor's server-side stores. Rules first (rank, store, amount), then the copy: short
     * or never reported is "Refused" and nothing changes. Otherwise the copy is deducted and written, then the
     * treasury; if either write fails both are undone and the reply is "Unavailable".
     */
    donate(actorId, store, amount) {
      const no = blocked() ?? storesBlocked();
      if (no) return no;
      const now = clock();
      const finished = advance(now);
      if (!guild) return guildReply("NoGuild", "No guild yet", now, finished, keepOrRetry(now, finished));
      const before = structuredClone(guild);
      const refuse = (message) => {
        guild = before;
        return withStores(guildReply("Refused", message, now, finished, keepOrRetry(now, finished) && stores.retry()), actorId);
      };
      const r = G.donate(guild, actorId, store, amount);
      if (!r.ok) return refuse(r.message);
      const short = stores.shortfall(actorId, store, amount);
      if (short) {
        const reply = refuse(short);
        return reply.stores ? { ...reply, shortStore: store } : reply;
      }

      const donationId = randomUUID();
      const undoSpend = stores.spend(actorId, store, amount, donationId);
      revision++;
      if (!stores.save()) {
        undoSpend(); // the failed write left stores.json as it was
        stores.retry();
        guild = before;
        revision--;
        dirty = true; // finished builds (if any) still need a write
        return saveFailed(finished);
      }
      const previousDonationId = lastDonationId;
      lastDonationId = donationId;
      if (!saveGuild(now)) {
        lastDonationId = previousDonationId;
        undoSpend();
        stores.save(); // put the copy back; if this write fails too the copy stays dirty and is retried
        guild = before;
        revision--;
        dirty = true;
        return saveFailed(finished);
      }
      stores.confirmDonation();
      touch(actorId, `donating ${store}`, now);
      return withStores(guildReply("Ok", r.message, now, finished, true), actorId);
    },

    /**
     * The client reports its home stores; they become the actor's server-side copy within the growth cap
     * (playerstores.mjs capGrowth). Answers like fetch, plus "stores" (the server's count). When the cap lowered a
     * store the reply also carries "clamped" (store names) and "storesNote" (text the client shows).
     */
    reportStores(actorId, reported, signedIn = false, localId = "") {
      const no = blocked() ?? storesBlocked();
      if (no) return no;
      const r = stores.report(actorId, reported, clock());
      if (!r.ok) {
        return r.unavailable
          ? { wire: 1, status: "Unavailable", message: r.message, finished: [], persisted: false }
          : { wire: 1, status: "Refused", message: r.message, finished: [], persisted: true };
      }
      const reply = withStores(api.fetch(actorId, signedIn, localId), actorId);
      return r.clamped.length > 0 ? { ...reply, clamped: [...r.clamped], storesNote: r.note } : reply;
    },

    startBuild(actorId, hallId) {
      return mutate(actorId, `building the ${G.hall(hallId)?.name ?? "hall"}`, (g, now) => G.startBuild(g, actorId, hallId, now));
    },

    unlockTier(actorId) {
      return mutate(actorId, "raising the guild tier", (g) => G.unlockTier(g, actorId));
    },

    /** signedIn: true when the HTTP request carried a valid login token (the actor is then the token's account). */
    reportPresence(actorId, displayName, action, signedIn) {
      const no = blocked();
      if (no) return no;
      const now = clock();
      const finished = advance(now);
      if (!guild) return guildReply("NoGuild", "No guild yet", now, finished);
      const m = G.member(guild, actorId);
      if (!m) return guildReply("Refused", "Not a guild member", now, finished, keepOrRetry(now, finished));
      const wanted = String(displayName ?? "").trim();
      if (wanted !== "" && G.trimName(wanted, m.name) !== m.name) {
        const before = structuredClone(guild);
        G.renameMember(guild, actorId, wanted);
        revision++;
        if (!saveGuild(now)) {
          guild = before;
          revision--;
          dirty = true;
          return saveFailed(finished);
        }
      }
      touch(actorId, action, now, signedIn);
      return guildReply("Ok", "", now, finished, keepOrRetry(now, finished));
    },

    fetchRaids(actorId, signedIn = false, localId = "") {
      const no = raidBlocked();
      if (no) return no;
      const now = clock();
      const resolved = advanceRaids(now);
      const persisted = !raidDirty || saveRaids(now);
      return withNotices(raidReply(actorId, "Ok", "", now, resolved, null, persisted), actorId, now, signedIn, localId);
    },

    /** localId: the caller's local fallback id, so a hold shared under it while offline is still "your own hold". */
    declareRaid(actorId, attackerIn, target, localId = "") {
      const blockedReply = raidBlocked();
      if (blockedReply) return blockedReply;
      const now = clock();
      const resolved = advanceRaids(now);
      const no = (why) => raidReply(actorId, "Refused", why, now, resolved, null, !raidDirty || saveRaids(now));
      if (String(actorId ?? "").trim() === "") return no("Sign in first");
      if (!attackerIn || !target || !target.id) return no("No target");
      const attacker = R.saneFighter(attackerIn);
      let known = targets.find((t) => t.id === target.id);
      // Snapshot keys predate holderId. Keep the saved target authoritative, but refuse a card with a different
      // address (including legacy vs. account-based) so its raid cannot notify the holder of another card.
      if (known?.kind === "Snapshot" && R.accountIdText(known.holderId) !== R.accountIdText(target.holderId)) {
        return no("That card's defender differs from the saved hold. Open a freshly shared visit card.");
      }
      if (!known) {
        if (target.kind !== "Snapshot" || !target.id.startsWith("snap:")) return no("No such province");
        if (target.id.length > MAX_TARGET_ID) return no("That hold's key is too long");
        if (targets.filter((t) => t.kind === "Snapshot").length >= MAX_SNAPSHOT_TARGETS) return no("The raid ledger is full; try a province");
        // Prototype trust, as in the stub: the first sight of a snapshot registers it as sent.
        known = R.createTarget("Snapshot", target.id, String(target.name).slice(0, MAX_TARGET_TEXT),
          String(target.holder).slice(0, MAX_TARGET_TEXT), target.defender, target.stores, target.tiles, 1, 0, 0, target.holderId);
      }
      // Your own hold: by account id when the card carries one, else (old cards) by display name.
      const ownIds = new Set([R.accountIdText(actorId), R.accountIdText(localId)].filter((x) => x !== ""));
      if (known.kind === "Snapshot" && addressedTo(known.holderId, known.holder, ownIds, [attacker.name]))
        return no("You cannot raid your own hold");
      if (raids.some((r) => r.status === "Marching" && r.attackerId === actorId)) return no("Your raiders are already marching");
      if (raids.some((r) => r.status === "Marching" && r.targetId === known.id)) return no(`${known.name} is already under attack`);
      const last = raids.filter((r) => r.attackerId === actorId && r.targetId === known.id)
        .reduce((best, r) => (!best || r.declaredAtUnixMs > best.declaredAtUnixMs ? r : best), null);
      if (last && now - last.declaredAtUnixMs < R.COOLDOWN_MS) {
        return no(`Raid ${known.name} again in ${G.countdown(R.COOLDOWN_MS - (now - last.declaredAtUnixMs))}`);
      }

      const before = structuredClone({ targets, raids, raidRevision, nextRaidId });
      if (!targets.some((t) => t.id === known.id)) targets.push(known);
      raids.unshift({
        id: `raid-${nextRaidId++}`, attackerId: actorId, attackerName: attacker.name, attacker,
        targetId: known.id, targetName: known.name, holder: known.holder, ...(known.holderId ? { holderId: known.holderId } : {}),
        kind: known.kind,
        targetRevision: known.revision, declaredAtUnixMs: now, arrivesAtUnixMs: now + R.MARCH_MS,
        status: "Marching", result: null, claimed: false,
      });
      trimRaids();
      raidRevision++;
      if (!saveRaids(now)) {
        ({ targets, raids, raidRevision, nextRaidId } = before);
        raidDirty = true; // resolved raids (if any) still need a write
        return raidUnavailable(SAVE_FAILED_RAID);
      }
      if (guild && G.member(guild, actorId)) touch(actorId, `raiding ${known.name}`, now);
      return raidReply(actorId, "Ok", `Raid on ${known.name} declared`, now, resolved, null, true);
    },

    claimRaid(actorId, raidId) {
      const no = raidBlocked();
      if (no) return no;
      const now = clock();
      const resolved = advanceRaids(now);
      const i = raids.findIndex((r) => r.id === raidId && r.attackerId === actorId);
      const why = i < 0 ? "No such raid" : raids[i].status === "Marching" ? "The raid has not returned yet"
        : raids[i].claimed ? "Loot already collected" : !unclaimed(raids[i]) ? "Nothing to collect" : null;
      if (why) return raidReply(actorId, "Refused", why, now, resolved, null, !raidDirty || saveRaids(now));
      const raid = raids[i];
      raids[i] = { ...raid, claimed: true };
      raidRevision++;
      if (saveRaids(now)) {
        stores.credit(actorId, raid.result.loot); // confirmed loot is not growth the cap should refuse
        return raidReply(actorId, "Ok", "Loot collected", now, resolved, raid.result.loot, true);
      }
      // A payout must survive a restart before the client credits home stores.
      raids[i] = raid;
      raidRevision--;
      raidDirty = true;
      return raidReply(actorId, "Refused", "Loot save pending", now, resolved, null, false);
    },
  };
  return api;
}
