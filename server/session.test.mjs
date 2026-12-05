import { test } from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import net from "node:net";
import path from "node:path";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { fileURLToPath } from "node:url";
import {
  DEFAULT_TOKEN_TTL_MS, TOKEN_EXPIRED, TOKEN_RENEW_STEP_MS, findToken, issueToken, migrateTokens, refusal, revokeToken,
  tokenTtlFrom, touchToken,
} from "./session.mjs";
import { clientAddressOf, isLoopback, listenOptions, secureCookies, tlsFiles } from "./transport.mjs";
import { nonceCookie, clearNonceCookie } from "./nonce.mjs";

const here = path.dirname(fileURLToPath(import.meta.url));

test("a token is live until it expires, then expired; an unknown token is unknown", () => {
  const users = { a: { id: "a" } };
  const token = issueToken(users.a, 1000, 500);
  assert.match(token, /^[0-9a-f]{32}$/);
  assert.equal(users.a.tokenExpiresAt, 1500);
  assert.deepEqual(findToken(users, token, 1499), { user: users.a, state: "live" });
  assert.deepEqual(findToken(users, token, 1500), { user: users.a, state: "expired" });
  assert.deepEqual(findToken(users, "f".repeat(32), 1000), { user: null, state: "unknown" });
  assert.deepEqual(findToken(users, "", 1000), { user: null, state: "unknown" });
  assert.deepEqual(findToken(users, undefined, 1000), { user: null, state: "unknown" });
});

test("issuing a new token ends the old one; revoking ends it without touching the account", () => {
  const users = { a: { id: "a", name: "Wren", watchCode: "abc123" } };
  const first = issueToken(users.a, 0, 1000);
  const second = issueToken(users.a, 10, 1000);
  assert.notEqual(first, second);
  assert.equal(findToken(users, first, 20).state, "unknown");
  assert.equal(findToken(users, second, 20).state, "live");
  assert.equal(revokeToken(users.a), true);
  assert.equal(findToken(users, second, 20).state, "unknown");
  assert.deepEqual(users.a, { id: "a", name: "Wren", watchCode: "abc123" });
  assert.equal(revokeToken(users.a), false, "revoking twice is harmless");
});

test("use slides the expiry, at most once per renew step", () => {
  const rec = { id: "a" };
  issueToken(rec, 0, DEFAULT_TOKEN_TTL_MS);
  assert.equal(touchToken(rec, TOKEN_RENEW_STEP_MS - 1, DEFAULT_TOKEN_TTL_MS), false, "not yet a day later");
  assert.equal(rec.tokenExpiresAt, DEFAULT_TOKEN_TTL_MS);
  assert.equal(touchToken(rec, TOKEN_RENEW_STEP_MS, DEFAULT_TOKEN_TTL_MS), true);
  assert.equal(rec.tokenExpiresAt, TOKEN_RENEW_STEP_MS + DEFAULT_TOKEN_TTL_MS);
  assert.equal(touchToken({ id: "b" }, 0, 1), false, "no token, nothing to slide");
});

test("tokens from before expiry get a full lifetime once; the lifetime comes from TOKEN_TTL_MS", () => {
  const users = { a: { id: "a", token: "x".repeat(32) }, b: { id: "b" }, c: { id: "c", token: "y".repeat(32), tokenExpiresAt: 5 } };
  assert.equal(migrateTokens(users, 100, 50), 1);
  assert.equal(users.a.tokenExpiresAt, 150);
  assert.equal(users.b.tokenExpiresAt, undefined);
  assert.equal(users.c.tokenExpiresAt, 5, "an existing expiry is kept");
  assert.equal(migrateTokens(users, 200, 50), 0);
  assert.equal(tokenTtlFrom({}), DEFAULT_TOKEN_TTL_MS);
  assert.equal(DEFAULT_TOKEN_TTL_MS, 30 * 24 * 60 * 60 * 1000);
  assert.equal(tokenTtlFrom({ TOKEN_TTL_MS: "60000" }), 60000);
  for (const bad of ["0", "-5", "abc", "1.5"]) assert.equal(tokenTtlFrom({ TOKEN_TTL_MS: bad }), DEFAULT_TOKEN_TTL_MS);
});

test("a 401 body names an expired token, and stays 'unauthorized' otherwise", () => {
  assert.deepEqual(refusal("expired"), { error: TOKEN_EXPIRED, reason: "expired" });
  assert.deepEqual(refusal("unknown"), { error: "unauthorized", reason: "unknown" });
});

test("transport settings: listen address, proxy trust, TLS files and Secure cookies", () => {
  assert.deepEqual(listenOptions({}), { host: "0.0.0.0", trustProxy: true });
  assert.deepEqual(listenOptions({ HOST: " 127.0.0.1 ", TRUST_PROXY: "0" }), { host: "127.0.0.1", trustProxy: false });
  assert.equal(tlsFiles({ TLS_CERT_FILE: "c.pem" }), null, "both files are needed");
  assert.deepEqual(tlsFiles({ TLS_CERT_FILE: "c.pem", TLS_KEY_FILE: "k.pem" }), { cert: "c.pem", key: "k.pem" });
  assert.equal(secureCookies({}), false);
  assert.equal(secureCookies({ PUBLIC_APP_URL: "https://play.example.org" }), true);
  assert.equal(secureCookies({ TLS_CERT_FILE: "c.pem", TLS_KEY_FILE: "k.pem" }), true);
  assert.equal(secureCookies({ PUBLIC_APP_URL: "https://x", SECURE_COOKIES: "0" }), false);
  assert.match(nonceCookie("n".repeat(22), true), /; Secure$/);
  assert.doesNotMatch(nonceCookie("n".repeat(22)), /Secure/);
  assert.match(clearNonceCookie(true), /Max-Age=0; Secure$/);

  const viaProxy = { headers: { "x-forwarded-for": "203.0.113.9, 198.51.100.7" }, socket: { remoteAddress: "127.0.0.1" } };
  assert.equal(clientAddressOf(viaProxy, false), "127.0.0.1", "TRUST_PROXY=0 ignores the header");
  assert.equal(clientAddressOf(viaProxy, true), "198.51.100.7", "from the local proxy, its own entry (the last one) wins");
  const direct = { headers: { "x-forwarded-for": "198.51.100.7" }, socket: { remoteAddress: "203.0.113.50" } };
  assert.equal(clientAddressOf(direct, true), "203.0.113.50", "a player reaching port 8787 directly cannot fake the header");
  assert.equal(clientAddressOf({ headers: {}, socket: { remoteAddress: "::1" } }, true), "::1");
  assert.ok(isLoopback("::ffff:127.0.0.1") && isLoopback("127.0.0.1") && isLoopback("::1") && !isLoopback("10.0.0.1"));
});

test("session code touches no save and no game rule", () => {
  for (const file of ["session.mjs", "transport.mjs"]) {
    const code = fs.readFileSync(path.join(here, file), "utf8");
    assert.doesNotMatch(code, /readFileSync|writeFileSync|SAVES|packages\/sim|applyOfflineProgress/, file);
  }
});

async function startServer(t, { users = {}, env = {} } = {}) {
  const dir = fs.mkdtempSync(path.join(os.tmpdir(), "sc-session-"));
  fs.writeFileSync(path.join(dir, "users.json"), JSON.stringify(users));
  const probe = net.createServer();
  await new Promise((resolve) => probe.listen(0, "127.0.0.1", resolve));
  const port = probe.address().port;
  await new Promise((resolve) => probe.close(resolve));
  const child = spawn(process.execPath, [fileURLToPath(new URL("./index.mjs", import.meta.url))], {
    env: { ...process.env, PORT: String(port), DATA_DIR: dir, APP_DIST: path.join(dir, "no-dist"), DISCORD_CLIENT_ID: "",
      HOST: "127.0.0.1", ...env },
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
  const base = `http://127.0.0.1:${port}`;
  const call = (method, route, token) => fetch(base + route, { method, headers: token ? { Authorization: `Bearer ${token}` } : {} });
  return { base, call, users: () => JSON.parse(fs.readFileSync(path.join(dir, "users.json"), "utf8")) };
}

test("live server: logout ends the token; signing in again with it is refused", async (t) => {
  const { call, users } = await startServer(t);
  const guest = await (await call("POST", "/guest?name=Wren")).json();
  assert.ok(users()[guest.id].tokenExpiresAt > Date.now(), "a guest token has an expiry");
  assert.equal((await call("GET", "/me", guest.token)).status, 200);

  assert.equal((await call("GET", "/auth/logout", guest.token)).status, 405);
  const out = await call("POST", "/auth/logout", guest.token);
  assert.equal(out.status, 200);
  assert.deepEqual(await out.json(), { ok: true });
  assert.equal(users()[guest.id].token, undefined, "the token is gone from users.json");
  assert.equal(users()[guest.id].name, "Wren", "the account stays");

  for (const route of ["/me", "/hold/summary", "/hold/presence", "/guild"]) {
    const res = await call("GET", route, guest.token);
    assert.equal(res.status, 401, route);
    assert.deepEqual(await res.json(), { error: "unauthorized", reason: "unknown" }, route);
  }
  const wire = await call("POST", "/api/research/fetch", guest.token);
  assert.equal(wire.status, 401);
  assert.equal((await wire.json()).reason, "unknown");
  assert.equal((await call("POST", "/auth/renew", guest.token)).status, 401, "a signed-out token cannot be renewed");
  assert.equal((await call("POST", "/auth/logout", guest.token)).status, 401, "a second logout says the token is unknown");
  assert.equal((await call("POST", "/auth/logout")).status, 401);
});

test("live server: a pasted token is swapped for a fresh one, and the pasted one stops working", async (t) => {
  const { call, users } = await startServer(t);
  const guest = await (await call("POST", "/guest?name=Kit")).json();
  assert.equal((await call("GET", "/auth/renew", guest.token)).status, 405);
  const res = await call("POST", "/auth/renew", guest.token);
  assert.equal(res.status, 200);
  assert.equal(res.headers.get("cache-control"), "no-store");
  const body = await res.json();
  assert.equal(body.id, guest.id);
  assert.equal(body.name, "Kit");
  assert.equal(body.kind, "guest");
  assert.match(body.token, /^[0-9a-f]{32}$/);
  assert.notEqual(body.token, guest.token);
  assert.equal(users()[guest.id].token, body.token);
  assert.equal((await call("GET", "/me", guest.token)).status, 401, "the pasted token no longer works");
  const me = await (await call("GET", "/me", body.token)).json();
  assert.equal(me.id, guest.id);
  assert.equal((await call("POST", "/auth/renew", "f".repeat(32))).status, 401);
});

test("live server: a token stops working after TOKEN_TTL_MS without use and says it expired", async (t) => {
  const { call, users } = await startServer(t, { env: { TOKEN_TTL_MS: "1500" } });
  const guest = await (await call("POST", "/guest?name=Ash")).json();
  assert.equal((await call("GET", "/me", guest.token)).status, 200);
  await new Promise((resolve) => setTimeout(resolve, 1700));
  for (const route of ["/me", "/hold/summary", "/save"]) {
    const res = await call("GET", route, guest.token);
    assert.equal(res.status, 401, route);
    assert.equal(res.headers.get("www-authenticate"), "Bearer");
    assert.deepEqual(await res.json(), { error: TOKEN_EXPIRED, reason: "expired" }, route);
  }
  const wire = await call("POST", "/api/research/fetch", guest.token);
  assert.equal(wire.status, 401);
  assert.equal((await wire.json()).reason, "expired", "the guild / research routes name an expired token too");
  assert.equal((await call("POST", "/auth/renew", guest.token)).status, 401, "an expired token cannot be renewed");
  assert.equal((await call("POST", "/auth/logout", guest.token)).status, 200, "an expired token can still be signed out");
  assert.equal(users()[guest.id].token, undefined);
});

test("live server: tokens issued before expiry existed keep working and get one at start", async (t) => {
  const legacy = "a".repeat(32);
  const { call, users } = await startServer(t, { users: { guest_old: { id: "guest_old", name: "Old", token: legacy, kind: "guest" } } });
  const expires = users().guest_old.tokenExpiresAt;
  assert.ok(expires > Date.now() + DEFAULT_TOKEN_TTL_MS - 60_000, "a full 30 days from this start");
  const me = await call("GET", "/me", legacy);
  assert.equal(me.status, 200);
  assert.equal((await me.json()).id, "guest_old");
  assert.equal(users().guest_old.tokenExpiresAt, expires, "a use within a day does not rewrite users.json");
});
