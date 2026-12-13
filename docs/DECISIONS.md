# DECISIONS — architecture decision records

Last updated: 2026-12-13

Records 001–007 are the original locked design ADRs (free placement, hybrid themes, Watch before Report, intrigue later, two themes at 1.0, web stack, license deferred). They stay in git history on this file’s earlier revision if you need the long form. Summary of 001–007: see repo history before this date, or the 2026-09-05 commit.

This file now appends playtest-era ADRs. Never delete; supersede.

---

## ADR-008 — Playtest backend on Oracle Always Free

**Date:** 2026-09-06 · **Status:** Accepted · **Decided by:** owner

**Context.** ADR-006 forbade a backend so 1.0 could ship serverless. Friends needed shared saves before Discord-scale infra existed. Owner already had an Oracle A1.Flex VM.

**Options.** GitHub Pages only; Render/Fly free tier; Oracle VM.

**Decision.** One Node process on the existing Oracle VM, port 8787, stores JSON under `server/data/`.

**Consequences.** Security lists + iptables, HTTP not HTTPS, public IP can change if not reserved.

**Mitigation.** Server never ticks the sim. Saves are blobs. Determinism stays on the client. This does not license a general multiplayer backend.

---

## ADR-009 — Discord OAuth plus guest tokens

**Date:** 2026-09-06 · **Status:** Accepted · **Decided by:** owner

**Context.** Testers need persistent identity. Display names collide and must not be keys.

**Decision.** Saves keyed by `guest_*` or `discord_*` ids and a random bearer token. Discord scope `identify` only. Guests get a copy-paste recovery code (the token).

**Consequences.** Losing the token loses guest access. HTTP OAuth shows a Discord warning.

**Mitigation.** Same-browser localStorage keeps the token. Discord is the durable identity. No passwords stored.

---

## ADR-010 — Spectator is a save snapshot

**Date:** 2026-09-06 · **Status:** Accepted · **Decided by:** owner

**Context.** Friends should watch a kingdom. True lockstep needs shared input logs and a host clock.

**Decision.** `POST /watch` issues a short code. Push save mirrors the blob. Spectators poll every 4s and render read-only.

**Consequences.** Delay, no live ticks, no co-op commands.

**Mitigation.** Good enough for playtest. A later ADR may add lockstep; it must not change `resolveBattle` RNG order.

---

## ADR-011 — A shared hold may run the sim on the server

**Date:** 2026-10-04 · **Status:** Accepted · **Decided by:** owner

**Context.** docs/REALTIME.md Phase 3: two browsers on one hold must see the same tick and each other's actions. Actions are intents, applied on a tick boundary. ADR-008 said the server never ticks the sim, and `AGENTS.md` said "no sim on the server". Applying intents on the server needs the sim there.

**Options.** (a) Keep the rule and let browsers trade states (cheatable, two sources of truth). (b) Copy the rules into `server/` (two rule sets drift). (c) Let the server call `packages/sim` for a shared hold only.

**Decision.** (c). A shared hold may run `packages/sim` on the server. Solo play does not. The server loads the sim as-is (Vite `runnerImport` of `packages/sim/src/index.ts`) and calls it; no rule is copied into `server/`. The hold is in memory, keyed by realm id, timed by the Phase 1 clock. It takes intents, never a full client state, and never reads or writes the solo save.

**Consequences.** Supersedes ADR-008's "server never ticks the sim" for shared holds only. The server now depends on `vite` being installed when a hold is touched. A restart forgets every hold. Determinism is same-build only (INVARIANTS §5), so the server copy is the authority for a shared hold.

**Mitigation.** No realm is shared: the server's shared set is empty and the app's `sharedRealmId` returns null, so the sim is never loaded on the live server and the live game is unchanged. Marking a realm shared is a separate owner decision. INVARIANTS §17.

---

## ADR-012 — Server intent endpoint for shell write actions

**Date:** 2026-12-10 · **Status:** Accepted — partially implemented (build farm live; train and trade stubbed) · **Decided by:** owner (written instruction 2026-12-12; recorded here 2026-12-13)

**Implementation status (2026-12-13).** This records what is on `main`; the proposal text below is kept as written.

- **Build (farm) is live.** `POST /intent` with a live Bearer token and exactly `{ "action": "build", "args": { "typeId": "farm", "x", "y" }, "baseSavedAt" }` loads the account's solo save. No save, or `baseSavedAt` not equal to the save's `savedAt` → `409` `{ ok: false, error: "stale" }`. `packages/sim`'s own `tryBuild` runs at the saved tick, with no offline catch-up; a sim refusal → `400` `{ ok: false, error: "bad request" }`. The result goes through `gateSave` (the same check as `PUT /save`) and is written by the shared `storeSave` helper that `PUT /save` also uses → `200` `{ ok: true, savedAt, hold }`. A sim load failure → `503` `{ ok: false, error: "intent unavailable" }`. Every refusal or error writes nothing.
- **Train and trade are stubbed.** A well-formed train body (`{ "action": "train", "args": { "typeId": "militia" }, "baseSavedAt" }`) or trade body → `501` `{ ok: false, error: "intent not implemented" }`: no save read, no sim, no write. Malformed bodies → `400`.
- **Trade shape is provisional.** `{ "action": "trade", "args": { "give", "get", "amount" }, "baseSavedAt" }`, with `give` and `get` two different stores (food, wood, stone, gold) and `amount` a whole number ≥ 1, is a shape check only. The sim trades fixed named market offers by id (`tryTrade(state, offerId)`), so a later design pass must map this shape to a named offer or replace it before trade is real. The offer table is not copied into `server/`.
- **The shell does not call the route yet.** **Build farm** stays disabled in the shell until a tile picker exists; the shell's self-check proves no `POST /intent` is sent.
- **Invariant 17** is amended for this one route (INVARIANTS §17, 2026-12-13).
- **Differs from the proposal.** No offline settle before the build (it lands at the saved tick; the web game settles on its next load as before). A sim refusal is `400`, not `422`. A missing save is `409`. These remain open for review before more actions are added.

**Context.** The Godot shell (`godot/shell/`) reads a solo hold through `GET /hold/summary` but cannot change it. Its **Build farm** button is shown and always disabled. Three rules block every write path open today:

- **No sim on the server for solo play** (INVARIANTS §17). The server stores a solo save as a blob. It cannot work out what "build a farm" does to that save.
- **The shell cannot edit a save.** The only hold write is `PUT /save`, which takes a whole save. `server/savegate.mjs` refuses resource or building changes that lack a matching `inputLog` entry and elapsed ticks. Even if the gate let it through, a shell-built save would be the shell guessing at costs, placement and timing.
- **No rule copying** (INVARIANTS §6, ADR-011). Costs, placement and build times live only in `packages/sim`. A C# copy in the shell would drift from the web game.

**Options.** (a) Shell edits and uploads a whole save (copies rules, fights the save gate, cheatable). (b) Shell embeds a JS runtime and runs `packages/sim` locally (heavy, and still two clients that both write a solo save). (c) A server route accepts one named intent, runs `packages/sim` for that one action, and saves the result.

**Proposal.** (c). Add a future route, for example `POST /intent`, with the login token (Bearer):

- **Request (locked 2026-12-11).** `{ "action": "build", "args": { "typeId": "farm", "x": <number>, "y": <number> }, "baseSavedAt": <number> }`. The first allow-listed action is `action: "build"` with `args: { typeId: "farm", x, y }`. The shell never invents coordinates: `x` and `y` are the tile the player picks in a future tile-picker UI. Until that UI exists, **Build farm** stays disabled. `baseSavedAt` is always the `savedAt` from the last successful `GET /hold/summary`, for optimistic concurrency. Later actions (`train`, …) are added to the allow-list one at a time.
- **Server.** Load the account's solo save. Answer `409` if `baseSavedAt` is stale. Load `packages/sim` the way ADR-011 does (`runnerImport` of `packages/sim/src/index.ts`) and settle elapsed ticks with the same rules the browser uses. Turn the intent into a normal input-log entry, apply it with the sim's own input handler on a tick boundary, then write the new save through the existing save gate checks. The server holds no state between requests.
- **Reply (locked 2026-12-11).** Includes `Cache-Control: no-store` and an HTTP `Date` header (matching `GET /hold/summary` and the shell's dated-reply rule). Success is `{ "ok": true, "savedAt": <number>, "hold": { …full summary… } }`: `ok` and `savedAt` sit at the top level, and `hold` is always the full `GET /hold/summary` shape, so the shell replaces its card with no second read. Refusal is `{ "ok": false, "error": "<plain message>" }` with no `hold`. Every refusal or error writes nothing. Status codes per case are still open (see review notes); today's candidates are `400` unknown action or bad args, `401` missing or expired Bearer token, `409` stale base, `422` the sim refused it (e.g. not enough wood).
- **Shell.** Sends an intent, shows the returned summary, and never predicts the outcome. Buttons such as **Build farm** stay disabled until the route exists and answers.

**What must stay true.**

- **Determinism** (INVARIANTS §1–§3, §5). The intent enters as a recorded input entry and runs through `packages/sim` on a tick boundary. The stored save is the authoritative outcome; nothing is recomputed from a seed on load.
- **The existing save gate.** A save written by `/intent` passes the same `savegate.mjs` checks as `PUT /save`: version, append-only input log, time no faster than real time, and the newer-hold conflict rule. The gate is not loosened for the shell.
- **No rule copying.** No cost, placement or timing rule goes into `server/` or `godot/shell/`. The server only calls `packages/sim`; the shell only sends names and arguments.
- **One writer at a time.** The web game and the shell must not both win. Stale `baseSavedAt` answers `409`, and the web game's next `PUT /save` meets the existing newer-hold conflict.
- **Owner approval first.** This amends INVARIANTS §17 for one route on solo saves. No code is written until the owner approves this ADR and the §17 amendment (INVARIANTS amendment procedure).

**Consequences (if accepted).** The server loads the sim for solo players too, so a sim error or slow settle can now hit a write request. Offline catch-up for a long-idle save would run on the server inside the request. Server tests must prove the result matches a browser settle of the same save and input on the same build.

**Not decided here.** Rate limits, the allow-list beyond the first `build` action, batching several intents, and whether the browser game later moves to the same route.

**Review notes (2026-12-10, amended 2026-12-11).** *Historical: written while the ADR was Proposed. See Implementation status above for what is on `main`.* Status at the time: *Proposed — not implemented*. Two shapes are now locked (below); nothing else here is approved and no endpoint exists.

*Locked 2026-12-11 (shape only, no code):*

- **Request shape.** First allow-listed action: `action: "build"`, `args: { typeId: "farm", x: number, y: number }`. The shell does not invent coordinates; it sends the tile the player chose in a future UI. Until that UI exists, **Build farm** stays disabled. `baseSavedAt` is always the `savedAt` from the last successful `GET /hold/summary`.
- **Response shape.** Success is `{ ok: true, savedAt: number, hold: { …full summary… } }`. Refusal is `{ ok: false, error: "plain message" }` with no `hold`. Every refusal or error writes nothing.

*Must be decided before any code is written:*

- **Owner approval.** The owner accepts this ADR and the INVARIANTS §17 amendment, in writing, through the amendment procedure. Until then the shell only reads and **Build farm** stays disabled.
- **Request edge case.** What to send when the account has no save yet (there is no `savedAt` to use as `baseSavedAt`). The rest of the request shape is locked above.
- **Error cases.** One status per case, with the shell's wording: unknown action or bad args (`400`), missing or expired token (`401`), no saved hold yet (not yet assigned), stale `baseSavedAt` (`409`), sim refusal such as not enough wood (`422`), a save-gate refusal of the result (not yet assigned), a sim error or settle timeout (`5xx`), and rate limiting if added (`429`). Each must say whether anything was written. The answer must be *nothing* for every refusal or error.

*Stays true no matter what is decided:*

- **Invariant 17.** Solo play keeps the sim in the browser. The amendment covers only this one route on solo saves; no other route gains sim access, and the server keeps no hold state between requests.
- **Determinism** (§1–§3, §5). An intent is a recorded input on a tick boundary, run by `packages/sim` from the same build. The stored save is the outcome.
- **No rule copying.** Costs, placement and timings live only in `packages/sim`. The shell sends names and arguments, shows what the server returns, and never predicts the result. `server/` only calls the sim.
- **The existing save gate.** `/intent` writes through the same `savegate.mjs` checks as `PUT /save`. The gate is not loosened or bypassed for the shell.

---

## ADR-001 through ADR-007 (locked design, 2026-09-05)

- **001** Free tile placement; no citizen agents.
- **002** Themes = cosmetic + one costed perk.
- **003** Watch-mode visualization is a view over a headless resolver.
- **004** Full intrigue is 1.0-scope but characters exist early.
- **005** 1.0 ships two themes.
- **006** TS monorepo, Vite, React, Pixi, Vitest. Originally no backend (superseded for *playtest only* by 008).
- **007** No LICENSE; repo private until the owner says otherwise.
