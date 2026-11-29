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
- **Weather:** clear / rain / snow (W or 1/2/3): snow caps, puddles, wind, slower units, smooth fading drops/flakes.
- **Time of day:** dawn → day → dusk → night. T steps, Shift+T steps back, Y plays (about 40 s a day), N flips day ↔ night. Shortest-angle sun yaw wraps night → dawn smoothly; windows, torches, lanterns, campfire, fireflies/leaves, and omens respond to time of day.
- **Fireflies & leaves:** L toggles. Fireflies swell and blink at dusk/night, leaves drift down by day (thinned in rain, hidden in snow).

## Key scripts & verification

- Scene entry: `scripts/Main.cs`, `scripts/SkyController.cs`, `scripts/Ambient.cs`, `scripts/WeatherFx.cs`.
- Factories & props: `scripts/BuildingFactory.cs`, `scripts/PropFactory.cs`, `scripts/UnitFactory.cs`, `scripts/Palette.cs`, `scripts/Wear.cs`.
- FX & ambient motes: `scripts/FxStyle.cs`, `scripts/CampfireFx.cs`, `scripts/AmbientMotes.cs`, `scripts/FireEvent.cs`, `scripts/OmenEvent.cs`, `scripts/Effects.cs`.
- Build & test: `dotnet build godot/buildings/SecondCrownBuildings.csproj`; batch export `--headless --path godot/buildings -- --export`; phase previews `--path godot/buildings -- --shots` (`time_dawn/day/dusk/night.png`).
- Controls doc: `godot/buildings/README.md`.

## Exports

- F9 buildings `.glb`, F8 units `.glb` (idle / walk / ready / attack), F10 PNG.
- Batch: `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export` (every wear stage).
- Previews: same exe with `-- --shots` saves `time_dawn/day/dusk/night.png`.
- Files land in `godot/buildings/exports/` (git-ignored). Props are not exported yet.

See [[05 Patch notes]] for the history.
