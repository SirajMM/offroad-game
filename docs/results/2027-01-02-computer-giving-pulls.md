# Tyres that give way: what a pull across the springs does

2 January 2027, computer, **without Unity**. On trial, switched off for players. It cures [D61](../technical-debt.md). What the game says is [at the end](#run-in-the-game).

## Cable

Unity's body is heavier and harder to turn than what the springs carry, so what acts on it has to turn it by as much more. For a pull from outside that was done only for the part along the springs; for the part across them it is now done too (`GivingBody.Pulls`, for the winch on truck and trailer and for the trailer's hook alike).

Seen from the side, standing, a steady pull at the hook. What the wheels give against nodding, from their loads, has to be what the pull asks for, from its size, place and direction alone. In kN m:

| Pull | Direction | Asked for | Before | Now |
|---|---|---|---|---|
| Empty truck, 40 kN | level | 54.8 | 52.3 | 54.8 |
| | 30 degrees up | -22.5 | -24.6 | -22.5 |
| | 30 degrees down | 118.4 | 116.3 | 118.4 |
| Truck with 4.6 t, 40 kN | level | 55.4 | 55.7 | 55.4 |
| Empty trailer, 15 kN | level | 9.8 | 10.5 | 9.8 |
| Trailer with 4.5 t, 15 kN | level | 6.3 | 7.5 | 6.3 |

Before the [middle was put right](2027-01-02-computer-giving-body.md) the level cable gave 46 of 55 on the empty truck. Since then the winch sits about as high as Unity's middle and little was left of the error there; a pull from another height still had it.

## Hook

A trailer without its small wheel hangs on a hook that stands still, brakes open, on a road that goes down behind it. What the joint gives and what the wheels carry has to hold it; what is left over nods it in the calculation, and in truth would not be there.

| Trailer | Pull ahead | Left over before | Now | Joint up before | Now |
|---|---|---|---|---|---|
| Empty | 15.6 kN | 0.70 kN m | 0.00 | 2.94 kN | 2.79 kN |
| With 4.5 t | 31.0 kN | 2.87 kN m | 0.00 | 3.69 kN | 3.06 kN |

What the joint did is known one step late, as before. That stays calm: in 400 ways for truck and trailer to stand to each other, in no step is more than 0.36 of what was wrong left over from the step before, and it never goes past. Worked out with the joint as something that gives whatever keeps both ends together. That Unity's joint does so is assumed; the real one was not asked.

## The side view itself

It pushed along the springs at the hub, since 2 January. That left up to 2 kN m over, at any pull. The ground pushes where the tyre touches, straight below the hub, and the rods of the axle hold that against the body. With it the figures above come out to 0.01 kN m. The truck in the game does it so; the trailer did not:

## What was wrong under the trailer

In the game the trailer's wheels got what the ground pushes along the springs in the line of the hub, and what it pushes across them where the tyre touches. With the nose 7 degrees above the road, as the full trailer stands on a slope with its rocker at the stop, both places are about 7 cm apart, and a part of what pushes the nose down again was
missing. Truck, solid axles and rear pair had it right but for the wheel's own weight ([D65](../technical-debt.md)). `TrailerController.PushGiving`, a commit of its own.

The trailer parked on a road of 20 degrees, brakes closed, nose up the hill, seen from the side with its rocker and its small wheel (`dotnet run -c Release -- giving-nod`). It leans back until the rocker is at its stop and nods there:

| Trailer with 4.5 t | Nose above the road | Nods from 1 to 4 s | 4 to 7 s | 7 to 10 s | Frame at 7 s from where it was at 4 s |
|---|---|---|---|---|---|
| One middle, as on `399212a` | 7.1 degrees | 12.2 degrees | 7.1 | 3.8 | 4.07 cm |
| Two weights, as on `3ad2476` | 7.1 | 11.6 | 5.9 | 3.0 | 0.55 |
| **Two weights, pushed where the tyre touches** | 6.3 | 8.4 | 4.5 | 2.3 | 1.48 |
| The same with a tenth of the step | 6.3 | 8.3 | 4.5 | 2.4 | 1.48 |

- **The moved middle does not feed the nodding.** With it the trailer nods no more than without, in every stretch of time, and a tenth of the step gives the same.
- **Why the game seemed to say otherwise:** it compares where the frame is at two moments. With a nod of 2.0 to 2.2 s that depends on where in its nod the trailer is at those two moments. In the slice the same change of the middle turned 4.1 into 0.6 cm, in the game 1.1 into 3.0.
- **It nods on for long because little stops it:** 0.07 of critical damping full, 0.09 empty, by the spring and damper the trailer has. That is the same with any step. Whether the trailer should have harder dampers is a question of its values, not of this.
- The slice has the brakes as a stiff spring on firm ground, not the grip of gravel. Centimetres from it are not those of the game.

## Run in the game

In the editor, by the coordinator of the work. `aa44850` has the pulls and the trailer's tread, `864bb9a` also the [sinking of the axles](../technical-debt.md) (D57).

| Part | On | Result |
|---|---|---|
| `giving-trailer`, `giving-winch`, `giving-winch-path`; on today's tyres `winch`, `recover-trailer` | `864bb9a` | passed |
| `giving-`, `axles-`, `pair-recover-trailer` | `d647f23` | fail in the full trailer on 20 degrees only: 2.3, 2.3 and 2.2 cm in 4 s, limit 2. The free fall is right, [the check was not](2027-01-02-computer-giving-body.md#what-it-was) |

The full trailer on 20 degrees, wheels that move alone, cm in 4 s:

| | `3ad2476` | `aa44850` |
|---|---|---|
| **After the winch let go, limit 2** | **3.1** | **2.3** |
| Before it was hooked | 3.0 | 1.6 |
| With a loose cable | 2.3 | 1.2 |
| Rear wheel | 1.23 | 0.42 |

It is better and still too much. The limit stays; the dampers are [question 114](../plans/open-decisions.md).

**Again on `384dac9`,** which also has what came after: the truck [held in its place](2027-01-01-computer-quick-rest.md#two-stands-of-one-save) while it is set down, and [the saved pull](#the-pull-that-is-saved) below. `giving-`, `axles-` and `pair-recover-trailer` **fail**, in this one check and no other: 2.3, 2.3 and 2.2 cm in 4 s, limit 2. The free
fall passes in all three. So nothing got better or worse there, and [question 114](../plans/open-decisions.md#114-how-hard-the-trailers-dampers-are) is still open.

**Today's trailer is untouched.** Part `trailer` with every step written down, `a691fd7` against `3ad2476`: 35,326 steps of 68 values, the same to the bit in runs that print the same number, `ea9759c3`. Other runs print another number, on old and new code alike; that is the check's doing ([D60](../technical-debt.md)). The commits after `3ad2476` were not compared that way.

## The pull that is saved

2 January 2027. The file of a saved game holds what the trailer's hook does to the truck, so that the truck can stand as it did. When the tyres were changed in the pause menu with the trailer hooked, and the game was saved there, the file got a wrong pull: time stands still, no step follows, and nobody knows yet what the hook carries on the new tyres.
Found by reading the code. The file now keeps what the hook carried before the change.

`save-towed` changes the tyres there and back while time stands still, saves and reads the file, once when only the truck has changed and once when its trailer has followed. Trailer with 2.9 t of logs on its hook at the depot, limit 1 N. How far the pull in the file is off:

| | Pull before | Truck changed first | Trailer too | Truck changed back | Trailer too |
|---|---|---|---|---|---|
| `save-towed`, old code | 5,299 N | 0.0 N | **6,786.9** | **6,786.9** | **6,786.9** |
| `save-towed`, `384dac9` | 5,299 N | 0.0 | 0.0 | 0.0 | 0.0 |
| `giving-save-towed`, old code | 7,021 N | **1,773.7** | **4,923.4** | **4,923.4** | **4,923.4** |
| `giving-save-towed`, `384dac9` | 7,021 N | 0.0 | 0.0 | 0.0 | 0.0 |

"Old code" is the code before the cure with only the new check added. Both parts fail there in this check alone, and pass on `384dac9`.

- **From the code:** once the trailer had changed, the file got the pull the game was last loaded with, or none, which is why it can be off by more than the whole pull. The 1,773.7 N come from the moment between truck and trailer: the truck's part was worked out with its new weight along the springs.
- The pull is also forgotten when the trailer is let go or its tyres are changed, so that one hooked up again before the next step does not begin with the old one. Read from the code; no check of its own.

**What else ran on `384dac9`,** in the editor on the computer, each once. Passed:

| | Parts |
|---|---|
| The numbers of the drives, all five [as agreed or asked for](../plans/open-decisions.md#111-new-agreed-numbers-for-the-trial-tyres) | `vehicle` `d65aef70`, `trailer` `283afa86`, `giving-vehicle` `ebc4ac59`, `axles-vehicle` `7ad79ec8`, `pair-vehicle` `37dad99e` |
| Trailer | `trailer-wheels`, `trailer-switch`, `giving-trailer-switch`, `giving-jockey-wheel` |
| Saved games | `save-parked`, `giving-save-parked`, `save-left`, `giving-save-left`, `save-bent`, `save-joined`, `save-tyres`, `giving-save-tyres` |

What sets the truck down is on [its own page](2027-01-01-computer-quick-rest.md#the-last-try), and every part that ran on this code is in [the full tests](2027-01-02-computer-full-tests.txt); `hearing` [on another](2027-01-01-computer-echo-check.md#each-direction-by-itself). Nothing on a phone.
