# Second Crown — new app shell (`godot/shell/`)

A fresh Godot 4.7.2 (.NET / C#) client shell. It has a sign-in screen, an idle-game style menu, and two test panels
that talk to the existing Node server. It is a separate Godot project. It does not load or change `godot/buildings/`
(the old prototype), `godot/core/`, `packages/*` or `server/`.

**Day** uses dusk-brown panels. **Snowy night** uses slate panels with snow falling behind them. Both styles
use gold keyboard focus and selection accents, with a green primary action. The top bar shows the account and
confirmed balances. Open **Home** or **Research** under **Hold** on the left. Research details sit to the right,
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

Launch flags (after `--`): `--server=URL`, `--day`, `--night`, `--shell-check[=URL]`.

## Scenes

| Scene | Script | What it is |
|---|---|---|
| `scenes/app.tscn` (main) | `ShellApp.cs` | Root. Owns the session, API client, theme, backdrop and snow, and swaps the two screens below. |
| `scenes/login.tscn` | `LoginScreen.cs` | Centred sign-in modal: server address, game token, or guest. |
| `scenes/shell.tscn` | `AppShell.cs` | Main menu: top bar, sidebar, content, detail, bottom bar. |

Panels (plain C# nodes inside the shell): `HomePanel`, `ResearchPanel`, `SettingsPanel`, and `PlaceholderPanel` for
Skills, Guild and Combat. Theme: `ShellTheme.cs` builds one Godot `Theme` per style from type variations
(`Primary`, `Danger`, `Sidebar`, `Heading`, `Card`, `Row`, `Modal` …). Switching style swaps that one theme.

## Sign-in

The server has no `/api/auth` route. The shell uses the two sign-in routes the server already has:

- **Sign in** with a pasted game token → `GET /me` with `Authorization: Bearer <token>`.
- **Play as guest** → `POST /guest?name=…`, which creates a guest account and returns its token.

Errors are named:

- **Wrong token**: the server answered 401.
- **Server unavailable**: no connection, an 8-second timeout, a 5xx, or a missing route.
- **Not signed in**: some other refusal, such as an empty token or the daily guest cap.

A saved token is checked with `GET /me` at startup. If the server refuses it, the shell clears the saved token
and shows sign-in. Launching with `--server=URL` for a different address opens sign-in for that address.

The token is the identity. Every API call sends it as a Bearer header, and no body names an account.
`user://shell_session.json` holds the server address, token, account name and id, and the Day/Night choice.
**Log out** clears the token.

## Test panels

- **Home** shows the last stores the server confirmed (Food, Wood, Stone, Gold) and the server time it confirmed
  them. **Refresh** calls `POST /api/research/fetch`. That call is read-only, and its reply carries the server's
  store copy. Calling `/api/guild/fetch` instead would mark defender notices as read. If the server has no stores for
  the account yet, Home says so.
- **Research** lists the six techs from `godot/core/Game.Core/research.json`, embedded at build time. Click a row
  or reach it with **Tab** to see requirements, costs and status. **Start** calls `POST /api/research/start`, and
  **Claim** calls `POST /api/research/claim`. The server checks prerequisites, cost and timing. The countdown uses
  the confirmed server timestamp plus elapsed time on the device. The server still decides when a claim succeeds.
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

The windowed check covers both styles, a wrong token, an unreachable server, guest and saved-token sign-in,
Home refresh, Field Drills' confirmed cost, an early refusal and a successful claim after the 30-second server
timer. It also checks that incomplete confirmations leave the prior stores and research intact. The check requires
a loopback address and uses `user://shell_check_session.json`.

Look for `SHELL CHECK ok`. Screenshots are saved to `godot/shell/exports/shell_*.png`. Press **Ctrl+C** in the
first PowerShell window to stop Node.

## Not done yet

- Skills, Guild and Combat are placeholders.
- There is no Discord sign-in. Use a token from the web game or a guest.
- There are no image assets. The crown is drawn in code.
- Changing the server address requires logging out.
