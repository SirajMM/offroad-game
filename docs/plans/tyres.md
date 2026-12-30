# Tyres and axles: A8, A6, A9, A7

**29 December 2026,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). The figures behind it are in [reference data](../reference-data.md).

**A8 is built but switched off,** and since 31 December development builds have a line for it in the settings. The truck drives as before, to the bit. Switching it on changes how the truck brakes, climbs and slides, so it waits for the
owner's yes. A6, A9 and A7 are plans; nothing of them is built.

| Order | Milestone | Why here |
|---|---|---|
| 1 | A8, grip that depends on load | Built, on trial. Small, and every later step needs it |
| 2 | A6, width and side contact | Gives the tyre a footprint |
| 3 | A9, a tyre that bends | Needs the footprint; the soil model A14 needs it in turn |
| 4 | A7, solid axles | Tilts the wheels, which only matters once they have a width |

## A8. Grip that depends on load

**Today:** a wheel with twice the load grips exactly twice as well. Real truck tyres give about 1.77 times.

**Built:** on hard ground, grip = grip of the ground x (load / reference load)^-loss, with the load taken between half and four times the reference.

- **Source:** a [paper with a curve through measurements](https://www.mdpi.com/2076-3417/15/22/12269) of truck tyres on dry concrete gives a loss of 0.179. The measurements
  themselves, Segel and Ervin 1981, were not read. For passenger cars the same paper gives 0.107.
- **Why a power and not a straight line:** the source uses it. With it the force still grows with every newton of load. A straight line with the same slope lets the force
  fall again from 3.3 times the reference load on, and turns negative at 6.6 times.
- **Limits:** between 0.78 and 1.13 times the grip of the ground, whatever the load. The source does not say how far its measurements reach, so half and four times are judgement.
- **Where:** in `TyreModel.LoadFactor`, used by `Step` while driving and by `Standing` for a truck put back from a saved game. No other place works out a grip limit.
- **Soft ground is left out.** The source is about rubber on concrete. On mud, snow, sand, grass and wet earth the soil gives way, and a heavy wheel already pays by
  sinking deeper. How load works there belongs to A14.
- **Values:** `LoadLoss` and `ReferenceLoad` in `TyreConfig`. They are properties, which Unity does not keep, so no truck can have them by accident.
- **Off is off:** besides the tests, 400,000 steps of drivetrain and tyres on changing ground gave the same checksum with the code before and after, tried once.
- **Cost:** no memory. Repeated measuring on a computer gave between nothing and 25 ns for a wheel, at most 0.6 µs in a step of 10 ms. Not measured on a phone.

### What switching it on changes

Printed by the tests without Unity, `LOAD` and `WHATIF`. Loads move between axles and sides as in braking and on slopes; the swing of the springs is left out.

The source does not say at which load the grip in our [list of grounds](../game.md#compared-with-real-trucks) counts. That choice matters more than the loss itself, so there are two:

- **20.3 kN,** a wheel of the loaded truck, whose stops and climbs were compared with published figures. This is what is proposed.
- **10.1 kN,** half of it. Asphalt then gives 0.75 under the loaded truck, the same as in the source, but every hard road becomes more slippery than today.

| | Off | On, 20.3 kN | On, 10.1 kN |
|---|---|---|---|
| Stops from 60 km/h, asphalt, 12.4 t | 22.3 m | 21.7 m, -2.6 % | 23.1 m, +3.6 % |
| Stops from 50 km/h, gravel, 12.4 t | 17.2 m | 16.9 m, -1.8 % | 19.0 m, +10.5 % |
| Steepest climb, asphalt, 12.4 t | 81 % | 82 %, +1.2 % | 73 %, -9.9 % |
| Steepest climb, gravel, 12.4 t | 62 % | 63 %, +1.6 % | 56 %, -9.7 % |
| Side slope, asphalt, 12.4 t | tips at 36.7 degrees | tips at 36.7 | slides at 35.0, -4.7 % |
| Side slope, gravel, 12.4 t | slides at 33.1 degrees | slides at 31.5, -4.7 % | slides at 29.1, -11.9 % |
| Stops from 60 km/h, asphalt, 9.5 t | 21.6 m | 20.7 m, -4.2 % | 21.6 m, -0.2 % |
| Stops from 50 km/h, gravel, 9.5 t | 16.6 m | 16.4 m, -1.5 % | 18.3 m, +9.9 % |
| Steepest climb, asphalt, 9.5 t | 81 % | 88 %, +8.6 % | 78 %, -3.7 % |
| Steepest climb, gravel, 9.5 t | 62 % | 67 %, +8.1 % | 59 %, -4.8 % |
| Side slope, asphalt, 9.5 t | slides at 40.4 degrees | slides at 40.0, -1.0 % | slides at 36.9, -8.6 % |
| Side slope, gravel, 9.5 t | slides at 33.1 degrees | slides at 33.1, 0.0 % | slides at 30.3, -8.4 % |
| Two axles of 40 kN, most force | 68.0 kN | 68.2 kN, +0.2 % | 60.2 kN, -11.5 % |
| 10 kN moved to the other axle | 68.0 kN | 67.8 kN, -0.2 % | 59.9 kN, -11.9 % |
| 20 kN moved | 68.0 kN | 66.8 kN, -1.8 % | 59.0 kN, -13.2 % |
| 40 kN moved, one axle in the air | 68.0 kN | 60.2 kN, -11.5 % | 53.2 kN, -21.8 % |

- **Why it stops shorter with 20.3 kN:** the front wheels press hard but do not lock; their brakes end at 16 kN, below their grip. The rear wheels are light
  and locked, and a light wheel gains grip. With brakes of 25,000 N m, tried once,
  all wheels lock and it stops later: 19.0 m instead of 18.7. Whether 9000 N m is right for the front brake has no source.
- **What a player notices:** a truck leaning on two or three wheels, or standing across a slope, lets go earlier. The empty truck climbs better than the loaded one, which it
  does not today.
- **Not checked:** the long driving tests in Unity were not run with it on, only calculations without Unity and the short stops below.

### Tests

The curve against the source; never more grip per kilo with more load, never less force; bounded; 50,000 random wheels the same to the bit when off; the limit kept with slip along
and sideways at once; a parked truck put back holds with the same force; soft ground untouched; impossible values refused; no garbage.

### On trial in development builds

Settings, LOADS, Tyre grip. It sets the loss of 0.179 and the reference load of 20.3 kN for the truck, whatever tyres it has, and for the trailer (`GripByLoad`), at once and before a saved game is given back.
Off is the usual, and takes both away again.

Tried in Unity on gravel (test `trials`), from 30 km/h: the empty truck stops in 6.23 instead of 6.27 m, with 3.2 t in 6.39 instead of 6.28. The way it goes for the loaded one is not the way of the table above
(shorter from 50 km/h), the size is alike; the table leaves out the swing of the springs. Not driven with it on: slopes, jobs, a phone.

### To switch it on for everybody

1. The owner agrees to the loss, the reference load and the table above.
2. The two properties become fields; the asset and `heavy-6x6.values.txt` follow. The state of `tyre.grip-at-double-load` changes to inside.
3. All driving tests in Unity, new reference for the scripted drive, a drive on the phone by the owner.

## Slipping along and sideways at once

Checked, not rebuilt. The tread is stretched along and across, and one limit holds for both together: a friction circle.

| | Today | Literature |
|---|---|---|
| Braking takes away side grip | Yes, tested | Right |
| A sliding tyre pushes straight against its sliding | Yes, tested | Right as long as grip is the same both ways |
| Works standing still | Yes | A strength of this kind of model |
| Different peak along and across | No, the same | A friction ellipse, used for truck tyres by [Xu and Guo](https://saemobilus.sae.org/content/2012-01-1924/) (summary read). By how much for a truck tyre: not found |
| Different stiffness along and across | No, the same | The same summary: it turns the direction of the force |
| Stiffness that grows with load | No | [Read](https://www.mdpi.com/2227-7390/11/11/2462/htm) as a trend; no figures. Our tyre is too soft in both directions, see [reference data](../reference-data.md#tyres) |
| Turning moment that straightens the wheel | No | Judgement: matters for the feel of steering, little for off-road |

**Proposed:** stiffness that grows with load comes with A9, because it follows from the footprint. A different peak along and across waits for figures of an off-road tyre.

## A6. Width and side contact

- **Today:** five rays in one line under the middle of the wheel. The 0.4 m of width count only for the rut it leaves. A stone under the edge is missed; a side wall never touches.
- **Change:** three lines of rays, at both edges and in the middle. The wheel stands on what it touches first, and the place of the contact moves to that side. A wheel pressed sideways against a
  rock or the wall of a rut is pushed back and rubs there.
- **Formula:** contact point = middle of the lines weighted by how far each is pressed in; side push = stiffness of the side wall x depth. Both judgement until a source is found.
- **Cost:** 90 rays in a step instead of 30. What a ray costs is not known; it is measured on the phone first, and if too dear, one call does all rays together.
- **Tests:** level ground the same as today; a kerb under one edge lifts the wheel by what geometry says; the push of a wall never pulls; standing on an edge does not shake.
- **The owner agrees to:** the truck feels stones that it rolls over today without noticing, and can hang on the wall of a rut.

## A9. Tyres that bend

- **Today:** the wheel is stiff. Pressure changes rolling, sinking and grip through set shares (`Softness`), not through a footprint.
- **Change:** the tyre is a spring between axle and ground. From load and pressure follow how flat it gets, and from that length and area of the footprint. Stiffness of the tread, relaxation length
  and pressure on the soil follow from the footprint.
- **Formula:** flattening = load / stiffness. Stiffness against pressure is close to a straight line: 706, 1139 and 1506 N/mm at 4.3, 8.5 and 12.8 bar for a [315/80 R22.5](https://www.mdpi.com/2227-7390/11/11/2462/htm),
  the middle one measured at 1128. Continued to our 3.2 and 1.0 bar, which is judgement and another tyre: about 600 and 400 N/mm, so the loaded wheel would give way by 3 and 5 cm. Area = load /
  (pressure + a share for the carcass), judgement.
- **Cost:** a few multiplications for each wheel. A stiff spring in series with the suspension may need more substeps, which must be shown not to be the case.
- **Tests:** flattening and footprint against the source; at road pressure on a road close to today; no shaking at rest at any pressure; lower pressure sinks less without `Softness`.
- **The owner agrees to:** the truck sits lower and rides softer; low pressure becomes a real choice with a price; `Softness` goes.

## A7. Solid axles

- **Today:** each wheel moves up and down by itself, tied to its neighbour only by the anti-roll bar. A real truck of this kind has beams: one wheel up pushes the other down and tilts both.
- **Change:** each axle becomes a beam with a mass, a height and a tilt, on two springs, with a point around which it rolls. The wheels tilt with it and the differential hangs in the middle, where it can touch
  the ground.
- **Formula:** two equations for each axle, for its height (mass x acceleration = tyre forces - spring forces - weight) and its tilt (the same with moments). Textbook mechanics; no source read yet, and
  weight and height of a real axle are missing in the reference data.
- **Cost:** six more numbers to step. The mass of the beam between two springs is the hard part for a step of 10 ms: it is stepped with the substeps of the drivetrain, or without a mass if that does not hold.
- **Tests:** one wheel lifted lowers the other by what geometry says; twist of the frame against published figures for such trucks; tilt table and springs again, because both will change; energy never grows.
- **The owner agrees to:** the largest change of how the truck feels off-road; new values for springs and anti-roll bar; the look of the axles follows (workstream C); an older saved game stands on beams that start
  level.
