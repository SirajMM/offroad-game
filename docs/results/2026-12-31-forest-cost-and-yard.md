# Trial: the yard of the depot, and less work for the same forest

31 December 2026, branch `trial/night-picture`. Trials, off by default. **Nothing here was measured on a phone.** It goes on from
[banks, shade, grass and mud holes](2026-12-30-forest-banks-and-light.md).

## What looks different

- **The yard of the depot** was a bare brown plane, and with the new ground a meadow with ferns in it. Now it is worked ground: pressed and darker where trucks turn, damp in patches, with bark and chips, short grass left
  over, and moss and shade along the foot of hut and stacks.
- **Not solved here, but [since then](2026-12-31-road-ends-places-and-cab.md#the-line-where-a-road-begins-on-the-field): where a road ends on the field.** The pressed earth now reaches the edge of the field, but between it and the mud of the Forest Track a strip of some metres stays light and grassy, so the road still
  ends at a hard line (picture `ground-entry`).
- **A bough that was missing:** the lowest bough of some spruces had no place, because a root of a number below 0 was taken. Graphics chips leave such triangles out, or may not; it is there now.

Colour and plants only. Ground, colliders and grip are the ones of before.

## Less work for the forest

| Change | What it leaves out, counted | The same picture? |
|---|---|---|
| **Far trees on narrow sheets.** From about 41 m a tree is one picture of itself on an upright sheet. Most of the sheet was empty and was read only to be thrown away. Now it follows the outline of its kind, with a little room for the small copies of the picture | 35 % of the points of all far trees; 8 triangles a tree instead of 2 | At most 17 of 625,320 points differ, at 48 places along all roads (`ground-sheets`) |
| **Near trees first,** new forest: sorted again when the camera has gone 4 m, without garbage | Points of trees behind trees; how many was not counted | In the same comparison |

No plant was left out and nothing is seen less far. **But the computer is not faster for it:** at 12 places a picture of 1158 x 540 takes 11.08 ms as before, 10.89 with near trees first and 11.02 with narrow sheets as well (middle of seven
rounds by turns); in a second run 11.41, 11.65 and 11.43. That is within what two runs differ by. A phone has far less room for painting points, so it may show there; if it does not, both should go out again.

**Tried and taken out again:** drawing the near squares of the forest first on the large map. The picture is the same to the point, but at three places and two levels of detail it took between 1.2 % less and 1.1 % more time
on the computer (nine rounds by turns, 22.1 to 27.5 ms a picture). That is no gain, so the code is as it was.

**Looked at and left alone:** the small plants are already sorted from near to far and shrink away one by one; shadows already leave out trees whose shadow cannot reach the picture.

## Counted in the picture, new ground and forest

| Place | Small things | Their triangles | Trees near, plain, far |
|---|---|---|---|
| Forest Track | 4,681 | 207,964 | 6, 27, 437 |
| Where a road begins | 5,995 | 200,200 | not written down |
| Depot, before the yard was worked | 3,285 | 112,997 | 0, 2, 172 |

## To be measured on a phone

In this order, each with the clock of the graphics chip beside it, in a cool phone, by turns with the state before:

1. Forest Track and the ridge with the new forest: time of the graphics chip with narrow sheets, near ones first, and without.
2. The large map in dense forest: the line "Trees in the way" on and off. With it every tree near by has the longer shader.
3. The new truck from near: the mud reads its picture once or twice more a point than before.
4. The cab: the panes lie over most of the picture and are drawn from both sides. Also the memory of its textures.
5. Opening the menu and the garage: choosing the camera takes up to 34 ms on a computer, once.
6. The steering wheel: not speed but the hand. Is 135 degrees to each side right, does it run back too fast, is it large enough?
