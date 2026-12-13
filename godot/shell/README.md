# Second Crown — new app shell (`godot/shell/`)

A fresh Godot 4.7.2 (.NET / C#) client shell. It has a first-run welcome screen, a sign-in screen, an idle-game style menu, and three test panels
that talk to the existing Node server. It is a separate Godot project. It does not load or change `godot/buildings/`
(the old prototype), `godot/core/`, `packages/*` or `server/`.

**Day** uses dusk-brown panels over dusk scenes. **Snowy night** uses slate panels over night scenes, with snow outside and in the windows. System-driven [weather](#weather) (clear, clouds, rain, snow) plays over both. Both styles
use gold keyboard focus and selection accents, with a green primary action. The top bar shows the account and
confirmed balances. Open **Home**, **Research**, **Bank** or **Inventory** under **Hold**, **Character** or **Skills** under **Training**, or **Guild**, **Quests**, **Events** and **Map** under **Realm**, and **Settings** under **Other**, on the left. Research details sit to the right,
with actions and server messages along the bottom.

## Open and run

1. Install **Godot 4.7.2 – .NET** and the **.NET 8 SDK** (same as the prototype).
2. Godot → **Import** → pick `godot/shell/project.godot` → **Import & Edit**.
3. Press **F5**. The first run builds the C# code.

From a terminal in the repo folder:

```powershell
dotnet build godot/shell/SecondCrownShell.csproj
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/shell
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/shell -- --server=http://localhost:8787 --night
```

Launch flags (after `--`): `--server=URL` (or `--server=live` / `--server=local`), `--day`, `--night`,
`--shell-check[=URL]`.

## Early-access Windows build

This makes the downloadable `.exe` for testers. The player-facing page is [`docs/early-access.md`](../../docs/early-access.md).

**Export preset:** `Windows Early Access` (in `godot/shell/export_presets.cfg`, committed). Platform **Windows Desktop**,
x86_64, unsigned release. It skips the screenshot and build folders, the console wrapper and debug symbols. The committed
`SecondCrownShell.sln` lets Godot publish the C# payload from a fresh checkout. The preset writes to
`godot/shell/build/windows/SecondCrownShell.exe` (`build/` is git-ignored — never commit the `.exe`).

**One-time setup**

1. Install **Godot 4.7.2 – .NET** and the **.NET 8 SDK** (see [Open and run](#open-and-run)).
2. Open the shell in Godot → **Editor → Manage Export Templates → Download and Install**. It must say **4.7.2.stable.mono**.
   Without templates the export stops with *No export template found at the expected path*.

**Option A — Godot editor**

1. `dotnet build godot/shell/SecondCrownShell.csproj` (0 errors).
2. Godot → **Project → Export…** → pick **Windows Early Access** → **Export Project**.
3. Keep the suggested path `build/windows/SecondCrownShell.exe`, untick **Export With Debug**, press **Save**.

**Option B — command line** (PowerShell, repo folder)

```powershell
dotnet build godot/shell/SecondCrownShell.csproj
New-Item -ItemType Directory -Force godot/shell/build/windows | Out-Null
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --headless --path godot/shell --export-release "Windows Early Access" build/windows/SecondCrownShell.exe
```

The output path is relative to `godot/shell`. Godot can exit with code `0` even when the export fails, so check that
`SecondCrownShell.exe`, `SecondCrownShell.pck`, and `data_SecondCrownShell_windows_x86_64/` all exist afterward.

**Option C — helper script** (starts with a clean `build/windows/`, verifies the payload and Windows file details, and zips)

```powershell
powershell -ExecutionPolicy Bypass -File godot/shell/export-windows.ps1 -Godot "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe"
```

You can also set `$env:GODOT = "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe"` once in your PowerShell session and
omit `-Godot`.

**What the build contains** (`godot/shell/build/windows/`) — ship all of it together, in one folder:

| File | What it is |
| --- | --- |
| `SecondCrownShell.exe` | the game; double-click to run |
| `SecondCrownShell.pck` | scenes and resources |
| `data_SecondCrownShell_windows_x86_64/` | C# code and the bundled .NET runtime (players do not install .NET or Godot) |

Zip these three entries as `SecondCrownShell-windows.zip` (Option C writes it to `godot/shell/build/SecondCrownShell-windows.zip`)
and upload that where [`docs/early-access.md`](../../docs/early-access.md) links. Players unzip it anywhere and run the `.exe`.

**What players see.** In File Explorer, right-click `SecondCrownShell.exe` → **Properties → Details**. The product is
**Second Crown Shell**, the file description is **Second Crown early-access desktop client**, the file and product
versions are **0.4.0.0**, the company is **KyoshiCodes**, and the copyright reads **Copyright (c) 2026 KyoshiCodes**.
The shell and the Windows executable use the gold crown in [`app-icon.svg`](app-icon.svg) (if `app-icon.svg` is
missing, `export-windows.ps1` logs a warning and falls back to Godot's default icon so the export still succeeds).
Double-clicking the executable opens the shell window.

**Which server it opens.** On a fresh PC (no saved `shell_session.json`), it opens the
[first-run welcome](#first-run-welcome) with **Live** already selected, so testers just press
**Continue to sign in**. A dev PC that already ran the shell from the editor shares `%APPDATA%\Godot\app_userdata\Second Crown Shell\`
and skips the welcome screen. To force a server without the welcome screen, pass `-- --server=live` (or `-- --server=local`)
or set `SC_SHELL_SERVER` (see [Choosing the server](#choosing-the-server)).

**Before uploading, check:**

1. Confirm `SecondCrownShell-windows.zip` contains only `SecondCrownShell.exe`, `SecondCrownShell.pck`, and `data_SecondCrownShell_windows_x86_64/` at the top level. If you exported without the helper, check the executable's **Properties → Details** too.
2. Unzip into a test folder and run `SecondCrownShell.exe` with no saved session (if testing on a dev PC, temporarily rename or remove `$env:APPDATA\Godot\app_userdata\Second Crown Shell\shell_session.json`).
3. Confirm **Welcome to Second Crown** opens with **Live** selected → **Continue to sign in** → **Sign in with Discord** works → **Home** loads.
4. Expect Windows SmartScreen to warn on first run because the build is unsigned (**More info → Run anyway**).

## Choosing the server

| Server | Address |
| --- | --- |
| **Local** test server (`node server/index.mjs` on your PC) | `http://localhost:8787` |
| **Live** Oracle playtest server (HTTPS, through Caddy) | `https://129.153.17.72.sslip.io` |

The live address is not in the code. It is the project setting `second_crown/live_server_url` in `godot/shell/project.godot`
(`ShellServer.LiveUrl`). `second_crown/live_server_aliases` lists older addresses of the same server (today the plain-HTTP
`http://129.153.17.72:8787`): they still count as **Live**, and a session saved on one is moved to the HTTPS address on
the next start without signing out (`ShellServer.Canonical`). To repoint an exported build without re-exporting, put an
`override.cfg` next to `SecondCrownShell.exe`:

```ini
[second_crown]
live_server_url="https://play.example.org"
```

The shell picks its start address in this order (first match wins; `ShellServer.cs`):

1. Launch flag `-- --server=URL`. `live` (or `oracle`) and `local` are shortcuts.
2. Environment variable `SC_SHELL_SERVER` (same shortcuts).
3. The address you chose on the welcome screen or in Settings, or last signed in with (saved in `user://shell_session.json`).
4. Default: `http://localhost:8787`. With no saved address, no token, no flag and no `SC_SHELL_SERVER`, the shell opens the
   [welcome screen](#first-run-welcome) first instead.

The sign-in screen also has **Local** and **Live** buttons next to **Server address** that highlight when active. They only fill the field;
nothing is sent until **Sign in** or **Play as guest**. The line under the field names the server (**Live (Oracle)**,
**Local** or **Custom**) and where the address came from. You can also type `live` or `local` into the field; `local`
previews the full address, `live` just reads **Live (Oracle)**.

**The live server's IP is never shown to players.** Pressing **Live** fills the field with `live` (not the address), and
the top bar, welcome screen, Home, sign-in hints, tooltips, the new-client banner and error messages all say
**Live (Oracle)** or *the live server (Oracle)* (`ShellServer.FieldText`, `ShellServer.Describe`). The one place the
address appears is **Settings → Address (developer info)** (dim text; hover for the full address). If no browser opens
for Discord sign-in on Live, the link is copied to the clipboard instead of printed. A local or custom address (one you
typed or run yourself) still shows on Home and in error messages, but never on the top bar or welcome screen.

**Point the shell at the live server** (PowerShell, in the repo folder):

1. Build if you changed C# scripts: `dotnet build godot/shell/SecondCrownShell.csproj`.
2. Choose one way to pick the live Oracle server (`https://129.153.17.72.sslip.io`):

```powershell
# a) launch flag
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/shell -- --server=live

# b) environment variable for this PowerShell window
$env:SC_SHELL_SERVER = "live"
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/shell

# c) in the UI: open the shell, press Live on the sign-in screen (or type live)
```

3. Paste your game token from the web game and press **Sign in** (or press **Play as guest**, which creates a real guest
   account on the live server).
4. Check where you are connected: after sign-in, the top bar shows a **Local** or **Live (Oracle)** badge (hover for what
   it means; no address), **Settings** shows **Connection** and **Address (developer info)**, and the footer names the server as requests run and confirm.

To switch back to local: launch with `-- --server=local`, run `Remove-Item Env:SC_SHELL_SERVER`, or open **Settings**
(gear in the top bar) → **Server** → **Local** → **Switch and sign in**. You can also **Sign out** and press **Local** on the
sign-in screen. Switching to a different server clears any saved token from the previous server, because each token
belongs to one server.

**Test it against live:** sign in, then press each panel's Refresh (Home, Research, Bank, Inventory, Character,
Skills, Guild, Quests, Events, Map, Settings). Each panel updates only after the live server confirms a reply; an
outage keeps the last confirmed values. If a local server is not running, the shell says **Can't reach the server** and suggests starting
`node server/index.mjs` or picking **Live**. If an address redirects, returns non-JSON, or answers with a web page instead
of the game API (wrong address, or a server older than the shell), sign-in shows **Not a Second Crown reply** (panels show
**Server unavailable**) with a clear hint and changes nothing. See [Error messages](#error-messages). The self-check only runs against a loopback address, so it never touches the live server.

## HTTPS (reverse proxy)

A login token must never cross the internet in plain HTTP. The server itself stays plain HTTP on port 8787; a reverse
proxy on the same VM holds the certificate and forwards to it. Full commands: [`docs/HTTPS.md`](../../docs/HTTPS.md).

1. **A name and a certificate.** Let's Encrypt does not issue certificates for a bare IP, so the playtest uses
   `129.153.17.72.sslip.io` (it always resolves to that IP; nothing to register). A real domain works the same way:
   point its DNS `A` record at the VM.
2. **Open 80 and 443** in the Oracle security list and the VM firewall (80 is only for the certificate check).
3. **Caddy** in front of 8787 (`/etc/caddy/Caddyfile`), which gets and renews the certificate by itself:

   ```
   129.153.17.72.sslip.io {
     reverse_proxy 127.0.0.1:8787
   }
   ```

4. **Server settings** (where you set `DISCORD_CLIENT_ID` for `pm2`): `PUBLIC_APP_URL=https://129.153.17.72.sslip.io` and
   `DISCORD_REDIRECT=https://129.153.17.72.sslip.io/auth/discord/callback` (add that redirect in the Discord Developer
   Portal too). The server reads the player's address from Caddy's `X-Forwarded-For`, but only for requests that come
   from the VM itself, so the guest cap is per player, not shared (`server/transport.mjs`; `TRUST_PROXY=0` turns it off).
5. **Shell:** `second_crown/live_server_url` names the HTTPS address (done). Settings → **Address (developer info)** shows
   **Encrypted (https)** or **Not encrypted (http)** on hover.
6. **Last, once nobody uses the old address:** start the server with `HOST=127.0.0.1` and remove 8787 from the Oracle
   security list, so plain HTTP is gone. Shell builds from before 2026-12-05 use `http://…:8787` and stop working then.

Checked 2026-12-05: `https://129.153.17.72.sslip.io` already answers `/health`, `/client/notice` and `/me` (401 without a
token), so step 1–3 are done on the VM.

**Local HTTPS for development** (optional): with [mkcert](https://github.com/FiloSottile/mkcert),

```powershell
winget install FiloSottile.mkcert
mkcert -install                      # trusts mkcert's local CA on this PC (the shell then trusts it too)
mkcert localhost 127.0.0.1           # writes localhost+1.pem and localhost+1-key.pem
$env:TLS_CERT_FILE = "localhost+1.pem"; $env:TLS_KEY_FILE = "localhost+1-key.pem"
node server/index.mjs                # now https://localhost:8787
```

then launch the shell with `-- --server=https://localhost:8787`. The shell refuses a certificate it does not trust (a
plain self-signed one): there is no bypass on purpose.

## Multiplayer status line

Home opens with a **Multiplayer** chip (`ServerLink.cs`, dot `ServerLinkDot` + label `ServerLinkLine`). It names the server
you signed in to and whether it is live or local, read from the server address setting above:

| Line starts with | Meaning |
| --- | --- |
| **Live server (Oracle)** | The shared playtest server. The web game and other players use this same server and account. No address is shown. |
| **Local server (this PC)** | A `node server/index.mjs` on your PC. Nobody else can see it. |
| **Custom server** | Any other address. Not the live playtest server. |

Then (local and custom only) the address, and either **waiting for the first confirmed reply** (dim) or **last confirmed reply HH:MM:SS** (green),
the server's own time from that reply. The dot shifts from muted neutral while waiting to green on **Live**, gold on
**Local**, or amber on **Custom**. Hover the chip (or the top-bar **Local** / **Live (Oracle)** badge) for the shared
tooltip (`ServerLink.Tooltip`): what the server means for other players and the last confirmed route (for example
`POST /api/research/fetch`). The top-bar badge passes `address: false`, so its tooltip never has an address at all.

The line only moves after the server confirms a reply: the same check that lets a reply replace a panel's view
(a complete Ok reply for this account with a valid http(s) address and server timestamp). The sign-in reply counts as
the first one. A pending, refused, timed-out or web-page reply leaves the line exactly as it was. Identity is always
the login token (`Authorization: Bearer`). The line sends no request of its own, and the self-check holds its chip to
at least 7:1 contrast in both **Day** and **Snowy night**.

## Guild presence indicator

**Guild**'s **Account check** card shows a **Guild presence** inset (`GuildPresenceInset` dark chip with status dot
`GuildPresenceDot` and label `GuildPresence`, text from `GuildView.PresenceLine`). Home's **Multiplayer** chip tooltip
repeats it.

- **Route:** the existing read-only `GET /me`, sent with the login token (`Authorization: Bearer`) when you press
  **Check sign-in** (or the footer button) on Guild. No new request and no new server code.
  `POST /api/guild/fetch` is not used: it settles finished builds and marks raid notices read.
- **What it reads:** an optional `guild` key on the `/me` reply. **Since 2026-12-04 the server sends it**
  (`server/guildservice.mjs` `membershipOf`): `null` when the token's account is in no guild, else
  `{ "name", "members", "online" }`, where `online` counts members whose guild presence was reported within the last
  5 minutes (`ONLINE_WINDOW_MS`). If `presence.json` failed to load on the server, `online` is omitted (so the shell
  shows **In {guild} · N members** rather than `0 online`). The `guild` key is left out only when the server could not
  load `guild.json` (or the guild name is blank). All existing `/me` fields (`id`, `name`, `kind`, `watchCode`,
  `motto`, `crest`) stay unchanged so the old web client keeps working. So against an updated server the Guild
  presence line lights up (**Not in a guild** or **In {guild} · N members · N online**).

| `/me` reply | Line |
| --- | --- |
| before any confirmed check | **Guild presence: not checked yet** |
| no `guild` key (older server, or `guild.json` not loaded) | **Guild presence: Not available from the server yet** |
| `"guild": null` | **Guild presence: Not in a guild** |
| `"guild": { "name": "Aster", "members": 4, "online": 2 }` | **Guild presence: In Aster · 4 members · 2 online** (counts optional) |
| anything else under `guild` (blank name, negative count, `online > members`, not an object) | **Not available from the server yet** |

The dot is muted neutral before a check or when guild data is unavailable, gold when confirmed **Not in a guild**, and
green when **In {guild}**. Hover the inset for a state-aware tooltip showing the confirmed timestamp and explaining
`GET /me` and the current server reply.
The line moves only when a confirmed same-account reply replaces the Guild check: the same gate as the sign-in time
(account id matches the token's account, a server `Date`, a non-blank name). Pending, refused, failed or other-account
replies keep it. Missing guild data never blocks the account check or changes the rest of the panel, and the self-check
holds `GuildPresenceInset` to at least 7:1 contrast in both **Day** and **Snowy night**.

## Board presence indicator

**Map**'s **Survey log** card ends with a **Board presence** inset (`BoardPresenceInset` dark chip with status dot
`BoardPresenceDot`, label `BoardPresence` and its own **Check board** button `BoardCheck`; text from
`BoardView.PresenceLine`). Home's **Multiplayer** chip tooltip repeats it under the Guild presence line.

Under the presence row, the **shared board presence count** (label `BoardCount`, text from `BoardView.CountLine`) reads
**Board count: N realms on the board** (**1 realm** when singular). It reads the same confirmed `GET /board` reply as
the presence line, so it sends no request of its own and moves at the same moment (the inset tooltip notes that both
update together only after a confirmed reply). Before a read it says **not checked yet**; a confirmed empty board
(`{ "board": [] }`) says **No realms on the board yet**; and when the reply has no `board` array, an unreadable row,
or the server has no `/board` route, it says **Not available from the server yet** so missing data is never mistaken
for an empty board. Home's tooltip adds a `Board count:` line.

- **Route:** the existing read-only `GET /board`, sent with the login token (`Authorization: Bearer`) when you press
  **Check board** (`AppShell.RefreshBoard`). The server builds the top-50 standings from saves and changes nothing.
  No new server code. **Refresh map** stays a single `GET /me` and never calls `/board`; the board read never touches
  the Map account check, the location cards or any other panel.
- **Identity:** the board is public, so the shell finds you by matching each row's `id` against the token-confirmed
  session account id, never by name.

| `GET /board` reply | Line |
| --- | --- |
| before any confirmed read | **Board presence: not checked yet** |
| `{ "board": [ … ] }` with your id at place N of M | **Board presence: Rank N of M on the board · P prestige** |
| `{ "board": [ … ] }` without your id (and M > 0) | **Board presence: Not on the board yet · M realms listed** |
| `{ "board": [] }` | **Board presence: Not on the board yet · no realms listed yet** |
| no `board` array, a row without an `id`, or a server answering `404` / a web page for `/board` | **Board presence: Not available from the server yet** |

The dot is muted neutral before a read or when board data is unavailable, gold when confirmed **Not on the board yet**,
and green when ranked. The line moves only after a dated server reply (HTTP `Date` required); HTTP `401` returns to sign-in. Timeouts, connection
failures, 3xx and 5xx keep the last confirmed line; the inset tooltip then names the failure and that it is showing the
last confirmed board presence. A missing board never changes the rest of the panel. The self-check holds
`BoardPresenceInset` to at least 7:1 contrast (`9.4:1` Day, `10.4:1` Snowy night). On live (checked 2026-12-04)
`GET /board` answers HTTP 200 JSON with a `Date` header and `board` rows of
`id, name, kind, motto, crest, prestige, wins, tick, buildings`.

## Shared hold presence

Under **Board count**, the same `BoardPresenceInset` on **Map** has a **shared hold presence** line (label
`HoldPresence`, text from `AppShell.HoldPresenceLine` / `HoldPresenceView.Line`) with its own **Who's here** button
(`HoldCheck`). Home's **Multiplayer** chip tooltip repeats it directly under the Board count line (`Hold presence: …`,
or **Sign in to see who else is here** when signed out).

- **Route.** No existing route reported who is looking at a hold, so the server gained the smallest read-only one:
  `GET /hold/presence` with the login token (`Authorization: Bearer`) → `{ "others": N, "windowSeconds": 60 }`.
  `others` counts the *other* signed-in accounts that asked this route in the last 60 s (`HOLD_PRESENCE_WINDOW_MS` in
  `server/holdpresence.mjs`); the caller is never counted. The table lives in memory only (at most 1000 accounts,
  oldest dropped first): no file is written, and no save, board, guild or `presence.json` entry is read or changed.
  A restart starts it empty. `401` without a valid token. It adds no game rule.
- **Who's here** sends one `GET /hold/presence`; **Check board** and **Refresh map** never send it.

| Reply | Line |
| --- | --- |
| no login token (signed out) | **Sign in to see who else is here** (and the signed-out sign-in screen has no line at all) |
| before any confirmed read | **Hold presence: not checked yet** |
| `{ "others": 0 }` | **Hold presence: You are alone** |
| `{ "others": 1 }` | **Hold presence: 1 other player here** |
| `{ "others": 3 }` | **Hold presence: 3 other players here** |
| no whole-number `others` ≥ 0, or a server answering `404` / a web page for `/hold/presence` | **Hold presence: Not available from the server yet** |

The line moves only after a dated server reply (HTTP `Date` required); HTTP `401` returns to sign-in. Timeouts,
connection failures, 3xx and 5xx keep the last confirmed line, show a friendly *Could not check who is in the hold right
now…* / *Could not check hold presence: …* message without raw route or HTTP codes, and note in the inset tooltip
that it is showing the last confirmed hold presence. The line uses the inset's `Dim` / default / `Good` (others here)
colours, so it sits inside the `BoardPresenceInset` contrast check (`9.4:1` Day, `10.4:1` Snowy night).

## Your hold summary

**Home** has a **Your hold** card (`HoldSummaryCard`) under the stores. It shows your own hold as the web game last
saved it on the server. Text comes from `HoldSummaryView.cs`; the labels are `HoldSummaryHeadline`,
`HoldSummaryStoresBox` / `HoldSummaryStoresGrid`, `HoldSummaryBuildingsBox` / `HoldSummaryBuildingsTitle` /
`HoldSummaryBuildingsFlow` / `HoldSummaryBuildingsEmpty`, `HoldSummaryArmy`, `HoldSummaryResearch`, `HoldSummaryCulture`, `HoldSummaryWalls`, `HoldSummaryVision`, `HoldSummaryRecent`, the plain fallback lines
`HoldSummaryResources` and `HoldSummaryBuildings`, `HoldSummaryNote` and `HoldSummaryConfirmed`, and the button is
**Refresh hold** (`HoldSummaryRefresh`). See [Polished hold card](#polished-hold-card-2026-12-10) for the layout.

- **Route.** No existing route gave a short hold digest (`GET /save` returns the whole save, and the board only has
  counts), so the server gained the smallest read-only one: `GET /hold/summary` with the login token
  (`Authorization: Bearer`). `server/holdsummary.mjs` reads the token account's save file (`DATA/saves/<id>.json`,
  written by the web game's `PUT /save`) and returns only fields the save already has. It never runs `packages/sim`,
  applies no offline progress and writes nothing, so the numbers are the hold **as last saved**, not a live projection.
  `401` without a valid token.
- **Reply.** `{ "hold": null }` when the account has no save yet, else
  `{ "hold": { "name", "tick", "prestige", "savedAt", "resources": { "food": "1250.7", … }, "buildings": { "total", "building", "types": [ { "type", "count" } ] } } }`.
  `name` is the save's settlement name (or `null`), `prestige` is `flags.prestige_level`, `savedAt` is when the server
  accepted the save. Resources keep the save's number strings, Food / Wood / Stone / Gold / Mana first. Buildings count
  only your own realm's buildings; `building` counts the ones whose `completesAtTick` is after the save's tick, and
  `types` lists at most 20 types, most common first. An unreadable save file answers `503 { "error" }`.
- **When it reads.** Only **Refresh hold** sends `GET /hold/summary`. Opening Home, **Refresh stores** and the footer
  Refresh never send it, and a hold read never changes the store cards.

| State | What the card shows |
| --- | --- |
| no login token (signed out) | **Sign in to see your hold** (and the sign-in screen has no hold card at all) |
| before any confirmed read | **Hold not loaded yet. Press Refresh hold to read your saved hold.** |
| `{ "hold": null }` | **No saved hold yet. Play the web game once and your hold appears here.** |
| a saved hold | **Ashford · Prestige 2** (or **Your hold · Prestige N** without a name), then a **Stores** grid (four chips: **Food 1,250**, **Wood 80**, **Stone 45**, **Gold 310**), **Buildings · 3 (1 under construction)** over chips **2× Farm**, **1× Lumber camp**, the dim line *Army: not loaded yet. The desktop client reads stores and buildings only for now.*, and *Saved by the web game 2026-12-04 18:20. Shown as last saved; the web game runs the hold.* |
| a saved hold with no buildings | the **Stores** grid, a plain **Buildings** caption and *No buildings yet. Raise your first farm in the web game, then press Refresh hold.* (no empty chip row) |
| no `hold` key, an unreadable amount or count, or a server answering `404` / a web page | **Hold summary not available from this server yet.** |
| outage, timeout, `401`→ sign-in, `5xx` (including `503`) | the last confirmed card stays (or status if **No saved hold yet** / **not available**), with a friendly red note (*Could not read your hold right now. Showing the last confirmed hold.* / *Keeping the last confirmed status.*) and no raw route or HTTP codes |

A calm hint (`HoldSummaryHint`) under the hold list makes it clearer: *Your stores and buildings are listed here after one Refresh hold.* before the first read, *Gathering your stores and buildings… this takes a moment.* while it loads, and *The list is empty for now. It fills in once the web game saves your hold.* with no saved hold; it hides once the hold is shown. If `HoldSummaryHint` cannot be shown, the **Your hold** card and list continue normally without it.

**Refresh hold** is clearer: its tooltip says it only reads your hold, and while it works it reads *Refreshing hold…*, softly breathes, and the note beside it says *Asking the server for your saved hold…* (then *Still reading your hold… the server can take a few seconds.* after 3 s). If `HoldSummaryNote` cannot be shown, the **Refresh hold** flow continues normally without it.

### Research line (2026-12-11)

A dim, read-only line (`HoldSummaryResearch`) sits between the army line and the culture line:
*Research: not part of the hold summary yet. The Research panel shows your research.* (`HoldSummaryView.ResearchLine`).

- **Read-only.** `GET /hold/summary` carries no research, so the wording is fixed. No button, no request.
  `MouseFilter.Pass` only so its tooltip shows on hover. Hidden when signed out or without a loaded hold.
- **Fallback.** Created with a local node reference in its own `try/catch` (any partial label is freed on failure) and updated in `SetHoldResearch` behind `IsInstanceValid`; if it cannot
  be created, the card, **Refresh hold**, the other lines and the disabled **Build farm** work without it.
- **Self-check.** `ShellCheck.HoldSummary` checks the line is hidden before a read, shows the placeholder (`Dim`, no
  children) with a loaded hold, and that removing it (`SetHoldResearchForCheck(null)`) leaves the card working with
  **Build farm** still disabled and no request sent (`SHELL CHECK ok 1388/1388`, `0` server errors).

### Culture line (2026-12-11)

A dim, read-only line (`HoldSummaryCulture`) sits between the research line and the walls line:
*Culture: not part of the hold summary yet. Your hold's customs and traditions will be listed here later.*
(`HoldSummaryView.CultureLine`).

- **Read-only.** `GET /hold/summary` carries no culture, so the wording is fixed. No button, no request.
  `MouseFilter.Pass` only so its tooltip shows on hover. Hidden when signed out or without a loaded hold.
- **Fallback.** Created with a local node reference in its own `try/catch` (a partial label is freed) and updated in
  `SetHoldCulture` behind `IsInstanceValid` + `try/catch`; if it cannot be created, the card, **Refresh hold**, the
  other lines and the disabled **Build farm** work without it.
- **Self-check.** `ShellCheck.HoldSummary` checks the line is hidden before a read, shows the placeholder (`Dim`, no
  children) with a loaded hold while **Build farm** stays disabled, and that removing it
  (`SetHoldCultureForCheck(null)`) leaves the card working with **Build farm** still disabled and no request sent
  (`SHELL CHECK ok 1405/1405`, `0` server errors).

### Walls line (2026-12-12)

A dim, read-only line (`HoldSummaryWalls`) sits right under the culture line, above the vision line:
*Walls: not part of the hold summary yet. Your hold's walls and towers will be listed here later.*
(`HoldSummaryView.WallsLine`).

- **Read-only.** `GET /hold/summary` carries no walls or defences, so the wording is fixed. No button, no request.
  `MouseFilter.Pass` only so its tooltip shows on hover. Hidden when signed out or without a loaded hold.
- **Fallback.** Created with a local node reference in its own `try/catch` (a partial label is freed) and updated in
  `SetHoldWalls` behind `IsInstanceValid` + `try/catch`; if it cannot be created, the card, **Refresh hold**, the
  other lines and the disabled **Build farm** work without it.
- **Self-check.** `ShellCheck.HoldSummary` checks the line is hidden before a read; with a loaded hold it shows the
  placeholder (`Dim`, `Pass`, no children) directly under the culture line while **Build farm** stays disabled; and
  removing it (`SetHoldWallsForCheck(null)`) leaves the card, **Refresh hold**, the army / research / culture / recent
  lines and the disabled **Build farm** working with no request sent (`SHELL CHECK ok 1413/1413`, `0` server errors).

### Vision line (2026-12-12)

A dim, read-only line (`HoldSummaryVision`) sits right under the walls line, above the recent-activity line:
*Vision: not part of the hold summary yet. What your hold can see around it will be listed here later.*
(`HoldSummaryView.VisionLine`).

- **Read-only.** `GET /hold/summary` carries no sight or scouting range, so the wording is fixed. No button, no
  request. `MouseFilter.Pass` only so its tooltip shows on hover. Hidden when signed out or without a loaded hold.
- **Fallback.** Created with a local node reference in its own `try/catch` (a partial label is freed) and updated in
  `SetHoldVision` behind `IsInstanceValid` + `try/catch`; if it cannot be created, the card, **Refresh hold**, the
  other lines and the disabled **Build farm** work without it.
- **Self-check.** `ShellCheck.HoldSummary` checks the line is hidden before a read; with a loaded hold it shows the
  placeholder (`Dim`, `Pass`, no children) directly under the walls line while **Build farm** stays disabled; and
  removing it (`SetHoldVisionForCheck(null)`) leaves the card, **Refresh hold**, the army / research / culture / walls /
  recent lines and the disabled **Build farm** working with no request sent (`SHELL CHECK ok 1421/1421`, `0` server errors).

### Home Research empty state (2026-12-12)

**Home → Research** (the small card beside Account) used to show a bare "—" until the server confirmed a view. It now
shows a calm inset (`HomeResearchEmptyState`) under the card title: a dimmed tech icon (`HomeResearchEmptyIcon`), the
wrapped title **No research read yet** (`HomeResearchEmptyTitle`) and the hint *Press Refresh stores and your tech
progress shows here once the server confirms it. Open Research to see the whole tree.* (`HomeResearchEmptyHint`). Same
look as the [Guild Planned empty state](#guild-planned-empty-state-2026-12-12). Once a view is confirmed the inset hides
and the plain summary (`HomeResearchSummary`: *N of M techs complete.* plus the active tech) shows as before.

- **Read-only.** No new buttons and no new request; **Open Research** and **Refresh stores** are unchanged.
- **Fallback.** Built in its own `try/catch` (a half-built inset is freed). `UpdateResearch` shows it only while the
  box, title and hint are all valid and hides it on any failure; whenever it is not drawn, the plain "—" line shows
  exactly as before.
- **Self-check.** `ShellCheck.HoldSummary` checks the confirmed view shows the tech count with the inset hidden; then
  draws from a fresh unconfirmed view (`ShowResearchForCheck(new ServerView())`) and checks the inset (`Chip`, title,
  hint, no buttons, summary hidden, nothing sent); removes it (`SetResearchEmptyStateForCheck(null)`) and checks the plain
  "—" returns, the hold card works and **Build farm** stays disabled; then puts it back and redraws from the confirmed
  view (`SHELL CHECK ok 1421/1421`, `0` server errors).

### Recent activity line (2026-12-10)

A dim, read-only line (`HoldSummaryRecent`) under the vision line shows the hold's most recent ledger entry. Nothing new
is read or sent: it uses the same `GET /hold/summary` reply.

- **Today.** The summary (`server/holdsummary.mjs`) has no recent events, so the line reads
  *Recent activity: not part of the hold summary yet.* (`HoldSummaryView.RecentPending`).
- **If the summary gains a list.** `HoldSummaryView` reads an optional `hold.recent` array, newest first, each entry a
  string or `{ "text": "…" }`. The first entry shows as *Recent activity: Built a farm*; an empty list shows
  *Recent activity: No recent activity*. Whitespace is tidied and entries over 120 characters are cut with `…`. A
  missing or odd `recent` keeps the placeholder and never makes the rest of the hold unreadable. The server does not
  send this key yet; adding it is a server change for a later slice.
- **Read-only.** No button, no request. `MouseFilter.Pass` only so its tooltip shows on hover. Hidden when signed out
  or without a loaded hold.
- **Fallback.** `ReadRecent` wraps parsing in `try/catch` so unexpected JSON shapes leave the placeholder intact without breaking the rest of the hold summary. The `HoldSummaryRecent` label is created in its own `try/catch` and updated in `SetHoldRecent` with `text ?? ""` behind `IsInstanceValid`; if it cannot be created, the card, **Refresh hold** and the disabled **Build farm** work without it.
- **Self-check.** `ShellCheck.HoldSummary` checks the line is hidden before a read, shows the placeholder (`Dim`, no
  children) with a loaded hold, that removing it (`SetHoldRecentForCheck(null)`) leaves the card working with
  **Build farm** still disabled, and the view's parsing of string, `{ text }`, empty, odd and over-long entries (`SHELL CHECK ok 1383/1383`, `0` server errors).

### Polished hold card (2026-12-10)

The card is laid out so stores and buildings scan at a glance. Nothing new is read or sent: it is the same
`GET /hold/summary` reply, drawn differently.

- **Stores.** A gold **Stores** caption over a four-column grid (`HoldSummaryStoresGrid`). Each store is a `Chip`
  (`HoldStore_<Name>`) with its store swatch, the name in `Dim` and the amount right-aligned in `HudValue`.
- **Buildings.** A gold caption with the count, **Buildings · 3 (1 under construction)**
  (`HoldSummaryView.BuildingsHeading`), over a wrapping row of compact chips (`HoldBuilding_<Name>`, **2× Farm**),
  largest count first, then by name (`BuildingCells`).
- **Empty state.** A saved hold with no buildings shows a plain **Buildings** caption and the calm line
  `HoldSummaryView.BuildingsEmpty`: *No buildings yet. Raise your first farm in the web game, then press Refresh hold.*
- **Army placeholder.** A dim, read-only line (`HoldSummaryArmy`, `HoldSummaryView.ArmyLine`): *Army: not loaded yet.
  The desktop client reads stores and buildings only for now.* It has no button, sends nothing, and uses
  `MouseFilter.Pass` so hovering shows its read-only placeholder tooltip.
- **Build farm** stays greyed out with the same tooltip. Write actions wait on
  [ADR-012](../../docs/DECISIONS.md) (server intent endpoint; the server side of the farm build exists since
  2026-12-12, the shell does not call it yet).
- **Fallbacks.** Each new part is created in its own `try/catch` and updated behind `IsInstanceValid`. If the Stores
  or Buildings section cannot be created, the old one-line `HoldSummaryResources` / `HoldSummaryBuildings` text shows
  in its place. If the army line cannot be created, the card simply goes without it. Chips are rebuilt only when the
  shown stores or types change.
- **Self-check.** `ShellCheck.HoldSummary` checks the four store chips and their amounts, the buildings caption and
  chips, the army line (visible and `Dim` only with a loaded hold), the plain lines hidden behind the sections and
  shown when the sections are removed (`SetHoldSectionsForCheck`), and the army line missing
  (`SetHoldArmyForCheck`). It applies a confirmed hold with no buildings and checks the empty state, then checks that
  **Build farm** is still disabled with its tooltip and a forced press sends nothing, before **Refresh hold** restores
  the real hold.

### Minimal hold loop (first shell hold-loop slice, 2026-12-08)

The first shell hold-loop slice. Browser client work is frozen, so new hold work lands here.

- **Load.** Home → **Your hold** → **Refresh hold** sends one `GET /hold/summary` (Bearer) and shows Food / Wood /
  Stone / Gold and the standing buildings by type (the card above). A failed read keeps the last confirmed card and
  shows a calm red note. The shell never crashes on a bad reply.
- *Superseded 2026-12-13: Build farm now sends `POST /intent`; see [Build farm](#build-farm-2026-12-13).*
- **Build farm** (`HoldBuildFarm`) sits beside **Refresh hold** and was **always disabled** in this slice. Its tooltip reads
  *Building comes to the desktop client later. For now, build in the web game, then press Refresh hold.* Pressing it
  sends nothing, and `HomePanel` guards its creation and updates (`try/catch` + `IsInstanceValid`) so **Your hold**
  and **Refresh hold** continue normally even if **Build farm** cannot be shown.
- **Why no build yet.** The server has no build action. Its only hold write is `PUT /save`, which takes a whole save
  that the web game produced by running `packages/sim` in the browser. `server/savegate.mjs` refuses resource or
  building changes without a matching input-log entry and elapsed time. [Invariant 17](../../docs/INVARIANTS.md)
  keeps the solo sim off the server, and the shell must not copy sim rules (costs, placement) into C#. A real
  **Build farm** needs an owner-approved ADR for a server intent route (shell → `POST` intent → `packages/sim` on the
  server → save). That ADR is [ADR-012](../../docs/DECISIONS.md), now *Accepted — partially implemented* (2026-12-13:
  the server builds a farm; train and trade are stubs). The shell still only reads.
- **ADR-012 locks (2026-12-11, shape only).** The first action will be `{ "action": "build", "args": { "typeId":
  "farm", "x", "y" }, "baseSavedAt" }`. The shell never invents `x` / `y`: they come from a tile the player picks in a
  future tile-picker UI, so **Build farm** stays disabled until that UI exists (and the route is approved and built).
  `baseSavedAt` is always `hold.savedAt` from the last successful `GET /hold/summary`. A success reply is
  `{ ok: true, savedAt, hold: { …full summary… } }` (the shell will replace its card with no second read); a refusal is
  `{ ok: false, error }` with no `hold`, and writes nothing. Since 2026-12-12 the server builds the farm
  ([POST /intent](#post-intent-2026-12-12)). *2026-12-13: the owner-approved Build farm slice wires the button with an
  automatic tile rule instead of a picker, because the summary lists no free tiles; see [Build farm](#build-farm-2026-12-13).*
- **Self-check.** `ShellCheck.HoldSummary` checks that **Build farm** is visible when signed in, disabled, has the
  tooltip, and sends no request when pressed (before and after the hold loads). It also checks that the sign-in
  screen has no **Build farm**. The existing load checks still run: no save → **No saved hold yet**, then a
  disposable `PUT /save` fixture → the real summary, then an outage that keeps the card.

The card moves only after a dated server reply (HTTP `Date`). Amounts show as whole numbers with separators; very large
ones show short (`3e21`). The card uses the normal `Card` panel, `Chip` panels and `Dim` / default / `TechTitle` /
`FieldLabel` / `HudValue` text, and the
self-check measures it at `7.6:1` (Day) and `8.3:1` (Snowy night).

## New client banner

`NewClientBanner.cs` is a fixed `Chip` inset shown under the title on the sign-in card and at the top of **Home**:

- **Welcome to the new Second Crown client** (gold headline, `NewClientHeadline`, wraps cleanly on the compact sign-in card)
- *You're trying the new desktop client as it grows to replace the web game. Your account and progress stay shared.* (`NewClientBody`)
- *The web game is still open for full play on Live (Oracle) whenever you need it: press Open old client.* (`NewClientOldNote`; no address)
- **Open old client** (`NewClientOpenOld`) asks the operating system to open the live server's web page in a browser
  (`OS.ShellOpen`) without sending your login token from this app. On sign-in the button sits under the text; on Home it sits to the right.

The text never changes with server replies, and the banner sends no request and touches no game data. Identity still
comes only from the login token (`GET /me` / `POST /guest`). The self-check measures the banner at `9.4:1` (Day) and
`10.4:1` (Snowy night) on both screens and checks the same headline, body, wrapping, and old-client note before sign-in
and on Home after confirmed replies.

## Replacing the old client

**Where things stand (2026-12-04).** The old web client (`packages/app`, served by the live Node server at
`http://129.153.17.72:8787/`) is still the full game: it runs `packages/sim` in the browser and saves with `PUT /save`.
This shell is a separate Godot client that signs in to the same server with the same token, reads confirmed data
(`GET /me`, `GET /board`, `GET /auction`, `POST /api/research/fetch`) and starts / claims research. Both clients can be
used on the same account at the same time. Nothing in `packages/app`, `packages/sim`, `packages/render`, `server/`,
`godot/buildings/` or `godot/core/` was changed for the banner.

**Practical transition notes:**

- **Moving between web and Godot today:** copy your game token from the web game into the shell with **Live** selected,
  or use **Play as guest** to try the shell without touching an existing web hold. Changing servers requires logging out
  first because saved tokens stay scoped to one server address.
- **Safe rollback during transition:** this shell never modifies `packages/app`, `packages/sim`, `packages/render`,
  `server/`, `godot/buildings/` or `godot/core/`, so `http://129.153.17.72:8787/` stays intact and playable at any time.
- **Save-format parity before switch-over:** verify `GET /save` and `PUT /save` round-trips on a disposable account
  before retiring the web client.
- **Separate from `godot/buildings/`:** the 3D asset and prototype test bench in `godot/buildings/` is independent of
  this client transition.

**Before the old web client can be removed:**

1. **The game loop.** The shell has no hold simulation: buildings, workers, production ticks, offline progress and
   prestige still exist only in the web client (`packages/sim`). The shell needs that loop (a C# port kept in step
   with `packages/sim`, or another agreed approach) and must save in a format the server and the web client accept.
2. **Done (2026-12-04): Discord sign-in.** **Sign in with Discord** opens `GET /auth/discord/desktop` and exchanges the
   one-time code via `POST /auth/discord/desktop`.
3. **Server routes for the preview panels.** Map, Events, Quests, Character stats, Skills and Combat show previews until
   the server has read routes for them (see [Not done yet](#not-done-yet)).
4. **Write actions.** Bank (enrol, list, buy, cancel), guild and raid actions are read-only or missing in the shell.
5. **Distribution.** Players need a downloadable build (or a web export) and a page that says where to get it.
   *Started 2026-12-04:* the `Windows Early Access` preset and steps are in [Early-access Windows build](#early-access-windows-build)
   and the page stub is [`docs/early-access.md`](../../docs/early-access.md). No build is uploaded yet and the download link is a placeholder.
6. **A switch-over plan.** The [player-facing sunset notice](../../docs/SUNSET.md) explains the move to the Godot shell.
   Announce the end date once a public build can play a full hold, keep the browser client reachable for 45 days, then
   retire it in a separate, owner-approved change. The plan is written up in
   [`docs/obsidian/09 Old client sunset.md`](../../docs/obsidian/09%20Old%20client%20sunset.md); `GET /client/notice`
   (read-only, no token) reports its state for a later banner update.

## Guild roster list

**Guild**'s second card, **Guild roster** (`GuildRosterCard`), lists the members of your guild. Text comes from
`RosterView.cs`; rows are `RosterMember_{i}` inside `GuildRosterList`.

- **Route:** new read-only `GET /guild`, sent with the login token (`Authorization: Bearer`) when you press
  **Load roster** (`GuildRosterLoad`). **Check sign-in** never sends it. The server reads the roster with
  `rosterOf` in `server/guildservice.mjs`: it settles no build or raid, does not touch presence ("last seen"), marks no
  notice read and writes nothing. `POST /api/guild/fetch` is still not used.
- **Reply:** `{ "guild": null }` (not in a guild) or
  `{ "guild": { "name": "Aster", "members": [ { "id", "name", "rank", "online" } ] } }`, members in guild order.
  `online` is true when guild presence saw that member in the last 5 minutes (same window as `GET /me`) and is left
  out of every row if the server could not load `presence.json`. `401` without a valid token (the shell returns to
  sign-in); `503 { "error" }` when `guild.json` is not loaded.

| Reply | What Guild roster shows |
| --- | --- |
| before any confirmed read | **Roster not loaded yet. Press Load roster to read your guild's members.** |
| `"guild": null` | **You are not in a guild yet. Join or found a guild, then press Load roster to see your guildmates here.** |
| a roster that lists your account | **Aster · 3 members · 1 online · confirmed at HH:MM:SS**, then one row per member: wrapped name (**(you)** on yours), rank (**Guild Master**, **Officer**, **Member**), and a dot + right-aligned **Online** / **Away** (`Dim` contrast-verified) when `online` was sent |
| `404` / web page (older server), no `guild` key, a row without `id` or `name`, a blank guild name, or a roster without your account | **Guild roster not available from this server yet.** |
| outage, timeout, `5xx` (including `503`) | the last confirmed list stays, with the reason in red underneath |

The list moves only after a dated server reply (HTTP `Date`), checked against the token-confirmed account id. Pending
reads keep the list and show **Loading the guild roster from the server…**. The role cards below (**Roster preview**)
stay fixed and are labelled as previews.

### Guild Planned empty state (2026-12-12)

**Guild → Planned** (`GuildPlanned`) used to open straight into two plain rows marked **Soon**. It now starts with a calm
inset (`GuildPlannedEmptyState`): a dimmed living officer icon (`GuildPlannedEmptyIcon`), the wrapped title **No guild
halls yet** (`GuildPlannedEmptyTitle`) and the hint *The treasury and guild halls will appear here once the server shares
them.* (`GuildPlannedEmptyHint`). Same look as the [Bank empty state](#bank-empty-state-2026-12-11). The Treasury and
Halls rows (`GuildPlanned_Treasury`, `GuildPlanned_Halls`, from `GuildPanel.PlannedFeatures`) are unchanged.

- **Read-only.** No buttons, no new request. The server has no treasury or hall route, so the inset always shows.
- **Fallback.** Built in its own `try/catch` (a half-built inset is freed). `FillPlannedEmptyState` shows it only while
  the box, title and hint are all valid and hides it on any failure; the plain rows then stand alone, exactly as before.
- **Self-check.** `ShellCheck.Guild` checks the inset (title, hint, `Chip`, no buttons anywhere in the card, rows
  visible, nothing sent), removes it (`SetPlannedEmptyStateForCheck(null)`) and checks the rows still show, **Check
  sign-in** works, **Build farm** stays disabled and nothing is sent, then puts it back. The visual pass measures the
  inset in both styles (9.4:1 Day, 10.4:1 Snowy night; `SHELL CHECK ok 1410/1410`, `0` server errors).

### Guild roster empty state (2026-12-11)

While the roster has no member rows, a calm inset (`GuildRosterEmptyState`) sits under the roster line and **Load
roster**: a dimmed living recruit icon (`GuildRosterEmptyIcon`), a short title (`GuildRosterEmptyTitle`) and a hint
(`GuildRosterEmptyHint`). Same look as the [Bank empty state](#bank-empty-state-2026-12-11).

| State | Title | Hint |
|---|---|---|
| before any confirmed read | **No roster read yet** | *Your guildmates are listed here after Load roster.* |
| not available (older server, bad roster) | **Roster unavailable** | *This server does not share a guild roster yet.* |
| `"guild": null` | **No guild yet** | *Once you join or found a guild, your guildmates are listed here.* |
| a guild with no rows (should not happen) | **No members listed** | *The server listed no members for your guild.* |

- **Read-only.** No buttons, no new request; **Load roster** is still the only read. The inset hides as soon as a
  confirmed roster has member rows.
- **Fallback.** The roster line (`GuildRosterLine`) keeps its text and stays beside **Load roster**. The inset is built
  in its own `try/catch` (a half-built inset is freed) with `GuildRosterEmptyTitle` word-wrapped; `FillEmptyState`
  guards `r != null` (as do `EmptyTitle` / `EmptyHint`), requires `_emptyBox`, `_emptyTitle`, and `_emptyHint` all to
  be valid, and hides `_emptyBox` on invalid children or update failure so the card cleanly shows the plain line alone.
- **Self-check.** `ShellCheck.GuildRoster` checks the inset before a read (unread title and hint, `Chip`, no buttons,
  nothing sent) and after the confirmed reply (title / hint follow the roster, hidden when rows exist). It then removes
  the inset (`SetEmptyStateForCheck(null)`) and checks the plain line keeps its text, **Load roster** works, **Build
  farm** stays disabled and nothing is sent, then puts the inset back. The `RosterView` gate checks the not-in-a-guild
  and not-available wording. The visual pass measures the inset (9.4:1 Day, 10.4:1 Snowy night) and scrolls the role
  cards into view before measuring them (`SHELL CHECK ok 1397/1397`, `0` server errors).

## Multiplayer readiness checklist

**Settings** ends with a **Multiplayer readiness** card (`MultiplayerReadiness` card, `ReadinessInset` dark chip; rows
`Readiness_{id}` with `ReadinessDot_{id}`, `ReadinessTitle_{id}`, `ReadinessStatus_{id}`; text from
`MultiplayerReadiness.cs`). Settings now scrolls (`SettingsScroll`) so the card fits at 1280×720. Each row is marked
**Ready** (green) or **Needs server change** (amber); hover a row for what it means.

| Piece | Status | Why |
| --- | --- | --- |
| Server URL switching | **Ready** | Local / Live / Custom on sign-in, `--server=`, `SC_SHELL_SERVER`; tokens stay scoped to one server. |
| Login token identity | **Ready** | Every call except `POST /guest` sends `Authorization: Bearer`; the token decides the account. |
| Multiplayer status line | **Ready** | Home's **Multiplayer** chip; moves only after a confirmed reply. |
| Board presence + count | **Ready** | Map **Check board** reads the live `GET /board` and matches your row by the token-confirmed account id. |
| New client banner | **Ready** | Fixed text and **Open old client** on sign-in and Home. |
| Guild presence indicator | **Ready** | `GET /me` now includes `guild` (2026-12-04), so Guild's presence line lights up automatically after a confirmed reply (login token). |
| Guild roster | **Ready** | Guild **Load roster** reads the members from read-only `GET /guild` (2026-12-04) after a confirmed reply (login token). |
| Discord sign-in | **Ready** | **Sign in with Discord** opens `GET /auth/discord/desktop` in the browser; the page shows a one-time code that `POST /auth/discord/desktop` swaps for the login token (2026-12-04). See [Discord sign-in](#discord-sign-in). |

Under the list: **All 8 ready** (the summary falls back to **N of 8 ready · M need a server change** if a row is ever
added that waits on the server). The checklist is a fixed view of this build: it is built
once from constants, never reads a server reply, never sends a request and never changes game data. The self-check
asserts every row, status, colour and tooltip on open, after a confirmed `GET /me` and after an outage (unchanged each
time), that opening Settings sends no request, and the card contrast (`7.6:1` Day / `8.3:1` Snowy night card,
`9.4:1` / `10.4:1` checklist inset). Update `MultiplayerReadiness.Items` in the same change that ships a server piece.

## Next server changes for multiplayer

Documentation only: no server code is part of this slice. Each change below is small, keeps the token as the only
identity, and moves a **Needs server change** row towards **Ready**. Items 1 and 4 need no shell change; items 2, 3
and 5 then need a small shell slice of their own.

1. **Done (2026-12-04).** **Add `guild` to `GET /me`** (`server/index.mjs`, the `/me` handler). Read the caller's guild from the guild store
   without settling anything and add `"guild": null` (not in a guild) or `"guild": { "name", "members", "online" }`.
   `online` must be ≤ `members`. The shell's `GuildView` already parses exactly this shape; no shell change needed.
2. **Done (2026-12-04): `GET /guild` and the Guild roster list.** **A safe read-only guild route** for the roster, for example `GET /guild` with `Authorization: Bearer`, returning
   `{ name, members: [{ id, name, rank, online }] }` for the token's guild. It must not call the code paths
   `POST /api/guild/fetch` uses to settle builds, settle raids or mark notices read. `401` without a valid token.
   The shell then replaces Guild's roster preview (a small shell slice).
3. **Done (2026-12-04): desktop Discord sign-in.** The Discord callback shows a short one-time code for a login the
   desktop started, and the shell exchanges it at `POST /auth/discord/desktop` (the route name used instead of
   `POST /auth/code`). The shell has a **Sign in with Discord** button. See [Discord sign-in](#discord-sign-in).
4. **Done (2026-12-04), with item 1:** a 5-minute window (`ONLINE_WINDOW_MS`). **Online counts from presence.** Derive `online` for item 1 from the existing `presence.json` (`/api/guild/presence`
   reports) with a fixed freshness window, so the number means the same thing on web and Godot.
5. **Your own rank past the top 50** (optional). `GET /board` lists only the top 50; adding a `you: { rank, prestige }`
   field for the token's account (when a token is sent) lets Board presence show a rank for everyone (`BoardView`
   would then read `you`).

Until then the shell shows **Not available from the server yet** for the guild pieces and keeps working against
today's server unchanged.

**Implementation & rollout notes:**

- **Recommended order:** ship item 1 (`guild` on `GET /me`) together with item 4 (`online` from `presence.json`) first
  for an immediate live upgrade with zero shell code changes, then flip `guild` to `Ready` in
  `MultiplayerReadiness.Items`.
- **Shell contract:** every read-only route must include an HTTP `Date` header and return `401` on invalid or expired
  Bearer tokens so `ShellApi` and view gates confirm safely or route to sign-out.
- **Backward compatibility:** keep new fields (`guild` on `/me`, `you` on `/board`) and new routes (`GET /guild`,
  `POST /auth/code`) strictly additive so `packages/app` and existing `npm run test:server` suites stay unaffected.
- **Verification:** add `server/*.test.mjs` coverage (`npm run test:server`) and re-run `--shell-check` against local
  Node before updating `MultiplayerReadiness.Items`.

## Build farm (2026-12-13)

**Build farm now builds.** Home → **Your hold** → **Build farm** (`HoldBuildFarm`) sends one `POST /intent` farm
build (owner-approved slice; [ADR-012](../../docs/DECISIONS.md), route table in [POST /intent](#post-intent-2026-12-12)).
The server's `packages/sim` and save gate decide; the shell copies no rule and writes nothing on its own.

- **When it is enabled.** Only when signed in, a confirmed `GET /hold/summary` (or a successful build) put a hold on the
  card, and that hold has a server `savedAt` > 0 (`HoldSummaryView.CanBuildFarm`), and no other request is in flight
  (`AppShell.CanBuildFarm`). Before **Refresh hold**, with no saved hold, or with `savedAt` 0 it is disabled with the
  tooltip *Press Refresh hold first: Build farm needs your saved hold from the server.*
- **What it sends.** `ShellApi.BuildFarm(baseSavedAt, x, y)` → `POST /intent` with the existing login token
  (`Authorization: Bearer`, the same `Send` path as every other call):
  `{ "action": "build", "args": { "typeId": "farm", "x": …, "y": … }, "baseSavedAt": <the card's savedAt> }`.
- **Tile-selection rule.** `GET /hold/summary` does not list free tiles, so the shell does not know which plots are
  open. `HoldSummaryView.FarmTile(buildingsTotal, skip)` walks the sim's 16 × 10 hold grid in reading order (row by
  row, left to right) and asks for index `buildingsTotal + skip`, wrapping at 160: `x = i % 16`, `y = i / 16`. A new
  web-game hold has its two starter buildings at (0,0) and (1,0), so its first ask is (2,0). `skip`
  (`AppShell.FarmTileSkip`) counts the server's `400` refusals since the last successful build, so each press after a
  refusal tries the next plot; a success resets it to 0. The server's sim still decides whether that tile is open: a
  taken or invalid tile is just a `400`. A real tile picker can replace this rule once the summary lists tiles.
- **While in flight.** The button reads **Building farm…** and is disabled, **Refresh hold** and the other Refresh
  buttons wait too (`Busy`), and the note says *Asking the server to raise a farm…*. A second press sends nothing.
- **200.** The reply's `hold` (the full `GET /hold/summary` shape) and `savedAt` replace the card exactly as
  **Refresh hold** does (`HoldSummaryView.Apply`); the multiplayer line confirms **POST /intent**; the status bar says
  *Farm raised at (x, y).* (If a `200` reply cannot be parsed as a hold, the card note prompts **Refresh hold** to see it
  without claiming nothing changed.)
- **409 stale.** *Your hold changed since it was last read, so nothing was built. Refreshing your hold now; then press
  Build farm again.* The shell then runs one **Refresh hold** by itself; after it the note reads *Your hold was
  refreshed. Press Build farm again to raise a farm.*
- **400.** *The server did not build a farm there (the plot may be taken, or the hold may be short of wood or free work
  plots). Nothing changed. Press Build farm again to try the next plot.* A calm (not red) note; the tile rule moves on.
- **401** signs out, as every other route does. **501 / 503 / any other status / no answer:** a red
  *Could not build right now. Nothing changed. Try again shortly.* on the card (the status bar names the cause). The
  card keeps the last confirmed hold. In every non-200 case the shell writes nothing locally and **Build farm** is
  usable again.
- **Self-check.** `ShellCheck.HoldSummary` + `ShellCheck.BuildFarmFlow` against local Node: disabled before a read,
  with no save and with `savedAt` 0 (forced presses send nothing); enabled with a loaded hold; the tile rule; a sim
  `400` on the fixture hold (two farms + a lumber camp fill both work plots) with the button disabled while in flight and
  a forced second press sending nothing; a `409` after a second `PUT /save`, followed by one automatic refresh; a `200`
  after a save with a finished cottage (5 buildings, 3 farms, the card's `savedAt` equal to the server's); an outage;
  and `501` / `503` from a one-shot loopback stub that also checks the request body. Every refusal leaves the server's
  `savedAt` unchanged (`SHELL CHECK ok 1435/1435`).

## POST /intent (2026-12-12)

**The server builds a farm; the shell calls it from Build farm (since 2026-12-13, [above](#build-farm-2026-12-13)).** `POST /intent` is [ADR-012](../../docs/DECISIONS.md)'s
route, built on the owner's instruction of 2026-12-12 (ADR-012 *Accepted — partially implemented* and INVARIANTS §17 amended 2026-12-13).

| Request | Reply |
| --- | --- |
| no, unknown or expired `Authorization: Bearer` token (body not read) | `401` `{ ok: false, error, reason: "unknown" \| "expired" }` |
| live token, body missing, not JSON, over 1 KiB, or none of the three shapes below | `400` `{ ok: false, error: "bad request" }` |
| well-formed **train** or **trade** body | `501` `{ ok: false, error: "intent not implemented" }` (no save read, no sim, no write) |
| well-formed **build** body, no saved hold, or `baseSavedAt` ≠ the save's current `savedAt` | `409` `{ ok: false, error: "stale" }` |
| well-formed, current **build** body the sim refuses (tile taken, outside the hold, no free work plot, not enough wood) | `400` `{ ok: false, error: "bad request" }` |
| well-formed, current **build** body the sim accepts | `200` `{ ok: true, savedAt, hold: { …full GET /hold/summary… } }` |
| the server cannot load `packages/sim` | `503` `{ ok: false, error: "intent unavailable" }` |
| any method other than `POST` | `405` `{ ok: false, error: "method not allowed" }`, `Allow: POST` |

Every reply carries `Cache-Control: no-store` and `Date`. Every refusal or error writes nothing.

**Well-formed** means exactly one of these shapes, no extra or missing keys:

```json
{ "action": "build", "args": { "typeId": "farm", "x": 3, "y": 4 }, "baseSavedAt": 1765500000000 }
{ "action": "train", "args": { "typeId": "militia" }, "baseSavedAt": 1765500000000 }
{ "action": "trade", "args": { "give": "food", "get": "gold", "amount": 20 }, "baseSavedAt": 1765500000000 }
```

`x`, `y` and `baseSavedAt` are whole numbers ≥ 0. Train takes only `typeId: "militia"` (no `count`). Trade takes two
different stores out of `food`, `wood`, `stone`, `gold` and an `amount` that is a whole number ≥ 1. Train and trade are
shape checks only and not locked in ADR-012.

**How a build runs.** The server loads the account's solo save and compares `baseSavedAt` with its `savedAt` (the
value `GET /hold/summary` returns). It runs `packages/sim`'s own `tryBuild` at the save's tick (no offline catch-up;
the web game settles idle time on its next load as before). The sim checks the tile and takes the wood, and it records
the build in the input log. The new save then passes the same `savegate.mjs` check as `PUT /save` and is written the
same way (save file, board stats, `savedAt`, watch mirror). No rule is copied into `server/`. A web-game tab still
holding the older save meets the usual *Cloud has a newer hold* conflict on its next upload.

**Tests.** `server/intent.test.mjs` covers `401`, `405`, 63 malformed bodies (`400`), train and trade (`501`), a
stale or missing base (`409`), invalid tiles and insufficient wood (`400`), and a successful farm build whose `hold` matches a fresh
`GET /hold/summary`. It proves that no refusal changes any file. The shell self-check drives **Build farm** through
`400`, `409`, `200`, an outage, `501` and `503` (see [Build farm](#build-farm-2026-12-13)).

## Live server endpoints the shell uses

All read-only except the two Research actions, guest creation and **Build farm** (`POST /intent`). No new server code: these are routes
`server/index.mjs` already serves. Every call except `/guest` carries the login token as `Authorization: Bearer`;
the token decides the account, so no request body names one.

| Route | Kind | Used by | On live (checked 2026-12-03) |
| --- | --- | --- | --- |
| `POST /guest?name=…` | creates a guest account, returns its token | Sign-in: **Play as guest** | in use since the sign-in screen shipped |
| `GET /auth/discord/desktop` | opened in the **browser**, not by the shell: Discord login ending on a one-time code page | Sign-in: **Sign in with Discord** | new 2026-12-04 (`501` text when Discord is not configured) |
| `POST /auth/discord/desktop` | `{ "code" }` → `{ id, token, name, kind: "discord" }`; writes the Discord account only for a live code | Sign-in: **Use code** | new 2026-12-04 (`400` wrong / used / expired code, `429` too many wrong codes, `501` no Discord) |
| `POST /auth/renew` | swaps a pasted token for a fresh one (the pasted one stops working); answers like `GET /me` plus `token` | Sign-in: **Sign in** with a pasted token | new 2026-12-05 (`401` for an expired or unknown token; older servers `404` → the shell uses `GET /me`) |
| `POST /auth/logout` | ends the token (live or expired); the account and save stay | **Sign out** | new 2026-12-05 (`{ ok: true }`; `401` when already ended) |
| `GET /me` | read-only account check + optional `guild` summary | Sign-in, saved sign-in, Refresh on **Character, Combat, Skills, Guild, Quests, Events, Map, Settings**, and the **Guild presence** line | answers JSON (`401` without a token; includes `guild` when `guild.json` is loaded) |
| `POST /api/research/fetch` | read-only stores + research | **Home** (Refresh stores), **Research** (Refresh research), **Inventory** (stores half) | answers JSON (`401` with an invalid token; `{ wire: 1, status: "Ok", … }`) |
| `GET /guild` | read-only guild roster for the token's account | **Guild** (**Load roster**): **Guild roster** list | new 2026-12-04 (`{ guild: null }` or `{ guild: { name, members } }`; `401` without a token; `503` if `guild.json` is not loaded) |
| `POST /intent` | writes: one farm build through `packages/sim` and the save gate on the server (`409` stale, `400` refused, nothing written on refusal) | **Home** (**Build farm**) | new 2026-12-12; called by the shell since 2026-12-13 |
| `GET /hold/summary` | read-only digest of your own saved hold (resources, buildings, prestige, name); reads the save file only | **Home** (**Refresh hold**): **Your hold** card | new 2026-12-04 (`{ hold: null }` or `{ hold: { … } }`; `401` without a token; `503` if the save cannot be read) |
| `GET /hold/presence` | read-only count of other signed-in players looking at the shared hold (memory only, 60 s window) | **Map** (**Who's here**): **shared hold presence** line + Home tooltip | new 2026-12-04 (`{ others, windowSeconds }`; `401` without a token) |
| `GET /board` | read-only standings board (top 50) | **Map** (**Check board**): **Board presence** + **Board count** | answers JSON with `{ board: [...] }` (checked 2026-12-04; no token needed, the shell sends it anyway) |
| `GET /auction` | read-only practice ledger | **Bank** (Refresh ledger), **Inventory** (vault half) | answers JSON (`401` without a token; `403` for guest accounts, by design) |
| `POST /api/research/start` | writes: starts a tech | **Research** card Start | same route family as fetch |
| `POST /api/research/claim` | writes: claims a finished tech | **Research** card Claim | same route family as fetch |

So every panel's Refresh has a live route that answers. Home, Research, Inventory (stores), Character, Combat,
Skills, Guild, Quests, Events, Map and Settings confirm for any signed-in account. Bank and the Inventory vault
confirm only for Discord-linked accounts; guests see a clear refusal. Guild, Quests, Events, Map, Combat and Skills
have no game route of their own yet: their Refresh is a sign-in check through `GET /me`, and their cards are previews.

**Other existing live routes (not called by the shell yet):**

- `GET /health`: returns `{"ok":true,"discord":true}` on live (server health + Discord config status).
- `GET /client/notice`: returns `server/clientnotice.mjs` (`preferred`, `web`, `downloadUrl`, `sunsetDate`, `message`; public, read-only, `no-store`) for the old-client sunset notice.
- `GET /api`: lists all 13 wire-1 `POST` routes on the Node server:
  - Guild: `/api/guild/fetch`, `/api/guild/found`, `/api/guild/donate`, `/api/guild/build`, `/api/guild/tier`, `/api/guild/presence`, `/api/guild/stores` (note `/api/guild/fetch` can settle raids and mark defender notices read, so **Guild** uses `GET /me` and `GET /guild` instead).
  - Raids: `/api/raids/fetch`, `/api/raids/declare`, `/api/raids/claim`.
  - Research: `/api/research/fetch`, `/api/research/start`, `/api/research/claim`.
- Web / account / cloud-save routes: `GET /` (web client), `PUT /profile` (motto/crest updates), `GET /save` / `POST /save`, `/join`, `/watch`, and `/auth/discord` (the web client's Discord login; unchanged).
- `POST /intent`: **builds a farm** for a well-formed, current build body (`200` with the full hold summary; `409` stale, `400` bad or refused); train and trade are `501` stubs; see [POST /intent](#post-intent-2026-12-12). The shell calls it from **Build farm** ([Build farm](#build-farm-2026-12-13)).
- **Not on the server yet:** dedicated read-only routes for skills XP, quests, events, map regions or hero combat stats.
- **Auth note:** `serveGuildApi` accepts unsigned requests as `account?.id ?? null`, whereas the shell always sends `Authorization: Bearer <token>` on every API call so identity comes strictly from the login token.

## Scenes

| Scene | Script | What it is |
|---|---|---|
| `scenes/app.tscn` (main) | `ShellApp.cs` | Root. Owns the session, API client, theme, living backdrop (`SceneBackdrop.cs`), snow and weather (`WeatherLayer.cs`), and swaps the two screens below. |
| `scenes/login.tscn` | `LoginScreen.cs` | Centred sign-in modal: server address (Local / Live presets), game token, or guest. |
| `scenes/shell.tscn` | `AppShell.cs` | Main menu: top bar, sidebar, content, detail, bottom bar. |

Panels (plain C# nodes inside the shell): `CharacterPanel` (hero card with a `HeroPortrait` living portrait and Account, Motto and Crest cards with `CharacterIcon` living icons, with `CharacterView`), `HomePanel` (resource cards with `ResourceIcon` living icons), `InventoryPanel` (item cards with short descriptions for stores and vault items, with `ResourceIcon` living icons), `ResearchPanel` (tech cards with `TechIcon` living icons), `BankPanel` (typed ledger cards with `LedgerIcon` living ledger icons, with `LedgerView`), `SettingsPanel` (account summary and style, with `SettingsView`), `CombatPanel` (account check, zone cards with `ZoneIcon` living icons and
fight cards with `CombatIcon` living icons, with `CombatView`), `SkillsPanel` (account check with `SkillsView`, and six skill previews with `SkillIcon` living icons, descriptions and XP insets), `GuildPanel` (account check with `GuildView` and four role previews with `RosterIcon` living icons), `QuestsPanel` (Quest log with **Refresh quests** and six preview quest cards with `QuestIcon` living icons, with `QuestsView`), `EventsPanel` (Event log with **Refresh events** and six preview event cards with `EventOmen` living omens, with `EventsView`), `MapPanel` (Survey log with **Refresh map** and six preview location cards with `RegionIcon` living map icons, with `MapView`), and `PlaceholderPanel` (a generic "coming soon" panel, currently unused). Theme: `ShellTheme.cs` builds one Godot `Theme` per style from type variations
(`Primary`, `Danger`, `Sidebar`, `Heading`, `Card`, `Row`, `Modal` …). Switching style swaps that one theme.

## Living backgrounds

`SceneBackdrop.cs` draws an animated scene behind every screen, in code (no image assets), with a Day (dusk) and a
Snowy night palette. Each sidebar section has its own scene.

| Screen | Scene | Motion |
|---|---|---|
| Sign-in | Valley at dusk or night, distant keep, lantern posts | Falling leaves (day) or snow (night), twinkling stars, lantern flicker |
| Home, Events | Hold courtyard: keep, curtain wall, gate, well | Swaying banners, flickering torches, fireflies or dust, chimney smoke |
| Research, Quests | Library and observatory: shelves, telescope, arched window on the sky | Floating pages, twinkling stars, candle glow, snow in the window at night |
| Guild, Character | Great hall with pillars, long banners and a still ember bed | Short, softly fading ember trails, a steady hearth glow and subtle banner sway |
| Combat | Forest or mountain pass. Pick with a zone card's **Preview** for the current session | Soft mist, sparse leaves or fireflies, subdued campfire |
| Skills, Map | The forest | Lighter mist, leaves or fireflies |
| Settings | Quiet study with a draped window, wall shelf and desk | Four slow dust motes, a dim candle and four faint window flakes in Snowy night |
| Bank | Vault and counting house with a lower-set door, strongroom shelves, counting table and barred window | Steady vault glow, soft lanterns, sparse dust and slow coin glints, with window snow at night |

- **Layers.** The still layer redraws on scene, style or window size changes. The backdrop and outdoor snow update
  at most 30 times per second. Glows and soft mist use one textured quad each, and the vignette stays fixed.
- **Readability.** The sign-in form, bars, sidebar and cards are opaque. Settings uses a 79% content fill so
  the study shows around its cards. Other content uses 89% and the detail panel uses 95%. Scene transitions
  use a light 0.30-second fade behind the controls.
- **Purely visual.** Switching backgrounds never calls the server or changes the confirmed view.
- **Snow.** Outdoor night scenes use 72 small flakes in the shared `SnowLayer`. The layer stops processing in Day
  and indoors. Indoor night scenes draw snow inside their windows.

## Weather

`WeatherLayer.cs` (node `Weather`, `ShellApp.Weather`) draws the sky's mood over the living background, above the night
snow and below every panel. **Weather is system-controlled: players cannot choose it, and there is no setting to turn
it off.**

| State | Day | Snowy night |
|---|---|---|
| **Clear** | A warm sunlit glow over the upper sky | A cool moonlit glow over the upper sky, with the night snow |
| **Clouds** | A dusk-grey veil (38%) and heavy upper-sky cloud bands darken the scene | A deeper blue-black veil (40%) and slate cloud bands; night snow keeps falling |
| **Rain** | The veil plus 170 fast, slanted rain streaks | The veil plus cool-blue rain; the ambient night snow stops while it rains |
| **Snow** | A lighter veil plus 120 larger, swaying warm-white flakes | The same flakes in bright cold white, on top of the night snow (heavier snowfall) |

**Strength (2026-12-05 pass).** Everything was turned up so the weather is easy to notice on outdoor screens: the
overcast veil went from 24–26% to 38–40% (`WeatherLayer.VeilAlpha`), cloud bands from 14% to 24%, rain from 90 to 170
streaks (`DropCount`) that are longer, about 40% faster, thicker and brighter, snow from 60 to 120 flakes
(`FlakeCount`) that are larger, faster and brighter (Snow's veil 60% → 70% of Clouds), and **Clear** gained a faint
sky glow outdoors. Day snowflakes are a slightly warm off-white so they never lift panel contrast below 7:1. The four
states, the clock schedule and the indoor / outdoor rules are unchanged.

- **Who decides.** The shell's wall clock, in 5-minute slots (`WeatherLayer.ForSlot` / `ForTime`: a fixed hash of the
  slot number, Clear 40%, Clouds 30%, Rain 15%, Snow 15%). Every shell shows the same weather at the same time with no
  server call. A 10-second `WeatherClock` timer notices the next slot; the change fades in over about 3 seconds.
- **Indoors** (Research, Quests, Guild, Character, Settings, Bank) the veil shows at half strength and no rain, snow or
  Clear glow appears in the room.
- **Light on performance.** Motion advances at most 30 times per second (`SceneBackdrop.MotionStep`) and the layer
  stops processing in Clear and Clouds and indoors. Particles sit behind the panels; the self-check measures panel text
  under every state.
- **Purely visual & resilient.** Nothing is saved, nothing is sent, and no game state changes. If the weather controller or clock read fails at startup or on a tick, `WeatherLayer` falls back cleanly to **Clear** without interrupting the shell.
- **Self-check.** `--shell-check` pins Clear from launch (so every other screenshot matches run to run), then checks the
  layer exists, the schedule reaches all four states, each state on Home in Day and Snowy night
  (`exports/shell_weather_{clear,clouds,rain,snow}_{day,night}.png`, panel contrast, rain and snow animate, night snow
  hidden under rain), that the stronger settings are in place (≥ 150 streaks, ≥ 100 flakes, veil ≥ 35%), that Clouds, Rain
  and Snow each change the open backdrop around Home's panels by a mean of at least 0.012 luminance against Clear
  (measured ≈ 0.028–0.030 by Day, ≈ 0.017–0.018 at night), that Home's content, multiplayer line, resource cards and
  balance insets keep 7:1 under every state, no falling rain indoors, no weather button anywhere, no requests, and clean
  **Clear** fallback when the clock source fails.

## Hero stats empty state (2026-12-11)

**Character → Hero stats** (`CharacterPlanned`) used to open with one bare dim line over four dashed rows. It now shows a
calm inset (`CharacterStatsEmptyState`) under the card title: a dimmed account icon (`CharacterStatsEmptyIcon`), the
wrapped title **No hero stats yet** (`CharacterStatsEmptyTitle`) and the hint *Level, Might, Guard and Renown will appear here
once the server shares hero stats.* (`CharacterStatsEmptyHint`). Same look as the
[Bank empty state](#bank-empty-state-2026-12-11). The four planned rows (`CharacterStat_*`) are unchanged.

- **Read-only.** No buttons, no new request; **Refresh character** is still the only read on the panel. The server has
  no hero route, so the inset always shows.
- **Fallback.** Built in its own `try/catch` (a half-built inset is freed). `FillStatsEmptyState` shows it only while
  the box, title and hint are all valid, and hides it on any failure. Whenever the inset is not drawn, the plain line
  (`CharacterStatsNote`: *Preview · Values will appear when the server provides hero stats.*) shows exactly as before.
- **Self-check.** `ShellCheck.Character` checks the inset (title, hint, `Chip`, no buttons, plain line hidden, rows
  visible, nothing sent), then removes it (`SetStatsEmptyStateForCheck(null)`) and checks the plain line returns,
  **Refresh character** works, **Build farm** stays disabled and nothing is sent, then puts the inset back. The visual
  pass measures the inset in both styles (`SHELL CHECK ok 1405/1405`, `0` server errors).

## Living hero portrait

`HeroPortrait.cs` draws the Character portrait in a 150×180 opaque gold-rimmed well: an armoured bust with a gold
circlet in front of a swallowtail banner.

| Part | Motion |
|---|---|
| Chest and shoulders | A shallow breath on a six-second cycle with a steady face |
| Cloak and banner | A gentle sway and a softly fading fold on the banner |
| Circlet | A faint glint passes along the band |
| Eyes | An occasional smooth blink |

The banner colour comes from the confirmed crest (sun, moon, wolf and oak have set colours; other crests get a stable
colour). Before a confirmed read it is a neutral grey-blue. Snowy night adds two faint flakes near the edges. The
portrait redraws at most 30 times per second and pauses while Character is hidden. The self-check holds the armour
mark to 4.5:1 against the well in both styles.

## Living character icons

`CharacterIcon.cs` draws one icon per Character identity card in a 58 px opaque gold-rimmed well
(`CharacterPanel.IconEdge`), the same well as the resource and skill icons.

| Card | Icon | Motion |
|---|---|---|
| Account | A silver helmed figure with a red plume | The shoulders rise slightly and the plume sways gently |
| Motto | An open parchment scroll | Two ink lines stay visible while a third writes and fades beside a dipping quill |
| Crest | A heater shield with a silver rim and an ivory star | The star stays nearly upright and a faint glint crosses the top of the shield |

The shield uses a darker shade of the confirmed crest colour from `HeroPortrait.BannerFor` to keep the star readable.
Before a confirmed read the shield is neutral grey-blue. Snowy night adds two faint flakes near the edges. When a fresh confirmed
`GET /me` changes a card's value, that icon's rim glows green for 1.15 seconds (`CharacterIcon.Pulse`, driven by
`ProfileTrend`). The first confirmed check, pending, refused and failed reads, and plain redraws never light it, and
leaving Character clears it. Icons redraw at most 30 times per second and pause while Character is hidden. The
self-check holds the silver and parchment to 4.5:1 against the well, and the visor, ink and star to 3:1 against their surrounding colours in both styles.

## Living zone icons

`ZoneIcon.cs` draws each Combat zone card's icon in the same opaque 64 px gold-rimmed well as the skill icons.

| Zone | Icon | Motion |
|---|---|---|
| Forest | A bright pine beside a campfire | The pine sways gently above a steady flame and dim ember |
| Mountain pass | A snow-capped peak with a dark switchback trail | A faint cloud drifts behind the peak and a dim glint crosses the snow |

Snowy night adds one faint flake near each well's edge. Icons redraw at most 30 times per second and pause while
Combat is hidden. The self-check holds the pine green and the snow cap to 4.5:1 against the well. It holds the flame against the well and the trail against the rock to 3:1 in both styles.

## Living combat icons

`CombatIcon.cs` draws one icon per Combat fight card in a 56 px opaque gold-rimmed well (`CombatPanel.FightIconEdge`),
the same well as the zone and skill icons.

| Fight | Icon | Motion |
|---|---|---|
| Training duel | An upright steel sword with a gold guard and pommel | The sword tilts slightly and catches an occasional dim glint |
| Hold defence | A round steel shield with gold rivets and a bronze-ringed gold boss | The boss expands slightly and catches a soft highlight |
| Banner raid | An ivory swallowtail banner with a red chevron on a pole with a gold finial | The cloth ripples gently toward its free edge |

Snowy night adds two faint flakes near the edges of the well. Icons redraw at most 30 times per second and pause
while Combat is hidden. They are purely visual and send nothing. The self-check holds the steel (sword, shield) and
ivory (banner) marks to 4.5:1 against the well, and the sword guard, shield boss ring and banner chevron to 3:1
against what they sit on, in both styles.

## Living ledger icons

`LedgerIcon.cs` draws one icon on each Bank ledger card, in a 46 px opaque gold-rimmed well like the other icons. The
icon follows the entry type, which `LedgerView.Entry` reads from the confirmed listing.

| Type | When | Icon | Motion |
|---|---|---|---|
| Listing | An open listing (yours or another player's) | A cream price tag on a gold nail, with an ink price | The tag swings gently |
| Sale | Your lot sold | A short stack of gold coins | A coin eases onto the stack with a faint glint |
| Purchase | You bought a lot | A tied burlap sack | The sack settles slightly as a dim gold coin arcs away |
| Market sale | Two other players traded | Silver scales with a gold weight and a cream bundle | The beam tips slowly |
| Withdrawal | A listing was withdrawn | A crossed-out cream note beside a gold slot | The note slides gently and the ink cross stays visible |

The practice exchange records only listings, so there are no deposit or interest icons. Each entry's id staggers its
loop, the same way every run, so neighbouring cards do not move in step. Snowy night adds one faint flake near the
well's edge. Icons redraw at most 30 times per second, pause while Bank is hidden and send no requests. The
self-check holds each icon's main mark (cream, gold, burlap or silver) to 4.5:1 against the well and its detail (ink,
coin edge, cord or gold weight) to 3:1 against what it sits on, in both styles.

### Bank empty state (2026-12-11)

When **Recent listings** has no cards, it shows a calm inset (`BankEmptyState`) instead of one bare line: a dimmed
listing icon (`BankEmptyIcon`), a short title (`BankEmptyTitle`) and the hint (`BankEmptyHint`).

| State | Title | Hint |
|---|---|---|
| before any confirmed read | **No listings read yet** | *Confirmed listings appear here after a refresh.* |
| guest refused (`403`) | **Listings unavailable** | *Listings are unavailable for a guest account.* |
| confirmed, no listings | **No recent listings** | *No recent listings in the confirmed ledger.* |

- **Read-only.** No buttons, no new request; **Refresh ledger** is still the only read. The inset hides as soon as a
  confirmed read has cards.
- **Fallback.** Built in its own `try/catch` (a half-built inset is freed) with `BankEmptyTitle` word-wrapped; `FillEmptyState` requires all three inset nodes to be valid (normalizing `title ?? ""` and `hint ?? ""`) and hides `_emptyBox` on failure so the plain `BankEmpty` line stands in cleanly without ever showing both at once.
- **Self-check.** `ShellCheck.Bank` checks the inset before a read and after the guest refusal (title, hint, no
  buttons, plain line hidden), then removes it (`SetEmptyStateForCheck(null)`) and checks the plain line returns with
  its old text and **Refresh ledger** still works (`SHELL CHECK ok 1388/1388`, `0` server errors).

## Living roster icons

`RosterIcon.cs` draws one icon on each Guild roster card, in a 52 px opaque gold-rimmed well.

| Role | Icon | Motion |
|---|---|---|
| Leader | Gold crown with three ruby jewels | Bobs slightly while a faint glint moves below the jewels |
| Officer | Silver-rimmed blue shield with a steady silver star | A faint sheen crosses the field behind the star |
| Member | Crimson swallowtail pennant with a cream chevron on a cream pole | A shallow ripple moves across the cloth |
| Recruit | Quill over a parchment strip with one printed line | The quill signs and lifts back to the start as the signature fades |

The main marks (gold crown, silver rim, cream pole, parchment) and the details (ruby, star, crimson cloth, ink) use
fixed colours that read on Day's dusk-brown cards and Snowy night's slate cards alike. Each icon's loop is staggered
by the signed-in account ID (from the login token) plus the card ID, the same way every run. Snowy night adds one
faint flake near the well's edge. Icons redraw at most 30 times per second, pause while Guild is hidden and send no
requests. The self-check holds each main mark to 4.5:1 against the well and each detail to 3:1 against what it sits
on, in both styles.

## Living quest icons

`QuestIcon.cs` draws one icon on each Quests card, in a 52 px opaque gold-rimmed well. The motif follows the quest type.

| Motif | Card | Motion |
|---|---|---|
| Scroll | First Steps | Parchment unrolls slightly between wooden rollers while a third ink line writes and fades; a wax seal glints |
| Banner | Daily Muster | A cream pennant with a dark ink chevron ripples on a gold-tipped pole; a tinted trim runs along its foot |
| Chest | Supply Cache | A wood chest with a clear gold lock, a shallow lid lift and a faint glint |
| Sword | Wolf Bounty | A silver blade with a dark fuller barely bobs while a faint glint slides down its edge |
| Map | The Old Roads | The visible dashed route darkens toward a steady red destination |
| Crown | The Second Crown | A faint gleam sweeps a gold crown with a dark band line and tinted jewels |

Parchment, gold, silver and the dark details stay the same in every style; the card's tint colours only seals, trims,
the X and jewels. Each icon's loop is staggered by the signed-in account ID (from the login token) plus the card ID,
the same way every run. Snowy night adds one faint flake near the well's edge. Icons redraw at most 30 times per
second, pause while Quests is hidden and send no requests. The self-check holds each key mark to 4.5:1 against the
well and each dark detail to 3:1 against the key mark it sits on, in both styles.

## Living event omens

`EventOmen.cs` draws one omen on each Events card, in a 52 px opaque gold-rimmed well.

| Event | Omen | Motion |
|---|---|---|
| Gathering Storm | Pale cloud over a steady yellow lightning bolt | The cloud drifts and faint rain falls beside the bolt |
| Harvest Festival | Gold flame with a cream core in a bronze brazier | The flame tip sways gently as dim sparks rise and fade |
| Border Raid | Ivory swallowtail war banner with a crimson stripe on a wooden pole | The cloth ripples gently while faint smoke drifts behind |
| Red Comet | Pale-gold comet head with a solid ember tail | The comet glides slowly with a steady tail and two faint stars |
| Golden Harvest | Gold wheat sheaf tied with a dark green band | The grain heads lean gently while faint chaff drifts off |
| Blood Moon | Ivory moon with a deep red shadow inside a faint haze | The shadow drifts a short distance across the moon |

The main mark (cloud, flame, cloth, comet head, wheat or moon) and the accent (bolt, core, stripe, tail, band or
shadow) are always drawn solid in the same colours
in every style. The rain, sparks and smoke fade behind them. Each omen's loop is staggered by the signed-in account ID
(from the login token) plus the event ID. Snowy night adds one faint flake near the well's edge. Omens redraw at most
30 times per second, pause while Events is hidden and send no requests. The self-check holds the main mark to 4.5:1
and the accent to 3:1 against the well. It also checks the raid stripe and blood-moon shadow at 4.5:1 against their
pale marks, and the harvest tie at 3:1 against the wheat, in both styles.

## Living region icons

`RegionIcon.cs` draws one icon on each Map location card, in a 52 px opaque gold-rimmed well.

| Location type | Icon | Motion |
|---|---|---|
| Hold | Pale stone keep with a gate, a framed gold window and a gold pennant | The pennant moves gently and faint smoke rises behind the left tower |
| Forest | Broad green tree on a light wooden trunk | The canopy sways slightly while a dim gold leaf drifts down |
| Hills | Two sage hills with a dark trail across the front hill | Grass tufts sway while a faint cloud and a gliding bird drift across the sky |
| Mountain | Pale rock peak with a snowcap and a dark ridge line before a far slate peak | Faint mist drifts beneath the ridge while a bird circles |
| Coast | Aqua sea beside a sand spit, with a dark-hulled boat under an ivory sail | Dim foam moves across the water and the boat barely bobs |
| Marsh | Pale green pool with dark, notched lily pads and cattail reeds | The ripple eases in and out, the reeds sway and a faint marsh light drifts |

The main mark (stone, canopy, front hill, peak rock, sea or pool) and the accent (pennant and window, trunk, trail,
ridge, hull or lily pads) stay opaque in both styles. Smoke, leaf, cloud, birds, mist, foam, ripple and marsh light
fade. Each icon's loop is staggered by the signed-in account ID (from the login token) plus the location ID. Snowy
night adds one faint flake near the well's edge. Icons redraw at most 30 times per second, pause while Map is hidden
and send no requests. The self-check holds the main mark to 4.5:1 against the well and accents to 4.5:1 against what
they sit on: the well for Hold and Forest, the key mark for Hills, Mountain, Coast and Marsh.

## Living skill icons

`SkillIcon.cs` draws each icon in an opaque well with a gold rim and a silhouette that stays visible through the loop.

| Skill | Motion |
|---|---|
| Farming | A sprout sways and spreads its leaves |
| Woodcutting | A leaf slowly drifts from the tree |
| Mining | A pickaxe eases toward the rock with a faint pair of sparks |
| Fishing | A silver fish makes a slow, shallow leap over gentle ripples and returns with a faint splash |
| Combat | A sword tilts slightly and catches a soft glint |
| Research | An open book slowly turns a page |

In Snowy night two faint flakes fall near the edges of each well. Icons update at most 30 times per second and
pause while the Skills page is hidden. The self-check compares rendered pixels in each main mark against its
well with a 4.5:1 target in both styles.

## Living resource icons

`ResourceIcon.cs` draws one icon per Home resource card and Inventory item card in the same opaque gold-rimmed well as the skill and tech icons.
Home uses a 64 px well (`HomePanel.IconEdge`). Inventory uses 60 px (`InventoryPanel.IconEdge`). When a confirmed
change arrives on Home or Inventory, that icon's rim fades over 1.15 seconds (`ResourceIcon.Pulse`), green for a gain
or amber for spending. Leaving the panel clears the highlight, as does a later confirmed snapshot with no change for
that item.

| Store | Icon | Motion |
|---|---|---|
| Food | Grain sack with wheat | The wheat sways gently and a faint grain drifts down |
| Wood | Timber log | A soft glint crosses the end grain and the sprout sways |
| Stone | Ashlar block | A soft highlight and faint dust pass over the block |
| Gold | Coin over a stack | The coin turns slowly and stays close to face-on so its crown stays visible |
| Banners (Inventory) | Crimson swallowtail pennant with an outlined gold chevron | A shallow ripple and faint fold cross the cloth |
| Relics (Inventory) | Violet reliquary gem on a gold stand | A soft halo fades and a dim gold mote traces a slow orbit |

Resource icons add one faint flake at the edge of each well in Snowy night, redraw at most 30 times per second and
pause while their page is hidden. The main mark stays fully drawn through every loop, and the self-check holds it to 4.5:1
against the well in both styles.

## Living tech icons

`TechIcon.cs` draws one icon per Research card in the same opaque gold-rimmed well as the skill icons.

| Tech | Icon | Motion |
|---|---|---|
| Field Drills | War banner | The cloth and its dark stitching ripple gently |
| Herb Lore | Round flask | The green brew shifts slightly and two faint bubbles rise |
| Tempered Steel | Steel gear | The gear turns slowly with an occasional faint spark |
| Scribes' Ledger | Quill and scroll | Two ink lines stay visible as the quill writes a third, rests and glides back |
| Watch Rota | Lens over a watch map | A brass lens with a dark outline sweeps past a red beacon, with a faint glint |
| Royal Library | Star over a tome | A soft halo pulses around the steady star |

A tech ID that is not mapped in `TechIcon.MotifFor` shows an open book. Tech icons add one faint flake at the edge
of each well in Snowy night, redraw at most 30 times per second and pause while Research is hidden. The main mark
stays fully drawn through every loop, and the self-check holds it to 4.5:1 against the well in both styles.

## First-run welcome

On the very first start (no saved server address, no saved token, no `--server` flag and no `SC_SHELL_SERVER`;
`ShellApp.NeedsWelcome`) the shell opens `WelcomeScreen.cs` instead of sign-in. It is a card on the dusk login scene:

- On the first launch of a fresh profile, a one-time note points to Discord sign-in and **Home → Your hold → Refresh hold**. If a launch override skips the server picker, the note appears on sign-in. If `welcomeNoteSeen` cannot be saved on the device, the note still appears once for the session and the shell continues.
- **Welcome to Second Crown** · *The new desktop client*, then three short lines: your hold lives on a server and this
  client shows it; pick the server to connect to before you sign in; you can change it in Settings.
- **Server**: **Live** (selected, *Recommended*, the shared playtest), **Local** (*Start it first with node server/index.mjs*)
  and **Custom** (shows an address field, `WelcomeCustomUrl`). Clicking the active choice keeps it pressed (`AllowUnpress = false`), and the line under the buttons explains the current choice.
  With Live selected it reads **Live (Oracle) · Recommended…**. No address is shown anywhere on this screen, including
  tooltips: the hint's tooltip says what the server means (`ServerLink.Meaning`) and the buttons read *Live (Oracle): the
  shared playtest server* / *Local: a test server on this PC*.
- **Continue to sign in** (`WelcomeContinue`) saves the address (`ShellApp.ChooseServer`) and opens sign-in on it. The
  sign-in hint then says *chosen on the welcome screen*. A bad custom address shows **Check the server address** and
  saves nothing.
- **Style: Day / Snowy night** in the footer. *Nothing is sent until you sign in*: the screen makes no request.

The session file writes `baseUrl` only once a server was chosen (`ShellSession.ServerChosen`: the welcome screen, Settings,
a sign-in, or a launch flag / `SC_SHELL_SERVER`), so changing the style on the welcome screen does not skip it next time.
To see the welcome screen again, delete `%APPDATA%\Godot\app_userdata\Second Crown Shell\shell_session.json` (or the
`user://` folder Godot shows under **Project → Open User Data Folder**).

## Sign-in

The server has no `/api/auth` route. The shell has three ways in:

- **Sign in** with a pasted game token → `GET /me` with `Authorization: Bearer <token>`.
- **Sign in with Discord** → browser + one-time code → `POST /auth/discord/desktop`. See [Discord sign-in](#discord-sign-in).
- **Play as guest** → `POST /guest?name=…`, which creates a guest account and returns its token.

Errors have a short title and one line saying what to do next. See [Error messages](#error-messages).

Pasting a token signs in through `POST /auth/renew`: the server checks it and hands back a fresh token for the same
account, and the pasted copy stops working (an older server without the route: `GET /me`, and the pasted token is
kept). See [Sign-in lifetime and sign out](#sign-in-lifetime-and-sign-out).

A saved token is checked with `GET /me` at startup. If the server refuses it, the shell clears the saved token
and shows sign-in. Every way in (pasted token, **Play as guest**, **Sign in with Discord**) is saved the same way by
`ShellApp.SignedIn`, so after a Discord sign-in the next launch goes straight to the menu (`ShellApp.StartScreen` →
`Start.Resume`; the sign-in card shows *Checking your saved sign-in…* only while `GET /me` runs). Starting on a different address (launch flag, `SC_SHELL_SERVER`) opens sign-in for that
address. See [Choosing the server](#choosing-the-server).

The token is the identity. Every API call sends it as a Bearer header, and no body names an account.
`user://shell_session.json` holds the server address, token, account name, id and kind, the Day/Night choice and the
clock's time zone. **Sign out** in the top bar or Settings opens the same confirmation. **Stay signed in** is focused by
default. Confirming ends the token on the server, then clears the saved account and token and leaves the server
address and style available next time.

## Sign-in lifetime and sign out

- **One token per account.** Every sign-in issues a fresh token and ends the account's previous one: **Play as guest**,
  **Sign in with Discord** (desktop or web game), and a pasted token (`POST /auth/renew`). So signing in on the desktop
  client signs the web game out, and the reverse. Resuming a saved sign-in at startup (`GET /me`) does not swap it.
- **Expiry.** A token stops working 30 days after its last use (`server/session.mjs`, `TOKEN_TTL_MS`). Each use moves the
  expiry forward (written at most once a day).
- **Sign out** (`ShellApp.SignOutEverywhere`): `POST /auth/logout` with the token, then the token and account are cleared
  from `shell_session.json`. `200` or `401` (already ended) is a clean sign-out with no message. If the server cannot be
  reached, the shell still signs out here and says *Signed out on this device. … did not confirm the sign-in was ended,
  so a copy of the old token may keep working until it expires.*
- **A refused token while signed in, or at startup:** the server answers `401 { reason: "expired" | "unknown" }`. The
  shell clears the session file and opens sign-in with **Please sign in again** and the reason: *…has expired… Sign-ins
  end after 30 days without use.* or *…has ended: it was signed out, or you signed in again on another device or in the
  web game.* A reply that was already on its way when you pressed **Sign out** does not show either message.

## Top-bar clock

`ShellClock.cs` (`ShellClock` chip, `ShellClockLabel`) sits in the top bar between the store chips and the style button. It
shows the current time in **your chosen time zone**, as **HH:mm:ss TAG** (for example **14:05:09 EST**, **11:05:09 PT**,
**19:05:09 UTC**), rewritten once per wall-clock second and at once when you change the zone. It reads this PC's clock
(not the server), so it is not a confirmed value and changes nothing. Styles: `Chip` / `HudValue` (`108` px min width),
`9.4:1` contrast in Day, `10.4:1` in Snowy night.

**Hover** shows server time first: *Server time: 14:05:09 EST (UTC−5, no daylight saving) · Daily resets and server events
run on server time · Showing: … Change it in Settings → Clock.* Server time is always EST, a fixed UTC−5: in summer it is
one hour behind New York wall time, but it never shows EDT under an EST label.

**Pick a zone:** **Settings → Clock → Time zone** (`SettingsTimeZone`, an `OptionButton`). Choices (`ClockZones.All`):
EST · server time (default), UTC, This PC's time zone, US Eastern / Central / Mountain / Pacific, Brazil (São Paulo),
UK (London), Central Europe (Berlin, Paris), India (Kolkata), Japan (Tokyo), Australia East (Sydney). Named zones follow
daylight saving (looked up by IANA id, then Windows id, falling back to standard time). The choice is saved as
`timeZone` in `user://shell_session.json`; a missing value means EST, and an unrecognized saved value falls back to EST with a short notice in **Settings → Clock**.

## Player controls

**Settings → Player controls** (`SettingsControls` card, below Style; catalog in `PlayerOptions.cs`) holds the three
player controls. All three are saved in `user://shell_session.json` and come back on the next start. None sends a
request or changes game state.

| Control | Node | What it does | Saved as |
|---|---|---|---|
| **Volume** | `SettingsVolume` (slider 0–100, step 1) + `SettingsVolumeValue` (e.g. **80%**) | Sets the volume of all [shell sounds](#sound) at once. **100%** is full, **0%** is silent. | `volume` (default 80, clamped to 0–100) |
| **Language** | `SettingsLanguage` | **English**, **Spanish (soon)**, **French (soon)**. The choice is saved, but **translation is not wired yet**: the shell stays in English and the note under the card says so. | `language` (`en` / `es` / `fr`, default `en`) |
| **Window mode** | `SettingsWindowMode` | **Windowed**, **Fullscreen** (Godot exclusive fullscreen) or **Borderless** (Godot's non-exclusive fullscreen window: fills the screen with no title bar). Switches the real window at once and is applied again at every start. | `windowMode` (`windowed` / `fullscreen` / `borderless`, default `windowed`) |

An unrecognized saved language or window mode falls back to English / Windowed and shows a short warning note in **Settings → Player controls** until you pick a new one; an out-of-range volume is clamped.
`ShellApp.SetVolume`, `SetLanguage` and `SetWindowMode` save; `SetVolume` also sets the sound (`ShellAudio.SetVolume`) and only `SetWindowMode` touches the window
(`PlayerOptions.ApplyWindowMode`, skipped in headless runs).

Weather stays **system-controlled**: there is no weather control here or anywhere else, and the self-check fails if a
Settings control mentions weather. The time zone above and the Day / Snowy night style are other display choices saved
on this device.

## Sound

`ShellAudio` (node `Audio` under the app root) is the **audio foundation**. More layers and effects can be added here later.

| Sound | Player | What it is | When it plays |
|---|---|---|---|
| **Ambient** | `AmbientPlayer` | A 6-second seamless loop: soft wind that swells and settles, over a quiet low drone. | On outdoor scenes (welcome, sign-in, Home, Inventory, Events, Map, Skills, Combat). On indoor scenes (Research, Quests, Bank, Guild, Character, Settings) it fades out over 1.2 s and pauses; it fades back in outdoors. |
| **Map water** | `MapWaterPlayer` | A quieter 6-second loop of gentle water. | Only while Map / Board is open. |
| **Click** | `ClickPlayer` | A 50 ms soft wooden tick. | Every button press. |
| **Train** | `TrainPlayer` | Two quick metallic clinks. | Ready for when a unit is queued. |
| **Build** | `BuildPlayer` | Two low knocks. | Ready for when construction or an upgrade starts. |
| **War** | `WarPlayer` | A short, low horn. | Ready for a declaration of war or the start of a march. |

The shell's hold summary and combat previews do not offer those commands yet. The self-check exercises the one-shots
through `ShellAudio.PlayAction`. Future action handlers can call it once the corresponding action is accepted.

All streams are **generated in code** as 16-bit mono 22,050 Hz `AudioStreamWav` resources when the shell starts.

**Settings → Volume** scales each player's base gain by volume / 100. **0%** silences the loops and skips the
one-shots. The shell saves the volume in `user://shell_session.json` and applies it before the first screen.
If any of the six sound streams fails to load or audio fails to start, `ShellAudio`
marks itself `Unavailable`, skips playback without crashing, and **Settings → Player controls** shows a short muted note
(`SettingsVolumeNote` / `ShellAudio.MissingNote`).

## Error messages

Sign-in and the welcome screen show a friendly title above a one-line next step (`ShellErrors.cs`). The reply's cause is
`ApiResult.Problem` (`ApiProblem`); it only picks the wording and never changes the outcome, a retry or the token.

| Title | When | Message (short) |
| --- | --- | --- |
| **Check the server address** | the address is not http(s) | *That doesn't look like a server address. Try http://localhost:8787, or pick Local or Live.* Nothing is sent. |
| **Can't reach the server** | no connection | Local: *…Start it with node server/index.mjs, or pick Live.* Others: *…Check your internet connection and try again.* |
| **Server is slow to answer** | no reply in 8 s | *…took longer than 8 s to answer. It may be busy or restarting — try again in a moment.* |
| **Token not accepted** | `401` on sign-in | *…didn't accept that token. Copy a fresh game token from that server, or play as a guest.* |
| **Token not accepted** | `401` on a pasted token the server calls expired | *That token has expired on … Sign in with Discord, copy a fresh game token, or play as a guest.* |
| **Please sign in again** | a saved or in-use token stopped working | expired: *…has expired on … Sign-ins end after 30 days without use.* ended: *…has ended: it was signed out, or you signed in again on another device or in the web game.* |
| **Server unavailable** | **Sign out** could not reach the server | *Signed out on this device. … did not confirm the sign-in was ended…* |
| **Discord isn't available here** | `501` (no Discord keys) or an older server without the desktop route | *Discord sign-in isn't set up on … Pick Live, paste a game token, or play as a guest.* |
| **Code didn't work** | `400` from `POST /auth/discord/desktop` | *That code didn't work. Codes work once and expire quickly — press Sign in with Discord to get a new one.* |
| **Server had a problem** | a `5xx` | the server's own error, or *…had a temporary problem (HTTP 5xx). Try again shortly.* |
| **Not a Second Crown reply** | a redirect, missing route or web page | *…returned a web page instead of a game reply… Check the address (leave /api off).* |
| **Not signed in** | another refusal (empty token, daily guest cap) | the server's or shell's reason |

Panels inside the menu keep their **Server unavailable: …** status line, with the same friendlier wording after it.

## Discord sign-in

The login card has **Sign in with Discord** (`LoginDiscord`) between the token and guest rows. The flow:

1. **Sign in with Discord** opens `<server>/auth/discord/desktop` in your default browser (`OS.ShellOpen`). The
   shell sends no request itself. A **code** field (`LoginDiscordCode`) and **Use code** (`LoginDiscordSubmit`)
   appear under the button with a server-labelled hint (`LoginDiscordHint`, naming Local / Live / Custom). If no
   browser opens, the hint gives the address to open. Switching between **Local** and **Live** presets clears and
   hides any open code field and hint so a code from one server is not submitted to another.
   A calm step line (`LoginDiscordStep`) under the button says what comes next: **Step 1 of 2** (open Discord), **Step 2 of 2** (approve, then type the code), **Checking your code…**, and a retry hint after a wrong code. If `LoginDiscordStep` cannot be shown, the sign-in flow continues normally without it.
2. The server makes a login nonce and sends the browser to Discord with the **same** Discord application and
   redirect URI the web client uses (`DISCORD_CLIENT_ID`, `DISCORD_REDIRECT`). No new Discord application or redirect
   is needed. The flow does **not** need the exact browser session that started it (since 2026-12-04): the callback
   accepts a server-made desktop nonce without the `sc_login` cookie, so it works when the shell opens the server on
   one address and Discord returns on another, or in a private window. The nonce still works once and expires after
   10 minutes; a used or old one shows *This Discord sign-in link is too old or was already used…* (`Cache-Control: no-store`).
   If you cancel on Discord or no code returns, the callback shows *Discord sign-in was cancelled or did not return a code.
   Press Sign in with Discord in the desktop client to try again.* (`400`, `Cache-Control: no-store`).
3. After you approve, Discord returns to `/auth/discord/callback`. For a login the desktop started, the page shows a
   one-time code such as `K7QF-2M9X` instead of sending you to the web game. **Nothing is written yet.**
4. Type the code (any case; spaces and the dash are optional) and press **Use code** (or Enter). Submitting an empty
   code keeps focus in the code field. The shell sends `POST /auth/discord/desktop` with `{ "code": "K7QF-2M9X" }`.
   The server writes (or refreshes) the `discord_<id>` account and returns `{ id, token, name, kind: "discord" }`.
   The web game and the desktop client share one account, but every Discord sign-in issues a fresh token and ends the
   previous one (see [Sign-in lifetime and sign out](#sign-in-lifetime-and-sign-out)). From here the login token is the
   identity, as for any sign-in.

Codes work once and expire after 5 minutes; a pending browser login expires after 10. A wrong, used or expired code is
**Not signed in** with *That sign-in code is not valid or has expired…* (`400`); 10 wrong codes from one address in
10 minutes get `429`. An older server without the route (`404` or HTML web-page reply) is **Server unavailable**
(*does not support desktop Discord sign-in yet. Copy a game token from the web game, or play as a guest.*); one without
Discord configured (`501`) says *Discord sign-in is not set up on this server. Switch to Live, paste a game token, or
play as a guest.* Pending logins and codes live in server memory only: a server restart means pressing **Sign in with
Discord** again.

The self-check confirms **Sign in with Discord** and the code-entry row are readable in both **Day** and **Snowy night**,
that a wrong code shows the error panel and does not sign in, and that **Discord sign-in** is **Ready** (**All 8 ready**)
in **Multiplayer readiness**.

## Test panels

- **Home** shows four resource cards (Food, Wood, Stone, Gold) and the time the server confirmed their balances.
  Each card shows the store name, a line saying what it is for, the amount in an **In store** inset and the signed difference between the two latest confirmed updates. Gains appear in
  green and spending in amber. Confirmed Research debits also appear on the cards. **Refresh stores** below the
  cards or in the footer sends the login Bearer token on read-only `POST /api/research/fetch`. The cards keep
  their amounts, changes and last confirmation time while the request runs or if it fails. Home shows a pending message beside the button, the footer shows the request outcome, and
  Home explains when the account has no server stores yet. `/api/guild/fetch` can mark defender notices as read.
  Under the stores, the **Your hold** card shows your saved hold (name, prestige, resources, buildings) from
  read-only `GET /hold/summary`; press **Refresh hold** to read it. See [Your hold summary](#your-hold-summary).
- **Research** opens with a **Research desk**: **Last confirmed at**, how many of the six techs are complete, the
  active tech, and a green **Refresh research** button (the footer button reads the same). Both send the login Bearer
  token on read-only `POST /api/research/fetch`. The desk shows **Refreshing research…** in a separate inset.
  An error there gives the reason for a refusal or outage. The last confirmed research and balances remain visible
  while a read is pending or fails. A newer confirmed snapshot clears the refresh error.
  Below, the six techs from `godot/core/Game.Core/research.json` (embedded at build time) form a three-column grid.
  Each card has a living icon, a gold name, a type chip (**Drill**, **Herbal**, **Smithing**, **Scholar**, **Watch**,
  **Lore**), a one-line description, **Bonus · …**, requirements, a dark inset with **Cost** (or **Paid**) and the
  duration in bright text, and a wrapping status badge beside **Start** or **Claim**. Type chips and descriptions are fixed shell text.
  Click or **Tab** to a card for details on the right and the same action in the footer. **Start** is disabled
  when the latest confirmed balances are missing or short. Use **Refresh** after the account's stores change.
  **Start** and **Claim** send the login Bearer token to `POST /api/research/start` and `POST /api/research/claim`.
  The actions are disabled while waiting. The cost becomes **Paid** after a confirmed debit. The countdown uses
  server time plus elapsed time on the device and can enable **Claim**. **Complete** requires the server to confirm
  the claim. A refusal or outage keeps the last confirmed progress and explains the error in the footer.
- **Bank** reads the practice vault (Gold, Iron, Banners, Relics) and up to 60 ledger cards in a two-column grid,
  newest first. Each card shows a living ledger icon, a gold title with the entry type and item (**Listing**,
  **Sale**, **Purchase**, **Market sale** or **Withdrawal**, e.g. **Sale · Iron**), an **Open**, **Sold** or
  **Withdrawn** badge, a short amount in a dark inset, the entry text (bright when it involves you) and a
  **First seen** time. The panel's **Refresh ledger** button sits beside **Last confirmed at**. Both refresh
  buttons send read-only `GET /auction` with the login Bearer token. A complete HTTP 200 reply for that account,
  stamped with the server's HTTP `Date`, confirms the view. Pending and failed reads keep the last confirmed
  balances, cards and confirmation time visible. A confirmed change keeps the existing nodes and animation for unchanged entries.
  **First seen** is the time of the first confirmed read of the displayed listing state.
- Sign in with a game token from a Discord-linked account to access the practice ledger. A guest's refresh gets
  a 403 with the reason below the vault balances. An enrolled account gets balances. A 401 returns to sign-in.
- **Inventory** under **Hold** shows six item cards in a three-column grid. Food, Wood, Stone and Gold use
  **Store** badges. Banners and Relics use **Vault** badges. Each card shows a living icon, a short description of
  the item, and a dark inset with the confirmed amount and the signed change between the two latest confirmed
  snapshots. A confirmed change briefly lights that icon's rim. **Refresh inventory**
  in the panel or footer sends the login Bearer token on read-only `POST /api/research/fetch`, then read-only
  `GET /auction`. The cards keep their previous values until both requests finish. The shell applies each confirmed
  reply to its shared view, so Inventory, Home and Bank see the same balances. A failed reply leaves that source's
  previous snapshot and time visible. The message beside the refresh button shows progress or an incomplete read.
  The footer reports separate Store and Vault outcomes. Guest vault cards say
  **Requires Discord**. A 401 returns to sign-in before either result is published.
- **Combat** opens with **Account check** and **Last confirmed sign-in**. **Check sign-in** on the card or in the
  footer sends read-only `GET /me` with the login Bearer token. An HTTP 200 reply for the same account with the
  server's HTTP `Date` updates the sign-in time. Pending or failed checks keep the last confirmation. A 401 returns
  to sign-in. **Preview** switches between Forest and Mountain pass scenery during the current session and sends
  no request. The active card has a gold frame and reads **Previewing**. **Training duel**, **Hold defence** and
  **Banner raid** are marked **Soon** until combat routes exist.
- **Character** under **Training** opens with a portrait, the confirmed name, a title from the account type and crest,
  and one **Last confirmed profile check** time. **Account**, **Motto** and **Crest** each show a living icon and a dark
  inset with the value and the result of the last check. A confirmed change lights that card's icon rim green.
  **Refresh character** in the panel or footer sends the login Bearer token on
  read-only `GET /me`. It applies a dated HTTP 200 reply for the same account ID with a nonblank name and type.
  Motto and crest must be strings when present. Pending or failed reads leave the profile and portrait banner as
  last confirmed and show separate feedback. A 401 returns to sign-in. Level, Might, Guard and Renown are marked as a stats preview.
- **Skills** under **Training** has six previews for Farming, Woodcutting, Mining, Fishing, Combat and Research.
  Each shows a living icon and an inset with **Level —**, **— XP**, a wider empty track and **XP unavailable**.
  **Check sign-in** in the panel or footer sends the login Bearer token on read-only `GET /me`. A dated HTTP 200
  reply for the same account updates **Last confirmed sign-in**. Pending or failed reads keep that time visible,
  and a 401 returns to sign-in. The skill previews stay fixed until the server provides progress.
- **Guild** opens with **Account check**, then **Guild roster** (see [Guild roster list](#guild-roster-list)), followed by a **Roster preview** of Leader, Officer, Member and Recruit.
  Each role has a living icon and a short description in a dark inset. **Check sign-in** in the panel or footer sends
  the login Bearer token on read-only `GET /me`. HTTP 200 with the same account ID, a nonblank name and the server's
  HTTP `Date` confirms the account line. Pending reads and outages preserve the previous confirmation, and a 401
  returns to sign-in. Treasury and Halls remain planned. **Load roster** reads the member list from read-only
  `GET /guild`; `/api/guild/fetch` is not used because it can settle raids and mark defender notices read.
- **Quests** under **Realm** opens with a **Quest log**: **Last confirmed at**, **Signed in as …** and a green
  **Refresh quests** button. Below it the **Quest board** shows six preview cards (**First Steps**, **Daily Muster**,
  **Supply Cache**, **Wolf Bounty**, **The Old Roads**, **The Second Crown**), each with a living quest icon, a gold
  title and type chip above a full-width description and dark goal inset. **Refresh quests** in the log or footer
  sends the login Bearer token on read-only `GET /me`. HTTP 200 with the same account ID, a nonblank name and the
  server's HTTP `Date` confirms the log and moves each status line from **Account unconfirmed** to **Preview only**.
  Pending and failed reads show separate feedback and retain the last confirmed name and time. A confirmed retry
  clears the feedback, and a 401 returns to sign-in. Quest progress is unavailable.
- **Events** under **Realm** (Hold courtyard backdrop) opens with an **Event log**: **Last confirmed at**,
  **Signed in as …** and a green **Refresh events** button. Below it the **Event board** shows six preview cards
  (**Gathering Storm**, **Harvest Festival**, **Border Raid**, **Red Comet**, **Golden Harvest**, **Blood Moon**), each
  with a living omen, a gold title and type chip above a description, an **Example timing** inset and a status line.
  **Refresh events** in the log or footer sends the login Bearer token on read-only `GET /me`. HTTP 200 with the same
  account ID, a nonblank name and the server's HTTP `Date` confirms the log and moves each status line from
  **Account unconfirmed** to **Preview only**. The pending status reads **Checking your account…**. Pending and failed
  reads retain the last confirmed name and time. A confirmed retry clears the feedback, and a 401 returns to sign-in.
  Live events are unavailable, and the cards show fixed timing examples.
- **Map** under **Realm** (forest backdrop) opens with a **Survey log** above a **Realm atlas** of six preview
  location cards (**The Hold**, **Greenwood**, **Barrow Hills**, **Greyspire**, **Saltmere Coast**, **Mirefen**),
  each with a living map icon, a gold title and type chip above a description, a **Location features** inset and a status
  line. **Refresh map** in the log or footer sends the login Bearer token on read-only `GET /me`. HTTP 200 with the
  same account ID, a nonblank name and the server's HTTP `Date` updates **Account confirmed at** and moves each status line from
  **Account unconfirmed** to **Preview only**. The pending status reads **Checking your account…**. Pending and failed
  reads retain the last confirmed name and time. A confirmed retry clears the feedback, and a 401 returns to sign-in.
  Region travel and scouting are unavailable; live regions await a server map route. Below the log, the
  **Board presence** inset's **Check board** reads your place on the standings board through read-only `GET /board`
  (see [Board presence indicator](#board-presence-indicator)).
- **Settings** (sidebar, or the gear `SettingsGear` in the top bar) shows the account name, type and ID, a **Discord** row
  (**Signed in with Discord**, or *Not signed in with Discord · sign out, then choose Sign in with Discord*), the
  signed-in server address and last account confirmation, with **Check sign-in** and **Sign out**. Under **Style**, the
  **Server** card (`SettingsServerCard`) says *Connected to Local · http://…* and has **Local** / **Live** / **Custom**.
  Picking another server only previews it: a row says *Switching to the live server signs you out here. Your account and
  progress stay on the local server.* with **Switch and sign in** and **Cancel**. **Switch and sign in** signs out, saves
  the new address and opens sign-in for it (`ShellApp.SwitchServer`); nothing is sent. A bad custom address is caught
  in a themed `SettingsServerErrorBox` under the field (and the switch row explains *Fix the server address above to enable switching.* while **Switch and sign in** stays disabled). Opening Settings sends no request.
  The time comes from sign-in or a later check. **Check sign-in** in either card or the footer sends the login
  Bearer token on read-only `GET /me`. An HTTP 200 reply for the same account ID with a name, type and server `Date`
  updates the summary. Pending, failed or incomplete reads keep the previous summary visible. A 401 returns to sign-in.
  The **Day** and **Snowy night** buttons save your chosen style on this device and send no request. The active button
  has a gold outline and reads **Day · active** or **Snowy night · active**, and a calm note under them names the current style
  (*Current style: Day — warm dusk-brown panels.* or *Current style: Snowy night — night-slate panels with falling snow.*),
  fading softly back in when you switch (if `StyleCurrentNote` cannot be shown, the **Day** / **Snowy night** switcher continues normally without it); the **Style:** toggle's tooltip names the current style and the next one. The **Account confirmed at** row shows the
  server time, with progress and failure feedback on a separate line.
- One request runs at a time. The shell accepts valid, persisted snapshots. A Start reply must confirm the selected
  tech and its post-cost balances. A Claim reply must confirm the selected unlock. Refusals, outages and incomplete
  replies keep the last confirmed view and show why in the footer. A 401 returns you to sign-in.

## Self-check

Open PowerShell in the repo and start Node with a fresh temporary data folder.

```powershell
$env:DATA_DIR = Join-Path $env:TEMP ("sc-shell-check-" + [guid]::NewGuid().ToString("N"))
$env:PORT = "8799"
node server/index.mjs
```

In a second PowerShell window in the repo, build and run the shell with your Godot console executable.

```powershell
dotnet build godot/shell/SecondCrownShell.csproj
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/shell --resolution 1280x720 -- --shell-check=http://localhost:8799
```

It starts with the [welcome screen](#first-run-welcome): that it shows only with no saved server, token, flag or
`SC_SHELL_SERVER`; that saving only the style keeps it; Live is preselected and stays pressed when clicked again (`AllowUnpress = false`); Local explains how to start the server; a bad
custom address shows **Check the server address** and saves nothing; the card and error box read well in both Day and Snowy night;
and **Continue to sign in** saves the server and opens sign-in on it without a request; the Live hint reads **Live (Oracle)**
with no address in the hint, its tooltip or the Live button's tooltip; pressing Live on sign-in fills `live` and the hint never previews the IP. After the guest sign-in it checks that an invalid saved token on startup is cleared and returns to sign-in with **Please sign in again**, and that a real Discord sign-in saves its token and reuses it on launch. a Discord sign-in is saved like a pasted
token and reused on launch (a real `GET /me`), that the top-bar badge reads **Live (Oracle)** for the live address with no raw IP in its label or tooltip, and Home's account line, multiplayer line and tooltip have none either (a
hidden throwaway menu; nothing is sent to the live server), and that the **top-bar clock** defaults to EST, reads well in
both styles, ticks every second, shows the selected zone at once (US Pacific → **PT**, then UTC picked in **Settings → Clock**), saves the choice, and its hover text starts with EST server time; after sign out it checks the next launch opens sign-in. For sign-in safety it checks that a pasted token is swapped for a fresh one (`POST /auth/renew`) and the pasted copy is refused, that **Sign out** ends the token on the server (`POST /auth/logout`, then `GET /me` with it is `401`) without showing an error, and, against a disposable loopback socket, an expired saved token at startup, a token expired or ended while the menu is open, and a Sign out the server cannot confirm (each clears `shell_session.json` and shows its message); plus that **Live** is the HTTPS setting and the old plain-HTTP address still counts as Live and carries a saved sign-in over. It checks the friendly
[error titles](#error-messages) for a bad address, a dead local server, a wrong token, a wrong Discord code (Discord not
set up, or a bad code), loopback `501` / `400` / `404` Discord replies, a `5xx`, and a server that never answers (8 s
timeout). In Settings it opens the panel from the top-bar gear, checks the guest's Discord row, previews Live and a bad
Custom address in the Server card (nothing sent or saved, `SettingsServerCard` / `SettingsServerErrorBox` / `SettingsServerSwitchRow` readable in both Day and Snowy night), and finally uses **Switch and sign
in** to check that it signs out, saves the new server and opens sign-in on it.

The windowed check captures every background in both styles after the scene fade settles. It checks panel, multiplayer-chip, and server-badge contrast
of at least 7:1, enabled button labels of at least 4.5:1, and the motion redraw cap. It also checks preset toggles, shorthand preview, loopback HTML / 302 / plain-text / 502 / board `401` and dated HTML error handling, wrong-token and
connection errors, guest and saved-token sign-in, and that the multiplayer status line updates only on confirmed replies (staying unchanged while pending or refused). For Home it checks pending reads, confirmed Stone gains and
spending, rim clearing when Home is hidden, equal-timestamp replies, and a footer refresh outage. For the **Your hold**
card it checks that it is unread until **Refresh hold**, that one press sends one `GET /hold/summary` and keeps the card
while pending, **No saved hold yet** for the fresh guest, the real summary after a disposable loopback `PUT /save`
(name, prestige, resources, buildings), outage retention, contrast in Day and Snowy night, odd replies, and that after
sign-out the card is gone and the view gives **Sign in to see your hold**. It measures the
card, balance inset and icon contrast and the icon redraw cap in both styles.
For Inventory it checks that the shared Gold balance waits through both requests, then updates even if the guest
vault is refused. It checks confirmation times, pending and incomplete feedback, the confirmed Gold rim highlight,
and the six cards, balance insets and icon contrast in both styles.
The optional Discord-linked account also checks that a failed refresh retains confirmed vault cards.
For Research it checks each card's type chip, description, bonus, cost inset and badge. It uses **Refresh research**
to confirm a real balance change and checks that the cards and shared stores wait for that reply. A footer Refresh
tests outage retention. It checks missing and short stores, the confirmed cost of Field Drills, an early refusal and
a retry after the 30-second server timer. It scrolls every tech card into view to sample the card, insets, icon marks
and key icon details in both styles. It also samples the desk and error inset and checks the icon redraw cap.
For Combat it checks that Preview sends zero requests,
including during a pending account check. It verifies outage retention, account ID and server `Date` validation,
and that zone descriptions and fight availability stay fixed. It measures zone and fight cards, insets and icon
details in both styles and checks their redraw limits.
For Character it checks the unconfirmed first view, reply validation, a profile edit on the disposable Node account,
and pending and outage retention. It checks that only the confirmed Motto and Crest edits light their rims and that
leaving the panel clears them. It verifies card, inset, icon detail and portrait contrast and redraws in both styles,
and scrolls to the stats preview before measuring it.
For Skills it checks both sign-in controls, outage retention and that the six XP previews stay fixed. It measures
the inset, track outline and labels alongside card and icon contrast in both styles. For Guild
it checks both sign-in controls, confirmed timestamps, the `GuildPresenceInset` contrast (`Day` and `Snowy night`),
Home's **Multiplayer** tooltip update, `online > members` fallback, and role-card retention through refresh, outage and reopening.
It measures the cards, insets and icon details and their redraw cap in both styles. For Quests it checks both
**Refresh quests** controls, retention during pending and failed reads, and a confirmed retry that advances the
server time and clears the error. It brings each card into view and measures the card, goal inset, icon marks and
the map destination in both styles, alongside the outage feedback and redraw cap. For Events it checks both
**Refresh events** controls, retention during pending and failed reads, and a style switch during a confirmed retry.
It measures the six cards, timing insets, omen marks and details, outage feedback and redraw cap in both styles.
For Map it checks the first view, both **Refresh map** controls, that **Refresh map** sends no board read, that
**Check board** sends one `GET /board` and moves the **Board presence** line (and Home's tooltip) only after the reply,
outage retention of the board line, the `BoardView` fallbacks (no board data, empty board, row without id, `404`), the
**shared hold presence** line (shown under Board count when signed in; **Who's here** sends one `GET /hold/presence`
and moves the line and Home's tooltip only after the reply; outage retention; `HoldPresenceView` alone / one / several /
not-available / sign-in-prompt text; the line sits inside the measured inset in Day and Snowy night; after log out the
sign-in screen has no hold presence line), the `BoardPresenceInset` contrast, retention during pending and failed reads, a
style switch and navigation to Home during a retry, and other panel confirmations. It checks the sidebar and footer at 1280×720,
brings each location card into view and measures the card, features inset, icon marks and accents, outage feedback
and redraw cap in both styles. For Settings it checks the initial
summary, confirmed refresh, outage retention and recovery, and a locally saved style switch during a pending check.
It checks that the fixed **Multiplayer readiness** checklist is identical on open, after a confirmed `GET /me` and
after an outage, sends no request, and scrolls to it to measure the card and checklist inset in both styles.
For **Player controls** it checks the card shows the three controls with the saved values (fresh install: 80%, English,
Windowed), that moving Volume shows and saves 35% and values clamp to 0–100, that picking **Spanish (soon)** saves it
while the shell stays in English, that a bad saved volume / language / window mode is read back safely, that each window
mode really switches the Godot window (`DisplayServer.WindowGetMode`) and is saved, and that the window returns to its
original mode and size afterwards. It measures the card in both styles (`exports/shell_settings_controls_{day,night}.png`),
checks that no Settings control mentions weather and that the controls leave the weather alone, and that nothing is sent.
For **Sound** it checks the generated loops, click and three action cues. It checks that water plays on Map / Board
and stops on Skills, the wind fades out indoors, and a button press plays the click. It covers saved volume at startup,
slider changes in both styles, one-shot playback, mute at 0%, and the missing-audio fallback. Sound sends no requests.
It measures the active-style controls and confirmation row in both styles and covers both Log out entry points,
keyboard cancellation, saved-session clearing and the backdrop redraw cap. For Bank it checks the guest's 403 refusal and rejects
fixture replies with a wrong account, missing `Date` or invalid listing. It builds five sample ledger cards (listing,
sale, purchase, market sale, withdrawal) below the empty guest grid and brings each into view before measuring card,
amount inset, badge and icon contrast in both styles. It verifies that the samples leave the ledger intact and send
no requests. The check requires a loopback address and uses
`user://shell_check_session.json`.

To also exercise a populated Bank, use an enrolled Discord-linked test account with at least one listing on this
local Node instance. The test can use an account seeded like the fixtures in `server/ledger-http.test.mjs`.
Enter its game token in the Godot PowerShell window before running the same self-check command.

```powershell
$env:SECOND_CROWN_SHELL_TEST_BANK_TOKEN = Read-Host "Enter the local Bank test token"
```

This adds Guild's sign-in check with the disposable account, confirmed and failed ledger reads, and populated Bank
screenshots in both styles. It checks pending and outage retention of balances, cards and times, and verifies that
inserting and removing a fixture preserves an unchanged card and its ledger icon.

Look for `SHELL CHECK ok`. Screenshots are saved to `godot/shell/exports/shell_*.png`. Press **Ctrl+C** in the
first PowerShell window to stop Node.

## Not done yet

- Map has no region data yet: the six location cards are previews until the server has a map route.
- Events has no event data yet: the six event cards are previews until the server has an events route.
- Live quest progress awaits a server quest route. Quests shows six previews and checks the signed-in account.
- Guild previews roles while member lists await a read-only roster route. Combat previews zones and shows fight cards marked **Soon**.
- Character stats (Level, Might, Guard, Renown) are placeholders until the server has a hero route.
- Skills is a training preview. The XP bars are empty placeholders; levels and XP await a server skills route.
- Bank is read-only: no enrol, list, buy or cancel yet. A guest account has no ledger.
- There are no image assets. The crown and the backgrounds are drawn in code.
- The Combat zone is a manual, visual-only choice until combat zones exist on the server.
- Changing the server address signs you out (a token belongs to one server). Settings → Server does it in one step.
