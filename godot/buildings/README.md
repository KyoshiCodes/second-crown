# Second Crown — Godot building prototypes

Small Godot 4.7.2 **.NET (C#)** project for low-poly 3D building prototypes.
Asset / prototyping work only. The game (`packages/*`, `server/`) does not use it.

## What's in it

A 3x3 tile board seen from a fixed isometric camera, with five buildings, seven unit types,
combat poses and a few world events:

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

**More units.** Skirmisher (leather cap, buckler, a javelin in hand and three spare on the back),
Knight (heavy cavalry: rider in mail with a white surcoat and red cross, great helm, kite shield and a
long lance, on a grey horse with blue-and-gold barding, steel chamfron and crinet) and a Catapult
(four-wheeled torsion engine: rope skein, throwing arm with a cup and stone, stop bar, winch). Each has
**idle** and **walk** clips; the catapult's walk rolls its wheels exactly one turn per cycle. On the
board: a skirmisher standing in the meadow and one pacing below the Keep, the knight riding the south
edge, the catapult in the south-west grove aimed north.

**Combat poses.** Every unit has two more clips. **ready** is a looping combat stance (spear and
pitchfork levelled, bow arm out with an arrow nocked, javelin cocked behind the head, lance couched,
catapult arm cranked down). **attack** is a one-shot blow from that stance: thrust (militia,
spearman), draw and loose (archer), throw (skirmisher), lance charge with the horse lunging (scout,
knight), and the catapult arm whipping up against its stop bar. At the strike frame melee units throw a
**clash**: sparks, a white-hot flash, a light pop and kicked-up ground. Ranged units loose a real
projectile (arrow, javelin, stone) that arcs to the ground and puffs on impact; the javelin and stone
leave the unit and come back when the clip ends. Kicked-up ground follows the weather: dust when
clear, splashes in rain, snow puffs in snow. Units stop walking while they attack.

**World events.**
- **Fire** on a building: blocky flames, embers, a smoke plume and a flickering orange light.
  Rain damps it to a smoulder (30%, no embers) and the smoke turns to pale steam; snow shrinks it (70%).
  Wind leans the flames.
- **Omen** over a tile or a unit: a slowly turning violet crystal with a tilted halo, a pulsing ring on
  the ground, rising motes and a soft light. Snow fades it to 35%, rain dims it to 65% and the motes
  drift down. Both fade in when started and fade out when stopped.

**Unit wear.** Units use the same clean / worn / damaged stages as buildings (**U**). Worn: mud on
boots and hooves, a patch on the back, dirt down the side, mud on the catapult beam, a new plank on its
rail, moss. Damaged: head and arm bandages, a scorched side and a tear, a scorched flank and a
bandaged foreleg on horses, gashed shields, and on the catapult a scorched frame, a splinted arm and a
missing deck plank lying beside it. The mottled grime overlay applies too. Snow caps sit on the new
units' heads, shoulders, the horse's back and the catapult's rails, stop bar and arm.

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
| **R** | Toggle combat stance (ready ↔ at ease) for all units |
| **C** | Clash: every unit attacks once (sparks, arrows, javelins, catapult stone) |
| **U** | Cycle wear on all units: clean → worn → damaged |
| **F** | Set / put out a fire on the selected building |
| **Shift+F** | Put out all fires |
| **O** | Show / clear an omen over the selected building's tile |
| **Shift+O** | Move the unit omen to the next unit (after the last unit it goes away) |
| **Space** | Pause / resume building animations |
| **Q / E** | Rotate camera 90° left / right |
| Mouse wheel | Zoom |
| **P** | Switch orthographic ↔ low-perspective camera |
| **F8** | Export each unit to its own `.glb` (with idle + walk animations) |
| **F9** | Export each building to its own `.glb` (current wear stage) |
| **F10** | Save the current view as a PNG (control panel hidden) |

The on-screen panel (top-left) has buttons for all of these and shows the scout's state.
Tab picks the building that **F** and **O** act on.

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
- **F8** writes `Militia.glb`, `Spearman.glb`, `Archer.glb`, `Scout.glb`, `Skirmisher.glb`,
  `Knight.glb`, `Catapult.glb`, each with four animations named `idle`, `walk`, `ready` and
  `attack`. Units are written in the current unit wear stage (**U**): `Knight_worn.glb`,
  `Knight_damaged.glb`. Fires, omens, clash effects and projectiles are never exported.
- **Everything at once:** from a terminal in the repo folder run
  `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export`
  (use the full path to your Godot exe). It writes all three wear stages of every
  building and every unit, then closes.
- **F10** saves a PNG into the same folder. Use Q/E for the four facings
  if you want sprite sheets.
- `exports/` is git-ignored.

## Files

```
project.godot                Godot project settings (main scene, C# assembly name)
SecondCrownBuildings.csproj  C# project (Godot.NET.Sdk 4.7.2, net8.0)
scenes/main.tscn             Main scene: one Node3D with Main.cs
scripts/Main.cs              Board, units, combat / event keys, UI, input, glTF/PNG export
scripts/BuildingFactory.cs   The five buildings + trees: detail, wear props, snow caps, puddles
scripts/Parts.cs             Primitive helpers, roof patches, snow/puddle/smoke props, animation tags
scripts/Wear.cs              Clean / worn / damaged stages and grime overlay
scripts/Ambient.cs           Building animations (wheel, saw, flag, winch, torches, vane)
scripts/WeatherFx.cs         Snow caps, puddles, wind and unit walk speed per weather
scripts/UnitFactory.cs       Seven unit rigs, wear props, idle/walk/ready/attack clips
scripts/Unit.cs              Unit node (AnimationPlayer, speed, stance, attack + strike) + clip builder
scripts/Effects.cs           Clash sparks/flash/dust and arrow / javelin / stone projectiles
scripts/WorldEvent.cs        Base for toggleable events (weather-driven strength, fade in/out)
scripts/FireEvent.cs         Fire on a building (flames, embers, smoke/steam, light)
scripts/OmenEvent.cs         Omen over a tile or unit (crystal, halo, ground ring, motes, light)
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

To add a unit: write a method in `UnitFactory.cs` using `Humanoid(...)` (or `Horse(...)` +
`Rider(...)`), set `b.Weapon`, call `HumanWear(b)`, build clips with `HumanClips(...)` and
`HumanCombat(...)` with one of the pose sets (`ThrustPoses`, `ShootPoses`, `ThrowPoses`,
`LancePoses`), pass all four to `AddPlayer`, set `StrikeNode` / `Strike` / `Range` on the unit, and add
its name to `UnitFactory.Kinds`. Every clip of one unit must animate the same nodes.
