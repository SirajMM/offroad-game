# Tyres that give way: one body for two weights

2 January 2027, computer, **without Unity**. On trial, switched off for players. It cures what was left of the [free fall](2027-01-02-computer-giving-turn.md) after the wheels heard that the truck turns. The new state was not run in the game yet.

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

## What Unity's body cannot do

- **What only Unity knows:** collisions, and the friction of the trailer's small wheel. Along the springs they come out as before. Across them they turn the body by 1 / 1.34 (empty truck) of what they should, and nothing makes up for it. The hook of the trailer is made up for one step late, as before.
- **The twist of a body that turns round two axes at once.** Unity leaves it out for every body, and so does this. The middle does not feel it, only the way it turns.
- **Water and a load that slides** push the body without going through this; along the springs they count too little. That was so before ([D64](../technical-debt.md)).

## What to look at in the game

- That Unity keeps the speed of the middle when the middle is moved is set by the code itself. That it takes the turning values as given is taken from its documentation from memory, not tried. Both show in `giving-recover-trailer`: the free fall has to come under 2 mm.
- The check itself measures the middle anew: the body and each wheel where they are. Before, it took the wheels across the springs as if they were in the middle of the body, as Unity did. The limit is the same.
- Each drive on these tyres changes again. Today's tyres do not pass through this.
