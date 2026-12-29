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
| Moving | three live axles, swivels and track rod, lower and upper arms, coil springs, dampers, shafts with joints, brake hoses, winch drum |
| Wheel | carcass with ribs, single tread blocks, rim with ring bolts, hub gears, brake drum |
| Inside | dash, two dials that follow engine and speed, switches, wheel, levers, pedals, three seats, door cards |

## How it is made

1. `Editor/*.cs` draws flat outlines, bends and joins them. Edges are real bevels with their own normals. The same code makes three
   steps of detail: rounder or coarser arcs, small parts left out.
2. `Bake.cs` throws rays: shade, corners where dirt gathers and lines below ledges where water runs go into one picture for the large
   faces, and into the corners of the mesh for the small ones. Triangles nobody can see are taken out.
3. Colour, metal and smoothness are in the corners of the mesh, so the whole truck is one material; `Grain.cs` makes eight layers of
   fine structure from noise. The mud is the CC0 texture the game already uses.
4. `TruckRig` moves 35 parts after the wheels of the simulation. It only reads.

## What is open

- More triangles than planned: about 155,000, 58,000 and 12,000 outside, against 120,000, 40,000 and 10,000. Exact numbers are printed by
  `truckmodel`.
- Not measured on a phone, neither time nor memory.
- Mud is a colour with a slope, not a thickness: it does not build up, crack or drip.
- Lamps do not light the ground. No driver, no moving wipers, no damage.
- Cab inside is a first pass: right places and working dials, but plain surfaces.

Build it again: menu **Offroad > Trial > Build the truck prototype**. Show it: **Offroad > Trial > Show the truck prototype when
playing**. Any test runs with it when `+prototype` stands behind its name, such as `vehicle+prototype`.
