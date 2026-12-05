import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import http from "node:http";
import net from "node:net";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import {
  createDesktopLogins, normalizeCode, formatCode, desktopCodePage, DESKTOP_CODE_ALPHABET, DESKTOP_CODE_LENGTH,
  DESKTOP_CODE_TTL_MS, DESKTOP_START_TTL_MS, MAX_BAD_CODES, BAD_CODE_WINDOW_MS, BAD_CODE, TOO_MANY_CODES,
  DESKTOP_START_EXPIRED,
} from "./desktoplogin.mjs";
import { isNonce, NONCE_COOKIE, BAD_STATE } from "./nonce.mjs";

const here = path.dirname(fileURLToPath(import.meta.url));
const clockAt = (start = 1_000_000) => { const c = { t: start, now: () => c.t }; return c; };

test("codes are 8 easy-to-read symbols, shown as ABCD-EFGH, typed in any case with spaces or dashes", () => {
  assert.equal(DESKTOP_CODE_ALPHABET.length, 32);
  assert.doesNotMatch(DESKTOP_CODE_ALPHABET, /[01IO]/);
  const logins = createDesktopLogins();
  const code = logins.issue({ discordId: "1", name: "Ann" });
  assert.equal(code.length, DESKTOP_CODE_LENGTH);
  assert.equal(normalizeCode(code), code);
  assert.equal(normalizeCode(formatCode(code).toLowerCase()), code);
  assert.equal(normalizeCode(` ${code.slice(0, 4)} - ${code.slice(4)} `), code);
  assert.equal(normalizeCode("ABCD-EFG"), "");
  assert.equal(normalizeCode("ABCD-EFG0"), "");
  assert.equal(normalizeCode(null), "");
  assert.equal(normalizeCode({ code }), "");
});

test("a desktop start is a login nonce that works once and expires", () => {
  const c = clockAt();
  const logins = createDesktopLogins({ now: c.now });
  const state = logins.start();
  assert.ok(isNonce(state), "the server-made state fits the usual nonce cookie");
  assert.ok(logins.takeStart(state));
  assert.ok(!logins.takeStart(state), "a start is taken once");
  assert.ok(!logins.takeStart("m6cvGsDFwnzrpxi-UF_CPA"), "a web nonce is never a desktop start");
  const old = logins.start();
  c.t += DESKTOP_START_TTL_MS;
  assert.ok(!logins.takeStart(old), "an old start is refused");
});

test("claimStart tells a live desktop start from an expired one, once each", () => {
  const c = clockAt();
  const logins = createDesktopLogins({ now: c.now });
  const live = logins.start();
  assert.equal(logins.claimStart(live), "live");
  assert.equal(logins.claimStart(live), "expired", "a claimed start is refused as used, never treated as a web nonce");
  const old = logins.start();
  c.t += DESKTOP_START_TTL_MS;
  assert.equal(logins.claimStart(old), "expired");
  assert.equal(logins.claimStart(old), "none");
  assert.equal(logins.claimStart(live), "none", "a used start is forgotten once its time is up");
  assert.equal(logins.claimStart("m6cvGsDFwnzrpxi-UF_CPA"), "none", "a web nonce is never a desktop start");
  assert.equal(logins.claimStart(undefined), "none");
});

test("a code redeems once, for the identity it was issued to, and not after it expires", () => {
  const c = clockAt();
  const logins = createDesktopLogins({ now: c.now });
  const code = logins.issue({ discordId: "42", name: "Wren" });
  assert.deepEqual(logins.redeem(formatCode(code), "a"), { identity: { discordId: "42", name: "Wren" } });
  assert.deepEqual(logins.redeem(code, "a"), { error: BAD_CODE }, "a used code is refused");
  const late = logins.issue({ discordId: "43", name: "Late" });
  c.t += DESKTOP_CODE_TTL_MS;
  assert.deepEqual(logins.redeem(late, "a"), { error: BAD_CODE }, "an expired code is refused");
  assert.equal(logins.pending.codes, 0);
});

test("one address gets a few wrong codes, then must wait; others are not held up", () => {
  const c = clockAt();
  const logins = createDesktopLogins({ now: c.now });
  for (let i = 0; i < MAX_BAD_CODES; i++) assert.equal(logins.redeem("ZZZZ-ZZZZ", "bad").error, BAD_CODE);
  const good = logins.issue({ discordId: "7", name: "Kit" });
  assert.deepEqual(logins.redeem(good, "bad"), { error: TOO_MANY_CODES, limited: true });
  assert.ok(logins.redeem(good, "elsewhere").identity, "a held-up address does not burn the code");
  c.t += BAD_CODE_WINDOW_MS;
  assert.equal(logins.redeem("ZZZZ-ZZZZ", "bad").error, BAD_CODE, "the wait ends");
});

test("the code page escapes the Discord name and shows the code", () => {
  const page = desktopCodePage("ABCDEFGH", "<b>Ann & Bo</b>");
  assert.match(page, /ABCD-EFGH/);
  assert.match(page, /&lt;b&gt;Ann &amp; Bo&lt;\/b&gt;/);
  assert.doesNotMatch(page, /<b>Ann/);
});

test("desktop sign-in touches no save and no game rule", () => {
  const code = fs.readFileSync(path.join(here, "desktoplogin.mjs"), "utf8");
  assert.doesNotMatch(code, /readFileSync|writeFileSync|SAVES|packages\/sim|applyOfflineProgress/);
});

/** A stand-in for discord.com/api: any code is good, and @me is always Wren. */
async function fakeDiscord(t) {
  const server = http.createServer((req, res) => {
    if (req.method === "POST" && req.url === "/oauth2/token") {
      res.writeHead(200, { "Content-Type": "application/json" });
      return res.end(JSON.stringify({ access_token: "fake-access" }));
    }
    if (req.method === "GET" && req.url === "/users/@me" && req.headers.authorization === "Bearer fake-access") {
      res.writeHead(200, { "Content-Type": "application/json" });
      return res.end(JSON.stringify({ id: "777", username: "wren", global_name: "Wren" }));
    }
    res.writeHead(404);
    res.end();
  });
  await new Promise((resolve) => server.listen(0, "127.0.0.1", resolve));
  t.after(() => new Promise((resolve) => server.close(resolve)));
  return `http://127.0.0.1:${server.address().port}`;
}

async function startServer(t, discordApi) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-desktoplogin-"));
  fs.writeFileSync(path.join(dir, "users.json"), JSON.stringify({
    discord_777: { id: "discord_777", name: "Old Wren", token: "w".repeat(32), kind: "discord", discordId: "777", watchCode: "abc123" },
  }));
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
    env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: path.join(dir, "no-dist"),
      DISCORD_CLIENT_ID: "test-client", DISCORD_CLIENT_SECRET: "test-secret", DISCORD_API_BASE: discordApi,
      DISCORD_REDIRECT: `http://localhost:${port}/auth/discord/callback`, PUBLIC_APP_URL: "http://game.test" },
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
  return { base: `http://127.0.0.1:${port}`, users: () => JSON.parse(fs.readFileSync(path.join(dir, "users.json"), "utf8")) };
}

const cookieOf = (res) => res.headers.get("set-cookie").split(";")[0];

test("live server: desktop Discord sign-in hands a login token only for a live one-time code", async (t) => {
  const { base, users } = await startServer(t, await fakeDiscord(t));
  const before = users();
  const redeem = (body) => fetch(base + "/auth/discord/desktop", {
    method: "POST", headers: { "Content-Type": "application/json" }, body: typeof body === "string" ? body : JSON.stringify(body),
  });

  // Wrong, missing or malformed codes change nothing.
  assert.deepEqual([(await redeem({ code: "ZZZZ-ZZZZ" })).status, users()], [400, before]);
  assert.equal((await redeem("not json")).status, 400);
  assert.equal((await redeem({})).status, 400);
  assert.equal((await fetch(base + "/auth/discord/desktop", { method: "PUT" })).status, 405);

  // Step 1: the browser is sent to Discord with a server-made state, kept in the login cookie.
  const start = await fetch(base + "/auth/discord/desktop", { redirect: "manual" });
  assert.equal(start.status, 302);
  const discord = new URL(start.headers.get("location"));
  assert.equal(discord.origin, "https://discord.com");
  assert.equal(discord.searchParams.get("client_id"), "test-client");
  assert.equal(discord.searchParams.get("redirect_uri"), new URL("/auth/discord/callback", base.replace("127.0.0.1", "localhost")).toString());
  const state = discord.searchParams.get("state");
  assert.ok(isNonce(state));
  assert.equal(cookieOf(start), `${NONCE_COOKIE}=${state}`);

  // Step 2: the shared callback shows a code page and writes nothing.
  const page = await fetch(`${base}/auth/discord/callback?state=${state}&code=discord-code`, { headers: { Cookie: cookieOf(start) } });
  assert.equal(page.status, 200);
  assert.match(page.headers.get("content-type"), /text\/html/);
  assert.match(page.headers.get("set-cookie"), /Max-Age=0/);
  const html = await page.text();
  const code = /id="code">([A-Z0-9]{4}-[A-Z0-9]{4})</.exec(html)?.[1];
  assert.ok(code, "the page shows a code");
  assert.match(html, /Wren/);
  assert.deepEqual(users(), before, "no account is written before the code is redeemed");

  // Step 3: the code gives the account a fresh login token, once. The account's previous token stops working.
  const ok = await redeem({ code: code.toLowerCase() });
  assert.equal(ok.status, 200);
  assert.equal(ok.headers.get("cache-control"), "no-store");
  const account = await ok.json();
  assert.match(account.token, /^[0-9a-f]{32}$/);
  assert.notEqual(account.token, "w".repeat(32), "signing in again issues a new token");
  assert.deepEqual({ ...account, token: "" }, { id: "discord_777", token: "", name: "Wren", kind: "discord" });
  assert.equal(users().discord_777.watchCode, "abc123", "the account keeps its watch code");
  assert.equal(users().discord_777.token, account.token);
  assert.ok(users().discord_777.tokenExpiresAt > Date.now(), "the new token has an expiry");
  const me = await (await fetch(base + "/me", { headers: { Authorization: `Bearer ${account.token}` } })).json();
  assert.equal(me.id, "discord_777");
  const old = await fetch(base + "/me", { headers: { Authorization: `Bearer ${"w".repeat(32)}` } });
  assert.equal(old.status, 401, "the previous token no longer works");
  assert.equal((await redeem({ code })).status, 400, "a code works once");

  // The same start cannot be replayed through the callback.
  const replay = await fetch(`${base}/auth/discord/callback?state=${state}&code=discord-code`);
  assert.equal(replay.status, 400);
});

test("live server: desktop sign-in finishes in a browser that does not have the login cookie", async (t) => {
  const { base, users } = await startServer(t, await fakeDiscord(t));
  const before = users();
  const start = await fetch(base + "/auth/discord/desktop", { redirect: "manual" });
  const state = new URL(start.headers.get("location")).searchParams.get("state");

  // No Cookie header: the shell opened one address and Discord came back on another, or cookies were blocked.
  const page = await fetch(`${base}/auth/discord/callback?state=${state}&code=discord-code`);
  assert.equal(page.status, 200);
  const html = await page.text();
  assert.doesNotMatch(html, /did not start it/);
  const code = /id="code">([A-Z0-9]{4}-[A-Z0-9]{4})</.exec(html)?.[1];
  assert.ok(code, "the page shows a code");
  assert.deepEqual(users(), before, "still nothing written before the code is redeemed");

  // The start is still single-use, with or without the cookie.
  const again = await fetch(`${base}/auth/discord/callback?state=${state}&code=discord-code`, { headers: { Cookie: cookieOf(start) } });
  assert.equal(again.status, 400);
  assert.equal(await again.text(), DESKTOP_START_EXPIRED, "a replay never falls through to the web login");

  const redeem = (c) => fetch(base + "/auth/discord/desktop", { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify({ code: c }) });
  assert.equal((await redeem(code)).status, 200);
  const used = await redeem(code);
  assert.equal(used.status, 400);
  assert.equal((await used.json()).error, BAD_CODE, "a used code keeps its clear message");

  // A cancelled desktop callback (no code, no cookie) gets a clear message and writes no account.
  const cancelledStart = await fetch(base + "/auth/discord/desktop", { redirect: "manual" });
  const cancelledState = new URL(cancelledStart.headers.get("location")).searchParams.get("state");
  const usersBeforeCancel = users();
  const cancelled = await fetch(`${base}/auth/discord/callback?error=access_denied&state=${cancelledState}`);
  assert.equal(cancelled.status, 400);
  assert.equal(cancelled.headers.get("cache-control"), "no-store");
  assert.match(await cancelled.text(), /cancelled or did not return a code/);
  assert.deepEqual(users(), usersBeforeCancel, "cancelled desktop callback writes no account");
});

test("expired desktop start gets its own message, not the web cookie refusal", () => {
  assert.notEqual(DESKTOP_START_EXPIRED, BAD_STATE);
  assert.match(DESKTOP_START_EXPIRED, /Sign in with Discord/);
  const src = fs.readFileSync(path.join(here, "index.mjs"), "utf8");
  assert.match(src, /started === "expired"[\s\S]*DESKTOP_START_EXPIRED/);
  assert.match(src, /!desktop && !stateMatches\(state, req\.headers\.cookie\)/, "the web branch still needs the cookie");
});

test("live server: the web client's Discord login still redirects to the game with the token", async (t) => {
  const { base, users } = await startServer(t, await fakeDiscord(t));
  const nonce = "m6cvGsDFwnzrpxi-UF_CPA";
  const start = await fetch(base + "/auth/discord?state=" + nonce, { redirect: "manual" });
  assert.equal(start.status, 302);
  assert.equal(new URL(start.headers.get("location")).searchParams.get("state"), nonce);
  const back = await fetch(`${base}/auth/discord/callback?state=${nonce}&code=discord-code`,
    { headers: { Cookie: cookieOf(start) }, redirect: "manual" });
  assert.equal(back.status, 302);
  const to = new URL(back.headers.get("location"));
  assert.equal(to.origin, "http://game.test");
  const hash = new URLSearchParams(to.hash.slice(1));
  assert.deepEqual([hash.get("cloud_name"), hash.get("cloud_nonce")], ["Wren", nonce]);
  assert.match(hash.get("cloud_token"), /^[0-9a-f]{32}$/);
  assert.notEqual(hash.get("cloud_token"), "w".repeat(32), "a web Discord sign-in also issues a new token");
  assert.equal(users().discord_777.token, hash.get("cloud_token"));
  assert.equal(users().discord_777.name, "Wren");
  assert.equal(users().discord_777.watchCode, "abc123");
  // A callback without the browser's nonce is still refused.
  assert.equal((await fetch(`${base}/auth/discord/callback?state=${nonce}&code=x`)).status, 400);
});
