# Trial: a heavy 6x6 cargo truck, made by our own code

A visual prototype, not a finished asset. It hangs on the truck of the simulation as a picture; collider, masses and forces are not
touched. What it should become is described in [vehicle asset](../../../docs/plans/vehicle-asset.md); how good it has to look in
[visual direction](../../../docs/visual-direction).

## The idea

A plain working truck of folded sheet, built to be mended in the open: flat fields, few radii, everything bolted. One motif holds it
together, the **fir**: slats that fall away from a spine in the middle. It is in the grille, in the vents of the bonnet and in the
tread of the tyres. One accent colour, a red orange, marks only what a rescuer looks for: hook, shackles, clutch of the winch.

- Bonnet with two folds on each side that narrows to the front, cab with a split flat screen, flat-topped mudguards.
- Twin round lamps set back in a slanted opening of the mudguard.
- Muted olive, worn at the edges, dirt in the corners.
- No badge, no name, no number plate. Nothing is taken from a real make, and nothing comes from outside this repository.

## Measures, from the simulation

| What | Value |
|---|---|
| Axles, along the truck | 2.70, -1.30 and -2.60 m |
| Track | 2.10 m |
| Tyre | radius 0.55 m, width 0.40 m |
| Hub at rest, from the frame | -0.30 m; up to +0.05 m on the stop, down to -0.40 m hanging |
| Bed | floor 0.84 m, from -0.05 to -3.85 m, 2.40 m wide |
| Cable leaves at | 0.60 m high, 4.05 m ahead |

The test part `truckmodel` compares axles, track and wheels with the description of the vehicle; 1 cm is allowed.

## Parts

| Group | Parts |
|---|---|
| Cab | bent walls, doors with gap, seal, hinges and handles, split screen with rubber and wipers, visor, water rail, roof ribs, rack with load, four lamps, mirrors, steps |
| Nose | lid and side panels, vents, grille, radiator, mudguards with rubber lip, tread plates, lamps, bumper, skid plate, bar, winch with motor, gears, rollers |
| Behind the cab | spare wheel on a carrier, exhaust with heat shield, air cleaner with riser and cyclone |
| Bed | planks with steel strips, cross bearers, consoles, drop sides with ribs, hinges and catches, headboard, guards, flaps, lamps, coupling |
| Chassis | channels with cross members, engine from below, gearbox, transfer case, tank with straps, battery box, air tanks, pipes |
| Front axle | live axle on leaf springs, nine leaves each, with clamps, hangers and shackles; steering box, arm and rod to the left swivel, track rod |
| Rear axles | two live axles, each on two coil springs, boxed lower arms and one upper arm |
| Moving | swivels, dampers, shafts with joints, brake hoses, winch drum |
| Wheel | carcass with a rib that guards the rim, size on the side wall, bevelled tread blocks with fine cuts, rim with ring bolts and valve, hub gears, brake drum |
| Inside | painted dash with padded top, two dials that follow engine and speed, six small gauges, screen, radio, switches, knobs of the parking brake, vents, glove box, handset; wheel with grips, column with key; hump with levers, guarded switches and tray; sprung driver's seat, two seats, belts; door cards, overhead console |

The two rear axles have a spring for each wheel because the simulation has. A truck of this kind often has one spring for both axles that
rocks; drawing that would show something the truck does not do.

## Steps of detail

| Step | From | Outside, plan | Outside, calculated | Cab inside, calculated |
|---|---|---|---|---|
| 0 | 0 m | 120,000 | 120,600 | 34,900 (plan 40,000), only within 3 m |
| 1 | 17 m | 40,000 | 38,700 | 4,100, from 3 to 56 m |
| 2 | 56 m | 10,000 | 9,100 | none: the panes are dark and closed |
| 3 | 145 m, to 900 m | none was set | 2,300 | none |

**Calculated**: the code that draws the shapes ran without Unity, hidden triangles were taken out in the same way, and the rest was counted.
For the state before this one that count was within 1 % of what Unity measured. The numbers from Unity are printed by `truckmodel`,
which fails when a step has more than a tenth above the plan. The distances hold for a view of 60 degrees and a detail bias of 1.

- What a step leaves out follows from the size of a point of the picture at its distance: 18, 60 and 155 mm on a screen 1,080 high.
- Thin parts that stand against the sky, such as mirrors, bar and rack, stay one step longer. So do coloured lamps.
- The cab has steps of its own, because its full detail is only worth drawing for an eye inside it.
- The last step has no moving parts and no picture of its own; its shade is in its corners. It adds no memory for textures.

## How it is made

1. `Editor/*.cs` draws flat outlines, bends and joins them. Edges are real bevels with their own normals. The same code makes four
   steps of detail: rounder or coarser arcs, small parts left out.
2. `Bake.cs` throws rays: shade, corners where dirt gathers and lines below ledges where water runs go into one picture for the large
   faces, and into the corners of the mesh for the small ones. Triangles nobody can see are taken out.
3. Colour, metal and smoothness are in the corners of the mesh, so the whole truck is one material; `Grain.cs` makes eight layers of
   fine structure from noise. The signs on dials and tyres are strokes from `Marks.cs`, not a font. The mud is the CC0 texture the game
   already uses.
4. `TruckRig` moves 35 parts after the wheels of the simulation. It only reads. Leaf springs, coils and hoses hang between two parts and
   bend by the weights of their corners.

Everything here is made by our own code: no model, picture, font or drawing from outside.

## What is open

- The files in `Generated` and `Resources` are still those of the version before. They change when the truck is built again in Unity.
- Not seen in Unity yet: leaf springs, steering rod, tyres, cab inside, dust and the grey coat under the paint, the last step. Until a
  picture from Unity was looked at, none of this counts as looking right.
- Not measured on a phone, neither time nor memory.
- The small gauges stand on their stop and the warning lamps are out: the simulation has no values for them. The screen is off.
- The front shackles do not swing, and the anti-roll bars of the simulation are not drawn.
- Dust has one colour everywhere. The game has no public value for the colour of the ground under a wheel.
- Mud is a colour with a slope, not a thickness: it does not build up, crack or drip.
- Lamps do not light the ground. No driver, no moving wipers, no damage.

Build it again: menu **Offroad > Trial > Build the truck prototype**. Show it: **Offroad > Trial > Show the truck prototype when
playing**. Any test runs with it when `+prototype` stands behind its name, such as `vehicle+prototype`.
