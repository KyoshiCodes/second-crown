# Second Crown — Godot building prototypes

Small Godot 4.7.2 **.NET (C#)** project for low-poly 3D building prototypes.
Asset / prototyping work only. The game (`packages/*`, `server/`) does not use it.

## What's in it

A 3x3 tile board seen from a fixed isometric camera, with five buildings and a few units:

| Tile | Building |
|---|---|
| top row | Farm (barn, silo, field) · Cottage · Lumber camp (sawmill shed, water wheel, log pile) |
| middle row | grove · **Keep** (tower, crenellated walls, gatehouse, corner towers) · Quarry (rock face, crane, cart rails) |
| bottom row | grove · meadow · grove |

Every building is a `Node3D` made of `MeshInstance3D` parts (boxes, prisms,
cylinders, low-poly spheres) with flat colours from one shared palette.
No textures, no high-poly detail.

**Building detail.** Farm: footing, white trim, X-braced door, weathervane, silo bands,
hay bales, trough, fence, scarecrow. Cottage: stone foundation, half-timber braces,
shutters, sills, lantern, flower box, woodpile, picket fence, chimney smoke.
Lumber camp: plank back wall, mill stream and water wheel, spinning toothed saw,
handcart, stump with axe. Quarry: terraced face with strata, boulders, rails and stone
cart, crane with brace, counterweight and winch. Keep: crenellations, gatehouse with
portcullis and torches, tower slits and bands, courtyard well and barrels, four-piece banner.

**Wear stages.** Every building has three stages: **clean**, **worn** (moss, cracks,
patched planks, crooked shutters, weeds, grime) and **damaged** (roof holes, rubble,
scorch marks, collapsed shed roof, snapped crane boom, broken chimney, breached Keep wall
with smoke, fallen tower roof, torn banner). Machines stop when their building is damaged.

**Animations.** Keep banner flutters (harder in rain), torches flicker, cottage chimney
smokes, water wheel and saw blade spin, log slides into the saw, crane winch raises and
lowers its load, farm weathervane swings.

**Units.** Militia (pitchfork), Spearman (spear, round shield, helmet), Archer (hood,
bow, quiver) and Scout (rider with lance on a horse). Each has an **idle** clip
(breathing, glancing around; the horse lowers its head and swishes its tail) and a
**walk** clip (legs, arm swing, bob; diagonal-pair gait for the horse). On the board:
two spearmen at the Keep gate, an archer on the wall walk and one in the meadow, a
militiaman at the cottage door and one patrolling between the Farm and the Keep.

**March path.** The scout rides a loop: meadow → Keep gate → Quarry → Lumber camp → meadow.
A dotted glowing path shows the route; dots behind the rider disappear and a pulse runs
ahead. States: **Marching** → **Arriving** (rider slows, destination ring pulses fast) →
**Posted** (rider idles, green stake planted, path fades). After 4 seconds it marches on.

**Weather response.** Snow: snow caps grow on roofs, wall tops, trees, rocks, logs and on
unit shoulders, helmets and the horse's back; units walk at 60% speed. Rain: puddles spread
on paths and yards, surfaces turn dark and glossy, units walk at 85%, flags and smoke get
more wind. Clear: the snow melts and the puddles dry up.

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
| **Tab** / **Shift+Tab** | Select next / previous building (gold outline on its tile) |
| **G** | Cycle wear on the selected building: clean → worn → damaged |
| **Shift+G** | Cycle wear on all buildings at once |
| **M** | Send the scout to the next stop now |
| **Space** | Pause / resume building animations |
| **Q / E** | Rotate camera 90° left / right |
| Mouse wheel | Zoom |
| **P** | Switch orthographic ↔ low-perspective camera |
| **F8** | Export each unit to its own `.glb` (with idle + walk animations) |
| **F9** | Export each building to its own `.glb` (current wear stage) |
| **F10** | Save the current view as a PNG (control panel hidden) |

The on-screen panel (top-left) has buttons for all of these and shows the scout's state.

Weather changes fog colour and density, tints the shared materials (wet and
darker in rain, frosted in snow), turns on rain or snow particles, and grows or
removes snow caps and puddles.

## Exporting

- **F9** writes `Farm.glb`, `Cottage.glb`, `LumberCamp.glb`, `Quarry.glb`,
  `Keep.glb` into `godot/buildings/exports/` (when run from the editor).
  A building in the worn or damaged stage is written as `Farm_worn.glb` /
  `Farm_damaged.glb` instead. Export always uses clear-weather colours, leaves out
  snow, puddles and smoke, and puts animated parts back in their rest pose. The
  grime tint is not exported (only the wear props are). Each building sits at its own
  origin on y = 0, so the files drop straight into Blender or three.js.
- **F8** writes `Militia.glb`, `Spearman.glb`, `Archer.glb`, `Scout.glb`, each with
  two animations named `idle` and `walk`.
- **Everything at once:** from a terminal in the repo folder run
  `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export`
  (use the full path to your Godot exe). It writes all three wear stages of every
  building plus all units, then closes.
- **F10** saves a PNG into the same folder. Use Q/E for the four facings
  if you want sprite sheets.
- `exports/` is git-ignored.

## Files

```
project.godot                Godot project settings (main scene, C# assembly name)
SecondCrownBuildings.csproj  C# project (Godot.NET.Sdk 4.7.2, net8.0)
scenes/main.tscn             Main scene: one Node3D with Main.cs
scripts/Main.cs              Board, units, UI, input, glTF/PNG export
scripts/BuildingFactory.cs   The five buildings + trees: detail, wear props, snow caps, puddles
scripts/Parts.cs             Primitive helpers, roof patches, snow/puddle/smoke props, animation tags
scripts/Wear.cs              Clean / worn / damaged stages and grime overlay
scripts/Ambient.cs           Building animations (wheel, saw, flag, winch, torches, vane)
scripts/WeatherFx.cs         Snow caps, puddles, wind and unit walk speed per weather
scripts/UnitFactory.cs       Militia, Spearman, Archer, Scout rigs + idle/walk clips
scripts/Unit.cs              Unit node (AnimationPlayer, speed, turning) + clip builder
scripts/Patrol.cs            Walks a unit back and forth
scripts/MarchPath.cs         Dotted march path with marching / arriving / posted states
scripts/Palette.cs           Shared flat materials + weather tint
scripts/SkyController.cs     Sun, environment/fog, day/night, rain/snow
scripts/IsoCamera.cs         Fixed-angle isometric camera
```

To add a building: write a new method in `BuildingFactory.cs`, add its name
to `Kinds`, put it in the `Layout` grid in `Main.cs`, and add its tile to
`BuildingTiles` in `Main.cs`. Put worn/damaged props in `Wear.Group(root, ...)`
and weather props via `SnowPrism` / `SnowSlab` / `Puddle` from `Parts.cs`.

To add a unit: write a method in `UnitFactory.cs` using `Humanoid(...)` and
`HumanClips(...)`, and add its name to `UnitFactory.Kinds`.
