# Second Crown — Godot building prototypes

Small Godot 4.7.2 **.NET (C#)** project for low-poly 3D building prototypes.
Asset / prototyping work only. The game (`packages/*`, `server/`) does not use it.

## What's in it

A **6x6** tile board seen from a fixed isometric camera, with every building type from the live game (21), four
tile props, every unit type (20), combat poses, a short skirmish encounter, two info panels, a few world events and a
dawn → day → dusk → night cycle. North is row 0; the Keep is at row 2, col 2 (the world origin):

| | col 0 | col 1 | col 2 | col 3 | col 4 | col 5 |
|---|---|---|---|---|---|---|
| row 0 | Walls (corner) | Walls | Walls | Walls | Walls | Watchtower |
| row 1 | Gate | Chapel | Cottage | Academy | Mint | Lumber Camp |
| row 2 | Walls | grove | **Keep** | Barracks | Market | Sawmill |
| row 3 | Infirmary | grove | meadow | field | field | Quarry |
| row 4 | Granary | Farm | Stables | Archery Range | Siege Workshop | Mason Yard |
| row 5 | grove | meadow | grove | field | grove | Gold Mine |

Walls and the Gate hold the north and west rim (the far side from the default camera). The west-rim pieces are turned
90° so their wall runs along the edge and the gate faces out. The north-west wall is a corner piece with a second arm.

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

**Added buildings** (same rules: flat palette, wear props, snow caps, puddles, moving parts that stop when damaged):
- **Gold Mine:** rocky hill with a gold vein, timbered adit with a lantern, rails and an ore cart with gold, spoil heap,
  turning winch wheel, sluice and gold pan. Damaged: adit caved in, cart toppled, ore spilled, dust.
- **Granary:** wooden store on staddle stones under thatch, steps, round grain bin, sacks, grain cart. Damaged: tipped
  staddle, spilled grain, fallen bin cap.
- **Sawmill:** two-storey mill with a gallery, frame saw sliding up and down over a log carriage, water race and wheel,
  plank stacks. Damaged: saw stops, stack collapses, paddle lost.
- **Mason Yard:** stone lodge, work bench, half-carved column, stacked blocks, treadwheel crane with a hanging block.
  Damaged: jib broken, column toppled.
- **Market:** paved square, fountain with ripples (ice in snow), three striped stalls, crates, barrels, sacks.
  Damaged: one awning down, scorched paving, spilled goods, smoke.
- **Mint:** strongroom with gold course, barred windows, iron-banded door, furnace chimney, lean-to with a spinning coin
  press, coin chest. Damaged: chimney broken, lean-to collapsed, coins spilled.
- **Barracks:** long timber-framed hall with a shield over the door, training yard with straw dummies, spear rack, rope
  sparring ring, banner. Damaged: dummy down, straw scattered, broken spear.
- **Stables:** long stable with four half-door bays, hay loft, horse weathervane, paddock fence, trough, bales, saddle.
  Damaged: loose half-door, rail down.
- **Archery Range:** shooting line, three straw targets with arrows, shelter with a bow rack, arrow barrel, pennants.
  Damaged: target knocked over, shelter roof down.
- **Academy:** stone hall with arched windows and a columned porch, round observatory tower with a slowly turning copper
  dome and telescope, sundial, book cart, banner. Damaged: dome broken, column toppled, pages scattered.
- **Siege Workshop:** big open shed over a half-built siege tower frame, battering ram under its own roof, timber stack,
  rope coils, spare wheel, turning grindstone. Damaged: shed roof collapsed.
- **Watchtower:** stone base, braced timber tower with ladder, platform with railing and a brazier (lit at night),
  pyramid roof with pennant. Damaged: roof fallen, rail broken, brazier knocked down.
- **Chapel:** stone nave with buttresses and lancet windows, rose window, bell tower with a swinging bell and spire,
  churchyard with headstones and a yew. Damaged: spire fallen, rose window broken.
- **Infirmary:** whitewashed ward, herb sign, cots under an awning, herb beds, laundry line with swaying sheets.
  Damaged: awning down, torn sheet, scorched beds.
- **Walls:** one rim segment per tile (wall walk, merlons, stairs, buttresses, torch, corner tower). Damaged: breach in
  the middle, tower roof fallen, smoke.
- **Gate:** gatehouse with two towers, arch, doors, portcullis, banners, torches and wall stubs. Damaged: burnt doors,
  bent bars, one tower top crumbled.

**Wear stages.** Every building has three stages: **clean**, **worn** (moss, cracks,
patched planks, crooked shutters, weeds, grime) and **damaged** (roof holes, rubble,
scorch marks, collapsed shed roof, snapped crane boom, broken chimney, breached Keep wall
with smoke, fallen tower roof, torn banner). Machines stop when their building is damaged.

**Animations.** Keep banner flutters (harder in rain), torches flicker, cottage chimney
smokes, water wheel and saw blade spin, log slides into the saw, crane winch raises and
lowers its load, farm weathervane swings. Added buildings add a reciprocating frame saw and race wheel (Sawmill),
treadwheel and gently swaying crane load (Mason Yard), gold mine winch wheel, spinning coin press (Mint),
grindstone (Siege Workshop), swinging Chapel bell, turning Academy observatory dome, swaying Infirmary sign and laundry,
Market fountain ripples and striped stall flaps, and dusk/night lanterns across the Watchtower, Chapel, Academy, Mint, Barracks, Stables, Siege Workshop and Gold Mine.

**Units.** Militia (pitchfork), Spearman (spear, round shield, helmet), Archer (hood,
bow, quiver) and Scout (rider with lance on a horse). Each has an **idle** clip
(breathing, glancing around; the horse lowers its head and swishes its tail) and a
**walk** clip (legs, arm swing, bob; diagonal-pair gait for the horse). On the board:
two spearmen at the Keep gate, an archer on the wall walk and one in the meadow, a
militiaman at the cottage door and one patrolling the lane between the Infirmary and the Farm.

**Added units** (all with idle, walk, ready and attack, the three wear stages and snow caps):
- **Banner** (colour guard: kettle hat, red tunic, standard with a fluttering flag in every clip; jabs with the finial),
  **Warden** (sallet, tower shield, arming sword), **Ranger** (wide hat, long cloak, longbow), **Champion** (taller,
  crowned helm, purple surcoat and cape, two-handed greatsword), **Halberdier** (striped doublet, morion, halberd),
  **Cedar Stalker** (leafy hood, javelins), **Reef Raider** (striped shirt, bandana, boarding axe, salt shield),
  **Ironclad** (full plate, barred great helm, war hammer; slow).
- Mounted: **Cavalry** (black horse, kettle hat, couched spear), **Outrider** (light bay with saddlebags, hooded rider,
  sabre), **Lancer** (green barding, long pennoned lance), **Dune Lancer** (palomino, robes and turban, tasselled
  lance), **Horse Archer** (steppe pony, fur hat, recurve bow).
- Attacks: sword, axe, hammer and halberd use a new **overhead cut** (blade up in front, raised over the head, brought
  down); the Outrider cuts from the saddle; the Horse Archer draws and looses from the saddle.
- On the board: a halberdier and a warden inside the Gate, the banner bearer by the Keep gate, the champion and the
  ironclad sparring in the Barracks ring, the lancer and dune lancer in the Stables paddock, the ranger on the archery
  line, a horse archer riding the west lane. Cavalry, Outrider, Cedar Stalker and Reef Raider appear in the skirmish.
- The Scout stays as before; the live game's light scout horse is the Outrider. The Catapult is the Siege Engine.

**More units.** Skirmisher (leather cap, buckler, a javelin in hand and three spare on the back),
Knight (heavy cavalry: rider in mail with a white surcoat and red cross, great helm, kite shield and a
long lance, on a grey horse with blue-and-gold barding, steel chamfron and crinet) and a Catapult
(four-wheeled torsion engine: rope skein, throwing arm with a cup and stone, stop bar, winch). Each has
**idle** and **walk** clips; the catapult's walk rolls its wheels exactly one turn per cycle. On the
board: a skirmisher standing in the meadow and one pacing below the Keep, the knight riding the lane south
of the Archery Range, the catapult in the south-west grove aimed north.

**Combat poses.** Every unit has two more clips. **ready** is a looping combat stance (spear and
pitchfork levelled, bow arm out with an arrow nocked, javelin cocked behind the head, lance couched,
catapult arm cranked down). **attack** is a one-shot blow from that stance: thrust (militia,
spearman), draw and loose (archer), throw (skirmisher), lance charge with the horse lunging (scout,
knight), and the catapult arm whipping up against its stop bar. At the strike frame melee units throw a
**clash**: sparks, a white-hot flash, a light pop and kicked-up ground. Ranged units loose a real
projectile (arrow, javelin, stone) that arcs to the ground and puffs on impact; the javelin and stone
leave the unit and come back when the clip ends. Kicked-up ground follows the weather: dust when
clear, splashes in rain, snow puffs in snow. Units stop walking while they attack.

**Skirmish encounter (K).** A short prototype fight, not a combat system. Press **K** and eight new units
appear with a pop on the open field row south of the Barracks and Market: a **player** squad (halberdier, spearman,
ranger and cavalry, blue rings) forms up at the meadow's east edge, and a **hostile** group (reef raider, militia,
cedar stalker and outrider, red rings) stands on the Quarry side. After a
second both sides take their combat stance and advance. Each unit walks to the nearest enemy until it is in
reach (melee 0.34, mounted 0.44) or in range (ranger / cedar stalker advance onto the clearing and use their projectile range),
turns to face it and attacks on a cooldown with its normal **attack** clip, so you get the usual clash sparks,
targeted arrows and javelins, and a compact impact spark + shock ring when blows land (missed shots stick wide
in the ground). Team rings (scaled up around mounted units) pulse brightly on swings and hits, hits show **-1** and a flinch, misses show **miss**;
hit points are pips above each unit (halberdier, spearman, cavalry 3, ranger 2; reef raider, militia, outrider 3,
cedar stalker 2). A unit at 0 topples over. When one side has nobody standing, the other side
**wins**: survivors relax and get a gold pop. It takes roughly 12–20 seconds and about 30 attacks. Press **K**
again to stop it at any time, or to clear the board after it ends. The outcome is seeded by the encounter
number (encounter #1 always plays out the same way).
- **Weather:** units walk at the weather speed (60% in snow, 85% in rain), arrive with snow caps in snow and
  kick up night-dimmed splashes / snow; rain and snow drop ranged hit chance from 65% to 50% / 45% (melee stays 75%).
- **Time of day:** team rings stay legible in snow and strengthen at night; impact sparks, flashes and pops already follow the night.
- The board's own units are not part of it (R and C still act on them only); U wear applies to both.

**Info panels.** Two compact cards tucked into the right corners, clear of the board and adaptive across day, snow and night (clicks pass through them):
- **Selected** (bottom right): the selected building (name, tile A1–F6 — column letter west to east, row number
  north to south — wear stage, condition 100 / 70 / 35%, its role, activity: running / bustling / stopped / paused and
  whether its lights are lit, the Chapel's next peal, the Market's hours, up to three units standing on the tile, and
  whether it is burning or has an omen) or the selected unit (kind, board unit / townsfolk / player / hostile, tile,
  its duty or walker route and what it is doing now, wear stage, attack type and reach or range, walk speed with the
  weather slow-down, and stance or hit points). The header shows "following" while **Z** tracks the unit. **Tab** picks a building, **V** / **Shift+V** a unit (a pulsing gold ring follows it), a
  **left click** picks the nearest unit under the cursor or the building whose tile you clicked (an empty tile only
  moves your presence marker), **Esc** goes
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

**March path.** The scout rides a loop along the lanes between tiles: meadow → Keep gate → Quarry → Lumber Camp →
meadow.
A dotted glowing path shows the route; dots behind the rider disappear and a pulse runs
ahead. States: **Marching** → **Arriving** (rider slows, destination ring pulses fast) →
**Posted** (rider idles, green stake planted, path fades). After 4 seconds it marches on.

**Props.** Four small pieces that sit on tiles between the buildings, at the same scale (a person is
about 0.32 tall):
- **Well** (meadow, under the Keep's south wall): stone ring with set blocks, roofed winch with crank,
  a bucket that swings on its rope, a spare bucket and a trough. Ripples spread across the water, faster
  in rain; in snow the water freezes over (ice disc, no ripples) and the roof gets a snow cap.
- **Market stall** (south meadow, below the Farm; the Market building has three more): counter with apples, cabbages, loaves and a cloth bolt, crates and a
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

**Living board (Life tab).** Small things happen on their own. Nothing is random: loops and schedules are fixed, so
the board plays out the same way every run.
- **Ambient walkers** (4, **X** hides / shows them): a **Villager** with a water bucket (straw hat, apron) walks the
  Well → Farm → market stall loop; a **gate guard** (Spearman) walks inside the west Gate between the north and west
  walls; a **Porter** with a sack on their back walks the Cottage ↔ Market lane; a **Woodcutter** with a log on the
  shoulder carries logs from the Lumber Camp to the Sawmill. Walkers ease into and out of stops, turn smoothly through
  corners, pause longer in rain/snow, slow further in heavy snow (townsfolk walk at 72% of weather speed), and halt if
  their workplace is damaged (the Gate guard takes a ready stance on alert; the Porter rests at the Cottage while the
  Market is closed). They get snow caps and unit wear (**U**) like any unit and you can select them (V / click). They
  are not part of R / C, unit omens or the skirmish, and are never exported.
- **Chapel bell:** hangs still and **peals every 18 seconds** (the first peal 6 s after the board opens), with two soft
  warm-gold rings fading out from the belfry while it swings. **B** rings it now. A damaged Chapel's bell stays silent.
- **Sawmill:** the frame saw has a longer stroke and **sprays sawdust** (shrinking, night-dimmed particles) while it
  runs. Every log the woodcutter brings makes it run flat out for 4 s (when intact); **Sawmill rush** does the same for
  8 s (shows **Sawmill down** when damaged).
- **Market hours:** by dawn and day a green trading pennant flies at the Market's north-east corner; at dusk and night
  (or when damaged) the pennant goes and **cloth covers** go over the three counters. The **Market hours** button cycles
  auto / always open / always closed.
- **Bustle:** **J** makes the selected building busy for 8 s (wheels, saws, cranes, presses and grindstones run faster,
  swings and strokes widen, a bell peals, sawdust flies); **Shift+J** (**Busy all ▸**) does it to every intact
  building. Worn buildings (78%) and rain/snow (88% / 68%) slow machines naturally; damaged machines stay stopped and
  **Space** (pause) still freezes everything.

**Build mode (Build tab).** Place copies of buildings on free tiles. Use **F5** to keep them for a later session.

- **A** opens the **Build** tab and starts placing. You can also click **Start placing** there. Use **[** / **]** or the
  **◂** / **▸** buttons to choose among 18 buildings. The Keep, Walls and Gate belong to the starting board.
- The ghost sits at the same height and scale as the finished model. A dark-edged tile frame marks the target in clear
  day and snowy night. **Green** means free, **red** means blocked. The dock names the tile and the building, prop or
  unit blocking it. Pointing at a HUD card or opening **Keys** clears the preview.
- **Left-click** a free tile to place the building and clear its scenery. Build mode stays on so you can place again.
  **Esc**, **right-click**, **A** again or **Stop placing** exits placement.
- The site runs for about **3.4 seconds**. The dirt pad and braced timber scaffold appear first, the building rises
  from the pad with a few dust puffs, and the scaffold comes down with a brief gold ring. The building's ambient
  machines, bell and lights begin when the site finishes.
- **Selected** immediately shows the new building, tile, percentage and current step. Completion shows **Built just now**
  and brings back the normal building details. Repeated kinds still use labels such as `Chapel 2/2`.
- **Backspace** or **Undo last** removes your latest building, during construction or after it finishes, and restores
  its scenery. You can undo with placement off.
- Free tiles on the default board: D4, E4 (field), A6, C6, E6 (grove), D6 (field). The meadow (C4), the west groves (B3,
  B4) and the south meadow (B6) hold the well, the campfire, the catapult and the market stall.

**Stores & building actions (Stores tab, Selected card).** These stores belong to the Godot test bench.

- The top strip shows steady **Food, Wood, Stone, Gold** totals with green gains, amber spends and a red **Short**
  beside a refused spend. **=** gathers 25 of each. **-** spends 25 of each when all stores can cover it.
  The **Stores** tab adds or spends 25 of one store at a time.
- Select a **finished** building (Tab or click). If it has an action, the **Selected** card shows one or two buttons;
  **5** and **6** press them too:

  | Building | Action 1 (5) | Action 2 (6) |
  |---|---|---|
  | Farm | Gather +40 Food | |
  | Granary | Store grain +25 Food | |
  | Cottage | Bake bread +15 Food | |
  | Lumber Camp | Chop +40 Wood | |
  | Sawmill | Saw planks +30 Wood | |
  | Quarry | Cut stone +40 Stone | |
  | Mason Yard | Dress stone +30 Stone | |
  | Gold Mine | Mine +30 Gold | |
  | Mint | Strike coin +25 Gold (costs 10 Stone) | |
  | Market | Sell wood: 30 Wood → 20 Gold | Buy food: 15 Gold → 30 Food |
  | Keep | Collect taxes +20 Gold | |
  | Chapel | Tithe +10 Gold (the bell peals) | |
  | Barracks, Gate | Expedition: sends the hero's expedition (see *How the board affects the hero*) | |

- A successful action gives the building a small lift, one pulse at its base, and a floating gain or cost. The
  building bustles for 3 s. **Selected** confirms the transfer and counts down the **2.5 s** cooldown.
- **Selected** lists action costs and shortages. Damaged buildings have their actions disabled. A new building
  gets its actions when construction finishes. The Market's **Stalls** line describes its visual opening hours.

**Train mode (Build tab ▸ Train units).** Place copies of units on empty tiles. Training is free. Use **F5** to keep
your recruits for a later session.

- **I** opens **Build ▸ Train units** and starts training. You can also click **Train units**, then **Start training**.
  Use **,** / **.** or the **◂** / **▸** buttons to choose among all 20 unit kinds.
- A three-quarter preview uses the unit's finished height and scale. A dark-edged ring at its feet and the shared
  tile frame mark the spot in clear day and snowy night. **Green** means free, **red** means blocked, and the dock
  names the building, prop or unit in the way. **Amber** marks a hovered training site. Pointing at the HUD clears
  the preview.
- **Left-click** an empty tile to train the unit there. It stands on the tile centre. Train mode stays on so you can
  train more.
- **Training** takes about **2.8 seconds**. The unit settles at tile level (**Mustering**), takes its ready pose while
  the stakes light up (**Drilling**), then adopts the current board stance with a brief gold ring (**Reporting**).
- The new unit is selected at once. **Selected** shows `In training NN%`, a bar and the step. It then shows
  **Trained just now** with duty, wear, speed, attack and stance. Newly placed units take on the current weather.
- A trained unit is a normal board unit: **V** / click selects it, **R** stance, **C** clash, **U** wear and
  **Shift+O** omen all include it. Ambient walkers keep their loops.
- **Backspace** in Train mode or **Dismiss last** removes your latest unit during or after training. The button also
  works with placement off. **Esc**, **right-click**, **I** again or **Stop placing** puts away the placement tool.
  Units already on the board finish their drills. **A** switches to buildings, and clicking the other section clears the active tool.
- Empty tiles on the default board are the same as for building: D4, E4, A6, C6, D6 and E6. A trained unit blocks its
  tile for buildings and other units.

**Selection & focus.** The selected building's tile has a pulsing gold ring with corner posts and a faint gold wash;
a small gold marker with a dark bronze collar floats over the selected building or unit (shifting to deeper amber on
daytime snow for contrast) and drops in each time you pick something new (the tile ring dims while a unit is the
selection). **Z** glides the camera to the selection and zooms in; on a unit it keeps following it as it walks, and
**Focus / Focused / Following** buttons stay synced. Panning (arrow keys, middle-drag), selecting something else, or
**Home** stops it; the wheel still zooms.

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

**Guild kingdom (Guild ▸ Treasury / Halls).** A guild with its own treasury and board. Every change goes through the
guild service, which today runs inside the game (see *Guild service* below), so it works with no server.

- **Found guild** creates the guild with you as **Guild Master**. Click the current rank and name to cycle through
  yourself and the local stand-ins **Bryn (Officer)** and **Odo (Member)**. Hover for permissions and the roster.
- **+25 Food / Wood / Stone / Gold** asks the guild service to pay 25 from its count of your home stores. While it waits,
  the strip still shows your total and other actions can spend the remaining stock. A **Confirmed** reply deducts 25.
  A shortfall shows **Declined · Need 25 Wood · server counts 10** in the dock and toast. Every rank can donate.
  Hover a donation button for your available home stock.
- **Guild feedback** stays at the foot of Treasury and Halls. **Confirmed** and **Declined** give the result. **Save pending**
  means the service kept the action and will retry its local write. Hover the result to read the full message and recent activity.
- In **Halls**, use **◂ / ▸** to pick a hall. The selected hall appears first in the list. Officers and the Guild Master can
  **Build** or **Upgrade** using the treasury. Hover the action for the full cost and reason if unavailable. One hall
  builds at a time. A build takes 20 s × the target tier and keeps going while the game is closed.

  | Hall | Model | Each tier | Needs guild tier |
  |---|---|---|---|
  | War Hall | Barracks | Atk +1 · Str +2 | 1 |
  | Sanctum | Chapel | +5% skill xp | 1 |
  | Hospice | Infirmary | +4 max HP | 1 |
  | Bastion | Watchtower | Def +2 | 1 |
  | Caravanserai | Stables | expeditions 6 s faster | 2 |
  | Storehouse | Granary | +15 min offline cap | 2 |

- **Unlock tier 2 / 3** (Guild Master only, paid from the treasury) lets halls reach that tier and opens the tier-2 halls.
  The cost line reads `F120 W120 S160 G250` (✗ marks a store the treasury cannot cover; the tooltip spells it out).
- **The hero gets the bonus.** `KingdomModifierSnapshot.Combine` adds the completed halls to the personal hold's
  bonuses and applies the core's caps. **Hero ▸ Kingdom** shows the combined total above the labeled **Guild bonus**
  and **Personal hold** sources.
- **View hold** shows the guild board with gold tier pips and construction sites on dirt pads. Click a hall to inspect
  its condition and tier. The card also shows the guild bonus and a build's remaining time. **Esc** or **Leave hold** goes back.
- **Presence.** The service remembers each member's last activity (`donating Wood`, `building the War Hall`,
  `in the guild hold`, `visiting Rowan of Ashford`, `on their board`) and when it happened. The guild hold card shows the
  latest one from another member, for example `Last seen · Bryn · building the War Hall · 2m ago`. Hover the role button for everyone's.
- The service saves to `user://guild.json` (Windows `%APPDATA%\Godot\app_userdata\Second Crown Buildings\guild.json`)
  after every confirmed change, at least every 15 s while the game runs, on Menu and on quit. If the guild file is damaged
  or unreadable, the service keeps it untouched and refuses every guild action for the session.

**Visiting (Guild tab ▸ Visit).** Look around someone else's kingdom without changing it.

- **◂ / ▸** browse the built-in Ashford Hold sample, cards and saves in `user://visits/`, and your own last board or
  hero save. On Windows the folder is `%APPDATA%\Godot\app_userdata\Second Crown Buildings\visits\`.
- **Open snapshot** shows the saved buildings, wear, construction sites and trained units under your sky. The **Read-only**
  card shows the owner, save age, saved hero activity and any estimated expedition return. **Hold bonuses** come from the saved board. For a hero-only
  file, the card labels the values **Saved hero bonuses** and shows the default layout. Left-click a tile to outline and inspect it.
- Build, training, building actions, staff board controls, save/load, board selection shortcuts and the guild's
  donate / build / unlock buttons are blocked during a visit. (The guild service also refuses anyone who is not on the roster.)
  Camera controls, help, weather and your hero controls are still available. **Esc** or **Leave visit** returns to your running hold.
- From home, **Share mine** writes a new card with your board, hero and name. If that name already has a card, the new file
  gets a numeric suffix. Send the `.json` to a friend to put in their visits folder.
- **Plan raid** opens **Guild ▸ Raid** with the visited snapshot selected. Use **Declare raid** in that view to send the
  request. The visit stays read-only. Its card labels the **Service raid** result and **Saved stores** separately.

**Raids (Guild tab ▸ Raid).** Declare a raid on a held province or on a kingdom you are visiting.

- **◂ / ▸** pick a target: the three provinces the service holds (Greywater Ford · the Ashen Banner, weakest;
  Thornfield March · House Varr; High Cairn · the Iron Pact, strongest) plus any snapshot you visit or have raided.
  Hover the target picker for the holder, garrison stats and available stores.
- **Declare raid** sends your hero's combat numbers as they are now (skills, gear, kingdom and guild bonuses, style).
  The status line shows the 30 s march countdown and arrival time (**24s left · 20:14:05**). Your hero keeps fighting at home.
- **Victory** or **Repelled** appears above the loot, any building wear, and the arrival time once the service confirms the fight.
  Hover the outcome for the dated declaration and arrival times. Choose **Replay** and scroll through the recorded turning points.
  The elapsed times start at declaration, so `+00:30.0` is arrival. Choose **Result** to return to the summary.
- Loot is collected automatically after the service saves the claim. **Loot pending** shows while collection is waiting.
- **Scout** opens a province read-only, drawn from the service's copy, so you can see the building your raid damaged.
- One raid at a time; 5 min before raiding the same target again; you cannot raid your own hold.

**Dock footer.** A save, load or export message replaces the scout line for 10 s, so the dock never grows into the board.

## How to open it

1. Install **Godot 4.7.2 – .NET** (the "mono" download, not the standard one)
   and the **.NET 8 SDK** (`winget install Microsoft.DotNet.SDK.8`).
2. Start Godot. In the Project Manager click **Import**, pick
   `godot/buildings/project.godot`, then **Import & Edit**.
3. Press **F5** (or the ▶ Play button). The first run builds the C# code,
   which takes a few seconds.
4. The **title screen** opens. Click **Play** (or press **Enter**) to open the 6x6 board.

If Godot says the C# project is missing, use **Project → Tools → C# → Create C# solution**, then press F5 again.

## Main menu

The project starts on `scenes/menu.tscn`: the heraldic crest, title "Second Crown", a short subtitle, a gold rule,
and three buttons (with **Play** highlighted) over a small golden-hour hold that slowly turns in the background.

| Button | Key | What it does |
|---|---|---|
| **Play** | Enter | Fades through "Raising the hold…" and opens the 6x6 board (`scenes/main.tscn`) |
| **Gallery** | G | Opens the model gallery (below) |
| **Quit** | Esc | Closes the prototype |

Arrow keys move between the buttons. On the board, the **Menu** button (top right) fades back here.

**Gallery.** Every exported model, built by the same code that writes the `.glb` files:

- **Buildings (21)** / **Units (20)** tabs and a scrollable list on the left (`Tab` swaps the list; **Up / Down** or **W / S** step through it and keep the active row in view).
- The picked model turns on a gold-rimmed plinth on the right (wider plinth for cavalry and the catapult). Drag with the left mouse button to spin it, wheel to zoom, **R** or **right-click** to reset the view.
- **Clean / Worn / Damaged** (**1 / 2 / 3**) switch the wear stage while keeping your camera angle on the same model. Units also get **Idle / Walk / Ready / Attack** (attack repeats with its real sparks or projectile).
- The name plate shows the index (`5/21`), category, wear stage, matching export file (for example `Keep_worn.glb`), and whether it is already in `exports/`.
- **Back**, **Esc**, or **Backspace** returns to the title.

## Board interface

- **Top strip (36 px):** crest, the **shared clock** (see Shared time below), your **player chip** (a dot in your
  colour and your name, which opens **You** when clicked), **Keys**, **Menu**, and four store totals with separate
  change labels. Phase and weather are visible at 1280 px and up. In narrower windows, hover the clock for both.
- **Player chip:** your display name sits above **Discord unlinked**, **Discord pending**, or **Discord verified**.
  The gold **STAFF** label appears when staff tools are unlocked. Hover the chip for the full name and status.
- **Command dock (bottom left):** **Build · Stores · You · Hero · Guild** are the player tabs. The gold **Staff tools** button
  appears for staff and opens a separate row (**◂ · World · Board · Units · Life · Tools · Server**) beneath the
  **Staff tools** heading. **◂** returns to the player tabs. Hover a button to see its key.
  - **World** *(staff)*: time of day (next), play / pause the cycle, day ↔ night; weather cycle plus Clear / Rain / Snow;
    fireflies & leaves.
  - **Board** *(staff)*: previous / next building + **Focus**, wear on the selected building and wear on all side by side, fire, omen, pause animations.
  - **Units** *(staff)*: start / stop / clear skirmish, previous / next unit + **Focus**, combat stance, clash, unit wear, unit omen.
  - **Life** *(staff)*: ambient walkers on / off, **Ring bell**, **Sawmill rush** (or **Sawmill down**), **Bustle:** selected
    building + **Busy all ▸** on one row, **Market hours** (auto / open / closed), **Focus camera** / **Focused** /
    **Following** on the selection.
  - **Tools** *(staff)*: **Save board · F5** and **Load board · F6** sit above the scout and camera controls. The last row
    exports building GLBs, unit GLBs, a board PNG or one bridge GLB.
  - **Build:** a **Buildings** / **Train units** switch at the top. Buildings: ◂ *building* ▸ ([ / ]), **Start placing** /
    **Stop placing** (A), **Undo last** (Backspace). Train units: ◂ *unit* ▸ (, / .), **Start training** /
    **Stop placing** (I), **Dismiss last** (Backspace in Train mode). Both show a tile readout that names the blocker.
  - **Server** *(staff)*: two views. **Hooks · offline**: the Oracle server hooks and shared-time overrides:
    **Ask server time**, **Test snapshot** (next day, noon, tag turns **SERVER**), **Use local time**, **Verify Discord**,
    **Check staff**, **View as player**. Below them, the **real-time clock** line (`Real time 14:32:05 · LOCAL`) and
    **Skip +1 min** / **Skip +10 min**, which move the shared real-time clock forward to test timers (see *Real-world
    timers* below). **Guild service**: the current guild service, the server URL box with **Oracle**, **Use HTTP** /
    **Use local stub** and the fallback switch (see *Guild service: local stub or HTTP adapter* below).
  - **Stores:** the selected building's two actions (5 / 6) and a note line with the last change. Staff also get
    **+Food +Wood +Stone +Gold** and **−Food −Wood −Stone −Gold** (25 each), **Gather all +25** (=) and
    **Spend all −25** (-, all or nothing).
  - **You:** **Name** and **Apply**, the banner colour and the marker's current target on one line, eight banner
    swatches, then your Discord status with **Link Discord** / **Unlink** and **Sign out**, then the game server
    line with **Guest** / **Forget** and **Token** (see *Game server sign-in* below). Hover the colour label for your
    profile path.
  - **Hero** opens **Combat** with training style, foe, Rest / Fight, hit points and the recent log. Switch to
    **Skills & gear** for skill progress, the four gear slots (click to wear the next item from your stash), gear-set
    progress and combat bonuses, to **Mastery** for the mastery pool, its four checkpoints and **Rally**, or to
    **Kingdom** for the board's bonuses and expeditions. While **Combat** is open, the **combat
    overlay** sits at the bottom centre of the screen, under the board: three skill slots and the **Offline combat**
    switch (see *Active combat overlay* below).
  - **Guild** opens **Treasury** (found, pick a local role, donate, see balances and bonuses, unlock tier), **Halls**
    (pick, build / upgrade with a progress bar, the hall list, **View hold**) or **Visit** (browse and preview saves,
    **Open snapshot**, **Leave visit**, **Share mine**). See *Guild kingdom* and *Visiting* above.
  - The footer shows the scout's state, or for 10 s the last export, screenshot or save / load message instead. **H**
    hides the dock (and the Players card with it).
- **Players card (above the dock, left edge):** the header shows the player count. The **You** row shows your name,
  banner colour and marker target, such as `Barracks · D3`. Hover a row to read its full name and target. The card
  shows **No other players** when the list is empty. Use the wheel over the other players to scroll when more than
  two are present. Your row stays in view. **F2** or **Hide** / **Show** folds the card. **H** hides it with the dock.
  The 150 px width clears the board's west corner at the default view.
- **Save notices:** a short upper-left card gives the outcome and a detail for about 3.4 s, even with the dock hidden.
- **Selected** (bottom right) and **Encounter** (top right, under the strip; staff only, or while a skirmish runs) share the dock's dark cards and gold edges.
  The Encounter header keeps the **K** action by the standing counts, with a compact eight-unit roster below.
  Panels, buttons, tooltips and dividers shift from walnut to night slate with a brighter gold rim as night falls.
- **Keys modal (`F1` / Keys):** balanced two-column modal over a dimming scrim (rendered above the corner cards), with a **Close** button; `F1`, `Esc`, or clicking outside the card closes it.
- The board is a diamond, so the interface only uses the four screen corners and the thin top strip: nothing covers
  the 6x6 board at the default view.

## Controls

**Staff only:** T, Y, N, L, W, 1 / 2 / 3, G, F, O, M, Space, K, R, C, U, X, B, J, = / -, F5, F6, F7, F8, F9 and F10.
For a normal player these keys do nothing (and the key list leaves them out). Everyone keeps the camera keys,
Tab / V / Z / clicks, Build and Train (A, I, [ ], , ., Backspace, Esc), building actions 5 / 6, H, F1 and F2.
While the **Sign in** panel is open the board takes no keys or clicks.

| Key | Action |
|---|---|
| **T** / **Shift+T** | Step time of day forward / back: dawn → day → dusk → night (1.5 s blend) |
| **Y** | Play / pause the day cycle (10 s per phase) |
| **N** | Quick day ↔ night flip (day goes through dusk; night goes through dawn) |
| **L** | Fireflies & leaves on / off |
| **W** | Cycle weather: clear → rain → snow |
| **1 / 2 / 3** | Clear / rain / snow directly |
| **Tab** / **Shift+Tab** | Select next / previous building (gold outline on its tile; wall segments show as Walls 1/6 … 6/6) |
| **G** | Cycle wear on the selected building: clean → worn → damaged |
| **Shift+G** | Cycle wear on all buildings at once |
| **M** | Send the scout to the next stop now |
| **R** | Toggle combat stance (ready ↔ at ease) for all units |
| **C** | Clash: every unit attacks once (sparks, arrows, javelins, catapult stone) |
| **U** | Cycle wear on all units: clean → worn → damaged (board and encounter units) |
| **Esc** (visiting) | Leave a visit or the guild hold and go home |
| **K** | Start a skirmish encounter / stop it / clear it after it ends |
| **V** / **Shift+V** | Select next / previous unit (gold ring; shown in the Selected panel) |
| Left click | Select the unit under the cursor, or the building on the clicked tile; on an empty tile, move your presence marker there |
| **Esc** | Close the key list, else leave build mode, else leave train mode, else drop the unit selection (Selected panel shows the Tab building again) |
| **7** / **8** / **9** | Hero skill bar: queue **Quick Strike** / **Guard** / **Second Wind** (press the queued one again to cancel). Player keys, not staff-only |
| **0** | Hero **Rally**: spend 10% of the mastery pool to make every skill ready (needs one on cooldown). Player key |
| **F** | Set / put out a fire on the selected building |
| **Shift+F** | Put out all fires |
| **O** | Show / clear an omen over the selected building's tile |
| **Shift+O** | Move the unit omen to the next unit (after the last unit it goes away) |
| **Space** | Pause / resume building and prop animations (night lights still follow time of day) |
| **Z** | Focus: glide the camera to the selected building or unit (follows a unit until you pan or press Home) |
| **X** | Ambient walkers (villager, gate guard, porter, woodcutter) on / off |
| **B** | Ring the Chapel bell now |
| **J** / **Shift+J** | Bustle: the selected building / every building is busy for 8 s |
| **A** | Open Build and start placing, or stop if placement is active |
| Left click (build mode) | Place the chosen building on a free tile |
| **[** / **]** | Previous / next building to place |
| **Backspace** (outside Train mode) | Undo the last building and restore its scenery |
| **Esc** / right click (build mode) | Leave build mode |
| **I** | Open Build ▸ Train units and start placing, or put away the placement tool |
| Left click (train mode) | Train the chosen unit on an empty tile |
| **,** / **.** | Previous / next unit to train |
| **Backspace** (train mode) | Dismiss the last trained unit (during or after training) |
| **Esc** / right click (train mode) | Leave train mode |
| **Q / E** | Rotate camera 90° left / right |
| Mouse wheel | Zoom |
| **P** | Switch orthographic ↔ low-perspective camera |
| **Arrow keys** | Pan the camera across the board (hold) |
| Middle mouse drag | Pan the camera (the board follows the mouse) |
| **Home** | Reset the view: whole 6x6 board (`Size 13.2`), default zoom and facing |
| **H** | Hide / show the command dock (bottom left) |
| **F1** | Show / hide the key list (Esc, Close button, or clicking outside also closes it) |
| **F2** | Show / hide the Players list (same as its **Hide** / **Show** button) |
| **=** / **-** | Gather 25 of every store / spend 25 of every store (all or nothing) |
| **5** / **6** | First / second action of the selected finished building (Gather, Chop, Sell wood …) |
| **F5** | Save the board to `user://board_save.json` (see Save and load below) |
| **F6** | Load the board from that file (the board is left alone if there is no save or the file is damaged) |
| **Enter** / **Esc** (in the Name box) | Keep / cancel a new player name; the board shortcuts work again afterwards |
| **F7** | Bridge export: the selected finished building (or the Keep) → `exports/bridge/<Kind>.glb` + `.json` |
| **F8** | Export each unit to its own `.glb` (`idle`, `walk`, `ready`, `attack` clips, current unit wear stage) plus the two encounter team rings |
| **F9** | Export each building to its own `.glb` (current wear stage) |
| **F10** | Save the current view as a PNG (interface and selection rings hidden) |

The command dock (bottom left) has buttons for all of these, split over the Build / Stores / You tabs and, for staff,
the World / Board / Units / Life / Tools / Server tabs, and
shows the scout's state. **Sawmill rush** and **Market hours** are buttons only (Life tab). Clicking a button never steals the keyboard, so the keys keep working.
Tab picks the building that **F** and **O** act on. CLI flags `-- --export`, `-- --shots` and `-- --skirmish`
batch-export models, phase screenshots and skirmish previews; `-- --gallery` saves model close-ups and `-- --ui`
saves interface screenshots, `-- --build` checks build mode, `-- --train` checks train mode, `-- --stores` checks stores and
building actions, `-- --save` checks save and load, `-- --player` checks the player identity, presence marker and
shortcut routing, `-- --shared` checks the shared clock and players list, `-- --login` checks the Sign in panel,
Discord placeholder, locked staff tools and server hooks, and `-- --bridge` writes one building for the Pixi test (see Exporting
below). Batch flags skip the title screen.

## Save and load

- **F5** or **Tools ▸ Save board** saves. **F6** or **Tools ▸ Load board** replaces the current board with the saved one.
  The upper-left notice shows the result. The button tooltips and console show the full path.
- **Save file:** `user://board_save.json`. On Windows that is
  `%APPDATA%\Godot\app_userdata\Second Crown Buildings\board_save.json`
  (for example `C:\Users\<you>\AppData\Roaming\Godot\app_userdata\Second Crown Buildings\board_save.json`).
  The editor and command line use the same JSON file. A successful save replaces the one slot. If the write fails,
  the previous file stays available.
- **Saved:** buildings you placed (kind, tile, wear, and how far construction had got), units you trained (kind, tile,
  facing and training progress), Food / Wood / Stone / Gold, the exact time of day and whether the cycle was playing,
  the weather, the wear of every starting building, unit wear (U) and the combat stance (R).
- **Not saved:** camera, selection, fires and omens, a running skirmish (loading ends it), walkers and the scout,
  action cooldowns and Market hours.
- Construction and training resume in their saved pose. Stores and weather update as soon as the board loads.
  Existing version 1 saves still load, including saves made before unit facing was stored.
- The board opens with its default layout. Press **F6** when you want to load. Missing, damaged or newer saves each
  have a message, and the current board stays open when loading fails.

## Player identity and presence

Your profile and marker are local to the prototype.

- **Your identity:** a name (up to 16 characters), one of eight colours (Crimson, Amber, Lime, Jade, Sky, Violet, Rose,
  Pearl) and a hidden id. The first time you open the board you get a name like `Player 427` and a random colour.
- **Where you see it:** the chip on the top strip (left of **Keys**) and the small pennant on the board.
  Hover the chip to read the full name if it is shortened.
- **Change your name:** click the chip, or open the dock's **You** tab and click the **Name** box. Type, then press
  **Enter** (or click **Apply**). **Esc** cancels. Clicking elsewhere also applies the edit. An empty name keeps
  the previous name.
- **Change your colour:** click a swatch in **You**. The checkmark, colour label, chip and pennant follow your
  saved colour. A failed write keeps your previous identity and shows a notice.
- **Shortcuts while typing:** the name field has the keyboard while you edit. Press **Enter** or **Esc**, or
  click elsewhere to return to the board controls.
- **Presence marker:** a small swallow-tail pennant in your colour with your name above it. It goes to:
  - the **building** you select (Tab, Shift+Tab or a click),
  - the **unit** you select (V, Shift+V or a click); it walks with the unit, and **Esc** sends it back to the building,
  - an **empty tile** you click (grove, meadow, field). The building selection stays as it was.
  The pennant faces the camera and chooses a side clear of the cards. The name can drop away in tight space.
  Opening **Keys** or previewing placement on the marked tile briefly hides the pennant. Its colour stays clear
  in daylight, night and snow.
- **Stored in:** `user://player.json`, separate from the board save. On Windows that is
  `%APPDATA%\Godot\app_userdata\Second Crown Buildings\player.json`. It holds the version, id, name and banner
  colour. Loading a board leaves the profile as it was.

## Sign in, Discord and staff tools

The prototype saves sign-in and identity on this device. Discord verification uses a future server connection.

- **Sign in panel:** the first time you open the board (and after **Sign out**) a **Sign in** card covers it. Type a
  display name (up to 16 characters) and press **Enter** or click **Enter the hold**. The card shows any error
  beside the form and blocks board input while it is open. The board remembers the display name and sign-in together.
- **Link Discord:** on the Sign in card or the **You** tab. With no server it saves a placeholder id
  (`placeholder-…`) and shows **Discord pending** in amber on the form, in **You** and on the HUD chip. **Unlink**
  clears the placeholder. The green **Discord verified** state is reserved for a server confirmation.
- **Sign out:** **You** tab ▸ **Sign out**. The staff tools lock and the Sign in card opens again.
- **Normal players** see **Build**, **Stores** (building actions) and **You**, and their day cycle runs automatically.
- **Staff tools** opens **World**, **Board**, **Units**, **Life**, **Tools** and **Server**. Staff also get test
  shortcuts, the store ±25 buttons, and the Encounter card. **Staff tools ▸ Server ▸ View as player** hides staff
  controls and starts the player clock. Sign out and back in to restore the active staff flag.

### Turning on the staff flag for testing

Either option unlocks staff tools after sign-in. The flags apply to this local test bench.

1. **Launch flag (this run only).** From PowerShell in the repo folder, replace the example path with the location
   of your Godot 4.7.2 Mono executable and run the command.

   ```powershell
   & "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/buildings -- --as-staff
   ```

   Choose **Play**, sign in if prompted, then select **Staff tools**.
2. **Profile flag (stays on).** Close the game, open
   `%APPDATA%\Godot\app_userdata\Second Crown Buildings\player.json` in Notepad and change `"staff": false` to
   `"staff": true`, then save. Staff unlocks after you sign in. Change it back to `false` to play as a normal player.
   The sign-in card acknowledges either staff flag. Signing out locks the tools until you enter again.

The profile file (version 2) now looks like this. `discord` is `none`, `pending` or `verified`. `signedIn` and
`staff` stay on your computer: `PlayerIdentity.ToWire()` never sends `staff`. Version 1 files still load (signed out).

```json
{
  "version": 2,
  "id": "3f0c…",
  "name": "Ash of Fen",
  "colorIndex": 0,
  "color": "#ed4252",
  "discordId": "placeholder-3f0c1a2b",
  "discord": "pending",
  "signedIn": true,
  "staff": false
}
```

### Server hooks (for the next coder)

`scripts/OracleHooks.cs` defines `IOracleServer`; `OfflineOracle` is the prototype's version and every method is an
intentional no-op that answers "no answer". `Main` calls it from these places:

| Hook | Called from | Offline today | Later |
|---|---|---|---|
| `RequestSharedTime()` | Staff tools ▸ Server ▸ **Ask server time** | null → clock stays LOCAL | hold clock snapshot → `Main.ApplySharedTime` |
| `BeginDiscordLink(player)` | **Link Discord** | null → placeholder id, pending | Discord sign-in URL, opened with `OS.ShellOpen` |
| `VerifyDiscord(player)` | Staff tools ▸ Server ▸ **Verify Discord** | null → stays pending | confirmed id → `PlayerIdentity.SetDiscordFromServer` |
| `CheckStaff(player)` | sign-in, **Check staff** | null → local flag decides | server staff list wins over any local flag |
| `SendPresence(wire)` | every marker move | does nothing | sends `Main.PresenceWire()` |

The server must be the authority: a client flag never unlocks anything on the server.

### Game server sign-in (login token)

The **Sign in** card above only names you on this PC. Guild and raid calls to a real server (the Oracle / Node
`server/index.mjs`) prove who you are with a **game login token**. It is the same token the web game gets from
Guest or Discord sign-in.

**Sign in (You tab, the line under Discord):**

- **Guest** makes a new guest account on the server (`POST /guest`) and uses its token. If the guild is on HTTP it
  goes to that server. If the guild is on the local stub it goes to the Oracle playtest server
  (`http://129.153.17.72:8787`), and guild and raids then switch to HTTP on that server.
- **Token** swaps the line for a paste box (text hidden). Paste a token you already have and press **Use** or
  **Enter**. The server checks it with `GET /me` before it is saved. **✕** or **Esc** goes back without sending anything.
  To copy the web game's token, open the web game in your browser, press **F12** ▸ **Application** ▸ **Local storage**
  and copy the value of `sc-cloud-token`.
- **Forget** (shown instead of Guest while signed in) removes the token from this PC. Guild and raids reconnect
  without it.

**What you see:**

| Where | Signed in | Signed out | Token refused |
|---|---|---|---|
| HUD chip (beside your name) | green **Online** | **Signed out** on HTTP or **Local** on the stub | red **Refused** |
| You tab line | `Server · Aster (guest)` | `Server · signed out` on HTTP or `Local play` on the stub | `Server · sign-in paused` |
| Sign in card | the same line, plus a hint to use **You ▸ Guest / Token** | | |
| Staff ▸ Server ▸ Guild service | `HTTP connected · host · token`. Hover for the account and address. | | `HTTP · sign-in paused` |

**Checking** indicates a pending sign-in, and **Offline** indicates a failed connection with a saved token. The You tab
retains the status at narrow widths. Hover the account line for the server and the reason for a pause.

**How it works:**

- The token is saved in `user://game_session.json` (Windows `%APPDATA%\Godot\app_userdata\Second Crown Buildings\game_session.json`),
  separate from `player.json` and board saves. It belongs to the exact normalized base URL, including any case-sensitive path prefix.
  The client attaches it to HTTP requests for that URL. **Forget** removes the file from this PC.
- Every guild and raid request then carries `Authorization: Bearer <token>`. While the token is in use, your guild id
  is the server's account id (`guest_…` / `discord_…`), so your rank and raids follow your account, not this PC.
- **Signed out** uses your local profile ID as `actor` on HTTP. The local stub uses your local profile and keeps its own saves.
- **Refused (401)** can appear at startup or on any guild or raid call. Both pause and keep their last confirmed
  views. The first-connection fallback setting applies to transport failures. Use **Token** to replace the rejected
  token, or **Forget** to remove it and make **Guest** available again. A paste check that fails leaves the current session in place.
- A saved token is checked against `GET /me` as the HTTP service opens. If the account ID has changed, the client
  pauses both surfaces and asks you to check the token again.
- Times are unchanged: build and raid timers still come from the server's clock, and nothing applies until the server
  confirms it.

The `-- --guild` check covers this against the in-process test server, which acts like Node when `GuildHttpHost.Accounts`
is set. It checks the exact URL binding, startup and mid-session 401s, retained views, and a return to the profile
actor after Forget. Day and night captures cover signed-in, refused, and signed-out states (`guild_http_token_*.png`).

### Guild service (server-authoritative)

The guild belongs to a **service**, not to the game window. The game asks; the service decides, applies, saves and
answers. Code: `godot/core/Game.Core/GuildService.cs` (pure C#, no Godot) and `scripts/MainGuild.cs` (the client).

**The interface (`IGuildService`).** Every method is async and returns a `GuildReply`.

| Method | Who may | What the service does |
|---|---|---|
| `Fetch(actor)` | anyone | finishes builds that are due, returns the guild (or `NoGuild`) |
| `Found(actor, name, guildName)` | anyone without a guild | makes the guild with the actor as Guild Master |
| `Donate(actor, store, amount)` | any member | adds to the treasury, records the donor |
| `StartBuild(actor, hallId)` | Officer, Guild Master | pays from the treasury, starts the build on **its own clock** |
| `UnlockTier(actor)` | Guild Master | pays from the treasury, raises the guild tier |
| `ReportPresence(actor, name, action)` | any member | stores last active + current action, keeps the roster name current |

A `GuildReply` holds a status (`Ok`, `Refused`, `NoGuild`, `Unavailable`), a message, the halls that finished while the
request was handled, whether the change was saved, and a `GuildView`.

**How a change is confirmed.**

1. The client sets aside the donation amount while the request is pending. Its displayed balance stays steady. The
   same busy period covers any required report and the donation itself. Node stores the counted balance in
   `stores.json`, and the local stub keeps it in memory. The HUD debits only on confirmation and releases the amount
   on refusal. Saving and loading wait for the reply.
2. The service checks the rules from the core (`Guild.Can`: rank, treasury, tier, one build at a time, on the roster),
   applies the change, saves, and raises the guild's **revision** number.
3. The reply carries a read-only `GuildView`. The client checks the service instance, revision and service timestamp before
   applying it. The tab, hold and hero bonus all use the accepted snapshot.

A `GuildView` has no methods that change anything. `Can(...)` on it only greys out buttons; the service checks again.

**Store growth cap (Node server).** Each store can rise by **60 per second** of server time since the last report that
changed the balance. Up to 12 hours count, and a first report can hold up to **20,000** per store. Spending is accepted
and the server credits confirmed raid loot to its store copy.

When a report hits the limit, Godot uses the server's accepted number and keeps any spending or income that happened
while it waited. A donation still changes the strip only after confirmation. The **Stores · Growth limit** toast shows
one accepted balance or a count of adjusted stores. Hover the **Stores** note for each accepted amount.

The rule is shared in `godot/core/Game.Core/StoreGrowth.cs`, which matches `server/playerstores.mjs`. The local stub
keeps trusting reports (`LocalGuildService.CapStoreGrowth` is off) so offline play and staff store buttons behave as
before; the `-- --guild` HTTP check turns it on to test the clamped reply. The **Gather all** / **+25** testing buttons
are clamped on a real server. [Server rules](../../server/README.md#guild-and-raid-api-godot-prototype)

**Time.** The service stamps build start, finish and reply from one clock sample (Unix ms). The client polls every 5 s. At the
deadline it asks again and shows **Awaiting confirmation** until the service confirms completion. A remote client uses the
last service timestamp plus locally elapsed time to display the countdown.

**The local stub (`LocalGuildService`).** The in-process service the prototype uses today. It reads and writes
`guild.json` through `GuildFileStore` (batch runs use `MemoryGuildStore`, so they never touch your file). Every answer
comes back instantly. Presence lives in memory and starts empty each run.

### Guild service: local stub or HTTP adapter

The guild and raids can run on two services. Both implement the same `IGuildService`, so the rest of the game cannot
tell them apart:

| Service | Class | Where the guild lives | Clock |
|---|---|---|---|
| **Local stub** (default) | `LocalGuildService` | `user://guild.json` and `user://raids.json` on this PC | this PC |
| **HTTP adapter** | `RemoteGuildService` + `HttpGuildTransport` | on the server | the server's |

Guild actions and raids use the same selected service. The HTTP adapter sends requests without a client timestamp.
Build starts and finishes, raid declarations and arrivals, and the confirmed views all carry the service's Unix time in
milliseconds.

**Switching (pick one; the first that applies wins).**

1. **Launch flag** (one run only), after the `--` in the Godot command:
   ```powershell
   & "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/buildings -- --guild-url=http://localhost:8790
   & "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/buildings -- --guild-local
   ```
   Add `--guild-no-fallback` to stay on HTTP and keep retrying when the server is down.
2. **Environment variable** (every run started from that PowerShell window):
   ```powershell
   $env:SC_GUILD_URL = "http://localhost:8790"
   ```
   Remove it with `Remove-Item Env:SC_GUILD_URL`.
3. **Staff ▸ Server ▸ Guild service** switches this session immediately and writes the settings file. Type the HTTP(S)
   base URL (for example, `http://localhost:8790`) and press **Use HTTP** or Enter. **Use local stub** opens the local saves.
   **Oracle** fills in `http://129.153.17.72:8787`. **Fallback on connect** controls the first fetch. Hover the status line
   for the configured address, its source, and the last error. Launch flags and the environment still override the file
   on the next launch. Finish any pending guild or raid action before switching.
4. **The settings file** `user://guild_service.json` (Windows:
   `%APPDATA%\Godot\app_userdata\Second Crown Buildings\guild_service.json`). The Server tab writes it. You can edit it too:
   ```json
   { "mode": "http", "baseUrl": "http://localhost:8790", "fallbackToLocal": true, "timeoutMs": 5000 }
   ```
   `"mode": "local"` uses the stub. No file means the stub. A base URL may include a path prefix. Leave credentials, query
   parameters, and fragments out of it. An invalid URL from the winning launch setting shows a notice and selects the
   local stub. An invalid URL entered in the dock leaves the active service as it was.

Batch checks (`-- --guild` and the others) ignore all of this and use an in-memory stub.

**When a connection fails**

- **First fetch, fallback on (default).** **Using local stub** names the reason. The dock shows **Local fallback** and the
  reason. Guild and raids use their local saves for the session. **Use HTTP** tries the server again.
- **First fetch, fallback off.** The client stays on HTTP and retries the guild fetch. Pending actions wait for a reply.
- **After connection.** The last confirmed view stays visible and fetches retry on the same service. The affected actions
  are disabled while unavailable. A lost action reply cannot debit the local resource strip or award raid loot.

The status distinguishes a failed connection, timeout, missing API (HTTP 404), other HTTP status, or incompatible reply.
The default timeout is 5 s (`timeoutMs`). A valid service refusal shows the server's message.

**Trying it on one PC (local test server).** `godot/core/Game.Core.Server` is a small test server. It runs the same stub
behind the real endpoints, on this PC's clock, with its own files. It is not the game's `server/`.

```powershell
dotnet run --project godot/core/Game.Core.Server
# Guild test server on http://localhost:8790  (data: ...\guild-server-data)
```

Open `http://localhost:8790/` in a browser to check it is up (it lists the endpoints). Then start the game with
`-- --guild-url=http://localhost:8790`, or use **Staff ▸ Server ▸ Guild service ▸ Use HTTP**. Ctrl+C stops the server.
Use `-- --port 8791 --dir C:\temp\guild` for another port or data folder. The guild and raid ledger stay in the data
folder between runs (`guild-server-data\` is created in the folder you ran the command from).

**Connecting to the Node server.** From the repository root, run `node server/index.mjs`. Open
`http://localhost:8787/api` to check the route list. In **Staff ▸ Server ▸ Guild service**, enter
`http://localhost:8787` and press **Use HTTP**. If you set a different `PORT`, use the base URL printed at startup.
For a deployed Oracle instance, the **Oracle** button fills in its address.

```powershell
# one run
& "C:\path\to\Godot_v4.7.2-stable_mono_win64_console.exe" --path godot/buildings -- --guild-url=http://localhost:8787
# every run from this window
$env:SC_GUILD_URL = "http://localhost:8787"
```

The dock remembers the selection in `guild_service.json`. Leave `/api` off the base URL. The [server README](../../server/README.md#guild-and-raid-api-godot-prototype) gives a separate data folder setup and a request you can try in PowerShell.

How the Node server behaves: one guild for the whole server (the first player to found it is Guild Master); build and
march times come from the server clock. Persistent actions are saved under `DATA_DIR/guild/` before confirmation.
The raid fight uses the same rules as `RaidRules.Resolve` in C#. The dock shows **API missing (404)** when a required
route is absent. A compatible server that reports a rules refusal or a storage problem stays selected.

**Expected endpoints.** Send `POST {baseUrl}{path}` with `Content-Type: application/json`. Service replies use HTTP 200
with a `GuildWire` body for guild endpoints and a `RaidWire` body for raids. Rules refusals are `status: Refused`.
The client displays wire refusal messages for HTTP 400 and 413. Other HTTP errors show the connection or API status.
Only a valid success reply can confirm a change. Serve the endpoints directly so the adapter can post without a redirect.

| Method | Path | Body |
|---|---|---|
| `Fetch` | `/api/guild/fetch` | `{ "wire": 1, "actor": "p-1" }` |
| `Found` | `/api/guild/found` | `{ "wire": 1, "actor": "p-1", "name": "Aster", "guild": "Aster's Guild" }` |
| `Donate` | `/api/guild/donate` | `{ "wire": 1, "actor": "p-1", "store": "Wood", "amount": 25 }` |
| `StartBuild` | `/api/guild/build` | `{ "wire": 1, "actor": "p-1", "hall": "war_hall" }` |
| `UnlockTier` | `/api/guild/tier` | `{ "wire": 1, "actor": "p-1" }` |
| `ReportPresence` | `/api/guild/presence` | `{ "wire": 1, "actor": "p-1", "name": "Aster", "action": "in the guild hold" }` |
| `ReportStores` | `/api/guild/stores` | `{ "wire": 1, "actor": "p-1", "stores": { "Food": 120, "Wood": 75, "Stone": 0, "Gold": 10 } }` |
| `FetchRaids` | `/api/raids/fetch` | `{ "wire": 1, "actor": "p-1" }` |
| `DeclareRaid` | `/api/raids/declare` | `{ "wire": 1, "actor": "p-1", "attacker": { RaidWire fighter }, "target": { RaidWire target } }` |
| `ClaimRaid` | `/api/raids/claim` | `{ "wire": 1, "actor": "p-1", "raid": "raid-3" }` |

No body carries a time. `"actor"` is the prototype's stand-in for a signed-in player. A real server must take the player
from the session (Discord sign-in) and ignore `actor`. The paths and bodies are built in one place: `GuildApi` in
`godot/core/Game.Core/GuildHttp.cs`. `GuildApi.Handle(service, path, body)` answers a request with any `IGuildService`,
so a C# server can reuse it as is. A Node server must produce the same JSON.

**What a real server still has to do** (neither test server does; the Node server already honours a bearer token when one
is sent and otherwise trusts `actor`): take the actor from the session, read the attacker's
numbers from its own copy of the hero instead of trusting `attacker`, earn home stores on the server instead of taking
client reports (the Node server already debits donations from its copy), and answer a retried request whose first reply
was lost without applying it twice.

A successful guild action includes a `GuildWire` view with its revision and a positive `serverUnixMs`. Raid success uses
`RaidWire` with the ledger revision and a positive `serverUnixMs`. An HTTP donation confirms only with
`persisted: true` and all four updated store balances.

```json
{ "wire": 1, "status": "Ok", "message": "+25 Wood to the treasury", "finished": [], "persisted": true,
  "stores": { "Food": 120, "Wood": 50, "Stone": 0, "Gold": 10 },
  "view": { "revision": 7, "serverUnixMs": 1764500000000,
            "guild": { "version": 2, "name": "Aster's Guild", "tier": 1, "treasury": { "Wood": 25 }, "...": "guild.json format" },
            "presence": [ { "id": "me", "name": "Aster", "lastActiveUnixMs": 1764500000000, "action": "donating Wood" } ] } }
```

If the service cannot be reached, **Unavailable** shows that the client is still drawing the last confirmed view (see
*When the server cannot be reached* above).

### Raids (asynchronous PvP)

Raids ride on the guild service. `IGuildService` extends `IRaidService` (`godot/core/Game.Core/RaidService.cs`), so the
same object (and the same `CreateGuildService()` swap point) handles both. Client: `scripts/MainRaid.cs`.

| Method | What the service does |
|---|---|
| `FetchRaids(actor)` | resolves every raid whose arrival time has passed, returns targets and the actor's recent raids |
| `DeclareRaid(actor, attacker, target)` | checks the rules, freezes the attacker and the target revision, starts a 30 s march on **its own clock** |
| `ClaimRaid(actor, raidId)` | hands over a won raid's loot, once |

A `RaidReply` holds a status (`Ok`, `Refused`, `Unavailable`, as for the guild), a message, the targets as the service holds
them, the actor's raids newest first, a ledger **revision**, the loot handed over by this call and the raid ids it resolved.

**How a raid is declared and resolved.**

1. **Declare.** The client builds a `RaidFighter` from the hero (`RaidFighter.FromHero`: Attack / Strength / Defence levels,
   max HP, gear + kingdom + guild bonuses, weapon speed, style) and sends it with the target. For a province only the id
   matters. For a snapshot (`RaidTarget.FromVisit`) the service registers the hold the first time it sees it. After that its
   own ledger is authoritative (a re-sent card cannot refill it). The service clamps the numbers (`RaidFighter.Sane`).
   It refuses a second raid while yours marches, a target already under attack, a target inside its 5 min cooldown and
   your own hold. Accepted: a `RaidRecord` with `DeclaredAtUnixMs = now` and `ArrivesAtUnixMs = now + 30 000` on the
   service clock.
2. **Resolve.** When the client sees the arrival time pass it calls `FetchRaids`. The service runs `RaidRules.Resolve`: the
   hero's own combat maths (hit chance from attack vs defence rolls, max hit from strength, swings every *speed* ticks of
   0.6 s, raiders first on a shared tick) for at most 150 ticks. If both sides still stand, the defender holds. The `Rng` seed is
   FNV-1a of attacker id, target id, target revision and declaration time, so **the same declaration always gives the
   same result and replay on every machine**. Victory takes 12% of each store (max 250 each) and wears one building one step
   (clean → worn → damaged; groves, meadows and fields are never hit).
3. **Confirm.** The service applies `RaidRules.Apply` to the defender. The client draws the outcome, loot, and scouted
   province from replies. It retains its confirmed view while waiting for a response and checks revision and service time
   before replacing it. Replay reads stored events from the result.
4. **Loot.** `ClaimRaid` releases a payout when the stub saves the claim flag. A failed write leaves the loot claimable.
   The client credits a matching saved reply once per raid in the session. A later fetch can retry a failed ledger write.

**The local stub.** `LocalGuildService` (partial, `RaidService.cs`) seeds the three provinces and keeps the ledger in
`user://raids.json` (`GuildFileStore`, atomic write; batch runs use `MemoryGuildStore`). On Windows the file is
`%APPDATA%\Godot\app_userdata\Second Crown Buildings\raids.json`. The stub saves after changes,
on Menu and on quit. A damaged or unreadable ledger makes raids **Unavailable** for the session and is never overwritten.
The guild half keeps working.

**On the Oracle server.** Raids use the same switch as the guild above (`RemoteGuildService` covers all three raid
methods). The Node server answers them at:

| Request | Endpoint |
|---|---|
| FetchRaids | `POST /api/raids/fetch` |
| DeclareRaid | `POST /api/raids/declare` (body: `RaidWire.DeclarationToJson` plus `actor`) |
| ClaimRaid | `POST /api/raids/claim` (body: `{ "wire": 1, "actor": …, "raid": "raid-3" }`) |

It still trusts the client's attacker numbers (clamped) and first-sight snapshots; a later server should read its own
copy of the hero.

```json
{ "wire": 1, "status": "Ok", "message": "Raid on Greywater Ford declared", "revision": 4, "serverUnixMs": 1764500000000,
  "persisted": true, "claimed": {}, "resolved": [],
  "targets": [ { "kind": "Province", "id": "province:greywater", "name": "Greywater Ford", "holder": "the Ashen Banner",
                 "defender": { "name": "Greywater Ford garrison", "att": 4, "str": 4, "def": 4, "hp": 28, "...": "..." },
                 "stores": { "Food": 420, "Wood": 300, "Stone": 140, "Gold": 90 }, "tiles": [ "..." ], "revision": 1 } ],
  "raids": [ { "id": "raid-1", "targetId": "province:greywater", "declaredAtUnixMs": 1764500000000,
               "arrivesAtUnixMs": 1764500030000, "status": "Marching", "result": null, "claimed": false, "...": "..." } ] }
```

**Check.** Run the Godot executable in a window with `--path godot/buildings --resolution 1280x720 -- --raid`.
It checks delayed replies, a duplicate claim receipt, victory and defeat, and read-only visits. Look for `raid_result_*.png`
and `raid_replay_*.png` in `exports/`. Run `dotnet run --project godot/core/Game.Core.Check` for deterministic resolution,
the arrival boundary, and claim recovery after a failed write.

**Defender notices.** The next guild, stores or raid reply can carry an unread notice when a raid on your shared hold
snapshot resolves. The notice is addressed to the account on the visit card, not to the display name (see
**Account ids** below). The card under the top-left toast shows the
result, raider, loot and damage. The footer shows server time and how many notices are waiting. Hover to read the full
details and pause the twelve-second timer. Click to close the card. The local stub previews the same notice once it
saves the raid result. Rival province raids have no defender notice.

Run the windowed `-- --raid` batch to check the preview and HTTP reply parsing. Its day and night captures use the
`exports/raid_notice_*.png` prefix.

If the Raid tab says **Open a freshly shared visit card**, the service already has that snapshot key under a
different defender ID. Ask the owner for a new copy from **Share mine**. The current snapshot still opens for
read-only visiting.

**Presence on the server.** Guild roster activity and last-seen times are restored from
`DATA_DIR/guild/presence.json` at startup. Confirmed snapshot raids also retain unread notices across restarts.

**Account ids (matching rule).** **Share mine** writes `"ownerId"` into the visit card. While you are signed in to the
game server it is your server account id. Otherwise it is your profile id from `player.json`, a local fallback that
stays the same for that profile. Your own board and hero saves use the same id. The id travels as the raid target's
and raid record's `holderId`. The server sends the notice only to that account: the login token's account, or the
request's `accountId` when no token is sent. Another player with the same display name gets nothing. Cards without
`ownerId` fall back to case-insensitive display-name matching. The Visit tab tells you when this applies, and a
same-named holder may receive the notice for an older card. While signed in, requests also carry your profile ID
as `localId`, so a card you shared while offline still reaches you on the same profile. The own-hold check and the
local stub apply the same matching rule (`GameCore.DefenderMatch`). Presence reports send `accountId`, and roster
presence carries it back. The sample hold's account is `sample-rowan`, and the preview tooltip names the account.

**Not done yet.** Provinces never repair or refill. There is no defence log beyond the notice card. Visit cards are
not signed, so a hand-edited `ownerId` can misaddress a notice. The notice grants nothing.
There is no troop loss: the raid is a war band copied from the hero. Numbers are placeholders.

**Decided (2026-11-30).** The owner chose Node: the guild and raid rules are ported into standalone files in `server/`
(`guildrules.mjs`, `raidrules.mjs`) that import nothing from the server or `packages/sim`, so they can move into a shared
package later. The C# core stays the reference; `server/raid-parity.fixtures.json` pins C# results, so if you change
`Raid.cs`, re-export those fixtures.

### Research trees (server-confirmed, wall-clock)

The **Research** dock tab (after Guild) is a small personal tech tree. One research runs at a time. Its cost is paid
when it starts and its bonus applies once you claim it after the timer ends.

| Tech | Needs | Cost | Time | Gives |
|---|---|---|---|---|
| Field Drills | — | 60 Food · 40 Wood | 30s | +2 Attack |
| Herb Lore | — | 80 Food · 20 Gold | 30s | +4 max HP |
| Tempered Steel | Field Drills | 80 Stone · 60 Gold | 2m | +3 Strength |
| Scribes' Ledger | Herb Lore | 60 Wood · 50 Gold | 2m | +5% skill xp |
| Watch Rota | Tempered Steel | 80 Wood · 100 Stone | 3m | +3 Defence · +15m offline cap |
| Royal Library | Scribes' Ledger, Tempered Steel | 120 Stone · 150 Gold | 5m | Unlocks the mastery 95% checkpoint (no clean Academy needed) |

**Using it.** **◂** and the tech button cycle through the six techs. The list shows each one as researched (✓), ready to
claim (★), under way (◷ with time left), available (•, with cost and time) or locked (○, with what it needs). The big
button reads **Start**, **Claim**, **Under way**, **Researched** or **Locked**. Hover it to see why it is off. Costs and
rewards sit on separate lines. The status shows real time remaining. Hover the status for the service deadline.
A **Research ready** toast appears when the timer ends.
The footer line shows the total research bonus. **Hero ▸ Kingdom** lists it in violet above your board's sources.

**Rules.**
- **One definitions file.** `godot/core/Game.Core/research.json` holds the tree. Game.Core embeds it (`ResearchTree`) and
  the Node server reads the same file (`server/researchrules.mjs`). Change a cost or a time there and both sides follow.
- **Server time only.** The service stamps `startedAtUnixMs` and `finishesAtUnixMs` (its clock + the duration). No
  request carries a time. A claim before the finish time is refused (`Field Drills finishes in 12s`).
- **Paid from the service's store copy.** Start first reports your strip when it changed (the same report as the guild
  sync), then asks. The service checks the tree rules, then its copy of your stores, deducts the cost and saves before
  it answers **Ok**. The strip holds the cost while the request is out and takes it off only after that reply. A
  refusal takes nothing (`Declined · Need 80 Stone · server counts 10`).
- **Confirmation before apply.** Start requires a saved reply naming the requested running tech and its updated balances.
  Claim requires a saved reply naming the requested completed tech. A successful fetch restores previously claimed techs.
  An incomplete reply keeps the last confirmed research view. Save, load and service switches wait for a pending payment.
- **Identity.** The same as guild and raids: the login token's account when signed in (the body is ignored), else the
  profile id.
- **Local stub.** The in-process service runs the same rules on the shared clock and stores progress in
  `user://research.json` (temp file + rename, like `guild.json`). Its store copy is in memory, as for donations, so it
  needs one store report (automatic) before the first start. Batch runs keep research in memory.
- Switching guild services (Staff ▸ Server) clears the view and drops the old service's research bonus until the new
  service answers.

**Check.** `--path godot/buildings --resolution 1280x720 -- --research` covers the tree listing, a held start (the cost
is reserved, not taken), the confirmed start and the matching store copy, the service-clock countdown, an early claim
refused, a restarted stub keeping the finish time, a held claim (no bonus until confirmed), +2 Attack reaching the hero,
a short strip, Hero ▸ Kingdom, the HTTP client with a token, and day / snowy-night clearance. It also re-checks
the guild, donations, raids, building actions, offline switch, skills, expeditions, gear sets, mastery and staff
tools. It writes `research_tree_day.png`, `research_ready_day.png`, `research_night.png` and `research_researching_day.png`.

**Not done yet.** No cancel or refund. No research queue. Bonuses are hero modifiers only (no economy techs yet).
Numbers are placeholders.

## Shared time and the players list

This is groundwork for playing together. Nothing is sent to or received from a server yet.

- **Shared clock (top strip, left of your name):** `Day 1 · 12:00` with a **LOCAL** tag. It follows the
  existing day/night cycle: dawn is 06:00, day (noon) 12:00, dusk 18:00 and night 00:00, and the hours in between
  run while the cycle plays (**Y**). Passing midnight starts the next day; **Shift+T** back past midnight goes back a
  day (never below Day 1). Loading a save keeps the day number and moves the hour.
- **LOCAL / SERVER:** today the clock is driven by this computer, so the tag says **LOCAL**. Hover the clock for an
  explanation and the current phase and weather. Later a server can send the day and time so every player sees the
  same hour. Applying a snapshot via `Main.ApplySharedTime({version, day, time})` turns the tag green and shows
  **SERVER**. See `SharedClock.ToWire()` for the snapshot shape. `Main.UseLocalTime()` switches the tag back.
- **Players list:** see the Players card under Board interface. Your row updates when you rename yourself, change
  colour or move your marker. Other players will be added by `Main.ShowRemotePlayers(rows)`; while that list is
  empty the placeholder line shows instead.
- **Keys:** **F2** opens or closes the list while the board has keyboard input. Leave the name field to resume
  board shortcuts.

## Real-world timers

Timers count down in **real-world time** from Unix-millisecond deadlines. Expedition, guild hall and skill deadlines
are saved, so they finish on schedule while the game is closed. Building-action cooldowns use the same clock during
the board session.

| Timer | Length | Shows |
|---|---|---|
| **Expedition** | 60 s (42 s with the Stables) | The Kingdom view and Barracks / Gate card show `42s left · 14:32:47`. The Kingdom bar tracks the same deadline. |
| **Guild hall build** | 20 s × target tier | **Guild ▸ Halls** and the guild hold card show the remaining time and deadline. The Halls button shows the tier under construction. |
| **Skill cooldowns** (Quick Strike, Guard, Second Wind) | 6 s, 12 s, 24 s (sets and Drilled shorten them) | The cooling slot shows a gold countdown such as `Guard · 9s`. |
| **Building actions** (Gather, Chop, Mint, …) | 2.5 s (1.5 s with Quartermaster) | The Selected card shows tenths of a second and the local finish time. Both the card and dock buttons become ready at the same deadline. |
| **Hero combat tick** | 0.6 s | Each tick is pinned to the clock: the hero plays every tick the clock has passed |

- **Local deadlines.** Hover the timer or action for the date, precise local time and UTC offset. The visible deadline shows hours, minutes and seconds.
- **One shared clock.** Every timer reads the same "now" (`ServerClock` in `godot/core/Game.Core/Clock.cs`, driven
  from `scripts/MainTime.cs`). It is sampled once per frame, so actions in the same frame agree to the millisecond,
  and it never runs backwards inside a session. Today it follows this PC's clock (**LOCAL**). A real server can take
  over later by sending its time: `ServerClock.ApplyServerTime` sets the offset from the round trip and every timer
  follows. **Ask server time** already passes a `unixMs` field through if the Oracle server ever sends one.
- **Offline progress** uses the real time from the hero's saved clock to now (see *Return from offline*). Guild
  builds started before you closed the game finish at their real finish time when you come back.
- **Same input, same result.** The same starting state, timestamp, duration and actions produce the same result. An
  expedition can depart and return between combat ticks. The return is processed in the same event order when the
  core catches up in a single batch.
- **Test without waiting (staff):** **Staff tools ▸ Server ▸ Skip +1 min / Skip +10 min** move the clock forward.
  A 10-minute skip shows the **While you were away** card. The clock line shows the offset (`LOCAL +10m 00s`).
  Restart the prototype to return to the real time; timers that were pushed ahead keep the time they had left.
- **Still animation-timed (not wall-clock):** the 3.4 s construction scaffold and 2.8 s unit drill on the board,
  the skirmish, the day / night cycle, the Chapel bell and other board effects. They are visuals, not progress.
- **The day / night clock is game time.** The strip's `Day 2 · 14:35` follows the sky cycle; the real-world clock is
  on the Server tab and in the timer tooltips.

## Hero and offline summary (character core)

The **Hero** tab runs an idle fighter through the pure .NET 8 library in `godot/core/Game.Core/`. The board schedules
ticks, shows the resulting state and transfers earned gold to the resource strip.

- **Combat** keeps the foe, style, Rest / Fight and HP together. The log keeps the latest twelve events with newest
  first. Scroll over the log to see older entries. **Skills & gear** shows the four skills on one row (**Atk · Str ·
  Def · Vit** with XP bars), four gear-slot buttons, set progress, active effects, equipped sidegrade perks and the
  current combat bonuses. Hover a skill for its full name and XP, or a slot to compare gear. **Mastery** shows total level and
  kills, the pool and its checkpoints. All four views fit the default 6×6 board at 1280×720.
- **Skills:** Attack (lands blows), Strength (bigger hits), Defence (turns blows aside), Vitality (more hit points).
  Every blow that lands gives 4 xp per damage to the trained style and 2 xp per damage to Vitality.
- **Gear:** four slots (Weapon, Shield, Head, Body). Each item adds Attack, Strength or Defence; a weapon also sets
  the swing speed. Foes sometimes drop gear; plain gear that beats the plain gear you wear is put on at once (a toast
  says so). Everything you find goes into a **stash**, so older gear is never lost. Set pieces and sidegrades are your
  choice: they wait in the stash until you put them on, and loot never swaps a worn one out (see *Gear sets* below).
- **Combat tick:** one tick every 0.6 s. The hero and the foe swing on their own timers. Hit chance and damage use
  whole numbers and a seeded random generator, so the same hero and the same number of ticks always give the same
  result. Kills pay gold into the **Gold** store on the top strip. If the hero drops to 0 hp they are knocked down
  for a few ticks, then get back up at full health. **Rest** stops fighting and heals faster.
- **Saving:** the hero lives in its own file, `user://hero.json` (Windows
  `%APPDATA%\Godot\app_userdata\Second Crown Buildings\hero.json`), separate from the F5 board save. It is
  written every 15 s, when you press **Menu**, and when you close the window. If the file cannot be read or uses a
  newer save version, the prototype preserves it and pauses hero saves for that session.
- **Return from offline:** the real time between the hero's saved clock and now runs through the same combat tick,
  up to the offline limit saved with your hero. The base is **1 hour**, and the default board raises it to
  **1h 45m**. Past the limit the hero stops fighting, but the clock still moves on: an expedition due in that time
  comes home with its rewards and cooldowns end. **While you were away** shows **Real time away** from the saved
  timestamp and the local return time. **Combat counted** or **Rest counted** appears when the offline limit applies.
  Combat totals, skill gains, level changes and gear appear below. **Continue** or **Esc** closes it. Absences under a minute catch up quietly and appear in the
  combat log when at least one tick runs. If the clock went backwards, nothing is added and running timers keep the
  time they had left. A gap of 10 s or more while the game is open (window frozen, PC asleep, a staff skip) counts as
  time away in the same way.

### Active combat overlay (skill bar) and Offline combat

**Hero ▸ Combat** opens the overlay below the board. It hides with **H**, **Keys**, and **While you were away**.
The hero swings whenever the weapon is ready. Each ready slot shows its keyboard binding.

- Click a slot or press **7**, **8**, or **9** while the board has keyboard input. The gold slot and the line below
  show which skill is queued. It takes the next action on a tick with a foe present and restarts the swing timer.
  Press the same slot again to cancel or another ready slot to replace it. Resting or being knocked down drops the
  queue on a core tick.
- The combat log records queues, replacements, cancellations, skill use, and blocked blows. Scroll over the log
  for earlier lines. A refused key press reports the reason.

| Slot | Key | Does | Cooldown |
|---|---|---|---|
| **Quick Strike** | 7 | Swing **at once** instead of waiting for the weapon (speed) | 6 s |
| **Guard** | 8 | Every blow that lands in the next **3 s** is blocked; costs this swing (safety) | 12 s |
| **Second Wind** | 9 | Recover **35%** of max HP (at least 4); costs this swing (safety) | 24 s |

Gear sets and mastery change these numbers (see *Gear sets, sidegrades and the mastery pool*): Outrider's Kit halves
Quick Strike's cooldown, Pilgrim's Vestments make Second Wind heal 50% with a 16.2 s cooldown, the Parrying Dagger
lets Guard keep the swing, and the 50% Drilled checkpoint takes 25% off every cooldown. Warden's Watch and the 95%
Veteran checkpoint let the idle script press Guard / Quick Strike itself (the log marks those `▷ Script`).

A slot on cooldown shows the seconds left, such as **Guard · 9s**. The line below also shows how long an active
Guard has left. Skills change the immediate fight through faster swings, blocking or healing.

The **Offline combat** setting is stored in `hero.json` and applies during catch-up.

- **On** continues the saved fight with automatic swings and a risk of knock-downs. A skill already queued in the
  save can resolve normally. A hero already resting continues to rest.
- **Off** spends the same core ticks resting. The hero heals and expeditions can still return with rewards. There
  are no combat kills or combat XP while resting. Loading restores the prior live fight setting and
  **While you were away** reports the rest.

**Balance sketch** (one hour, seeds 1–5 summed, from `-- balance` below; *active* is a scripted stand-in that heals
under 45% HP, guards under 75% and otherwise strikes early — a real player is slower):

| Scenario | Idle kills / knock-downs | Active kills / knock-downs |
|---|---|---|
| fresh hero vs Grey Wolf | 298 / 183 | 404 / 0 |
| level 10 vs Road Bandit | 264 / 122 | 326 / 0 |
| level 30 vs Deserter Knight | 143 / 134 | 240 / 0 |

Idle players still progress in every scenario (the XP gap is small, +1% to +14%); active play mostly removes the
downtime of being knocked down and adds a few extra swings. The numbers are prototype placeholders.

### How the board affects the hero (kingdom modifiers)

`scripts/MainKingdom.cs` reads building types and condition into a plain **`KingdomModifierSnapshot`** every 0.25 s.
It publishes changes through `Hero.SetKingdom`. The pure core owns stat changes and expedition rewards. The board
also refreshes the snapshot after loading a board save and before writing a hero save.

| Building | Gives the hero |
|---|---|
| Academy | +10% skill XP |
| Chapel | +5% skill XP |
| Archery Range | Attack +4 |
| Barracks | Strength +4, opens expeditions |
| Watchtower | Defence +3 |
| Gate | Defence +2, opens expeditions |
| Infirmary | +6 max HP |
| Granary | +30 min offline cap |
| Cottage | +15 min offline cap |
| Stables | expeditions 18 s faster |

- **Condition counts:** a clean finished building gives the full bonus, a **worn** one half (rounded down), a
  **damaged** one or a site still under construction nothing. Several buildings add up, up to a cap (XP +100%, each
  stat +30, HP +40, offline +3 h). **Shift+G** cycles the whole board's wear, so you can watch the bonuses halve,
  vanish and come back.
- **How the core uses it:** XP from hits and expeditions is multiplied by `(100 + bonus) / 100`. Attack, Strength and
  Defence are added to the gear bonuses in hit chance and max hit. Max HP goes up (and HP is trimmed if it goes down).
  Offline catch-up counts `1 h + offline bonus`. The default board gives **1h 45m**.
- **See it:** **Hero ▸ Kingdom** groups skill XP, maximum HP and combat stats, then shows the effective offline
  limit and travel-time reduction. Scroll the building list for each source and its condition. A worn Cottage
  adds **7m 30s**, and the whole default board worn gives an offline limit of **1h 22m 30s**.
  **Skills & gear** shows combat totals including gear and kingdom bonuses. Effect changes also appear in the log.
- **Expedition (the active part):** select the **Barracks** or the **Gate** and press **Expedition** on the Selected
  card (or **5**), or press **Send expedition** in Hero ▸ Kingdom. It needs a working (not damaged) Barracks or Gate,
  takes **60 s** (**42 s** with the Stables), and one can be out at a time. It comes back inside the core tick, even
  while resting, knocked down or away, with XP for the trained style plus half as much Vitality (both with the XP
  bonus), 10–25 gold + your total level, and a 25% chance of one drop from the current foe. The gold goes to the
  **Gold** store. The Kingdom view shows the countdown and progress bar while the party is away, then shows the
  returned Gold from the core event. **While you were away** counts expeditions that came back offline.
- **Saving:** `hero.json` is now version 5. It keeps the kingdom's effect and the expedition in flight, so offline
  catch-up uses the kingdom you left, and the current board takes over once the board is open. Version 3 added the
  queued skill, cooldowns, Guard and the Offline combat switch. Version 4 adds the stash, the mastery pool, the
  Herbalist's Cloak "stepped back" flag and the kingdom's Barracks / Academy gates. Version 5 stores the hero's own
  clock (`clockUnixMs`), the expedition's real start and return times and each skill's real ready time. Older files
  still load (no kingdom for version 1; every skill ready and Offline combat on before version 3; worn gear as the
  stash and an empty pool before version 4; before version 5 the saved tick counts start from the save time).

### Gear sets, sidegrades and the mastery pool

Expeditions from the Barracks or Gate have a **40%** chance to find a set piece or sidegrade you haven't collected.
A **Found …** toast identifies the type when the item goes into your stash. Open **Hero ▸ Skills & gear** and click
a slot to wear the next item. Hover the slot first to see which item comes next and compare everything you own for
that slot, including older gear. The tooltip labels **Sidegrade**, **Set piece**, and **Upgrade** and shows each item's
stats, weapon swing time and perks where applicable.

**Gear sets.** Wear every piece of a set and it changes *how* your hero plays (speed or safety), not its numbers.
Each piece is a mid-tier item: the best plain gear still has bigger bonuses, so it is a real choice.

| Set | Pieces | Full-set bonus |
|---|---|---|
| **Warden's Watch** | Warden's Kettle Hat (Head, Def +5) · Warden's Pavise (Shield, Def +9) | **Script guards:** the idle script raises **Guard** by itself when you drop below 50% HP (also while you are away). The log marks it `▷ Script`. |
| **Outrider's Kit** | Outrider's Sabre (Weapon, Atk +8 Str +6) · Riding Leathers (Body, Atk +1 Def +6) | **Swift strike:** Quick Strike recharges in **3 s** instead of 6 s. |
| **Pilgrim's Vestments** | Pilgrim's Cowl (Head, Def +3) · Pilgrim's Habit (Body, Def +5) | **Pilgrimage:** Second Wind heals **50%** (was 35%) and recharges in **16.2 s** (was 24 s). |

Warden and Pilgrim share the Head slot. Outrider and Pilgrim share the Body slot. Warden + Outrider fill all four
slots, while Pilgrim leaves the weapon and shield open for sidegrades. The **Sets** line shows the equipped count
for all three, with a gold checkmark when a set is complete. The next line lists current effects such as
`Auto Guard below 50% HP`. Hover the summary to see full set names, required pieces and bonuses. Take a piece off
and its set bonus ends. Combat slot tooltips show your effective cooldowns and healing, including mastery effects.

**Sidegrades.** Lower numbers than their tier, plus one behaviour that removes a switch or widens a style:

| Sidegrade | Slot | What it does |
|---|---|---|
| **Ash Quarterstaff** | Weapon (Atk +5 Str +3 Def +3) | Style xp is **split evenly** between your style and Defence (Attack when you train Defence). Same total xp: you no longer flip the style switch to train two skills. |
| **Herbalist's Cloak** | Body (Def +4) | Below **25%** HP the hero **steps back**, rests until full and goes back in by itself. It replaces the Rest / Fight switch (also offline). No blows are traded while stepped back. |
| **Parrying Dagger** | Shield (Atk +3 Def +2) | **Guard keeps your swing** (normally Guard costs it). |

Blue labels identify worn sidegrades. A blue line under the set effects summarizes their perks.

**Mastery pool.** One pool, 0–100%, that fills from combat: **+1** per point of damage you land, **+4** per foe slain,
**+1** per skill used (yours or the script's). A **knock-down drains 2.5%**. **Rally** (**0**, or the button on the
Mastery view) spends **10%** to make every active skill ready at once; it needs a skill on cooldown. A checkpoint's
bonus is **on only while the pool is at or above it**: drop below (a knock-down, a Rally) and it turns off until the
pool refills. The log and a toast say when a checkpoint is reached or lost.

| Checkpoint | Bonus | Also needs |
|---|---|---|
| **10% · Quick recovery** | After a knock-down you are back up in **3 s** (was 4.8 s). | — |
| **25% · Quartermaster** | **Board building actions** (Farm, Mint, Market …) recharge in **1.5 s** instead of 2.5 s. The hero feeds the board. | — |
| **50% · Drilled** | Active-skill cooldowns **25% shorter**. | a working **Barracks** (clean or worn) |
| **95% · Veteran** | The idle script uses **Quick Strike** whenever it is ready (also offline). | a **clean Academy** |

**Hero ▸ Mastery** shows total level and kills, `Mastery 27.3%` with a gold bar and four tick marks (10 · 25 · 50 · 95),
and **0 · Rally −10%**. Each checkpoint says **Active**, **Below threshold** or which building it needs. The caption
shows the next threshold and the pool lost on a knock-down. **Hero ▸ Kingdom** lists both building gates as open or
closed. The `-- balance` sample gains about 25–40% per hour of active play with the skill bar and about 13% per hour
idle against an easy foe. Frequent knock-downs keep the pool near zero.

### Building the core and running an offline summary without Godot

Run these commands from PowerShell in the repo folder.

```powershell
dotnet build godot/core/Game.Core/Game.Core.csproj
dotnet run --project godot/core/Game.Core.Check
dotnet run --project godot/core/Game.Core.Check -- offline 3600
dotnet run --project godot/core/Game.Core.Check -- balance
```

1. The first line builds the core library on its own. (Building the Godot project also builds it.)
2. The second runs the core's self-check and ends with `Game.Core check passed`. It checks the random generator,
   XP curve, gear, tick batching, offline limits and save round trips. It compares the final state and full
   event sequence for live ticks and offline catch-up with modifiers and expeditions.
3. The third prints an offline summary for 3600 seconds away with a fresh hero. Change the number for another time
   away (anything over 3600 is cut to one hour). Add a seed to try another hero: `-- offline 900 42`.
4. The fourth prints the balance table above: one hour idle vs one hour with the skill bar, for five foes. The last
   column is the mastery pool after that hour.
   The self-check also covers the skill bar (queueing, each skill, cooldowns, no permanent power, replays), the
   Offline combat switch (off = the same ticks resting online) and that idle play still progresses. It also checks
   every set and sidegrade (plain gear still scores higher, auto-equip leaves them alone, each bonus and perk, the
   stash, expedition finds without repeats), the four checkpoints with their Barracks / Academy gates, bonuses
   turning off below a checkpoint, Rally, and the version 4 save (and loading a version 3 file).

In Godot: after `dotnet build godot/buildings/SecondCrownBuildings.csproj`, run the windowed **hero check** with
`--path godot/buildings --resolution 1280x720 -- --hero`, the **gear check** with `... -- --gear` and the **guild
check** with `... -- --guild` (see Exporting ▸ checks below).

Weather changes fog colour and density, tints the shared materials (wet and
darker in rain, frosted in snow), turns on rain or snow particles, and grows or
removes snow caps and puddles.

## Exporting

- **Bridge export (one building, for testing in the live Pixi board later).** On the board press **F7** (or Tools ▸
  **Bridge**). It writes the **selected finished building**, or the **Keep** if a unit, a wall corner or a site
  under construction is selected, to:

  ```
  godot/buildings/exports/bridge/<Kind>.glb
  godot/buildings/exports/bridge/<Kind>.json
  ```

  A selected Farm writes `godot/buildings/exports/bridge/Farm.glb` and `godot/buildings/exports/bridge/Farm.json`.
  The terminal prints the absolute paths. Standalone builds use `user://exports/bridge/`. The model keeps its
  palette and current wear geometry in clear-weather colours. Transient effects are stripped, moving parts return
  to rest, and the JSON records the exported model's bounds, y-up axes and tile scale (1 tile = 2 units).
  From a terminal in the repo folder, run:

  ```
  dotnet build godot/buildings/SecondCrownBuildings.csproj
  Godot_v4.7.2-stable_mono_win64_console.exe --headless --path godot/buildings -- --bridge
  Godot_v4.7.2-stable_mono_win64_console.exe --headless --path godot/buildings -- --bridge=Farm
  ```

  (Use the full path to your Godot exe.) `exports/` is git-ignored, so regenerate the file on each machine.

- **F9** writes one file per building kind (21): `Farm.glb`, `Cottage.glb`, `LumberCamp.glb`, `Quarry.glb`,
  `Keep.glb`, `GoldMine.glb`, `Granary.glb`, `Sawmill.glb`, `MasonYard.glb`, `Market.glb`, `Mint.glb`, `Barracks.glb`,
  `Stables.glb`, `ArcheryRange.glb`, `Academy.glb`, `SiegeWorkshop.glb`, `Watchtower.glb`, `Chapel.glb`,
  `Infirmary.glb`, `Walls.glb`, `Gate.glb` into `godot/buildings/exports/` (when run from the editor). The plain wall
  segment stands for all six walls (the corner piece is a board variant and is not written).
  A building in the worn or damaged stage is written as `Farm_worn.glb` /
  `Farm_damaged.glb` instead. Export always uses clear-weather colours, leaves out
  snow, puddles and smoke, and puts animated parts back in their rest pose. The
  grime tint is not exported (only the wear props are). Each building sits at its own
  origin on y = 0, so the files drop straight into Blender or three.js.
- **F8** writes `Militia.glb`, `Spearman.glb`, `Archer.glb`, `Scout.glb`, `Skirmisher.glb`,
  `Knight.glb`, `Catapult.glb`, `Banner.glb`, `Warden.glb`, `Ranger.glb`, `Champion.glb`, `Halberdier.glb`,
  `CedarStalker.glb`, `ReefRaider.glb`, `Ironclad.glb`, `Cavalry.glb`, `Outrider.glb`, `Lancer.glb`, `DuneLancer.glb`,
  `HorseArcher.glb`, each with four animations named `idle`, `walk`, `ready` and
  `attack`. Units are written in the current unit wear stage (**U**): `Knight_worn.glb`,
  `Knight_damaged.glb`. Fires, omens, clash effects and projectiles are never exported.
  F8 also writes `TeamRing_Player.glb` and `TeamRing_Hostile.glb`, the flat coloured base ring that sits under
  each encounter unit. Encounter units themselves are ordinary unit kinds, so their models and clips are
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
- **Model gallery:** same exe with `-- --gallery` saves `gallery_<Building>_<clean|worn|damaged>.png` (a close-up of
  every building kind in each stage) and `gallery_units<1-4>_<idle|ready|attack>.png` (all 20 unit kinds in four
  groups: at ease, combat stance, mid-attack), then closes. Needs a window.
- **Interface previews:** same exe with `-- --ui` saves `ui_menu.png`, `ui_gallery_building.png`,
  `ui_gallery_unit.png` (from the menu), then `ui_board_day.png`, `ui_board_life_focus.png` (Life tab, Chapel focused
  and ringing), `ui_board_life_walker.png` (camera following the woodcutter), `ui_board_night_skirmish.png` (snowy night,
  skirmish running, a unit selected) and `ui_board_keys.png` (key list open), then closes. Needs a window.
- **Build mode preview:** same exe with `-- --build` saves `build_ghost_free.png`, `build_ghost_blocked.png`,
  `build_construct.png`, `build_done.png`, and the snowy-night `build_night_ghost_free.png`,
  `build_night_ghost_blocked.png` and `build_night_construct.png`. It checks that all six free tiles are reachable
  at the default view, the finished building matches the preview transform, and undo works during and after
  construction. Needs a window.
- **Stores check:** same exe with `-- --stores` checks the store strip, = / -, the Farm, Lumber Camp and Market
  actions, cooldown, refusals, the six free tile centers, and both bridge paths. Godot reads the F7 Farm GLB back.
  It saves `stores_farm_gather_close.png`, `stores_chop_board.png`, `stores_market_short.png` and
  `stores_market_trade.png`. Needs a window.
- **Train mode preview:** same exe with `-- --train` saves `train_ghost_free.png`, `train_ghost_blocked.png`,
  `train_training.png`, `train_trained.png`, and the snowy-night `train_night_ghost.png` and `train_night_training.png`.
  It checks the Spearman and Knight transforms against their previews, the six default free tile centers, weather,
  training and dismissal, plus building placement and walker controls. Needs a window.
- **Save check:** same exe with `-- --save` uses a disposable file in the batch output folder. It checks the default
  board, a failed overwrite on Windows, the save round trip with finished and ongoing work, refusal of invalid files,
  and the board controls after a load. It saves `save_day_saved.png`, `save_saved.png`, `save_loaded.png` and
  `save_refused.png`. Needs a window.
- **Login check:** same exe with `--resolution 1280x720 -- --login` uses a disposable profile. It checks the sign-in
  form, Discord status, player and staff shortcuts, and sign-out and re-entry with the staff flag. It checks strip
  and dock clearance and all six free tile centers. Day and night captures use the `login_*.png` filenames.
- **Player check:** same exe with `-- --player` checks the strip chip, compact dock, six free tile centers,
  day/night marker, editing and shortcut routing, profile round trip and a failed profile write on Windows. It
  uses a disposable file and saves `player_day.png`, `player_unit_night.png` and `player_tab.png`. Needs a window.
- **Shared check:** run the same exe with `--resolution 1280x720 -- --shared` in a window. It uses a disposable
  profile and save. It checks the clock, source tag, phase and weather, rejected snapshots and a load across midnight.
  It also checks the scrollable Players card, **Hide** / **Show**, **F2**, **H**, clearance on all eight tabs, all six
  free tile centers and board shortcut routing. It saves `shared_day.png`, `shared_night_remote.png` and
  `shared_closed.png` in `godot/buildings/exports/`.
- **Hero check** runs in a window with `--resolution 1280x720 -- --hero` and uses a disposable hero file.
  It checks the six free tiles, staff navigation, board shortcuts and wheel input over both lists. It compares
  the wear snapshots and expedition rewards with the pure core and tests the **1h 45m** default cap.
  It checks an expedition departing between combat ticks and compares the Selected and Kingdom countdowns. It writes
  day and night `hero_*.png` captures under `exports/`, including the expedition in flight and after its return.
  It also checks skill queueing, replacement, cooldowns and the live log against the pure core.
  Captures include the day and night overlay, `hero_active_cooldowns.png` and `hero_offline_resting.png`. Two expected
  warnings come from the damaged and newer save tests.
- **Gear check** runs in a window with `--resolution 1280x720 -- --gear` and uses a disposable hero file. It compares
  slot changes and Warden's scripted Guard with the pure core. It checks stash previews, older gear, two full sets,
  mixed pieces from three sets, effective skill tooltips, Quartermaster's 1.5 s building action, and the Barracks and
  Academy gates. It verifies that **Rally (0)** below 50% turns Drilled off. It also covers hero save round trips, clearance of
  the 6×6 board in day and snowy night, the six free tiles, active skills, Offline combat, expeditions and board shortcuts.
  It saves `gear_sets_day.png`, `gear_two_sets.png`, `gear_mastery_day.png`, `gear_mastery_night.png` and
  `gear_sets_night.png`.
- **Guild check** runs in a window with `--resolution 1280x720 -- --guild` and uses disposable files under `exports/`.
  It drives a delayed donation and verifies that nothing is deducted while it waits, then an insufficient-stores refusal
  (`guild_short_stores_day/night.png`) that names the server's count and deducts nothing. It checks
  refusal, a failed save and retry, stale views, non-member and visit guards, and serviced presence in the hold card.
  It checks rank permissions, short donations, the core's combined bonuses, and guild save/load with an in-progress
  hall, a completed hall and a refused file. It checks a hall at the halfway point and on both sides of the finish boundary.
  It opens the guild hold, Ashford Hold, a shared visit card and a board save.
  It also starts a real guild test server on `localhost` (port 18790–18799) inside the check and switches to it with
  **Staff ▸ Server ▸ Guild service ▸ Use HTTP**. Over HTTP it founds, donates (nothing deducted while the request is out,
  debited once on the reply, the server's copy returned; a server copy lowered behind the client's back is refused), builds on the server's clock (90 s ahead of the game's), reports presence and fetches raid targets.
  Then it stops the server mid-session (last confirmed guild kept, nothing applied), opens an unreachable URL with
  fallback on (local stub) and off (stays on HTTP, Unavailable), refuses a bad URL and checks the Server tab clears the
  board by day and night (`guild_http_*.png`).
  It also checks day and snowy-night clearance, tile inspection, keyboard and staff button guards, same-name sharing,
  home restoration, and the earlier hero and board controls. Look for `guild_*.png` in `exports/`.
- The Godot exe does not rebuild the C# code from the command line: after changing a script, run
  `dotnet build godot/buildings/SecondCrownBuildings.csproj` (or press F5 once in the **editor**, where F5 runs the
  project; in the running game F5 saves the board) before a batch run.
- Props (well, stall, campfire, banners) are not exported yet; they are board dressing for now.
- **F10** saves a PNG into the same folder. Use Q/E for the four facings
  if you want sprite sheets.
- `exports/` is git-ignored.

## Files

```
project.godot                Godot project settings (main scene, C# assembly name)
SecondCrownBuildings.csproj  C# project (Godot.NET.Sdk 4.7.2, net8.0); references ../core/Game.Core
scenes/menu.tscn             Start scene: one Control with MainMenu.cs
scenes/main.tscn             Board scene: one Node3D with Main.cs (opened by Play)
scripts/MainMenu.cs          Title screen (Play / Gallery / Quit), gallery list + wear / pose buttons, scene switch,
                             batch flags pass straight to the board; --ui menu shots
scripts/MenuStage.cs         3D stage in its own SubViewport: orbiting diorama, gallery model on a plinth, drag / zoom
scripts/GameHud.cs           Board interface: top status strip (placeholder resources), tabbed command dock, key help
scripts/UiTheme.cs           Shared look: colours, spacing, serif headings, button theme, day/night card tint
scripts/Main.cs              6x6 board layout, props, units, combat / event / time keys, unit selection + picking,
                             camera pan keys, dock buttons and info panel text, glTF/PNG export,
                             --export / --shots / --skirmish / --gallery / --ui batch modes (--build in MainPlacement.cs,
                             --train in MainTraining.cs, --save in MainSave.cs)
scripts/MainPlacement.cs     Build mode (partial Main): ghost, free / blocked tiles, place, undo, Build tab, panel lines,
                             --build batch preview
scripts/MainTraining.cs      Train mode (partial Main): unit ghost, empty / blocked tiles, train, dismiss, Train units
                             section of the Build tab, Selected panel lines, --train batch preview
scripts/MainSave.cs          Save / load (partial Main): F5 / F6, Tools buttons, JSON file in user://, checks the file
                             before touching the board, --save batch check
scripts/MainPlayer.cs        Player identity and presence (partial Main): You tab, strip chip, marker placement,
                             PresenceWire, --player batch check
scripts/PlayerIdentity.cs    Player id / name / colour, name cleaning, user://player.json, Presence record + ToWire
scripts/PresenceMarker.cs    Coloured pennant + name label for one player's presence (reusable for remote players)
scripts/SharedClock.cs       Shared time: day cycle → Day n · hh:mm, LOCAL / SERVER source, ToWire / TryReadWire
scripts/PresenceList.cs      Players card above the dock: local row, scrollable remote rows, Hide / Show (F2)
scripts/MainShared.cs        Shared time and players list (partial Main): ApplySharedTime, UseLocalTime,
                             ShowRemotePlayers, --shared batch check
scripts/MainLogin.cs         Sign in panel, Link Discord, Sign out, staff lock (tabs, keys, store rows, Encounter
                             card), Staff ▸ Server tab, --login batch check (partial Main)
scripts/MainHero.cs          Hero tab, live core ticks, user://hero.json, offline catch-up and the "While you were away"
                             card, combat overlay (skill bar 7/8/9 + Offline combat switch), --hero batch check
                             (partial Main). All numbers come from Game.Core
scripts/MainKingdom.cs       Board layout → KingdomModifierSnapshot → Hero.SetKingdom, Hero ▸ Kingdom view, expedition
                             button (partial Main). Never changes the hero itself
scripts/MainGear.cs          Gear slots (wear from the stash), sets / sidegrade lines, Hero ▸ Mastery (pool, checkpoint
                             ticks and rows, Rally on 0), Quartermaster's faster building actions, --gear batch check
                             (partial Main)
../core/Game.Core/           Pure C# character core (no Godot): Rng (seeded SplitMix64), Skills (xp curve), Equipment
                             (items, slots), Foes, Combat (events, formulas), Hero (state + Tick), Offline (catch-up +
                             summary), HeroSave (JSON), Kingdom (KingdomModifierSnapshot + rules table, Expedition),
                             ActiveSkills (Quick Strike / Guard / Second Wind, the idle script's Swing), Equipment
                             also holds the stash, GearSets and sidegrade perks, Mastery (pool and checkpoints),
                             Guild (rules), GuildService (IGuildService, GuildView, LocalGuildService stub, presence),
                             GuildWire (server reply JSON), GuildSave, Visit, Clock, Raid (RaidFighter, RaidTarget,
                             RaidRules.Resolve / Apply), RaidService (IRaidService, the stub's raid half, provinces),
                             RaidWire (raid reply / declaration / raids.json JSON), GuildHttp (GuildApi endpoints and
                             request bodies, GuildApi.Handle for servers, RemoteGuildService: the HTTP guild client),
                             Research + research.json (the shared tech tree, ResearchProgress rules), ResearchService
                             (IResearchService, ResearchView, ResearchWire, the stub's research half).
                             Referenced by SecondCrownBuildings.csproj
../core/Game.Core.Check/     Console self-check for the core, `offline <seconds> [seed]` summary runner and `balance`
scripts/MainGuild.cs         Guild tab client (partial Main): holds the last confirmed GuildView, sends requests,
                             CreateGuildService() swap point, presence reports. MainGuildCheck.cs is the --guild check
scripts/MainVisit.cs         Kingdom visits and the guild hold view (read-only snapshots, visit guard)
scripts/MainRaid.cs          Guild ▸ Raid client (partial Main): targets, declare, poll on arrival, replay, loot claim,
                             scouting. MainRaidCheck.cs is the --raid check
scripts/MainResearch.cs      Research tab client (partial Main): last confirmed ResearchView, start (paid after Ok),
                             claim (bonus after Ok). MainResearchCheck.cs is the --research check
scripts/GuildFileStore.cs    guild.json for the local guild service (atomic write)
scripts/MainGuildServer.cs   Which guild service runs (local stub or HTTP), fallback when unreachable, Staff ▸ Server ▸
                             Guild service rows. MainGuildHttpCheck.cs is the HTTP part of the --guild check
scripts/GuildServiceConfig.cs  guild_service.json, --guild-url / --guild-local / --guild-no-fallback, SC_GUILD_URL
scripts/HttpGuildTransport.cs  System.Net.Http POST for RemoteGuildService (5 s timeout)
../core/Game.Core.Server/    Local guild test server (HttpListener + LocalGuildService on JSON files). GuildHttpHost.cs is
                             also compiled into this project for the --guild check
scripts/OracleHooks.cs       IOracleServer (shared time, Discord link / verify, staff check, presence) and the
                             no-op OfflineOracle used by the prototype
scripts/TrainingSite.cs      Training state for a placed unit: ground-level arrival, ready pose, drill stakes, finish ring
scripts/ConstructionSite.cs  Construction state for a placed building: pad, scaffolding, rise animation, dust, pop
scripts/Encounter.cs         Skirmish (K): spawns both squads, advance / attack / hit / fall loop, outcome, team rings
scripts/Hud.cs               HudPanel: corner card with BBCode text (Selected, Encounter), shared UiTheme card
scripts/BuildingFactory.cs   Kinds list, Create, the first five buildings + trees: detail, wear props, snow caps, puddles
scripts/BuildingFactoryHold.cs  The other 16 buildings + the Field tile; Hall / HallWear / Flag / Torch helpers
scripts/PropFactory.cs       Tile props: well, market stall, campfire, boundary banner
scripts/CampfireFx.cs        Campfire flame / ember / smoke particles and light (weather + time of day)
scripts/AmbientMotes.cs      Fireflies (night) and drifting leaves (day), toggled with L
scripts/FxStyle.cs           Shared particle look: hot ramp, soft ramp, glow/soft materials, pop ring, night boost
scripts/Parts.cs             Primitive helpers, roof patches, snow/ice/puddle/smoke props, night lights, animation tags
scripts/Wear.cs              Clean / worn / damaged stages and grime overlay
scripts/Ambient.cs           Animations (wheel, saw, flag, winch, torches, vane, ripple, sway, bell, chime) + night
                             lights + activity particles; Boost (bustle) per building; Unregister (build-mode undo)
scripts/WeatherFx.cs         Snow caps, puddles, wind and unit walk speed per weather (ApplyTo for late-spawned units)
scripts/UnitFactory.cs       Kinds list, Create, the first seven unit rigs, wear props, idle/walk/ready/attack clips
scripts/UnitFactoryHold.cs   The other 13 units; SwingPoses, CavalrySwingPoses, HorseShootPoses, AddFlutter
scripts/Unit.cs              Unit node (AnimationPlayer, speed, stance, attack + strike) + clip builder
scripts/Effects.cs           Clash sparks/flash/dust and arrow / javelin / stone projectiles
scripts/WorldEvent.cs        Base for toggleable events (weather-driven strength, fade in/out)
scripts/FireEvent.cs         Fire on a building (flames, embers, smoke/steam, light)
scripts/OmenEvent.cs         Omen over a tile or unit (crystal, halo, ground ring, motes, light)
scripts/Patrol.cs            Walks a unit back and forth
scripts/LoopWalk.cs          Ambient walker: closed loop of lane waypoints, named stops with pauses, Arrived event
scripts/UnitFactoryLife.cs   Townsfolk rigs for the walkers (Villager, Porter, Woodcutter); not exported
scripts/MarchPath.cs         Dotted march path with marching / arriving / posted states
scripts/Palette.cs           Shared flat materials + weather tint
scripts/SkyController.cs     Sun, environment/fog, dawn/day/dusk/night cycle (DayCycle), rain/snow
scripts/IsoCamera.cs         Fixed-angle isometric camera, pan / reset, focus glide (Z)
```

To add a building: write a new method in `BuildingFactoryHold.cs` (`Hall(...)` + `HallWear(...)` give you a
walled, roofed block with the standard wear), add its name to `Kinds` and `Create` in `BuildingFactory.cs`, and put it
in the `Layout` grid in `Main.cs` (add the tile to `TileYaw` if it should turn). Selection, picking and export pick it up
from the layout. Put worn/damaged props in `Wear.Group(root, ...)`
and weather props via `SnowPrism` / `SnowSlab` / `Puddle` from `Parts.cs`.

To add a prop: write a method in `PropFactory.cs`, add its name to `PropFactory.Kinds`, and place it with
`Put(...)` in `Main.BuildProps()`. Tag moving parts with `Wave(...)` (`"sway"`, `"ripple"`, `"flutter"`,
`"flicker"`) and Ambient picks them up. A light that should follow the time of day goes in
`Parts.NightLight(...)`. A node class with its own `_Process` needs its own file named after the class
(Godot C# rule), like `CampfireFx.cs`.

To add a unit: write a method in `UnitFactoryHold.cs` using `Humanoid(...)` (or `Horse(...)` +
`Rider(...)`), set `b.Weapon`, call `HumanWear(b)`, build clips with `HumanClips(...)` and
`HumanCombat(...)` with one of the pose sets (`ThrustPoses`, `ShootPoses`, `ThrowPoses`,
`SwingPoses`; mounted: `LancePoses`, `CavalrySwingPoses`, `HorseShootPoses`), pass all four to `AddPlayer`, set
`StrikeNode` / `Strike` / `Range` on the unit, and add its name to `UnitFactory.Kinds` and `Create` (and to
`UnitFactory.Mounted` if it rides). Every clip of one unit must animate the same nodes.

To add an ambient walker: in `Main.SpawnWalkers`, call `Walker(kind, routeName, points...)` with `S(x, z, stop, pause,
lookX, lookZ)` for stops and `P(x, z)` for lane corners (world coordinates; lanes run along odd x / z between tiles).
A new townsfolk look goes in `UnitFactoryLife.cs` (`CreateLife` + `LifeKinds`). React to arrivals in
`Main.OnWalkerArrived`. To make a building part join the bell schedule use `Wave(..., "bell", ...)`; a particle
emitter tagged `SetMeta("activity", true)` (and `"fx"`) runs only while its building is intact.

To make a building placeable or not in build mode: `BuildKinds` in `MainPlacement.cs` is `BuildingFactory.Kinds` minus
the Keep, Walls and Gate; a new kind in `Kinds` is placeable automatically. A tile is free when `BlockReason` finds no
building, prop or unit on it.

Train mode lists every kind in `UnitFactory.Kinds`, so a new unit kind is trainable automatically. It uses the same
`BlockReason`, `PlacementTileAt`, ghost materials and tile frame as build mode (`EnsureGhostFrame`, `TintGhost`). To
change the training look or length, edit `TrainingSite.cs` (`Duration`, and the `MusterEnd` / `DrillEnd` step bounds).

To save something new: add a field in `SaveBoard` and read it in `ReadSave` (with a default when it is missing, so
older saves still load), then apply it in `ApplySave`. Bump `SaveVersion` only when an old build could not read the
new file safely.

To add a dock button: in `Main.BuildUi`, call `Btn(page, action, "Key", "Label")` on the right tab page (`world`,
`board`, `units`, `life`, `tools`; the Build tab is filled by `BuildBuildTab` in `MainPlacement.cs` and its Train units section by `BuildTrainSection` in
`MainTraining.cs`), or `GameHud.Row(page)` first for buttons side by side. To add a tab: `_hud.AddTab("Name")`.
Keep the dock about 290 px wide so it stays clear of the board. New panels should use `UiTheme.Card` (or a
`HudPanel`) so they follow the day/night tint.
