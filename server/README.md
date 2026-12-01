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
- **Confirmation** follows the write to `DATA_DIR/guild/guild.json` or `raids.json` for persistent player actions. Failed writes roll those actions back. Raid loot is credited only after the ledger write succeeds. A timer-driven update can report `persisted: false` while its write is pending. A damaged file is preserved and the affected service reports `Unavailable`.
- **Identity** comes from a valid `Authorization: Bearer <game token>` when supplied. With no authorization header the prototype uses the body actor. Godot currently sends its local player ID. Each server has one guild.
- **Code** lives in `guildhttp.mjs` for routing, `guildservice.mjs` for confirmed state, and `guildstore.mjs` for persistence. `guildrules.mjs` and `raidrules.mjs` hold the pure rules ported from the C# prototype.

In Godot, open **Staff ▸ Server ▸ Guild service**, enter the Node base URL and press **Use HTTP**. You can also launch
with `-- --guild-url=http://localhost:8787`. For a deployed Oracle instance, **Oracle** fills in the hosted address.
**Fallback on connect** uses the local guild and raid saves if the first fetch cannot reach a compatible API. An
established HTTP session retries on the same server and keeps the last confirmed view. [Godot setup](../godot/buildings/README.md#guild-service-local-stub-or-http-adapter)

## Discord app (you create this once)

1. https://discord.com/developers/applications → New Application → Second Crown Playtest
2. OAuth2 → add redirect `{your-server}/auth/discord/callback`
3. Copy Client ID and Secret into the host env vars.
4. Scopes: `identify` only.

## Hosted setup

Use the repository root as the working directory and `node server/index.mjs` as the start command.
Use a persistent volume for `DATA_DIR` so saves survive restarts.
