# Second Crown — new app shell (`godot/shell/`)

A fresh Godot 4.7.2 (.NET / C#) client shell. It has a sign-in screen, an idle-game style menu, and three test panels
that talk to the existing Node server. It is a separate Godot project. It does not load or change `godot/buildings/`
(the old prototype), `godot/core/`, `packages/*` or `server/`.

**Day** uses dusk-brown panels over dusk scenes. **Snowy night** uses slate panels over night scenes, with snow outside and in the windows. Both styles
use gold keyboard focus and selection accents, with a green primary action. The top bar shows the account and
confirmed balances. Open **Home**, **Research** or **Bank** under **Hold**, or **Skills** under **Training**, on the left. Research details sit to the right,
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
| `scenes/app.tscn` (main) | `ShellApp.cs` | Root. Owns the session, API client, theme, living backdrop (`SceneBackdrop.cs`) and snow, and swaps the two screens below. |
| `scenes/login.tscn` | `LoginScreen.cs` | Centred sign-in modal: server address, game token, or guest. |
| `scenes/shell.tscn` | `AppShell.cs` | Main menu: top bar, sidebar, content, detail, bottom bar. |

Panels (plain C# nodes inside the shell): `HomePanel`, `ResearchPanel`, `BankPanel` (with `LedgerView`), `SettingsPanel`, `CombatPanel` (zone switcher and
confirmed status, with `CombatView`), `SkillsPanel` (skill cards with `SkillIcon` living icons, with `SkillsView`), and `PlaceholderPanel` for Guild. Theme: `ShellTheme.cs` builds one Godot `Theme` per style from type variations
(`Primary`, `Danger`, `Sidebar`, `Heading`, `Card`, `Row`, `Modal` …). Switching style swaps that one theme.

## Living backgrounds

`SceneBackdrop.cs` draws an animated scene behind every screen, in code (no image assets), with a Day (dusk) and a
Snowy night palette. Each sidebar section has its own scene.

| Screen | Scene | Motion |
|---|---|---|
| Sign-in | Valley at dusk or night, distant keep, lantern posts | Falling leaves (day) or snow (night), twinkling stars, lantern flicker |
| Home | Hold courtyard: keep, curtain wall, gate, well | Swaying banners, flickering torches, fireflies or dust, chimney smoke |
| Research | Library and observatory: shelves, telescope, arched window on the sky | Floating pages, twinkling stars, candle glow, snow in the window at night |
| Guild | Great hall: pillars, long banners, hearth | Rising embers, hearth flicker, swaying banners |
| Combat | Forest or mountain pass. Pick with the zone switcher for the current session | Soft mist, sparse leaves or fireflies, subdued campfire |
| Skills | The forest | Lighter mist, leaves or fireflies |
| Settings | Quiet study: window, desk, candle | Dust in the light, slow candle flicker |
| Bank | Vault and counting house with a lower-set door, strongroom shelves, counting table and barred window | Steady vault glow, soft lanterns, sparse dust and slow coin glints, with window snow at night |

- **Layers.** The still layer redraws on scene, style or window size changes. The backdrop and outdoor snow update
  at most 30 times per second. Glows and soft mist use one textured quad each, and the vignette stays fixed.
- **Readability.** The sign-in form, bars, sidebar and cards are opaque. Content is 89% opaque and Detail is 95%.
  Scene transitions use a light 0.30-second fade behind the controls.
- **Purely visual.** Switching backgrounds never calls the server or changes the confirmed view.
- **Snow.** Outdoor night scenes use 72 small flakes in the shared `SnowLayer`. The layer stops processing in Day
  and indoors. Indoor night scenes draw snow inside their windows.

## Living skill icons

`SkillIcon.cs` draws each skill's icon in code, inside a dark well (the theme's field colour) with a gold rim:

| Skill | Motion |
|---|---|
| Farming | A sprout grows from the soil, unfolds two leaves, then starts again |
| Woodcutting | The tree breathes and drops an autumn leaf that drifts down |
| Mining | A pickaxe winds up and strikes a rock, throwing sparks |
| Combat | A sword sways on guard with a glint running up the blade |
| Research | An open book turns a page |

In Snowy night a few flakes fall inside each well. Icons update at most 30 times per second and stop while the
Skills page is hidden. The self-check holds each icon's brightest drawn pixel and main colour to at least 4.5:1
against its well in both styles.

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
- **Bank** reads the practice vault (Gold, Iron, Banners, Relics) and up to 60 listing cards. Both **Refresh ledger**
  buttons send read-only `GET /auction` with the login Bearer token. A complete HTTP 200 reply for that account,
  stamped with the server's HTTP `Date`, confirms the view. Pending and failed reads keep the last confirmed
  balances and cards visible. An identical list keeps its existing cards. Each time shows when the shell first
  saw that listing state in a confirmed read, since ledger entries carry no event timestamp.
- Sign in with a game token from a Discord-linked account to access the practice ledger. A guest's refresh gets
  a 403 with the reason below the vault balances. An enrolled account gets balances. A 401 returns to sign-in.
- **Combat** previews **Forest** and **Mountain pass**. The gold selection shows the current preview. Switching
  starts zero requests and the choice lasts for the session. **Check sign-in** in the panel or footer sends
  read-only `GET /me` with the login Bearer token. A complete HTTP 200 reply for that account with the server's
  HTTP `Date` updates the sign-in check time. Pending checks and outages preserve the last confirmed time.
  A 401 returns to sign-in. Hero, Expeditions and Raids are static until combat routes exist.
- **Skills** shows a three-column grid of cards: Farming, Woodcutting, Mining, Combat and Research. Each card has
  a living icon, the skill name, a short description and a status line. The server keeps no skill progress yet, so
  **Refresh skills** in the panel or footer sends read-only `GET /me` with the login Bearer token. A complete HTTP
  200 reply for that account with the server's HTTP `Date` turns every card from **Awaiting server check** to
  **Not started**. Pending reads and outages keep the last confirmed cards with the reason, and a 401 returns to
  sign-in. The Skills check has its own time, separate from Combat's.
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

The windowed check captures every background in both styles after the scene fade settles. It checks panel contrast
of at least 7:1, enabled button labels of at least 4.5:1, and the motion redraw cap. It also checks wrong-token and
connection errors, guest and saved-token sign-in, Home refresh, Field Drills' confirmed cost, an early refusal
and a successful claim after the 30-second server timer. For Combat it captures both zones in both styles,
checks that zone changes start zero requests, and verifies the sign-in check, outage retention and validation
of the account ID and server `Date`.
For Skills it checks that the cards wait for a confirmed `GET /me`, keep the last check on an outage, and that every living icon is readable and redraws at most 30 times per second in both styles. For Bank it checks the guest's 403 refusal and rejects
fixture replies with a wrong account, missing `Date` or invalid listing. It requires a loopback address and uses
`user://shell_check_session.json`.

To also exercise a populated Bank, use an enrolled Discord-linked test account with at least one listing on this
local Node instance. The test can use an account seeded like the fixtures in `server/ledger-http.test.mjs`.
Enter its game token in the Godot PowerShell window before running the same self-check command.

```powershell
$env:SECOND_CROWN_SHELL_TEST_BANK_TOKEN = Read-Host "Enter the local Bank test token"
```

This adds real confirmed, repeated, unavailable and 401 ledger reads and saves populated Bank screenshots in both styles.

Look for `SHELL CHECK ok`. Screenshots are saved to `godot/shell/exports/shell_*.png`. Press **Ctrl+C** in the
first PowerShell window to stop Node.

## Not done yet

- Guild is a placeholder. Combat previews zones and lists planned features.
- Skills shows cards only: there is no training, XP or level yet, and no server skills route, so the check confirms the account.
- Bank is read-only: no enrol, list, buy or cancel yet. A guest account has no ledger.
- There is no Discord sign-in. Use a token from the web game or a guest.
- There are no image assets. The crown and the backgrounds are drawn in code.
- The Combat zone is a manual, visual-only choice until combat zones exist on the server.
- Changing the server address requires logging out.
