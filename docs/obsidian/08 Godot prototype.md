# Godot prototype

Asset and look test bench at `godot/buildings/`. The game does not use it: nothing here touches `packages/*` or `server/`.

Last updated 2026-11-29.

## How to open it

1. Install **Godot 4.7.2 – .NET** (the "mono" download) and the **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`).
2. Start Godot → **Import** → pick `godot/buildings/project.godot` → **Import & Edit**.
3. Press **F5**. The first run builds the C# code. The title screen opens; click **Play** (or press Enter) for the board.

Full key list and file map: `godot/buildings/README.md`.

## What is in it

- **Main menu (`scenes/menu.tscn`, `scripts/MainMenu.cs`):** the project's main scene. Shared heraldic crest, title "Second Crown", subtitle, gold rule, **Play** (primary highlight) / **Gallery** / **Quit** (Enter / G / Esc), and bottom shortcut hint. Behind it, `scripts/MenuStage.cs` renders a 3x3 golden-hour hold (Keep, cottage, chapel, farm, market, watchtower, patrolling units) in its own `SubViewport` world under a slow orbit camera (explicitly resetting `WeatherFx` and window/flame emissions when returning from the board). Play fades smoothly through a centered "Raising the hold…" modal card into `scenes/main.tscn` (and **Menu** fades cleanly back).
- **Gallery (inside the menu):** Buildings (21) / Units (20) tabs and a scrollable list on the left; the picked model turns on a gold-rimmed plinth on the right (wider `0.62` plinth for mounted/siege models; same factories as the `.glb` exports). Wear buttons (clean / worn / damaged, or `1/2/3`, keeping your camera angle on the same model), unit pose buttons (idle / walk / ready / attack). Drag turns, wheel zooms, `R` / right-click resets view, Up/Down or `W/S` step with auto-scroll, `Tab` swaps list, `Esc` / `Backspace` back. Name plate shows index, kind, wear, export file name, and whether it is in `exports/`.
- **Board interface (`scripts/GameHud.cs`):** top **status strip** (36 px: shared crest, name, "The Old Hold", placeholder Gold / Food / Wood / Stone / Folk between vertical dividers — display only, phase-colored dot + time · weather, toggleable **Keys**, **Menu** → back to the title), bottom-left **command dock** (compact `TabNormal..TabHoverPressed` tabs fitting 5 tabs inside 292 px): World (time, day/night, weather) · Board (select + focus, compact wear + all wear row, fire, omen, pause) · Units (skirmish, select + focus, stance, clash, unit wear, omen) · Life (walkers, bell, sawmill rush/down, bustle + busy all row, market hours, focus/focused/following) · Tools (scout, camera, exports, PNG) and a scout/status footer, plus a balanced 2-column **key help** modal card (`F1`) with scrim + **Close** button over `GameHud.PanelRoot` so all corner cards dim behind it. H hides the dock. Every shortcut is in the button tooltip; every old key still works.
- **One style (`scripts/UiTheme.cs`):** shared theme, lifted `Dim` contrast, `Text` / `Gold` colours, spacing, serif headings, shared `Card` / `ModalCard` / `Strip` / button / tooltip / separator styleboxes, and `RichTextLabel` drop shadows. `UiTheme.SetDarkness(DayCycle.Darkness)` (called by `GameHud.Update` each frame, with `SkyController._Ready` syncing frame 0) shifts every panel, button, tooltip, and divider smoothly between walnut and night slate with a brighter gold rim. `HudPanel` (`Selected`, `Encounter`) shares the same serif-gold header + hairline divider as the dock; the Encounter card sits under the strip (`GameHud.TopInset`).
- **Screen layout rule:** the board is a diamond, so UI lives only in the four corners plus the thin top strip: dock bottom-left, Selected bottom-right, Encounter top-right. Keep the dock about 290 px wide; add a tab rather than more rows.
- **Board:** **6x6 tiles** (was 3x3), isometric camera (Q/E rotate, wheel zoom, P perspective, arrow keys / middle-drag pan clamped to `±5.5`, Home reset to `Size 13.2`, H hide the command dock). The Keep sits at row 2, col 2 (world origin). Walls and the Gate hold the north and west rim; groves, meadows and open fields fill the rest.
- **Layout** (north at the top):

  | | col 0 | col 1 | col 2 | col 3 | col 4 | col 5 |
  |---|---|---|---|---|---|---|
  | row 0 | Walls (corner) | Walls | Walls | Walls | Walls | Watchtower |
  | row 1 | Gate | Chapel | Cottage | Academy | Mint | Lumber Camp |
  | row 2 | Walls | grove | **Keep** | Barracks | Market | Sawmill |
  | row 3 | Infirmary | grove | meadow | field | field | Quarry |
  | row 4 | Granary | Farm | Stables | Archery Range | Siege Workshop | Mason Yard |
  | row 5 | grove | meadow | grove | field | grove | Gold Mine |

- **Buildings (21, every type in the live game):** Farm, Cottage, Lumber Camp, Quarry, Keep, Gold Mine, Granary, Sawmill, Mason Yard, Market, Mint, Barracks, Stables, Archery Range, Academy, Siege Workshop, Watchtower, Chapel, Infirmary, Walls (six segments on the board), Gate. Each can be clean, worn or damaged (Tab pick, G change, Shift+G all) and gets snow caps and puddles. Animated wheels, saws (rotary and frame), cranes with swaying load, treadwheel, mine winch, coin press, grindstone, chapel bell, observatory dome, vanes, smoke, flags, torches, dusk/night lanterns across the hold buildings, laundry, stall awnings. Machines stop when damaged.
- **Props:** well (rippling water, swinging bucket, rope coil, freezes in snow), market stall (striped awning, swaying flaps/sign, warm night lantern), campfire (ember core, flames, embers, smoke/rain steam, light), two boundary banners (gold finials, fluttering cloth).
- **Units (20, every type in the live game):** militia, spearman, archer, scout, skirmisher, knight, catapult (siege engine), banner, warden, ranger, champion, halberdier, cedar stalker, reef raider, ironclad, cavalry, outrider, lancer, dune lancer, horse archer. Idle, walk, battle stance (R), strike (C), all included in `Palette.LightTint` for readable rain darkening and `Effects` 6x6 projectile bounds. Same three wear stages (U), mounted/catapult selection ring scaling. The scout rides a march loop (M); new units stand by their buildings (Gate guards, Barracks sparring pair, Stables riders, Archery Range ranger, Keep banner bearer) and a horse archer patrols the west lane.
- **Events & combat:** fire on a building (F, Shift+F), omen over a tile (O) or unit (Shift+O), clash sparks/flash/ring (`C`), shared `FxStyle` ramps & snow-safe `Mix` blending.
- **Skirmish encounter (K):** 4 v 4 on the open field row: halberdier, spearman, ranger, cavalry (blue rings) vs reef raider, militia, cedar stalker, outrider (red rings). Advance to reach (`0.34`, mounted `0.44`) / clearing range, attack with existing clips and effects (targeted arrows/javelins + `HitSpark` impact bursts + pulsing team rings scaled `1.45×` for mounted units), outlined HP pips, popping `-1` / `miss` text, falls, one side wins in ~12–20 s (`MaxExchanges = 56`). K stops it or clears it. Seeded per encounter number. Weather slows units, keeps step splashes night-dimmed, and cuts ranged hit chance (65 / 50 / 45%). Prototype only — not a combat system, no link to `packages/sim`.
- **Info panels:** **Selected** (bottom right, 244 px wide, shared `HudPanel` header + `UiTheme` card): building name, wear, condition, role, fire/omen, or unit kind, side, wear, speed, attack (mounted reach `0.44`, foot `0.34`), stance / HP. **Encounter** (top right, 258 px wide, compact `table_v_separation = 1`): compact prompt when idle; live standing count in header, status, `▸`-marked selected unit, side, HP, and action during combat. Adaptive day/night card tint & gold borders, lifted `Dim` contrast, `WordSmart` wrapping. Pick units with V / Shift+V / left click (pulsing gold marker), Esc back to the Tab building.
- **Weather:** clear / rain / snow (W or 1/2/3): snow caps, puddles, wind, slower units, smooth fading drops/flakes.
- **Time of day:** dawn → day → dusk → night. T steps, Shift+T steps back, Y plays (about 40 s a day), N flips day ↔ night. Shortest-angle sun yaw wraps night → dawn smoothly; windows, torches, lanterns, campfire, fireflies/leaves, and omens respond to time of day.
- **Fireflies & leaves:** L toggles. Fireflies swell and blink at dusk/night, leaves drift down by day (thinned in rain, hidden in snow).
- **Living board (Life tab):**
  - **Ambient walkers** (`scripts/LoopWalk.cs`, rigs in `scripts/UnitFactoryLife.cs`), fixed loops along the lanes, no randomness: **Villager** with a bucket (Well → Farm → market stall), **gate guard** (Spearman: Gate → north wall → west wall), **Porter** with a sack (Cottage ↔ Market), **Woodcutter** with a log (Lumber Camp → Sawmill; each delivery makes an intact Sawmill bustle 4 s). Walkers ease at stops, turn smoothly at corners, pause longer in rain/snow, slow further in snow (townsfolk `SnowScale = 0.72`), and halt if their workplace is damaged (Gate guard enters `ready` stance on alert; Porter rests at Cottage while Market is closed). **X** hides / shows them. Selectable like any unit; not in R / C / skirmish; never exported.
  - **Building activity** (`scripts/Ambient.cs`): Chapel bell peals every 18 s (first after 6 s) with alpha-faded warm-gold chime rings from the belfry; Sawmill saw has a longer stroke and sprays shrinking, night-dimmed sawdust; Market shows a green pennant by dawn / day and covers its counters at dusk / night (or when damaged). Worn (`0.78×`) and rain/snow (`0.88×`/`0.68×`) slow intact machines; everything stops when damaged or paused.
  - **Events:** **B** ring the bell, **Sawmill rush** (`Sawmill down` when damaged), **J** bustle the selected building for 8 s (faster machines, wider swings), **Shift+J** (**Busy all ▸**) every intact building, **Market hours** button (auto / open / closed).
- **Selection & focus:** the picked tile's ring pulses with corner posts and a gold wash; a gold marker with a dark bronze collar floats over the selected building or unit (shifting to deeper amber on daytime snow for contrast) and drops in on each pick. The Selected card adds tile name (A1–F6), activity (with worn/snow notes), bell / market state, units on the tile, and for units their duty or walker route / carried load. **Z** (or Focus buttons on Board / Units / Life, synced as `Focused` / `Following`) glides the camera to the selection; on a unit it follows until you pan, switch selection, or press Home.

## Key scripts & verification

- Menu & UI: `scenes/menu.tscn` + `scripts/MainMenu.cs` (title, gallery, scene switch, `--ui` menu shots), `scripts/MenuStage.cs` (diorama / gallery 3D stage), `scripts/GameHud.cs` (strip, dock tabs, key help), `scripts/UiTheme.cs` (shared style), `scripts/Hud.cs` (`HudPanel` corner cards). To add a dock control: in `Main.BuildUi`, `Btn(page, action, "Key", "Label")` on the right `_hud.AddTab(...)` page; to add a tab, call `_hud.AddTab("Name")`.
- Scene entry: `scripts/Main.cs` (board, opened from the menu; walkers, Life tab, selection marker, focus), `scripts/SkyController.cs`, `scripts/Ambient.cs` (animations, bell / chime peals, activity particles, `Boost`), `scripts/WeatherFx.cs`, `scripts/IsoCamera.cs` (`FocusOn`).
- Living board: `scripts/LoopWalk.cs` (walker loops), `scripts/UnitFactoryLife.cs` (Villager / Porter / Woodcutter).
- Encounter & panels: `scripts/Encounter.cs` (skirmish loop, team rings), `scripts/Hud.cs` (`HudPanel` corner card); selection / picking and panel text live in `Main.cs`.
- Factories & props: `scripts/BuildingFactory.cs` + `scripts/BuildingFactoryHold.cs` (the 16 added buildings, `Hall` / `HallWear` helpers), `scripts/PropFactory.cs`, `scripts/UnitFactory.cs` + `scripts/UnitFactoryHold.cs` (the 13 added units, `SwingPoses`, `CavalrySwingPoses`, `HorseShootPoses`, `AddFlutter`), `scripts/Palette.cs`, `scripts/Wear.cs`.
- FX & ambient motes: `scripts/FxStyle.cs`, `scripts/CampfireFx.cs`, `scripts/AmbientMotes.cs`, `scripts/FireEvent.cs`, `scripts/OmenEvent.cs`, `scripts/Effects.cs`.
- Build & test: `dotnet build godot/buildings/SecondCrownBuildings.csproj`; batch export `--headless --path godot/buildings -- --export`; phase previews `--path godot/buildings -- --shots` (`time_dawn/day/dusk/night.png`); encounter check `--path godot/buildings -- --skirmish` (plays a clear-day and a snowy-night skirmish, prints the winners, saves `skirmish_*.png`); model check `--path godot/buildings -- --gallery` (close-up of every building in each wear stage, unit line-ups at ease / ready / mid-attack, `gallery_*.png`); UI check `--path godot/buildings -- --ui` (`ui_menu.png`, `ui_gallery_building/unit.png`, `ui_board_day.png`, `ui_board_life_focus.png`, `ui_board_life_walker.png`, `ui_board_night_skirmish.png`, `ui_board_keys.png`). Batch flags skip the menu (except `--ui`, which shoots it first). Run `dotnet build` first: the CLI exe does not rebuild C#.
- Controls doc: `godot/buildings/README.md`.

## State for the next agent (2026-11-29)

- Done (latest): polished living board (smooth walker cornering/easing, weather pause scaling, townsfolk snow caution & damaged-building halts, worn/weather machine pace, gold-faded bell chimes & night-dimmed sawdust, damaged Market closure), strengthened selection highlight (bronze collar + snow-adaptive amber gold), synced `IsoCamera.Focused` / `Z` follow state, compacted 5-tab dock + 5-row `Life` tab + balanced 2-column `Keys` modal. Verified with `dotnet build` (0 warnings/errors), `-- --ui`, `-- --skirmish`, and `-- --shots`.
- Not done / ideas: walkers do not avoid each other or skirmish units (their lanes are just chosen to stay clear); no walker at night only / day only schedule yet; townsfolk rigs are not exported (add them to `UnitFactory.Kinds` if the game ever needs them).

- Done (latest): main menu + gallery, board status strip / command dock / key help, shared `UiTheme`, `-- --ui` check. Verified with `dotnet build` (0 warnings) and `-- --ui` screenshots at day and snowy night.
- Not done / ideas: no settings screen (volume, resolution) and no pause menu; resources on the strip are placeholders; the gallery shows factory models, it does not load the `.glb` files from disk.
- Done: 6x6 board, all 21 building types and all 20 unit types (live game list), 4 v 4 skirmish with new units, camera pan / reset, `-- --gallery` check. Earlier: encounter, targeted shots, info panels, unit selection, team-ring export. Verified in Godot 4.7.2 (`dotnet build`, `-- --export`, `-- --gallery`, `-- --skirmish`).
- Not done / ideas: props still not exported; encounter positions are fixed (open field row, z 1.5–2.8); the scout's march route crosses that row; building roles in the Selected panel are placeholders; the Scout is kept alongside the Outrider (the live game has no Scout).

## Exports

- F9 buildings `.glb` (one per kind: 21 files; the plain wall segment stands for all walls), F8 units `.glb` (20 files, idle / walk / ready / attack) + `TeamRing_Player.glb` / `TeamRing_Hostile.glb`, F10 PNG (panels hidden).
- Encounter units are the standard unit kinds, so their models are the normal F8 files.
- Batch: `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export` (every wear stage).
- Previews: same exe with `-- --shots` saves `time_dawn/day/dusk/night.png`.
- Files land in `godot/buildings/exports/` (git-ignored). Props are not exported yet.

See [[05 Patch notes]] for the history.
