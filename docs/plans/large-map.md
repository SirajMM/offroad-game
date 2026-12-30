# Large map: a first trial of D8, D6 and A17

**30 December 2026,** for workstreams D and A of the [roadmap](../roadmap.md). **A trial, only on a computer.** In development builds it can be chosen
and [played on](large-map-play.md); that is off by default. The tests `world` and `far` look at the land alone. D8 asks for a phone, a fast and a mid-range one. That is not measured, so D8 stays open.

## What is built

- `Land.CreateWide`: 2,048 by 2,148 m from the same code as today's land, with its routes, without their mud, and a gravel road round the outside, 4.8 km at first and 6.2 km since it leads back to the field. Its squares cover
  2,048 by 2,048 m. The heights of the whole land, one point every 4 m, stay in memory; pictures and colliders come and go.
- `Core/World/CellTree`: which squares are wanted. Near the truck they are 32 m wide, further away twice as wide each time. Together they cover the map exactly once. A square is cut
  when the truck is nearer than 1.5 times its width and put together again at 1.8 times, so that driving to and fro over a border loads nothing.
- `Runtime/World/WorldStream`: other threads work out the points and prepare the collider; the game's own thread hands them over within a budget. An old square is shown until all that
  take its place are there. Ground within 14 m of the truck that is missing is made at once, whatever it costs; that is for a truck that is set down somewhere else.
- Colliders are only on the finest squares, which reach at least 96 m. How a square looks follows from its place alone, never from how the truck came there.

## Measured

Test `world`, 30 December 2026, in the editor on a computer without a window:

| | |
|---|---|
| Working out the numbers of the whole land | 3.1 s |
| Everything round the truck at the start | 184 squares in about 0.5 s, 72,000 points, 6 MB with colliders |
| Whole outer road at 180 km/h | At most 220 squares and 103,000 points since it is 6.2 km long, 82,000 before; no ground missing, none at the last moment |
| Longest handing over in one picture | 0.8 to 3.2 ms in several runs |
| Seams, at five places | 39,000 rays, no hole, no step |
| Ground against the numbers of the land, on the road | At most 1.9 cm off, between points 1 m apart |
| **The same drive of 420 m, squares coming and going, and all of them there from the start** | **The same to the bit, 4,475 of 4,475 steps** |

Today's land did not change: the test `vehicle` still ends with `d65aef70`.

## Far from the middle (A17)

Test `far`: the same plate with beams at several distances, 74 m driven over it, compared with the drive in the middle. Out by that distance both to the east and to the north.

| Out | Smallest step between two places | Ends up apart, at most | In height |
|---|---|---|---|
| 1 km | 0.12 mm | 1.8 mm | 0.1 mm |
| 2 km | 0.24 mm | 8.0 mm | 0.7 mm |
| 4 km | 0.49 mm | 5.8 mm | 0.8 mm |
| 8 km | 0.98 mm | 51 mm | 0.8 mm |
| 16 km | 1.95 mm | 70 mm | 1.9 mm |

Parked, the truck shakes with 0.4 mm/s up to 2 km and 1.6 mm/s from 4 km on. So **a map of 2 by 2 km with its middle at zero does not need the middle to move with the truck.** From about
4 km out it should be looked at again. Not looked at: winch and trailer far out, and whether the picture trembles there.

## What went wrong on the way

A mesh that was filled a second time and prepared by another thread left the collider without any mesh, on most of the squares and without an error. Each square now gets a new mesh.
Why Unity does this was not found out. The test looks for ground under the whole way, so it would show again.

## Missing

- **Phones:** time, memory, heat, and loading the land at the start, which will take longer there.
- Mud. Houses, a job and the map page are there [since it can be played on](large-map-play.md).
- A change between coarse and fine can be seen as a jump; nothing blends it.
- A new mesh for each square makes a little [garbage](large-map-play.md#garbage); lists and arrays are used again.
- A comparison with Unity's own Terrain and with content loaded from files, which the [technology rules](../../.claude/rules/technology.md) ask for before this becomes the game's.
- Landscape worth driving: hills are low far out. That is work for D7, by hand.
