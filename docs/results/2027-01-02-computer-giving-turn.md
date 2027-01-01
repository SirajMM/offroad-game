# Tyres that give way: a wheel hears that the truck turned

2 January 2027, computer, **without Unity**. On trial, switched off for players. It cures [D62](../technical-debt.md), found in the [free fall of truck and trailer](2027-01-01-computer-giving-loads.md#a-wheel-does-not-hear-that-the-truck-turned). The first figures are without Unity; [run in the game](#run-in-the-game) the same night.

## What was wrong

A wheel keeps its speed along the springs as one number. When truck or trailer nods or leans, the springs point another way, and another share of the wheel's whole speed lies along them. That share was never added: 400 kg x speed x rate of turning, for each wheel.

## What it does now

Before a wheel moves on, it gets the share it gained in the step that has just gone by: `TyreGive.Turned`, used by truck, trailer and solid axles, with and without the rear pair.

- **Nothing is remembered.** The trial kept the direction of the last step. Here it is worked out from how fast the body turns now, so there is nothing that could kick after a set down, a move, a loaded game or a change of tyres: who stands still gets exactly 0. Who is put down **rolling** gets one step of it too early, about
  2 cm/s for each wheel at 30 km/h and 0.3 rad/s.
- **An axle gains no leaning.** It leans round an axis that turns with the truck, and a turn never changes its own share along the axis it goes round. That an axle which turns to the side and nods at once is twisted a little, 50 N m at 0.3 rad/s each, is left out, as Unity leaves it out for the body.
- **Cost:** 11 ns for a wheel on this computer without Unity, and no garbage. Unity is asked for one more speed for each wheel or axle; that was not measured.

## Against what can be worked out by hand

| | As it was | Now | Should be |
|---|---|---|---|
| Wheel or axle that nothing pushes, the truck nods round it at 30 km/h and 0.3 rad/s: off the straight line after 1 s | 1,307 mm | 0.55 mm | 0 |
| The same while falling at 30 m/s | 852 mm | 0.54 mm | 0 |
| Weight of a wheel that the ground carries over a crest: 30 km/h, radius 28 m | 3,924 N | 2,928 N | 2,928 N |
| 50 km/h, 40 m | 3,924 N | 1,990 N | 1,990 N |
| 15 km/h, 12 m | 3,924 N | 3,340 N | 3,340 N |

Steps of 1 ms give the same on the crest. Solid axles give the same, for each of their wheels.

Truck and trailer on one cable in free fall, seen from the side; how far the middle of both is off after 3 s:

| Trailer | Cable | As it was | Now |
|---|---|---|---|
| empty | 30 degrees down | 5,242 mm | 46 mm |
| empty | level | 129 mm | 11 mm |
| empty | 30 degrees up | 1,099 mm | 66 mm |
| full | 30 degrees down | 1,364 mm | 48 mm |
| full | level | 196 mm | 5 mm |
| full | 30 degrees up | 845 mm | 9 mm |

**What is left is above the 2 mm** that the part `giving-recover-trailer` allows. Why, and its cure: [one body for two weights](2027-01-02-computer-giving-body.md). The test that gave this table went with it; the one there asks for the 2 mm, in all directions.

## What changes in the game

- Each drive on these tyres changes, also on solid axles and with the rear pair. The numbers of `giving-vehicle`, `axles-vehicle` and `pair-vehicle` will be others. New ones are [for the owner](../plans/open-decisions.md#111-new-agreed-numbers-for-the-trial-tyres-on-solid-axles), once the other faults are cured as well.
- Today's tyres and today's trailer do not pass through this code.

## Run in the game

Short parts in the editor, on `399212a`, with this cure and not the next.

| Free fall, middle off after 3 s, trailer of 4.6 t | Before | Wheels alone | Solid axles | Rear pair |
|---|---|---|---|---|
| without a cable | 0.01 mm | 0.01 | 0.01 | 0.02 |
| level, turned 0 degrees | 121 | 11.22 | 11.22 | 11.21 |
| level, 70 degrees | 24 | 2.72 | 2.71 | 2.69 |
| 12 m higher, 0 degrees | 682 | 84.16 | 84.19 | 83.98 |
| 12 m lower, 0 degrees | 1,695 | 11.58 | 11.58 | 11.51 |
| 12 m higher, 70 degrees | | 25.35 | 25.72 | 35.03 |

Between steps the pull goes up and down by 44 and 45 N, with the rear pair by 116. The part fails, as expected; the full trailer on 20 degrees moves 3.4 cm in 4 s as before, its rear wheel 0.3 cm.

| Scripted drive, 40 s | Before | With this cure | Way | End before | End now |
|---|---|---|---|---|---|
| `vehicle`, today's tyres | `d65aef70` | `d65aef70` | | | |
| `giving-vehicle` | `c2e3bfcc` | `f5be1cd8` | 107.6 m both | -6.443 0.771 24.625 | -6.459 0.771 24.614 |
| `axles-vehicle` | `6bd57497` | `ef38eeb4` | 107.4 m both | -6.597 0.771 24.714 | -6.612 0.771 24.730 |
| `pair-vehicle` | `48bc89aa` | `89b5aedd` | 107.6 m both | -6.509 0.769 24.591 | -6.537 0.769 24.624 |

`recover-trailer`, `giving-trailer` and `giving-save-parked` passed.
