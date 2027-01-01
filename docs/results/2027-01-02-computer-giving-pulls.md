# Tyres that give way: what a pull across the springs does

2 January 2027, computer, **without Unity**. On trial, switched off for players. It cures [D61](../technical-debt.md). Not run in the game yet.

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

It pushed along the springs at the hub, since 2 January. That left up to 2 kN m over, at any pull. The ground pushes where the tyre touches, straight below the hub, and the rods of the axle hold that against the body. With it the figures above come out to 0.01 kN m.
