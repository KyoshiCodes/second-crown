# Second Crown cloud (playtest)

Stores player saves. Does not run the game simulation (`packages/sim`) for solo play.
Also runs the guild and raids for the Godot prototype (see *Guild and raid API* below).

## Run locally

```bash
cd server
node index.mjs
```

Default: http://localhost:8787

## Environment

| Name | Purpose |
|---|---|
| PORT | listen port (Render/Fly set this) |
| CORS_ORIGIN | your Pages URL, or * for playtest |
| DISCORD_CLIENT_ID | from Discord Developer Portal |
| DISCORD_CLIENT_SECRET | from Discord Developer Portal |
| DISCORD_REDIRECT | `{server}/auth/discord/callback` |
| PUBLIC_APP_URL | game URL (Pages or localhost:5173) |
| DATA_DIR | where JSON is written |

## Guild and raid API (Godot prototype)

The Godot test bench's `RemoteGuildService` talks to these endpoints. Every request is `POST` with a JSON body; every
readable request gets `200` with a `GuildWire` (guild) or `RaidWire` (raids) body, refusals included.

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

- `GET /api` lists the endpoints (quick "is it up?" check). Bad JSON or `wire` ≠ 1 → `400` with a `Refused` body; unknown path → `404`.
- **Time:** builds and raid marches use this server's clock only. No request carries a time.
- **Confirmed means saved:** a change is written to `DATA_DIR/guild/guild.json` / `raids.json` before the reply says `Ok`. A failed write answers `Unavailable` and changes nothing. A damaged file makes that half `Unavailable` and is left untouched (fix or delete it, then `pm2 restart sc-cloud`).
- **Who is acting:** `actor` in the body, unless the request has `Authorization: Bearer <game token>`, which wins.
- **One guild per server** (the protocol has no guild id yet). To reset the guild, stop the server and delete `DATA_DIR/guild/`.
- **Code:** `guildrules.mjs`, `raidrules.mjs` (pure rules, ported from `godot/core/Game.Core`), `guildservice.mjs` (state), `guildhttp.mjs` (routing), `guildstore.mjs` (files).

Point the Godot game at this server: **Staff ▸ Server ▸ Guild service ▸ Oracle ▸ Use HTTP**, or launch Godot with
`-- --guild-url=http://129.153.17.72:8787` (local: `http://localhost:8787`). Full steps: `godot/buildings/README.md`.

## Discord app (you create this once)

1. https://discord.com/developers/applications → New Application → Second Crown Playtest
2. OAuth2 → add redirect `{your-server}/auth/discord/callback`
3. Copy Client ID and Secret into the host env vars.
4. Scopes: `identify` only.

## Host (easiest free path)

Render / Fly / Railway: root command `node server/index.mjs`, start directory `server`.
Keep the disk or use a persistent volume so saves survive restarts.
