# Trees and rocks on the large map: a trial for D6

**30 December 2026,** for workstreams D and C of the [roadmap](../roadmap.md), on top of the [large map on trial](large-map.md). **A trial, only on a computer. No game shows it:**
only the tests `forest-stream`, `forest-drives` and `forest-far` make it. It was never on a phone.

## What is built

A forest along 900 m of the 4.8 km gravel road, up to 160 m to each side: 3,268 trees and 282 rocks, with the shapes and materials the test track already has. Nothing was bought or added.

- `Core/World/Planting`: every 4 m there may be a plant. Whether there is, which one, how large and how turned follows from the place alone. So a square always gets the same ones, in
  whatever order squares are loaded and by whatever thread. None stands nearer than 3 m to the road or 1.8 m to another. Steep rock and snow have few.
- `Runtime/World/WorldForest`: on the finest squares, which reach at least 96 m, each has a collider and an anchor for the winch. They are ready together with the ground, come from a
  store and go back to it. **A tree the winch holds on to stays while its square goes,** and is the same tree when the square comes back.
- Pictures are drawn in groups without an object for each, out to 376 m from the truck. Over the last 50 m they shrink to nothing. How detailed one is follows from its distance, as on
  the test track, not from its square. Each stands on the ground as it is drawn there, so none hangs in the air on a coarse square.

## Measured

In the editor on a computer without a window (Intel UHD 730), 1600 by 720 points:

| | |
|---|---|
| At three places, everything within 90 m | 178 to 249 plants: each there once, can be touched, right for the winch, at most 0.0 cm off the ground |
| On 6 ways at 90 and 180 km/h, 1,681 looks, also while squares change | Nothing missing, nothing twice, no tree within 40 m without its collider |
| The same view, set down there or arrived by road | At most 0.01 % of the points differ |
| When squares change, watched from a place that stays | At most 0.16 % of the points in 5 m of driving, 0.15 % with bare land. The largest jump of a tree: 1.06 m at 256 m from the eye, 3 points |
| Colliders | 1,215 made while the truck was set down here and there, none after that; at most 779 in use on the way |
| Memory after each way | Level: 20.7, 20.8, 21.0, 19.9 and 20.2 MB below the first way |
| Drawn at once | At most 1,083 plants, 521,000 triangles without shadows, 24 orders; ordering them takes up to 0.9 ms and leaves no garbage |
| Longest handing over in one picture | 1.9 to 3.0 ms, as with bare ground |
| **A picture** | **14 to 16 ms with bare land, 28 to 31 ms with the forest;** less since, see below |
| **The same drive, squares coming and going, and everything there from the start** | **The same to the bit:** 420 m of road, against a trunk, and over a rock of 0.7 m; also when the collider stood elsewhere before |

Today's game did not change: `vehicle` and `borders` still end with `d65aef70`.

## Cheaper to draw, the same day

Three changes on the branch `trial/forest-far`, each measured by itself in the test `forest-far`, on the same computer, the ways by turns, the middle one of five rounds. What stands where,
the colliders and the near trees' shapes stayed as they were. "Detail 1" is Unity's setting for levels of detail that the game uses on phones, 2 the one on computers. **None of this is a phone.**

| ms a picture | Detail 2, 1900 / 2250 / 2560 m | Detail 1, the same places |
|---|---|---|
| Before | 29.7 / 28.8 / 29.8 | 28.3 / 26.2 / 27.9 |
| 1. No shadow drawn of what stands more than 100 m away; shadows end at 70 m | 27.6 / 26.4 / 27.8 | 26.6 / 24.0 / 25.9 |
| 2. Also a simpler shape for trees far away, 68 triangles for 294 | 26.7 / 25.6 / 26.8 | 24.7 / 22.3 / 24.4 |
| 3. Also crowns up to a sixth wider or narrower | 26.7 / 25.4 / 26.8 | 24.6 / 22.4 / 24.2 |
| For comparing: only what is within 60 m | 22.1 / 19.4 / 21.9 | 22.0 / 18.8 / 21.6 |
| That without shadows | 18.9 / 16.8 / 19.1 | 19.4 / 16.7 / 19.5 |
| Bare land | 14.5 / 14.0 / 14.5 | 14.4 / 14.0 / 14.9 |

So the forest itself costs 20 to 23 % less at detail 2 and 27 to 31 % less at detail 1. Triangles, without shadows: 368,000 to 482,000 became 302,000 to 346,000, and 253,000 to 339,000 became
153,000 to 170,000.

- **Picture:** the first change alters no point. The second alters 0.3 to 0.5 % of the points at detail 2 and 0.9 to 1.9 % at detail 1. Against the sky the simpler tree takes 5 % more of it at 79 m and 9 % at
  157 m. The third alters 7 to 22 %, on purpose: near crowns change too, their trunks do not.
- **When a tree changes its shape:** with the border moved by 3 % at a time, at most 0.7 % of the points jump. At the borders there were before it is up to 1.4 %. Nothing blends the change.
- **A saved cable:** hooked again after the tree had gone and come back, at the same point, though with another collider from the store. While the tree is away the winch says so. The first run showed that a
  winch could still hook to a tree that had gone, from an older list; now it cannot. The whole saved game was not tried, only the winch's part.

**What is left:** 5 to 8 ms for what stands within 60 m, of it 2 to 3 ms shadows, and 3 to 6 ms for everything further away. At detail 1, the one for phones, more than half is near, so joining far trees into
one shape for each square was left out: it could save little there. Next would be near trees with fewer layers of boughs and shadows from a simpler shape. That changes how near trees look, so it needs a look first.

## Why drawn like this

Looked up in Unity's documentation for 6000.0 before choosing:

| Way | |
|---|---|
| An object for each, as on the test track | Works, but an object with its levels for each of thousands comes and goes with the squares |
| **[Groups by code](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/graphics/rendermeshinstanced)** | **Chosen for the trial.** Works with today's shaders. At most 511 of one shape in one order, and Unity leaves out only whole groups, so the code itself leaves out what is not in view |
| [GPU Resident Drawer](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/reduce-rendering-work-on-cpu/gpu-resident-drawer) | Needs another way of drawing (Forward+), not on OpenGL ES, and still an object for each. A change for the whole game, to be measured on its own |
| [Groups by the graphics chip](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/graphics/rendermeshindirect) | Needs shaders written for it. The forest on trial on another branch does this; the two should become one before either goes into the game |

## Missing

- **The picture still costs 1.6 to 1.9 times as much with the forest,** most of the rest for near trees.
- **Phones:** time, memory and heat.
- Which trees are dropped where a job or a building stands; bushes, grass, fallen trunks.
- Trees that give way, and saving which have. A plant's place in the grid could name it; nothing uses that yet.
- A whole saved game with the truck hooked to one of these trees: the squares have to be there before the winch is restored.
- It stands along one stretch of road, chosen by hand. The whole map was not planted.
