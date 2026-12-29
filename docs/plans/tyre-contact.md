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
agrees. Only tests and development builds may set it. Changing it sets the wheels down anew where the truck stands.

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

1. The body has moved: the wheel moves by its own speed, against the body.
2. Contact: depth, direction, middle of the load, walls. In mud the wheel is asked for as much deeper as it has sunk, as today.
3. Load = tread stiffness x volume + damping. Spring, damper and anti-roll bar as today, from the travel of the wheel.
4. Tread, engine and brakes as today (`TyreModel`, `Powertrain`), with this load.
5. What the ground pushes along the axis of the spring goes to the wheel, the rest straight to the body. The spring pushes the body. At the ends of the travel the wheel hands its push on.

## Values

| Value | | Where from |
|---|---|---|
| Tyre, up and down | 600 kN/m at the usual load | Continued from a source, `trial/wheels-and-axles` |
| Wheel with half an axle | 400 kg | Judgement |
| Damping of the tyre | 3 kN s/m | Judgement |
| Side of the tyre against a wall | 300 kN/m, 5 kN s/m | Judgement |

## Known to be simplified

- The body keeps the weight of the whole truck, also up and down, so it bounces a little slower than it should. Right would be the body without its wheels; that comes with the axles.
- The wheel rolls with its full radius, although it is pressed in by about 3 cm.
- Stones smaller than the distance between the points can be missed.
- Tyre pressure does not change the stiffness yet.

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

**Way back:** switch off, or take the branch out again; no saved game and no asset knows about it.
