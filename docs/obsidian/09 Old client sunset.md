# Old client sunset

Plan for retiring the old web client (`packages/app`, served at `/` on the live server) once the Godot shell (`godot/shell/`) can replace it. The [player-facing sunset notice](../SUNSET.md) explains the move, account and save carry-over, the 45-day grace period before closing, and how to download the shell and sign in with Discord.

Last updated 2026-12-05.

## At a glance

| Phase | `web` in `server/clientnotice.mjs` | Trigger | Owner approval needed |
| --- | --- | --- | --- |
| **1. Pre-grace (now)** | `"open"` | Shell still missing hold loop, saves & build | No (nothing switched off) |
| **2. Grace period** | `"grace"` | First public early-access build can play a hold (45 days, 30–60 fine) | Yes, to announce end date |
| **3. Web client closed** | `"closed"` | End of grace period; `/` points to "moved" page | Yes (separate change) |
| **4. Repo cleanup** | `"closed"` | ~90 days after close | Yes (only if owner asks) |

## Where things stand

- **The web client still works** and is still the full game: it runs `packages/sim` in the browser and saves with `PUT /save`. Players can keep using it.
- **The Godot shell is the future client.** It signs in to the same server and account (token, guest, or **Sign in with Discord**), and its **New client banner** already points players back to the web game when they need it.
- **Not ready to retire yet.** The shell still lacks the hold game loop, compatible saves, several write actions and a published downloadable build. Packaging instructions now exist (preset **Windows Early Access**, steps in [`godot/shell/README.md`](../../godot/shell/README.md#early-access-windows-build), page stub [`docs/early-access.md`](../early-access.md)), but no build is uploaded yet. The full list is *Before the old web client can be removed* in [`godot/shell/README.md`](../../godot/shell/README.md#replacing-the-old-client). The grace clock below does not start until that list is done.

## Grace period

- **Recommended: 45 days** (any length in the 30–60 day range is fine) **counted from the day the first early-access download is public** and can play a hold end to end.
- Announce the end date on day 1 of the grace period, not at the end.
- If a blocking bug appears in the desktop client during the grace period, pause the clock and announce the new date.

## What must keep working during the grace period

- **Discord login.** Both paths: web `GET /auth/discord` → redirect to the web game, and desktop `GET /auth/discord/desktop` → code page → `POST /auth/discord/desktop`. They share `GET /auth/discord/callback`, so do not change that route.
- **Account data.** `accounts.json`, login tokens, guest accounts, `GET /me`, `PUT /profile`, guilds, the board and the Bank ledger. The same token must work in both clients.
- **Existing saves.** `GET /save` / `PUT /save` and every file under `DATA_DIR/saves/`. Never migrate or rewrite a save in place during the grace period; a save written by either client must load in the other.
- **Read-only multiplayer routes.** `GET /board`, `GET /guild`, `GET /hold/presence`, `GET /health`, and `GET /client/notice`.
- **The web game itself** at `http://129.153.17.72:8787/`, built and deployed as today.

## Steps

**1. Before the grace period (now).**

- Finish the shell's *Before the old web client can be removed* list.
- Check save parity on a throwaway account: play in the web game, open the same account in the shell, play, then reopen the web game. Nothing may be lost.
- Take a full backup of `DATA_DIR` on Oracle (`cp -r` to a dated folder).

**2. Start the grace period.**

- Build the download with the steps in [`godot/shell/README.md` → Early-access Windows build](../../godot/shell/README.md#early-access-windows-build), upload the zip, and fill the link in [`docs/early-access.md`](../early-access.md).
- Publish the early-access download and a short page or Discord post: where to download, that accounts and saves carry over, and the date the web game closes.
- On the server, edit `server/clientnotice.mjs`: `web: "grace"`, `downloadUrl` = the download page, `sunsetDate` = the end date. Verify with `npm run test:server` and `curl http://129.153.17.72:8787/client/notice` after deploy.
- Remind players in Discord at the halfway point and again 7 days and 1 day before the end.

**3. End of the grace period (a separate, owner-approved change).**

- **Turn off:** serving the web game at `/`. Point `APP_DIST` at a folder holding a single `index.html` that says the web game has moved and links the download page. Deploy with `cd ~/second-crown && git pull && npm test && pm2 restart sc-cloud` (dropping `npm run build -w @second-crown/app`).
- **Turn off:** the web Discord start route (`GET /auth/discord`), or make it show the same "moved" page.
- **Keep:** `GET /auth/discord/callback`, `/auth/discord/desktop`, `GET /me`, `POST /guest`, `GET /save` / `PUT /save`, `/api/*`, `GET /board`, `GET /guild`, `GET /auction`, `GET /hold/presence`, `GET /health` and `GET /client/notice` (set `web: "closed"`).
- Take another `DATA_DIR` backup the same day.

**4. Keep for a while (about 90 days after the close).**

- `packages/app` stays in the repo, untouched, so the web game can be restored by pointing `APP_DIST` back at `packages/app/dist` and rebuilding.
- The pre-sunset `DATA_DIR` backups.
- Only after that, and only if the owner asks, remove `packages/app` (and `packages/render` if nothing else uses it) in its own change.

## Rollback

During the grace period nothing is removed, so rollback is just setting `web` back to `"open"` in `server/clientnotice.mjs`, restarting (`pm2 restart sc-cloud`), and checking `GET /client/notice`. After the close: restore `APP_DIST`, rebuild (`npm run build -w @second-crown/app`), restart `sc-cloud`, and verify `GET /` and `GET /client/notice`.

## Server notice route

`GET /client/notice` (no token, `Cache-Control: no-store`, read-only, writes nothing) returns the values in `server/clientnotice.mjs`:

```json
{ "preferred": "desktop", "web": "open", "downloadUrl": null, "sunsetDate": null,
  "message": "The desktop client is the future of Second Crown. The web game stays open for now." }
```

`web` is `"open"`, `"grace"` or `"closed"`. The shell does not read it yet; the **New client banner** can use it later to show the download link and the close date. No existing route changed.
