import { describe, expect, it } from "vitest";
import { formatRemaining, mergeNotices, post, remainingMs, type Transport, type DefenderNotice } from "./guildApi";
import { applyReply } from "../guild/useServerHold";

function transport(reply: () => Promise<Response> | Response, token = "", seen: { url?: string; init?: RequestInit }[] = []): Transport {
  return {
    baseUrl: () => "http://srv",
    token: () => token,
    localId: () => "web-abc",
    fetch: (async (url: string, init?: RequestInit) => {
      seen.push({ url, init });
      return reply();
    }) as unknown as typeof fetch,
  };
}
const json = (status: number, body: unknown) => new Response(JSON.stringify(body), { status, headers: { "Content-Type": "application/json" } });

describe("guild API client", () => {
  it("sends the bearer token and wire 1, and omits accountId when signed in", async () => {
    const seen: { url?: string; init?: RequestInit }[] = [];
    const r = await post("/api/research/fetch", {}, transport(() => json(200, { wire: 1, status: "Ok", message: "", persisted: true, serverUnixMs: 5 }), "tok", seen));
    expect(r.ok).toBe(true);
    expect(seen[0].url).toBe("http://srv/api/research/fetch");
    expect((seen[0].init?.headers as Record<string, string>).Authorization).toBe("Bearer tok");
    const body = JSON.parse(String(seen[0].init?.body));
    expect(body.wire).toBe(1);
    expect(body.accountId).toBeUndefined();
    expect(body.localId).toBe("web-abc");
  });

  it("uses the local id without a token", async () => {
    const seen: { url?: string; init?: RequestInit }[] = [];
    await post("/api/guild/fetch", {}, transport(() => json(200, { wire: 1, status: "NoGuild", message: "", persisted: true, finished: [] }), "", seen));
    expect((seen[0].init?.headers as Record<string, string>).Authorization).toBeUndefined();
    expect(JSON.parse(String(seen[0].init?.body)).accountId).toBe("web-abc");
  });

  it("classifies refusals, 401, 5xx and network failures", async () => {
    const refused = await post("/api/guild/donate", {}, transport(() => json(200, { wire: 1, status: "Refused", message: "Not enough Wood", persisted: true, finished: [] })));
    expect(refused).toMatchObject({ ok: false, status: "Refused", message: "Not enough Wood" });
    const signin = await post("/api/guild/fetch", {}, transport(() => json(401, { wire: 1, status: "Refused", message: "Game sign-in was refused.", persisted: true, finished: [] }), "bad"));
    expect(signin.status).toBe("SignIn");
    const down = await post("/api/guild/fetch", {}, transport(() => json(500, { wire: 1, status: "Unavailable", message: "x", persisted: false, finished: [] })));
    expect(down.status).toBe("Unavailable");
    const net = await post("/api/guild/fetch", {}, transport(() => Promise.reject(new Error("offline"))));
    expect(net.status).toBe("Unavailable");
    const html = await post("/api/guild/fetch", {}, transport(() => new Response("<html>", { status: 502 })));
    expect(html.status).toBe("Unavailable");
  });

  it("counts wall-clock time from the server reading", () => {
    expect(remainingMs(10_000, 4_000, 100, 1_100)).toBe(5_000);
    expect(remainingMs(10_000, 4_000, 100, 99_999)).toBe(0);
    expect(formatRemaining(0)).toBe("ready");
    expect(formatRemaining(65_000)).toBe("1m 05s");
    expect(formatRemaining(3_660_000)).toBe("1h 01m");
  });

  it("does not repeat a notice the server resends", () => {
    const n: DefenderNotice = { id: "n1", raidId: "raid-1", atUnixMs: 1, raider: "A", target: "Hold", outcome: "Repelled", lootTaken: false, loot: {}, damaged: null };
    const once = mergeNotices([], [n]);
    expect(mergeNotices(once, [{ ...n }])).toBe(once);
  });
});

describe("applyReply keeps the last confirmed view", () => {
  const base = applyReply(
    { loaded: false, noGuild: false, guild: null, guildAtLocalMs: 0, research: null, stores: null, raids: [], notices: [], banner: null, busy: false },
    { ok: true, status: "Ok", message: "", body: { wire: 1, status: "Ok", message: "", persisted: true, serverUnixMs: 50, research: { completed: ["herb_lore"], active: null }, stores: { Food: 1, Wood: 2, Stone: 3, Gold: 4 } } as never },
    1000,
  );

  it("takes research and stores from an Ok reply", () => {
    expect(base.research?.progress.completed).toEqual(["herb_lore"]);
    expect(base.stores?.Gold).toBe(4);
  });

  it("ignores Unavailable and SignIn replies", () => {
    const bare = { wire: 1, status: "Unavailable", message: "x", persisted: false, serverUnixMs: 0 };
    expect(applyReply(base, { ok: false, status: "Unavailable", message: "x", body: bare as never }, 2000)).toBe(base);
    expect(applyReply(base, { ok: false, status: "SignIn", message: "x" }, 2000)).toBe(base);
  });
});
