# CHANGELOG

## 2026-12-10 — Shell recent-activity line and ADR-012 review notes

- The Godot shell's **Home → Your hold** card has a calm, read-only **Recent activity** line under the army line. `GET /hold/summary` carries no recent events yet, so it reads **Recent activity: not part of the hold summary yet.** If a later summary adds a `hold.recent` list, the newest entry shows (**Recent activity: Built a farm**), and an empty list reads **Recent activity: No recent activity**. No button; nothing new is sent.
- If the line cannot be created or receives unexpected data, the rest of the card works without it. **Build farm** stays disabled (`SHELL CHECK ok 1383/1383`, `0` server errors).
- **ADR-012** gains **Review notes**: what must be decided before code (owner approval, exact request / response shape, every error case where every refusal or error writes nothing) and what stays true regardless (Invariant 17, determinism, no rule copying, the existing save gate). Still **Proposed — not implemented**. `packages/*` and `server/` are untouched.

## 2026-12-10 — Shell hold card polish and write-action ADR

- The Godot shell's **Home → Your hold** card is easier to scan: a **Stores** grid of four chips (swatch, name, amount), a **Buildings · 3 (1 under construction)** caption over compact chips (**2× Farm**, **1× Lumber camp**, largest first), and a dim read-only line **Army: not loaded yet. The desktop client reads stores and buildings only for now.**
- A saved hold with no buildings now shows a calm empty state: **No buildings yet. Raise your first farm in the web game, then press Refresh hold.**
- **Build farm** stays greyed out with the same tooltip. If a new section cannot be created, the old one-line stores / buildings text stands in and the card keeps working. Nothing new is read or sent (`SHELL CHECK ok 1377/1377`).
- New **ADR-012** (`docs/DECISIONS.md`): a proposed `POST /intent` server route for shell write actions. **Proposed — not implemented.** Browser client work stays frozen; write actions wait on the ADR. `packages/*` and `server/` are untouched.

## 2026-12-08 — Shell minimal hold loop (first shell hold-loop slice)

- The Godot shell's **Home → Your hold** card is now the shell's minimal hold loop. **Refresh hold** loads the saved hold (`GET /hold/summary`): Food / Wood / Stone / Gold and the standing buildings.
- A new **Build farm** button (`HoldBuildFarm`) sits beside **Refresh hold**. It is always disabled and sends nothing. Its tooltip says to build in the web game for now, then press **Refresh hold**, and **Your hold** continues normally even if the button cannot be shown. The server has no build action (only whole-save `PUT /save`), and Invariant 17 keeps the solo sim off the server. A working **Build farm** needs an owner-approved ADR for a server intent route (`SHELL CHECK ok 1365/1365`).
- This is the first shell hold-loop slice. Browser client work is frozen. `packages/*` and `server/` are untouched.

## 2026-12-08 — Board readability pass (labels, weather, fog)

- **Unit labels on the diamond board** are quieter where they matter less: a friendly / gather column standing on an unseen (fogged) tile draws its label at 55% alpha, and when you zoom out past the default framing friendly labels drop the seconds (pip + count only), so fewer labels collide. Hostile columns always keep the full, full-strength label. Posted garrisons only show on seen tiles, as before.
- **Board weather** no longer drops rain, snow or leaves onto fogged tiles or the selected province, so the fog veil and the gold select rim stay clean in any weather. The almanac plaque still shows the weather.
- **SVG Kingdom Atlas**: the selected-province glow pulses from a higher floor (0.58, was 0.42) and holds steady at 0.7 with reduced motion; weather drops / flakes / leaves peak lower (0.72–0.8, were 0.9–0.95) and hold steady at 0.6 with reduced motion; march ETA digits get a dark stroke halo; the fog mist shimmer peaks lower (0.7, was 0.85).
- If unit labels or board weather fail to draw, the board still renders and remains clickable. Layer order, camera math, zoom bands and tile hit-testing are unchanged.

## 2026-12-08 — Chrome picker glow and clearer style switcher

- The **Chrome** picker in the browser's top chrome dock (Dusk / Night / Parchment) gives the active choice a soft breathing rim glow in the chrome accent colour (`hud/chrome-pick-glow.css`, pointer- and selection-transparent). Reduced motion keeps it steady.
- The Godot shell's **Settings → Style** card names the current style in a calm note under the buttons: **Current style: Day — warm dusk-brown panels.** or **Current style: Snowy night — night-slate panels with falling snow.** The note fades softly back in when you switch (and if the note cannot be shown, switching styles continues normally). The **Style:** toggle (top bar, sign-in, welcome) now says on hover which style is on and which one a click switches to (`SHELL CHECK ok 1362/1362`).

## 2026-12-08 — World dispatch scroll sway and clearer Refresh hold

- The **World** dispatch chip in the browser's top chrome dock (shown after a World Dispatch arrives) gives its little 📜 scroll a gentle sway, like a letter in a breeze (`hud/world-dispatch-scroll.css`, pointer- and selection-transparent). Reduced motion keeps it still.
- The Godot shell's **Home → Your hold → Refresh hold** button is clearer: its tooltip says **Read your saved hold from the server. Read-only: nothing in your hold changes.**, it reads **Refreshing hold…** while it works and softly breathes (alpha fade), and the note beside it says **Asking the server for your saved hold…**, then **Still reading your hold… the server can take a few seconds.** after three seconds. If the note label cannot be shown, **Refresh hold** continues normally (`SHELL CHECK ok 1361/1361`).

## 2026-12-08 — Board leader glint and clearer hold list

- The **Board** ranks in the chrome dock give the current leader (rank 1) a small softly glinting gem beside the rank number (`--chrome-accent` with `currentColor` fallback, pointer- and selection-transparent, `transform-origin: center`). Reduced motion keeps it steady.
- The Godot shell's **Home → Your hold** card shows a calm hint under the hold list: **Your stores and buildings are listed here after one Refresh hold.** before the first read, **Gathering your stores and buildings… this takes a moment.** while it loads, and **The list is empty for now. It fills in once the web game saves your hold.** when there is no saved hold. If the hint label cannot be shown, the **Your hold** card and list continue normally (`SHELL CHECK ok 1359/1359`).

## 2026-12-07 — Auction open-listing dot and clearer Discord sign-in

- Each listing still open in **World → Auction** gets a small breathing dot (`--chrome-accent` with `currentColor` fallback, pointer- and selection-transparent, `transform-origin: center`). Reduced motion keeps it steady.
- The Godot shell's Discord sign-in shows a calm step line under the button: **Step 1 of 2** (open Discord), **Step 2 of 2** (approve, then type the code), **Checking your code…**, and a gentle retry hint after a wrong code. If the hint label cannot be shown, the sign-in flow continues normally (`SHELL CHECK ok 1354/1354`).

## 2026-12-05 — Kingdom build marker and shell first-run note

- The chosen building in **Kingdom → Raise / Improve** gets a gently pulsing dot while it waits for a plot (`pointer-events: none` so it never blocks clicks). Reduced motion keeps the dot steady.
- A fresh Godot shell profile gets a short tip about Discord sign-in and **Home → Your hold → Refresh hold**. The shell remembers showing the tip on that device, and if the flag cannot be saved it still shows once for the session without interrupting startup (`SHELL CHECK ok 1351/1351`).

## 2026-12-05 — Army card focus glow and shell icon

- A soft inner glow follows keyboard focus between Army unit cards (`--chrome-accent` with `currentColor` theme fallback, pointer- and selection-transparent). Reduced motion keeps it steady.
- The Godot shell uses Second Crown's gold crown artwork as its application icon (and `export-windows.ps1` falls back to Godot's default icon with a warning if the SVG is missing). Windows file and product versions are now **0.4.0.0** (`SHELL CHECK ok 1347/1347`).

## 2026-12-05 — Barracks hourglass and Windows export polish

- The browser Army tab shows a subtle, slowly turning hourglass beside the Barracks queue count while there are training orders. It never blocks clicks, hides cleanly via `@supports` if `clip-path` cannot draw, and stays still with reduced motion.
- The Godot Windows release identifies itself as **Second Crown Shell 0.3.0.0** (**Second Crown early-access desktop client**) by **KyoshiCodes**. The helper verifies the Windows file details and packages the executable, resource pack, and bundled .NET runtime. The shell solution file lets Godot publish the C# project from a fresh checkout (`SHELL CHECK ok 1347/1347`).

## 2026-12-05 — Browser sunset notice and more shell audio

- Published the [browser client sunset notice](SUNSET.md) with the 45-day grace period, account/save carry-over, and Windows download and Discord sign-in steps.
- Added quiet water ambience on Map / Board and generated cues for training, building or upgrading, and declaring war or starting a march. The cues are ready for the corresponding shell actions, which are still browser-only.
- Extended `ShellAudio` missing-stream resilience across all six sound streams (`AmbientSource`, `ClickSource`, `MapWaterSource`, `TrainSource`, `BuildSource`, `WarSource`) and loop playback guards; extended `ShellCheck.Sound` (`SHELL CHECK ok 1347/1347`). This remains the audio foundation for more layers and effects.

## 2026-12-05 — Sound: audio foundation (Godot shell)

- **Audio foundation (`ShellAudio.cs`)**: generated ambient wind/drone loop on outdoor screens (fading out indoors) and soft button-click sound, wired to **Settings → Volume** across Day and Snowy night themes.
- **Missing-sound resilience**: if a sound stream is missing or audio fails to start, the shell continues running muted and shows a short note in **Settings → Player controls** instead of crashing (`SHELL CHECK ok 1330/1330`).

- **`ShellAudio.cs` (new).** Child `Audio` of `ShellApp` with `AmbientPlayer` and `ClickPlayer` (`AudioStreamPlayer`). Both streams are built in code at start (`BuildAmbient`, `BuildClick`: seeded, 16-bit mono 22 050 Hz `AudioStreamWav`, about 258 KB and 2 KB in memory; no audio files). Ambient: 6 s seamless forward loop of low-passed noise wind that swells twice per loop over a quiet 110/165 Hz drone. Click: 50 ms 1150 Hz tick with a fast decay.
- **Outdoor / indoor.** `ShellApp.SetScene` calls `ShellAudio.SetOutdoor(Backdrop.Outdoor)`: the ambient plays and fades in (1.2 s) on outdoor scenes (Login, Hold, Combat, Skills backdrops) and fades out then pauses on indoor ones.
- **Clicks.** Every `BaseButton` is hooked once (`SceneTree.NodeAdded` plus a walk of the tree at start) so its `Pressed` plays the click.
- **Volume.** `ShellApp.SetVolume` now also calls `ShellAudio.SetVolume`; player dB = `LinearToDb(baseGain × volume/100 × fade)`, with 0 → −80 dB (`SilentDb`) and the click skipped. Base gains: ambient 0.45, click 0.35. `ShellApp._Ready` applies `Session.Volume` before the first screen. Settings slider tooltip and note now say Volume sets the ambient sound and clicks.
- **Checks.** New `ShellCheck.Sound` (13 checks): players exist, ambient loops, small generated streams, saved volume applied before first sound, slider changes both players, ambient on Home / faded and paused on Settings, button press clicks, volume 0 silent, `ShellAudio.Failures == 0`, no requests. `dotnet build` clean (0 warnings, 0 errors), `SHELL CHECK ok 1326/1326` on port 8787 (0 server errors); `packages/*`, `server/`, `godot/buildings/` and `godot/core/` untouched.

## 2026-12-05 — Player controls & stronger weather polish (Godot shell)

- **Invalid-value fallbacks & tooltips.** Added `ShellSession.LanguageFallback` and `ShellSession.WindowModeFallback` (`ShellSession.cs`, cleared by `ShellApp.SetLanguage` / `SetWindowMode`) so unrecognized saved `language` or `windowMode` values fall back to English / Windowed and show short `"Warn"` notes in **Settings → Player controls** (`SettingsPanel.cs`). Enabled `MouseFilter.Pass` on `SettingsVolumeValue` so its `"Volume N%"` tooltip appears on hover, and aligned `SettingsWindowMode` tooltip punctuation.
- **Checks.** Extended `ShellCheck.PlayerControls` to verify `LanguageFallback` / `WindowModeFallback` flags and `"Warn"` notes in Settings. `dotnet build` (0 warnings, 0 errors) and `SHELL CHECK ok 1313/1313` on port 8785 (0 server errors) passed; `packages/*`, `server/`, `godot/buildings/`, and `godot/core/` untouched.

## 2026-12-05 — Player controls and stronger weather (Godot shell)

- **Player controls (`PlayerOptions.cs`, `SettingsPanel.BuildControls`).** New **Settings → Player controls** card: **Volume** `HSlider` 0–100 with a percentage label, **Language** `OptionButton` (English, Spanish (soon), French (soon)) and **Window mode** `OptionButton` (Windowed / Fullscreen / Borderless). `ShellSession` saves `volume` (clamped, default 80), `language` (default `en`) and `windowMode` (default `windowed`), with safe fallbacks for unknown values. `ShellApp.SetVolume` / `SetLanguage` / `SetWindowMode`; window mode calls `DisplayServer.WindowSetMode` and is re-applied at start. Volume and language are foundations: no audio or translation is wired; the shell stays in English. `ShellTheme` styles `HSlider` (gold fill, gold focus ring).
- **Stronger weather (`WeatherLayer.cs`).** Veil 0.24/0.26 → `VeilAlpha` 0.38/0.40; cloud bands 0.14 → 0.24; rain 90 → 170 streaks (length 9–17 → 13–24 px, speed ×~1.4, width 1.2 → 1.6, alpha 0.26/0.30 → 0.42/0.48); snow 60 → 120 flakes (radius 1.2–2.8 → 1.6–3.6, faster, brighter; Snow veil 0.6 → 0.7); new static Clear sky glow outdoors (`_clear`). States, schedule, fades and indoor rules unchanged; still no player control.
- **Checks.** New `ShellCheck.PlayerControls`; `ShellCheck.Weather` adds strength, backdrop-change (`ScreenChange` over the open backdrop) and extra contrast checks. `dotnet build` (0 warnings, 0 errors), `SHELL CHECK ok 1311/1311`. `packages/*`, `server/`, `godot/buildings/`, `godot/core/` untouched.

## 2026-12-05 — System-driven weather polish (Godot shell)

- **Clouds distinction & Clear fallback.** Added subtle static upper-sky cloud bands in `WeatherLayer._Draw()` when `_cloud > 0` outdoors (still `IsProcessing() == false`, panel contrast preserved), and added `ClockSource` / `FallbackActive` / `FallbackToClear()` in `WeatherLayer.cs` plus defensive init guards in `ShellApp.cs` so any weather controller or clock failure falls back cleanly to **Clear** without interrupting the shell.
- **Checks.** Extended `ShellCheck.Weather` to verify `FallbackActive` and `Clear` fallback when `ClockSource` throws. `dotnet build` (0 warnings, 0 errors) and `SHELL CHECK ok 1183/1183` on port 8785 (0 server errors) passed; `packages/*`, `server/`, `godot/buildings/`, and `godot/core/` untouched.

## 2026-12-05 — System-driven weather in the Godot shell (Godot shell)

- **Weather layer (`godot/shell/scripts/WeatherLayer.cs`).** New `WeatherLayer` (node `Weather`, `ShellApp.Weather`) between the night `SnowLayer` and the screen. States: **Clear** (no change), **Clouds** (overcast veil: dusk grey by Day, blue-black at night), **Rain** (veil + 90 light slanted streaks; outdoors at night it hides the ambient night snow), **Snow** (lighter veil + 60 soft swaying flakes over the night snow). Indoor scenes get the veil at half strength, no particles.
- **System-controlled.** The weather follows the wall clock in 5-minute slots (`ForSlot` / `ForTime`, a fixed hash: Clear 40%, Clouds 30%, Rain 15%, Snow 15%); a 10 s `WeatherClock` timer picks up the next slot and changes fade over about 3 s. No player toggle, no setting, nothing saved or sent.
- **Performance.** Motion uses `SceneBackdrop.MotionStep` (≤ 30 updates/s) and the layer stops processing in Clear and Clouds and indoors.
- **Self-check.** `ShellCheck` pins Clear at start so earlier screenshots and contrast samples are unchanged, then `Weather()` checks the layer, the schedule, all four states on Home in Day and Snowy night (`shell_weather_{clear,clouds,rain,snow}_{day,night}.png` + panel contrast), no indoor rain, no weather button, no requests. `SHELL CHECK ok 1182/1182`.

## 2026-12-05 — Living roadmap polish & Obsidian summary (docs)

- **Roadmap (`docs/ROADMAP.md`).** Polished wording, Oxford commas, and scannability across all six sections (*Already shipped*, *What the Godot shell can do today*, *Currently building*, *Near-term*, *Longer-term*, *How we work*), and linked referenced docs (`HANDOFF.md`, `CHANGELOG.md`, `USER-NOTES.md`, `OVERWORLD.md`, `SPEC-AUCTION-PVP.md`).
- **Obsidian (`docs/obsidian/11 Roadmap.md`).** Added a short vault summary mirroring the same six sections and linked it from `docs/obsidian/00 Home.md` and `docs/HANDOFF.md`. No code changed.

## 2026-12-05 — Sign-ins expire and can be ended; shell Live uses HTTPS (server + Godot shell)

- **Token lifetime (server).** New `server/session.mjs`: each account has one live token with `tokenExpiresAt`. A token stops working 30 days after its last use (`TOKEN_TTL_MS`, default 30 days; the expiry slides on use, written at most once a day per account). Tokens from before this change get a full 30 days once at start (`migrateTokens`). A refused Bearer token now answers `401 { error, reason: "expired" | "unknown" }` with `WWW-Authenticate: Bearer` on `/me`, `/hold/*`, `/guild`, `/save`, `/watch`, `/profile` and the ledger (`error` stays `"unauthorized"` for unknown tokens).
- **Fresh token on every sign-in.** `POST /guest` and every Discord sign-in (web callback and desktop code) issue a new token; a Discord sign-in no longer reuses the account's old one, so the previous token stops working. New `POST /auth/renew` (Bearer) swaps a live pasted token for a fresh one and answers like `GET /me` plus `token`.
- **Logout.** New `POST /auth/logout` (Bearer, live or expired) removes the token; the account and save stay. `401` when the token is already gone.
- **Shell.** **Sign out** now calls `POST /auth/logout` before clearing `shell_session.json`; if the server cannot confirm, it still signs out on this device and says the old token may keep working until it expires (`ShellErrors.LogoutNotConfirmed`). Pasting a game token signs in through `POST /auth/renew` (older servers: `GET /me`). A `401` while signed in or on startup clears the session and returns to sign-in with **Please sign in again** plus the reason: expired (*Sign-ins end after 30 days without use.*) or ended (*signed out, or you signed in again on another device or in the web game*).
- **HTTPS.** The shell's live address is no longer in code: `second_crown/live_server_url` in `godot/shell/project.godot` (or `override.cfg` beside the .exe) is now `https://129.153.17.72.sslip.io` (Caddy, already running per `docs/HTTPS.md`). The old `http://…:8787` address is listed in `second_crown/live_server_aliases`, still counts as **Live**, and a saved session on it moves to HTTPS without signing out. Settings → **Address (developer info)** tooltip says **Encrypted (https)** or **Not encrypted (http)**. Server: new `server/transport.mjs` — `HOST` (listen address, default `0.0.0.0`), `X-Forwarded-For` trusted only from a loopback peer (the proxy; `TRUST_PROXY=0` to turn off) so players behind Caddy no longer share one guest cap, optional local HTTPS with `TLS_CERT_FILE` / `TLS_KEY_FILE`, and the Discord login cookie marked `Secure` when `PUBLIC_APP_URL` is https. The Discord callback no longer sends raw error text to the browser.
- **Checks.** New `server/session.test.mjs` (token rules, transport settings, and live-server logout / renew / expiry with `TOKEN_TTL_MS=1500` / migration); `desktoplogin.test.mjs`, `guestid.test.mjs` and `guard.test.mjs` updated for fresh tokens and the HTTPS-capable server. `ShellCheck`: the pasted token is swapped and the old one refused; Sign out ends the token on the server; a disposable loopback socket covers an expired saved token, a token expired or ended while the menu is open, and an unconfirmed Sign out; the HTTPS live address and old-address carry-over. `npm test` green (server 254 passed, 1 skipped), `dotnet build` 0 warnings / 0 errors, `SHELL CHECK ok 1153/1153` on port 8783 (0 server errors). `packages/*`, `godot/buildings/`, `godot/core/` untouched.

## 2026-12-05 — Hidden live IP & time-zone clock polish (Godot shell)

- **Invalid saved time-zone fallback.** Added `ClockZones.TryGet` (`ShellClock.cs`) and `ShellSession.TimeZoneFallback` (`ShellSession.cs`): when `shell_session.json` contains an unrecognized non-blank `timeZone`, the shell falls back to EST and displays a short warning note in **Settings → Clock** (*"Your saved time zone wasn't recognized, so the clock fell back to EST (UTC−5). Pick a time zone above to save a new one."*), which clears as soon as a zone is selected (`ShellApp.SetTimeZone`).
- **Self-check & docs.** Extended `ShellCheck.cs` to verify invalid saved `timeZone` fallback (`"Mars/Olympus"`) and `SettingsTimeZoneNote` warning/clear behavior, and explicitly documented that weather is system-controlled (no player toggle) and player controls are limited to volume, language, and window mode. `dotnet build` (0 warnings, 0 errors) and `SHELL CHECK ok 1144/1144` on port 8785 (0 server errors) passed; `packages/*`, `server/`, `godot/buildings/`, and `godot/core/` untouched.

## 2026-12-05 — Hidden live IP, time-zone clock (Godot shell)

- **Live IP hidden from players.** New `ShellServer.FieldText` (`live` for the live address); `ShellServer.Describe` / `DescribeStart` now say *the live server (Oracle)* with no address. Top-bar badge tooltip uses `ServerLink.Tooltip(url, address: false)` (no address for any server). `ServerLink.Line` never prints the live address (local/custom still show theirs on Home). Welcome hint, hint tooltip (now `ServerLink.Meaning`) and Live/Local button tooltips carry no address. Sign-in **Live** fills `live`, the hint never previews the IP, and the Live tooltip reads *Use Live (Oracle), the shared playtest server*. Home's account line drops *Server: …* on Live. `NewClientBanner` note and button tooltip name **Live (Oracle)** instead of the URL. Discord's no-browser fallback copies the link to the clipboard on Live. Settings: the **Server** row is now **Address (developer info)** (dim), and **Connected to …** drops the address.
- **Time-zone clock.** `EstClock.cs` → `ShellClock.cs` (`ShellClock` / `ShellClockLabel`) plus `ClockZone` / `ClockZones` (EST server time, UTC, this PC, US Eastern/Central/Mountain/Pacific, Brazil, UK, Central Europe, India, Japan, Australia East; IANA id → Windows id → fixed fallback). The clock shows the chosen zone (`HH:mm:ss TAG`), updates every second and at once on change; hover shows *Server time: HH:mm:ss EST (UTC−5, no daylight saving)*. New **Settings → Clock** card (`SettingsTimeZone` `OptionButton`), `ShellApp.SetTimeZone`, and `ShellSession.TimeZone` saved as `timeZone` (default and fallback `est`).
- **Player controls note.** Weather remains system-controlled (no player toggle); future player controls are limited to volume, language and window mode.
- **Self-check.** `ShellCheck.LiveBadge` asserts no raw IP in the top-bar label/tooltip and Home's account line, multiplayer line and tooltip; the welcome check covers the hint, its tooltip and the Live button tooltip; sign-in checks `live` in the field and no IP in the hint or Live tooltip; the banner check asserts no IP. New `ClockCheck`: zone conversions, EST default, save/load of `timeZone`, ticking each second, selected zone shown at once (**PT**, then **UTC** via Settings → Clock), and hover text starting with EST server time. `dotnet build` (0 warnings, 0 errors), `SHELL CHECK ok 1143/1143` on port 8799. `packages/*`, `server/`, `godot/buildings/`, `godot/core/` untouched.

## 2026-12-05 — Discord sign-in persistence, EST clock, Live (Oracle) labels polish (Godot shell)

- **Wording, tooltips & clock sizing.** `WelcomeScreen.cs`: set `MouseFilter = MouseFilterEnum.Pass` on `WelcomeHint` so hovering the **Live (Oracle)** hint actually displays the full server URL tooltip. `EstClock.cs`: widened `_label.CustomMinimumSize` to `108` px to prevent horizontal jitter across `HH:mm:ss EST` digits and fixed its doc comment (`Chip / HudValue`). `ShellApi.cs`: aligned mid-session `401` copy (*Sign in again to continue.*).
- **Self-check.** Extended `ShellCheck.cs` to verify `WelcomeHint` `MouseFilter.Pass` and that an invalid saved token on startup (`ShellApp.Resume()`) clears the token and returns to sign-in with **Please sign in again**. `dotnet build` (0 warnings, 0 errors) and `SHELL CHECK ok 1137/1137` on port 8785 (0 server errors) passed; `packages/*`, `server/`, `godot/buildings/`, and `godot/core/` untouched.

## 2026-12-05 — Discord sign-in persistence, EST clock, Live (Oracle) labels (Godot shell)

- **Discord persistence.** Confirmed and made explicit: the one-time-code route (`POST /auth/discord/desktop`) hands its token to `ShellApp.SignedIn`, which saves it to `user://shell_session.json` exactly like a pasted or guest token. New `ShellApp.StartScreen` / `ShellApp.Start` names the launch decision (saved token → resume with `GET /me` and open the menu; first run → welcome; otherwise sign-in). **Sign out** still clears the token and returns to sign-in.
- **EST clock.** New `EstClock.cs` chip (`EstClock` / `EstClockLabel`) in the top bar between the stores and the style button: **HH:mm:ss EST**, fixed UTC−5 (no daylight-saving switch), from this PC's clock, rewritten once per second. Contrast `9.4:1` Day / `10.4:1` Snowy night.
- **Server labels.** The welcome screen's Live hint now reads **Live (Oracle) · Recommended…** without the raw IP; the address moved to the hint's tooltip. A custom address that is the live server also reads **Live (Oracle) server**. The top-bar badge already read **Live (Oracle)** (address in its tooltip); Settings still shows the full address.
- **Self-check.** `ShellCheck` adds: a Discord sign-in is saved and reused on launch (real `GET /me`), sign out leads to sign-in on next launch, the welcome Live hint and top-bar badge read **Live (Oracle)** without the IP (hidden throwaway menu; nothing sent to the live server), and the EST clock converts correctly, is readable in both styles and ticks every second. `dotnet build` (0 warnings, 0 errors), `SHELL CHECK ok 1136/1136` on port 8799 (0 server errors). `packages/*`, `server/`, `godot/buildings/`, `godot/core/` untouched.

## 2026-12-04 — Core hold state polish (Godot shell)

- **Friendly errors & wording.** `ShellApi.cs` now returns short, friendly messages (*Could not read your hold right now…*) for `RouteKind.HoldSummary` `3xx`/`5xx`/unexpected replies without raw `/hold/summary` or HTTP status codes. `AppShell.RefreshHold` avoids duplicating *"Could not read your hold"* in the status bar and distinguishes retained hold vs retained empty/unavailable status. `HoldSummaryView.SavedLine` drops the duplicate confirmation clock (already in `HoldSummaryConfirmed`), and `HomePanel.UpdateHold` distinguishes *Showing the last confirmed hold* vs *Keeping the last confirmed status*.
- **Checks.** Extended `ShellCheck.cs` to verify loopback `502` and `302` replies on `GET /hold/summary` produce friendly unavailable messages and never confirm. `npm run test:server` (32 files, 243 passed, 1 skipped), `dotnet build` (0 warnings, 0 errors), and `SHELL CHECK ok 1127/1127` on port 8785 (0 server errors) all passed; `packages/*`, `server/`, `godot/buildings/`, and `godot/core/` untouched.

## 2026-12-04 — Core hold state: Your hold card on Home (Godot shell + read-only server route)

- **Server.** New read-only `GET /hold/summary` (`server/index.mjs`, logic in new `server/holdsummary.mjs`). With the login token it reads the account's own save file and answers `{ hold: null }` (no save yet) or `{ hold: { name, tick, prestige, savedAt, resources, buildings: { total, building, types } } }`. Only fields the save already has; no sim, no offline progress, nothing written. `401` without a token, `503` for an unreadable save. Tests: new `server/holdsummary.test.mjs`.
- **Shell.** New `HoldSummaryView.cs`; `ShellApi.HoldSummary()`, `AppShell.RefreshHold()` / `Hold` / `LastHoldRead` / `HoldRefreshing`; Home's **Your hold** card (`HoldSummaryCard`, **Refresh hold** `HoldSummaryRefresh`) shows name and prestige, resources, buildings and saved time. Signed out: **Sign in to see your hold**. Only a dated reply moves the card; outages keep it with a red note.
- **Self-check.** `ShellCheck.HoldSummary` covers unread → one read → **No saved hold yet** → real summary after a disposable loopback `PUT /save` → outage retention → contrast in Day (`7.6:1`) and Snowy night (`8.3:1`) → odd replies; after sign-out the card is gone and the view gives the sign-in prompt. `SHELL CHECK ok 1126/1126`.
- **Docs.** `godot/shell/README.md` (*Your hold summary*, endpoint table, Home, Self-check), `docs/obsidian/08 Godot prototype.md`.

## 2026-12-04 — Early-access packaging & download page polish (Godot shell + docs)

- **Packaging instructions & script.** `godot/shell/export-windows.ps1` now verifies all three required outputs (`SecondCrownShell.exe`, `SecondCrownShell.pck`, `data_SecondCrownShell_windows_x86_64`) before zipping. `godot/shell/README.md` adds `New-Item -ItemType Directory -Force godot/shell/build/windows` to Option B, notes `$env:GODOT` in Option C, clarifies default **Live** (`http://129.153.17.72:8787`) welcome behavior vs `-- --server=live` / `SC_SHELL_SERVER`, and formats the pre-upload checks as a 4-step checklist.
- **Download page & doc consistency.** `docs/early-access.md` warns players to keep all unzipped files together, explains that sign-in/settings persist in Windows user data across updates and deleting the folder uninstalls, notes **Live** is preselected by default, and clarifies Discord retry/cancel wording alongside the ~45-day sunset pointer. Synced `docs/obsidian/08 Godot prototype.md` (*Replacing the old client* item 5). `dotnet build` (0 warnings, 0 errors) and `SHELL CHECK ok 1109/1109` on port 8785 (0 server errors) confirmed; no shell behavior or C# code changed.

## 2026-12-04 — Early-access packaging: Windows export preset, build steps, download page stub (Godot shell)

- **Export preset.** New `godot/shell/export_presets.cfg` with one preset, **Windows Early Access** (Windows Desktop, x86_64, release, unsigned, `exclude_filter="exports/*"` so the screenshot folder is not shipped). Output `godot/shell/build/windows/SecondCrownShell.exe` + `.pck` + `data_SecondCrownShell_windows_x86_64/`; `build/` added to `godot/shell/.gitignore`.
- **Build steps.** `godot/shell/README.md` gains **Early-access Windows build**: one-time export-template install, editor, command-line (`--headless --export-release "Windows Early Access"`) and helper-script routes, the output files to ship, and how the build picks a server (no server baked in; a fresh PC opens the welcome screen with **Live** preselected; `-- --server=live` forces it). *Replacing the old client* item 5 (Distribution) marked started.
- **Helper (optional).** New `godot/shell/export-windows.ps1`: `dotnet build`, headless export, checks the `.exe` exists (Godot can exit 0 on a failed export), zips to `godot/shell/build/SecondCrownShell-windows.zip`.
- **Download page stub.** New `docs/early-access.md`: what the client is, download link placeholder, unzip/run and SmartScreen steps, Windows requirements, Discord sign-in steps, known limitations (still a shell), pointer to the sunset plan.
- **Not done.** No build is uploaded; the download link and `downloadUrl` in `server/clientnotice.mjs` stay empty. No game code changed.

## 2026-12-04 — Early-access polish follow-up: consistency, GearButton states, error-box contrast (Godot shell)

- **Welcome & Settings polish.** `WelcomeScreen.cs`: set `AllowUnpress = false` on the Live / Local / Custom choice group so clicking the active choice keeps it pressed, enabled wrapping on `_errorTitle` and the footer note (with vertical centering alongside `WelcomeStyle`), and aligned Oxford-comma phrasing. `GearButton.cs`: added `Disabled` and `IsPressed()` states to `_Draw()` so the gear matches themed buttons in Day and Snowy night. `SettingsPanel.cs`: wrapped `SettingsServerError` in a themed `SettingsServerErrorBox` (`ErrorBox` variation) matching `WelcomeError` / `LoginError`, added a clear switch-row hint (*Fix the server address above to enable switching.*) when a bad custom address is entered, and added tooltips to **Day** / **Snowy night**. `AppShell.cs` & `ShellErrors.cs`: aligned punctuation in `SettingsGear` tooltip and `SavedSignInExpired` (*Sign in again to continue.*).
- **Self-check.** Extended `ShellCheck.cs` to verify `AllowUnpress` on `WelcomeLive`, Day + Snowy night contrast on `WelcomeError`, and Day + Snowy night contrast on `SettingsServerCard` / `SettingsServerErrorBox` / `SettingsServerSwitchRow` with a bad custom address. `dotnet build` (0 warnings, 0 errors) and `SHELL CHECK ok 1109/1109` on port 8785 (0 server errors) passed. Only `godot/shell/` and docs changed; `server/`, `packages/*`, `godot/buildings/`, and `godot/core/` untouched.

## 2026-12-04 — Early-access polish: welcome screen, Settings server card, friendlier errors (Godot shell)

- **First-run welcome.** New `WelcomeScreen.cs`: shown when no server is saved and no token, `--server` or `SC_SHELL_SERVER` picked one (`ShellApp.NeedsWelcome`). Explains the shell in three lines, offers **Live** (preselected, recommended) / **Local** / **Custom** (address field), and **Continue to sign in** saves the choice (`ShellApp.ChooseServer`) and opens sign-in. Sends nothing. `ShellSession` writes `baseUrl` only once a server was chosen (`ServerChosen`), so a style change alone keeps the welcome for next time.
- **Settings.** Reachable from the sidebar or a new top-bar gear (`GearButton.cs`, drawn, follows both styles). New **Discord** row in the Account card. New **Server** card below Style: *Connected to …*, **Local** / **Live** / **Custom**; picking previews and warns it signs out; **Switch and sign in** (`ShellApp.SwitchServer`) signs out, saves the new address and opens sign-in on it; **Cancel** goes back. **Log out** is now **Sign out** (top bar, Settings, confirmation dialog). Server-badge and multiplayer tooltips point to Settings → Server.
- **Error messages.** New `ShellErrors.cs` and `ApiProblem` on `ApiResult` (wording only; outcomes, retries and token handling unchanged). Sign-in and welcome titles: **Check the server address**, **Can't reach the server**, **Server is slow to answer**, **Token not accepted**, **Please sign in again**, **Discord isn't available here** (`501` / old server), **Code didn't work** (`400` on the code exchange), **Server had a problem**, **Not a Second Crown reply**, **Not signed in**; each message is one short next step.
- **Self-check.** `ShellCheck.cs` adds the welcome flow (conditions, Live default, bad custom address, Day + Snowy night readability, saved choice), the new error titles (bad address, dead server, wrong token, wrong Discord code, loopback `501`/`400`/`404` Discord, `5xx`, an 8 s timeout), the gear, the Discord row, the Server card preview and readability, and a real **Switch and sign in**. `SHELL CHECK ok 1098/1098`. Only `godot/shell/` and docs changed; `server/`, `packages/*`, `godot/buildings/` and `godot/core/` untouched.

## 2026-12-04 — Old client sunset plan polish (docs)

- **Sunset plan (`docs/obsidian/09 Old client sunset.md`).** Added an **At a glance** 4-phase table (`web` state in `server/clientnotice.mjs`, triggers, owner approval), listed read-only multiplayer routes under *What must keep working*, and added exact grace/post-sunset deploy, verification (`npm run test:server`, `curl .../client/notice`), and rollback commands.
- **Consistency.** Synced *Replacing the old client* prerequisites (marking Discord sign-in and Guild roster shipped) and added `GET /client/notice` under *Other existing live routes* in `godot/shell/README.md` and `docs/obsidian/08 Godot prototype.md`; confirmed `HANDOFF.md` and `USER-NOTES.md` pointers. `npm run test:server` (31 files) passed with 0 errors; no code changed.

## 2026-12-04 — Old client sunset plan (docs + server)

- **Plan.** New `docs/obsidian/09 Old client sunset.md`: the web client still works, the Godot shell is the future client. Grace period 45 days (30–60 fine) from the first public early-access download that can play a hold; what must keep working (Discord login on both paths, accounts/tokens, `GET`/`PUT /save` and save files); retire steps (replace `/` via `APP_DIST`, drop the app build from deploy, turn off web `GET /auth/discord`, keep every API route and `/auth/discord/callback`); keep `packages/app` and `DATA_DIR` backups ~90 days; rollback. Pointers in `HANDOFF.md`, `obsidian/00 Home.md`, `obsidian/08 Godot prototype.md`, `godot/shell/README.md`; one line in `USER-NOTES.md`.
- **Server.** New read-only `GET /client/notice` → `server/clientnotice.mjs` (`{ preferred: "desktop", web: "open", downloadUrl: null, sunsetDate: null, message }`), no token, `Cache-Control: no-store`, writes nothing. New `server/clientnotice.test.mjs` (shape; live server: 200 without token, `no-store`, `/health` unchanged, POST not answered 200, no file written). No existing route changed; the web client and the shell do not call it yet. `packages/*`, `godot/buildings/` and `godot/core/` untouched.

## 2026-12-04 — Shared hold presence line polish (Godot shell)

- **Wording & tooltip consistency.** Aligned `HoldPresenceView.cs` with `Guild presence:` / `Board presence:` / `Board count:` (**Hold presence: not checked yet**, **Hold presence: You are alone**, **Hold presence: 1 other player here**, **Hold presence: N other players here**, **Hold presence: Not available from the server yet**), and dropped the redundant `Shared hold:` prefix in `HomePanel.cs`'s **Multiplayer** tooltip.
- **Friendly error handling & checks.** Softened `RouteKind.HoldPresence` `3xx`/`5xx`/unexpected replies in `ShellApi.cs` (*Could not check who is in the hold right now…*) and `AppShell.cs` (*Could not check hold presence: …*) so no raw route or HTTP codes leak. `npm run test:server` (30 files) passed; `dotnet build` passed (0 warnings, 0 errors); Godot 4.7.2 `SHELL CHECK ok 1064/1064` passed on port 8786 (Day & Snowy night readability, signed-out prompt, outage retention, 0 server errors). `packages/*`, `godot/buildings/`, and `godot/core/` remain untouched.

## 2026-12-04 — Shared hold presence line (server + Godot shell)

- **Route.** New `GET /hold/presence` (login token, `Authorization: Bearer`) → `{ "others": N, "windowSeconds": 60 }`. `others` counts the other signed-in accounts that asked this route within the last 60 s; the caller is never counted. Kept in a memory-only table (`server/holdpresence.mjs`, at most 1000 accounts, oldest dropped first): writes no file and reads or changes no save, board, guild or `presence.json`. `401` without a valid token; `Cache-Control: no-store`. No existing route reported who is looking at a hold, so this is the smallest read-only addition; it adds no game rule.
- **Godot shell.** Map's **Board presence** inset gains a line under **Board count**: **Hold · you are alone**, **Hold · 1 other player here** or **Hold · N other players here**, with its own **Who's here** button (one `GET /hold/presence`). Without a login token it reads **Sign in to see who else is here**; the sign-in screen shows no line. A server without the route shows **Hold · not available from the server yet**. Home's **Multiplayer** tooltip repeats it as **Shared hold: …**. The line moves only after a dated server reply; outages keep the last confirmed line.
- **Checks.** New `server/holdpresence.test.mjs` (window, caller not counted, cap, and a live-server test: `401` without a token, `no-store`, two guests see each other, no save written). `ShellCheck.cs`: line visible inside the presence inset when signed in (Day and Snowy night, inset contrast `9.4:1` / `10.4:1`), **Who's here** sends one read and moves the line and Home tooltip only after the reply, outage retention, `HoldPresenceView` text cases (alone / one / several / not available / sign-in prompt), and no line on the sign-in screen after log out. `dotnet build` 0 errors; Godot 4.7.2 `SHELL CHECK ok 1064/1064`; `npm test` green.
- **Safety.** Only `server/`, `godot/shell/` and docs changed. The web client does not call `/hold/presence`.

## 2026-12-04 — Desktop Discord sign-in: callback & readability polish (server + Godot shell)

- **Callback & safety.** `GET /auth/discord/callback` in `server/index.mjs` now sets `Cache-Control: no-store` on expired desktop starts and returns a clear `400` message (*Discord sign-in was cancelled or did not return a code. Press Sign in with Discord in the desktop client to try again.*) when a desktop-started callback has no `code`, while leaving the web login path and `missing code` unchanged.
- **Checks.** Added a cancelled desktop callback test in `server/desktoplogin.test.mjs` (confirms `400`, `no-store`, and zero account writes), and added Day / Snowy night `LoginCard` + button readability checks for the visible Discord code-entry row in `ShellCheck.cs`. `npm run test:server` (29 test files) passed; `dotnet build` passed (0 warnings, 0 errors); Godot 4.7.2 `SHELL CHECK ok 1054/1054` passed on port 8788 (0 server errors). `packages/*`, `godot/buildings/`, and `godot/core/` remain untouched.

## 2026-12-04 — Desktop Discord sign-in no longer needs the starting browser's cookie (server)

- **Browser-start check.** `/auth/discord/callback` now asks `desktopLogins.claimStart(state)` first. A state the server issued in `GET /auth/discord/desktop` (`"live"`) goes to the code page without `stateMatches`, so a missing `sc_login` cookie no longer gives *Login refused: this browser did not start it.* Every other state still needs the cookie (`!desktop && !stateMatches(...)` → `BAD_STATE`), so the web client's login is unchanged.
- **Still single-use and short-lived.** A desktop state is claimed once and remembered as used until its 10 minutes would have run out, so a replay (with or without the cookie) gets the new `DESKTOP_START_EXPIRED` message (*This Discord sign-in link is too old or was already used. Press Sign in with Discord in the desktop client to start again.*) and never falls through to the web redirect. One-time codes, their 5-minute expiry, `BAD_CODE`, the 10-wrong-codes limit and the `501` not-configured message are unchanged.
- **Checks.** `server/desktoplogin.test.mjs`: `claimStart` live / used / expired / web-nonce cases; live server: desktop flow finishes with no `Cookie` header, the replay is refused, a used code keeps `BAD_CODE`; source check that the web branch still calls `stateMatches`. `npm run test:server` 235 passed, 1 skipped. Only `server/`, `godot/shell/README.md` and docs changed.

## 2026-12-04 — Desktop Discord sign-in polish (server + Godot shell)

- **Error handling & flow clarity.** Softened the `501` message in `server/index.mjs` (`Discord sign-in is not set up on this server. Switch to Live, paste a game token, or play as a guest.`) and added a friendly `404`/HTML fallback for `POST /auth/discord/desktop` in `ShellApi.cs` (`does not support desktop Discord sign-in yet. Copy a game token from the web game, or play as a guest.`). `LoginScreen.cs` now names the target server (`Local` / `Live (Oracle)` / `Custom`) in the browser-opened hint, keeps focus in the code box on an empty submit, and clears/hides the code row and hint when switching Local/Live presets.
- **Safety & checks.** Preserved the no-write-until-redeem guarantee and unchanged web `/auth/discord` login. `ShellCheck.cs` now asserts `LoginError` visibility and `Refused`/`Unavailable` outcome on a wrong code and confirms **Discord sign-in** = **Ready** (**All 8 ready**). `npm run test:server` (29 test files) passed; `dotnet build` passed (0 warnings, 0 errors); Godot 4.7.2 `SHELL CHECK ok 1050/1050` passed on port 8789 (0 server errors). `packages/*`, `godot/buildings/`, and `godot/core/` remain untouched.

## 2026-12-04 — Desktop Discord sign-in (server + Godot shell)

- **Routes.** New `GET /auth/discord/desktop`: makes a login nonce on the server (the browser has no game page to make one), keeps it in the existing `sc_login` cookie, and redirects to Discord with the existing `DISCORD_CLIENT_ID` / `DISCORD_REDIRECT` (`501` when Discord is not configured). New `POST /auth/discord/desktop`: `{ "code": "ABCD-EFGH" }` → `{ id, token, name, kind: "discord" }` with `Cache-Control: no-store`; `400` for a wrong, used or expired code, `429` after 10 wrong codes from one address in 10 minutes, `405` for other methods.
- **Callback.** `/auth/discord/callback` still checks the nonce cookie first. For a state the desktop route issued, it shows a one-time code page (8 symbols without 0/O/1/I, works once, 5 minutes) and writes nothing. Any other state follows the unchanged web path (write account, redirect to `PUBLIC_APP_URL#cloud_token=…&cloud_name=…&cloud_nonce=…`).
- **No data before a token.** The Discord account is written only when a live code is redeemed; an existing `discord_<id>` account keeps its token and watch code, so web and desktop share one account. Pending logins and codes are memory only (`server/desktoplogin.mjs`); a restart forgets them.
- **Godot shell.** Sign-in has **Sign in with Discord**: it opens the browser, then shows a code field and **Use code** (`POST /auth/discord/desktop`). The returned login token is used for every later request. **Multiplayer readiness** marks **Discord sign-in** **Ready**; summary **All 8 ready**.
- **Checks.** New `server/desktoplogin.test.mjs` (unit tests + two live-server tests against a fake Discord: the full desktop flow, and the web login still redirecting with `cloud_token`). `nonce.test.mjs` source check updated for the shared `saveDiscordUser` helper. `npm test` green; `dotnet build` 0 warnings / 0 errors; `SHELL CHECK ok 1050/1050` (new: Discord button present, wrong code does not sign in).
- **Safety.** Only `server/`, `godot/shell/` and docs changed. `DISCORD_API_BASE` (default `https://discord.com/api`) exists only so tests can use a fake Discord; production needs no new env var.

## 2026-12-04 — Read-only guild roster polish (`GET /guild` + Guild roster list)

- **Roster readability & fallback.** `GuildPanel.cs` now shows **You are not in a guild yet. Join or found a guild, then press Load roster to see your guildmates here.** for `"guild": null`, enables `wrap: true` on `RosterMemberName_*` for long names, and renders **Away** with contrast-verified `Dim` and right alignment in both **Day** and **Snowy night**.
- **Route safety & checks.** Added defensive-copy and zero-notices assertions to `rosterOf` in `server/guildservice.test.mjs`, and added `RosterMemberName_*` autowrap and `RosterMemberStatus_*` variation checks in `ShellCheck.cs`. Confirmed **Guild roster** = **Ready** (`7 of 8 ready · 1 need a server change`). `npm run test:server` passed (224 passed, 1 skipped); `dotnet build` passed (0 warnings, 0 errors); Godot 4.7.2 `SHELL CHECK ok 1048/1048` passed against local Node on port 8790 (0 server errors). `packages/*`, `godot/buildings/`, and `godot/core/` remain untouched.

## 2026-12-04 — Read-only guild roster: `GET /guild` + Guild roster list (server + Godot shell)

- **Route.** New `GET /guild` (login token, `Authorization: Bearer`) returns `{ "guild": null }` when the token's account is in no guild, else `{ "guild": { "name", "members": [ { "id", "name", "rank", "online" } ] } }` in guild order. `online` is true when guild presence saw that member in the last 5 minutes (`ONLINE_WINDOW_MS`, the same window as `GET /me`) and is left out of every row when `presence.json` failed to load. `401` without a valid token; `503 { error }` when `guild.json` is not loaded. Sent with `Cache-Control: no-store` and the usual HTTP `Date`.
- **Read-only.** Served by the new `guilds.rosterOf(accountId)` in `server/guildservice.mjs`, which shares `membershipOf`'s read path: no build or raid settling, no presence touch ("last seen" is not updated), no notice marked read, no file written. It never goes through `/api/guild/fetch`. Every existing route and reply is unchanged, including `GET /me` and the 13 `POST /api/*` routes.
- **Godot shell.** Guild has a new **Guild roster** card with **Load roster** (one `GET /guild`). Each member row shows name (yours marked **(you)**), rank (**Guild Master**, **Officer**, **Member**) and an **Online** / **Away** status with a dot when the server sends it. The list changes only after a dated server reply; pending reads and outages keep the last confirmed list. Fallbacks: **You are not in a guild yet, so there is no roster to show.** and **Guild roster not available from this server yet.** (older server without the route, or an unreadable reply). The role cards below are now labelled as previews. Settings' **Multiplayer readiness** marks **Guild roster** **Ready** (**7 of 8 ready · 1 need a server change**).
- **Checks.** `npm test` passes (server: 224 passed, 1 skipped). New `rosterOf` unit test (`server/guildservice.test.mjs`) and `GET /guild` HTTP checks (`server/guild-http.test.mjs`: `401`s, `guild: null`, a guest guild master's roster with `online: true`, `no-store`). `dotnet build` 0 warnings / 0 errors; Godot 4.7.2 `SHELL CHECK ok 1048/1048` against a fresh local Node server (0 server errors), and also against an older server without `/guild` (fallback line shown).
- **Safety.** Only `server/`, `godot/shell/` and docs changed. The web client does not call `/guild`; it is unaffected.

## 2026-12-04 — Godot shell: Guild presence row Ready polish

- **Checklist & tooltips.** Clarified the `guild` row's hover text in `MultiplayerReadiness.cs` to describe what the **Guild presence** line displays (guild name, member and active counts, or **Not in a guild**) after a confirmed `GET /me` check. Added the confirmed timestamp (`ShellTheme.Clock(v.ConfirmedAtMs)`) to `GuildPresenceInset` tooltips in `GuildPanel.cs`.
- **Docs & safety.** Updated the `GET /me` row and `GuildPresenceInset` tooltip note in `godot/shell/README.md` and `docs/obsidian/08 Godot prototype.md`. Preserved confirmed-only updates on `GuildPanel`, static zero-request checklist behavior, and login Bearer token identity; no `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1036/1036` against a fresh local Node server on port 8791 (0 errors in server log), verifying **Guild presence indicator** = **Ready** (`6 of 8 ready · 2 need a server change`), confirmed `GET /me` lighting up Guild presence, and confirmed timestamp in `GuildPresenceInset` tooltip.

## 2026-12-04 — Godot shell: Guild presence row Ready

- **Checklist.** `MultiplayerReadiness.Items` marks `guild` (**Guild presence indicator**) **Ready**; its tooltip now says `GET /me` includes guild data and the line lights up automatically. Summary **6 of 8 ready · 2 need a server change**. Every other row is unchanged. Still built from constants: no request, no game data.
- **Guild panel.** The tooltip for a confirmed reply without guild data now reads "This server's /me reply has no guild data (an older server, or guild data not loaded)."
- **Checks.** `ShellCheck` expects `guild` Ready, and after a confirmed `GET /me` it checks that the presence line follows the reply (`guild` present → real data or **Not in a guild**; absent → **Not available from the server yet**) and that Home's tooltip matches, before and after an outage. `dotnet build` 0 warnings / 0 errors; Godot 4.7.2 `SHELL CHECK ok 1036/1036` against a fresh local Node server on port 8799 (0 server errors).
- **Safety.** Only `godot/shell/` and docs changed; identity stays the login token.

## 2026-12-04 — Server: guild data on `GET /me` polish

- **Response shape.** `membershipOf(accountId)` in `server/guildservice.mjs` now trims `guild.name` (returning `undefined` if blank) and omits `online` when `presence.json` failed to load so the Godot shell displays `In {guild} · N members` instead of a misleading `0 online`. All legacy `/me` fields (`id`, `name`, `kind`, `watchCode`, `motto`, `crest`) remain unchanged.
- **Checks.** Expanded `server/guildservice.test.mjs` (unreadable `presence.json` omits `online`; reading `membershipOf` never bumps `online`) and `server/guild-http.test.mjs` (HTTP `Date` header on `/me`, `401` for invalid Bearer token, signed-in non-member `guild: null` alongside all legacy fields). `npm run test:server` passed (223 passed, 1 skipped); local `node server/index.mjs` web load (`200`), guest sign-in, and `/me` (`200`) passed with 0 errors, and live `GET /` returned `200`.

## 2026-12-04 — Server: guild data on `GET /me`

- **Route.** `GET /me` adds `guild`: `null` (not in a guild) or `{ name, members, online }`. `online` counts members whose guild presence was reported within `ONLINE_WINDOW_MS` (5 minutes) and is never above `members`. The key is omitted only when `guild.json` is not loaded. All existing fields are unchanged; `401` without a valid token is unchanged.
- **Service.** New read-only `membershipOf(accountId)` in `server/guildservice.mjs` reads the existing guild ledger and presence. It settles no build or raid, writes nothing, touches no presence and marks no notice read. No other route changed.
- **Clients.** The web client reads only `name` and `kind` from `/me`, so it is unaffected. The Godot shell's Guild presence line already parses this shape and now shows **Not in a guild** or **In {guild} · N members · N online**.
- **Checks.** New `membershipOf` unit test in `server/guildservice.test.mjs`; `server/guild-http.test.mjs` asserts the full old `/me` shape plus `guild: null`, a `401` without a token, and a guest guild master's `{ name: "Test Hold", members: 3, online: 1 }`. `npm run test:server` 223 passed, 1 skipped (symlink permission).

## 2026-12-04 — Godot shell Multiplayer readiness checklist & next-server-changes polish

- **Checklist.** Clarified `MultiplayerReadiness.Note` (pointing to hover tooltips) and all eight `Detail` strings for at-a-glance readability, and enabled `wrap: true` on `ReadinessTitle_*` in `SettingsPanel.cs` with autowrap verification in `ShellCheck.cs`.
- **Docs.** Added concrete *Implementation & rollout notes* under *Next server changes for multiplayer* in `godot/shell/README.md` and `docs/obsidian/08 Godot prototype.md` (ship `guild` on `GET /me` + `presence.json` online counts first, HTTP `Date` headers + `401` Bearer contract, additive backward compatibility, and `npm run test:server` + `--shell-check` cadence), and updated the `GET /board` endpoint row for **Board presence** + **Board count**.
- **Safety.** Preserved static zero-request checklist behavior, confirmed-only updates across game panels, and login Bearer token identity; no `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1036/1036` against a fresh local Node server on port 8793 (0 errors in server log), verifying checklist contrast (`7.6:1` Day / `8.3:1` Snowy night card, `9.4:1` / `10.4:1` inset), `ReadinessTitle_*` autowrap, and zero requests on open. `npm run test:server` (222 passed, 1 skipped) and live read-only `GET /` (`200`) passed.

## 2026-12-04 — Godot shell Multiplayer readiness checklist

- **Checklist.** **Settings** gains a **Multiplayer readiness** card (`MultiplayerReadiness` card, `ReadinessInset` chip, rows `Readiness_{id}`) from the new `MultiplayerReadiness.cs`. **Ready** (green): Server URL switching, Login token identity, Multiplayer status line, Board presence + count, New client banner. **Needs server change** (amber): Guild presence indicator, Guild roster, Discord sign-in. Summary **5 of 8 ready · 3 need a server change**; each row's tooltip explains why. Settings now scrolls (`SettingsScroll`) so the card fits at 1280×720.
- **Static.** Built once from constants: it never reads a server reply, sends no request and changes no game data. Every other panel still updates only after a confirmed server reply; identity is still only the login token.
- **Docs.** `godot/shell/README.md` and `docs/obsidian/08 Godot prototype.md` add *Multiplayer readiness checklist* and *Next server changes for multiplayer* (`guild` on `GET /me`; safe read-only guild route; desktop Discord sign-in; `online` from `presence.json`; optional own rank on `GET /board`). No server code added.
- **Safety.** No `server/`, `packages/*`, `godot/buildings/` or `godot/core/` code changed; the web client and the Godot prototype are untouched.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1036/1036` against a fresh local Node server on port 8793 (0 errors in server log): checklist identical on open, after a confirmed `GET /me` and after an outage; no request on open; contrast `7.6:1` Day / `8.3:1` Snowy night card, `9.4:1` / `10.4:1` inset.

## 2026-12-04 — Godot shell shared board presence count polish

- **Fallback & wording.** `BoardView.NoRealms` now reads **No realms on the board yet** for a confirmed empty board (`Known && Total == 0`), while missing, unreadable, `404`, or HTML board replies (`!Known`) now return `BoardView.NotAvailable` (**Not available from the server yet**) instead of claiming zero realms. `MapPanel`'s `BoardPresenceInset` tooltip clarifies that both Board presence and Board count update together from the same single read-only `GET /board` reply.
- **Safety.** Preserved dated confirmation, outage retention, and login Bearer token identity; no `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1024/1024` against a fresh local Node server on port 8794 (0 errors in server log), verifying `BoardCount` visibility, `BoardPresenceInset` contrast (`9.4:1` Day, `10.4:1` Snowy night), and the split empty vs unavailable `CountLine` gates. `npm run test:server` (222 passed, 1 skipped) and live read-only `GET /` (`200`) / `GET /board` (`200`) passed.

## 2026-12-04 — Godot shell shared board presence count

- **Count.** Map's `BoardPresenceInset` gains a second line, `BoardCount` (`BoardView.CountLine`): **Board count: 7 realms on the board** (singular **1 realm**). A missing or empty board list reads **Board count: No realms listed yet** (`BoardView.NoRealms`); before any read, **not checked yet**. Home's **Multiplayer** tooltip adds a `Board count:` line under `Board presence:`.
- **Route.** Reuses the existing read-only `GET /board` that **Check board** already sends (login token); no new request, no new route. The count comes from the same `BoardView.Apply` that moves the presence line, so it moves only after a dated server reply; outages keep the last count.
- **Safety.** No `server/`, `packages/*`, `godot/buildings/` or `godot/core/` code changed; the web client is untouched.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1024/1024` against a fresh local Node server on port 8799, including count text before/while pending/after a confirmed read, outage retention, `CountLine` for ranked / unlisted / empty / no-board / dated HTML replies, and `BoardPresenceInset` contrast (`9.4:1` Day, `10.4:1` Snowy night).

## 2026-12-04 — Godot shell New client banner & transition notes polish

- **Banner.** Polished `NewClientBanner` (`Chip` inset) on sign-in and Home with welcoming copy (**Welcome to the new Second Crown client** · *You're trying the new desktop client as it grows to replace the web game. Your account and progress stay shared.* · *The web game is still open for full play at http://129.153.17.72:8787/ whenever you need it.*), enabled `wrap: true` on `NewClientHeadline` for the compact sign-in card, and clarified the **Open old client** button tooltip so it notes the login token is not sent from the app.
- **Transition notes.** Added practical transition notes to `godot/shell/README.md` (*Replacing the old client*) and `docs/obsidian/08 Godot prototype.md` covering token/guest tryout, per-server token scoping on log-out, safe rollback while `packages/*`, `server/`, `godot/buildings/` and `godot/core/` remain untouched, save-format parity verification before switch-over, and independence from `godot/buildings/`.
- **Safety.** Banner holds zero references to `ServerView`, `ServerLink`, or `ShellApi`; game data still updates only after confirmed server replies, and identity stays with the login Bearer token. No `packages/*`, `server/`, `godot/buildings/` or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1022/1022` against a fresh local Node server on port 8795 (0 errors in server log), verifying `NewClientBanner` contrast (`9.4:1` Day, `10.4:1` Snowy night), `NewClientBody` visibility/text, and `NewClientHeadline` wrapping on sign-in and Home. `npm run test:server` (222 passed, 1 skipped) and live read-only `GET /` (`200`) passed.

## 2026-12-04 — Godot shell New client banner & transition notes

- **Banner.** New `NewClientBanner` (`Chip`) under the title on the sign-in card and at the top of Home: **New Second Crown client**, *This is the new Second Crown client, getting ready to replace the old web client.*, *The old web client is still available for now: open http://129.153.17.72:8787/ in a web browser.*, and an **Open old client** button (`OS.ShellOpen`). Fixed text; no request, no server-reply dependency, no game data touched.
- **Transition notes.** *Replacing the old client* section in `godot/shell/README.md` and `docs/obsidian/08 Godot prototype.md`: current state and the six things still needed before the old web client can be removed.
- **Safety.** Game data still changes only after a confirmed server reply (no change to `ServerView`, `ServerLink`, `ShellApi` or any panel's confirmation path). No `packages/*`, `server/`, `godot/buildings/` or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 errors). Godot 4.7.2 `SHELL CHECK ok 1022/1022` against a fresh local Node server on port 8797 (0 errors in server log), including banner contrast (`9.4:1` Day, `10.4:1` Snowy night) on sign-in and Home and unchanged banner text after confirmed replies.

## 2026-12-04 — Godot shell Board presence indicator polish

- **Wording & fallback.** `BoardView.NotAvailable` now reads **Not available from the server yet** (avoiding `"Board presence: Board presence…"`) and empty boards read **Not on the board yet · no realms listed yet**.
- **Confirmation & safety.** `ShellApi.Send` now checks HTTP `401` before `RouteKind.Board` so an expired or refused token on `GET /board` returns `ApiOutcome.SignIn` (returning to sign-in instead of `Unavailable`). Preserved dated confirmation, outage retention, and login Bearer token identity; no `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 passed `SHELL CHECK ok 1016/1016` against a fresh local Node server on port 8796 with 0 unexpected errors in server logs, including `BoardPresenceInset` contrast (`9.4:1` Day, `10.4:1` Snowy night), empty-board wording, and loopback `401` / dated HTML `GET /board` checks. Live read-only checks (`--quit-after 30 -- --server=live`, `GET /board`, `GET /`, `GET /me`) and `npm run test:server` passed.

## 2026-12-04 — Godot shell Board presence indicator

- **Indicator.** `MapPanel`'s **Survey log** card adds `BoardPresenceInset` (`Chip`) with `BoardPresenceDot` (neutral while waiting or unavailable, gold when unlisted, green when ranked), the `BoardPresence` line and a **Check board** button (`BoardCheck`). Home's **Multiplayer** tooltip adds a `Board presence:` line.
- **Route.** Existing read-only `GET /board` with the login token (`ShellApi.Board`, new `RouteKind.Board`; `AppShell.RefreshBoard`). `BoardView` matches rows by the token-confirmed account id: **Rank N of M on the board · P prestige** / **Not on the board yet · M realms listed**. No `board` array, a row without an `id`, or a `404` / web-page reply (a server without the route) shows **Board presence not available yet**.
- **Safety.** Moves only after a dated server reply; timeouts, connection errors, 3xx and 5xx keep the last confirmed line and say why in the footer and tooltip. **Refresh map** still sends only `GET /me`. No `server/`, `packages/*`, `godot/buildings/` or `godot/core/` code changed; the web client is untouched.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` (0 warnings, 0 errors). Godot 4.7.2 `SHELL CHECK ok 1013/1013` against a fresh local Node server on port 8799, including `BoardPresenceInset` contrast (`9.4:1` Day, `10.4:1` Snowy night). `npm run test:server` (222 passed, 1 skipped). Live read-only `GET /board` returned HTTP 200 JSON with a `Date` header.

## 2026-12-04 — Godot shell Guild presence indicator polish

- **Readability & fallback.** `GuildPanel` wraps `GuildPresence` inside a dark `GuildPresenceInset` (`Chip`) with a `GuildPresenceDot` status swatch (neutral while waiting or unavailable, gold when **Not in a guild**, green when **In {guild}**) and a state-aware `GET /me` tooltip. `GuildView.NotAvailable` now reads **Not available from the server yet** (avoiding "Guild presence: Guild data…"), and `ReadPresence` also rejects `online > members` as unreadable.
- **Confirmation & safety.** Preserved the existing same-account `GET /me` confirmation gate and login Bearer token identity; pending, refused, and failed reads leave the indicator unchanged. No `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 passed `SHELL CHECK ok 1002/1002` against a fresh local Node server on port 8797 with 0 unexpected errors in server logs, including `GuildPresenceInset` contrast (`9.4:1` Day, `10.4:1` Snowy night), Home's **Multiplayer** tooltip check, and `online > members` fallback. Live read-only checks (`--quit-after 30 -- --server=live`, `GET /`, `GET /me`) and `npm run test:server` (222 passed, 1 skipped) passed.

## 2026-12-04 — Godot shell Guild presence indicator

- **Indicator.** `GuildPanel`'s **Account check** card adds `GuildPresence`: **Guild presence: not checked yet** → after a confirmed reply, **Guild data not available yet**, **Not in a guild**, or **In {name} · N members · N online** (counts optional). `HomePanel` appends the same line to the **Multiplayer** chip tooltip.
- **Route.** Existing read-only `GET /me` with the login token, already sent by Guild's **Check sign-in**. `GuildView.Apply` reads an optional `guild` key only after the account id, server time and name pass the existing checks. Today's `/me` has no `guild` key, so the live and local servers show **Guild data not available yet**. `POST /api/guild/fetch` was skipped because it advances builds and marks defender notices read.
- **Safety.** Unreadable guild data (blank name, negative count, non-object) falls back to **not available** without blocking the account check. Other accounts, undated, refused and failed replies never move the line. No new server code; `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are unchanged, so the web client and the Godot prototype are unaffected.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 passed `SHELL CHECK ok 1000/1000` against a fresh local Node server (new checks: pre-check line, missing-key fallback after a real `/me`, outage retention, `null` / full / partial / malformed `guild` parsing, other-account and refused gating).

## 2026-12-03 — Godot shell multiplayer status line polish and live endpoint notes

- **Readability & wording.** `HomePanel` adds `ServerLinkDot` beside the **Multiplayer** caption (neutral while waiting, green on **Live**, gold on **Local**, amber on **Custom**) and vertically centers the caption. `ServerLink` softens **Local** / **Custom** `Meaning` text and adds `Tooltip(signedInUrl)`, reused by `AppShell.UpdateServerBadge` to avoid duplicate header lines.
- **Confirmation & safety.** `ServerLink.Confirm` now also rejects non-`http(s)` URLs via `ShellApi.IsValidBase`. `ShellCheck` verifies `ServerLink` contrast (`9.4:1` Day, `10.4:1` Snowy night) and confirms the line stays unchanged during pending `HomeRefresh`, refused `ClaimResearch`, and dead-address refreshes, while updating on confirmed `GET /me` (`Settings` `StyleRefresh` updates `ServerBadge` tooltip). Identity remains `Authorization: Bearer <token>`.
- **Live endpoint docs.** `godot/shell/README.md`, `docs/HANDOFF.md`, `docs/DEV-NOTES.md`, and `docs/obsidian/08 Godot prototype.md` now document `GET /health`, `GET /api` (all 13 wire-1 POST routes), `PUT /profile`, web/cloud routes, and which routes are not yet on the server.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 passed `SHELL CHECK ok 993/993` against a fresh local Node server with 0 unexpected errors in server logs. Read-only live checks (`--quit-after 30 -- --server=live`, `GET /health`, `GET /`, `GET /me`, `POST /api/research/fetch`, `GET /auction`) returned expected responses. `npm run test:server` passed 222 (1 existing Windows symlink skip). No `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.

## 2026-12-03 — Godot shell multiplayer status line and live endpoint list

- **Multiplayer line.** New `ServerLink` records the last confirmed reply (server address, route, server time). **Home** shows it in a `ServerLink` chip above the stores: **Live server (Oracle)** / **Local server (this PC)** / **Custom server** · address · **last confirmed reply HH:MM:SS** (green) or **waiting for the first confirmed reply** (dim). The tooltip explains what live vs local means for other players and names the last confirmed route. The top-bar `ServerBadge` tooltip carries the same line.
- **Confirmation gate.** `AppShell` calls `ServerLink.Confirm` only on the Ok branch after `ServerView.Apply`, `LedgerView.Apply` or an `IAccountCheck.Apply` accepted the reply (research fetch/start/claim, ledger, both Inventory halves, every `GET /me` check). `ShellApp.SignedIn` seeds it from the sign-in reply only when `SettingsView.ApplySignIn` accepts it. Requests still carry the login token as the Bearer identity.
- **Docs.** `godot/shell/README.md` gains **Multiplayer status line** and **Live server endpoints the shell uses** (route, kind, panels, live status). A token-less read-only probe of the live server confirmed `GET /me` (401 JSON), `GET /auction` (401 JSON) and `POST /api/research/fetch` (200 wire JSON).
- **Checks.** `dotnet build` clean. Godot 4.7.2 `SHELL CHECK ok 991/991` against local Node on port 8799, including 5 new multiplayer-line checks (waiting text, ignored replies without a time, confirmed line names the server, an unavailable Refresh leaves the line unchanged). `npm test` passed (exit 0; web app 1,825 tests). No `packages/*`, `server/`, `godot/buildings/` or `godot/core/` code changed; the web client is untouched.

## 2026-12-03 — Godot shell server connection and error feedback polish

- **Connection status.** `LoginScreen` highlights the active **Local** or **Live** preset (`StyleChoice` toggle) and previews the expanded Oracle URL when typing `live`. Inside the shell, the top bar adds `ServerBadge` (**Local**, **Live (Oracle)**, or **Custom** with full URL tooltip), **Home** prefixes its server line with the connection label, **Settings** adds a **Connection** row (`SettingsServerKind`), and **Log out** and footer status lines name which server is being checked or confirmed.
- **Softer error messages & unexpected replies.** `ShellServer` adds `IsLive`, `IsLocal`, `ShortName`, `Describe`, and `DescribeStart`. `ShellApi` uses them for clearer 401, timeout, and unreachable messages (suggesting `node server/index.mjs` or switching to Live when a local server is down), classifies 3xx redirects and non-JSON 200 replies as `Unavailable`, extends `LooksLikePage` to `<head`, and never confirms a view on unexpected replies.
- **Confirmation & safety.** `AppShell.Refresh*` and `StartResearch`/`ClaimResearch` still send the login Bearer token and update views only after a validated server reply; `SignOut` updates `ServerSource` to `saved sign-in`.
- **Checks.** `dotnet build godot/shell/SecondCrownShell.csproj` passed (0 warnings, 0 errors). Godot 4.7.2 passed `SHELL CHECK ok 986/986` against local Node on port 8799 with 0 unexpected errors in server logs, including new `ServerBadge` contrast (`9.4:1` Day, `10.4:1` Snowy night) and loopback `TcpListener` tests for HTML, 302 redirect, plain-text 200, and 502 replies. Read-only live checks (`--quit-after 30 -- --server=live`, `GET /`, `GET /me`, `POST /api/research/fetch`, `GET /auction`) succeeded as expected. `npm test`: sim 1,103 passed, web app 1,825 passed, server 222 passed (1 existing Windows symlink skip). No `packages/*`, `server/`, `godot/buildings/`, or `godot/core/` code changed.

## 2026-12-03 — Godot shell server address setting

- New `ShellServer` picks the start address: `--server=URL` › `SC_SHELL_SERVER` › saved sign-in › `http://localhost:8787`. `live` / `oracle` and `local` are shorthands for `http://129.153.17.72:8787` and `http://localhost:8787`. Invalid flag or environment values are skipped with a warning. Moving to a different server than the saved one clears the saved token.
- A fresh session now defaults to the local server (it was the Oracle address). Existing saved sign-ins keep their address.
- The sign-in screen has **Local** and **Live** buttons beside the address field and a hint such as **Live (Oracle) · SC_SHELL_SERVER**. The buttons only fill the field; nothing is sent until **Sign in** or **Play as guest**.
- `ShellApi` names HTML replies (the live server answers unknown paths with the web game page) as **Server unavailable** with a check-the-address / older-server message. Such replies never confirm a change.
- Verified read-only against the live server: `GET /me` and `POST /api/research/fetch` with a bad token answer 401 in the shapes the shell expects (**Wrong token** / sign in again), and an unknown `/api/*` path answers the HTML page. Godot 4.7.2 passed all windowed checks against local Node, including 11 new server-setting checks. No server, `packages/*`, `godot/buildings/` or `godot/core/` code changed.

## 2026-12-03 — Godot shell Map contrast and refresh feedback

- The six atlas cards use a larger **Location features** heading. The mountain ridge and marsh lily pads have more contrast, and the water, mist and boat move more gently.
- The **Survey log** labels its timestamp **Account confirmed at**. Both **Refresh map** controls use the login Bearer token. Pending or failed reads retain the previous account confirmation, and a dated reply for the same account clears the failure. The locations stay fixed previews.
- The windowed check covers a style switch and navigation to Home during a pending retry. It verifies that the Map reply updates the Survey log without publishing a new Home snapshot, and checks the six cards and icons in both styles.
- Godot 4.7.2 passed all 991 windowed checks against local Node. Location features insets measured 9.4:1 in Day and 10.4:1 in Snowy night. The ridge measured 5.4:1 and the lily pads 4.8:1 in both styles. The legacy web entry returned HTTP 200, and the server logged zero unexpected errors.

## 2026-12-03 — Godot shell Map location cards and living map icons

- **Survey log** (`godot/shell/scripts/MapPanel.cs`). The old **Account check** card is now a **Survey log**: **Last confirmed at**, **Signed in as …**, a green **Refresh map** button and a separate pending/error inset (**Checking your account…**, **Refresh unavailable. … Showing the last confirmed account and time.**). The footer button reads **Refresh map** on this panel. The panel now scrolls.
- **Location cards.** Six preview cards on a three-column **Realm atlas**: **The Hold** (Settlement), **Greenwood** (Woodland), **Barrow Hills** (Highland), **Greyspire** (Peak), **Saltmere Coast** (Shore) and **Mirefen** (Wetland). Each has a living map icon, a gold title, a type chip, a short description, a dark **Found here** inset and a status line that reads **Account unconfirmed** until the server confirms the account, then **Preview only**. The text is fixed preview copy; nothing claims a location is explored or owned.
- **Living map icons** (`RegionIcon.cs`, now a 52 px well). New kinds: **Mountain** (a pale rock peak with a snowcap and a dark ridge line; mist drifts past, a glint pulses on the snow and a bird circles), **Coast** (an aqua sea with rolling foam lines; a dark-hulled boat bobs under an ivory sail beside a sand spit while a gull glides) and **Marsh** (a pale green pool with deep green lily pads that bob, a widening ripple, swaying cattail reeds and a drifting marsh light). Hold, Forest and Hills are unchanged. Key marks and accents keep fixed colours in both styles; Snowy night adds one faint flake. At most 30 redraws per second, paused while hidden, no requests.
- **Confirmation.** `AppShell.RefreshMap` is still `CheckAccount` (read-only `GET /me` with the login Bearer token; no map route on the server). Only `MapView.Apply` (same account, nonblank name, server `Date`) changes the log and card status lines; pending reads and outages keep the last confirmed check, and a 401 returns to sign-in. Login, Home, Research, Bank, Inventory, Character, Combat, Skills, Guild, Quests, Events and Settings code paths are unchanged.
- **Check.** Godot 4.7.2 passed all 962 windowed checks against a fresh local Node. The Map step covers both **Refresh map** controls, unchanged cards and status lines while pending, outage retention with feedback contrast in both styles, a style switch during a footer retry, and a retry with a newer server time. The style pass scrolls each card into view and measures card, found-here inset (9.4:1 Day, 10.4:1 Snowy night), icon key marks against the well (9.9:1 or better) and accents against what they sit on (mountain ridge 4.6:1, boat hull 5.9:1, lily pads 3.6:1), plus the redraw cap. `npm test`: web app 1,825 and sim 1,103 passed; Node 222 passed, 1 skipped. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Events contrast and refresh feedback

- The six preview cards label their dark insets **Example timing**. Larger omens move more gently, with dimmer rain, sparks and chaff, a steadier comet tail, and clearer banner, sheaf and moon details.
- Both **Refresh events** controls check the account with its login Bearer token. The log explains what it is checking and retains the last confirmed account and time through failures. A valid retry clears the error. Preview text and example timing stay fixed.
- The windowed check verifies that changing style during a pending retry sends no additional request and preserves the confirmed view. It measures all six cards, timing insets, omens and outage feedback in both styles.
- Godot 4.7.2 passed all 941 windowed checks against local Node. Timing insets measured 9.4:1 in Day and 10.4:1 in Snowy night. The raid stripe and moon shadow measured 4.9:1 and 5.0:1 in both styles. The web app and sim suites passed 1,825 and 1,103 tests respectively. Node passed 222 tests with one symlink-permission skip and logged zero unexpected errors during the shell run.

## 2026-12-03 — Godot shell Event cards and living omens

- **Event log** (`godot/shell/scripts/EventsPanel.cs`). The old **Account check** card is now an **Event log**: **Last confirmed at**, **Signed in as …**, a green **Refresh events** button and a separate pending/error inset (**Refreshing events…**, **Refresh unavailable. … Showing the last confirmed sign-in time.**). The footer button reads **Refresh events** on this panel. The panel now scrolls.
- **Event cards.** Six preview cards on a three-column **Event board**: **Gathering Storm** (Weather), **Harvest Festival** (Festival), **Border Raid** (Threat), **Red Comet** (Omen), **Golden Harvest** (Season) and **Blood Moon** (Omen). Each has a living omen, a gold title, a type chip, a short description, a dark time inset (e.g. **When · once each season**) and a status line that reads **Account unconfirmed** until the server confirms the account, then **Preview only**. The text is fixed preview copy; nothing claims an event is scheduled.
- **Living omens** (`EventOmen.cs`). New kinds: **Comet** (a pale-gold head with a solid ember tail glides along its path while two faint stars twinkle), **Harvest** (a gold wheat sheaf tied with a green band leans in the wind while chaff drifts off) and **Blood moon** (a crimson shadow slides across an ivory moon inside a faint red haze). Storm, Festival and Raid are unchanged. Key marks and accents keep fixed colours in both styles; Snowy night adds one faint flake. At most 30 redraws per second, paused while hidden, no requests.
- **Confirmation.** `AppShell.RefreshEvents` is still `CheckAccount` (read-only `GET /me` with the login Bearer token; no events route on the server). Only `EventsView.Apply` (same account, nonblank name, server `Date`) changes the log and card status lines; pending reads and outages keep the last confirmed check, and a 401 returns to sign-in. Login, Home, Research, Bank, Inventory, Character, Combat, Skills, Guild, Quests, Map and Settings code paths are unchanged.
- **Check.** Godot 4.7.2 passed all 910 windowed checks against local Node. The Events step covers both **Refresh events** controls, unchanged cards and status lines while pending, outage retention with feedback contrast in both styles, and a footer retry with a newer server time. The style pass scrolls each card into view and measures card, time inset (9.4:1 Day, 10.4:1 Snowy night), omen mark (4.5:1), accent (3:1) and the Raid stripe and Blood Moon shadow against their key marks (3.5:1 and 3.6:1), plus the redraw cap. `npm test`: 222 passed, 1 skipped. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Quests contrast and refresh feedback

- Quest titles and type chips sit beside larger icons. Brighter descriptions and dark goal insets use the full card width. The scroll, banner, chest, sword, map and crown move more gently. The map keeps its route and destination visible, and the chest has a clearer lock.
- Both **Refresh quests** controls check the signed-in account with the login Bearer token. The log keeps the confirmed name and server time through pending and failed reads. A valid reply updates the check and shows **Preview only** on the cards. Quest progress remains unavailable.
- The windowed check verifies the first read, outage retention and a footer retry with a newer server time. It samples the feedback inset and all six cards and icon details in both styles.
- Godot 4.7.2 passed all 888 windowed checks against local Node. Goal insets measured 9.4:1 in Day and 10.4:1 in Snowy night. All 13 Node regression tests passed, and the server logged zero unexpected errors.

## 2026-12-03 — Godot shell Quest cards and living quest icons

- **Quest log** (`godot/shell/scripts/QuestsPanel.cs`). The old **Account check** card is now a **Quest log**: **Last confirmed at**, **Signed in as … · 6 quests in preview**, a green **Refresh quests** button and a separate pending/error inset (**Refreshing quests…**, **Refresh unavailable. … Showing the last confirmed sign-in time.**). The footer button reads **Refresh quests** on this panel. The panel now scrolls.
- **Quest cards.** Six preview cards in a three-column **Quest board**: **First Steps** (Tutorial), **Daily Muster** (Daily), **Supply Cache** (Reward), **Wolf Bounty** (Bounty), **The Old Roads** (Journey), **The Second Crown** (Story). Each has a living icon, a gold title, a type chip, a one-line description, a dark goal inset (e.g. **Goal · 5 wolves**) and a status line. The status line reads **Awaiting the first confirmed read** until the server confirms the account, then **Preview · progress not tracked by the server yet**. The quest text is fixed preview copy; nothing claims progress the server does not track.
- **Living quest icons** (new `QuestIcon.cs`, replacing `QuestScroll.cs`). 48 px, opaque gold-rimmed well. Scroll: parchment unrolls while a third ink line writes (the old scroll). Banner: a cream pennant with an ink chevron ripples on a gold-tipped pole. Chest: the lid lifts and a gold glint rises. Sword: a silver blade bobs as a glint slides down its edge. Map: a dashed ink route draws itself to a pulsing X. Crown: a gleam sweeps a gold crown with tinted jewels. Key marks and dark details keep the same colours in Day and Snowy night; Snowy night adds one faint flake. At most 30 redraws per second, paused while hidden, no requests.
- **Confirmation.** Both **Refresh quests** controls are the read-only `GET /me` with the login Bearer token (`AppShell.RefreshQuests`, unchanged path; the server has no quest route). Only `QuestsView.Apply` (same account, nonblank name, server `Date`) changes the log and card status lines; pending reads and outages keep the last confirmed check, and a 401 returns to sign-in. Login, Home, Research, Bank, Inventory, Character, Combat, Skills, Guild, Events, Map and Settings code paths are unchanged.
- **Check.** The Quests step checks every card part, six distinct motifs, that **Refresh quests** sends one request and leaves the log and status lines untouched until the reply, the confirmed log afterwards, and outage retention. The style loop scrolls each card into view and measures the card, goal inset, icon key mark (4.5:1) and dark detail (3:1) in both styles, plus the redraw cap. `dotnet build` passes with no warnings. The windowed Godot check was not run on this machine (no Godot install); run it before relying on screenshots. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Research contrast and refresh feedback

- Research cards brighten the paid costs and durations in their dark insets. Wrapped costs keep each amount with its resource name, and status badges can wrap beside **Start** and **Claim**. The icons move more gently, with clearer banner stitching, steady scroll ink and a darker map beacon.
- Both **Refresh research** controls keep the last confirmed cards and stores visible. The desk shows pending, refused or unavailable reads in a separate inset. A valid later snapshot clears the old error. The login token, server clock and persisted Start and Claim confirmations still govern the shared research view.
- The windowed check scrolls every tech card into view before measuring it. The refresh test changes the test account's Gold on Node and verifies that Research publishes the balance to Home and Inventory only after confirmation.
- Godot 4.7.2 passed all 844 windowed checks against local Node. Cost and time insets measured 9.4:1 in Day and 10.4:1 in Snowy night. The server logged zero unexpected errors, and all 13 Node regression tests passed.

## 2026-12-03 — Godot shell Research cards and living research icons

- **Research desk** (`godot/shell/scripts/ResearchPanel.cs`). A card above the grid shows **Last confirmed at**, **n of 6 complete** with the active tech (time left or ready to claim) and a green **Refresh research** button. The footer button now reads **Refresh research** on this panel. While a read runs the desk says **Refreshing research…** and every card keeps its last confirmed status; a refused or failed read shows the reason and **Showing the last confirmed research.**
- **Research cards.** Each card: living icon, gold title, a type chip (**Drill**, **Herbal**, **Smithing**, **Scholar**, **Watch**, **Lore**), a one-line description (e.g. "Daily drills on the muster field sharpen every blade."), **Bonus · +2 Attack**, requirements, a dark inset with **Cost · 60 Food · 40 Wood** (or **Paid · …**) and the time, then a status badge beside **Start** or **Claim**. The tooltip repeats the type, description and status. Type chips and descriptions are fixed shell text; costs, times and statuses come from `research.json` and the server.
- **Living research icons** (`TechIcon.cs`). Watch Rota is now a brass **lens** sweeping a parchment watch map; the red beacon grows under the glass and a glint crosses it every few seconds (replaces the hourglass). Field Drills banner, Herb Lore flask, Tempered Steel gear, Scribes' Ledger quill on a scroll, Royal Library star over a tome and the open-book fallback are unchanged. Opaque gold-rimmed well, one faint flake in Snowy night, at most 30 redraws per second, no requests.
- **Confirmation.** New `AppShell.RefreshResearch` wraps the same read-only `POST /api/research/fetch` (login Bearer token) and records `LastResearchRead` / `ResearchRefreshing`; only `ServerView.Apply` changes the cards. Start and Claim are unchanged. Login, Home, Bank, Inventory, Character, Combat, Skills, Guild, Quests, Events, Map and Settings code paths are unchanged.
- **Check.** The Research step checks every card's type chip, description, bonus, cost inset and badge, distinct motifs (Watch Rota = Lens), that **Refresh research** sends one request and leaves cards untouched until the reply, the confirmed desk afterwards, and outage retention with the desk message. The style loop samples the desk's contrast in Day and Snowy night alongside the cards and icon marks (Lens key colour is the same brass that passed as the hourglass sand). `dotnet build` passes with no warnings. The windowed Godot check was not run on this machine (no Godot install); run it before relying on screenshots. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Bank readability and confirmation feedback

- Ledger amounts sit in dark insets. The tag, coins, sack and scales move more gently, and the withdrawal note keeps its ink cross visible throughout the loop.
- **Refresh ledger** sits beside the last confirmed time. Pending and failed checks retain vault balances, card nodes and first-seen times. A refused guest sees why the listings are unavailable.
- The windowed check brings each of the five sample cards fully into view before measuring it. A disposable Discord-linked account verifies the populated ledger and retention through pending reads and outages.
- Godot 4.7.2 passed all 790 windowed checks against local Node. Amount insets measured 9.4:1 in Day and 10.4:1 in Snowy night. The rendered icon marks measured at least 10.6:1. All 13 Node regression tests passed, and the server logged zero unexpected errors.

## 2026-12-03 — Godot shell Bank ledger cards and living ledger icons

- **Ledger cards** (`godot/shell/scripts/BankPanel.cs`). Each card in **Recent listings** shows a living icon, a gold title naming the entry type and item (**Listing · Iron**, **Sale · Banners**, **Purchase · Relics**, **Market sale · Iron**, **Withdrawal · Iron**), the **Open** / **Sold** / **Withdrawn** badge, a short amount line (**2 Iron · asking 15 gold**, **1 Banner for 40 gold**, **4 Iron · was 12 gold**), the full entry sentence (bright when it involves you) and **First seen**. The tooltip repeats the title and amount.
- **Entry types** (`LedgerView.Entry`, new `LedgerKind`). Open listings are **Listing**. A sold lot is your **Sale**, your **Purchase**, or a **Market sale** between other players. A cancelled lot is a **Withdrawal**. Every number comes from the confirmed listing; the practice exchange has no deposit or interest records, so the shell shows none.
- **Living ledger icons** (new `LedgerIcon.cs`, replacing `InkPip.cs`). 46 px, opaque gold-rimmed well. Listing: a cream price tag swings from a gold nail. Sale: a gold coin drops onto a stack and glints as it lands. Purchase: a tied burlap sack settles with a small bounce as a gold coin arcs away. Market sale: silver scales tip slowly between a gold weight and a cream bundle. Withdrawal: a cream note slides toward a gold slot while an ink cross is struck through it and fades. Snowy night adds one faint flake. At most 30 redraws per second; paused while hidden; no requests.
- **Confirmation (unchanged).** Both **Refresh ledger** buttons send the login Bearer token on read-only `GET /auction`. Only a complete HTTP 200 for the same account with the server's `Date` changes the cards; pending and failed reads keep the last confirmed ledger.
- **Check.** The Bank step builds five sample cards from `LedgerView.Entry` (one per type) and checks the type, title, amount, badge, sentence and time, card contrast, badge contrast, icon mark (4.5:1) and icon detail (3:1) in both styles, plus icon cadence; fixture replies check that confirmed listings become Sale, Listing, Purchase and Withdrawal cards. Computed against both wells, icon marks are 10.6:1 or better and details 4.4:1 or better. `dotnet build` passes with no warnings. The windowed Godot check was not run on this machine (no Godot install); run it before relying on the screenshots. Login, Home, Research, Inventory, Character, Combat, Skills, Guild, Quests, Events, Map and Settings code is unchanged. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Guild roster contrast and sign-in feedback

- The roster preview shows each role description in a dark inset and explains in one place that member lists are unavailable. The crown glint and pennant ripple are gentler, the shield star stays steady, and the quill returns smoothly between signatures.
- Both refresh controls read **Check sign-in**. The login Bearer token is used for the same read-only account check. Pending and failed reads preserve the last confirmed name and time. The role cards stay fixed when the server confirms sign-in.
- The windowed check samples the four role descriptions and icon details in Day and Snowy night and checks account confirmation and outage retention with the preview intact.
- Godot 4.7.2 passed all 734 windowed checks against local Node. Role-description insets measured 9.4:1 in Day and 10.4:1 in Snowy night. The main icon marks measured at least 12.2:1. All 13 Node regression tests passed, and the server logged zero unexpected errors.

## 2026-12-03 — Godot shell Guild roster cards and living roster icons

- **Layout** (`godot/shell/scripts/GuildPanel.cs`). Guild is now a scrolling page: **Account check** with the confirmed account line and a green **Refresh roster** button, then a **Roster** card with a 2-column grid of four role cards, then **Planned** (Treasury, Halls).
- **Roster cards.** **Leader** ("Sets the guild's course and calls the raids."), **Officer** ("Keeps the treasury and welcomes recruits."), **Member** ("Builds the halls and rides on raids.") and **Recruit** ("New arrivals serving their trial."). Each card shows a living icon, a gold title, a short role line and a dark status inset: **Not checked yet** before a confirmed read, then **No names listed yet · checked 04:35:08**. Cards have no buttons and send nothing.
- **Living roster icons** (new `RosterIcon.cs`, replacing `GuildBanner.cs`). 52 px, opaque gold-rimmed well. Leader: a gold crown with ruby jewels bobs while a glint runs along the band. Officer: a silver-rimmed blue shield whose silver star twinkles under a passing sheen. Member: a crimson swallowtail pennant with a cream chevron ripples from a cream pole. Recruit: a quill signs beneath a printed line on a parchment strip, lifts, and the ink fades before the next loop. Snowy night adds one faint flake at the well's edge. At most 30 redraws per second; paused while hidden; no requests.
- **Confirmation.** The panel **Refresh roster** and the footer **Refresh roster** (renamed from **Check sign-in**) send the login Bearer token on read-only `GET /me`. Only a dated HTTP 200 for the same account with a nonblank name changes the account line and every card's status inset. Pending reads show **Refreshing the roster with the server…**; failures keep the last confirmation and say why. The server has no read-only roster route, so no names are listed yet.
- **Check.** The Guild step checks four cards (title, role line, icon role and size, no buttons), insets that stay **Not checked yet** while pending, change only with the confirmed reply and survive an outage, a footer refresh and reopening the panel. The style pass measures each card, status inset, icon mark and icon detail, then scrolls to **Planned**. Godot 4.7.2 passed all 709 windowed checks against local Node. Roster cards measured 7.6:1 (Day) and 8.3:1 (Snowy night), insets 9.4:1 and 10.4:1, icon marks 12.1:1 or better, icon details 4.9:1 or better (3:1 required), and the four icons stayed at 30 redraws per second. Login, Home, Research, Bank, Inventory, Character, Combat, Skills, Quests, Events, Map and Settings checks pass unchanged. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Skills contrast and sign-in feedback

- Each skill groups its unavailable level, XP and wider empty track in one dark inset. The account card shows the single confirmed sign-in time.
- Both refresh controls read **Check sign-in**. A confirmed same-account reply updates the timestamp. Pending checks and outages retain the previous confirmation and all six previews.
- Fishing has a shallower, slower leap, softer ripples and a fainter splash. The other skill effects and Snowy night flakes are quieter. The windowed check measures XP labels and track edges against the inset in both styles.
- Godot 4.7.2 passed all 723 windowed checks against local Node. XP track outlines measured 5.8:1 in Day and 6.3:1 in Snowy night. The labels measured at least 9.3:1, and the Fishing icon measured at least 14.4:1. All 13 Node regression tests passed, and the server logged zero unexpected errors.

## 2026-12-03 — Godot shell Skills cards and living skill icons

- **Layout** (`godot/shell/scripts/SkillsPanel.cs`). Skills is now a scrolling page like Combat: the **Account check** card moves to the top with **Last confirmed sign-in** and a green **Refresh** button, followed by a **Skills** heading and a 3-column grid of skill cards.
- **Skill cards.** Six cards: Farming, Woodcutting, Mining, **Fishing** (new), Combat and Research. Each shows a 64 px living icon, a gold title, a short description, **Level —** beside an empty XP bar and **— XP**, and a dark status inset: **XP unavailable · not checked yet** or **XP unavailable · checked at 04:02:37**. Cards have no buttons and send nothing.
- **Living skill icons** (`SkillIcon.cs`). New **Fishing** motif: a silver fish leaps in an arc over two rippling water lines, turns and leaps back, with a small splash at take-off; it stays fully drawn for the whole loop. The other five motifs are unchanged. All six share the opaque gold-rimmed well, two faint flakes in Snowy night, the 30 redraws per second cap and pause while hidden.
- **Confirmation.** The panel **Refresh** and the footer **Refresh skills** (renamed from **Check sign-in**) send the login Bearer token on read-only `GET /me`. Only a dated HTTP 200 for the same account changes the confirmed time and every card's status line. Pending and failed reads keep the last confirmation and say why. Skill XP is not on the server, so level and XP stay **—**.
- **Check.** The Skills step checks six cards (title, description, icon kind and size, no buttons), **Level —**/**— XP**/empty bars, that every inset line stays unconfirmed while pending, changes only with the confirmed reply and survives an outage and a footer refresh, and the `StatusLine` fixture. The style pass also measures each status inset. Godot 4.7.2 passed all 699 windowed checks against local Node. Skill cards measured 7.6:1 in Day and 8.3:1 in Snowy night, status insets 9.4:1 and 10.4:1, the Fishing mark 14.4:1 or better, and all six icons stayed at 29 redraws per second. The login, Home, Research, Bank, Inventory, Character, Combat, Guild, Quests, Events, Map and Settings checks pass unchanged. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Combat contrast and sign-in feedback

- Zone descriptions sit in dark insets, and **Preview** keeps its local selection and gold highlight. The fight cards keep their **Soon** labels through account checks.
- Both refresh controls read **Check sign-in**. Only the account card shows the confirmed time. Progress and failure feedback appear separately while the last confirmation stays visible.
- The mountain trail stands out against the rock. The campfire flicker, sword glint, shield pulse and banner ripple are calmer. The windowed check samples icon details and card insets in both styles and exercises a preview switch during a pending read.
- Godot 4.7.2 passed all 704 windowed checks against local Node. Zone and fight insets measured 9.4:1 in Day and 10.4:1 in Snowy night. The pass trail measured 4.4:1 in both styles. All 13 Node regression tests passed, and the server logged zero unexpected errors.

## 2026-12-03 — Godot shell Combat zone and fight cards with living combat icons

- **Layout** (`godot/shell/scripts/CombatPanel.cs`). Combat is now a scrolling page: the **Account check** card moves to the top and gains **Last confirmed sign-in** beside **Refresh status**. **Zones** keeps the Forest and Mountain pass cards and **Preview**; each status line now sits in a dark inset. The old **Planned** list (Hero, Expeditions, Raids) is replaced by a **Fights** row of three cards. `CombatPanel` now derives from `ShellPanel` instead of `PlaceholderPanel`.
- **Fight cards.** **Training duel**, **Hold defence** and **Banner raid** each show a 56 px living icon, a gold title, a one-line description and a status inset: **Soon · not checked yet** or **Soon · confirmed at 14:02** (green). They have no buttons and send no request.
- **Living combat icons** (`CombatIcon.cs`, new). Drawn in code in the same opaque gold-rimmed well as the other icons. **Duel**: a steel sword with a gold guard that rocks like a salute while a glint runs up the blade. **Defence**: a round steel shield with gold rivets and a bronze-ringed gold boss that swells slowly. **Raid**: an ivory swallowtail banner with a red chevron that ripples on its pole. Snowy night adds two faint flakes. The icons redraw at most 30 times per second and pause while hidden.
- **Confirmation.** Unchanged. Both **Refresh status** buttons send the login Bearer token on read-only `GET /me`. Only a dated HTTP 200 for the same account changes the check time and the zone and fight status lines; pending and failed reads keep the last confirmation.
- **Check.** The Combat step now also checks the three fight cards (title, description, status, icon, no button) on open, that their lines stay unconfirmed while pending and change only with the confirmed reply, and the `FightStatusLine` fixture. `Backgrounds` scrolls the fights into view (new captures `shell_combat_fights_day/night.png`) and measures each card, status inset, icon mark and icon detail and the icon redraw cap. Godot 4.7.2 passed all 672 windowed checks against local Node (the optional Discord-token bank path was not run). Fight cards measured 7.6:1 in Day and 8.3:1 in Snowy night, icon marks 13.5:1 or better, icon details 4.2:1 or better, and the icons stayed at 29 redraws per second. The login, Home, Research, Bank, Inventory, Character, Skills, Guild, Quests, Events, Map and Settings checks pass unchanged. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Character readability and confirmation polish

- The hero card shows one confirmed profile check time, with progress and failures on a separate line. The Account, Motto and Crest cards align their headings and put confirmed details in dark insets. Opening Character while idle clears old footer feedback.
- The helm and shield move less, the shield star sits against a darker crest field, and the Motto scroll keeps two steady ink lines while a third writes and fades.
- Both **Refresh character** controls keep their labels while waiting for confirmation. The windowed check measures the card insets and icon details in both styles and exercises confirmed changes, outage retention and rim clearing on exit.
- Godot 4.7.2 passed all 666 windowed checks against local Node. Identity inset contrast measured 9.4:1 in Day and 10.4:1 in Snowy night, and the sampled visor, ink and shield star measured at least 6.9:1. All 13 Node regression tests passed, and the local server logged zero unexpected errors.

## 2026-12-03 — Godot shell Character cards and living character icons

- **Hero card** (`godot/shell/scripts/CharacterPanel.cs`). The hero card keeps the living `HeroPortrait`. Beside it are a gold **HERO** caption, the confirmed name, a title line built from the confirmed account type and crest (for example **Guest of the Moon crest**), and a status line that reads **Server confirmed · checked 14:02** or **Not confirmed yet**. **Last profile check** and **Refresh character** stay on the card.
- **Identity cards.** The old field grid is now three cards in a row: **Account**, **Motto** and **Crest**. Each has a 58 px living icon, a gold title, a one-line description, the confirmed value and a status line: **Not confirmed yet**, **First confirmed check**, **Unchanged at the last check** or **Changed at the last check** (green).
- **Living character icons** (`CharacterIcon.cs`, new). These are drawn in code in the same opaque gold-rimmed well as the other icons. **Account** is a helmed figure that breathes, with a swaying plume. **Motto** is a scroll whose ink lines write themselves out under a dipping quill. **Crest** is a heater shield in the confirmed crest's colour (`HeroPortrait.BannerFor`), with a silver rim, a slowly turning ivory star and a passing glint. Snowy night adds two faint flakes. The icons redraw at most 30 times per second and pause while hidden.
- **Confirmed-change glow.** `ProfileTrend` (in `CharacterPanel.cs`) compares each confirmed `CharacterView.Revision` with the one before it. When a fresh confirmed check changes a card's value, that icon's rim glows green for 1.15 s. The first check, pending reads, refused or failed reads and plain redraws never light a rim.
- **Confirmation.** Unchanged. Both **Refresh character** buttons send the login Bearer token on read-only `GET /me`. Only a dated HTTP 200 for the same account changes the cards.
- **Check.** The Character step now also checks the three cards and icons on open, the title and status lines, that no icon glows after the first check, during the pending footer refresh or during the outage, and that only the Motto and Crest icons glow after the disposable profile edit. It adds `ProfileTrend` and `TitleFor` fixtures. The stats preview is scrolled into view before its contrast is measured (new captures `shell_character_stats_day/night.png`). Godot 4.7.2 passed all 628 windowed checks against local Node (the optional Discord-token bank path was not run). Character cards measured 7.6:1 in Day and 8.3:1 in Snowy night, the icon marks 14.7:1 or better, and the icons stayed at 29 redraws per second. The login, Home, Research, Bank, Inventory, Combat, Skills, Guild, Quests, Events, Map and Settings checks pass unchanged. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-03 — Godot shell Inventory readability and refresh feedback

- Inventory groups each confirmed amount and its signed change in a dark inset. The banner chevron has a dark outline and a gentler ripple. The relic halo and mote are slower and dimmer.
- Both **Refresh inventory** buttons keep their labels. Pending and incomplete feedback sits beside the panel button while the confirmation times stay visible. Validated stores and vault replies publish after both requests finish. A failed source retains its last confirmed snapshot.
- The windowed check measures the card, inset and icon contrast in both styles and covers pending reads, a guest vault refusal, outage retention and a confirmed Discord-linked vault.
- Godot 4.7.2 passed all 635 windowed checks against local Node. Balance inset contrast measured 9.4:1 in Day and 10.4:1 in Snowy night. Rendered icon marks measured at least 7.2:1. All 13 Node regression tests passed, and the local server logged zero unexpected errors.

## 2026-12-02 — Godot shell Inventory item descriptions and confirmed-change glow

- **Clearer cards** (`godot/shell/scripts/InventoryPanel.cs`). Each of the six item cards keeps its name, **Store** or **Vault** badge, confirmed amount and change line. A new short description sits under the name (`InventoryDescription_<item>`, from `InventoryPanel.Descriptions`). The card tooltip repeats it. The icon well grows from 56 to 60 px (`InventoryPanel.IconEdge`). Home stays at 64 px.
- **Living icons** (`ResourceIcon.cs`, unchanged motifs). Inventory now calls `ResourceIcon.Pulse` when a fresh confirmed snapshot arrives. A gain lights the rim green and spending lights it amber for 1.15 s. Store items follow `StoreTrend.Observe` and vault items follow `VaultTrend.Observe`, which now also returns true only for a new confirmed snapshot. Pending, refused and failed reads and plain redraws never light a rim.
- **Confirmation.** Unchanged. Both **Refresh inventory** buttons send the login Bearer token on read-only `POST /api/research/fetch` and `GET /auction`. Cards change only through the validated `ServerView` and `LedgerView`.
- **Check.** The Inventory step now also checks every description and the 60 px wells on open. It checks that the Gold icon stays unlit through both pending requests, that only Gold glows green after the confirmed 300 → 320, and that a footer refresh during an outage lights nothing. Godot 4.7.2 passed all 598 windowed checks against local Node (the optional Discord-token bank path was not run). Inventory cards measured 7.6:1 in Day and 8.3:1 in Snowy night, icon marks 7.6:1 or better, and icons stayed at 29 redraws per second. The login, Home, Research, Bank, Character, Combat, Skills, Guild, Quests, Events, Map and Settings checks pass unchanged. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-02 — Godot shell Home balance and confirmation polish

- The confirmed resource amounts sit in dark **In store** insets. The pending message sits beside **Refresh stores** while the confirmed time, balances and changes stay in place.
- The wheat and sprout sway less, the stone glint is dimmer, and the coin turns more slowly and stays closer to face-on. The brief green or amber highlight stays on the rim. It clears when Home is hidden or when a later confirmed snapshot shows no change.
- The windowed check exercises a confirmed gain and decrease, verifies that leaving Home clears the rim highlight, and measures the balance insets and icon marks in Day and Snowy night.
- Godot 4.7.2 passed all 622 windowed checks against local Node. The balance insets measured 9.4:1 in Day and 10.4:1 in Snowy night. All 13 Node regression tests passed, and the local server logged zero unexpected errors.

## 2026-12-02 — Godot shell Home resource cards: clearer labels and confirmed-change glow

- **Clearer cards** (`godot/shell/scripts/HomePanel.cs`). Each Food, Wood, Stone and Gold card now shows the store name, a plain-words line saying what the store is for (`ResourceRole_<store>`, e.g. **Feeds your people and soldiers**), the change line, and on the right the confirmed amount under a small gold **IN STORE** caption (`ResourceCaption_<store>`). The icon well grows from 56 to 64 px on Home (`HomePanel.IconEdge`); Inventory keeps 56 px.
- **Living icons** (`godot/shell/scripts/ResourceIcon.cs`). The sack, log, ashlar and coin animations are unchanged. New `ResourceIcon.Pulse(change)` lights the well's rim for 1.6 s (green for a gain, amber for spending) and fades. `StoreTrend.Observe` now returns true only for a fresh confirmed snapshot, and Home pulses only then, so pending, refused and failed reads and plain redraws never light an icon. The glow shares the 30 Hz motion cap.
- **Confirmation.** Both **Refresh stores** buttons still send the login Bearer token on read-only `POST /api/research/fetch` (the existing read that returns stores; `GET /me` carries no stores). The cards change only through the validated `ServerView`.
- **Check.** Home now also checks the role lines, captions and 64 px icons, that an unchanged confirmed copy lights nothing, that the Stone icon stays unlit while its refresh is pending, that only Stone glows (amber) after the confirmed 70 → 60, and that a footer refresh during an outage lights nothing. Godot 4.7.2 passed all 585 windowed checks against local Node (the optional Discord-token bank path was not run). Home measured 7.9:1 in Day and 8.2:1 in Snowy night; the icons stayed at 28–30 redraws per second. Login, Research, Bank, Inventory, Character, Combat, Skills, Guild, Quests, Events, Map and Settings checks are unchanged and pass. `packages/*`, `server/`, `godot/buildings/` and `godot/core/` are untouched.

## 2026-12-02 — Godot shell Settings contrast and confirmation polish

- The active style has a stronger gold outline and the button itself identifies the choice. Settings saves the style locally, even while an account check is pending.
- **Account confirmed at** has its own dark row. **Check sign-in** uses the same authenticated read from the Style card, Account card or footer. Pending and failed checks leave the last confirmed time visible.
- The study's candle flicker and drifting motes are gentler. The windowed check measures the confirmation row and button contrast in both styles and exercises a style change during a pending read.
- Godot 4.7.2 passed all 608 windowed checks against local Node. The confirmation row measured 9.0:1 in Day and 9.9:1 in Snowy night. All 13 Node regression tests passed and the local server logged zero unexpected errors.

## 2026-12-02 — Godot shell Settings theme controls and confirmed status line

- **Active style.** The **Style** card marks the active style: its button reads **Day · active** or **Snowy night · active** (the pressed toggle keeps its gold frame), and a new **Active style: …** line (`StyleActive`) sits under the buttons. Tooltips say which style is active or what a press switches to. Switching style still sends no request.
- **Confirmed status line.** New row under the buttons (`StyleStatusRow`): **Last confirmed check: HH:MM:SS · at sign-in** or **· server confirmed** (`StyleConfirmed`), with a **Refresh** button (`StyleRefresh`). The line reads only `SettingsView.ConfirmedAtMs`, so it changes only after the server confirms. Pending and failed reads show on a separate line (`StyleReadStatus`): **Waiting for the server…**, or the reason plus "Showing the last confirmed check."
- **Refresh.** `StyleRefresh` runs the existing `AppShell.RefreshSettings`: the login Bearer token on read-only `GET /me` through `CheckAccount`. Only a dated HTTP 200 for the same account ID with a name and type updates it. A 401 returns to sign-in. The account card's **Check sign-in** and the footer share the same read and update the same line.
- **Check.** `ShellCheck.Settings` covers the first view, Style Refresh pending (line unchanged, button disabled), confirmed, outage retention and recovery, and that the account card refresh moves the Style line too. `StyleSelected` also checks the button labels and the **Active style** line in both styles. `SHELL CHECK ok 580/580`. `npm test`: 222 passed, 1 skipped.
- Only `godot/shell/` changed. No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Map readability and sign-in feedback

- The Hold, Forest and Hills cards describe preview regions. Both refresh controls read **Check sign-in** and update the account name and time after a confirmed reply.
- The Hold window has a dark frame and the pennant sways less. The Forest leaf drifts more slowly. The Hills trail is darker and the cloud and bird are dimmer.
- The windowed check measures the Hills trail against the hillside in Day and Snowy night and checks that the cards and prior confirmation stay visible during a refresh or outage.
- Verified with Godot 4.7.2 and local Node. All 600 windowed checks passed. Region card contrast measured 7.6:1 in Day and 8.3:1 in Snowy night, with the Hills trail at 5.6:1 in both styles. All 13 Node regression tests passed, and the local server logged zero unexpected errors.

## 2026-12-02 — Godot shell Map panel and living region icons

- **Map panel** (new `godot/shell/scripts/MapPanel.cs`, `MapView.cs`). New sidebar entry **Map · soon** under **Realm**, on the forest backdrop. An **Account check** card (`MapStatus`) shows the last confirmed check and a **Refresh** button (`MapRefresh`). An **Overworld preview** card (`MapBoard`) labels region travel and scouting as unavailable and holds a three-column grid (`MapGrid`) of cards (`Region_<id>`): **Hold**, **Forest** and **Hills**, each with a title (`RegionTitle_<id>`), a short status line (`RegionStatus_<id>`) and a living region icon (`RegionIcon_<id>`). The slots come from the static `MapPanel.Regions` list.
- **Refresh.** **Refresh** in the panel or footer runs `AppShell.RefreshMap`, which sends the login Bearer token on read-only `GET /me` through the shared `CheckAccount`. Only a dated HTTP 200 reply for the same account ID with a nonblank name updates the check. Pending and failed reads keep the last confirmation and explain why. A 401 returns to sign-in. The region cards are fixed text and never change with a reply.
- **Living region icons** (new `godot/shell/scripts/RegionIcon.cs`). A 48 px opaque gold-rimmed well. Hold: a pale stone keep with a fluttering gold pennant and a gold window whose halo slowly breathes, with faint chimney smoke. Forest: a broad green tree whose canopy sways over a light wooden trunk while a gold leaf drifts down. Hills: two sage hills with a cream path winding over the front one while a faint cloud and a bird drift across. Snowy night adds one faint flake. Each loop is staggered by the login account ID plus the region ID. Redraws at most 30 times per second, pauses while hidden, sends no requests.
- **Sidebar.** Thirteen entries now. Rows are 32 px (was 35 px), section captions 24 px (was 28 px) and sidebar button padding 5 px (was 7 px), so the footer bar stays on screen at 1280×720.
- **Check.** New `ShellCheck.Map` covers the unchecked first view, pending panel and footer refresh, the confirmed reply, outage retention, footer clearing on reopen, that no other panel's confirmation moves (and Events now also checks Map is untouched), the `MapView` reply gate, and that all thirteen sidebar entries and the footer fit in the window. `Backgrounds` adds Map in both styles. `SHELL CHECK ok 575/575`. Region cards 7.6:1 (Day) and 8.3:1 (Snowy night). Region main marks 9.5:1 to 14.4:1, accents 7.6:1 to 15.4:1 against the well. Icons redraw 26 to 27 times per second.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Events readability and sign-in feedback

- The Storm, Festival and Raid cards describe notice categories. Both refresh controls now read **Check sign-in** and update only the confirmed account name and time.
- The storm bolt stays steady over slower, softer rain. The festival sparks and raid smoke are dimmer, the flame and banner move less, and the banner stripe has stronger contrast against the cloth.
- The windowed check samples the raid stripe against both the icon well and the cloth in Day and Snowy night. It verifies that Events keeps its preview cards through refreshes and outages and preserves the other confirmed panel views.
- Verified with Godot 4.7.2 and local Node. The windowed shell passed 555 checks. Notice card contrast measured 7.6:1 in Day and 8.3:1 in Snowy night. The raid stripe measured 3.5:1 against the cloth in both styles. All 13 Node regression tests passed with zero unexpected errors in the local server logs.

## 2026-12-02 — Godot shell Events panel and living omens

- **Events panel** (new `godot/shell/scripts/EventsPanel.cs`, `EventsView.cs`). New sidebar entry **Events · soon** under **Realm**, on the Hold courtyard backdrop. An **Account check** card (`EventsStatus`) shows the last confirmed check and a **Refresh** button (`EventsRefresh`). A **Notice board preview** card (`EventsBoard`) labels live events as unavailable and holds a three-column grid (`EventsGrid`) of cards (`Notice_<id>`): **Storm**, **Festival** and **Raid**, each with a title (`NoticeTitle_<id>`), a short status line (`NoticeStatus_<id>`) and a living omen (`EventOmen_<id>`). The slots come from the static `EventsPanel.Notices` list.
- **Refresh.** **Refresh** in the panel or footer runs `AppShell.RefreshEvents`, which sends the login Bearer token on read-only `GET /me` through the shared `CheckAccount`. Only a dated HTTP 200 reply for the same account ID with a nonblank name updates the check. Pending and failed reads keep the last confirmation and explain why. A 401 returns to sign-in. The notices are fixed text and never change with a reply.
- **Living omens** (new `godot/shell/scripts/EventOmen.cs`). A 48 px opaque gold-rimmed well. Storm: a pale cloud drifts over a solid yellow bolt, rain falls beside it, and a soft flash glows behind the cloud. Festival: a gold flame with a cream core sways over a bronze brazier while sparks rise. Raid: an ivory swallowtail banner with a crimson stripe ripples on its pole while smoke drifts behind. Snowy night adds one faint flake. Each loop is staggered by the login account ID plus the notice ID. Redraws at most 30 times per second, pauses while hidden, sends no requests.
- **Sidebar.** Rows are 35 px (was 39 px) so the twelfth entry does not push the footer bar off a 1280×720 window.
- **Check.** New `ShellCheck.Events` covers the unchecked first view, pending panel and footer refresh, the confirmed reply, outage retention, footer clearing on reopen, that no other panel's confirmation moves, and the `EventsView` reply gate. `Backgrounds` adds Events in both styles. `SHELL CHECK ok 528/528`. Notice cards 7.6:1 (Day) and 8.3:1 (Snowy night). Omen main marks 10.9:1 to 15.2:1, accents 4.9:1 to 17.2:1 against the well. Omens redraw 27 times per second.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Quests readability and confirmation polish

- Clarified the fixed Tutorial, Daily and Story previews and labelled both account-refresh buttons **Check sign-in**.
- Enlarged the scroll wells, kept two dark ink lines visible and softened the roller, third line, seal glint and Snowy night flake.
- The windowed check now samples rendered ink on parchment and verifies that the preview remains intact through pending, confirmed and failed sign-in checks.

## 2026-12-02 — Godot shell Quests panel and living scrolls

- **Quests panel** (new `godot/shell/scripts/QuestsPanel.cs`, `QuestsView.cs`). New sidebar entry **Quests · soon** under **Realm**, on the Research library backdrop. An **Account check** card (`QuestsStatus`) shows the last confirmed check and a **Refresh quests** button (`QuestsRefresh`). A **Quest board preview** card (`QuestsBoard`) holds a three-column grid (`QuestsGrid`) of opaque cards (`Quest_<id>`): **Tutorial**, **Daily** and **Story**, each with a title (`QuestTitle_<id>`), a short status line (`QuestStatus_<id>`) and a living scroll (`QuestScroll_<id>`). The slots come from the static `QuestsPanel.Quests` list.
- **Refresh.** **Refresh quests** in the panel or footer runs `AppShell.RefreshQuests`, which sends the login Bearer token on read-only `GET /me` through the shared `CheckAccount`. Only a dated HTTP 200 reply for the same account ID with a nonblank name updates the check. Pending and failed reads keep the last confirmation and explain why. A 401 returns to sign-in. The quest cards are fixed text and never change with a reply. The server has no quest route yet.
- **Living scrolls** (new `godot/shell/scripts/QuestScroll.cs`). A 44 px opaque gold-rimmed well holds a cream parchment between two wooden rollers. The lower roller eases down and back over 7.2 seconds, three dark ink lines write in turn and fade, and a wax seal (crimson, blue or green) hangs below with a soft glint. Snowy night adds one faint flake. Each loop is staggered by the login account ID plus the card ID. Redraws at most 30 times per second, pauses while hidden, sends no requests.
- **Check.** New `ShellCheck.Quests` covers the unchecked first view, pending panel and footer refresh, the confirmed reply, outage retention, footer clearing on reopen and the `QuestsView` reply gate. `Backgrounds` adds Quests in both styles. `SHELL CHECK ok 484/484`. Quest cards 7.6:1 (Day) and 8.3:1 (Snowy night). Parchment 14.2:1 to 14.7:1, ink on parchment 9.3:1, seals 4.4:1 to 4.7:1 against the well. Scrolls redraw 27 to 28 times per second. Switching backgrounds still sends no requests.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Guild roster readability

- Clarified the **Roster preview** and **Account check** sections. Members, Invitations and Member ranks have larger titles and clearer descriptions. The rank preview now lives in one place.
- Enlarged and brightened the three pennants, softened the ripple and fold, and reduced the Snowy night flake.
- Extended the windowed check to measure the cloth and chevron contrast and verify the same roster cards remain through pending, confirmed and failed sign-in checks.

## 2026-12-02 — Godot shell Guild roster cards and living banners

- **Roster cards** (`godot/shell/scripts/GuildPanel.cs`). The Members card's single empty row becomes a three-column `GridContainer` (`GuildRoster`, `GuildPanel.Columns = 3`) of opaque `Card` boxes (`Roster_<id>`): **Roster unavailable**, **Invite later** and **Ranks soon**. Each has a title (`RosterTitle_<id>`), a short dim line (`RosterLine_<id>`) and a living banner (`GuildBanner_<id>`). The slots come from the static `GuildPanel.Roster` list. `GuildPanel.RosterCard(slot, account, mode)` is public.
- **Living banners** (new `godot/shell/scripts/GuildBanner.cs`). A 36 px opaque gold-rimmed well holds a cream pole and finial with a swallowtail pennant (crimson, blue or green) that ripples from the hoist, a soft travelling fold and a cream chevron riding the wave. Snowy night adds one faint flake. The ripple is staggered by the signed-in account ID (from the login token) plus the card ID, the same way every run. Redraws at most 30 times per second, pauses while hidden, sends no requests.
- **Unchanged.** Both **Check sign-in** buttons send read-only `GET /me` with the login Bearer token. Only a dated HTTP 200 reply for the same account with a name updates the Guild status card. Pending and failed reads keep the last confirmation. The roster cards never change with a reply.
- **Check.** `GuildRosterUnavailable` now requires all three roster cards with their titles, lines and banners in every Guild state (open, pending, confirmed, outage, footer refresh). `Backgrounds` measures each roster card and banner in both styles. `SHELL CHECK ok 421/421`. Roster cards 7.6:1 (Day) and 8.3:1 (Snowy night). Banner cream marks 15.3:1 to 15.4:1. Banners redraw 29 times per second. Switching backgrounds still sends no requests.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Bank ledger readability

- Added distinct status badges and labelled each **First seen** time so it is clear when the shell saw the current listing state.
- Slowed the quill loop, shortened its stroke and softened the ink and Snowy night flake. The status-tinted blot stays steady throughout the loop.
- A changed confirmed ledger keeps existing cards for unchanged entries. The windowed check measures all three badge and pip states and verifies card reuse across an inserted fixture and the next server refresh.

## 2026-12-02 — Godot shell Bank ledger cards and living ink pips

- **Ledger cards** (`godot/shell/scripts/BankPanel.cs`). **Recent listings** is now a two-column `GridContainer` (`BankEntries`, `BankPanel.Columns = 2`) of opaque `Card` boxes (`Entry<id>`), newest first, still capped at 60. Each card has a living ink pip (`InkPip_<id>`), the first-confirmed time (`EntryTime_<id>`), a status word (Open, Sold or Withdrawn) and the entry text (`EntryText_<id>`, bold when it involves you). `BankPanel.EntryCard(entry, mode)` is now public so the check can build sample cards.
- **Living ink pips** (new `godot/shell/scripts/InkPip.cs`). A 36 px opaque gold-rimmed well holds a cream quill. Its nib writes a short wavy stroke, lifts and returns, the stroke's ink fades, and the blot under the nib breathes. The ink takes the status tint: gold for open, green for sold, grey for withdrawn. Each entry's id staggers the loop the same way every run. Snowy night adds one faint flake. Redraws at most 30 times per second, pauses while hidden, sends no requests.
- **Unchanged.** Both **Refresh ledger** buttons send read-only `GET /auction` with the login Bearer token. Cards are rebuilt only when a confirmed reply changes `LedgerView.Revision`. Pending, refused and failed reads keep the last confirmed cards.
- **Check.** A guest's ledger is refused, so the check builds three sample cards (open, sold, withdrawn) beside the empty grid, measures them in both styles and removes them. It then confirms zero requests and an untouched ledger. The optional Discord-linked run also measures the newest real card's pip. `SHELL CHECK ok 399/399`. Card panels 7.6:1 (Day) and 8.3:1 (Snowy night). Pip quill marks 13.9:1 to 15.3:1. Pips redraw 29 to 30 times per second.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Skills XP readability

- Raised XP track height to 12 px, clarified the outline in both styles and used brighter, larger XP labels with a flat gold fill palette.
- Kept **Progress unavailable** and **— XP** visible before and after sign-in checks. Only the Account check timestamp changes when the server confirms the token.
- Added checks for rendered track contrast and for preview and timestamp retention through pending or failed reads.

## 2026-12-02 — Godot shell Skills XP bars and progress lines

- **XP bars** (`godot/shell/scripts/SkillsPanel.cs`). Each skill card gets a horizontal `ProgressBar` (`SkillXp<Kind>`, theme variation `XpBar`: dark well, thin rim, gold fill) with an XP caption (`SkillXpText<Kind>`). The fill comes from `SkillsView.XpFraction`, a placeholder that returns 0 until the server has skill data.
- **Progress lines** (`SkillProgress<Kind>`). The line under each blurb reads **Preview · not confirmed** (dim) until a confirmed sign-in check, then **Not started** (green). The caption goes from **— XP** to **0 XP** at the same moment. Both come only from `SkillsView`, so pending and failed reads leave them unchanged.
- **Check.** The windowed check asserts the Preview lines and empty bars on open and during a pending read, **Not started**/**0 XP** only after the confirmed reply, and retention through an outage (`371/371`).

## 2026-12-02 — Godot shell Combat preview and icon polish

- Labelled the local action **Preview** and marked the active card **Previewing**. The cards stay aligned after switching and report the confirmed sign-in time. A separate **Account check** card explains what **Refresh status** verifies.
- Brightened the Forest pine and softened campfire motion. Slowed the Mountain cloud behind the peak, softened the snow-cap glint and reduced Snowy night to one faint flake per icon.
- Extended the windowed check to verify that switching either preview leaves the prior confirmed account check and shared views intact.

## 2026-12-02 — Godot shell Combat zone cards and living zone icons

- **Zone cards** (`godot/shell/scripts/CombatPanel.cs`). The two-button zone switcher is replaced by a two-column grid (`CombatZones`) of **Forest** and **Mountain pass** cards (`ZoneCard_Forest`, `ZoneCard_Mountain`). Each card has a living icon (`ZoneIcon_<zone>`), the zone name (`ZoneName_<zone>`), a one-line description, a status line (`ZoneStatus_<zone>`) and a **Select** button (still named `ZoneForest` / `ZoneMountain`). The selected card gets the gold `CardSelected` frame and its button reads **Selected**. Select only changes the local background: no request and no confirmed data.
- **Refresh status.** The panel button and the footer now read **Refresh status** on Combat. Both run the existing `AppShell.RefreshCombat` (read-only `GET /me` with the login Bearer token). The status lines read **Status not confirmed yet** until a dated HTTP 200 reply for the same account arrives, then **Open for preview · confirmed HH:MM:SS**. Pending reads and outages keep the last confirmed lines and explain why; a 401 returns to sign-in.
- **Living zone icons** (new `godot/shell/scripts/ZoneIcon.cs`). Forest: a swaying pine over a campfire whose flame flickers and sends up one spark. Mountain: a snow-capped peak with a switchback trail, a glint crossing the cap and a small drifting cloud. Same opaque gold-rimmed 64 px well as the skill icons, faint edge flakes in Snowy night, 30 Hz cap, pauses while hidden.
- **Check.** The Combat step now covers the cards, Select with zero requests and unchanged status lines, status lines waiting for the confirmed read, outage retention and the highlight after reopening. The background sweep samples both cards and icon marks in both styles. `SHELL CHECK ok 366/366`. Icon marks: Forest 8.3:1, Mountain 16.1:1 (Day) and 16.7:1 (Snowy night).
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Character profile and portrait polish

- Shows the account name once and lets long mottos wrap. Labels the timestamp **Last profile check** and presents Level, Might, Guard and Renown as a stats preview.
- Keeps the portrait's face steady through a slower breathing cycle. Softened the banner, circlet glint and blink and reduced Snowy night to two faint edge flakes.
- Uses profile-specific refresh feedback and validates optional fields before applying the reply. The windowed check edits a disposable Node profile and verifies the motto and banner wait for a successful refresh.

## 2026-12-02 — Godot shell Character panel and living hero portrait

- **Character panel** (new `godot/shell/scripts/CharacterPanel.cs`). New **Character** sidebar entry under **Training**, over the Guild hall backdrop. The hero card (`CharacterHero`) holds the living portrait, the hero name (`CharacterHeroName`), a status line (`CharacterStatusLine`) and a stats grid: Name (`CharacterAccountName`), Account type (`CharacterKind`), Motto (`CharacterMotto`), Crest (`CharacterCrest`) and Last confirmed sign-in (`CharacterConfirmed`). A **Hero stats** card (`CharacterPlanned`) lists Level, Might, Guard and Renown as **Soon** placeholders.
- **Confirmed-only refresh.** New `CharacterView` (an `IAccountCheck`) starts empty and is filled only by `AppShell.RefreshCharacter`, which runs the shared `CheckAccount` path: read-only `GET /me` with the login Bearer token. A reply must be HTTP 200 for the same account ID with the server's `Date`, a nonblank name and type, and string-valued motto and crest. Anything else keeps the last confirmed hero, explains why under the card and in the footer, and a 401 returns to sign-in. **Refresh character** sits in the panel and the footer.
- **Living hero portrait** (new `godot/shell/scripts/HeroPortrait.cs`). A 150×180 opaque gold-rimmed well holding an armoured bust with a gold circlet in front of a swallowtail banner. The chest and shoulders breathe on a 4.2-second cycle, the cloak and banner sway, a soft glint crosses the circlet and the eyes blink now and then. The banner takes a stable colour from the confirmed crest and stays grey-blue before a confirmed read. Snowy night adds three faint flakes. 30 Hz cap, pauses while hidden.
- **Check.** A new Character step and Character entries in the background sweep. `SHELL CHECK ok 350/350`. The portrait mark measures 14.4:1 (Day) and 14.3:1 (Snowy night) against its well; both cards measure 7.6:1 and 8.3:1.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Inventory readability and refresh polish

- Made **Store** and **Vault** badges clearer and put both confirmation times above the cards. Guest vault cards explain the Discord requirement even before a refresh.
- Publish confirmed Store and Vault results together at the end of a refresh. A partial failure keeps the previous value for that source and explains both outcomes in the footer.
- Brightened the Banners pennant and softened its ripple and moving fold. Dimmed the Relics halo and replaced the orbiting mote's brightness jump with a gentle fade.

## 2026-12-02 — Godot shell Inventory panel and living item icons

- **Inventory panel** (new `godot/shell/scripts/InventoryPanel.cs`). New **Inventory** sidebar entry under **Hold**. It holds a three-column `InventoryGrid` of `InventoryCard_<item>` cards for Food, Wood, Stone, Gold, Banners and Relics. Each card has a living icon, the item name, a **Store** or **Vault** tag, the confirmed amount (`InventoryAmount_<item>`) and a status line (`InventoryStatus_<item>`): **Not confirmed yet**, **No server stores yet**, **First confirmed update**, **No change since last update**, **+n / −n since last update**, **No practice vault yet**, **Vault not open to this account** or **Vault not confirmed yet**. The header shows when the stores and vault were last confirmed.
- **Data sources.** Store cards read the confirmed `ServerView` copy (`POST /api/research/fetch`), the same data Home uses. Banners and Relics read the confirmed practice vault in `LedgerView` (`GET /auction`), the same data Bank uses. Nothing is computed locally. The changes compare the two latest confirmed snapshots (`StoreTrend`, new `VaultTrend`).
- **Confirmed-only refresh.** **Refresh inventory** (panel and footer) calls the new `AppShell.RefreshInventory`. Both reads send the login Bearer token in one busy section. Each half replaces its view only when the reply passes the existing `ServerView.Apply` or `LedgerView.Apply` gate. A refused or unavailable half keeps its last confirmed cards, and a 401 returns to sign-in. The footer line reports both halves, for example **Stores confirmed · Vault refused: …**.
- **Living icons** (`ResourceIcon.cs`). Inventory reuses the four store icons and adds two motifs in the same opaque gold-rimmed well. Banners is a crimson swallowtail pennant with a gold chevron that ripples on its pole as a fold shadow travels along it. Relics is a violet reliquary gem on a gold stand with a breathing halo and a slowly circling gold mote. Both keep the 30 Hz cap, pause while hidden and add the faint well flake in Snowy night.
- **Check.** A new Inventory step raises test Gold 300 → 320 on Node. It presses the card **Refresh inventory** and asserts that the card still shows 300 with both buttons disabled while pending. After the reply it expects 320 with a green **+20 since last update**, Home matching, and the guest vault refused with Banners and Relics unconfirmed. It also confirms that Combat, Skills, Guild and Settings keep their confirmed times and that a footer refresh during an outage keeps every card. Fixtures test the vault gate and trend. The step samples all six cards (7.6:1 Day, 8.3:1 Snowy night), each icon mark (6.6:1 or better) and the icon redraw cap in both styles. The Discord-token path checks the confirmed Banners and Relics amounts. `SHELL CHECK ok 323/323`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Home balance and icon polish

- Enlarged Home balances and made confirmed gains green and spending amber. The signed change lines compare confirmed snapshots, including replies that share a timestamp.
- Matched **Refresh stores** on Home and in the footer. While a refresh is pending or unavailable, the cards keep their last confirmed values and changes. The account card displays the signed-in server address.
- Softened the wheat and sprout motion, grain, glints and dust. The gold coin turns gently and keeps its crown visible in both styles.

## 2026-12-02 — Godot shell Home resource cards and living icons

- **Resource cards** (`godot/shell/scripts/HomePanel.cs`). The plain store list is now a two-column `ResourceGrid` of `ResourceCard_<store>` cards for Food, Wood, Stone and Gold. Each card has a living icon, the store name, the confirmed amount (`Home<store>`) and a short status line (`Home<store>Status`): **Not confirmed yet**, **No server stores yet**, **First confirmed read**, **No change since last read**, or **+n / −n since last read**. The server sends no production rate, so the line compares the two most recent confirmed store copies (`StoreTrend`). Research and Account sit side by side under the cards.
- **Confirmed-only changes.** **Refresh stores** calls the existing `AppShell.Refresh` (read-only `POST /api/research/fetch` with the login Bearer token). While it runs the button is disabled and the cards keep their amounts and status lines. They change only after `ServerView.Apply` accepts a persisted reply. Outages and refusals leave them as they were. A confirmed Research Start also shows its debit on the cards (for example **−60 since last read**).
- **Living resource icons** (new `godot/shell/scripts/ResourceIcon.cs`). Food: a grain sack whose wheat ears sway, with an occasional falling grain. Wood: a timber log whose end grain catches a slow light while a sprout sways. Stone: an ashlar block with a glint along its top edge and a puff of dust. Gold: a coin spins above a short stack and catches a gleam. Same opaque gold-rimmed well, 30 Hz cap, pause while hidden and one faint well flake in Snowy night as the tech icons.
- **Check.** Home lowers the test Stone on the server, presses the card **Refresh stores**, asserts the card still shows 70 while pending and 60 with **−10 since last read** after the confirmed reply, then checks an outage keeps the cards. It samples all four cards (7.6:1 Day, 8.3:1 Snowy night), each icon mark against its well (10.4:1 or better) and the icon redraw cap in both styles, and checks Home's debit line after the Research start. `SHELL CHECK ok 275/275`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-02 — Godot shell Research readability and confirmation polish

- Gave Research cards gold titles, separate cost and time lines, and aligned status rows. Confirmed starts label the cost **Paid**. Cards and the footer explain when the latest server stores leave **Start** disabled.
- Slowed the six icon loops and softened banner ripple, bubbles, sparks, star glow and window-style snow in the icon wells. The star's silhouette stays steady as its halo pulses.
- Extended the windowed check to cover missing stores, a confirmed shortfall, the pending cost label, and a Claim retry after a connection failure.

## 2026-12-01 — Godot shell Research tech cards and living icons

- **Tech cards** (`godot/shell/scripts/ResearchPanel.cs`). The plain row list is now a three-column `TechGrid` of `TechCard_<id>` cards: living icon, name, bonus, a requirement line (**No requirements** or **Needs …**, red while locked), a cost · time line (red when the server stores are short), and a status line with a **Start** or **Claim** button. Statuses: **Locked**, **Ready**, **Waiting** (another tech is running), **In progress · 30s**, **Claimable**, **Complete**. The selected card gets a 2 px gold rim (`CardSelected`, same outer size as `Card`). Selecting a card still drives the detail panel and the green footer action.
- **Confirmed-only changes.** Card buttons call the existing `AppShell.StartResearch` / `ClaimResearch`, which send the login Bearer token. While the request runs, every card keeps its last confirmed status and its button is disabled. The card changes only when `ServerView.Apply` accepts a persisted reply for that tech. Refusals, outages and incomplete replies keep it as it was.
- **Living tech icons** (new `godot/shell/scripts/TechIcon.cs`). One code-drawn icon per tech in the Skills icon well: Field Drills (a rippling war banner), Herb Lore (a bubbling flask), Tempered Steel (a turning gear with a spark), Scribes' Ledger (a quill writing across a scroll), Watch Rota (an hourglass that runs and turns over), Royal Library (a pulsing star over a tome). Unknown ids fall back to an open book. Two faint flakes drift in the well in Snowy night. Motion uses the shared 30 Hz cap and stops while hidden.
- **Check.** Research now starts and claims through the card buttons, and checks each card's status before, during and after both requests (a refused early claim leaves **In progress**). It samples all six cards (7.6:1 Day, 8.3:1 Snowy night), every icon's main mark against its well (8.0:1 or better), Research buttons and the icon redraw cap in both styles. `ExpectReadableMark` and `ExpectIconCadence(Control[], …)` are now shared by Skills and Research. `SHELL CHECK ok 248/248`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Godot shell Settings refresh and log-out polish

- Settings shows the signed-in server address and distinguishes the initial sign-in time from a later account check. Refresh requires a dated, same-account HTTP 200 reply with a name and account type. Incomplete replies leave the previous summary visible.
- Settings and the top bar share a log-out confirmation. **Stay signed in** has keyboard focus by default. Confirming clears the account and token while retaining the server and style. The sign-in screen reports a session file write failure.
- Let more of the study show around the opaque Settings cards. Dimmed the candle and reduced the study to four drifting motes and four slower, fainter window flakes in Snowy night.

## 2026-12-01 — Godot shell Settings account summary

- **Settings panel** (`godot/shell/scripts/SettingsPanel.cs`, new `SettingsView.cs`). An **Account** card shows the name (or **Guest** when blank), the account kind and ID, the server address and **Last confirmed sign-in** (`hh:mm:ss · at sign-in` or `· Check sign-in`). The **Style** card moves below it.
- **Confirmed summary.** `SettingsView : IAccountCheck` takes only a reply that passes `CombatView.ConfirmedTime` (HTTP 200, the token's own account `id`, a server `Date`) with a nonblank `name`. It is seeded from the sign-in reply itself (`GET /me` or `POST /guest`), which `ShellApp.SignedIn` now keeps in memory as `SignInReply` (never saved). **Check sign-in** in the panel or footer calls `AppShell.RefreshSettings()` through the shared `CheckAccount` path. Pending reads and outages keep the last confirmed summary and say why; a 401 returns to sign-in.
- **Log out asks first.** Settings' **Log out** opens a themed confirmation (**Log out** / **Stay signed in**). Nothing is cleared until **Log out** is pressed. The top-bar **Log out** is unchanged.
- **Dialog theme.** `ShellTheme` now styles embedded windows and `AcceptDialog` with the gold-rimmed modal frame in both styles.
- **Quieter study.** The Settings background has 6 dust motes instead of 12, at 55% alpha and 60% speed, a steadier candle (2.5% flicker instead of 8%, softer glow), a fainter light shaft at night, 6 window flakes instead of 9, and still drapes and a wall shelf for presence without extra motion.
- **Check.** Adds Settings opening with no request, a pending refresh that keeps the summary, a confirmed refresh, outage retention, footer re-confirm, untouched stores, research, Combat, Skills and Guild checks and ledger, fixture replies through the gate, Log out cancel and confirm, sign-in seeding after a pasted token, Settings card contrast (7.6:1 Day, 8.3:1 Snowy night), button contrast and the 30 Hz motion cap. `SHELL CHECK ok 210/210`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Guild roster and hall polish

- Guild's refresh buttons now read **Check sign-in**. The Members card shows roster availability instead of a zero count after an account check.
- A dated same-account reply with a nonblank name updates the confirmed name and time. Pending reads, refused or malformed replies, and outages preserve both.
- Softened banners and hearth lighting and kept the smaller, continuously fading embers close to the hearth.
- Extended the windowed check to sample the planned Guild card in both styles and verify a blank name preserves the confirmation.

## 2026-12-01 — Godot shell Guild panel

- **Guild panel** (`godot/shell/scripts/GuildPanel.cs`, `GuildView.cs`) replaces the Guild placeholder. A status card with **Refresh**, a **Members** card and a **Planned** card (Ranks, Treasury, Halls).
- **Confirmed read.** `AppShell.RefreshGuild()` sends read-only `GET /me` with the login Bearer token. No `/api/guild/*` route is read-only: `/api/guild/fetch` settles arrived raids and marks defender notices read. `GuildView.Apply` uses the shared `CombatView.ConfirmedTime` gate (HTTP 200, the token's own account `id`, a server `Date`) and keeps the account name. Until then the line reads **Last guild check · —**; after it, **Signed in as … · confirmed at …**. Outages and refusals keep the last check and explain why; a 401 returns to sign-in.
- **Members.** The `GET /me` reply carries no roster, so the list shows an empty state rather than guessing members. The count reads **0 shown** once confirmed.
- **Shared check path.** Combat, Skills and Guild now go through one `AppShell.CheckAccount(IAccountCheck, …)`. Messages and behaviour for Combat and Skills are unchanged.
- **Guild hall background.** Banners sway less (2.2 px instead of 3.5 px at the hem), the hearth flicker drops from 7% to 3% with a softer glow, wall sconces steady, embers go from 11 to 8 at 75% alpha and speed, and a still ember bed sits in the hearth so it reads in Day and Snowy night without brighter motion.
- **Check.** Adds Guild opening with no request, both refresh controls waiting, a confirmed read, outage retention, footer re-confirm, untouched stores, research, Combat and Skills checks and ledger, fixture replies through the gate, Guild status and members card contrast (7.6:1 Day, 8.3:1 Snowy night), button contrast and the 30 Hz motion cap. `SHELL CHECK ok 186/186`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Skills card and icon polish

- Made the skill titles easier to scan and kept each icon's main silhouette visible throughout its loop. Slowed the pickaxe and falling leaf, softened the sparks and sword glint, and moved two faint snowflakes to the edges of the icon well.
- Both Skills refresh controls now read **Check sign-in**. A valid account reply updates the confirmation time while the training cards remain a static preview.
- Extended the windowed check to measure each card and the rendered main marks in both styles and to verify that refused or incomplete account replies leave the last confirmation intact.

## 2026-12-01 — Godot shell Skills panel

- **Skills panel** (`godot/shell/scripts/SkillsPanel.cs`) replaces the Skills placeholder. A three-column grid of cards for Farming, Woodcutting, Mining, Combat and Research, each with a living icon, name, short description and status line, above a status card with **Refresh skills**. The sidebar entry no longer says soon.
- **Living icons** (`SkillIcon.cs`). Drawn in code with no assets: a sprout grows and unfolds two leaves, a tree drops a drifting autumn leaf, a pickaxe winds up and strikes a rock with sparks, a sword sways with a glint running up the blade, a book turns a page. Each sits in a dark well using the theme's field colour with a gold rim, and Snowy night adds a few falling flakes. Motion uses the backdrop's 30 Hz `MotionStep` and stops while hidden.
- **Confirmed read.** `AppShell.RefreshSkills()` sends read-only `GET /me` with the login Bearer token, since the server has no skills route. `SkillsView.Apply` uses the same gate as Combat (moved to `CombatView.ConfirmedTime`): HTTP 200, the token's own account `id` and a server `Date`. Until then every card reads **Awaiting server check**; after it, **Not started**. The footer **Refresh skills** runs the same read and shares the one-request lock. Skills keeps its own confirmation time, so it never moves Combat's.
- **Check.** Adds Skills opening with no request, both refresh controls waiting with the cards unchanged, a confirmed read, outage retention, footer re-confirm, untouched stores, research, Combat check and ledger, fixture replies through the gate, icon contrast from the rendered pixels and the key colour against the well (8.2:1 or better in both styles), and icon redraws within the 30 Hz budget. `SHELL CHECK ok 157/157`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Combat preview polish

- Gave Forest and Mountain pass a stronger selected state in Day and Snowy night. Reduced drifting particles and softened the campfire glow. The nearer ridge and camp sit lower so more of the scenery is visible below the cards.
- Labelled the existing Bearer-token `GET /me` read **Check sign-in** in the Combat panel and footer. The check updates the account confirmation time. Planned combat features remain static.
- Extended the windowed check to sample both zones in both styles and verify that opening, switching and revisiting previews start no requests, even during a sign-in check.

## 2026-12-01 — Godot shell Combat panel and zone switcher

- **Combat status card** (`godot/shell/scripts/CombatPanel.cs`). It sits above the planned Hero, Expeditions and Raids rows and shows the current zone name, the **Forest** / **Mountain pass** switcher, a fight status line, the last confirmed server time and a **Refresh status** button.
- **Zone switcher.** It calls only `ShellApp.SetScene(Combat, zone)` and updates the zone label. It sends no request and is not saved. The confirmed stores, research and ledger do not change.
- **Confirmed read.** `AppShell.RefreshCombat()` sends read-only `GET /me` with the login Bearer token, since the server has no combat routes. `CombatView.Apply` accepts only HTTP 200 with the token's own account `id` and a server `Date`. Only then does the panel show **No fight in progress.** The footer **Refresh** runs the same read while Combat is open. It shares the one-request lock with Home, Research and Bank.
- `ShellApi` now stamps `ServerDateMs` on successful account replies (`/me`, `/guest`). `PlaceholderPanel` has an overridable `Note` line.
- **Check.** It adds the zone switch with no request, both refresh controls waiting, a confirmed read, outage retention, footer re-confirm, untouched stores, research and ledger, fixture replies through the gate, and status-card contrast in both styles (7.6:1 Day, 8.3:1 Snowy night). `SHELL CHECK ok 123/123`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Bank refresh and vault polish

- Both Bank refresh buttons read the ledger. The panel keeps its last confirmed balances and cards visible while a request runs or fails, with the reason next to the balances.
- Successful replies require HTTP 200, a server `Date`, the signed-in account ID and a complete ledger. Identical lists keep their existing card nodes. Listing status and first-seen times have clearer labels.
- Lowered the vault door so it sits behind the lower part of the panel, gave it a steady glow and softened the lanterns, dust and coin glints.
- Added a real local Node check for a populated Bank, including guest refusal, confirmed token sign-in, repeated refresh, outage retention and a Bank 401.

## 2026-12-01 — Godot shell Bank / Ledger panel

- **New Bank panel** (`godot/shell/scripts/BankPanel.cs`) under **Hold**. It shows the practice vault (Gold, Iron, Banners, Relics) and the server's practice ledger as small cards with time, status and text, newest first. It caps the list at 60 cards and has an empty state that names the server's reason.
- **Server read.** `ShellApi.Ledger()` sends `GET /auction` with the login token. That route already exists and does not write on GET. `ApiResult.ServerDateMs` carries the reply's HTTP `Date`.
- **Confirmation gate.** `LedgerView.Apply` replaces the vault and cards only for a successful reply with the token's own `userId`, complete balances and listings, and a server `Date`. Refusals, outages and incomplete replies keep the last confirmed ledger. **Refresh ledger** shares the shell's one-request-at-a-time lock with Home and Research.
- **Bank background.** A new vault and counting-house scene in `SceneBackdrop.cs` has a round vault door, strongroom shelves, chests, a counting table with scales and a barred window. A soft gold glow, flickering lanterns and candle, drifting dust and coin glints animate it, with snow in the window at night.
- **Check.** It adds a guest 403 refusal, fixture replies through the gate, the newest-first order, outage retention, Bank contrast in both styles (7.5:1 Day, 8.4:1 Snowy night) and Bank redraw cadence. `SHELL CHECK ok 113/113`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Softer Godot shell backgrounds

- Toned down snow, stars, drifting pages, lanterns and hearth light. The forest and mountain pass use softer mist, and scene changes use a lighter, shorter fade.
- Gave the sign-in form and inner cards opaque fills. The content and detail panels retain the scene at 89% and 95% opacity.
- Kept Settings' style buttons in sync with the active Day or Snowy night palette.
- Capped decorative redraws at 30 per second, stopped the outdoor snow process indoors and in Day, and reused the leaf and banner geometry buffers.
- Extended the windowed check to sample sign-in, all section panels and Research details, check enabled button styles, and count redraws indoors and outdoors.

## 2026-12-01 — Godot shell living backgrounds

- **New `SceneBackdrop.cs`** replaces the flat gradient behind the shell. It has seven code-drawn scenes, each with a Day (dusk) and a Snowy night palette: Login (valley, keep, lanterns, leaves or snow, stars), Hold (courtyard, keep, curtain wall, swaying banners, torches, fireflies or motes, chimney smoke), Research (shelves, arched window on the sky, floating pages, twinkling stars), Guild (pillars, long banners, hearth, rising embers), Combat (forest or mountain pass with drifting mist and a camp fire), Skills (the forest) and Settings (a study with a window, desk candle and dust in the light).
- **Performance.** Three layers: a still layer redrawn only when the scene, style or window size changes, a motion layer with fewer than 70 small shapes per frame, and a fixed vignette. Glows are single textured quads. Randomness is seeded.
- **Wiring.** `ShellApp.SetScene` picks the scene. The login screen uses Login, and `AppShell.Open` maps each sidebar section to its scene. The shared snowfall shows only on outdoor scenes at night. Indoor scenes show snow through their windows. A new `CombatPanel` adds Forest / Mountain pass zone preview buttons. The choice is not saved and is never sent anywhere.
- **Readability.** The Content panel is 86% opaque, the Detail panel 92%, and the top bar, sidebar, bottom bar and cards are unchanged. A dark vignette and a short fade on scene changes keep the panels in front. The self-check now requires at least 7:1 dim-text contrast over the content panel on every scene in both styles (lowest measured: 7.5:1).
- **Check.** It walks every background in both styles, confirms switching backgrounds sends no request and keeps the confirmed view, and passes 70/70. The login, Home refresh and Research start/claim confirmation checks are unchanged and still pass.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Godot shell polish

- Grouped Home and Research under **Hold**, improved the resource strip and added clearer focus, selection and button states in Day and Snowy night.
- Grouped sign-in fields and gave wrong-token and unavailable-server messages more room. Changing the launch server address prompts for sign-in on that server.
- Home and the top bar show the last confirmed stores. Research keeps its prior view and balances when a request is refused or a reply cannot confirm the requested action. The timer uses the last server timestamp and elapsed time on the device.
- Extended the windowed local check through a server-confirmed claim, including the earlier refusal and the deduction at Start.

## 2026-12-01 — New Godot app shell (`godot/shell/`)

- **New project.** `godot/shell/` contains a separate Godot 4.7.2 .NET project (`SecondCrownShell.csproj`, assembly `SecondCrownShell`). Its scenes are `scenes/app.tscn` (main, `ShellApp.cs`), `scenes/login.tscn` (`LoginScreen.cs`) and `scenes/shell.tscn` (`AppShell.cs`). The panels are `HomePanel`, `ResearchPanel`, `SettingsPanel` and `PlaceholderPanel`.
- **Look.** `ShellTheme.cs` builds one `Theme` for each style from type variations: `Primary`, `Danger`, `Sidebar`, `Heading`, `Card`, `Row`, `RowSelected`, `Modal`, `ErrorBox` and others. Day uses dusk-brown panels, and Snowy night uses night-slate panels with `SnowLayer` snowfall. Both use deep-gold rims and a green primary button.
- **Sign-in.** `ShellApi.cs` checks a token with `GET /me` and creates a guest with `POST /guest?name=`. Results are `Ok`, `Refused`, `SignIn` (401) or `Unavailable` (no reply, 8 s timeout, 5xx or missing route). The login screen labels them **Wrong token**, **Server unavailable** or **Not signed in**. `user://shell_session.json` stores the server address, token, account and style. A saved token is checked again at start-up.
- **Test panels.** **Home** shows the confirmed server stores and server time, refreshed with read-only `POST /api/research/fetch`. **Research** reads the six techs from `godot/core/Game.Core/research.json`, embedded as a resource rather than copied. Its controls call `POST /api/research/start` and `/claim` with the Bearer token. A detail panel shows requirements, cost against server stores, time and a server-clock countdown. One request runs at a time. A failure keeps the last confirmed view, and a 401 returns to sign-in.
- **Check.** Windowed `-- --shell-check[=URL]` uses a separate session file. It passes 12/12 against a local `node server/index.mjs`. Screenshots are written to `godot/shell/exports/shell_*.png`.
- No changes to `packages/*`, `server/`, `godot/buildings/` or `godot/core/`.

## 2026-12-01 — Cloud tab and store sync polish

- Cloud has one server balance panel with confirmed, capped, delayed and awaiting-balance messages. The tab follows Dusk, Night and Parchment, and the defender badge can update on an idle visible page.
- A donation or research start updates the web strip only from its saved balance receipt for the same hold and account. The match preserves in-flight changes and uses the web economy's decimal precision.
- A confirmed raid claim uses a post-claim balance. When that balance is unavailable, Cloud pauses store reports and asks for a refresh before another store action.

## 2026-12-01 — Cloud tab and web store sync

- **Cloud tab.** New **☁ Cloud** tab (`Tab` now includes `"cloud"`, theme class `.theme-cloud`). It holds **Guild (server)**, **Research (server)**, the server banner, the defender inbox and **Refresh from server**. These were removed from the bottom of the Kingdom tab. Kingdom, Army, War, World and Crown are otherwise unchanged. The board is hidden on the Cloud tab, as on Army, War and Crown. A badge on the tab counts unread defender notices. The panels keep the `--chrome-*` palette for Dusk, Night and Parchment.
- **Store sync.** New `packages/app/src/guild/storeSync.ts`. `useServerHold` takes a `LocalStores` bridge from `AppShell`. It reports the four totals to `POST /api/guild/stores` every 5 s while the page is visible, when they have changed. A failed background report waits 30 s before the next try and does not show a banner, except when sign-in is needed. A donation, research start or raid claim reports first under the same lock and stops if that report fails. After the server confirms the spend, the strip becomes `server + (local now − reported)`, recorded in `inputLog` as `server_stores_match`. Values are floored and clamped to 0..2147483647 on the wire. Any excess above that maximum is kept locally.
- **Tests.** New `packages/app/src/guild/storeSync.test.ts`.
- No changes to `packages/sim`, `packages/render`, `server/` code or Godot.

## 2026-12-01 — Web server panel polish

- The web API client validates the wire version, saved status and fields needed for each action. Refusals, expired sign-in and unavailable responses keep the last confirmed views. Research receipts must match the requested technology.
- Manual refresh, polling and writes share one lock. Switching the Cloud URL or token clears the previous session's snapshots and inbox. Sign-in recovery uses **Show tools → Cloud**.
- Defender notices show an outcome, timestamp and dismiss button below the board. They stay available across tab changes. Refusal, sign-in and unavailable banners have distinct headings and readable colors in Dusk, Night and Parchment.

## 2026-12-01 — Web client on the guild / raid / research API

- **HTTP client.** New `packages/app/src/net/guildApi.ts`: typed wire shapes (`GuildWire`, `RaidWire`, `ResearchWire`, `DefenderNotice`) and `guildApi`, `raidApi`, `researchApi` for all thirteen endpoints. Bearer token when present, else a stable browser id. 10 s timeout. Results are `Ok` / `Refused` / `SignIn` / `Unavailable`; calls never throw. Helpers `remainingMs`, `formatRemaining`, `mergeNotices`, `noticeLine`.
- **State.** New `packages/app/src/guild/useServerHold.ts`: one hook for the last confirmed views; failures keep them and show a banner. Polls every 30 s while the page is visible.
- **Panels.** New `packages/app/src/guild/ServerHoldPanels.tsx` + `server-hold.css`, mounted at the end of the Kingdom tab: **Guild (server)** and **Research (server)** folds, defender notices, status banner, Refresh. Themed with the `--chrome-*` variables.
- **Build.** `packages/app/tsconfig.json` enables `resolveJsonModule` so the panel reads the shared research tree.
- **Tests.** New `packages/app/src/net/guildApi.test.ts` (token/identity, refusal / 401 / 5xx / network classification, wall-clock remaining, notice de-duplication, last-view retention). `npm test` and `npm run build -w @second-crown/app` pass. Local smoke run against `server/index.mjs` with a guest token: fetch, found, stores, donate, research start, early claim refused, bad token 401, `/health`, `/board`.
- No changes to `packages/sim`, `packages/render`, `server/` code or Godot.

## 2026-12-01 — Research UI and confirmation polish

- The Research tab separates cost, reward and real-time duration. The countdown keeps the remaining time prominent and shows the service deadline on hover. An early claim explains why it was declined.
- Start and Claim require an explicitly saved reply for the selected technology. The HUD keeps the last confirmed research view when a reply is incomplete, and a successful fetch can restore a claim already saved by the service.
- Board saves, loads, donations and service changes wait for a pending research payment. A service switch also waits for a claim reply.

## 2026-12-01 — Research trees (server-confirmed, wall-clock)

- **Shared tree.** New `godot/core/Game.Core/research.json` (six techs: Field Drills, Herb Lore, Tempered Steel, Scribes' Ledger, Watch Rota, Royal Library), embedded in Game.Core (`ResearchTree`) and read by Node (`server/researchrules.mjs`). `ResearchProgress` (C#) and `researchrules.mjs` apply the same rules and return the same messages.
- **Node endpoints.** `POST /api/research/fetch`, `/start` and `/claim` (`server/research.mjs`, routed in `guildhttp.mjs`). Start and finish times come from the server clock, which guild builds and raids also use. The cost is deducted from the server's store copy (`playerStores.spendCost`) with a `pendingResearch` recovery marker, then `research.json` is written with `lastSpendId`. The reply is `Ok` only after both writes. Startup restores the balances when the research write never happened. A claim is refused before the finish time and is `Ok` only after its write. Token identity wins.
- **Core service.** `IResearchService`, `ResearchView`, `ResearchReply` and `ResearchWire` (C#). `LocalGuildService` implements research with the same rules (`ResearchStore` = `user://research.json` in Godot). `RemoteGuildService` and `GuildApi` add the three paths. The client rejects an Ok start without the new balances or an Ok claim that does not name the tech. `KingdomModifierSnapshot.WithResearch` adds claimed research to the board's snapshot, and `Combine` keeps the research part for display.
- **Godot.** New **Research** dock tab (`MainResearch.cs`) with picker, Start / Claim, service-clock countdown and bar, tree list, and bonus line. Start reports the strip first when it changed, reserves the cost and debits it after `Ok`. The bonus applies only from a confirmed claim. Hero ▸ Kingdom lists the research part. Store reports, donations and raid loot claims wait while a research payment is out. The Staff tab button now reads **Staff**.
- **Tests.** New `server/research.test.mjs` (8 tests including a real server restart). New `Game.Core.Check` research checks. New Godot `-- --research` batch (day and snowy night, board clearance, held start and claim, HTTP client with a token, existing features). Server suite, Game.Core.Check, and Godot `--research`, `--guild`, `--raid`, `--gear`, `--hero`, `--login`, `--player`, `--shared`, `--stores`, `--ui`, `--save`, `--build` and `--train` pass.

## 2026-12-01 — Defender matching polish

- Node and the local stub refuse a raid when an opened card and the saved snapshot share a key but have different holder IDs. Existing history, cooldowns and the saved defender stay with the original key.
- The Godot Visit tab explains when raid notices use a holder's display name and keeps the full **Plan raid** label visible. A conflicting card stays open for reading and the Raid tab asks for a freshly shared card.
- The Node restart test checks two signed-in players with the same display name. The saved notice goes only to the account on the raid, and the guild roster retains its last-seen timestamp.

## 2026-12-01 — Account-based defender identity

- **Visit cards and presence carry an account id.** **Share mine** writes `"ownerId"` into the visit card: the server account id while signed in, else the profile id from `player.json` (the stable local fallback). Your own board and hero saves use the same id. Presence reports send `"accountId"`, and presence records on the server and in guild replies carry `accountId`.
- **Raid targets and records carry `holderId`.** `KingdomVisit.OwnerId` → `RaidTarget.HolderId` → `RaidRecord.TargetHolderId`, on the wire as `"holderId"`. The field is left out when unknown (provinces, old cards), so older shapes and the C# parity fixtures are unchanged. The snapshot target key does not include the id.
- **Node matches defender notices by account id.** A notice from a card with an id gets `defenderId` and goes only to that account. A player with the same display name gets nothing. Name matching remains only for old cards and old notices without an id. "Your own hold" is also checked by account id.
- **Identity order on the server:** login token → body `accountId` → body `actor`. An unsigned request cannot claim a token account. While signed in, the client also sends its profile id as `localId`, so notices for a card shared while offline still arrive. A signed-in caller cannot claim another token account's id this way.
- **Local stub:** the same rule lives in `GameCore.DefenderMatch` (mirrors `notices.mjs addressedTo`). The sample hold has the account id `sample-rowan`, and the preview tooltip says which account the notice is addressed to.
- **Tests:** new `server/defenderid.test.mjs` (10 cases), new `Game.Core.Check` checks, and new assertions in the Godot `-- --raid` and `-- --guild` batches.

## 2026-12-01 — Persistent presence and raid-defender notices

- The Node server restores guild presence from `DATA_DIR/guild/presence.json`, including server timestamps and activity. Changed members save immediately. Repeat writes are coalesced on a 15-second interval that survives restart, with pending data flushed on graceful shutdown.
- A snapshot raid writes a pending notice marker alongside its confirmed result in `raids.json`. The service then writes `notices.json` and can recover an interrupted write on startup. A defender's sync resolves only due snapshot raids aimed at holds matching that defender. Province raids produce no notices.
- Guild fetch, store report and raid fetch replies include up to eight unread notices, oldest first. A known signed-in account's notices require its bearer token. Visit cards still supply a holder display name for matching.
- Godot shows compact outcome, loot and damage lines under the toast, with time and remaining count in the footer. Hover for full details and pause the twelve-second timer. Click to dismiss. The local stub previews the matching notice after the raid is saved.

## 2026-12-01 — Reported store growth polish

- The **Growth limit** toast and Stores note stay compact. Hover the Stores note for every adjusted server balance. When a report is clamped, the strip uses the accepted balance and keeps spending or income that occurred while the request was in flight.
- A backward server clock cannot move the saved growth timestamp backward through a spending report. Store reports and donations wait for in-flight raid claims, so a report from the same client cannot overwrite a payout.
- Local Node checks cover an ordinary report, an oversized report for a token owner, the persisted clamp, and the rollback case.

## 2026-12-01 — Server growth cap on reported stores

- **Node server:** `playerstores.mjs` adds `capGrowth`. A store report may raise each store by at most `STORE_GROWTH_PER_SECOND` (60) per second of server time since the copy's `reportedAtUnixMs`, counting at most `STORE_GROWTH_WINDOW_MS` (12 h). A first report holds at most `FIRST_REPORT_MAX` (20,000) per store. Drops are always taken. A larger rise is clamped to the allowed maximum and the reply (still `Ok`) adds `"clamped": [stores]` and `"storesNote"`. `reportedAtUnixMs` is written with each changed copy; unchanged reports keep the older time. A clock set back allows no rise. `claimRaid` credits the confirmed loot to the claimer's copy. The token still decides whose copy is checked.
- **Core library:** `StoreGrowth.cs` (same rule and note text), `GuildReply.Clamped` / `StoresNote` / `WasClamped`, `clamped` and `storesNote` in `GuildWire`. `LocalGuildService.CapStoreGrowth` (off by default) applies the rule in the stub.
- **Godot client:** `MainGuild.ApplyStoreCap` sets each clamped store on the strip to the server's count (after any donation deduction), shows the toast **Stores · Server cap** / **Gold 1,260 · server count**, and writes the full note to the Stores tab. The `-- --guild` HTTP check covers the routine sync and the pre-donation report, with a night screenshot `http_store_cap_night`.
- **Tests:** three new server tests, an HTTP clamp check with a bearer token, and Game.Core checks for rule parity, the wire fields and the uncapped default.

## 2026-12-01 — Server store and donation polish

- The home strip holds its displayed total while a donation is pending and keeps that amount out of other spending. A confirmed reply deducts it once. Save and load wait for the reply.
- Guild feedback shows the required amount and the server's count for a short store. A typed `shortStore` in the reply distinguishes this case from a rank or membership refusal.
- The Node server records an in-progress deduction in `stores.json` and a matching commit ID with the treasury update in `guild.json`. Startup keeps a committed deduction or restores the amount if the treasury write never landed. Existing files load without migration.

## 2026-12-01 — Server-side player stores pay guild donations

- **Node server:** a new `server/playerstores.mjs` keeps each player's Food, Wood, Stone and Gold in `DATA_DIR/guild/stores.json`. It uses the same temp-file-and-rename write as `guild.json`. The new `POST /api/guild/stores` takes the client's four totals as that player's copy and answers like `fetch`, plus `stores`. `POST /api/guild/donate` checks the guild rules first and then the copy. A copy that is short, or was never reported, gets `Refused` ("Not enough Wood on the server: you have 10, the donation needs 25. Nothing changed."), and nothing changes. Otherwise the copy is deducted and written, then the treasury is written, then the reply says `Ok` and includes the copy. If either write fails, both are undone and the reply is `Unavailable`. A damaged `stores.json` is kept as it is, and donations report `Unavailable` until it is fixed. Identity is unchanged: a valid bearer token names the player, and `actor` is used only when no token is sent.
- **Godot client:** donations no longer reserve or deduct anything before the request. When the strip has changed since the service last counted it, the client reports its stores (on the 5 s sync, and inside the same busy request just before a donation). The strip is debited once, only on `Ok`. A refusal for insufficient stores shows **Declined · Server counts 10 Wood · needs 25** with a toast giving the full reason. `GameHud.Reserve` / `SettleReservation` are gone; `GameHud.Debit` replaces them.
- **Core library (`godot/core/Game.Core`):** `IGuildService.ReportStores`, `GuildReply.Stores` / `Store(name)`, the `stores` field in `GuildWire`, and `GuildApi.StoresPath` with its handler. The local stub (`LocalGuildService`) keeps the same copy in memory and makes the same deduction with the same messages, so offline play behaves the same way.
- Tests: new Node service and live-server cases (deduct, refuse, write failures, restart, token identity, bad reports), new `Game.Core.Check` checks, and Godot `--guild` cases including `guild_short_stores_day/night.png`.

## 2026-12-01 — Godot server sign-in polish

- The HUD and You tab distinguish local play, signed-out HTTP, checking, online, offline, and refused tokens. A 401 pauses guild and raids together, leaving the last confirmed views available. The status points to **You** for recovery.
- Tokens attach only to a matching normalized base URL, including the path. Service switches and sign-in changes wait for pending actions so a confirmation stays with its original account.
- Local Node tests verify bearer precedence even when the request body names an account with a raid. They also cover 401 responses, unchanged balances after refusal, and the existing web routes.

## 2026-12-01 — Godot login token for guild and raid calls

- **Godot client:** **You ▸ Guest** (`POST /guest`) or **You ▸ Token** (paste a web-game token, checked with `GET /me`) signs in to the game server. **Forget** signs out. The token is kept in `user://game_session.json` and is tied to the server that issued it. The HUD chip shows **Online**, **Signed out** or **Refused**, and the Sign in card repeats the line. Staff ▸ Server ▸ Guild service adds `· token` to its status and names the account on hover.
- **Core (`Game.Core/GuildHttp.cs`):** `GuildHttpRequest` gains an optional `Bearer`. `RemoteGuildService.AccessToken` stamps it on every guild and raid request, and `SignInRefused` marks a 401. `HttpGuildTransport` sends `Authorization: Bearer <token>` on each request, and no header when there is no token. `GuildApi.Handle` takes an optional account id, and `GuildApi.Unauthorized` builds the 401 envelope. `GuildHttpHost.Accounts` makes the C# test server behave like Node.
- **Identity:** while the token is in use, the guild id is the server account id (`guest_…` / `discord_…`). Without a token, requests carry the profile id as `actor`, as before.
- **Server (`server/`):** behaviour unchanged. A valid token already won over `actor`, and a bad, empty or non-Bearer `Authorization` header was already a 401. New tests cover the guest token on guild and raid calls, 401 on raid routes with the raid envelope, malformed headers, and that a refused call applies nothing.
- **UI:** the You tab keeps its height because the banner colour and marker now share a line, so the dock still clears the 6×6 board by day and night. A 401 never silently switches to the local stub.

## 2026-11-30 — Node guild and raid API polish

- The Node startup log prints the local Godot base URL, and `GET /api` lists all nine POST routes. HTTP request errors use the same guild or raid JSON envelope as service replies. Method refusals include `Allow`, and a body over 32 KiB receives a readable HTTP 413 before the connection closes.
- The Godot adapter displays request-level refusal messages without replacing the last confirmed ledger. Guild changes and raid payouts still require a confirmed reply. All clocks used for guild and raid actions come from the Node service.
- The Node HTTP check exercises all nine routes, wall-clock timestamps, restart, and the existing static app, board, account and Discord redirect routes. It also checks that the test server emits no errors.

## 2026-11-30 — Oracle server: guild and raid endpoints for the Godot prototype

- **Server (`server/`):** nine POST endpoints (`/api/guild/fetch|found|donate|build|tier|presence`, `/api/raids/fetch|declare|claim`) answering `GuildWire` / `RaidWire` JSON, plus `GET /api` (plain-text index). Malformed body or unsupported `wire` → 400 with a `Refused` wire body; unknown path under `/api/guild` or `/api/raids` → 404; other methods → 405; body limit 32 KB.
- **Rules:** `guildrules.mjs` and `raidrules.mjs` port `Guild.cs`, `GuildSave.cs`, `Raid.cs`, `Rng.cs` and the combat formulas. `guildservice.mjs` ports `LocalGuildService` (guild + raid halves). `guildhttp.mjs` ports `GuildApi.Handle`. `guildstore.mjs` writes files atomically and supplies a monotonic clock.
- **Authority:** build starts / finishes and raid declarations / arrivals use the server clock only; request bodies carry no time and any time field sent is ignored. Client changes are written before they are confirmed; a failed write rolls back and answers `Unavailable` (a loot claim answers `Refused · Loot save pending`, as before). A damaged `guild.json` / `raids.json` makes that half `Unavailable` and is never overwritten. The guild revision is stored, so a restart does not make clients drop newer views.
- **Hardening beyond the stub:** a valid bearer token overrides `actor` (a bad token → 401); snapshot targets capped at 200 with short ids and names; at most 36 tiles per target.
- **Tests:** `server/raid.test.mjs` (C# parity fixtures `raid-parity.fixtures.json`, RNG reference values, clamping, ledger round trip), `server/guildservice.test.mjs` (fake clock, failed writes, restart, unreadable files, raids), `server/guild-http.test.mjs` (live process, existing routes, 400/404/405, token override, restart). Manually: the C# `RemoteGuildService` drove the Node server through every endpoint (28/28 checks, including "server result == C# core result").

## 2026-11-30 — Godot guild and raid HTTP adapter polish

- The Guild and Server dock report the active adapter, with distinct connection, timeout, missing API, and incompatible reply messages. The configured address and its source are available on hover. Startup fallback stays visible while guild and raids use the local stub.
- Service switching waits for pending actions and clears the old raid list immediately. A failed fetch during an established HTTP session keeps the last confirmed view. HTTP errors and incomplete success replies cannot confirm a donation or raid payout.
- The localhost guild batch covers server-clock builds and raids, an HTTP raid claim, and connected and fallback layouts in daylight and at night. The core checks also cover protocol refusals and ambiguous HTTP errors.

## 2026-11-30 — Godot prototype: HTTP adapter for the guild and raid service (asset work only)

- **Core (`godot/core/Game.Core/GuildHttp.cs`):** `IGuildTransport`, `GuildHttpRequest` / `GuildHttpResponse`, `GuildApi` (endpoint paths, request bodies, `Handle` for servers) and `RemoteGuildService`, the HTTP `IGuildService` (guild and raid methods, `Remote = true`, no state, no clock). Nothing usable back (no connection, timeout, HTTP error without a wire body, unreadable body) → `Unavailable` with the reason in `LastError`; the next good reply clears it.
- **Godot:** `HttpGuildTransport` (System.Net.Http POST, 5 s timeout), `GuildServiceConfig` (`--guild-url=`, `--guild-local`, `--guild-no-fallback`, `SC_GUILD_URL`, `user://guild_service.json`), `MainGuildServer.cs` (service choice, fallback to the local stub when unreachable at start, **Staff ▸ Server ▸ Guild service** rows). Staff ▸ Server is now two views (**Hooks · offline** / **Guild service**) so the dock still clears the 6×6 board. Unreachable lines read `Unavailable · Server unreachable · retrying`. A server lost mid-session never switches guilds.
- **Local test server (`godot/core/Game.Core.Server`):** HttpListener + `LocalGuildService` on JSON files, `dotnet run --project godot/core/Game.Core.Server [-- --port 8790 --dir guild-server-data]`. Not the game's `server/`.
- **Checks:** 22 new core checks, 376 ok (loopback through `GuildApi.Handle`, server-clock build and march, no client time in any body, 400 / 404, unreachable / HTTP 404 / unreadable → Unavailable, recovery). `-- --guild` runs a real localhost server: found, donate, build, presence and raids over HTTP, mid-session loss, fallback on / off, bad URL, Server tab clearance day and night (`guild_http_*.png`). `-- --raid`, `-- --login`, `-- --hero`, `-- --gear` and the other batch checks pass. `packages/*` and `server/` untouched.

## 2026-11-30 — Godot raid result and replay polish

- Pinned the confirmed outcome, showed the loot and building wear in the result, and added a separate scrollable **Replay** button with elapsed event timestamps.
- Renamed the visit shortcut **Plan raid**. It selects the visited snapshot and opens the Raid view. The visit card labels the service result and the saved stores separately.
- Required a saved, matching claim before crediting loot and ignored duplicate receipts and stale ledger views. Failed ledger writes retry, and a failed claim stays available for collection.

## 2026-11-30 — Godot prototype: asynchronous PvP raids (asset work only)

- **Core (`godot/core/Game.Core/Raid.cs`, `RaidService.cs`, `RaidWire.cs`):** `RaidFighter` (the hero's combat numbers, clamped by `Sane`), `RaidTarget` (province or snapshot, read-only, with a revision), `RaidRules.Resolve` (deterministic fight with the hero's maths on an FNV-1a seed of attacker, target, revision and declaration time; at most 150 ticks; defender holds on a draw; victory takes 12% of each store, max 250, and wears one building) and `RaidRules.Apply`. `IRaidService` (`FetchRaids`, `DeclareRaid`, `ClaimRaid`) is a thin extension of `IGuildService`. `LocalGuildService` gains the raid half: three seeded provinces, a 30 s march on the service clock, one raid per raider, no double attacks, a 5 min cooldown per target, own-hold refusal, loot handed over once, `user://raids.json` storage, Unavailable on a damaged ledger (never overwritten). `HeroGlance.Fighter` lets a visited hero defend its hold. `RaidWire` serializes replies, declarations and the ledger.
- **Godot (`scripts/MainRaid.cs`):** **Guild ▸ Raid** view (target picker, Declare raid, march countdown and bar, scrolling result and replay), **Visit ▸ Raid**, **Scout** (read-only province redrawn from confirmed replies), a **Raided · …** line on the visit card from the service ledger, polling at arrival, automatic loot claim. The raid ledger is flushed on Menu and quit.
- **Checks:** 42 new pure-core checks in `Game.Core.Check` (351 ok). New windowed `-- --raid` batch check (`MainRaidCheck.cs`, `raid_*.png`). `-- --guild`, `-- --hero`, `-- --gear`, `-- --save`, `-- --ui`, `-- --stores`, `-- --login`, `-- --player` and `-- --shared` pass unchanged. `packages/*` and `server/` untouched.

## 2026-11-30 — Godot guild service feedback and presence polish

- Added one status line in Treasury and Halls for waiting, confirmed, declined, unavailable and save-pending requests. Reserved donations only debit the displayed home balance on confirmation.
- Ignored replies from replaced services and views older than the confirmed snapshot. Accepted updates refresh the hold and hero modifiers regardless of which request carried them. Hall builds use a single service clock sample and overdue builds persist after reopening the stub.
- Labeled guild activity **Last seen** and visitor activity as saved. Queued presence changes during an in-flight request. Extended the checks for delayed refusal, read-only visit controls and day/night board clearance.

## 2026-11-30 — Godot prototype: server-authoritative guild service (asset work only)

- **Core (`godot/core/Game.Core/GuildService.cs`):** `IGuildService` (async `Fetch`, `Found`, `Donate`, `StartBuild`, `UnlockTier`, `ReportPresence`) owns the guild. Each `GuildReply` carries a status (`Ok`, `Refused`, `NoGuild`, `Unavailable`), a message, the halls finished while handling it, a `Persisted` flag and a read-only `GuildView`. The view wraps a private clone of `Guild` and exposes only reads plus `Can` for button hints. Its `Revision` goes up with every confirmed change. `GuildPresence` holds last active (service clock) and current action per member.
- **Stub:** `LocalGuildService(IGuildStore, clock)` is the in-process implementation. It stamps builds from its own clock, finishes due builds on any request, stores after every confirmed change (and at least every 15 s on `Fetch`), keeps a change and retries when a write fails, and refuses everything without overwriting when the store is unreadable. It also refuses mutations from anyone not on the roster. `MemoryGuildStore` is for checks and batch runs. `GuildFileStore` (Godot) writes `guild.json` atomically.
- **Wire (`GuildWire.cs`):** the reply JSON a server would send (`wire: 1`, status, message, finished, persisted, and a view with revision, server time, the guild in `GuildSave` format and presence). It round-trips exactly. An unknown wire version is refused.
- **Godot shell (`MainGuild.cs`):** holds only the last confirmed `GuildView`. Actions send requests and apply the reply. Donations set the stores aside and refund on refusal. A due build triggers a fetch (retried once a second), plus a routine fetch every 5 s. `CreateGuildService()` is the single swap point. Presence reports "on their board", "in the guild hold" and "visiting <owner>". The guild hold card shows the most recent other member's activity, and the roster tooltip lists everyone's. Guild buttons are refused during a visit to someone else's kingdom.
- **Checks:** 20 new core checks (no-guild, ranks, visitor refusal, service clock boundaries, presence, wire round trip, restart, failed write, unreadable store). `-- --guild` now drives the service: it checks confirmation-only updates, a stale reply being ignored, visitor refusal, presence in the hold card and while visiting, a refused file, and restarted services before, during and after a build.

## 2026-11-30 — Godot wall-clock timer polish

- Matched expedition and hall countdowns across the dock and board cards. Cooling skills have higher contrast and short building actions show a tenth-second countdown. Timer tooltips include the dated local deadline.
- Anchored departures to the shared frame sample and settled expedition returns at the exact deadline, including between combat ticks and after the offline cap. Hero, guild and building-action checks cover the last millisecond before completion.
- Split the away recap into elapsed real time, local return time and the counted combat or rest window when capped. A live catch-up uses the prior hero snapshot before the guild publishes a finished hall, just as save/load does.

## 2026-11-30 — Godot prototype: wall-clock timers and a shared clock (asset work only)

- **Core (`godot/core/Game.Core/Clock.cs`):** `WallTimer` (absolute start / end in Unix ms, `LeftMs(now)`, `Permille`, `Countdown`) and `ServerClock` (one sample per frame, never backwards in a session, manual mode for checks, `Skip`, `ApplyServerTime` from a round trip, `UseLocal`).
- **Hero:** `ClockUnixMs` moves 600 ms per tick; `CatchUp(now)` runs every whole tick the clock has passed. The expedition is a `WallTimer` (`ExpeditionTrip`) and skill cooldowns are absolute ready times (`ReadyAtUnixMs`, `CooldownMs`); `ExpeditionWait` / `Cooldown` stay as rounded-up tick views. `SkipTime` and `Rebase` handle time past the offline cap and a clock set back.
- **Offline:** `Offline.CatchUp(hero, now)` uses wall-clock time from the hero's saved clock. Fighting is capped as before; whole ticks past the cap still finish expeditions and cooldowns, and the hero's clock lands on now. A negative gap runs nothing and keeps every timer's time left.
- **Guild:** halls store a build `WallTimer`; `StartBuild(member, hall, now)` and `Update(now)` replace `Advance(ms)`. `Rebase` keeps builds' time left when the clock goes back.
- **Saves:** `hero.json` v5 (`clockUnixMs`, `expeditionStartUnixMs` / `expeditionDueUnixMs`, `readyAtUnixMs`); `guild.json` v2 (`buildStartUnixMs` / `buildDoneUnixMs`). Older versions load by counting their ticks / ms from the save time. Hand-edited timestamps are trimmed.
- **Godot shell:** `MainTime.cs` owns the shared clock; hero, guild, Kingdom view, Visit card and building-action cooldowns read it. A 10 s+ live gap runs as time away. Countdown tooltips show the real end time. Staff **Server** tab gets a real-time line and **Skip +1 min / +10 min**. Batch checks use a frozen manual clock.
- **Checks:** new core wall-clock section (timer maths, clock rules, same-start determinism, time-shift invariance, capped offline with a later expedition, set-back clock, v4 → v5 and v1 → v2 conversion); `--hero`, `--gear`, `--guild` and `--stores` drive the shared clock instead of real waits.

## 2026-11-30 — Godot guild and visit polish

- Pinned the treasury balances and guild bonus, made the acting rank visible, and added home stock counts to donation tooltips. The selected hall's tier and bonus appear first in Halls. Hero ▸ Kingdom labels guild and personal hold sources.
- Made the visit card the single place for snapshot activity and added a slim tile outline for inspection. Board-changing buttons and staff shortcuts respect the read-only guard. Sharing from home creates a new visit card without overwriting an existing one.
- Expanded `-- --guild` to cover short donations, snowy-night Treasury and visit views, elapsed construction on reload, staff button refusals and preservation of existing visit cards.

## 2026-11-30 — Godot prototype: local guild kingdom and kingdom visiting (asset work only)

- **Guild core (`godot/core/Game.Core/Guild.cs`, `GuildSave.cs`):** a guild with a name, tier 1–3, a four-store treasury, a roster (Guild Master, Officer, Member) and six halls with per-tier bonuses. `Guild.Can` gates every action by rank, tier, treasury and the one-build-at-a-time rule; a refused action changes nothing. `Advance(ms)` finishes builds (20 s × target tier). `Snapshot()` returns the guild's own `KingdomModifierSnapshot` (opens no expeditions or mastery gates). `GuildSave` v1 trims hand-edited tiers and refuses unknown halls, stores and ranks.
- **Combine (`Kingdom.cs`):** `KingdomModifierSnapshot.Combine(board, guild)` sums both, applies the board's caps, or-s the flags, keeps the board's `Sources` and stores the guild part in `Guild` (display only). The hero still receives one snapshot via `SetKingdom`; hero saves are unchanged (v4) and keep the combined effect for offline catch-up.
- **Visit core (`Visit.cs`):** `KingdomVisit` (owner, source, last active, frozen tiles / units / stores, modifiers, `HeroGlance`) and `Presence(now)` — "Last active 12m ago · expedition out, back in ~20s · fighting Grey Wolf".
- **Godot (`MainGuild.cs`, `MainVisit.cs`):** new **Guild** tab (Guild · Halls · Visit), `user://guild.json`, `user://visits/`, the guild hold and visit renderer, the visit card in the Selected corner, read-only key / button guards, **Share mine**. Hero ▸ Kingdom lists the guild's bonus first in teal.
- **Dock footer:** a status message (save, load, export) now replaces the scout line and clears after 10 s, so the dock no longer grows into the board's west corner on Skills & gear or Mastery.
- **Checks:** Game.Core.Check adds guild ranks, costs, tiers, timing, snapshot, combine caps, save round trip and visit immutability / presence. New windowed `-- --guild` batch. `--hero`, `--gear`, `--save`, `--stores`, `--build`, `--train`, `--player`, `--shared`, `--login` re-run. `packages/*` and `server/` untouched.

## 2026-11-30 — Godot gear sets and mastery polish

- Shortened gear slot labels and added stash previews that identify sidegrades, set pieces and plain upgrades. Each preview names the next item and shows stats, swing time and perks where applicable.
- Split gear feedback into set progress, active effects and equipped sidegrade perks. Combat tooltips show effective cooldowns, Second Wind healing and the Guard perk. The combat log reports the script's next action when a queued skill is cancelled.
- Gave each mastery checkpoint a text status and put the 10% cost on Rally. The pool shows the next threshold and the cost of a knock-down. The gear batch checks Warden's scripted Guard, two full sets, mixed pieces from all three sets, and loss of Drilled after Rally.

## 2026-11-30 — Godot prototype: gear sets, sidegrades and the mastery pool (asset work only)

- **Stash (`godot/core/Game.Core/Equipment.cs`):** every item found is kept. Auto-equip now only swaps plain gear for better plain gear; set pieces and sidegrades (`ItemDef.Special`) never go on by themselves and a worn one is never swapped out. `Hero.Wear(id)` puts on an owned item.
- **Gear sets (3):** **Warden's Watch** (Kettle Hat + Pavise) — the idle script raises Guard below 50% HP, also offline. **Outrider's Kit** (Sabre + Riding Leathers) — Quick Strike recharges in 3 s. **Pilgrim's Vestments** (Cowl + Habit) — Second Wind heals 50% and recharges in 16.2 s. Pieces are mid-tier; the best plain gear still scores higher in every slot.
- **Sidegrades (3):** **Ash Quarterstaff** splits style xp evenly with Defence (Attack when training Defence); **Herbalist's Cloak** steps back below 25% HP, rests to full and goes back in by itself; **Parrying Dagger** lets Guard keep the swing. Sets and sidegrades come from a new expedition find roll (40%, favouring pieces not owned yet).
- **Mastery pool (`Mastery.cs`):** 0–10,000 points from damage landed (+1), kills (+4) and skill uses (+1); a knock-down drains 250 (2.5%). Checkpoints: **10%** Quick recovery (up in 3 s), **25%** Quartermaster (board building actions recharge in 1.5 s), **50%** Drilled (cooldowns −25%, needs a working Barracks), **95%** Veteran (the idle script uses Quick Strike when ready, needs a clean Academy). A bonus is on only while the pool is at or above its checkpoint. **Rally** (key **0**) spends 10% to make every skill ready. `KingdomModifierSnapshot` gains `DrillYard` and `Library`.
- **Save v4:** stash, mastery pool, the cloak's stepped-back flag and both gates. v1–v3 files still load.
- **Godot (`MainGear.cs`, `MainHero.cs`):** **Skills & gear** has four slot buttons (click = next item in the stash), a two-line Sets / Sidegrade area and the combat totals; skills sit on one row (`Atk · Str · Def · Vit`, xp in the tooltip). A new **Mastery** view shows total level, the pool with four tick marks, Rally and the checkpoint rows (gold ✓ on, amber *needs Barracks/Academy*, dim not reached). Hero ▸ Kingdom lists both gates. Toasts for finds, full sets and checkpoints reached / lost.
- **Checks:** Game.Core.Check adds set, sidegrade, stash, find, checkpoint, gate, Rally and v4 save checks; `-- balance` prints the pool after an hour. New windowed `-- --gear` batch. `--gear`, `--hero`, `--login`, `--save`, `--shared`, `--player`, `--stores`, `--build`, `--train` pass. `packages/*` and `server/` untouched.

## 2026-11-30 — Godot skill overlay and offline combat polish

- Put the **7**, **8**, and **9** bindings on ready slots and brightened disabled cooldown text. The queue line distinguishes the next action from waiting for a foe. The combat log retains twelve events, with explicit replacement and cancellation messages.
- Reworded **Offline combat** to explain the knock-down risk, resting, and expedition returns. The recap puts the offline-rest outcome beside the elapsed time.
- Matched the overlay to the day/night theme and hid it during key help and the offline recap. The core check compares offline and live event order, including a skill queued at save time.

## 2026-11-30 — Godot prototype: active combat overlay and Offline combat switch (asset work only)

- **Skill bar (new, `godot/core/Game.Core/ActiveSkills.cs`):** three slots — **Quick Strike** (swing at once, 6 s cooldown), **Guard** (blocks every landing blow for 3 s, costs the swing, 12 s), **Second Wind** (heal 35% max HP, costs the swing, 24 s). The idle script still swings on its own. `Hero.QueueSkill` queues one skill; on the next tick with a foe present it replaces the script's next action and the swing timer restarts. Pressing the queued slot again cancels. Resting or a knock-down drops it unspent. New events `SkillUsed` and `Blocked`.
- **Offline combat switch (new, `Hero.OfflineCombat`):** on (default, as before) offline catch-up fights with the idle script and no skills; off, `Offline.Run` runs the same ticks resting (expeditions still return) and the summary says so (`OfflineSummary.CombatSkipped`). Live play is unchanged.
- **Overlay (`godot/buildings/scripts/MainHero.cs`):** a slim card at the bottom centre while Hero ▸ Combat is open: the slots (keys **7 / 8 / 9**, cooldown seconds, gold ▶ when queued), a *Next:* line, the **Offline combat** switch and an orange risk line. The log shows the queue, the skill firing and each blocked blow. The dock keeps its old height.
- **Save:** `HeroSave` v3 adds queued skill, cooldowns, Guard, skills used and the switch. v1 and v2 load with skills ready and Offline combat on.
- **Balance sketch:** `Game.Core.Check -- balance`. Over an hour, active play gets more kills (+4% to +68%) and far fewer knock-downs; idle still progresses in every scenario, and XP rises by under 15%. Core check 111 checks; `-- --hero` adds skill-bar parity, overlay clearance (day and night) and an offline-off load. `--login`, `--save`, `--shared`, `--player`, `--stores`, `--build`, `--train` still pass. `packages/*`, `server/` untouched.

## 2026-11-30 — Godot Kingdom view and expedition polish

- Grouped the Hero tab's active modifiers by skill, combat and time. The scrollable building list highlights worn, damaged and unfinished sources.
- Made the expedition countdown and the returned Gold visible in Kingdom. The board asks the core to start a trip, and the core event pays the Gold strip on return.
- Kept seconds in offline durations, including the worn Cottage's 7m 30s bonus.
- Refreshed the board snapshot after a board load and immediately before a hero save. The Hero batch compares wear changes and expedition rewards against a separate core hero.

## 2026-11-30 — Godot prototype: kingdom modifiers feed the hero, plus expeditions (asset work only)

- **`godot/core/Game.Core/Kingdom.cs` (new, pure C#):** `KingdomModifierSnapshot` — skill xp bonus %, Attack / Strength / Defence bonus, max HP bonus, offline-cap bonus, expeditions open, expedition ticks saved, plus a display-only `Sources` list. `FromBuildings` reads `(kind, Ready / Worn / Damaged / Building)` pairs: ready buildings give the full bonus, worn ones half, damaged buildings and construction sites nothing, then caps apply. Table: Academy +10% xp, Chapel +5% xp, Archery Range Atk +4, Barracks Str +4 and opens expeditions, Watchtower Def +3, Gate Def +2 and opens expeditions, Infirmary +6 max HP, Granary +30 min offline cap, Cottage +15 min, Stables expeditions 18 s faster.
- **Core consumption:** `Hero.SetKingdom(snapshot)` is the only entry point. The tick scales every xp gain, adds the stat bonuses to gear in hit chance and max hit, and adds max HP. `Hero.OfflineCapMs` (1 h + bonus) is the default cap for `Offline.Run`. New `Expedition`: `Hero.StartExpedition()` (needs a working Barracks or Gate; 100 ticks = 60 s, 70 with Stables) returns inside `Hero.Tick` with style xp, half to Vitality, gold, and a 25% chance of a drop from the current foe. New events `ExpeditionOut` / `ExpeditionBack`; `OfflineSummary.Expeditions`.
- **`HeroSave` v2:** saves the kingdom effect and the expedition in flight, so offline catch-up uses the kingdom as it was at save time. v1 files still load (no kingdom). Out-of-range kingdom values are trimmed to the caps.
- **Board (`scripts/MainKingdom.cs`, new):** reads `_placed` every 0.25 s, publishes a new snapshot only when it changes and never touches skills, gear, HP or gold. **Hero ▸ Kingdom** shows the total, one line per contributing building (worn / damaged / being built marked) and the expedition button with a progress bar. The Barracks and Gate Selected cards gain **Expedition · 5**. Expedition gold pays into the Gold store with a toast. Skills & gear shows totals including the kingdom.
- **Checks:** `Game.Core.Check` adds 27 kingdom / expedition / save checks (online vs offline parity with a kingdom and an expedition). `-- --hero` adds the default-board snapshot, the Kingdom view (night, damaged, expedition captures), wear → half → nothing → repaired, the Barracks card action, expedition parity with the pure core and a 1h 45m offline cap. `-- --stores` now asserts the Watchtower has no actions and the Barracks offers Expedition. All Godot batch checks pass.

## 2026-11-30 — Godot Hero view and offline recap polish

- Split the Hero tab into **Combat** and **Skills & gear** so the dock clears the board. The recent log uses brighter text and scrolls without zooming the board.
- Grouped time, combat, XP and gear in **While you were away**. The summary reports a cap only when time exceeded the configured limit.
- Hero autosaving pauses for the session when a save cannot be loaded, preserving the existing file.
- Added event-by-event parity to the core check and day/night layout and staff-navigation checks to `--hero`.

## 2026-11-30 — Godot prototype: pure character core, Hero tab and offline summary (asset work only)

- **`godot/core/Game.Core/` (new, no Godot references):** `Rng` (seeded SplitMix64, whole state in one `ulong`), `Skills` (Attack, Strength, Defence, Vitality; integer xp curve, max level 60), `Equipment` (Weapon, Shield, Head, Body; 14 items with Attack / Strength / Defence bonuses and weapon speed), `Foes` (six foes, gold range, drop table), `Combat` (events and integer formulas), `Hero` (state and `Tick`), `Offline` (`Run` + `OfflineSummary`, 1-hour default cap), `HeroSave` (versioned JSON; the caller passes the save time in).
- **`godot/core/Game.Core.Check/` (new):** console self-check (determinism, chunked vs single runs, live vs offline equality, cap, save round trip, refusals) and `offline <seconds> [seed]` summary runner.
- **Godot bench (`MainHero.cs`, new partial `Main`):** player **Hero** tab with skills and xp bars, gear and bonuses, max hit and hit chance, **Attack / Strength / Defence** style, **◂ foe ▸**, **Rest / Fight**, both hp bars and a six-line idle combat log. The core ticks every 0.6 s of real time. Kill gold goes to the strip's **Gold** store. Level-ups and new gear show a toast.
- **Return from offline:** the hero saves to `user://hero.json` every 15 s, on **Menu** and on window close. On open, the time away (capped at 1 hour) runs through the same `Hero.Tick` and a **While you were away** card lists time, kills, knock-downs, gold, xp, level-ups and gear. **Continue** / **Esc** closes it.
- `SecondCrownBuildings.csproj` references `../core/Game.Core`. The Hero tab is added after the Server tab, so existing tab indices are unchanged. Batch runs other than `--hero` leave the hero still and never touch `hero.json`.
- **Check:** `-- --hero` (new). `--shared`, `--login`, `--player`, `--save`, `--stores`, `--build`, `--train` still pass.

## 2026-11-30 — Web: system-upgrade notice

- Added a dismissible **System upgrade in progress** notice at the top of the main page (`hud/SystemUpgradeNotice.tsx`, `hud/system-upgrade-notice.css`). It does not block play, uses the chrome tokens for Dusk, Night and Parchment, and **✕** hides it on that browser. No game systems, tabs or board behaviour changed.

## 2026-11-30 — Godot sign-in and staff tools polish

- Gave **Enter the hold** a stronger primary button and kept Discord feedback and errors inside the sign-in card.
- The profile card, **You** tab and HUD now use the same three Discord labels. The strip keeps the signed-in name above the status and gold **STAFF** badge.
- Added a distinct **Staff tools** entry and dock heading. Signing out locks the testing pages and keys even when launched with `--as-staff`. **View as player** resumes the automatic clock and staff access returns on the next sign-in.
- Sign-in saves the display name and signed-in state in one profile write.

## 2026-11-30 — Godot prototype: sign in, Discord link and staff tools (asset work only)

- **Sign in card (`MainLogin.cs`):** display name, **Link Discord**, **Enter the hold** (Enter). Shown on the first visit and after **Sign out**; blocks board keys and clicks; an empty name is refused.
- **Profile v2 (`PlayerIdentity.cs`):** adds `discordId`, `discord` (`none` / `pending` / `verified`), `signedIn` and a local-only `staff` flag. Version 1 files load signed out. `ToWire()` carries the Discord claim, never `staff`. Offline **Link Discord** saves a `placeholder-<id>` as pending; **Unlink** clears it.
- **HUD:** the strip chip shows the Discord status and a **STAFF** tag under the name (no extra width). **You** adds Discord status, Link / Unlink and **Sign out**.
- **Staff lock:** World, Board, Units, Life, Tools and the new **Server** tab sit behind a **Staff** tab (the staff row replaces the player row; ◂ returns). Store ±25 rows, the idle Encounter card and the testing keys (T Y N L W 1–3 G F O M Space K R C U X B J = - F5–F10) are staff only and leave the key list for players. Players' day cycle plays on its own.
- **Staff switches:** `-- --as-staff` launch flag or `"staff": true` in `player.json` (after sign-in). **Staff ▸ Server ▸ View as player** hides the tools for the session.
- **Server hooks (`OracleHooks.cs`):** `IOracleServer` with `RequestSharedTime`, `BeginDiscordLink`, `VerifyDiscord`, `CheckStaff`, `SendPresence`; `OfflineOracle` answers nothing. No network calls.
- **Check:** `-- --login`. Other board checks run as staff and still pass.

## 2026-11-29 — Godot shared clock and Players card polish

- Enlarged the time and source tag. The phase and weather fit on the top strip at 1280×720 and move into the clock tooltip in narrower windows.
- Made **You** a separate label and brightened names and targets. The Players card shows two remote rows at a time and scrolls within its existing 150 px width. The dock header now shows **F2**.
- Loading a board jumps the clock directly to the saved time of day and keeps the current day, including when the old and saved times are on opposite sides of midnight.
- Extended `-- --shared` to check the day and night strip, the clock after loading, list scrolling, and board clearance with a full list.

## 2026-11-29 — Godot prototype: shared clock and players list (asset work only)

- **Shared clock (`SharedClock.cs`):** the top strip shows `Day n · hh:mm` and a **LOCAL** tag. Dawn is 06:00, noon 12:00, dusk 18:00 and night 00:00; the hour runs while the cycle plays, the day goes up at midnight (and back with Shift+T, never below Day 1), and a load keeps the day. The tooltip explains the future server role and gives the phase and weather.
- **Server hook:** `Main.ApplySharedTime({version, day, time})` moves the sky and switches the tag to green **SERVER**; bad or newer snapshots are refused. `SharedClock.ToWire()` is the snapshot, `Main.UseLocalTime()` goes back. Nothing is sent or received yet.
- **Players card (`PresenceList.cs`):** a 150 px card on the dock's top-left edge with your colour, name *(you)* and marker target, plus a placeholder line for other players (`Main.ShowRemotePlayers(rows)`). **F2** or **Hide** / **Show** folds it; **H** hides it with the dock. It stays left of the board's west corner.
- **Strip:** below 1440 px the phase and weather words move into the clock tooltip, and the hold name hides below 1340 px, so the clock fits at 1280.
- **Check:** `-- --shared` (clock, server hook, list, dock and card off the board on all eight tabs, every shortcut). Other board checks still pass.

## 2026-11-29 — Godot player identity and presence polish

- The strip chip gives the banner colour and name a stable space. **You** keeps the name field, **Apply**, the named colour, a checkmark on the selected swatch, and the marker target in the compact dock.
- The camera-facing pennant uses a dark rim and a light outlined name. It chooses a side clear of the HUD, drops the name when space is tight, and yields to an active placement preview. Scene depth keeps scenery in front of it where appropriate.
- **Enter** or click-away applies a name. **Esc** cancels. Function keys and camera panning stay inactive while the name has keyboard focus. A failed profile write keeps the previous name and colour.
- The `-- --player` check exercises the chip, six free tile centers, day and snowy-night marker layout, editing and shortcuts, profile round trip, and locked-file handling on Windows.

## 2026-11-29 — Godot prototype: player identity and presence (asset work only)

- **Identity (`PlayerIdentity.cs`):** id (GUID), name (cleaned: no control characters or `[ ] < >`, spaces collapsed, 16 characters max) and one of eight colours (Crimson, Amber, Lime, Jade, Sky, Violet, Rose, Pearl). Stored in `user://player.json` (version 1: `id`, `name`, `colorIndex`, `color`), written through a temp file. First run makes `Player 123` and a random colour; a damaged file is kept as `player.json.bad` and replaced. `ToWire()` returns the same fields for a future server.
- **HUD:** a player chip (colour dot + name) on the top strip left of **Keys**; clicking it opens the new **You** dock tab with the name box focused. **You** tab: name box + **Set** (Enter keeps, Esc cancels, click-away keeps, empty refused with a red notice), eight colour swatches, a `Marker:` line and the file / id line. The Keys modal has a **You** group. Dock tabs use 1 px side padding and no gap so eight tabs fit the 292 px dock.
- **Presence marker (`PresenceMarker.cs`, `MainPlayer.cs`):** a swallow-tail pennant in the player's colour with the name above it. It follows the selected building or unit and moves to an empty tile when you click one (selection unchanged; previously such a click did nothing). Placed at the tile's left screen corner or beside the unit, scaled with zoom, unshaded with a dark backing and a depth-ignoring outlined name for day, night and snow. `Presence` (kind tile / building / unit, row, col, target) and `Main.PresenceWire()` form the future server message. Nothing is sent.
- **Shortcuts:** typed letters go to the name box only; Enter, Esc or any click outside the box returns the keys to the board.
- **Check:** new windowed batch `-- --player` (temporary `player_check_*.json` in `exports/`) saves `player_day.png`, `player_unit_night.png`, `player_tab.png` and checks name cleaning, the file round trip, chip and tab, typing vs shortcuts, Enter / Esc / click-away, swatches, the marker on building / unit / empty tile, and routing of 64 board shortcuts. `-- --save`, `-- --train`, `-- --stores` and `-- --build` still pass. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot save and load polish

- **Save board · F5** and **Load board · F6** sit at the top of the compact Tools tab. A brief upper-left notice shows the outcome and detail in day or night. The dock keeps the short result, and the tooltips and console give the full file path.
- F5 writes a temporary file beside `user://board_save.json` and replaces the previous save in one move. A failed replacement leaves the previous save available. F6 checks the whole snapshot, including numeric fields and tile conflicts, before restoring the board.
- Loading restores placed buildings and units, unit facing, stores and weather. Unfinished sites start in their saved pose. Valid version 1 saves from before the facing field still load. Fresh boards open with the default layout and load only on request.
- The `-- --save` batch uses its own temporary file in `exports/`. It checks the default layout, a locked replacement on Windows, both buttons and keys, repeated loads, active sites, refused files, and the board controls after loading.

## 2026-11-29 — Godot prototype: save and load the board (asset work only)

- **Save / load (`MainSave.cs`, new partial of `Main`):** **F5** / Tools ▸ **Save board** writes `user://board_save.json` (Windows: `%APPDATA%\Godot\app_userdata\Second Crown Buildings\board_save.json`). **F6** / Tools ▸ **Load board** restores it. The JSON (version 1) holds placed buildings (kind, tile, wear, construction progress), trained units (kind, tile, training progress), Food / Wood / Stone / Gold, the exact time of day and play state, weather, the wear of every starting building, unit wear and stance.
- **Safe load:** the whole file is parsed and checked (kinds, tiles, enums, version) before the board changes. No save, a damaged file or a newer version gives a red toast and leaves the board alone. A good load ends a running skirmish, clears fires and omens, replaces placed buildings and trained units, and resumes anything that was still under construction or in training from its saved progress.
- **Feedback (`GameHud.Toast`):** a short green or red line centred under the top strip that fades after about 2.5 s, also visible with the dock hidden; the dock footer repeats it with the file path. The Keys modal lists **F5 · F6**.
- **Supporting changes:** `GameHud.Set(store, value)`, `SkyController.Restore(time, weather, playing)`, `StartProgress` on `ConstructionSite` / `TrainingSite`, optional `progress` / `select` on `PlaceBuilding` / `TrainUnit`, and quiet `RemoveNewestBuilt` / `RemoveNewestTrained`. Removed buildings now leave the tree at once, so a building placed on the same tile in the same frame keeps its name. Placement no longer treats a fading `fx` pop on a tile as scenery, which could leave a tile's scenery hidden after undo.
- **Check:** new windowed batch `-- --save` (own file `board_save_check.json`) saves `save_saved.png`, `save_loaded.png`, `save_refused.png`, and checks the round trip, a double load, post-load construction, training, placement, skirmish and keys, undo restoring scenery, and refused files. `-- --build`, `-- --train` and `-- --stores` still pass. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot stores, building feedback and bridge polish

- The 36 px strip keeps larger, steady Food, Wood, Stone and Gold totals beside signed changes. Green marks a gain, amber marks a spend, and a red **Short** marks a refused spend. Seven shorter dock tabs fit around the default board.
- Building actions keep their three-second bustle and 2.5-second cooldown. A small lift, one tile-level pulse and readable amounts make a successful action visible. **Selected** shows the numbered actions and their costs or shortages, then confirms the exchange and counts down.
- **F7** writes a single finished building (or the Keep) to `godot/buildings/exports/bridge/<Kind>.glb` and writes the companion JSON from the stripped, rest-pose model. The dock reports both files, and the terminal prints both paths.
- The windowed `-- --stores` check covers the strip and dock dimensions, clear day and snowy-night transactions, the 5/6 keys and action gates, and reading the exported Farm meshes back from the GLB.

## 2026-11-29 — Godot prototype: stores, building actions, bridge export (asset work only)

- **Store strip (`GameHud.cs`):** the top strip shows Food, Wood, Stone and Gold (Folk removed). The values are prototype numbers with a slow trickle. `GameHud.Change(store, amount)` adds or spends and refuses an overspend. `Get`, `CanPay` and `Refuse` are also new. Counters flash green on a gain, amber on a spend and red on a refusal, with a small scale pulse.
- **Stores tab (`MainEconomy.cs`, new partial of `Main`):** a seventh dock tab (the 292 px dock still fits all seven). It has +/− 25 per store, **Gather all +25** (`=`, also `+` / keypad +) and **Spend all −25** (`-`, all or nothing). Two buttons mirror the selected building's actions, and a note line reports the last change.
- **Building actions:** the `Selected` card has an action row (`HudPanel.Actions`) with up to two buttons; **5** / **6** press them. Farm Gather +40 Food · Granary Store grain +25 Food · Cottage Bake bread +15 Food · Lumber Camp Chop +40 Wood · Sawmill Saw planks +30 Wood · Quarry Cut stone +40 Stone · Mason Yard Dress stone +30 Stone · Gold Mine Mine +30 Gold · Mint Strike coin +25 Gold for 10 Stone · Market Sell wood (30 Wood → 20 Gold) / Buy food (15 Gold → 30 Food) · Keep Collect taxes +20 Gold · Chapel Tithe +10 Gold. Each action triggers a 3 s bustle (`Ambient.Boost`), a squash-and-spring tween, two pop rings, eight store-coloured chunks and zoom-scaled floating text. A 2.5 s cooldown per building follows. Actions are hidden while under construction and disabled when damaged.
- **Bridge export:** **F7** / Tools ▸ **Bridge export** writes one finished building to `exports/bridge/<Kind>.glb` plus `<Kind>.json` (kind, wear, size, bounds, axes). It uses the selected building, or the Keep. CLI: `-- --bridge` / `-- --bridge=Farm` (works with `--headless`). It applies the same stripping rules as F9.
- **Checks:** the new `-- --stores` batch covers the strip, keys, cooldown, refusals, damaged and construction gating, and both bridge paths, and saves `stores_*.png`. `-- --build`, `-- --train`, `-- --skirmish` and `-- --ui` still pass.

## 2026-11-29 — Godot unit placement and training polish

- The unit preview uses a higher-contrast silhouette, a dark-edged ring at its feet, and a three-quarter view. The preview and trained model share a tile origin, facing and factory scale. Green marks a free tile, red marks a blocker, and amber marks a hovered training site.
- Training runs for 2.8 seconds with a short ground-level arrival, a ready pose and stationary drill stakes that light in sequence. Selected shows the drill step and progress first, then shows completion and the normal unit details.
- The Train units section puts the unit name between its arrow buttons and groups its shortcuts with building placement in Keys. Switching sections puts away the previous placement tool. **Backspace** dismisses the last unit in Train mode and undoes a building otherwise.
- New units pick up the current weather immediately. While a unit drills, **R** sets its stance for completion and **C** skips it. The windowed `-- --train` check covers foot and mounted alignment, weather, section handover, training, walkers, and placement undo.

## 2026-11-29 — Godot prototype: unit placement / train mode (asset work only)

- **Train mode (`MainTraining.cs`, new partial of `Main`):** **I** opens **Build ▸ Train units** and starts training. A see-through ghost of the chosen unit and the build-mode tile frame follow the mouse: green on an empty tile, red where a building, prop or unit stands (the dock names it). Left-click places a copy on the tile centre, facing the camera. **, / .** choose among all 20 unit kinds, **Backspace** while training (or **Dismiss last**) removes the newest trained unit, **Esc** / right-click / **I** leave train mode. **A** and **I** stop each other.
- **Training feedback (`TrainingSite.cs`):** a 2.8 s state — gold light column and the unit rising out of it with a gold sheen (Mustering), ready stance while eight drill stakes light up (Drilling), sheen fades and a gold ring pops (Reporting) — then the unit is a normal board unit (V / click, R, C, U, Shift+O include it).
- **Selected panel:** the new unit is selected at once and shows `In training NN%`, a bar and the step, then `Trained just now · #n of n`, its duty (`trained on D4`), wear, speed, attack and stance. Header reads `training · I / Esc stop` while train mode is on.
- **Dock & keys:** the Build tab gets a **Buildings | Train units** switch (no seventh tab, so the dock stays 292 px). The Keys modal has a new **Train** group. `EnsureGhostFrame` and `TintGhost` are shared between build and train mode. Every earlier key is unchanged; Backspace outside train mode still undoes buildings.
- **Check:** new windowed batch `-- --train` saves six `train_*.png` previews (day and snowy night) and checks the unit keys, A / I hand-over, blocked tiles, panel lines, dismissal and the existing build / board keys. `-- --build` still passes. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype polish for placement and construction

- The placement ghost sits at finished height and scale. A dark-backed green or red frame with raised corners and a faint fill reads by day and on snowy nights. The preview clears over HUD cards, and an active site keeps its blocked frame while the duplicate model clears away.
- Braced timber scaffold reads from all four camera angles. The building rises steadily over the existing 3.4-second sequence, with a brief gold ring on completion. **Selected** shows progress and the current step up front, then shows elapsed time from completion and restores the building details.
- **A** opens the compact **Build** tab. Its model picker, **Start/Stop placing**, **Undo last** and tile readout fit the 292 px dock. **Backspace** works with placement off, and right-click stops placement over the dock as well as the board.
- The Encounter card uses a tighter roster and keeps the **K** action in its header, leaving more room above the Watchtower during snowy skirmishes.
- Extended the windowed `-- --build` batch with day and snowy-night captures and checks for the six default free tiles, preview-to-building alignment, and undo during and after construction. Updated the README and Obsidian prototype note.

## 2026-11-29 — Godot prototype: build mode — placement & construction (asset work only)

- **Placement mode (`MainPlacement.cs`, new partial of `Main`):** **A** or the new **Build** dock tab enters build mode. A see-through ghost of the chosen building (the real model, lit, one colour) and a tile frame follow the tile under the mouse: green where the tile is free, red where a building, a prop or a unit stands (the dock says why, e.g. "D3: Barracks stands here."). Left click places a copy; the tile's grove / meadow / field scenery gives way. **[ / ]** pick the building (18 kinds; the Keep, Walls and Gate are left out), **Backspace** removes the last placed building and brings the scenery back, **Esc** / right-click / **A** leave build mode. Build mode stays on after a placement so you can place several.
- **Construction feedback (`ConstructionSite.cs`, new):** each placed building goes through a 3.4 s construction state: dirt pad, timber pile and dressed stones; scaffolding (poles, three rings of ledgers, walk boards, cross braces, ladder) rises around the footprint; the building grows up inside it with a small judder and dust at each corner; the scaffolding drops away with a gold pop. Lights stay off and smoke stays still until it is finished; then `Ambient` starts its machines, bells and lights.
- **Selected panel:** the newly placed building is selected at once and shows `Under construction NN%`, an 8-step bar and the current step (laying out the site / raising the walls / striking the scaffolding), then `Newly built #n · Ns ago` next to its usual wear, role, activity and units on tile. Repeated kinds number themselves (`Chapel 2/2`). The panel header reads `placing · A / Esc stop` in build mode.
- **Also:** `Ambient.Unregister` (used by undo); all Markets follow market hours; the Keys card has a **Build** group; `-- --build` batch flag (ghost on free / blocked tile, mid-construction, finished, undo check). All earlier keys and buttons unchanged.
- **Docs & verified:** `godot/buildings/README.md`, `docs/obsidian/08 Godot prototype.md`, the four docs. `dotnet build` 0 warnings / 0 errors; `-- --build` (4 PNGs inspected, undo 28 → 27 buildings) and `-- --ui` (8 PNGs, Keys card checked) run clean. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype polish: living board, selection, Z focus & Life tab (asset work only)

- **Living walkers (`LoopWalk.cs`, `Unit.cs`, `Main.cs`):** Added `Unit.PaceScale` (keeping walk animation speed matched to movement), smooth stop approach/departure easing, corner turn blending, weather-scaled stop pauses (`1.35×` snow, `1.15×` rain), townsfolk `SnowScale = 0.72` in snow, and deterministic `HaltReason` checks so walkers halt when their workplace is damaged (Gate guard takes `ready` stance on alert; Porter rests at the Cottage while the Market is closed).
- **Building activity (`Ambient.cs`, `BuildingFactoryHold.cs`):** Guarded `Boost`, `TickBoosts`, and `BellRinging` against damaged buildings; slowed `StopDamaged` machinery and `SawdustSpray` when worn (`0.78×`) or in rain/snow (`0.88×` / `0.68×`); added dedicated alpha-fading warm-gold `ChimeMat` on Chapel chime rings and shrinking night-dimmed particles on `SawdustSpray`; forced `Market` closed when damaged and synced `ApplyMarket()` on wear changes.
- **Selection & focus (`IsoCamera.cs`, `Main.cs`):** Added `EffectiveViewHeight`, `Focused` state, `follow` mode vs arrival snap in `IsoCamera.FocusOn`, and focus cancellation on selection change; added a dark bronze collar to `_focusMarker` + snow-adaptive deeper amber selection gold so rings and markers pop on daytime snow; synced `_focusButton` (`Focused` / `Following`) and `Selected` header/carries/pace notes cleanly.
- **Interface & Keys (`UiTheme.cs`, `GameHud.cs`, `Main.cs`):** Added compact `TabNormal..TabHoverPressed` styleboxes so all 5 dock tabs (`World`, `Board`, `Units`, `Life`, `Tools`) fit cleanly inside `292 px`; compacted `Life` to 5 rows (`Bustle` + `Busy all ▸` on one row, `_sawmillButton` showing `Sawmill down` when damaged); balanced `KeyHelp` into two even columns (`World / Units / Life` and `Board / Camera & tools`).
- **Docs & verified:** Updated `godot/buildings/README.md`, `docs/obsidian/08 Godot prototype.md`, and the four docs. `dotnet build` 0 warnings / 0 errors; `-- --ui` (all 8 PNGs inspected), `-- --skirmish`, and `-- --shots` exited 0 cleanly. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype: living board, selection & focus (asset work only)

- **Ambient walkers (`LoopWalk.cs`, `UnitFactoryLife.cs`, new; `Main.cs`):** four walkers on fixed lane loops with named stops and pauses: a **Villager** with a water bucket (Well → Farm → market stall), a **gate guard** (Spearman: Gate → north wall → west wall), a **Porter** with a sack (Cottage ↔ Market), a **Woodcutter** with a log on the shoulder (Lumber Camp → Sawmill; each delivery makes the Sawmill busy for 4 s). Townsfolk rigs use the normal humanoid clips and wear / snow caps but are not in `UnitFactory.Kinds` (never exported, not in the gallery or skirmish). **X** hides / shows them. They are selectable (V / click) and take unit wear (U), but R / C / unit omens leave them alone.
- **Building activity (`Ambient.cs`, `BuildingFactoryHold.cs`):** the Chapel bell now hangs still and **peals every 18 s** (first peal 6 s in) with two soft chime rings spreading from the belfry; the Sawmill frame saw has a longer stroke and a **sawdust spray** while running; the **Market** shows a green trading pennant by dawn and day and **cloth covers over its three counters** at dusk and night. New `Ambient.Boost(building, seconds)` makes any building "bustle" (machines ~2.4× faster, swings and strokes 1.5× wider, bell peals, sawdust faster), easing in and out. All of it stops when damaged or paused, and nothing is random.
- **Selection (`Main.cs`):** the selected tile's ring pulses and gains corner posts and a faint gold wash; a turning gold marker floats over the selected building or unit and drops in on each new selection; the tile ring dims while a unit is the selection. Selected panel: tile name (A1–F6), activity (running / bustling Ns / stopped / paused, lights lit or dim), Chapel bell (ringing / next peal in N s), Market hours, and up to three units standing on the tile; for units: tile, duty (e.g. "spars in the Barracks ring", the scout's march state) or walker route + what it is doing now.
- **Focus (`IsoCamera.cs`, `Main.cs`):** **Z** (or Focus buttons on the Board, Units and Life tabs) glides the camera to the selection and zooms in; on a unit it keeps following. Arrow keys / middle-drag pan or Home stop it; wheel zoom keeps it.
- **Life tab (command dock):** walkers on/off (X), Ring bell (B), Sawmill rush, Bustle: selected building (J), Busy hold: every building (Shift+J), Market hours auto / open / closed, Focus camera (Z). Key help (F1) has a new Life group. All earlier keys and buttons work as before.
- **Docs & verified:** `godot/buildings/README.md`, `docs/obsidian/08 Godot prototype.md`, the four docs. `dotnet build` 0 errors; windowed `-- --ui` runs clean and now also saves `ui_board_life_focus.png` (Chapel focused, ringing) and `ui_board_life_walker.png` (following the woodcutter). `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype polish: menu, gallery & board UI shell (asset work only)

- **Shared visual language (`UiTheme.cs`):** Lifted `Dim` contrast (`0.74, 0.71, 0.66`), added `ModalCard` and shared mutable button/tooltip/separator styleboxes so `SetDarkness(DayCycle.Darkness)` smoothly tints buttons, tooltips, and `HSeparator`/`VSeparator` dividers alongside `Card` and `Strip`; added `RichTextLabel` drop shadows, `Crest`, `GoldRule`, `FadeVeil`, and primary `MenuButton` styling.
- **Title screen & gallery (`MainMenu.cs`, `MenuStage.cs`):** Added shared heraldic crest, gold rule, primary **Play** highlight, and bottom shortcut legend on the title screen; replaced the bare loading label with a walnut fade-in/fade-out veil and centered `Raising the hold…` modal card (`_leaving` guard); reset `WeatherFx` and window/flame emissions on menu entry so returning from a snowy/rainy night board restores golden hour cleanly; added a gold-rimmed plinth (widened to `0.62` for mounted units and the Catapult), soft sidebar edge gradient, preserved camera orbit/zoom across wear toggles, auto-scroll on `Up/Down`/`W/S`, `1/2/3` wear shortcuts, and `R`/right-click view reset in the gallery.
- **Board interface (`GameHud.cs`, `Hud.cs`, `Main.cs`, `SkyController.cs`):** Unified `Selected` and `Encounter` (`HudPanel`) with the same serif-gold header + hairline divider as the `Command` dock; framed placeholder resources on the 36 px strip between vertical dividers and added a phase-colored dot beside the clock plus a toggleable `Keys` button; compacted the `Board` tab (`Wear` + `All wear ▸` on one row) and `Encounter` table (`table_v_separation = 1`) so the Watchtower stays clear; added `GameHud.PanelRoot` ahead of the `Keys` modal scrim so corner cards dim cleanly under `F1`; guarded arrow-key pan while `Keys` is open; fixed mounted melee reach readout in `Selected` and synced `DayCycle` on frame 0 in `SkyController._Ready`.
- **Docs & verified:** Updated `godot/buildings/README.md`, `docs/obsidian/08 Godot prototype.md`, and the four docs. `dotnet build` 0 warnings / 0 errors; `-- --ui` (all 6 PNGs inspected), `-- --skirmish`, and `-- --shots` all passed cleanly. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype: main menu, gallery & board interface (asset work only)

- **Main menu (`scenes/menu.tscn`, `MainMenu.cs`, `MenuStage.cs`, new):** The project now starts on a title screen: "Second Crown", a subtitle, and **Play** / **Gallery** / **Quit** over a slowly orbiting golden-hour diorama of a small hold (Keep, cottage, chapel, farm, market, watchtower, patrolling units) rendered in its own `SubViewport` world. Play shows "Raising the hold…" and loads `scenes/main.tscn`. Keys: Enter Play, G Gallery, Esc Quit. `project.godot` `run/main_scene` → `menu.tscn`.
- **Gallery:** list of all 21 buildings and 20 units (Buildings / Units tabs) on the left; the picked model turns on a plinth on the right, framed to fit. Wear stage buttons (clean / worn / damaged) and, for units, pose buttons (idle / walk / ready / attack — attack repeats with its real strike effect). Drag to turn, wheel to zoom, Up/Down step the list, Tab swaps category, Esc back. A name plate shows the matching export file (`Keep_worn.glb`) and whether it is already in `exports/`. Models come from the same factories that write the `.glb` files.
- **Board interface (`GameHud.cs`, new; `Main.cs`):** the old top-left control panel is replaced by (1) a full-width **top status strip** — crest, "Second Crown", placeholder resources (Gold, Food, Wood, Stone, Folk; display-only, tick up slowly), time · weather readout, **Keys** and **Menu** buttons; (2) a bottom-left **command dock** with four tabs (**World**: time, play/pause, day/night, weather cycle + Clear/Rain/Snow; **Board**: prev/next building, wear, wear all, fire, omen, pause animations; **Units**: skirmish, prev/next unit, stance, clash, unit wear, unit omen; **Tools**: march scout, turn/reset camera, projection, exports, PNG) and a scout/status footer; (3) a **key help** card (**F1** or Keys; Esc / click closes). Every shortcut is in the button tooltip. H hides the dock. All existing keys still work.
- **One visual language (`UiTheme.cs`, new; `Hud.cs`):** shared `Theme`, colours, spacing, serif headings (Georgia → serif fallback) and shared `Card` / `Strip` styleboxes. `UiTheme.SetDarkness(DayCycle.Darkness)` shifts every card from walnut to night slate with a brighter gold rim, so the strip, dock, Selected and Encounter cards stay readable and identical at noon and at night. `HudPanel.Place` takes the strip height, so the Encounter card sits under the strip.
- **Batch mode:** `-- --ui` saves `ui_menu.png`, `ui_gallery_building.png`, `ui_gallery_unit.png`, `ui_board_day.png`, `ui_board_night_skirmish.png`, `ui_board_keys.png`. Older flags (`--export`, `--shots`, `--skirmish`, `--gallery`) skip the menu and run on the board as before.
- **Docs:** `godot/buildings/README.md` (menu, gallery, interface, controls, files), `docs/obsidian/08 Godot prototype.md`.
- **Verified:** `dotnet build` 0 warnings / 0 errors; windowed `-- --ui` screenshots checked (board corners clear of the dock and cards at 1280×720, day and snowy night with a running skirmish); `-- --shots` still runs through the menu. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype polish: 6x6 bounds, camera, new buildings/units & 4v4 skirmish (asset work only)

- **Board & camera (`Effects.cs`, `IsoCamera.cs`, `Main.cs`, `Palette.cs`):** Replaced leftover 3×3 `BoardEdge = 2.9` projectile clamping in `Effects` with 6×6 bounds (`[-4.85, +6.85]`) so skirmish and east/south ranged shots never clip short; set `IsoCamera.HomeSize = 13.2` and `PanLimit = 5.5` so the full 6×6 board frames cleanly between HUD cards; compensated iso foreshortening on arrow-key pan; compacted `_controlPanel` separation/font sizes to fit 720p cleanly; scaled `_unitMarker` for mounted units (`1.45×`) and `Catapult` (`1.65×`); added `"horse_black"` to `Palette.LightTint` for uniform rain readability.
- **New buildings (`BuildingFactoryHold.cs`):** Renamed Stables dirt box to `PaddockFloor` (avoiding sibling collision) and tagged `RamSnowFrame` with `fx` meta for clean glTF export; boosted reciprocating saw (`Sawmill`), `Treadwheel` + swaying `HungSway` load (`MasonYard`), `WinchWheel` (`GoldMine`), `PressBar` (`Mint`), `Grindstone` (`SiegeWorkshop`), `Bell` (`Chapel`), rotating `Dome` (`Academy`, stopping when damaged), `Flag` flutter, and `Infirmary` sign/laundry sway; added dusk/night lanterns to `Stables`, `Barracks`, `Academy`, `Mint`, and `SiegeWorkshop` and strengthened `Watchtower`, `Chapel`, and `GoldMine` lights.
- **New units & 4v4 skirmish (`UnitFactoryHold.cs`, `Encounter.cs`):** Bumped `Warden` scale (`1.04×`), added belt/clasp (`Ranger`), gold cape hem (`Champion`), bolder halberd/war-hammer heads & gold tabard trim (`Halberdier`, `Ironclad`), dual-side saddle tassels (`DuneLancer`), stronger march arm swings, deeper `SwingPoses` / `HorseShootPoses`, and livelier `AddFlutter`. Updated `Encounter` with `MountedMeleeReach = 0.44`, `1.45×` mounted team rings, `0.28` mounted `Separate` clearance, and `MaxExchanges = 56`.
- **Docs & verified:** Synced `godot/buildings/README.md` and `docs/obsidian/08 Godot prototype.md`. `dotnet build` 0 warnings / 0 errors; headless `-- --export` wrote 63 building + 60 unit `.glb` + 2 team rings with zero `fx` leaks; windowed `-- --skirmish` ran both 4v4 encounters cleanly (day: Player wins in 26 exchanges / 13.7 s; snowy night: Hostile wins in 33 exchanges / 23.4 s). `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype: 6x6 board, every building and unit type (asset work only)

- **Board (`Main.cs`):** 3x3 → **6x6** (36 tiles). `TileCenter` now offsets from the Keep at row 2 / col 2 so all earlier hand-placed positions stay valid; board centre `(1, 0, 1)`. Farm, Lumber Camp and Quarry moved out to the edges; Walls ×6 (NW piece is a corner with a west arm) and the Gate hold the north and west rim (`TileYaw` turns west-rim pieces). Selection now walks a `Placed` list (27 buildings), click picking maps to 6x6 tiles, repeated walls show as `Walls n/6`. New scenery tile `Field`.
- **Buildings (`BuildingFactoryHold.cs`, new):** Gold Mine, Granary, Sawmill, Mason Yard, Market, Mint, Barracks, Stables, Archery Range, Academy, Siege Workshop, Watchtower, Chapel, Infirmary, Walls, Gate. Each has clean / worn / damaged props (moss, dirt, cracks; roof holes, scorch, rubble, smoke, fallen parts), snow caps, puddles and moving parts that stop when damaged (frame saw, wheels, treadwheel, winch, press, grindstone, bell). Shared helpers `Hall`, `HallWear`, `Win`, `Flag`, `Torch`, `Crate`, `Barrel`. The Market reuses three `MarketStall` props.
- **Units (`UnitFactoryHold.cs`, new):** Banner, Warden, Ranger, Champion, Halberdier, Cedar Stalker, Reef Raider, Ironclad, Cavalry, Outrider, Lancer, Dune Lancer, Horse Archer. New pose sets: `SwingPoses` (overhead cut for sword / axe / hammer / halberd, one- or two-handed), `CavalrySwingPoses` (mounted sabre), `HorseShootPoses` (mounted bow); `AddFlutter` adds flag tracks to all four clips of the Banner. `Horse(..., bardMat)` lets the Lancer use green barding. `UnitFactory.Mounted` / `Display` and `BuildingFactory.Display` give panel names.
- **Skirmish (`Encounter.cs`):** 4 v 4 on the open field row south of the Barracks and Market: Halberdier, Spearman, Ranger, Cavalry (player) vs Reef Raider, Militia, Cedar Stalker, Outrider (hostile); 11 HP a side. HP pips sit higher on mounted units.
- **Camera & UI (`IsoCamera.cs`, `Main.cs`):** framed on the board centre (`HomeSize 12.5`, zoom 3–26); arrow keys and middle-drag pan (clamped to the board), Home resets the view, H hides the control panel. Rain, snow, splash, firefly and leaf emitters cover the 6x6 board.
- **Batch mode:** `-- --gallery` saves `gallery_<Building>_<stage>.png` for every building kind and `gallery_units<n>_<idle|ready|attack>.png` line-ups.
- **Verified:** `dotnet build` 0 warnings / 0 errors; `-- --export` wrote 21 building + 20 unit `.glb` in all three stages + 2 team rings; `-- --gallery` 75 PNGs inspected; `-- --skirmish` day: Player wins after 29 exchanges in 14.0 s, snowy night: Player wins after 29 exchanges in 18.7 s. `packages/*`, `server/` untouched.

## 2026-11-29 — Godot prototype polish: skirmish clarity, hit sparks & day/night HUD panels (asset work only)

- **Skirmish encounter (`Encounter.cs`, `Effects.cs`, `Unit.cs`):** Tuned spacing and staging (`MeleeReach = 0.34`, ranged clearing cap `1.55`, hostile spawns shifted inward onto tile ground, `Separate` gap `0.20`, `±0.11` melee slots), added `Unit.AimTarget` / `Effects.FlightTime` so arrows and javelins aim at their target on hits (freeing cleanly) or stick wide on misses, added compact weather-aware `Effects.HitSpark` bursts on landed blows, pulsed team rings on swings and hits with stronger outlines on HP pips and popping `-1`/`miss` labels, avoided hit `Flinch` vs `Fall` tween conflicts on lethal blows, and dimmed `Unit._stepMat` splashes/snow puffs by `DayCycle.Darkness`.
- **UI panels (`Hud.cs`, `Main.cs`):** Replaced transparent `HudPanel.Dim` alpha (stripped by `ToHtml(false)`) with opaque muted warm-grey `(0.68, 0.66, 0.61)`, added `UpdateTheme(DayCycle.Darkness)` for readable dark cards & brighter gold borders at night, tightened panel widths (`244` / `258` px) with `WordSmart` wrapping so cards stay clear of the board, pulsed the selected unit gold ring, and added live standing counts + `▸` selection marker in the `Encounter` roster.
- **Docs (`godot/buildings/README.md`, `docs/obsidian/08 Godot prototype.md`):** Updated encounter, panel, `-- --skirmish`, and weather/night descriptions.
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build` 0 warnings / 0 errors; headless `-- --export` wrote 15 building `.glb`, 21 unit `.glb` (all 4 clips, equal channel counts), and 2 team rings; windowed `-- --skirmish` ran both encounters to completion (day: Hostile side wins after 18 exchanges in 12.2 s; snowy night: Player side wins after 21 exchanges in 14.9 s) and saved PNGs inspected cleanly.

## 2026-11-29 — Godot prototype: skirmish encounter & info panels (asset work only)

- **Encounter (`Encounter.cs`, `Main.cs`):** **K** starts a short skirmish: player squad (2 spearmen, archer; blue rings) forms up east of the Keep gate, hostiles (2 militia, skirmisher; red rings) enter at the east edge. Units walk to the nearest enemy until in reach (melee 0.30) or range, face it, take the `ready` stance and attack on a 1.5–2.4 s cooldown with their own `attack` clips (existing clash sparks, arrows, javelins). Hits show `-1` and a flinch, misses `miss`; HP pips above each unit; a unit at 0 topples. Status Mustering → Advancing → Fighting → *Side* wins; K again stops it or clears it. Seeded by encounter number; 40-exchange safety cap.
- **Weather & time of day:** encounter units walk at the weather speed, get snow caps when spawned in snow (`WeatherFx.ApplyTo`), kick splashes / snow; ranged hit chance 65% clear, 50% rain, 45% snow (melee 75%). Team rings brighten at night.
- **Info panels (`Hud.cs`, `Main.cs`):** **Selected** panel (bottom right): building name, wear, condition, role, fire / omen flags, or unit kind, side, wear, attack and reach / range, weather-adjusted speed, stance or HP and action. **Encounter** panel (top right): encounter number, status, each unit's side, HP and action, weather note. Dark semi-opaque cards, readable day and night, mouse passes through.
- **Unit selection:** **V** / **Shift+V** cycles board and encounter units (gold ring follows), left click picks the nearest unit or the clicked building tile, **Esc** returns to the Tab building. **U** wear now also applies to encounter units.
- **Export:** F8 also writes `TeamRing_Player.glb` / `TeamRing_Hostile.glb` (all stages in `-- --export`); new `-- --skirmish` batch saves day and snowy-night encounter PNGs. F10 hides the panels and the unit ring.
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build` 0 warnings / 0 errors; headless `-- --export` wrote 15 building + 21 unit `.glb` + team rings; `-- --skirmish` ran both encounters to a result (day: hostile win, 16 exchanges, 11.5 s; snowy night: player win, 25 exchanges, 17 s) and the screenshots were checked.

## 2026-11-29 — Godot prototype polish: props, particle consistency, day-cycle yaw wrap & docs (asset work only)

- **Props & campfire (`PropFactory.cs`, `CampfireFx.cs`, `Ambient.cs`, `Palette.cs`, `BuildingFactory.cs`):** Bumped tile prop scale ~15% for clean readability alongside units (`OrthoSize = 8.0`), brightened well `ripple` color and smoothed ring fade-out, added a well rope coil and stronger bucket/flap/sign/banner motion, added a `NightLight` lantern to `MarketStall`, strengthened Cottage lantern / Keep gate torch lights, and added an additive `EmberCore`, rain steam-color ramp lerp, and rain-damped mesh flames (`rain_damp`) on `Campfire` / `CampfireFx`.
- **Particles & motes (`FxStyle.cs`, `Effects.cs`, `AmbientMotes.cs`, `SkyController.cs`):** Made `FxStyle.Pop` snow-safe (`Mix` blend in snow), unified `Effects.Burst` onto `FxStyle` materials/curves/ramps, added `SoftRamp` + scale fade to rain and snow particles, and made `AmbientMotes` fireflies (`Radius = 0.018`, `58`) and leaves (`0.048 × 0.005 × 0.034`, `44`) clearer with `FxStyle.Swell()` and warm dusk leaf tinting.
- **Day progression (`SkyController.cs`, `OmenEvent.cs`):** Fixed the night → dawn `SunYaw` wrap snap in `Look.Lerp` via shortest-angle degree interpolation (`LerpAngleDeg`), tuned Dawn/Dusk/Night window glow contrast (`1.6` / `2.7` / `3.6`), and extended time-of-day scaling cleanly across `OmenEvent` aura and halos.
- **Docs (`godot/buildings/README.md`, `docs/obsidian/08 Godot prototype.md`):** Synced **F8** control text (`idle`, `walk`, `ready`, `attack` + unit wear stage), Fire/Omen weather percentages (`22%/65%`, `62%/28%`), `Space` night-light behavior, CLI `-- --export` / `-- --shots` notes, and script/verification inventory. `packages/*` and `server/` untouched.

## 2026-11-29 — Godot prototype: tile props, particle polish & day cycle (asset work only)

- **Props (`PropFactory.cs`, `CampfireFx.cs`, `Main.cs`):** Well (stone ring, roofed winch, swinging bucket, ripples that speed up in rain and freeze in snow), Market stall (goods, striped awning with swaying flaps, hanging sign), Campfire (teepee, tripod and pot, log seats; flame / ember / smoke particles and a light that smoulders in rain), two Boundary banners (fluttering flags on cairn stakes). Placed in the meadow and groves at building / unit scale. New `Ambient` animation kinds `ripple` and `sway`; new `Parts.SnowDisc`; palette keys `ripple`, `awning`, `ash`.
- **Day progression (`SkyController.cs`):** dawn → day → dusk → night with a per-phase look (sun colour, energy, pitch and yaw, fill, ambient, sky, fog, window glow, darkness), eased every frame so stepping, playing and weather changes blend the same way. **T** / **Shift+T** step, **Y** play/pause (10 s per phase), **N** stays as the quick day ↔ night flip. Static `DayCycle` exposes `Time`, `Phase`, `Darkness`.
- **Things that follow the time of day:** windows and the cottage lantern glow (dusk → dawn); new `Parts.NightLight` lights on the Keep gate torches and the lantern (faint by day, full at night, flicker; keep following while animations are paused); flame emission brighter at night; omen light/crystal/beam/ring vivid at night and washed out by day; fire light and embers, clash flash and pop rings stronger at night; rain and snow particles dim at night.
- **Particle polish (`FxStyle.cs`, `FireEvent.cs`, `OmenEvent.cs`, `Effects.cs`, `SkyController.cs`):** one shared hot ramp for fire, campfire and clash sparks; embers cool and shrink and drift with wind; fire and omen arrive with the same pop ring as a clash; omen motes swell and fade; rain has mixed drop lengths and shrinking splashes; snow has mixed flake sizes and a slow swirl.
- **Soft effect (`AmbientMotes.cs`):** fireflies at dusk/night and drifting leaves by day, toggled with **L**; thinned by rain, hidden in snow.
- **UI:** time-of-day row (phase / next, play, day-night) and weather + fireflies row, to keep the panel inside 720p.
- **Prototype now contains:**
  - **Board:** 3x3 tiles, fixed isometric camera (Q/E rotate 90°, wheel zoom, P ortho ↔ low perspective).
  - **Buildings (5):** Farm, Cottage, Lumber camp, Quarry, Keep, each with three wear stages (clean, worn, damaged) and looping animations (water wheel, saw, log slide, crane winch, weathervane, chimney smoke, Keep banner, gate torches). Scenery: two groves, a meadow.
  - **Props (4, new):** Well (rippling water, swinging bucket, freezes in snow), Market stall (striped awning with swaying flaps, goods, hanging sign), Campfire (flames, embers, smoke, light; smoulders in rain), Boundary banners ×2 (fluttering red-and-gold flags on cairn stakes).
  - **Units (7):** Militia, Spearman, Archer, Scout (horse), Skirmisher, Knight (barded horse), Catapult. Each has `idle`, `walk`, `ready`, `attack` clips and the same three wear stages. Two patrollers, a patrolling skirmisher and knight, and a scout riding a four-stop march loop (Marching → Arriving → Posted).
  - **Combat:** R stance, C clash (melee sparks/flash/dust; arrows, javelins and catapult stones in flight).
  - **World events:** fire on a building (F, Shift+F), omen over a tile (O) or a unit (Shift+O).
  - **Weather:** clear / rain / snow (W, 1/2/3): fog, material tint, rain or snow particles, snow caps, puddles, slower units, more wind.
  - **Time of day (new):** dawn → day → dusk → night. T / Shift+T step, Y play/pause (10 s per phase), N quick day ↔ night. Windows, lantern, torch lights, campfire, fire, omen, clash flashes and rain/snow brightness follow it.
  - **Soft effect (new):** fireflies at night and drifting leaves by day, L toggles.
  - **Export:** F8 units `.glb` (4 clips), F9 buildings `.glb` (current wear), F10 PNG, `-- --export` batch (all stages), `-- --shots` (one PNG per time of day). Props are not exported yet.
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build` 0 warnings / 0 errors; headless Godot 4.7.2 run clean; `-- --shots` rendered all four phases, plus a manual check of fire + omen + clash in rain at day and night.

## 2026-11-28 — Godot prototype polish: Skirmisher/Knight/Catapult, combat poses/clash & fire/omen events (asset work only)

- **New units & consistency (`Palette.cs`, `UnitFactory.cs`, `Unit.cs`):** Gave Skirmisher a distinct scout-teal tunic (`cloth_skirm`), cap feather, steel-rimmed buckler, and damaged gash; scaled Knight to `1.08×` with steel pauldrons, helm crown band, taller crest, bolder kite shield, and barding-visible mud/scorch placement (`HorseWear(h, barded: true)`); scaled Catapult to `1.15×` with iron brackets/wheel tires, deck snow slabs, animated `WinchPivot`, and wheel-matched roll circumference. Added per-unit `StepExtents` so cavalry and catapults emit weather splashes/snow kicks across their full footprints.
- **Idle, walk & combat poses (`UnitFactory.cs`):** Added weapon motion to `HumanClips`, horse barrel (`h.Root`) + shield-arm (`b.ArmL`) motion across `HorseClips`/`CavalryTracks`/`LancePoses`, deeper `HumanSway`/`CavalrySway`, stronger `ThrustPoses`/`ShootPoses`/`ThrowPoses`, and Catapult tension creaks, move rumble, and recoil kick while keeping all 4 clips per unit on identical track sets.
- **Clash & world events (`Effects.cs`, `FireEvent.cs`, `OmenEvent.cs`, `Main.cs`):** Fixed Y-aligned spark streaks, added expanding `ShockRing` + stronger `Flash`, rain steam-hiss puffs, high-contrast amber snow sparks, arrow fletchings, and stone impact rings. Added a pulsing `EmberCore` + stronger flames/steam on `FireEvent` (damped to `0.22` smolder in rain) and dual halos, outer aura, vertical `Beam`, and `RadiusScale` on `OmenEvent` (softened to `0.28` frosty glow in snow).
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build` clean (0 warnings, 0 errors); headless Godot 4.7.2 `-- --export` wrote 15 building + 21 unit `.glb` cleanly with equal clip channel counts and zero `fx` leaks.

## 2026-11-28 — Godot prototype: new units, combat poses, clash effects, fire & omen events (asset work only)

- **New units (`UnitFactory.cs`):** Skirmisher (javelin + buckler + spare javelins), Knight (heavy cavalry: mail, surcoat, great helm, kite shield, lance, barded grey horse) and Catapult (four-wheeled torsion engine with throwing arm and stone). Each has `idle` + `walk` (catapult wheels roll one turn per cycle). Horse and rider code is now shared (`Horse`, `Rider`, `HorseClips`). Placed on the board: two skirmishers (one patrolling), a patrolling knight on the south edge, the catapult in the south-west grove.
- **Combat poses (`UnitFactory.cs`, `Unit.cs`):** every unit gains a looping `ready` stance and a one-shot `attack` (thrust, bow draw/loose, javelin throw, lance charge, catapult swing). **R** toggles the stance, **C** makes every unit attack. At the strike frame `Effects.Strike` fires: melee hits throw sparks, a flash, a light pop and dust; archers, skirmishers and the catapult launch an arrow / javelin / stone that arcs to the ground and puffs on impact. Ground kick-up is dust / splashes / snow by weather.
- **World events (`WorldEvent.cs`, `FireEvent.cs`, `OmenEvent.cs`):** **F** sets / puts out a fire on the selected building (Shift+F all), **O** toggles an omen over its tile, **Shift+O** moves an omen across units. Rain damps fire to a smoulder with steam, snow shrinks it; snow fades the omen glow, rain dims it and pulls its motes down.
- **Unit wear (`UnitFactory.cs`, `Main.cs`, `Wear.cs`):** **U** cycles clean / worn / damaged on all units (mud, patches, bandages, scorch, gashed shields, splinted catapult arm, missing plank). New units carry snow caps.
- **Export:** F8 now writes seven units with `idle`, `walk`, `ready`, `attack`, in the current unit wear stage (`Knight_worn.glb`); `-- --export` writes all three stages of every unit. Effects and events are `fx`-tagged and never exported.
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build` 0 warnings / 0 errors; headless Godot 4.7.2 `-- --export` wrote 15 building + 21 unit `.glb` with no errors; every unit `.glb` has the four clips with matching channel counts. Windowed screenshots checked: stances, clash, projectiles, catapult throw, fire/omen in clear, night, rain and snow, damaged units.

## 2026-11-28 — Godot prototype polish: weathering patina, unit/building motion, weather response & framing (asset work only)

- **Materials & weathering (`Palette.cs`, `Wear.cs`, `BuildingFactory.cs`):** Added procedural 64×64 triplanar mottled overlays in `Wear.cs` (warm dusty patina for `Worn`, dark soot/char for `Damaged`), added `dirt_stain`, `fade_warm`, and `fade_cool` surface-variation keys plus richer `moss`, crisper `crack`, and sky-reflective `puddle` materials, and added camera-facing (`+X`/`+Z`) moss, cracks, faded paint, dirt splashes, scorch marks, and damaged Farm barn smoke across all five buildings without high-poly geometry.
- **Animations (`Parts.cs`, `Ambient.cs`, `BuildingFactory.cs`, `UnitFactory.cs`, `Main.cs`):** Boosted unit `idle` (weight shift, torso breathing, head glances, horse neck/tail motion) and `walk` (deeper stride, arm swing, hip bob/sway) amplitudes with staggered starting phases; strengthened building motions (wind-gust banner roll/flutter, wind-leaning torches, spinning quarry `WinchDrumPivot` and deeper hoist travel, brisker sawmill blade/log/waterwheel, stronger weathervane hunt, fuller smoke plumes).
- **Weather response & composition (`Palette.cs`, `WeatherFx.cs`, `SkyController.cs`, `Unit.cs`, `IsoCamera.cs`):** Added stronger wet darkening/sheen in Rain and thicker snow caps in Snow while protecting `LightTint` keys (skin, steel, gold, tunics, banner) so silhouettes stay crisp; added wind-slanted rain, ground `RainSplash` particles, rain-beaten smoke gravity, and `fx`-tagged unit `StepFx` footstep splashes/snow kicks; widened `IsoCamera.OrthoSize` to `8.0` (perspective distance `25`) and faced the meadow Archer toward the camera.
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build godot/buildings/SecondCrownBuildings.csproj` succeeded (0 warnings, 0 errors); headless Godot 4.7.2 `-- --export` wrote all 15 building + 4 unit `.glb` files cleanly.

## 2026-11-28 — Godot prototype: building detail, wear stages, units, march path, weather response (asset work only)

- **Buildings (`BuildingFactory.cs`, `Parts.cs`):** More low-poly detail on Farm, Cottage, Lumber camp, Quarry and Keep (trim, braces, shutters, fences, props, gatehouse, crenellations, water wheel, crane winch, etc.).
- **Wear (`Wear.cs`):** Clean / worn / damaged stages per building (Tab select, G cycle, Shift+G all) — moss, cracks, grime overlay, roof holes, rubble, scorch, collapsed/broken parts.
- **Animation (`Ambient.cs`):** Keep banner flutter, torch flicker, chimney and breach smoke, water wheel, saw blade, sliding log, crane winch, weathervane. Machines stop when damaged. Space pauses.
- **Units (`UnitFactory.cs`, `Unit.cs`, `Patrol.cs`):** Militia, Spearman, Archer, Scout (mounted) with keyframed `idle` / `walk` clips; six placed on the board, one patrolling.
- **March path (`MarchPath.cs`):** Scout rides a 4-stop loop along a dotted glowing path with Marching → Arriving → Posted states (M = next stop now).
- **Weather (`WeatherFx.cs`):** Snow caps grow on roofs, walls, trees and unit shoulders/helmets; puddles in rain; units walk 60% (snow) / 85% (rain); more wind in rain.
- **Export:** F9 exports buildings in their current wear stage (`_worn` / `_damaged` suffix), weather props stripped; new F8 exports units with `idle` + `walk`; `-- --export` batch-exports everything.
- **Untouched & verified:** `packages/*`, `server/` untouched. `dotnet build` 0 warnings / 0 errors; headless Godot 4.7.2 run wrote 15 building + 4 unit `.glb` with no runtime errors; screenshots checked in clear, rain, snow, worn, damaged, night.

## 2026-11-28 — Godot building prototype polish (asset work only)

- **Materials (`Palette.cs`, `BuildingFactory.cs`):** Replaced shared overlapping building keys with distinct flat-shaded per-building palettes: earth tones on Farm (`farm_wall`, `farm_roof`, `farm_silo`, `farm_door`, `soil`, `crop`, `wheat`), warm wood on Cottage (`cottage_wall`, `cottage_timber`, `cottage_roof`, `cottage_chimney`, `cottage_door`), green-brown on LumberCamp (`lumber_roof`, `lumber_post`, `lumber_wood`, `log`), cool grays on Quarry (`quarry_rock`, `quarry_dark`, `quarry_block`, `quarry_crane`, `quarry_rope`), and warm ashlar stone + crown gold on Keep (`keep_stone`, `keep_tower`, `keep_roof`, `keep_gold`, `keep_gate`, plus `CrownTrim` band and corner `TowerFinial*` accents). Kept `Metallic = 0f` and matte roughness (`0.92f` default) with no custom shaders.
- **Lighting & weather (`SkyController.cs`, `Palette.cs`):** Added an unshadowed opposing fill `DirectionalLight3D` (`Fill`), sharpened warm golden daylight vs cool blue moonlight + stronger night window emission (`3.4f`), strengthened rain (cool slate wet darken + sheen) and snow (crisp frost/snow tint) material and sky/fog shifts while keeping `FogDensity` (`0.013–0.018`) readable, and slightly boosted rain/snow particle visibility.
- **Camera (`IsoCamera.cs`):** Adjusted `Target` (`(0, 0.15, 0)`), `OrthoSize` (`7.6`), and perspective distance (`24`) so the 3x3 grid stays centered and cleanly framed at the `-35.264°` / `45°` isometric angle.
- **Untouched & verified:** `packages/sim`, `packages/app`, `packages/render`, `packages/shared`, `server/` untouched. `dotnet build godot/buildings/SecondCrownBuildings.csproj` succeeded (0 warnings, 0 errors).

## 2026-11-28 — Godot low-poly building prototype (asset work only)

- **New `godot/buildings/`:** Godot 4.7.2 .NET (C#) project — `project.godot`, `SecondCrownBuildings.csproj`, `scenes/main.tscn`, `scripts/{Main,BuildingFactory,Palette,SkyController,IsoCamera}.cs`, `README.md`, `.gitignore`.
- **Content:** 3x3 tile board under a fixed isometric camera (Q/E 90° snaps, wheel zoom, P ortho/low-perspective). Farm, Cottage, Lumber camp, Quarry, Keep as `MeshInstance3D` primitive assemblies with shared flat materials; groves/meadow on the spare tiles.
- **Lighting:** N toggles day/night (sun colour + energy, ambient, background, window glow). W cycles clear/rain/snow (1/2/3 direct): fog colour/density, shared-material tint, rain/snow `CpuParticles3D`.
- **Export:** F9 writes one `.glb` per building (clear-weather colours, building at origin); F10 saves a PNG with the panel hidden. `exports/` git-ignored.
- **Untouched:** `packages/sim`, `packages/app`, `packages/render`, `packages/shared`, `server/`. No test count change. Not compiled on the agent machine.

## 2026-11-28 — Main-screen overlay anti-overlap & collapsible tab-panel polish (presentation only)

- **Board overlay separation & inspect/fold polish (`hud/hybrid-board.css`, `hud/board-info.css`, `board-status.css`):** Moved `.sc-hybrid-badge` (`3D Isometric`) to the top-right (`top: 12px; right: 14px`) so it never collides with `.sc-board-march-tag` (top-left), added Dusk/Night/Parchment tokens + `pointer-events: none !important;` + `@media (prefers-reduced-motion: reduce)` to `board-info.css`, clamped `.sc-sel-fb-note-bar` clear of `.sc-map-controls`, and tightened padding/gap rhythm on `.sc-board-info-list` and inline `.sc-board-status.is-inline` chips inside `ProvinceInspect`.
- **Consistent tab-panel spacing & new collapsible folds (`hud/tab-panel-polish.css`, `Fold.tsx`, `WorldTab.tsx`, `ArmyTab.tsx`, `CrownTab.tsx`):** Added isolated `hud/tab-panel-polish.css` (imported by `Fold.tsx`) for consistent fold padding/margin rhythm across tabs without touching `theme.css` or `layout-priority.css`, added `.sc-army-toolbar` wrapping Army's qty buttons and discount text, and wrapped remaining long sections in `Fold noisy`: `world-chronicle` on `WorldTab`, `army-yard` and `army-host` on `ArmyTab`, and `crown-marshal`, `crown-spoils`, and `crown-kit` on `CrownTab`.
- **Untouched:** Resource strip, primer banner, theme dock, Hold/Board controls, `2.5D / 3D` toggle, audio, all flags, `packages/sim`, `packages/render`, `packages/shared`, `server/`.
- **Tests:** Added `packages/app/src/hud/MainScreenPolish.test.tsx` (4 tests). Now: sim **1103**, app **1806**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Main-screen cleanup: fewer board labels, under-board panels moved into tabs (presentation only)

- **Board labels:** the board now floats only the selected-province note (`BoardSelectionFeedbackNote`, which also carries the "Under fog. Scout to see more." warning on veiled tiles) and a new active-march tag (`hud/BoardInfo.tsx` `BoardMarchTag`: hostile column to your gates/flags, else your columns out and the next arrival). `BoardLiving` gains `floatingNotes` (AppShell passes `false`); the wide-board notes (last-battle note, scale note, expansion badge, environment/terrain note, mood, season, weather, light and wind pills) render in a folded **Board info** section under the board (`BoardInfoFold`, `hud/board-info.css`). The floating `BoardStatus` chip stack and its tether are gone; garrison/doing/next chips show as an inline row in the province inspect card.
- **Under-board panels:** the Study tree left AppShell (it showed on every tab) for the Kingdom tab. Kingdom tab order: hold/wall/vision strip, Raise & improve, Standing works, Flags, People, Market, then folded *Stores & economy*, *Study tree*, *Studies & court*, *Keep charter & season*, *Realm notes*. Duplicate incoming-column lines left Kingdom (War already lists hostile columns). Decrees panel moved from Crown to a folded *Decrees* section on the War tab.
- **Untouched:** `packages/sim`, `packages/render`, `server/`, Hold/Board zoom behaviour, pips, flags, cards.
- **Tests:** new `hud/MainScreenCleanup.test.tsx` (5); `Fold.test.tsx` and `LivingSlice22Presentation.test.tsx` layout assertions updated to the new placement. Now: sim **1103**, app **1802**, app build clean.

## 2026-11-28 — Floating board overlay cleanup & strictly button-only view switching (presentation only)

- **Floating translucent board overlay cleanup (`packages/app/src/hud/board-floating-cleanup.css`, `BoardLiving.tsx`):** Added isolated CSS hiding remaining floating 560×360 translucent washes (`.sc-board-season-wash-ambient`, `.sc-board-day-night-wash`, `.sc-board-music-ambient`, `.sc-board-music-halo`), flat diamond ghost tile grids drawn over raised terrain (`.sc-board-season-wash-tile`, `.sc-board-day-night-tile`, `.sc-board-living-terrain-shading`), and static sky/perimeter-mist blobs (`.sc-board-living-sky-light`, `.sc-bwenv-mist`), with `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)`. Real terrain, buildings, keeps, lanterns, marches, fog, selection rims, and Route B slices 0–3 remain visible.
- **Strictly button-only Hold/Board view switching (`packages/render/src/index.ts`, `packages/render/src/camera.ts`, `packages/app/src/game/useGameEngine.ts`):** Removed the implicit home-province click `setBand("hold")` fallback in both render and app click handlers, complementing `e4c25e4`'s `clampZoomForBand` fix so neither zoom, pan, nor tile clicks force a switch between Board and Hold—only Hold/Board buttons call `setBand`.
- **Untouched:** Audio (`BoardAmbientAudio.tsx`, `music.ts`), `2.5D / 3D` toggle, lighting tint, terrain depth, weather particles, 3D building shapes, `packages/sim`, `packages/shared`, `server/`.
- **Tests:** Added `packages/app/src/hud/BoardFloatingCleanup.test.tsx` (3 tests). Now: sim **1103**, app **1797**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Board hum, floating overlay & zoom band fixes (presentation only)

- **Hum (`packages/app/src/hud/BoardAmbientAudio.tsx`, `music.ts`):** `AMBIENT_MASTER_CEILING` 0.025 → 0.01, `AMBIENT_BED_GAIN` 0.18 → 0.12. `sync()` with volume 0 now stops the graph like a null snapshot (no oscillators running). Weather noise still starts only on non-`clear` weather; 2 s fade-in unchanged and covered by a test. `BoardAudioBridge` calls new `setMusicBoardFocus(active)`; while the board is focused the synth bed skips its low battle drone (70 Hz sawtooth pulse).
- **Floating second board (`hud/BoardCameraFollow.tsx`, `BoardLiving.tsx`, `packages/render/src/index.ts`):** the `BoardLiving` SVG world-fit layers (tile rims, glyphs, accents) were drawn at the default camera only, so after zoom/pan they floated over the real board as a translucent copy. Render now dispatches `sc-board-camera` `{ zoomRatio, panX, panY }` on each board transform and `<BoardCameraFollow>` applies the matching SVG transform.
- **Zoom swaps view (`packages/render/src/camera.ts`, `index.ts`):** band was derived from zoom (`bandForZoom`), so zooming in on the Board past 0.70 flipped to Hold. Band is now explicit; zoom is clamped per band by `clampZoomForBand` (Board 0.40–2.2, Hold `HOLD_MIN_ZOOM` 0.72–2.2). Only `setBand` (Hold/Board buttons, home-province click) changes view. Hold zoom-in unchanged.
- **Tests:** new `hud/BoardViewFixes.test.tsx` (3), one new case in `RouteBSlice0Presentation.test.tsx`. Now: sim **1103**, app **1794**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Hybrid 3D board visual polish: refined low-poly buildings, culture cues, contact shadows & smooth volumetric atmosphere (presentation only)

- **Low-poly buildings & culture cues (`packages/app/src/hud/hybridBoardPolish.ts`, `HybridBoardView.tsx`, `AppShell.tsx`):** Added soft radial ground contact shadows (`softShadowTexture`), stone/timber foundation plinths, overhanging gables/lean-to roofs with ridge beams & eave collars, cottage stone chimneys & twilight hearth windows (`computeBuildingWindowEmissive`), lumber-camp open corner posts & chopping stumps, quarry pit floors & timber hoist cranes, 8-merlon keeps with flared base & gate portal, subtle per-tile shading (`computeHybridTileTint`), and calm culture-kit color cues (`resolveHybridCulturePalette` / `applyCultureToBuildingColors` reading `playerCultureId(state)` for timber, stone, and keep/pyramid tabard banners).
- **Smooth atmosphere & volumetric fog (`HybridBoardView.tsx`, `hybrid-board.css`):** Day-phase lighting rigs, linear fog, and window glow now smoothly interpolate (`interpolateHybridLightRig`) instead of snapping, complemented by calm 2–3-layer drifting volumetric fog strata (`computeHybridVolumetricFog`, procedural `softCloudVeilTexture`), gently wind-slanted rain streaks, and smooth CSS stage backdrop gradients across Dusk/Night/Parchment (static under `prefers-reduced-motion: reduce`).
- **Untouched:** 2.5D Pixi board, audio (`BoardAmbientAudio.tsx` — zero audio added), `2.5D / 3D` toggle, all flags, `packages/sim`, `packages/render`, `packages/shared`, `server/`.
- **Tests:** Added `packages/app/src/hud/HybridBoardPolish.test.tsx` (5 tests). Now: sim **1103**, app **1790**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Deeper visual direction step 1: hybrid 3D board buildings, day/night & weather (presentation only)

- **First step of the deeper 3D visual direction.** On the flagged Three.js hybrid board only.
- **Low-poly buildings (`packages/app/src/hud/hybridBoardLook.ts`, `HybridBoardView.tsx`):** the player's buildings now stand on their tiles as distinct shapes: farm (long red barn, shallow straw gable, furrow strips), cottage (small cream house, steep dark gable), lumber camp (timber shed, lean-to roof, log pile), quarry (grey stepped stone blocks), keep (tall slate tower, four merlons, red banner), anything else (tan block, pyramid roof). Up to four share a tile at smaller scale. Unfinished buildings show a half-height shell with scaffold posts. Clicking a building selects its province.
- **Day/night and weather in 3D:** ambient, hemisphere and sun lights follow `lightingSnapshot` (warm low sun at dawn/dusk, dim blue moonlight at night, colours greyed by rain/storm/snow, dimmer as intensity rises). `weatherParticleSnapshot` adds light rain streaks or slow mist puffs plus a soft distance fog. Flags off: the slice 3 lights, no particles, no fog. Reduced motion: particles drawn still. No new audio.
- **Performance:** the 3D scene now rebuilds only when tiles or player buildings change, not on every game tick; lighting and weather retint the live scene.
- **Untouched:** 2.5D Pixi board (including the candle cleanup), the `2.5D / 3D` toggle, all `living_*` flags, `packages/sim`, `packages/render`, `packages/shared`, `server/`.
- **Tests:** new `packages/app/src/hud/HybridBoardLook.test.tsx` (6). Now: sim **1103**, app **1785**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Visual cleanup of remaining Hold rim stakes & Board unused-tile markers (presentation only)

- **Hold empty rim tiles (`packages/render/src/tiles.ts` `paintMissingRimSegments`):** Cleared the Hold perimeter rim gap layer without painting the 48 upright wooden peg/candle stakes across unused perimeter rim tiles (`drawRimGapMark` remains exported for compatibility; built walls/gates still render via `paintBuildings`).
- **Board unused-tile markers (`packages/app/src/hud/empty-plot-cleanup.css`, `packages/app/src/BoardLiving.tsx`):** Added an isolated stylesheet hiding glowing floating circles/motes/glints on unused natural tiles (`.sc-board-accent-terrain`, `.sc-board-accent-terrain-mote`, `.sc-board-wood-mote`, `.sc-board-peak-glint`, `.sc-board-shore-glint`) and reducing unused-tile terrain glyphs (`.sc-board-living-terrain-glyphs`) and empty flat-tile outlines (`.sc-bsurf-contour.is-level`) to near-invisible, with `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)`.
- **Preserved / untouched:** Real buildings, keeps, marches, fog veils, selection rims, terrain height faces, Route B slices 0–3 (`2.5D / 3D` toggle, lighting tint, terrain depth, weather particles), `BoardAmbientAudio.tsx`, `packages/sim`, `packages/shared`, `server/`, and `theme.css`.
- **Tests:** Updated `paintMissingRimSegments` in `packages/render/src/index.test.ts` and added `packages/app/src/hud/EmptyPlotCleanup.test.tsx` (3 tests). Now: sim **1103**, app **1779**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Board audio volume fix & empty-plot marker cleanup (presentation only)

- **Board ambient audio (`packages/app/src/hud/BoardAmbientAudio.tsx`):** `AMBIENT_MASTER_CEILING` 0.08 → 0.025 and hum bed gain 0.45 → 0.18 (`AMBIENT_BED_GAIN`). Weather noise source now starts only when `audioSnapshot(state).weatherLayer` is not `clear`. 2 s fade-in when the graph starts (`AMBIENT_FADE_IN_SEC`) and 0.6 s fade-out before teardown (`AMBIENT_FADE_OUT_SEC`). `living_audio` off or a null snapshot still means silence.
- **Empty-plot markers (`packages/render/src/tiles.ts` `paintEmptyPlotStakes`):** Unused hold plots no longer get a stake and gold glow ring (the "candles"). Only the plot the build hint points at gets a stake with its gold ring. Buildings, keeps, marches, selection and rim gap marks unchanged.
- **Tests:** updated `RouteBSlice0Presentation.test.tsx` (fade-out timing, clear weather never starts noise) and `render/src/index.test.ts` stake tests. Now: sim **1103**, app **1776**, server **158** (1 skipped on Windows), app build clean. `render/src/index.test.ts` still has 10 older failures from terrain depth mocks (same before and after this change).

## 2026-11-28 — Route B slice 3 presentation (flagged Three.js hybrid isometric board)

- **Three.js hybrid board & toggle (`hud/hybridBoardModel.ts`, `hud/HybridBoardToggle.tsx`, `hud/HybridBoardView.tsx`, `hud/hybrid-board.css`, `AppShell.tsx`):** Added `three` + `@types/three` as client-only dependencies in `packages/app` (lazy `three` Vite chunk in `vite.config.ts`) and wired `<HybridBoardToggle>` (`2.5D / 3D` button in `.sc-map-controls`) + lazy `<HybridBoardView>` reading `hybridBoardSnapshot(state)` (`bff995f`, exact match — zero mismatch) to render a locked-isometric Three.js tile scene of all board provinces with terrain height and raycasted click-to-province selection, showing only the Pixi board when `null` or `living_hybrid_board` is `false`.
- **Presentation-only & invariants:** Dedicated `hud/hybrid-board.css` with Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on the badge/fallback overlay, and `@media (prefers-reduced-motion: reduce)` guards. Zero edits to `packages/sim`, `packages/shared`, `packages/render`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, or Slice 0/1/2 layers.
- **Tests:** Added `packages/app/src/hud/RouteBSlice3Presentation.test.tsx` (4 tests). Now: sim **1103**, app **1776**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Route B slice 3 (hybrid board snapshot)

- **`hybridBoardSnapshot(state)`** in `packages/sim/src/systems/presentation.ts` → `{ provinces, cameraLocked }` or null. `provinces` is every board province in board order as `{ id, x, y, terrain, height }`; `height` 0–1 is the existing Slice 2 terrain elevation (`TERRAIN_RELIEF_HEIGHT`: plain 0, shore 0.1, wood 0.3, waste 0.3, hill 0.65, peak 1). `cameraLocked` is always `true` (the board stays isometric this slice). Read-only, fresh objects (no aliasing of board provinces). The sim draws nothing.
- **Switch:** `living_hybrid_board` (false: null). On by default.
- **Left alone:** pathfinding, fog rules, economy, combat, save format, server, render / app UI, and the Slice 0/1/2 `audioSnapshot` / `weatherParticleSnapshot` / `lightingSnapshot` / `terrainDepthSnapshot`. No Three.js dependency added yet.
- **Tests:** new `systems/routeBSlice3.test.ts` (8): shape, height from terrain, flag, slice 0/1/2 independence both ways, no mutation and no aliasing, determinism, empty board, export. Now: sim **1103**, app **1772**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Route B slice 2 presentation (Pixi terrain depth & board overlay)

- **Pixi static board depth (`packages/render/src/tiles.ts`, `packages/render/src/tokens.ts`):** Added `resolveTerrainDepthStyle(state)` reading `terrainDepthSnapshot(state)` (`ab83ba1`, exact match — zero mismatch) and extended `computeBoardStaticCacheKey`, `paintProvinceStaticTile`, `paintTileHeightFace`, and `paintFogHeightVeil` to deepen height-face shading & prow/foot seams by `relief`, add soft ambient ground shadows + contact penumbra scaled by `shadowStrength`, and thicken uncharted fog veils by `fogDensity` without changing `terrainElevation`, zoom, pan, or hit-testing.
- **Board depth overlay (`packages/app/src/hud/BoardTerrainDepth.tsx`, `hud/board-terrain-depth.css`, `BoardLiving.tsx`):** Added `resolveBoardTerrainDepth` and `<BoardTerrainDepth>`, applying a subtle Dusk/Night/Parchment ground shadow and perimeter fog vignette that hides cleanly when `null`, `fogDensity === 0` (fog layer), or `living_terrain_depth` is `false`.
- **Presentation-only & invariants:** Dedicated `hud/board-terrain-depth.css` only (zero edits to `packages/sim`, `packages/shared`, `server/`, `packages/render/src/camera.ts`, `theme.css`, `board-living.css`, earlier CSS files, Slice 0/1 layers, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;`, `@media (prefers-reduced-motion: reduce)` guards, and zero heavy filters (`backdrop-filter`).
- **Tests:** Added `packages/app/src/hud/RouteBSlice2Presentation.test.tsx` (4 tests). Now: sim **1095**, app **1772**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Route B slice 2 (terrain depth snapshot)

- **`terrainDepthSnapshot(state)`** in `packages/sim/src/systems/presentation.ts` → `{ relief, shadowStrength, fogDensity }` or null. `relief` `low|mid|high` from the board's mean terrain height (plain 0, shore 0.1, wood 0.3, waste 0.3, hill 0.65, peak 1; `mid` at 0.3, `high` at 0.5); `shadowStrength` 0–1 = (0.25 + 0.75 × mean height) × weather softening (clear 1, rain 0.7, storm 0.5, snow 0.8); `fogDensity` 0–1 = share of provinces not seen × fog thickness (clear/rain 1, snow 1.2, storm 1.4), clamped. Read-only; the sim draws nothing.
- **Switch:** `living_terrain_depth` (false: null). On by default.
- **Left alone:** pathfinding, fog rules, economy, combat, weather / day rules, save format, server, render / app UI, and the Slice 0/1 `audioSnapshot` / `weatherParticleSnapshot` / `lightingSnapshot`.
- **Tests:** new `systems/routeBSlice2.test.ts` (9): shape, relief bands, shadow, fog density and reveal, flag, slice 0/1 independence, no mutation (including no `fog_seen` write), determinism, empty board, export. Now: sim **1095**, app **1768**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Route B slice 1 presentation (board lighting tint)

- **Board lighting tint (`hud/BoardLightingTint.tsx`, `hud/board-lighting-tint.css`, `BoardLiving.tsx`):** Added `resolveBoardLighting` and `<BoardLightingTint>`, reading `lightingSnapshot(state)` (`7d70b54`, exact match — zero mismatch) to apply a calm, non-blocking phase wash (`dawn` / `day` / `dusk` / `night`) and light weather color shift (`rain` / `storm` / `snow`, omitted on `clear`) scaled by `intensity`, hiding cleanly when `null` or `living_lighting` is `false`.
- **Presentation-only & invariants:** Dedicated `hud/board-lighting-tint.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, Slice 0 audio/particle layers, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;`, `@media (prefers-reduced-motion: reduce)` guards, and zero heavy filters (`backdrop-filter`).
- **Tests:** Added `packages/app/src/hud/RouteBSlice1Presentation.test.tsx` (4 tests). Now: sim **1086**, app **1768**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Route B slice 1 (lighting snapshot)

- **`lightingSnapshot(state)`** in `packages/sim/src/systems/presentation.ts` → `{ timeOfDay, weatherTint, intensity }` or null. `timeOfDay` `dawn|day|dusk|night` from the existing day cycle; `weatherTint` `clear|rain|storm|snow` from current weather; `intensity` 0–1 = phase base (dawn 0.3, day 0, dusk 0.35, night 0.6) + weather add (clear 0, rain 0.2, storm 0.35, snow 0.15), clamped. Read-only; the sim draws nothing.
- **Switch:** `living_lighting` (false: null). On by default.
- **Left alone:** pathfinding, fog, economy, combat, weather / day rules, save format, server, render / app UI, and the Slice 0 `audioSnapshot` / `weatherParticleSnapshot`.
- **Tests:** new `systems/routeBSlice1.test.ts` (8): shape, phase and weather mapping, intensity over a day, flag, slice 0 independence, no mutation, determinism, export. Now: sim **1086**, app **1764**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Route B slice 0 presentation (board ambient audio & weather particles)

- **Board ambient audio (`hud/BoardAmbientAudio.tsx`, `BoardLiving.tsx`):** Added `resolveBoardAudio`, `BoardAmbientAudioEngine`, `boardAmbientAudio`, and `<BoardAudioBridge>`, reading `audioSnapshot(state)` (`ac7e914`, exact match — zero mismatch) to run a quiet Web Audio API ambient loop (`hold_dawn` / `hold_day` / `hold_dusk` / `hold_night`), smoothly crossfade `rain` / `wind` / `mist` weather noise branches (0 on `clear`), scale master gain by `volume`, and stop cleanly when `null`, `living_audio` is `false`, or unmounted.
- **Board weather particles (`hud/BoardWeatherParticles.tsx`, `hud/board-weather-particles.css`, `BoardLiving.tsx`):** Added `resolveBoardWeatherParticles` and `<BoardWeatherParticles>`, reading `weatherParticleSnapshot(state)` (`ac7e914`, exact match — zero mismatch) to draw light rain streaks or drifting mist wisps over the board with `intensity` controlling density, hiding cleanly when `null`, `kind === "none"`, or `living_weather_particles` is `false`.
- **Security & invariants:** Dedicated `hud/board-weather-particles.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on the particle overlay, and `@media (prefers-reduced-motion: reduce)` guards. Local/static Web Audio synthesis only — no new dependencies, no remote audio fetches, and no API keys/secrets.
- **Tests:** Added `packages/app/src/hud/RouteBSlice0Presentation.test.tsx` (5 tests). Now: sim **1078**, app **1764**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Route B slice 0 (audio foundation, weather particle data)

- **Start of Route B (2.5D → 3D).** Two read-only presentation snapshots in new `packages/sim/src/systems/presentation.ts`, exported from `packages/sim`. The sim plays no sound and draws nothing.
- **`audioSnapshot(state)`** → `{ ambient, weatherLayer, volume }` or null. `ambient` from day phase: `hold_dawn` / `hold_day` / `hold_dusk` / `hold_night`. `weatherLayer` from weather: clear `clear`, rain `rain`, storm `wind`, snow `mist`. `volume` 0–1: clear 0.5, rain 0.6, storm 0.8, snow 0.4; night ×0.75.
- **`weatherParticleSnapshot(state)`** → `{ kind, intensity }` or null. clear `none` 0, rain `rain` 0.6, storm `rain` 1, snow `mist` 0.5.
- **Switches:** `living_audio` (false: audioSnapshot null), `living_weather_particles` (false: weatherParticleSnapshot null). On by default like other living switches.
- **Left alone:** pathfinding, fog, economy, combat, weather / season / day rules, save format, server, render / app UI.
- **Tests:** new `systems/routeBSlice0.test.ts` (13): both shapes, mapping per weather and phase, live match over a day, both flags, no mutation, determinism, export. Now: sim **1078**, app **1759**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Living presentation for environment wind and station care (Slice 36)

- **Environment wind-mark pill (`hud/BoardEnvironmentWindMark.tsx`, `BoardLiving.tsx`):** Added `resolveBoardEnvironmentWindMark` and `<BoardEnvironmentWindMarkPill>`, reading `environmentSnapshot(state)?.windMark` (`03ff957`, exact match — zero mismatch) to render a calm sixth top-right pill (`top: 188px`, stacked beneath `<BoardEnvironmentLightMarkPill>`) with a small wind emblem (`Still air`, `Soft breeze`, `Steady wind`, `Gusting`), hiding cleanly when `windMark` is `null` or `living_environment_wind` is `false`.
- **Station care mark (`hud/WorkStationCareMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveStationCare` and `<WorkStationCareBadge>`, reading `stationCareSnapshot(state, buildingId)` (`03ff957`, exact match — zero mismatch) to draw a thin SVG heart outline (`Care +0.5% · Well kept: +0.5%.`) while a staffed work station is cared for, and quiet plain notes while resting, unstaffed, upgrading, or building, hiding cleanly on non-station buildings or `living_station_care` off.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-environment-wind-mark.css` and `hud/work-station-care.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on wind marks and care hearts, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice36Presentation.test.tsx` (4 tests). Now: sim **1065**, app **1759**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Living Realm slice 36 (environment wind, station care)

- **Environment wind:** `environmentSnapshot(state)` gains **`windMark`** → `{ features, ambient, note, mood, seasonNote, weatherMark, lightMark, windMark }`. The sim has no wind roll, so the wind is read from the current weather and day phase (`environmentWindMark(weather, phase)`): storm `Gusting`, rain `Steady wind`, snow `Still air`, clear `Soft breeze` by day and dusk, `Still air` at dawn and night. Read-only.
- **Station care (rule change):** a finished, staffed work-station building that is not being upgraded and not resting (night, while `living_station_rest` is on) is **cared** for and gets **+0.5%** output (`STATION_CARE_MULT` 1.005; about +0.35% averaged over a day with rest on). `economy.stationCareBonus`, applied in `rateFor` after `stationFocusBonus`; stacks with rhythm and focus. Stateless tick math; with rest on, night start / end are `EconomySystem.nextEventTick` events so offline settle equals tick-by-tick. **`stationCareSnapshot(state, buildingId)`** `{ cared, note }` or null (unknown id, no station, flag off); `note` = `Well kept: +0.5%.` / `Resting; care resumes at dawn.` / `Needs a worker to keep it.` / `Care paused for upgrade.` / `Cared for once built.`
- **Switches:** `living_environment_wind` (false: `windMark` null, other fields kept), `living_station_care` (false: null and no +0.5%).
- **Left alone:** pathfinding, fog, weather / season / day-cycle rules, march speed, build costs, building list, `staffBonus`, slice 30-35 station bonuses, gather night factor, render / app UI.
- **Tests:** new `systems/livingSlice36.test.ts` (18): wind mapping per weather and phase, live match over a day, flag, care shape (cared / resting / rest off / unstaffed / building / upgrading), flag off, +0.5% exact on the building's share, no change at night or unstaffed, stacking with focus, event ticks, settle-vs-tick across dusk into night, determinism. Slice 31-35 shape tests updated for `windMark`. Now: sim **1065**, app **1755**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Living presentation for environment light and station focus (Slice 35)

- **Environment light-mark pill (`hud/BoardEnvironmentLightMark.tsx`, `BoardLiving.tsx`):** Added `resolveBoardEnvironmentLightMark` and `<BoardEnvironmentLightMarkPill>`, reading `environmentSnapshot(state)?.lightMark` (`969e577`, exact match — zero mismatch) to render a calm fifth top-right pill (`top: 164px`, stacked beneath `<BoardEnvironmentWeatherMarkPill>`) with a small light emblem (`Soft dawn`, `High light`, `Long shadow`, `Deep quiet`), hiding cleanly when `lightMark` is `null` or `living_environment_light` is `false`.
- **Station focus mark (`hud/WorkStationFocusMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveStationFocus` and `<WorkStationFocusBadge>`, reading `stationFocusSnapshot(state, buildingId)` (`969e577`, exact match — zero mismatch) to draw a thin SVG ring with a centered diamond (`Focus +1% · Focused in high light: +1%.`) while a staffed work station is focused in high light, and quiet plain notes when waiting, resting, unstaffed, upgrading, or building, hiding cleanly on non-station buildings or `living_station_focus` off.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-environment-light-mark.css` and `hud/work-station-focus.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on light marks and focus rings, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice35Presentation.test.tsx` (4 tests). Now: sim **1047**, app **1755**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Living Realm slice 35 (environment light, station focus)

- **Environment light:** `environmentSnapshot(state)` gains **`lightMark`** → `{ features, ambient, note, mood, seasonNote, weatherMark, lightMark }`. `lightMark` = `Soft dawn` (dawn) / `High light` (day) / `Long shadow` (dusk) / `Deep quiet` (night), from `dayPhase`. Read-only.
- **Station focus (rule change):** a finished, staffed work-station building that is not being upgraded is **focused** through the high-light stretch (day phase, day-cycle ticks 540-1979, 40% of each day) and gets **+1%** output (`STATION_FOCUS_MULT` 1.01; about +0.4% averaged over a day). `economy.stationFocusBonus`, applied in `rateFor` after `stationRhythmBonus`; stacks with rhythm (x1.0201 from 900-1979). Night rest and the dawn fresh bonus fall outside the stretch, so focus never overlaps rest. Stateless tick math; focus start / end added to `EconomySystem.nextEventTick` so offline settle equals tick-by-tick. **`stationFocusSnapshot(state, buildingId)`** `{ focused, note }` or null (unknown id, no station, flag off); `note` = `Focused in high light: +1%.` / `Focuses in high light.` / `Resting; no focus.` / `Needs a worker to focus.` / `Focus paused for upgrade.` / `Focuses once built.`
- **Switches:** `living_environment_light` (false: `lightMark` null, other fields kept), `living_station_focus` (false: null and no +1%).
- **Left alone:** pathfinding, fog, weather / season / day-cycle rules, build costs, building list, `staffBonus`, slice 30-34 station bonuses, gather night factor, render / app UI.
- **Tests:** new `systems/livingSlice35.test.ts` (17): light mark mapping over a day and flag, focus shape (focused / waiting / resting / unstaffed / building / upgrading), flag off, high-light +1% exact on the building's share, no change outside the stretch, stacking with rhythm, event ticks, settle-vs-tick across the stretch, determinism. Slice 31-34 shape tests updated for `lightMark`; slice 33/34 event-tick tests switch focus off. Now: sim **1047**, app **1751**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Living presentation for environment weather and station rhythm (Slice 34)

- **Environment weather-mark pill (`hud/BoardEnvironmentWeatherMark.tsx`, `BoardLiving.tsx`):** Added `resolveBoardEnvironmentWeatherMark` and `<BoardEnvironmentWeatherMarkPill>`, reading `environmentSnapshot(state)?.weatherMark` (`42a95f3`, exact match — zero mismatch) to render a calm fourth top-right pill (`top: 140px`, stacked beneath `<BoardEnvironmentSeasonNotePill>`) with a small weather emblem (`Clear air`, `Light rain`, `Strong wind`, `Still mist`), hiding cleanly when `weatherMark` is `null` or `living_environment_weather` is `false`.
- **Station rhythm mark (`hud/WorkStationRhythmMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveStationRhythm` and `<WorkStationRhythmBadge>`, reading `stationRhythmSnapshot(state, buildingId)` (`42a95f3`, exact match — zero mismatch) to draw three linked repeating pulse dots (`Rhythm +1% · In rhythm: +1%.`) while a staffed work station is in midday rhythm, and quiet plain notes while waiting, unstaffed, upgrading, or building, hiding cleanly on non-station buildings or `living_station_rhythm` off.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-environment-weather-mark.css` and `hud/work-station-rhythm.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on weather marks and rhythm pulses, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice34Presentation.test.tsx` (4 tests). Now: sim **1030**, app **1751**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Living Realm slice 34 (environment weather, station rhythm)

- **Environment weather:** `environmentSnapshot(state)` gains **`weatherMark`** → `{ features, ambient, note, mood, seasonNote, weatherMark }`. `weatherMark` = `Clear air` (clear) / `Light rain` (rain) / `Strong wind` (storm) / `Still mist` (snow). Read-only.
- **Station rhythm (rule change):** a finished, staffed work-station building that is not being upgraded is **in rhythm** from day-cycle tick 900 to 1979 (the later part of the day phase, 30% of each day) and gets **+1%** output (`STATION_RHYTHM_MULT` 1.01; about +0.3% averaged over a day). `economy.stationRhythmBonus`, applied in `rateFor` after `stationRestBonus`. Never overlaps the slice 33 dawn rest. Stateless tick math; rhythm start / end added to `EconomySystem.nextEventTick` so offline settle equals tick-by-tick. **`stationRhythmSnapshot(state, buildingId)`** `{ inRhythm, note }` or null (unknown id, no station, flag off); `note` = `In rhythm: +1%.` / `Finds its rhythm by midday.` / `Needs a worker for rhythm.` / `Rhythm paused for upgrade.` / `Finds rhythm once built.`
- **Switches:** `living_environment_weather` (false: `weatherMark` null, other fields kept), `living_station_rhythm` (false: null and no +1%).
- **Left alone:** pathfinding, fog, weather / season / day-cycle rules, build costs, building list, `staffBonus`, slice 30-33 station bonuses, gather night factor, render / app UI.
- **Tests:** new `systems/livingSlice34.test.ts` (16): weather mark mapping and flag, rhythm shape over a day, unstaffed / building / upgrading, flag off, midday +1% exact on the building's share, no change outside the stretch, no overlap with dawn rest, event ticks, settle-vs-tick across the stretch, determinism. Slice 31/32/33 shape tests updated for `weatherMark`; slice 33 event-tick test switches rhythm off. Now: sim **1030**, app **1747**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Living presentation for environment notes and station rest (Slice 33)

- **Environment season-note pill (`hud/BoardEnvironmentSeasonNote.tsx`, `BoardLiving.tsx`):** Added `resolveBoardEnvironmentSeasonNote` and `<BoardEnvironmentSeasonNotePill>`, reading `environmentSnapshot(state)?.seasonNote` (`f5c4a6f`, exact match — zero mismatch) to render a calm third top-right pill (`top: 116px`, stacked beneath `<BoardEnvironmentMoodPill>`) with a subtle season emblem (`Early growth`, `High sun`, `Turning leaves`, `Quiet frost`), hiding cleanly when `seasonNote` is `null` or `living_environment_notes` is `false`.
- **Station rest mark (`hud/WorkStationRestMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveStationRest` and `<WorkStationRestBadge>`, reading `stationRestSnapshot(state, buildingId)` (`f5c4a6f`, exact match — zero mismatch) to draw a dim SVG crescent seal during night rest (`Resting · Resting for the night.`), a calm `Fresh +2%` pill at dawn (`Fresh from rest: +2%.`), and quiet plain notes during day/dusk/construction, hiding cleanly on non-station buildings or `living_station_rest` off.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-environment-season-note.css` and `hud/work-station-rest.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on crescents/emblems/pips, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice33Presentation.test.tsx` (4 tests). Now: sim **1014**, app **1747**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Living Realm slice 33 (environment notes, station rest)

- **Environment notes:** `environmentSnapshot(state)` gains **`seasonNote`** → `{ features, ambient, note, mood, seasonNote }`. `seasonNote` = `Early growth` (Spring) / `High sun` (Summer) / `Turning leaves` (Autumn) / `Quiet frost` (Winter). Read-only.
- **Station rest (rule change):** a finished work-station building rests through the night and gets **+2%** output (`STATION_REST_MULT` 1.02) through the following dawn phase (day-cycle ticks 0-539; about +0.3% averaged over a day). `economy.stationRestBonus`, applied in `rateFor` after `stationPairBonus`. Stateless tick math; dawn start / end added to `EconomySystem.nextEventTick` so offline settle equals tick-by-tick. **`stationRestSnapshot(state, buildingId)`** `{ resting, note }` or null (unknown id, no station, flag off); `resting` true at night; `note` = `Resting for the night.` / `Fresh from rest: +2%.` / `At work; rests at night.` / `Rests once built.`
- **Switches:** `living_environment_notes` (false: `seasonNote` null, other fields kept), `living_station_rest` (false: null and no +2%).
- **Left alone:** pathfinding, fog, weather / season / day-cycle rules, build costs, building list, `staffBonus`, slice 30/31/32 station bonuses, gather night factor, render / app UI.
- **Tests:** new `systems/livingSlice33.test.ts` (16): season note mapping and flag, rest shape over a day, construction, flag off, dawn +2% exact, no change outside dawn, non-station untouched, event ticks, settle-vs-tick across a dawn, determinism. Slice 31/32 shape tests updated for `seasonNote`; app `SeasonEffectLine.test.tsx` turns station rest off to keep its season ratio pure. Now: sim **1014**, app **1743**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-28 — Living presentation for environment depth and station pairing (Slice 32)

- **Environment depth mood pill (`hud/BoardEnvironmentMood.tsx`, `BoardLiving.tsx`):** Added `resolveBoardEnvironmentMood` and `<BoardEnvironmentMoodPill>`, reading `environmentSnapshot(state)?.mood` (`01b550b`, exact match — zero mismatch) to render a calm second top-right pill (`top: 92px`, stacked beneath `<BoardEnvironmentNote>`) with a subtle mood crest (`Restless sky`, `Soft weather`, `Still season`, `Open and quiet`), hiding cleanly when `mood` is `null` or `living_environment_depth` is `false`.
- **Station pairing mark (`hud/WorkStationPairMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveStationPair` and `<WorkStationPairBadge>`, reading `stationPairSnapshot(state, buildingId)` (`01b550b`, exact match — zero mismatch) to draw two linked SVG diamonds on paired work-station cards (`Paired +2%` / `Pair bonus on this one.` on the lead station, `Paired` / `Paired; bonus on its twin.` on twins) and quiet unpaired guidance otherwise, hiding cleanly on non-station buildings or `living_station_pair` off.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-environment-mood.css` and `hud/work-station-pair.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, pathfinding, or fog math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on crests and linked diamonds, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice32Presentation.test.tsx` (4 tests). Now: sim **998**, app **1743**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-28 — Living Realm slice 32 (environment depth, station pairing)

- **Environment depth:** `environmentSnapshot(state)` gains **`mood`** → `{ features, ambient, note, mood }`. `mood` = `Restless sky` (storm) / `Soft weather` (rain or snow) / `Still season` (clear Winter) / `Open and quiet` (clear, other seasons). Read-only.
- **Station pairing (rule change):** `stationPairBonus` multiplies output by **1.02** on the lead of two or more finished work-station buildings of the same type in the same realm. Lead = first finished one in build order. One bonus per type (three farms: still one +2%). No staffing needed. Applied in `rateFor` after `workStationDepthBonus`. **`stationPairSnapshot(state, buildingId)`** `{ paired, note }` or null (unknown id, no station, flag off); `note` = `Pair bonus on this one.` / `Paired; bonus on its twin.` / `Pairs once built.` / `Build a second to pair.`
- **Switches:** `living_environment_depth` (false: `mood` null, other fields kept), `living_station_pair` (false: null and no +2%).
- **Left alone:** pathfinding, fog, weather / season rules, build costs, building list, `staffBonus`, `adjacencyBonus`, `pairBonus`, slice 30/31 station bonuses, render / app.
- **Tests:** new `systems/livingSlice32.test.ts` (18): mood mapping, mood over many ticks, depth flag, pair shape, lead order, construction, other realm, economy +1% total on two farms, lone farm unchanged, flag off, determinism. Slice 31 shape test updated for `mood`. Now: sim **998**, app **1739**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-27 — Living presentation for environment, work-station depth, and extra buildings (Slice 31)

- **Environment enrichment (`hud/BoardEnvironmentMarks.tsx`, `BoardLiving.tsx`):** Added `resolveBoardEnvironment`, `<BoardEnvironmentLayer>`, and `<BoardEnvironmentNote>`, reading `environmentSnapshot(state)` (`f99f046`, exact match — zero mismatch) to render perimeter terrain silhouettes (`Open plains` / `Old woods` / `Rolling hills` / `Long shoreline` / `Barren wastes` / `High peaks`), ambient weather marks (`Calm air` / `Soft rain` / `Rolling thunder` / `Quiet snowfall`), and seasonal mood pill without altering board geometry, fog, or pathfinding, hiding cleanly when `null` or `living_environment` is `false`.
- **Work-station depth second mark (`hud/WorkStationDepthMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveWorkStationDepth` and `<WorkStationDepthBadge>`, reading `workStationDepthSnapshot(state, buildingId)` (`f99f046`, exact match — zero mismatch) to display a clear second mark (`+3% at Tier II` double-pip seal and `Seasoned station in effect.` / low-tier / paused notes), hiding cleanly on non-station buildings or `living_work_station_depth` off.
- **Extra visual buildings (`hud/ExtraBuildingBadge.tsx`, `hud/WorkCard.tsx`):** Added `resolveExtraBuilding` and `<ExtraBuildingRow>`, reading `extraBuildingSnapshot(state, buildingId)` (`f99f046`, exact match — zero mismatch) to draw distinct miniature SVG structures (`Windmill`, `Log pile`, `Hoist crane`, `Silo`, `Awning stalls`, `Bell tower`, `Signal fire`, `Courtyard well`), size/phase chips (`Small`, `Full size`, `Being extended`), and visual-only notes, hiding cleanly when `null` or `living_extra_buildings` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-environment.css`, `hud/work-station-depth.css`, and `hud/extra-building.css` only (zero edits to `packages/sim`, `packages/render`, `packages/shared`, `server/`, `theme.css`, `board-living.css`, earlier CSS files, build costs, upgrade rules, or pathfinding math); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on overlays/pips/glyphs, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice31Presentation.test.tsx` (5 tests). Now: sim **980**, app **1739**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 31 (environment, work-station depth, extra buildings)

- **Environment:** **`environmentSnapshot(state)`** `{ features, ambient, note }` or null (flag off or empty board). `features` = label for the board's most common terrain (`Open plains` / `Old woods` / `Rolling hills` / `Long shoreline` / `Barren wastes` / `High peaks`; ties break in that order); `ambient` = label for today's `weatherFor` (`Calm air` / `Soft rain` / `Rolling thunder` / `Quiet snowfall`); `note` = season line (`Buds on the trees.` / `Long warm days.` / `Leaves turning gold.` / `Frost on the fields.`). Read-only.
- **Work-station depth (rule change):** `workStationDepthBonus` multiplies output by **1.03** when the slice 30 station bonus is active and the building is Tier II or higher (one step, after `workStationBonus`). Both together cap at x1.0815. **`workStationDepthSnapshot(state, buildingId)`** `{ depth, active, note }` or null (unknown id, no station, flag off); `depth` = `+3% at Tier II`; `note` = `Starts once built.` / `Paused for the upgrade.` / `Staff the station first.` / `Seasoned station in effect.` / `Needs the station bonus.` / `Reach Tier II for more.`
- **Extra buildings:** **`extraBuildingSnapshot(state, buildingId)`** `{ extra, detail, note }` or null when the type has no extra. Visual add-ons on existing types only: farm `Windmill`, lumber_camp `Log pile`, quarry `Hoist crane`, granary `Silo`, market `Awning stalls`, chapel `Bell tower`, watchtower `Signal fire`, keep `Courtyard well`. `detail` = null (under construction) / `Being extended` (upgrading) / `Small` (below Tier III) / `Full size`; `note` = `Goes up after the main build.` / `Grows with the upgrade.` / `Adds life, not output.` No cost, no output, no new building type.
- **Switches:** `living_environment`, `living_work_station_depth`, `living_extra_buildings` (false: null; the depth flag also removes only the +3%, the slice 30 +5% stays).
- **Left alone:** build costs, building list, upgrade rules, `staffBonus`, slice 30 `workStationBonus`, weather / season rules, fog, pathfinding, board, render / app.
- **Tests:** new `systems/livingSlice31.test.ts` (27): shapes, ties, flags, determinism, economy depth bonus vs flag off, combined cap, Tier I unchanged. Now: sim **980**, app **1734**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-27 — Living presentation for 16×10 board framing, building variety, and work-station benefit (Slice 30)

- **16×10 camera framing & backdrop (`packages/render/src/camera.ts`, `index.ts`, `tiles.ts`, `hud/BoardWideEnvironment.tsx`, `BoardLiving.tsx`):** Added `boardCameraFit()` and updated render transform, hit-testing (`getBoardCoords`), and dynamic `BOARD_W × BOARD_H` plinth in `paintBoardBackdrop`, plus `<BoardWideEnvironment>` and `<g class="sc-board-world-fit">` in `BoardLiving` so all 160 tiles fit cleanly without right-edge clipping.
- **Building variety & tier detail (`hud/BuildingVarietyBadge.tsx`, `hud/WorkCard.tsx`):** Added `resolveBuildingVariety` and `<BuildingVarietyRow>`, reading `buildingVarietySnapshot(state, buildingId)` (`0b92508`, exact match — zero mismatch) to show style labels, family emblems, and structural tier details (`Second storey` / `Stone footing` / `Slate roof` / `Tower wing`), hiding cleanly on `null` or `living_building_variety` off.
- **Work-station passive benefit seal (`hud/WorkStationBenefitMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveWorkStationBenefit` and `<WorkStationBenefitBadge>`, reading `workStationBenefitSnapshot(state, buildingId)` (`0b92508`, exact match — zero mismatch) to show a calm active `+5% output` passive seal (or paused/idle note), hiding cleanly without a station or when `living_work_station_benefit` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-wide-env.css`, `hud/building-variety.css`, and `hud/work-station-benefit.css` only (no build costs, upgrade rules, pathfinding, fog math, `packages/sim`, `server/`, `packages/shared`, `theme.css`, `board-living.css`, or earlier CSS edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on decorative/overlay marks, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice30Presentation.test.tsx` (5 tests). Now: sim **953**, app **1734**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 30 (board 16×10, building variety, passive work-station benefit)

- **Board expansion (rule change):** `BOARD_W` / `BOARD_H` 12×8 → **16×10** (160 tiles). Saves migrate on load via the existing `ensureBoard` path (old tiles keep terrain, node, occupant; home id kept; new tiles seeded from the save seed). No save version bump. Pathfinding (march / neighbours) and fog read the province list, so no change was needed. The live board now reads wide in `boardScaleSnapshot` (`A wide realm.`) and `boardExpansionSnapshot` (`Wide board`, `The board is already at its widest.`).
- **Building variety:** **`buildingVarietySnapshot(state, buildingId)`** `{ variety, tierDetail, note }` or null for an unknown id. `variety` = fixed style label per building type (`Farmstead`, `Timber camp`, … `Seat of rule`; unlisted type `Common building`); `tierDetail` = null at Tier I / under construction, else `Second storey` / `Stone footing` / `Slate roof` / `Tower wing`; `note` = `Its style shows once built.` / `Growing into a new tier.` / `At its finest form.` / `Room to grow.` Read-only.
- **Passive work-station benefit (rule change):** a worker staged at a finished, non-upgrading station gives that building **+5% output** (`workStationBonus` = 1.05, one step regardless of worker count, after `staffBonus`; flat culture yield not multiplied). **`workStationBenefitSnapshot(state, buildingId)`** `{ benefit, active, note }` or null for an unknown id or no station; `benefit` = `+5% output`; `note` = `Bonus starts once built.` / `Bonus paused for the upgrade.` / `Station bonus in effect.` / `Staff the station for a bonus.`
- **Switches:** `living_building_variety`, `living_work_station_benefit` (false: null; the second also removes the +5%). Board size is not flagged.
- **Left alone:** build costs, upgrade rules, `staffBonus`, adjacency / pair / keep bonuses, unit rules, fog and pathfinding code, render/app geometry (`BOARD_ORIGIN_*`, tile size, canvas 560×360).
- **Tests:** new `systems/livingSlice30.test.ts` (23): 16×10 seed, determinism, edge neighbours, 12×8 save migration, variety shapes, benefit shapes, economy bonus vs flag off, flags. Updated `board.test.ts`, `march.test.ts` (a test pushed a tile at 9,9, which is now on the board), slice 28/29 sim and app tests (the live board is now the wide band). Now: sim **953**, app **1729**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-27 — Living presentation for building life, work-station staging, and board expansion prep (Slice 29)

- **Building life visuals (`hud/BuildingLifeOverlay.tsx`, `hud/WorkCard.tsx`):** Added `resolveBuildingLife` and `<BuildingLifeRow>`, reading `buildingLifeSnapshot(state, buildingId)` (`c731298`, exact match — zero mismatch) to show Tier II–V ornaments (swaying banner, glowing lamps, stone trim, crest) alongside gentle `Scaffold` / `Hammers` / `Work` cues and phase notes, hiding cleanly when `null` or `living_building_life` is `false`.
- **Work-station staging marks (`hud/WorkStationStagingMark.tsx`, `hud/WorkCard.tsx`):** Added `resolveWorkStationStaging` and `<WorkStationStagingBadge>`, reading `workStationStagingSnapshot(state, buildingId)` (`c731298`, exact match — zero mismatch) to display circular occupied vs open staging pads and worker poses (`Tilling` / `Chopping` / `Digging` / `Trading` / `Standing guard` / `Reading`), hiding cleanly for buildings without stations or when `living_work_station_staging` is `false`.
- **Board expansion backdrop (`hud/BoardExpansionBackdrop.tsx`, `BoardLiving.tsx`):** Added `resolveBoardExpansion`, `<BoardExpansionRim>`, and `<BoardExpansionBadge>`, reading `boardExpansionSnapshot(state)` (`c731298`, exact match — zero mismatch) to frame the board with outer vista horizon curves and top-right band readiness without changing board size, pathfinding, or fog, hiding cleanly when `null` or `living_board_expansion` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/building-life.css`, `hud/work-station-staging.css`, and `hud/board-expansion.css` only (no build/staff/unit/pathfinding math, `theme.css`, `board-living.css`, `building-detail.css`, `board-scale.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on non-interactive visual marks, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice29Presentation.test.tsx` (4 tests). Now: sim **930**, app **1729**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 29 (building life, work-station staging, board expansion prep)

- **Building life:** **`buildingLifeSnapshot(state, buildingId)`** `{ tierElements, motion, note }` or null for an unknown id; `tierElements` = null at Tier I and while under construction, else `Banner` / `Banner, lamps` / `Banner, lamps, stone trim` / `Banner, lamps, stone trim, crest` (level clamped 2–5); `motion` = `Scaffold` (construction) / `Hammers` (upgrade) / `Work` (staffed) / null; `note` = `Scaffolding is up.` / `Hammers at work.` / `Stands steady.` (no station) / `Busy with work.` / `Quiet for now.` (same phase order as building detail).
- **Work station staging:** **`workStationStagingSnapshot(state, buildingId)`** `{ station, staged, note }` or null for an unknown id or a building that takes no worker; `station` = `Field` / `Woodlot` / `Pit` / `Stall` / `Post` / `Study`; `staged` = `Tilling` / `Chopping` / `Digging` / `Trading` / `Standing guard` / `Reading` when a worker is on a finished, non-upgrading station, else null; `note` = `Opens when built.` / `Upgrade under way.` / `A worker is at the station.` / `The station stands empty.`
- **Board expansion prep:** **`boardExpansionSnapshot(state)`** `{ current, prepared, note }` or null for non-positive / non-whole dimensions; `current` = `Small board` / `Mid-sized board` / `Wide board` (slice 28 bands, ≤48 / ≤120 tiles); `prepared` = the next band up (wide names itself); `note` = `A larger board is planned, not open yet.` / `The board is already at its widest.` Live 12×8 board: Mid-sized, Wide prepared. Nothing expands.
- **Switches:** `living_building_life`, `living_work_station_staging`, `living_board_expansion` (false: null). All on.
- **Read-only:** build, staff, upgrade, unit rules, board size, pathfinding and fog untouched. Balance tables untouched.
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice29.test.ts` (20). Now: sim **930**, app **1725**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-27 — Living presentation for building detail and board scale (Slice 28)

- **Building detail enrichment (`hud/BuildingDetailBadge.tsx`, `hud/WorkCard.tsx`):** Added `resolveBuildingDetail` and `<BuildingDetailStrip>`, reading `buildingDetailSnapshot(state, buildingId)` (`7e3fe19`, exact match — zero mismatch) to add calm tier card depth (`sc-bdet-depth-t1..t5`), `Tier I..V` step bars, optional citizen work-station marks (`Field` / `Woodlot` / `Pit` / `Stall` / `Post` / `Study`), and construction/upgrade/staffing status notes, hiding cleanly when `null` or `living_building_detail` is `false`.
- **Board scale presentation (`hud/BoardScaleTag.tsx`, `BoardLiving.tsx`):** Added `resolveBoardScale`, `<BoardScaleHorizon>`, and `<BoardScaleNote>`, reading `boardScaleSnapshot(state)` (`7e3fe19`, exact match — zero mismatch) to render subtle cartographic perimeter brackets and a top-right `W×H` scale note pill without changing actual board dimensions, hiding cleanly when `null` or `living_board_scale` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/building-detail.css` and `hud/board-scale.css` only (no build/staff/upgrade/pathfinding math, `theme.css`, `board-living.css`, `work-living-rows.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips/icons/scale overlays, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice28Presentation.test.tsx` (4 tests). Now: sim **910**, app **1725**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 28 (building detail, board scale)

- **Building detail (`buildingDetailSnapshot(state, buildingId)`):** `{ name, tier, staffed, workStation, note }` or null for an unknown id. `tier` = `Tier I`–`Tier V` (level clamped 1–5). `staffed` = `staffBonus > 1`. `workStation` = `Field` / `Woodlot` / `Pit` / `Stall` / `Post` / `Study` per citizen job, null when no job. `note` = `Under construction.` / `Upgrade under way.` / `Needs no workers.` / `Staffed and working.` / `Waiting for a worker.`
- **Board scale (`boardScaleSnapshot(state)`):** `{ width, height, note }` or null for non-positive / non-whole dimensions. `note` = `A small realm.` (≤48 tiles) / `A mid-sized realm.` (≤120) / `A wide realm.` Live board (12×8) reads mid.
- **Switches:** `living_building_detail`, `living_board_scale` (false: null). All on.
- **Read-only:** build, staff, upgrade rules, board size and pathfinding untouched.
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice28.test.ts` (15). Now: sim **910**, app **1721**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-27 — Living presentation for battle feedback and board polish detail (Slice 27)

- **Battle feedback layer (`hud/BoardBattleFeedback.tsx`, `BoardLiving.tsx`):** Added `resolveBoardBattleFeedback`, `<BoardBattleFeedbackMark>`, and `<BoardBattleFeedbackNote>`, reading `battleFeedbackSnapshot(state)` (`d403345`, exact match — zero mismatch) to place a quiet `won` / `lost` / `clash` marker on the seen battle province (`isProvinceSeen` + `homeProvinceId` guard) and a calm top-left note strip (`You won here.` / `You lost here.` / `Others fought here.`), hiding completely when `null`, stale, or `living_battle_feedback` is `false`.
- **Board polish layer (`hud/BoardPolishLayer.tsx`, `BoardLiving.tsx`):** Added `resolveBoardPolish` and `<BoardPolishLayer>`, reading `boardPolishSnapshot(state, provinceId)` (`d403345`, exact match — zero mismatch) to display clear-tile keep crests (`Your keep` / `Rival keep` / `Empty hold`), march chevrons (`Foe inbound` / `Ally inbound` / `Marching out`), and veiled fog wisps (`fog === "veiled"`), strictly keeping veiled tiles fogged without leaking hidden keeps or marches.
- **Unchanged invariants & accessibility:** Dedicated `hud/battle-feedback.css` and `hud/board-polish.css` only (no combat/march/pathfinding/fog math, `theme.css`, `board-living.css`, `board-surface.css`, `selection-feedback.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on all overlay and note elements, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice27Presentation.test.tsx` (4 tests). Now: sim **895**, app **1721**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 27 (battle feedback, board polish detail)

- **Battle feedback (`battleFeedbackSnapshot(state)`):** `{ provinceId, note, mark }` or null with no stored battle or no `battle` world-log entry within `BATTLE_NOTE_RECENT_TICKS` (1800). `note` = `You won here.` / `You lost here.` / `Others fought here.` `mark` = `won` / `lost` / `clash`. `provinceId` = stored tile, or null when the battle has no tile (realm-level Fight, older battles) or the tile is not on the board.
- **Battle tile record:** `last_battle_json` gains optional `provinceId`. Column clashes store the attacking column's destination (falls back to the defender's); sally now passes the incoming column's `toId`; the home siege passes `BattleOptions.provinceId`. Record only; combat math unchanged (tested: same result and state with or without it).
- **Board polish (`boardPolishSnapshot(state, provinceId)`):** `{ march, keep, fog }` or null for an unknown province. `march` = `Foe inbound` / `Ally inbound` / `Marching out` / null. `keep` = `Your keep` / `Rival keep` / `Empty hold` / null. `fog` = `clear` / `veiled`.
- **Switches:** `living_battle_feedback`, `living_board_polish` (false: null). All on.
- **Read-only:** combat math, pathfinding and fog rules untouched; no `fog_seen` write.
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice27.test.ts` (15). Now: sim **895**, app **1717**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-27 — Living presentation for board surface detail and selection feedback (Slice 26)

- **Board surface layer (`hud/BoardSurfaceLayer.tsx`, `BoardLiving.tsx`):** Added `resolveBoardSurface` and `<BoardSurfaceLayer>`, reading `boardSurfaceSnapshot(state, provinceId)` (`e7ffa69`, exact match — zero mismatch) to render non-blocking terrain/elevation contours, veiled fog diamonds, keep plinths, and march surface arcs on clear tiles while keeping veiled tiles strictly fogged, hiding cleanly when `living_board_surface` is `false`.
- **Selection feedback mark & note (`hud/BoardSelectionFeedback.tsx`, `BoardLiving.tsx`):** Added `resolveSelectionFeedback`, `<BoardSelectionFeedbackMark>`, and `<BoardSelectionFeedbackNote>`, reading `selectionFeedbackSnapshot(state, { selectedProvinceId })` (`e7ffa69`, exact match — zero mismatch) to show a calm tone-coded selection highlight and bottom-left note strip (paired with clear-tile surface summary when `boardSurface` is active), hiding completely when `null` or `living_selection_feedback` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/board-surface.css` and `hud/selection-feedback.css` only (no terrain/fog/pathfinding/combat/selection math, `theme.css`, `board-living.css`, `board-feedback-status.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on all overlay and note elements, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice26Presentation.test.tsx` (4 tests). Now: sim **880**, app **1717**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 26 (board surface detail, selection feedback)

- **Board surface (`boardSurfaceSnapshot(state, provinceId)`):** `{ terrain, elevation, fog, keep, marches }` or null for an unknown province. `terrain` = raw terrain id. `elevation` = `SURFACE_ELEVATION[terrain]` (`High peak` / `Rising ground` / `Low shore` / `Level ground`). `fog` = `clear` / `veiled` (`isProvinceSeen`). `keep` = `Your keep` (home, or a hold the player holds) / `A rival keep` / `An empty hold` on hold tiles, else null. `marches` = `Enemy column inbound.` / `Your column is on the way.` / `A column marches out.` / null.
- **Selection feedback (`selectionFeedbackSnapshot(state, view?)`):** `{ selected, note }` or null when nothing (or an unknown id) is selected. Selection is app state, so the app passes `{ selectedProvinceId }` (the same `BoardView` as `boardFeedbackSnapshot`). `note` priority: `Your home hold.` / `Under fog. Scout to see more.` / `Held by you.` / `Held by another realm.` / `Open ground.`
- **Switches:** `living_board_surface`, `living_selection_feedback` (false: null). All on.
- **Read-only:** terrain, fog, pathfinding and selection rules untouched; neither call writes `fog_seen`.
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice26.test.ts` (14). Now: sim **880**, app **1713**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for clash result detail and unit waiting states (Slice 25)

- **War clash result panel (`hud/ClashResultPanel.tsx`, `WarRoom.tsx`):** Added `resolveClashResult` and `<ClashResultPanel>` in place of `<BattleCard>` in `WarRoom`, reading `clashResultSnapshot(state)` (`efb819b`, exact match — zero mismatch) to show sides, realm names, muster strengths (`pwr`), casualties, outcome pill (`Victory` / `Defeat` / `Others fought`), clean/costly note, and optional blow-by-blow fold, hiding completely when `null`, stale, or `living_clash_result` is `false`.
- **Board unit waiting visuals (`hud/BoardUnitWaitingLayer.tsx`, `BoardLiving.tsx`):** Added `resolveBoardUnitWaiting` and `<BoardUnitWaitingLayer>` reading `unitWaitingSnapshot(state)` (`efb819b`, exact match — zero mismatch) to draw non-blocking (`pointer-events: none`) posted garrison shields and waiting/marching destination rings on seen tiles only (`isProvinceSeen` + home keep guard).
- **War & Army unit waiting states (`hud/UnitWaitingList.tsx`, `hud/UnitCard.tsx`, `tabs/ArmyTab.tsx`, `WarRoom.tsx`):** Added `resolveUnitWaiting`, `resolveUnitWaitingBadge`, and `<UnitWaitingList>` inside War `Columns` and Army `Posts`, plus phrasing-only `Posted` / `Marching` / `Posted · Marching` badges on matching `<UnitCard>` buttons, hiding cleanly when empty or `living_unit_waiting` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/clash-result.css`, `hud/unit-waiting-board.css`, and `hud/unit-waiting-list.css` only (no combat/garrison/march/pathfinding math, `theme.css`, `battle-card.css`, `BattleCard.tsx`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips/overlays, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice25Presentation.test.tsx` (4 tests). Now: sim **866**, app **1713**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 25 (clash result detail, unit waiting states)

- **Clash result (`clashResultSnapshot(state)`):** `{ forces: { side, name, strength, casualties }[], outcome, note }` or null with no stored battle or none within `BATTLE_NOTE_RECENT_TICKS` (1800). Forces in stored order (attacker, defender), cap 4 (`CLASH_FORCE_CAP`). `outcome` = `CLASH_OUTCOME_WON` / `CLASH_OUTCOME_LOST` / `CLASH_OUTCOME_OTHERS`. `note` = `CLASH_NOTE_CLEAN` / `CLASH_NOTE_COSTLY` / null.
- **Battle record:** `last_battle_json` gains an optional `forces` array (`side`, `realmId`, `strength`, `casualties`), filled by `resolveBattle` and `resolveColumnClash`. Record only: nothing reads it for math, and the battle result is unchanged (tested). Older saves read as `forces: []`.
- **Unit waiting (`unitWaitingSnapshot(state)`):** `{ posted: { id, name, location }[], waiting: { id, name, destination, ticksLeft }[] }` or null when both are empty. One row per unit type; posted = garrisons, waiting = player marches. Cap 5 each (`UNIT_WAITING_CAP`).
- **Switches:** `living_clash_result`, `living_unit_waiting` (false: null). All on.
- **Read-only:** combat math, garrison and march rules, balance tables untouched.
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice25.test.ts` (15). Now: sim **866**, app **1709**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for column status, march ETA detail, and battle outcome notes (Slice 24)

- **War column-status expander (`hud/ColumnStatusExpander.tsx`, `WarRoom.tsx`):** Added `resolveColumnStatus` and `<ColumnStatusExpander>` under `<WarLivingStrip>`, reading `columnStatusSnapshot(state)` (`a6b0eec`, exact match — zero mismatch) into a calm, collapsed-by-default `<details class="sc-col-status">` showing active columns, threat/overflow notes, destination coords, remaining ticks/seconds, and strength, hiding cleanly when `null` or `living_column_status` is `false`.
- **Inspect march ETA note (`hud/MarchEtaNote.tsx`, `ProvinceInspect.tsx`):** Added `resolveMarchEta` and `<MarchEtaNote>` inside `ProvinceInspect` (strictly gated on `seen` to preserve fog secrecy), reading `marchEtaSnapshot(state, provinceId)` (`a6b0eec`, exact match — zero mismatch) to list incoming and outgoing march kinds and ETAs, hiding cleanly when `null`, empty, unseen, or `living_march_eta` is `false`.
- **War battle-outcome note (`hud/BattleOutcomeNoteLine.tsx`, `WarRoom.tsx`):** Added `resolveBattleOutcomeNote` and `<BattleOutcomeNoteLine>` under `<WarLivingStrip>`, reading `battleOutcomeNoteSnapshot(state)` (`a6b0eec`, exact match — zero mismatch) to display the recent battle line, tick, and recovery/press suggestion, hiding cleanly when `null` or `living_battle_notes` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/column-status.css`, `hud/march-eta.css`, and `hud/battle-outcome-note.css` only (no sim/server math, `theme.css`, `inspect-card.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice24Presentation.test.tsx` (4 tests). Now: sim **851**, app **1709**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 24 (column status, march ETA, battle notes)

- **Column status (`columnStatusSnapshot(state)`):** `{ columns: { id, name, kind, destination, ticksLeft, strength }[], note }` or null with no columns. Every march on the board, soonest first (id breaks ties), cap 6 (`COLUMN_STATUS_CAP`). `name` = owner realm name, `destination` = province id, `ticksLeft` never below 0, `strength` = march arrival's power sum. `note`: `COLUMN_NOTE_THREAT` (rival column heading to home or a player province), else `COLUMN_NOTE_MORE` (more than 6), else null.
- **March ETA (`marchEtaSnapshot(state, provinceId)`):** `{ incoming: { id, kind, ticksLeft }[], outgoing: { id, kind, ticksLeft }[] }` or null for an unknown province. Incoming = marches to it, outgoing = marches from it, soonest first, cap 3 each (`MARCH_ETA_CAP`).
- **Battle notes (`battleOutcomeNoteSnapshot(state)`):** `{ last: { tick, text } | null, suggestion }` or null with no stored battle or none within `BATTLE_NOTE_RECENT_TICKS` (1800). `tick` = newest `battle` world-log entry. `text` = `BATTLE_NOTE_WON` / `BATTLE_NOTE_LOST` / `BATTLE_NOTE_OTHERS`; `suggestion` = `BATTLE_SUGGEST_WON` / `BATTLE_SUGGEST_LOST` / null.
- **Switches:** `living_column_status`, `living_march_eta`, `living_battle_notes` (false: null). All on.
- **Read-only:** column and march math, pathfinding, combat math, balance tables untouched. No writes (tested).
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice24.test.ts` (13). Now: sim **851**, app **1705**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for training progress, unit unlocks, and relationship detail (Slice 23)

- **Army training progress (`hud/TrainingProgressLine.tsx`, `tabs/ArmyTab.tsx`):** Added `resolveTrainingProgress` and `<TrainingProgressLine>` under `<TrainingPace>`, reading `trainingProgressSnapshot(state)` (`1f487a8`, exact match — zero mismatch) to render active unit progress bar, remaining ticks/seconds, queue count, and idle/full note, hiding cleanly with no finished Barracks (`null`) or `living_training_progress` `false`.
- **Army unit unlocks expander (`hud/UnitUnlockExpander.tsx`, `tabs/ArmyTab.tsx`):** Added `resolveUnitUnlocks` and `<UnitUnlockExpander>` under `<TrainingProgressLine>`, reading `unitUnlockSnapshot(state)` (`1f487a8`, exact match — zero mismatch) into a calm, collapsed-by-default `<details class="sc-unit-unlocks">` showing ready vs locked units with study requirements, hiding cleanly when `null` or `living_unit_unlocks` is `false`.
- **World relationship detail note (`hud/RealmRelationshipCard.tsx`):** Added `resolveRealmRelationshipDetail` reading `relationshipDetailSnapshot(state, realmId)` (`1f487a8`, exact match — zero mismatch) to render a quiet `.sc-rel-detail-note` showing `lastGift` recency and diplomatic suggestion under each realm card row, hiding cleanly when `null` or `living_relationship_detail` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/training-progress.css`, `hud/unit-unlocks.css`, and `hud/relationship-detail.css` only (no sim/server math, `theme.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips/tracks, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice23Presentation.test.tsx` (4 tests). Now: sim **838**, app **1705**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 23 (training progress, unit unlocks, relationship detail)

- **Training progress (`trainingProgressSnapshot(state)`):** `{ active: { id, name, ticksLeft, totalTicks } | null, queue: { id, name, count }[], note }` or null with no finished player Barracks (Yard room, `hallRoomBuilt(state, "yard")`). `id` is the training job id, `name` the unit name. Player jobs only, start order; active = head job when started and not done. `note`: `TRAINING_NOTE_IDLE` (no jobs), `TRAINING_NOTE_FULL` (at `trainingQueueCap`), else null.
- **Unit unlocks (`unitUnlockSnapshot(state)`):** `{ ready: { id, name }[], locked: { id, name, requires }[] }` or null with an empty roster. Roster = `listRosterUnitTypes`, split by `unitUnlocked` on a read copy, roster order, cap 4 each (`UNIT_UNLOCK_CAP`). `requires` = `Needs <study name>.` from `RESEARCH[*].unlocks` (fallback `UNIT_REQUIRES_FALLBACK`, never hit today; tested).
- **Relationship detail (`relationshipDetailSnapshot(state, realmId)`):** `{ opinion, stance, lastGift, suggestion }` or null for unknown realm / `player`. `opinion` = `opinionOfPlayerFromRealm`. `stance` = new exported `relationshipStanceWith` (the slice 14 summary rule; `realmRelationshipSummary` now calls the same helper, output unchanged). `lastGift` = `RELATIONSHIP_GIFT_RECENT` (newest `gift` input to the realm within `RELATIONSHIP_GIFT_RECENT_TICKS` = 600) / `RELATIONSHIP_GIFT_OLD` / null. `suggestion` = `RELATIONSHIP_SUGGEST_WAR` (war), `RELATIONSHIP_SUGGEST_CAP` (opinion 100), else below `RELATIONSHIP_WARM_OPINION` (50) `RELATIONSHIP_SUGGEST_GIFT` (gift affordable) or `RELATIONSHIP_SUGGEST_SAVE`, else null.
- **Switches:** `living_training_progress`, `living_unit_unlocks`, `living_relationship_detail` (false: null). All on.
- **Read-only:** training math (`training.ts`, `train.ts`), unlock rules (`unitUnlocked`, `cultureUnits.ts`), diplomacy and gift math (`diplomacy.ts`), balance tables untouched. No writes (tested).
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice23.test.ts` (16). Now: sim **838**, app **1701**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for job summary and staffing pressure (Slice 22)

- **People panel job-summary expander (`hud/JobSummaryExpander.tsx`, `PeoplePanel.tsx`):** Added `resolveJobSummary` and `<JobSummaryExpander>` directly under `<h3>People</h3>`, reading `jobSummarySnapshot(state)` (`6fb1b6b`, exact match — zero mismatch) into a calm, collapsed-by-default `<details class="sc-job-summary">` showing idle count, per-job worker counts, and up to 3 building locations when expanded, hiding cleanly when `null` or `living_job_summary` is `false`.
- **Kingdom staffing-pressure line (`hud/StaffingPressureLine.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveStaffingPressure` and `<StaffingPressureLine>` directly under `<DecreeEffectSummaryLine>`, reading `staffingPressureSnapshot(state)` (`6fb1b6b`, exact match — zero mismatch) to show empty-work / idle-villager counts and fixed guidance, hiding cleanly when balanced (`null`) or `living_staffing_pressure` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/job-summary.css` and `hud/staffing-pressure.css` only (no sim/server math, `theme.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice22Presentation.test.tsx` (3 tests). Now: sim **822**, app **1701**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 22 (job summary, staffing pressure)

- **Job summary (`jobSummarySnapshot(state)`):** `{ idle, byJob: { id, name, count, buildings: { id, name, x, y }[] }[] }` or null with no player citizens. `idle` = player citizens with job `unassigned`. `byJob` = real jobs in `CITIZEN_JOBS` order (`unassigned` excluded) with at least one worker or one finished player work, so its length never exceeds the 6 real jobs. `name` from `CITIZEN_JOBS`. `buildings` = finished player works whose `jobForBuildingType` is that job, board order, cap 3 (`JOB_SUMMARY_BUILDING_CAP`), building name from `getBuildingType`.
- **Staffing pressure (`staffingPressureSnapshot(state)`):** `{ emptyBuildings, idleVillagers, note }` or null when both are 0. `emptyBuildings` = `emptyStaffWorks(state).length` (same rule as the existing staff hint: finished player works with a trade and no matching worker on the tile; keep, walls, gate, cottage, house, watchtower skipped). `idleVillagers` = player `unassigned` citizens. `note`: `STAFFING_NOTE_ASSIGN` (both), `STAFFING_NOTE_SHORT` (empty works only), `STAFFING_NOTE_SPARE` (idle only).
- **Switches:** `living_job_summary`, `living_staffing_pressure` (false: null). Both on.
- **Read-only:** assignment rules (`tryAssignCitizen`, `hireCitizenForBuilding`), citizen and staff math (`staffBonus`), housing, balance tables untouched. No writes (tested).
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice22.test.ts` (13). Now: sim **822**, app **1698**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Docs hygiene + shared inspect tile names

- **HANDOFF:** current tip recorded as `59961f3`; new "Current status" summary under Live; every `wave/*` / `bakeoff/*` entry that said "not merged" now says "merged, live" (all 28 checked with `git merge-base --is-ancestor`); test counts updated to sim **809**, app **1698**, server **158**.
- **Obsidian vault:** `00 Home`, `01 Timeline`, `02 Systems`, `03 Roadmap`, `05 Patch notes`, `06 Invariants` refreshed for Living Realm slices 1–21.
- **`ProvinceInspect.tsx`:** drops its local `NODE` map and reads `INSPECT_NODE_NAMES` from `@second-crown/sim` (the table `inspectDetailSnapshot` uses). Same strings, no visible change. No `packages/sim`, `server/` or game math changes.

## 2026-11-27 — Living presentation for decree-effect summaries and inspect detail (Slice 21)

- **Court decree-effect summary line (`hud/DecreeEffectSummaryLine.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveDecreeEffectSummary` and `<DecreeEffectSummaryLine>` directly under `<CourtDetailLine>`, reading `decreeEffectSummarySnapshot(state)` (`7e4d28b`, exact match — zero mismatch) to list running decrees' plain-word effects and next affordable/save decree suggestions, hiding cleanly when `null` or `living_decree_effects` is `false`.
- **Inspect detail section (`hud/InspectDetailSection.tsx`, `ProvinceInspect.tsx`):** Added `resolveInspectDetail` and `<InspectDetailSection>` inside `ProvinceInspect` (strictly gated on `seen` to preserve fog secrecy), reading `inspectDetailSnapshot(state, provinceId)` (`7e4d28b`, exact match — zero mismatch) to show gather-node stock (`have/max` + thin bar), nearby outposts within 2 steps, inbound marches with ETA, and up to 3 notes cleanly without crowding the existing card.
- **Unchanged invariants & accessibility:** Dedicated `hud/decree-effect-summary.css` and `hud/inspect-detail.css` only (no sim/server math, `theme.css`, `inspect-card.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips/stock bars, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice21Presentation.test.tsx` (3 tests). Now: sim **809**, app **1698**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living presentation for research progress, study previews, and academy feedback (Slice 20)

- **Research progress detail bar (`hud/ResearchProgressDetailBar.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveResearchProgressDetail` and `<ResearchProgressDetailBar>` under `<ResearchProgressLine>`, reading `researchProgressDetailSnapshot(state)` (`36af5fb`, exact match — zero mismatch) to render a thin progress strip, whole-percent note, and `~Ns` countdown while a study is open, hiding cleanly when `null` or `living_research_progress` is `false`.
- **Optional study-effect previews (`hud/ResearchDetailExpander.tsx`):** Added `resolveStudyEffectPreview` reading `studyEffectPreviewSnapshot(state, studyId)` (`36af5fb`, exact match — zero mismatch) to display calm optional outcome summaries on each collapsed `Next unlocks` entry (plus `title` hover text), hiding previews when `living_study_preview` is `false`.
- **Academy feedback sub-line (`hud/AcademyFeedbackLine.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveAcademyFeedback` and `<AcademyFeedbackLine>` under `<ResearchProgressLine>`, reading `academyFeedbackSnapshot(state)` (`36af5fb`, exact match — zero mismatch) to show `building` / `staffed` / `bonus active` / `idle` state and guidance note, hiding cleanly when `null` or `living_academy_feedback` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/research-progress-detail.css`, `hud/study-effect-preview.css`, and `hud/academy-feedback.css` only (no sim/server math, `theme.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips/tracks, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice20Presentation.test.tsx` (4 tests). Now: sim **787**, app **1695**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 21 (decree effects, inspect detail)

- **Decree effects (`decreeEffectSummarySnapshot(state)`):** `{ active: { id, name, effect }[], openSlots, suggestion }` or null with no court (no player character). Same active scan as `courtDetailSnapshot` (DECREES order, capped at `DECREES.length`). `effect` comes from the fixed `DECREE_EFFECTS` table: muster "Training costs 10% less", rite "+3 production", envoys "Gifts earn +6 opinion"; tests pin each to `trainCostMultiplier`, `productionBonus`, `giftBonusOpinion`. `suggestion`: the `DECREE_SUGGESTIONS` line for the first open decree the player can afford (DECREES order), `DECREE_SUGGEST_SAVE` when slots are open but none is affordable, null when every decree is in force.
- **Inspect detail (`inspectDetailSnapshot(state, provinceId)`):** `{ id, name, terrain, stock, outposts, marches, notes }` or null for an unknown id. `name` = `settlementName` on the home hold, else `INSPECT_NODE_NAMES[node]` (same words as the inspect card). `terrain` = raw terrain id. `stock` = `{ resource, have, max }` from `GATHER_NODES` / `nodeStock` / `nodeStockMax` on gather nodes, else null. `outposts` = `listOutposts` tiles of any realm on or within `BOARD_NEARBY_RADIUS` (2) of the tile, board order, cap 3, `BoardFeedbackProvince` shape. `marches` = marches of any realm heading to the tile as `{ id, kind, eta }` (eta in ticks, never negative), soonest first then id, cap 3. `notes`: fixed lines in priority order, cap 3: home / your outpost / rival-held (one of the three), hostile camp, foreign column inbound, crew gathering, picked clean. Fog is not applied (the app already gates unseen tiles).
- **Switches:** `living_decree_effects`, `living_inspect_detail` (false: null). Both on.
- **Read-only:** decree costs, lengths and math; pathfinding; inspect rules; fog; balance tables untouched. No lazy flag writes (tested).
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice21.test.ts` (22). Now: sim **809**, app **1695**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living Realm slice 20 (research progress, study-effect previews, academy feedback)

- **Research progress (`researchProgressDetailSnapshot(state)`):** `{ activeId, name, percent, ticksLeft, totalTicks }` or null when nothing is being studied. Same open-study scan as `researchProgressSnapshot` (ticksLeft / totalTicks identical to its `active`); `percent` = floor((total - left) / total * 100), clamped 0-100.
- **Study-effect preview (`studyEffectPreviewSnapshot(state, studyId)`):** `{ id, name, effects: string[] }` or null for an unknown id. `effects` comes from the fixed `STUDY_EFFECTS` table in `content/livingRealm.ts`, 1-3 lines per study (`STUDY_EFFECT_CAP`). Every line mirrors live code: yield % (`researchYield`), defense (`masonryWallBonus`), storage (`storageCap`), march columns (`maxMarches`), vision, scouting discount, training discount, and unit unlocks (`unitUnlocked`, unit display names). Tests pin each number to its helper. Independent of what is known.
- **Academy feedback (`academyFeedbackSnapshot(state)`):** `{ built, staffed, bonusActive, note }` or null when the player has no Academy (finished or underway). `bonusActive` = `academyReady`, the rule `researchDuration` already uses (now exported, unchanged). `staffed` = a finished player Academy with `staffBonus > 1`; the Academy has no citizen job, so it reads false today. `note`: `ACADEMY_NOTE_BUILDING` (not finished), `ACADEMY_NOTE_IDLE` (finished, lectern free), `ACADEMY_NOTE_EARLY` (open study started at full table length while the bonus is on), else null.
- **Switches:** `living_research_progress`, `living_study_preview`, `living_academy_feedback` (false: null). All on.
- **Read-only:** research table, pacing, costs, gates; Academy 20% math; staffing; balance tables untouched.
- **Playtest:** one line.
- **Tests:** new `systems/livingSlice20.test.ts` (20). Now: sim **787**, app **1691**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for research, court, and board interaction detail (Slice 19)

- **Research next-unlocks expander (`hud/ResearchDetailExpander.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveResearchDetail` and `<ResearchDetailExpander>` directly under `<ResearchProgressLine>`, reading `researchDetailSnapshot(state)` (`f60fbcd`, exact match — zero mismatch) into a calm, collapsed-by-default `<details class="sc-research-detail">` (`Next unlocks (N)`) showing ready vs missing-gate notes and hiding cleanly when empty or `living_research_detail` is `false`.
- **Court decree detail line (`hud/CourtDetailLine.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveCourtDetail` and `<CourtDetailLine>` directly under `<CourtStatusLine>`, reading `courtDetailSnapshot(state)` (`f60fbcd`, exact match — zero mismatch) to show running decrees with `~Ns (Tt)` countdowns and fixed royal guidance, hiding cleanly when `null` or `living_court_detail` is `false`.
- **Board nearby-friendly mark (`hud/BoardInteractionDetailOverlay.tsx`, `hud/BoardFeedbackLayer.tsx`):** Added `resolveBoardNearbyFriendly` and non-blocking `<BoardNearbyFriendlyMark>` inside `<BoardFeedbackLayer>`, reading `boardInteractionDetailSnapshot(state, view)` (`f60fbcd`, exact match — zero mismatch) to show a quiet `Near: ...` pill beneath a selected province when friendly realms hold tiles within 2 steps, hiding when unselected, empty, or `living_board_detail` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/research-detail.css`, `hud/court-detail.css`, and `hud/board-interaction-detail.css` only (no sim/server math, `theme.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips/overlay elements, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice19Presentation.test.tsx` (4 tests). Now: sim **767**, app **1691**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 19 (research, court, and board interaction detail)

- **Research detail (`researchDetailSnapshot(state)`):** `{ active, completed, nextUnlocks }` or null. `active` = same as `researchProgressSnapshot.active`. `completed` = `{ id, name }[]` of known studies in table order. `nextUnlocks` = `{ id, name, requires }[]`: unknown, not-open studies missing at most one gate (Keep level, prerequisite study, one of its buildings; cost ignored). `requires` lists the missing gates in plain words (`"Keep II"`, `"Husbandry"`, `"Farm or Granary or Academy"`), empty when it could start now. Fewest gaps first, ties in table order, cap 3 (`RESEARCH_NEXT_UNLOCKS_CAP`).
- **Court detail (`courtDetailSnapshot(state)`):** `{ active: { id, name, ticksLeft }[], openSlots, guidance }`, or null with no player character. `active` in DECREES order. `guidance` = `COURT_GUIDANCE_IDLE` ("No decree in force. One can be sworn.") with none running, `COURT_GUIDANCE_FULL` ("Every decree is in force.") with all running, else null.
- **Board interaction detail (`boardInteractionDetailSnapshot(state, view?)`):** `{ selected, lastInspected, pendingMarch, nearbyFriendly }`. The first three read exactly like `boardFeedbackSnapshot` (shared core). `nearbyFriendly` = ids of friendly realms (the `friendlyPresenceSnapshot` rule: pact or running peace lock, not at war) holding a province within 2 steps (Manhattan, `BOARD_NEARBY_RADIUS`) of the selected province, `state.realms` order, cap 3 (`BOARD_NEARBY_FRIENDLY_CAP`). Empty with no selection.
- **Switches:** `living_research_detail`, `living_court_detail`, `living_board_detail` (false: null). All on. Independent of the slice 16 switches.
- **Read-only:** research pacing/costs/gates, decree math, presence and pathfinding untouched. `friendlyPresenceSnapshot` and `boardFeedbackSnapshot` refactored onto shared helpers; results unchanged (slice 13/16 tests pass as before).
- **Playtest:** one line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice19.test.ts` (21). Now: sim **767**, app **1687**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for yield breakdown and storage pressure detail (Slice 18)

- **Yield breakdown expander (`hud/EconomyYieldBreakdown.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveEconomyYieldBreakdown` and `<EconomyYieldBreakdown>` directly under `<EconomyYieldsLine>`, reading `economyYieldBreakdownSnapshot(state)` (`ac170e0`, exact match — zero mismatch) into a calm, collapsed-by-default `<details class="sc-yield-breakdown">` (`Breakdown (N)`) showing top sources per resource when opened and hiding cleanly when all lists are empty or `living_yield_breakdown` is `false`.
- **Storage pressure detail sub-line (`hud/StoragePressureDetailLine.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveStoragePressureDetail` and `<StoragePressureDetailLine>` directly under `<EconomyPressureLine>`, reading `storagePressureDetailSnapshot(state)` (`ac170e0`, exact match — zero mismatch) to show percent full and status (`low` / `ample` / `full`) for non-`ok` stores only, hiding with zero clutter when all stores are `ok` or `living_storage_detail` is `false`.
- **Unchanged invariants & accessibility:** Dedicated `hud/economy-yield-breakdown.css` and `hud/storage-pressure-detail.css` only (no sim/server math, `theme.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice18Presentation.test.tsx` (5 tests). Now: sim **746**, app **1687**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 18 (yield breakdown, storage pressure detail)

- **Yield breakdown (`economyYieldBreakdownSnapshot(state)`):** `{ food, wood, stone, gold }`, each a list of `{ id, name, perSec }`. Sources: finished buildings grouped by type (`id` = type id, `name` = building name), `trade_routes` ("Trade routes"), `outpost_tithe` ("Outpost tithe"), `labor` ("Labor"). Only sources with `perSec > 0`; highest first, ties by id; at most 4 per resource (`YIELD_BREAKDOWN_CAP`). Gross income: army upkeep is not a source, so food sources sum to `foodPerSec + foodUpkeep`; wood/stone/gold sum to their `economyYieldsSnapshot` rate (when no more than 4 sources).
- **Storage pressure detail (`storagePressureDetailSnapshot(state)`):** `{ resource, percentFull, netPerSec, status }[]` for food, wood, stone, gold. `percentFull` = stores / cap × 100 (100 with cap 0). `netPerSec` = the same net as `economyYieldsSnapshot`. `status` = the same low/ok/high as `economyPressureSnapshot` (one shared helper now).
- **Switches:** `living_yield_breakdown` (false: four empty lists), `living_storage_detail` (false: `[]`). Both on.
- **Read-only:** yield, upkeep and storage formulas untouched. `economyPressureSnapshot` refactored onto the shared fill/level helpers; results unchanged (slice 16/17 tests pass as before).
- **Playtest:** one line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice18.test.ts` (12). Now: sim **746**, app **1682**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for last-inspected tracking, relationship history, and economy yields (Slice 17)

- **Board last-inspected tracking (`game/useGameEngine.ts`, `AppShell.tsx`):** Added `lastInspectedProvinceId` state (via pure `nextLastInspected`) and passed `lastInspectedId` into `<BoardLiving>`, lighting up the non-blocking dashed `.sc-fb-inspected-rim` on `<BoardFeedbackLayer>`.
- **Relationship history expander (`hud/RealmRelationshipCard.tsx`):** Added `listRealmRelationshipHistory` reading `relationshipHistorySnapshot(state, realmId)` (`5178dc8`, exact match — zero mismatch) into a calm, collapsed-by-default `<details class="sc-rel-history">` (`Recent (N)`) showing kind, record text, and tick under each row with history.
- **Economy yields sub-line (`hud/EconomyYieldsLine.tsx`, `tabs/KingdomTab.tsx`):** Added `resolveEconomyYields`, `formatEconomyYieldEntries`, and `<EconomyYieldsLine>` directly under `<EconomyPressureLine>`, reading `economyYieldsSnapshot(state)` (exact match — zero mismatch) to show non-zero per-second net rates and army food upkeep while hiding cleanly when all rates are zero.
- **Unchanged invariants & accessibility:** Dedicated `hud/relationship-history.css` and `hud/economy-yields-status.css` only (no sim math, `theme.css`, `board-living.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` edits); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingSlice17Presentation.test.tsx` (4 tests). Now: sim **734**, app **1682**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 17 (relationship history, economy yields, last-inspected)

- **Relationship history (`relationshipHistorySnapshot(state, realmId, atTick?)`):** `{ tick, kind, text }[]`, newest first, at most 4 (`RELATIONSHIP_HISTORY_CAP`). Same kinds and sources as the summary's `lastInteraction` (whisper, reply, trade, war started, war ended, peace made, pact made). `text` is the record's own text for culture news and world-log caravans; wars carry no text, so a fixed line names the realm (`War with X began.` / `War with X ended.` / `Peace made with X.` / `Rode to war beside X.`). Same-tick ties use the `lastInteraction` rank, so entry 0's kind always equals the summary row's `lastInteraction`. Empty for the player, an unknown realm, or no records. Nothing invented.
- **Economy yields (`economyYieldsSnapshot(state)`):** `{ foodPerSec, woodPerSec, stonePerSec, goldPerSec, foodUpkeep }`, numbers per second. These are the exact nets the pressure line judges by (now one shared helper): building income, with `foodPerSec` already net of army upkeep; gross food = `foodPerSec + foodUpkeep`.
- **Last inspected:** no sim change. `boardFeedbackSnapshot(state, view?)` already takes `{ lastInspectedProvinceId }`; the app will track `lastInspectedId` and pass it (`BoardLiving` already accepts the prop; `AppShell` does not pass it yet).
- **Switches:** `living_relationship_history` (false: `[]`), `living_economy_yields` (false: null). Both on.
- **Read-only:** yield, upkeep, storage, diplomacy and war formulas untouched. `lastInteraction` refactored to read the head of the same history list; results unchanged (slice 14 tests pass as before).
- **Playtest:** one line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice17.test.ts` (17). Now: sim **734**, app **1678**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for system status snapshots (Slice 16)

- **Economy pressure (`hud/EconomyPressureLine.tsx`, `tabs/KingdomTab.tsx`):** Reads `economyPressureSnapshot(state)` (`43aa10e`, exact match — zero mismatch) to show calm high/low/full-store pips above the Kingdom pace strip, hiding cleanly when all four pressures are `ok`, `bareFood` is `false`, and `fullStores` is empty.
- **Research progress & court status (`hud/ResearchProgressLine.tsx`, `hud/CourtStatusLine.tsx`, `tabs/KingdomTab.tsx`):** Reads `researchProgressSnapshot(state)` and `courtStatusSnapshot(state)` (exact match — zero mismatch) to display compact status lines for active/next study (`completedCount`, progress bar) and active/open court decrees (`lastDecree`).
- **Board feedback (`hud/BoardFeedbackLayer.tsx`, `BoardLiving.tsx`):** Reads `boardFeedbackSnapshot(state, view)` (exact match — zero mismatch) to render non-blocking (`pointer-events: none !important;`) selection/last-inspected diamonds and pending march ETA trail.
- **Unchanged invariants & accessibility:** Dedicated CSS files `hud/economy-pressure-status.css`, `hud/research-court-status.css`, and `hud/board-feedback-status.css` only (no sim math, `theme.css`, `board-living.css`, earlier CSS files, `packages/sim`, `packages/render`, or `server/` changes); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/SystemStatusSnapshots.test.tsx` (5 tests). Now: sim **717**, app **1678**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 16 (system status snapshots)

- **Economy (`economyPressureSnapshot(state)`):** `{ foodPressure, woodPressure, stonePressure, goldPressure, fullStores, bareFood }`. Each pressure is `"low" | "ok" | "high"`: high = under 25% of cap with net per second ≤ 0 (food: also whenever the larder is bare); low = at or over 75% of cap with net ≥ 0; ok otherwise. Net = `computeIncomePerSecond`, minus army upkeep for food. `fullStores` = resource ids from `storageHint.fullStores`. `bareFood` = new `isBareFood`, same rule as render's `isFoodStoresEmptyOrLow` (food ≤ max(5, 50 ticks of upkeep)).
- **Research (`researchProgressSnapshot(state)`):** `{ active, completedCount, nextAvailable }`. active = `{ id, name, ticksLeft, totalTicks }` or null. nextAvailable = name of the first study in table order the player could start (Keep level, prerequisite, one needed building; cost and the one-study lock ignored), or null.
- **Court (`courtStatusSnapshot(state)`):** `{ activeDecrees, openSlots, lastDecree }`; null when the player has no character. openSlots = decrees not running (one of each at a time). lastDecree = `{ id, name, startedTick, active }` from the stored end tick, or null.
- **Board (`boardFeedbackSnapshot(state, view?)`):** `{ selectedProvince, lastInspected, pendingMarch }`. Selection is app state, so the app passes `{ selectedProvinceId, lastInspectedProvinceId }`; unknown or missing ids give null. pendingMarch = the player's column on the road (`activePlayerMarch`) with `arrivesInTicks`, or null.
- **Switches:** `living_economy_status`, `living_research_status`, `living_court_status`, `living_board_feedback` (all on). `false`: that snapshot returns null.
- **Read-only:** yields, trade, caps, research pacing, decree math, selection and pathfinding untouched. Snapshots never write state (lazy research flag writes go to a throwaway flags copy).
- **Playtest:** one line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice16.test.ts` (20). Now: sim **717**, app **1673**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for board friendly routes (Slice 15)

- **Board friendly routes (`hud/BoardFriendlyRoutes.tsx`, `BoardLiving.tsx`):** Added `listBoardFriendlyRoutes` and `<BoardFriendlyRoutes>` right before `<BoardFriendlyPresence>`, reading `friendlyRoutesSnapshot(state)` (`4ff15ac`, exact match — zero mismatch). Renders non-blocking (`pointer-events: none !important;`), fog-respecting culture-kit gradient arcs between seen friendly holds trimmed away from hold pips/standards (`strength` `1` subtle peace arc, `2` medium pact/trade arc + waymarker, `3` stronger trade + pact arc with `.sc-froute-glow` and gold diamond waymarker; zero blood/gore).
- **Unchanged invariants & accessibility:** Dedicated `hud/friendly-routes.css` only (pathfinding/trade math, `theme.css`, `board-living.css`, `friendly-presence-standard.css`, `relationship-summary.css`, `column-marks.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/BoardFriendlyRoutes.test.tsx` (3 tests). Now: sim **697**, app **1673**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 15 (friendly routes)

- **Friendly routes (`friendlyRoutesSnapshot(state, atTick?)`):** `{ fromRealmId, toRealmId, kind, strength }[]` for pairs of friendly realms. Both ends must be listed in `friendlyPresenceSnapshot`; the player is never an end. Pairs go in presence order (`fromRealmId` is the earlier realm), capped at `FRIENDLY_ROUTES_CAP` (8).
- **Reason for a route:** the two are not at war with each other and at least one holds: `"trade"` (a caravan between them in culture news within `FRIENDLY_TRADE_WINDOW_TICKS`, or a gather crew of one on the other's province), `"pact"` (one end is the player's joined-war ally), `"peace"` (a running peace lock between them). kind is the first of trade, pact, peace.
- **Strength:** 1, +1 for active trade, +1 for a pact. So peace 1, pact or trade 2, trade + pact 3.
- **Switch:** `living_friendly_routes` (on). `false`: empty list. Also empty when `living_board_presence` is off (no ends).
- **Read-only:** trade, diplomacy, peace locks, pathfinding, gather and war math untouched. `friendlyPresenceSnapshot` unchanged.
- **Playtest:** one Living realm line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice15.test.ts` (18). Now: sim **697**, app **1670**, server **158** (1 skipped), app build clean.

## 2026-11-27 — Living presentation for World tab relationship summary card

- **World tab relationship card (`hud/RealmRelationshipCard.tsx`, `tabs/WorldTab.tsx`):** Added `listRealmRelationships` and `<RealmRelationshipCard>` directly under `Fold#world-culture-whispers`, reading `realmRelationshipSummary(state)` (`62fe177`, exact match — zero mismatch). Displays one compact row per known NPC realm (name, culture display name, stance pill `War`/`Pact`/`Peace`/`Neutral`, last interaction, and next possible action) and hides the entire section cleanly when the list is empty.
- **Unchanged invariants & accessibility:** Dedicated `hud/relationship-summary.css` only (diplomacy/war math, `CultureWhispersCard.tsx`, `theme.css`, `board-living.css`, `last-whisper-summary.css`, `friendly-presence-standard.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;` on pips, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/RealmRelationshipCard.test.tsx` (3 tests). Now: sim **679**, app **1670**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 14 (relationship summary)

- **Relationship summary (`realmRelationshipSummary(state, atTick?)`):** `{ realmId, name, culture, stance, lastInteraction, nextPossible }[]` for NPC realms the player knows (a seen hold in `fog_seen`, a non-neutral stance, or any interaction on record). `state.realms` order, capped at `RELATIONSHIP_SUMMARY_CAP` (8).
- **Stance:** `"war"` (active war between them), `"pact"` (ally of the player's active joined war), `"peace"` (running peace lock), else `"neutral"`. Pact and peace use the same definitions as `friendlyPresenceSnapshot`.
- **Last interaction (fixed strings or null):** newest of `"whisper"` (whisper to the player in culture news), `"reply"` (either way), `"trade"` (caravan with the player in the world log), `"war started"` / `"war ended"` / `"peace made"` (player war with the realm in `state.wars`; white peace = peace made), `"pact made"` (joined war with the realm as ally). Read from existing logs only; nothing new is recorded.
- **Next possible (fixed strings or null):** war `"can fight"` / `"fight locked"` (clash gate); else `"can reply"` (replyable whisper); peace `"peace locked"`; pact `"riding together"`; neutral `"can declare"` when the player has no active war, else null.
- **Switch:** `living_relationship_summary` (on). `false`: empty list.
- **Read-only:** diplomacy, peace locks, war declare / peace, trade, gather, combat and phase timing untouched. `friendlyPresenceSnapshot` output unchanged (its ally loop moved into a shared helper).
- **Playtest:** one Living realm line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice14.test.ts` (19). Now: sim **679**, app **1667**, server 158 (1 skipped), app build clean.

## 2026-11-27 — Living presentation for friendly board presence & column standard strength

- **Board friendly presence (`hud/BoardFriendlyPresence.tsx`, `BoardLiving.tsx`):** Added `listBoardFriendlyPresence` and `<BoardFriendlyPresence>` before `<BoardJoinedFormations>`, reading `friendlyPresenceSnapshot(state)` (`2181b07`, exact match — zero mismatch). Renders fog-respecting, non-blocking (`pointer-events: none !important;`) culture-kit marks beside friendly holds (`peace` calm halo pip, `pact` companion mini-standard, `trade` rotated diamond pip, plus gentle route arcs for `pact`/`trade` only; zero blood/gore).
- **Joined-war column standard strength (`hud/BoardColumnMarks.tsx`):** Reads `columnMarkSnapshot(state).standardStrength` (`1` / `2` / `3`, exact match — zero mismatch) to scale each column's upward mast, pennant, finial (`2`/`3`), and soft gold halo (`3`) cleanly without overlapping formations, column badges, or rank marks.
- **Unchanged invariants & accessibility:** Dedicated `hud/friendly-presence-standard.css` only (diplomacy/combat math, `theme.css`, `board-living.css`, `column-marks.css`, `column-ranks-whisper-hint.css`, `voice-rank-accents.css`, `realm-tag-ranks-note.css`, `last-whisper-summary.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/FriendlyPresenceStandard.test.tsx` (4 tests). Now: sim **660**, app **1667**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living presentation for last-whisper summary line (World tab)

- **World tab last-whisper summary (`hud/LastWhisperSummaryLine.tsx`, `tabs/WorldTab.tsx`):** Added `resolveLastWhisperSummary` and `<LastWhisperSummaryLine>` directly under `<NextWhisperHintLine>` inside `Fold#world-culture-whispers`. Reads `lastWhisperSummary(state)` (`ee1351d`, exact match — zero mismatch) to render a calm single-line pill `"Last whisper from <realm> (<culture>)"` (preferring realm + culture only rather than full body text), hiding when `lastWhisperSummary(state)` is `null`.
- **Unchanged invariants & accessibility:** Dedicated `hud/last-whisper-summary.css` only (`CultureWhispersCard.tsx`, sim reply tables, `theme.css`, `board-living.css`, `column-ranks-whisper-hint.css`, `voice-rank-accents.css`, `realm-tag-ranks-note.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens, `pointer-events: none !important;`, and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LastWhisperSummaryLine.test.tsx` (3 tests). Now: sim **643**, app **1663**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-27 — Living Realm slice 13 (friendly board presence, column standard strength)

- **Friendly presence (`friendlyPresenceSnapshot(state, atTick?)`):** `{ realmId, name, culture, kind }[]` with kind `"peace" | "pact" | "trade"`. Pact: the ally of the player's active joined war. Peace: a running `peace_*` lock with the player. Trade (overrides pact/peace for a realm already listed): a live gather crew of either side on the other's province, or a caravan with the player in the world log within `FRIENDLY_TRADE_WINDOW_TICKS` (600). Realms at war with the player never listed. `state.realms` order, capped at `FRIENDLY_PRESENCE_CAP` (6).
- **Standard strength:** `columnMarkSnapshot(state).standardStrength` 1 | 2 | 3 from the phase (`STANDARD_STRENGTH`: columns 1, skirmish 2, clash 3, aftermath 1), plus pure `standardStrength(phase)`.
- **Switch:** `living_board_presence` (on). `false`: empty presence, `standardStrength` 1.
- **Read-only:** diplomacy, peace locks, trade and gather math, combat, phase timing untouched.
- **Playtest:** one Living realm line. Balance tables unchanged.
- **Tests:** new `systems/livingSlice13.test.ts` (17); slice 8 shape test adds `standardStrength`. Now: sim **660**, app **1663**, server 158 (1 skipped), app build clean.

## 2026-11-26 — Living Realm slice 12 (player-only reply voice, last-whisper summary)

- **Player-only reply voice (`content/livingRealm.ts` `PLAYER_REPLIES`):** mist, glen, salt, fen and peak player reply lines rewritten in the same voiced style as the other cultures. Mist hushed and omen-reading ("Out of the fog, {to}"), glen cairn-sworn stone and echo ("Sworn on the cairn, kept like stone"), salt trader's fair weights and yard book ("Fair weight and true measure"), fen homely and wry ("Peat on the fire, kettle on the hook"), peak lookout's report ("From the high keep: your words sighted"). Still 4 fixed lines per culture.
- **Switch:** `living_player_only_voice` (`false` restores the slice 11 lines for these five; table kept as `PLAYER_REPLIES_NPC_ONLY`). `playerReplyLinesFor(culture, voiced = true, playerOnlyVoiced = true)`. `living_player_reply_voice` off still gives the full plain table. `replyToWhisper`, who can reply and the one-reply rule unchanged.
- **Last-whisper summary (`lastWhisperSummary(state)`):** `{ tick, fromRealmId, fromName, fromCulture, text } | null` for the newest whisper to the player still in culture news (cap 8). Read-only; whisper sending and storage unchanged.
- **Playtest:** one Living realm line ("Player-only reply voice updated"). Balance tables unchanged.
- **Tests:** new `systems/livingSlice12.test.ts` (13); slice 11 player-only assertion now checks `PLAYER_REPLIES_NPC_ONLY`. Now: sim **643**, app **1660**, app build clean.

## 2026-11-26 — Living presentation for whisper realm tag & richer column rank phase companion

- **World tab `from <realm> (<culture>)` tag (`hud/NextWhisperHintLine.tsx`):** Added `formatWhisperSenderTag` reading `nextWhisperHint(state).fromName` + `fromCulture` (`73c784c`, exact match — zero mismatch) to show `"Next whisper in ~Ns · from <realm> (<culture>)"`, falling back cleanly when either is `null` and keeping the full line hidden when `nextWhisperHint(state)` is `null`.
- **Richer board column unit ranks & `ranksNote` (`hud/BoardColumnRanks.tsx`):** Added subtle lead-bar bevels (`.sc-colrank-bevel`), heraldic trim pips (`.sc-colrank-pip`), and a quiet `.sc-colrank-note-phase` companion (`column`, `skirmish`, `clash`, `falling-back`, from `columnMarkSnapshot(state).ranksNote`, exact match — zero mismatch) beside `ranksLabel` inside `.sc-colrank-note` below `BoardColumnMarks` (`pointer-events: none !important;`, zero blood/gore, zero overlap).
- **Unchanged invariants & accessibility:** Dedicated `hud/realm-tag-ranks-note.css` only (`CultureWhispersCard.tsx`, sim line tables, hint math, `theme.css`, `board-living.css`, `column-marks.css`, `column-ranks-whisper-hint.css`, `voice-rank-accents.css`, `player-reply-formation.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/RealmTagRanksNote.test.tsx` (4 tests). Now: sim **630**, app **1660**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 11 (player reply voice, fromName contract, ranks note)

- **Player reply voice (`content/livingRealm.ts` `PLAYER_REPLIES`):** the five NPC cultures' player reply lines rewritten to match the whisper voice. Western formal ("By the steward's seal"), woodland kin ("Kin of {to}: the cedars carried your words"), desert host ("as a host must send"), steppe clipped ("Heard, {to}. Herd calm."), tide sailor ("One floats back on the ebb"). Mist, glen, salt, fen, peak unchanged. Still 4 lines per culture, fixed text. Previous table kept as `PLAYER_REPLIES_PLAIN`; `playerReplyLinesFor(culture, voiced = true)`.
- **Switch:** `living_player_reply_voice` (`false` restores `PLAYER_REPLIES_PLAIN`). `replyToWhisper`, `replyableWhispers` eligibility and the one-reply rule unchanged.
- **fromName contract (`nextWhisperHint`):** no code change. `fromName` is always the sender realm's display name when `fromRealmId` is set, null when it is null. Now tested.
- **Ranks note (`ColumnMark.ranksNote`, `ranksNote(phase)`, `RANKS_NOTE`):** columns "column", skirmish "skirmish", clash "clash", aftermath "falling-back". Read-only, from the existing phase; no combat or phase timing change.
- **Playtest:** one line in the Living realm section ("Player reply voice updated"). Report numbers and balance tables unchanged.
- **Tests:** new `systems/livingSlice11.test.ts` (12); slice 8 snapshot test expects `ranksNote`; app `PlayerReplyFormation.test.tsx` now HTML-escapes reply lines before matching. Now: sim **630**, app **1656**, app build clean.

## 2026-11-26 — Living presentation for whisper culture tag & stronger column rank visuals

- **World tab `from <culture>` tag (`hud/NextWhisperHintLine.tsx`):** Added `formatWhisperCultureTag` reading `nextWhisperHint(state).fromCulture` (`b868b24`, exact match — zero mismatch) and `getCulture(fromCulture).name` to show `"Next whisper in ~Ns · from <culture>"`, hiding only the `from` tag when `fromCulture` is `null` while keeping the whole line hidden when `nextWhisperHint(state)` is `null`.
- **Stronger board column unit ranks & `ranksLabel` (`hud/BoardColumnRanks.tsx`):** Added translucent backing plates (`.sc-colrank-plate`), clearer 1 / 2 / 3 rank bars (`.sc-colrank-mark.is-strong`), and a quiet `.sc-colrank-note` pill displaying `columnMarkSnapshot(state).ranksLabel` (`"one rank"`, `"two ranks"`, `"three ranks"`, exact match — zero mismatch) below `BoardColumnMarks` (`pointer-events: none !important;`, zero blood/gore).
- **Unchanged invariants & accessibility:** Dedicated `hud/voice-rank-accents.css` only (`CultureWhispersCard.tsx`, sim line tables, hint math, `theme.css`, `board-living.css`, `column-marks.css`, `column-ranks-whisper-hint.css`, `player-reply-formation.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/VoiceRankAccents.test.tsx` (3 tests). Now: sim **618**, app **1656**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 10 (culture voice, hint sender tag, rank note)

- **Culture voice (`content/livingRealm.ts` `WHISPERS`, `WHISPER_REPLIES`):** all five NPC cultures' whisper and NPC reply tables rewritten for a distinct voice. Western formal and oath-bound ("By seal and steward's hand"), woodland slow kin-speak with forest images, desert host's courtesy and proverbs ("a guest never drinks second"), steppe clipped with no greeting ("Grass long. Horses fat."), tide sailor's cant ("two cables off the point"). Still 4 lines per culture, fixed text. Previous tables kept as `WHISPERS_PLAIN` / `WHISPER_REPLIES_PLAIN`. `PLAYER_REPLIES` untouched.
- **Hint sender tag (`nextWhisperHint`):** now `{ tick, nextPulseTick, secondsApprox, fromRealmId, fromName, fromCulture } | null`. The sender is the NPC whose turn it is on `nextPulseTick`, by maybeWhisper's own pick. The three `from` fields are null when that sender has no listener as the state stands now (at war with or peace-locked against every realm); seconds stay.
- **Rank note (`ColumnMark.ranksLabel`, `ranksLabel(ranks)`, `RANKS_LABEL`):** 1 "one rank", 2 "two ranks", 3 "three ranks". Read-only, derived from `ranks` only.
- **Switch:** `living_culture_voice` (`false` restores the plain tables). Sender, listener, fair rotation, line-cycling formula, `WHISPER_PULSES`, whisper and reply counts unchanged (tested).
- **Playtest:** one line in the Living realm section ("Cultures with distinct voice"). Report numbers and balance tables unchanged.
- **Tests:** new `systems/livingSlice10.test.ts` (14); slice 8 snapshot test expects `ranksLabel`; slice 9 hint tests match the timing fields. Now: sim **618**, app **1653**, app build clean.

## 2026-11-26 — Living presentation for column unit ranks & next-whisper hint

- **Board column unit ranks (`hud/BoardColumnRanks.tsx`, `BoardLiving.tsx`):** Added `resolveBoardColumnRanks` and `<BoardColumnRanks>` inside `BoardLiving`, reading `columnMarkSnapshot(state).ranks` (`columnRanks`, `6193e06`, exact name match — zero mismatch). Draws 1, 2, or 3 calm horizontal culture-kit rank bars (`column`: 1, `skirmish-line`: 2, `clash-line`: 3, `falling-back`: 1) beside the opposing column standards (`pointer-events: none !important;`, zero blood/gore) without crowding `BoardJoinedFormations` or `BoardColumnMarks`.
- **World tab next-whisper hint (`hud/NextWhisperHintLine.tsx`, `tabs/WorldTab.tsx`):** Added `resolveNextWhisperHint` and `<NextWhisperHintLine>` above `CultureWhispersCard`, reading `nextWhisperHint(state)` (exact name match — zero mismatch) to display `Next whisper in ~Ns` and hide cleanly when `null`.
- **Unchanged invariants & accessibility:** Dedicated `hud/column-ranks-whisper-hint.css` only (`CultureWhispersCard.tsx`, sim line tables, `theme.css`, `board-living.css`, `column-marks.css`, `player-reply-formation.css`, `living-realm-ui.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/ColumnRanksWhisperHint.test.tsx` (4 tests). Now: sim **604**, app **1653**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living presentation for joined-war column marks

- **Joined-war board column marks (`hud/BoardColumnMarks.tsx`, `BoardLiving.tsx`):** Added `COLUMN_MARK_LABEL`, `resolveBoardColumnMark`, and `<BoardColumnMarks>` inside `BoardLiving`, reading `columnMarkSnapshot(state)` from `@second-crown/sim` (`d536270`, exact name match — zero mismatch). Renders opposing culture-kit column standards with trailing march rank dots (`28%` / `72%` between the holds) along a subtle dotted road and a compact phase mark badge (`Column`, `Skirmish line`, `Clash line`, `Falling back`) positioned distinctly from `BoardJoinedFormations` (`pointer-events: none !important;`, zero blood or gore).
- **Unchanged invariants & accessibility:** Dedicated `hud/column-marks.css` only (`CultureWhispersCard.tsx`, `WorldTab.tsx`, `theme.css`, `board-living.css`, `player-reply-formation.css`, `war-join-imagery.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/ColumnMarks.test.tsx` (3 tests). Now: sim **585**, app **1649**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 9 (whisper variety, column ranks, next-whisper hint)

- **Whisper variety (`livingRealm.ts maybeWhisper`, `whisperLineIndex`):** the line now follows the sender's own turn count (the same `turn` slice 8 uses for the listener). `line = (turn + floor(turn / n) + salt) % n`, n = lines in the culture table (4). Inside each block of n turns a sender says every line once, so two successive whispers from one NPC never share a line. Each new block starts one line later, so when a world has as many listeners as lines the same listener does not get the same line every cycle. Before, the line was `(round + salt) % n`, so in worlds with 4 NPCs a sender said one line forever and with 6 NPCs it alternated two (worlds have 4–6 NPCs by seed). Same senders, listeners, ticks and count (tested).
- **Column ranks (`columnRanks(phase)`, `COLUMN_RANKS`):** `columnMarkSnapshot` now carries `ranks: 1 | 2 | 3`: column 1, skirmish-line 2, clash-line 3, falling-back 1. Read-only; derived from the phase alone. No combat formula or phase timing change.
- **Next-whisper hint (`nextWhisperHint(state)`):** `{ tick, nextPulseTick, secondsApprox } | null`. `nextPulseTick` is the next whisper pulse strictly after `tick` (every 300 ticks); `secondsApprox = ceil((nextPulseTick - tick) / 10)`. Null when `living_whispers` is off or no NPC realm exists. A pulse is a chance: a sender at war with or peace-locked against everyone stays quiet.
- **Switch:** `living_whisper_variety` (`false` restores the old line picker exactly). Counter `flags.living_whisper_lines_seen` (bitmask), `distinctWhisperLines(state)`, `livingCounts().distinctWhisperLines`.
- **Playtest:** Living realm section adds `Distinct whisper lines seen: N.` (16 / 16). Nothing else in the report moved; balance tables unchanged.
- **Tests:** new `systems/livingSlice9.test.ts` (19); slice 8 snapshot test expects `ranks`; harness test expects the new line. Now: sim **604**, app **1649**, app build clean.

## 2026-11-26 — Living Realm slice 8 (fair whisper rotation, column-mark snapshot)

- **Fair whisper rotation (`livingRealm.ts maybeWhisper`):** the listener is now picked by the sender's own turn count instead of the global round. `turn = floor((round + seed) / npcs)` goes up by one each time a sender has the floor, and `to = listeners[(turn + salt) % listeners.length]`, so a sender walks its whole listener list, the player included. With no war or peace lock in the way, every NPC whispers to the player once every `npcs × listeners` rounds (6 realms: 75 pulses per NPC). Before, on 16 of seeds 1–40 the player never got a whisper (with 6 realms, `listeners = npcs`, so `(round + salt) % listeners` was fixed per sender). Same sender, same pulses, same war / peace-lock filter: the number of whispers is unchanged.
- **Column-mark snapshot (`columnMarkSnapshot(state, atTick?)`):** read-only `ColumnMark | null` for the player's joined war: `{ warId, joinedWarId, ours: { realmIds, names }, theirs: { realmIds, names }, phase, column, active }`. `column` maps `columns → column`, `skirmish → skirmish-line`, `clash → clash-line`, `aftermath → falling-back`. Newest active joined war, else the newest finished one still in its aftermath (`active: false`), else null. Built on `formationSnapshot`; no combat or phase timing change.
- **Switch:** `living_whisper_fair` (`false` restores the old picker exactly). Counter `flags.living_whispers_to_player`, `livingCounts().playerWhispers`.
- **Playtest:** Living realm section adds `Player whispers received: N.` (attentive 46 / low-touch 124). Whisper totals unchanged (252 / 660); correspondence replies 201 → 187 and 528 → 489 because more whispers now go to the player, who is never auto-replied for. Balance tables unchanged.
- **Tests:** new `systems/livingSlice8.test.ts` (15). Harness test expects the new line. Now: sim **585**, app **1646**, app build clean.

## 2026-11-26 — Living presentation for player whisper replies & joined-war formations

- **Culture whisper reply buttons (`hud/CultureWhispersCard.tsx`, `tabs/WorldTab.tsx`):** Added `listReplyableWhispers` reading `replyableWhispers(state)` and calling `replyToWhisper(st, whisperId, lineIndex)` (`42a7826` shipped `replyableWhispers` / `PLAYER_REPLIES` rather than `playerReplyLines`, `replyToWhisper` exact match). Shows 4 fixed culture reply buttons beneath any whisper the player can answer (zero chat box); once sent, the player's reply pairs directly beneath the whisper via `pairCultureCorrespondence`.
- **Joined-war board formations (`hud/BoardJoinedFormations.tsx`, `BoardLiving.tsx`):** Added `FORMATION_LABEL`, `listBoardJoinedFormations`, and `<BoardJoinedFormations>` reading `formationSnapshot(state)` (exact match, `pointer-events: none !important;`, zero blood/gore): renders opposing culture standards (player + ally vs foe), a calm geometric phase emblem, and a short formation pill (`Muster`, `Skirmish`, `Clash`, `Fall-back`).
- **Unchanged invariants & accessibility:** Dedicated `hud/player-reply-formation.css` only (`theme.css`, `living-realm-ui.css`, `correspondence-outcome.css`, `board-living.css`, `war-join-imagery.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/PlayerReplyFormation.test.tsx` (4 tests). Now: sim **570**, app **1646**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 7 (player reply, joined-war formation snapshot)

- **Player reply (`livingRealm.ts replyToWhisper(state, whisperId, lineIndex)`):** the player answers one whisper they received with one fixed line from their culture's new `PLAYER_REPLIES` table (4 lines × 10 cultures = 40 lines; unknown culture falls back to western). One reply per whisper. Appended to `flags.culture_news` with the NPC reply shape `{ tick, kind: "reply", fromRealmId: "player", toRealmId, text, replyTo }`. Refuses (null) when the switch is off, the whisper is unknown / not to the player / off the news list, already answered, the index is out of range, or the player is at war or peace-locked with the sender. Logs `reply_whisper` to `inputLog`. Never automatic.
- **List (`replyableWhispers(state, atTick?)`):** whispers the player may still answer, newest first, each with its reply lines filled in. Empty when the switch is off.
- **Formation snapshot (`formationSnapshot(state, atTick?)`):** read-only list of joined wars: `{ warId, joinedWarId, ours: { realmIds, names }, theirs: { realmIds, names }, phase, formation, active }`. `formation` maps `columns → muster`, `skirmish → skirmish`, `clash → clash`, `aftermath → fall-back`. Active joined wars, plus a finished one while its aftermath shows (`active: false`). No change to combat or phase timing.
- **Switch:** `living_player_reply` (`false` hides the list and refuses the action). Counter `flags.living_player_replies`, `livingCounts().playerReplies`.
- **Playtest:** one line in the Living realm section (doc and `playtest.report.ts`): player replies available. Balance tables unchanged.
- **Tests:** new `systems/livingSlice7.test.ts` (13: table size, switch, reply shape, one reply, no auto-reply, determinism, unknown / NPC whisper / bad index, war, peace lock both ways, empty snapshot, muster→skirmish→clash shape, fall-back then gone, read-only). Now: sim **570**, app **1642**, app build clean.

## 2026-11-26 — Living presentation for culture correspondence & joined-war outcomes

- **Culture correspondence pairs (`hud/CultureWhispersCard.tsx`):** Added `pairCultureCorrespondence` reading `@second-crown/sim`'s `getCultureNews(state)` (`b30ddb0` extended `CultureNews` with `id` / `replyTo` / `kind: "reply"` rather than `correspondenceNews`). Groups each whisper and its matching reply into a calm thread pair newest-first showing both realms' culture crests, names, tags, and text with zero chat input.
- **Joined-war outcomes (`hud/JoinedWarOutcomeCue.tsx`, `WarRoom.tsx`, `BoardLiving.tsx`):** Added `resolveLatestJoinedOutcome`, `resolveBoardJoinedOutcome`, `<JoinedWarOutcomeLine>` (War tab calm outcome badge + `JoinedWarOutcome.line` + optional settled NPC war note), and `<BoardJoinedOutcome>` (short-lived `WAR_AFTERMATH_TICKS` ribbon pill near the player hold, `pointer-events: none !important;`), reading `latestJoinedWarOutcome` (`joinedWarOutcome`, exact match).
- **Unchanged invariants & accessibility:** Dedicated `hud/correspondence-outcome.css` only (`theme.css`, `living-realm-ui.css`, `board-living.css`, `living-realm-board.css`, `war-join-imagery.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/CorrespondenceOutcome.test.tsx` (4 tests). Now: sim **557**, app **1642**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 6 (culture correspondence, joined-war outcome)

- **Correspondence (`livingRealm.ts tickCorrespondence`):** an NPC realm that receives a whisper replies once, `WHISPER_REPLY_DELAY_TICKS` = 300 ticks (30 s) later, with a fixed line from its culture's new `WHISPER_REPLIES` table (tick + realm salt, no RNG). Replies are culture-news items `{ tick, kind: "reply", fromRealmId, toRealmId, text, replyTo }`; whispers gain `id: "wh_<tick>"`. Queue in `flags.culture_pending_replies` (cap 8). Dropped, not retried, if the pair is at war or peace-locked when it falls due. Whispers now also skip peace-locked realms. Whispers to the player get no auto-reply.
- **Joined-war outcome (`joinedWarOutcome`, `latestJoinedWarOutcome`):** read-only result of a finished joined war: `heldField` (`player` / `foe` / null), `whitePeace`, the joined NPC war's own result, `playerTookNpcLossShare: false`, and a one-line summary. No change to how wars settle.
- **App:** `CultureWhispersCard` tags replies **Reply** (whisper colors, `living-realm-ui.css`). Outcome not shown yet.
- **Switch:** `living_correspondence` (`false` restores one-way whispers exactly). Counter `flags.living_replies_sent`, `livingCounts().replies`.
- **Playtest:** living section adds `Correspondence replies seen: N.` (attentive 201 / low-touch 528). Balance tables unchanged.
- **Tests:** new `systems/livingSlice6.test.ts` (15: switch on/off, delay, one reply, no player reply, real-play determinism, war drop, peace-lock drop, no whisper to peace-locked or warring realm, outcome null cases, full shape, foe win, white peace with NPC result, read-only). Harness test expects nine living lines. Now: sim **557**, app **1638**, app build clean.

## 2026-11-26 — Living presentation for joining NPC wars & board war imagery

- **War tab Join controls (`hud/JoinableWarsCard.tsx`, `WarRoom.tsx`):** Added `listJoinableNpcWars` and `<JoinableWarsCard>` calling `@second-crown/sim`'s `joinableWars` and `joinSide` (`5d54edb` shipped `joinableWars` where early planning noted `listJoinableWars`). Shows each joinable NPC-vs-NPC war with culture dots, phase badge, and one calm `Join <Realm>` button per side (`disabled` when peace-locked).
- **Board war imagery (`hud/BoardWarImagery.tsx`, `BoardLiving.tsx`):** Added `listBoardWarImagery` and `<BoardWarImagery>` reading `warImagerySnapshot(state)` (exact name match, `pointer-events: none !important;`, fog-respecting, capped at 4 wars, zero blood or gore): draws opposing culture-kit heraldic standards near the two holds (plus a small companion pennant for joined wars), a phase-styled front line + center crest, and a short calm banner pill.
- **Unchanged invariants & accessibility:** Dedicated `hud/war-join-imagery.css` only (`theme.css`, `board-living.css`, `living-realm-board.css`, `living-realm-ui.css`, `npc-board-clash.css`, `flag-contest-accents.css`, `war-loss-raid-accents.css`, `war-phase.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/WarJoinImagery.test.tsx` (4 tests). Now: sim **542**, app **1638**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living presentation for NPC war losses & home-raid timing

- **Aftermath & home-raid board overlays (`hud/BoardWarLossAndRaid.tsx`, `hud/war-loss-raid-accents.css`, `BoardLiving.tsx`):** Added `listBoardNpcWarLosses`, `resolveBoardHomeRaid`, and `<BoardWarLossAndRaid>` inside `BoardLiving` (`pointer-events: none !important;`):
  - **NPC war loss aftermath:** `@second-crown/sim` (`ec46828`) shipped `getNpcWarLosses` / `npcWarLossesFor` + `isNpcWar` + `warPhase` (`aftermath`) rather than `npcWarLossSnapshot`; while an NPC war remains in its short-lived `aftermath` phase, seen losing holds (both on white peace when losses apply) display a calm ash diamond hush, a dipped culture-kit standard, and an ash wisp (no blood or gore).
  - **Home-raid timing:** Reads `homeRaidSnapshot(state)` (exact match) to show a pulsing amber approach ring, curved trail, and chevron while a column is inbound on the player hold (prioritized over `cooldownUntil`), and a quiet dashed sage resting ring + rest mark during cooldown (`tick < cooldownUntil`).
- **Unchanged invariants & accessibility:** Dedicated `hud/war-loss-raid-accents.css` only (`theme.css`, `board-living.css`, `living-realm-board.css`, `npc-board-clash.css`, `flag-contest-accents.css`, `raid-payoff-accents.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/WarLossRaidAccents.test.tsx` (4 tests). Now: sim **521**, app **1634**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 5 (join an NPC war, war-imagery snapshot)

- **Join an NPC war (`livingRealm.ts joinSide`):** a player at peace can join one side of an active NPC-vs-NPC war. This opens a player war against the other side, sharing the NPC war's start tick (same phase clock). Phases, the Fight lock until the clash, and White Peace apply as for any player war. The NPC war still settles between the two NPC realms; NPC war losses still hit only them.
- **Refusals:** switch off, player already at war, war missing / ended / not NPC-vs-NPC, unknown side, or a peace lock with the realm the player would fight.
- **Joinable list (`joinableWars`):** `{ warId, attacker/defender ids and names, phase, startedTick, sides: { attacker, defender } }[]`.
- **War imagery (`warImagerySnapshot`):** for each non-siege war that is active or in its aftermath: both sides, phase id, `active`, `player`, `allyRealmId`, and a banner line (mustering / skirmishing / clashing / falling back). Read-only.
- **Shared type:** optional `WarInstance.joinedWarId`, `allyRealmId` (old saves load unchanged).
- **Switch:** `living_join_npc_war` (`false` hides the action). Counter `flags.living_npc_wars_joined`; input log type `join_npc_war`.
- **Playtest:** living section adds `Joinable wars seen: N.` (attentive 0 / low-touch 0; the bot never leaves its rival war). Balance tables unchanged.
- **Tests:** new `systems/livingSlice5.test.ts` (21: switch, list, both sides, peace locks, refuse at war / ended / unknown, phase clock, Fight lock and White Peace, determinism, NPC losses skip the player war, imagery phases, aftermath banners, joined banner, sieges left out, read-only). Harness test expects eight living lines. Now: sim **542**, app **1634**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-26 — Living Realm slice 4 (NPC war losses, home-raid timing)

- **NPC war losses (`livingRealm.ts settleNpcWars`, `applyNpcWarLoss`):** an NPC-vs-NPC war that settles at the clash now costs the loser (both sides on white peace) `NPC_WAR_LOSS_SHARE` = 12% of each unit stack, floored per stack, capped at `NPC_WAR_LOSS_CAP` = 20 units per side per war. The winner is still decided on power before losses. Aftermath line carries the count. Player wars unchanged.
- **Home-raid timing (`raidMarch.ts`):** one rival column on the hold at a time (`HOME_RAID_IN_FLIGHT` = 1), then `HOME_RAID_COOLDOWN_TICKS` = 750 (75 s) from its arrival tick. The existing launch gap and 500-tick raid pulse still apply. Raid strength and outcome unchanged.
- **Snapshot (`homeRaidSnapshot`):** `{ tick, limited, inbound | null, cooldownUntil | null, nextStartTick | null }`.
- **Switches:** `living_npc_war_losses`, `living_home_raid_cooldown`; `false` restores the old behaviour. Counters `livingCounts().npcWarLosses`, `.homeRaids`.
- **Playtest:** living section adds `NPC war losses applied: N units.` and `Home raids fired: N.` (attentive 1666 / 26, low-touch 4308 / 15). Raid tables and every balance table unchanged.
- **Tests:** new `systems/livingSlice4.test.ts` (19: share, cap, never empties, refuses player, loser-only, white peace both, determinism, off switches, player wars untouched, one-in-flight, cooldown, raid strength unchanged, snapshot shapes); progression harness test expects seven living lines. Now: sim **521**, app **1630**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-26 — Living presentation for contested flags

- **Contested flag board overlays (`hud/BoardFlagContests.tsx`, `hud/flag-contest-accents.css`, `BoardLiving.tsx`):** Added `listBoardFlagContests`, `listBoardFlagCooldowns`, and `<BoardFlagContests>` inside `BoardLiving`, reading `flagContestSnapshot(state)` from `@second-crown/sim` (`145c9e5`, exact name match — zero mismatch). Active contests render non-blocking (`pointer-events: none !important;`), fog-respecting diamond auras, calm pulsing rings, inner rims, and contesting-culture wax seals (`LIVING_CULTURE_PALETTE` via `resolveLivingCultureKit`); flags resting in post-contest cooldown render quiet dashed sage-slate rings (`active` takes precedence over `cooldown`).
- **Unchanged invariants & accessibility:** Dedicated `hud/flag-contest-accents.css` only (`theme.css`, `board-living.css`, `living-realm-board.css`, `npc-board-clash.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment chrome tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/FlagContestAccents.test.tsx` (4 tests). Now: sim **502**, app **1630**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 3 (flag contest timing, clash lock in the sim)

- **Flag contests (`systems/flagContest.ts`, `rival.ts maybeContestFlag`):** one contesting NPC column per player flag at a time (`FLAG_CONTEST_COLUMNS_PER_FLAG` = 1), then a cooldown of `FLAG_CONTEST_COOLDOWN_TICKS` = 500 ticks (50 s) from the column's arrival tick. Other realms target the next open flag in board order. Who and when only; the contest fight is unchanged.
- **Snapshot (`flagContestSnapshot`):** `{ tick, limited, contests[], cooldowns[] }`: which flags are under contest, by which realm, until when, and which are resting.
- **Clash lock in the action (`tryResolveWar`, `warFightOpen`):** an early Fight is refused in the sim, same rule as the War tab. Sieges are open. White Peace works in every phase.
- **Switch:** `living_flag_cooldown` (key `flagCooldown`); `false` restores unlimited contests. Counter `livingCounts().flagContests`.
- **Playtest:** living section adds `Flag contests fired: N.` (0 in both bot runs; the bot never plants flags). No balance table changed, no other number moved.
- **Tests:** new `systems/flagContest.test.ts` (12: one-column rule, next-flag spread, cooldown, prune, off switch, determinism, snapshot, action-level clash lock, white peace in every phase); progression harness test expects the fifth living line. No existing test relied on an early fight (the `combat.test.ts` cases fight a rival war already past its clash). Now: sim **502**, app **1626**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-26 — Living presentation for NPC board activity & clash lock

- **NPC board overlays (`hud/BoardNpcActivity.tsx`, `hud/npc-board-clash.css`, `BoardLiving.tsx`):** Added pure `listBoardNpcAccents` and `<BoardNpcActivity>` inside `BoardLiving`, reading `npcBoardSnapshot(state)` (`kind: "claim" | "camp" | "gather"`, `phase: "planted" | "marching" | "outbound" | "gathering" | "returning"`, matching the shipped snapshot directly) and tinting each overlay via `resolveLivingCultureKit` (`pointer-events: none !important;`, fog-gated, capped at 6 per kind). Claims show diamond boundary banners; camp marches show drifted dashed trails + column chevrons; gatherers show harvest-bobbing crews and transit paths.
- **War tab calm clash lock (`WarRoom.tsx`, `hud/npc-board-clash.css`):** Added `.sc-fight-btn.is-clash-locked` on Fight while `activeWar && !fightOpen` and styled `.sc-fight-locked` (`data-clash-lock="waiting"`) with a soft `Waiting for clash` badge and breathing dot beside `FIGHT_LOCKED_LINE`, keeping `White Peace` visible and open.
- **Unchanged invariants & accessibility:** Dedicated `hud/npc-board-clash.css` only (`theme.css`, `board-living.css`, `war-phase.css`, `living-realm-board.css`, `living-realm-ui.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/NpcBoardClash.test.tsx` (4 tests). Now: sim **490**, app **1626**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-26 — Living Realm slice 2 (NPC board activity, clash lock)

- **NPC board activity (`systems/npcBoard.ts`):** `maybeNpcClaim`, `maybeNpcCampMarch`, `maybeNpcGatherCrew` replace the dead `rival.ts` gates (`(tick + salt) % 200|300` never matched a pulse tick). Pulse cadence `(pulse + realmSalt) % N === 0`: claims every 4 pulses (cap 3 markers per realm, open `none` tiles only), camp marches every 6 (free camps, existing NPC column; skipped if the column would still be out at the next 500-tick raid pulse), crews every 3 (one per realm, never two crews on one node).
- **Player ring rule (`pickNpcTarget`):** Manhattan <= 2 from the player's hold is off-limits before tick 3000; afterwards outside-ring targets always win and the ring is used only when nothing outside is left. Player-held tiles are never targets. Nearest to the NPC's hold, ties by board order.
- **Snapshot (`npcBoardSnapshot`, `npcBoardActivityAt`):** read-only list of NPC claims (shown 300 ticks), camp marches and crews with realm, kind, phase, tile and timing.
- **Fix:** `tryMarch` / `tryMarchWith` / `enqueueMarch` and scout columns counted all realms' gather crews against the player's march slots; now only the player's (`playerGatherCount`).
- **Clash lock (`WarRoom.tsx`, `playerFightOpen`):** Fight is disabled until the main clash with one line, "The lines have not closed."; White Peace stays available in every phase.
- **Switches:** `living_npc_claim`, `living_npc_camp`, `living_npc_gather` (`setLivingSwitch` keys `npcClaim` / `npcCamp` / `npcGather`). Counters in `livingCounts`.
- **Playtest:** living section of `docs/PLAYTEST.md` records whether NPCs claimed, marched on camps and gathered. Progression and raid numbers unchanged.
- **Tests:** `systems/npcBoard.test.ts` (22), app `hud/FightLock.test.tsx` (3); `gather.test.ts` and one `livingRealm.test.ts` case turn the new behaviours off where they test something else; progression harness test checks the new line. Now: sim **490**, app **1622**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-25 — Living presentation for Living Realm (slice 1)

- **Board workers, unit tasks & culture palettes (`hud/BoardLivingRealm.tsx`, `hud/living-realm-board.css`, `BoardLiving.tsx`):** Added `listBoardWorkerFigures`, `listBoardUnitTasks`, `resolveLivingCultureKit` (`western`, `woodland`/Cedar, `desert`/Sand, `steppe`, `tide`/Islands, `iron`/Iron March with player-kit fallback), and `<BoardLivingRealm>` inside `BoardLiving`. Reads `workerSnapshot` and `unitActivity` to draw seated `idle` figures vs animated `farm`/`quarry`/`yard`/`march` working figures at posted buildings and seen gather nodes, plus active march/return/garrison/scout task chevrons (strictly `pointer-events: none !important;`).
- **War phase arcs & strip accents (`BoardLivingRealm.tsx`, `hud/WarPhaseLine.tsx`, `hud/living-realm-ui.css`):** Added `listBoardWarPhaseArcs` and quiet `WarPhaseLine` phase stripes/pips for every shipped sim phase ID (`columns`, `skirmish`, `clash`, `aftermath`; note the sim named `"columns"` / `"Columns forming"` rather than `"forming"`).
- **Culture whispers card & caravan trails (`hud/CultureWhispersCard.tsx`, `tabs/WorldTab.tsx`, `BoardLivingRealm.tsx`):** Added read-only `<CultureWhispersCard>` (zero chat input) inside `WorldTab` (`Fold#world-culture-whispers`) displaying `getCultureNews` entries with `<CultureCrestPip>` seals and `Whisper`/`Caravan` tags, plus `listBoardCaravanTrails` drawing green-gold board trails across hold provinces for caravans within 600 ticks (`CARAVAN_BOARD_WINDOW_TICKS`).
- **Unchanged invariants & accessibility:** Dedicated `living-realm-board.css` and `living-realm-ui.css` only (`theme.css`, `board-living.css`, `war-phase.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/LivingRealmAccents.test.tsx` (7 tests). Now: sim **468**, app **1619**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Living Realm wave, first slice (NPC caravans, whispers, NPC wars, war phases, board snapshot)

- **NPC caravans (`systems/livingRealm.ts` `maybeNpcTrade`):** the old `maybeTrade` never fired (salt gate needed `salt % 100 === 0`). Now pulse-based: each NPC realm sends a caravan every `NPC_TRADE_PULSES` (3) pulses, staggered by realm salt. NPC-to-NPC caravans go to culture news; a caravan to the player needs a market (same gate as the Market) and pays the existing +1 gold via `addCapped`. Skipped while at war or peace-locked with the partner.
- **Realm whispers (`maybeWhisper`, `content/livingRealm.ts` `WHISPERS`):** one 1-2 sentence line every 3 pulses from an NPC realm's culture table (western/woodland/desert/steppe/tide) to a realm it is not at war with. Stored in `flags.culture_news` (cap 8); `listLedger` now includes culture news.
- **NPC wars with a clean end (`maybeNpcWar`, `settleNpcWars`):** replaces the dead `rival.ts` `maybeNpcWar`. An NPC at peace may declare on another NPC at peace every 30 pulses. At the main clash (+300 ticks) it settles by `realmPower` (10% edge = win, else white peace), no casualties/loot, peace lock 900 ticks. `maybeDeclare` skips a realm already at war.
- **War phases (`warPhase`, `playerWarPhase`, `tickWarPhases`, `warPhaseTimeline`):** stable ids `columns` / `skirmish` / `clash` / `aftermath` with a readable line each. Player-war phase changes write one world-log line (`war_columns` ... `war_aftermath`). Fight is not gated; combat formulas untouched. `tryWhitePeace` now records `endedTick`.
- **Board snapshot (`systems/boardActivity.ts`):** `workerSnapshot` (citizen posts + gather crews; tags farm, quarry, yard, idle, march) and `unitActivity` / `unitActivityAt` (home, marching, returning, garrisoned, scouting, gathering). Read-only.
- **App:** `hud/WarPhaseLine.tsx` + `hud/war-phase.css` on the War tab (four-step meter, `data-phase`); `BoardStatus` gains a **Doing** chip.
- **Harness:** `ProgressionReport.living` + `livingText` (first war phase timing, NPC trade fired, worker posts); `npm run playtest` writes it into `docs/PLAYTEST.md`.
- **Tests:** `systems/livingRealm.test.ts` (16), `systems/boardActivity.test.ts` (5), progression harness (+1), `realmScope.test.ts` (NPC war now settles), app `hud/WarPhaseLine.test.tsx` (5), `BoardStatus.test.tsx` (+3). Now: sim **468**, app **1612**, server **158** (1 skipped on Windows), app build clean.

## 2026-11-25 — Living shared-realm seal in top bar & Hold/Board controls

- **Shared-realm helper & seal (`hud/SharedRealmSeal.tsx`, `hud/shared-realm-seal.css`):** Added `cleanSharedRealmName`, `resolveSharedRealmInfo`, and phrasing-only `<SharedRealmSeal>` (`sc-shared-realm-seal`, breathing halo pip `sc-shared-realm-pip` + `sc-shared-realm-ring`, linked-rings `<svg>`, `pointer-events: none !important;`). Reads only existing seams: `sharedRealmId(state)` (`game/settleOnLoad.ts`, still `null` in Phases 1–3) and `holdWatch` (`hud/holdWatch.ts`, live whenever `JoinHoldCard` joins a shared hold). Stays hidden in solo play.
- **Top bar & map control wiring (`ChromeDock.tsx`, `AppShell.tsx`):** `ChromeDock` mounts `<SharedRealmSeal />` right after the Hold/Board button (`Shared hold · <realm>` when a shared hold is joined). `AppShell` mounts `<SharedRealmSeal state={state} includeHoldWatch={false} compact />` right after `<BandToggle band={cameraBand} onToggle={toggleCameraBand} />` inside `.sc-map-controls` without altering `BandToggle` or `HoldFocusTag`.
- **Unchanged invariants & accessibility:** Dedicated `hud/shared-realm-seal.css` only (`theme.css`, `hold-density.css`, `board-focus.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/SharedRealmSeal.test.tsx` (6 tests). Now: sim **446**, app **1604**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Realm-scope audit and fixes

- **Import save follows the shared-realm rule (`packages/app/src/game/useGameEngine.ts`):** Import now settles through `settleOnLoad` instead of calling `applyOfflineProgress` directly. Solo imports settle offline time as before; a shared realm (none exist yet) would not fast-forward. The skip rule itself is unchanged.
- **Player war reads (`packages/sim/src/actions/war.ts`):** new `activeWarFor(state, realmId = "player")` and `warInvolves(war, realmId)`, exported from `index.ts`. `tryWhitePeace`, `tryResolveWar` (default and by `warId`) and `warSummary.activeWar` only touch a war the player is in. `tryDeclareWar`: the declaring side must not already be at war, and the player is never in two wars; a war between two other realms no longer blocks it.
- **App war reads:** `AppShell` (War tab badge, war music), `WarRoom` (fight, white peace, declare lock, at-war tags), `WarLivingStrip`, `hud/RealmCard` (`playerStanceToward`), `SpectatorView`, `content/mira.ts` use `activeWarFor`.
- **Player-only refund/pay guards:** `tryUpgrade`, `tryCancelBuild`, `tryDemolish` (`actions/`) and `tryCancelTraining` (`systems/training.ts`) refuse a building or order owned by another realm.
- **Not changed:** `maybeNpcWar`/NPC trade salt gate (dormant, see DEV-NOTES), march/raid/gather/garrison scoping, server save keying, combat and balance tables.
- **Tests:** `packages/sim/src/systems/realmScope.test.ts` (9), `packages/app/src/game/realmScope.test.ts` (5). Now: sim **446**, app **1598**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Living starvation accents on Food cell & Army

- **Food cell cues (`ResourceHud.tsx`, `hud/starvation-accents.css`):** Reads existing `starvationNote(state, rates)` (`projection.ts`) without inventing sim facts (optional `starvationOverride` for tests). When trained troops face imminent (`is-starve-imminent`, calm warm amber `hunger soon` tag) or active (`is-starve-starving`, calm ember-crimson `starving` tag) starvation, renders a dedicated `pointer-events: none !important;` child glow (`.sc-starve-cell-glow`) and tag pip, softens `.sc-food-deficit-glow`, appends the starvation text to the Food tooltip, and leaves militia-only deficits and non-starving class strings unchanged (no `.sc-ledger-cell` pseudo-elements).
- **Army tab, UnitCard & Upkeep cues (`hud/StarvationCue.tsx`, `UnitCard.tsx`, `ArmyTab.tsx`, `UpkeepLine.tsx`, `CostProjection.tsx`):** Added `resolveUnitStarveRisk` (using `isTrainedUnit` + `homeCount > 0`), phrasing-only `<UnitStarvePip>` (`At risk` / `Shedding`), and `<ArmyStarvationNotice>` (`role="status"`). `ArmyTab` shows the notice bar above the roster and passes `starveRisk` to standing trained units (`UnitCard` adds `.sc-unit-starve-rim` and `<UnitStarvePip>` without altering default non-starving root classes); `UpkeepLine` adds an inline status row + card accent; `CostProjection` imports `starvation-accents.css` to style `[data-starve="imminent" | "starving"]` on `BottleneckLine`.
- **Unchanged invariants & accessibility:** Dedicated `hud/starvation-accents.css` only (`theme.css`, `cost-projection.css`, `blocker-deficit.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/StarvationAccents.test.tsx` (8 tests). Now: sim **437**, app **1593**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Starvation for trained troops

- **Rule (`packages/sim/src/systems/upkeep.ts`):** a tick starves when stores cannot cover army upkeep. `flags.starve_ticks` counts starving ticks in a row; a fed tick or an empty army resets it. At 600 starving ticks (1 min) and every 600 after, every player stack except militia and champions loses `max(1, floor(count × 2%))`, capped at the stack. Emptied stacks are removed. Militia unchanged (1 per starving tick).
- **Catch-up:** `UpkeepSystem.nextEventTick` returns the next desertion tick while starving with trained troops, so `settleTicks` fine-ticks it and batches never cross a pulse.
- **Exports:** `starveTicks`, `ticksToNextStarveLoss`, `isTrainedUnit`, `starveShed`, `STARVE_GRACE_TICKS`, `STARVE_PULSE_TICKS`, `STARVE_SHED_FRACTION`.
- **UI (`projection.ts` `starvationNote`, `CostProjection.tsx` `BottleneckLine`):** one line under the Deficit note: `Hunger soon` while food falls toward empty, `Hunger` with a countdown once starving. Hidden when food holds or only militia stand.
- **Tests:** `systems/upkeep.test.ts` (+6), `projection.test.tsx` (+4). Now: sim **437**, app **1585**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Living raid pressure & elite-unit payoff accents

- **Home front raid pressure / recovery strip (`hud/RaidPressureCue.tsx`, `WarRoom.tsx`):** Added pure `summarizeRaidPressure(state)` reading existing sim selectors (`raidStage`, `breachRun`, `homeRaidGap`, `homeRaidPerType`, `incomingOnHome`, `isShielded`). On the War Room Home front card (`.sc-home-front`), active breach respite renders a soft sage-green `Recovery` strip (`+... respite · next raid up to N/type`), while open raid windows or inbound raids render a calm amber `Pressure` strip (`No walls yet — walls raise defense` before walls, or current stage/cap once fortified; stays calm before `HOME_RAID_FIRST_TICK` or while shielded).
- **Elite payoff role pips (`hud/ElitePayoffPip.tsx`, `hud/UnitCard.tsx`):** Added `resolveElitePayoffBadge(typeId)` and phrasing-only `<ElitePayoffPip>` (`Shock` lance for cavalry, `Heavy` shield for knights, `Wall-breaker` ram for siege, `Elite` star fallback, `pointer-events: none !important;`, static on locked cards) beside the existing `unitPayoffNote` line with a matching role-colored left rule.
- **Unchanged invariants & accessibility:** Dedicated `hud/raid-payoff-accents.css` only (`theme.css`, `unit-payoff.css`, `horizon-elite-tier.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/RaidPayoffAccents.test.tsx` (8 tests). Now: sim **431**, app **1581**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Progression harness, raid pressure milestones, elite payoff notes

- **Progression harness (`packages/sim/src/harness/progressionHarness.ts`):** `runProgression({ seed, maxTicks, turnEvery, targetKeep })` plays a fresh realm (same start as the app) toward Keep III with a fixed-priority builder bot, `settleTicks` between turns. Report: `keepAt` (I/II/III finish ticks), `studies` (id, start, done), `bottlenecks` (top 6 goal + limiter + ticks waited), `shape` (stores, caps, income/s, militia at start, each Keep, end), `raids` (total, held, breached, longest breach run, first tick, by stage). `progressionText` prints at most 12 stable lines. Measured (seed 20260930): Keep I 2m, II 20m, III 2h06m; studies husbandry 6m, masonry 12m, forestry 17m, drill 22m, horse 1h22m; the longest waits are the Keep III and Keep II timers (1h45m, 18m), and stores are never the limiter for long. Low-touch (one look per 30 min): Keep III at 5h30m. `npm run playtest` also writes both into `docs/PLAYTEST.md`. Measure only: no balance table changed.
- **Raid pressure milestones (`content/raids.ts`, `systems/raidPressure.ts`):** home-raid column cap per unit type and gap now come from `RAID_STAGES`: unwalled 4 / 1500 ticks, walled 6 / 1500 (unchanged), Keep II 7 / 2400, Keep III+ 8 / 3600. New exports `raidStage`, `homeRaidGap`, `homeRaidPerType`, `breachRun`, `noteHomeSiegeResult`.
- **Recovery after a breach:** each breach in a row adds respite to the next gap (`BREACH_RESPITE_TICKS` 0 / +3000 / +9000 / +36000) and trims the next column by 2 per type (floor 2). A held raid resets the run. Stored in `flags.home_raid_breach_run`; older saves read 0.
- **Wiring:** `raidMarch.ts` `homeRaidAllowed` uses `homeRaidGap`; `maybeNpcRaid` passes `homeRaidPerType` to `tryNpcMarch(..., perType)` (default 6 for camps and flag contests); the home-siege branch in `march.ts` calls `noteHomeSiegeResult`. Combat formulas, wall soak, lean-to and stockade unchanged.
- **Elite payoff notes (`content/unitPayoff.ts`, `hud/UnitCard.tsx`, `hud/unit-payoff.css`):** tier III+ and siege unit cards on the Army tab show one quiet line: the matchup half from the matchup table plus a short clause for cavalry, knights and siege. Locked cards keep the note.
- **Tests:** `harness/progressionHarness.test.ts` (5), `systems/raidPressure.test.ts` (10), `systems/elitePayoff.test.ts` (13), `app/src/hud/UnitPayoff.test.tsx` (3). Now: sim **431**, app **1573**, server **158** (1 Windows skip), app build clean.

## 2026-11-25 — Living mixed-unit chips on War Room force cards & columns

- **Mixed unit chip group (`hud/ForceMixChips.tsx`, `hud/force-mix-chips.css`):** Added pure `summarizeForceMix` / `isMixedForce` and `<ForceMixChips>` (`pointer-events: none !important;`). When a force contains two or more distinct unit types, renders compact role-colored pips and short counts (e.g. `4 militia`, `3 spears`, `1 siege`, capped at 3 + overflow count) with a calm `↩` returning accent when heading home (`is-returning`). Single-type militia columns stay quiet.
- **War Room & ForceCard wiring (`hud/ForceCard.tsx`, `WarRoom.tsx`):** `ForceCard` accepts optional `force` and `returning` props; `WarRoom` passes `force` on Columns (`garrison_home` marks returning), Scouts, Gathers (`phase === "returning"`), Garrisons, and watchtower-seen Incoming hosts (fog-hidden hosts stay masked).
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `force-card.css`, `force-ledger.css`, `force-status.css`, `camp-living.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/ForceMixChips.test.tsx` (7 tests). Now: sim **403**, app **1570**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Bandit camp return fixes

- **Win returns units by type (`systems/march.ts`):** a won ordinary Bandit camp raid sends the clash survivors home as the types they marched as (`returnForce(state, march.force, 1)`). It used to call `returnLevy(levy)`, which turned the whole sent column into militia and also ignored clash losses (the casualties were already counted by `absorbBattleCasualties`).
- **Loss no longer double-counts:** `resolveCampRaid` already returns 40% of survivors by type on a loss. The camp branch then also ran `absorbWounded(state, 2)` and `returnLevy(state, levy - 2)`. Both are removed. Loss text: `The camp holds. Survivors limp home.` (rivals: `The camp holds.`).
- **Lean-to and stockade unchanged.** The win branch is now a single `returnForce(march.force)` for every tier: whole column for a lean-to (no clash), survivors for camp and stockade.
- **Unchanged:** raid strength, guard sizes, the 5-levy sure win, camp loot, combat formulas.
- **Tests:** `camp.test.ts` +3 (mixed-force win returns spearmen and archers by type; 20-seed spear/archer win adds 0 militia; live-number loss returns exactly `floor(survivors × 0.4)` per type). New `campReturn.test.ts` (2): pins a lost raid of 4 spearmen + 3 militia with 3 + 2 survivors and checks 1 spearman, 0 militia, 0 wounded come home (old code: +5 militia). All four player tests fail on the old code. Now: sim **403**, app **1563**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Living camp tier accents on board and inspect

- **Board camp overlays (`hud/BoardCampTierAccents.tsx`, `BoardLiving.tsx`):** Added `listBoardCampTierAccents(state)` and `<BoardCampTierAccents>` (strictly `pointer-events: none !important;`, fog-respecting) rendering quiet isometric tile auras and miniature tier crests over revealed unflagged camps: calm sage-emerald leaf chevron for **Bandit lean-to** (`Safe`), subtle warm-ochre triangle for fair **Bandit camp**, and warmer ember-amber aura with pulsing ring & spark for **Bandit stockade** (`Hard`).
- **Inspect & atlas tier pips (`hud/CampTierPip.tsx`, `ProvinceInspect.tsx`, `hud/AtlasProvinceCard.tsx`):** Added phrasing-only `<CampTierPip>` badges (`Safe` leaf, `Fair` tent, `Hard` palisade) and distinct left-border/row tints on `ProvinceInspect` (site badge, card border, tier/hint lines) and `AtlasProvinceCard` (card border + compact name-row pip).
- **Unchanged invariants & accessibility:** Dedicated `hud/camp-tier-accents.css` only (`theme.css`, `inspect-card.css`, `atlas-living.css`, `board-living.css`, `packages/sim`, `packages/render`, and `server/` untouched); camera & hit-testing untouched; Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/CampTierAccents.test.tsx` (7 tests). Now: sim **398**, app **1563**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Camp tiers: safe lean-to and optional stockade

- **Content (`packages/sim/src/content/camps.ts`):** `CAMP_TIERS` with `lean_to` (Safe), `camp` (Fair, the old behaviour), `stockade` (Hard). Each tier is data: guard, sure-win size, palisade, reward, siege reward, loss deaths. `formatCampLoot` gives "+6 wood +3 food".
- **Assignment (`systems/camp.ts`):** `campTierId(state, p)` is pure and deterministic. Nearest live unflagged camp to home = lean-to (the next one takes over when you flag it). Farthest camp site, counting camps waiting to respawn, = stockade (needs 2+ sites). Ties break by province id.
- **Lean-to:** 3+ in the column always wins, no clash is fought. Smaller columns turn back with everyone. Pays +6 wood +3 food.
- **Stockade:** fights 6 spearmen, 3 archers, 4 militia behind a 60-point palisade (existing `resolveRounds` wall soak). Any Siege Engine in the column skips the palisade. Pays +10 gold +8 stone +6 wood, plus +6 gold with siege. Survivors return by unit type. A loss returns 40% of survivors (the existing loss rule) and no extra militia. Probe: 20 militia 0/100, 6 spear + 4 archer + 5 militia ~35/100, same plus 2 Siege Engines 100/100.
- **Bandit camp:** unchanged numbers and returns.
- **UI:** inspect card shows `Bandit lean-to · Safe · +6 wood +3 food` plus a one-line hint (replaces `Camp threat N`). Status stack outpost row and atlas name row show tier and difficulty.
- **Engine:** `resolveColumnClash` takes an optional `wallSoak` (default 0) passed to `resolveRounds`. No combat formula changed.
- **Tests:** `camp.test.ts` +8 (tiers, determinism, lean-to win/no-loss/hand-off, stockade militia wall, siege payoff, loot and survivors), `campTierLabels.test.tsx` +3. `march.test.ts` camp-haul test now targets a real Fair camp. Now: sim **398**, app **1556**, server **158**, app build clean.

## 2026-11-25 — Living return dispatch presentation ("While you were away")

- **Short dispatch styling (`hud/AwaySummary.tsx`, `hud/away-dispatch.css`):** Refines `AwaySummaryBanner` into a calm bordered dispatch folio card (`.sc-away.sc-away-dispatch`) distinct from the green/chrome primer and floating Global Chat: left wax-ribbon edge, header divider, uppercase `Dispatch` kicker tag, rounded elapsed pill (`... settled`), corner sheen overlay (`sc-away-dispatch-sheen`), and highlighted `Next` directive strip with a gentle `360ms` fade entrance.
- **Quiet "time passed" return seal (`hud/AwayReturnSeal.tsx`):** Added `<AwayReturnSeal>` (`resolveAwaySpanTier` classifying `"brief"` / `"hours"` / `"days"`) displaying an SVG stamped wax/hourglass crest (`sc-away-seal`), concentric halo ring (`sc-away-seal-ring`), and slowly breathing sand mote (`sc-away-seal-grain`), all strictly `pointer-events: none !important;`.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `hud/away-summary.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment theme variables and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/AwayDispatch.test.tsx` (7 tests). Now: sim **390**, app **1553**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — "While you were away" return summary

- **Replaces the one-line return note** (`Welcome back — settled N ticks.`) with a dismissible card above the stores strip (`hud/AwaySummary.tsx`, `hud/away-summary.css`), shown after solo offline settlement on load and after **Import save**.
- **Rows (empty rows hidden):** settled game time (`formatHorizon`); **Works** finished or upgraded; **Studies** finished; **Events** (net troop loss, player wars that ended, player-relevant world-log lines: raid, battle, march, loot, and declare/levy naming Your Crown; newest 3, then `+N more in the ledger`); **Stores** (up to 4 net changes, plus stores now at warehouse cap); **Next** (column on the hold → food deficit → idle lectern whose next study stores already cover → first Limiter entry).
- **Threshold:** absences under one game minute (`AWAY_MIN_TICKS = 600`) show no card. The old note showed for any tick count.
- **Pure diff (`game/awaySummary.ts`):** `snapshotForAway(state)` before settlement, `buildAwaySummary(before, after, settled)` after. Read-only; reuses `bottlenecks`/`bottleneckPhrase`, `foodDeficitText`, `nextResearch`, `realmRates`, `projectCost`, `getWorldLog`, `incomingOnHome`.
- **Unchanged:** `packages/sim`, production, costs, combat, `server/`, `theme.css`.
- **Tests:** `game/awaySummary.test.tsx` (7). Now: sim **390**, app **1546**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Living food deficit & blocker accents on HUD, studies, and builds

- **Food deficit cell state (`hud/ResourceHud.tsx`, `hud/blockerAccents.ts`, `hud/blocker-deficit.css`):** Added `isFoodInDeficit` and optional `foodDeficitOverride`. When net food after army upkeep is negative, the Food store cell gets `.is-food-deficit` with a soft rose-rust inner wash (`sc-food-deficit-glow`, no store pseudo-elements, `pointer-events: none !important;`), updated cell tooltip, and a gently breathing `.sc-deficit-pip` beside the `Net −.../s after upkeep` readout (`sc-food-deficit` on the Kingdom deficit line also gains a quiet rose-rust left accent). Coexists cleanly alongside bare-larder alerts, bottleneck amber pulses, and scaled-income glows.
- **Distinct living blocker indicators (`hud/BlockerPip.tsx`, `CostProjection.tsx`, `hud/RaiseImproveFold.tsx`, `hud/WorkCard.tsx`):** Added `resolveLivingBlockers`, `hasWarehouseBlocker`, `projectPartialCost`, and phrasing-only `<BlockerPip>` (`pointer-events: none !important;`) with three distinct colors & SVG shapes: copper-terracotta storage cap (`warehouse` / `Cap`), slate-violet diamond link (`prereq` / `Prereq`), and cerulean hourglass (`busy` / `Busy`). Wired into study `BlockedLine`, standalone over-cap `StudyProjection`, compact build picker chips (`RaiseImproveFold`), and standing upgrade cards (`WorkCard`), keeping `"stores short"` / `<SavingPip>` visually separate.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `cost-projection.css`, `economy-pressure.css`, `hud-micro-feedback.css`, `income-bracket.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/BlockerDeficitAccents.test.tsx` (13 tests). Now: sim **390**, app **1539**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Actionable economy cues: ready vs finish, block reasons, food deficit

- **Ready vs finish (`CostProjection.tsx`):** `projectionText(p, { finishSeconds })` now reads `Ready to pay in ~5m (food is the limiter) · finishes in ~6h after you start.` or `Stores cover it now · finishes in …`. Study cards pass `researchDuration`; the Kingdom Limiter line passes `researchDuration` / `upgradeDurationTicks` for the Keep.
- **Block reasons (`projection.ts` `blockReasons`, `CostProjection.tsx` `BlockedLine`):** visible `Blocked` label on study cards listing `missing prerequisite (X)`, `needs Keep II`, `needs <hall>`, `lectern busy (X)`, `warehouse too small (stone 600 > 400)`, `stores short (40 gold)`. The Limiter line adds prerequisite / Keep / lectern-busy gates for the next study.
- **Food deficit:** negative net food (income minus army upkeep) shows as `Food −2/s after upkeep` (Kingdom `Deficit` label, study card text) and a `Net −2/s after upkeep` row in the HUD food cell. Previously reported as "No food income".
- **Visible, not hover-only:** HUD limiter cells show a `limiter` tag (targets in screen-reader text); Kingdom line uses visible `Limiter` / `Deficit` labels; the hover-only explainer title is gone.
- **Tick rate:** `ticksToSeconds` uses shared `TICKS_PER_SECOND`; `AcademyPace.tsx` no longer hard-codes `/ 10`.
- **Unchanged:** `packages/sim`, production, costs, combat, `server/`, `theme.css`.
- **Tests:** `projection.test.tsx` +5 (deficit, block reasons, Blocked label, tick rate, limiter line), `EconomyPressure.test.tsx` limiter-tag assertion. Now: sim **390**, app **1526**, app build clean.

## 2026-11-25 — P1 hygiene: Logistics +15% label & default-folded sample chat

- **Logistics bonus label (`StudyLine.tsx`):** Updated `STUDY_YIELD_LABELS.logistics` from `+8% gold` to **`+15% gold, +50 store, +1 column`** to match `researchYield` in `packages/sim`. Audited all other hard-coded study labels and added sim-backed parity assertions.
- **Sample Global Chat folded on fresh holds (`hud/Fold.tsx`, `chat/GlobalChatPanel.tsx`):** Added `defaultOpen?: boolean` to `Fold` / `initialFoldOpen` and `hasRealChatMessages(messages)` in `GlobalChatPanel`. When only sample messages (or no non-seed messages) exist on a fresh hold, Global Chat starts collapsed to its compact title bar (`aria-expanded="false"`), opening automatically once real messages arrive or when toggled open (`sc-fold:global-chat = "1"`).
- **Tests:** Added `StudyLine.test.tsx` (2), updated `Fold.test.tsx` (+1), `GlobalChatPanel.test.tsx` (+2), and `ChatPolish`/`ChatLivingAccents`/`ChatIdentity` expanded-body fixtures (`defaultOpen`). Now: sim **390**, app **1521**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Sim fix: offline catch-up boundaries and study cancel refunds

- **Catch-up boundaries (`systems/timedEffects.ts`, `core/tickEngine.ts`):** new `TimedEffectsSystem` reports the next study finish (`research_<id>_until`) and decree expiry (`decree_<id>_until`) as event ticks, so `settleTicks` never batches across a change in yield, Harvest Rite bonus, or Logistics/Supply-trains warehouse space. Its `processEventsAt` latches finished studies so flag readers (`storageCap`) agree.
- **Study refunds (`systems/research.ts`):** `tryStartResearch` snapshots `research_<id>_paid`; `tryCancelResearch` refunds `paid × left/total` (clamped to 1) via new exported `researchPaid`. Old saves without a snapshot: stored length equal to the pre-pacing base or Academy length, or no length at all → pre-pacing table (`PRE_PACING`, from before `ad830a9`); any other length → current table. `_until`/`_total` are never rewritten.
- **Unchanged:** combat, pacing tables, costs, durations.
- **Tests:** `core/settleMatch.test.ts` +5, `systems/research.test.ts` +6. Now: sim **390**, app **1516**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Living mid & late income bracket accents on stores strip

- **Income bracket classification (`hud/incomeBracket.ts`, `hud/ResourceHud.tsx`):** Added `resolveIncomeBracket` (`BASE_INCOME_PER_SECOND = 10`, `INCOME_MID_MULT = 3` → `30/s`, `INCOME_LATE_MULT = 15` → `150/s`) and `incomeBracketLabel` (`"Mid income (3×+ base)"` / `"Late income (15×+ base)"`) on store cells and rate lines.
- **Quiet glows & living pips (`hud/income-bracket.css`):** Scaled store cells render a subtle bottom-edge glow (`sc-income-bracket-glow`, dimmed when bottlenecked or empty so amber/crimson alerts stay primary) and a miniature pip beside `+rate/s` (`sc-income-bracket-pip` sage-teal for `mid`, warm gold with subtle halo ring for `late`), using child elements rather than store pseudo-elements (`pointer-events: none !important;`). Base incomes stay completely still.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `hud-micro-feedback.css`, `economy-pressure.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/IncomeBracket.test.tsx` (8 tests). Now: sim **379**, app **1516**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Sim income pass (production scales with Keep and level)

- **Level yield curve (`content/pacing.ts` `LEVEL_YIELD_MULT` / `levelYieldMult`):** building output by level is 1 / 2 / 3.5 / 5 / 8 (was linear 1–5). L1–L2 unchanged.
- **Keep income multiplier (`KEEP_INCOME_MULT` / `keepIncomeMult`):** realm-wide output ×1 / 1 / 1.25 / 1.5 / 2.5 / 3.5 for keep 0–V, read from the realm's highest finished Keep. Wired into `systems/economy.ts` `rateFor`, so `economyGain`, `computeIncomePerSecond` and offline catch-up all agree.
- **Studies (`systems/research.ts` `researchYield`):** crop rotation / timber framing / fortification +10% → **+25%**; Logistics gold +8% → **+15%**. Study text and `StudyLine.tsx` labels updated.
- **Result per building vs Keep I L1:** Keep II L3 ≈4.4×, Keep III L4 7.5×, Keep IV L5 20×, Keep V L5 28× (~35× with yield studies).
- **Unchanged:** labor, trade routes, outpost tithe, combat, unit power, build/research/upgrade times and costs.
- **Tests:** new `systems/income.test.ts` (5); `research.test.ts` and app `ResearchStatusLine.test.tsx` expected values. Now: sim **379**, app **1508**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Living economy pressure accents (bottleneck pulse & "Saving" pip)

- **Store bottleneck pulse (`hud/economyPressure.ts`, `hud/ResourceHud.tsx`, `hud/economy-pressure.css`):** Added `bottleneckResourceMap(state)` grouping active next-study and Keep-upgrade limiters by store. Non-empty limiting store cells receive `.is-bottleneck` with a calm `4.8s` amber inner glow (`sc-econ-bottleneck-glow`), a tiny breathing amber pip (`sc-econ-bottleneck-pip`), and tooltip text (`limiter for ...`), using child spans rather than store pseudo-elements (`pointer-events: none !important;`).
- **10m+ `"Saving"` pip & calm row glow (`hud/SavingPip.tsx`, `CostProjection.tsx`, `hud/RaiseImproveFold.tsx`, `hud/WorkCard.tsx`):** Added `isSavingCost` / `isCostSaving` (`SAVING_MIN_SECONDS = 600`) and `<SavingPip>` (`pointer-events: none !important;`). Unpaid study projections (`CostProjection`), build picker chips (`RaiseImproveFold`, compact pip), and standing building cards whose next upgrade takes ≥10m of current net income (`WorkCard`) show a soft `"Saving"` indicator and quiet border pulse tuned not to fight existing horizon glows.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `cost-projection.css`, `hud-micro-feedback.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/EconomyPressure.test.tsx` (9 tests). Now: sim **374**, app **1508**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Cost projections & limiter note (read-only)

- **Study card projection (`CostProjection.tsx` `StudyProjection`, wired in `ResearchBar.tsx`):** under the cost row of unpaid studies, one line comparing the cost with net income: seconds of production for the slowest store, time until stores cover it, and the limiter. Shown only when the cost is ≥ `PROJECTION_MIN_SECONDS` (300s) of income, a needed store has no income, or the cost exceeds `storageCap`.
- **Limiter line (`BottleneckLine`, under `PaceLine` in `tabs/KingdomTab.tsx`):** names the limiting store for the next study (`nextResearch`) and the next Keep level (`upgradeCost` on the keep), with time to afford. Hidden when stores already cover both.
- **Helper (`packages/app/src/projection.ts`):** pure `projectCost` / `projectionWorthShowing`; `realmRates` reads `computeIncomePerSecond`, `upkeepPerTick` (food only) and `storageCap`. No `packages/sim` change.
- **Tests:** `projection.test.tsx` (9). Now: sim **374**, app **1499**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Quiet elite unit tier glow & clearer multi-day badge pulse

- **Tier IV & Tier V unit card accents (`horizon/horizon.ts`, `hud/UnitCard.tsx`, `horizon/horizon-elite-tier.css`):** Added `isEliteUnitTier` (`tier >= 4`) and a non-blocking `<span class="sc-unit-elite-rim">` (`pointer-events: none !important;`) on Tier IV (`is-tier-4`, royal-gold gentle border pulse) and Tier V (`is-tier-5`, imperial crimson-gold border/rim pulse) unit cards. Locked elite cards show a faint static border tint with no pulse; Tiers I–III stay unchanged.
- **Clearer multi-day `"Long project"` breathing (`horizon/LongProjectBadge.tsx`, `horizon/horizon-elite-tier.css`):** Multi-day `.sc-long-project-badge.is-days.is-multi-day` pills now breathe more clearly (`3.4s` dual-tone border glow + `2.8s` ember pip pulse).
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `horizon.css`, `horizon-living.css`, `horizon-pacing.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/horizon/EliteTierAccent.test.tsx` (8 tests). Now: sim **374**, app **1490**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Batch warning retune + light NPC pressure

- **Army batch warnings (`app/src/horizon/horizon.ts`):** `COST_BRACKET_COSTLY` 50 → **500**, `COST_BRACKET_STEEP` 200 → **2000** (one Knight ~360, one Siege engine ~1520). Same `costly batch` / `steep cost` wording.
- **Light NPC pressure (sim content only, no combat formula change):** new `NPC_START_ARMY_MULT = 1.25` / `npcStartCount` in `content/pacing.ts`, used by `seedWorldActors` for each archetype's `startMilitia` / `startElite` (rounded up). Lord Varric's rival starts with 15 militia + 5 spearmen (was 12 + 4). `campThreat` camps 5–9 (was 4–8), ruins 7–11 (was 6–10), so camps field 3 defenders instead of 2–3. A 5-strong levy still clears a camp.
- **Tests:** `horizon.test.tsx` thresholds, `camp.test.ts` range, `siege.test.ts` now reads the player's archers only. Now: sim **374**, app **1482**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — "Long project" pacing badge & tooltip enhancement

- **`Long project` badge (`horizon/LongProjectBadge.tsx`, `horizon/horizon-pacing.css`):** Added `<LongProjectBadge>` beside `<HorizonBadge>` on lectern studies (`ResearchBar.tsx`) and Raise / Improve work rows (`RaiseImproveFold.tsx`) whenever remaining or total wait is `>= 4` hours (`LONG_PROJECT_SECONDS = 14_400`). Displays a softly breathing `"Long project"` pill with a living status pip (`pointer-events: none !important;`) in warm amber (`hours`) or deeper ember (`.is-days.is-multi-day`).
- **Enhanced pacing tooltips (`horizon/horizon.ts`, `horizon/HorizonTime.tsx`):** Added `pacingTier` (`short` / `extended` / `long-project` / `multi-day`) and `pacingTooltip` on `HorizonTime`, `HorizonBadge`, and `LongProjectBadge`, keeping exact seconds while clarifying 1h+, 4h+, and multi-day commitments that progress while away.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `horizon.css`, `horizon-living.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/horizon/LongProjectBadge.test.tsx` (10 tests). Now: sim **374**, app **1482**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Sim pacing pass 1 (long-game times and costs)

- **New `packages/sim/src/content/pacing.ts`:** one table for the long-game curves (`UPGRADE_TIME_MULT`, `UPGRADE_COST_MULT`, `UNIT_TIER_PACING`, plus `MINUTE_TICKS` / `HOUR_TICKS` / `DAY_TICKS`). Pure numbers, deterministic.
- **Building upgrades (`actions/upgrade.ts`):** time = `buildTicks × [80, 450, 2500, 14000]` by from-level (was `buildTicks × level`); cost = `cost × [3, 12, 60, 500]` (was `cost × (level+1)`). Keep I→II 19m, II→III 1.75h, III→IV 9.7h, IV→V 2.3d. Keep IV→V costs 20,000 stone / 10,000 wood / 7,500 gold. First-time construction times and costs are unchanged.
- **Warehouse (`systems/keepGate.ts`):** `storeMult` by Keep is now 1, 1, 4, 20, 100, 400 (was 1, 1, 1.2, 1.4, 1.6, 1.8) so the bigger late costs fit in storage.
- **Studies (`systems/research.ts`):** tier I with no Keep gate 5–6m (was 18–20s); Keep II studies 40m–3h; Keep III studies 8h–1.5d (Supply trains 36h). Costs ×4 (early) to ×30 (Keep III). The Academy still takes 20% off.
- **Units (`content/units.ts`):** the old table is now `BASE_UNIT_TYPES`; `UNIT_TYPES` is scaled by tier. Cost ×2/×5/×15/×40/×100, drill time ×4/×8/×20/×40/×80, power ×1/×1.5/×2.5/×4/×6 for Tiers I–V. Champion (hired) unchanged.
- **Tests:** new `content/pacing.test.ts` (5), new pacing blocks in `upgrade.test.ts` (3), `research.test.ts` (3), `storage.test.ts` (1). Old numbers updated in sim tests and in 7 app `*.test.tsx` files (expected values only, no app source changed). Now: sim **374**, app **1472**, server **158** (+1 Windows skip), app build clean.

## 2026-11-25 — Living progression accents (long waits, unit tiers, pace breathing)

- **Long-horizon row & card glow (`horizon/horizon-living.css`, `hud/RaiseImproveFold.tsx`, `ResearchBar.tsx`):** Building work rows, study time lines (`.sc-horizon-study`), and active studying cards whose wait is measured in hours or days (`isLongHorizon`) gain `.is-long-horizon.is-horizon-hours` (warm burnished-gold ambient glow, `4.2s`) or `.is-long-horizon.is-horizon-days` (richer ember-amber pulse, `3.6s`), alongside synchronized non-blocking `HOURS` / `DAYS` hourglass badge shimmer. Short waits (`< 1h`) stay calm.
- **Living unit tier pips (`horizon/horizon.ts`, `horizon/HorizonTime.tsx`):** Added `unitTierRank`, `unitTierShape`, and `<UnitTierPip>` (`pointer-events: none !important;`) beside every `Tier I–V` label on unit cards, shifting shape and palette per tier: Tier I slate `circle`, Tier II emerald `chevron`, Tier III steel-azure `diamond`, Tier IV royal-gold `star`, and Tier V imperial crimson-gold `crown`.
- **Mid & late pace breathing (`isPaceBreathing`, `PaceLine`):** When `PaceLine` enters `mid` or `late` pace (`is-pace-breathing`), the Kingdom Pace summary breathes softly (`4.4s` warm gold in `mid`, `3.6s` ember-amber in `late`) with staggered glowing active pips while `early` stays still.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `horizon.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/horizon/HorizonLivingAccents.test.tsx` (12 tests). Now: sim **362**, app **1472**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Progression horizon displays

- **Long-form time (`horizon/horizon.ts`):** `formatHorizon(seconds)` rounds up and shows the two largest units: `<60s` → `Ns`; `<1h` → `Xm Ys`; `<1d` → `Xh Ym`; else `Xd Yh`; a zero second unit is dropped. `horizonBracket` → `seconds|minutes|hours|days`.
- **Research:** study card `Time left` / `Takes` line with `<HorizonTime>` + `<HorizonBadge>` (hours/days pill). Progress row (`studyProgressText`, `StudyLedger`), tree map `Ready · … to study`, Study button and lectern header use `formatHorizon`.
- **Buildings:** Raise / Improve work rows (`RaiseImproveFold`) use `<HorizonTime>` + badge.
- **Units:** `UnitCard` takes `tier` and `qty`; shows `Tier I–V` and a `Higher bracket · …` note (`unitBracketNote`: batch total ≥50 costly, ≥200 steep; drill ≥1m long, ≥1h hours, ≥1d days; placeholder). Cost row times use `formatHorizon`.
- **Pace line:** `<PaceLine>` on the Kingdom tab above the Season claim line, from `keepLevel` and known studies (`paceStage`).
- **Styles:** `horizon/horizon.css` (theme.css untouched). sim, render, server untouched.
- **Tests:** `horizon/horizon.test.tsx` (15 tests). Now: sim **362**, app **1460**, server **158** (+1 skip), app build clean.

## 2026-11-25 — Living Admin / Moderation panel accents

- **Button warning pulses & flagged rows (`admin/AdminPanel.tsx`, `admin/admin-living.css`):** Hovering or focusing **Mute** (amber), **Kick** (ember-orange), or **Ban** (crimson, or `.is-armed` `"Confirm ban"`) applies a soft warning glow pulse. Messages flagged automatically for shouting/spam (`detectFlaggedMessage`), toggled manually via the compact local `Flag` / `Unflag` control, or armed for ban highlight the row (`.is-flagged` + non-blocking `Flagged` pill) and gently pulse its enabled moderation buttons.
- **Living status pips:** Added `resolveAdminPlayerStatus` and `<AdminStatusPip>` (`pointer-events: none !important;`) beside every message author and tracked player row in the Players section: emerald breathing dot + expanding ring (`online`), warm amber (`muted`), ember-orange ring (`kicked`), and steady crimson glow (`banned`).
- **"Action taken" confirmation flash (`ADMIN_ACTION_FLASH_MS = 1400`):** Triggering a local stub moderation action (`Mute`, `Kick`, or confirmed `Ban`) applies `.is-action-flash.flash-<action>` (subtle surface/rim glow + `900ms` sweep + non-blocking `✓ Muted` / `✓ Kicked` / `✓ Banned` pill) to both the targeted chat row and matching player roster row before settling.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `admin-panel.css`, `staff.ts`, `packages/sim`, `packages/render`, and `server/` untouched); zero `fetch(` calls; Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/admin/AdminLivingAccents.test.tsx` (12 tests). Now: sim **362**, app **1445**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Staff Admin / Moderation panel foundation (local stubs)

- **Admin panel (`admin/AdminPanel.tsx`, mounted after `GlobalChatPanel` in `AppShell.tsx`):** floating `Fold#admin-panel` "Admin" (red `STAFF` badge) pinned bottom-left. Three sections: **Chat moderation** (last 8 chat lines, newest first, each with Mute / Kick / Ban; Ban needs a second click "Confirm ban"; buttons disabled on your own lines), **Players** (placeholder + names seen in chat + Refresh stub), **Server status** (placeholder rows + Check status stub). Footer: "Turn off staff tools".
- **Staff gate (`admin/staff.ts`):** panel renders nothing unless `localStorage["sc-staff"] === "1"`. Turn on with `?staff=1` in the URL (saved), off with `?staff=0` or the in-panel button. Local testing switch only, not security.
- **Stubs:** `moderatePlayer(action, player)`, `fetchPlayerList()`, `fetchServerStatus()` only `console.info` and resolve `false` / `null`. Comments name the future endpoints (`POST /api/admin/mute|kick|ban`, `GET /api/admin/players`, `GET /api/admin/status`). Each action shows a small local toast and marks the author row (`muted` / `kicked` / `banned`) for this tab only.
- **Chat feed mirror (`chat/chatFeed.ts`):** tiny read-only store; `GlobalChatPanel` publishes its list on change (one `useEffect`), Admin reads it with `useChatFeed()`. No chat behavior change.
- **Styles:** new `admin/admin-panel.css`. `theme.css`, `packages/sim`, `packages/render`, `server/` untouched. App only.
- **Tests:** added `admin/AdminPanel.test.tsx` (11 tests). Now: sim **362**, app **1433**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Global Chat living identity, just-sent & ready-send accents

- **Living sender pips/crests (`chat/GlobalChatPanel.tsx`, `chat/chat-identity.css`):** Added `resolveChatSenderCrest` rendering distinct miniature `pointer-events: none !important;` crests beside every author name: an imperial gold crown (`sender-self`) on your messages, an amber diamond seal (`sender-herald`) on Herald announcements, and a calm slate shield (`sender-peer`) on other players/NPCs.
- **Soft "just sent" settling accent (`CHAT_JUST_SENT_MS = 2800`):** Newly sent messages carry `.is-just-sent` (`data-just-sent="true"`) and a subtle fading `"sent"` micro-pill (`.sc-chat-just-sent-pill`), lighting the card rim warmly before settling smoothly into `.is-own` over `2.8s`.
- **Ready Send button breathing:** When the draft input contains non-whitespace text, `.sc-chat-send.is-ready` gently breathes (`2.6s`, `data-send-ready="true"`) and remains still when blank/disabled.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `global-chat.css`, `chat-living.css`, `chat-polish.css`, `packages/sim`, `packages/render`, and `server/` untouched); Dusk/Night/Parchment tokens and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/chat/ChatIdentity.test.tsx` (3 tests). Now: sim **362**, app **1422**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Global Chat polish (relative time, own messages, clear, empty state)

- **Relative time on every message:** the time column now reads `now` / `4m` / `2h` / `Yesterday` / `Nov 20` (`formatChatRelative(at, now)` in `chat/globalChat.ts`) and re-renders every 30s (`CHAT_CLOCK_TICK_MS`). Hover shows the full local stamp, e.g. `Nov 25, 09:04` (`formatChatStamp`). Future timestamps (clock skew) read `now`, never negative.
- **Own messages restyled:** `isOwnMessage(msg, author)` (local flag, or author name match for when a server echoes messages back). Own rows get `.is-own`: inset 18px from the left, the gold edge moves from the left to a 3px right edge, a faint gold tint fades in from the right, the author name turns gold, and unsent rows carry a small `ONLY YOU` pill. Night chrome uses steel blue instead of gold.
- **Clear button (testing):** a small `Clear` link in the panel footer empties this tab's chat. Disabled when the list is empty. The empty state offers `Restore sample messages`.
- **Empty state:** dashed card, `✦` glyph, "The hall is quiet." and a hint, instead of a blank list.
- **Local-only note:** now a `LOCAL` badge plus "Only you see these. Chat clears on reload." on one footer row with Clear.
- **Server seam unchanged:** `sendToServer()` is still the only server call site in the panel and still a no-op that resolves `false`.
- **Styles:** new `chat/chat-polish.css`. `theme.css`, `packages/sim`, `packages/render`, `server/` untouched. App only.
- **Tests:** added `chat/ChatPolish.test.tsx` (8 tests). Now: sim **362**, app **1419**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Living Global Chat accents pass

- **Presence pip (`chat/GlobalChatPanel.tsx`, `chat/chat-living.css`):** Added a softly breathing emerald `.sc-chat-presence-pip` with a gentle concentric pulse ring beside `"Global Chat"` on the floating panel header (visible open or folded; `pointer-events: none !important;`).
- **New-message arrival glow (`detectNewChatMessageId`, `CHAT_ARRIVAL_MS = 900`):** When a new message arrives after initial mount, `.sc-chat-fold.has-new-message` briefly glows and sweeps a soft warm-gold shimmer across `.sc-fold-head::after` (`900ms`, brightening the presence pip halo).
- **Gentle row entrance:** Newly appended rows receive `.is-entering`, sliding softly upward and fading in (`260ms`) with a delicate `720ms` settling edge glow while seed messages remain calm on first paint.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `global-chat.css`, `packages/sim`, `packages/render`, and `server/` untouched); `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` guards across Dusk, Night, and Parchment themes.
- **Tests:** Added `packages/app/src/chat/ChatLivingAccents.test.tsx` (3 tests). Now: sim **362**, app **1411**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-25 — Global Chat panel (local only)

- **New floating `Fold#global-chat` "Global Chat" (`chat/GlobalChatPanel.tsx`):** fixed to the bottom-right corner (`z-index: 110`, under the sticky chrome bar at 120), 320px wide (narrower on small screens), on every tab. Mounted once at the end of `AppShell.tsx`. Folded bar reads `N · <last author>`. `noisy`, so it starts open on the first visit and closed after that; open/closed is remembered in `sc-fold:global-chat` and it follows Compact.
- **Messages:** 3 seed messages (`SEED_CHAT` in `chat/globalChat.ts`), a text input (max 240 chars) and a Send button (disabled while blank; Enter also sends). The list scrolls (max 220px) and keeps the newest 50.
- **Local send:** Send cleans the text, appends it to component state as a `local` message (gold left edge), clears the input, then calls `sendToServer(msg)`, a placeholder that does nothing and resolves `false`. No fetch, nothing in the save; chat resets on reload.
- **Styles (`chat/global-chat.css`):** placement, list and form on top of `.sc-fold` / `.sc-work-card`, using the chrome palette variables so Dusk / Night / Parchment all apply. `theme.css` untouched.
- **Unchanged:** `packages/sim`, `packages/render`, `server/`, save format.
- **Tests:** `chat/GlobalChatPanel.test.tsx` (7). Now: sim **362**, app **1408**, server **158** (+1 skip), app build clean.

## 2026-11-24 — Living news polish & light server readiness pass

- **News card living accents (`news/GameNewsPanel.tsx`, `news/news-living.css`):** Added a breathing `.sc-news-pip` beside each title (warm gold for Major, slate-silver for Minor, extra halo on the newest card), a miniature stamped `.sc-news-date-seal` wax emblem around `<time>`, and a gentle `-1px` hover lift with corner sheen (`::after`, `pointer-events: none !important;`).
- **"What's new" unread tab badge (`news/newsState.ts`, `news/NewsUnreadBadge.tsx`, `AppShell.tsx`):** Tracks the newest seen entry id in `localStorage` (`sc-news-seen-id`, broadcast via `sc-news-seen-change`). Renders a compact `New` pill badge with a softly pulsing dot on the Crown tab whenever unread items exist, and marks news seen on Crown tab mount.
- **Server-feed placeholder (`news/gameNews.ts`):** Added `NEWS_ENDPOINT_PLACEHOLDER: string | null = null` and `getActiveNewsFeed()` (currently returning local `GAME_NEWS`) with comments marking the future server-fetched endpoint seam without issuing any network requests.
- **Unchanged invariants & accessibility:** Dedicated CSS (`theme.css`, `game-news.css`, `packages/sim`, `packages/render`, and `server/` untouched); `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` guards across Dusk, Night, and Parchment themes.
- **Tests:** Added `packages/app/src/news/NewsLivingPolish.test.tsx` (4 tests). Now: sim **362**, app **1401**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-24 — Game News panel (Crown tab)

- **New `Fold#crown-news` "Game News" at the top of the Crown tab (`news/GameNewsPanel.tsx`):** a list of short update cards, newest first. Each card shows a title, a Major / Minor tag, the date ("Nov 24, 2026") and 2–4 short lines. Folded title bar reads `N updates · <newest title>`. Not `noisy`, so it starts open; open/closed is remembered in `sc-fold:crown-news` and it follows Compact like every other fold.
- **Data (`news/gameNews.ts`):** a plain `GAME_NEWS` array in the app (no server, no fetch). Seeded with **6** entries for what shipped on 2026-11-24: layout priority (major), Ledger fold (minor), board presence (major), living board accents (minor), Hold density (minor), HUD micro-feedback (minor). Helpers: `sortedNews`, `newsSummary`, `formatNewsDate`.
- **Styles (`news/game-news.css`):** layout, kind tags and body text on top of `.sc-work-card`; gold left edge for Major. `theme.css` untouched.
- **Unchanged:** `packages/sim`, `packages/render`, `server/`, save format.
- **Tests:** `news/GameNewsPanel.test.tsx` (7). Now: sim **362**, app **1397**, server **158** (+1 skip), app build clean.

## 2026-11-24 — Living HUD micro-feedback pass (resources, Fold headers, active tab)

- **Resource cell micro-feedback (`hud/ResourceHud.tsx`, `hud/hud-micro-feedback.css`):** Added `detectResourceMicroPulse` (`income-up`, `became-full`, `became-empty`, never firing on first paint) driving a `680ms` (`HUD_PULSE_MS`) `pointer-events: none` `.sc-hud-cell-flash` highlight when income ticks up or a store hits full/bare, alongside gentle breathing perimeter glows on `.is-full` and `.is-empty` cells.
- **Fold title bar motion (`hud/Fold.tsx`, `hud-micro-feedback.css`):** Added `data-fold-motion="expanded|collapsed"` (`FOLD_HEAD_PULSE_MS = 320`) triggering a soft horizontal sheen sweep across `.sc-fold-head::before`, a subtle caret nudge animation, and delicate caret hover cues without changing `Fold` rules or `localStorage` keys.
- **Light active tab treatment (`hud-micro-feedback.css`):** Added a subtle breathing top sheen on `.sc-tabs-bar .sc-tab.active::before` (`4.4s` ease-in-out) with a `-0.5px` lift while dimming inactive tabs slightly (`0.88` -> `1` on hover/focus) and leaving `theme.css`'s notch and lantern untouched.
- **Unchanged invariants & accessibility:** Dedicated CSS only (`theme.css`, `packages/sim`, `packages/render`, and `server/` untouched); strict `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` guards across Dusk, Night, and Parchment themes.
- **Tests:** Added `packages/app/src/hud/HudMicroFeedback.test.tsx` (3 tests). Now: sim **362**, app **1390**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-24 — Hold view density pass

- **Tighter chrome on the Hold band (`hud/hold-density.css`):** when the camera is on Hold, the same trims the Board band already had (title 18→16px, one-line subtitle with ellipsis, status banner margin 4px, tabs gap 6 / margin 6 / tab padding 5×12), plus shell top padding 20→12px. The stores strip goes to two lines per cell (name, then stock + income side by side): the decorative glyph strip and the tiny STOCK / INCOME labels are hidden, ledger margin 12→6px, cell padding 6/7→3px. Income stays visible on Hold (Compact still hides it, as before). The hold canvas starts about **80px higher** (estimated from CSS, not measured in a browser); canvas size and 14:9 shape unchanged.
- **Clearer Hold / Board toggle (`hud/HoldDensity.tsx` `BandToggle`):** the single "🏰 Hold" / "🗺️ Board" button is now a two-segment pill that always names both modes; the live one is lit (green for Hold, gold for Board), the other is dimmed. Still one button calling the same `toggleCameraBand`.
- **Hold tag (`HoldFocusTag`):** a small green "HOLD" pill over the canvas on Hold, twin of Board's gold "BOARD FOCUS" tag, and a faint green canvas border on Hold (gold stays on Board). `pointer-events: none`, `aria-hidden`.
- **Unchanged:** camera math, hit-testing, Fold panels, Compact, `theme.css`, `packages/sim`, `server/`.
- **Tests:** `hud/HoldDensity.test.tsx` (4). Now: sim **362**, app **1387**, server **158** (+1 skip), app build clean.

## 2026-11-24 — Living board accents & tactile province selection pass

- **Quiet ambient board life (`hud/BoardLivingAccents.tsx`, `hud/board-living-accents.css`, `BoardLiving.tsx`):** Added deterministic, low-opacity ambient accents across seen keeps (`listKeepAccents`, capped at 8 hearth halos + rising sparks) and natural terrain tiles (`listTerrainAccents`, capped at 10 sparse wood fireflies, shore glints, ridge glints, and meadow wisps). Opacities, colors, and breathing cadence (`4.8s`–`6.4s`) gently follow time of day (`dawn`/`day`/`dusk`/`night`) and active music playback via `useNowPlaying()`.
- **Tactile province selection & atlas hover feedback (`resolveProvinceSelectionFeedback`, `board-living-accents.css`):** Selecting a tile now triggers a one-shot isometric diamond settle ripple (`sc-select-ripple-out`), an ownership/visibility-tinted inner ground sheen (`player` gold, `rival` crimson, `fog` cool silver, `neutral` ivory-gold), a lifted sunward bevel edge highlight, and four N/E/S/W vertex ticks, plus a gentle `-1px` gold-rimmed hover lift on `.sc-atlas-card`.
- **Unchanged invariants:** Zero changes to camera math (`packages/render`), hit-testing, `theme.css`, `packages/sim`, or `server/`. Strict `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/BoardLivingAccents.test.tsx` (3 tests). Now: sim **362**, app **1383**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-24 — Board presence pass

- **Bigger board on the Board band (`hud/board-focus.css`):** when the camera is on Board, `.sc-map-canvas-container` breaks out of the 760px panel: width `max(100%, min(1120px, 100vw - 56px, (100vh - 150px) × 14/9))`, centred with negative side margins. The canvas keeps its 14:9 shape (CSS scale only), so on a 1920×1080 browser the board goes from 760×488 to 1120×720 (+232px tall, about +48%). It never gets smaller than before. The inline `maxWidth: 900` moved to `.sc-board-frame` in CSS, and the Board band lifts that cap.
- **Tighter chrome above the board (Board band only):** title 16px, subtitle on one line with ellipsis, tabs bar gap 6px / margin 6px, tab padding 5px 12px, status banner margin 4px. Saves roughly 10–25px depending on width.
- **Focus treatment (`hud/BoardFocus.tsx`):** `<BoardFocusFrame visible={cameraBand === "board"} />` adds a soft edge (gold hairline, darkened inner rim, four gold corner brackets) and a small pill tag at the top left that reads "BOARD FOCUS", with a slowly breathing amber dot. Both are `aria-hidden` and `pointer-events: none !important`. Outside Compact the canvas also gets a faint gold outer glow; Compact keeps its own glow from `fold-polish.css`. Reduced motion turns off the fade-in and the breathing dot.
- **Board stays put:** the province inspect card, study tree and tab body are wrapped in `.sc-below-board` with `overflow-anchor: none` (the board container keeps `overflow-anchor: auto`), so a card opening or closing below can't scroll the board away. On the Board band `.sc-below-board` has `min-height: 45vh`, so a tab switch or the Loading fallback can't shrink the page and drag the scroll position.
- **Unchanged:** camera math, hit-testing (`getBoundingClientRect` scaling in render), Compact rules, `theme.css`, `packages/sim`, `server/`.
- **Tests:** `hud/BoardFocus.test.tsx` (4). Now: sim **362**, app **1380**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-24 — Visual polish pass on collapsible Fold panels and Compact mode

- **Soft open/close motion (`hud/Fold.tsx`, `hud/fold-polish.css`):** Wrapped `.sc-fold-body` inside `.sc-fold-reveal` (`display: grid`) with `220ms` cubic-bezier grid-row + opacity + `-4px` glide-in opening and a `180ms` (`FOLD_CLOSE_MS`) visual close fade before unmounting on close, keeping reduced-motion guards (`@media (prefers-reduced-motion: reduce)`) and zero layout snap.
- **Cleaner folded summary styling (`fold-polish.css`):** Raised `.sc-fold-summary` contrast when collapsed (`.sc-fold.is-closed .sc-fold-summary`) with a crisp warm text tone, a subtle gold left-edge bar, and a faint translucent highlight across Dusk, Night, and Parchment chrome themes.
- **Compact board-focus glow & vignette (`:root.sc-compact`):** Added a soft `pointer-events: none !important;` peripheral viewport vignette (`.sc-shell::after`), radial board halo (`.sc-map-canvas-container::before`), and subtle gilded focus shadow on `.sc-map-canvas` while slightly muting closed fold headers so the board clearly holds focus.
- **Unchanged invariants:** Zero changes to `Fold` behavior, `localStorage` keys (`sc-fold:<id>`, `sc-fold-seen:<id>`, `sc-compact`), `theme.css`, `layout-priority.css`, `packages/sim`, or `server/`.
- **Tests:** Added `packages/app/src/hud/FoldPolish.test.tsx` (2 tests). Now: sim **362**, app **1376**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-24 — Kingdom tab flow pass: Raise / Improve fold, one-row season claim

- **Raise / Improve (`hud/RaiseImproveFold.tsx`):** the build picker, the picked building's blurb, and the old "Raising" and "Improving" grids are now one `Fold` (`id="kingdom-raise"`, calm: starts open, saved in `sc-fold:kingdom-raise`, follows Compact). Folded title bar: `Picked: <name>` (or `N affordable`) `· N raising · N improving`. Works underway are one short row each (tag, name, `→ lv N`, seconds left, Cancel) instead of two headed card grids. Picker chips are one line, 7 across on a 900px board (was 5 across, two lines each); afford state is the left border plus a dot, and the words stay for screen readers. The picked chip still says "Picked — tap a plot".
- **Season claim (`SeasonClaimLine.tsx`, `season-claim-line.css`):** one row, no wrap. Text trims with an ellipsis (full line in the tooltip); Claim button stays on the right (26px tall, 30px on phones). Same text, same sim call.
- **Unchanged:** build / upgrade / repair / cancel math and calls, Standing works, People, Market, Flags, Realm notes. No `packages/sim` or `server/` edits; `theme.css` untouched (new `kingdom-flow.css`).
- **Space (estimated from CSS at 900px, one raise + one improvement underway):** Kingdom tab body under the board ~670px → ~210px open, ~85px folded. Standing works / People / Market sit ~460px higher.
- **Tests:** `hud/RaiseImproveFold.test.tsx` (5). Now: sim 362, app 1374, server 158, app build clean.

## 2026-11-24 — Ledger of Crowns folds

- **`LedgerPanel.tsx`:** the Crown tab's Ledger of Crowns is now a `Fold` (`id="crown-ledger"`, noisy). Click the "Ledger of Crowns" title bar to open / close; choice saved in `sc-fold:crown-ledger`; starts folded after the first visit. Folded summary: `N entries · <newest entry>` (trimmed at 48 chars) or "No entries yet". Follows the Compact toggle like the other folds.
- **Unchanged:** ledger data, merge with save audit, `LedgerCard` rows and quill pips. No `packages/sim` or `server/` edits; `theme.css` untouched (small margin rule in `layout-priority.css`).
- **Tests:** `LedgerPanel.test.tsx` (3). Now: sim 362, app 1369, server 158, app build clean.

## 2026-11-24 — Layout priority pass: board first, foldable panels, Compact mode

- **Board first (`AppShell.tsx`):** above the board now: one header row (title + Pause / speed / music toggle), the hold subtitle, the stores strip, the primer, the status line, the tab bar. The **province inspect card** and the **study tree** (`ResearchBar`, moved out of `TutorialBanner.tsx`) now render **below** the board, before the tab body.
- **Foldable panels (`hud/Fold.tsx`):** one click header with a caret, title and a short summary that stays visible when closed. Choice saved per panel in `sc-fold:<id>`. "Noisy" panels start closed once the player has seen them once (`sc-fold-seen:<id>`). Folded: Primer (calm), Study tree (noisy), Kingdom → Realm notes (noisy), Standing works (noisy), Flags (calm), People (noisy), Market (noisy); World → Holds on the Board (noisy), Market & auction (noisy); Crown → Events (noisy), Achievements (noisy).
- **Compact toggle (`ChromeDock.tsx`):** new top-bar button. On: folds every panel, hides the income row and glyphs in the stores strip, tightens spacing; saved in `sc-compact`. Off: unfolds every panel.
- **Board band:** with the camera on Board (`.sc-band-board`), the stores strip shrinks to name + amount.
- **Top chrome:** Hold/Board button label shortened (`🏰 Hold → 🗺️`), row gap 10 → 6 px, padding trimmed. Music panel, ThemeDock, Holiday unchanged in place and behavior.
- **Scope:** app only, styles in new `layout-priority.css` (`theme.css` untouched). No `packages/sim` or `server/` edits.
- **Tests:** `hud/Fold.test.tsx` (7). Now: sim 362, app 1366, server 158, app build clean.

## 2026-11-24 — Source-based board music lighting, playing pulse & light weather response

- **Source-based board & map lighting (`BoardMusicLighting.tsx`, `board-music-lighting.css`, `BoardLiving.tsx`):**
  - Reads `useNowPlaying()` (`packages/app/src/nowPlaying.ts`) and pairs with `<html data-music-playing="true" data-music-source="...">` rules in dedicated `board-music-lighting.css` (`theme.css` untouched):
    - **Travis (`source="travis"`):** Warmer gold ambient wash and rim halo (`5.8s` gentle breathing pulse).
    - **Lofi (`source="lofi"`):** Cooler dusk indigo-slate ambient lighting (`7.4s` gentle breathing pulse).
    - **Realm (`source="realm"`):** Follows the active season palette (`Spring` emerald, `Summer` sunlit gold, `Autumn` harvest amber, `Winter` cool frost).
  - Applies soft pulsing lighting across both the isometric board SVG overlay (`BoardLiving.tsx`, layer `0.98`) and the map canvas frame (`html[data-music-playing="true"] .sc-map-canvas-container > div::before`, leaving `.sc-map-controls`, `MusicPanel`, and `ThemeDock` uncovered).
- **Light weather / particle response (`WeatherOverlay.tsx`):** Computes `resolveMusicWeatherResponse(...)` from `useNowPlaying()` so playing music gently boosts rain/snow particle density (`1.25×`) and alpha (`1.12×`), or floats `14` subtle source-tinted light motes on clear skies (suppressed when paused or when `prefers-reduced-motion: reduce)` matches).
- **Invariants & accessibility:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, `packages/app/src/theme.css`, `MusicPanel.tsx`, `music-panel.css`, or `ThemeDock.tsx`. Strict `pointer-events: none !important;` and `user-select: none;` across overlays, plus `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Added `packages/app/src/hud/BoardMusicLighting.test.tsx` (4 tests) covering source/season lighting resolution, SVG/BoardLiving integration, `WeatherOverlay` particle boost, and CSS isolation. Now: sim **362**, app **1359**, server **158** (+1 symlink skip on Windows), app build clean.

## 2026-11-24 — Music panel: one picker for every track, now-playing hooks

- **Visible song picker (`MusicPanel.tsx`, `music-panel.css`):** a gold chip in the top bar (where the old Music / Lofi dropdowns were) with a play / pause button and the current track and artist. Clicking it opens a list of all 34 tracks: Travis Brown (*All We Know*, *Holding On*), the Realm score (synth, follows season / holiday), and the 31 HoliznaCC0 lofi tracks. Previous / play / next, a volume slider with %, a clear gold active row and a small equalizer while playing. Closes on outside click or Esc.
- **Why:** before this the lofi track list only appeared after switching the Music dropdown from Off (the default) to Lofi, so most players never saw a way to pick songs.
- **Travis Brown player (`travisMusic.ts`):** two recorded tracks with their own `<audio>`. Playing one sets the `sc-music` mode Off; turning Lofi or Realm on pauses Travis, so only one source plays.
- **Persistence:** last chosen track in `sc-music-last-track` (e.g. `travis-1`, `lofi-7`, `realm`); one shared volume in `sc-music-volume` (Travis + Lofi). Never autoplays.
- **Now-playing hooks (`nowPlaying.ts`):** `getNowPlaying()`, the `sc-now-playing` window event, `useNowPlaying()`, and `<html data-music-playing data-music-track-id data-music-source>` for later visual work.
- **Reactive layer fixed:** `MusicReactiveLayer` now reacts to Travis Brown tracks too (gold for *All We Know*, slate for *Holding On*). Before it only read `music.ts`, so those palettes never showed.
- **Cleanup:** removed `lofi-a.ogg` / `lofi-b.ogg` from `LOFI_FILES` (files never existed, so the lofi loop hit a 404 after track 33); removed the old `MusicDock` / `LofiDock` UI and `lofi-dock.css` (`useMusicMode` stays). Lofi volume is no longer hard-coded (0.38 / 0.7).
- **Scope:** app only. No edits to `packages/sim` or `server/`. ThemeDock, primer and resource strip untouched.
- **Tests:** `MusicPanel.test.tsx` (9). Now: sim 362, app 1355, server 158, app build clean.

## 2026-11-24 — Living culture banner on culture line and home keep (bakeoff/gemini-culture-line)

- **Living culture banner (`LivingCultureBanner` & `HomeKeepCultureBanner`):** Created `packages/app/src/hud/LivingCultureBanner.tsx` and `packages/app/src/hud/living-culture-banner.css`:
  - **Culture-reactive colors & patterns (`resolveCultureBannerDescriptor`, `readCultureBannerState`):** Maps all 10 `CULTURES` (`western`, `woodland`, `desert`, `steppe`, `tide`, `mist`, `glen`, `salt`, `fen`, `peak`) to canonical `palette.tabard` fills, complementary trim/aura colors, and 10 distinct heraldic banner patterns (`chevron`, `pine`, `diamond`, `stripe`, `wave`, `band`, `check`, `saltire`, `reed`, `peak`) with gentle flutter and shimmer animations.
  - **Culture line (`CultureLine.tsx`, `CultureCrestPip.tsx`):** Mounts `<LivingCultureBanner />` inside the culture line text span next to `Culture ·` (preserving `<button>` indexing in `CultureLine.test.tsx`) and imports `living-culture-banner.css` via `CultureCrestPip.tsx` so `.sc-culture-status-line .sc-culture-status-icon` glows softly too.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepCultureBanner state={state} />` (`5.14. Living Culture Banner on Home Keep`) flying above the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css` (and zero edits to `CultureStatusLine.tsx`, `KingdomTab.tsx`, or `ProvinceInspect.tsx`). Strictly `pointer-events: none !important;` and `user-select: none;` on all banner layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingCultureBanner.test.tsx` (5 tests) verifying all 10 culture patterns/colors, `LivingCultureBanner`, `CultureLine` integration, `HomeKeepCultureBanner` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-22 — Living age seal on age line and home keep (bakeoff/gemini-age-line)

- **Living age seal (`LivingAgeSeal` & `HomeKeepAgeSeal`):** Created `packages/app/src/hud/LivingAgeSeal.tsx` and `packages/app/src/hud/living-age-seal.css`:
  - **Age-progressive glow & palette shift (`resolveAgeSealDescriptor`, `readAgeSealState`):** Scales aura glow opacity (`0.22` → `0.96`), quickens pulse/shift cadence (`5.2s` → `2.2s`, `2.0s` when ready to ascend), adds tier pips and diamond star glints, and shifts epoch seal colors across tiers `0`–`4+` from `flags.prestige_level` and `canAscend(state)` (with celestial sapphire styling for shared holds).
  - **Age line (`AgeLine.tsx`, `PrestigeLine.tsx`):** Mounts `<LivingAgeSeal />` beside the age/prestige line (in standard and shared realms) and styles `.sc-age-status-line .sc-age-status-icon` tiers cleanly inside `living-age-seal.css`.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepAgeSeal state={state} />` (`5.13. Living Age Seal on Home Keep`) on the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css` (and zero edits to `KingdomTab.tsx` / `ProvinceInspect.tsx`). Strictly `pointer-events: none !important;` and `user-select: none;` on all seal layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingAgeSeal.test.tsx` (5 tests) verifying progressive descriptors, `LivingAgeSeal`, `AgeLine` & `PrestigeLine` integration, `HomeKeepAgeSeal` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-21 — Living lectern pip on research line and home keep (bakeoff/gemini-research-line)

- **Living lectern pip (`LivingLecternPip` & `HomeKeepLecternPip`):** Created `packages/app/src/hud/LivingLecternPip.tsx` and `packages/app/src/hud/living-lectern-pip.css`:
  - **Active lectern glow & page turn:** Reads `RESEARCH`, `researchTicksLeft`, and `researchDone` via `summarizeActiveStudy`. Renders an illuminated open folio lectern (`is-active` with radial glow aura, subtle spark glint, and sweeping page-turn animation across the spine) while a study is active, and a quiet slate lectern (`is-idle`) when no study is running.
  - **Research line & lectern (`StudyLine.tsx`, `ResearchBar.tsx`, `ScrollPip.tsx`):** Mounts `<LivingLecternPip />` on `StudyLine` (`Studies ...`) and `ResearchBar` (`Lectern ...`), and adds isolated `.sc-research-status-line` active/idle glow styling in `living-lectern-pip.css` imported by `ScrollPip.tsx`.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepLecternPip state={state} />` (`5.12. Living Lectern Pip on Home Keep`) on the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css` (and zero edits to `KingdomTab.tsx` / `ProvinceInspect.tsx`). Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingLecternPip.test.tsx` (5 tests) verifying `summarizeActiveStudy`, idle vs. active pip rendering, `StudyLine` / `ResearchBar` integration, `HomeKeepLecternPip` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-19 — Living scroll pip on quests line and home keep (bakeoff/gemini-quests-line)

- **Living quest scroll pip (`LivingQuestScrollPip` & `HomeKeepQuestScrollPip`):** Created `packages/app/src/hud/LivingQuestScrollPip.tsx` and `packages/app/src/hud/living-quest-scroll-pip.css`:
  - **Active scroll unroll & glow:** Reads `listQuests(state)` via `summarizeActiveQuests` (`active` unclaimed count, `ready` claimable count, and `"open" | "ready" | "idle"` status). Renders an unrolling, glowing parchment scroll (`is-active` with gentle unroll sway, bottom roller drift, radial aura, and golden glint, brighter when ready to claim) while any quest remains active, and a quiet slate scroll (`is-idle`) once all quests are claimed.
  - **Quests line & panel (`QuestPanel.tsx`, `ScrollPip.tsx`):** Mounts `<LivingQuestScrollPip />` in the `Quests` header of `QuestPanel`, and adds isolated `.sc-scroll-pip-aura` glow and `.sc-quests-status-line` active unroll/glow styling in `living-quest-scroll-pip.css` imported by `ScrollPip.tsx`.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepQuestScrollPip state={state} />` (`5.11. Living Quest Scroll Pip on Home Keep`) above the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css` (and zero edits to `KingdomTab.tsx` / `ProvinceInspect.tsx`). Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingQuestScrollPip.test.tsx` (5 tests) verifying `summarizeActiveQuests`, idle vs. open vs. ready rendering, `QuestPanel` / `ScrollPip` integration, `HomeKeepQuestScrollPip` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-19 — Living omen pip on events line and home keep (bakeoff/gemini-events-line)

- **Living event omen pip (`LivingEventOmenPip` & `HomeKeepOmenPip`):** Created `packages/app/src/hud/LivingEventOmenPip.tsx` and `packages/app/src/hud/living-omen-pip.css`:
  - **Active omen shift & glow:** Reads the current `EVENT_PERIOD` world event via `activePeriodEvent` (`getEventLog` + `last_event`/`last_event_tick` fallback) and resolves event-type palettes via `resolveActiveOmenPalette` (`harvest`, `timber`, `spoil`, `levy`, `tribute`). Renders a shifting/glowing omen medallion (`is-active` with breathing radial aura, subtle hue-shift/pulse, and spark glint) while an event is in force, and a quiet slate medallion (`is-idle`) before the first event or on a stale period.
  - **Events line & panel (`EventAdvanced.tsx`, `EventPanel.tsx`, `OmenPip.tsx`):** Mounts `<LivingEventOmenPip />` on `EventNextCard` (`Next event`) and `EventPanel` (`Latest event`), and adds isolated `.sc-events-status-line` active/idle glow & shift styling in `living-omen-pip.css` imported by `OmenPip.tsx`.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepOmenPip state={state} />` (`5.10. Living Omen Pip on Home Keep`) above the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css` (and zero edits to `KingdomTab.tsx` / `ProvinceInspect.tsx`). Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingEventOmenPip.test.tsx` (5 tests) verifying `activePeriodEvent`, shifting event palettes, idle vs. active rendering, `EventNextCard` / `EventPanel` integration, `HomeKeepOmenPip` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-17 — Living decree seal pip on decrees line and home keep (bakeoff/gemini-decrees-line)

- **Living decree seal pip (`LivingDecreePip` & `HomeKeepDecreePip`):** Created `packages/app/src/hud/LivingDecreePip.tsx` and `packages/app/src/hud/living-decree-pip.css`:
  - **Active decree glow & flicker:** Reads `DECREES` and `decreeActive(state, id)` via `countActiveDecrees` and `firstActiveDecreeId`. Renders a golden molten wax seal (`is-active`) with breathing radial aura and flickering flame star while at least one decree is active, and a calm slate seal (`is-idle`) when no decrees are sworn.
  - **Decrees line & panel (`DecreeHint.tsx`, `DecreesPanel.tsx`, `WaxSealPip.tsx`):** Mounts `<LivingDecreePip />` on `DecreeHint` and the `Royal decrees` heading in `DecreesPanel`, and adds the living `.sc-wax-seal-aura` glow + flicker keyframes to `WaxSealPip` (`is-lit`).
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepDecreePip state={state} />` (`5.9. Living Decree Seal Pip on Home Keep`) on the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingDecreePip.test.tsx` (5 tests) verifying active decree counting, idle vs. active pip rendering, `DecreeHint` / `DecreesPanel` / `WaxSealPip` integration, `HomeKeepDecreePip` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-15 — Living stamp pip on stamps line and home keep (bakeoff/gemini-stamps)

- **Living stamp pip (`LivingStampPip` & `HomeKeepStampPip`):** Created `packages/app/src/hud/LivingStampPip.tsx` and `packages/app/src/hud/living-stamp-pip.css`:
  - **Active stamp pulse & glow:** Renders a crimson-and-gold royal wax-seal pip (`is-active`) with a breathing radial aura when at least one stamp is present (`view.stamps.length > 0` or `countActiveStamps(state) > 0`), and a calm dormant seal (`is-idle`) when unstamped.
  - **Stamps line (`HoldStatusStack.tsx`, `JoinHoldCard.tsx`):** Mounts `<LivingStampPip />` beside the `Stamps` status row and the `Stamps` section heading.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepStampPip state={state} />` (`5.8. Living Stamp Pip on Home Keep`) on the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/LivingStampPip.test.tsx` (5 tests) verifying stamp counting, idle vs. active rendering, `HoldStatusStack` & `JoinHoldCard` integration, `HomeKeepStampPip` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-15 — Living culture crest pip on culture line and home keep (bakeoff/gemini-culture)

- **Living culture crest pip (`CultureCrestPip` & `HomeKeepCultureCrest`):** Enhanced `packages/app/src/hud/CultureCrestPip.tsx` and created `packages/app/src/hud/culture-crest-pip.css`:
  - **Culture-reactive pulse & color shift:** Uses `playerCultureId(state)` and `getCulture(cultureId).palette.tabard` to pulse and shift shield aura, border, and field colors across all 10 cultures.
  - **Culture line (`CultureLine.tsx`):** Displays the pulsing `<CultureCrestPip />` beside the current culture line on the Kingdom tab.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepCultureCrest state={state} />` (`5.7. Living Culture Crest Pip on Home Keep`) on the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** Updated `packages/app/src/hud/CultureCrestPip.test.tsx` (5 tests) verifying all 10 culture crests, `CultureLine` integration, `HomeKeepCultureCrest` & `BoardLiving` integration, `pointer-events: none`, and CSS isolation.

## 2026-11-15 — Living prestige crown/seal pip on prestige line and home keep (bakeoff/gemini-prestige)

- **Living prestige crown/seal pip (`PrestigeCrownPip` & `HomeKeepCrownPip`):** Created `packages/app/src/hud/PrestigeCrownPip.tsx` and `packages/app/src/hud/prestige-crown-pip.css`:
  - **Escalating prestige glow & pulse (`resolvePrestigeCrownDescriptor`):** Scales glow opacity (`0.18` → `0.95`), aura radius, gem accents, and pulse cadence (`5.5s` → `2.0s`) across prestige tiers `0`–`4+` from `state.flags.prestige_level`.
  - **Prestige line (`AgeLine.tsx`):** Renders `<PrestigeCrownPip prestige={dawn} size={16} />` next to the prestige status line for both standard and shared realms.
  - **Home keep (`BoardLiving.tsx`):** Mounts `<HomeKeepCrownPip state={state} />` (`5.6. Living Prestige Crown Seal on Home Keep`) above the player's home keep on the isometric board.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all pip layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/PrestigeCrownPip.test.tsx` (5 tests) verifying escalating glow/pulse descriptors, `pointer-events: none`, `AgeLine` integration, `HomeKeepCrownPip` & `BoardLiving` integration, and CSS isolation.

## 2026-11-14 — Study tree map on the lectern (wave/research-tree, not merged)

- **Study tree (`ResearchTreeMap`):** New `packages/app/src/ResearchTreeMap.tsx` and `packages/app/src/research-tree-map.css`, mounted at the top of the lectern in `ResearchBar.tsx`, above the "First studies" and "Deeper studies" card sections.
  - **Branches:** Six rows, one per first study that a deeper study builds on: Husbandry → Crop rotation, Forestry → Timber framing, Masonry → Fortification, Logistics → Supply trains, Surveying → Cartography, Drill → Quartermastery. The four first studies with no deeper study (Fieldcraft, Screening, Horse lore, Siege craft) sit in a "Stand alone" group under the branches.
  - **Prerequisite line:** The line between a first study and its deeper study is grey and dashed until the first study is known, then solid gold.
  - **Node states:** Known (✓), Studying (◔), Ready (●), Waiting (○), Sealed (✗), with a legend. One short line per node: `Known`, `42% · 12s left`, `Ready · 18s to study`, `Lectern busy`, `Short 15 food`, or `Needs Husbandry, Keep II` (every unmet gate, first study first).
  - **Progress:** A bar on each node (full when known, the running percent while studying) and a header line such as `3 of 16 known · studying Masonry 42%` with a meter.
  - **Jump to card:** Clicking a node scrolls to that study's full card and outlines it for about 1.6 seconds. The map has no Study or Cancel control of its own.
  - **Narrow widths:** Under 400px of lectern width the deeper study drops under its first study, joined by an elbow line (CSS container query).
- **Unchanged:** All sixteen study cards, the Study and Cancel buttons, the tier headings and every research number. Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`.
- **Tests:** New `packages/app/src/ResearchTreeMap.test.tsx` (12 tests): branch shape against the sim's `researchRequires`, every node state, the summary line, the rendered markup, that the cards and buttons are still in place under the map, and that the stylesheet is scoped, has no animation, and keeps decorative layers click-through. Totals on this branch: sim 362, app 1148, server 158.
- **Not verified:** Not opened in a browser. Layout is covered by static-markup tests only.

## 2026-11-13 — Weather status line on the Kingdom tab and inspect card (wave/weather)

- **Weather line (`WeatherLine`):** New `packages/app/src/hud/WeatherLine.tsx` and `packages/app/src/hud/weather-line.css`. Reads `Weather · <Clear|Rain|Storm|Snow> · <sight effect> · <march effect> · <gather effect>` with a small sky icon.
  - **Sight effect:** Storm and snow show how far the keep sees now and how far it would see under a clear sky, for example `Sight: keep sees 3 tiles out, down from 5`. Clear and rain show `Sight: normal`.
  - **March effect:** Rain shows `Marches: 20% slower`, storm `Marches: 40% slower`. Clear and snow show `Marches: normal`.
  - **Gather effect:** Rain shows `Gather hauls: 10% less`, storm `Gather hauls: 25% less`. Clear and snow show `Gather hauls: normal`.
  - **Where:** Kingdom tab, directly under the day/night line. Province inspect card, directly under the day/night line, on seen tiles only.
- **No rule changes:** All weather math is untouched. Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`.
- **Tests:** New `packages/app/src/hud/WeatherLine.test.tsx` (19 tests). The sky roll and the three effect tables are display-only copies, so the tests read the sim's own `systems/weather.ts` and check the roll over 300 seeds, every factor, and the sight reach against `isProvinceSeen` tile by tile.
- **Known gap, not changed here:** the board and atlas weather drawing (`resolveAtmosphereWeather` in `packages/render`) looks for a `weatherFor` export on the sim, does not find one, and falls back to a sky guessed from the season. The drawn sky can therefore differ from the sky the rules use. The new line always shows the rules' sky.

## 2026-11-13 — Subtle living day-night wash and night building lantern glows (bakeoff/gemini-day-night)

- **Living isometric board day-night wash (`BoardDayNight`):** Created `packages/app/src/hud/BoardDayNight.tsx` and `packages/app/src/hud/board-day-night.css`, mounted in `BoardLiving.tsx` (`0.95. Living Day-Night Wash & Night Building Lanterns`):
  - **Day-night atmospheric wash (`resolveDayNightDescriptor`):** Uses `dayPhase(state)` from `@second-crown/sim` to shift the board's ambient wash (`.sc-board-day-night-wash`) and seen isometric tile tints (`.sc-board-day-night-tile`) from warm dawn/daylight (`#fef08a` / `#fde047`) and amber dusk (`#fb923c` / `#6366f1`) to cool moonlit night (`#1e3a8a` / `#38bdf8`).
  - **Night lantern glows on finished buildings (`listFinishedBuildingLanterns`):** Renders warm flickering radial lantern blooms (`.sc-board-day-night-lantern-bloom`) and lantern cores (`.sc-board-day-night-lantern-core`) around seen holds for finished buildings (`completesAtTick === null`) during `night`, omitting under-construction buildings and daylight phases.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all wash and glow layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/BoardDayNight.test.tsx` (5 tests) verifying warm-to-cool descriptor shifts, finished-building lantern filtering, day vs. night rendering, `BoardLiving` integration, `pointer-events: none`, and isolated CSS.

## 2026-11-13 — Subtle living season wash over the isometric board (bakeoff/gemini-season-wash)

- **Living isometric board season wash (`BoardSeasonWash`):** Created `packages/app/src/hud/BoardSeasonWash.tsx` and `packages/app/src/hud/board-season-wash.css`, mounted in `BoardLiving.tsx` (`0.9. Living Season Wash`):
  - **Four-season palette (`resolveSeasonWashDescriptor`):** Resolves seasonal wash descriptors via `currentSeason(state)` from `@second-crown/sim`: **Spring** vernal green (`#4ade80`), **Summer** sunlit gold (`#fde047`), **Autumn** harvest amber (`#f59e0b`), and **Winter** cool frost (`#bae6fd`).
  - **Tile tinting (`sc-board-season-wash-tile`):** Applies subtle staggered isometric diamond tint overlays over seen provinces with `mix-blend-mode: soft-light`.
  - **Fog softening (`sc-board-season-wash-fog`):** Renders soft radial seasonal veils over unseen provinces so fog edges blend gently into the current season's hue, plus a subtle full-board atmospheric wash (`sc-board-season-wash-ambient`).
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all wash layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/BoardSeasonWash.test.tsx` (5 tests) verifying season normalization, 4-season tile/fog descriptors, `pointer-events: none` rendering across all seasons, `BoardLiving` integration, and isolated CSS with reduced-motion support.

## 2026-11-13 — Living fluttering keep banners and outpost flags with realm colors (bakeoff/gemini-keep-banners)

- **Living isometric board banners & outpost flags (`BoardBanners` / `BoardKeepBanners`):** Created `packages/app/src/hud/BoardBanners.tsx` and `packages/app/src/hud/board-banners.css`, mounted in `BoardLiving.tsx` (`5.5. Living Keep Banners & Outpost Flags`):
  - **Realm-accurate heraldry (`resolveBannerRealmColors`):** Resolves canonical realm colors via `realmTokenPalette` from `@second-crown/render` (player royal blue & gold, rival crimson, `k_silk` teal, `k_ash` burnt orange, `k_veil` violet, and deterministic custom realm palettes).
  - **Keep banners (`sc-board-keep-banner`):** Tall spire masts above seen holds with gilded finials, glinting studs, fluttering swallowtail cloth (`sc-board-banner-cloth`), inner heraldic chevrons, and an independently waving trailing streamer ribbon (`sc-board-banner-ribbon`).
  - **Outpost flags & rival camp pennants (`sc-board-outpost-flag`):** Mounted at camp/outpost masts with realm-colored pennants, accent chevrons, and golden honor ribbons (`is-posted`) when a player garrison is stationed.
  - **Weather-reactive wind:** Accelerates and deepens cloth flutter during `"rain"` / `"snow"` (`is-windy`) and `"storm"` (`is-storm`).
- **OverworldAtlas keep & camp banner upgrade:** Upgraded `MiniKeep` and `MiniCamp` in `packages/app/src/OverworldAtlas.tsx`, `hud/atlas-keeps.css`, and `hud/atlas-camps.css` to pass `occupantRealmId` to `MiniCamp`, render full realm-colored pennants, chevrons, finials, and trailing ribbons, and fix SVG `transform-box: fill-box; transform-origin: 0% 50%;` anchoring so banners flutter cleanly from their masts.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strictly `pointer-events: none !important;` and `user-select: none;` on all decorative layers, registered in `hud/living-glyph-soften.css` with `@media (prefers-reduced-motion: reduce)` guards.
- **Tests:** New test suite `packages/app/src/hud/BoardBanners.test.tsx` (6 tests) verifying realm color resolution, fog gating, storm wind reactivity, `BoardLiving` integration, `OverworldAtlas` realm banners, and CSS isolation.

## 2026-11-12 — CSS & SVG hygiene audit pass 2 (bakeoff/gemini-css-hygiene-2)

- **Comprehensive CSS/SVG hygiene and pointer-events audit:** Audited all 137 CSS files and living pip/glyph/veil/meter layers across the app for performance, unreferenced marker leaks, and click-blocking hazards:
  - **Dead rules and marker cleanup:**
    - Cleaned unreferenced legacy classes in `packages/app/src/hud/atlas-effects.css` (`.sc-atlas-status-effect`, `.sc-atlas-status-weather-spark`), `atlas-units.css` (`.sc-atlas-unit-glow`), `button-pips.css` (`.sc-study-row`), `copy-flash.css` (`.sc-copy-flash-group`), `faction-seals.css` (`.sc-faction-row`), `force-card.css` (`.sc-force-detail`, `.sc-force-captain`), `hold-action-pip.css` and `hold-actions.css` (`.sc-hold-action-card .sc-leave-confirm`), `inspect-card.css` (`.sc-inspect-stock-badge`), `offer-card.css` (`.sc-offer-row`, `.sc-offer-tag`, `.sc-offer-side`, `.sc-offer-amt`, `.sc-offer-pip`), and `keep-interior.css` (`.sc-keepin-facts`, `.sc-keepin-list`, `.sc-keepin-list-name`, `.sc-keepin-list-meta`).
    - Removed unimported orphan file `packages/app/src/hud/leave-confirm.css`.
    - Cleaned phantom/misnamed selectors in `packages/app/src/hud/living-glyph-soften.css` (`.sc-study-ink-pip` typo, `.sc-people-living-glow`, `.sc-people-living-footpath`, `.sc-people-living-pulse`).
  - **Click-blocking vulnerability remediation:**
    - Corrected accidental pointer-event blocking on interactive containers in `living-glyph-soften.css` (`.sc-prestige-line` which hosts the "Ascend" action buttons and `.sc-season-status-line`).
    - Added strict `pointer-events: none;` on all decorative pips, dots, meters, and progress bar containers across 28 files: `.sc-atlas-card-pip`, `.sc-roads-pip`, `.sc-roads-mark`, `.sc-gift-line-dot`, `.sc-season-claim-dot`, `.sc-board-chip`, `.sc-board-chip-pip`, `.sc-study-ledger-bar`, `.sc-study-ledger-fill`, `.sc-camp-pip`, `.sc-decree-living-chip`, `.sc-decree-living-meter`, `.sc-decree-living-meter-fill`, `.sc-diplo-living-chip`, `.sc-diplo-living-meter`, `.sc-diplo-living-meter-fill`, `.sc-event-next-meter`, `.sc-event-next-fill`, `.sc-event-living-chip`, `.sc-event-living-meter`, `.sc-event-living-meter-fill`, `.sc-flag-meter`, `.sc-flag-meter-fill`, `.sc-force-ledger-bar`, `.sc-force-ledger-fill`, `.sc-force-row-pip`, `.sc-force-row-bar`, `.sc-force-row-fill`, `.sc-holdstat-pip`, `.sc-jobstat-pip`, `.sc-node-card-pip`, `.sc-outpost-card-pip`, `.sc-quest-living-chip`, `.sc-quest-living-meter`, `.sc-quest-living-meter-fill`, `.sc-stall-row-pip`, `.sc-stall-row-bar`, `.sc-stall-row-fill`, `.sc-study-living-chip`, `.sc-study-living-meter`, `.sc-study-living-meter-fill`, `.sc-unit-row-pip`, `.sc-unit-row-bar`, `.sc-unit-row-fill`, `.sc-vault-card-pip`, `.sc-workstat-pip`, `.sc-workstat-bar`, `.sc-workstat-fill`, `.sc-provstat-pip`, `.sc-provstat-bar`, `.sc-provstat-bar-fill`, `.sc-research-tree-link-mark`, `.sc-research-tree-numeral`, `.sc-research-adv-mark`, `.sc-research-adv-leads-mark`, `.sc-prestige-bar`, and `.sc-prestige-bar-fill`.
    - Added all corresponding elements to Section 1 pointer-events immunity in `packages/app/src/hud/living-glyph-soften.css`.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict isolation preserved. All 141 app test suites (1043 tests) and production build passing cleanly.

## 2026-11-12 — Living research glyphs showing locked, available, and completed states (bakeoff/gemini-research-advanced)

- **Upgraded living research glyphs (`ResearchGlyphAdvanced` / `StudyLivingGlyph` / `ResearchStateSvgLayer`):** Created enhanced animated vector states and heraldry (`packages/app/src/hud/ResearchGlyphAdvanced.tsx` & `research-glyph-advanced.css`):
  - **Dynamic atmospheric aura:** Breathing ambient aura (`.sc-research-advanced-aura`) colored to research status (cold slate iron for locked, emerald-gold discovery wave for available, warm amber lantern glow for studying, and sovereign gold coronation halo for completed).
  - **Living vector heraldry by state:**
    - **Locked:** Arched hardened iron padlock shackle (`sc-research-lock-shackle`), reinforced casing (`sc-research-lock-casing`), keyhole with stem, and metallic vigilance breathing (`sc-research-adv-lock-breathe`, `sc-research-adv-lock-rattle`).
    - **Available (open / ready):** Radiant 4-point discovery diamond spark (`sc-research-available-spark`), expanding beacon ripple ring (`sc-research-available-beacon`), and welcoming inquiry gleam (`sc-research-adv-beacon-wave`, `sc-research-adv-spark-twinkle`).
    - **Studying (active in-progress):** Circular ink progress ring (`sc-research-ink-progress-ring`), flickering scholar lamp flame at the apex (`sc-research-studying-flame`), and warm amber scriptorium pulse.
    - **Completed (mastered / codified):** Master scholar laurel wreath arc (`sc-research-completed-wreath`), golden laurel leaf clusters (`sc-research-wreath-leaf`), and celestial 8-point triumph star (`sc-research-completed-star`).
- **Research bar and card integration:** Integrated directly into `StudyLivingGlyph` and `StudyLivingUnderlay` in `packages/app/src/hud/AcademyLivingGlyph.tsx`, mounting on all 16 study cards in `packages/app/src/ResearchBar.tsx` with `data-study-state` attribute.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` and `user-select: none;` on all decorative containers, SVG layers, and path elements. Full `@media (prefers-reduced-motion: reduce)` disabling all animations and transitions.
- **Tests:** New test suite `packages/app/src/hud/ResearchGlyphAdvanced.test.tsx` (10 tests) verifying state resolution, vector heraldry across all states, `StudyLivingGlyph` / `StudyLivingUnderlay` integration, `ResearchBar` mounting, and CSS isolation. Full test suite (sim 362, app 1024, server 158) passing cleanly. App build clean.

## 2026-11-12 — Living omen pips changing with event type and progress (bakeoff/gemini-events-advanced)

- **Upgraded living omen pips (`OmenPip` / `LivingOmenPip` / `EventOmenPip`):** Created enhanced animated vector heraldry and status indicators (`packages/app/src/hud/OmenPip.tsx` & `omen-pip.css`):
  - **Dynamic atmospheric aura:** Breathing aura (`sc-omen-aura`) glowing with hue keyed to event type (golden harvest amber, celestial comet fire, obsidian-indigo raven portent, verdant timber windfall, crimson spoilage, and martial blue muster).
  - **Animated vector heraldry:**
    - **Comet:** Diffuse astral flame tail (`sc-omen-comet-tail-diffuse`), core pulse, drifting embers, and twinkling 4-point head starburst (`sc-omen-comet-head-gleam`). Specialized merchant coin tribute charm for gold windfalls.
    - **Raven:** Perched outcrop, layered obsidian plumage with wing breathing heave (`sc-omen-raven-wing-fold`), feather ruffling, and blinking golden prophetic eye (`sc-omen-raven-eye-gleam`). Specialized miasma spore particles (`sc-omen-spoil-miasma-mote`) for spoilage events, and martial spear pennant flutter (`sc-omen-levy-banner-flutter`) for levies.
    - **Harvest:** Straw ribbon tie, swaying central and fanning lateral wheat ears (`sc-omen-harvest-sheaf-sway`), and popping harvest sparkles. Specialized oak leaf and acorn charm (`sc-omen-timber-leaf-flutter`) for timber windfalls.
  - **Circular progress arc ring:** SVG progress track (`sc-omen-progress-ring-fill`) dynamically representing event choice state (`is-pending` pulsing amber, `is-done` / `is-settled` emerald, `is-loss` crimson, `is-latest` glowing azure).
- **Event card integration:** Embedded into `EventCard.tsx` row headers with dynamic progress, state, and event ID metadata.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` and `user-select: none;` on all decorative containers, SVG layers, and path elements. Full `@media (prefers-reduced-motion: reduce)` disabling all animations and transitions.
- **Tests:** New test suite `packages/app/src/hud/OmenPip.test.tsx` (11 tests) verifying variant resolution, specific event type mapping, progress rings, specialized charms, drop-in aliases, and CSS isolation. Full test suite (sim 362, app 1004, server 158) passing cleanly. App build clean.

## 2026-11-11 — Living road/trail glyphs and animated path marks on isometric board (bakeoff/gemini-board-roads)

- **Dedicated living board roads & trail glyphs (`BoardRoads` / `BoardRoadLiving` / `BoardRoutes`):** Created bespoke animated road network and connected route overlay (`packages/app/src/hud/BoardRoads.tsx` & `board-roads.css`):
  - **3D isometric projection & elevation tracking:** Pure elevation calculation (`boardTerrainElevation` and `boardTileTop`) matching 3D isometric height faces (`peak: 14, hill: 9, waste: 7, wood: 5, plain: 4, shore: 1`), stepping polyline waypoints along shared tile edges so paths hug the isometric terrain realistically.
  - **Paved highways & packed-earth beds:** High-traffic corridors between settled non-peak provinces feature dark ink underlays, warm packed-earth beds, and pale crown highlights (`sc-board-road-bed`, `sc-board-road-crown`).
  - **Mountain trails:** Paths traversing rugged mountain peaks transition into dashed pack trails (`sc-board-path-dash`).
  - **Fog boundary trails:** Paths reaching the unexplored shroud terminate at tile borders with breathing fog wisps (`sc-board-trail-fog-wisp`).
  - **Connected routes illumination:** Selecting a province (`selectedId`) highlights all directly connected routes with radiating amber pulse auras (`sc-board-route-glow`), animated directional flow dashes (`sc-board-route-flow`), and pulsating waymarker beacons (`sc-board-route-waymarker`).
  - **Animated traffic & milestones:** Traveling caravan dots (`sc-board-road-traveler`) drift along visible routes with trailing dust puffs (`sc-board-road-dust`), while road junctions with 2+ routes display stone milestone markers (`sc-board-road-junction`). Routes with active troop marches shimmer with golden pulse waves.
- **Board living overlay integration:** Mounted `<BoardRoads state={state} selectedId={selectedId} />` at layer 0.8 in `packages/app/src/BoardLiving.tsx` (above terrain tiles and below structures and keep banners), preserving natural isometric z-depth. Exported road utilities and types for board consumers.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` and `user-select: none;` on all decorative containers, SVG layers, and path elements. Full `@media (prefers-reduced-motion: reduce)` disabling all animations and transitions.
- **Tests:** New test suite `packages/app/src/hud/BoardRoads.test.tsx` (17 tests) verifying elevation maths, SVG paths, adjacency connectivity, fog boundaries, connected route selection, march detection, junction milestones, and CSS isolation. Full test suite (sim 362, app 969, server 158) passing cleanly. App build clean.

## 2026-11-11 — Living prestige crest or age seal pip on prestige status line (bakeoff/gemini-prestige-line)

- **Dedicated living prestige crest & age seal pip (`PrestigePip` / `PrestigeCrestPip` / `AgeSealPip` / `LivingPrestigePip`):** Created bespoke animated heraldic prestige crest pips (`packages/app/src/hud/PrestigePip.tsx` & `prestige-pip.css`) rendering layered SVG vector heraldry (24×24) transforming dynamically across prestige thresholds (Dawn 0..4+ and shared hold):
  - **Tier 0 / Dawn 0 (`mortal` / Mortal Dawn):** Rustic ashlar masonry arch, quiet morning crescent dawn horizon, and single soft dawn pip with stone-slate tones (`sc-prestige-horizon`).
  - **Tier 1 / Dawn 1 (`second-dawn` / First Second Dawn):** Gilded solar disc, arching golden laurel wreath (`sc-prestige-laurel`), and single radiant apex star (`sc-prestige-star-1`).
  - **Tier 2 / Dawn 2 (`ascendant` / Age of Crowns):** Twin-peaked heraldic coronet diadem, dual laurels, and twin radiant heraldic stars (`sc-prestige-star-1`, `sc-prestige-star-2`).
  - **Tier 3 / Dawn 3 (`imperial` / Imperial Epoch):** Imperial crown diadem with central jewel, triple constellation stars, and sunburst mantle (`sc-prestige-star-1`, `sc-prestige-star-2`, `sc-prestige-star-3`).
  - **Tier 4+ / Dawn 4+ (`celestial` / Celestial Era):** Mythic celestial crown with diamond heart, quad constellation stars, and solar corona halo.
  - **Shared hold (`shared` / Enduring Epoch):** Enduring stone foundation monolith with deep sapphire celestial disc and white foundation star.
- **Living ascension readiness treatment:**
  - When the realm's resources reach or exceed the ascension threshold (`ready={true}` or `canAscend(state)`), the seal activates an expanding radial ripple ring (`sc-prestige-ready-ring`), heightened atmospheric aura breathing (`sc-prestige-aura`), and solar starburst rays (`sc-prestige-rays-group`).
- **Prestige status line integration (`PrestigeStatusLine` / `PrestigeLine` & `AgeLine`):**
  - Enhanced `AgeLine.tsx` with dynamic prestige crest heraldry (`AgeGlyphPip` / `PrestigePip`), `.sc-prestige-line`, `data-prestige={dawn}`, `data-prestige-tier={tier}`, and export aliases (`PrestigeLine`, `PrestigeStatusLine`, `PrestigeCrestPip`, `AgeSealPip`, `LivingPrestigePip`).
  - Provides standalone `PrestigeStatusLine` component combining the living pip with current dawn and resource ascension threshold description.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` and `user-select: none;` on all decorative containers, SVG layers, and ripple rings. Full `@media (prefers-reduced-motion: reduce)` disabling all animations and transitions.
- **Tests:** New test suite `packages/app/src/hud/PrestigePip.test.tsx` (16 tests) verifying tier and epoch resolution, vector heraldry across tiers 0..4+, readiness rings, shared holds, `PrestigeStatusLine` integration, and CSS isolation. Full test suite (sim 362, app 952, server 158) passing cleanly. App build clean.

## 2026-11-11 — Fix: Cost row back on the living lectern study cards (main)

- **What broke.** The living research glyph slice (`3b9516d`) dropped the Cost row from `ResearchBar.tsx` and put the long `(cost; halls; Keep; seconds)` tail back on the Study button, so `ResearchCost.test.tsx` failed on `main`.
- **Fix.** Every study card again shows the **Cost** row (one chip per resource, red when short) with its one-line reason: `Short 13 food, 4 wood.`, `Stores cover it. Ready to study.`, `Stores cover it. Lectern is busy with Husbandry.`, or `Paid.` The Study button label is `Study husbandry (14s)` again.
- **Kept.** The living ink pip badge, progress ring, `data-progress`, and all living glyphs from `3b9516d`.
- **Unchanged:** research math, costs, times, Cancel, and when Study is disabled. `tryStartResearch` still decides and spends.
- **Files:** `packages/app/src/ResearchBar.tsx` only. No edits to `packages/sim`, `server/`, or CSS.
- **Tests:** sim 362, app 936, server 158 passing (1 skipped). App build clean. Not opened in a browser.

## 2026-11-11 — Living research glyphs and ink pips changing with research progress (bakeoff/gemini-research-tree)

- **Dedicated living research ink pip (`ResearchInkPip` / `StudyInkPip` / `InkPip`):** Created a bespoke animated medieval scholar inkpot and quill pip component (`packages/app/src/hud/ResearchInkPip.tsx` & `research-ink-pip.css`) rendering layered SVG geometry:
  - **Dynamic fluid ink level:** Physical ink reservoir physically fills in real-time as research progress advances from 0% to 100%, with fluid surface ripple effects (`.sc-ink-surface-ripple`).
  - **Transcription quill motion:** Goose quill feather dips into the inkwell neck and bobs gently with active transcription rhythms (`.is-writing` / `sc-ink-quill-dip`) while research is underway.
  - **Scriptorium atmosphere:** Scriptorium ink motes and vapour particles (`.sc-ink-mote`) drift upward from freshly inked parchment.
  - **4-bead progressive droplet track (`ResearchInkDroplets`):** 4 micro ink droplets marking quartile milestones (25%, 50%, 75%, 100%), with active droplets glowing and filled droplets displaying deep lustrous ink coats.
  - **Mastered illumination:** Completed / known studies illuminate with permanent royal gold / sapphire ink sheen, crowned by a 4-point scholar star twinkle (`.sc-ink-star-glint`).
  - **Sealed state:** Locked studies display a dry stone inkpot with sealed cap (`.sc-ink-cap-seal`).
- **Research card integration:**
  - Mounted `.sc-study-ink-badge` in the top-right corner of every study card in `ResearchBar.tsx` across tier I and tier II studies.
  - Computed normalized `progress` (0.0 to 1.0) from `researchTicksLeft`, `research_${id}_total`, and `researchDuration`.
  - Added `data-progress` and `data-ink-stage` attributes to research cards.
- **Enhanced living research glyphs:**
  - `StudyLivingGlyph` and `StudyLivingUnderlay` accept `progress?: number`.
  - Added SVG inking progress ring (`.sc-research-ink-progress-ring`) around the research discipline emblem while studying.
  - Flair text dynamically reports progress percentage (`... · scribes ink (50%)`) while preserving string compatibility for existing tests.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` on all decorative containers, SVG layers, and droplet tracks. Full `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** New test suite `packages/app/src/hud/ResearchInkPip.test.tsx` (9 tests) verifying pure helpers, SVG markup, ink stages, 4-bead droplet tracking, `ResearchBar` integration, and CSS isolation. Full test suite (sim 362, app 927, server 158) passing cleanly. App build clean.

## 2026-11-11 — Living seasonal crest or weather pip on season status line (bakeoff/gemini-season-claim)

- **Dedicated living seasonal crest & weather pip (`SeasonPip` / `SeasonalCrestPip` / `SeasonWeatherPip`):** Created bespoke animated heraldic season pips (`packages/app/src/hud/SeasonPip.tsx` & `season-pip.css`) rendering unique multi-layer vector SVG heraldry (24×24) for all four seasons:
  - **Spring (`spring`):** Vernal leafy sprout and five-petal blossom, morning dewdrop glint (`sc-season-glint-flare`), drifting pollen/petal motes (`sc-season-mote`), and emerald aura glow (`sc-season-glow-layer`).
  - **Summer (`summer`):** Radiating high-noon solar disc with cardinal rays and flame waves, solar flare sparkle star, ascending solar heat shimmer dust motes, and warm amber aura glow.
  - **Autumn (`autumn`):** Lobed harvest oak/maple leaf with veins and twin acorns, harvest star twinkle, swirling gale wind streaks and foliage motes (`sc-season-wind-swirl`), and rich copper/amber aura glow.
  - **Winter (`winter`):** Six-fold crystalline snowflake with barbed branches and faceted ice diamond core, glacial twinkle glint, drifting snow flurries, and ice-cyan aura glow.
- **Interactive claim & readiness states:**
  - **Ready state (`is-ready`):** When seasonal rewards or court tribute are ripe for claiming (`ready={true}` or `claimed={false}`), renders an expanding ripple ring (`sc-season-ready-ring`) and heightened aura brightness.
  - **Claimed state (`is-claimed`):** When already claimed (`claimed={true}`), rests in a calm, dignified ambient state.
- **SeasonStatusLine component:** Phrasing wrapper `<span className="sc-season-status-line">` combining the living `SeasonPip` with season text, custom status children, and optional ready rings.
- **UI Integration:**
  - **Crown Tab (`CrownTab.tsx`):** Mounted `SeasonPip` in `.sc-work-head` of the Season Court card and upgraded the `.sc-work-status` line with `SeasonStatusLine`.
  - **Province Inspect (`ProvinceInspect.tsx`):** Mounted inline `SeasonPip` in `seasonNote` and in the `.sc-inspect-season` tile stat grid cell.
  - **Kingdom Tab (`KingdomTab.tsx`):** Mounted inline `SeasonPip` beside `{season}` in the hold summary strip.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` on all decorative containers, SVG layers, and wrappers. Full `@media (prefers-reduced-motion: reduce)` support disables keyframe animations.
- **Tests:** New test suite `packages/app/src/hud/SeasonPip.test.tsx` (13 tests) verifying season normalization, SVG element structure, aura glows, ready/claimed states, sizing, aria-hidden, CrownTab/ProvinceInspect/KingdomTab integration, and CSS pointer-events safety. Full suite (sim 362, app 907, server 158) passing cleanly. App build clean.

## 2026-11-11 — Fix: tribute status line and gated Gift button back on diplomacy cards

- **What broke:** the gift pip change replaced `RealmCard.tsx` and `WorldPanel.tsx` and dropped the `gift?: GiftOffer` prop, the `GiftLine` status line, and the gold gate on the Gift button. `WarRoom.tsx` still passed `gift`, so the app build failed on types and `GiftLine.test.tsx` failed.
- **Fix (app only):** `RealmCard` takes `gift?: GiftOffer` again. With it, the card shows the tribute status line above the buttons, the Gift button label comes from the sim offer (cost and real opinion gain), and the button is disabled when the offer is not ok. `WorldPanel` crown cards get the same line and gate. The living gift pip, corner badge, and button pip are kept; the pip's available state now follows the sim offer when one is given.
- **Tests:** sim 362, app 894, server 158 passing. App build clean. No sim or server edits.

## 2026-11-11 — Living gift and tribute pips on diplomacy realm cards (bakeoff/gemini-diplomacy-gifts)

- **Dedicated living tribute coffer pip (`GiftPip` / `TributePip`):** Created a bespoke living heraldic tribute pip component (`packages/app/src/hud/GiftPip.tsx` & `gift-pip.css`) rendering an ornate medieval gilded diplomatic tribute coffer with layered SVG geometry (domed lid, reinforced gilded iron strapping, royal signet clasp, and swallowtail ribbon seal).
- **Reactive living gift states:**
  - **Available state (`is-available`):** When the player holds sufficient gold (15 gold) to send tribute, the coffer shimmers with a warm golden amber breathing aura (`sc-gift-glow-layer`), ambient coin glimmers (`sc-gift-sparkle`), and a gleaming royal star twinkle on the lock clasp (`sc-gift-glint-star`).
  - **Just-sent state (`is-just-sent`):** When tribute was dispatched to the realm within the recent window (evaluated from `state.inputLog` or transient prop), the pip displays a radiant celebratory golden glow, an expanding ping ripple shockwave ring (`sc-gift-sent-ping`), and ascending golden tribute dust motes (`sc-gift-motes-drift`).
  - **Unaffordable state (`is-unaffordable`):** When tribute action is present but the crown lacks 15 gold, the pip displays a subtle desaturated bronze silhouette without competing glows.
- **Realm card & tab integration:**
  - Mounted `.sc-realm-gift-badge` in the top corner of diplomacy realm cards in `RealmCard.tsx` (War Room) and `WorldPanel.tsx` (Known Crowns) when tribute is available or just sent.
  - Embedded living `GiftPip` directly into the "Gift 15 gold" / "Send 15 Gold Tribute" buttons in both views.
  - Passed `state={state}` in `WarRoom.tsx` so diplomacy realm cards deterministically evaluate gold reserves and input log gift history.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` on all decorative containers, SVG layers, and badges. Full `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** New test suite `packages/app/src/hud/GiftPip.test.tsx` (12 tests) verifying pure helpers (`isGiftAvailable`, `isGiftJustSent`, `giftJustSentTicksAgo`, `resolveGiftStatus`), 24px and custom sizing, aria-hidden, data attributes, `RealmCard` and `WorldPanel` integration, and CSS safety. Full test suite (sim 356, app 885, server 158) passing cleanly.

## 2026-11-11 — Distinct 28px living chips for each culture's unique unit (bakeoff/gemini-culture-units)

- **Dedicated living culture unit chips (`CultureUnitChip`):** Created a unified living chip component (`packages/app/src/hud/CultureUnitChip.tsx` & `culture-unit-chip.css`) rendering distinct 28px living heraldic chips for each culture with a unique unit:
  - **Mist Reach (`mist`) → Ranger (`ranger`):** Hooded forest ranger with drawn longbow, nocked broadhead arrow, deep mist-blue breathing aura (`sc-ranger-glow-layer`), swirling morning mist wisps and motes (`sc-ranger-drift-layer`), and bow tip / hawk-eye twinkle glint (`sc-ranger-pulse-layer`).
  - **Glen Holds (`glen`) → Banner (`banner`):** Highland battle standard bearer with spear-mounted fringed heraldic pennon, highland emerald breathing aura (`sc-banner-glow-layer`), windward fabric flutter (`sc-banner-pennant-flutter`), spear tip glint, and floating valley pollen motes.
  - **Salt Reaches (`salt`) → Outrider (`outrider`):** Coastal desert scout cavalryman with courier satchel and curved sabre, salt-silver breathing aura (`sc-outrider-glow-layer`), galloping salt-dust motes (`sc-outrider-dust-drift`), and blade glint twinkle.
  - **Fen Steads (`fen`) → Warden (`warden`):** Marsh vanguard sentinel with woven reed cuirass and barbed water-spear, moss-green breathing aura (`sc-warden-glow-layer`), swaying tidal marsh reeds (`sc-warden-reed-sway`), and spearhead / shield boss glint.
  - **Peak Holds (`peak`) → Lancer (`lancer`):** Mountain knight in plate armor with couched heavy tournament lance, peak-frost cyan breathing aura (`sc-lancer-glow-layer`), floating alpine frost crystals (`sc-lancer-frost-drift`), and polished lance tip star glint.
- **Component upgrades:** Upgraded all five base unit chips (`RangerChip`, `BannerChip`, `OutriderChip`, `WardenChip`, `LancerChip`) with authentic SVG vector heraldry and three-layer living animations (aura glow, atmospheric drift, metallic glint) while strictly preserving all existing render test class names (`sc-ranger-cloak`, `sc-banner-spear`, etc.) and open/closed states.
- **UI integration:**
  - Mounted 28px `CultureUnitChip` in `CulturePicker.tsx` within `.sc-culture-line` beside unique unit names for Mist, Glen, Salt, Fen, and Peak cultures.
  - Mounted 18px `CultureUnitChip` in `BalanceNotes.tsx` inside the culture table unit column.
  - Preserved `CultureLine.tsx` exact child hierarchy to guarantee compatibility with sim and render tests.
- **Invariants & performance:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` on all decorative containers, SVG layers, and wrappers. Full `@media (prefers-reduced-motion: reduce)` support disables keyframe animations.
- **Tests:** New test suite `packages/app/src/hud/CultureUnitChip.test.tsx` (10 tests) validating component exports, mapping, 28px sizing, aria-hidden, data attributes, null rendering for base cultures, and CSS pointer-events. Sim 340, app 872, server 158 pass. App build clean.

## 2026-11-11 — Living heal glow and bandage pips on wounded unit chips (bakeoff/gemini-infirmary)

- **Bespoke bandage pip (`BandagePip` / `WoundedChip` / `WoundedUnitChip`):** Created dedicated medieval field-dressing linen bandage glyphs with crossed wrapping tapes, stitched seam details, and a center restorative cross.
- **Reactive living heal states:**
  - **Calm wounded state (`is-calm`):** When wounded troops are present without active Infirmary healing, the pip displays an amber/red cross marking field dressing.
  - **Active heal glow (`is-healing`):** When the Infirmary is actively healing (`autoHealActive(state)` or manual `healing > 0`), the pip breathes with an emerald glow layer (`sc-heal-glow-layer`), a rotating dashed herbal aura ring (`sc-heal-aura-ring`), and rising verdant restorative motes (`sc-heal-drift-layer`).
- **Unit card & Army tab integration:**
  - Mounted top-right badge `.sc-unit-chip-bandage-badge` on `UnitCard`'s `.sc-unit-art` chip when `wounded > 0`, illuminated with emerald living drop shadow and pulse when `healing` is true.
  - On the Army tab, Militia unit card reflects wounded status (as healed wounded return as militia), and the Wounded work card embeds the living `BandagePip` in `.sc-work-head`.
  - In `KeepInterior.tsx`'s Yard room, `BedPip` receives the `healing` state, illuminating infirmary beds with an emerald healing cross and soft halo.
- **Invariants:** App-only (`packages/app`). Zero edits to `packages/sim`, `server/`, or `packages/app/src/theme.css`. Strict `pointer-events: none !important;` on all decorative layers and SVGs, gentle opacities, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** New test suite in `packages/app/src/hud/BandagePip.test.tsx` (7 tests). Sim 340, app 862, server 158 pass. `npm run build -w @second-crown/app` succeeds cleanly.

## 2026-11-11 — Infirmary auto-heal tick (wave/infirmary-heal, not merged)

- **New rule (sim).** A finished player Infirmary with at least one worker posted on its tile heals wounded by itself. On every tick that is a multiple of 100 (10s), one wounded in ten, rounded up (at least 1), returns as militia. It costs no food and writes no input-log entry. No worker, or an Infirmary that is still going up or scarred: nothing heals.
- **Sim (`packages/sim/src/systems/ward.ts`, pure, no I/O).** New exports: `AUTO_HEAL_EVERY` (100), `AUTO_HEAL_SHARE` (10), `infirmaryStaffed`, `autoHealAmount`, `autoHealActive`, `autoHealTicksLeft`, `autoHealTick`. `WardSystem.nextEventTick` reports the next heal tick while healing is active; `WardSystem.processEventsAt` calls `autoHealTick` after finished treat jobs. `deliverMilitia` takes a count. No save schema change: it reads the existing `wounded_player` flag, buildings and citizens.
- **Unchanged.** `tryTreatWounded` (4 food, 50 ticks, 40 with the Yard bonus), beds, battle casualties, training, Second Dawn clearing.
- **Army tab.** New `InfirmaryHealLine` inside the Wounded card: "Healing · N wounded · next M in Xs" while a staffed Infirmary is healing, "Not healing · no worker at the Infirmary" when one stands empty, nothing otherwise. Treat and train controls are the same. New `infirmary-heal.css`; `theme.css` and `server/` untouched.
- **Tests.** `ward.test.ts` +8 (staffing, share, heal tick only, engine wait, unstaffed / unfinished, empties then stops, batch settle equals tick by tick, manual treat beside it). New `InfirmaryHealLine.test.tsx` (4). Sim 340, app 855, server 158 pass. App build clean. `packages/render` has 3 failing tests (DecreeCard / QuestCard / EventCard pips) that fail the same way on `origin/main` without this change.

## 2026-11-11 — Living glyphs and visual flair for research tree tier II (bakeoff/gemini-research-tree)

- **Bespoke tier II living emblems (`StudyLivingGlyph` / `StudyLivingUnderlay`):** Replaced the placeholder tier I emblems for all six tier II research studies with dedicated, bespoke 16×16 and 30×30 SVG artwork across agronomy, masonry, cartography, and tactics:
  - **Crop rotation (`crop_rotation`):** Four-quadrant circular fallow rotation cycle with clover bloom, golden grain spike, rested furrow lines, turning plow blade arc, and orbital seasonal motes.
  - **Timber framing (`timber_framing`):** Heavy timber king-post roof truss with pegged wooden mortise-and-tenon dowel joints, diagonal strut braces, and suspended plumb bob weight.
  - **Fortification (`fortification`):** Crenellated stone curtain-wall bastion with battlement embrasures, battered wall base, projecting machicolation corbels, crosslet arrow slit, and central watchfire beacon star.
  - **Supply trains (`supply_trains`):** Covered Conestoga draught wagon with curved canvas bonnet, hitched wagon box bed, front & rear spoked road wheels, and swinging road-dust tail lantern.
  - **Cartography (`cartography`):** Unfolded creased parchment realm atlas sheet with coastline island contours, navigational rhumb lines, corner sighting ring, and 8-point mariner's compass rose star.
  - **Quartermastery (`quartermastery`):** Balanced beam scale with central fulcrum pillar, weighed ration/weapon and gold taler coin pans, quartermaster's chevron insignia, and equilibrium pointer.
- **Tier II visual flair & link glow:** Added `is-tier-2` class and `data-study-tier="2"` to both the living glyph strip and corner watermark, soft golden/amber drop-shadow flourishes, and an animated breathing gold glow (`sc-research-link-glow`) on the prerequisite connection mark (`.sc-research-tree-link.is-met .sc-research-tree-link-mark`).
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers and SVGs, low opacities (`0.06..0.24`), and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/AcademyLivingGlyph.test.tsx` (13 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 332, app 852, server 158 pass. `npm run build -w @second-crown/app` succeeds in 535ms.

## 2026-11-10 — Research tree: six tier II lectern studies (wave/research-tree, not merged)

- **New studies (sim + UI).** Six second-tier studies, each building on one first-tier study. A tier II study will not start until its tier I study is known, and each needs Keep II or III. Times are before the Academy's 20% discount.

| Study | Builds on | Needs | Cost | Time | Effect |
|---|---|---|---|---|---|
| Crop rotation (`crop_rotation`) | Husbandry | granary or academy, Keep II | 60 food, 30 wood, 20 gold | 28s | another +10% food from farms and granaries (22% with Husbandry) |
| Timber framing (`timber_framing`) | Forestry | sawmill or academy, Keep II | 60 wood, 30 food, 20 gold | 28s | another +10% wood from lumber camps and sawmills (22% with Forestry) |
| Fortification (`fortification`) | Masonry | mason or academy, Keep III | 70 stone, 40 wood, 30 gold | 32s | another +10% stone; finished walls hold another +24 HP (40 with Masonry) |
| Supply trains (`supply_trains`) | Logistics | market or academy, Keep III | 60 gold, 50 wood, 40 food | 34s | +100 warehouse space; one more column, still limited by the Keep |
| Cartography (`cartography`) | Surveying | watchtower or academy, Keep III | 50 gold, 30 wood | 30s | hold vision +1 tile (2 with Surveying); scouting costs 4 gold less |
| Quartermastery (`quartermastery`) | Drill | barracks or academy, Keep II | 50 food, 45 gold, 30 wood | 30s | training costs 8% less |

- **Sim (`packages/sim`, pure, no I/O).** `RESEARCH` gains the six entries with a `requires` field. New helpers in `systems/research.ts`: `researchRequires`, `researchTier`, `researchPrereqReady` (exported from the package), plus `cartographyScoutDiscount`, `supplyTrainsColumnBonus`, `quartermasteryTrainMult`. `tryStartResearch` now also checks the prerequisite. Effects hook into the existing readers: `researchYield`, `masonryWallBonus`, `surveyingVisionBonus`, `storageCap`, `maxMarches`, `scoutCost`, `trainCostMultiplier`.
- **Lectern UI (`ResearchBar`).** Cards are grouped under two headings, **I First studies** and **II Deeper studies**, each with an "N of M known" count. Every tier II card shows a "Builds on <study>" line and stays sealed with its Study button disabled until that study is known. Study and Cancel buttons are the same controls as before. New `research-tree.css`; `theme.css` untouched.
- **Other readers.** `ResearchHint` no longer calls a tier II study ready before its tier I study; `StudyLine` lists the new boosts; tier II cards reuse the emblem of the study they build on.
- **Balance note.** These are new numbers (economy, walls, vision, scouting fee, training cost). They are first-pass values and have not been playtested.
- **Saves.** No schema change. Studies are stored as `flags.research_<id>` like the existing ten, so old saves load unchanged with the new studies unstudied.
- **Invariants.** No changes to `server/` or `theme.css`. Sim stays deterministic and free of DOM / I/O.
- **Tests.** 9 new sim tests in `systems/research.test.ts`, new `packages/app/src/ResearchTree.test.tsx` (9 tests), topic counts updated in `hud/AcademyLivingGlyph.test.tsx`. Sim 332, app 849, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-10 — Richer lighting and atmosphere pass on the isometric board (bakeoff/gemini-board-light)

- **Atmospheric sky lighting (`BoardLight` / `BoardLiving`):** Added time-of-day sky horizon glow (`sc-board-sky-horizon-glow`) and directional celestial beams (`sc-board-celestial-beam`) rendered at the board canvas background via radial gradients (`#sc-board-sky-dawn`, `#sc-board-sky-day`, `#sc-board-sky-dusk`, `#sc-board-sky-night`) based on sim ticks or explicit day/night state, shifting smoothly between golden dawn, clear daylight, amber dusk, and celestial night.
- **Terrain facet shading:** Added sunward specular rim highlights (`sc-board-tile-sun-rim`) and leeward depth bevel shadows (`sc-board-tile-bevel-shadow`) to seen diamond tiles, giving isometric terrain tactile relief without obscuring meeples, roads, or selection rings.
- **Structure foundation shadows & lantern sparks:** Added soft ground contact shadows (`sc-board-bldg-ground-shadow`, `.sc-board-node-ground-shadow`) under keeps and resource node piles, warm window lantern sparks (`sc-board-keep-window-lantern`) glowing at keep battlements during dusk and night, and campfire lantern ground blooms (`sc-board-camp-lantern-bloom`) under field camps.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers and SVGs, low opacities (`0.08..0.28`), and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/BoardLiving.test.tsx` (24 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 835, server 158 pass. `npm run build -w @second-crown/app` succeeds cleanly.

## 2026-11-10 — Living scroll glyphs under quest cards (bakeoff/gemini-quest-living)

- **Living scroll glyph strips (`QuestScrollLivingGlyph` / `QuestLivingGlyph`):** Added left-aligned 14×14 living SVG scroll mandate emblems directly beneath the stacked Name, Progress, and Reward rows on quest cards (`QuestCard.tsx`), with subtle glow (`sc-events-glow-layer`), pulse (`sc-events-pulse-layer`), and drift (`sc-events-drift-layer`) motion across Open (unfurled mandate/poised quill), Ready (illuminated royal seal lit/crown star), and Claimed (bound chronicle scroll/stamped seal) states across Sanctum (cathedral cross), Scout (vision compass), Valor (crossed saltire blades), Caravan (trade wheel), and Royal (signet disc) motifs.
- **Corner-confined card watermarks (`QuestScrollUnderlay` / `QuestScrollLivingUnderlay` / `QuestLivingUnderlay`):** Added 32×32 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.07..0.15` wrapper, `0.28` child SVG) inside `.sc-quest-card.is-living.sc-quest-living-card` depicting scroll mandate emblems without obstructing hint copy, progress bars, or the interactive Claim button.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/EventsLivingGlyph.test.tsx` (11 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 828, server 158 pass. `npm run build -w @second-crown/app` succeeds cleanly.

## 2026-11-10 — Richer living Quest cards (wave/quest-living)

- **Quest cards (`QuestPanel` → `QuestCard`):** the scroll pip now sits in a round status-tinted chip beside a stacked **Name / Progress / Reward** column (`QuestLivingRows`). Name carries the quest hint and a seal tag (sanctum / scout / valor / caravan / royal · unsealed / seal lit / sealed); Progress shows 0/1 or 1/1 with the status word and a meter; Reward shows the gold, or "+N gold taken" once claimed.
- **Layout:** uppercase row labels (hidden under 520px), tone rule left of each row, dashed rule above Reward; chip is dashed while open and pulses when ready, an open Progress rule breathes and a ready Reward row glows (off under reduced motion). New `hud/quest-living-rows.css`, scoped to `.sc-quest-living-head` / `.sc-quest-living-row*`.
- **Controls:** Claim button kept in the Reward row; living scroll glyph strip and watermark unchanged. Event cards untouched.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`. No new game math.
- **Tests:** new `hud/QuestLivingRows.test.tsx`; `EventsLivingGlyph.test.tsx` now anchors the quest-card order check on the living head.

## 2026-11-10 — Living omen glyphs under event cards (bakeoff/gemini-event-living)

- **Living omen glyph strips (`EventOmenLivingGlyph` / `EventLivingGlyph`):** Added left-aligned 14×14 living SVG omen emblems directly beneath the stacked Name, Omen, and Duration rows on event cards (`EventCard.tsx`), with subtle glow (`sc-events-glow-layer`), pulse (`sc-events-pulse-layer`), and drift (`sc-events-drift-layer`) motion across Latest (celestial blazing sky), Pending (alert choice pulse), Loss/Spoil (blighted stores tension pulse), and Settled (calm historical watch) states across Comet (star nucleus/streaking tail), Raven (prophetic perch/seer eye), and Harvest (wheat sheaf/sun-halo).
- **Corner-confined card watermarks (`EventOmenUnderlay` / `EventOmenLivingUnderlay` / `EventLivingUnderlay`):** Added 32×32 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.13..0.23` wrapper, `0.28` child SVG) inside `.sc-event-card.is-living.sc-event-living-card` depicting omen emblems without obstructing title/body copy, duration bars, or interactive event choice buttons.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/EventsLivingGlyph.test.tsx` (10 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 822, server 158 pass. `npm run build -w @second-crown/app` succeeds cleanly.

## 2026-11-10 — Richer living Event cards (wave/event-living)

- **Event cards (`EventPanel` → `EventCard`, latest and older):** the omen pip now sits in a round omen-tinted chip beside a stacked **Name / Omen / Duration** column (`EventLivingRows`). Name carries an omen tag (comet / raven / harvest · latest / awaiting / blighted / settled); Omen shows the event's effect text (e.g. "+10 gold", "lost 4 food"); Duration shows "Awaiting choice · N" or "Resolved" with the fired tick and a meter.
- **Layout:** uppercase row labels (hidden under 520px), tone rule left of each row, dashed rule above Duration; chip pulses on the latest or an awaiting event, an awaiting Duration rule breathes and the latest Omen row glows (off under reduced motion). New `hud/event-living-rows.css`, scoped to `.sc-event-living-head` / `.sc-event-living-row*`.
- **Controls:** event choice buttons, living omen glyph strip and watermark unchanged. Quest cards untouched.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`. No new game math.
- **Tests:** new `hud/EventLivingRows.test.tsx`; `EventsLedger.test.tsx` and `EventsLivingGlyph.test.tsx` now anchor event-card order checks on the living head.

## 2026-11-09 — Living crest glyphs under realm cards (bakeoff/gemini-diplo-living)

- **Living realm crest glyph strips (`RealmLivingGlyph` / `RealmCrestLivingGlyph`):** Added left-aligned 14×14 living SVG realm emblems directly beneath the stacked Name, Stance, Pact, and Power rows on realm cards (`RealmCard.tsx`), with subtle glow (`sc-diplo-glow-layer`), pulse (`sc-diplo-pulse-layer`), and drift (`sc-diplo-drift-layer`) motion across At War (crimson alert pulse), Truce (azure peace drift), Friendly (emerald ally drift), Hostile (crimson enmity pulse), and Wary (amber guarded drift) states across Player (solar crown), Rival (crossed broadswords & keep), Frostpeak (bearded waraxes), Silk Coast (gilded caravel), Veiled Realm (eye of providence), Tidehold (abyssal trident), and Embercrag (fire-phoenix).
- **Corner-confined card watermarks (`RealmLivingUnderlay` / `RealmCrestLivingUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.08..0.14` wrapper, `0.26` child SVG) inside `.sc-realm-dip.sc-realm-living-card` depicting realm crest emblems without obstructing stats, pact tags, power meters, or Declare War / Gift action buttons.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/DiploLivingGlyph.test.tsx` (13 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 807, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 747ms.

## 2026-11-09 — Richer living Diplomacy realm cards (wave/diplo-living)

- **Realm cards (`WarRoom` → `RealmCard`, `WorldPanel` Known Crowns):** the crest pip now sits in a round stance-tinted chip beside a stacked **Name / Stance / Pact** column (`DiploLivingRows`), with the existing **Power** row kept below. Name carries a stance tag; Stance keeps "Truce Ns" and opinion; Pact shows the faction the realm is sworn to (kind · leads it · N sworn · with you · +N more) or "No pact · unsworn".
- **Layout:** uppercase row labels (hidden under 520px), tone rule left of each row, dashed rule above Pact; chip pulses while at war, a truce stance rule breathes and a pact shared with you glows (off under reduced motion). New `hud/diplo-living-rows.css`, scoped to `.sc-diplo-living-head` / `.sc-diplo-living-row*`.
- **Controls:** all diplomacy buttons unchanged. Pact (faction) cards untouched.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`. No new game math.
- **Tests:** new `hud/DiploLivingRows.test.tsx`; `DiploLedger.test.tsx` and `DiploLivingGlyph.test.tsx` now anchor realm-card order checks on the living head. Sim 323, app 810, server 158 pass. App build succeeds.

## 2026-11-09 — Living decree glyphs under decree cards (bakeoff/gemini-decree-living)

- **Living decree glyph strips (`DecreeLivingGlyph` / `DecreeSealLivingGlyph`):** Added left-aligned 14×14 living SVG royal seal emblems directly beneath the stacked Name, Duration, and Effect rows on royal decree cards (`DecreeCard.tsx`), with subtle glow (`sc-decree-glow-layer`), pulse (`sc-decree-pulse-layer`), and drift (`sc-decree-drift-layer`) motion across In Force (molten gleam pulse), Ready (prepared drift), Short (short stores pulse), and Idle (unsworn calm) states across Muster the Host (crossed blades/war coronet), Harvest Rite (wheat stalk/sickle arc), and Send Envoys (courier wings/treaty scroll).
- **Corner-confined card watermarks (`DecreeLivingUnderlay` / `DecreeSealLivingUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.12..0.22` wrapper, `0.28` child SVG) inside `.sc-decree-card.sc-decree-living-card` depicting decree seal emblems without obstructing stats, duration meters, costs, or the Issue action button.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/DecreeLivingGlyph.test.tsx` (13 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 803, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 519ms.

## 2026-11-09 — Richer living Decree cards (wave/decree-living)

- **Royal decree cards (`DecreesPanel` → `DecreeCard`):** the wax-seal pip now sits in a round seal-tinted chip beside a stacked **Name / Duration / Effect** column (`DecreeLivingRows`). Name carries a seal + status tag (e.g. *muster · ready*, *envoys · in force*, *crown · short*); Duration keeps "Not sworn · lasts Ns" or "Ns left · of Ns" with a 4px remaining-share meter; Effect keeps the decree blurb and "active" while in force.
- **Layout:** uppercase row labels (hidden under 520px), tone rule left of Duration and Effect, dashed rule above Effect; the chip glows in its seal tint while a decree is in force, the Duration rule breathes and the Effect row glows (off under reduced motion). New `hud/decree-living-rows.css`, scoped to `.sc-decree-living-head` / `.sc-decree-living-row*`.
- **Controls:** cost line and **Issue** button (label, disabled rule, click) unchanged. Court cards (Banquet, Fortify, Trade routes, Chapel tithe) untouched. Living seal glyph strip and watermark stay where they were.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`. No new game math.
- **Tests:** new `hud/DecreeLivingRows.test.tsx`; `DecreeLedger.test.tsx` and `DecreeLivingGlyph.test.tsx` now anchor on the living head instead of the old ledger class. Sim 323, app 799, server 158 pass. App build succeeds.

## 2026-11-09 — Living research glyphs under research cards (bakeoff/gemini-research-living)

- **Living research glyph strips (`ResearchLivingGlyph` / `StudyLivingGlyph`):** Added left-aligned 14×14 living SVG scholarly emblems directly beneath the stacked Name, Progress, and Bonus rows in each Study card (`ResearchBar.tsx`), with subtle glow (`sc-research-glow-layer`), pulse (`sc-research-pulse-layer`), and drift (`sc-research-drift-layer`) motion across Studying (scribes ink drift), Open (lectern open drift), Known (codified treatise calm), and Sealed (hall sealed pulse) states across Agronomy (folio leaf/furrow), Masonry (ashlar plumb/keystone), Cartography (astrolabe star/compass), Tactics (commander banner/standard), Horsemanship (charger steed helm/mane), and Siegecraft (poliorcetics trebuchet/shot).
- **Corner-confined card watermarks (`ResearchLivingUnderlay` / `StudyLivingUnderlay`):** Added 30×30 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.06..0.15` wrapper, `0.28` child SVG) inside `.sc-study-living-card.sc-research-living-card` depicting scholarly discipline emblems without obstructing stats, meters, Study, or Cancel actions.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/AcademyLivingGlyph.test.tsx` (11 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 793, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 748ms.

## 2026-11-09 — Richer living Research cards (wave/research-living)

- **Study cards (`ResearchBar`, Academy / lectern):** the status scroll pip now sits in a small discipline-tinted chip beside a stacked **Name / Progress / Bonus** column (`StudyLivingRows`). Name carries a discipline + status tag (e.g. *agronomy · open*, *siegecraft · sealed*); Progress keeps Known / "Ns left · studying" / "Not started · Ns to study" with a 4px meter; Bonus keeps the effect text and "active" once known.
- **Layout:** uppercase row labels (hidden under 520px), tone rule on the left of Progress and Bonus, dashed rule above Bonus; the chip glows softly while studying and the active Progress rule breathes (off under reduced motion). New `hud/study-living-rows.css`, scoped to `.sc-study-living-head` / `.sc-study-living-row*`.
- **Controls:** **Study** buttons (label, disabled rule, click) and the **Cancel** button in the Progress row are unchanged. Living glyph strip and watermark stay where they were.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`. No new game math.
- **Tests:** new `hud/StudyLivingRows.test.tsx`; `AcademyLivingGlyph.test.tsx` now anchors on the living head instead of the old ledger class.

## 2026-11-09 — Living building glyphs under building cards (bakeoff/gemini-building-living)

- **Living building glyph strips (`BuildingLivingGlyph` / `WorkLivingGlyph`):** Added left-aligned 14×14 living SVG architectural emblems directly beneath the stacked Name, Level, Staffed, and Bonuses rows in each Standing works card (`WorkCard.tsx`), with subtle glow (`sc-building-glow-layer`), pulse (`sc-building-pulse-layer`), and drift (`sc-building-drift-layer`) motion across Working (hearth/yards/coffers/beacon/sanctum lit), Standing (hearth warm / ward standing), Idle (hall uncrewed pulse), and Scarred (siege scarred alert pulse) states across Hearth (farm/granary/cottage), Craft (lumber/sawmill/quarry/mason), Mint (gold mine/market/mint), Martial (barracks/stables/range/siege/watchtower/walls/gate/keep), and Sanctum (academy/chapel/infirmary).
- **Corner-confined card watermarks (`BuildingLivingUnderlay` / `WorkLivingUnderlay`):** Added 32×32 bottom-right pocket watermarks (`right: 2px; bottom: 24px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.14..0.18` wrapper, `0.28` child SVG) inside `.sc-work-card` / `.sc-building-card` depicting architectural elevations without obstructing stats, meters, Demolish, or Repair actions.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/WorkLivingGlyph.test.tsx` (14 tests) and `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 766, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 702ms.

## 2026-11-09 — Richer living Building cards (wave/building-living)

- **Building cards (`WorkCard`, Kingdom tab Standing works):** hall chip now sits beside a stacked **Name / Level / Staffed** column (`WorkLivingRows`). Name carries a small hall-domain tag; Level keeps `lv N / max`, steps to cap and a thin meter; Staffed keeps the staff lift, crew note and meter. Bonuses row, living hall glyph strip and watermark stay below.
- **Layout:** small uppercase labels and notes (hidden under 520px), tone rules on the left of each row, dashed rule above Staffed; a crewed hall's Staffed rule breathes, an empty hall's blinks warn (both off under reduced motion). New `hud/work-living-rows.css`, scoped to `.sc-work-living-*`.
- **Controls:** Demolish / Repair buttons kept as-is.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`.
- **Tests:** new `hud/WorkLivingRows.test.tsx` (row split, stack order, scarred fog, every buildable type living, CSS isolation); `WorkStatus.test.tsx` scarred assertion moved to the living row class.

## 2026-11-09 — Living unit glyphs under unit cards (bakeoff/gemini-unit-living)

- **Living unit glyph strips (`UnitLivingGlyph`):** Added left-aligned 14×14 living SVG martial emblems directly beneath the stacked Name, Power, Cost, and Readiness rows in each Army unit card (`UnitCard.tsx`), with subtle glow (`sc-unit-glow-layer`), pulse (`sc-unit-pulse-layer`), and drift (`sc-unit-drift-layer`) motion across Locked (calm sealed lore), Drilling (cadre training pulse), Ready (levy ready drift), and Short (stores short pulse) states across Infantry (crossed blades), Ranged (recurve longbow), Cavalry (charger destrier helm), and Command (winged coronet keystone).
- **Corner-confined card watermarks (`UnitLivingUnderlay`):** Added 38×38 bottom-right pocket watermarks (`right: -4px; bottom: -4px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.10..0.18` wrapper, `0.26` child SVG) inside `.sc-unit-card.is-living` depicting family martial emblems without obstructing stats, meters, batch counters, or train actions.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/UnitLivingGlyph.test.tsx` (11 tests) and updated `LivingGlyphSoften.test.ts` (7 tests). Sim 323, app 762, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 640ms.

## 2026-11-09 — Richer living Unit cards (wave/unit-living)

- **Unit cards (`UnitCard`, Army tab):** art now sits beside a stacked **Name / Power / Cost** column (`UnitLivingRows`). Name carries a small family tag; Power keeps home/away counts and a thin meter; Cost keeps batch size and drill time. Ready row, living glyph strip and watermark stay below.
- **Layout:** small uppercase labels (hidden under 520px), tone rules on the left of each row, dashed rule above Cost; the Cost rule breathes on short-of-stores cards (off under reduced motion). New `hud/unit-living-rows.css`, scoped to `.sc-unit-living-*`.
- **Controls:** train button, disabled/tooltip rules and x1/x5/x10 batch buttons kept as-is. Cards without status rows render the old layout.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`.
- **Tests:** new `hud/UnitLivingRows.test.tsx` (row split, stack order, legacy fallback, ArmyTab every card living).

## 2026-11-08 — Living resource glyphs under resource cards (bakeoff/gemini-resource-living)

- **Living resource glyph strips (`ResourceLivingGlyph`):** Added left-aligned 14×14 living SVG resource emblems directly beneath the stacked Name, Stock, and Income rows in each Resource strip card (`ResourceHud.tsx`), with subtle glow (`sc-resource-glow-layer`), pulse (`sc-resource-pulse-layer`), and drift (`sc-resource-drift-layer`) motion across Empty/Bare (alert pulse danger), Full/Capped (alert pulse warn), Earning/Intake (intake drift), and Idle (calm resting) states across Harvest sheaf (Food), Timber cord (Wood), Ashlar cairn (Stone), and Crown mint (Gold).
- **Corner-confined card watermarks (`ResourceLivingUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.10..0.18` wrapper, `0.28` child SVG) inside `.sc-resource-living` depicting harvest sickle and wheat bundle (food), felled logs and felling ax (wood), foundation ashlar and chisel (stone), and radiant crown coin with bullion ingots (gold) without obstructing stock values, meters, or income rates.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/ResourceLivingGlyph.test.tsx` (6 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 762, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 669ms.

## 2026-11-08 — Richer living Resource strip cards (wave/resource-living)

- **Resource cards (`ResourceHud`):** Food, Wood, Stone and Gold cards stack Name, **Stock** (amount / cap with a thin meter when capped) and **Income** (`+N/s` or dim *idle*) rows. Per-resource tone on the stock rule and meter; full/bare meters breathe (off under reduced motion).
- **Layout:** small uppercase row labels (hidden under 520px), dashed rule above the income row. New `hud/resource-living.css`, scoped to `.sc-resource-living*`.
- **Controls:** tooltip, list roles, full/bare tones and pips kept as-is.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`.
- **Tests:** new `hud/ResourceHud.test.tsx` (row stack, income/idle, no meter without cap).

## 2026-11-08 — Living flag/camp glyphs under flag cards (bakeoff/gemini-flag-living)

- **Living flag glyph strips (`FlagLivingGlyph`):** Added left-aligned 14×14 living SVG flag and camp emblems directly beneath the stacked rows on Kingdom tab 4-row Flags cards (`OutpostLivingCard.tsx`), with subtle glow (`sc-flag-glow-layer`), pulse (`sc-flag-pulse-layer`), and drift (`sc-flag-drift-layer`) motion across Threatened (alert pulse redoubt), Guarded (garrison flag with realm swallowtail banner and stock flair), and Bare (frontier claim) states.
- **Corner-confined card watermarks (`FlagLivingUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.10..0.16` wrapper, `0.28` child SVG) inside `.sc-outpost-card.sc-flag-living` depicting tall wooden flagstaff with halyard rigging, flying swallowtail realm banner, command marquee tent, and palisade stakes without obstructing text, stock meters, or Abandon actions.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/FlagLivingGlyph.test.tsx` (13 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 756, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 691ms.

## 2026-11-08 — Richer living Flags cards on the Kingdom tab (wave/flag-living)

- **Flag rows (`OutpostLivingCard`):** Kingdom tab Flags cards stack Name, Camp, Flag and a new **Stock** resources row (node pile left of max with a thin meter, Dry, or No pile). Tones: safe / warn under a quarter / danger when dry / calm for no pile. Low or dry meters breathe (off under reduced motion).
- **Layout:** zebra rows, larger name line, dashed rule above the resources row. New `hud/flag-living.css`, scoped to `.sc-flag-living`.
- **Controls:** Abandon button, warn/done border, living glyph strip and watermark kept as-is.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`.
- **Tests:** `hud/OutpostLivingCard.test.tsx` gains resources-row, low/dry, no-pile and CSS-file tests.

## 2026-11-08 — Living camp/flag glyphs under camp cards (bakeoff/gemini-camp-living)

- **Living camp glyph strips (`CampLivingGlyph`):** Added left-aligned 14×14 living SVG camp and flag emblems directly beneath the stacked rows on War Room garrison camp cards (`CampLivingRows.tsx`), with subtle glow (`sc-camp-glow-layer`), pulse (`sc-camp-pulse-layer`), and drift (`sc-camp-drift-layer`) motion across Threatened (alert pulse redoubt), Flying (garrison camp tent with heraldic banner and stock flair), and Struck (contested flag) states.
- **Corner-confined card watermarks (`CampLivingUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.12..0.18` wrapper, `0.28` child SVG) inside `.sc-camp-card.is-living` depicting command pavilion, flying banner, palisade stakes, and node emblems without obstructing text, power bars, or Recall actions.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/CampLivingGlyph.test.tsx` (10 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 739, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 633ms.

## 2026-11-08 — Living camp rows on War Room garrison cards (wave/camp-living)

- **Camp rows (`CampLivingRows`):** War Room garrison cards stack Name (node + coords), Flag (Flying / Under threat with realm and ETA / Struck) and Stock (node pile left of max, Dry, or No pile). Tone pips and a left rule colour each row; danger pip pulses (off under reduced motion).
- **ForceCard:** new optional `living` slot rendered under the ledger. Other ForceCard users unchanged.
- **Controls:** Recall, power bar and risk row kept as-is.
- **Invariants:** App-only. No changes to `packages/sim`, `server/` or `theme.css`. Styles in `hud/camp-living.css`.
- **Tests:** `hud/CampLivingRows.test.tsx` (7 tests). Sim 323, app 729, server 158 pass. App build succeeds.

## 2026-11-08 — Living camp/flag glyphs under outpost cards (bakeoff/gemini-outpost-living)

- **Living outpost glyph strips (`OutpostLivingGlyph`):** Added left-aligned 14×14 living SVG camp and flag emblems directly beneath the stacked rows on Kingdom tab outpost cards (`OutpostLivingCard.tsx`), with subtle glow (`sc-outpost-glow-layer`), pulse (`sc-outpost-pulse-layer`), and drift (`sc-outpost-drift-layer`) motion across Threatened (alert pulse redoubt), Guarded (garrison camp tent with heraldic banner), and Bare (frontier flag) states.
- **Corner-confined card watermarks (`OutpostLivingUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.10..0.16` wrapper, `0.28` child SVG) inside `.sc-outpost-card.is-living` depicting command pavilion, flying banner, and palisade stakes without obstructing text or Abandon action.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/OutpostLivingGlyph.test.tsx` (9 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 722, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 654ms.

## 2026-11-08 — Living outpost cards on the Kingdom tab (wave/outpost-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Kingdom tab **Flags** cards now stack three rows: **Name** (node name + coords), **Camp** (garrison power + soldier count, or "Unguarded") and **Flag** ("Flying", or "Under threat" with the inbound host and seconds).
- Replaces the raw node id head and the one-line status text. The Abandon button and the card border state are unchanged.
- Values come only from the province, `garrisonAt`, `garrisonPower`, `incomingOnProvince`, and the tab's fog-aware realm name. Styles in new `hud/outpost-living.css`.
- Tests: `hud/OutpostLivingCard.test.tsx` (9 tests). Sim 323, app 713, server 158 pass; `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living node pile glyphs under node cards (bakeoff/gemini-node-living)

- **Living node pile glyph strips (`NodePileLivingGlyph`):** Added left-aligned 14×14 living SVG pile emblems directly beneath the stacked rows and meter on gather node cards (`NodeLivingCard.tsx`), with subtle glow (`sc-node-glow-layer`), pulse (`sc-node-pulse-layer`), and drift (`sc-node-drift-layer`) motion across Timber stand (cordwood logs), Stone outcrop (ashlar cairn), and Forage field (grain bushels).
- **Corner-confined card watermarks (`NodePileUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.11..0.16` wrapper, `0.28` child SVG) inside `.sc-node-card.is-living` so node name, stock ratios, and pile left counts remain completely unobstructed.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/NodePileLivingGlyph.test.tsx` (11 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 704, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 697ms.

## 2026-11-08 — Living node card in ProvinceInspect (wave/node-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Selecting a seen gather node (Timber stand, Stone outcrop, Forage field) now shows a living node card in the Tile group that stacks three rows: **Name** (node name with its resource), **Stock** (`have/max`, "full", or the refill pace, red "dry" at zero) and **Pile** ("Untouched" or "N <res> left", with the board badge text), plus a thin stock meter.
- Replaces the old one-line node stock text and the "Board badge" span. The `<res> left` fact and the Gather here / Tile is dry button are unchanged.
- Values come only from `nodeStock`, `nodeStockMax`, `storedNodeStock`, `GATHER_NODES`, `NODE_REGEN_PERIOD`, and `stockBadge`. Styles in new `hud/node-living.css`.
- Tests: `hud/NodeLivingCard.test.tsx` (7 tests). Sim 323, app 694, server 158 pass; `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living quill glyphs under ledger cards (bakeoff/gemini-ledger-living)

- **Living quill glyph strips (`QuillLivingGlyph`):** Added left-aligned 14×14 living SVG chronicler quills directly beneath the stacked rows on Ledger of Crowns cards (`LedgerCard.tsx`), with subtle glow (`sc-ledger-glow-layer`), pulse (`sc-ledger-pulse-layer`), and drift (`sc-ledger-drift-layer`) motion across Martial (crimson rubric), Triumph (gilded illumination), Crown (royal court script), and Archive entries.
- **Quill pip animations & underlays:** Added living sway and wet ink droplet pulse to `QuillPip` inside `.sc-ledger-card.is-living`, plus 34×34 bottom-right pocket watermarks (`QuillLivingUnderlay`) with radial vignette fade masks and dedicated low opacity (`0.11..0.15` wrapper, `0.28` child SVG).
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/QuillLivingGlyph.test.tsx` (11 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 684, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 703ms.

## 2026-11-08 — Living status rows on Ledger of Crowns cards (wave/ledger-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Each Ledger of Crowns line (Crown tab) now stacks two status rows: **Time** (`t<tick>` plus the entry kind as a tinted tag) and **Entry** (the text). Quill pip, kind accent colours, order, empty state, and save-audit lines unchanged.
- Values come only from each entry's existing `tick`, `kind`, `text`. Styles in new `hud/ledger-living.css`; `ledger-card.css` untouched.
- Tests: `hud/LedgerCard.test.tsx` (4 tests). Sim 323, app 676, server 158 pass; `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living vault seal glyphs under vault cards (bakeoff/gemini-vault-living)

- **Living vault seal glyph strips (`VaultSealLivingGlyph`):** Added left-aligned 14×14 living SVG security seals directly beneath the stacked rows on Kingdom vault cards (`VaultLivingCard.tsx`), with subtle glow (`sc-vault-glow-layer`), pulse (`sc-vault-pulse-layer`), and drift (`sc-vault-drift-layer`) motion across Food (cellar hatch), Wood (timber deadbolt), Stone (crypt keystone), and Gold (treasury dial).
- **Corner-confined card watermarks (`VaultSealUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.11..0.18` wrapper, `0.28` child SVG) inside `.sc-vault-card.is-living` so stock numbers, safety floors, and full indicators remain completely unobstructed.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/VaultSealLivingGlyph.test.tsx` (10 tests) and updated `LivingGlyphSoften.test.ts`. Sim 323, app 673, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 694ms.

## 2026-11-08 — Living vault cards on the Kingdom tab (wave/vault-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Under the existing "Vault keeps (raid cannot take)" line, the Kingdom tab now shows four vault cards (Food, Wood, Stone, Gold). Each card stacks three rows: **Name** ("Food vault"), **Stock** (have / storage cap, red with "full" when the store is full), **Safety** ("All hidden" in green when stock is at or under the vault floor, otherwise "N exposed" in amber, with the floor shown beside it).
- Every value comes from the sim's existing `resourceLedger`. The existing vault line and its "Raise Keep, Mint, or Granary" hint stay as they were. Styles in `hud/vault-living.css`.
- Tests: `hud/VaultLivingCard.test.tsx` (6 tests). Sim 323, app 663, server 158 pass; `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living terrain glyphs under atlas province cards (bakeoff/gemini-atlas-living)

- **Living terrain glyph strips (`AtlasTerrainLivingGlyph`):** Added left-aligned 14×14 living SVG terrain emblems directly beneath the stacked rows on Overworld Atlas province cards (`AtlasProvinceCard.tsx`), with subtle glow (`sc-atlas-glow-layer`), drift (`sc-atlas-drift-layer`), and pulse (`sc-atlas-pulse-layer`) motion across Plain, Wood, Hill, Waste, Shore, Peak, and Uncharted Fog.
- **Corner-confined card watermarks (`AtlasTerrainUnderlay`):** Added 34×34 bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low opacity (`0.13` wrapper, `0.28` keyframes) inside `.sc-atlas-card.is-living` so card text, coordinates, and map controls remain completely unobstructed.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/AtlasTerrainLivingGlyph.test.tsx` (9 tests). Sim 323, app 657, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 914ms.

## 2026-11-08 — Living province cards under the Overworld Atlas (wave/atlas-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- The World tab's Kingdom Atlas now has a card strip under the map. Each card stacks three rows: **Name** (node name, e.g. "Timber stand", or "Your hold", with grid coords), **Terrain** (with a terrain-coloured pip), **Owner** (You / rival realm / Empty).
- A **Selected** card follows the clicked province; a dashed **Pointing at** card appears while hovering a different tile; a **Home** card shows when nothing is selected or hovered. Fog shows "Uncharted" / "Unknown" with coords only.
- Drag-to-pan, click-to-select, and Recenter are unchanged. Styles in `hud/atlas-living.css`.
- Tests: `hud/AtlasProvinceCard.test.tsx` (8 tests). Sim 323, app 648, server 158 pass; `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Softened living glyphs and underlays across status cards (bakeoff/gemini-readability-polish)

- **Lowered watermark opacity floor:** Across all 10 card domains (Market, Works, Hold, People, Army units, War Room forces, Events & Quests, Academy studies, Royal Decrees, Diplomacy realms & pacts), corner underlay wrapper opacities are now capped at <= 0.20 (ranging from 0.07 for closed/idle states to 0.18 for active/ready states, down from earlier 0.22..0.35), with underlay SVGs softened to 0.26..0.30.
- **Toned-down glow intensity & motion:** Clamped all glow layers (`.sc-*-glow-layer`) to drop-shadow(0 0 1px currentColor) with opacity 0.38 (down from 0.70..0.95), calmed pulse layers to 0.48, and lowered CSS variable glows to low-alpha washes (rgba(..., 0.16)).
- **Board & pace softening:** Softened atmospheric terrain selection aura, keep beacon rays, hearth glow, and fog clouds on the board (0.14..0.26), plus inline pace halos (<= 0.25).
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only markup, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/LivingGlyphSoften.test.ts` (9 tests). Sim 323, app 640, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 857ms.

## 2026-11-08 — Living card readability polish (wave/readability-polish)

- **Row spacing and contrast:** Added `packages/app/src/hud/living-readability.css`, loaded from `main.tsx`. Decree, Diplomacy, Events, Study, and Force ledger rows get a 5px stack gap, `3px 6px 3px 7px` padding, `line-height: 1.35`, and an 8% tint of each row's tone. Living cards get an 8px gap.
- **Text contrast:** Ledger labels and sub-lines go to 10.5px with opacity 0.8 to 0.82, up from about 0.6 to 0.65. Glyph flair captions go to 10px with opacity 0.78 to 0.8, up from 0.56 to 0.72. Calm and closed states fade less.
- **Unchanged:** Action buttons (not targeted), `theme.css`, the per-tab living CSS files, `packages/sim`, `server/`. No rule or number changes.
- **Tests:** Added `packages/app/src/hud/LivingReadability.test.ts` (4 tests: covers every ledger family, no button selectors, opacity floor of 0.6 or more, loads after `theme.css`). Sim 323, app 631, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living crest glyphs under realm and pact cards (bakeoff/gemini-diplo-living)

- **Living realm crest & pact seal strips (`RealmLivingGlyph`, `PactLivingGlyph`):** Added left-aligned `14×14` living SVG emblem strips directly beneath `DiploLedger` on realm cards (`RealmCard.tsx`, `WorldPanel.tsx`) and pact cards (`WorldPanel.tsx`), with subtle glow (`sc-diplo-glow-layer`), drift (`sc-diplo-drift-layer`), and pulse (`sc-diplo-pulse-layer`) motion:
  - *Realm cards*: Stance-aware heraldic illumination across war (*"Hostile banner · war match-up N vs N"*), truce (*"Truce in force · Ns of peace remain"*), friendly (*"Warm ally · opinion +N"*), and wary (*"Guarded borders · opinion N"*) stances, with bespoke crest charges for Imperial Crown, Iron Keep Greatswords, Caravel, Waraxes, and Trident.
  - *Pact cards*: Insignia across orders (chivalric blade), pacts (treaty stilettos), and guilds (artisan compass & hammer), displaying member and leadership flairs (*"Crown sovereign · leading N sworn members"*, *"Sworn member · N crowns bound"*).
- **Corner-confined card watermarks (`RealmLivingUnderlay`, `PactLivingUnderlay`):** Added `34×34` bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low-opacity keyframes (`<= 0.22` wrapper, `<= 0.25` keyframes) so ledger text, details, and action buttons stay crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `diplo-living.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/DiploLivingGlyph.test.tsx` (9 tests). Sim 323, app 627, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds in 806ms.

## 2026-11-08 — Living status rows on Diplomacy realm and pact cards (wave/diplo-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- `RealmCard` (War tab) and the Known Crowns cards (World tab) now open with a `DiploLedger`: **Realm** (crest + name), **Stance** (stance label, truce seconds, opinion), **Power** (match-up with share bar on the War tab; scouted power or "?" on the World tab).
- Faction (pact) cards on the World tab open with **Pact** (seal + name + kind), **Stance** (member / open / too cold, same -10 rule as Join), **Power** (sworn count, "you lead").
- All existing buttons unchanged. Styles in `hud/diplo-living.css`; war stance pulses and truce breathes, both off under reduced motion.
- Tests: `hud/DiploLedger.test.tsx` (8 tests). Sim 323, app 618, server 158 pass; `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living decree seal glyphs under royal decree cards (bakeoff/gemini-decrees-living)

- **Living decree seal strip (`DecreeLivingGlyph`):** Added left-aligned `14×14` living SVG seal emblems directly beneath `DecreeLedger` (above `.sc-decree-cost`) on all royal decree cards in `DecreeCard.tsx`, with subtle glow (`sc-decree-glow-layer`), drift (`sc-decree-drift-layer`), and pulse (`sc-decree-pulse-layer`) motion:
  - *Muster the Host (`muster`)*: Crossed arming blades, spiked war coronet, and rally standard with fiery martial gleam (*"Host mustered · 10% cheaper training · Ns left"*, *"Host Muster Seal prepared · stores ready to issue"*).
  - *Harvest Rite (`rite`)*: Upright wheat stalk with seed ears, crescent harvest sickle, and solar grain spark (*"Rite in force · +3 production yield · Ns left"*, *"Harvest Rite Seal prepared · stores ready to issue"*).
  - *Send Envoys (`envoys`)*: Courier messenger wings, treaty parchment scroll, and diplomatic signet star (*"Envoys riding · +6 gift opinion · Ns left"*, *"Chancellery Envoy Seal prepared · stores ready to issue"*).
  - *Royal Crown fallback (`crown`)*: Stamped signet matrix and imperial crown.
- **Corner-confined card watermarks (`DecreeLivingUnderlay`):** Added `34×34` bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low-opacity keyframes (`<= 0.22` wrapper) so `DecreeLedger` text, costs, and the **Issue** button stay crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `decree-living.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/DecreeLivingGlyph.test.tsx` (9 tests). Sim 323, app 610, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-08 — Living status rows on royal decree cards (wave/decrees-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- `DecreeCard` now opens with a `DecreeLedger`: **Decree** (wax seal + name + status), **Time left** (seconds left with a draining bar while sworn; table length otherwise), **Effect** (blurb). Built only from `DECREES` and `decreeUntil`, which the card already read.
- Cost line and **Issue** button unchanged. Styles in `hud/decree-living.css`; the decree grid widens its column minimum so the rows fit.
- Tests: `hud/DecreeLedger.test.tsx` (7 tests). Full `npm test` passes; `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living research glyphs under Academy and Study cards (bakeoff/gemini-academy-living)

- **Academy lectern & per-topic study strips (`AcademyLecternLivingGlyph`, `StudyLivingGlyph`):** Added left-aligned living SVG scholarly emblems directly beneath the Academy Lectern summary and beneath `StudyLedger` on all 10 study cards in `ResearchBar.tsx`, with subtle glow (`sc-academy-glow-layer`), drift (`sc-academy-drift-layer`), and pulse (`sc-academy-pulse-layer`) motion:
  - *Academy Lectern strip*: Open codex tome with pulsing lamp flame while studying (*"Lectern lamp lit · studying …"*), sky-blue `-20%` Academy pace indicator (*"Academy armillary · -20% study pace · N/10 codified"*), field lectern state, and mastered codex star (*"Academy codex complete · all 10 studies codified"*).
  - *10 bespoke topic emblems*: Distinct SVG geometry across `husbandry`, `forestry`, `masonry`, `logistics`, `surveying`, `fieldcraft`, `drill`, `screening`, `horse`, and `siege`, paired with folio status flairs (*"· scribes ink"*, *"· lectern -20%"*, *"· lectern open"*, *"· codified"*, *"· hall sealed"*).
- **Corner-confined card watermarks (`StudyLivingUnderlay`):** Added `30×30` bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low-opacity keyframes (`<= 0.22` wrapper, `<= 0.50` keyframes) so `StudyLedger` text and `Study` / `Cancel` buttons stay crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `academy-living.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/AcademyLivingGlyph.test.tsx` (8 tests). Sim 323, app 594, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living status rows on Academy study cards (wave/academy-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Each study on the Academy / lectern (`ResearchBar`, shown in the Keep hall Lectern room and the tutorial banner) is now a card with **Name**, **Progress**, **Bonus** rows built from values the bar already read.
- **Study** buttons are the same buttons (same label, disabled rule, click) under the rows. **Cancel** moved into the Progress row of the active study.
- Progress fill for an active study reads the sim's stored `research_<id>_total` flag; saves without it show a moving bar instead of a fraction.
- Living touches: active Progress edge breathes, a known Bonus glows softly. Reduced-motion turns them off.
- New `hud/StudyLedger.tsx` + `hud/academy-living.css`.
- Tests: new `hud/StudyLedger.test.tsx` (8 tests). Sim 323, app 586, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living omen and scroll glyphs under Event and Quest cards (bakeoff/gemini-events-living)

- **Living omen & scroll strips (`EventOmenLivingGlyph`, `QuestScrollLivingGlyph`):** Added left-aligned `14×14` living SVG emblems and state flairs directly beneath `EventsLedger` on `EventCard.tsx` and `QuestCard.tsx` with subtle glow (`sc-events-glow-layer`), drift (`sc-events-drift-layer`), and pulse (`sc-events-pulse-layer`) motion:
  - *Event omens*: Streaking celestial fire-star & stardust (`comet` — *"Comet omen · blazing sky"*, *"Comet omen · foretold"*), perched prophetic raven & seer eye (`raven` — *"Raven omen · wings aloft"*, *"Raven omen · perched watch"*, *"Raven portent · stores blighted"* on spoilage), and swaying tied wheat sheaf (`harvest` — *"Harvest omen · golden sheaf"*, *"Timber omen · windfall"*, *"Harvest omen · gathered"*), plus *"… · choice awaits"* pulse when choices are pending.
  - *Quest scrolls*: Unfurled mandate scroll with poised feather quill (`open` — *"Mandate scroll · unsealed"*), illuminated royal scroll with pulsing signet seal & crown star (`ready` — *"Royal scroll · seal lit"*), and rolled bound chronicle scroll (`claimed` — *"Archived scroll · sealed"*).
- **Corner-confined card watermarks (`EventOmenUnderlay`, `QuestScrollUnderlay`):** Added `32×32` bottom-right pocket watermarks (`right: -2px; bottom: -2px; z-index: 0`) with radial vignette fade masks and dedicated low-opacity keyframes (`<= 0.23` wrapper, `<= 0.52` keyframes) so `EventsLedger` text and choice / `Claim` buttons stay crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `events-living.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/EventsLivingGlyph.test.tsx` (9 tests). Sim 323, app 578, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living war glyphs under War Room force cards (bakeoff/gemini-war-living)

- **Living warband, cloak, cart & tent strip (`WarLivingGlyph`):** Updated the left-aligned `14×14` living SVG emblem and flair strip beneath `ForceLedger` and `ForceStatus` on every War Room force card (`ForceCard.tsx`) with bespoke artwork and subtle glow (`sc-war-glow-layer`), pulse (`sc-war-pulse-layer`), and drift (`sc-war-drift-layer`) motion:
  - *Warbands (`hostile` / `emblem-warband`)*: Horned iron helm, surcoat, and morningstar pulsing during high risk (*"Warband march · high risk"*, *"Warband march · advancing"*, *"Warband host · massed"*).
  - *Cloaks (`scout` / `emblem-cloak`)*: Hooded stealth cloak, brooch clasp, and brass spyglass drifting gently while ranging (*"Cloak outrider · ranging"*, *"Cloak watch · posted"*).
  - *Carts (`gather` / `emblem-cart`)*: Timber cargo wagon, yoke, spoked wheel, and grain sacks/crates distinguishing laden return hauls from empty outbound runs (*"Cart laden · hauling"*, *"Cart empty · outbound"*, *"Supply cart · on road"*, *"Supply cart · posted"*).
  - *Tents (`garrison` / `emblem-tent`)*: Ridgepole pavilion tent, pennant finial, leaning spear, and glowing camp lantern (*"Tent under threat"*, *"Pavilion tent · relocating"*, *"Pavilion tent · standing watch"*).
- **Corner-confined card watermarks (`WarLivingUnderlay`):** Confined the ambient watermark to a `34×34` bottom-right pocket (`right: -2px; bottom: -2px; z-index: 0`) with a radial vignette fade mask and dedicated low-opacity keyframes (`<= 0.25` wrapper, `<= 0.52` keyframes) so stacked `ForceLedger` and `ForceStatus` values never obscure.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `force-ledger.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Updated `packages/app/src/hud/WarLivingGlyph.test.tsx` (9 tests). Sim 323, app 561, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living status rows on Events and Quests cards (wave/events-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Event and quest cards now stack **Name**, **Progress**, **Reward** rows built from existing values. Quest Claim button moved into the Reward row; event choice buttons unchanged.
- Living touches: in-progress edges breathe, a ready quest reward glows, the latest event title shimmers. Reduced-motion turns them off.
- New `hud/EventsLedger.tsx` + `hud/events-living.css`; `hud/EventCard.tsx` and `hud/QuestCard.tsx` render it.
- Tests: new `hud/EventsLedger.test.tsx` (8 tests). `npm test` and `npm run build -w @second-crown/app` pass.

## 2026-11-07 — Living ledger rows on War Room force cards (wave/war-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Each War Room force card now stacks four ledger rows: **Name** (chip, name, captain), **Destination** (target and the old detail text), **ETA** (seconds / "gathering · Ns" / "Posted", with the trip bar when available), **Action** (the same Recall or Sally button; "None" when there is no action). Power and Risk rows stay below. ETA no longer shows twice.
- Tone-coloured left edges per row; the ETA edge breathes while a force is moving and a ready action glows softly. Reduced-motion turns the motion off.
- New `hud/ForceLedger.tsx` + `hud/force-ledger.css`; `hud/ForceCard.tsx` renders it. `WarRoom.tsx` unchanged.
- Tests: new `hud/ForceLedger.test.tsx` (7 tests). `npm test` and `npm run build -w @second-crown/app` pass.

## 2026-11-07 — Living walker glyphs under People/Job cards (bakeoff/gemini-people-living)

- **Living walker & idle-pose strip (`PeopleLivingGlyph`):** Added a left-aligned `15×15` living SVG emblem and flair strip directly beneath `JobStatusStack` on every People card (`JobCard.tsx`):
  - *Assigned walkers (`pose-walking`)*: Striding walker silhouette with footpath glow (`sc-people-glow`), forward stride drift (`sc-people-walker-drift`), and pulsing trade charge (`sc-people-walker-pulse`) tailored to all six citizen trades (`farmer` hoe & furrow, `woodcutter` felling axe, `miner` pickaxe, `merchant` ducat coin, `guard` watch spear, `scholar` tome & star).
  - *Idle poses (`pose-idle`)*: Seated resting villager on a timber bench beside a camp ember (`sc-people-idle-drift` + `sc-people-idle-pulse`), pulsing in warm amber when open posts await (*"Resting · posts open"*) or breathing calmly before a staffed hall stands (*"Resting · no hall yet"*).
- **Corner-confined card watermarks (`PeopleLivingUnderlay`):** Added `28×28` bottom-right corner watermarks across all seven `PeopleCraft` variants (`idle`, `farmer`, `woodcutter`, `miner`, `merchant`, `guard`, `scholar`) with radial vignette masks and capped low opacity (`<= 0.22` wrapper, `<= 0.48` keyframes) so card text, the `Post at…` picker, and the `Idle` button remain crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `job-status-stack.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/PeopleLivingGlyph.test.tsx` (9 tests). Sim 323, app 556, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living status rows on People cards (wave/people-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- Each People card now stacks three status rows under the "Walks to" line: **Job** (trade and hand count; Idle card says "No trade yet"), **Post** (walk-to sites, same labels as the card line; Idle card shows how many posts the picker offers), **Idle** (Idle card: hands waiting; other cards: spare hands idle in the kingdom, or "every hand posted"). Tone-coloured left edge and breathing pip per row; reduced-motion turns the motion off.
- New `hud/JobStatusStack.tsx` + `hud/job-status-stack.css`; `hud/JobCard.tsx` renders it; `PeoplePanel.tsx` passes `kingdomIdle`. "Post at…" picker and Idle button unchanged.
- Tests: new `hud/JobStatusStack.test.tsx` (10 tests). Sim 323, app 547, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living hold glyphs under the hold status cards (bakeoff/gemini-hold-living)

- **Living hold glyph strip (`HoldLivingStrip`):** Added a 4-domain decorative SVG strip directly beneath `HoldStatusStack` on the joined hold panel (`JoinHoldCard.tsx`), giving **works**, **stores**, **stamps**, and **key** subtle glow, pulse, and drift motion:
  - *Works (`domain-works`)*: Hammer & spearhead crest pulsing briskly while militia train (*"Drilling +N"*), drifting warmly when buildings or militia stand (*"Yards active"*), or resting calm when empty (*"Yards quiet"*).
  - *Stores (`domain-stores`)*: Granary coffer & sheaf glowing softly when vaults hold whole goods (*"N/4 stocked"*) or resting muted when bare (*"Vaults bare"*).
  - *Stamps (`domain-stamps`)*: Royal wax signet & crown glowing when stamped (*"N stamped"*) or resting calm when unstamped (*"Unstamped"*).
  - *Key (`domain-key`)*: Trefoil ward key & seal pulsing in amber while a one-time key awaits copying (*"Copy key"*), glowing gold once copied (*"Key copied"*), or drifting softly when joined with an existing key (*"Key warded"*). Never repeats the secret key.
- **Corner-confined card watermarks (`HoldCardUnderlay`):** Added `24×24` bottom-right corner watermarks with per-card silhouettes (`militia`, `farms`, `cottages`, `lumberCamps`, `food`, `wood`, `stone`, `gold`, `stamp`, `key`), radial vignette masks, and capped low opacity (`<= 0.24` wrapper, `<= 0.50` keyframes) inside the hold work, store, stamp, and key cards so card copy and top-right pips stay crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, or `theme.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/HoldLivingGlyph.test.tsx` (11 tests). Sim 323, app 537, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living status rows on the joined hold panel (wave/hold-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- The joined hold panel (Cloud tab → Join hold) now stacks five status rows under the Realm / Tick card: **Works** (militia, farms, cottages, lumber camps, plus training), **Stores** (food, wood, stone, gold, floored like the store cards), **Stamps** (count and newest stamp), **Key** (joined with key / new key shown once / copied; the key itself is not repeated), **Leave** (solo crown untouched / confirm open). Tone-coloured left edge and breathing pip per row; reduced-motion turns the motion off.
- New `hud/HoldStatusStack.tsx` + `hud/hold-status-stack.css`; `JoinHoldCard.tsx` renders it before the action cards. All existing buttons and cards unchanged.
- Tests: new `hud/HoldStatusStack.test.tsx` (12 tests). Sim 323, app 526, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living terrain and structure glyphs on the isometric board (bakeoff/gemini-board-living)

- **Living terrain glyphs (`BoardLiving.tsx`, `OverworldAtlas.tsx`):** Added subtle, low-opacity living SVG glyphs on scouted isometric board tiles without obscuring labels, tokens, or selection chrome:
  - *Peaks (`sc-board-glyph-peak` / `sc-atlas-glyph-peak`)*: Alpine ridge snowcap shimmer, drifting high-altitude mist wisp, and summit star glint.
  - *Woods (`sc-board-glyph-wood` / `sc-atlas-glyph-wood`)*: Gentle canopy bough sway and drifting sylvan spore motes.
  - *Shores (`sc-board-glyph-shore` / `sc-atlas-glyph-shore`)*: Coastal surf ripple arcs and sunlit water glint.
- **Living structure glyphs (`BoardLiving.tsx`, `OverworldAtlas.tsx`):**
  - *Camps & outposts (`sc-board-glyph-camp` / `sc-atlas-camp-smoke`)*: Watchfire ember pulse (cool azure/gold on player flags, warm ember/rose on hostile camps), spark flicker, and rising smoke wisp.
  - *Gather node piles (`sc-board-glyph-node` / `sc-atlas-pile-glint`)*: Resource-tinted plinth gleam and rising stock motes on stocked `woodcut`, `field`, and `quarry` tiles, switching to a calm static contour (`is-dry`) when depleted (`nodeStock <= 0`).
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `packages/render`, or `theme.css`. Strict fog-of-war gating (`isProvinceSeen`), `pointer-events: none !important;` on every decorative layer, untouched hit-testing and camera pan/zoom, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Expanded `packages/app/src/BoardLiving.test.tsx` (17 tests). Sim 323, app 514, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living status rows on ProvinceInspect (wave/board-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No rule or number changes.
- The province inspect card now stacks five status rows under its header: **Terrain**, **Owner**, **Stock** (with a fill bar), **Outpost**, **Garrison**. Each row has a tone-coloured left edge and a breathing pip; the terrain row is coloured by terrain; a dry stock pulses faster. Fog reads Unknown / Unseen. Reduced-motion turns the motion off.
- New `ProvinceStatusStack.tsx` + `province-status-stack.css`; `ProvinceInspect.tsx` renders it after the card head. Existing groups below are unchanged.
- Atlas hit-testing and camera untouched.
- Tests: new `ProvinceStatusStack.test.tsx` (10 tests). Sim 323, app 510, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living hall glyphs under Kingdom work cards (bakeoff/gemini-works-living)

- **Living hall glyphs:** Added subtle living architectural heraldry under the Kingdom Standing works cards (`WorkCard.tsx`), featuring a corner-confined ambient watermark underlay (`WorkLivingUnderlay`) and a left-aligned animated hall emblem strip (`WorkLivingGlyph`) directly beneath the Level / Staffed / Bonuses rows.
- **Hall domain heraldry (`getHallDomain`):**
  - *Hearth (`domain-hearth` — `farm`, `granary`, `cottage`)*: Timbered hall gable rafters and warm hearth flame (*"Hearth lit"* / *"Hearth warm"*).
  - *Craft (`domain-craft` — `lumber_camp`, `sawmill`, `quarry`, `mason`)*: Mason keystone arch, joiner framing, and mill wheel (*"Yards busy"*).
  - *Mint (`domain-mint` — `gold_mine`, `market`, `mint`)*: Guildhall awning pediment, balance beam, and crown bullion (*"Coffers brisk"*).
  - *Martial (`domain-martial` — `barracks`, `stables`, `archery_range`, `siege_workshop`, `watchtower`, `walls`, `gate`, `keep`)*: Crenellated stone parapet, portcullis arch, and watchtower beacon (*"Beacon lit"* / *"Ward standing"*).
  - *Sanctum (`domain-sanctum` — `academy`, `chapel`, `infirmary`)*: Vaulted lancet sanctuary arch and scholar star finial (*"Sanctum lit"* / *"Sanctum calm"*).
- **Living motion & readability:**
  - *Glow, drift & pulse*: Staffed and standing halls gently drift and glow in their domain hue (`sc-works-hall-drift` / `sc-works-underlay-drift`); works lifted by adjacency, pair, or keep bonuses pulse warmly (`sc-works-lifted-pulse`); uncrewed halls breathe softly (*"Hall uncrewed"*); siege-scarred halls pulse in coral red (`sc-works-scarred-pulse`, *"Siege scarred"*).
  - *Zero text or button overlap*: `.sc-works-living-underlay` (`32px × 32px`) sits in the quiet right-hand pocket above the footer `Demolish` / `Repair` button (`right: 2px; bottom: 24px;`) with a radial vignette fade mask and dedicated low-opacity keyframes (`<= 0.55` inside `<= 0.29` wrapper), and card positioning is scoped via `.sc-work-card:has(.sc-works-living-underlay)` so other `.sc-work-card` panels stay untouched.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `work-status.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/WorkLivingGlyph.test.tsx` (10 tests). Sim 323, app 500, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.


## 2026-11-07 — Living status rows on Standing works cards (wave/works-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Building output and bonus rules unchanged.
- Every Standing works card in the Kingdom tab now stacks three rows: **Level** (`lv N / cap` from `maxLevelFor`, "N to cap" or "at cap", with a bar), **Staffed** (`+N%` from `staffBonus` with a bar that reads full at +40%, or Empty, No crew for works with no job, or Scarred · repair to work), **Bonuses** (cluster / pair / keep chips from the existing bonus readers, or none).
- Staffed and Bonuses pips breathe while the work is crewed or lifted; scarred works pulse faster. Reduced-motion turns that off. Scarred works fog Level and Bonuses.
- Demolish and Repair buttons unchanged: same `tryDemolish` / `tryRepair` calls and messages.
- New `hud/WorkStatus.tsx` + `hud/work-status.css`; `hud/WorkCard.tsx` renders the rows in place of its old status and perks lines.
- Tests: new `hud/WorkStatus.test.tsx` (10 tests). Sim 323, app 490, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living goods glyphs under Market stall cards (bakeoff/gemini-market-living)

- **Living goods glyphs:** Added subtle living commodity heraldry under the Market stall cards (`OfferCard.tsx`), featuring a corner-confined ambient watermark underlay (`MarketLivingUnderlay`) and a left-aligned animated goods emblem strip (`MarketLivingGlyph`) directly beneath the Give / Get / Stock rows.
- **Commodity heraldry (`getOfferGoodsKind`):**
  - *Food (`goods-food`)*: Tied harvest wheat sheaf, arched grain ears, merchant ribbon band, and golden harvest glint (*"Grain lot"*).
  - *Wood (`goods-wood`)*: Stacked seasoned timber billets, heartwood end-grain rings, and emerald oak glint (*"Timber lot"*).
  - *Stone (`goods-stone`)*: Faceted isometric quarry ashlar block, chisel bevels, and mason spark (*"Ashlar lot"*).
  - *Gold (`goods-gold`)*: Stacked mint coinage, milled crown ducat, and 4-point bullion star glint (*"Bullion lot"*).
- **Living motion & readability:**
  - *Glow, drift & pulse*: Open stalls gently drift and glow in their commodity hue (`sc-market-goods-drift` / `sc-market-underlay-drift`); stalls down to their final batch (`x1 in hand`) pulse warmly (`sc-market-goods-pulse`, *"Last lot"*); short stalls breathe softly (*"Stores short"*); shuttered stalls before a Market stands stay calm and static (*"Stall shuttered"*).
  - *Zero text overlap*: `.sc-market-living-underlay` (`34px × 34px`) is confined to the empty bottom-right corner pocket (`right: -2px; bottom: -2px`) opposite the left-aligned `Trade` button with a radial vignette fade mask and dedicated low-opacity keyframes (`<= 0.55` inside `<= 0.30` wrapper), so card figures stay 100% crisp.
- **Invariants:** App-only (`packages/app`). Zero changes to `packages/sim`, `server/`, `theme.css`, or `offer-card.css`. Strict `pointer-events: none !important;` on all decorative layers, phrasing-only `<span>` + `<svg>` markup, `aria-hidden="true"`, and `@media (prefers-reduced-motion: reduce)` support.
- **Tests:** Added `packages/app/src/hud/MarketLivingGlyph.test.tsx` (10 tests). Sim 323, app 480, render 661, server 158 pass. `npm run build -w @second-crown/app` succeeds.


## 2026-11-07 — Living status rows on Market stall cards (wave/market-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Trade rates and rules unchanged.
- Every stall card in the Kingdom tab Market now stacks three rows: **Give** (offer cost with resource pips, your current stores, and a bar showing how much of the cost you hold), **Get** (what the stall pays, plus your current stores of it), **Stock** (how many times your stores cover this trade right now, or Short of stores / Build a Market).
- Stock pip breathes while a trade can run and pulses faster when short; reduced-motion turns that off. Rows fog when no Market stands.
- Trade buttons unchanged: same `canTrade` / `tryTrade` calls, same disabled state.
- New `hud/StallStatus.tsx` + `hud/stall-status.css`; `hud/OfferCard.tsx` renders the rows in place of its old two-line Give/Get layout.
- Tests: new `hud/StallStatus.test.tsx` (11 tests). Sim 323, app 470, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Softened Army unit glyph contrast & corner confinement (bakeoff/gemini-army-glyph-contrast)

- **Contrast & corner confinement:** Softened the living unit glyphs on Army unit cards (`UnitLivingGlyph.tsx`, `unit-living.css`) so they never obscure card text, power figures, costs, or readiness notes.
- **Root-cause fix & layout refinement:**
  - *Dedicated low-opacity underlay keyframes*: Separated `.sc-unit-living-underlay svg` onto dedicated `sc-unit-underlay-breath` (`opacity: 0.35 -> 0.52`) and `sc-unit-underlay-pulse` (`opacity: 0.40 -> 0.58`) keyframes inside a capped wrapper (`opacity: 0.14..0.32`), fixing the shared keyframe bug that previously raised the background watermark to `0.85..1.0` opacity behind right-aligned card values.
  - *Non-overlapping bottom-right corner pocket*: Confined `.sc-unit-living-underlay` to a compact `34px × 34px` bottom-right corner (`right: -2px; bottom: -2px`) with a soft radial fade mask, while left-aligning `.sc-unit-status-glyph` (`14px` icon + `36px` right-side clearance) so the watermark sits in an empty corner pocket away from card text.
  - *Softened footer badge*: Reduced footer emblem contrast (`opacity: 0.58 -> 0.76` idle, `0.66 -> 0.86` drilling) and caption weight (`opacity: 0.56`).
- **Invariants:** Purely visual presentation; zero changes to `packages/sim`, `server`, or `theme.css`. Preserves `pointer-events: none !important;`, phrasing-only markup inside `<button>`, and `prefers-reduced-motion: reduce`.
- **Tests:** Expanded `packages/app/src/hud/UnitLivingGlyph.test.tsx` (10 tests) with explicit corner-confinement and opacity-ceiling regression guards.

## 2026-11-07 — Living unit glyphs under Army unit cards (bakeoff/gemini-army-living)

- **Living unit glyphs:** Added subtle living unit heraldry under the Army unit cards (`UnitCard.tsx`), featuring an ambient background watermark underlay (`UnitLivingUnderlay`) and an animated status emblem strip (`UnitLivingGlyph`) directly under the status rows.
- **Role & family heraldry:**
  - *Infantry* (`militia`, `spearman`, `warden`): Crossed spears, steel tips, and center shield boss with steady guard posture.
  - *Ranged* (`archer`, `ranger`, `skirmisher`): Recurve composite bow, notched arrow, and sighting reticle with wind motes.
  - *Cavalry* (`scout`, `outrider`, `knight`, `lancer`): Warhorse horseshoe contour, courier stars, and charging cavalry breath.
  - *Command* (`banner`, `champion`): Billowing swallowtail standard with solar crown insignia and rallying aura.
- **Living animation & state awareness:**
  - *Idle breath*: Gentle breathing scale/filter on ready and waiting units.
  - *Drilling pulse & sparkle*: Energetic cadence and training sparks while active jobs drill in the barracks.
  - *Locked state*: Muted slate silhouette with quiet locked crest and zero distracting motion.
- **Invariants & Button Semantics:** Phrasing content only (`<span>` and `<svg>`, strictly no block elements inside `<button>`). Purely visual; zero changes to `packages/sim` or `server`. Isolated styling in `unit-living.css` (`theme.css` untouched). All decorative layers strictly `pointer-events: none !important;` with `aria-hidden="true"`, ensuring card clicks (train) remain instant and card data 100% readable. Full `prefers-reduced-motion` compliance.
- **Tests:** Added `packages/app/src/hud/UnitLivingGlyph.test.tsx` (8 tests). All 323 sim, 457 app, and 158 server tests pass. Build succeeds cleanly in 514ms.

## 2026-11-07 — Living status rows on Army unit cards (wave/army-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- Every unit card on the Army tab now stacks three rows: **Power** (with home/away counts from `listTroopPosts`), **Cost** (per-unit cost before discounts, batch size and drill time from `trainDurationTicks`), **Ready** (Locked / Drilling N / Queue full / Short of stores / Ready to drill).
- Power bars compare each unit to the strongest unit type. Drilling units get a shimmering progress bar from the queued job's stored ticks. Ready pips breathe; reduced-motion turns that off.
- Train buttons, batch buttons, Cancel and quick levies are unchanged.
- New `hud/UnitStatus.tsx` + `hud/unit-status.css`; `UnitCard` takes an optional `status` prop.
- Tests: new `hud/UnitStatus.test.tsx` (10 tests). Sim 323, app 449, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-07 — Living war glyphs under War Room status cards (bakeoff/gemini-war-living)

- **Living war glyphs:** Added subtle animated living war heraldry under the War Room status cards (`ForceCard.tsx`), featuring an ambient background watermark underlay (`WarLivingUnderlay`) and an animated status emblem strip (`WarLivingGlyph`) directly under the status rows.
- **Tone-tailored heraldry & animation:**
  - *Hostile*: Crossed broadswords with ruby pommels, battle clash spark, and martial ember pulse (faster cadence when at danger risk).
  - *Scout*: Outrider horizon compass rose with central observation aperture, sweeping beacon rays, and swift movement drift.
  - *Gather*: Golden harvest sheaf with supply cart wheel, shimmering grain dust, and load-state awareness (laden harvest vs empty haul).
  - *Garrison*: Fortified bulwark shield with stone battlement merlons, inner sentinel ward, and breach alert detection.
- **Invariants:** Purely visual/heraldic presentation; zero changes to `packages/sim` or `server`. Isolated styling in `war-living.css` (`theme.css` untouched). All decorative layers strictly `pointer-events: none !important;` with `aria-hidden="true"`, ensuring buttons (Recall, Sally) remain completely unobstructed and card data 100% readable. Full `prefers-reduced-motion` compliance.
- **Tests:** Added `packages/app/src/hud/WarLivingGlyph.test.tsx` (11 tests). All 323 sim, 439 app, and 158 server tests pass. Build succeeds cleanly.

## 2026-11-07 — Living status rows on War Room force cards (wave/war-living)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- Every force card in the War Room (Scouts, Gathers, Garrisons, Incoming) now has three stacked rows: **Power**, **ETA**, **Risk**. Values come from existing sim reads (`forcePower`, `garrisonPower`, `realmPower`, march/gather ticks, `watchtowerWarning`).
- Power bars compare each card against the biggest force on screen. Gathers get a trip progress bar from their stored `travelTicks`. Risk pips breathe (faster on danger); reduced-motion turns that off.
- Existing buttons (Recall, Sally) and actions are unchanged.
- New `hud/ForceStatus.tsx` + `hud/force-status.css`; `ForceCard` takes an optional `status` prop.
- Tests: new `hud/ForceStatus.test.tsx` (9 tests). Sim 323, app 428, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-06 — Living board animations under the status overlay (bakeoff/gemini-board-living)

- **Living board animations:** Added atmospheric living SVG animation layer (`BoardLiving.tsx`) mounted directly over the board canvas and under the status overlay chips.
- **Atmospheric layers:**
  - *Terrain pulse*: Selected province terrain pulse diamond with biome-tailored illumination, breathing aura, and expanding resonance ripples.
  - *Keep glow*: Volumetric warm hearth glow and beacon flare on player and seen rival holds.
  - *Soft fog drift*: Translucent mist clouds gently drifting across unseen regions of the isometric board.
  - *Status tether*: Soft atmospheric connection underlay tethering the selected tile to the status overlay stack.
- **Invariants:** Purely visual; zero changes to `packages/sim` or `server`. Styles isolated in `board-living.css` (`theme.css` untouched). Strict `pointer-events: none` on all decorative layers and full `prefers-reduced-motion` compliance.

## 2026-11-06 — Status chips for the selected province on the board (wave/board-status)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `BoardStatus` overlay on the map canvas, shown on the Board camera band when a province is selected: Owner, Stock (gather tiles), Garrison, Next event (soonest inbound column). Stacked at the canvas edge nearest the tile, never over the middle of the board, and click-through.
- Styles in new `board-status.css` (breathing tone pip per chip, reduced-motion guard).
- Tests: new `BoardStatus.test.tsx` (9 tests). Sim 323, app 406, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-06 — Living research pace glyph next to research pace line (bakeoff/gemini-research-pace)

- **Living research pace glyph:** Added inline SVG living celestial scholar armillary & astrolabe glyph to the research pace line on the Kingdom tab.
- **Cadence & states:** Visual transitions across *Academy Pace* (radiant cyan knowledge ring, golden rim, speed ticks, breathing gold-cyan aura), *Base Pace* (pewter rim, brass meridian, coordinate pips), *Active Study* (illuminated central study beacon star with accelerated twinkle cadence), and *All Units Unlocked* (triumphant laurel wreath with 8-point stellar compass).
- **Invariants:** Purely cosmetic; no modifications to `packages/sim` or `server`. Styles isolated to `research-pace.css` (zero changes to `theme.css`). Full reduced-motion accessibility and non-interactive overlay protection (`pointer-events: none`).

## 2026-11-06 — Living market pace glyph next to market pace line (bakeoff/gemini-market-pace)

- **Living market pace glyph:** Added inline SVG living market canopy and scale glyph to the market pace line on the Kingdom tab.
- **States:** Visual transitions across *Rising* (gold/amber canopy awning, trade spark/expansion scale, floating apex diamond star, and breathing amber aura), *Steady* (calm brass and slate balance scale), and *Closed* (shuttered stall with padlock).
- **Invariants:** Purely cosmetic; no modifications to `packages/sim` or `server`. Styles isolated to `market-pace.css` (zero changes to `theme.css`). Full reduced-motion accessibility and non-interactive overlay protection (`pointer-events: none`).

## 2026-11-06 — Market pace on the Kingdom tab (wave/market-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `MarketPace` line on Kingdom, under the next-trade hint: trades open now (sim `canTrade` over `MARKET_OFFERS`, or "market closed") and the next queued market change (earliest player Market under construction).
- Styles in new `market-pace.css`.
- Tests: new `MarketPace.test.tsx` (5 tests). Sim 323, app 391, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-06 — Living wall pace glyph next to the wall pace line (bakeoff/gemini-wall-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `WallPace.tsx` & `wall-pace.css`:
  - Added `WallPaceGlyphPip`: a 16px living stone rampart fortification glyph rendered inline before the wall pace line text on the Kingdom tab.
  - State-aware wall and defensive architecture illumination:
    - `rising` (Next change queued, wall HP rising soon): fortified golden masonry rampart, source charge (curtain wall merlons and arrow slit vs arched portcullis gatehouse with twin towers), radiant apex fortification diamond star (`.sc-wall-pace-star`), and breathing amber aura (`.sc-wall-pace-aura`).
    - `steady` (No change queued, wall strength constant): quiet slate stone curtain wall with calm merlons, mortar joints, and center anchor pip.
  - Subtle living animations: gentle vertical float (`sc-wall-pace-float`), breathing luminous aura (`sc-wall-pace-breathe`), and twinkling fortification star (`sc-wall-pace-twinkle`).
  - Strict style isolation & click safety: `.sc-wall-pace-glyph-wrap, .sc-wall-pace-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `WallPace.test.tsx` (9 tests) verifying glyph states (steady, rising, source charges for walls and gate), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 74 app suites (386 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-06 — Wall pace on the Kingdom tab (wave/wall-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `WallPace` line on Kingdom, under the vision pace line: current wall HP (sim `wallHp`) and the next queued wall change (earliest player wall section or gate under construction).
- Styles in new `wall-pace.css`.
- Tests: new `WallPace.test.tsx` (4 tests). Sim 323, app 381, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-06 — Living vision pace glyph next to the vision pace line (bakeoff/gemini-vision-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `VisionPace.tsx` & `vision-pace.css`:
  - Added `VisionPaceGlyphPip`: a 16px living horizon aperture and scout beacon glyph rendered inline before the vision pace line text on the Kingdom tab.
  - State-aware scout and reconnaissance illumination:
    - `rising` (Next change queued, vision expanding soon): radiant horizon aperture with glowing pupil iris, source charge (watchtower battlements, surveying compass meridian, or keep coronet), radiant apex beacon diamond star (`.sc-vision-pace-star`), and breathing cyan aura (`.sc-vision-pace-aura`).
    - `steady` (No change queued, vision range constant): quiet slate horizon eye with steady iris, lateral reference line, and quiet alignment pips.
  - Subtle living animations: gentle vertical float (`sc-vision-pace-float`), breathing luminous aura (`sc-vision-pace-breathe`), and twinkling beacon star (`sc-vision-pace-twinkle`).
  - Strict style isolation & click safety: `.sc-vision-pace-glyph-wrap, .sc-vision-pace-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `VisionPace.test.tsx` (10 tests) verifying glyph states (steady, rising, source charges for watchtower, surveying, keep), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 73 app suites (377 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-06 — Vision pace on the Kingdom tab (wave/vision-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `VisionPace` line on Kingdom, under the academy pace line: current vision range (sim `visionRange`) and the next queued vision change (earliest player watchtower under construction, the Surveying study, or a first keep when the culture grants keep vision).
- Styles in new `vision-pace.css`.
- Tests: new `VisionPace.test.tsx` (5 tests). Sim 323, app 372, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-05 — Living upkeep pace glyph next to the upkeep pace line (bakeoff/gemini-upkeep-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `UpkeepPace.tsx` & `upkeep-pace.css`:
  - Added `UpkeepPaceGlyphPip`: a 16px living sustenance grain sheaf glyph rendered inline before the upkeep pace line text on the Army tab.
  - State-aware sustenance and supply heraldry:
    - `rising` (Next change queued, mouths incoming): golden sustenance harvest sheaf with gilded grain heads, tied ribbon (tinted soft emerald for infirmary healing, martial amber for barracks training), radiant apex harvest diamond star (`.sc-upkeep-pace-star`), lateral grain ears, and breathing amber-gold aura (`.sc-upkeep-pace-aura`).
    - `steady` (No change queued, army mouths constant): quiet slate granary sickle and steady grain ear with cool bronze handle and granary pivot boss.
  - Subtle living animations: gentle vertical float (`sc-upkeep-pace-float`), breathing luminous aura (`sc-upkeep-pace-breathe`), and twinkling harvest star (`sc-upkeep-pace-twinkle`).
  - Strict style isolation & click safety: `.sc-upkeep-pace-glyph-wrap, .sc-upkeep-pace-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `UpkeepPace.test.tsx` (10 tests) verifying glyph states (steady, rising, source differentiation), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 72 app suites (367 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-05 — Upkeep pace on the Army tab (wave/upkeep-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `UpkeepPace` line on Army, under the training pace line: current food upkeep (sim `upkeepPerTick`, `armyMouths`) and the next queued change (earliest player training job or healed wounded, from `listTraining` / `listHealing`).
- Styles in new `upkeep-pace.css`.
- Tests: new `UpkeepPace.test.tsx` (5 tests). Sim 323, app 362, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-05 — Living training pace glyph next to the training pace line (bakeoff/gemini-training-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `TrainingPace.tsx` & `training-pace.css`:
  - Added `TrainingPaceGlyphPip`: a 16px living crossed training blades glyph rendered inline before the training pace line text on the Army tab.
  - State-aware martial drill presentation:
    - `fast` (Accelerated barracks drilling): crossed steel drill blades with gold pommels and crossguards, outer emerald drill ring, 4 cardinal speed drill ticks, radiant apex clash diamond star (`.sc-training-pace-star`), and breathing emerald-gold martial aura (`.sc-training-pace-aura`).
    - `base` (Standard militia drilling): quiet slate drill ring with crossed practice foils, bronze pommels, and center practice boss.
    - `allUnlocked` (All roster units unlocked): master martial laurel wreath with gilded victory blades and triumphant emerald star.
  - Subtle living animations: gentle vertical float (`sc-training-pace-float`), breathing luminous aura (`sc-training-pace-breathe`), and twinkling martial star (`sc-training-pace-twinkle`).
  - Strict style isolation & click safety: `.sc-training-pace-glyph-wrap, .sc-training-pace-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `TrainingPace.test.tsx` (10 tests) verifying glyph states (base, fast, all-unlocked), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 71 app suites (357 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-05 — Training pace on the Army tab (wave/training-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `TrainingPace` line on Army, above the unit cards: how long 10 militia take to drill now (sim `trainDurationTicks`) against the base time (unit `trainTicks`), and the next locked unit with the study that opens it.
- `lockNote` moved from `tabs/ArmyTab.tsx` into `TrainingPace.tsx` and imported back, so the unit cards and the line share one copy.
- Styles in new `training-pace.css`.
- Tests: new `TrainingPace.test.tsx` (5 tests). Sim 323, app 352, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living academy pace glyph next to the academy pace line (bakeoff/gemini-academy-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `AcademyPace.tsx` & `academy-pace.css`:
  - Added `AcademyPaceGlyphPip`: a 16px living academy colonnade and wisdom glyph rendered inline before the academy pace line text on the Kingdom tab.
  - State-aware pace and academy presentation:
    - `on` (Academy built and active): classical amethyst colonnade and pediment with illuminated sanctuary arch, wisdom spire, twinkling apex beacon star (`.sc-academy-pace-star`), speed pips, and breathing lavender-violet aura (`.sc-academy-pace-aura`).
    - `off` (No Academy built yet, base rate): quiet slate and pewter foundation with unbuilt architectural framework awaiting academy construction.
    - `allKnown` (All academy studies known): master academy laurel wreath with triumphant amethyst star.
  - Subtle living animations: gentle vertical float (`sc-academy-pace-float`), breathing luminous aura (`sc-academy-pace-breathe`), and twinkling wisdom star (`sc-academy-pace-twinkle`).
  - Strict style isolation & click safety: `.sc-academy-pace-glyph-wrap, .sc-academy-pace-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `AcademyPace.test.tsx` (10 tests) verifying glyph states (off/base, on/active, all-known), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 70 app suites (342 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Academy pace on the Kingdom tab (wave/academy-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `AcademyPace` line on Kingdom, under the research pace line: the Academy rate (on or base, from sim `researchDuration`, labelled with `LECTERN_STUDY_MULT`) and the next study an Academy can open, with its length at the current pace and its keep gate.
- Styles in new `academy-pace.css`.
- Tests: new `AcademyPace.test.tsx` (5 tests). Sim 323, app 342, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living research pace glyph next to the research pace line (bakeoff/gemini-research-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `ResearchPace.tsx` & `research-pace.css`:
  - Added `ResearchPaceGlyphPip`: a 16px living scholar astrolabe and armillary sphere rendered inline before the research pace line text on the Kingdom tab.
  - State-aware pace and study presentation:
    - `fast` (Academy pace active): brilliant golden armillary ring with inclined cyan knowledge orbit, 4 cardinal speed ticks reflecting accelerated (+25%) study pace, breathing golden-cyan ambient aura (`.sc-research-pace-aura`), and twinkling center scholar star (`.sc-research-pace-star`).
    - `base` (Standard study pace): calm brass and pewter astrolabe with slate meridian ring and steady scholar pivot dots.
    - `active` (lectern active): illuminated core beacon star at the center pivot when research is currently underway.
    - `allUnlocked` (all unit studies known): master astrolabe laurel wreath with triumphant 8-point stellar compass.
  - Subtle living animations: gentle vertical float (`sc-research-pace-float`), breathing luminous aura (`sc-research-pace-breathe`), and twinkling scholar star (`sc-research-pace-twinkle`).
  - Strict style isolation & click safety: `.sc-research-pace-glyph-wrap, .sc-research-pace-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `ResearchPace.test.tsx` (10 tests) verifying glyph states (base, fast/academy, active, all-unlocked), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 69 app suites (332 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Research pace on the Kingdom tab (wave/research-pace)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `ResearchPace` line on Kingdom, under the research hint: research pace (Academy or base, from sim `researchDuration`), the running study and seconds left, and the next unit unlock with its study length at the current pace.
- Styles in new `research-pace.css`.
- Tests: new `ResearchPace.test.tsx` (5 tests). Sim 323, app 332, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living market glyph on the market hint line (bakeoff/gemini-market-hint)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `MarketHint.tsx` & `market-hint.css`:
  - Added `MarketGlyphPip`: a 16px living merchant market glyph rendered inline before the market hint line text on the Kingdom tab.
  - Three state-aware market trade presentations:
    - `ready` (trade can be made now): merchant trade stall with red-and-gold striped canopy awning, swaying brass balance scales with trade commodity pans, breathing golden-sapphire aura (`.sc-market-glyph-aura`), and twinkling apex coin glint star (`.sc-market-glyph-star`).
    - `waiting` (`!ready && !isClosed`): calm terracotta market awning with steady balance beam and suspended trade pans, quietly awaiting exchange stores.
    - `isClosed` (no Market built yet): shuttered timber framework and locked padlock, signaling the need to construct a Market.
  - Subtle living animations: gentle vertical float (`sc-market-glyph-float`), breathing luminous aura (`sc-market-glyph-breathe`), swaying balance beam (`sc-market-glyph-balance`), and twinkling apex glint (`sc-market-glyph-twinkle`).
  - Strict style isolation & click safety: `.sc-market-glyph-wrap, .sc-market-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `MarketHint.test.tsx` (10 tests) verifying glyph states (ready, waiting, closed), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 68 app suites (327 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Market hint on the Kingdom tab (wave/market-hint)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `MarketHint` line on Kingdom, under the decree hint: next trade and its cost, read from the sim `MARKET_OFFERS` table. If stores cannot cover it, the line says so. With no Market built, it says to build one.
- Picks the first offer in table order that the sim `canTrade` allows now; otherwise the first offer, marked short.
- Styles in new `market-hint.css`.
- Tests: new `MarketHint.test.tsx` (6 tests). Sim 323, app 323, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living decree seal on the decree hint line (bakeoff/gemini-decree-hint)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `DecreeHint.tsx` & `decree-hint.css`:
  - Added `DecreeSealPip`: a 16px living royal wax seal rendered inline before the decree hint line text on the Kingdom tab.
  - State-aware heraldic wax seal presentations:
    - `ready` (stores can cover decree): molten golden-vermilion wax seal with breathing aura (`.sc-decree-seal-aura`), royal hanging ribbon tails, decree signet emblem (crossed blades for `muster`, wheat sheaf for `rite`, treaty scroll for `envoys`), and twinkling apex wax glint (`.sc-decree-seal-star`).
    - `locked` (`!ready`): deep carmine pressed wax seal with indented matrix, quiet ribbons, and muted signet charge, quietly awaiting treasury stores.
    - `isDone`: imperial triumph crown signet in warm gold with master ribbons and crown gem when all royal decrees have been sworn.
  - Subtle living animations: gentle vertical float (`sc-decree-seal-float`), breathing luminous aura (`sc-decree-seal-breathe`), and twinkling apex glint (`sc-decree-seal-twinkle`).
  - Strict style isolation & click safety: `.sc-decree-seal-wrap, .sc-decree-seal-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `DecreeHint.test.tsx` (10 tests) verifying glyph states (ready, locked, done), decree charges (`muster`, `rite`, `envoys`), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 67 app suites (317 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Decree hint on the Kingdom tab (wave/decree-hint)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `DecreeHint` line on Kingdom, under the age line: next decree name and cost, read from the sim `DECREES` table. If stores cannot cover it, the line says so.
- Picks the first decree in table order that is not active, preferring one the stores can pay for now. Says "every decree already sworn" when all are active.
- Styles in new `decree-hint.css`.
- Tests: new `DecreeHint.test.tsx` (5 tests). Sim 323, app 312, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living age glyph on the age line (bakeoff/gemini-age)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `AgeLine.tsx` & `age-line.css`:
  - Added `AgeGlyphPip`: a 16px living heraldic age glyph rendered inline before the age line text on the Kingdom tab.
  - Three state-aware epoch presentations:
    - `ready` (ascension threshold met): radiant golden ascending sunburst with breathing aura (`.sc-age-glyph-aura`), pulsing dynamic solar rays (`.sc-age-glyph-rays`), illuminated mountain horizon ridge, and twinkling 4-point apex dawn star (`.sc-age-glyph-star`).
    - `waiting` (`!ready && !shared`): serene morning dawn on the horizon with warm amber rising sun disc, calm morning rays, and golden morning core dot.
    - `shared`: enduring realm foundation base and carved stone monolith with celestial sapphire disc and silver epoch star pip.
  - Subtle living animations: gentle vertical float (`sc-age-glyph-float`), breathing luminous aura (`sc-age-glyph-breathe`), ray expansion pulse (`sc-age-glyph-rays`), and twinkling apex star (`sc-age-glyph-twinkle`).
  - Strict style isolation & click safety: `.sc-age-glyph-wrap, .sc-age-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `AgeLine.test.tsx` (8 tests) verifying glyph states (ready, waiting, shared), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 66 app suites (307 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Age line on the Kingdom tab (wave/age-line)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New read-only `AgeLine` on Kingdom, under the culture line: current age as "Dawn N" and the next-age requirement in total resources.
- Values come straight from the sim: `flags.prestige_level`, `ascendThreshold`, `canAscend`. Shared holds say they have no Second Dawn.
- Styles in new `age-line.css`.
- Tests: new `AgeLine.test.tsx` (3 tests). Sim 323, app 302, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Culture line on the Kingdom tab (wave/culture-picker)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `CultureLine` on Kingdom, under the research hint: current culture name and crest, plus a "Switch to <next>" button.
- Next culture is the next one in the sim `CULTURES` table, wrapping around. The button uses the existing `setPlayerCulture` action and remembers the pick on this browser, same as the Crown tab picker.
- Styles in new `culture-line.css`.
- Tests: new `CultureLine.test.tsx` (4 tests). Sim 323, app 299, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living research glyph on research hint line (bakeoff/gemini-research-hint)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `ResearchHint.tsx` & `research-hint.css`:
  - Added `ResearchGlyphPip`: a 16px living heraldic research codex glyph rendered inline before the research hint line text on the Kingdom tab.
  - Three state-aware heraldic presentations:
    - `ready`: illuminated open vellum codex on a carved lectern with royal bookmark ribbon, study text rubrications, radiant gold apex star (`.sc-research-glyph-star`), and golden breathing aura (`.sc-research-glyph-aura`).
    - `locked` (`!ready`): antique study tome awaiting required hall or Keep gate, rendered in muted slate and vellum with a calm guidance beacon.
    - `isDone`: master scholar triumph crest with golden laurel wreath arc, grand bound codex, and golden beacon star when all kingdom studies are completed.
  - Subtle living animations: gentle vertical float (`sc-research-glyph-float`), breathing luminous aura (`sc-research-glyph-breathe`), and twinkling apex star (`sc-research-glyph-twinkle`).
  - Strict style isolation & click safety: `.sc-research-glyph-wrap, .sc-research-glyph-wrap *` enforced `pointer-events: none !important;`. Motion guard via `@media (prefers-reduced-motion: reduce)` disables keyframes cleanly and sets steady opacity. Zero changes to `theme.css`.
- Tests: updated `ResearchHint.test.tsx` (9 tests) verifying glyph states (ready, locked, done), SVG structure, `aria-hidden` decorative presentation, `pointer-events: none` safety, isolated CSS keyframes, reduced-motion guard, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 64 app suites (295 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Research hint on the Kingdom tab (wave/research-hint)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `ResearchHint` line on Kingdom, under the Studies line: next study name and cost, read from the sim `RESEARCH` table. If its hall or Keep level is missing, the line says which.
- Picks the first unknown, not-underway study in table order, preferring one that can start now. Says "every study known" when none remain.
- Styles in new `research-hint.css`.
- Tests: new `ResearchHint.test.tsx` (5 tests). Sim 323, app 291, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living action sound glyph and acoustic pulse (bakeoff/gemini-sound)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `ActionFlash.tsx` & `action-flash.css`:
  - Added `ActionSoundPip`: a living acoustic sound glyph positioned next to the action confirmation text label, visually celebrating the audio stinger with radiating acoustic wave arcs:
    - `build`: resonant stone & forge chime emitter with radiating golden amber acoustic wave arcs (`#d97706`, `#fef08a`).
    - `train`: martial clarion war-horn with ruby/steel acoustic wavefront arcs (`#ef4444`, `#fca5a5`, `#fef08a`).
    - `trade`: coin bell chime emitter with sapphire & gold resonance wave arcs (`#2563eb`, `#93c5fd`, `#fef08a`).
  - Radiating acoustic pulse ring: `.sc-action-sound-pulse.is-${kind}` radiates outward in expanding rings from the sound glyph, timed with the Web Audio stinger's acoustic envelope.
  - Subtle acoustic recoil: `.sc-action-sound-pip` vibrates gently (`sc-action-sound-vibe`) upon emission, mimicking acoustic resonance.
  - Strict style isolation & click safety: `pointer-events: none !important;` enforced on `.sc-action-sound-wrap`, `.sc-action-sound-pulse`, SVG paths, and all nested elements. `@media (prefers-reduced-motion: reduce)` motion guard disables animations cleanly. Zero changes to `theme.css`.
- Tests: updated `ActionFlash.test.tsx` (17 tests) verifying distinct sound heraldry per kind, inner/outer acoustic wave arcs, sound wrap and pulse DOM integration, isolated CSS keyframes, pointer-events safety, and absence of `theme.css` leakage. All 82 sim suites (323 tests), 63 app suites (286 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Action confirmation sound (wave/action-sound)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. No new CSS. Game rules unchanged.
- `flashAction(kind)` now also calls `playActionSound(kind)` (new in `sfx.ts`), so every successful build, train, or trade plays one short Web Audio tone. No audio files.
- New `sfx.trade` (two quick coin pings). Build reuses `sfx.build`, train reuses `sfx.train`.
- Removed the old direct `sfx.train()` calls in `ArmyTab`, `KeepHall`, `WarRoom` so train does not play twice. Build (main hold and shared hold) and trade were silent before; they now sound.
- Tests: new `actionSound.test.ts` (5 tests). Sim 323, app 282, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living action confirmation flash and spark treatment (bakeoff/gemini-flash)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `ActionFlash.tsx` & `action-flash.css`:
  - Living spark & starburst treatment: added `ActionSparkPip` providing distinct vector glints for each action confirmation:
    - `build`: warm golden forge craftsmanship spark with cardinal diamond rays, white-hot core, and forge micro-sparks (`#d97706`, `#fef08a`).
    - `train`: sharp silver-steel martial clash star with ruby-crimson edge and crossed diagonal clash glints (`#ef4444`, `#fca5a5`, `#ffffff`).
    - `trade`: faceted 8-point gold coin spark with sapphire prosperity aura and specular glint (`#2563eb`, `#fef08a`, `#ffffff`).
  - Atmospheric radial halo: `.sc-action-flash-halo.is-${kind}` blooms softly outward behind the chip upon confirmation, diffusing into the background.
  - Specular light sweep: `.sc-action-flash-shimmer` sweeps diagonally across the confirmation pill at the peak of the animation.
  - Orbiting micro-sparks: `.sc-action-flash-sparks` emits three delicate spark motes (`is-top`, `is-bottom`, `is-trail`) that drift and fade smoothly.
  - Strict style isolation & click safety: `pointer-events: none !important;` enforced on `.sc-action-flash` and all children. `@media (prefers-reduced-motion: reduce)` motion guard stops animations cleanly. Zero changes to `theme.css`.
- Tests: updated `ActionFlash.test.tsx` (13 tests) verifying distinct SVG charges, halo, shimmer, spark motes, isolated CSS keyframes, pointer-events, and reduced motion safety. All 82 sim suites (323 tests), 62 app suites (277 tests), and 22 server suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Action confirmation flash (wave/action-flash)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `hud/ActionFlash.tsx` + `hud/action-flash.css`: a brief (900 ms) fixed chip — "Built", "Trained", "Traded" — shown after a successful build, train, or trade. `pointer-events: none`, `aria-hidden` (the status line still carries the text), reduced-motion guard.
- `flashAction(kind)` is called only in success branches: `useGameEngine.tapHoldTile` (`tryBuild`), `ArmyTab` / `KeepHall` / `WarRoom` (`tryTrain`), `OfferCard` (`tryTrade`), `WorldTab` (`tryKingdomTrade`), `JoinHoldCard` (shared-hold Train / Build after the server accepts). Upgrades, cancels and refusals do not flash.
- `AppShell.tsx` mounts `<ActionFlash />` once.
- Tests: new `hud/ActionFlash.test.tsx` (5 tests). Sim 323, app 269, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-04 — Living culture emblem on balance notes (bakeoff/gemini-balance)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `BalanceNotes.tsx` & `BalanceNotes.test.tsx`:
  - Each culture row in the Kingdom tab **Balance notes** panel now displays a miniature 15px living heraldic crest (`CultureCrestPip`) immediately preceding the culture name.
  - Active culture emphasis: accepts optional `state?: GameState` and `playerCulture?: string`. When the player's active culture is matched, the emblem renders in its selected state (`isSelected={true}`) with a breathing golden aura and apex sparkle, while the row gains `.is-active-culture` with subtle accent highlighting.
- Isolated styling in `packages/app/src/hud/balance-notes.css`:
  - Zero modifications to `theme.css`.
  - Strict `pointer-events: none !important;` on all miniature emblem SVGs, paths, auras, and glints.
  - Smooth keyframed animations (`sc-balance-crest-idle`, `sc-balance-crest-float`, `sc-balance-crest-pulse`, `sc-balance-crest-sparkle`) with `@media (prefers-reduced-motion: reduce)` motion guard.
- `KingdomTab.tsx`: passed `state={state}` to `<BalanceNotes state={state} />`.
- Tests: updated `BalanceNotes.test.tsx` (5 tests) verifying all 10 culture crests rendered, active culture row detection and selected crest styling, pointer-events: none, keyframes, and motion guard. Full `npm test` (sim 323, app 264, server 158) and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-04 — Balance notes panel on the Kingdom tab (wave/balance-notes)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `BalanceNotes.tsx`: collapsible read-only card in `tabs/KingdomTab.tsx` (after `PeoplePanel`). Table of every culture: name, edge (`cultureLine().difference`), unit (`cultureLine().unit`), base cost (`unitCostText`, from `getUnitType().cost`). Base cultures show "looks only" / "base roster" / "—".
- `cultureLines.ts`: new `cultureUnitId(id)` export (the existing `UNIT_OF` map).
- New `hud/balance-notes.css` (layout only).
- Tests: new `BalanceNotes.test.tsx` (2 tests). Sim 323, app 263, server 158 pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-03 — Living hover treatment on diamond board (bakeoff/gemini-hover)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts` & `packages/render/src/index.ts`:
  - New `paintBoardLivingHoverRim` and `BOARD_HOVER_RIM_*` constants (`BOARD_HOVER_RIM_INK = 0x0b0f17`, `BOARD_HOVER_RIM_PALE = 0xf8fafc`, `BOARD_HOVER_RIM_HALO = 0xfff7d6`, `BOARD_HOVER_RIM_GOLD = 0xfef08a`, `BOARD_HOVER_RIM_FOG = 0x94a3b8`).
  - Subtle living hover treatment: soft translucent ground wash (`0xffffff` at living breathing alpha) giving tactile cursor feedback without hiding underlying terrain features, steady dark ink backing (`BOARD_HOVER_RIM_INK`), and living silver-pearl breathing perimeter line (`BOARD_HOVER_RIM_PALE`).
  - Does not fight selected province rim: when hovering an unselected province, renders the cool silver-pearl living breath instead of duplicating the gold selection rim. When hovering the currently selected province, harmonizes with a delicate living gold halo boost and corner sparkle that elevates selection without clashing.
  - Fog tiles: unscouted tiles render an ethereal mist perimeter (`BOARD_HOVER_RIM_FOG`) maintaining mystery.
  - Corner focus ticks: 8 delicate corner focus ticks (plateau + base) provide tactile aim without competing with cardinal target pips.
  - Layer stack: sits on `boardHighlightLayer` beneath status marks, almanac, unit labels, and hover tooltip card.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-hover.css`:
  - SVG Kingdom Atlas interactive hover: translucent living hover wash (`.sc-atlas-hover-wash`), steady dark ink underlay (`.sc-atlas-hover-ink`), living silver-pearl perimeter halo (`.sc-atlas-hover-halo`), and corner ticks (`.sc-atlas-hover-tick`).
  - Selected tile hover glint (`.sc-atlas-hover-glint`) for harmonious response.
  - Isolated stylesheet with strict `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` motion guard.
- Tests: added tests for `paintBoardLivingHoverRim` in `packages/render/src/index.test.ts` (671 render tests pass) and new `packages/app/src/hud/atlasHover.test.tsx` (60 app test files, 261 tests pass). Full `npm test`, render suite, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-03 — Clearer province hover tooltip on diamond board (wave/board-hover)

- Render only (`packages/render`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- New `packages/render/src/hover.ts`: `resolveBoardHoverTooltip`, `resolveBoardHoverStatus`, `drawBoardHoverTooltip`, `paintBoardHoverTooltip`, `toHoverText`, `hoverTextWidth`, the `BOARD_HOVER_GLYPHS_3X5` font, and `BOARD_HOVER_*` constants.
  - Card rows: STOCK (ratio + node word), OWNER (YOU / NONE / realm name), STATUS (clash > incoming > marching > home > garrison > gathering > ruins > rival held > dry > open). Unseen tiles: `?`, `?`, UNSCOUTED.
  - Steady ink plate (0x0b0f17 @ 0.95), pale halo, status-coloured rim, pointer to the tile. Flips under top-row tiles; clamped to the board width.
- `packages/render/src/index.ts`: new `boardHoverTipLayer`, added last to `boardContainer` (above the unit labels and almanac). Painted on pointer move, on `sync`, and every board frame; cleared on pointer leave, off-tile, and in the hold band. `hover.ts` is re-exported.
- Tests: new `packages/render/src/hover.test.ts` (10 tests). Render 666 tests, sim 323, app 258, server pass. `npm run build -w @second-crown/app` succeeds.

## 2026-11-03 — Living culture crest on the culture picker (bakeoff/gemini-culture)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `CulturePicker.tsx` & `CultureCrestPip.tsx`: each culture card in the Crown tab culture picker now features an authentic 26x26px living heraldic crest:
  - Unique vector charges tailored for all 10 cultures: Crown Marches (heater shield, royal coronet, cruciform steel sword), Cedar Kin (sacred cedar pine, lobed leaf, antler glint), Sand Banner (radiant sunburst, desert crescent), Wind Host (composite recurve bow, crimson horsehair plume), Tide Clans (curled breaker wave, triton fork, sea pearl), Mist Reach (swirling mist shroud, ranger arrow, brooch), Glen Holds (stone crag hold, chivalric triangular standard), Salt Reaches (faceted salt diamond, outrider couched lance), Fen Steads (marsh sheaf, warden spearhead, lily bloom), and Peak Holds (snow pinnacle, watchtower beacon fire).
  - Living breathing aura: When a culture is selected/active (`isSelected={true}`), a radiant breathing aura (`.sc-culture-crest-aura`) pulses with the culture's tabard gradient beneath the shield, accompanied by a glittering golden apex star (`.sc-culture-crest-glint`).
  - Idle living float: Unselected culture crests carry a very subtle, gentle ambient hover float.
- Isolated styling in `packages/app/src/hud/culture-picker.css`:
  - Zero modifications to `theme.css`.
  - Strict `pointer-events: none !important;` on all decorative shield paths, glints, and aura halos.
  - `@media (prefers-reduced-motion: reduce)` disables animations cleanly.
- Tests: added `packages/app/src/hud/CultureCrestPip.test.tsx` (all 10 distinct charges, selection aura and crown sparkle, pointer-events: none, reduced motion guard, and no `theme.css` changes). All 59 app test suites (258 tests), all 82 sim test suites (323 tests), and all 22 server test suites (158 tests) pass. `npm run build -w @second-crown/app` succeeds.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-03 — Clearer culture line in the culture picker (wave/culture-picker)

- App only (`packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `CulturePicker.tsx`: each crown style card now shows a **Unit:** line (Mist → Ranger, Glen → Banner, Salt → Outrider, Fen → Warden, Peak → Lancer; the five base cultures say "base roster") and an **Edge:** line (Farm +1 food, Quarry +1 stone, Lumber camp +1 wood, Cottage +1 citizen, Keep +1 vision; base cultures say "looks only"). Pick, "Your style" mark, and the remembered pick work as before.
- New `packages/app/src/cultureLines.ts` (copy only; numbers come from the sim's `*_BONUS` constants and unit names from `getUnitType`) and `packages/app/src/hud/culture-picker.css`.
- Tests: `packages/app/src/cultureLines.test.tsx`. `npm test` and `npm run build -w @second-crown/app` pass.

## 2026-11-03 — Living weather treatment on diamond board (bakeoff/gemini-weather)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/atmosphere.ts`:
  - Living rain motion: slanted raindrops with wind slant, dark ink underlay, and delicate tile landing splash ripples and mist spray motes.
  - Living storm motion: heavy angled torrents, impact splash rings, and localized lightning arc strikes with dynamic tile flash.
  - Living snow motion: soft crystalline flakes drifting down with sinusoidal flutter, glowing cores with pale blue halos, dark ink underlays, and settling snow flecks on isometric tiles.
  - Living leaf motion: fluttering autumn leaves in amber, russet, terracotta, and gold with dark ink outlines, tumbling rotation, wind-drift sway, and ground landing settlement.
  - `AtmosphereWeather` supports `"leaves"`, with shared weather emblem art in `drawBoardWeatherEmblem` and wind strength scaling in `resolveWindStrength`.
  - Layering: `boardWeatherGraphic` stays strictly beneath routes, keeps, pawns, node piles, camps, effects, almanac, unit labels, and the selected province rim, ensuring full readability.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-weather.css`:
  - SVG Kingdom Atlas animated weather treatments: falling rain streaks (`.sc-atlas-weather-drops`), drifting snowflakes (`.sc-atlas-weather-flakes`), and fluttering autumn leaves (`.sc-atlas-weather-leaves`).
  - Mini weather glyph animated bob and autumn leaves support (`.sc-atlas-glyph-leaves`).
  - Isolated stylesheet with strict `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` motion guard.
- Tests: added tests for living weather and leaf treatment in `packages/render/src/index.test.ts` (656 tests pass) and updated `packages/app/src/hud/atlasWeather.test.tsx`. `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-03 — Clearer weather and season markers on diamond board (wave/board-weather)

- Render only (`packages/render`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged (markers are drawn only).
- New `packages/render/src/almanac.ts`: `paintBoardAlmanac`, `resolveBoardAlmanac`, `drawBoardClearSkyEmblem`, and `BOARD_ALMANAC_*` constants (ink, box, season rims).
  - A small two-slot plaque in the top-left board corner, off the diamond: weather on top (sun by day / moon at night when clear), season pip below. Steady ink box with a season-coloured rim.
- `packages/render/src/atmosphere.ts`: new `drawBoardWeatherEmblem` (shared cloud / rain / storm / snow art). `paintBoardWeatherGlyph` uses it and looks the same. `drawBoardWeather` no longer paints the corner glyph.
- `packages/render/src/index.ts`: new `boardAlmanacLayer` above every other board layer except the unit labels. `updateBoardWeather` paints it; the band switch now calls `updateBoardWeather` too. `almanac.ts` is re-exported.
- Tests: six new tests in `packages/render/src/index.test.ts` (steady ink and season rim, sun / moon / cloud, determinism, off-diamond placement, glyph left the low layer, layer order). `npm test`, `npm run test -w @second-crown/render` (653 tests), and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-03 — Living effect and status treatment on diamond board (bakeoff/gemini-effects)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts`: new `drawBoardStatusLivingEffect`.
  - Sparks and pulses for status marks: martial combat sparks radiating outward for `clash`, pulsating warning beacon for `incoming`, golden waypoint pulse for `trail`, cyan recon pulse for `scout`, sentry ward pulse for `garrison`, and harvest sheen for `gather`.
  - Weather-tied motion: `fogEdge` features ice-crystal frost glints in snow, electric mist droplet shimmers in rain/storm, and soft veil pulses in clear air; `season` features seasonal vitality halos matching current realm season.
  - `paintBoardStatusMarks` invokes `drawBoardStatusLivingEffect` per mark deterministically with `phase` and atmospheric weather.
- `packages/render/src/index.ts`: re-exports `drawBoardStatusLivingEffect`.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-effects.css`: SVG Kingdom Atlas renders living martial clash sparks (`.sc-atlas-status-clash`), incoming threat beacon (`.sc-atlas-status-incoming`), and trail waypoint pulses (`.sc-atlas-status-trail`). Isolated stylesheet with strict `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` motion guard.
- Tests: added tests for `drawBoardStatusLivingEffect` in `packages/render/src/index.test.ts` and created `packages/app/src/hud/atlasEffects.test.tsx`. `npm test`, `npm run test -w @second-crown/render` (647 tests), and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-03 — Clearer effect and status markers on diamond board (wave/board-effects)

- Render only (`packages/render`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged (marks are drawn only).
- `packages/render/src/tokens.ts`: new `listBoardStatusMarks`, `drawBoardStatusPlinth`, `drawBoardStatusEmblem`, `paintBoardStatusMarks`, `boardStatusPlinthRadius`, and `BOARD_STATUS_*` constants (ink, rim colours per kind, plinth radii, offsets).
  - The twelve effect and status marks (clash, incoming, trail, season, garrison, scout, gather, owner, hold, building, staffed, fog edge) now draw on their own layer. Each sits on a steady dark ink plinth with a light kind-coloured rim. Per tile, all plinths go down before any emblem, so a plinth never covers a neighbouring mark.
  - `paintProvinceDynamicToken` takes a new `statusMarksOnOwnLayer` flag. `paintBoardDynamicTokens` (live board) sets it, so the marks are no longer drawn on the low token layer. `paintBoardProvinces` still draws them inline as before.
- `packages/render/src/index.ts`: new `boardStatusMarksLayer`, stacked above weather, fog edge, roads, marches, keeps, meeples, node piles, outpost and camp marks, the select rim and hover, and below the unit labels. It repaints in every place the outpost marks do. The new helpers and constants are re-exported.
- Tests: four new tests in `packages/render/src/index.test.ts` (mark list, plinth paint, layer split, layer order). The board-cache test now looks for the hold, building, staffed, fog-edge and owner marks on the status layer. `npm test`, `npm run test -w @second-crown/render` (646 tests), and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-03 — Living unit and march treatment on diamond board (bakeoff/gemini-units)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts`: new `drawMarchMeepleAura`, `drawMarchWakeTrail`, and `drawPostedGarrisonAura`.
  - `drawMarchMeepleAura` strokes a role-coloured breathing ground status aura (`BOARD_MARCH_ROLE_COLORS`) and fine grounding rim under each column meeple, pulsing smoothly with `phase`.
  - `drawMarchWakeTrail` draws a trailing wake of luminous motes and spark particles along the march route trailing behind the advancing column.
  - `drawPostedGarrisonAura` draws a rhythmic defensive sentry ward pulse under stationed garrison encampments on seen provinces.
  - `paintBoardMarches` and `paintBoardGathers` incorporate the living aura under meeples and trailing wake motes along the route line.
  - `drawGarrisonMeeple` integrates the living defensive sentry status aura under stationed camps.
- `packages/render/src/index.ts`: re-exports `drawMarchMeepleAura`, `drawMarchWakeTrail`, `drawPostedGarrisonAura`, and `getPostedGarrison`.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-units.css`: SVG Kingdom Atlas renders breathing status aura (`.sc-atlas-unit-pulse-glow`), trailing wake motes along the march vector (`.sc-atlas-march-wake`), and stationed sentry ward glow on posted outposts (`.sc-atlas-unit-sentry`). Isolated stylesheet with strict `pointer-events: none !important;` and `@media (prefers-reduced-motion: reduce)` motion guard.
- Tests: added tests for `drawMarchMeepleAura`, `drawMarchWakeTrail`, `drawPostedGarrisonAura` in `packages/render/src/index.test.ts` and created `packages/app/src/hud/atlasUnits.test.tsx`. `npm test`, `npm run test -w @second-crown/render` (642 tests), and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-03 — Clearer unit and march labels on diamond board (wave/board-units)

- Render only (`packages/render`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged (labels are drawn only).
- `packages/render/src/tokens.ts`: new `listBoardUnitLabels(state)` gives one label per unit the board draws: each march meeple (same list and position as `paintBoardMarches`, without the walk bob), each gather column `paintBoardGathers` draws, and each posted garrison on a seen, non-ruins tile. A label holds a role pip, the unit count (march force; hostile columns with no force use `levy`, like the red warband meeple) or garrison power, and the seconds to arrival. Labels sit `BOARD_UNIT_LABEL_LIFT` (`30`) above the unit's feet. One that would overlap an earlier label (back to front, then x, then id) is nudged straight up, at most 4 times.
- `drawBoardUnitLabel` draws a leader line (only when nudged), a pointer, a pale 1px halo (`BOARD_UNIT_LABEL_HALO` `0xfff7d6`, alpha `0.55`), a dark plate (`BOARD_UNIT_LABEL_INK` `0x0b0f1a`, alpha `0.94`) with a role-coloured border (`BOARD_MARCH_ROLE_COLORS`; posted garrison blue), then the role pip (hostile skull, garrison shield, otherwise a chip), the count in `BOARD_UNIT_LABEL_TEXT` `0xfaf3e0`, and a gold hourglass plus seconds. 3x5 glyphs, the same table as the old ETA pill. Steady: no bob, no pulse.
- `packages/render/src/index.ts`: new `boardUnitLabelsLayer`, the top board layer (above static tiles, roads, road traffic, marks, fog edge, weather, routes, keeps, meeples, piles, camps, select rim and hover). `paintBoardUnitLabels` runs next to every `paintBoardMarches` call.
- `paintBoardMarches` / `paintBoardGathers` take `{ etaBadges?: boolean }` (default `true`), and `drawRedWarbandMeeple` takes `etaBadge` (default `true`). The board passes `false`, so the meeples' old ETA pills are off there and nothing is drawn twice. Callers that pass nothing keep the old behaviour.
- Tests: fixed leftover merge-conflict markers in `packages/render/src/index.test.ts` from the living-roads merge (the render suite could not load on `main`). New `board unit and march labels (wave/board-units)` block (contents, fog, placement and nudging, draw order, determinism, ETA pills off, layer order). `npm test`, `npm run test -w @second-crown/render` (639), and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-03 — Living road treatment on diamond board (bakeoff/gemini-roads)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged (roads are drawn only; they do not change march speed or adjacency).
- `packages/render/src/tokens.ts`: `listBoardRoads(state)` lists neighbouring province pairs (`road`, `path`, into-fog trail). `drawBoardRoad` strokes ink underlay (`BOARD_ROAD_INK`), packed-earth bed (`BOARD_ROAD_BED`), and pale crown (`BOARD_ROAD_CROWN`). New `drawBoardRoadTraffic` and `paintBoardRoadTraffic` draw moving merchant carts (`BOARD_ROAD_TRAFFIC_CART`), wanderers on mountain paths (`BOARD_ROAD_TRAFFIC_WANDERER`), trailing dust wakes (`BOARD_ROAD_TRAFFIC_DUST`), and drifting edge dust puffs into fog, animated deterministically with `phase`.
- `packages/render/src/index.ts`: new `boardRoadsLayer` (steady bed) and `boardRoadsTrafficLayer` (living traffic & dust) sit above cached static tiles and below province marks, fog edge, weather, marches, keeps, meeples, piles, camps, select rim and hover. Traffic repaints every frame in the render loop.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-roads.css`: SVG Kingdom Atlas renders dark ink underlay, earth bed, pale crown, animated traveling traffic dots (`.sc-atlas-road-traffic`), trailing living dust puffs (`.sc-atlas-road-dust`), and dashed path shimmer (`.sc-atlas-path-dash`). Isolated stylesheet with strict `pointer-events: none !important;` and motion guard.
- Tests: `board roads` block in `packages/render/src/index.test.ts` (geometry, stroke order, traffic motion, layer order) and `packages/app/src/hud/atlasRoads.test.tsx`. `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-03 — Living selected province treatment on diamond board (bakeoff/gemini-select)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts`: `paintBoardSelectionRim` lays a pale halo (`SELECT_RIM_HALO` `0xe2e8f0`, alpha `0.55`, width `4.5`) under the ink underlay, draws the steady gold rim plateau and ground (`SELECT_RIM_GOLD` `0xfacc15`, alpha `1`), breathing amber glow (`0xd97706`), and finishes with four corner brackets (`drawBoardSelectionBrackets`, `SELECT_RIM_BRACKET_PAD` `6`, `SELECT_RIM_BRACKET_ARM` `0.3`) outside the diamond rim. Dropped duplicate rim in `paintBoardDynamicTokens` (`selectRimOnOwnLayer`).
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-select-rim.css`: SVG Kingdom Atlas features pale halo (`.sc-atlas-select-halo`), dark ink underlay, breathing amber glow (`.sc-atlas-select-glow`), gold rim, and living shimmering corner brackets (`.sc-atlas-select-brackets` with `sc-atlas-bracket-shimmer` keyframe animation). Isolated stylesheet with strict `pointer-events: none !important;` and motion guard.
- `packages/render/src/index.ts`: re-exports `drawBoardSelectionBrackets` and `SELECT_RIM_*` constants. Selection layer stays above fog, weather, routes, keeps, meeples, piles, and camps.
- Tests: `board select rim clarity (wave/board-select)` block in `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasSelectRim.test.tsx`. `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-02 — Living keep treatment on diamond board (bakeoff/gemini-keeps)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts`: new `paintBoardKeeps`, `drawBoardKeep`, `drawBoardKeepPlinth`, `boardKeepRimColor`, `isBoardKeepProvince`, and constants `BOARD_KEEP_INK` / `_INK_ALPHA`, `BOARD_KEEP_PLINTH_RX` / `_RY` / `_DY`, `BOARD_KEEP_RIM_WIDTH` / `_RIM_ALPHA`, `BOARD_KEEP_RIM_COLORS`. `paintBoardDynamicTokens` leaves keeps to the new layer.
- `packages/render/src/index.ts`: new `boardKeepsLayer` above the fog edge, weather and march routes, below march meeples, node piles, camps, select rim, and hover.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-keeps.css`: SVG Kingdom Atlas features dark ink keep plinth with owner-colored rim (`.sc-atlas-keep-plinth`), living warm hearth glow (`.sc-atlas-keep-light`), watchfire beacon pulse on home keep (`.sc-atlas-keep-beacon`), and fluttering heraldic banner standard (`.sc-atlas-keep-banner`). Isolated stylesheet with strict `pointer-events: none !important;` and motion guard.
- Tests: new `board keep clarity` block in `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasKeeps.test.tsx`. `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-02 — Living march treatment on diamond board (bakeoff/gemini-marches)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts`: new `boardMarchRole`, `listMarchChevrons`, `drawMarchPathLine`, `drawMarchMeepleRing`, type `BoardMarchRole`, and constants `BOARD_MARCH_ROLE_COLORS`, `BOARD_MARCH_INK` / `_INK_ALPHA` / `_INK_WIDTH`, `BOARD_MARCH_LINE_ALPHA` / `_LINE_WIDTH`, `BOARD_MARCH_CHEVRON_SPACING` / `_CHEVRON_SIZE`, `BOARD_MARCH_RING_RX` / `_RING_RY` / `_RING_FILL_ALPHA`. `paintBoardMarches` draws the steady path + chevrons under the existing dotted trail and a ring under each meeple.
- `packages/render/src/index.ts`: `boardRoutesLayer` and `boardPawnsLayer` move from below the fog edge to above `boardWeatherGraphic`, below node piles, camps, select rim, and hover.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-marches.css`: SVG Kingdom Atlas features dark ink route underlay, animated dashed march trail (`.sc-atlas-march-trail`), trailing living dust puffs (`.sc-atlas-march-dust`), meeple ink ring, step motion (`.sc-atlas-march-meeple`), and fluttering standard-bearer banner (`.sc-atlas-march-banner`). Isolated stylesheet with strict `pointer-events: none !important;` and motion guard.
- Tests: new `board march clarity` block in `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasMarches.test.tsx`. `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-02 — Living fog treatment on diamond board (bakeoff/gemini-fog)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/tokens.ts`: new `listBoardFogEdges`, `drawBoardFogEdge`, `paintBoardFogEdge`, type `BoardFogEdge` / `BoardFogEdgeSide`, and constants `BOARD_FOG_EDGE_INK` / `_INK_ALPHA` / `_INK_WIDTH`, `BOARD_FOG_EDGE_LINE` / `_LINE_ALPHA` / `_LINE_WIDTH`, `BOARD_FOG_EDGE_BAND` / `_BAND_ALPHA` / `_BAND_INSET`.
- `packages/render/src/index.ts`: new `boardFogEdgeLayer` between pawns and weather. New internal `updateBoardStatic(state)` repaints the fog edge only when the static cache key changes.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-fog.css`: living cloud drift, pulse, and vapor tendril animations for `MiniCloudVeil` with slate boundary underlay and pale mist contour on unseen tiles. Strict `pointer-events: none !important;` and motion guard.
- Tests: new `board fog edge` block in `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasFog.test.tsx`. `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass.
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is empty.

## 2026-11-02 — Living weather treatment on diamond board (bakeoff/gemini-weather)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/atmosphere.ts`: `drawBoardWeather`, `paintBoardWeatherGlyph`, `BOARD_WEATHER_INK` (`0x0f172a`), `BOARD_WEATHER_INK_ALPHA` (`0.34`), `BOARD_WEATHER_GLYPH_*`. Rain streaks, storm rain, snow flecks, and lightning arcs carry a thin steady dark ink underlay so they read crisp against pale snow/fog as well as dark tiles. A small bronze-rimmed plaque in the empty top-left canvas corner displays the current weather glyph (off the diamond, never covers tiles). `drawAtmosphere` takes `{ ink?: boolean }` so hold scene atmosphere stays un-inked.
- `packages/render/src/index.ts`: diamond board updates call `drawBoardWeather` into `boardWeatherGraphic` (stacked below node piles, outpost/camp marks, select rim, and hover highlight).
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-weather.css` (new): SVG Kingdom Atlas renders corner weather glyph plaque (`MiniWeatherGlyph`) with animated rain/snow/lightning, plus seen tiles carry ink-backed rain streaks (`sc-atlas-weather-drops`) and drifting snowflakes (`sc-atlas-weather-flakes`) sitting underneath tokens and selection rims. Strict `pointer-events: none` on all decorative overlays with reduced-motion guard and zero changes to `theme.css`.
- Tests: `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasWeather.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living outpost and camp treatment on diamond board (bakeoff/gemini-camps)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/index.ts`: new `boardOutpostMarksLayer`, stacked above `boardWeatherGraphic`, the static fog veil, and `boardNodePilesLayer`, below `boardSelectionLayer` and hover. Painted by `paintBoardOutpostMarks` everywhere `paintBoardDynamicTokens` runs.
- `packages/render/src/tokens.ts`: new `paintBoardOutpostMarks`, `drawBoardOutpostMark`, `drawOutpostMarkPlinth`, `OUTPOST_MARK_INK` / `OUTPOST_MARK_INK_ALPHA`, `OUTPOST_MARK_RIM_OUTPOST`, `OUTPOST_MARK_RIM_CAMP`, `OUTPOST_MARK_RIM_ALPHA`, `OUTPOST_MARK_PLINTH_R`, `OUTPOST_MARK_DX`, `OUTPOST_MARK_DY`. Outpost and camp marks sit on a steady dark ink plinth with an emerald (outpost) or rose (camp) rim. `paintBoardDynamicTokens` delegates marks to the dedicated layer; `paintBoardProvinces` (single-layer painter) still draws them inline with plinth.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-camps.css` (new): `MiniCamp` on the SVG Kingdom Atlas gains steady dark ink plinths with emerald rim (`#86efac`) for outposts and rose rim (`#fda4af`) for rival camps, fluttering flag pennant (`sc-atlas-flag-flutter`), flickering hearth lantern glow (`sc-atlas-lantern-flicker`), and reduced-motion media query guard. Strict `pointer-events: none` on all decorative overlays with zero changes to `theme.css`.
- Tests: `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasCamps.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living node pile treatment on diamond board (bakeoff/gemini-node-piles)

- Render and App (`packages/render`, `packages/app`). No changes to `packages/sim`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/render/src/index.ts`: new `boardNodePilesLayer`, stacked above `boardWeatherGraphic` and the static fog veil, below `boardSelectionLayer` and hover. Painted by `paintBoardNodePiles` everywhere `paintBoardDynamicTokens` runs.
- `packages/render/src/tokens.ts`: new `paintBoardNodePiles`, `drawBoardNodePile`, `drawNodePileInkPlinth`, `isStockPileNode`, `NODE_PILE_INK` / `NODE_PILE_INK_ALPHA` / `NODE_PILE_RIM` / `NODE_PILE_RIM_ALPHA`. Stocked woodcut / quarry / field piles get a steady dark ink plinth with a faint warm rim. `paintBoardDynamicTokens` draws only the node landmark; the pile and stock badge move to the pile layer. `paintBoardProvinces` (single-layer painter) still draws them inline, with the plinth.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-node-piles.css` (new): `MiniLogs`, `MiniSacks`, and `MiniBlocks` on the SVG Kingdom Atlas gain steady dark ink plinths with faint warm rims, subtle breathing keyframes, and reduced-motion media query guard. Strict `pointer-events: none` on all decorative overlays with zero changes to `theme.css`.
- `packages/render/src/index.test.ts`: removed leftover merge-conflict markers from the select-rim merge (kept the HEAD test body). Board-cache test now looks for the stock badge on the pile layer. New tests: plinth only on seen stocked nodes, steady alpha, dynamic layer leaves piles alone, layer order and call parity in `index.ts`.
- `packages/app/src/hud/atlasNodePiles.test.tsx` (new): verifies plinth presence under stocked nodes, omission on dry/depleted nodes, `pointer-events: none`, isolated CSS keyframes and motion guard, and `theme.css` isolation.
- Verification: `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass. `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living selected-province rim treatment on diamond board (bakeoff/gemini-select-rim)

- Render and App (`packages/render`, `packages/app`). Zero changes to `packages/sim` or `server`. Game rules unchanged.
- `packages/render/src/index.ts`: `boardSelectionLayer` moved above `boardWeatherGraphic` (above static fog veil, below hover highlight) so weather atmosphere, rain, snow, and sun/moon glow never dim or wash out the selection rim.
- `packages/render/src/tokens.ts`: `paintBoardSelectionRim` renders a multi-layered living rim: steady dark ink contrast underlay (`SELECT_RIM_INK = 0x1c1208`, `SELECT_RIM_INK_ALPHA = 0.72`) ensuring sharp contrast on pale snow, fog, and sun/moon glow; breathing amber-gold radiant aura, brilliant core gold strokes, elevated corner cliff struts, sunlit rear facet highlights, and cardinal corner reticle gems.
- `packages/app/src/OverworldAtlas.tsx` & `packages/app/src/hud/atlas-select-rim.css` (new): renders layered selection rim with dark ink underlay, glowing amber aura, and living pulse on Kingdom Atlas diamond board. `pointer-events: none` on all decorative overlays, with isolated stylesheet without touching `theme.css`.
- Tests: `packages/render/src/index.test.ts` and `packages/app/src/hud/atlasSelectRim.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living log pips in hold log cards (bakeoff/gemini-hold-log-pips)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldLogPip.tsx` (new):
  - `HoldLogPip`: 16px living SVG log pips (`viewBox="0 0 16 16"`) depicting an illuminated chronicle parchment folio with calligraphic ink entries and heraldic emblems tailored to logged intents (`train`, `farm`, `cottage`, `lumber`, `stamp`, `default`), with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-log-pip.css` (new):
  - Isolated styles for hold log cards and pips, strict `pointer-events: none` on `.sc-hold-log-pip-wrapper` and all descendants, compositor-only `@keyframes sc-hold-log-pip-breathe` breathing animation with staggered card delays, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders 16px living `HoldLogPip` inside each hold log card (`.sc-hold-log-card`), hidden when no intents exist.
- Tests: `packages/app/src/hud/HoldLogPip.test.tsx` and `packages/app/src/hud/holdLog.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living work pips in hold work cards (bakeoff/gemini-hold-work-pips)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldWorkPip.tsx` (new):
  - `HoldWorkPip`: 16px living SVG work pips (`viewBox="0 0 16 16"`) for `militia` (conical nasal helm with golden brow band), `farms` (reaping sickle with golden wheat ear), `cottages` (thatched cottage with glowing hearth and chimney smoke), and `lumberCamps` (felling axe in timber stump), with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-work-pip.css` (new):
  - Isolated styles for the hold work cards and pips, strict `pointer-events: none` on `.sc-hold-work-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-work-pip-breathe` breathing animation with staggered phase delays per work type, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders 16px living `HoldWorkPip` inside each hold work card (`.sc-hold-work-card`), hidden when no hold is joined.
- Tests: `packages/app/src/hud/HoldWorkPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living key pip in hold key card (bakeoff/gemini-hold-key-pip)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldKeyPip.tsx` (new):
  - `HoldKeyPip`: 16px living SVG key pip (`viewBox="0 0 16 16"`) depicting an antique golden royal skeleton key with trefoil bow and bit teeth, with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-key-pip.css` (new):
  - Isolated styles for the hold key card and pip, strict `pointer-events: none` on `.sc-hold-key-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-key-pip-breathe`, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders a 16px `HoldKeyPip` inside the hold key card (`.sc-hold-key-card`), hidden when no hold is joined or when `madeKey` is null.
- Tests: `packages/app/src/hud/HoldKeyPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living leave pip in hold leave card (bakeoff/gemini-hold-leave-pip)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldLeavePip.tsx` (new):
  - `HoldLeavePip`: 16px living SVG leave pip (`viewBox="0 0 16 16"`) depicting a sunlit postern departure archway, with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-leave-pip.css` (new):
  - Isolated styles for the hold leave card and pip, strict `pointer-events: none` on `.sc-hold-leave-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-leave-pip-breathe`, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders a 16px `HoldLeavePip` inside the hold leave card (`.sc-hold-leave-card`), hidden when no hold is joined or when the leave card is closed.
- Tests: `packages/app/src/hud/HoldLeavePip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Hold leave card (wave/hud-hold-leave)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/JoinHoldCard.tsx`: replaced the plain leave confirmation row (`.sc-leave-confirm`, Leave / Stay) with a small leave card (`.sc-hold-leave-card`, `role="alertdialog"`, `aria-label="Confirm leave"`): title "Leave hold X?", a warning line, and **Confirm leave** / **Cancel** buttons. `LeaveSealPip` now sits beside Confirm leave. The Leave button that opens it is unchanged.
- `packages/app/src/hud/hold-leave.css` (new): leave card styles, imported from `JoinHoldCard.tsx`.
- Tests: `hud/leaveConfirm.test.tsx` rewritten for the card; `hud/LeaveSealPip.test.tsx`, `hud/HoldActionPip.test.tsx`, `hud/holdActions.test.tsx` updated for the new button labels (`npm test` and `npm run build -w @second-crown/app` pass).

## 2026-11-02 — Living stamp pip in hold stamp cards (bakeoff/gemini-hold-stamp-pip)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldStampPip.tsx` (new):
  - `HoldStampPip`: 16px living SVG wax-seal pip (`viewBox="0 0 16 16"`) stamped with royal signet emblem, with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-stamp-pip.css` (new):
  - Isolated styles for the hold stamp cards and pip, strict `pointer-events: none` on `.sc-hold-stamp-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-stamp-pip-breathe`, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders a 16px `HoldStampPip` inside each hold stamp card (`.sc-hold-stamp-card`) under the Stamps heading, newest first up to 5, hidden when no hold is joined or when there are no stamps.
- Tests: `packages/app/src/hud/HoldStampPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living status pip in hold status card (bakeoff/gemini-hold-status-pip)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldStatusPip.tsx` (new):
  - `HoldStatusPip`: 16px living SVG crown status pip (`viewBox="0 0 16 16"`) with live emerald heartbeat jewel and warm amber pending state, with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-status-pip.css` (new):
  - Isolated styles for the hold status card and pip, strict `pointer-events: none` on `.sc-hold-status-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-status-pip-breathe`, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders a 16px `HoldStatusPip` inside the hold status card (`.sc-hold-status`) alongside Realm, Tick, and Pending fields.
- Tests: `packages/app/src/hud/HoldStatusPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-11-02 — Living action pips in hold action cards (bakeoff/gemini-hold-action-pips)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldActionPip.tsx` (new):
  - `HoldActionPip`: 16px living SVG action pip (`viewBox="0 0 16 16"`) for each of the four hold actions (`train`, `build`, `stamp`, `leave`), with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-action-pip.css` (new):
  - Isolated styles for the hold action cards and pips, strict `pointer-events: none` on `.sc-hold-action-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-action-pip-breathe`, staggered delays per action, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders a 16px `HoldActionPip` inside each of the four hold action cards (`Train`, `Build`, `Stamp`, `Leave`) when a hold is joined, keeping the leave confirmation inside the Leave card.
- Tests: `packages/app/src/hud/HoldActionPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass); `leaveConfirm.test.tsx` checks button count.
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-30 — Living resource pips in hold store cards (bakeoff/gemini-hold-pips)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/HoldStorePip.tsx` (new):
  - `HoldStorePip`: 16px living SVG resource pip (`viewBox="0 0 16 16"`) for each of the four hold resources (`food`, `wood`, `stone`, `gold`), with strict `pointer-events: none` on the wrapper, SVG, and all children (`aria-hidden="true"`).
- `packages/app/src/hud/hold-store-pip.css` (new):
  - Isolated styles for the hold store cards and pips, strict `pointer-events: none` on `.sc-hold-store-pip-wrapper` and all children, compositor-only `@keyframes sc-hold-pip-breathe`, staggered delays per resource, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders a 16px `HoldStorePip` inside each of the four hold-store cards (`Food`, `Wood`, `Stone`, `Gold`) when a hold is joined, keeping the works row below.
- Tests: `packages/app/src/hud/HoldStorePip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-30 — Living wax-seal pip on Leave confirmation (bakeoff/gemini-leave-seal)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/LeaveSealPip.tsx` (new):
  - `LeaveSealPip`: 16px SVG wax-seal pip (`viewBox="0 0 16 16"`) with `pointer-events: none` on the pip and all children (`aria-hidden="true"`), pulsing once when the leave confirmation opens.
- `packages/app/src/hud/leave-seal.css` (new):
  - Isolated seal styles, `pointer-events: none` on `.sc-leave-seal-pip-wrapper` and `.sc-leave-seal-pip-wrapper *`, compositor-only 1-shot `@keyframes sc-leave-seal-pulse`, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Renders `LeaveSealPip` next to the `Leave` button inside `.sc-leave-seal-group` only while the leave confirmation (`confirmLeave`) is open, pulsing once on open and hiding when closed or unjoined.
- Tests: `packages/app/src/hud/LeaveSealPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-30 — Living confirmation flash next to hold Copy button (bakeoff/gemini-copy-flash)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/CopyFlashPip.tsx` (new):
  - `CopyFlashPip`, `COPY_FLASH_MS` (`1400`), & `startCopyFlashTimer`: 16px SVG pip (`viewBox="0 0 16 16"`) showing a brief golden starburst and check mark when the hold key is copied, strictly enforcing `pointer-events: none` (`aria-hidden="true"`).
- `packages/app/src/hud/copy-flash.css` (new):
  - Isolated pip styles, `pointer-events: none`, compositor-only `@keyframes sc-copy-flash-pop`, and nested `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Places `CopyFlashPip` to the left of the Copy button inside `.sc-copy-flash-group` only for `COPY_FLASH_MS` after a successful key copy, then hides it; renders nothing when no hold is joined.
- Tests: `packages/app/src/hud/CopyFlashPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-30 — Leave hint on the hold card (wave/hold-leave-hint)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/JoinHoldCard.tsx`: when a hold is joined, one line under the Leave button row reads "Leaving returns you to your solo crown. The hold keeps running." Inline style; no new CSS file. Join, leave, stamp, and intent functions unchanged.
- Fix for #290 on `main`: `KeySealPip.test.tsx` failed and `tsc` broke the app build because `JoinHoldCard` had no `initialView` / `initialMadeKey` props and never rendered `KeySealPip`. Added both optional props (seed `useState` only; the app never passes them) and placed `<KeySealPip pulse pulseKey={madeKey} />` to the left of the new hold key inside `.sc-key-seal-group`, as the #290 notes describe.
- `npm test` and `npm run build -w @second-crown/app` pass.

## 2026-10-30 — Living seal next to hold key (bakeoff/gemini-key-seal)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/KeySealPip.tsx` (new):
  - `KeySealPip`: 16px SVG wax-seal pip (`viewBox="0 0 16 16"`) stamped with a golden hold-key signet, enforcing `pointer-events: none` on wrapper, glyph span, and SVG (`aria-hidden="true"`), and pulsing once when the hold key is first shown.
- `packages/app/src/hud/key-seal.css` (new):
  - Isolated seal pip styles, `pointer-events: none`, compositor-only 1-shot `@keyframes sc-key-seal-pulse`, and `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - Places `KeySealPip` (`pulse pulseKey={madeKey}`) to the left of the hold key when `madeKey !== null`, and omits it completely when the key is not visible.
- Tests: `packages/app/src/hud/KeySealPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Living pip next to shared-hold intent log (bakeoff/gemini-intent-pip)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Game rules unchanged.
- `packages/app/src/hud/IntentPip.tsx` (new):
  - `IntentPip`: 16px SVG pip (`viewBox="0 0 16 16"`, `seal` and `quill` variants) with `pointer-events: none` on wrapper, glyph span, and SVG (`aria-hidden="true"`), pulsing once when a new intent is added.
  - `HoldIntentLog`: renders `IntentPip` to the left of the intent log lines, and renders nothing (no pip) when there are no lines.
- `packages/app/src/hud/intent-pip.css` (new):
  - Isolated pip and intent-log row styles, `pointer-events: none`, compositor-only 1-shot `@keyframes sc-intent-pip-pulse`, and `@media (prefers-reduced-motion: reduce)` guard without touching `theme.css`.
- `packages/app/src/JoinHoldCard.tsx`:
  - `resolveHoldIntentLines` & `HoldIntentLog`: places the 16px `IntentPip` to the left of the hold card's intent log lines (reading `recentIntents` from `net/hold` when available with local accepted-intent fallback) and pulses once on each accepted intent (`stamp`, `train`, `build`, `cottage`, `lumber`).
- Tests: `packages/app/src/hud/IntentPip.test.tsx` (`npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Save and load audit log in Ledger of Crowns (bakeoff/gemini-save-audit)

- App only in `packages/app`. No changes to `packages/sim`, `packages/render`, `server/`, or `theme.css`. Save format and game rules unchanged.
- `packages/app/src/save.ts` & `packages/app/src/save/audit.ts`:
  - `recordSaveWritten`, `recordSaveLoaded`, `listSaveAudit`, `clearSaveAudit`, `subscribeSaveAudit`, `getSaveAuditSnapshot`, and `listLedgerWithSaveAudit`: records bounded client-side `"Save written · tick <N>"` and `"Save loaded · tick <N>"` audit entries (`SAVE_AUDIT_CAP = 24`) without mutating `GameState` or changing serialized save JSON.
- `packages/app/src/save/indexedDb.ts`, `packages/app/src/save/fileIo.ts`, `packages/app/src/net/cloud.ts`, `packages/app/src/game/pullCloud.ts`, `packages/app/src/game/loadSaved.ts`, `packages/app/src/game/useGameEngine.ts`, & `packages/app/src/CloudPanel.tsx`:
  - Records `"Save written"` when writing to IndexedDB, exporting a save file, pushing a cloud save, or promoting a pulled save, and `"Save loaded"` when reading a save on startup/reload or importing a save file (`peekFromIndexedDb` keeps cloud push reads from logging as loads).
- `packages/app/src/LedgerPanel.tsx` & `packages/app/src/hud/ledger-card.css`:
  - Subscribes via `React.useSyncExternalStore` and merges save/load audit entries into the Ledger of Crowns (`LedgerCard` rows).
- Tests: `packages/app/src/save.test.tsx` (122 app tests pass; `npm test`, `npm run test -w @second-crown/render`, and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim packages/render server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Static board tile cache and dynamic frame layer (bakeoff/gemini-board-cache)

- Render only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `computeBoardStaticCacheKey`, `paintBoardStaticTiles`, and `createBoardStaticLayerCache`: caches the static board tile layer (terrain relief, 3D cliff height faces, seasonal plateau wash, and unseen province fog veil `paintFogHeightVeil`) on a dedicated `Graphics` layer that only repaints when the camera band switches to `"board"` or the seen/unseen set changes.
  - `paintBoardDynamicTokens`: paints moving marks, destination rings, stock badges, resource piles, ruins, camps, keeps, and occupant banners onto a separate dynamic `Graphics` layer that redraws every frame.
  - Preserves standalone `paintBoardProvinces` composite helper for backward compatibility.
- `packages/render/src/index.ts`:
  - Adds `boardStaticTilesLayer` (`eventMode = "none"`) managed by `boardStaticCache` under `boardProvincesLayer` inside `boardContainer`, skipping redundant static tile repaints on every ticker frame and while in `"hold"` band, while keeping dynamic tokens, marches, weather, and the sun/moon redrawing every frame in `"board"` band.
  - Re-exports `computeBoardStaticCacheKey`, `paintBoardStaticTiles`, `paintBoardDynamicTokens`, `createBoardStaticLayerCache`, and `type BoardStaticLayerCache`.
- Tests: `packages/render/src/index.test.ts` (593 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Moving sun/moon, tile-plane weather, and night variants (bakeoff/gemini-sun-moon)

- Render only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/atmosphere.ts`:
  - Removed all full-canvas `g.rect` color washes so the board is never washed or tinted edge-to-edge.
  - `resolveSunMoonPosition(state, animPhase)` / `sunMoonPositionForState` and `celestialScreenPoint`: reads `sim.sunMoonPosition(state)` when exported (with a deterministic half-sine sky arc fallback across `DAY_CYCLE_TICKS`) and draws a small sun or moon sprite moving across the top of the board.
  - At night, draws a soft moonlight glow strictly near the moon (`r <= 21`), never across the whole board.
  - Soft local lighting: paints a small warm glow on the tile plane directly under the sun during dawn/day/dusk and a small cool glow directly under the moon at night.
  - Sparse tile-plane weather: rain streaks (`16`), storm streaks (`24` + localized sky-to-board lightning bolt), and snow dots (`16`) start above the board and fall onto `boardGridToWorld` tiles with subtle droplet splashes and settling snow flecks so tiles remain readable.
- `packages/render/src/tokens.ts` & `packages/render/src/buildings.ts`:
  - Night variations when `dayPhase` is `night`: unbreached keeps (`drawMiniatureKeep`, `drawIsometricBuilding`), cottages, farms, academies, and infirmaries darken their daytime windows (`0x1e293b`) and light warm amber porch/gatehouse lanterns (`0xf59e0b` / `0xd97706` / `0xfef08a`); marching player army, garrison, and gather columns carry lit night lanterns (`drawNightMarchLantern`). Sprites without night variants (`quarry`, `lumber_camp`, `walls`, `archery_range`, stealth scouts, etc.) are skipped cleanly.
- `packages/render/src/index.ts`:
  - Re-exports `resolveSunMoonPosition`, `sunMoonPositionForState`, `celestialScreenPoint`, `drawNightMarchLantern`, and `type SunMoonPosition`.
- Tests: `packages/render/src/index.test.ts` (590 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Day/night visual cycle and deeper weather atmosphere (bakeoff/gemini-day-night)

- Render only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/atmosphere.ts`:
  - `resolveDayPhase(state, animPhase)` / `dayPhaseForState`: reads `sim.dayPhase(state)` when exported, with a deterministic 120-tick fallback (`DAY_CYCLE_TICKS = 120`: `dawn` 0–19, `day` 20–69, `dusk` 70–89, `night` 90–119).
  - `resolveDayNightCycle(state, animPhase)` and `drawAtmosphere(state, g, phase, width, height)`: paints Dawn = warm gold rising (`0xfbbf24` wash + `0xf59e0b` / `0xfef08a` sunrise glow), Day = clear warm (`0xfef08a`), Dusk = amber (`0xd97706` + `0xf59e0b` / `0xb45309` sunset glow), and Night = cool blue (`0x1e3a8a`) with lower brightness (`0x0f172a` darkening veil), while keeping all existing Clear, Rain, Storm, and Snow weather overlays.
  - `resolveWindStrength(weather)`: scales wind sway amplitude brisker in rain and storm.
- `packages/render/src/tokens.ts` & `packages/render/src/buildings.ts`:
  - Soft ground shadows under keeps (`drawMiniatureKeep` and `drawIsometricBuilding`) and walls/gates (`drawIsometricBuilding`) darken in both night and storm.
  - Gentle wind sway on standing trees (`drawWoodTile`, `lumber_camp` pines, desert palm fronds) and banners (`drawMiniatureKeep` pennants), scaling with storm wind.
  - `drawFogEdgeMark(g, cx, cy, phase, weatherOrState)`: thickens visually in storm and snow (outer billowing mist halo, denser rolling fog wisps, and higher roundel/mist opacity) without changing hit-testing.
- `packages/render/src/index.ts`:
  - Sets `eventMode = "none"` (`pointer-events: none`) on all board and hold overlay graphics.
  - Re-exports `DAY_CYCLE_TICKS`, `resolveDayPhase`, `dayPhaseForState`, `resolveDayNightCycle`, `resolveWindStrength`, `type DayPhase`, and `type DayNightVisuals`.
- Tests: `packages/render/src/index.test.ts` (13 new tests in `bakeoff/gemini-day-night` suite; 585/585 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Living atmosphere effects on isometric board (bakeoff/gemini-atmosphere)

- Board rendering only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/atmosphere.ts`:
  - `drawAtmosphere(state, g, phase, width, height)`: paints a soft day/night ambient wash and dynamic weather overlay across the viewport.
  - Resolves weather via `(sim as any).weatherFor?.(state)` if present, with clean fallback to `flags.weather` or `currentSeason(state)` (`"winter"` -> snow, `"autumn"` -> rain, `"summer"` -> clear, `"spring"` -> clear).
  - Clear: warm gold sunlight tint (`0xfef08a`).
  - Rain: cool blue rain tint (`0x38bdf8`) + 64 animated drifting rain streaks.
  - Storm: darker blue storm wash (`0x1e3a8a`, `0x0f172a`) + 96 driving rain streaks + occasional lightning flash.
  - Snow: pale cool grey tint (`0xe2e8f0`) + 72 drifting snow dots.
  - Day/night cycle: subtle diurnality wash (`resolveDayNightCycle`) fading from warm daylight to cool midnight slate.
  - Overlay graphics set `eventMode = "none"` (`pointer-events: none`).
- `packages/render/src/tokens.ts`:
  - `drawMiniatureKeep`: ground contact shadow darkens from `0.62` to `0.82` during storms (`isStorm`).
  - `drawWoodTile`: evergreen foliage boughs sway gently with the wind (`Math.sin(phase * 2.2 + tr.tx * 0.1)`).
- `packages/render/src/buildings.ts`:
  - `drawIsometricBuilding`: keep and wall ground contact shadows darken in storms (`baseAlpha: 0.58`, `castAlpha: 0.42`, `rimAlpha: 0.42`).
- `packages/render/src/index.ts`:
  - `updateBoardWeather`: calls `drawAtmosphere(lastState, boardWeatherGraphic, t, CANVAS_W, CANVAS_H)` on each render frame.
  - Re-exports `drawAtmosphere`, `resolveAtmosphereWeather`, `weatherForState`, and `type AtmosphereWeather`.
- Tests: `packages/render/src/index.test.ts` (11 new tests in `bakeoff/gemini-atmosphere` suite; 572/572 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Tile at edge of vision shows fog edge mark on diamond (bakeoff/gemini-fog-edge-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceFogEdge(state, provinceId)`: uses only existing vision and adjacency data the board already reads (`isProvinceSeen`, `neighbors`) to detect when a seen province is at the edge of the player's vision (has at least one unseen adjacent province). Fully surrounded seen tiles get no mark. Unseen tiles stay fog and return `false`.
  - `drawFogEdgeMark(g, cx, cy, phase)`: paints a small slate mist pip (`0x131d2e` dark slate-fog roundel with `0x64748b` slate mist rim, `0x1e293b` deep twilight disk, `0x64748b` & `0x94a3b8` swirling mist banks, `0xcfdbe8` drifting cloud puffs, `0xe2e8f0` cresting mist wisp, and `0xf8fafc` vapor condensation glint) on a seen province at the edge of vision.
  - `paintBoardProvinces`: calls `drawFogEdgeMark(g, cx + 5, cy - 3, animPhase)` when `hasProvinceFogEdge(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, hold marks, building marks, staffed marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawFogEdgeMark` and `hasProvinceFogEdge`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-fog-edge-mark` suite; 561/561 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-29 — Tile with staffed building shows staffed mark on diamond (bakeoff/gemini-staffed-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceStaffed(state, provinceId)`: uses only existing building, citizen, and visibility data the board already reads (`isProvinceSeen`, `state.board.homeProvinceId`, `state.buildings`, `state.citizens`, `isBuildingStaffed`) to detect when a seen province has a finished player building with at least one worker posted to it. Empty buildings and under-construction buildings get no mark. Unseen tiles stay fog and return `false`.
  - `drawStaffedMark(g, cx, cy, phase)`: paints a small green worker pip (`0x0c2718` dark moss-forest roundel with `0x22c55e` fresh leaf green rim, `0x144026` deep-spruce disk, `0x7ec27a` / `0x4ade80` soft green worker tunic, `0x2b1810` / `0xd97706` leather belt and brass buckle, `0xfde68a` worker head with `0x22c55e` green cap, `0xb45309` timber tool handle with `0xe2e8f0` steel tool head and `0xfef08a` glint) on a seen province that has a finished player building with at least one worker posted.
  - `paintBoardProvinces`: calls `drawStaffedMark(g, cx - 5, cy - 3, animPhase)` when `hasProvinceStaffed(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, hold marks, building marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawStaffedMark` and `hasProvinceStaffed`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-staffed-mark` suite; 551/551 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-25 — Tile with finished building shows building mark on diamond (bakeoff/gemini-building-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceBuilding(state, provinceId)`: uses only existing building and visibility data the board already reads (`isProvinceSeen`, `state.board.homeProvinceId`, `state.buildings`) to detect when a seen province has a finished player building on it (`b.completesAtTick === null`). Under-construction buildings get no mark. Unseen tiles stay fog and return `false`.
  - `drawBuildingMark(g, cx, cy, phase)`: paints a small cream building pip (`0x1f1610` dark timber-stone roundel with `0xd4a373` warm sandstone rim, `0x3a281c` deep-walnut disk, `0xf3e9d2` cream masonry facade, `0xdeb887` gabled roof, `0xfff8ee` cream roof highlights, `0x2b1810` dark arched timber door, and `0xd97706` / `0xfef3c7` chimney with hearth warmth) on a seen province that has a finished player building on it.
  - `paintBoardProvinces`: calls `drawBuildingMark(g, cx, cy - 9, animPhase)` when `hasProvinceBuilding(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, hold marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawBuildingMark` and `hasProvinceBuilding`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-building-mark` suite; 539/539 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-24 — Tile that is part of player hold shows hold mark on diamond (bakeoff/gemini-hold-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceHold(state, provinceId)`: uses only existing hold, building, and visibility data the board already reads (`isProvinceSeen`, `state.board.homeProvinceId`, `state.buildings`) to detect when a seen province is part of the player's hold (is the player's home province or has a player building on it). Unseen tiles stay fog and return `false`.
  - `drawHoldMark(g, cx, cy, phase)`: paints a small gold crown pip (`0x251a06` dark imperial gold roundel with `0xd97706` warm amber rim, `0x422d08` deep-bronze disk, `0xf59e0b` crown base band, `0xfbbf24` 3-pointed gold crown peaks, `0xfef08a` peak finial pips, and `0xef4444` headband ruby glint) on a seen province that is part of the player's hold.
  - `paintBoardProvinces`: calls `drawHoldMark(g, cx - 7, cy + 4, animPhase)` when `hasProvinceHold(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, owner marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawHoldMark` and `hasProvinceHold`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-hold-mark` suite; 528/528 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-24 — Tile held by rival shows owner mark on diamond (bakeoff/gemini-owner-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `resolveProvinceOwnerMark(state, provinceId)`: uses only existing province ownership and visibility data the board already reads (`isProvinceSeen`, `p.occupantRealmId`) to detect when a seen province is held by a rival realm (`p.occupantRealmId && p.occupantRealmId !== "player" && p.occupantRealmId !== "none"`). Unseen tiles stay fog and return `null`. Player-owned tiles get no mark and return `null`. Unowned tiles return `null`. Returns the rival `realmId` string.
  - `hasProvinceOwner(state, provinceId)`: returns `true` when `resolveProvinceOwnerMark(state, provinceId)` is non-null.
  - `drawOwnerMark(g, cx, cy, realmIdOrPal, phase)`: paints a small realm crest or banner pip (`0x141419` dark iron-slate roundel with `pal.borderColor` rim, `pal.rimColor` inner disk, `pal.studColor` vertical flagpole, `pal.pennantColor` fluttering swallowtail banner, and `pal.accentColor` crest finial pip) on a seen province owned by a rival.
  - `paintBoardProvinces`: calls `drawOwnerMark(g, cx + 7, cy + 4, ownerRealmId, animPhase)` when `resolveProvinceOwnerMark(state, p.id)` returns a rival realm id.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, gather marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawOwnerMark`, `resolveProvinceOwnerMark`, and `hasProvinceOwner`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-owner-mark` suite; 518/518 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-24 — Tile with gather shows gather mark on diamond (bakeoff/gemini-gather-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceGather(state, provinceId)`: uses only existing gather, march, and visibility data the board already reads (`isProvinceSeen`, `listGathers`, `listMarches`) to detect when a seen province has a player gather working or heading to it. No new sim math.
  - `drawGatherMark(g, cx, cy, phase)`: paints a small amber cart and sack pip (`0x211508` dark amber-chestnut roundel with `0xb45309` rim, `0x45270d` deep-ochre disk, `0xd97706` handcart bed, `0xf59e0b` plump amber gather sack, `0xfbbf24` tied sack crown & wheel rim, and `0xfef3c7` wheel hub pip) on a seen province with a player gather on or heading to it.
  - `paintBoardProvinces`: calls `drawGatherMark(g, cx - 11, cy - 1, animPhase)` when `hasProvinceGather(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, scout marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawGatherMark` and `hasProvinceGather`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (5 new tests in `bakeoff/gemini-gather-mark` suite; 507/507 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-24 — Tile with scout shows scout mark on diamond (bakeoff/gemini-scout-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceScout(state, provinceId)`: uses only existing march, scout, and visibility data the board already reads (`isProvinceSeen`, `listMarches`, `isScoutMarch`) to detect when a seen province has a player scout on or heading to it. No new sim math.
  - `drawScoutMark(g, cx, cy, phase)`: paints a small sky cloak and spyglass pip (`0x071e2e` dark sky-slate roundel with `0x0284c7` rim, `0x0c4a6e` deep-sky disk, `0x0ea5e9` / `0x38bdf8` swept sky-blue cloak & hood, and `0x7dd3fc` / `0xe0f2fe` spyglass barrel & gleaming objective lens) on a seen province with a player scout on or heading to it.
  - `paintBoardProvinces`: calls `drawScoutMark(g, cx + 11, cy - 1, animPhase)` when `hasProvinceScout(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, garrison marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawScoutMark` and `hasProvinceScout`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (5 new tests in `bakeoff/gemini-scout-mark` suite; 502/502 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-24 — Tile with posted garrison shows garrison mark on diamond (bakeoff/gemini-garrison-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceGarrison(state, provinceId)`: uses only existing garrison and visibility data the board already reads (`isProvinceSeen`, `garrisonAt`) to detect when a seen province has a posted player garrison. No new sim math.
  - `drawGarrisonMark(g, cx, cy, phase)`: paints a small emerald heater-shield and tent pip (`0x062c1e` dark emerald-iron roundel with `0x047857` rim, `0x059669` / `0x10b981` emerald shield body with `0x6ee7b7` bevel rim, and `0xd1fae5` / `0x064e3b` / `0xa7f3d0` pitched garrison tent emblem) on a seen province with a posted player garrison.
  - `paintBoardProvinces`: calls `drawGarrisonMark(g, cx, cy + 6, animPhase)` when `hasProvinceGarrison(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, season marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawGarrisonMark` and `hasProvinceGarrison`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (5 new tests in `bakeoff/gemini-garrison-mark` suite; 497/497 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-23 — Season mark on diamond (bakeoff/gemini-season)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `resolveBoardSeasonMark(stateOrSeason)` and `resolveProvinceSeasonMark(state, provinceId)`: use only existing season and visibility data the board already reads (`currentSeason(state)` / `state.season`, `isProvinceSeen`) to resolve `"spring"`, `"summer"`, `"autumn"`, or `"winter"` on the seen home tile (`null` on unseen tiles and non-home tiles). No new sim math.
  - `drawSeasonMark(g, cx, cy, seasonOrState, phase)`: paints a small season pip on the seen home tile (`0x0d1520` dark slate-indigo roundel) that changes with the season: soft green leaf (`0x132a1c` disk, `0x15803d` rim, `0x4ade80` / `0x16a34a` leaf blade, `0xbbf7d0` vein & dewdrop) for spring, gold sun (`0x2b1f07` disk, `0xca8a04` rim, `0xfbbf24` starburst rays, `0xfacc15` sun disk, `0xfef08a` core) for summer, amber leaf (`0x2c1608` disk, `0x9a3412` rim, `0xf59e0b` / `0xd97706` lobed leaf, `0xfcd34d` vein & tip) for autumn, and pale blue flake (`0x0c2233` disk, `0x0284c7` rim, `0x7dd3fc` crystal core, `0xbae6fd` 6-point arms, `0xe0f2fe` crystal tips) for winter.
  - `paintBoardProvinces`: calls `drawSeasonMark(g, cx + 7, cy + 4, seasonMarkKind, animPhase)` when `resolveProvinceSeasonMark(state, p.id)` is non-null.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, outpost marks, piles, ruins, camps, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawSeasonMark`, `resolveBoardSeasonMark`, `resolveProvinceSeasonMark`, and `type SeasonMarkKind`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (7 new tests in `bakeoff/gemini-season` suite; 492/492 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-23 — Player outpost and rival camp show status marks on diamond (bakeoff/gemini-outpost-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `resolveProvinceOutpostMark(state, provinceId)`: uses only existing outpost and province data the board already reads (`isProvinceSeen`, `getProvince`, `listOutposts`) to return `"outpost"` on a seen player outpost and `"camp"` on a seen rival camp (`null` on unseen tiles, quiet tiles, or the player's home keep). No new sim math.
  - `drawOutpostMark(g, cx, cy, kind, phase)`: paints a small emerald flag pip (`0x042619` dark emerald roundel with `0x047857` rim, `0x059669` emerald disk, `0xe2e8f0` flagpole mast, and `0x10b981` / `0x6ee7b7` / `0xa7f3d0` swallowtail emerald flag) on a player outpost and a small deep-red camp pip (`0x2a0808` dark garnet roundel with `0x7f1d1d` rim, `0x991b1b` deep-red disk, and `0xb91c1c` / `0xdc2626` / `0x450a0a` / `0xfca5a5` pitched war-camp tent) on a rival camp.
  - `paintBoardProvinces`: calls `drawOutpostMark(g, cx - 7, cy + 4, outpostMarkKind, animPhase)` when `resolveProvinceOutpostMark(state, p.id)` is non-null.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, trail marks, piles, ruins, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawOutpostMark`, `resolveProvinceOutpostMark`, and `type OutpostMarkKind`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-outpost-mark` suite; 485/485 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Tile with your column on or heading to it shows trail mark on diamond (bakeoff/gemini-trail)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceTrail(state, provinceId)`: uses only existing march data the board already reads (`isProvinceSeen`, `listMarches`) to detect when a seen province has a player march on or heading to it. No new sim math.
  - `drawTrailMark(g, cx, cy, phase)`: paints a small soft-gold footprint and trail pip (`0x19160d` dark bronze-charcoal roundel with `0x85682a` / `0xa68438` rim, `0xc49e48` / `0xd4b062` / `0xe6c87a` stepping boot footprints, and `0xf5e6b3` trailing breadcrumb pips) on a seen province with a player march on or heading to it.
  - `paintBoardProvinces`: calls `drawTrailMark(g, cx - 8, cy - 8, animPhase)` when `hasProvinceTrail(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, incoming marks, piles, ruins, camps, outposts, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawTrailMark` and `hasProvinceTrail`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (5 new tests in `bakeoff/gemini-trail` suite; 479/479 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Tile with hostile column inbound shows incoming mark on diamond (bakeoff/gemini-incoming-mark)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceIncoming(state, provinceId)`: uses only existing march data the board already reads (`isProvinceSeen`, `incomingOnProvince`, `listMarches`) to detect when a seen province has a non-player march heading to it. No new sim math.
  - `drawIncomingMark(g, cx, cy, phase)`: paints a small amber arrow and threat pip (`0x1c1206` dark amber-obsidian roundel with `0x92400e` rim, `0xb45309` / `0x78350f` amber threat pip diamond frame, `0xd97706` / `0xf59e0b` / `0xfbbf24` downward amber chevron arrow and shaft, and `0xfef3c7` threat pip core glint) on a seen province with a hostile column inbound.
  - `paintBoardProvinces`: calls `drawIncomingMark(g, cx + 8, cy - 8, animPhase)` when `hasProvinceIncoming(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, clash marks, piles, ruins, camps, outposts, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawIncomingMark` and `hasProvinceIncoming`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (5 new tests in `bakeoff/gemini-incoming-mark` suite; 474/474 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Fighting tile shows clash mark on diamond (bakeoff/gemini-clash)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `hasProvinceClash(state, provinceId)`: uses only existing engagement data the board already reads (`isProvinceSeen`, `listMarches`, `incomingOnProvince`, `garrisonAt`, `getProvince`) to detect when a seen province has an active column clash (columns of two or more realms bound for the tile) or an active engagement (a rival column bound for a player-held tile/outpost, or a non-scout column bound for a tile occupied by a different realm). No new sim math.
  - `drawClashMark(g, cx, cy, phase)`: paints a small crossed-swords and crimson-amber impact burst emblem (`0x1a0b0e` dark roundel with `0x991b1b` rim, `0xdc2626` / `0xf97316` 8-point impact burst star, `0xcbd5e1` / `0xe2e8f0` crossed steel blades, `0xd97706` brass crossguards and pommels, `0x78350f` leather grips, and `0xfef08a` / `0xffffff` central clash spark) on a seen fighting province.
  - `paintBoardProvinces`: calls `drawClashMark(g, cx, cy - 6, animPhase)` when `hasProvinceClash(state, p.id)` is true.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Terrain, stock badges, piles, ruins, camps, outposts, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawClashMark` and `hasProvinceClash`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (6 new tests in `bakeoff/gemini-clash` suite; 469/469 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Seen gather tile shows stock number badge on diamond (bakeoff/gemini-stock-badge)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `drawStockBadge(g, cx, cy, stock, stockMax)` (and `formatStockBadgeText`, `STOCK_BADGE_GLYPHS_3X5`): paints a small dark pill (`0x090d16`, drop shadow `0x000000` alpha 0.42, border `0x475569` when stocked or `0x3f3f46` when dry) with the ratio (e.g. `12/40`) in light text (`0xf8fafc`), tucked beside the pile. A dry tile shows `0/N` in muted grey (`0x94a3b8`). Draws nothing when `stockMax` is `0`.
  - `paintBoardProvinces`: calls `drawStockBadge(g, cx, cy, stock, max)` on seen gather tiles (`woodcut`, `quarry`, `field`) right after `drawResourceNode`.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Peaks, hills, wastes, woods, plains, shores, ruins, camps, outposts, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawStockBadge`, `formatStockBadgeText`, and `STOCK_BADGE_GLYPHS_3X5`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (10 new tests in `bakeoff/gemini-stock-badge` suite; 463/463 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Plain tile shows pastoral meadow on diamond (bakeoff/gemini-plain)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `drawPlainMeadow(g, cx, cy, hw, hh, phase, options)` (and alias `drawPlainTile`): paints a low green meadow on a plain tile with soft grass (`0x365314`, `0x3f6212`, `0x4d7c0f`, `0x65a30d`, `0x84cc16`, `0xa3e635`), a few low tufts (`0x1a2e05`, `0x84cc16`, `0xbef264`, `0xd9f99d`, `0xecfccb`), a gentle shadow (`0x000000` alpha 0.24 contact shadow and `0x14532d` alpha 0.42 base shadow), no keep, no flag, and no tent.
  - `paintBoardProvinces`: `case "plain"` dispatches to `drawPlainMeadow(g, cx, cy, hw, hh, animPhase, { px: p.x, py: p.y })`.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Peaks, hills, wastes, woods, shores, ruins, camps, outposts, resource piles, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawPlainMeadow` and `drawPlainTile`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (8 new tests in `bakeoff/gemini-plain` suite; 453/453 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Waste tile shows scorched basalt crag on diamond (bakeoff/gemini-waste)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `drawWasteCrag(g, cx, cy, hw, hh, phase, options)` (and alias `drawWasteTile`): paints a low scorched rise on a waste tile with dark basalt (`0x09090b`, `0x18181b`, `0x27272a`, `0x292524`, `0x3f3f46`, `0x52525b`, `0x71717a`), cracked ash (`0x140e0a`, `0x1c1917`, `0x44403c`, `0x57534e`, `0x78716c`, `0xa8a29e`), a faint heat glow (`0x7f1d1d`, `0x991b1b`, `0xea580c`, `0xef4444`, `0xf97316`, `0xfdba74`, `0xfef08a`), a soft shadow (`0x000000` alpha 0.36 contact shadow), no keep, no flag, and no tent.
  - `paintBoardProvinces`: `case "waste"` dispatches to `drawWasteCrag(g, cx, cy, hw, hh, animPhase, { px: p.x, py: p.y })`.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Peaks, hills, woods, shores, ruins, camps, outposts, resource piles, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawWasteCrag` and `drawWasteTile`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (8 new tests in `bakeoff/gemini-waste` suite; 445/445 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-19 — Hill tile shows stepped rise on diamond (bakeoff/gemini-hill)

- Board tile only in `packages/render`. No changes to `packages/sim`, `server/`, or `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `drawHillRise(g, cx, cy, hw, hh, phase, options)` (and alias `drawHillTile`): paints a low stepped plateau on a hill tile with warm ochre (`0xb45309`, `0x92400e`, `0xd97706`, `0xca8a04`, `0xf59e0b`) and stone (`0x78716c`, `0x44403c`, `0xa8a29e`, `0x57534e`, `0xd6d3d1`, `0xe7e5e4`), three stepped tiers, a soft shadow (`0x000000` alpha 0.34 contact shadow and `0x292524` alpha 0.45 base shadow), no keep, no flag, and no tent.
  - `paintBoardProvinces`: `case "hill"` dispatches to `drawHillRise(g, cx, cy, hw, hh, animPhase, { px: p.x, py: p.y })`.
  - Unseen tiles stay fog (`paintFogHeightVeil`). Peaks, woods, shores, ruins, camps, outposts, resource piles, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawHillRise` and `drawHillTile`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains untouched.
- Tests: `packages/render/src/index.test.ts` (8 new tests in `bakeoff/gemini-hill` suite; 437/437 render tests pass; `npm test` and `npm run build -w @second-crown/app` pass).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-14 — Audio MIME (wave/audio-mime)

- Server only. Not changed: `packages/sim`, game rules, the app, the static gate (escapes still 403; missing pages still get `index.html`).
- `server/static.mjs`: `MIME` adds `.ogg` → `audio/ogg`, `.mp3` → `audio/mpeg`, `.wav` → `audio/wav`, so the live server serves music the same way local Vite does.
- `docs/HANDOFF.md`: also marks the peak line (#241) and mountain on the diamond (#242) as merged.
- Tests: `server/static.test.mjs` adds an `.ogg` inside dist answered as `audio/ogg`. Run: `npm test`.

## 2026-10-14 — Peak line (wave/hud-peak)

- Inspect card only. Not changed: `packages/sim`, `server/`, `theme.css`, scout, gather, garrison, march, and abandon actions, the home, ruins, shore, wood, camp, outpost, and resource lines, fog.
- `packages/app/src/hud/peakLine.ts` (new): `peakLine(seen, terrain)` gives `"Peak · mountain"` for a seen peak tile, else `null`.
- `packages/app/src/ProvinceInspect.tsx`: renders that line in the Tile group, after the wood line.
- `packages/app/src/hud/inspect-card.css`: `.sc-inspect-peak` (pale stone grey, italic).
- `docs/HANDOFF.md`: also marks the wood line (#239) and trees on the diamond (#240) as merged.
- Tests: new `packages/app/src/hud/peakLine.test.ts` (seen peak shows the line; unseen peak does not; no other terrain does). Run: `npm test`.

## 2026-10-14 — Wood line (wave/hud-wood)

- Inspect card only. Not changed: `packages/sim`, `server/`, `theme.css`, scout, gather, garrison, march, and abandon actions, the home, ruins, shore, camp, outpost, and resource lines, fog.
- `packages/app/src/hud/woodLine.ts` (new): `woodLine(seen, terrain)` gives `"Wood · trees"` for a seen wood tile, else `null`.
- `packages/app/src/ProvinceInspect.tsx`: renders that line in the Tile group, after the shore line.
- `packages/app/src/hud/inspect-card.css`: `.sc-inspect-wood` (soft green, italic).
- `docs/HANDOFF.md`: also marks the shore line (#237) and shore water tile (#238) as merged.
- Tests: new `packages/app/src/hud/woodLine.test.ts` (seen wood shows the line; unseen wood does not; no other terrain does). Run: `npm test`.

## 2026-10-14 — Shore line (wave/hud-shore)

- Inspect card only. Not changed: `packages/sim`, `server/`, `theme.css`, scout, gather, garrison, march, and abandon actions, the home, ruins, camp, outpost, and resource lines, fog.
- `packages/app/src/hud/shoreLine.ts` (new): `shoreLine(seen, terrain)` gives `"Shore · water"` for a seen shore tile, else `null`.
- `packages/app/src/ProvinceInspect.tsx`: renders that line in the Tile group, after the ruins line.
- `packages/app/src/hud/inspect-card.css`: `.sc-inspect-shore` (soft blue, italic).
- `docs/HANDOFF.md`: also marks the static gate (#234), ruins line (#235), and ruins tile (#236) as merged.
- Tests: new `packages/app/src/hud/shoreLine.test.ts` (seen shore shows the line; unseen shore does not; no other terrain does). Run: `npm test`.

## 2026-10-14 — Ruins tile shows broken keep on diamond (bakeoff/gemini-ruins)

- Board tile only in `packages/render`. No changes to `packages/sim` or `server/`. No changes to `theme.css`. Camera math, zoom, and tile click hit-testing unchanged.
- `packages/render/src/tokens.ts`:
  - `drawRuinedKeep(g, cx, cy, phase, options)`: miniature broken keep silhouette designed specifically for the isometric diamond tile. Features dark cracked foundation plinth/talus (`0x292524`), fractured left standing wall stub with sunlit stone (`0x78716c`), lower crumbled right stub (`0x44403c`), exposed inner rubble core along jagged breaklines (`0xa8a29e`), deep structural fissures (`0x18181b`), collapsed arched gateway with wedged fallen lintel stone (`0x57534e`), loose ashlar blocks and tumbled gravel debris strewn across the foundation (`0xa8a29e`, `0x78716c`, `0xd6d3d1`), and wild creeping moss/lichen (`0x3f6212`, `0x4d7c0f`). Explicitly no flag, banner, or cloth tent.
  - `drawResourceNode`: dispatches `case "ruins": drawRuinedKeep(g, cx, cy - 2, phase); break;`. Stock piles (`drawNodeStockPile`) continue to render alongside when `hasStock && ratio > 0`.
  - `paintBoardProvinces`: player outpost tent/flag and NPC territory overlays are guarded with `if (p.node !== "ruins")`, ensuring ruins tiles retain the ruined keep without tent or flag intrusion even when claimed or occupied.
  - Unseen tiles stay shrouded in fog (`paintFogHeightVeil`). Camps, outposts, resource piles, and keeps stay as they are.
- `packages/render/src/index.ts`: imported and re-exported `drawRuinedKeep`.
- All new art is rendered to the board graphics layer with `pointer-events: none` semantics; tile click hit-testing (`hitTestProvince`) remains fully functional.
- Tests: `packages/render/src/index.test.ts` (10 tests in `bakeoff/gemini-ruins` suite; 405/405 render tests pass; `npm test` passes).
- `git diff origin/main -- packages/sim server packages/app/src/theme.css` is completely empty.

## 2026-10-14 — Static gate (wave/static-gate)

- Static file server only. Not changed: solo saves are not marked shared, no combat rules in `server/`, no full client state as the realm, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, Second Dawn, Pull save, guest ids, how a shared hold loads the sim, the sim clock, the save gate. No app or sim change.
- `server/static.mjs` (new): `staticPath(dist, urlPath)` refuses `..` segments (decoded, either slash), absolute paths (POSIX, Windows drive, UNC), NUL bytes, and anything whose `path.relative` from dist leaves it. `createStaticServer({ dist, fs })` answers 403 `OUTSIDE_APP` for those before any disk access, refuses a symlink whose real path leaves dist, and otherwise serves the file or falls back to `index.html`. `MIME` moved here.
- `server/index.mjs`: `tryStatic` and its `startsWith(path.normalize(DIST))` check removed (that check let a sibling folder such as `dist-secret` through); `GET` falls through to `serveStatic`.
- Tests: new `server/static.test.mjs` (16 escape paths are refused with 403 and touch no file; `staticPath` refuses them all; a bad escape is 400; a symlink out of dist is refused; `/`, `/index.html`, `/?x=1`, `/assets/main.js`, and page routes succeed; no built app gives 404 while escapes are still refused; a solo load does not join; `index.mjs` uses the gate). `npm test`: 22 server files, 158 server tests. Run: `npm test`.

## 2026-10-14 — Save gate (wave/save-gate)

- Save gate only. Not changed: solo saves are not marked shared, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, Second Dawn, Pull save, guest ids, how a shared hold loads the sim, the sim clock, no rules in `server/`. No app, sim, or server code change.
- Already in place and now proven against the live server: `POST /join` (`parseJoin`) and `POST /realm/:id/intent` (`parseIntent`) refuse any full state with 400; bodies over 1 KB are cut off before they are read. The kept hold file is unchanged after a refusal.
- Solo `PUT /save` still takes a whole solo save through `gateSave` (owner choice: the server does not run the sim for solo play, so it cannot accept solo intents). A kept hold record sent there is refused (400).
- Tests: new `server/stategate.test.mjs` (live server). A solo save, a forged kept hold record with richer stores, an intent with a state glued on, a join with a state, and an oversized save are all refused on intent and join, with and without the key; the stored hold file and the stored solo save are byte for byte unchanged; a stamp still lands before and after. A solo push and pull make no hold file, start no clock, and the account id is not a shared realm. `npm test`: 21 server files, 149 server tests. Run: `npm test`.

## 2026-10-14 — Sim clock (wave/sim-clock)

- Sim clock only. Not changed: solo saves are not marked shared, `applyOfflineProgress` catch-up math, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, Second Dawn, Pull save, guest ids, how a shared hold loads the sim, no client state as a realm, no rules in `server/`. No server change.
- `packages/sim/src/core/clock.ts` (new): `requireClock(now, where)` throws on a missing or non-finite clock.
- `packages/sim/src/offline.ts`: `applyOfflineProgress(state, now)`, `now` required (was `now = Date.now()`).
- `packages/sim/src/systems/daily.ts`: `utcDay`, `dailyClaimed`, `dailyMsLeft`, `tryClaimDaily` require `now` (were `now = Date.now()`).
- `packages/sim/src/state/createGameState.ts`: no `now` gives `lastRealTime: 0` (was `Date.now()`).
- App passes `Date.now()`: `useGameEngine.ts` (`freshState`, import save), `settleOnLoad.ts` default deps, `CrownTab.tsx` (daily court).
- Tests: new `packages/sim/src/core/clock.test.ts` (same seed, actions, and tick count give the same serialized state twice with `Date.now` set to throw; a missing clock throws and changes nothing; a new state without a clock stamps 0; no sim source file names `Date.now(`, `new Date(`, or `performance.now(`). `packages/app/src/game/settleOnLoad.test.ts`: a solo load with the real deps settles from the app clock, calls no server, and does not join. Run: `npm test`.

## 2026-10-09 — Shared-hold sim load (wave/sim-load)

- Shared-hold sim load only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, Second Dawn, Pull save, and guest ids are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app or sim change.
- `server/hold.mjs` `loadSimFromSource(vite?)`: still uses `runnerImport` when the installed Vite exports it. Otherwise it uses `createServer` (`configFile: false`, `appType: "custom"`, middleware mode, no HMR or websocket), then `ssrLoadModule` on `packages/sim/src/index.ts`, and closes the server. The export and its no-argument call are unchanged.
- Note: Vite 8.3.0 and 8.3.4 still export `runnerImport`, so on this machine the old path was not broken. The fallback covers an install with an older Vite.
- Tests: new `server/simload.test.mjs` (both paths give the same sim exports; a shared hold loaded through the fallback can train and build; a solo id on the fallback path gets no hold and loads no sim). The 13 existing server test files that call `loadSimFromSource` are unchanged and pass. `npm test`: 20 server files, 147 server tests. Run: `npm test`.

## 2026-10-09 — Server checks in npm test (wave/server-check)

- Test command only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, Second Dawn, Pull save, and guest ids are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app, sim, or server code change.
- `package.json`: `test` now ends with `npm run test:server`; new script `test:server` = `node server/test.mjs`.
- `server/test.mjs` (new): finds every `server/*.test.mjs`, prints the file names, and runs them in one `node --test --test-reporter=spec` call; exits with node's status, so a failing server test fails `npm test`. Exits 1 if no server test file is found.
- Tests: no test changed or skipped. `npm test` now also runs all 19 server test files (144 tests), including clock, save gate, key, cap, guest id, hold write, and `write.test.mjs` "a solo load does not join". Run: `npm test`.

## 2026-10-09 — Guest ids never repeat (wave/guest-id)

- Guest sign-in only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, Second Dawn, Pull save, and Discord login are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app or sim change.
- `server/guestid.mjs` (new): `newGuestId` is `guest_` + 16 random bytes in hex; `claimGuestId(isTaken)` refuses an id already issued and draws again up to `GUEST_ID_TRIES` (3) times, else returns null.
- `server/index.mjs` `POST /guest`: an id counts as taken if it is in `users.json` or has a `saves/<id>.json`. If no free id is found it answers 503 `GUEST_ID_TAKEN` and writes nothing. Before, a 3-byte id that repeated wrote over the old account and handed its save to the new guest.
- Tests: new `server/guestid.test.mjs` (50,000 new guest ids are unique; a repeated id is refused and a repeat draw is thrown away; the module names no combat rule and no shared save; live server: new guests do not take the old short ids, start with no cloud save, and do not change old accounts; an old guest token still loads its own save and not another guest's; one new guest's save is not another's). Pull save and solo-load checks stay in `pullCloud.test.ts` and `settleOnLoad.test.ts`. Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs server/guestid.test.mjs`.

## 2026-10-09 — Pull save waits for reload (wave/pull-hold)

- Pull save only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, the empty-list reload, and Second Dawn are unchanged. No rule copied into `server/`; no client state accepted as a realm. No server change.
- `packages/app/src/save/indexedDb.ts`: a second key `pulled` beside `autosave` (`savePulledToIndexedDb`, `loadPulledFromIndexedDb`, `clearPulledFromIndexedDb`).
- `packages/app/src/game/pullCloud.ts` (new): `pullCloudCopy` fetches, parses, then writes only the `pulled` slot; `startSave` promotes a pulled copy to the autosave once on load, else reads the autosave.
- `packages/app/src/game/useGameEngine.ts`: startup reads `startSave()` instead of `loadFromIndexedDb()`. `packages/app/src/CloudPanel.tsx`: Pull save and the conflict "Load cloud" write the `pulled` slot, never the autosave.
- Tests: `packages/app/src/game/pullCloud.test.ts` (pull stores the cloud copy and the on-screen tick, stores and buildings and the autosave are unchanged until load; a failed or garbled pull leaves the local save unchanged; a pulled crown loads solo and joins no hold; Second Dawn on a pulled crown still clears unfinished jobs). Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs`.

## 2026-10-09 — Second Dawn clears unfinished jobs (wave/dawn-clear)

- Second Dawn only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, the hold write, and the empty-list reload are unchanged. No rule copied into `server/`; no client state accepted as a realm.
- `packages/sim/src/actions/prestige.ts`: `tryAscend` calls new `clearRunJobs`, which drops player training, all heal jobs and `wounded_player`, all upgrade jobs, player marches and gathers, and garrisons on player-held provinces. Rival / NPC entries are kept. Permanent progress and the once-per-crown first-dawn gift are unchanged.
- `packages/app/src/hud/DawnCard.tsx`: no Ascend button for a shared realm (`sharedRealmId`); one line says unfinished training, treating, upgrades and marches end at the dawn.
- Tests: `packages/sim/src/actions/prestige.test.ts` (a pending train, heal, upgrade, march, gather and garrison end with the dawn and no troops land over the next 2,000 ticks; an upgrade queued on the dawn farm does not finish on the next crown's farm; a second ascend clears jobs and does not grant the gift again; an ascended empty army stays empty on reload; rival training is kept). `packages/app/src/game/settleOnLoad.test.ts` (an ascended crown still loads solo and joins no hold). Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs`.

## 2026-10-09 — A reload keeps an empty army (wave/reload-empty)

- Reload only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, Repair, and the hold write are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app change.
- `packages/sim/src/save/serialize.ts`: `ensureWorldStubs` runs the old-save fill only when `units` / `citizens` are missing from the save. The rival's migrated militia and NPC starting troops need `units` missing; `seedCitizensFromBuildings` needs `citizens` missing. An empty army or worker list loads empty.
- `packages/sim/src/content/world.ts`: `seedWorldActors(state, { fillUnits })` gives starting troops to a realm it adds now, or to every troop-less realm when `fillUnits` is set; an existing realm with no units stays empty.
- Tests: `packages/sim/src/save/serialize.test.ts` (a saved empty army stays empty; a saved empty worker list stays empty beside a finished farm; a fresh starter game gains no farm worker over repeated reloads; a save that omits units and citizens still loads and gets the old fill). New `server/reload.test.mjs` (a fresh hold restart adds no farm worker while its lumber camp is building; a hold's empty army and worker list survive a restart). Failed-write and solo-load checks stay in `server/write.test.mjs`. Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs server/write.test.mjs server/reload.test.mjs`.

## 2026-10-09 — Hold writes before it spends (wave/hold-write)

- Hold save only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, the catch-up match, and Repair are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app change.
- `server/hold.mjs`: new `commit(realmId, hold, act)`. A hold intent (train, build, cottage, lumber, stamp) and the first-join key claim run on a copy of the hold (state via the sim's `serializeState` / `deserializeState`, plus pending and key hash). The copy is written through the hold store, then published as the live hold with a new `TickEngine`. A failed write -> 503 `NOT_SAVED`; the live hold, its stores, and its kept file are unchanged, so a retry spends once. A refusal throws before the write and writes nothing.
- `keep()`: a settled-ticks write that fails is skipped and retried on the next read; a forced write (a hold leaving memory) still throws.
- Tests: new `server/write.test.mjs` (a failed write leaves militia, training, farms, cottages, lumber camps, pending, stores, and the kept file unchanged; after the disk recovers the same intents spend once, matching a server whose disk never failed; a refusal spends and writes nothing; a written hold survives a restart and the next keyed join sees the new stores; a failed first join leaves no key and the id joins again; a wrong hold key does not spend or write; Repair still does not finish the hold's cottage under construction; a solo load does not join). Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs server/write.test.mjs`.

## 2026-10-09 — Repair only fixes damage (wave/repair-scar)

- Repair only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, the hold caps, the crash guard, and the catch-up match are unchanged. No rule copied into `server/`; no client state accepted as a realm. No Repair button on the shared hold.
- `packages/sim/src/systems/ward.ts`: new `isScarred(state, b)` and `markScarred(state, id)`, backed by `flags.scar_json` (building ids). `listScarred` returns only marked buildings still on a timer; `tryRepair` refuses anything not marked (a building under construction, including the starter lumber camp), so it no longer finishes a build early. A repair spends 8 stone, clears the timer and the mark, and logs `type: "repair"` with `payload.buildingId` in `inputLog`. It does not re-run completion. `isScarred` is exported from `@second-crown/sim`.
- `packages/sim/src/systems/march.ts`: `damageHoldBuilding` marks the building it knocks down.
- App: `hud/WorkCard.tsx` drops its id/timer `isScarred` guess; `tabs/KingdomTab.tsx` uses the sim's `isScarred(state, b)`.
- Tests: new `packages/sim/src/systems/repair.test.ts` (the starter lumber camp is not scarred, Repair refuses it and it finishes at tick 30; a newly placed farm is not scarred, Repair does not complete it, and it finishes on its timer; a damaged farm repairs for 8 stone, is logged, keeps its level and citizens, and cannot be repaired twice; Repair needs 8 stone; a 3,000-tick catch-up with a scar matches ordinary ticks). Catch-up match and solo-load checks stay in `settleMatch.test.ts` and `settleOnLoad.test.ts`. Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs`.

## 2026-10-08 — Catch-up matches ticks (wave/settle-match)

- Offline catch-up only. `applyOfflineProgress` and the 30-day cap are unchanged; no solo save is marked shared; hold keys, the login nonce, the hold caps, and the crash guard are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app change.
- `packages/sim/src/core/tickEngine.ts`: `settleTicks` now ends like the same number of ordinary ticks when food is starving the host or a store is full. A batch stops before any store would clip at its cap or food would run short of upkeep (`safeTicks`), and those ticks run one at a time (`fineTick`). A store that held still, or ended full, on the last fine tick is pinned through the batch; with food pinned and the roster still, unit counts are kept too. Both solo catch-up and the shared hold use this path.
- `packages/sim/src/systems/economy.ts`: new `economyGain(state, ticks, tithe = true)`, the totals `advanceAnalytic` adds, read-only.
- Tests: new `packages/sim/src/core/settleMatch.test.ts` (20 starving ticks and one 20-tick batch end with the same militia; 2,000 starving ticks match; a full-store batch matches tick-by-tick stores; a store filling partway through 5,000 ticks matches; a 50-tick catch-up with room in every store is the same single analytic step as before; the 30-day cap is unchanged and a day from full stores ends full). Wrong-key and solo-load checks stay in `server/key.test.mjs` and `settleOnLoad.test.ts`. Run: `npm test` and `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs`.

## 2026-10-08 — Crash guard (wave/realtime-guard)

- Crash guard only. No solo save is marked shared; `applyOfflineProgress`, hold keys, the login nonce, and the hold and guest caps are unchanged. No rule copied into `server/`; no client state accepted as a realm. No app change.
- New `server/guard.mjs`: `safeDecode(s)` returns null for a bad percent-escape; `guardRoute(route, log)` wraps an async `(req, res)` route so a throw or rejection is logged and answered 500 `ROUTE_FAILED` (or a half-sent answer is destroyed), never an unhandled rejection.
- `server/index.mjs`: the HTTP handler is wrapped in `guardRoute`. `GET /profile/:id` and static files use `safeDecode`; a bad escape -> 400 `BAD_ADDRESS`. The static decode now runs before the dist check, so it answers 400 even with no build. An unparseable request URL -> 400.
- Tests: new `server/guard.test.mjs` (bad escapes decode to null; a rejecting, throwing, or half-sent route is answered and no unhandled rejection is seen, and the server still answers after; a tick read creates no clock; a wrong hold key does not spend; a foreign sign-in link is ignored; a solo load does not join and no save is marked shared; live server: four bad escapes answer 400, the process stays up, `/health`, the page, a tick read, a guest, a profile, a keyed hold join, a wrong-key join (403), and a solo save PUT/GET all still work). Run: `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs server/guard.test.mjs`.

## 2026-10-08 — Hold-table cap (wave/realtime-cap)

- Hold-table cap only. No solo save is marked shared; `applyOfflineProgress`, hold keys, and the login nonce are unchanged. No rule copied into `server/`; no client state accepted as a realm.
- `server/realmclock.mjs`: new `peek(id)` (running tick, 0 when none, null for a bad id; never creates) and `drop(id)`. `GET /realm/:id/tick` uses `peek`, so a public tick read creates no clock. Holds still start clocks through `tick(id)`, which only runs after a key check or a first join.
- New `server/cap.mjs`: `createAddressCap({ max, windowMs })`, a fixed one-day window per address (at most 10,000 addresses tracked; when full and none expired, a new address is refused). `MAX_GUESTS_PER_ADDRESS` = 10, `MAX_NEW_HOLDS_PER_ADDRESS` = 3. `POST /guest` over the cap -> 429 `GUEST_CAP`. A first keyless join of an unused id over the cap -> 429 `HOLD_CAP`; a claim of a pre-key hold file and every keyed open are not counted.
- `server/hold.mjs`: `createHolds` takes `maxHolds`, `idleMs` (`HOLD_IDLE_MS`, 15 min), `onDrop`. Every touch stamps `usedAt`. When full, `dropIdle()` settles the longest-idle hold to its clock, force-writes it, removes it and its clock from memory, and calls `onDrop`; with no idle hold or no store, a new hold is 503 `FULL`. `server/join.mjs` uses the same drop when its joined set is full and forgets the dropped id's `joined` entry and cached key hash, so the next open reads the hash from the file. `join(body, key, session, address)` gains the address.
- `server/index.mjs`: `clientAddress(req)` = socket address; guest cap and hold cap wired.
- App: `net/hold.ts` shows the server's hold-cap reason on 429; `createGuest` / `CloudPanel.tsx` show the guest-cap reason.
- Tests: new `server/cap.test.mjs` (a tick read for an unknown id creates no clock and does not block a later join; address cap per address and per day; after the hold cap a further create is refused and an existing keyed hold still opens; a full table with nothing idle refuses a new hold and still opens a joined one; dropping an idle hold keeps its save, the same key reopens it with its clock caught up, a different id cannot read it, a wrong key does not spend; no drop without a store; a foreign sign-in link is still ignored; a solo load does not join; live server: guest and hold caps refuse, the refused guest is not written, a tick read gives 0, a keyed hold still opens). `key.test.mjs` source check updated for the address argument. `net/hold.test.ts` adds the hold-cap reason. Run: `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/cap.test.mjs`.

## 2026-10-05 — Login nonce (wave/realtime-nonce)

- Login nonce only. No solo save is marked shared; `applyOfflineProgress`, hold keys, and the join path are unchanged. No rule copied into `server/`; no client state accepted as a realm.
- App: new `packages/app/src/net/login.ts`. `startLogin()` makes a 24-byte random nonce (base64url) in `sessionStorage`; `takeLogin(nonce)` returns true only for that nonce and removes it, match or not. `createGuest` starts a nonce before `POST /guest` and takes it before saving the session. `discordLoginUrl()` is replaced by `startDiscordLogin()` → `/auth/discord?state=<nonce>`. `absorbHashSession()` now returns `"none" | "signed-in" | "refused"`; a `cloud_token` hash without this browser's nonce is refused, the hash is cleared, and the session is not replaced. `CloudPanel.tsx` shows "Ignored a sign-in link this browser did not start."
- Server: new `server/nonce.mjs`. `GET /auth/discord` needs a `state` nonce (400 without), sets it in an HttpOnly, SameSite=Lax cookie on `/auth/discord` (10 minutes) and passes it to Discord as `state`. `GET /auth/discord/callback` refuses (400) a `state` that does not equal that cookie (constant-time compare) and clears the cookie on every callback. The redirect hash adds `cloud_nonce`.
- Tests: new `server/nonce.test.mjs` (pattern mirrors the client; matching state accepted; someone else's state or no stored nonce refused; a used nonce refused after the clear; cookie flags; hash carries the nonce; index wires both routes; a hold join still needs the hold key; a solo load does not join). New `packages/app/src/net/login.test.ts` (a foreign token in the URL does not replace the session and does not upload; a made-up nonce refused; a used nonce refused; a Discord login this browser started signs in; guest signs in; only the newest nonce counts; a solo load does not join and a join still sends `X-Hold-Key`). Run: `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/nonce.test.mjs`.

## 2026-10-04 — Shared hold key (wave/realtime-key)

- Hold key only. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `applyOfflineProgress` is unchanged. No rule copied into `server/`; no client state accepted as the realm.
- `server/join.mjs`: the first successful `POST /join` of an id makes the hold and returns `{ ...view, key }` once. The key is 96 random bits (`crypto.randomBytes(12)`, base64url, 16 characters). Later joins, `GET /realm/join-*/hold`, and every intent must send it in the `X-Hold-Key` header, signed in. Missing or wrong key → 403 `BAD_KEY`, the same for a hold that does not exist; checked before the sim is loaded or anything is spent or made. A keyless join on an id that has a key is refused, so it never makes a second hold. 5 wrong or missing keys from one session (account id) → 429 `TOO_MANY_TRIES` on later key tries from that session (memory only; a restart clears it). Two first joins at once: one gets the key, the other 403.
- `server/hold.mjs` / `server/keep.mjs`: the hold carries `keyHash` (SHA-256 of the key) and the hold file stores it; the key itself is never written. `keyHashOf(id)` reads it without loading the sim; `claim(id, hash)` sets it once. After a restart the same key opens the hold (a keyed read works without a join first) and a wrong key does not. A hold file with no `keyHash` (kept before this branch) is claimed by the next join.
- `server/index.mjs`: routes `/join`, `/realm/:id/hold`, `/realm/:id/intent` through the key gate; CORS allows `X-Hold-Key`. Owner-marked realms are not keyed.
- App: `net/hold.ts` sends `X-Hold-Key` on join, read, and intents (never in a body); `joinRealm(code, key?)` returns the key once; 403/429 read as plain reasons. `JoinHoldCard.tsx`: **Hold key** field next to the realm id (blank makes a new hold), the new key shown once with **Copy key** and a hint to send it with the id. Leave still returns to the solo crown; the key lives only in the card's state, never the local save.
- Tests: new `server/key.test.mjs` (first join returns a key; a different id has a different key; a second join without the key is rejected and makes no second hold; with the key it sees the same stores; an intent with a wrong or missing key does not spend; a wrong key answers the same for a hold that does not exist; a guesser is locked out after 5; after the in-memory hold is dropped the same key opens it and a wrong key does not, and the file holds only the hash; concurrent first joins; a pre-key hold is claimed; no client state; a solo load does not join; index routes through the gate). Older server tests join through `server/testkeys.mjs`, a friend who keeps the key. `net/hold.test.ts` adds key header and refusal cases. Run: `node --test server/clock.test.mjs server/savegate.test.mjs server/key.test.mjs server/keep.test.mjs server/realmclock.test.mjs server/hold.test.mjs server/join.test.mjs server/play.test.mjs server/build.test.mjs server/cottage.test.mjs server/lumber.test.mjs`.

## 2026-10-04 — Shared hold: Build lumber camp (wave/realtime-lumber)

- Still opt-in. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `applyOfflineProgress` is unchanged. No rule copied into `server/`; no client state accepted as the realm.
- `server/hold.mjs`: new intent, exactly `{ "type": "lumber" }` (one lumber camp). Same path as Build farm and Build cottage, now one `BUILDS` table: first tile where `sim.canPlaceType(state, "lumber_camp", x, y)` is true, then `sim.tryBuild(state, { typeId: "lumber_camp", x, y })`, the same call a solo lumber camp makes. No tile or no free work plot → 409 `NO_LUMBER_TILE`; cannot pay → 409 `CANNOT_LUMBER`; nothing is spent in either case. Any extra key is 400. The view adds `lumberCamps` (player lumber camps, finished or building; the starter camp counts). Written through the hold store after the intent, so it survives a restart. Train, Build farm, Build cottage, and Stamp unchanged.
- App: `net/hold.ts` `HoldView` gains `lumberCamps` (missing reads as zero); new `sendLumber(realmId)`. `JoinHoldCard.tsx` adds a **Build lumber camp** button next to Build farm and **Lumber camps** beside the numbers. Leave unchanged; nothing is written to the local save.
- Tests: new `server/lumber.test.mjs` (starter camp shows; a camp on one id shows on the other; an unaffordable camp is rejected and does not spend; a fresh hold with no free work plot is rejected and does not spend; a camp built before a restart is there after the in-memory hold is dropped; a different id does not see it; extra keys refused; train, cottage, and farm still work; a solo load does not join; source calls `sim.tryBuild` and copies no rules). `net/hold.test.ts` (lumber sends only `{ type: "lumber" }`; 409 reason shown; old view reads zero). `settleOnLoad.test.ts` fixtures gain `lumberCamps`. Run: `node --test server/clock.test.mjs server/savegate.test.mjs server/keep.test.mjs server/realmclock.test.mjs server/hold.test.mjs server/join.test.mjs server/play.test.mjs server/build.test.mjs server/cottage.test.mjs server/lumber.test.mjs`.

## 2026-10-04 — Shared hold survives a restart (wave/realtime-keep)

- Only the shared hold is kept. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `applyOfflineProgress` is unchanged and not called. No rule copied into `server/`; no client state accepted as the realm.
- New `server/keep.mjs`: `createHoldStore(dir)` writes one file per realm id, `<SAVES>/<realmId>.json` (joined ids are `join-<id>`, never an account id), whole through a temp file. The record is `{ kind: "shared-hold", realmId, savedAt, pending, state }`, `state` being the sim's own `serializeState` text. A file whose `realmId` is not the asked id is not loaded. `downTicks(savedAt, now)` = real ticks since the write, capped at `MAX_OFFLINE_MS` (30 days, mirrored from `packages/shared`, drift-tested), the same cap as solo offline catch-up.
- `server/hold.mjs`: `createHolds` takes an optional `store` and `now`. A hold is written after a train, farm, cottage, or stamp intent, and after settled ticks (at most every `SETTLE_SAVE_MS`, 5 s). On first touch after a restart it loads that id's kept hold through `sim.deserializeState` instead of a new game, and puts the Phase 1 clock back at the kept tick plus the down time (`realmclock.mjs` `resume`). The sim settles the gap through `TickEngine` on the next read.
- `server/index.mjs`: the join table gets `store: createHoldStore(SAVES)`.
- App: no new button. `JoinHoldCard.tsx` copy now says a joined hold survives a server restart and the solo crown is not kept with it. Leave unchanged; nothing is written to the local save.
- Tests: new `server/keep.test.mjs` (a cottage survives dropping the in-memory hold; farms, cottages, and militia come back; the clock counts the down time; the cap; a different id starts empty; a copied file under another id is not loaded; a solo load does not read or write the hold file; settled ticks throttled, intents written at once; index uses the save folder and never marks a solo save shared). `realmclock.test.mjs` adds `resume`. Run: `node --test server/clock.test.mjs server/savegate.test.mjs server/keep.test.mjs server/realmclock.test.mjs server/hold.test.mjs server/join.test.mjs server/play.test.mjs server/build.test.mjs server/cottage.test.mjs`.

## 2026-10-04 — Shared hold: Build cottage (wave/realtime-cottage)

- Still opt-in. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `applyOfflineProgress` is unchanged. No rule copied into `server/`; no client state accepted.
- `server/hold.mjs`: new intent, exactly `{ "type": "cottage" }` (one cottage). Same path as Build farm, now shared as `freeTile(hold, typeId)`: first tile where `sim.canPlaceType(state, "cottage", x, y)` is true, then `sim.tryBuild(state, { typeId: "cottage", x, y })`, the same call a solo cottage makes. No tile → 409 `NO_COTTAGE_TILE`; cannot pay → 409 `CANNOT_COTTAGE`; nothing is spent in either case. Any extra key is 400. When the sim finishes the cottage its work-plot cap rises, so a farm that was refused as no tile can land. The view adds `cottages` (player cottages, finished or building). Train, Build farm, and Stamp unchanged.
- App: `net/hold.ts` `HoldView` gains `cottages` (missing reads as zero); new `sendCottage(realmId)`. `JoinHoldCard.tsx` adds a **Build cottage** button next to Build farm and **Cottages** beside the numbers. Leave unchanged; nothing is written to the local save.
- Tests: new `server/cottage.test.mjs` (fresh hold has none; a cottage on one id shows on the other; an unaffordable cottage is rejected and does not spend; after a cottage finishes a farm refused for no free tile lands, and not while it is still scaffolding; a different id does not see it; extra keys refused; train and farm still work; a solo load does not join; source calls `sim.tryBuild` and copies no rules). `net/hold.test.ts` (cottage sends only `{ type: "cottage" }`; 409 reason shown; old view reads zero cottages). `settleOnLoad.test.ts` fixtures gain `cottages`.

## 2026-10-04 — Shared hold: Build farm (wave/realtime-build)

- Still opt-in. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `applyOfflineProgress` is unchanged. No rule copied into `server/`; no client state accepted.
- `server/hold.mjs`: new intent, exactly `{ "type": "build" }` (one farm). The server scans tiles row by row and takes the first where `sim.canPlaceType(state, "farm", x, y)` is true, then calls `sim.tryBuild(state, { typeId: "farm", x, y })`, the same call a solo build makes. No tile → 409 `NO_TILE`; sim refuses (cannot pay) → 409 `CANNOT_BUILD`; nothing is spent in either case. Any extra key (type, tile, state) is 400. The view adds `farms` (player farms, finished or building). Train and Stamp unchanged.
- A fresh hold has both starter work plots in use (cap 2), like a solo new game, so a farm build is refused as no tile until the hold has a cottage or keep. There is no intent for those yet.
- App: `net/hold.ts` `HoldView` gains `farms` (missing reads as zero); new `sendBuild(realmId)`. `JoinHoldCard.tsx` adds a **Build farm** button next to Train militia and **Farms** beside the five numbers. Leave unchanged; nothing is written to the local save.
- Tests: new `server/build.test.mjs` (starter farm shows; a build on one id shows on the other; an unaffordable build is rejected and does not spend; no free tile is rejected and does not spend; a different id does not see the farm; extra keys refused; train still works; a solo load does not join; source calls `sim.tryBuild`/`sim.canPlaceType` and copies no rules). Success cases seed one finished cottage in test setup only. `hold.test.mjs` refused-body list now uses `{ type: "build", typeId: "keep" }`. `net/hold.test.ts` (build sends only `{ type: "build" }`; 409 reason shown). `settleOnLoad.test.ts` fixtures gain `farms`.

## 2026-10-04 — Playable shared hold: stores and Train militia (wave/realtime-play)

- Still opt-in. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `applyOfflineProgress` is unchanged. No rule copied into `server/`.
- `server/hold.mjs`: a new hold is `createGameState({ seed: seedForRealm(id), now: 0, withStarterBuildings: true })`, the same new game a solo player gets, never a client state. Each read still settles to the Phase 1 clock through `TickEngine`. The view adds `stores` (`food`, `wood`, `stone`, `gold`, the sim's decimal strings), `militia` (trained player militia) and `training` (militia still queued).
- New intent, exactly `{ "type": "train" }`: one militia through the sim's `tryTrain` at the settled tick. If the sim refuses (cannot pay, or queue full) the server answers 409 `CANNOT_TRAIN` and nothing changes. Any extra key (unit, count, state) is 400. Stamps work as before.
- App: `net/hold.ts` `HoldView` gains `stores`, `militia`, `training` (missing fields read as zero); new `sendTrain(realmId)`; a refused intent surfaces the server's reason. `JoinHoldCard.tsx` shows Food / Wood / Stone / Gold / Militia and a **Train militia** button. Stamp and Leave unchanged; nothing is written to the local save.
- Tests: new `server/play.test.mjs` (fresh new-game stores; two readers on one id see the same stores; a train on one id shows on the other, then becomes a militia; an unaffordable train is rejected with no change; a different id does not see the militia; extra keys refused; a solo load does not join; source calls `sim.tryTrain` and copies no rules). `net/hold.test.ts` (train sends only `{ type: "train" }`; 409 reason shown; old view reads as zeros). `settleOnLoad.test.ts` updated for the new view shape.

## 2026-10-04 — Join a shared hold by realm id (wave/realtime-join)

- Opt-in only. No solo save is marked shared; `SHARED_SAVES` and `SHARED_REALMS` stay empty; `sharedRealmId` still returns null; `applyOfflineProgress` for a solo crown is unchanged.
- New `server/join.mjs`: `createJoinableHolds({ clocks, isShared, loadSim })` wraps the Phase 3 `createHolds` and adds `join(body)`. Body must be exactly `{ "realm": "<id>" }`; the id is trimmed and lowercased and must match `[a-z0-9-]{1,24}`. The hold lives under `join-<id>` (memory only, max 100). A blank or bad id, a full save, or any extra key is refused (400) and loads no sim. No rule copied into `server/`.
- `server/index.mjs`: new route `POST /join` (sign-in required, 1 KB body) returns the hold view. A joined hold then answers the existing `GET /realm/join-<id>/hold` and `POST /realm/join-<id>/intent`.
- App: `joinRealm(code)` and `cleanJoinCode` in `packages/app/src/net/hold.ts` (blank id sends nothing). New `packages/app/src/JoinHoldCard.tsx` in the Cloud panel: type an id, **Join hold**, see the tick and stamps (polled every second), **Stamp**, **Leave**. It never loads or saves the solo crown; Leave returns to it unchanged.
- Tests: new `server/join.test.mjs` (two joins on one id see the same tick and stamp; a different id does not; blank id does not join; full state refused; solo ids never shared by a join; source copies no rules). `net/hold.test.ts` (join sends only the id; blank does not fetch). `settleOnLoad.test.ts` (a solo load still uses the local save and does not join).

## 2026-10-04 — Real-time shared hold, Phase 3 (wave/realtime-hold)

- Rule change, owner approved: ADR-011 in `docs/DECISIONS.md` and new INVARIANTS §17. A shared hold may run `packages/sim` on the server; solo play does not. `AGENTS.md` non-negotiables updated to match. Committed before the code.
- Sim: new `packages/sim/src/actions/stamp.ts`, `tryStamp(state, by)` (one `stamp` record in the input log at the current tick, nothing else changes) and `listStamps(state)`. Exported from the sim index.
- New `server/hold.mjs`: `createHolds({ clocks, isShared, loadSim })`. In memory, one hold per shared realm id (max 100). Loads the sim as-is with Vite `runnerImport` of `packages/sim/src/index.ts`, only on the first touch of a shared hold. Tick comes from the Phase 1 realm clock. Accepts one intent, exactly `{ "type": "stamp" }`; anything else, a full save included, is refused (400). Pending intents go in on the next tick boundary through `tryStamp`, then `TickEngine.settleTicks` runs to the clock tick. Never reads or writes a solo save; no rule copied into `server/`.
- `server/index.mjs`: `SHARED_REALMS` (empty `Set`), `GET /realm/:id/hold` and `POST /realm/:id/intent` (auth required, 1 KB body). Both return 404 `not a shared realm` for every realm today, so the live server never loads the sim.
- App: new `packages/app/src/net/hold.ts` (`readHold`, `sendStamp`). `settleOnLoad` joins the hold (`joinHold`) only for a shared realm; solo never calls it. `sharedRealmId` still returns null. Solo catch-up and the local save unchanged. No UI.
- Live game unchanged: no realm is shared.
- Tests: `server/hold.test.mjs` (two readers same tick; a stamp from one is visible to the other after the next tick boundary; full client state refused; unshared realm gets no hold and loads no sim; live server shares nothing; hold source copies no rules and touches no saves); `packages/sim/src/actions/stamp.test.ts`; `packages/app/src/net/hold.test.ts`; `settleOnLoad.test.ts` (solo never joins a hold).

## 2026-10-04 — Real-time save, Phase 2 (wave/realtime-save)

- `server/savegate.mjs`: `gateSave(raw, prev, elapsedMs, replace, shared)`. With `shared`, every upload is refused with 409 `Shared realm: the server copy wins.` (`SHARED_REALM`, `conflict: true`), with or without `replace=1`, even with no server copy yet. The `PUT /save` handler already returns the server save on a conflict.
- `server/index.mjs`: `SHARED_SAVES` (empty `Set` of account ids) feeds that flag. No realm is shared. No sim on the server; no shared hold.
- App: new `packages/app/src/game/loadSaved.ts`. On autosave load, a shared realm pulls the server save (`pullSave`), loads it instead of the local copy, and writes it over the IndexedDB cache; server unreachable → the cache is shown. Solo returns the local state object untouched, then `settleOnLoad` / `applyOfflineProgress` as before.
- Live game unchanged: `sharedRealmId` still returns null and `SHARED_SAVES` is empty.
- Tests: `server/savegate.test.mjs` (tampered, replace, solo-valid and first uploads all refused on a shared realm; solo default unchanged); `packages/app/src/game/loadSaved.test.ts` (shared reload returns the server save after a local edit and rewrites the cache; solo reload returns the local save with no server read; server down shows the cache).

## 2026-10-04 — Real-time wire, Phase 1 (wave/realtime-wire)

- New `server/realmclock.mjs`: `createRealmClocks(now)`, one `createClock` per realm id, kept in memory. First ask starts that realm's clock at 0; later asks never restart it. Bad ids (not `[a-zA-Z0-9_-]{1,64}`) and a full table (10,000 clocks) return null.
- New route `GET /realm/:id/tick` → `{ realmId, tick }`, 400 `bad realm` on a bad id. No auth, no save read or write, no sim on the server.
- App: `packages/app/src/net/realmClock.ts` (`fetchRealmTick`) and `packages/app/src/game/settleOnLoad.ts`. On autosave load, a shared realm reads the server tick and skips offline catch-up; a solo realm runs `applyOfflineProgress` as before. `sharedRealmId` returns null, so no realm is shared and the live game is unchanged. Solo tick loop and file import untouched.
- Root `npm test` now also runs `packages/app` vitest (new `test` script and `vitest.config.ts` in the app).
- Tests: `server/realmclock.test.mjs` (first ask 0, +250 ms → 2, no restart, separate ids, bad ids); `packages/app/src/game/settleOnLoad.test.ts` (solo calls `applyOfflineProgress` and never fetches; shared reads the tick and skips catch-up).

## 2026-10-04 — Real-time clock, Phase 1 (wave/realtime-clock)

- New `server/clock.mjs`: `TICK_MS` (100 ms, from `TICKS_PER_SECOND`), `ticksBetween(startMs, nowMs)`, and `createClock(now)` with `start()` / `tick()`.
- Unstarted clock stays at 0; time going backward never gives a negative tick, and a started clock never counts down.
- No sim on the server, no save read or write. Not wired into `server/index.mjs`. Browser, offline catch-up, and live solo game unchanged.
- Tests: `server/clock.test.mjs` (0 ms → 0, 100 ms → 1, 250 ms → 2, unstarted, backward).

## 2026-10-04 — Real-time spec (wave/realtime-spec)

- Docs only. New `docs/REALTIME.md`: a three-phase plan (Clock, Save, Shared hold). Not started; no code or endpoints.
- `HANDOFF.md`, `ROADMAP.md`, `docs/obsidian/03 Roadmap.md`: the parked real-time item points at `docs/REALTIME.md`, still parked.
- `HANDOFF.md` rebase recipe now matches the owner's steps (`git checkout --theirs` on the four doc files, `git add`, `git rebase --continue`).

## 2026-10-04 — Docs current (wave/docs-current)

- Docs only. `HANDOFF.md` rewritten as one current handoff: all "Active wave (... not merged)" sections removed (those slices are live), culture/unit table, first-dawn gift, both owner folders, short rebase recipe.
- `ROADMAP.md` and `docs/obsidian/03 Roadmap.md` match the live set. People job counts and keep-gate cards dropped from near-term (shipped). Parked: another dawn gift, real-time spec (server clock, server save, shared hold).
- `USER-NOTES.md`: placeholder-icon lines for Ranger, Banner, Outrider, Warden, Lancer corrected.
- `AGENTS.md`: slice rule — the four doc files update in the same commit as any player-visible or sim change.

## 2026-10-04 — Gemini Culture Marches (bakeoff/gemini-culture-marches)

- **Render: dedicated march meeple silhouettes for Ranger, Banner, Outrider, Warden, Lancer (`packages/render/src/tokens.ts`, `packages/render/src/index.ts`, `packages/render/src/index.test.ts`)**:
  - **Unit Resolution (`primaryUnitTypeForMarch`)**: Marches consisting predominantly of `ranger`, `banner`, `outrider`, `warden`, or `lancer` now resolve directly to their specific unit type (with tier priority `lancer: 8, outrider: 7, ranger: 6, warden: 4, banner: 4`).
  - **Visual Gear Palettes (`unitPalette`)**: Defined dedicated configurations for `ranger` (hood, shortbow), `banner` (pennant), `outrider` (shortlance, mounted), `warden` (roundshield), and `lancer` (longlance, mounted).
  - **5 Dedicated Meeple Drawers**:
    - **Ranger** (`drawRangerMeeple`): Nimble runner stride, mist-blue cloak cowl (`0x475569`/`0x1e293b`) with pointed peak, shadowed face with keen cyan scout eye glint (`0x38bdf8`), back quiver, and hunting recurve short bow (`0xca8a04`) with taut string (`0xf8fafc`) and nocked bodkin arrow (`0xd4a359`/`0xffffff`).
    - **Banner** (`drawBannerMeeple`): Disciplined marching stride, glen-green cloak (`0x4d7c0f`/`0x365314`), granite kettle helm (`0x78716c`), tall upright spear shaft (`0x5c3818`) with steel leaf head (`0xffffff`), and small waving swallowtail pennant (`0xa3e635`/`0xfacc15`).
    - **Outrider** (`drawOutriderMeeple`): Fast galloping scout horse in dun/salt coat (`0x78716c`), salt-white mane and bridle, rider with billowing salt-grey cloak (`0xa8a29e`/`0x57534e`), and couched compact short lance (`0xd4a359`) with sharp steel tip (`0xf1f5f9`).
    - **Warden** (`drawWardenMeeple`): Heavy marsh guard stride, fen-reed cloak (`0x3f6212`/`0x1a2e05`) with bone toggle clasp (`0xfef08a`), conical iron kettle helm (`0x4b5563`), prominent round wicker-reed boss shield (`0x292524` rim, `0x65a30d` reed face, `0xd1d5db` iron boss), and sturdy marsh-wood thrusting spear (`0x5c3818`/`0xf8fafc`).
    - **Lancer** (`drawLancerMeeple`): Heavy mountain warhorse (`0x334155`) with galloping legs and steel chanfron forehead armor (`0xcbd5e1`), visored greathelm knight in billowing peak-white cloak (`0xf8fafc`/`0xffffff`) with silver mountain peak brooch, and exceptionally long tournament shock lance (`0x64748b`) with circular vamplate handguard disc (`0x94a3b8`) reaching `+facing * 18` with diamond-forged steel point (`0xffffff`).
  - **Board March Painting (`paintBoardMarches`)**: Dispatches player marches composed predominantly of any of these 5 units to their respective silhouette drawers.
  - **Legacy Preservation**: Militia, spearman, archer, cavalry, and older march meeples strictly preserved. Mist, Glen, Salt, Fen, and Peak keep silhouettes strictly preserved.
  - **Invariants**: Camera math, zoom, and tile click hit-testing untouched. Zero changes to `packages/sim`, `server`, `packages/app/src/tabs/*`, or `theme.css`.

## 2026-10-03 — Gemini Culture Keeps (bakeoff/gemini-culture-keeps)

- **Render: miniature keep silhouettes & isometric keeps for Mist, Glen, Salt, Fen, Peak (`packages/render/src/tokens.ts`, `packages/render/src/buildings.ts`, `packages/render/src/index.ts`, `packages/render/src/index.test.ts`)**:
  - **Dedicated Miniature Silhouettes (`drawMiniatureKeep`)**: On the board and world view, the player home keep renders the culture they picked:
    - **Mist**: Low reed roof (wide low-pitched reed thatch `0xca8a04`/`0x92400e`, sod ridge `0x4d7c0f`), low wet-stone walls (`cy - 7`), peat smoke wisp, and an ethereal drifting pale mist veil (`0xe2e8f0`/`0xf1f5f9`).
    - **Glen**: Stone quarry keep (cyclopean quarry plinth, rough-hewn granite blocks `0x78716c`/`0x57534e`, quarry courses) with a green turf slope (`0x4d7c0f`/`0x65a30d`/`0x365314`) hugging the southwest flank, and timber quarry crane with suspended stone block.
    - **Salt**: Timber yard keep (fortified squared timber log walls `0x854d0e`/`0x5c3818` with dovetail notches, stacked lumber logs flanking entry) with a steep grey salt-crusted shingle roof (`0xd6d3d1`/`0xa8a29e`, salt frost ridge `0xf1f5f9`).
    - **Fen**: Stilt cottage keep (heavy wooden pilings `0x292524` with cross-bracing, stilt cottage walls `0x6b7280`, mossy reed thatch `0x4d7c0f`) over a dark water pool (`0x090d16`/`0x0f172a` with animated ripples and wetland bulrushes), with warm amber lantern glowing over the dark water.
    - **Peak**: Tall white keep (soaring dressed limestone walls `0xf8fafc`/`0xcbd5e1` reaching `cy - 16`) crowned with an alpine sculpted snow cap (`0xffffff`/`0xe0f2fe`), crystalline icicles hanging from corbels (`0xbae6fd`), and high alpine mast.
  - **Isometric Hold Grid Keep (`drawIsometricBuilding`, `drawKeepPlayerCulture`)**: The hold keep on the isometric board also renders the full-fidelity cultural architecture matching these exact silhouettes.
  - **Western & Older Kits Preserved**: Cedar, sand, steppe, islands, and western keeps remain completely unchanged.
  - **Non-Negotiables**: Camera math, zoom, and tile click hit-testing untouched. Ranger, Banner, Outrider, Warden, and Lancer marches untouched. Zero changes to `packages/sim`, `server`, `packages/app/src/tabs/*`, or `theme.css`.

## 2026-10-03 — First-dawn stores (wave/dawn-stores)

- **Sim: first-dawn gift (`packages/sim/src/actions/prestige.ts`)**: the first Second Dawn now grants +1 militia, +20 food and +10 wood on the new crown. Once per save, tracked by `flags.dawn_gift`. Later ascends reset to the plain 25 food / 35 wood with no units.
- Tests in `packages/sim/src/actions/prestige.test.ts`: first dawn has the gift, second dawn does not repeat it, a refused ascend grants nothing.

## 2026-10-03 — Gemini 28px Lancer Chip on Lancer Card (bakeoff/gemini-lancer)

- **App HUD: 28px Lancer Chip on Lancer Card (`packages/app/src/hud/LancerChip.tsx`, `packages/app/src/hud/lancer-chip.css`, `packages/app/src/hud/UnitCard.tsx`, `packages/app/src/UnitIcon.tsx`, `packages/render/src/index.test.ts`)**:
  - **Living Lancer Chip (`LancerChip`)**: 28px iconic heavy shock cavalry chip for the Lancer card in the Army tab. Features mountain warhorse in charging gallop with steel chanfron armor, armored lancer knight in visored greathelm, heavy couched long lance with circular vamplate handguard disc and diamond-forged steel point with fluttering pennon, and a billowing peak-white cloak with alpine frost highlights and silver mountain peak brooch clasp.
  - **Living Reactive States**:
    - **Unlocked/Open** (`open = true`): Gleaming peak-white mantle highlights (`#f8fafc` / `#cbd5e1`), shining steel lance point, and subtle peak-frost silver aura drop-shadow (`rgba(226, 232, 240, 0.55)`).
    - **Locked** (`open = false`): Muted dusk tones (`grayscale(0.4)`, `opacity: 0.65`) indicating the lancer awaits Horse lore study.
  - **Card Integration**: Mounted directly on the Lancer card in `UnitCard.tsx` via `<LancerChip size={28} open={open} />`. Additionally, `UnitIcon.tsx`'s `case "lancer":` renders dedicated mountain warhorse, armored lancer knight, heavy long lance, and peak-white cloak art.
  - **Strictly Non-Blocking**: `pointer-events: none !important` on all pips, wrappers, and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/lancer-chip.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new unit stats.

## 2026-10-03 — Gemini 28px Warden Chip on Warden Card (bakeoff/gemini-warden)

- **App HUD: 28px Warden Chip on Warden Card (`packages/app/src/hud/WardenChip.tsx`, `packages/app/src/hud/warden-chip.css`, `packages/app/src/hud/UnitCard.tsx`, `packages/app/src/UnitIcon.tsx`, `packages/render/src/index.test.ts`)**:
  - **Living Warden Chip (`WardenChip`)**: 28px iconic unit chip for the Warden card in the Army tab. Features hold guard defender with sturdy short spear (marsh-wood shaft, leaf-shaped forged steel head, and golden reed bindings), wicker-reed woven round boss shield with reinforced iron rim on off-arm, layered fen-reed cloak with rush frills and carved bone toggle clasp, and conical iron kettle helm.
  - **Living Reactive States**:
    - **Unlocked/Open** (`open = true`): Radiant fen-reed moss green and golden reed tassels (`#65a30d` / `#84cc16` / `#eab308`), gleaming spear point, and subtle fen-reed aura drop-shadow (`rgba(101, 163, 13, 0.45)`).
    - **Locked** (`open = false`): Muted cold marsh dusk tones (`grayscale(0.4)`, `opacity: 0.65`) indicating the warden awaits Screening study.
  - **Card Integration**: Mounted directly on the Warden card in `UnitCard.tsx` via `<WardenChip size={28} open={open} />`. Additionally, `UnitIcon.tsx`'s `case "warden":` renders dedicated hold guard, short spear, round shield, and fen-reed cloak art.
  - **Strictly Non-Blocking**: `pointer-events: none !important` on all pips, wrappers, and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/warden-chip.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new unit stats.

## 2026-10-03 — Peak culture and lancer unit (wave/culture-unit-5)

- **Sim:** added the `peak` culture (`content/cultures.ts`). Once the player has a finished keep, `visionRange` in `systems/fog.ts` adds +1 through `keepVisionCultureBonus` (`systems/culture.ts`). It is a flat +1, not +1 per keep level. `NPC_CULTURE_IDS` is unchanged, so existing seeds don't shift.
- **Sim:** added the `lancer` unit (`content/units.ts`): knight cost, power 6, `trainTicks` 60. It is unlocked by the existing **Horse lore** study, the same one knights use, and gets the same stables discount in `trainCostMultiplier`. Knight is unchanged.
- Tests: `systems/cultureUnit5.test.ts`. No change to raid math, ascend, mist, ranger, glen, banner, salt, outrider, fen, warden, or existing costs.

## 2026-10-02 — Fen culture and warden unit (wave/culture-unit-4)

- **Sim:** added the `fen` culture (`content/cultures.ts`). Each finished cottage holds +1 citizen through `cottageCultureBonus` (`systems/culture.ts`), which `housingCap` in `systems/housing.ts` adds. Work plots are unchanged. `NPC_CULTURE_IDS` is unchanged, so existing seeds don't shift.
- **Sim:** added the `warden` unit (`content/units.ts`): skirmisher cost, power 3, `trainTicks` 30. It gets the same archery-range discount as skirmisher in `trainCostMultiplier`. New lectern study `screening` (180 ticks, food 20 / wood 12, barracks or academy, keepMin 0) unlocks it. Skirmisher is unchanged and still needs no study.
- Tests: `systems/cultureUnit4.test.ts`. No change to raid math, ascend, mist, ranger, glen, banner, salt, outrider, or existing costs.

## 2026-10-02 — Gemini 28px Outrider Chip on Outrider Card (bakeoff/gemini-outrider)

- **App HUD: 28px Outrider Chip on Outrider Card (`packages/app/src/hud/OutriderChip.tsx`, `packages/app/src/hud/outrider-chip.css`, `packages/app/src/hud/UnitCard.tsx`, `packages/app/src/UnitIcon.tsx`, `packages/render/src/index.test.ts`)**:
  - **Living Outrider Chip (`OutriderChip`)**: 28px iconic unit chip for the Outrider card in the Army tab. Features an agile scout horse in forward charging gallop with salt-frosted mane and flowing tail, short couched scout lance with forged leaf point and pennon, and a billowing salt-grey cloak with sea-mist highlights pinned by a salt-silver brooch clasp, with a conical iron scout helm.
  - **Living Reactive States**:
    - **Unlocked/Open** (`open = true`): Radiant salt-grey mantle highlights (`#cbd5e1` / `#94a3b8`), gleaming lance point, and subtle salt-silver aura drop-shadow (`rgba(148, 163, 184, 0.5)`).
    - **Locked** (`open = false`): Muted dusk tones (`grayscale(0.4)`, `opacity: 0.65`) indicating the outrider awaits Horse lore study.
  - **Card Integration**: Mounted directly on the Outrider card in `UnitCard.tsx` via `<OutriderChip size={28} open={open} />`. Additionally, `UnitIcon.tsx`'s `case "outrider":` renders dedicated scout steed, short couched lance, and salt-grey cloak art.
  - **Strictly Non-Blocking**: `pointer-events: none !important` on all pips, wrappers, and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/outrider-chip.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new unit stats.

## 2026-10-02 — Salt culture and outrider unit (wave/culture-unit-3)

- **Sim:** added the `salt` culture (`content/cultures.ts`). It gives each lumber camp a flat +1 wood per tick through `woodCultureBonus` (`systems/culture.ts`), which `rateFor` in `systems/economy.ts` adds. `NPC_CULTURE_IDS` is unchanged, so existing seeds don't shift.
- **Sim:** added the `outrider` unit (`content/units.ts`): cavalry cost and stats, power 5, `trainTicks` 50. `unitUnlocked("outrider")` waits on the existing `horse` study, same as cavalry. Cavalry is unchanged.
- Tests: `systems/cultureUnit3.test.ts`. No change to raid math, ascend, mist, ranger, glen, banner, or existing costs.

## 2026-10-02 — Gemini 28px Banner Chip on Banner Card (bakeoff/gemini-banner)

- **App HUD: 28px Banner Chip on Banner Card (`packages/app/src/hud/BannerChip.tsx`, `packages/app/src/hud/banner-chip.css`, `packages/app/src/hud/UnitCard.tsx`, `packages/app/src/UnitIcon.tsx`, `packages/render/src/index.test.ts`)**:
  - **Living Banner Chip (`BannerChip`)**: 28px iconic unit chip for the Banner card. Features tall ash wood spear, leaf-shaped forged steel spearhead, flying swallowtail heraldic pennant with scarlet stripe, billowing glen-green cloak fastened with a stone/bronze ring brooch clasp, iron kettle helm, and highland round targe shield.
  - **Living Reactive States**:
    - **Unlocked/Open** (`open = true`): Vibrant glen-green cloak (`#4d7c0f` / `#65a30d`), bright golden swallowtail pennant with scarlet stripe, and subtle glen-green drop-shadow aura.
    - **Locked** (`open = false`): Muted stony-glen dusk tones (`#475569` / `#52525b`) indicating the banner warrior is in drill preparation awaiting Drill study.
  - **Card Integration**: Mounted directly on the Banner card in `UnitCard.tsx` via `<BannerChip size={28} open={open} />`. Additionally, `UnitIcon.tsx`'s `case "banner":` renders dedicated spear, small pennant, and glen-green cloak art.
  - **Strictly Non-Blocking**: `pointer-events: none !important` on all pips, wrappers, and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/banner-chip.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new unit stats.

## 2026-10-02 — Glen culture and banner unit (wave/culture-unit-2)

- **Sim:** added the `glen` culture (`content/cultures.ts`). It gives each quarry a flat +1 stone per tick through `quarryCultureBonus` (`systems/culture.ts`), which `rateFor` in `systems/economy.ts` adds. `NPC_CULTURE_IDS` is unchanged, so existing seeds don't shift.
- **Sim:** added the `banner` unit (`content/units.ts`): spearman cost and stats, power 3, `trainTicks` 30. Added the `drill` study (`systems/research.ts`). `unitUnlocked("banner")` waits on it.
- Tests: `systems/cultureUnit2.test.ts`. No change to raid math, ascend, mist, ranger, or existing costs.

## 2026-10-02 — Gemini 28px Ranger Chip on Ranger Card (bakeoff/gemini-ranger)

- **App HUD: 28px Ranger Chip on Ranger Card (`packages/app/src/hud/RangerChip.tsx`, `packages/app/src/hud/ranger-chip.css`, `packages/app/src/hud/UnitCard.tsx`, `packages/app/src/UnitIcon.tsx`, `packages/render/src/index.test.ts`)**:
  - **Living Ranger Chip (`RangerChip`)**: 28px iconic unit chip for the Ranger card. Features cowl hood with peaked liripipe, shadowed face with keen gleaming eyes, recurve woodland composite longbow with taut string and nocked bodkin arrow, billowing mist-blue cloak with golden leaf brooch clasp, and swirling morning mist wisps.
  - **Living Reactive States**:
    - **Unlocked/Open** (`open = true`): Vibrant mist-blue cloak (`#0284c7` / `#38bdf8`), golden leaf brooch clasp, warm seasoned ash bow, and subtle mist-blue drop-shadow aura.
    - **Locked** (`open = false`): Muted dusk fog tones (`#475569` / `#64748b`) indicating the ranger is shrouded in cold morning mist awaiting Fieldcraft study.
  - **Card Integration**: Mounted directly on the Ranger card in `UnitCard.tsx` via `<RangerChip size={28} open={open} />`. Additionally, `UnitIcon.tsx`'s `case "ranger":` renders dedicated hood, bow, and mist-blue cloak art.
  - **Strictly Non-Blocking**: `pointer-events: none !important` on all pips, wrappers, and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/ranger-chip.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new unit stats.

## 2026-10-02 — Mist and ranger in the UI (wave/culture-unit-ui)

- **App:** `ArmyTab.tsx` gets a ranger lock note (Fieldcraft), the footnote names Fieldcraft, and the range discount line says archers/rangers.
- **App:** `UnitIcon.tsx` draws ranger with the archer bow art. Mist was already in `CulturePicker` from `CULTURES`.

## 2026-10-02 — Mist culture and ranger unit (wave/culture-unit)

- **Sim:** added the `mist` culture (`content/cultures.ts`). It gives each farm a flat +1 food per tick through `farmCultureBonus` (`systems/culture.ts`), which `rateFor` in `systems/economy.ts` adds. NPC seeding now draws from `NPC_CULTURE_IDS` (the original five), so existing seeds don't change.
- **Sim:** added the `ranger` unit (`content/units.ts`): archer cost, power 4, `trainTicks` 40. Added the `fieldcraft` study (`systems/research.ts`). `unitUnlocked("ranger")` waits on it. Ranger gets the archery range discount (`actions/train.ts`).
- Tests: `systems/cultureUnit.test.ts`. No change to raid math, ascend, or existing unit costs.
 
## 2026-10-02 — Gemini 28px Dawn Seal Pip on Second Dawn Card (bakeoff/gemini-dawn-seal)

- **App HUD: 28px Dawn Seal Pip on Second Dawn Card (`packages/app/src/hud/DawnSealPip.tsx`, `packages/app/src/hud/dawn-seal.css`, `packages/app/src/hud/DawnCard.tsx`, `packages/app/src/hud/dawn-card.css`, `packages/render/src/index.test.ts`)**:
  - **Living Dawn Seal Pip (`DawnSealPip`)**: 28px stamped royal solar wax seal celebrating the Second Dawn. Features dual hanging silk ribbons with swallowtails, scalloped poured wax pool, raised bezel ring, milled matrix rim, and stamped sigil of the rising sun above the horizon with celestial sunburst rays, crowned by the Second Crown crest and morning star glint.
  - **Living Reactive States**:
    - **Risen/Active** (`dawned = true` / `ach_ascend` completed): Rich molten gold wax (`#d97706`), bright golden bezel (`#f59e0b`), celestial white dawn sun (`#ffffff`), glowing morning rays (`#fef08a`), and radiant solar aura.
    - **Dormant** (`dawned = false` / "not yet"): Antique dusk slate/bronze seal (`#334155` / `#475569`) with cool pewter horizon and dormant sun awaiting ascension.
  - **Strictly Non-Blocking**: `pointer-events: none !important` on all pips, wrappers, and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/dawn-seal.css` and `packages/app/src/hud/dawn-card.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new actions.

## 2026-10-02 — Gemini Keep Room Living Pips (bakeoff/gemini-keep-rooms)

- **App HUD: Small Living Pips on Hall, Wall, and Yard Cards (Bed, Wall, Anvil) (`packages/app/src/hud/BedPip.tsx`, `packages/app/src/hud/AnvilPip.tsx`, `packages/app/src/hud/KeepRoomPip.tsx`, `packages/app/src/hud/keep-room-pips.css`, `packages/app/src/KeepInterior.tsx`, `packages/render/src/index.test.ts`)**:
  - **Living Bed Pip (`BedPip`)**: 16px medieval timber cot with carved oak posts, linen bolster pillow, and folded blanket. Features living reactive state: warm bedside candlelight flame when occupied or housing full (`pop >= cap`), red medic cross when wounded are resting on cots. Mounted on Hall room tab and Hall fact cards (Keep, People, Plots), and Yard Beds/Healing cards.
  - **Living Wall Pip (`WallPip`)**: 16px ashlar stone curtain wall with battlements, gatehouse arch with portcullis, and emerald green ring status jewel stud (warm amber when open). Mounted on Wall room tab and Wall fact cards (Walls, Ring, Gate).
  - **Living Anvil Pip (`AnvilPip`)**: 16px forged steel blacksmith anvil on iron-banded oak stump with conical bick, striking face, and hammer. Features living reactive state: cherry-red heated iron billet with radiant flying sparks when works are active. Mounted on Yard room tab and Yard Keep edge card.
  - **Unified Component (`KeepRoomPip`)**: Resolves room kind ("hall", "wall", "yard") or symbol ("bed", "wall", "anvil").
  - **Strictly Non-Blocking**: `pointer-events: none` on all pips and SVGs.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/keep-room-pips.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new rooms.

## 2026-10-01 — Keep room cards (wave/keep-rooms)

- **App HUD**: Keep interior Hall, Wall, and Yard rooms show their facts as `.sc-work-card` cards. Hall: Keep level, People, Plots (slot counts, same numbers as the keep header). Wall: Walls (HP, rim/total), Ring (closed/open), Gate (up + HP / down). Yard: Beds (wounded/beds, seconds per treat from `healTicks`), Healing (treating count + seconds left), Keep edge count. Wall and Yard work lists are read-only work cards. No new rooms, no heal math change. Styles only in `keep-room.css`; `theme.css`, `packages/sim`, `server` untouched. Files: `packages/app/src/hud/keep-room.css`, `KeepInterior.tsx`.

## 2026-10-01 — Gemini Faction Seals & Spoils Wax Seals (bakeoff/gemini-faction-seals)

- **App HUD: 24px Faction Seal Pips (Order, Pact, Guild) and Spoils Craft Wax Seals (`packages/app/src/hud/FactionSealPip.tsx`, `packages/app/src/hud/faction-seals.css`, `packages/app/src/hud/WaxSealPip.tsx`, `packages/app/src/WorldPanel.tsx`, `packages/app/src/tabs/CrownTab.tsx`, `packages/render/src/index.test.ts`)**:
  - **24px Faction Seal Pips (`FactionSealPip`)**: Distinct signet seals on the three faction cards in WorldPanel:
    - **Order (Amber Compact)**: Sunburst beaded amber wax seal with knightly cruciform blade and golden studs.
    - **Pact (Salt Road Pact)**: Crimson blood-wax seal with crossed treaty stilettos and faceted salt diamond covenant emblem.
    - **Guild (Free Artisans Guild)**: Imperial emerald bronze wax seal with master craftsman hammer, drafting compass calipers, and bullion coin boss.
    - **Sworn Member Insignia**: Glowing green laurel insignia ring with crown emerald stud when the player has sworn into the faction.
  - **Spoils Craft Wax Seals (`WaxSealPip`)**: 16px red wax seal with ribbon tails and imperial crown insignia mounted on each Spoils craft card in Crown Tab (`CrownTab.tsx`), illuminating when crafted/owned.
  - **Strictly Non-Blocking**: `pointer-events: none` on all seals and wrappers; card buttons, join/leave faction actions, and craft actions work unobstructed.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/faction-seals.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). No new factions or crafts.

## 2026-10-01 — Crown and faction cards (wave/crown-factions)

- **App HUD**: Crown Spoils crafts and Achievements are now `.sc-work-card` cards (same craft and achievement text). Save/Export/Import/New Game stay buttons in one card row. World faction rows are cards with stance and Join/Leave. Army Treat label reads heal seconds from sim `healTicks` (4s with Barracks yard, 5s without); no hardcoded 5s fallback. Styles only in `crown-card.css`; `theme.css`, `packages/sim`, `server` untouched. Files: `packages/app/src/hud/crown-card.css`, `tabs/CrownTab.tsx`, `WorldPanel.tsx`, `tabs/ArmyTab.tsx`.

## 2026-10-01 — Gemini Button Pips (bakeoff/gemini-button-pips)

- **App HUD: 16px Icon Pips on Leftover Buttons for Build, Study, and Holiday (`packages/app/src/hud/button-pips.css`, `packages/app/src/hud/HolidayPip.tsx`, `packages/app/src/hud/HallChip.tsx`, `packages/app/src/hud/ScrollPip.tsx`, `packages/app/src/tabs/KingdomTab.tsx`, `packages/app/src/KeepInterior.tsx`, `packages/app/src/ResearchBar.tsx`, `packages/app/src/ChromeDock.tsx`, `packages/app/src/TesterBar.tsx`, `packages/render/src/index.test.ts`)**:
  - **Build Pips (`HallChip`)**: Adds 16px isometric building chips to the Kingdom tab building picker palette, the Cottage hint button, Raising works items, Improving upgrades items, and the Keep Interior building palette.
  - **Study Pips (`ScrollPip`)**: Adds 16px parchment scroll pips with sepia script lines and wax seal to lectern study research buttons (`ResearchBar.tsx`), active studying progress rows (`status="ready"`), and mastered study rows (`status="claimed"`).
  - **Holiday Pips (`HolidayPip`)**: Adds 16px holiday emblem pips (`packages/app/src/hud/HolidayPip.tsx`) rendering established holiday prop emblems (🎃 All Hallows, 🎄 Midwinter, 🪺 Dawn Feast, 🌕 Harvest Moon, ☀️ Midsummer, ⚔️ Common Days) to the Holiday selector in `ChromeDock.tsx` and `TesterBar.tsx`.
  - **Button-Safe Nesting**: Enhanced `HallChip` with `as?: "div" | "span"` (defaults to `"div"`), allowing clean inline button content.
  - **Strictly Non-Blocking**: `pointer-events: none` on all pips and wrappers.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/button-pips.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). 311 render tests pass; 239 sim tests pass; app builds cleanly.

## 2026-10-01 — Gemini Map Strip Pips (bakeoff/gemini-map-pips)

- **App/Render HUD: Map Strip Under the Board with Small Heraldic Pips (`packages/app/src/hud/map-strip.css`, `packages/app/src/hud/WallPip.tsx`, `packages/app/src/hud/VisionPip.tsx`, `packages/app/src/WallLine.tsx`, `packages/app/src/VisionLine.tsx`, `packages/app/src/tabs/KingdomTab.tsx`, `packages/render/src/index.test.ts`)**:
  - **Single Work-Card Strip**: Groups the hold summary line, `WallLine`, and `VisionLine` into a unified `.sc-work-card.sc-map-strip` under the kingdom board with distinct cells and a shared hints drawer.
  - **Keep Crest Pip (`RealmCrestPip`)**: 20px player crown heraldic shield displayed alongside the hold name.
  - **Wall Pip (`WallPip`)**: 20px crenellated ashlar stone wall with battlements, wall-walk terrace, gatehouse arch, and status stud (emerald green `#3fb950` when wall ring closed, warm amber `#d29922` when open).
  - **Vision Pip (`VisionPip`)**: 20px stone watchtower spire with projecting parapet walkway, iron beacon brazier, burning flame, and radiant vision glints when vision range expands beyond base.
  - **Slot Pips**: Preserves the strict "No new facts" invariant by not adding slot counters to the kingdom map strip where slots are not shown in plain text.
  - **Strictly Non-Blocking**: `pointer-events: none` on all pips and wrappers.
  - **Dedicated Styles**: Stored in `packages/app/src/hud/map-strip.css`; `theme.css` strictly untouched.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). 302 render tests pass; 239 sim tests pass; app builds cleanly.

## 2026-10-01 — Gemini World Crest Pips (bakeoff/gemini-world-crests)

- **App/Render HUD: 28px RealmCrestPip Heraldic Pips Across World View (`packages/app/src/WorldPanel.tsx`, `packages/app/src/tabs/WorldTab.tsx`, `packages/render/src/index.test.ts`)**:
  - **Player Banner**: Integrates 28px `RealmCrestPip` for `player` crown banner.
  - **Known Crowns**: Replaces legacy raw crests with 28px `RealmCrestPip` displaying live diplomatic stances (friendly, wary, hostile, war, truce) with cold frost aura effects during conflict.
  - **Factions**: Displays 28px `RealmCrestPip` for faction leader realms and all member kingdoms.
  - **Watchtower Warning / Dust on the Road**: Adds 28px `RealmCrestPip` with `stance="war"` immediately identifying incoming hostile hosts.
  - **Foreign War (Clash Header & Action Buttons)**: Displays 28px `RealmCrestPip` with `stance="war"` for both clashing realms in the header and within each "Send levy" dispatch button.
  - **Holds on the Board**: Displays 28px `RealmCrestPip` with stance indicators for every occupied hold across the board (and styled keep placeholder for unoccupied keeps).
  - **Strictly Non-Blocking**: `pointer-events: none` on all crest elements ensures click-through on all buttons and cards.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). 298 render tests pass; 239 sim tests pass; app builds cleanly.

## 2026-10-01 — Gemini Store Buildings Isometric Chips (bakeoff/gemini-stores)

- **Render Only: Distinct Isometric Chips for Granary, Mint, Sawmill, Mason Yard (`packages/render/src/buildings.ts`, `packages/render/src/index.test.ts`)**:
  - **Four Store Buildings Distinct Identity**: Replaces generic boxes with four uniquely tailored architectural profiles for the four cap buildings, both finished and unfinished scaffolding:
    - **Granary (Food Cap)**:
      - *Finished*: Elevated on stone mushroom staddle piers (`0x64748b`, `0x94a3b8`) to deter vermin, horizontal louvered timber walls (`0x854d0e`), steep thatched gable roof with dormer vent and wheat ear finial (`0xd4a359`, `0xfacc15`), hoist gantry beam with suspended flour sack (`0xfef08a`), and loading dock props (golden grain barrels, flour sack stacks, wooden grain crates).
      - *Scaffolding*: Staddle stone piers, sill framing with exposed floor joists, partial floor planking, scaffolding standards/cross-braces, A-frame hoist with dangling hook rope, timber framing stacks, and peg bucket.
    - **Mint (Gold Cap)**:
      - *Finished*: Heavy rusticated ashlar plinth courses (`0x64748b`), iron-studded security door with brass padlock (`0x1e293b`, `0xd4a359`), pedimented stone niche with gilded royal crown medallion (`0xfacc15`), sloped slate roof (`0x334155`), rotating flywheel coin press with active smelting crucible (`0xf97316`, `0xfef08a`), and bullion props (gold ingot stacks, open brass coin chests, balance scale).
      - *Scaffolding*: Excavated foundation ditch trench, low stone masonry plinth courses with mortar scoring, wooden vault centering arch former, multi-tier scaffold platforms with ladders, timber derrick crane hoisting stone lintel block, and mortar mixing trough with lime and trowel.
    - **Sawmill (Wood Cap)**:
      - *Finished*: River timber millhouse with mossy shake roof (`0x78350f`, `0x451a03`), excavated millrace flume channel with rushing stream (`0x38bdf8`), active rotating waterwheel with foaming spray droplets (`0xe0f2fe`, `0xbae6fd`), log carriage track with timber log and spinning circular steel saw blade (`0xcbd5e1`), fresh golden sawdust mounds (`0xfef08a`), and stacked lumber cords.
      - *Scaffolding*: Excavated millrace flume channel with shoring stakes, wheel bearing posts and axle spindle (waterwheel unmounted), open timber framing with exposed King-post roof trusses open to sky, saw carriage track under construction, carpenter sawhorses, and crosscut saw.
    - **Mason Yard (Stone Cap)**:
      - *Finished*: Stonecutter atelier with slate shed roof (`0x334155`), heavy banker workbench with half-dressed stone block, steel chisels and wooden mallets (`0x475569`, `0xcbd5e1`, `0x78350f`), high wooden tripod derrick shear-legs crane with hoist tackle lifting ashlar block (`0x78350f`, `0x94a3b8`), finished ashlar stone pallet stacks, displayed carved classical column (`0xf8fafc`), and marble urn (`0xe2e8f0`).
      - *Scaffolding*: Chalked ground grid layout with red corner boundary pegs, high wooden derrick tripod shear-legs crane with hoist tackle and rough boulder, partial stonecutter shed framing, raw unquarried stone boulders with steel splitting wedges, and mason sledgehammer.
  - **All Culture Kits Supported**: Cedar Kin (log crib granary, boulder vault mint, fir flume sawmill, megalithic mason lodge), Sand Banner (whitewashed mudbrick granary, horseshoe arch mint, donkey drive sawmill, open-air marble atelier), Wind Host (grain wagon, armored cart-yurt mint, tripod log crane sawmill, balbal stele mason), Tide Clans (stilt palafito granary, sunken coral vault mint, tidal paddle sawmill, coral-stone lodge).
  - **Untouched Existing Kits**: Farm, Cottage, Quarry, and Watchtower remain strictly untouched.
  - **Construction Scaffolding Invariant**: Store buildings in progress skip cracked stone overlay and display authentic timber scaffolding structures.
  - **Strictly Non-Blocking**: `pointer-events: none` on all graphics layers.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). 295 render tests pass; 239 sim tests pass; app builds cleanly.

## 2026-10-01 — Hall room bonus (wave/hall-bonus)

- **Sim: `systems/hallBonus.ts`** (new): `hallRoomBuilt`, `hallBonuses`, `HALL_ROOM_NEEDS`, `YARD_HEAL_TICKS` (40), `LECTERN_STUDY_MULT` (0.8).
- **Sim: Yard bonus** (`systems/ward.ts`): `healTicks(state)` returns 40 with a finished player Barracks, else `HEAL_TICKS` (50). `tryTreatWounded` uses it.
- Lectern and Gate report effects that already exist (Academy -20% study time; gate HP in the wall soak). No retune.
- **App: Hall panel** (`KeepHall.tsx`): "Room bonus: ..." line for the open room; Yard treat text reads the real heal time.
- No raid timing, train cost, server or theme.css changes. 234 tests pass (+5); app build clean.

## 2026-10-01 — Gemini Cottage Bunk and Bedrolls (bakeoff/gemini-cottage-bunk)

- **Render Only: Cottages Show a Small Bunk / Bed Pip (`packages/render/src/buildings.ts`, `packages/render/src/index.ts`, `packages/render/src/index.test.ts`)**:
  - **Hold Capacity Detection (`isHoldFull`, `hasFreeBed`)**: Reads caller overrides (`options.isFull`, `options.isHoldFull`, `options.isPacked`, `options.hasFreeBed`, `options.pop`, `options.beds`), test flags in `state.flags`, and derives live occupancy from `population(state, realmId) >= housingCap(state, realmId)`.
  - **Free Bed State (`pop < beds` / `hasFreeBed`)**:
    - "One empty bunk" rendered inside/alongside the cottage doorway.
    - Clean white/cream linen mattress (`0xf8fafc`) with neat folded sheet crease (`0x94a3b8`).
    - Smooth, plump empty pillow (`0xffffff`).
    - Vacant green indicator pip (`0x4ade80`) showing open housing capacity.
    - Suppresses occupied blankets, extra bedrolls, and packed duffle bags.
  - **Full Hold State (`pop === beds` / `pop >= beds` / `isFull`)**:
    - "Cottages look packed (extra bedrolls)":
    - Occupied bunk with deep crimson wool quilt (`0x991b1b`) and indented pillow (`0xd6d3d1`).
    - Extra Bedroll 1: rolled deep emerald wool roll (`0x065f46`) bound with twin amber leather straps (`0xb45309`) and roll spiral (`0x059669`).
    - Extra Bedroll 2: thick rust terracotta wool roll (`0x9a3412`) stacked crosswise with gold cord & buckle (`0xfacc15`) and roll spiral (`0xea580c`).
    - Extra Bedroll 3: compact navy blue travel roll (`0x1e3a8a`) tucked at the footboard with tie cord (`0x78350f`).
    - Packed canvas bedding duffle sack (`0x713f12`, `0xa16207`).
    - Packed red indicator pip (`0xef4444`) signaling full hold capacity.
    - Suppresses vacant white linen and green pip.
  - **All Cultures Supported**: Western cottages as well as Cedar Kin, Sand Banner, Wind Host, and Tide Clans all render cultural timber frames and proper free vs packed bedroll states.
  - **Construction Gating**: Scaffolding (`completesAtTick !== null`) suppresses bunks and bedrolls until the cottage is finished.
  - **Strictly Non-Blocking**: `pointer-events: none` on all graphics layers.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). 290 render tests pass; 229 sim tests pass; app builds cleanly.

## 2026-09-30 — Gemini Stall/Post Column Slot Pips on War (bakeoff/gemini-slot-pips)

- **HUD: N/max Column Slots as Stall/Post Pips on War (`packages/app/src/hud/SlotPip.tsx`, `packages/app/src/hud/slot-pip.css`, `packages/app/src/WarRoom.tsx`, `packages/app/src/AppShell.tsx`)**:
  - **Column Slots Visualization**: Renders `N/max` column capacity as small medieval muster stall/post pips where `filled = a column out`:
    - **Empty Pip (`filled = false`)**: Column is at home; dormant dark timber post, stall hitch rail, cold iron ring, flat timber post cap, subdued opacity (0.42).
    - **Filled Pip (`filled = true`)**: Column is deployed on the road; hoisted standard with red-and-gold swallowtail war pennant (`#dc2626`, `#facc15`), golden spearhead finial (`#facc15`), glowing amber beacon spark (`#fef08a`), and active harness.
  - **Mounted on War**:
    - **War Tab Button (`AppShell.tsx`)**: Compact `N/max` and stall/post pips rendered directly on the `War` tab button, allowing instant monitoring of marching columns from any game screen.
    - **War Tab Screen (`WarRoom.tsx`)**: Mounted alongside the `Columns` card header with `N/max` count and full-size stall/post pips.
  - **Strictly Non-Blocking**: `pointer-events: none` on all wrappers, text, and SVGs.
  - **Invariants**: `packages/sim`, `server`, and `packages/app/src/theme.css` strictly untouched (0 diff against `origin/main`). 284 render tests pass; 229 sim tests pass; app builds cleanly.

## 2026-09-30 — Keep Hall (wave/keep-hall)

- **App: Hall panel on the home inspect card** (`packages/app/src/KeepHall.tsx`, `keep-hall.css`, `ProvinceInspect.tsx`): three rooms, Yard / Lectern / Gate.
  - Yard: train buttons (x1/x5/x10, unlocked units, `tryTrain`), barracks queue count, wounded/beds and Treat (`tryTreatWounded`). Messages copied from Army.
  - Lectern: renders the existing `ResearchBar`.
  - Gate: `WallLine`, first incoming column (name only if `watchtowerWarning`), Sally (`canSally`/`trySally`). Message copied from War.
  - Room shows "Not built" until its finished building exists for the player: Barracks / Academy / Gate.
- No sim, server or theme.css changes. 229 tests pass; app build clean.

## 2026-09-30 — Raid mercy (wave/raid-mercy)

- **Sim: home raid timing** (`packages/sim/src/systems/raidMarch.ts`): `HOME_RAID_FIRST_TICK = 3000`, `HOME_RAID_GAP = 1500`. `maybeNpcRaid` refuses before the first tick or within the gap of the last launch (`flags.home_raid_last`). Rival AI still checks every 500 ticks.
- **Sim: sieges fight the column** (`march.ts`, `combat.ts`): home-hold arrivals call `resolveBattle(..., { attackerForce: march.force, wallSoak: wallHp })`. Attacker stacks are capped to the column; only column losses are written back to the rival's units.
- **Sim: wall soak** (`resolver.ts`): `resolveRounds` takes an optional `wallSoak` pool that absorbs damage aimed at the defender before it reaches stacks. Logs "The walls give way." when spent.
- **Playtest**: first home launch 3000 (was 1000), 7 columns in 12000 ticks (was 23), 6/6 held (was 0/22).
- **Tests**: `raidMercy.test.ts` (new), `raidMarch.test.ts` (+gap test), harness test runs 3100 ticks and asserts first raid ≥ 3000 and at least one hold. 229 tests pass.

## 2026-09-30 — Gemini Player Keep Intact vs Cracked Stone / Dark Windows / No Proud Banner When Breached (bakeoff/gemini-keep-breach)

- **Render Only: Player Keep Intact vs Cracked Stone / Dark Windows / No Proud Banner When Breached (`packages/render/src/buildings.ts`, `packages/render/src/tokens.ts`, `packages/render/src/index.ts`)**:
  - **Breached Flag Detection (`isHoldBreached`)**: Safely inspects hold defense state from `options.isBreached`, `options.breached`, `options.stands === false`, boolean flags in `state.flags` (`isBreached`, `breached`, `holdBreached`, `stands === false`), string flags (`hold: "breached"`, `defense: "breached"`, `last_siege: "breached"`), direct state properties, and `state.wars` siege battle outcomes (`w_siege_...` where `status !== "defender_won"`).
  - **When the Hold Stands**:
    - Intact dressed ashlar stone masonry and foundation talus plinth.
    - Warm royal high window with flickering candlelight (`0xfef08a`).
    - Soaring proud royal standard waving on mast with golden finial ball (`0xfacc15`) and tabard/gold (`0xb91c1c`, `0xfacc15`).
    - Courtyard brazier with leaping orange/gold fire (`0xf97316`, `0xfef08a`).
    - Warm golden chimney flue glow (`0xfef08a`) and billowing hearth smoke.
  - **When Breached**:
    - **Cracked Stone**: Jagged structural fracture fissures descending across tower faces (`0x0f172a`, `0x09090b`), branching mortar cracks (`0x1e293b`), chipped masonry rubble divots (`0x1e293b`, `0x09090b`), foundation plinth fracture lines (`0x09090b`), chipped crenel tooth fissure (`0x09090b`), buckled portcullis bars (`0x475569`).
    - **Dark Windows**: Zero warm candlelight (`0xfef08a`), dark shattered void (`0x09090b`), broken glass fractures (`0x334155`).
    - **No Proud Banner**: Snapped / splintered flagpole stump (`0x5c3818`, `0x78350f`), zero golden finial ball (`0xfacc15`), zero royal standard banner polygon (`0xb91c1c`, `0xfacc15`). Charred slate heraldic shield above archway (`0x1e293b`) split by fracture fissure.
    - **Cold Hearth**: Zero warm golden flue glow (`0xfef08a`), cold extinguished brazier (cold ash `0x1e293b`, zero `0xf97316` flame), faint dying spent soot wisp (`0x475569`, low alpha). Subdued stone level pips (`0x64748b`).
  - **All Culture Kits Supported**: Cedar Kin longhouse, Sand Banner courtyard keep, Wind Host felt ger, and Tide Clans pile-house keep all reflect cracked timbers/mudbrick/lattice/stilts, dark louvers/toono/vents with zero `0xfef08a` warm glow, extinguished braziers/cauldrons, and snapped mast stumps without proud standards.
  - **Miniature Keep Supported (`drawMiniatureKeep`)**: Overworld and band keeps reflect intact banner, window candle, and coronet crest when hold stands; wall fracture crack, dark window void, and snapped mast stump without banner/coronet when breached.
  - **Invariants**: Strictly non-blocking (`entitiesLayer.eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. No invented sim fields. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Missing Rim Wall Segments Faint Timber Stake / Gap Mark (bakeoff/gemini-wall-gap)

- **Render Only: Missing Rim Wall Segments Faint Timber Stake / Gap Mark (`packages/render/src/tiles.ts`, `packages/render/src/index.ts`)**:
  - **Open Wall Ring Visualized**: Along the 48 hold perimeter rim tiles (`isRimTile(gx, gy)`), missing wall segments receive a faint timber stake / gap mark so an open ring is immediately obvious to the player.
  - **Finished Segments Stay As They Are**: Tiles with finished walls or gates (`completesAtTick === null`) remain completely untouched; no gap mark or stake is drawn over finished segments.
  - **Closed Ring Support**: When all 48 rim segments are finished (or the ring is closed), `listMissingRimSegments` returns `[]` and `paintMissingRimSegments` clears the layer, rendering zero gap marks.
  - **Visual Detail (`drawRimGapMark`)**:
    - **Foundation Trench Alignment Line**: Faint scored foundation trench notch (`0x52525b`, alpha 0.35) and mason's lime chalk alignment mark (`0xa8a29e`, alpha 0.42) tracing the perimeter wall footing between adjacent rim tiles.
    - **Contact Shadow & Loam Clods**: Soft ground contact shadow on the turf (`0x000000`, `0x271708`) with dark turf loam clods at the peg base (`0x3f220c`, `0x2e1908`).
    - **Slender Timber Stake**: Aged oak/cedar peg (`0x78350f`) with sunlit highlight (`0xa16207`), chamfered heartwood top cut (`0xc29d62`), and vertical woodgrain split (`0x451a03`).
    - **Neck Cord Binding**: Weathered cord/chalk binding around the neck (`0xa8a29e`, knot `0x78716c`).
    - **Winter Frost Cap**: In winter / midwinter themes, a delicate frost dusting (`0xf1f5f9`) caps the top of the stake.
    - **Distinct from Courtyard Stakes**: No bright red ribbon and no gold hint glow.
  - **Dedicated Layer**: `rimGapLayer = new Graphics()` added to `holdContainer` directly above `groundLayer` with `eventMode = "none"` (`pointer-events: none`).
  - **Helpers Exported**: `isMissingRimSegment`, `listMissingRimSegments`, `drawRimGapMark`, `paintMissingRimSegments`.
  - **Invariants**: Strictly non-blocking (`rimGapLayer.eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. No invented sim fields. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Watchtower Unlit Beacon When No Worker, Staffed Beacon On (bakeoff/gemini-tower-unlit)

- **Render Only: Finished Watchtower Unlit / Cold Beacon When No Worker, Staffed Beacon On (`packages/render/src/buildings.ts`, `packages/render/src/tokens.ts`, `packages/render/src/index.ts`)**:
  - **Finished Watchtower With No Worker**: When a finished watchtower is unstaffed, its beacon brazier is cold and unlit (`0x0f172a`, `0x334155`, `0x475569` dark charcoal & grey ash bed), with zero active fire flames, zero radiant glow halo, and zero gold glint.
  - **Staffed Watchtower**: When a worker/guard is assigned (`isBuildingStaffed(state, b)` is true, or `isStaffed: true`), the beacon burns bright with lively leaping fire tongues (`0xf97316`, `0xfacc15`, `0xffffff`), radiant warm glow halo (`0xfde047`), ember sparks, and gold glint diamond star atop the masthead.
  - **All Culture Kits Supported**: Western stone tower, Cedar Kin lookout cage, Sand Banner minaret cupola, Wind Host nomad pylon, and Tide Clans lighthouse all reflect active beacon flames/cyan light/smoke when staffed, and cold unlit dark charcoal/lantern glass when unstaffed.
  - **Keep-Yard Annexes Supported**: Miniature watchtowers in keep-yard annexes also check staffing and extinguish to cold charcoal ash when unstaffed.
  - **Helper Exported**: `isBuildingStaffed(state, buildingOrCoords, gx, gy)` safely resolves staffing from building flags, `state.citizens` tile assignments, and `sim.staffBonus`.
  - **Invariants**: Strictly non-blocking (`entitiesLayer.eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. No invented sim fields. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Soft Gold Ground Ring Hint Glow (bakeoff/gemini-hint-glow)

- **Render Only: Soft Gold Ground Ring Hint Glow on Empty Work Plots (`packages/render/src/tiles.ts`, `packages/render/src/index.ts`)**:
  - **App Hint Glow**: When the app passes a plot id (e.g. `{ x, y }` or `"x,y"`), that empty plot receives a radiant **soft gold ground ring** (`drawPlotGlowRing`) rendered as an isometric 2:1 ground ellipse on the turf with ambient diffused gold light pool (`0xfde047`, `0xfacc15`), warm amber glow stroke (`0xf59e0b`), radiant core ring (`0xfef08a`), specular rim (`0xffffff`), breathing pulse animation, and shimmering cardinal nodal pips.
  - **Other Empty Stakes Stay Plain**: For all other empty plots, `glowAlpha = 0` so other empty stakes remain plain without gold rings.
  - **Low Opacity Fallback**: If the app does not pass a plot id (`hintPlot` is `null` or `undefined`), every empty hold plot glows at low opacity instead (`glowAlpha = 0.22`), inviting construction across the courtyard without overwhelming the diorama.
  - **Built Plots Stay Untouched**: Occupied plots (buildings, scaffolding, keep) render zero stakes and zero empty plot rings.
  - **API Additions**:
    - `parsePlotCoord(plot)`: parses `{ x, y }` or string coordinates (`"4,2"`, `"plot_4_2"`, `"4-2"`).
    - `drawPlotGlowRing(g, wx, wy, phase, alpha)`: renders the 2:1 isometric gold ground ring.
    - `drawPlotStake(..., glowAlpha)`: accepts optional `glowAlpha` parameter.
    - `paintEmptyPlotStakes(..., hintPlot)`: accepts optional `hintPlot` identifier.
    - `MapRenderer`: updated `sync(state, selectedProvinceId, hintPlot)` and added `setHintPlot(hintPlot)`, `getHintPlot()`, and `"sc-hint-plot-change"` window event listener.
  - **Invariants**: Strictly non-blocking (`plotStakesLayer.eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. No invented sim fields. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Empty Work Plots Wooden Survey Stake (bakeoff/gemini-plot-stake)

- **Render Only: Empty Work Plots on the Player Hold Get a Small Wooden Stake (`packages/render/src/tiles.ts`, `packages/render/src/index.ts`)**:
  - **Surveyor Stakes on Empty Work Plots**: Every open interior plot on the player hold (`!isRimTile` and `!ROAD_TILES.has(...)` not occupied by a building) receives a small authentic wooden surveyor's stake.
  - **Visual Anatomy (`drawPlotStake`)**:
    - **Contact Shadow & Loam Turf Indent**: Soft ground contact shadow (`0x000000`, `0x271708`) with dark turf indent where the peg was struck into the earth.
    - **Fresh Soil Clods**: Small displaced dark loam soil clods (`0x3f220c`, `0x2e1908`) around the base.
    - **Chiseled Timber Stake**: Hand-hewn aged oak timber peg (`0x78350f`) with left sunlit wood grain highlight (`0xb45309`), chamfered mallet-struck heartwood top cut (`0xd97706`), and fine vertical wood grain split (`0x451a03`).
    - **Hemp Twine Neck Wrap**: Pale straw hemp twine cord (`0xfef08a`) tightly bound around the stake's upper neck.
    - **Fluttering Surveyor Ribbon**: Bright vermilion red marker ribbon (`0xef4444`, `0xb91c1c`) with golden tie knot bead (`0xfacc15`) fluttering dynamically in the breeze with `phase`.
    - **Seasonal Adaptation**: In winter / midwinter themes, a soft pale dusting of snow and frost (`0xf8fafc`) caps the top of the stake.
  - **Built Plots Stay As They Are**: Occupied plots (buildings, scaffolding, keep, cottage, farm, quarry, lumber camp, etc.) render zero stakes; existing structures render untouched.
  - **Rim Forts & Cobblestone Streets Excluded**: Rim tiles (reserved for perimeter walls and gate) and cobblestone road network remain clean and unobstructed.
  - **Helpers Exported**: `isEmptyWorkPlot`, `listEmptyWorkPlots`, `drawPlotStake`, `paintEmptyPlotStakes`.
  - **Dedicated Layer**: `plotStakesLayer = new Graphics()` added to `holdContainer` with `eventMode = "none"` (`pointer-events: none`), ensuring 100% unimpeded tile click and hover interactions.
  - **Invariants**: Strictly non-blocking (`eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Player Keep Chimney/Hearth Smoke When Hold Has People, Quieter If Empty (bakeoff/gemini-keep-hearth)

- **Render Only: Player Keep Chimney/Hearth Smoke When Hold Has People; Quieter If Empty (`packages/render/src/buildings.ts`, `packages/render/src/tokens.ts`, `packages/render/src/index.ts`)**:
  - **Western Keep**:
    - Built an Ashlar stone chimney stack on the hold roof terrace (`0x64748b`, `0x475569`, `0x334155`) with masonry course line, coping cap, and dark flue cavity (`0x09090b`).
    - When hold has people (`hasPeople: true`): warm golden hearth glow (`0xfef08a`) at the chimney flue, and 4 animated billowing hearth smoke puffs rising and expanding (`0xe2e8f0`, `0xf1f5f9`, `0xf8fafc`, `0xffffff`) with radii expanding up to 5.0 and wind drift.
    - When hold is empty (`hasPeople: false`): "quieter if empty" — chimney stack stands cold with a faint, thin quiet wisp (`0xd1d5db`, `0xe5e7eb`, radius <= 1.6, alpha 0.12–0.18).
  - **Culture Keeps**:
    - `cedar`: active billowing hearth smoke with warm hearth glow at louvers when populated, single quiet wisp when empty.
    - `sand`: mudbrick hearth chimney pot on flat terrace with warm golden flue glow and drifting spice smoke when populated, faint wisp when empty.
    - `steppe`: warm central hearth fire glow at the toono crown ring with billowing nomad hearth smoke when populated, single quiet wisp when empty.
    - `islands`: driftwood hearth smoke rising from roof smoke cowl with warm ember glow when populated, faint wisp when empty.
  - **Miniature Home Keep**:
    - Board map home keep displays warm ember glint and billowing smoke puffs when populated, quieter faint wisp when empty.
  - **Population Detection**:
    - Added `holdHasPeople(state, realmId)` checking `state.citizens` (`c.realmId === realmId`), `sim.population(state, realmId)`, or garrisoned `state.units`. Also supported via `hasPeople` flag in `BuildingDrawOptions` and `MiniatureKeepOptions`.
  - **Invariants**: Strictly non-blocking (`eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Closed Home Gate Lit Lamp & Warm Slot, Open Gate Dark & Raised (bakeoff/gemini-gate-lamp)

- **Render Only: Closed Home Gate Reads as Lit Lamp / Warm Slot; Open Gate is Dark / Raised (`packages/render/src/buildings.ts`)**:
  - **Closed Home Gate**: Features an exterior wall sconce lantern with glowing glass (`0xfacc15`), white-hot flame core (`0xffffff`), and radiant warm amber halo (`0xfde047`, `0xf59e0b`), along with a horizontal viewing slot glowing with warm interior golden light (`0xfef08a`, `0xf59e0b`) casting an ambient light spill (`0xfde047`, `0xfbbf24`) across the doorstep.
  - **Open Home Gate**: Portal passage reads as deep dark cavernous shadow (`0x09090b`, `0x050507`), cold unlit lantern glass, zero warm amber glow, and a raised heavy iron portcullis with crossbars and spiked arrow teeth hoisted high into the ceiling vault.
  - Implemented across Western gatehouse and all 4 culture kits (`cedar`, `sand`, `steppe`, `islands`).
  - **Invariants**: Strictly non-blocking (`eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Finished Quarry Cut Stone, Crane & Piles, Unfinished Scaffolding (bakeoff/gemini-quarry-yard)

- **Render Only: Finished Quarry Cut Stone, Crane & Piles, Unfinished Scaffolding (`packages/render/src/buildings.ts`, `packages/render/src/tokens.ts`, `packages/render/src/index.ts`)**:
  - **Finished Quarry**: Displays excavated granite quarry pit bedrock, terraced rock shelves with chiseled face fractures, cut stone ashlar stacks on pallets (`0xcbd5e1`, `0x94a3b8`, `0xe2e8f0`) with carved mortar seams, a wooden A-frame crane with brass pulley wheel (`0xf59e0b`), steel cable, hoisted stone block, quarried rubble piles on that tile (`0x64748b`, `0x52525b`), wooden wheelbarrow loaded with stone chunks, and a steel mason pickaxe. Fully supported in both hold isometric tiles and keep-yard annexes.
  - **Unfinished Quarry**: Under construction, strictly renders authentic timber scaffolding (`drawQuarryScaffolding`) with corner uprights, ledger beams, diagonal X-braces with lashings, work staging plank deck, and hoist rope with dangling builder stone. Excluded from cracked stone damage overlay so it remains clean construction scaffolding.
  - **Invariants**: Strictly non-blocking (`eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff origin/main -- packages/sim server packages/app/src/theme.css` strictly empty. Zero `<<<<<<<` conflict markers.

## 2026-09-30 — Gemini Finished Watchtower Clear Beacon & Gold Glint (bakeoff/gemini-tower-beacon)

- **Render Only: Finished Watchtower Clear Beacon & Gold Glint (`packages/render/src/buildings.ts`, `packages/render/src/tokens.ts`, `packages/render/src/index.ts`)**:
  - **Finished Watchtower**: Rendered with an active, brilliant beacon fire (vibrant orange/yellow flame tongues `0xf97316`, `0xfacc15`, white-hot core `0xffffff`, radiant warm halo `0xfde047`, and rising ember sparks `0xfef08a`), and a gleaming 4-point diamond star **gold glint** (`0xfacc15`, `0xffffff`) atop the beacon spire finial. Supported across Western and all culture kits (`cedar`, `sand`, `steppe`, `islands`) and keep-yard annex tokens.
  - **Unfinished Watchtower**: Strictly preserves authentic timber construction scaffolding (`drawWatchtowerScaffolding`) with upright corner posts, ledger cross-beams, diagonal X-braces, staging deck, and suspended building block. Zero beacon flames, zero radiant glow, zero gold glints.
  - **Invariants**: Strictly non-blocking (`eventMode = "none"`). Hit-test and camera math (`camera.ts`) 100% untouched. `git diff main -- packages/sim server` strictly empty. No `theme.css` changes. Zero `<<<<<<<` conflict markers anywhere in the repository.

## 2026-09-30 — Quarry / Watchtower hints (wave/hint-quarry-tower)

- New `packages/app/src/buildHints.ts`: `wallsStoneHint(state)` and `scoutGoldHint(state)`. Costs come from `getBuildingType(...).cost` times `buildCostMultiplier`, and `scoutCost(state)`. No hard-coded numbers.
- `KingdomTab.tsx`: amber hint line under the wall line when stone < Walls stone cost.
- `ProvinceInspect.tsx`: `sc-inspect-hint` line under Scout column when gold < scout cost (unscouted tiles only).
- No sim, server or theme.css changes.

## 2026-09-30 — Sim playtest harness (wave/playtest-harness)

- `packages/sim/src/harness/playtestHarness.ts`: `runPlaytest({ seed, ticks, turnEvery })` bot that builds cottage/farm, trains militia, scouts, gathers, marches once, builds walls/studies for the primer, and presses primer advance. Records tries/refusals per action, thrown errors, soft invariant failures, home raids, and peak resources. `playtestMarkdown(report)` gives deterministic output.
- `playtestHarness.test.ts` (in `npm test`): 3,000-tick run with no throws, and the same seed gives an identical report.
- `playtest.report.ts` + `vitest.playtest.config.ts`: `npm run playtest` writes the `<!-- sim-playtest -->` block in `docs/PLAYTEST.md` (the friends guide below it is kept).
- No `packages/sim` rule changes, no server or app changes.

## 2026-09-30 — Gemini Board-Only Seasonal Wash (bakeoff/gemini-season-wash)

- **Board-Only Seasonal Wash (`packages/render/src/tokens.ts`, `packages/render/src/index.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - `resolveBoardSeasonWash(state, province, visuals)`: determines seasonal wash characteristics reading `currentSeason(state)`:
    - **Winter**: Light snow / frost wash (`0xbae6fd` / `0xe0f2fe`, alpha 0.22) across all board tiles, delicate white frost rime (`0xffffff`), and subtle snow dusting flecks.
    - **Harvest** (`Autumn` or `harvest` holiday): Warm gold wash (`0xf59e0b`, alpha 0.22) restricted strictly to farms (`p.node === "field"`) and plains (`p.terrain === "plain"`), featuring golden rim highlights (`0xfde047`) and wheat glints (`0xfef08a`). Other terrain retains its natural look.
    - **Spring / Summer**: Zero wash (`hasWash: false`, alpha 0), leaving the base terrain artwork completely untouched.
  - `paintBoardProvinces`: applies tile-specific wash to the plateau, cliffs, and borders.
  - `OverworldAtlas.tsx`: SVG overworld map applies the tile-specific wash, frost rime, and harvest gold glow with `pointer-events: none`.
  - Invariants: Sim and server unchanged (`git diff main -- packages/sim server` strictly empty). Hit-test and camera math (`camera.ts`) 100% untouched. March speed and farm yield untouched. No `theme.css` changes. Zero conflict markers.

## 2026-09-30 — Lofi dock stable (wave/lofi-stable)

- `music.ts`: removed the `lofiErrors` skip-ahead. The audio `error` event now sets `LofiStatus` `"missing"` and stops; no index change.
- New `LofiStatus` (`idle | playing | blocked | missing`), `getLofiStatus()`, `LOFI_STATUS_EVENT`. `play()` rejection `NotAllowedError` → `blocked`, `NotSupportedError` → `missing`, `AbortError` ignored.
- `playLofiTrack` pins the pick (`el.loop = true`); `ended` only advances unpinned play. A missing file is reloaded only on a new pick or mode switch; the global click `startMusicBed` retries `blocked` but not `missing`.
- Synth lofi fallback is silent while status is `missing`.
- `MusicDock.tsx`: `useLofiStatus`; status line `lofi-dock__status` replaces "Now playing" when blocked or missing.

## 2026-09-30 — Gemini Keep Room 2D Backdrops (bakeoff/gemini-rooms)

- **Distinct 2D Room Backdrops (`packages/app/src/RoomBackdrop.tsx`, `packages/app/src/KeepInterior.tsx`, `packages/app/src/keep-interior.css`)**:
  - `RoomBackdrop`: renders a tailored 2D backdrop banner and ambient background for each keep interior room:
    - **Hall**: **Throne dais** (`ThroneDaisBackdrop`) with a 3-tier elevated stone dais platform, ornate carved hardwood monarch throne with golden finials and royal tufted crimson velvet upholstery, Romanesque stone alcove arch, torch sconces casting ambient radial glows, and hanging heraldic wall tapestries.
    - **Wall**: **Wall walk** (`WallWalkBackdrop`) with stone curtain wall battlements, merlons with cruciform arrow slits, weathered timber sentry duckboards, iron tripod braziers with burning coals and rising embers, leaning sentry kite shield, and crossed halberds overlooking a twilight sky.
    - **Yard**: **Muddy yard** (`MuddyYardBackdrop`) with churned dark muddy soil, deep curved wagon wheel ruts, reflective rainwater puddles, weathered timber palisade fence, stacked barrels & crates, and soldier training quintain dummy.
  - **Invariants**: All art strictly enforces `pointer-events: none !important;` (`aria-hidden="true"`). Interactive plots, facts, and buttons remain 100% interactive. Hit-test and camera math (`camera.ts`) 100% untouched. `git diff main -- packages/sim server` strictly empty. Zero conflict markers.

## 2026-09-30 — Keep rooms (wave/keep-rooms)

- `KeepInterior.tsx`: Hall / Wall / Yard tabs (`role="tablist"`), local `useState<Room>`, default Hall.
- Hall: existing plot grid, legend, hint and build picker. Wall: `WallRoom` fact tiles (Wall HP, rim walls, ring, gate) plus the player's walls/gate list. Yard: `YardRoom` lists finished player works with `keepBonus > 1`.
- Shared `WorkList` shows HallChip, name, level or raising time, and plot.
- Header title now reads "· Keep". New `sc-keepin-room*`, `sc-keepin-facts`, `sc-keepin-list*`, `sc-keepin-empty` classes in `keep-interior.css`. No sim, render, server or theme.css changes.

## 2026-09-30 — HUD captains (wave/hud-captains)

- New `packages/app/src/hud/captainName.ts`: `captainName(id)` hashes the id (FNV-1a) into a 24-name list.
- `ForceCard` gains an optional `captain` prop, shown as a `sc-force-captain` line under the title.
- `WarRoom` passes `captainName(m.id)` / `captainName(g.id)` for scout, gather and hostile cards. Garrisons (keyed by province) get none.
- No sim, recall, sally or theme.css changes.

## 2026-09-30 — Save lock (wave/save-lock)

- `server/savegate.mjs`: stale uploads (lower tick, lower save version, or an input log missing the cloud's actions) throw `SaveGateError` with `conflict: true` and the message "Cloud has a newer hold." A lower-tick fresh game passes only with `replace`.
- `PUT /save?replace=1` passes `replace` to the gate. On a conflict the handler returns 409 `{ error, conflict: true, save }` with the stored save.
- `net/cloud.ts`: `CloudConflictError` (carries the cloud save); `pushSave(json, replace?)`.
- `CloudPanel`: auto-push, Push save and Share watch link all route conflicts to a **Cloud has a newer hold.** line with **Load cloud** and **Keep this game**.
- Tests in `server/savegate.test.mjs` for stale tabs, forked logs, version downgrades, and cheat checks staying non-conflict.

## 2026-09-30 — Keep interior (wave/keep-interior)

- New `KeepInterior.tsx`: courtyard grid of the home hold (16×10) from `state.buildings`, with HallChip, level, and rim / keep-yard / raising / improving markers, plus the build picker.
- Home hold inspect card gains an **Enter the keep** button; `AppShell` mounts the view on the Kingdom tab.
- `useGameEngine` exposes `tapHoldTile(x, y)`, the old map tile-click body unchanged; the canvas and the interior both call it.
- Styles in new `keep-interior.css`. No sim, render, server or theme.css changes.

## 2026-09-29 — Security gate (wave/security-gate)

- New `server/savegate.mjs`: every cloud save upload is checked before it is stored. Partial saves and resource-only patches are refused (400). Saves whose time or history does not line up with the last accepted save are refused (409). Oversized bodies are refused (413).
- `/save` accepts only whole-save `PUT` (and `GET`); other methods get 405. Invalid JSON returns 400 instead of throwing.
- `pushSave` surfaces the server's error text; the Cloud panel shows it on manual push.
- Tests: `server/savegate.test.mjs`; `server/ledger-http.test.mjs` now uploads a full save and checks a partial one is refused.
- No sim, economy, combat or theme.css changes. The server still does not run the sim.

## 2026-09-29 — Lofi radio (wave/lofi-radio)

- Music select (Off / Lofi / Realm) next to Holiday and Chrome. Persists in `sc-music`, default Off.
- `music.ts` gains `MusicMode`, `getMusicMode`, `setMusicMode`, `loadMusicMode`, a lofi `<audio>` player that plays all 33 lofi tracks in `public/audio/` (HoliznaCC0 `03`–`33`, `lofi-a`, `lofi-b`) in filename order and loops, skipping any that 404, and a slow synth lofi fallback when none load.
- The HUD "Music on/off" button toggles Off and the last picked mode. Holiday / battle recordings only play in Realm.
- Lofi dock (shown only in Lofi mode): Now playing (cleaned name), ‹ / › prev/next (wrap), and a select of every track; picking one plays it. Styles in `lofi-dock.css`.
- Audio files not committed yet. No sim, combat, gold or theme.css changes.

## 2026-09-29 — Primer v3 (wave/primer-v3)

- Primer step text now names live UI: resource strip, work cards, People job cards, Market offer cards, unit cards, inspect card groups (Tile / Owner / Forces / Hold), gold select rim, Scout column, Column box, War force cards / Last battle / diplomacy cards, World log, decrees, Latest event.
- Step ids, order, count (9) and advance checks unchanged. No economy / combat / win math touched.

## 2026-09-30 — Gemini Supply Cart Art & Load Silhouettes (bakeoff/gemini-supply)

- **Clearer Supply Cart with Draft Yoke, Timber Crates, and Load Silhouettes (`packages/render/src/tokens.ts`, `packages/render/src/index.ts`, `packages/app/src/hud/WarChip.tsx`, `packages/app/src/hud/ForceCard.tsx`, `packages/app/src/WarRoom.tsx`)**:
  - **Draft Yoke & Hitch Assembly**: Added arched hardwood yoke beam (`0x92400e`), under-neck iron yoke bow (`0x27272a`), central brass hitch ring (`0xd4a359`), and dual timber draft shafts connecting directly from yoke to wagon bolster.
  - **Timber Supply Crates**: Sturdy crates with plank slat seams, iron corner straps (`0x27272a`), and diagonal X-braces.
  - **Cargo Load Awareness (`resolveGatherLoadInfo`)**:
    - Full loaded haul: Stacked crates, bulging burlap sacks with golden twine ties, hooped barrels, node-specific resource cargo (logs, stone ashlars, gold coffers, wheat sheaves), heavy tie-down lashings, and green/gold load badge (`0x22c55e`).
    - Empty return: Light unburdened wagon silhouette with bare floorboard plank lines (`0x543007`), open side stakes (`0x27272a`), folded drop cloth, and slate badge (`0x64748b`) with empty cart icon.
    - WarChip & ForceCard: 24px cart icon updated with forward draft yoke and loaded/empty variants for gather cards.
  - **Invariants**: War, scout, and garrison art completely untouched. Hit-test and camera math (`camera.ts`) 100% untouched. All chips strictly `pointer-events: none !important;`. `git diff main -- packages/sim server` strictly empty. Zero conflict markers.

## 2026-09-30 — Gemini Seasonal Weather Particles (bakeoff/gemini-weather)

- **Seasonal Weather Precipitation Particles (`packages/render/src/weather.ts`, `packages/render/src/index.ts`, `packages/app/src/seasons/WeatherOverlay.tsx`, `packages/app/src/theme.css`)**:
  - **Weather Resolution (`resolveWeatherKind`, `resolveWeatherFromState`)**:
    - Light rain in autumn-ish wet seasons (`Autumn`, `Fall`, `Harvest`, `Halloween`).
    - Light snow in winter seasons (`Winter`, `Midwinter`).
    - Clear sky otherwise (`Spring`, `Summer`, `Easter`, `Midsummer`, default) with 0 precipitation particles.
  - **PixiJS Map Particles (`paintWeatherParticles`, `createWeatherParticles`)**:
    - Rain: slanted downward streaks with wind drift and subtle ground splash ripples at lower elevation.
    - Snow: soft crystalline circular snowflakes with cyan halo and gentle horizontal flutter.
    - Clear: graphics buffer cleanly cleared with 0 particles drawn.
    - Non-interactive: `particlesGraphic.eventMode = "none"` in hold view and `boardWeatherGraphic.eventMode = "none"` in board view.
  - **React WeatherOverlay & CSS**:
    - Updated `WeatherOverlay.tsx` to use `resolveWeatherKind`, rendering rain in autumn wet seasons, snow in winter, clear otherwise.
    - Added pointer-events isolation in `theme.css`: `.sc-weather-container, .sc-weather-container * { pointer-events: none !important; user-select: none !important; }`.
  - **Strict Invariants**:
    - Hit-test and camera math (`camera.ts`) 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere in the repository.
    - All tests passing (221 sim tests, 212 render tests; clean app build).

## 2026-09-29 — Gemini March Destination Tile Faint Rings (bakeoff/gemini-dest)

- **Tiles That Are a March Destination Get a Faint Ring (`packages/render/src/tokens.ts`, `packages/render/src/index.ts`, `packages/app/src/OverworldAtlas.tsx`, `packages/app/src/theme.css`)**:
  - **Color-Coded Faint Destination Rings (`paintBoardDestinationRing`)**:
    - Tiles that are already a march destination get a faint, elegant ring around the tile perimeter:
      - **Player march destination**: Warm luminous amber-gold palette (`0xf59e0b` ring, `0xd97706` glow, `0xfde047` pips).
      - **Hostile march destination**: Menacing crimson danger palette (`0xef4444` ring, `0xdc2626` glow, `0xfca5a5` pips).
    - Faint ground ring at the tabletop base plane with soft atmospheric glow (`alpha: 0.25 - 0.55`).
    - Faint elevated plateau ring on raised terrain facets with rear-facet sunlit shimmer.
    - Subtle cardinal corner bracket pips marking the tile vertices.
    - Subtle breathing pulse driven by phase and tile coordinates (`Math.sin(phase * 3 + p.x * 2 + p.y)`).
    - Covers both seen and unseen (fog/cloud) destination tiles so player scout routes remain readable.
    - Distinct from the thick, high-opacity gold player selection rim (`paintBoardSelectionRim`).
  - **March Destination Classification (`buildMarchDestinationMap`, `getTileMarchDestination`)**:
    - Automatically maps destinations of all active marches in `listMarches(state)` and gathers in `listGathersPresentation(state)`.
    - Hostile enemy warbands and raids take combat alert priority if both forces target the same province.
  - **Kingdom Atlas SVG Integration (`packages/app/src/OverworldAtlas.tsx`, `packages/app/src/theme.css`)**:
    - `<g className="sc-atlas-dest-ring" pointerEvents="none">` renders matching faint SVG destination rings on the kingdom map.
    - Enforced non-interactive pointer events (`pointerEvents: "none"` and `.sc-atlas-dest-ring { pointer-events: none !important; }`), ensuring clicks fall through to tile selections.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Full test suite passing (221 sim tests, 206 render tests; clean app build).

## 2026-09-29 — Gemini Rival Home Keeps Realm Crests (bakeoff/gemini-capitals)

- **Rival Home Keeps Show Small Realm Crest Above Keep (`packages/render/src/tokens.ts`, `packages/app/src/OverworldAtlas.tsx`, `packages/app/src/theme.css`)**:
  - **Heraldic Escutcheon Crest Floating Above Keep (`drawRealmCrestAboveKeep`)**:
    - Rival and foreign NPC home holds show a distinct heraldic escutcheon crest floating above the keep apex (`cx`, `cy - 23.5`).
    - Tactile drop shadow onto keep air (`0x050403`), faction rim plaque (`pal.plaqueColor`, `pal.borderColor`), and inner faction pennant field (`pal.pennantColor`).
    - Faction-specific heraldic charge / sigil:
      - Iron March (`rival`): Crossed white blades with crimson central rivet and golden boss.
      - Silk Coast (`k_silk`): Golden nautical anchor and trident flukes.
      - Ash Nomads (`k_ash`): Steppe nomad arrowhead with amber core.
      - Veil Theocracy (`k_veil`): Radiant dawn star with deep violet center.
      - Glass Cities (`k_glass`): Faceted cyan prism diamond with white core.
      - Frost Holds (`k_frost`): Six-pointed crystalline snowflake.
      - Tide Princes (`k_tide`): Twin ocean surf waves.
      - Ember Concord (`k_ember`): Rising flame comet with golden ember core.
      - Bronze League (`k_bronze`): Classical bronze arch & anvil.
      - Custom / other realms: Heraldic chevron and realm stud.
    - Finial crown stud atop the shield rim and subtle animated breathing glint (`Math.sin(phase * 3 + cx)`).
  - **Player Home Retains Golden Coronet**:
    - The player's home keep retains its sovereign triple-peaked golden coronet (`0xfacc15`, `0xfde047`) and gilded royal frame.
    - Player home is 100% unchanged.
  - **Kingdom Atlas SVG Integration (`packages/app/src/OverworldAtlas.tsx`, `packages/app/src/theme.css`)**:
    - `<MiniRealmCrest>` renders corresponding SVG escutcheons on the kingdom map for foreign and rival keeps.
    - Non-interactive pointer events (`pointerEvents: "none"` and `.sc-atlas-realm-crest { pointer-events: none !important; }`), ensuring clicks fall through to tile selections.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Full test suite passing (221 sim tests, 201 render tests; clean app build).

## 2026-09-29 — Gemini Board Tiles Seasonal & Holiday Tint (bakeoff/gemini-season-tint)

- **Light Seasonal & Holiday Tint on Board Tiles (`packages/render/src/tokens.ts`, `packages/render/src/buildings.ts`, `packages/render/src/tiles.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - **Light Seasonal Tint Wash (`resolveBoardThemeVisuals`, `resolveBoardSeasonTint`, `paintBoardProvinces`)**:
    - Tabletop board tiles pick up a light seasonal tint wash from existing season/holiday state without hiding underlying terrain:
      - Spring: Fresh spring green (`0x86efac`, alpha 0.10).
      - Summer: Warm sunbeam yellow (`0xfef08a`, alpha 0.10).
      - Autumn: Luminous autumn gold (`0xf59e0b`, alpha 0.14).
      - Winter: Cool frost cyan (`0xbae6fd`, alpha 0.14).
      - Holiday packs (Halloween `0x581c87`, Midwinter `0x38bdf8`, Easter `0xc084fc`, Harvest `0xf59e0b`, Midsummer `0xfde047`).
  - **Terrain Preservation & Layering**:
    - Translucent tint wash is painted immediately above the base plateau fill (`pal.fill`) and before all isometric relief artwork, ensuring terrain features (trees, wildflowers, rocks, grass tufts, ridges, waves) remain 100% visible on top.
    - Cliff height faces in `paintTileHeightFace` pick up a subtle matching glazed wash on front-left and front-right facets.
  - **Kingdom Atlas Integration (`packages/app/src/OverworldAtlas.tsx`)**:
    - Evaluates `currentSeason(state)` and `detectCurrentHoliday()` to apply translucent SVG tint polygons with `style={{ pointerEvents: "none" }}` to seen provinces.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Full test suite passing (221 sim tests, 196 render tests; clean app build).

## 2026-09-29 — Gemini Board March Meeple Seconds Badge (bakeoff/gemini-eta)

- **Tiny Seconds Badge on Board March Meeples (`packages/render/src/tokens.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - **Deterministic Pixel Art Badge (`drawMarchEtaBadge`, `MARCH_ETA_GLYPHS_3X5`)**:
    - Each board march meeple that already has an arrival time (`m.arrivesTick` or `g.arrivesTick`) displays a tiny seconds countdown badge floating above its head (e.g. `4s`, `18s`, `0s`).
    - Compact rounded pill container with subtle drop shadow, dark translucent background (`0x090d16`), and crisp stroke border:
      - Player war/raid march: Warm golden amber (`pal.accentColor`) with golden hourglass pip.
      - Scout column: Celestial recon cyan (`0x38bdf8`) with cyan hourglass pip.
      - Gather column / expedition: Emerald green (`0x22c55e`) with harvest hourglass pip.
      - Garrison column: Royal blue (`0x3b82f6`) with defensive hourglass pip.
      - Hostile incoming warband: Menacing crimson (`0xdc2626`, `0xef4444`) with hazard skull pip.
    - 3x5 bitmap pixel font rendered via pure geometry rects, eliminating DOM font dependencies and guaranteeing 100% determinism in headless tests and WebGL.
    - Floating height dynamically tracks the marching meeple stride and head bob (`pawnY - 28 - bob`).
  - **Strict Pointer-Events None Guarantee**:
    - Pixi layer `boardPawnsLayer.eventMode = "none"` guarantees clicks never get blocked or intercepted.
    - Mini-map SVG `<g className="sc-atlas-march-eta-badge" style={{ pointerEvents: "none" }}>` with `.sc-atlas-march-eta-badge { pointer-events: none !important; }` in `theme.css`.
    - Clicks and hovers fall cleanly through to provinces, tiles, and hit tests underneath.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Full test suite passing (221 sim tests, 190 render tests; clean app build).

## 2026-09-29 — Gemini Cloud Veil on Unseen Tiles (bakeoff/gemini-fog)

- **Unseen Tiles Cloud Veil & Clear Seen Tiles (`packages/render/src/tiles.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - **High-Distinction Volumetric Cloud Veil (`paintFogHeightVeil`)**:
    - Unseen tiles on the tabletop board render as a distinct atmospheric cloud mass floating above the diamond tile, making the veil immediately and unmistakably distinguishable from solid terrain (peaks, rocks, wastes, plains, hills, shores).
    - Floating diffused aerial shadow on the tabletop plane (`0x000000`, `0x0f172a`), clearly detaching the airborne cloud bank from ground-level terrain.
    - Ethereal sky-mist atmospheric base stratum with cool celestial azure undertone (`0x38bdf8`, `0xdbeafe`) and soft underside shadow (`0x475569`, `0x94a3b8`).
    - Multi-tiered billowing cumulus cloud lobes spanning the full diamond width and height with brilliant pure white sunlit crests (`0xffffff`).
    - Windblown curving vapor wisps and trailing mist curls (`0xe0f2fe`, `0xffffff`) signaling living air and fog in motion.
    - Antique cartographer 8-point brass compass rose with warm golden star glint (`0xd4a359`, `0xfef08a`), the authentic cartographic seal of uncharted terra incognita.
    - Gentle floating hover animation (`bob`, `driftX`) across animation phases.
  - **Clear Seen Tiles**:
    - Seen provinces stay 100% clear on both tabletop board and atlas, displaying their crisp terrain plateaus, 3D height cliff faces, trees/props, resource node piles, camps, and keep-yard annexes.
  - **Kingdom Atlas Integration (`packages/app/src/OverworldAtlas.tsx`)**:
    - Evaluates `isProvinceSeen(state, p.id)` for each atlas province.
    - Unseen provinces stay an atmospheric SVG `<MiniCloudVeil>` with soft aerial shadow, celestial mist, billowing cumulus lobes, wind wisps, and brass compass star, completely hiding unexplored terrain.
    - Supports selection and inspect card scouting clicks while keeping the visual boundary distinct from explored lands.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Full test suite passing (221 sim tests, 182 render tests; clean app build).

## 2026-09-28 — Gemini Keep-Yard Annexes & Construction Scaffolding (bakeoff/gemini-yard)

- **Finished Keep-Yard Annexes and Scaffolding Around Home Tile Keep (`packages/render/src/tokens.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - **Keep-Yard Spatial Geometry & Adjacency (`listKeepYardBuildings`)**:
    - Identifies buildings on the home hold grid adjacent to the player's keep (`Math.abs(dx) + Math.abs(dy) === 1`), matching `keepBonus` economy logic.
    - Maps adjacent buildings to 4 isometric yard slots around the keep:
      - `west`: Rear-left flank (`cx - 11.5, cy - 3.8`)
      - `north`: Rear-right flank (`cx + 11.5, cy - 3.8`)
      - `south`: Front-left flank (`cx - 11.5, cy + 2.8`)
      - `east`: Front-right flank (`cx + 11.5, cy + 2.8`)
    - Evaluates construction state via `completesAtTick` (`null` = finished annex, non-null = unfinished scaffolding).
  - **Finished Buildings: Architectural Annexes (`drawKeepYardAnnex`)**:
    - Solid isometric ashlar/timber walls with sunlit and shaded facets.
    - Ground footprint shadow detaching building from terrain relief.
    - Pitched gabled roof with eaves or crenellated stone parapet wing with crest shield for military works.
    - Plinth foundation, dark doorway aperture, and warm flickering hearth/candlelight glow (`0xfef08a`).
    - Type-specific courtyard props: grain sacks for stores, firewood cords for timber/industry, ashlar stone blocks for masons/quarries, golden finial cross for chapels.
    - Cultural palettes across all 5 cultures: Western granite, Cedar log/timber, Sand limestone, Steppe felt/kurgan, Islands weathered driftwood.
  - **Unfinished Buildings: Authentic Timber Construction Scaffolding**:
    - Upright timber standards (corner posts) rising alongside sawdust turf debris.
    - Horizontal ledger beams and diagonal X-bracing.
    - Staging deck planks where laborers work.
    - Builder's rope hoist line suspending a cut stone ashlar block mid-air.
  - **Natural Depth Ordering (Not a Flat Stack)**:
    - In `drawMiniatureKeep`, rear annexes (`west`, `north`) are painted before the keep silhouette, and front annexes (`south`, `east`) are painted after the keep.
    - Annexes cluster naturally around the keep perimeter creating genuine 3D visual depth instead of a flat vertical stack.
  - **Kingdom Atlas Integration (`packages/app/src/OverworldAtlas.tsx`)**:
    - `OverworldAtlas` renders SVG mini annexes and scaffolding for home hold with identical isometric depth and styling.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Full test suite passing (221 sim tests, 177 render tests; clean app build).

## 2026-09-28 — Gemini Hold Gatehouse Open vs Shut Doors (bakeoff/gemini-gate)

- **Hold Gatehouse Open vs Shut Doors (`packages/render/src/buildings.ts`, `packages/render/src/index.ts`)**:
  - **Wall Ring Closed Detection (`isWallRingClosed`)**:
    - Automatically evaluates whether the hold's defensive wall ring is closed using existing state via `sim.hasClosedWallRing(state, realmId)` (requiring `>= 8` rim walls and a rim gate).
    - Also supports explicit test or flag overrides (`state.flags.isRingClosed`, `state.isRingClosed`).
    - Added `isRingClosed?: boolean` to `BuildingDrawOptions` and exported `isWallRingClosed` from `@second-crown/render`.
  - **Shut Doors on Closed Ring (`isRingClosed === true`)**:
    - Western gatehouse: Heavy oak double-doors shut tight meeting at the center with vertical plank seam, heavy blackened iron hinge straps with rivets, central iron drop bar / lock hasp, and lowered portcullis teeth.
    - Cedar Kin: Split-cedar double doors shut tight with cross-straps and lowered log portcullis.
    - Sand Banner: Brass-studded cedar double doors shut tight with bronze lattice portcullis.
    - Wind Host: Heavy cross-braced timber double gates barred shut against pylons.
    - Tide Clans: Weathered driftwood double doors shut tight with lowered bamboo portcullis.
  - **Open Doors on Open Ring (`isRingClosed === false`)**:
    - Double doors swing open inward in perspective against the door jambs/reveals, displaying 3D door leaf thickness and iron strap hinges.
    - Open vaulted portal reveals courtyard threshold road pavers and warm amber/golden lantern glow cast from within.
    - Portcullis is drawn raised high tucked under the archway lintel.
    - Applied across all 5 cultures: Western, Cedar, Sand, Steppe, and Islands.
  - **Interior / Non-Rim Gatehouses**: Un-hung open vaulted passage preserved as before.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Tests pass: 221 sim tests pass, 169 render tests pass (+5 new tests verifying ring detection, open vs shut gate graphics across all cultures, state inference, and invariants); app build clean.

## 2026-09-28 — Gemini Damaged Rim Wall Art Presentation with Low wallHp (bakeoff/gemini-wall-scar)

- **Damaged Rim Wall Art Presentation with Low wallHp (`packages/render/src/buildings.ts`, `packages/render/src/index.ts`)**:
  - **Wall HP Status Detection (`getWallHpStatus`, `isWallHpLow`)**:
    - Automatically checks `state.wallHp` (number or `{ cur, max }`), `state.wall_hp`, or `state.flags.wallHp` / `wall_hp` / `wallHpCur` / `wall_hp_cur`.
    - Returns `hasWallHp: false, isLow: false` when `wallHp` is not on state (undefined / null), ensuring full HP walls stay untouched.
    - Accurately computes `ratio = cur / max` against nominal intact wall ring baseline (~96–146 HP) or explicit `maxHp`, detecting low wall HP when `ratio < 0.60` or `cur <= 0`.
  - **Battle Scars & Missing Merlons Presentation**:
    - **Straight Rim Wall Curtain Spans (`drawCurtainSpan`)**:
      - Deep shadow fissure paths descending jaggedly down the vertical ashlar wall face with secondary branch cracks, sunlight highlight ridge accents, and fallen masonry rubble chunks at the plinth base.
      - Dynamic parapet crenellation damage: deterministic PRNG per merlon drops ~45% of merlons into missing gaps with crumbled mortar stumps, chips ~25% down to partial fractured height, and leaves remaining merlons intact with cultural coping stones.
    - **Corner Bastion Towers (`drawRimWallCurtain`)**: Shears away the front center merlon into an open jagged gap with a crumbled mortar stump, chips the sunlit merlon, and draws vertical stress fractures with fallen stone chips at the base.
    - **Pilaster Wall Buttresses**: Draws stress fracture lines across visible center wall buttresses.
    - **Gatehouse Curtain Wings (`drawGatehouseCurtainWings`)**: Adjacent connecting curtain wings display matching cracked masonry and battlement gaps across all 5 cultures.
  - **Full HP Walls Stay As They Are**: When walls are at full HP or when `wallHp` is absent from state, 100% full-height merlons and pristine stone curtain faces are rendered exactly as before.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera projection remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Tests pass: 221 sim tests pass, 164 render tests pass (+6 new tests verifying wallHp detection, low vs high HP thresholds, missing merlons, corner bastion cracks, gatehouse wings, and invariant preservation); app build clean.

## 2026-09-28 — Gemini Player Camps and Outposts Clearer Tent + Flag (bakeoff/gemini-camps)

- **Clearer Tent + Flag for Player Camps and Outposts (`packages/render/src/tokens.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - **Encampment Tent (`drawCampTentAndFlag`, `drawPlayerCampTentAndFlag`)**:
    - Replaces the rudimentary stake or primitive red triangle with an authentic pitched military pavilion tent: dual-tone canvas roof panels, timber apex ridgepole, scalloped valance eaves trim in faction tabard colors, dark arched entry flap, and cozy glowing lantern/hearth light.
    - Nomadic Steppe culture features a rounded felt yurt with conical dome and compression crown ring.
    - Angled tension guy ropes anchored by timber ground pegs with soft ground contact footprint shadows.
  - **Heraldic Flag Standard**:
    - Tall hardwood flagpole with iron ground bracket and polished finial sphere (customized per culture: cedar huntsman plume, steppe horsehair tuft, islands sea pearl).
    - Fluttering swallowtail heraldic banner waving in the wind with animated phase wave and golden chevron charge.
  - **Tile Integration**:
    - Player outposts on the board (`p.occupantRealmId === "player"` and `p.id !== homeProvinceId`) now prominently display the clear tent + flag when unguarded, and the fortified pavilion with garrison armor when guarded.
    - Wild / neutral camp nodes (`p.node === "camp"`) render a rugged weathered hide canvas tent with crimson camp pennant.
  - **Overworld Atlas `<MiniCamp>`**:
    - Adds `<MiniCamp>` SVG component to `OverworldAtlas.tsx` for camp tiles and player outposts (`style={{ pointerEvents: "none" }}`), displaying pitched tent, entrance, lantern glow, flagpole, and heraldic flag pennant.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera geometry remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Tests pass: 221 sim tests pass, 158 render tests pass (+5 new tests covering tent and flag rendering across all culture kits, board painting, and atlas components); app build clean.

## 2026-09-28 — Gemini Node Stock Piles on Diamond (bakeoff/gemini-node-piles)

- **Node Stock Piles on Diamond (`packages/render/src/tokens.ts`, `packages/app/src/OverworldAtlas.tsx`)**:
  - Provinces that already have node stock draw a small stock pile on the diamond tile:
    - **Woodcut**: Stacked timber logs on supporting skid beams with detailed bark bodies and cut growth rings.
    - **Field**: Burlap harvest grain sacks on a threshing mat with tied necks and golden grain ear tips.
    - **Quarry**: Dressed isometric ashlar stone blocks with sunlit top facets and shaded faces.
  - **Empty Nodes Stay As They Are**: When a node has no stock (`stock <= 0` or depleted), no pile is drawn on the diamond and empty nodes stay as they are (preserving the base landmark/circle marker without red blinking dots).
  - **Overworld Atlas Integration**: Adds `<MiniLogs>`, `<MiniSacks>`, and `<MiniBlocks>` SVG components to `OverworldAtlas.tsx` for provinces with positive stock (`nodeStock(state, p.id) > 0`). Empty nodes remain as default node circles.
  - **Strict Invariants**:
    - Hit-test math (`hitTestProvince` in `camera.ts`) and camera geometry remain 100% untouched.
    - `git diff main -- packages/sim server` strictly empty.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - Tests pass: 220 sim tests pass, 153 render tests pass (+5 new tests covering stock pile detection, empty node preservation, and atlas mini-piles); app build clean.

## 2026-09-28 — Gemini Ledger Cards & 16–20px Quill/Ink Pip (bakeoff/gemini-ledger)

- **Ledger Cards with Quill / Ink Pip (`packages/app/src/hud/QuillPip.tsx`, `packages/app/src/hud/LedgerCard.tsx`, `packages/app/src/hud/ledger-card.css`, `packages/app/src/LedgerPanel.tsx`)**:
  - **Quill / Ink Pip (`QuillPip.tsx`)**: 16–20px vector pip (`size = 18`, `viewBox="0 0 20 20"`) featuring a finely detailed goose feather scribe quill (slender rachis, barb notches, calamus barrel, writing nib, and slit) beside a faceted stone inkpot with liquid ink pool, gloss meniscus glint, and a hanging wet ink bead.
  - **Dynamic Rubrication Ink Tinting (`resolveInkColors`)**: Inks automatically harmonize with entry categories:
    - War / Defeat / Clash: Scribe's crimson rubrication ink (`#dc2626`).
    - Victory / Truce / Peace: Royal golden illumination ink (`#d97706`).
    - Marshal / Decrees: Imperial sapphire/indigo court ink (`#6366f1`).
    - General Chronicle: Traditional azure iron-gall ink (`#0284c7`).
  - **Ledger Card Component (`LedgerCard.tsx`)**: Renders `<li className="sc-ledger-card">` with `QuillPip`, `sc-ledger-card-time`, and `sc-ledger-card-text`. Integrated into `LedgerPanel.tsx`.
  - **Strict Invariants**:
    - Strictly `pointer-events: none` on both pip wrapper and SVG elements.
    - All pip styling contained entirely in `packages/app/src/hud/ledger-card.css`.
    - `packages/app/src/theme.css` remains 100% untouched.
    - Zero `<<<<<<<` merge conflict markers anywhere.
    - `git diff main -- packages/sim server` strictly empty.
    - Tests pass: 220 sim tests pass, 148 render tests pass; app build clean.

## 2026-09-28 — Ledger cards (wave/hud-ledger)

- `LedgerPanel.tsx` renders each Ledger of Crowns entry as a small `.sc-ledger-card`: time (`tN`) then text.
- Order unchanged: `listLedger` already sorts newest first.
- Styles only in `packages/app/src/hud/ledger-card.css`; inline styles removed from the component. `theme.css` not edited.
- No sim, server or ledger data changed. No conflict markers. 220 sim tests pass, 146 render tests pass; app build clean.

## 2026-09-27 — Gemini Selected Board Province Clear Gold Rim & Ground Ring (bakeoff/gemini-select-rim)

- **Clear Gold Rim & Ground Ring (`packages/render/src/tokens.ts`, `packages/render/src/index.ts`, `packages/app/src/OverworldAtlas.tsx`, `packages/app/src/game/useGameEngine.ts`)**:
  - **Tabletop Ground Ring (`wy`)**: Selected board provinces now project a clear radiant gold ground ring at tabletop ground level (`0xfacc15`, `0xb45309`, `0xfef08a`) with an inner shimmer line and 4 cardinal corner bracket pips, anchoring the tile firmly to the tabletop plane.
  - **Vertical Cliff Corner Struts**: For elevated provinces (`elev > 0`), vertical corner struts drop down the cliff facets from the elevated plateau to the ground ring, paired with a front cliff ground rim.
  - **Top Gold Rim (`cy = wy - elev`)**: Surrounds the elevated playable plateau with a double gold rim (`0xfacc15`, `0xd97706`), rear sunlight facet glint, and 4 cardinal diamond corner glints.
  - **Board Selection Layer & MapRenderer API**:
    - Adds `boardSelectionLayer` to Pixi `boardContainer` and implements `paintBoardSelectionRim`.
    - `MapRenderer` exposes `setSelectedProvince(provinceId: string | null)` and `getSelectedProvince()`, synchronizing seamlessly with game state in `useGameEngine.ts`.
    - `paintBoardHighlight` (hover) and `paintBoardProvinces` both integrate `paintBoardSelectionRim`.
    - `OverworldAtlas.tsx` renders matching `.sc-atlas-select-rim` with base ground ring, top gold rim, and corner bracket pips (`pointerEvents="none"`).
- **Invariants & Preservations**:
  - Hit-test math (`hitTestProvince`) and camera math in `camera.ts` remain 100% unchanged.
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero `<<<<<<<` merge conflict markers anywhere in the repository.
  - Monorepo tests pass: 220 sim tests, 144 render tests (+6 unit tests covering ground ring geometry, top gold rim, vertical cliff struts, selection layer, MapRenderer methods, and camera invariants).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-27 — Gemini Event Cards & 24px Omen Pip (bakeoff/gemini-events)

- **World Event Cards (`packages/app/src/hud/EventCard.tsx`, `packages/app/src/hud/event-card.css`, `packages/app/src/EventPanel.tsx`)**:
  - Presents world events as medieval chronicle cards with title, body narrative, tick count, and optional interactive choices.
  - The latest event is highlighted as a banner card, followed by Advisor Mira's counsel, with past events arranged in a responsive grid (`.sc-event-grid`).
  - Distinct left-edge border colors by event type: `.is-harvest`, `.is-timber`, `.is-spoil`, `.is-levy`, `.is-tribute`, `.is-comet`, `.is-raven`.
- **24px Omen Pip (`packages/app/src/hud/OmenPip.tsx`, `packages/app/src/hud/event-card.css`)**:
  - 24px SVG heraldic omen pip (`width: 24px; height: 24px; viewBox="0 0 24 24"`) with three authentic medieval portent variants:
    - `comet`: blazing celestial star portent with streaking fiery tail, star dust embers, glowing nucleus, and astral aura.
    - `raven`: prophetic obsidian raven perched upon a twilight crag with piercing glinting eye, sharp beak, and folded wing plumage.
    - `harvest`: auspicious golden wheat sheaf bound with crimson ribbon, alternating ripe wheat grains, awn whiskers, and solar sparkles.
  - `resolveOmenVariant` helper maps simulation events (`harvest`, `timber`, `spoil`, `levy`, `tribute`, `comet`, etc.) to the appropriate omen pip.
  - Click pass-through: strictly enforces `pointer-events: none !important;` on wrapper, SVG, and child elements so choice buttons and event cards are never blocked.
- **Invariants & Preservations**:
  - Styles strictly isolated to `packages/app/src/hud/event-card.css` only; `packages/app/src/theme.css` was NOT edited.
  - Zero `<<<<<<<` merge conflict markers anywhere in the repository.
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 138 render tests (+6 unit tests covering event card CSS rules, variant resolution, text splitting, 24px omen pip SVG art, EventCard mounting, and EventPanel grid).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-27 — Gemini Quest Cards & 24px Scroll Pip (bakeoff/gemini-quests)

- **Quest Cards (`packages/app/src/hud/QuestCard.tsx`, `packages/app/src/hud/quest-card.css`, `packages/app/src/QuestPanel.tsx`)**:
  - Replaces raw quest rows with dedicated `QuestCard` components arranged in a responsive grid (`.sc-quest-grid`).
  - Card displays quest title, hint, 0/1 progress bar track and fill, count, and Claim button when ready (or gold reward preview / taken text).
  - Left border highlights status: `.is-open` (amber `#d29922`), `.is-ready` (green `#3fb950`), `.is-claimed` (muted slate `#6e7681`).
- **24px Scroll Pip (`packages/app/src/hud/ScrollPip.tsx`, `packages/app/src/hud/quest-card.css`)**:
  - Unrolled medieval parchment mandate at 24px (`width: 24px; height: 24px; viewBox="0 0 24 24"`) with wooden roller rod curls, sepia script lines, and a wax signet seal.
  - **Ready Pip is LIT**: When complete and ready to claim, the scroll glows with radiant golden vellum (`#fffbeb`, `#fbbf24`), dual sparkle stars, and candle flame flicker (`drop-shadow(0 0 2.5px rgba(250, 204, 21, 0.95)) drop-shadow(0 0 6px rgba(245, 158, 11, 0.65))`).
  - Open quests display warm antique vellum; claimed quests show archived slate-grey.
  - Unconditionally enforces `pointer-events: none !important;` on wrapper, SVG, and all child paths so card clicks and Claim button presses are never obstructed.
- **Invariants & Preservations**:
  - Styles strictly isolated to `packages/app/src/hud/quest-card.css` only; `packages/app/src/theme.css` was NOT edited.
  - Zero `<<<<<<<` merge conflict markers anywhere in the repository.
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 132 render tests (+5 unit tests covering quest card CSS rules, questStatus state machine, 24px scroll pip ready lit glow, QuestCard mounting, and QuestPanel grid).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-27 — Gemini Diplomacy Realm Cards & 28px Realm Crest Pip (bakeoff/gemini-diplo)

- **Diplomacy Realm Cards (`packages/app/src/hud/RealmCard.tsx`, `packages/app/src/hud/realm-card.css`, `packages/app/src/WarRoom.tsx`, `packages/app/src/theme.css`)**:
  - Replaces raw odds button list in the War tab with dedicated `RealmCard` components arranged in a responsive grid (`.sc-realm-dip-grid`).
  - Card displays realm name, stance badge (with truce countdown timer), opinion breakdown, power odds comparison (mine vs theirs and share percentage with favorable green or unfavorable red color), and direct Declare war / Gift actions.
  - Card left border indicates diplomatic stance: `.is-war` (red `#f85149`), `.is-truce` (azure `#58a6ff`), `.is-friendly` (green `#3fb950`), `.is-wary` (amber `#d29922`), `.is-hostile` (orange `#db6d28`).
- **28px Realm Crest Pip (`packages/app/src/hud/RealmCrestPip.tsx`, `packages/app/src/hud/realm-card.css`, `packages/app/src/theme.css`)**:
  - Integrates the existing heraldic `Crest` at 28px (`width: 28px; height: 28px; size={28}`).
  - **Hostile Crest is Colder**: When a realm is in a hostile stance (`stance === "hostile"` or `stance === "war"`), the crest shifts to a colder hue-rotated steel frost (`saturate(0.5) hue-rotate(185deg) brightness(0.9)`), accompanied by a crystalline frost contour overlay and icy cyan glow (`drop-shadow(0 0 2.5px rgba(56, 189, 248, 0.75))`).
  - Friendly stances apply a warm emerald radiance, truce a calm azure glow, and wary a warm amber rim.
  - Unconditionally enforces `pointer-events: none !important;` on wrapper, SVG, and child elements so Declare war and Gift gold button clicks are never obstructed.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 127 render tests (+5 unit tests covering diplomacy card CSS rules, stance mapping, 28px realm crest pip colder state, RealmCard mounting, and WarRoom grid).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-27 — Gemini Royal Decree Cards & 24px Wax-Seal Pip (bakeoff/gemini-decrees)

- **Royal Decree Cards (`packages/app/src/hud/DecreeCard.tsx`, `packages/app/src/hud/decree-card.css`, `packages/app/src/DecreesPanel.tsx`, `packages/app/src/theme.css`)**:
  - Replaces raw decree buttons in the Crown tab with dedicated `DecreeCard` components in a responsive `.sc-decree-grid`.
  - Card displays decree name, blurb, cost row with 16px `ResourcePip`s (with red short amounts when unaffordable), active countdown timer (`${Math.ceil(left / 10)}s left`), and Issue button ("Already active" when sworn).
  - Tones match system states: `.is-ready` (amber), `.is-active` (green with subtle illuminated background), `.is-off` (muted when unaffordable).
- **24px Wax-Seal Pip (`packages/app/src/hud/WaxSealPip.tsx`, `packages/app/src/hud/decree-card.css`, `packages/app/src/theme.css`)**:
  - 24px circular stamped royal wax seal (`width: 24px; height: 24px; viewBox="0 0 24 24"`) featuring organic scalloped wax pooling, hanging royal ribbon tails, and a stamped royal signet crown matrix.
  - **Active seal is LIT**: Transmutes to molten amber-gold wax with radiant incandescent core, crown flare, secondary specular glints, and gentle flame glow flicker (`drop-shadow(0 0 2.5px rgba(250, 204, 21, 0.95)) drop-shadow(0 0 6px rgba(245, 158, 11, 0.65))`).
  - **Dormant seal**: Deep regal crimson pressed wax (`#991b1b` / `#7f1d1d`).
  - Unconditionally enforces `pointer-events: none !important;` on wrapper, SVG, and all child paths so card clicks and Issue button presses are never blocked.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 122 render tests (+4 unit tests covering decree card CSS rules, 24px wax-seal pip active lit state and dormant state, DecreeCard mounting, and DecreesPanel grid).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-27 — Gemini Last Battle Card & 28px Clash Pip (bakeoff/gemini-battle)

- **Last Battle Card (`packages/app/src/hud/BattleCard.tsx`, `packages/app/src/hud/battle-card.css`, `packages/app/src/WarRoom.tsx`, `packages/app/src/theme.css`)**:
  - Replaces raw paragraphs and event list with a dedicated `BattleCard`:
    - Header shows combatants (`winner` vs `loser`), outcome verdict (Victory in green, Defeat in red, or X won in amber), and the 28px clash pip.
    - Shows combat report line, Butcher's bill phase when present, and folds detailed round-by-round combat logs under `<details className="sc-battle-log"><summary>Blow by blow</summary>`.
- **28px Clash Pip (`packages/app/src/hud/ClashPip.tsx`, `packages/app/src/hud/battle-card.css`, `packages/app/src/theme.css`)**:
  - **Crossed Blades (`variant="crossed_blades"`)**: Two crossed forged steel arming swords with gold pommels and central clash spark with emerald victor glow (`rgba(63, 185, 80, 0.65)`). Displays on victory or AI clash.
  - **Broken Shield (`variant="broken_shield"`)**: Fractured iron-rimmed heater shield cleaved by a jagged glowing fissure with embers and silver rivets (`rgba(248, 81, 73, 0.75)`). Displays when the player is defeated (`loserId === "player"`).
  - Strictly enforces `pointer-events: none !important;` across all pip elements, wrappers, and SVGs.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 118 render tests (+4 unit tests covering battle card structure, clash pip variant resolution, defeat broken shield, and WarRoom mounting).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-27 — Market offer cards (wave/hud-market)

- Kingdom tab Market: each `MARKET_OFFERS` entry is now an `OfferCard` (`packages/app/src/hud/OfferCard.tsx`, `offer-card.css`) in `.sc-offer-grid`: Give row, Get row (resource pips), Trade button.
- Trade is disabled when `canTrade` is false (no Market, or short on the give resource). Short amounts show in red.
- Still calls `tryTrade`. Prices unchanged. No sim or server changes.

## 2026-09-24 — Gemini War Force Cards & 24px War Chips (bakeoff/gemini-war-chips)

- **Tactical War Force Cards (`packages/app/src/hud/ForceCard.tsx`, `packages/app/src/WarRoom.tsx`, `packages/app/src/theme.css`)**:
  - Converts plain military mission lists into a structured, responsive CSS grid (`.sc-force-grid`) of force cards.
  - Covers incoming hostile warbands, scouting expeditions, supply gather convoys, and outpost garrisons.
  - Each card presents force name, destination target, dynamic ETA timer ("posted" or `${seconds}s`), and instant Sally / Recall actions.
- **24px Bespoke Tactical War Chips (`packages/app/src/hud/WarChip.tsx`, `packages/app/src/theme.css`)**:
  - Every force card features a distinct 24px tactical SVG chip matching its mission role:
    - **Incoming (`tone="hostile"` / `kind="warband"`)**: Red warband pip with horned barbarian helm, blood-red tabard, and spiked morningstar flail; crimson left accent with `drop-shadow(0 0 2px rgba(239, 68, 68, 0.7))`.
    - **Scouts (`tone="scout"` / `kind="cloak"`)**: Scout cloak pip with twilight-navy cowl mantle, sky-cyan border trim, and brass spyglass telescope; blue left accent with cyan glow.
    - **Gathers (`tone="gather"` / `kind="cart"`)**: Gather cart pip with timber cargo wagon, banded grain sacks, and iron-spoke wheel; golden amber left accent with warm glow.
    - **Garrisons (`tone="garrison"` / `kind="tent"`)**: Garrison tent pip with canvas pavilion ridgepole, leaning spear and tower heater shield, and warm lantern hearth; emerald green left accent.
- **Strict Non-blocking Pointer Events**:
  - All chip wrappers (`.sc-war-chip-wrapper`), SVGs, and descendant elements unconditionally enforce `pointer-events: none !important;`.
  - Guarantees zero obstruction for Sally, Recall, and atlas interaction clicks.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 114 render tests (+4 unit tests covering force grid, war chip rendering, kind normalization, and WarRoom mounting).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-24 — Gemini People Cards with Walker Role Pips (bakeoff/gemini-people)

- **Walker Role Pips (`packages/app/src/hud/WalkerPip.tsx`, `packages/app/src/hud/JobCard.tsx`, `packages/app/src/theme.css`)**:
  - Each people trade card features an authentic 24px walker role pip with matching tools:
    - **Farmer (Hoe)**: Forged iron field hoe, ash haft, straw sun hat, golden harvest wheat ear.
    - **Woodcutter (Axe)**: Bearded felling broadaxe with razor steel cutting edge, wool cap, rough pine log.
    - **Miner (Pick)**: Double-pointed heavy quarry pickaxe with piercing beak, leather miner coif, brass lantern.
    - **Merchant (Coin)**: Minted royal gold sovereign with starburst twinkle shine, merchant beret, coin purse.
- **Idle Pip Sits**:
  - When unassigned or idle (`assigned === false`), the walker sits in a peaceful, restful posture on a hay bale, pine log, ashlar granite block, or strongbox trunk with hands on knees.
- **Assigned Pip Walks 2 Frames**:
  - When assigned (`assigned === true`), the pip walks through a stepped 2-frame cycle (`.sc-walker-f0`, `.sc-walker-f1`) with bobbing and tool swaying via GPU-accelerated CSS keyframes (`steps(1)`).
- **People Panel & Job Cards (`packages/app/src/PeoplePanel.tsx`, `packages/app/src/hud/JobCard.tsx`)**:
  - Displays people roster grouped into trade cards (`.sc-job-grid`) with idle villagers first in a dashed amber card, and assigned trades with a green left accent.
  - Shows trade name, walker role pip, worker count, worksite paths, and per-worker "Post at..." and "Idle" controls.
- **Non-blocking Clicks**:
  - Strictly enforces `pointer-events: none !important;` across all pip wrappers, SVGs, and child elements.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 110 render tests (+5 new unit tests covering job card grid, walker role pips, 2-frame walk animations, sitting pose, tool resolution, and non-blocking clicks).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-24 — Gemini Army Unit Cards with 28px Culture-Kit Chips (bakeoff/gemini-army-chips)

- **Trainable Army Unit Cards (`packages/app/src/hud/UnitCard.tsx`, `packages/app/src/tabs/ArmyTab.tsx`, `packages/app/src/theme.css`)**:
  - Replaces text buttons with rich unit cards in a responsive CSS grid (`.sc-unit-grid`) for all units: Militia, Spearman, Archer, Skirmisher, Cavalry, Knight, Champion, and Siege.
  - Each card displays unit name, power rating (`pwr {power}`), dynamic train costs/duration, and locked requirements.
- **28px Culture-Kit Chip Art (`packages/app/src/hud/UnitCard.tsx`, `packages/app/src/UnitIcon.tsx`, `packages/app/src/theme.css`)**:
  - Each card embeds a culture-kit `UnitIcon` sized to 28px within `.sc-unit-art-wrapper`.
  - Units reflect the player's active culture style and gear aesthetic.
- **Greyed Out Locked Cards**:
  - Units not yet unlocked via Crown study (e.g. Cavalry/Knights without Horse lore, Siege without Siege craft) are styled with `.is-locked`:
  - Applies `filter: grayscale(1)`, `opacity: 0.55`, muted slate color on names/power, desaturated 28px chip art, and `cursor: not-allowed`.
- **Non-blocking Clicks**:
  - Chip art and wrapper strictly enforce `pointer-events: none !important;` so that card button interactions, clicks, and training triggers fire with zero obstruction.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 105 render tests (+3 new unit tests covering army card grid, 28px chip art wrapper, locked state styling, UnitCard states, and ArmyTab integration).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-24 — Gemini Kingdom Work Cards with 24px Isometric Hall Chips (bakeoff/gemini-works)

- **24px Isometric Hall Chips (`packages/app/src/hud/HallChip.tsx`, `packages/app/src/theme.css`)**:
  - Each player work card is equipped with a distinct 24px isometric SVG architectural chip reflecting its building type:
    - `cottage`: Timber hall with half-timber studs, pitched thatch roof, stone chimney with smoke wisp.
    - `farm`: Barn with gambrel roof, cross-braced doors, cylindrical stone granary silo, spilling golden straw.
    - `lumber_camp` / `camp`: A-frame timber shelter, stacked firewood rick with growth rings, woodsman's axe in stump.
    - `quarry` / `mason`: Stepped ashlar blocks, timber crane derrick boom with pulley and hoisted stone.
    - `market`: Merchant stall with striped crimson/gold scalloped awning canopy and goods baskets.
    - `barracks`: Fortified stone training hall with crenellated parapet battlements, arched gateway, heraldic shield.
    - `academy`: Classical scriptorium with stone columns, triangular pediment, scholar's cupola and golden astrolabe finial.
    - `chapel`: Soaring sanctuary bell spire crowned with golden cross and stained glass lancet window.
    - `infirmary`: Healer's hospice hall with steep slate roof and bold red cross medallion.
    - `watchtower`: Tall stone tower shaft, corbelled parapet, elevated iron brazier with signal fire beacon.
    - Additional bespoke isometric SVGs for `granary`, `sawmill`, `gold_mine`/`mint`, `stables`, `archery_range`, `siege_workshop`, `walls`, `gate`.
- **Unstaffed Chip is Dim**:
  - When a building lacks assigned staff, its chip dims (`opacity: 0.42`, `filter: grayscale(0.55) brightness(0.68)`) with extinguished windows and dormant hearths. Staffed buildings display warm golden candlelight and vibrant colors.
- **Scarred Chip is Cracked**:
  - When damaged from siege attacks, the chip renders jagged stone fracture crack lines (`sc-chip-cracks`, `sc-chip-crack-main`, `sc-chip-crack-branch`) and chipped stone effects.
- **Kingdom Tab Card Grid (`packages/app/src/hud/WorkCard.tsx`, `packages/app/src/tabs/KingdomTab.tsx`)**:
  - Replaces text lists with responsive cards featuring building name, level, staffing status, bonuses, and Demolish/Repair actions.
  - Distinguishes fresh building scaffolding from siege scars via `isScarred`.
- **Non-blocking Clicks**:
  - Strictly enforces `pointer-events: none !important;` on all chip wrappers and SVGs so Demolish and Repair buttons always receive clicks cleanly.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Monorepo tests pass: 220 sim tests, 102 render tests (+4 new unit tests covering work card grid, 24px hall chip, dim unstaffed state, and cracked scarred state).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-24 — Gemini Resource Strip Animated Pips (bakeoff/gemini-strip)

- **Looping 2–3 Frame Animated Pips (`packages/app/src/hud/ResourcePip.tsx`, `packages/app/src/hud/ResourceHud.tsx`, `packages/app/src/theme.css`)**:
  - Each resource store cell in the carved timber ledger features an authentic 2–3 frame looping animated pip:
    - **Food (Grain Sack)**: Plump burlap sack tied with twine, breathing and shifting folds, settling with golden grain glints.
    - **Wood (Timber Log)**: Felled cylindrical log with tree growth rings and bark grain, catching glowing amber resin sap droplets.
    - **Stone (Cut Ashlar)**: Isometric masonry ashlar block with drafted bevel margins and crystalline chisel tool glints.
    - **Gold (Minted Coin)**: Royal gold sovereign with reeded edge and crown stamp, gleaming with traveling starburst shines.
  - **Empty Food Pip Slumps**:
    - When player food stores are depleted or critically low (`isFoodStoresEmptyOrLow`), the food pip deflates completely into a flat slumped sack collapsed in the dirt with a drooping limp neck and tired horizontal folds.
  - **Full Store Pip Stacks High**:
    - When any store is full (`isFull`), its pip stacks high into an impressive multi-tier structure:
      - Food: 3-sack pyramid stacked high with sprouting ripe wheat ears.
      - Wood: 5-log timber cord rick stacked high in three tiers with cross-section rings.
      - Stone: 4-tier stepped fortress masonry pier and capstone stacked high.
      - Gold: Twin towering treasury coin stacks with loose golden coins spilled at the base.
      - Enhanced with a warm golden aura glow (`@keyframes sc-pip-stacked-glow`).
  - **Non-blocking Clicks**:
    - Strictly enforced `pointer-events: none !important;` on all pips and wrappers. All cell clicks, tooltips, and interactions remain 100% responsive.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Form inputs not restyled to white.
  - Monorepo tests pass: 220 sim tests, 98 render tests (+4 new unit tests covering stepped loops, slumped idle, stacked glow, variant resolution, and non-blocking click pass-through).
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-24 — Gemini Inhabited Shell HUD, Stamped Tabs & Primer Banner (bakeoff/gemini-hud)

- **Inhabited Atmosphere for Lectern & Realm Cards (`packages/app/src/hud/InhabitedOverlay.tsx`, `packages/app/src/theme.css`, `packages/app/src/ResearchBar.tsx`)**:
  - Lectern card and realm cards enhanced with inner gold leaf edge (`inset 0 0 0 1px rgba(212, 163, 89, 0.42)`), subtle candle flare, and warm scriptorium ambience.
  - Ambient dust motes drift lazily upward and twinkle as they catch candlelight via dedicated canvas overlay (`InhabitedOverlay`).
  - Organic multi-harmonic candle flicker (`@keyframes sc-candle-flicker`) provides a living, breathing study and kingdom atmosphere.
  - Overlay strictly enforces `pointer-events: none` and content uses `z-index: 1`, guaranteeing 100% click-through and interaction integrity.
- **Stamped Metal Navigation Tabs & Active Lantern Tick (`packages/app/src/theme.css`, `packages/app/src/AppShell.tsx`)**:
  - Navigation tabs restyled as stamped bronze/iron plates with beveled highlights, metallic gradient backings, and pressed tactile responses.
  - Active tab features an ornate hanging lantern tick icon (`.sc-tab-lantern`) with a pulsing candle flame (`@keyframes sc-lantern-flame`) and top metal notch indicator.
- **Primer Banner with Royal Wax Seal & Page Edge (`packages/app/src/TutorialBanner.tsx`, `packages/app/src/theme.css`)**:
  - Tutorial banner upgraded to look like imperial vellum with a deckled page edge, gold embroidery stitch border, and ruby wax seal medallion.
  - Action buttons ("Done with this step" and "Skip primer") given prominent high-contrast finishes to preserve immediate readability against parchment.
- **HUD Input Styling Preserved**:
  - Did not restyle form inputs to white; form elements retain consistent dark HUD styling.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Full test suite passes: 220 sim tests, 94 render & HUD unit tests.
  - Clean production build with Vite (`npm run build -w @second-crown/app`).

## 2026-09-23 — Upkeep line on Army tab (`wave/upkeep-line`)

- `packages/app/src/UpkeepLine.tsx` (new, display only): "Upkeep · N mouths · X food/tick (Y/s)." Mounted under Posts in `ArmyTab.tsx`.
- `packages/sim/src/index.ts`: now re-exports existing read-only `armyMouths` and `upkeepPerTick` from `systems/upkeep.ts`. No logic change; units eat the same.
- No render or server changes.
 
+## 2026-09-23 — Gemini Tired Home Militia on Low/Empty Food Stores (`bakeoff/gemini-upkeep`)
+
+- **Tired Home Militia Meeples on Hold & Units When Food Stores Depleted (`packages/render/src/walkers.ts`, `packages/render/src/index.ts`, `packages/app/src/UnitIcon.tsx`)**:
+  - If player food stores are empty or nearly empty, home militia meeples on the hold and army displays visually slump into a tired posture with dragged weapons and zero banner bounce:
+    - **Food Upkeep Depletion Detection (`isFoodStoresEmptyOrLow`)**:
+      - Self-contained function checking whether food is missing, `<= 0`, or depleted below standing army upkeep demands (`mouths * 0.02 * 50` ticks buffer, minimum 5 food).
+    - **Slumped Meeple Stance & Drooping Brow (`drawWalkerFrame`, `drawCultureWalker`)**:
+      - Torso and head slump down by 2px (`slumpY = 2`).
+      - Drooping exhausted brow line drawn across eyes/face.
+      - Shield hangs low at the hip (`-3 + slumpY`).
+    - **Low Dragged Weapons & Suppressed Banner Bounce (No Banner Bounce)**:
+      - Spear/lance dragged low along the ground (`moveTo(facing * 3, 1)`, `lineTo(facing * 4, -10)`).
+      - Pennants hang limp and sagged; coordinates remain completely static across walk animation frames 0, 1, 2 (**zero banner bounce**).
+    - **Culture-Kit Adaptations**: Western, Cedar Kin, Sand Banner, Wind Host (Steppe), and Tide Clans all feature tailored tired postures and suppressed banner bounce.
+    - **Full Food Stores Unchanged**: Alert upright posture and energetic banner bounce preserved when food stores are sufficient.
+    - **App Visuals (`UnitIcon.tsx`, `ArmyVisual.tsx`, `WarLivingStrip.tsx`)**:
+      - `UnitIcon` supports `tired?: boolean` slumping clubs and tunics.
+      - `ArmyVisual` passes `tired` to company cards and marching squad rows.
+      - `WarLivingStrip` slumps the Royal Standard Bearer and suppresses royal banner wave when food is low.
+- **Invariants & Preservations**:
+  - `git diff main -- packages/sim server` strictly 100% empty.
+  - Zero changes to camera math, projection, or click hit-testing.
+  - Full test suite passes: 216 monorepo tests, 92 tests in `@second-crown/render` (+5 new tests covering empty/low food detection, slumped coordinates, suppressed banner bounce, and culture kits).
+  - Clean production build in `@second-crown/app`.
+
 ## 2026-09-23 — Gemini Rim Watchtowers Taller with Beacon & Scaffolding (`bakeoff/gemini-towers`)
+
+- **Rim Watchtowers & Unfinished Scaffolding (`packages/render/src/buildings.ts`)**:
+  - Finished watchtowers on the rim now read taller with a small beacon, and unfinished towers stay scaffolding:
+    - **Elevated Rim Profile (`buildingHeight`, `drawIsometricBuilding`)**:
+      - Extended `buildingHeight` to accept optional `(gx, gy)` coordinates. Rim watchtowers resolve to height `44 + heightBoost` (vs interior `34 + heightBoost`), rising prominently above walls (20px) and gates (24px).
+      - Extended Western stone shaft with multi-level arrow slit tiers and stone corbel belt course.
+    - **Small Signal Beacon**:
+      - Elevated iron brazier basket cage with animated beacon fire (`0xf97316`), inner hot ember (`0xfacc15`), radiant beacon illumination halo (`0xfde047`), and floating ember sparks.
+      - Culture kits feature tailored beacons: Cedar beacon cage with signal fire, Sand minaret golden cupola beacon with crimson pennant, Steppe signal pylon with coals and smoke, and Islands maritime beacon lens and halo.
+    - **Unfinished Towers Stay Scaffolding (`drawWatchtowerScaffolding`)**:
+      - When `complete === false`, watchtowers render as timber construction scaffolding towers across Western and all 4 culture kits:
+        - Heavy corner timber upright standards, multi-tier horizontal ledger rails, and diagonal X-braces with rope lashings.
+        - Planking staging platforms at mid-height and top levels with stacked materials.
+        - Side access ladder and cantilevered builder's hoist boom with pulley wheel, dangling rope, and hoisted ashlar block.
+        - Low WIP masonry footings and mortar bucket.
+        - Completely suppresses finished roofs, pennants, and beacon fire.
+        - Exempted watchtowers from `drawCrackedStoneOverlay`, ensuring unfinished towers stay authentic scaffolding.
+- **Invariants & Preservations**:
+  - `git diff main -- packages/sim server` strictly 100% empty.
+  - Zero changes to camera math, zoom, or tile click hit-testing.
+  - Full test suite passes: 216 monorepo tests, 87 tests in `@second-crown/render` (+6 new tests covering rim height, beacons across cultures, scaffolding details, and rim scaffolding scale).
+  - Clean production build in `@second-crown/app`.
+
 ## 2026-09-22 — Gemini Scarred Buildings with Cracked Stone & Smoke Suppression (`bakeoff/gemini-scar`)
+
+- **Scarred / Knocked-out Buildings with Cracked Stone & Smoke Suppression (`packages/render/src/buildings.ts`)**:
+  - Buildings with `completesAtTick !== null` (knocked out by siege strikes, or under build/repair) now render as solid, battered structures with rich cracked stone detailing and complete suppression of work-in-progress smoke puffs:
+    - **Cracked Stone Overlay (`drawCrackedStoneOverlay`)**: Replaced the placeholder under-construction scaffolding overlay with a comprehensive cracked stone presentation:
+      - **Primary Structural Fissures**: Jagged shadow crevice fault lines (`0x0f172a`) paired with offset light stone highlight ridges (`0xcbd5e1`) that zig-zag down the wall facets across masonry courses, accompanied by branching diagonal stress fractures.
+      - **Transverse Masonry Fractures & Roof Cleave**: Secondary hairline cracks scoring opposing facets and cleaved notches splitting the roofline/eave coping.
+      - **Radial Impact Blowout Crater**: Dark scorch shadow halo, pulverized stone crater depression, bright shattered stone fleck highlights, and radiating micro-fracture spokes simulating a direct siege artillery impact strike.
+      - **Fallen Masonry Rubble & Debris Chunks**: 3D faceted isometric stone blocks sheared from the walls lying at the ground footing/plinth with cast shadows, lit top faces, and shaded side facets, surrounded by scattered debris pebbles.
+      - **Culture-Adapted Palettes**: Material palettes adapt automatically across culture kits (granite/slate for western, desert sandstone for sand, weathered shale/basalt for steppe, river rock/timber for cedar, and reef limestone/coral for islands).
+      - **Deterministic Stability**: Fissure paths and rubble placements use a deterministic PRNG seeded by tile coordinates `(gx, gy)` and building height, giving stable, diverse fracture patterns across the hold.
+    - **Complete Smoke & Flame Suppression**:
+      - Suppressed chimney smoke in Western farm, cottage, and infirmary.
+      - Suppressed culture smoke puffs across Cedar farm, cottage, keep, chapel (incense), and infirmary, as well as Steppe farm, cottage, keep, infirmary, and watchtower (signal smoke pylon).
+      - Extinguished active forge flame in siege workshop and beacon braziers in watchtower and keep, displaying dormant ash coals instead.
+    - **Solid Stonework Presentation**: Changed base building opacity from 0.45 translucent ghost to solid `1.0` so masonry and cracks read with crisp clarity.
+    - **Finished Buildings Unchanged**: Finished buildings (`completesAtTick === null`) remain 100% untouched with all smoke, decorations, and lighting preserved.
+- **Invariants & Preservations**:
+  - `git diff main -- packages/sim server` strictly 100% empty.
+  - Zero changes to camera math, zoom, or tile click hit-testing.
+  - Full test suite passes: 216 monorepo tests, 81 tests in `@second-crown/render` (+10 new comprehensive test blocks for scarred building presentation, cracked stone overlay, and culture smoke suppression).
+  - Clean production build in `@second-crown/app`.
+
 ## 2026-09-22 — Gemini Connected Rim Walls & Gate Ring on Isometric Hold (`bakeoff/gemini-walls`)

- **Connected Rim Walls & Gate Ring (`packages/render/src/buildings.ts`)**:
  - Rim walls and the gatehouse now render as a continuous, unified defensive ring on the isometric hold view with gap-free curtain spans:
    - **Gapless Continuous Curtain Runs**: For contiguous wall runs (`hasPrev && hasNext`), wall segments span cleanly from neighbor boundary to neighbor boundary (`bPrev` to `bNext`). Features continuous stone foundation plinths, vertical curtain faces with horizontal ashlar mortar scoring, top wall-walk ramparts at height `-h` with planking centerlines, and culture-kit specific crenellations along the outer parapet.
    - **Wall Buttress Pilasters & Torches**: Intermediate wall segments feature a projecting stone buttress pilaster with an arrow loop slit and culture-specific wall fixtures (western animated flame torch sconces, cedar carved beast totems with pitch torches, sand brass oil lanterns with amber glow, steppe horsehair standards, and islands driftwood sea-lanterns with cyan beacons).
    - **Four Corner Bastion Towers**: Grid corners `(0,0)`, `(15,0)`, `(15,9)`, and `(0,9)` feature towering keep bastions (`towerH = h + 5`) with diamond plinths, sunlit/shaded facets, roof platforms, four-sided merlons, arrow loops, and cultural apex banners, cleanly bonding orthogonal wall directions without visual clipping.
    - **Seamless Gatehouse Flanking Wings (`drawGatehouseCurtainWings`)**: Gatehouse curtain wings now span from the left/right flanking bastion towers to the exact tile boundaries (`bLeft` and `bRight`) with identical profile geometry (matching wall-walk height, width, plinth, and merlons), creating a seamless transition where the defensive curtain meets the gatehouse.
    - **Terminal Pier End Caps**: Unconnected wall terminals (`hasPrev` or `hasNext` false) cleanly terminate with a fortified terminal pier and merlon post instead of open hollow cross-sections; isolated walls render as compact defensive bastion blocks.
    - **Perimeter Ground Foundation Shadow**: Tailored ambient ground footprint shadows along the rim to prevent individual isolated diamond cutouts or awkward southeast diagonal shadow breaks under wall runs.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or tile click hit-testing.
  - Full test suite passes: 216 monorepo tests, 71 tests in `@second-crown/render` (+3 new comprehensive test blocks for closed 48-tile ring, partial runs, and 4-edge gatehouse wings).
  - Clean production build in `@second-crown/app`.

## 2026-09-22 — Gemini Red Warband Meeple for Hostile Incoming Marches (`bakeoff/gemini-incoming`)

- **Distinct Red Warband Meeple (`drawRedWarbandMeeple` in `packages/render/src/tokens.ts`)**:
  - Hostile incoming marches advancing on player territory or traversing the board now display a menacing, hulking red warband meeple clearly distinct from player war marches, scout runners, gather carts, and garrison encampments:
    - **Spiked Blackened Iron Pedestal**: Heavy faceted iron pedestal base flanked by spiked flange studs and an illuminated crimson danger ring (`0xdc2626`).
    - **Hulking Iron Torso & Blood-Red Tabard**: Broad angular blackened iron breastplate (`0x27272a`) draped in a blood-red warband surcoat (`0x991b1b`) with crossed heavy iron harness straps and central skull/stud medallion.
    - **Tiered Spiked Pauldrons**: Aggressive tiered iron shoulder guards flaring outward on both flanks.
    - **Horned Iron War Helm**: Menacing dark iron Greathelm crowned with two sweeping curved demonic horn spikes (`0x52525b`).
    - **Glowing Crimson Visor**: Deep shadowed eye-slit cavity with a pulsing crimson eye corona and dual burning white/red specular pupil hot spots.
    - **Wicked Barbed Poleaxe & Ragged War Pennant**: Tall blackened shaft carrying a jagged, barbed halberd axe head with a razor cutting bevel and a violently fluttering ragged crimson/black battle pennant.
    - **Spiked Heater Shield**: Heavy off-hand iron-trimmed heater shield with central spiked iron boss.
    - **Hostile Threat & ETA Badge**: Floating blackened iron pill badge with skull hazard insignia and pulsing crimson threat LEDs indicating impending impact.
    - **Rival Realm Integration**: Automatically incorporates realm heraldic palettes (`realmTokenPalette`) for the war pennant and shield trims when the hostile march belongs to a rival kingdom (`k_silk`, `k_ash`, `k_frost`, `k_tide`, etc.).
  - **March Classification & Identification (`isIncomingMarch`)**:
    - `isIncomingMarch` safely identifies all hostile incoming threats (`m.realmId !== "player"` and not scout/gather/garrison), cleanly separating enemy warbands from player columns.
    - Re-exports `drawWarbandMeeple` as an alias for flexible integration.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or province tile click hit-testing.
  - Full test suite passes: 216 monorepo tests, 68 tests in `@second-crown/render` (+3 new comprehensive test blocks for `isIncomingMarch`, `drawRedWarbandMeeple`, and board march rendering).
  - Clean production build in `@second-crown/app`.

## 2026-09-22 — Gemini Posted Garrison Tent & Banner Meeple (`bakeoff/gemini-garrisons`)

- **Distinct Tent & Banner Meeple for Posted Garrisons (`packages/render/src/tokens.ts`)**:
  - Outpost flag tiles with a posted garrison now show a distinctive, compact military encampment meeple clearly separate from gather carts, stealth scouts, and war march pedestals:
    - **3D Pitched Pavilion Tent**: High-tensile canvas ridgepole pavilion with shadowed left pitch, sunlit right gable, timber ridgepole, taut guy ropes stretching to timber ground pegs, and culture-colored valance trim.
    - **Glowing Hearth / Lantern Interior**: Arched dark entryway revealing a warm golden lantern glow (`0xfef08a`, `0xf59e0b`) radiating candlelight from inside the shelter.
    - **Leaning Defensive Armaments**: Steel-tipped guard spear/halberd and an iron-bossed heraldic heater shield leaning ready beside the encampment entrance.
    - **Elevated Royal Heraldic War Banner**: Hardwood flagpole topped with a gilded finial and waving royal swallowtail standard emblazoned with a golden garrison chevron charge.
    - **Floating Garrison Readiness Crest**: Fortified obsidian shield badge hovering above the pavilion indicating garrison presence, with golden rank studs reflecting garrison defensive strength.
    - **Culture Kit Responsive**:
      - `western`: Royal blue canvas valance, steel halberd, gold finial, and heater shield with gold rim.
      - `cedar`: Woodland forest green pavilion, dark timber ridgepole, red huntsman plume on flagpole, and oak stakes.
      - `sand`: Desert nomad pavilion with scalloped amber cloth, sun brass finial, and round bronze buckler shield.
      - `steppe`: Conical felt yurt dome with horsehair flagpole tuft and round shield.
      - `islands`: Marine blue pavilion with ocean pearl finial and naval wave heraldry.
  - **Guarded vs Unguarded Outpost Clarity**:
    - Provinces with posted garrisons (`getPostedGarrison(state, provinceId).posted`) display the fortified tent + banner encampment meeple.
    - Unguarded outposts / territory claims display a solitary wooden boundary marker stake with a fluttering pennant flag, making undefended borders immediately obvious at a glance.
  - **Garrison Deployment & Recall Marches (`isGarrisonMarch`)**:
    - Automatically classifies garrison dispatches (`purpose === "garrison"`) and recalls (`purpose === "garrison_home"`), rendering them with a royal blue and steel/gold garrison deployment route trail and fortified outpost reticle.
    - Marching garrison columns render with the distinct tent + banner meeple in animated marching mode with vertical bob.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or province tile click hit-testing.
  - Full test suite passes: 216 monorepo tests, 65 tests in `@second-crown/render` (+5 new comprehensive test blocks for garrison status, march classification, meeple rendering, board provinces, and multi-march routes).
  - Clean production build in `@second-crown/app`.

## 2026-09-22 — Gemini Reconnaissance Scout Cloak & Spy Meeple (`bakeoff/gemini-scouts`)

- **Distinct Cloak/Spy Meeple for Scout Columns (`packages/render/src/tokens.ts`)**:
  - Scout columns exploring uncharted provinces on the isometric board now use an iconic, agile spy/ranger meeple clearly distinct from heavy military war marches and agrarian gather carts:
    - **Deep Shadowed Hooded Cowl**: Deep shadow-cast facial cavity concealing the operative's identity, pierced by glowing radiant cyan scout eyes (`0x38bdf8`) with a specular starlight slit scanning the frontier.
    - **Billowing Ranger Stealth Cloak**: Midnight slate mantle (`0x0f172a` tinted by culture) trailing behind the runner with dynamic flapping physics across stride frames (`frame 1` & `frame 2` lift up in the wind; `frame 0` drapes gracefully), silver cloak clasp pin, and moonlit hem highlights.
    - **Brass Spyglass / Monocular Telescope**: Held forward in the scout's outstretched lead hand, featuring polished brass tubing, brass eyepiece and objective rings, and a glinting glass lens with a bright sky reflection flare.
    - **Nimble Running Legs**: Agile stride with leather scout boots and turn-down cuffs animated in a 2-3 frame running gait with zero pedestal, keeping the silhouette grounded and fleet-footed.
    - **Scout Kit Gear**: Leather utility belt with brass buckle and a rolled cartography map scroll sealed with a crimson wax stamp.
    - **Culture Kit Detailing**:
      - `western`: Classic silver-brooched ranger cowl with trailing swallowtail cloak hem.
      - `cedar`: Red huntsman feather pinned to the hood crown.
      - `sand`: Ivory nomad headwrap sash fluttering behind.
      - `steppe`: Fur-trimmed hood rim.
      - `islands`: Marine sailor cowl with cyan sea-shell pearl brooch.
    - **Floating Reconnaissance Status Badge**: Obsidian glass pill with a glowing spyglass/eye icon and travel progress pips.
  - **March Classification & Recon Route Trails (`isScoutMarch`)**:
    - Automatically classifies scout missions (`purpose === "scout"` or `id` starting with `m_scout_`), ensuring scout marches to resource node tiles are never misclassified as gather trips.
    - **Reconnaissance Route Trails**: Renders with stealth midnight cyan glowing trail and crisp starlight core, leading to a 4-point compass rose reticle and vision eye target indicator on the destination province.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or province tile click hit-testing.
  - Full test suite passes: 216 monorepo tests, 60 tests in `@second-crown/render` (+3 new comprehensive test blocks for scout classification, meeple rendering, and multi-march board rendering).
  - Clean production build in `@second-crown/app`.

## 2026-09-22 — Gemini Resource Node Dynamic Stock Piles (`bakeoff/gemini-nodes`)

- **Dynamic Resource Node Stock Piles (`packages/render/src/tokens.ts`)**:
  - Resource nodes on the isometric board now display a dedicated, material-specific stock pile beside their work station that visibly empties as the node stock drains:
    - **Woodcut (`woodcut`)**: Sturdy timber skid rails supporting stacked pine logs with dark bark and golden heartwood growth rings. Transitions dynamically across 4 volume tiers:
      - *Full (ratio >= 0.65)*: 6 logs stacked 3 tiers high with retaining end stakes and golden dust sparkle.
      - *Medium (0.35 <= ratio < 0.65)*: 4 logs stacked 2 tiers high.
      - *Low (0.10 <= ratio < 0.35)*: 2 lone logs resting flat on the skids with loose wood shavings.
      - *Depleted / Dry (ratio < 0.10)*: Zero logs; bare timber skid rails on sawdust ground with a soft pulsing amber/red depletion alert dot when empty (`ratio <= 0`).
    - **Quarry (`quarry`)**: Excavated gravel bed with dressed ashlar granite masonry blocks displaying 3D sunlit facets, shaded walls, and chisel bevels:
      - *Full (ratio >= 0.65)*: 6 dressed ashlar blocks stacked in a stepped pyramid with specular chisel glint.
      - *Medium (0.35 <= ratio < 0.65)*: 4 blocks stacked in 2 tiers.
      - *Low (0.10 <= ratio < 0.35)*: 2 lone blocks resting on gravel with loose stone rubble chips.
      - *Depleted / Dry (ratio < 0.10)*: Zero blocks; bare excavated gravel pit with chisel scoring and a pulsing depletion alert pip when empty.
    - **Field (`field`)**: Woven burlap threshing pad with plump harvest grain sacks tied with twine knots and golden wheat sprigs:
      - *Full (ratio >= 0.65)*: 5 plump harvest sacks stacked high with wheat ear highlights.
      - *Medium (0.35 <= ratio < 0.65)*: 3 sacks nestled together.
      - *Low (0.10 <= ratio < 0.35)*: 1 lone sagging sack with scattered chaff seeds.
      - *Depleted / Dry (ratio < 0.10)*: Zero sacks; bare trampled threshing cloth with a pulsing depletion alert pip when empty.
    - **Ruins (`ruins`)**: Cracked flagstones with an iron-banded treasure chest overflowing with gold bullion and jewels when stocked, or an open empty picked-clean chest when looted.
  - **Work Station Facility Landmarks (`drawResourceNode`)**:
    - Each node pairs its dynamic stock pile on the right (`cx + 5, cy + 1`) with an evocative labor landmark on the left (`cx - 5, cy`):
      - *Woodcut*: Root-flared tree stump with an embedded steel felling broadaxe and an A-frame timber sawbuck.
      - *Quarry*: Stratified granite rock wall with exposed bedrock seams and a heavy double-pointed quarry pickaxe.
      - *Field*: Standing golden wheat sheaf bundle tied with a crimson waist cord and an embedded crescent reaping sickle.
      - *Ruins*: Weathered classical stone archway with fluted column drums and cracked lintel.
  - **Stock Resolution Helper (`getNodeStockInfo`)**:
    - Resolves stock directly from sim (`nodeStock(state, provinceId)` and `nodeStockMax(p.node)`) or `state.flags[\`node_stock_${p.id}\`]`, normalizing cleanly to `ratio` in `[0, 1]`.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or province tile click hit-testing.
  - Full test suite passes: 216 monorepo tests, 57 tests in `@second-crown/render` (+4 comprehensive test blocks for stock pile tiers and node rendering).
  - Clean production build in `@second-crown/app`.

## 2026-09-22 — Gemini Distinct Gather Columns vs War Marches (`bakeoff/gemini-gathers`)

- **Distinct Cart & Sack Meeple for Gather Columns (`packages/render/src/tokens.ts`)**:
  - Implemented `drawGatherColumnMeeple` giving gather columns on the isometric board a distinct, highly readable non-military meeple silhouette:
    - **Wheeled Cart Chassis**: Sturdy timber freight bed with iron corner brackets, heavy iron axle, and rolling spoked wheels with iron rim tires and bronze axle hubs that rotate with movement frames.
    - **Burlap Cargo Sacks**: Bulging woven burlap sacks with tied twine knots stacked high in the cart bed.
    - **Resource Cargo Overlays**: Dynamic visual cargo rendered atop the sacks matching destination node types:
      - `field`: Golden sheaf of wheat stalks and harvest ears.
      - `woodcut`: Rough-hewn pine logs with bark and cut rings.
      - `quarry`: Dressed ashlar granite stone blocks with chisel facets.
      - `ruins`: Gilded treasure chest with golden bullion and coin glints.
    - **Harnessed Draft Mule / Pack Animal**: Animated pack animal leading the cart in front with harness shafts, bridle straps, alert pricked ears, and a 2-3 frame walking leg gait matching column travel ticks.
    - **Culture Kit Adaptations**: Timber bed, wheel spokes, and mule harness accents dynamically adapt to regional culture palettes (`western`, `cedar`, `sand`, `steppe`, `islands`).
    - **Gather Status Pill**: Semi-transparent dark obsidian floating indicator showing active harvest progress pips (`outbound`, `gathering`, `returning`).
  - **March Classification & Distinct Trails (`isGatherMarch`)**:
    - Automatically classifies marches as gather operations (`kind === "node"`, `purpose === "gather"`, or targeting resource node provinces `field`, `woodcut`, `quarry`, `ruins`) vs military war marches (`kind === "camp"`, `kind === "hold"`).
    - **Gather Columns**: Render with soft emerald/harvest amber pastoral supply route trails and a gentle golden node harvest indicator.
    - **War Marches**: Retain tactical battle pedestals (walnut/faction ring for player, dread iron/danger ring for rival), iconic unit weapon silhouettes, high-contrast war route trails, and red targeting reticles.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or province tile click hit-testing.
  - Full test suite passes: 216 monorepo tests, 53 tests in `@second-crown/render` (+4 comprehensive test blocks for gather meeples and trails).
  - Clean production build in `@second-crown/app`.

## 2026-09-22 — Gemini Isometric Hold Citizen Walkers (`bakeoff/gemini-walkers`)

- **2-3 Frame Pixel Walkers & Job Tools (`packages/render/src/walkers.ts`)**:
  - Citizens walking the isometric hold village now read as authentic 2–3 frame pixel walkers with distinct, high-contrast tools for the hold's 4 core resource works:
    - **Farm (`farm`)**: Peasant wide-brim straw sun hat with sunny crown highlight and rustic band, harvest amber tunic with rope waist twine, 3-tined forged iron pitchfork with steel tips that tilts with the stride, and a golden sheaf of harvested wheat stalks nestled on the hip.
    - **Wood (`wood`)**: Forester/huntsman felt cap with red pheasant quill feather, forest green tunic with dark leather shoulder baldric, heavy felling broadaxe with bearded iron head and razor-sharp specular steel cutting bit that flashes on the swing, and a rough-hewn pine timber log slung over the shoulder with exposed ring core.
    - **Stone (`stone`)**: Protective quarry dust cowl/hood, heavy split-cowhide mason apron with iron belt buckle over stone-grey tunic, double-pointed heavy quarry pickaxe with long curved forward piercing beak and rear chisel striker, and a hand-hewn square granite ashlar block carried on the hip with chisel highlights.
    - **Gold (`gold`)**: Royal midnight navy velvet tunic with gleaming gold waist sash and polished gold buckle, miner/assayer leather headband with glowing golden forehead reflector lamp, gilded prospector's pick with golden steel head and flashing tip, and an iron prospecting pan filled with raw gold dust, bullion bar, and an animated 2–3 frame specular gold star twinkle.
  - **Dynamic Tool Resolution (`toolForCitizen`, `resolveWalkerTool`)**:
    - Automatically links citizen jobs and work tile building types (`farm`/`granary` → farm pitchfork; `lumber_camp`/`sawmill` → wood broadaxe; `quarry`/`mason` → stone pickaxe; `gold_mine`/`mint` → gold prospector pick & pan).
    - Default presentation pool (8 citizens) rotates across all four job tools (`farm`, `wood`, `stone`, `gold`) so the hold feels active with industry from the very first tick.
  - **Culture Kit Adaptations (`drawCultureWalker`)**:
    - Supports non-western culture kits (`cedar`, `sand`, `steppe`, `tide`) by tinting tool handles and stonework with culture timber and stone palettes while preserving culture-specific headwear and cloaks.
  - **Authentic 2-3 Frame Animation Physics**:
    - Frame 0 (planted / neutral): 0px bob, legs centered under body, tools in neutral carry pose.
    - Frame 1 (forward step): 1px bob up, forward leg extends, lead arm swings forward, tool tilts into the stride catching specular light.
    - Frame 2 (opposite step): 1px bob up, opposite leg extends, lead arm swings back, tool head flashes/sparkles.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zero changes to camera math, zoom, or tile click hit-testing.
  - Full test suite passes: 215 in `@second-crown/sim`, 49 in `@second-crown/render` (+5 new test blocks).
  - Clean production build in `@second-crown/app`.


- **Miniature Keeps Readability on Diamond Board (`packages/render/src/tokens.ts`)**:
  - Added ground contact footprint shadows (`0x050403`, alpha 0.62) to cleanly detach miniature keeps from textured, height-mapped 3D terrain relief.
  - Added stepped foundation plinths with crisp dark contour outlining across all culture kits.
  - Enhanced facet lighting contrast: bright sunlit left facets with corner quoins, masonry seams, and shingle highlights vs deep cool shaded right facets with vertical dividing corner seams.
  - Culture kits:
    - `western`: Heavy dressed ashlar talus plinth, granite walls with alternating corner quoins, corbelled watch bartizans with golden finials, arched portcullis gate, warm candlelit window with ambient halo, and waving swallowtail royal banner.
    - `cedar`: Riverstone plinth with individual stone outlines, golden cedar cross-lap logs, steep shake roof with shingle texture highlights, golden eagle ridgepole finials, and warm hearthfire doorway.
    - `sand`: Terraced sandstone plinth, radiant ivory limestone hold, sharp sawtooth merlons, lookout minaret turret with specular dome glint and crescent spire, and horseshoe arched portal with keystone.
    - `steppe`: Packed earthen kurgan mound with stone rim, royal felt yurt with radial tension ribs, carved timber smoke crown (*shangyrak*), crimson embroidered felt bands, and tall horsehair streamer pole.
    - `islands`: Elevated driftwood/ironwood pilings with cross-bracing, planked wharf deck, multi-tier ocean teal pavilion roof with wave-crest finial, glowing hanging sea lantern, and maritime swallowtail pennant.
    - `rival` (Iron March): Charred basalt foundation talus with corner brackets, cold gunmetal lit wall, obsidian shadow wall, spiked battlements with sharpened steel spike glints, sinister crimson eye-slit gate with dark iron backing, and waving blood-red spiked war pennant.
  - **NPC Hold Faction Escutcheons**: Mounted heraldic realm shields on NPC keep walls displaying `realmPal.pennantColor`, `realmPal.borderColor`, and `realmPal.accentColor`, making NPC holds instantly identifiable by realm at a glance without having to click them.
  - **Player Home Keep Badge**: Rendered a majestic golden coronet crest with pearl jewels above the capital keep tower.
- **Pixel Units & March Pawns Readability (`packages/render/src/tokens.ts`)**:
  - **Faction Pedestal Bases**:
    - Player columns: Turned walnut plinth with beveled base, dual-tier golden and sapphire faction ring (`0xfacc15` / `0x2563eb`), and corner golden studs.
    - Hostile (Rival) columns: Heavy spiked blackened iron pedestal with crimson danger ring (`0xdc2626`) and dark iron rivets.
  - **Iconic Unit Silhouettes across all 8 unit types**:
    - `archer`: High-visibility recurve bow held forward with taut string and nocked bodkin arrow, feathered back quiver, Robin Hood cowl with cockade feather.
    - `spearman`: Towering steel-tipped pike reaching high above the column, culture-styled heraldic shield with metallic rim and boss.
    - `skirmisher`: Poised throwing stance with steel-tipped javelin, back harness with spare javelins, off-arm target buckler.
    - `cavalry`: Muscular warhorse with animated 2-frame galloping stride, hooves, saddle caparison with golden trim, mounted armored lancer with couched lance and fluttering lance pennon.
    - `knight`: Polished silver plate armor, Greathelm with cross-visor and waving chivalric plume, heavy heraldic heater shield with golden cross, upright broadsword.
    - `siege`: Heavy timber bed with iron corner brackets, studded wheels with bronze axle hubs, A-frame gantry, pivoting throwing beam with iron counterweight and stone projectile.
    - `champion`: Billowing royal mantle with golden border, golden spiked coronet helm, and massive two-handed claymore with glowing azure runic edge and power pulse.
    - `militia`: Peasant levy tunic and coif, spiked knotty oak war club with steel studs, and banded target buckler.
  - **Hostile March Meeples**: Blackened iron dreadplate with spiked pauldrons, horned greathelm, glowing crimson eye-slit with ambient corona, jagged halberd axe head, and tattered blood-red war pennant.
  - **Floating March ETA Badge**: Dark obsidian glass background with drop shadow, sharp unit accent border, and cleanly spaced glowing progress timer dots.
  - **Route Trails**: Two-tone glowing pulse with high-contrast inner core and concentric target crosshair reticle.
- **Claimed Territory Outposts**:
  - Enhanced player outposts with ground contact shadows, detailed expedition shelter tents with entrance flaps, and waving royal swallowtail banners.
  - Enhanced NPC outposts with ground shadows, realm-colored territory flags, and iron-banded supply crates.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zooming, pan, tile clicks, building placement/upgrades, holidays, and dim lanterns remain completely preserved.
  - Full test suite passes: 214 in `@second-crown/sim`, 44 in `@second-crown/render` (+2 new test blocks).
  - Clean production build in `@second-crown/app`.

## 2026-09-21 — Gemini Lords Mobile Overworld & Height-Mapped Tiles (`bakeoff/gemini-overworld`)

- **Lords Mobile 3D Overworld Map (`packages/render`)**:
  - `terrainElevation`: Added vertical elevation thickness mapping across all 6 board terrain types: peaks tower highest (13px), hills form stepped highland contour terraces (9px), wastes feature cracked basalt cliffs (8px), woods form elevated loam embankments (6px), plains form rich sod terraces (5px), and shores meet coastal sea shelves (3px).
  - `paintTileHeightFace`: Stratified vertical cliff faces with light/shadow facets, vertical granite chisel clefts and snowmelt gullies (`peak`), horizontal sedimentary strata lines and overhanging highland sod (`hill`), dark loam and dangling gnarled tree roots (`wood`), agricultural loam and fine rootlets (`plain`), vertical basalt columns with animated pulsing molten magma fissures (`waste`), and wave-cut sandstone notches with frothing surf spray (`shore`).
  - Taller relief artwork for each terrain feature on the top plateau (towering arête mountain massifs with cirque glaciers, multi-tier evergreen pine groves with taller monarch spires, stepped contour knolls, bubbling caldera vents, and breaking coastal surf).
- **Miniature Pixel Keeps on Board Holds (`packages/render`)**:
  - `drawMiniatureKeep`: Replaced generic flat 14×11 rectangle with authentic miniature scale (`~0.42x`) pixel keeps reusing the culture kit silhouettes:
    - `western`: Ashlar stone tower with twin corner bartizans, merlon battlements, iron portcullis, candlelit high royal window, heraldic shield, and waving royal standard.
    - `cedar`: Sturdy timber longhouse keep on riverstone plinth with cross-lap logs, steep shake roof, golden eagle ridgepole finials, corner watchposts, and forest pennant.
    - `sand`: Sunbleached limestone quadrangle keep with parapet flat roof, observation minaret turret, and desert silk standard.
    - `steppe`: Circular felt-roof great hall on earthen mound with conical dome, timber door frame, and horsehair streamer standard.
    - `islands`: Elevated stilt pile-house keep on driftwood pilings with woven pavilion roof, hanging sea lantern, and ocean pennant.
    - `rival` (Iron March): Spiked blackened iron fortress keep with angular iron bastion walls, serrated spiked battlements, narrow glowing crimson eye-slit gate, and blood-red war standard.
    - Neutral/unclaimed: Weathered ancient stone keep ruins.
- **Fog as a Height Veil (`packages/render`)**:
  - `paintFogHeightVeil`: Unscouted provinces rise as billowing volumetric cloud plateaus with 3D drop shadow, shaded vapor strata in the height face, undulating cloud crests, shifting mist tendrils, and faint cartographer markings.
- **Full-Chrome Canvas Presentation (`packages/app` & `packages/render`)**:
  - `theme.css`: Removed `max-width: 560px` restriction on `.sc-map-canvas`, setting `max-width: 100%` so the canvas expands cleanly across the full chrome container (`maxWidth: 900px`).
  - `createMapRenderer`: Ensures canvas style width fills 100% dynamically without fixed pixel clamping.
- **Modular Split of `packages/render`**:
  - Split 7,921-line monolithic `index.ts` into modular, focused files:
    - `src/camera.ts`: camera viewport, zoom bands, projection, coordinate conversion, province token bounds, table rim.
    - `src/tiles.ts`: terrain elevation, height faces, fog height veil, isometric ground, rim fort navigation.
    - `src/buildings.ts`: culture palettes, theme visuals, isometric building drawers across all 21 types and 5 culture kits.
    - `src/tokens.ts`: miniature pixel keep drawers, board provinces painter, march columns, gather carts, province inspect plaque.
    - `src/walkers.ts`: citizen job mapping, destination picking, 2-3 frame animation cadence.
    - `src/index.ts`: public re-exports and MapRenderer factory.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` strictly 100% empty.
  - Zooming, tile clicks, building placement/upgrades, holidays, and dim lanterns remain completely preserved.
  - Full tests pass: 195 in `@second-crown/sim`, 42 in `@second-crown/render` (+4 new tests).
  - Clean build in `@second-crown/app`.

- **Hold Building Silhouettes (`packages/render`)**:
  - `walls`: Distinct interior block ramparts and rim curtain walls + parapet merlons across all 4 cultures: riverstone log palisade (`cedar`), sandstone rampart with sawtooth merlons (`sand`), rammed-earth wattle hurdle rampart with horsehair streamers (`steppe`), and coral/driftwood stilt wall (`islands`). Western ashlar stone untouched.
  - `gate`: Distinct gatehouses and arches: cedar log blockhouse (`cedar`), horseshoe-arched sandstone portal (`sand`), leather-wrapped pylon gateway (`steppe`), and driftwood/bamboo gatehouse with bamboo portcullis (`islands`). Western bastion towers untouched.
  - `chapel`: Spirit grove totem lodge (`cedar`), sandstone sun sanctuary with cupola dome (`sand`), open-sky Tengri cairn altar (`steppe`), tidal stone shrine with giant clam font (`islands`). Western gothic chapel untouched.
  - `infirmary`: Dropped generic red cross for all non-western cultures: woodland herbalist lodge with hot tub (`cedar`), bimaristan courtyard hospital with cooling fountain (`sand`), nomad shaman yurt with wormwood smoke braziers (`steppe`), slatted reef apothecary with nautilus emblem (`islands`). Western red-cross hospice untouched.
  - `siege_workshop`: Cedar logging yard ram/catapult (`cedar`), desert mangonel arsenal (`sand`), war arba wagon workshop (`steppe`), shoreline outrigger artillery dock (`islands`). Western carriage yard untouched.
  - `watchtower`: Cedar trestle lookout with beacon cage (`cedar`), sandstone minaret with observation balcony (`sand`), four-legged signal smoke pylon (`steppe`), driftwood/bamboo stilt lighthouse (`islands`). Western turret untouched.
  - `barracks`: Cedar log warrior lodge (`cedar`), colonnaded sandstone barracks (`sand`), three-yurt war camp (`steppe`), open coral/bamboo stilt pavilion (`islands`). Western soldier hall untouched.
  - `stables`: Split-rail cedar paddock (`cedar`), domed equestrian pavilion (`sand`), steppe horse paddock (`steppe`), coastal stilt pen (`islands`). Western stable untouched.
  - `archery_range`: Forest stump range (`cedar`), silk-canopied desert pavilion (`sand`), mounted nomad ring-target track (`steppe`), beachside spear deck (`islands`). Western butt range untouched.
- **Unit Silhouettes (`UnitIcon.tsx` in `packages/app`)**:
  - `archer`: Woodland marksman with flatbow (`cedar`), turban composite reflex bowman (`sand`), conical cap horn bowman (`steppe`), reed-hat daikyu bamboo marksman (`islands`).
  - `skirmisher`: Fur hood tomahawk stalker (`cedar`), keffiyeh javelin thrower with red tassels (`sand`), nomad dart outrider (`steppe`), reef diver with barbed harpoon (`islands`).
  - `cavalry`: Boreal bay charger with boar lance (`cedar`), cream Arabian courser with silk banner lance (`sand`), dun steppe pony with horsehair streamer lance (`steppe`), slate tide mount with trident polearm (`islands`).
  - `knight`: Hearthguard with antler helm and oak-leaf shield (`cedar`), Mamluk in mirror armor with sunburst sipar and shamshir (`sand`), Kheshig in lamellar coat with tamga shield and kilij (`steppe`), Tide Sentinel in pearl-shell armor with wave shield and leiomano (`islands`).
  - `siege`: Cedar log ram/trebuchet with river-stone basket (`cedar`), desert mangonel with flaming Greek fire pot (`sand`), war arba wagon cart with sandbag counterweight (`steppe`), bamboo catamaran shore catapult with volcanic pumice (`islands`).
  - `champion`: High Chieftain with antler emerald crown and radiant green blade (`cedar`), Sultan with ruby turban-crown and blazing sun-scimitar (`sand`), Khagan with winged falcon crown and lightning saber (`steppe`), Tide Sovereign with ray crown and aqua tidestrike trident (`islands`).
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` is 100% empty.
  - Western Crown Marches hold buildings, curtain walls, and army unit icons remain 100% untouched.
  - Full tests pass: 119 in `@second-crown/sim`, 38 in `@second-crown/render`.
  - `npm run build -w @second-crown/app` builds cleanly.

## 2026-09-08 — Gemini Leftover Kits: Hold Building Art, Gold Mine & Market Culture Silhouettes, Column Kits (`bakeoff/gemini-holdrest`)

- **Hold Building Art & Silhouettes (`packages/render`)**:
  - Aliased `lumber` to `lumber_camp` in `drawIsometricBuilding`: both IDs render identically across all kits.
  - Dedicated hold art for `infirmary`: half-timbered hospice hall on stone plinth, red cross emblem on front gable, steep slate roof with candlelit dormer, stone chimney with herbal hearth smoke, courtyard medicinal herb garden (lavender and red poppies), and herbalist water basin bench.
  - Bespoke culture silhouettes for `gold_mine`:
    - `cedar`: River-panning flume, heavy cedar log headframe, gravel sluice box, and nugget wash pan.
    - `sand`: Sandstone canyon adit portal with sunshade awning, rocker box dry winnower, and ore amphorae.
    - `steppe`: Alluvial gravel trench with timber shoring, nomad felt windbreak screen, golden fleece sluice trough, and ironbound spoil chest.
    - `islands`: Coastal reef/cave mine with elevated stilt flume on driftwood pilings, tidal paddle wheel, and wicker black-sand gold baskets.
    - `western`: Classic crag portal, timber headframe, ore tracks, and gold cart untouched.
  - Bespoke culture silhouettes for `market`:
    - `cedar`: Forest log trading post with cedar bark roof canopy, left stall canopy, buckskin/fur pelt rack, berry baskets, and hanging amber lantern.
    - `sand`: Desert souk grand bazaar with mudbrick base, striped crimson & desert gold silk awning, teal silk wing canopy, hanging brass lantern, spice sacks, and date palm baskets.
    - `steppe`: Nomad caravan fair with trade yurt tent canopy, arba two-wheeled trade wagon, kumis flagons, and horsehair standard.
    - `islands`: Shoreline pier market on elevated driftwood boardwalk pilings, thatched palm pavilion canopy with frond fringe, fish drying rack, and woven baskets of pearls and sea glass.
    - `western`: Classic three-canopy grand bazaar with fruit crates untouched.
  - Complete coverage: all 21 IDs from `packages/sim/src/content/buildings.ts` (`farm`, `cottage`, `lumber_camp`, `quarry`, `gold_mine`, `granary`, `sawmill`, `mason`, `market`, `mint`, `barracks`, `stables`, `archery_range`, `academy`, `siege_workshop`, `watchtower`, `chapel`, `infirmary`, `walls`, `gate`, `keep`) plus `lumber` alias render cleanly across all 5 culture kits (`western`, `cedar`, `sand`, `steppe`, `islands`).
- **Board March Columns & Gather Expeditions Culture Kits (`packages/render`)**:
  - Player march meeples (`paintBoardMarches`) dynamically resolve the player hold's active culture kit (`resolveCultureKit(playerCultureId)`):
    - `cedar`: Hooded hunter cowl, buckskin tunic, leaf-blade hunting spear, round cedar bark shield.
    - `sand`: Desert turban with havelock veil, crimson sash, slender lance with red pennon, polished brass sun buckler.
    - `steppe`: Conical spangenhelm with horsehair crest, nomad coat, horsehair collar lance, studded rawhide buckler.
    - `islands`: Woven reed war cap, teal vest, 3-pronged barbed fishing trident, turtle-shell reef buckler.
    - `western`: Classic kettle hat, royal blue tabard, ash spear, brass-boss round shield untouched.
    - Hostile Iron March columns strictly remain red/iron.
  - Gather pack-carts (`paintBoardGathers`) render culture-adapted pack-carts: split-cedar cart with foraging burlap sack (`cedar`), acacia cart with terracotta amphorae (`sand`), two-wheeled arba wagon with wool felt pack (`steppe`), coastal driftwood slip cart with reed baskets (`islands`), or classic timber cart (`western`).
  - Unit visual palette (`unitPalette`): accepts optional `cultureId` and adapts tabard, armor, and accent colors for non-western cultures while preserving default western palettes.
- **Army Visual Culture Kit Propagation (`packages/app`)**:
  - `packages/app/src/ArmyVisual.tsx`: Resolves player culture using `playerCultureId(state)` / `cultureOfRealm(state, "player")` and passes `culture={culture}` to both commander and squad formation `UnitIcon` instances.
  - `packages/app/src/AppShell.tsx`: Unified `CultureContext.Provider` wrapping `ProvinceInspect` and tab contents.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` is 100% empty.
  - Western culture visual assets remain 100% unaltered.
  - Full tests pass: 119 in `@second-crown/sim`, 37 in `@second-crown/render`.
  - `npm run build -w @second-crown/app` builds cleanly.

## 2026-09-08 — Gemini Culture Kits: Distinct Silhouettes for Cedar, Sand, Steppe & Islands (`bakeoff/gemini-kits`)

- **Culture Kit Silhouettes for Hold Buildings (`packages/render`)**:
  - Exported `resolveCultureKit(cultureId)` resolving sim IDs (`western`, `woodland`, `desert`, `steppe`, `tide`) and culture kit names (`cedar`, `sand`, `steppe`, `islands`).
  - Western Crown Marches (`western`) keeps current keep, cottage, farm, lumber, walkers, and UnitIcon 100% untouched.
  - Distinct architectural silhouette changes in `drawIsometricBuilding`:
    - **Keep**:
      - `cedar`: Sturdy timber longhouse keep on riverstone plinth with cross-lap log walls, pitched roof, and carved ridgepole.
      - `sand`: Open quadrangle courtyard keep on sunbleached limestone with flat parapet roofs and inner courtyard opening.
      - `steppe`: Nomadic circular felt-roof great hall on low earth mound with conical tent canopy, timber door frame, and smoke cowl.
      - `islands`: Elevated stilt pile-house keep on timber pilings with driftwood ladder, woven pavilion roof, and hanging sea lantern.
    - **Cottage**:
      - `cedar`: Hewn log cabin with overhanging gables and stone hearth.
      - `sand`: Flat-roof desert adobe dwelling with timber shade canopy.
      - `steppe`: Circular felt yurt/ger with domed roof, felt bands, and low door frame.
      - `islands`: Stilthouse cabin raised above ground on timber piles with reed thatch.
    - **Farm**:
      - `cedar`: Forest split-rail log fenced clearing with dark loam soil and vegetable mounds.
      - `sand`: Terraced irrigation garden with earthen bunds, central water channel, and date palm fronds.
      - `steppe`: Nomad hurdle livestock pen with steppe grasses and sheep hayrack.
      - `islands`: Tidal crop paddy with drying racks and flooded basin lines.
    - **Lumber**:
      - `cedar`: Split-rail logging yard with stacked heavy timber logs, chopping stump, and splitting axe.
      - `sand`: Desert acacia drying yard with lashed lumber poles and desert woodpile.
      - `steppe`: Nomad wagon yard with timber cart axles, wheelwright trestle, and wood sled.
      - `islands`: Coastal timber slipway with net-drying racks, boat timbers, and rope coils.
- **Hold Walkers (`packages/render`)**:
  - `drawCultureWalker`: Villagers and guards feature distinct headwear and gear silhouettes per culture kit:
    - `cedar`: Hooded hunter cowl, buckskin tunic, leaf-spear / woodsman tool.
    - `sand`: Desert turban with draped havelock veil behind, flowing linen robe, crimson sash, slender lance.
    - `steppe`: Pointed nomad cap / conical steel helmet with horsehair plume, double-breasted caftan coat, horsehair lance.
    - `islands`: Woven reed war cap / straw sun hat, sailcloth vest and rope wraps, 3-pronged barbed fishing trident.
- **Unit Icons (`packages/app/src/UnitIcon.tsx`)**:
  - `spearman`:
    - `western`: Untouched steel kettle hat, royal blue tabard over chainmail, ash pike, and round shield.
    - `cedar`: Pointed hunter cowl, fur shoulder mantle, buckskin tunic, broad leaf-blade spear, and cedar bark shield.
    - `sand`: Desert turban with fluttering havelock veil, flowing linen tunic, crimson waist sash, slender lance with red pennon, and polished brass sun buckler.
    - `steppe`: Conical spangenhelm with horsehair crest, nomad caftan coat with gold silk sash, horsehair collar lance, and studded rawhide buckler.
    - `islands`: Woven reed war cap with shell band, teal sailcloth vest, rope wrap kilt, 3-pronged barbed trident, and oval turtle-shell reef buckler.
  - `militia`:
    - `western`: Untouched homespun tunic, cloth coif, and simple wooden club.
    - `cedar`: Woodland hunter hood, buckskin tunic, and heavy carved cedar cudgel.
    - `sand`: Desert turban, flowing linen robe with hanging sash tails, and upright ironwood walking staff.
    - `steppe`: Conical felt cap with fur brim, belted nomad coat (deel), and spiked wooden cudgel.
    - `islands`: Broad-brim woven straw hat, frayed sailcloth tunic with rope belt, and carved boat paddle oar.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` is 100% empty.
  - Western culture visual assets remain 100% unaltered.
  - Full tests pass: 119 in `@second-crown/sim`, 26 in `@second-crown/render`.
  - `npm run build -w @second-crown/app` builds cleanly.

## 2026-09-07 - Astra map gathering PR

Added sim-only map gathering: outbound, loading, return and recall; three resource node profiles; reserved tiles; shared march capacity checked before troop withdrawal; decimal cargo and event-based settlement; tick-stamped action records and additive save flags. Added 11 regression cases. No app/render/server changes. Existing upkeep starvation batching limitation documented in walkthrough.md.


Newest first.

## 2026-09-07 — Gemini Crowns: Distinct NPC Hold Tokens, Culture Tints & World Log Visibility (`bakeoff/gemini-crowns`)

- **Distinct NPC Hold Tokens on Board (`packages/render`)**:
  - `paintBoardProvinces`: Every province with `node === "hold"` occupied by a non-player realm draws a distinct heraldic keep token on the board (`zoom <= 0.70`), not just Iron March.
  - Exported `realmTokenPalette(realmId)` mapping `rival`, `k_silk`, `k_ash`, `k_veil`, `k_glass`, `k_frost`, `k_tide`, `k_ember`, `k_bronze` to canonical crest colors, with deterministic hash fallback.
  - Keeps render stone plinth, corner bartizans, ashlar walls, rivets, fluttering swallowtail banner in realm colors, and heraldic seal. Iron March preserves spiked battlements. Claimed non-hold nodes render a realm claim flag.
  - `paintBoardHighlight` selection pips reflect the realm's accent color.
  - Pure exported helpers: `realmTokenPalette`, `REALM_TOKEN_PALETTES`, `isNpcHoldProvince`.
- **Player Culture Tints (`packages/render` & `packages/app`)**:
  - Reads `playerCultureId(state)` and `CULTURES` from `@second-crown/sim`.
  - Crown Marches (`western`) strictly retains 100% of the original art.
  - Cedar Kin (`cedar`), Sand Banner (`sand`), Wind Host (`steppe`), and Tide Clans (`islands`) tint:
    - Hold keep isometric building: stone walls, bartizans, plinth, lintels, heraldic shield, and royal banner.
    - Hold walkers: villager/miner/guard tunics, tool handles, spear shafts, and guard pennants.
    - `UnitIcon` across all 8 unit classes: tunics, bows/shafts, and shields/armor.
  - In `packages/app`:
    - `UnitIcon.tsx`: `CultureContext` created; `UnitIconProps` accepts optional `culture?: string`, defaulting to context or `"western"`.
    - `AppShell.tsx`: Wrapped tabs in `<CultureContext.Provider value={state ? playerCultureId(state) : "western"}>`. Choosing culture in `CrownTab` via `CulturePicker` dynamically re-tints Army rosters immediately.
    - `WarLivingStrip.tsx`: Passes player culture to player `UnitIcon`s and opponent realm culture (`cultureOfRealm(state, enemyRealmId)`) to opposing `UnitIcon`s.
- **World Log Visibility (`packages/app`)**:
  - `WorldTab.tsx`: Elevated Crown Chronicle to the top of World tab. Category filter pills (`All`, `Claims 🚩`, `Trades ⚖️`, `Wars ⚔️`, `Musters 🛡️`), formatted badges, monospace ticks (`T{e.tick}`), newest entry highlight, and scrollable container. "Holds on the Board" card displays realm crest color swatches matching board tokens.
  - `ChromeDock.tsx` & `useGameEngine.ts`: `useGameEngine` dispatches `sc-world-dispatch` on `state.flags.last_world` updates. `ChromeDock.tsx` renders a live ticker (`📜 WORLD: ...`) in the dock header bar.
- **Invariants & Preservations**:
  - `git diff main -- packages/sim server` is 100% empty.
  - Tests passing: 117 in `@second-crown/sim`, 24 in `@second-crown/render`.
  - App production build clean (`npm run build -w @second-crown/app`).

## 2026-09-07 — Claude Hold Economy: Smaller Raids, Academy, Storehouses (`bakeoff/claude-pace`)

- **Raid haul cut (`packages/sim/src/systems/march.ts`)**: breaking a camp now pays +6 wood (was +20); clearing a woodcut/quarry/field node now pays +5 of the matching resource (was +12). Player wins still call `plantOutpost`.
- **Academy building (`packages/sim/src/content/buildings.ts`, `systems/research.ts`)**: new `academy` building type — no drip production, `wood`/`stone`/`gold` cost, `buildTicks: 130`. Horse lore research now accepts a finished `academy` **or** a finished `barracks` (`needsAny`), so existing barracks-only saves stay unlocked.
- **Storehouses (`packages/sim/src/systems/storage.ts`, new)**: `storageCap(state, res)` gives `food`/`wood`/`stone`/`gold` finite warehouses (base 200/150/150/100, raised per finished `granary`/`sawmill`/`mason`/`mint`); `addCapped` clamps production and raid payouts at the cap so overflow is lost. Chose reusing existing bulk-production buildings over adding a dedicated `storehouse` type — smaller footprint, no new render/app surface needed.
- **Tests**: new `storage.test.ts` plus additions to `march.test.ts`, `research.test.ts`, and `build.test.ts` covering cap growth, clamped gains, batching-independent determinism, the new haul amounts, and the academy fallback path.
- **Sim & App Purity**: `git diff main -- packages/app packages/render server` empty. `tickEngine.ts` untouched — no new tick rate. No new combat resolver, no new unit types. Full `@second-crown/sim` suite (104 tests) and `npm run build -w @second-crown/app` pass.

## 2026-09-07 — Gemini Pixel Army Tab & Board Marching Columns (`bakeoff/gemini-army`)

- **Pixel Walker Style for Army Tab Roster & Visuals (`packages/app`)**:
  - `UnitIcon.tsx`: Replaced flat chip portraits with integer-pixel SVG silhouettes in the authentic aesthetic of hold walkers and buildings (`shapeRendering: "crispEdges"`).
  - Supports 2–3 frame animated marching/idle cadence (`frame = 0 | 1 | 2` cycling 0 → 1 → 0 → 2), directional facing (`facing = 1 | -1`), and faction tabard colors matching hold walkers.
  - Weapons and gear match type:
    - **Militia**: Spear-less peasant levy, coarse homespun tunic (`#854d0e`), rope belt (`#a16207`), cloth coif (`#52525b`), unarmed/cudgel posture.
    - **Spearman**: Steel kettle hat (`#94a3b8` / `#cbd5e1`), royal blue tabard (`#1e40af`), long ash spear with pointed steel spearhead (`#f1f5f9`), and round boss shield (`#1e3a8a` / `#facc15`).
    - **Skirmisher**: Scout green coat (`#15803d`), leather coif (`#5c3818`), throwing javelins with steel barbs (`#cbd5e1`), and arm buckler.
    - **Archer**: Deep forest coat (`#14532d`), feathered cap with quill (`#facc15`), recurve yew longbow (`#854d0e`), taut bowstring, nocked arrow, and back quiver.
    - **Cavalry**: Warhorse mount (`#6b3a19`) with animated galloping hooves, leather saddle, reins, and mounted armored lancer with royal blue tunic, steel helm, and pennant.
    - **Knight**: Full steel plate harness (`#cbd5e1`), great helm with visor eye-slit (`#0f172a`), heraldic crimson heater shield (`#b91c1c`) with golden cross (`#facc15`), steel broadsword, and red mantle.
    - **Siege Engine**: Sturdy timber carriage (`#5c3818`), spoked wooden wheels with iron rims, upright A-frame trestle, and throwing beam with counterweight bucket and granite boulder.
    - **Champion**: Radiant gilded plate (`#f59e0b`), winged royal crown helm (`#fde047`), Tyrian purple tabard (`#581c87`), glowing runic broadsword (`#38bdf8`), and flowing crimson cape.
  - `ArmyTab.tsx`: Transformed unit training section into rich roster cards with animated pixel silhouettes, power ratings, training costs, and flavor blurbs. Dedicated Champion recruitment card with gilded champion silhouette, custom naming input, and recruitment actions.
  - `ArmyVisual.tsx`: Raised companies in "Your Host" display the animated pixel silhouettes alongside company counts, total combat power, and lively multi-unit squad formations marching in 2–3 frame cadence.
  - `ProvinceInspect.tsx`: March column composer displays mini unit pixel silhouettes next to each unit count.
- **Board Meeple Reuse for Marching Columns (`packages/render`)**:
  - `primaryUnitTypeForMarch(march)`: Pure sim-reading helper exported from `@second-crown/render` that resolves the primary unit type for any column based on `march.force` counts and tier priority (champion > siege > knight > cavalry > archer > skirmisher > spearman > militia).
  - `unitPalette(typeId)`: Pure palette/gear helper exported from `@second-crown/render` providing matching tabard, armor, weapon, and helm properties for all 8 unit types.
  - Tabletop board marching meeples (`paintBoardMarches`) now render player columns using the exact same sprites, colors, weapons, and 2–3 frame stride cadence as the Army tab. An archer column looks like an archer on the march; a knight column marches with great helm and heater shield; cavalry trots with a warhorse mount; siege engines roll on spoked wheels.
  - Hardwood pedestal, contact shadow, destination trail, and floating ETA pill badge are fully preserved.
  - Hostile marches strictly preserve their menacing red/iron war meeple with horned helm and glowing crimson visor.
- **Sim & Server Purity**:
  - `git diff main -- packages/sim server` 100% empty.
  - All automated tests passing: 90/90 in `@second-crown/sim`, 18/18 in `@second-crown/render`.
  - App production build clean (`npm run build -w @second-crown/app`).
  - ChromeDock, holidays, dim lanterns, inspect card, primer, and zoom/pan fully preserved.

## 2026-09-07 — Claude Rim Fort Listing (`bakeoff/claude-walls`)

- **Sim helper (`packages/sim/src/systems/rimForts.ts`)**: new `listRimForts(state, realmId = "player")` returns `{ x, y, kind: "wall" | "gate" }[]` for finished `walls`/`gate` buildings on the 16×10 hold rim (`x===0 || y===0 || x===15 || y===9`), ordered clockwise from `(0,0)` so a renderer can stroke a connected ring.
- **Sim exports (`packages/sim/src/index.ts`)**: `listRimForts` and the `RimFort` type are now exported from `@second-crown/sim`.
- **Tests (`packages/sim/src/systems/rimForts.test.ts`)**: empty rim, mixed walls+gate sorted clockwise, and interior walls / unfinished buildings / other realms excluded.
- **Sim & App Purity**: `git diff main -- packages/app packages/render server` empty. No combat, march, fog, housing, or tickEngine changes. Full `@second-crown/sim` test suite (90 tests) and `npm run build -w @second-crown/app` pass.

## 2026-09-07 — Gemini Connected Rim Wall Run & Stronger Terrain Chips (`bakeoff/gemini-map`)

- **Connected Rim Wall Run on the Hold (`packages/render`)**:
  - Automatically queries finished rim fort structures (`listRimForts` if exported from `@second-crown/sim`, otherwise reading `state.buildings` using the matching 16×10 rim rule: `gx === 0 || gy === 0 || gx === 15 || gy === 9` ordered clockwise).
  - Draws a continuous ashlar stone curtain wall connecting adjacent rim forts (walls and gates):
    - Dark foundation plinths and dual-tone ashlar granite curtain faces (sunlit on South-West edges, shaded on South-East edges).
    - Horizontal mortar scoring lines and wall-walk walkway with timber planking center line.
    - Regular crenellated stone merlons along the outer parapet with bright coping highlights.
    - Arrow loop slits in the curtain face and center bastion towers with animated flickering wall torches.
    - Sturdy corner bastion towers anchoring the four perimeter corners `(0,0)`, `(15,0)`, `(15,9)`, `(0,9)`.
  - Gatehouses sit flush in the gap: flanking bastion towers connect seamlessly to adjacent curtain spans while retaining heavy reinforced double oak doors, iron strap hinges, portcullis teeth, and defensive pennant.
  - Interior walls (`!isRimTile`) strictly preserve the original isometric block visual.
  - Tile clicks and building placement/upgrade contracts remain 100% intact.
- **Stronger 8×6 Terrain Chips on the Board Band (`packages/render`)**:
  - All 6 tabletop province terrain chips redesigned to read instantly at 0.58 zoom (Peak, Shore, Wood, Waste, Hill, Plain).
- **Sim & Server Purity**:
  - `git diff main -- packages/sim server` 100% empty.
  - Automated tests passing: 87/87 in `@second-crown/sim`, 14/14 in `@second-crown/render`.
  - App production build clean (`npm run build -w @second-crown/app`).
  - Fog chips, hostile red meeple, cottage art, zoom/pan, ChromeDock, and dim lanterns completely preserved.

## 2026-09-07 — Claude War Tab Briefing (`bakeoff/claude-war2`)

- **War Tab Briefing (`packages/app/src/WarRoom.tsx`)**:
  - Replaced the old single-line "Hold defense" blurb with a "Briefing" card that reads in one glance:
    - **Incoming**: a row per hostile march headed for your hold, with realm name (revealed only once a Watchtower is built — otherwise "Unknown host") and ETA in seconds, plus current Wall HP and Gate status (up/down).
    - **Wounded**: wounded count vs. infirmary beds with a "Treat (4 food)" action.
    - **People**: population vs. housing cap.
- **Sim exports (`packages/sim/src/index.ts`)**: `gateOnRim` and `gateHp` are now exported from `@second-crown/sim` (pure re-exports of existing `systems/gate.ts` functions already used internally by `wallHp`). No behavior change.
- **Sim & Core Purity**: `git diff main -- packages/sim/src/core` empty. No combat math, march formulas, fog rules, tickEngine, Discord, or Caddy changes. Full `@second-crown/sim` test suite (87 tests) and `npm run build -w @second-crown/app` pass.

## 2026-09-07 — Gemini Isometric Cottage & Gate, Board Fog Chips & Hostile Iron Meeple (`bakeoff/gemini-board2`)

- **Distinct Isometric Cottage & Gatehouse (`packages/render`)**:
  - **Cottage (`case "cottage"`)**: Cozy half-timbered plaster residence with steep reed-thatched gable roof, ridge cresting, fieldstone chimney with gentle curled hearth smoke puffs, warm leaded-glass window with shutters and glowing candlelit interior, plank door with brass knob and stone threshold, front stone-lined flowerbed with blossoms, and stacked cord of split firewood.
  - **Gatehouse (`case "gate"`)**: Massive fortified ashlar granite gatehouse with twin bastion towers, crenellated parapets, arrow loops, and central vaulted portal arch.
    - **Rim Tile Detection (`isRimTile`)**: On rim edge tiles (`gx === 0 || gy === 0 || gx === 15 || gy === 9`), renders heavy iron-reinforced oak double-doors with blackened iron strap hinges, iron rivets, central drop-bar lock, lowered portcullis iron teeth, and a defensive crimson faction pennant atop the central curtain wall.
    - On interior tiles, presents an open vaulted courtyard archway.
- **Board-Band Tokens: Unseen Province Fog Chips (`packages/render`)**:
  - Queries existing sim state helper `isProvinceSeen(state, p.id)` without inventing a secondary fog mechanism.
  - Unseen provinces render as tactile 3D blank parchment / fog chips with drop shadow, dark vellum bevel, blank parchment face, subtle animated fog mist curves, and faint cartographer compass marks.
  - Completely hides terrain graphics, node icons, and rival heraldry until scouted or within vision range.
  - Highlight plaque masks confidential occupant identity for unscouted provinces.
- **Hostile Red/Iron March Meeple (`packages/render`)**:
  - Hostile marches (`listMarches` where `realmId !== "player"`) use an imposing red/iron meeple pawn:
    - Heavy blackened iron pedestal base with steel rivets.
    - Angular dark steel torso with spiked iron pauldrons.
    - Blood-red war tabard with crossed black iron harness straps.
    - Jagged dark iron sallet helm with horn crests and glowing crimson visor eye-slit.
    - Blackened polearm with jagged halberd axe head and ragged crimson/black battle pennant.
    - Dotted crimson route trail and blackened iron / crimson ETA pill badge.
  - Player marches retain the polished wood pedestal, royal blue tunic, bright steel helm, golden standard, and amber route trail.
- **Sim & Server Purity**:
  - `git diff main -- packages/sim server` 100% empty.
  - All automated tests passing: 87/87 in `@second-crown/sim`, 12/12 in `@second-crown/render`.
  - App production build clean (`npm run build -w @second-crown/app`).
  - Zoom/pan, tile clicks, ChromeDock, recorded audio, and dim holiday lanterns fully preserved.

## 2026-09-07 — Gemini Two-Band Camera & Tabletop Board Diorama (`bakeoff/gemini-board-cam`)

- **Two-Band Camera Architecture (`packages/render`)**:
  - Unified camera viewport on the single existing Pixi canvas with two distinct zoom bands separated by threshold `ZOOM_THRESHOLD = 0.70`:
    - **Hold Band (`zoom > 0.70`)**: 16×10 isometric turf with building placement/upgrade tile clicks, living walkers, animated keeps, holiday dressing, mist, and polished hardwood table rim.
    - **Board Band (`zoom <= 0.70`)**: Hides Hold turf detail and presents `state.board.provinces` as tactile tabletop chips on an 8×6 grid.
  - Smooth mouse wheel zooming across the threshold transitions seamlessly between close diorama view and regional tabletop view.
  - Dedicated `[Board / Hold]` toggle button next to ChromeDock and on canvas control overlay allows instant switching without mouse wheel scrolling.
- **Tabletop 8×6 Province Tokens (`packages/render`)**:
  - 8 columns × 6 rows grid framed in dark oiled walnut tabletop diorama with brass corner brackets and compass rose.
  - 6 distinct terrain chips:
    - `plain`: verdant meadow green with grass blade marks and chamomile flower dots.
    - `wood`: deep spruce forest with miniature cluster of three stylized pine trees.
    - `hill`: highland stone brown with layered rolling contour hill ridges.
    - `waste`: scorched volcanic ash with glowing amber and crimson fissure lines.
    - `shore`: coastal azure waves with sandy beach margin and surf crests.
    - `peak`: alpine granite crags with snowcapped summits.
  - Distinct node marks:
    - `hold`: carved stone keep silhouette with battlements, portcullis, and flag.
    - `camp`: striped war pavilion tent with crossed spears.
    - `woodcut`: stacked timber cord with crossed felling axes.
    - `quarry`: ashlar granite block with leaning steel pickaxe.
    - `field`: bundled golden grain sheaf bound with crimson twine.
  - Special realm occupant tokens:
    - Player Hold (`x=2, y=2`): Gilded royal brass border, 4 corner studs, royal crown emblem, crimson plaque, and golden pulse halo.
    - Iron March / Rival (`x=5, y=2`): Spiked blackened iron border, iron rivets, spiked battlements, blood-red pennant, and dark steel plaque.
- **Interactive Marching & Active March Pawn (`packages/render`, `packages/app`)**:
  - Clicking home province token snaps camera back to Hold band.
  - Clicking foreign province token calls `tryMarch(state, provinceId)` via existing `act` helper and toasts the outcome in the status banner.
  - Active march from `listMarches` / `activePlayerMarch` displays a lerped tabletop marching meeple pawn between origin and destination with animated marching bob, tabard, steel helmet, spear with pennant, dotted amber trail, and remaining ETA badge.
- **Sim & Server Purity**:
  - `git diff main -- packages/sim server` 100% empty.
  - Full automated tests passing: 68/68 in `@second-crown/sim`, 10/10 in `@second-crown/render`.

## 2026-09-06 — Gemini Citizen Job Walkers & Distinct Stone Keep (`bakeoff/gemini-jobs`)

- **Citizen Job Presentation Hook (`packages/render`)**:
  - `pickDestination` and walker presentation now read `state.citizens`.
  - Walkers assigned to player workers with an assigned tile walk directly to their workstation tile and adopt matching role visuals:
    - `farmer` → `villager` (wicker bread basket, rustic tunic)
    - `woodcutter` → `woodcutter` (felling axe, woodsman green)
    - `miner` → `miner` (quarry pickaxe, ashlar stone gray)
    - `merchant` → `merchant` (crimson mercantile robe)
    - `guard` → `guard` (steel helmet, spear with red pennant, royal blue tabard)
    - `scholar` → `scholar` (monk cowl, parchment scroll, purple habit)
  - Falls back cleanly to default center random wander when no citizens or worker tiles exist.
  - Active work pacing prevents walkers from freezing once they reach their assigned hold.
  - Full unit test coverage in `packages/render/src/index.test.ts` (5 tests passing).
- **Distinct Stone Keep (`packages/render`)**:
  - Replaced generic civic box fallback with a dedicated, towering ashlar granite keep (`h = 30 + heightBoost`).
  - Architecture: Flared talus plinth foundation, twin corner bartizans (watch turrets) with slate caps, machicolations, parapet battlements with merlon crenellations, double-height arched portal with iron portcullis grille and carved keystone, defensive arrow slits, warm candlelit leaded high royal window, courtyard ashlar steps, standing iron brazier with animated flame tongues, and a towering royal flagpole flying an animated waving crimson and gold standard.
- **Combat & Sim Integrity**:
  - Zero changes to combat math or `tickEngine`.
  - Full automated test suite passing in `@second-crown/sim` (60 tests).

## 2026-09-06 — Gemini Seasons & War Strip Overhaul (`bakeoff/gemini-seasons`)

- **Halloween-Class Board Dressing for Every Holiday & Season**:
  - **Midwinter**: Snowdrifts, pine boughs with holly berries, ice crystals; thick contoured snow roofs with hanging icicles, pine wreaths with red ribbons, warm candlelit windows with golden halos, doorstep brass lanterns; drifting frosty blizzard vapor.
  - **Easter**: Spring wildflowers & crocuses, hand-painted patterned easter eggs, fluttering pale ribbons; climbing floral vines & blooming boughs, dawn lanterns with golden-lilac morning halos; soft rolling dawn dew mist.
  - **Harvest**: Golden wheat sheaves bound with twine, field pumpkins, apple bushels, fallen leaves; amber oil lamps with deep amber flicker and cast halos, cider casks, golden wheat bundles; warm golden autumn twilight haze.
  - **Midsummer**: Golden sunflowers, solstice flower crowns on the grass, chamomile; standing iron bonfire brazier with animated dancing flames & expansive firelight halo, long light sunset highlights & marigold garlands; radiant golden heat shimmer mist.
  - **Four Seasons (when holiday is none)**: Lighter versions of ground scatter, window lighting, and ambient seasonal weather mist.
  - **Halloween**: Kept as-is (witchfire jack-o'-lanterns, pumpkins, deep purple mist banks).
- **WarLivingStrip Overhaul**:
  - Completely resolved label/portrait overlap issues by giving unit portraits and name/count badges dedicated vertical hierarchy.
  - Displays real unit type names (Militia, Spearman, Archer, Champion, etc.) and real counts only, with counts cleanly aggregated by unit type.
  - Eliminated all leftover debug labels (no "Suki", no "Stone Frontier Marker", no "duplicate Cohort").
  - Two distinct sides: player host on the left with Royal Standard Bearer; enemy vanguard on the right facing left with Host Standard Bearer; central active battle clash or peaceful border watch demarcation.
  - Crisp, spacious, and fully readable at 1280px wide.
- **Sim & Server Purity**: `git diff main -- packages/sim server` verified 100% empty.

## 2026-09-06 — Gemini Tabletop Board Presentation (`bakeoff/gemini-board`)

- **Tabletop Board & Hardwood Rim**: Recessed isometric board framed in beveled polished dark walnut with antique brass corner brackets, steel rivets, and inner drop shadow.
- **Zoom & Pan Controls (No Rotate)**: Free-form camera navigation with smooth mouse wheel zooming, pointer click-and-drag panning with velocity bounds, and on-screen `[+]`, `[-]`, `[⟲]` buttons. Strict separation between drag and click preserves 100% building click accuracy.
- **Denser Pixel Architecture**: Multi-structure vignettes across all building types (wells, crop patches, woodpile cords, stone terraces, cranes, ore carts, silos, spinning waterwheels, multi-stall bazaars, training dummies).
- **2–3 Frame Walker Sprites**: Discrete 2-3 frame walking and idle cadence (pass, left step, right step) across 6 citizen roles with integer pixel tool/weapon animations.
- **All Hallows Atmosphere**: Creeping low mist and fog banks rolling over cobblestones, jack-o'-lanterns with organic flickering witchfire glow, and gothic folklore backdrop (no Disney likenesses).
- **War Tab Living Pixel Unit Strip**: Real-time tactical army line visualizer displaying player companies, animated waving royal standard bearer, enemy cohorts, and power balance meter. Presentation-only with zero combat simulation changes.
- **Recorded Audio Playback**: Recorded audio loops (`/audio/halloween.ogg`, `/audio/easter.ogg`, `/audio/midwinter.ogg`) play on user interaction with smooth procedural synth fallback.
- **Preserved Sim/Server Purity & ChromeDock**: Zero diff on `packages/sim` and `server`. Sticky ChromeDock tools and holiday switcher intact.

## 2026-09-06 — Gemini immersion foundation (isometric pixel hold, living walkers, theme packs)

- **Isometric Pixel Hold**: 2:1 isometric diamond grid in `packages/render` replacing flat 2D grid. Retains identical 16×10 tile click contract for placing/upgrading buildings.
- **Detailed Pixel Buildings**: Silhouettes for all 15 building types + fallback with construction scaffolding, level upgrade frames (1–5), chimney smoke, and seasonal trims.
- **Living Presentation Walkers**: 8 animated pixel citizens (villagers, woodcutters, miners, merchants, sentries, scholars) with walking strides and idle routines roaming between buildings. Zero sim tick rules.
- **Theme Packs System**: 9 complete packs in `packages/app/src/themes/` (halloween, midwinter, easter, harvest, midsummer, spring, summer, autumn, winter) with dedicated CSS atmospheric backgrounds, chrome, and ambient lighting.
- **Audio Manager**: Recorded audio first (`/audio/<id>.ogg`) with seamless procedural synth fallback and active battle support. Preserves owner's `halloween.ogg`.
- **Sticky TesterBar**: TesterBar pinned at `zIndex: 100` for instant holiday switching.
- **Sim & Server Purity**: `git diff main -- packages/sim server` verified empty.

## 2026-09-06 — Holiday stage + sticky tester bar

- Illustrated holiday stages (not used on plain seasons).
- TesterBar pinned so Holiday overlay stays visible.
- Recorded loop hook `/audio/<id>.ogg` with synth fallback.

## 2026-09-06 — Bakeoff merge: WarRoom, seasons, practice ledger

- Claude WarRoom, Gemini weather/audio/chips, Astra practice exchange.

## 2026-09-06 — HTTPS live + specialist buildings

- `https://129.153.17.72.sslip.io/`
