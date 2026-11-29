# Godot prototype

Asset and look test bench at `godot/buildings/`. The game does not use it: nothing here touches `packages/*` or `server/`.

Last updated 2026-11-29.

## How to open it

1. Install **Godot 4.7.2 – .NET** (the "mono" download) and the **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`).
2. Start Godot → **Import** → pick `godot/buildings/project.godot` → **Import & Edit**.
3. Press **F5**. The first run builds the C# code.

Full key list and file map: `godot/buildings/README.md`.

## What is in it

- **Board:** 3x3 tiles, isometric camera (Q/E rotate, wheel zoom, P perspective).
- **Buildings:** Farm, Cottage, Lumber camp, Quarry, Keep. Each can be clean, worn or damaged (Tab pick, G change, Shift+G all). Animated wheel, saw, crane, vane, smoke, banner, gate torches, cottage lantern.
- **Props:** well (rippling water, swinging bucket, rope coil, freezes in snow), market stall (striped awning, swaying flaps/sign, warm night lantern), campfire (ember core, flames, embers, smoke/rain steam, light), two boundary banners (gold finials, fluttering cloth).
- **Units:** militia, spearman, archer, scout, skirmisher, knight, catapult. Idle, walk, battle stance (R), strike (C). Same three wear stages (U). The scout rides a march loop (M).
- **Events & combat:** fire on a building (F, Shift+F), omen over a tile (O) or unit (Shift+O), clash sparks/flash/ring (`C`), shared `FxStyle` ramps & snow-safe `Mix` blending.
- **Skirmish encounter (K):** 2 spearmen + archer (blue rings) vs 2 militia + skirmisher (red rings). Advance to reach (`0.34`) / clearing range, attack with existing clips and effects (targeted arrows/javelins + `HitSpark` impact bursts + pulsing team rings), outlined HP pips, popping `-1` / `miss` text, falls, one side wins in ~10–20 s. K stops it or clears it. Seeded per encounter number. Weather slows units, keeps step splashes night-dimmed, and cuts ranged hit chance (65 / 50 / 45%). Prototype only — not a combat system, no link to `packages/sim`.
- **Info panels:** **Selected** (bottom right, 244 px wide): building name, wear, condition, role, fire/omen, or unit kind, side, wear, attack, speed, stance / HP. **Encounter** (top right, 258 px wide): compact prompt when idle; live standing count, status, `▸`-marked selected unit, side, HP, and action during combat. Adaptive day/night card tint & gold borders, opaque warm-grey `Dim` color, `WordSmart` wrapping. Pick units with V / Shift+V / left click (pulsing gold marker), Esc back to the Tab building.
- **Weather:** clear / rain / snow (W or 1/2/3): snow caps, puddles, wind, slower units, smooth fading drops/flakes.
- **Time of day:** dawn → day → dusk → night. T steps, Shift+T steps back, Y plays (about 40 s a day), N flips day ↔ night. Shortest-angle sun yaw wraps night → dawn smoothly; windows, torches, lanterns, campfire, fireflies/leaves, and omens respond to time of day.
- **Fireflies & leaves:** L toggles. Fireflies swell and blink at dusk/night, leaves drift down by day (thinned in rain, hidden in snow).

## Key scripts & verification

- Scene entry: `scripts/Main.cs`, `scripts/SkyController.cs`, `scripts/Ambient.cs`, `scripts/WeatherFx.cs`.
- Encounter & panels: `scripts/Encounter.cs` (skirmish loop, team rings), `scripts/Hud.cs` (`HudPanel` corner card); selection / picking and panel text live in `Main.cs`.
- Factories & props: `scripts/BuildingFactory.cs`, `scripts/PropFactory.cs`, `scripts/UnitFactory.cs`, `scripts/Palette.cs`, `scripts/Wear.cs`.
- FX & ambient motes: `scripts/FxStyle.cs`, `scripts/CampfireFx.cs`, `scripts/AmbientMotes.cs`, `scripts/FireEvent.cs`, `scripts/OmenEvent.cs`, `scripts/Effects.cs`.
- Build & test: `dotnet build godot/buildings/SecondCrownBuildings.csproj`; batch export `--headless --path godot/buildings -- --export`; phase previews `--path godot/buildings -- --shots` (`time_dawn/day/dusk/night.png`); encounter check `--path godot/buildings -- --skirmish` (plays a clear-day and a snowy-night skirmish, prints the winners, saves `skirmish_*.png`).
- Controls doc: `godot/buildings/README.md`.

## State for the next agent (2026-11-29)

- Done: encounter, targeted ranged shots + `HitSpark` clash bursts, two day/night-adaptive right-corner info panels, unit selection, team-ring export, `-- --skirmish` check, all polish passes synced. All verified in Godot 4.7.2 (`dotnet build`, `-- --export`, `-- --skirmish`).
- Not done / ideas: props still not exported; encounter positions are fixed (east of the Keep, along the Quarry's south edge); the scout's march route crosses that strip; building roles in the Selected panel are placeholders.

## Exports

- F9 buildings `.glb`, F8 units `.glb` (idle / walk / ready / attack) + `TeamRing_Player.glb` / `TeamRing_Hostile.glb`, F10 PNG (panels hidden).
- Encounter units are the standard unit kinds, so their models are the normal F8 files.
- Batch: `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export` (every wear stage).
- Previews: same exe with `-- --shots` saves `time_dawn/day/dusk/night.png`.
- Files land in `godot/buildings/exports/` (git-ignored). Props are not exported yet.

See [[05 Patch notes]] for the history.
