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
| `/api/guild/presence` | `{ "wire": 1, "actor": "p-1", "name": "Aster", "action": "in the guild hold" }` |
| `/api/guild/stores` | `{ "wire": 1, "actor": "p-1", "stores": { "Food": 120, "Wood": 75, "Stone": 0, "Gold": 10 } }` |
| `/api/raids/fetch` | `{ "wire": 1, "actor": "p-1" }` |
| `/api/raids/declare` | `{ "wire": 1, "actor": "p-1", "attacker": { fighter }, "target": { target } }` |
| `/api/raids/claim` | `{ "wire": 1, "actor": "p-1", "raid": "raid-3" }` |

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
  1. Godot sends its four totals to `/api/guild/stores`, and they become that player's copy. Godot does this on its 5-second sync and just before a donation, whenever the numbers changed. The reply is the same as `fetch`, plus `"stores"`. Each store must be a whole number from 0 to 2147483647, and all four must be present; anything else is a 400.
  2. `/api/guild/donate` checks the guild rules first (member, store, 1–10,000). Then it checks the copy. If the copy is short, or the player never reported, the reply is `Refused` with a message such as `Not enough Wood on the server: you have 10, the donation needs 25. Nothing changed.`, and nothing changes.
  3. Otherwise the server deducts the amount from the copy and writes `stores.json`, then adds it to the treasury and writes `guild.json`. Only then does it answer `Ok`, and the reply includes `"stores"` with the copy after the deduction. If either write fails, both changes are undone and the reply is `Unavailable`.
  4. Godot takes the 25 off its own strip only after that `Ok`.

  Income still comes from the client's reports, because the economy runs in Godot and the server runs no sim for solo play. The copy makes sure a donation is spent on the server, together with the treasury, and that two requests cannot spend the same stock twice. A damaged `stores.json` is left as it is, and donations answer `Unavailable` until it is fixed or removed.
- **Confirmation** follows the write to `DATA_DIR/guild/guild.json` or `raids.json` for persistent player actions. Failed writes roll those actions back. Raid loot is credited only after the ledger write succeeds. A timer-driven update can report `persisted: false` while its write is pending. A damaged file is preserved and the affected service reports `Unavailable`.
- **Identity.** Each server has one guild. The server works out who you are like this:
  1. **A valid game token wins.** `Authorization: Bearer <token>` (the token from `POST /guest` or Discord sign-in, the
     same one the web game keeps) makes the request play as that account id (`guest_…` or `discord_…`). The body's
     `actor` is ignored.
  2. **A bad token is refused.** Any `Authorization` header the server cannot match to an account gets **401** with a
     wire `Refused` body and `WWW-Authenticate: Bearer`. Examples include a token from a different database, an empty
     `Bearer `, and a non-Bearer scheme. Rejection happens before the request reaches guild or raid rules.
  3. **No header means `actor`.** With no `Authorization` header at all the body `actor` is used. That path is for the local
     stub and offline tests only.
- **Godot sign-in** uses two existing routes. `POST /guest?name=Aster` returns `{ id, token, name }`, and the route is
  rate-limited per address. `GET /me` with the bearer token returns `{ id, name, kind }`, or 401. Godot keeps the
  token in `user://game_session.json` and binds it to the normalized base URL including any path prefix. The Godot
  client pauses guild and raid calls after a 401 and keeps the last confirmed views. Check a token locally:

  ```powershell
  $t = (Invoke-RestMethod -Method Post -Uri "http://localhost:8787/guest?name=Tester").token
  Invoke-RestMethod -Uri "http://localhost:8787/me" -Headers @{ Authorization = "Bearer $t" }
  Invoke-RestMethod -Method Post -Uri "http://localhost:8787/api/guild/fetch" -Headers @{ Authorization = "Bearer $t" } -ContentType "application/json" -Body '{"wire":1}'
  ```
- **Code** lives in `guildhttp.mjs` for routing, `guildservice.mjs` for confirmed state, `playerstores.mjs` for the store copy, and `guildstore.mjs` for persistence. `guildrules.mjs` and `raidrules.mjs` hold the pure rules ported from the C# prototype.

In Godot, open **Staff ▸ Server ▸ Guild service**, enter the Node base URL and press **Use HTTP**. You can also launch
with `-- --guild-url=http://localhost:8787`. For a deployed Oracle instance, **Oracle** fills in the hosted address.
**Fallback on connect** uses the local saves if the first fetch cannot reach a compatible API. Established HTTP
sessions keep retrying transport failures with their last confirmed views. On a 401, open **You ▸ Token** to check
another token or **Forget** to sign out. **Guest** is available while signed out. [Godot setup](../godot/buildings/README.md#game-server-sign-in-login-token)

## Discord app (you create this once)

1. https://discord.com/developers/applications → New Application → Second Crown Playtest
2. OAuth2 → add redirect `{your-server}/auth/discord/callback`
3. Copy Client ID and Secret into the host env vars.
4. Scopes: `identify` only.

## Hosted setup

Use the repository root as the working directory and `node server/index.mjs` as the start command.
Use a persistent volume for `DATA_DIR` so saves survive restarts.
