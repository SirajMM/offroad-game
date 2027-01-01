# Trial: spruces, banks and mirrors on the logging route

1 January 2027, branch `feature/picture-log-route`. Only in the trial looks (new ground and forest, new truck), off by default. **Phone not measured.** Before and after were taken by `route-pictures`: 25 pictures of 2316 x 1080
from the same places, in the same light.

## What was wrong, in the order of what the eye gains

| Seen | Cause | What was done |
|---|---|---|
| **Spruces near by looked like flat cards** with hard jagged edges, all of one green, and their trunk ran as a black line up to the top | One twig was drawn out to a bough of 2 to 3 m, so its needles were as long as a hand. Its small copies were filled up twice. All boughs were nearly as bright inside the crown as at its edge | A bough of many small twigs in three layers, put together by `tools/draw_bough.py` from the twig the project has. Dark at the trunk, light at the tips; what is seen from below is in shade; every second bough is turned over and two of three are cut shorter; inside the crown the trunk is as dark as the needles. Trees differ more in colour |
| **Steep banks were smeared** into long streaks | The side from which a photo is laid on was chosen by the smooth normal that light goes by. Where a bank turns up within a metre the surface is up to 40 degrees steeper, and a photo laid from above was stretched 2.4 to 4 times (**from the code**) | The side is chosen by the surface itself, and there are four upright ways in place of two. At most 1.5 times |
| **Mirrors showed empty sky** beside a green bank | The picture of the surroundings holds only the sky | Below the sky the land behind the truck, and above it one calm line at the mean height of the trees, with small tops. Eight ways on each side, asked from the land and the trees that are drawn. First the highest tree of each way was shown; that looked like a curtain with points. [Why not a camera](../architecture-decisions.md#63-mirrors-show-an-outline-of-what-is-behind-not-a-second-picture) |

The far pictures of the trees are painted from the same shapes with the same colours, so they changed along.

## What it costs, counted

| | Before | Now |
|---|---|---|
| Things and triangles in each of the 25 pictures | 3,547 to 6,552 things, 169,608 to 241,944 triangles | The same to the last one |
| Triangles of a spruce near by; plain | 2,162 to 2,794; 640 to 850 | The same |
| Draw calls of the forest, ground and truck | | The same: no new mesh, material or pass |
| Reads of pictures for a point of ground, needles or bark | | The same |
| Reads for a point of the glass of a mirror | | One more, only there |
| Shader variants | | The same: no new keyword |
| Share of the picture of a bough that is painted | 36 % | 35 % |
| Memory | | One picture more, 512 x 1024: 0.7 MB at one byte a point, 0.3 MB as ASTC 6x6 (worked out) |
| The same, **measured** in the editor, which counts pictures twice: trees, rocks, plants on the usual map | 44.2 MB | 45.5 of 65 MB |
| Work of the processor for the mirrors, **measured** in the editor | | 0.07 ms a picture, only from the seat; no garbage |

More arithmetic for each point: for needles the way the bough faces, for ground the choice of the side. What that is on a phone was not measured.

## What did not get better

- Close to a tree, 7 m and less, its boughs are still folded sheets, and one sees the fold.
- Banks of about 45 degrees are still drawn out a little: between above and upright there is nothing.
- Where a wood stands close, its line is high and hides most of the sky in the upper mirror, also where there are gaps between the trees. Close up its dark surface shows a faint pattern of cells.
- From outside the mirrors show sky as before; only from the seat is the rest worked out.
- The mirror shows no truck, no road with an edge and no single tree, and its outline is soft. It is no help for reversing. That stays with the [mirrors as a setting](../roadmap.md).
- Young firs on the forest floor have the old twig and are brighter than the grown ones beside them.
- Tips of far grass are pale and the meadow in the middle distance is blurred, as before.
- The forest of the large map has other trees and is as it was.
- Not looked at while moving, only in single pictures.
- Evening, night and rain were looked at afterwards: trees dark but not black, mirrors not bright at night. There are no pictures of before for them.

## What ran

All on a computer. After the parts from `vehicle` to `levels` only what the mirrors show changed, and a name in the list of `memory`.

| Part | Result |
|---|---|
| Compile for development, tests and release; tests without Unity | No warning; all passed |
| `vehicle`, `ground-vehicle` | Passed, `d65aef70` twice in each |
| `route-pictures`, last state | Passed |
| `ground-missing` | Passed: 64 places, no point different |
| `ground-sheets` | Passed: at most 19 of 625,320 points differ |
| `glints` | Passed: brightest point 8.0 of 12, no fault in 136 shaders read |
| `truckmodel-cab`, `clear+new`, `day`, `order` | Passed |
| `memory`, both maps | Passed, no kind above its share, second round +1.0 % on the large map |
| `levels` | Passed. Its pictures are of the usual look, so it says only that nothing else changed |
| `world` | Passed. The large map has none of the changed trees, ground or mirrors in this part; nothing else changed |

**Did not run:** anything on a phone, a whole delivery, `quality`.
