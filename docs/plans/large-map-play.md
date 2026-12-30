# Playing on the large map: a trial for D6 and D8

**30 December 2026,** for workstreams D, F and B of the [roadmap](../roadmap.md), on top of the [large map](large-map.md) and [its forest](forest-stream.md). **On trial and switched off:** only
development builds have the line for it, under Settings, Place, Map. The usual map stays the one the game starts on. On a Galaxy S23 Ultra it was [driven once](#on-a-phone).

## What a player can do

1. **Choose it.** The progress is saved first; if that fails the map stays and the line says why. Then the game starts anew at the menu, on the other map.
2. **Start at a depot** on the flat field in the middle, facing the road out. All five roads begin and end at that field, so all are connected. The long way round the outside, 6.2 km, used to end nowhere; now it leads
   back to the field in the north-west.
3. **Drive one delivery:** food and tools from the depot to the far camp, 1.5 km along the long way.
4. **Recover, and go to the start of any road.** The ground there is loaded before the truck is moved.
5. **Leave and go on later,** in the middle of the job too, and change between the maps as often as wanted. Each has its own progress.
6. **Find the way** on the map page and the small map. Off every road, far from the field, the way begins at the nearest road.

## How it works

- `Land.Id` names the land. `TestTrack` builds one or the other; for the large one `WorldStream` and `WorldForest` take the place of the hills and the forest that are built as a whole.
- **Ground where the truck is put:** `RouteGuide.Ground` is called before the truck is moved. It loads the squares with colliders there at once; the rest of the picture follows. Behind the loading page and after such a
  jump the land may use 12 ms of a picture instead of 1.5, until all of it is there. The loading page waits for that.
- **Trees along all roads,** up to 160 m to each side, 20,600 trees and rocks. How many are there at a time does not depend on the length of the roads, so it costs what the
  [forest trial](forest-stream.md#measured) measured. The field stays free, and 18 m round a place at a road.
- **Yard, clearing and posts** are built by `Roadside`, only for this map.
- **The job is data:** [`Content/WorkLarge.asset`](../../Assets/Offroad/Content/WorkLarge.asset), the same kind of list as the usual jobs, with cargo and buildings that were there already.
- **Its pay comes from the rule of all jobs** in `Jobs.Make`, nothing was set by hand: 100, and 1.5 for each second a steady driver needs (3.2 m/s on gravel, 5.5 m/s on the field), and 0.05 for each kg, and 60 times
  how fragile it is; rounded to tens. That makes **960**, and **240** more within **490 s**. The bonus is a quarter of the pay; the time is that of the steady driver and 15 s, rounded up to tens. Whether a rule made for
  ways of 240 to 700 m is right for long ones is [open](#for-the-owner-to-decide).
- **Progress in files of its own,** `progress-large-map.save` and `ruts-large-map.save`: [why](../architecture-decisions.md#36-each-map-keeps-its-progress-in-a-file-of-its-own).

## Measured

On a computer, in the editor without a window, 30 December 2026. **No figure is from a phone.** The game with everything it has, at the driver's camera.

| | Usual map | Large map |
|---|---|---|
| From the finger on the line to the menu, coming from the other map | 2.6 to 3.0 s | 6.8 to 7.0 s in four runs; of it the numbers of the land 3.0 s and the picture of the map 1.5 s |
| Memory in use at the menu, as Unity counts it, with the editor | 214 to 218 MB | 199 to 202 MB, 190 squares with 75 thousand points |
| Longest handing over in one picture while driving | | 1.0 to 2.0 ms; no square came late |
| Ground there after a jump or a start | | 23 to 82 ms, once each |
| Steps of the whole visit with ground under the truck | | All 38,069 |

### Garbage

Test `big-map-garbage`. The counter for a whole picture shows 58 to 119 KB on **both** maps, and still 110 to 119 KB when the whole game and all cameras are taken away: that is the **editor**, and it changes by 20 KB
from one minute to the next. An earlier figure here, 8,515 KB for 100 m, was read from that counter and was mostly the editor. So bytes are now read right before and after a call, and round Unity's player loop, in which
the game and the test run and the editor does not. A control finds garbage that is made on purpose, on this thread, on others and in the loop.

| Who | Garbage |
|---|---|
| Player loop, usual map, driving and standing | 0.0 KB in the middle picture; 0.1 to 0.2 KB on average while driving |
| Player loop, large map, driving and standing | 0.0 KB in the middle picture; 0.5 to 0.6 KB on average while driving |
| The test's own driver | None |
| `CellTree`, choosing squares | None |
| Streaming that stands still | None |
| Streaming that moves, land and trees | **152 KB for 100 m, 3.0 KB for each new square;** 2,400 KB and 47.8 KB before the numbers and lists were used again |
| Of it the land alone | 74 KB for 100 m; 1,890 KB before |

At 15 km/h that is about 6 KB a second. What is left was not taken apart: objects for each square, its task and its mesh, lists that still grow, and colliders of trees when the store is empty.
On a phone the usual map made [3 to 9 KB a picture](../performance.md) with a development build; why the player loop shows less here is **not known,** so the phone has to be measured by itself.

**The drive is the same to the bit** as before the lists were used again. Checksums over the seams, against a trunk and over a rock: `d32074f0e4298da4`, `f937265f21a2d0a7`, `f53a05349069835a`. Each square still gets
[a mesh of its own](large-map.md#what-went-wrong-on-the-way); only lists and arrays are used again, and only by the main thread or by the one thread that works on that square.

## How it looks

Looked at from the driver's usual camera, at the depot, on the way and at the camp. Everything is made of what the project had; nothing was added from outside.

- **Good enough to judge the driving:** the road through the forest, the clearing of the camp, the way on the map page and the small map, whose roads have smooth edges on this map.
- **Stand-ins:** huts, mast, fences, stacks of boards, stumps, logs, drums and crates. They are plain shapes with one material each. Posts on the outside of bends do not stop a truck, as the signs do not.
- **Plain:** the field round the depot is a bare brown plain with one repeating picture of the ground, hills far out are low and smooth, there is no undergrowth, and steep banks show a stretched pattern.
- At the start the hut stands close to the left edge of the picture, behind the steering control.

## On a phone

Measured on 30 December 2026 with test app 23 on a warm Galaxy S23 Ultra, charging, all trials as the player had set them, picture FINE. One drive each. [Figures](../results/2026-12-30-galaxy-s23-ultra-app-23-large-map.txt).

| | Large map, 1,646 m | Usual map, three jobs | Limit |
|---|---|---|---|
| Pictures a second, average | 59.5 | 56.8 | 60 |
| Late pictures | 0.8 % (2 % in the last minute) | 5.5 % | |
| Worst picture | 66.7 ms | 83.3 ms | 50 ms: **both miss it** |
| Main thread, average | 11.0 ms | 12.2 ms | 10 ms: **both miss it** |
| Graphics chip, average | 14.5 ms at 90 to 100 % resolution | 15.9 ms at 75 to 85 % | 13 ms: **both miss it** |
| Memory, PSS | 760 to 797 MB | 852 to 911 MB | 1,400 MB |

The large map draws less than the usual one: no undergrowth, no mist, no new forest. So this says that streaming the land does not hold up the game, not that a full forest of that size would run as well.
Open: jumps, start of the map, 20 minutes, unplugged, a mid-range phone.

## What to measure on a phone

A plan. **Run so far:** frame time, main thread, graphics chip and memory in one drive each, [above](#on-a-phone). The limits are those of [performance.md](../performance.md#targets) and of the [budgets](../roadmap.md#12-budgets-on-phones); none is new.
S23 Ultra first, then a mid-range phone, whose limits stand in the second place.

| What | How | How long | Limit that counts |
|---|---|---|---|
| Frame time, with the worst frame | Depot to far camp and back, `FrameMeter`, no Profiler attached | Two drives, about 10 minutes | 16.7 / 33.3 ms, worst 50 / 66 ms |
| Main thread and graphics chip | The same drive | The same | 10 / 20 ms and 13 / 26 ms on average |
| Coming and going squares alone | Profiler in a run of its own, `WorldStream.Update` and `FixedUpdate`, `WorldForest.LateUpdate` | 3 minutes at the fastest the road allows | 0.5 ms on average for loading pieces of the world; 1.5 ms in one picture is what the code allows itself |
| A jump: load, go to a start, recover | `WorldStream.LastReady`, ten times | 3 minutes | 50 / 66 ms, the worst frame; on the computer up to 82 ms, so **expect this one to fail** |
| Start of the large map | From the finger to the menu, five times | 3 minutes | 5 / 10 s until ready to play |
| Garbage | Profiler, "GC Allocated In Frame": standing, driving, on both maps, one minute each | 4 minutes | No garbage for each picture from new code; see [above](#garbage) |
| Memory | `dumpsys meminfo`, both as Android counts it and PSS, at the menu, after 1, 5 and 20 minutes | In the long drive | 1,400 / 1,000 MB, and 30 MB growth from the 5th to the 20th minute |
| Heat | Unplugged, thermal status every 30 s | 20 minutes, up and down the long way | Status 1 at most; last five minutes at most 10 % slower than the first |

About an hour for each phone with cooling down between the drives. The same drives on the usual map in the same hour, or the numbers cannot be compared. Order: start, frame time, jumps, memory with heat, and the
Profiler last, because it slows the game down.

## Not there

- **The trailer.** One that is left behind would lose the ground under it. The setting is refused with a word there.
- **The new forest and ground** on trial: it grows on all of the land at once. Refused as well. Time of day and rain work as they do on the usual map (from the code, not tried).
- **Trees that give way** to the camera: the streamed trees cannot do it yet. The line can be switched on and does nothing for them.
- **New tyres** feel this ground with rays instead of its triangles (from the code). Not compared.
- The map does not show the forest. Its picture has a point every 2 m, on the usual map every 1.5 m.
- Mud on the roads; more places and jobs; landscape shaped by hand (D7).

## For the owner to decide

- **One purse for all maps, or one for each?** Now each has its own.
- **Is the pay rule right for long ways?**
- Name and place of the far camp are stand-ins, and so is the colour of the fifth road.
- Whether the large map becomes a part of the game at all, after it was measured on phones.
