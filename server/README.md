# Second Crown cloud (playtest)

Hosts the web playtest and stores player saves. Solo simulation runs in the browser. The same server process serves the Godot prototype's guild and raid API.

## Run locally

```powershell
# From the repository root
node server/index.mjs
```

The startup log prints the local Godot base URL, normally `http://localhost:8787`.
Open `http://localhost:8787/api` to list the guild and raid routes. Use the base URL without `/api` in Godot.

For a separate local test with fresh saves, start the server from a new PowerShell window.

```powershell
$env:PORT = "8791"
$env:DATA_DIR = Join-Path $env:TEMP ("second-crown-guild-" + [Guid]::NewGuid())
node server/index.mjs
```

In another PowerShell window, fetch the guild status.

```powershell
Invoke-RestMethod -Method Post -Uri "http://localhost:8791/api/guild/fetch" -ContentType "application/json" -Body '{"wire":1,"actor":"local-test"}'
```

An empty test server returns HTTP 200 with `status: NoGuild`. Press Ctrl+C in the server window to stop it.

## Environment

| Name | Purpose |
|---|---|
| PORT | Listen port, defaults to `8787` |
| CORS_ORIGIN | your Pages URL, or * for playtest |
| DISCORD_CLIENT_ID | from Discord Developer Portal |
| DISCORD_CLIENT_SECRET | from Discord Developer Portal |
| DISCORD_REDIRECT | `{server}/auth/discord/callback` |
| PUBLIC_APP_URL | Web app URL used for Discord and watch links |
| DATA_DIR | JSON data directory, defaults to `server/data` |

## Guild and raid API (Godot prototype)

Send `POST` with `Content-Type: application/json`. Guild endpoints return `GuildWire` and raid endpoints return
`RaidWire`. Both carry `wire`, `status`, and `message`. Send at most 32 KiB.

| Path | Body |
|---|---|
| `/api/guild/fetch` | `{ "wire": 1, "actor": "p-1" }` |
| `/api/guild/found` | `{ "wire": 1, "actor": "p-1", "name": "Aster", "guild": "The Second Crown" }` |
| `/api/guild/donate` | `{ "wire": 1, "actor": "p-1", "store": "Wood", "amount": 25 }` |
| `/api/guild/build` | `{ "wire": 1, "actor": "p-1", "hall": "war_hall" }` |
| `/api/guild/tier` | `{ "wire": 1, "actor": "p-1" }` |
| `/api/guild/presence` | `{ "wire": 1, "actor": "p-1", "accountId": "p-1", "name": "Aster", "action": "in the guild hold" }` |
| `/api/guild/stores` | `{ "wire": 1, "actor": "p-1", "stores": { "Food": 120, "Wood": 75, "Stone": 0, "Gold": 10 } }` |
| `/api/raids/fetch` | `{ "wire": 1, "actor": "p-1" }` |
| `/api/raids/declare` | `{ "wire": 1, "actor": "p-1", "attacker": { fighter }, "target": { target } }` |
| `/api/raids/claim` | `{ "wire": 1, "actor": "p-1", "raid": "raid-3" }` |
| `/api/research/fetch` | `{ "wire": 1, "actor": "p-1" }` |
| `/api/research/start` | `{ "wire": 1, "actor": "p-1", "tech": "field_drills" }` |
| `/api/research/claim` | `{ "wire": 1, "actor": "p-1", "tech": "field_drills" }` |

| HTTP | Meaning |
|---|---|
| 200 | Read `status`: `Ok`, `NoGuild`, `Refused` with the rule explanation, or `Unavailable` with the service explanation |
| 400 | Invalid JSON, unsupported wire version, or invalid fields |
| 401 | The supplied bearer credential was refused |
| 404 | The requested guild or raid route is absent |
| 405 | Wrong method. The `Allow` header gives the method to use |
| 413 | The request exceeded 32 KiB |
| 500 | Unexpected server failure |

The HTTP 4xx cases carry a wire `Refused` body and the 500 case carries `Unavailable`. An HTTP error cannot confirm a mutation.

- **Time** comes from the Node process. Client timestamps cannot set build, presence, or raid deadlines. Confirmed timestamps are Unix milliseconds.
- **How donations are deducted.** The server keeps a copy of each player's home stores in `DATA_DIR/guild/stores.json`, one row per player id. It uses the same write as `guild.json`: a temp file, then a rename.
  1. The client sends its four totals to `/api/guild/stores`, and they become that player's copy (within the growth cap). Godot and the web client both do this every 5 seconds and just before a donation, whenever the numbers changed. If both are signed in to the same account, the latest report wins. The reply is the same as `fetch`, plus `"stores"`. Each store must be a whole number from 0 to 2147483647, and all four must be present; anything else is a 400.
  2. `/api/guild/donate` checks the guild rules first (member, store, 1–10,000), then checks the copy. A short store returns `Refused` with `shortStore` and `stores` so the client can show the required amount and the server's count. A player who has yet to report receives a separate refusal.
  3. The server writes the deducted balance and a pending marker to `stores.json`, then writes the treasury and matching commit ID to `guild.json`. After both writes succeed, it returns `Ok` and the updated `stores`. A failed write returns `Unavailable`. On restart, the pending marker lets the server keep a committed deduction or restore the original balance if the treasury write never completed.
  4. Godot takes the 25 off its own strip only after that `Ok`.

  Income still comes from the client's reports because the solo economy runs in Godot, so the server limits them
  with the **growth cap** below. The recovery marker pairs the two file writes across a process restart. Each incoming request is evaluated on its own, so a retry after a lost reply can make a second donation. A damaged `stores.json` is preserved and donations return `Unavailable`.
- **Growth cap (store reports).** A modified client cannot invent resources: `/api/guild/stores` (also the report
  Godot sends just before a donation) compares the reported totals with the saved copy and the server time since that
  copy was last written by a report. Constants live in `playerstores.mjs`:

  | Rule | Value |
  |---|---|
  | `STORE_GROWTH_PER_SECOND` | each store may rise by at most **60 per second** of server wall-clock time since the last report that changed the copy |
  | `STORE_GROWTH_WINDOW_MS` | at most **12 hours** count (max rise 2,592,000 per store) |
  | `FIRST_REPORT_MAX` | a player's first report may hold at most **20,000** per store |

  - A drop is always taken (the player spent). A rise inside the cap is taken as is.
  - A rise above the cap is **clamped** to the allowed maximum. The report still succeeds, and `stores` carries
    the accepted totals. A clamped reply includes fields such as
    `"clamped": ["Gold"]` and `"storesNote": "Server cap: Gold 1,260. Stores grow at most 60 per second since your last report."`
  - Reports with unchanged numbers keep the saved `reportedAtUnixMs`. A changed report records the later of its old
    timestamp and the current server time. A clock rollback therefore gives zero new allowance, including after a
    spending report. Rows saved without a time count the full 12-hour window once.
  - A confirmed raid claim credits the existing store copy outside the report allowance. A donation checks the accepted
    balance and deducts before confirmation.
  - The token decides whose copy is checked (see **Identity**). Staff testing buttons that add stores in Godot are
    clamped like anything else.
  - Godot applies the accepted balances and keeps local changes made while the report was in flight. The
    **Growth limit** toast and Stores note summarize the adjustment. Hover the note for the server's accepted counts.
- **Confirmation** follows the write to `DATA_DIR/guild/guild.json` or `raids.json` for persistent player actions (`presence.json` and `notices.json` are kept alongside; see below). Failed writes roll those actions back. Raid loot is credited only after the ledger write succeeds. A timer-driven update can report `persisted: false` while its write is pending. A damaged file is preserved and the affected service reports `Unavailable`.
- **Identity.** Each server has one guild. The server works out who you are like this:
  1. **A valid game token wins.** `Authorization: Bearer <token>` (the token from `POST /guest` or Discord sign-in, the
     same one the web game keeps) makes the request play as that account id (`guest_…` or `discord_…`). The body's
     `accountId` and `actor` are ignored.
  2. **A bad token is refused.** Any `Authorization` header the server cannot match to an account gets **401** with a
     wire `Refused` body and `WWW-Authenticate: Bearer`. Examples include a token from a different database, an empty
     `Bearer `, and a non-Bearer scheme. Rejection happens before the request reaches guild or raid rules.
  3. **Without a token**, the server uses the body's `accountId` when present and `actor` for older clients.
     Reading a signed-in account's notices still requires its token.
- **Godot sign-in** uses two existing routes. `POST /guest?name=Aster` returns `{ id, token, name }`, and the route is
  rate-limited per address. `GET /me` with the bearer token returns `{ id, name, kind, … }` (plus `guild`), or 401.
  `GET /guild` with the bearer token returns the read-only roster of that account's guild:
  `{ guild: null }` or `{ guild: { name, members: [{ id, name, rank, online }] } }` (401 without a token, 503 when
  `guild.json` is not loaded). It settles nothing, touches no presence and marks no notice read. Godot keeps the
  token in `user://game_session.json` and binds it to the normalized base URL including any path prefix. The Godot
  client pauses guild and raid calls after a 401 and keeps the last confirmed views. Check a token locally:

  ```powershell
  $t = (Invoke-RestMethod -Method Post -Uri "http://localhost:8787/guest?name=Tester").token
  Invoke-RestMethod -Uri "http://localhost:8787/me" -Headers @{ Authorization = "Bearer $t" }
  Invoke-RestMethod -Method Post -Uri "http://localhost:8787/api/guild/fetch" -Headers @{ Authorization = "Bearer $t" } -ContentType "application/json" -Body '{"wire":1}'
  ```
- **Presence.** Entries are keyed by account id and carry it as `accountId` (on disk and in each reply's `view.presence`). `POST /api/guild/presence` and confirmed guild actions record the latest activity and server wall-clock time in `DATA_DIR/guild/presence.json`. Startup restores the entries and the write interval. Changes save immediately. Identical activity reports coalesce on a 15-second interval and pending reports flush on SIGINT/SIGTERM. A damaged file is preserved and presence runs in memory.
- **Raid-defender notices.** A resolved snapshot raid commits its pending notice ID with the result in `DATA_DIR/guild/raids.json`. The service saves the notice to `DATA_DIR/guild/notices.json` before delivery and recovers interrupted writes on startup. The defender's next `POST /api/guild/fetch`, `/api/guild/stores` or `/api/raids/fetch` reply can carry up to eight unread notices, oldest first. Example reply field:

  ```json
  "notifications": [ { "id": "notice-3", "raidId": "raid-7", "atUnixMs": 1764500031800, "raider": "Aster",
    "target": "Bea's hold", "outcome": "Victory", "lootTaken": true, "loot": { "Food": 50, "Wood": 36 },
    "damaged": { "label": "Farm", "state": "worn" }, "title": "Your hold was raided",
    "text": "Aster raided Bea's hold. Your defenders fell. Taken: 50 Food, 36 Wood. Farm was left worn." } ]
  ```

  The field is absent when there is nothing new. Province raids produce no notice. A known registered or signed-in actor must send a valid bearer token to read their notices.

  **Account matching.** A visit card's `ownerId` becomes `holderId` on its target and raid record, then `defenderId`
  on its notice. An account-addressed notice requires an exact ID match. A signed-in request can also receive notices
  for its profile ID (`localId`) when that ID belongs to an offline profile. Older cards and notices without an ID fall
  back to comparing the holder's display name with account, guild member and last presence names, ignoring case.

  **Saved targets.** `declareRaid` checks whether the hold belongs to the caller using the same account-first rule.
  When the snapshot key is already in the ledger, a declaration with a different holder ID returns `Refused` and
  asks for a freshly shared card. This covers a missing ID on either card. The original target and its history stay
  in the ledger.

  The server marks included notices as read when it prepares the reply. A failed read-marker write can cause
  redelivery after a restart. A damaged `notices.json` is preserved and notices pause until the file is repaired.
  From the repository root, run `node --test server/defenderid.test.mjs server/notices.test.mjs server/guild-http.test.mjs`
  to check account routing, legacy name matching and a real server restart.
- **Research trees.** Research endpoints return a research envelope:

  ```json
  { "wire": 1, "status": "Ok", "message": "Field Drills started · ready in 30s", "persisted": true,
    "serverUnixMs": 1764500000000,
    "research": { "completed": ["herb_lore"],
                  "active": { "id": "field_drills", "startedAtUnixMs": 1764500000000, "finishesAtUnixMs": 1764500030000 } },
    "stores": { "Food": 940, "Wood": 960, "Stone": 1000, "Gold": 1000 } }
  ```

  A refusal for short stores adds `"shortStore": "Gold"`, and a confirmed claim adds `"claimed": "field_drills"`. A
  request-level refusal or `Unavailable` reply has `serverUnixMs: 0` and no `research`.

  - **Definitions.** `researchrules.mjs` reads `godot/core/Game.Core/research.json`, the same file Game.Core embeds.
    Six techs, each with a cost, a wall-clock duration and an effect. Prerequisites must be claimed first, and only one
    research runs per player at a time.
  - **Time.** The server clock stamps `startedAtUnixMs` and `finishesAtUnixMs` (now + duration). Guild builds, raids
    and research share one monotonic clock. No request carries a time. Any time field in a body is ignored. A claim
    before `finishesAtUnixMs` returns `Refused` with the time left.
  - **Cost.** A start checks the tree rules, then the caller's copy in `stores.json` (the copy donations use). If the
    player has never reported stores, the start is refused, and a short store returns `shortStore`. The server deducts
    the cost and writes `stores.json` with a `pendingResearch` marker (the four balances before payment). It then writes
    `research.json` with `lastSpendId` and answers `Ok` with the new `stores`. If either write fails, both are undone and
    the reply is `Unavailable`. On startup, a marker whose id is not `lastSpendId` restores the balances. A damaged
    `research.json` pauses research and keeps the marker until the file can be read.
  - **Storage.** `DATA_DIR/guild/research.json` (temp file + rename, like the other files):
    `{ "wire": 1, "lastSpendId": "…", "players": { "<id>": { "completed": [...], "active": {...} | null } } }`.
    A restart keeps every finish time, and a research finishes even while the server is down.
  - **Identity.** Same rule as guild and raids: token → `accountId` → `actor`. A confirmed start also records presence
    (`researching Field Drills`) for guild members.
  - From the repository root, run `node --test server/research.test.mjs` to check the rules, store payment, failed
    writes, crash recovery, routes and a real server restart.

  Try it locally (one PowerShell window running `node server/index.mjs`):

  ```powershell
  $t = (Invoke-RestMethod -Method Post -Uri "http://localhost:8787/guest?name=Tester").token
  $h = @{ Authorization = "Bearer $t" }
  Invoke-RestMethod -Method Post -Uri "http://localhost:8787/api/guild/stores" -Headers $h -ContentType "application/json" -Body '{"wire":1,"stores":{"Food":500,"Wood":500,"Stone":500,"Gold":500}}'
  Invoke-RestMethod -Method Post -Uri "http://localhost:8787/api/research/start" -Headers $h -ContentType "application/json" -Body '{"wire":1,"tech":"field_drills"}'
  Invoke-RestMethod -Method Post -Uri "http://localhost:8787/api/research/claim" -Headers $h -ContentType "application/json" -Body '{"wire":1,"tech":"field_drills"}'
  ```

  Try the claim immediately to see `Refused`, then repeat it once the returned `finishesAtUnixMs` has passed.
  Field Drills deducts 60 Food and 40 Wood at Start. A successful Claim includes `persisted: true`,
  `"claimed": "field_drills"` and `field_drills` in `research.completed`. Godot checks those fields before applying
  the bonus. Restarting the server keeps the deducted balances and the deadline.
- **Code** lives in `guildhttp.mjs` for routing, `guildservice.mjs` for confirmed state, `playerstores.mjs` for the store copy, `presence.mjs` for presence, `notices.mjs` for defender notices, `research.mjs` for research, and `guildstore.mjs` for persistence. `guildrules.mjs` and `raidrules.mjs` hold the pure rules ported from the C# prototype. `researchrules.mjs` holds the research rules and reads the shared tree file.

In Godot, open **Staff ▸ Server ▸ Guild service**, enter the Node base URL and press **Use HTTP**. You can also launch
with `-- --guild-url=http://localhost:8787`. For a deployed Oracle instance, **Oracle** fills in the hosted address.
**Fallback on connect** uses the local saves if the first fetch cannot reach a compatible API. Established HTTP
sessions keep retrying transport failures with their last confirmed views. On a 401, open **You ▸ Token** to check
another token or **Forget** to sign out. **Guest** is available while signed out. [Godot setup](../godot/buildings/README.md#game-server-sign-in-login-token)

## Web client (packages/app)

The React web client calls the same guild, raid and research endpoints. Code: `packages/app/src/net/guildApi.ts`
(client), `packages/app/src/guild/useServerHold.ts` (last confirmed views), `packages/app/src/guild/ServerHoldPanels.tsx`
(the **Guild (server)** and **Research (server)** folds on the **Cloud** tab), `packages/app/src/guild/storeSync.ts` (store sync). The web client validates wire 1 and
`persisted: true` before updating its snapshots. Research confirmations must name the requested technology.
Refusal and unavailable messages retain confirmed data, and HTTP 401 asks the player to sign in again.
The defender inbox uses `notifications` from the guild and raid replies and appears on the Cloud tab, with a count badge on the tab button.

```ts
import { guildApi, researchApi } from "./net/guildApi";

const r = await researchApi.start("field_drills");
if (r.ok) console.log(r.body?.research);        // confirmed by the server
else if (r.status === "SignIn") { /* 401: sign in again on Show tools → Cloud */ }
else console.log(r.status, r.message);           // "Refused" or "Unavailable": keep the last view
```

The base URL is the cloud URL (`cloudUrl()` in `net/cloud.ts`); the token is the one from **Show tools → Cloud** sign-in.
To try it locally: run `node server/index.mjs` in one terminal and `npm run dev` in another, set the Cloud URL to
`http://localhost:8787` on **Show tools → Cloud**, press **Guest session**, then open the **☁ Cloud** tab.

**Store sync (web).** The web client reports its Food, Wood, Stone and Gold to `/api/guild/stores`:

1. every 5 seconds while the page is visible, when the totals changed (quietly; after a failure it waits 30 s);
2. right before a donation, research start or raid-loot claim, under the same lock as the request. If that report
   fails, the spend is not sent.

The values are whole numbers, clamped to 0..2147483647. Cloud shows the confirmed server balances, including any cap.
The web strip applies a saved post-action balance only to the same account and loaded hold. Gains and spending that
occurred while the request was pending are preserved. A confirmed loot claim uses a follow-up research fetch for its
store balances. If that read fails, the web client pauses reports and store actions until a refresh obtains the new
balance. Identity comes from the bearer token when present and the browser profile ID otherwise.

## Discord app (you create this once)

1. https://discord.com/developers/applications → New Application → Second Crown Playtest
2. OAuth2 → add redirect `{your-server}/auth/discord/callback`
3. Copy Client ID and Secret into the host env vars.
4. Scopes: `identify` only.

## Hosted setup

Use the repository root as the working directory and `node server/index.mjs` as the start command.
Use a persistent volume for `DATA_DIR` so saves survive restarts.
