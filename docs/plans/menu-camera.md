# The camera of the menu and the garage

**31 December 2026,** workstreams B and C, for C10 and [D28](../technical-debt.md). The main menu shows the player's own truck where it was left. On the large map and in the new forest fir boughs hung before
it. Not a trial but a repair: it holds for every start of the game. Only the giving way of trees belongs to the trials.

## What was wrong

The old camera asked colliders whether the view is free. Of a fir only the trunk has one, so it knew nothing of boughs. It tried a few directions from one distance and one height, looked at two points of the truck
and, when no side was free, took the first. In the garage it asked again while the truck was turned, and leapt from one distance to another.

## What it does now

- **Once, when the page opens,** it looks from 36 sides, 3 heights and with 5 lenses. A wide lens stands closer, where trees leave no other place. The best looking places are tried first, and it stops when none can
  be better: low, from before the front corner, with a long lens, in the sun.
- **It asks for what is planted:** `Crowns.Near` gives the shape of each fir near by, of the usual forest, the new one and the streamed one of the large map (`Crown`: a cone with a trunk). Ground, rocks, walls, huts and
  the trailer are asked by their colliders.
- **18 points of the truck** count: wheels, frame, bed, bonnet and cab. Hidden less than one and a half of a hundred is free.
- **Never in something:** 45 cm round the lens stay free of boughs, 60 cm of all that is solid, and it stands 95 cm above the ground.
- **The words stay readable:** boughs close before the lens at the left side cost points, and the page has its dark side as before.
- **It swings** 6 degrees to both sides, as before; both ends are looked at too. With less movement it stands still.
- **In the garage** all 72 directions are looked at when the page opens. Neighbours differ little in lens, height and distance, and before a bank the camera begins to climb early. While the finger turns the truck
  nothing is asked any more.
- **Where no side is free,** deep in a forest, and always in the garage, trees give way as in [clear view](clear-view.md). That part is on trial and only in development builds; on the large map it did nothing before,
  and now does.

## Measured, on a computer

Test `interface-view`, `-new` and `-large`: the truck is left on all roads, 8 m beside them and deep in the forest, at the places with the most trees. How much of it is seen is counted in the picture itself: the truck
painted in one colour, once with all there is and once alone. So the test does not use what the camera believes. Asked for: free, which is 95 of 100, at 95 of 100 places, and nowhere less than 75; in the garage 85 on
average, and no move of more than 2.5 m for 4 degrees.

| | Usual map, before | now | New forest, before | now | Large map, before | now |
|---|---|---|---|---|---|---|
| Places where the truck is free | 55 % of 51 | USUALFREE | 65 % | NEWFREE | not known | LARGEFREE |
| Seen of it on average | 91.4 % | USUALAVG | 92.0 % | NEWAVG | not known | LARGEAVG |
| At the worst place | 58 % | USUALMIN | 1 % | NEWMIN | 66 % or less | LARGEMIN |
| Garage, on average | 88.3 % | USUALG | 87.3 % | NEWG | not known | LARGEG |
| Farthest move for 4 degrees | 13.1 m | USUALJ | 13.1 m | NEWJ | not known | LARGEJ |
| Choosing, longest | 3.8 ms | USUALMS | - | NEWMS | - | LARGEMS |

The run of the old camera on the large map ended for want of memory. Until then it had called five places free of which 66 to 91 % was seen. Choosing happens once, while the page opens. It makes no garbage after that.

## Open

- **Not seen on a phone.** Choosing takes several times as long there (assumed); it falls into the opening of the page.
- Of the undergrowth only the young firs of the new forest are asked. Bushes, ferns and grass reach the wheels at most.
