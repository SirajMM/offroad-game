# A tyre that gives way, in the game and switched off

**29 December 2026,** workstream A. Milestone A6 and the first part of A9 of the [roadmap](../roadmap.md#a-simulation-engine) in one step. The owner agreed to build it on a branch of
its own, **switched off**: driving stays as it is until they have tried it and said yes. The reasons and the figures of the trial are on the branch `trial/wheels-and-axles`.

## What changes when it is on

| | Today | With the new contact |
|---|---|---|
| What touches | The highest of five rays in one line | 5 lines across the tread, 9 points on each round the lower arc |
| Direction of the force | The slope of the one place that was hit; at a step straight up | From every bit of tread that is pressed in, towards the hub |
| The tyre | Stiff | A spring, 600 kN/m on level ground |
| The wheel | Has no weight up and down | A mass between spring and tyre, 400 kg |
| Beside the tyre | Nothing | A wall pushes it aside |

Not in this step: solid axles (A7), pressure on the ground (rest of A9), soil (A14), ruts along the route (D1). Mud sinks and ruts as today.

## The switch

`TruckController.GivingTyres`, a property. Unity does not store properties, so no truck, scene or saved game can have it on by accident; it is `false` in every build until the owner
agrees. Tests set it with `giving-` before the name of a part. In development builds the owner sets it in the settings, Picture, Tyres; it is `TyreTrial` that hands it on, and it is kept
apart from the saved game. Changing it sets the wheels down anew where the truck stands.

**Off has to mean the same to the bit:** the scripted drive keeps its checksum, on the computer and on the phone.

## How it is built

| Part | Where | Does |
|---|---|---|
| `TyreContact` | Core | What the tread touches: from the trial, unchanged in its arithmetic |
| `GivingWheel` | Core | One wheel between spring and tyre: height, speed, forces up, down and to the side |
| `IGround` | Core | The one new border: height of the ground at a place |
| Heights | Runtime | Answers it from the colliders of the game |
| `TruckController` | Runtime | Asks and applies the forces. The old way stays beside it, untouched |

One step of 10 ms, for each wheel:

1. The body has moved. If it nodded or leaned, the springs point another way, and the wheel gets the share of its whole speed that now lies along them. Then it moves by its own speed, against the body.
2. Contact: depth, direction, middle of the load, walls. In mud the wheel is asked for as much deeper as it has sunk, as today.
3. Load = tread stiffness x volume + damping. Spring, damper and anti-roll bar as today, from the travel of the wheel.
4. Tread, engine and brakes as today (`TyreModel`, `Powertrain`), with this load.
5. What the ground pushes along the axis of the spring goes to the wheel, the rest straight to the body. The spring pushes the body. At the ends of the travel the wheel hands its push on.

## Values

| Value | | Where from |
|---|---|---|
| Tyre, up and down | 600 kN/m at the usual load | Continued from a source, `trial/wheels-and-axles` |
| Wheel with half an axle | 400 kg | Judgement |
| The same with less air | 314 + 94 x bar, as a share: 5.2 cm in at 1 bar instead of 3.4 | A straight line through [three published points](tyres.md#a9-tyres-that-bend) of another truck tyre, at most 2.3 % off; below 4.3 bar continued |
| What the body of the tyre carries besides its air | 0.3 bar | Judgement |
| Damping of the tyre | 3 kN s/m | Judgement |
| Side of the tyre against a wall | 300 kN/m, 5 kN s/m | Judgement |

## Known to be simplified

- Unity's body weighs as much as the whole truck, and the wheels move by themselves only along the springs. `GivingBody` puts its middle where it belongs and gives it what acts so that both come out right ([how, and what it cannot do](../results/2027-01-02-computer-giving-body.md)). How hard the body alone is to turn is still
  what Unity works out from its boxes.
- The land is felt as it is drawn, at points 1 m apart. `Land.Height` itself has hidden steps of up to 93 mm in the wheel tracks, where bumps are cut off at mud holes and lay-bys.
- The wheel rolls with its full radius, although it is pressed in by about 3 cm.
- Stones smaller than the distance between the points can be missed.
- Low pressure still changes grip, rolling and sinking by the set shares of today (`Softness`); with [tyres that bend](bending-tyres.md) rolling goes by a measured law. The measured soils on trial ask for the [printed footprint](bending-tyres.md#in-the-soils-on-trial); the ground here does not.

## Cost

About 325 heights in a step instead of 30. As rays into the scene that may be too slow for a phone. So it is measured first; if it is too slow, the land comes from a stored grid and rays are
only used where something lies on it.

## What has to be shown

| | Limit |
|---|---|
| Off: scripted drive | Same checksum |
| On: standing on level ground, loaded and empty | Weight on the wheels = weight of the truck, within 0.5 % |
| On: standing on slope, bumps, rocks, half on a kerb | At rest: nothing moves by more than 1 mm in a second |
| On: all driving, winch, delivery and restart tests | Pass; where a limit is about the old wheel, it is said and not quietly changed |
| On: same drive twice | Same checksum |
| On: saving and going on in the middle | No jump above the limits of today |
| Cost of a step, both ways | Written down for computer and phone |

## Results on a computer

29 December 2026. "Today" are the wheels of the game as they are.

| | Today | Giving way |
|---|---|---|
| Tips on a tilt table, 7 logs / empty | 36 / 40 degrees | 36 / 41 degrees |
| Stops from 50 km/h on gravel | within 14 to 22 m | 17.7 m |
| Turning circle at the outer front wheel | 10.8 m | 10.8 m |
| Weight on the wheels, empty / 9,500 kg | - | 93.3 of 93.2 kN / 187.1 of 186.4 kN |
| At rest on logs, rocks and bumps | - | 24 of 24 places; since 2 January 2027 23, at one it still rocks after 10 s, [as it did before](open-decisions.md#117-how-long-a-truck-may-rock-before-it-stands-still) |
| Ten restarts on rocks | 0.0 cm | 0.0 cm |
| Tyres changed while driving | - | The truck moves by at most 0.5 degrees and 0.14 m/s more than without the change |
| A physics step, on gravel / over bumps, in the editor | 40 to 65 µs / 42 to 67 µs | 135 to 194 µs / 174 to 233 µs |
| The same in mud, most of it for the mud itself | 1.2 to 1.3 ms | 1.4 to 1.5 ms |
| Garbage in a step | None | None |

**On a phone,** Galaxy S23 Ultra, development build, a slow circle on the test field, 8 s each, 320 steps seen: a whole physics step takes 0.87 ms today and 0.95 to 0.96 ms with
the tyres that give way (two runs), 95 % of the steps within 1.24 and 1.21 ms. 60 pictures a second in all runs. Not measured there: mud, logs, a long drive.

Faults found by these tests and repaired, each with a test that stays:

- The weight of the wheels counted twice: the truck tipped only at 50 degrees.
- The contact lay straight below the hub, not on the tread of a leaning wheel: an overturned truck stood up again.
- The tyres let go all at once at a certain lean: an overturned truck slid on and on.
- Other springs from the workshop left the middle of the weight where it was until the next load.
- Set down after a restart, the grip across a rock was left out of the balance: the truck moved 5 cm in ten restarts.

The check of the winch in deep mud now pulls the truck closer first if the tree is out of reach. It stood 10 cm further back than the cable is long. With the wheels of today it runs as before.

## Hits that no ground gave

31 December 2026, `part-roads-peaks`, which now writes every step round the hardest hit into `part-roads-peaks-steps.csv`. Tyres that give way, with 2.9 t, at the end of the second mud hole of the Forest Track:

| Step | Ground lets in | Sunk in | Hub | Tyre pressed in | Load |
|---|---|---|---|---|---|
| before | 30 cm | 22.5 cm | 13.715 m | 5.5 l | 16.7 kN |
| the wheel leaves the mud | 3 cm | 4.9 cm | 13.714 m | 5.5 l | 16.8 kN |
| after | 3 cm | 4.8 cm | 13.715 m | **55.3 l** | **172.7 kN** |

Neither the ground (13.428 m in all three) nor the hub moved, and the damper did nothing (0.03 m/s). Only the sinking changed: more than the new ground allows was cut off at once. Onto hard ground a wheel always climbed out while it rolled; now it does so onto softer ground too, within about its radius.

In the Rock Canyon it was something else: 201 kN for one step while the tyre was pressed in as before, by 5.1 l. The slope to the side was taken from one line of tread to the next, also where the next one hung in the air beside a rock. On a flat top beside a steep side that gave a slope of 10, where a sum over very many
points gives 0.02, and all the force went sideways. Now a line counts no further down than twice as far as the other is pressed in. **Judgement:** nearer would be closer to the dense sum on stones (off by 0.026 to 0.040 instead of 0.045), but would press less on real slopes.

The most on a rear wheel, kN, with 2.9 t / empty, **before and now** (`part-roads-peaks`, commits cb5a5ff and 06b8109):

| | Tyres that give way | Solid axles | As a pair | Today's wheels |
|---|---|---|---|---|
| Forest Track, there | 173 / 127, now 41 / 35 | 181 / 132, now 42 / 36 | 209 / 122, now 37 / 27 | 91 / 74 |
| Forest Track, back | 181 / 138, now 42 / 36 | 181 / 137, now 43 / 36 | 203 / 127, now 39 / 27 | 96 / 75 |
| Rock Canyon, there | 126 / 53, now 43 / 35 | 44 / 53, now 44 / 36 | 38 / 39, now 38 / 32 | 83 / 74 |
| Rock Canyon, back | 54 / 44, now 54 / 44 | 53 / 46, now 53 / 46 | 83 / 201, now 47 / 41 | 77 / 70, then 80 / 70 |

Not looked at again: 4.6 t of stone, which gave up to 285 kN on the Forest Track. The scripted drive with today's wheels is the same to the bit. A truck with these tyres that is saved while it stands with a wheel just past the edge of the mud is set down anew at the start, some centimetres higher (from the code, not tried).

Seen on the way: of 600 places on stones, two let a wheel creep on for more than 15 s, before this as well as after. The test asks 200 of them, and finds none.

**Way back:** switch off, or take the branch out again; no saved game and no asset knows about it.
