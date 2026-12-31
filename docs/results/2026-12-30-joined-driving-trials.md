# Trailer, cargo, cable and water in one state, 30 December 2026

Local test branch `trial/progress-2026-12-30-b`, made from the state of [the round before](2026-12-30-joined-round.md). It is never merged. New in it: the trailer, cargo
that slides, the cable that lies against trunks, water. All are switched off; water is in no map, only tests have some. **Nothing of this was measured on a phone.**

## What clashed, and what was done

| Found | Done |
|---|---|
| The trailer ran over the ruts on the land as if they were not there | Truck and trailer use one code for wheel and ground, `WheelContact`. The trailer drops into ruts and leaves its own |
| A bent cable was straight after a restart | The trunks it lies against are saved. In a file from before the list is empty; a way that makes no sense switches the winch off |
| Water lifted the truck and went through the trailer | `InWater` pushes both with the same code |
| The pull of the winch fluttered, on a straight cable too | In the game as it is, not new: [figures](../plans/winch-path.md#the-pull-of-todays-winch-flutters). The cure is on with the bent cable only |
| After a restart the truck could stand with an older trailer: each had its own file, written at its own times. Found as a test that passed once and failed once; the trailer on the disk was 15 m away | First both were written in the same moment (test app 16, `a88dd7d`). That still leaves two files: stopped between them, they do not fit. So the trailer now is part of the progress file (branch `fix/trailer-one-save`, not in that app) |
| Truck setup, trailer and cargo each worked out the balance | One place, with cargo and without the wheels where the axles are bodies of their own |

## Together, in Unity

23.2 t: truck, a stone of 4.6 t that can slide, trailer.

| What | Result |
|---|---|
| Weight on the wheels | 100.0 %; 99.5 % on solid axles and new tyres |
| Load on the hook, against what follows from how the trailer stands | 7,171 against 7,175 N |
| Winched 9.5 m along a cable round a post | Up to 53 kN; in the step where it touches, the pull changes by 7 N and the length by 0.0 mm |
| Full stop from 30 km/h | 6.3 m, in line, hook within 0 mm, the stone slid 0.63 m to the front board |
| Standing in 0.76 m of water | Truck lifted by 1,575 kg, trailer by 1,049 kg; with the wheels that makes the whole weight within 1 % |
| Saved and loaded with trailer, slid stone and bent cable | Back to 0.000 mm |
| A delivery through the pages with every trial switched on | Paid. The trailer stood at the depot and was not towed: no job uses one |

## Tests on the computer

Without Unity all pass. In Unity these 28 groups pass: `vehicle` (`d65aef70`, the same drive as before), `borders`, `scene`, `drive`, `winch`, `real`, `beams`, `tyres`, `tracks`, `axles-drive`, `winch-path`, `ford`,
`water`, `joined`, `ruts-joined`, `axles-joined`, `giving-joined`, `interface`, `interface-trailer`, `interface-whole`, `save-stand`, `save-winch`, `save-load`, `save-restarts`,
`save-bent`, `save-joined`, `trailer`, `loose`. Not run again here: the routes, the other jobs, soil, cameras, daylight and sound; nothing of them was changed since the round before.

- **Not steady:** on a busy computer the headless test that compares the cost of the sounds fails now and then (79 % of the engine when quiet, 102 % when busy). It measures time.
- **Hung once** before a test had begun, reason not known; the group passed when run again.

## Test app 16 on the virtual phone

Built from `a88dd7d`, 72 MB. It starts from the progress of test app 15, at the same place, with tyres, ruts, truck, forest, trailer, sliding cargo and bent cable switched on: no error. The six
pages of the settings fit. `vehicle`, `trailer`, `loose`, `winch-path`, `joined`, `save-joined`, `save-bent` and `interface-trailer` pass. The virtual phone says nothing about speed.

## The trailer in the progress file

Branch `fix/trailer-one-save`, after that app. Without Unity a save is cut off at each of its 866 lengths: 865 times truck and trailer are those of the save before, once those of the new one, never mixed.
In Unity the same with a truck that let its trailer go and drove on: half written, written but not yet in its place, between two moves, damaged afterwards. Each time both are of one moment, and nothing jumps.

On the computer with this change `save-joined`, `save-stand`, `save-restarts`, `save-load`, `save-job`, `save-files`, `interface-trailer`, `interface-whole`, `vehicle` (`d65aef70`), `borders` and `joined` pass.
Test app 17, built from `6050061`, starts from the progress of app 16 without an error; on the virtual phone `vehicle` (the same drive as before there), `save-joined`, `save-restarts`, `interface-trailer` and
`interface-whole` pass. Test app 16 should not be used: it still has the two files.
