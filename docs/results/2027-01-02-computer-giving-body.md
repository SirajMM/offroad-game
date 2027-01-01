# Tyres that give way: one body for two weights

2 January 2027, computer. On trial, switched off for players. It cures what was left of the [free fall](2027-01-02-computer-giving-turn.md) after the wheels heard that the truck turns. The first figures are without Unity; [run in the game](#run-in-the-game) the same day, where one case is still open.

## What was left, and why

Truck and trailer on one cable in free fall: the middle of both has to fall as if there were no cable. In the game it was still off by 3 to 84 mm after 3 s, limit 2, and nearly the same with solid axles and with the rear pair ([figures](2027-01-02-computer-giving-turn.md#run-in-the-game)).

Unity moves one body with one weight and one middle. These wheels need two: along the springs the body goes alone, across them the wheels go with it, 2.4 t of them under the truck, about a metre below its middle. Unity's body had its middle where that of the body alone is, and the whole weight there. **The assumption of 1 January is proven:** with the
wheels' weight where the wheels are, what is left goes to nothing with the length of the step.

| Thrown, turning with 1 rad/s while the springs let go from 15 cm: middle off its way after 1 s | As it was | Now | Half the step | A quarter |
|---|---|---|---|---|
| Truck, empty | 51 mm | 4.6 mm | 2.2 mm | 1.3 mm |
| Truck with 4.5 t | 69 mm | 2.2 mm | 1.1 mm | 0.5 mm |
| Trailer, empty | 57 mm | 6.4 mm | 3.3 mm | 1.7 mm |
| Trailer with 4.5 t | 40 mm | 3.0 mm | 1.6 mm | 0.8 mm |

Solid axles and rear pair: 4.5 and 2.0 to 2.1 mm, and half of that with half the step.

**Truck and trailer on one cable,** the 12 cases of the game, in all three directions: 24 to 155 mm before, **at most 0.55 mm now**, the same for wheels alone, solid axles and rear pair. Without a cable 0.02 mm. With steps of 2.5 and 1 ms it does not get better than 0.1 to 0.4 mm: that is the rounding of the numbers, 50 m from where they begin.

## How it is done

`GivingBody` in Core, `GivingWeight` in the game, the same for truck and trailer. Worked out from the motion of body and wheels, with no new constant but one distance:

- **Unity's middle lies over that of the body, at the height of that of body and wheels together,** 19 to 28 cm lower than before. It goes up and down with the wheels, and keeps its speed. That takes no push at all, so there is nothing to remember and nothing that could kick.
- **The body is harder to turn,** because the wheels go along to the side: nodding 4 to 8 %, turning to the side and leaning as in the table.
- **What acts is given so that both come out right:** along the springs larger, as before; across them as it is, and turning the body by as much more.
- **Before or behind,** the middle of all lies up to 20 cm away from Unity's. What that asks for when the body turns to the side is worked out from the forces of the same step.

| | Nodding, t m² | To the side | Leaning |
|---|---|---|---|
| Truck, empty | 48.2 -> 50.2 | 46.6 -> 67.9 | 7.9 -> 10.1 |
| Truck with 4.6 t | 72.6 -> 75.7 | 72.7 -> 90.6 | 9.2 -> 12.4 |
| Trailer, empty | 13.0 -> 14.0 | 14.2 -> 18.3 | 2.8 -> 3.9 |
| Trailer with 4.5 t | 23.9 -> 25.8 | 27.3 -> 30.5 | 4.5 -> 6.3 |

To the side all pushes of the ground now count as much more as Unity's body is heavier (1.34 for the empty truck), so there it turns 9 % slower, not 46.

**The one distance is judged:** Unity's middle is moved when it is off by more than 0.05 mm, so that a parked truck is left alone.

**At rest nothing changes:** for a truck that stands, old and new way are the same equation. Worked out on paper, not run.

## Run in the game

In the editor, on `3ad2476`, with this cure and not [the next](2027-01-02-computer-giving-pulls.md). Free fall, mm off after 3 s, limit 2; "before" is `399212a`, wheels that move alone:

| | 4.6 t, before | Now: wheels alone | Solid axles | Rear pair | 9.1 t, now: wheels alone | Solid axles | Rear pair |
|---|---|---|---|---|---|---|---|
| without a cable | 0.00 | 0.00 | 0.01 | 0.01 | 0.00 | 0.00 | 0.02 |
| level, turned 0 degrees | 11.22 | 0.01 | 0.01 | 0.02 | 0.01 | 0.04 | 0.01 |
| level, 70 degrees | 2.72 | 0.20 | 0.20 | 0.19 | 0.14 | 0.13 | 0.16 |
| 12 m higher, 0 degrees | 84.16 | 0.44 | 0.34 | 0.35 | 0.28 | 0.29 | 0.26 |
| 12 m lower, 0 degrees | 11.58 | 0.23 | 0.23 | 0.25 | 0.13 | 0.14 | 0.10 |
| **12 m higher, 70 degrees** | 25.35 | **3.71** | **6.20** | **3.60** | 1.46 | **4.17** | **3.36** |
| 12 m lower, 70 degrees | 12.81 | 0.03 | 0.04 | 0.04 | 0.15 | 0.14 | 0.15 |

The assumption holds, and 13 of 14 cases are within the limit on wheels that move alone, 12 of 14 on solid axles and with the rear pair. **One case was not right,** and the search for it took several runs; [what it was](#what-it-was) comes below. Without Unity it gives at most 0.5 mm. What was tried there, in the slice, each alone:

| Tried | 4.6 t, 12 m higher and 70 degrees | 9.1 t |
|---|---|---|
| As it is | 0.16 mm | 0.20 mm |
| With the twist of a body that turns round two axes at once | 0.53 | 0.80 |
| 50 m to the side and 80 m higher, for the rounding | 0.05 | 0.23 |
| The same, and half a second of fall before the cable pulls, springs pressed as on the ground | 0.18 | 0.14 |
| Rocker of the trailer in the middle | 0.26 | 0.26 |

So it is none of these. The twist would also show 12 m lower, and there the game gives 0.03. Unity's limit on turning, 50 rad/s, is far away: nothing turns faster than 0.4. The truck hardly turns in this case, 0.03 rad/s, and does not lean; the trailer turns with about 0.17 nodding and 0.17 to 0.2 to the side. But 12 m lower
it does the same with its nose the other way.

On `aa44850`, with the [pulls](2027-01-02-computer-giving-pulls.md) put right as well, the case is 3.11 and 1.52 mm off and all others at most 0.32. The line of it, 4.6 t:

- **The error goes straight up and grows evenly,** 1.0 mm in a second, from the first quarter of a second on and also while the cable is loose. So it is a speed it has, and no force that goes on. Nothing was touched, no wheel felt ground.
- **The slice follows the game closely:** the cable has pulled 639 N s after a quarter of a second, in the game 644; 712 and 717 after 1.75 s, 922 and 931 at the end. The trailer turns the same to 0.005 rad/s. Only the truck leans the other way, 0.003 rad/s in the slice and -0.004 in the game, and the slice ends 0.15 mm off.
- **It is not a wheel at its stop, as far as the slice can say.** The front wheels of the truck do come to their lower stop at the end of the first pull; that jolts its nose and is most likely what makes the pull go up and down by 144 N. But body and wheels together keep their momentum there: 40 falls from uneven springs on each kind of axle, at most 0.28 N s off in any step, which is rounding (`GivingBodyTests`).
- Nor is it the order in which the game moves the middle and pushes, nor the 0.05 mm below which the middle is left where it is: with both as in the game the slice gives 0.15 mm.

**What is left is between our code in the game and Unity.** The part now counts the momentum of truck and trailer in each step (`FallTrace`) and says in which step something came on top, what the wheels did, and whether Unity moved the body by what it was given.

**What its first run says, on `7f706c2`:** the same 3.11 mm, and **nothing came on top while the cable pulled.** In no step truck or trailer got more than 1 N s out of nothing; over all 3 s it is -4.7 N s for the truck and 3.7 for the trailer, and Unity moved both by what it was given to 0.6 N s. So the speed was there
before the cable was. The error is not in the winch, nor in what the pull does to body and wheels.

| 12 m higher, 70 degrees, mm | `3ad2476` | `aa44850` | `864bb9a` | `7f706c2` |
|---|---|---|---|---|
| Wheels alone, 4.6 t and 9.1 t | 3.71, 1.46 | 3.11, 1.52 | | 3.11, 1.52 |
| Solid axles | 6.20, 4.17 | | 0.33, 1.37 | 0.33, 1.37 |
| Rear pair | 3.60, 3.36 | | 4.76, 2.12 | |

### What it was

**It was the check, and the truck had been hit.** The trailer of the case before came down from its fall on the truck while that one settled for the next case. The check then lifted the truck and set Unity's body to rest, but not the truck's wheels, which have a speed of their own. So body and wheels began with that momentum, and the check counted
as if they began with none.

Run on `d647f23`, where the check counts with what the wheels have when the truck is lifted. Only the two cases 12 m higher and 70 degrees, on each kind of axle, were hit, and only there the wheels had any:

| 12 m higher, 70 degrees | The wheels had | Counted from rest | **Counted with it** |
|---|---|---|---|
| Wheels alone, 4.6 t | 17.1 N s | 3.10 mm | **0.16 mm** |
| 9.1 t | 10.5 | 1.52 | **0.08** |
| Solid axles, 4.6 t | -2.4 | 0.33 | **0.24** |
| 9.1 t | 9.1 | 1.37 | **0.12** |
| Rear pair, 4.6 t | 26.4 | 4.77 | **0.15** |
| 9.1 t | -15.9 | 2.11 | **0.15** |

In the other 36 cases nothing touched the truck, its wheels had 0.0 N s, and the middle is at most 0.38 mm off. **The free fall is right in all 42 cases, limit 2 mm.**

Without Unity, the truck lifted while its wheels go up and down with up to 20 mm/s, 12 m higher and 70 degrees, the larger of both loads, mm:

| | Wheels alone | Solid axles | Rear pair |
|---|---|---|---|
| Counted from rest, as the check did | 2.86 | 0.39 | 0.40 |
| **Counted with what the wheels have when it is lifted** | 0.40 | 0.21 | 0.22 |
| The same count, but wheels do not hear that the truck turns (D62 put back) | 151.8 | 153.6 | 151.2 |
| The same count, but one middle for two weights (put back) | 17.0 | 17.4 | 17.6 |

In the game the same counter-proof, wheels alone, that do not hear that truck and trailer turn: with the new count 11 of the 12 falls with a cable are off by more than 2 mm, by **41 to 1,695 mm**; the two without a cable stay at 0.00 and 0.01.

So the count does not hide a real loss. It begins when the truck is lifted, so that anything gained or lost in the half second before the cable comes is an error too. The trailer still falls on the truck before those two cases: that is the only time the count has something to do in the game.

| Scripted drive, 40 s | `399212a` | `3ad2476` | Way | End now |
|---|---|---|---|---|
| `vehicle`, today's tyres | `d65aef70` | `d65aef70` | | |
| `giving-vehicle` | `f5be1cd8` | `ebc4ac59` | 107.6 m | -6.437 0.771 24.585 |
| `axles-vehicle` | `ef38eeb4` | `d59bf276` | 107.2 m | -6.564 0.771 24.658 |
| `pair-vehicle` | `89b5aedd` | `259a7ca9` | not noted | -6.492 0.766 24.569 |

The full trailer on 20 degrees still fails: 3.1 cm in the last 4 s, limit 2, the same on all three. Why it nods so long, and what else was wrong there, is on [the next page](2027-01-02-computer-giving-pulls.md#what-was-wrong-under-the-trailer).

## What Unity's body cannot do

- **What only Unity knows:** collisions, and the friction of the trailer's small wheel. Along the springs they come out as before. Across them they turn the body by 1 / 1.34 (empty truck) of what they should, and nothing makes up for it. The hook of the trailer is made up for one step late, as before.
- **The twist of a body that turns round two axes at once.** Unity leaves it out for every body, and so does this. The middle does not feel it, only the way it turns.
- **Water and a load that slides** push the body without going through this; along the springs they count too little. That was so before ([D64](../technical-debt.md)).

## What to look at in the game

- That Unity keeps the speed of the middle when the middle is moved is set by the code itself. That it takes the turning values as given is taken from its documentation from memory, not tried. Both show in `giving-recover-trailer`, and all 14 cases of it fit, on each kind of axle.
- The check itself measures the middle anew: the body and each wheel where they are. Before, it took the wheels across the springs as if they were in the middle of the body, as Unity did. The limit is the same.
- Each drive on these tyres changes again. Today's tyres do not pass through this.
