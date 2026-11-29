# Second Crown — Godot building prototypes

Small Godot 4.7.2 **.NET (C#)** project for low-poly 3D building prototypes.
Asset / prototyping work only. The game (`packages/*`, `server/`) does not use it.

## What's in it

A 3x3 tile board seen from a fixed isometric camera, with five buildings:

| Tile | Building |
|---|---|
| top row | Farm (barn, silo, field) · Cottage · Lumber camp (sawmill shed, log pile) |
| middle row | grove · **Keep** (tower, walls, corner towers) · Quarry (rock face, blocks, crane) |
| bottom row | grove · meadow · grove |

Every building is a `Node3D` made of `MeshInstance3D` parts (boxes, prisms,
cylinders, low-poly spheres) with flat colours from one shared palette.
No textures, no high-poly detail.

## How to open it

1. Install **Godot 4.7.2 – .NET** (the "mono" download, not the standard one)
   and the **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`).
2. Start Godot. In the Project Manager click **Import**, pick
   `godot/buildings/project.godot`, then **Import & Edit**.
3. Press **F5** (or the ▶ Play button). The first run builds the C# code,
   which takes a few seconds.

If Godot says the C# project is missing, use **Project → Tools → C# → Create C# solution**, then press F5 again.

## Controls

| Key | Action |
|---|---|
| **N** | Toggle day / night (sun colour + intensity, ambient, sky, window glow) |
| **W** | Cycle weather: clear → rain → snow |
| **1 / 2 / 3** | Clear / rain / snow directly |
| **Q / E** | Rotate camera 90° left / right |
| Mouse wheel | Zoom |
| **P** | Switch orthographic ↔ low-perspective camera |
| **F9** | Export each building to its own `.glb` file |
| **F10** | Save the current view as a PNG (control panel hidden) |

The on-screen panel (top-left) has buttons for day/night, weather, export and PNG.

Weather changes fog colour and density, tints the shared materials (wet and
darker in rain, white roofs and grass in snow) and turns on rain or snow particles.

## Exporting

- **F9** writes `Farm.glb`, `Cottage.glb`, `LumberCamp.glb`, `Quarry.glb`,
  `Keep.glb` into `godot/buildings/exports/` (when run from the editor).
  Export always uses clear-weather colours. Each building sits at its own
  origin on y = 0, so the files drop straight into Blender or three.js.
- **F10** saves a PNG into the same folder. Use Q/E for the four facings
  if you want sprite sheets.
- `exports/` is git-ignored.

## Files

```
project.godot                Godot project settings (main scene, C# assembly name)
SecondCrownBuildings.csproj  C# project (Godot.NET.Sdk 4.7.2, net8.0)
scenes/main.tscn             Main scene: one Node3D with Main.cs
scripts/Main.cs              Board, UI, input, glTF/PNG export
scripts/BuildingFactory.cs   The five buildings + trees, built from primitives
scripts/Palette.cs           Shared flat materials + weather tint
scripts/SkyController.cs     Sun, environment/fog, day/night, rain/snow
scripts/IsoCamera.cs         Fixed-angle isometric camera
```

To add a building: write a new method in `BuildingFactory.cs`, add its name
to `Kinds`, and put it in the `Layout` grid in `Main.cs`.
