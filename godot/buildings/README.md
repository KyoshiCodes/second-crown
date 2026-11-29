# Second Crown — Godot building prototypes

Small Godot 4.7.2 **.NET (C#)** project for low-poly 3D building prototypes.
Asset / prototyping work only. The game (`packages/*`, `server/`) does not use it.

## What's in it

A 3x3 tile board seen from a fixed isometric camera, with five buildings, four tile props, seven unit
types, combat poses, a short skirmish encounter, two info panels, a few world events and a dawn → day → dusk → night cycle:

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

**Skirmish encounter (K).** A short prototype fight, not a combat system. Press **K** and six new units
appear with a pop: a **player** squad (two spearmen and an archer, blue rings) forms up just east of the Keep
gate, and a **hostile** group (two militia and a skirmisher, red rings) stands at the east edge. After a
second both sides take their combat stance and advance. Each unit walks to the nearest enemy until it is in
reach (melee, 0.34) or in range (archer / skirmisher advance onto the clearing and use their projectile range),
turns to face it and attacks on a cooldown with its normal **attack** clip, so you get the usual clash sparks,
targeted arrows and javelins, and a compact impact spark + shock ring when blows land (missed shots stick wide
in the ground). Team rings pulse brightly on swings and hits, hits show **-1** and a flinch, misses show **miss**;
hit points are pips above each unit (spearmen 3, archer 2, militia 3 and 2, skirmisher 2). A unit at 0 topples over. When one side has nobody standing, the other side
**wins**: survivors relax and get a gold pop. It takes roughly 10–20 seconds and 15–30 attacks. Press **K**
again to stop it at any time, or to clear the board after it ends. The outcome is seeded by the encounter
number (encounter #1 always plays out the same way).
- **Weather:** units walk at the weather speed (60% in snow, 85% in rain), arrive with snow caps in snow and
  kick up night-dimmed splashes / snow; rain and snow drop ranged hit chance from 65% to 50% / 45% (melee stays 75%).
- **Time of day:** team rings stay legible in snow and strengthen at night; impact sparks, flashes and pops already follow the night.
- The board's own units are not part of it (R and C still act on them only); U wear applies to both.

**Info panels.** Two compact cards tucked into the right corners, clear of the board and adaptive across day, snow and night (clicks pass through them):
- **Selected** (bottom right): the selected building (name, wear stage, condition 100 / 70 / 35%, its role,
  and whether it is burning or has an omen) or the selected unit (kind, board unit or player / hostile, wear
  stage, attack type and reach or range, walk speed with the weather slow-down, and stance or hit points and
  what it is doing). **Tab** picks a building, **V** / **Shift+V** a unit (a pulsing gold ring follows it), a
  **left click** picks the nearest unit under the cursor or the building whose tile you clicked, **Esc** goes
  back to the building. Roles and condition are display placeholders, not game numbers.
- **Encounter** (top right): a compact "Press K to start skirmish" prompt until you press K; then the encounter number, live standing count, its status
  (Mustering, Advancing, Fighting — N exchanges, *Side* wins after N exchanges), every unit with its side
  colour, `▸` selection highlight, hit-point pips and action (advancing, fighting, shooting, down, victorious), and a weather impact note.

**World events.**
- **Fire** on a building: blocky flames, embers, a smoke plume and a flickering orange light.
  Rain damps it to a smoulder (22%, no embers) and the smoke turns to pale steam; snow shrinks it (65%).
  Wind leans the flames.
- **Omen** over a tile or a unit: a slowly turning violet crystal with a tilted halo, a pulsing ring on
  the ground, rising motes and a soft light. Snow fades it to 28%, rain dims it to 62% and the motes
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

**Props.** Four small pieces that sit on tiles between the buildings, at the same scale (a person is
about 0.32 tall):
- **Well** (meadow, under the Keep's south wall): stone ring with set blocks, roofed winch with crank,
  a bucket that swings on its rope, a spare bucket and a trough. Ripples spread across the water, faster
  in rain; in snow the water freezes over (ice disc, no ripples) and the roof gets a snow cap.
- **Market stall** (south-east grove): counter with apples, cabbages, loaves and a cloth bolt, crates and a
  sack behind, a basket in front, a red-and-cream striped awning whose front flaps sway in the wind, a
  hanging sign, and a warm evening lantern. Snow settles on the awning.
- **Campfire** (open corner of the west grove): ash bed, stone ring, log teepee, cooking tripod with a pot,
  two log seats and firewood. Flickering mesh flames, pulsing ember core, flame and ember particles, smoke
  and a warm light. Rain damps it to a smoulder with pale billowing steam, snow lowers it; its light is
  faint by day and warm across the camp at night.
- **Boundary banners** (two, on the meadow's south corners): pointed stake on a rock cairn with a gold
  finial and a three-segment red-and-gold banner that flutters like the Keep's, harder in rain.

**Time of day.** The sky runs **dawn → day → dusk → night**. Dawn: low peach sun from the east, pink sky,
windows still faintly lit. Day: high warm sun. Dusk: low orange sun from the west, violet shade, windows
lighting up. Night: blue moonlight. The sun moves across the sky (long shadows at dawn and dusk) and only
ever turns one way. **T** steps to the next phase (Shift+T back), **Y** plays the cycle (10 s per phase,
40 s per day), **N** is still a quick day ↔ night flip. Weather blends on top of whatever time it is.
What follows the time of day:
- **Windows** and the cottage **lantern** glow from dusk to dawn (off at noon, brightest at night).
- **Torches** at the Keep gate and the lantern carry small lights that are faint by day and full at night;
  torch and campfire flames burn brighter at night.
- The **omen** is washed out in daylight and vivid at night (light, crystal, beam, ground ring, motes).
- **Fire** light and embers, clash flashes and pop rings read stronger at night.
- **Rain and snow** particles dim at night instead of glowing white.

**Fireflies & leaves (L).** A soft ambient effect you can switch on and off. Fireflies (blinking
yellow-green motes drifting low over the board) fade in at dusk and are full at night; a few green, gold
and rust leaves drift down and tumble by day. Rain thins both out, snow hides both. On by default.

**Particle style.** All effects share one look (`FxStyle.cs`): flames, embers and sparks use the same
white-hot → amber → red ramp with an additive glow; motes and leaves use a soft fade-in / fade-out ramp;
particles shrink or swell over their life instead of popping out. Fire and omens now arrive with the same
expanding pop ring and light flash as a clash. Fire embers cool and shrink and drift with the wind, omen
motes swell and fade, rain has mixed drop lengths and shrinking splashes, snow has mixed flake sizes and a
slow swirl.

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
| **T** / **Shift+T** | Step time of day forward / back: dawn → day → dusk → night (1.5 s blend) |
| **Y** | Play / pause the day cycle (10 s per phase) |
| **N** | Quick day ↔ night flip (day goes through dusk; night goes through dawn) |
| **L** | Fireflies & leaves on / off |
| **W** | Cycle weather: clear → rain → snow |
| **1 / 2 / 3** | Clear / rain / snow directly |
| **Tab** / **Shift+Tab** | Select next / previous building (gold outline on its tile) |
| **G** | Cycle wear on the selected building: clean → worn → damaged |
| **Shift+G** | Cycle wear on all buildings at once |
| **M** | Send the scout to the next stop now |
| **R** | Toggle combat stance (ready ↔ at ease) for all units |
| **C** | Clash: every unit attacks once (sparks, arrows, javelins, catapult stone) |
| **U** | Cycle wear on all units: clean → worn → damaged (board and encounter units) |
| **K** | Start a skirmish encounter / stop it / clear it after it ends |
| **V** / **Shift+V** | Select next / previous unit (gold ring; shown in the Selected panel) |
| Left click | Select the unit under the cursor, or the building on the clicked tile |
| **Esc** | Drop the unit selection (Selected panel shows the Tab building again) |
| **F** | Set / put out a fire on the selected building |
| **Shift+F** | Put out all fires |
| **O** | Show / clear an omen over the selected building's tile |
| **Shift+O** | Move the unit omen to the next unit (after the last unit it goes away) |
| **Space** | Pause / resume building and prop animations (night lights still follow time of day) |
| **Q / E** | Rotate camera 90° left / right |
| Mouse wheel | Zoom |
| **P** | Switch orthographic ↔ low-perspective camera |
| **F8** | Export each unit to its own `.glb` (`idle`, `walk`, `ready`, `attack` clips, current unit wear stage) plus the two encounter team rings |
| **F9** | Export each building to its own `.glb` (current wear stage) |
| **F10** | Save the current view as a PNG (control panel, info panels and selection rings hidden) |

The on-screen panel (top-left) has buttons for all of these and shows the scout's state. The first row is
time of day (current phase / next, play-pause, day-night flip); the second is weather and fireflies. It also
has **Start / Stop / Clear skirmish [K]** and **Select next unit [V]** buttons. The Selected and Encounter
panels sit on the right.
Tab picks the building that **F** and **O** act on. CLI flags `-- --export`, `-- --shots` and `-- --skirmish`
batch-export models, phase screenshots and skirmish previews (see Exporting below).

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
  F8 also writes `TeamRing_Player.glb` and `TeamRing_Hostile.glb`, the flat coloured base ring that sits under
  each encounter unit. Encounter units themselves are the same seven unit kinds, so their models and clips are
  the normal F8 files; hit-point pips, floating text and the selection ring are never exported.
- **Everything at once:** from a terminal in the repo folder run
  `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --export`
  (use the full path to your Godot exe). It writes all three wear stages of every
  building and every unit, then closes.
- **Time-of-day previews:** `Godot_v4.7.2-stable_mono_win64_console.exe --path godot/buildings -- --shots`
  saves `time_dawn.png`, `time_day.png`, `time_dusk.png`, `time_night.png` into `exports/` (panel hidden),
  then closes. Needs a window (not `--headless`).
- **Skirmish previews:** same exe with `-- --skirmish` plays two encounters (clear day, then snowy night) and
  saves `skirmish_day_fight.png` (close-up), `skirmish_day_over.png`, `skirmish_night_snow_fight.png`,
  `skirmish_night_snow_over.png` with the panels showing, prints each outcome, then closes. Needs a window.
- Props (well, stall, campfire, banners) are not exported yet; they are board dressing for now.
- **F10** saves a PNG into the same folder. Use Q/E for the four facings
  if you want sprite sheets.
- `exports/` is git-ignored.

## Files

```
project.godot                Godot project settings (main scene, C# assembly name)
SecondCrownBuildings.csproj  C# project (Godot.NET.Sdk 4.7.2, net8.0)
scenes/main.tscn             Main scene: one Node3D with Main.cs
scripts/Main.cs              Board, props, units, combat / event / time keys, unit selection + picking, UI and
                             info panel text, input, glTF/PNG export, --export / --shots / --skirmish batch modes
scripts/Encounter.cs         Skirmish (K): spawns both squads, advance / attack / hit / fall loop, outcome, team rings
scripts/Hud.cs               HudPanel: dark corner card with BBCode text (Selected, Encounter panels)
scripts/BuildingFactory.cs   The five buildings + trees: detail, wear props, snow caps, puddles, torch lights
scripts/PropFactory.cs       Tile props: well, market stall, campfire, boundary banner
scripts/CampfireFx.cs        Campfire flame / ember / smoke particles and light (weather + time of day)
scripts/AmbientMotes.cs      Fireflies (night) and drifting leaves (day), toggled with L
scripts/FxStyle.cs           Shared particle look: hot ramp, soft ramp, glow/soft materials, pop ring, night boost
scripts/Parts.cs             Primitive helpers, roof patches, snow/ice/puddle/smoke props, night lights, animation tags
scripts/Wear.cs              Clean / worn / damaged stages and grime overlay
scripts/Ambient.cs           Animations (wheel, saw, flag, winch, torches, vane, ripple, sway) + night lights
scripts/WeatherFx.cs         Snow caps, puddles, wind and unit walk speed per weather (ApplyTo for late-spawned units)
scripts/UnitFactory.cs       Seven unit rigs, wear props, idle/walk/ready/attack clips
scripts/Unit.cs              Unit node (AnimationPlayer, speed, stance, attack + strike) + clip builder
scripts/Effects.cs           Clash sparks/flash/dust and arrow / javelin / stone projectiles
scripts/WorldEvent.cs        Base for toggleable events (weather-driven strength, fade in/out)
scripts/FireEvent.cs         Fire on a building (flames, embers, smoke/steam, light)
scripts/OmenEvent.cs         Omen over a tile or unit (crystal, halo, ground ring, motes, light)
scripts/Patrol.cs            Walks a unit back and forth
scripts/MarchPath.cs         Dotted march path with marching / arriving / posted states
scripts/Palette.cs           Shared flat materials + weather tint
scripts/SkyController.cs     Sun, environment/fog, dawn/day/dusk/night cycle (DayCycle), rain/snow
scripts/IsoCamera.cs         Fixed-angle isometric camera
```

To add a building: write a new method in `BuildingFactory.cs`, add its name
to `Kinds`, put it in the `Layout` grid in `Main.cs`, and add its tile to
`BuildingTiles` in `Main.cs`. Put worn/damaged props in `Wear.Group(root, ...)`
and weather props via `SnowPrism` / `SnowSlab` / `Puddle` from `Parts.cs`.

To add a prop: write a method in `PropFactory.cs`, add its name to `PropFactory.Kinds`, and place it with
`Put(...)` in `Main.BuildProps()`. Tag moving parts with `Wave(...)` (`"sway"`, `"ripple"`, `"flutter"`,
`"flicker"`) and Ambient picks them up. A light that should follow the time of day goes in
`Parts.NightLight(...)`. A node class with its own `_Process` needs its own file named after the class
(Godot C# rule), like `CampfireFx.cs`.

To add a unit: write a method in `UnitFactory.cs` using `Humanoid(...)` (or `Horse(...)` +
`Rider(...)`), set `b.Weapon`, call `HumanWear(b)`, build clips with `HumanClips(...)` and
`HumanCombat(...)` with one of the pose sets (`ThrustPoses`, `ShootPoses`, `ThrowPoses`,
`LancePoses`), pass all four to `AddPlayer`, set `StrikeNode` / `Strike` / `Range` on the unit, and add
its name to `UnitFactory.Kinds`. Every clip of one unit must animate the same nodes.
