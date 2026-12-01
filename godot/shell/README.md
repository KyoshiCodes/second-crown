# Second Crown — new app shell (`godot/shell/`)

A fresh Godot 4.7.2 (.NET / C#) client shell. It has a sign-in screen, an idle-game style menu, and two test panels
that talk to the existing Node server. It is a separate Godot project. It does not load or change `godot/buildings/`
(the old prototype), `godot/core/`, `packages/*` or `server/`.

Look: dark panels with deep-gold rims and a green primary button. **Day** uses dusk-brown panels. **Snowy night**
uses night-slate panels with snow falling behind them. Layout: top bar, left category sidebar, main content, an
optional right detail panel and a bottom action bar.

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

A saved token is checked with `/me` at start-up. If the server refuses it, the token is cleared and you are sent back
to sign-in.

The token is the identity. Every API call sends it as a Bearer header, and no body names an account.
`user://shell_session.json` holds the server address, token, account name and id, and the Day/Night choice.
**Log out** clears the token.

## Test panels

- **Home** shows the last stores the server confirmed (Food, Wood, Stone, Gold) and the server time it confirmed
  them. **Refresh** calls `POST /api/research/fetch`. That call is read-only, and its reply carries the server's
  store copy. Calling `/api/guild/fetch` instead would mark defender notices as read. If the server has no stores for
  the account yet, Home says so.
- **Research** lists the six techs from `godot/core/Game.Core/research.json`. The file is embedded at build time, not
  copied. Each row shows state, name, bonus, cost and time. Click a row to see requirements, cost against your server
  stores, time and status in the right panel. **Start** calls `POST /api/research/start`. **Claim** calls
  `POST /api/research/claim`. The server checks prerequisites, the one-at-a-time rule and the cost, and stamps the
  times. The countdown uses the server's finish time.
- One request runs at a time. A reply that carries confirmed research replaces the view. A failure keeps the last
  view, and the bottom bar shows the reason. A 401 returns you to sign-in.

## Self-check

Start a local server with a throwaway data folder, then run the check in a window:

```powershell
$env:DATA_DIR="$env:TEMP\sc-shell-data"; $env:PORT="8799"; node server/index.mjs
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/shell --resolution 1280x720 -- --shell-check=http://localhost:8799
```

The check covers login by day and night, a wrong token, a dead address, guest sign-in, and test stores (reported only
on localhost). It also covers Home refresh, the Research list, starting Field Drills, paying its cost from server
stores, a refused early claim, and log out.

It prints `SHELL CHECK ok 12/12`. Screenshots are saved to `godot/shell/exports/shell_*.png` (git-ignored). It uses
`user://shell_check_session.json`, so your own sign-in is untouched.

Do not point the check at the live server: it creates a guest account there.

## Not done yet

- Skills, Guild and Combat are placeholders.
- There is no Discord sign-in. Use a token from the web game or a guest.
- There are no image assets. The crown is drawn in code.
- Changing the server address requires logging out.
