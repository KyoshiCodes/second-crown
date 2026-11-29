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
- **Buildings:** Farm, Cottage, Lumber camp, Quarry, Keep. Each can be clean, worn or damaged (Tab pick, G change, Shift+G all). Animated wheel, saw, crane, vane, smoke, banner, torches.
- **Props:** well (ripples, swinging bucket, freezes in snow), market stall (striped awning, swaying flaps), campfire (flames, embers, smoke, light), two boundary banners.
- **Units:** militia, spearman, archer, scout, skirmisher, knight, catapult. Idle, walk, battle stance (R), strike (C). Same three wear stages (U). The scout rides a march loop (M).
- **Events:** fire on a building (F), omen over a tile (O) or a unit (Shift+O).
- **Weather:** clear / rain / snow (W or 1/2/3): snow caps, puddles, wind, slower units.
- **Time of day:** dawn → day → dusk → night. T steps, Shift+T steps back, Y plays (about 40 s a day), N flips day ↔ night. Windows, torches, campfire and omens follow it.
- **Fireflies & leaves:** L toggles. Fireflies at night, leaves by day.

## Exports

- F9 buildings `.glb`, F8 units `.glb` (idle / walk / ready / attack), F10 PNG.
- Batch: `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export` (every wear stage).
- Previews: same exe with `-- --shots` saves `time_dawn/day/dusk/night.png`.
- Files land in `godot/buildings/exports/` (git-ignored). Props are not exported yet.

See [[05 Patch notes]] for the history.
