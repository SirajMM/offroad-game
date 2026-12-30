# Trees and rocks on the large map: a trial for D6

**30 December 2026,** for workstreams D and C of the [roadmap](../roadmap.md), on top of the [large map on trial](large-map.md). **A trial, only on a computer. No game shows it:**
only the tests `forest-stream` and `forest-drives` make it. It was never on a phone.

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
| **A picture** | **14 to 16 ms with bare land, 28 to 30 ms with the forest** |
| **The same drive, squares coming and going, and everything there from the start** | **The same to the bit:** 420 m of road, against a trunk, and over a rock of 0.7 m; also when the collider stood elsewhere before |

Today's game did not change: `vehicle` and `borders` still end with `d65aef70`.

## Why drawn like this

Looked up in Unity's documentation for 6000.0 before choosing:

| Way | |
|---|---|
| An object for each, as on the test track | Works, but an object with its levels for each of thousands comes and goes with the squares |
| **[Groups by code](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/graphics/rendermeshinstanced)** | **Chosen for the trial.** Works with today's shaders. At most 511 of one shape in one order, and Unity leaves out only whole groups, so the code itself leaves out what is not in view |
| [GPU Resident Drawer](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/reduce-rendering-work-on-cpu/gpu-resident-drawer) | Needs another way of drawing (Forward+), not on OpenGL ES, and still an object for each. A change for the whole game, to be measured on its own |
| [Groups by the graphics chip](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/graphics/rendermeshindirect) | Needs shaders written for it. The forest on trial on another branch does this; the two should become one before either goes into the game |

## Missing

- **The picture costs about twice as much with the forest.** Many of the 521,000 triangles are trees far away that still have hundreds each. Before more forest, those need a far simpler shape.
- **Phones:** time, memory and heat.
- Which trees are dropped where a job or a building stands; bushes, grass, fallen trunks.
- Trees that give way, and saving which have. A plant's place in the grid could name it; nothing uses that yet.
- A cable saved and loaded while hooked to one of these trees was not tested.
- It stands along one stretch of road, chosen by hand. The whole map was not planted.
