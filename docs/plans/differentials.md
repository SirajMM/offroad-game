# Differentials and transfer case as data: A11

**On trial, switched off.** 31 December 2026, for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). No truck has other differentials; the asset is unchanged.

## What the truck has today

From the code: every differential is open and gives each driven wheel the same torque. The driver's lock makes all of them rigid. All-wheel drive ties all three axles together, also the two at the back; without it the front
axle gets nothing.

## What is built

`Core/Driveline.cs`. A truck can have a `DrivelineSpec`: one differential for each axle, one between the axles that are always driven, and one in the transfer case or none.

| Kind | What it does | Values |
|---|---|---|
| Open | Same torque on both sides | None |
| Locked | Same speed on both sides | None |
| Plates (limited slip) | Holds back a difference of torque: spring + share x torque that goes through | `Preload`, `OnDrive`, `OnOverrun` (what the ramps decide, while driving and while the engine brakes) |
| Sensing (torque sensing) | The slower side gets up to so many times the torque of the faster one | `Bias` |

- **Transfer case:** without a middle differential as today. With one the front axle is always driven and gets `FrontShare`; the switch for all-wheel drive locks it.
- **The driver's lock** makes every one of them rigid, unless `NoLock` says that it has none.
- **How it is worked out:** like the clutch. Friction gives the torque that would bring both sides to the same speed within the part of the step, but no more than it can hold. It can stop two sides from turning against
  each other, never turn them the other way. No smaller step is needed.

## Ways compared

| Way | Judgement |
|---|---|
| **Friction limited by what goes through, after the wheels were turned** | **Chosen.** One rule for all kinds, exact in one pass, no new state to save, a standing truck stands |
| Friction as a smooth curve of the difference in speed | Usual in games, but it creeps when standing, and at 100 Hz it trembles or is too soft |
| Unity's joints or articulated bodies | Tied to Unity's solver, not testable in Core, and the wheels are no bodies ([decision 2](../architecture-decisions.md#2-rays-and-one-rigid-body-instead-of-wheelcolliders)) |

## Where the values come from

| Value | Figure | Evidence |
|---|---|---|
| Rule of the bias: high = bias x low, and (1 + share) / (1 - share) | | read: [torque bias](https://en.wikipedia.org/wiki/Torsen), and [half the difference on each side](https://en.wikipedia.org/wiki/Limited-slip_differential); the second form in an excerpt of a [table](https://rennlist.com/forums/attachments/911-turbo-930-forum/272440d1208887297-lsd-versus-torque-biasing-limited-slip-differential.doc) |
| Torque sensing | 3 to 1 | read: the example in the [same article](https://en.wikipedia.org/wiki/Torsen). Excerpt: about 4.5 in a [military light truck](https://flashoffroad.com/features/Torsen/torsen_intheHummer.htm) |
| Plates, share | 40 %, a bias of 2.33 | excerpt: the table above, for cars. No figure for a truck axle was found |
| Plates, spring | 1000 N m at the wheels | **judgement** |
| Plates, engine braking | as while driving | **judgement**; the angles of the ramps may differ |
| Transfer case | 30 % in front, 70 % behind, can be locked | read: [M1083](https://man.fas.org/dod-101/sys/land/m1083.htm), a 6x6 of this class |

## Checked without Unity

`DifferentialTests`, loaded truck, 12.4 t, worked out by hand beside it:

| | Open | Plates | Sensing | Locked |
|---|---|---|---|---|
| Left on ice, right on asphalt, 1 m/s: torque at the ice wheel and the other, N m | 1163, 1163 | 1188, 4439 | 1181, 3543 | 1211, 7144 |
| The other one by hand | 1163 | 4439 | 3543 | the engine's limit |
| Only one driven wheel on the ground: pull, kN | 0.1 | 3.2 (by hand 3.0) | 0.2 | 16.5 |
| Bend of 11 m on asphalt: lost by dragging wheels, N | 1 | 38 | 1 | 3356 |

- All open with the driver's lock drives as today: 0.001 mm/s apart in 40 s of changing pedals and switches.
- The middle differential shares 30 to 70. With the front wheels on ice it pulls 11.9 kN open and 61.6 locked.
- **No energy from nothing:** 100,000 random trucks, speeds and torques; at most 0.0013 J of some 15,000, which is rounding. What wheels turn altogether stays the same.
- **Stable at 100 steps a second:** standing on a slope after a bend each kind moves less than 0.05 mm in 4 s; driving round a bend with one side on snow no force jumps to and fro.

## Driven in Unity

Part `differentials`, 31 December 2026, on a computer, truck with all its logs for practice, low range:

| | Today | Open | Plates | Sensing | Locked |
|---|---|---|---|---|---|
| Cross ruts of 0.5 m, a quarter of the time a wheel in the air, rear drive: way in 15 s | 7.5 m | 7.3 m | 18.0 m | 14.8 m | 18.3 m |
| The same: how much too fast a wheel spins, at most | 5.6 m/s | 5.6 m/s | 0.7 m/s | 3.4 m/s | 0.5 m/s |
| Up 20 %, ice under the left wheels, all-wheel drive: way in 10 s | slides back 5.6 m | slides back 5.4 m | 9.5 m | 0.4 m | 10.5 m |
| Standing on 20 % for 5 s | 0.1 mm | 0.1 mm | 0.1 mm | 0.1 mm | 0.1 mm |

Torque sensing with a bias of 3 only just holds the truck on that ice; it has no spring that works when one side has next to no grip.

A bend on asphalt with the wheels turned fully:

| | Circle | Lost along the wheels |
|---|---|---|
| Today, rear drive | 9.32 m | 23 N |
| Today, all-wheel drive | 9.92 m | 1,593 N |
| Middle differential, always all wheels | 9.26 m | 9 N |
| The same, locked by the switch | 9.92 m | 1,593 N |

## To try it

In the settings of development builds, CONTROLS, Differentials: TODAY, PLATES (every axle, transfer case of today) or SENSING (every axle, with a middle differential). `DrivelineSpec.OnTrial` says what each is. A release does not
read the choice.

## Limits

- Every wheel must have the same inertia, as all have today.
- The friction is the same at rest and while slipping, and does not get hot or wear.
- Found on the way, not changed: while the engine brakes the truck, today's drivetrain takes less from the wheels than it gives to the engine, by its losses of 10 % (D36).

## For the owner to decide

1. Whether trucks get differentials of their own, and which the truck of today should have.
2. Whether they become parts for the garage.
