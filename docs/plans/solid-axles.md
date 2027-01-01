# Solid axles, in the game and switched off

**30 December 2026,** workstream A. Milestone A7 of the [roadmap](../roadmap.md#a-simulation-engine), first step. It stands on the [tyres that give way](tyre-contact.md) and works only
together with them. **Switched off:** driving stays as it is until the owner has tried it and said yes. The reasons and the trial are on the branch `trial/wheels-and-axles`.

## What changes when it is on

| | Tyres that give way | On solid axles |
|---|---|---|
| Left and right wheel | Each moves alone, 400 kg | One beam of 800 kg with both wheels |
| A wheel on a stone | Goes straight up | Lifts its side of the axle; both wheels lean with it, and so does the tread |
| Springs | Above the wheels | 1.0 m apart, as on real trucks |
| Against leaning | Springs far out, anti-roll bar | Springs far in, and a bar that makes up for it: together **as stiff as before** |
| Push from the side | On each wheel | At the height of the axle; what it turns goes through springs and bar |

As stiff as before is on purpose: only one thing changes at a time, and the truck tips and leans as it did. Softer bars, with which the axles twist more, are the next choice, and the owner's.

## The switch

`TruckController.SolidAxles`, a property that Unity does not store, `false` in every build. Tests set it with `axles-` before the name of a part. In development builds it is the third choice
under Settings, Picture, Tyres. Changing it sets the wheels down anew where the truck stands. No saved game and no asset knows about it.

## How it is built

`SolidAxle` in Core has two ways to move: along the springs, and leaning. `AxleBeam` holds its values, `AxleRest` finds where it stands still. `TruckController.Axles` asks the ground for
both wheels, hands the forces to the axle and what springs and bar take to the body. One step of 10 ms, not cut into parts:

1. The axle moves by its own speeds, against the body, and stops at the ends of its travel.
2. Both wheels feel the ground where they are now, leaning as the axle leans.
3. Springs and dampers press at their places, drivetrain and tread as before.
4. What the ground does along the springs, and what turns the axle, moves the axle. The rest goes to the body at once.

All dampers of an axle work with the speed after the step. With the speed before it, the hardest setup a player can choose swings up. Since 31 December that is so for the dampers of the springs too, not only for the one of the bar: with it alone an
empty truck trembled by 1 to 2 mm from steps of 9.5 ms on. Now steps of up to 22 ms are calm with every setup, empty and loaded ([how it was found](rear-axles.md#against-calculation-without-unity)).

## Values

| Value | | Where from |
|---|---|---|
| Axle with its wheels | 800 kg | Judgement, two times the 400 kg of the tyre step |
| Against turning along the truck | 550 kg m² | Judgement |
| Between the springs | 1.0 m | Judgement |
| Most lean against the frame | 15 degrees | Judgement |
| Bar | What is missing to the stiffness of today | Calculated for every setup |

## Known to be simplified

- The axle cannot shift sideways or turn round its own length: rods hold it on the frame. Engine and brakes turn the frame, not the axle.
- Springs of both rear axles do not share their load, as they do on many trucks of this kind. That is the [second step](rear-axles.md), on trial as well and a choice of its own.
- The differential cannot touch the ground yet, and the axles are not drawn as beams. The look belongs to workstream C.
- Angles count as small: at 15 degrees a hub is 3 cm further in than drawn.

## Results on a computer

Off, the scripted drive keeps its checksum. On, with the tests of the game, 30 December 2026:

| | Tyres that give way | On solid axles |
|---|---|---|
| Tips on a tilt table, 7 logs / empty | 36 / 41 degrees | 37 / 42 degrees |
| Stops from 50 km/h on gravel | 17.7 m | 17.8 m |
| Turning circle at the outer front wheel | 10.8 m | 10.8 m |
| Weight on the wheels, empty / 9,500 kg | 93.3 of 93.2 kN / 187.1 of 186.4 kN | 93.3 / 187.0 kN |
| One wheel on a block of 4 cm: load on that wheel, body leans (31 December) | 21.6 kN, 0.0 degrees | 21.8 kN, 0.0 degrees |
| The same with 25 cm (31 December) | 37.4 kN, 2.2 degrees | 36.5 kN, 2.1 degrees |
| That wheel stands square to the line between both hubs | 2.1 degrees off | Yes |
| At rest on logs, rocks and bumps | 24 of 24 places | 23; at one, on the edge of a ramp at 48 degrees, it tips over |
| Ten restarts on rocks | 0.0 cm | 0.0 cm |
| A physics step, on gravel / over bumps, in the editor | 135 to 194 / 174 to 233 µs | 137 to 140 / 178 to 183 µs |

**What the repaired dampers changed** (part `beams`, 31 December, commits ba1c8ab and ee59794): with one wheel on 4 cm the six wheels are now within 0.2 kN of the wheels that move alone, before within 0.6; with 25 cm within 1.0, before 1.0. Weight on the
wheels, the 24 places on logs, rocks and bumps and the tilt table are the same (42 degrees empty). The older figures for 25 cm, 32.1 and 30.4 kN, were no longer true before that either.

**The tilt table** failed until 31 December: 42.0 degrees empty instead of 40.4, with cargo 1.1 to 1.4 later than worked out. Mostly the calculation was the wrong one: it knew neither axles whose weight stays beside the ground nor tyres that give. A
[calculation of its own](../results/2026-12-31-computer-weight-and-tipping.md#on-solid-axles) says 41.2, and one fault of the contact on slopes was found with it. Now the game is within 0.4 degrees of it, alone 41.6 and as a pair 41.7 against 41.3. The limit of 1.5 degrees is the same.

Against calculation, without Unity: the truck at rest as nine equations say (off by less than 1 N of 20,300), swings of 7.16 and 9.63 Hz (1.6 % off at 10 ms), no energy won in a minute,
2,000 throws against the ends of the travel without a millimetre too far.

Faults found by these tests and repaired, each with a test that stays:

- The damper of the bar swung up with the hardest setup.
- A stone ahead of the hub turns the axle round its own length. That did not come to the frame.
- Driving and standing worked out differently what comes to the body, by 0.04 g on rocks. The game then thought a saved truck could not stand, and set it down 2 cm away.

**Not measured:** a phone. The tyres alone cost it 0.08 to 0.09 ms a step more than the wheels of today; the axles add no more questions to the ground, and in the editor cost the same.

**Way back:** switch off, or take the branch out again.
