# One stuck truck to find and pull out: a plan for R3

**31 December 2026,** for workstreams A and F of the [roadmap](../roadmap.md#f-gameplay-and-content). **The first step is built, on trial and switched off** ([below](#what-is-built)); the rest is a plan. It goes on where [a truck without a driver](driverless-truck.md) and
[the winch that pulls something that moves](winch-moving.md) end, and follows step R3 of [recovery and progress](recovery-and-progress.md#steps). No job, no money: that is R5. Since the same day it is [saved](recovery-and-progress.md#r4-the-stuck-truck-is-saved), step R4.

## What is built

31 December 2026. A line in the settings of development builds, `LOADS`, "Stuck truck", off. `Runtime/Game/StuckTruck` builds it, `TestTrack` adds the part, `GameParts` gives it to the maps.

- **It stands beside the Forest Track,** 208 m along it, 5.5 m to the right of its middle and 40 cm below it, between the lay-by and the deep mud, looking back the way the player comes from and 20 degrees towards the road. Pulled from four places on the road it stays 2.5 m clear of the hut of the logging camp; with 12 degrees it brushed it. The same place on both maps: the
  first part of the large one is the same road.
- **Both maps show it** with a sign of its own, until it is free. `TrailerSign` now serves for both. Who comes within 45 m is told, once. It is saved from then on.
- **The winch pulls it out** as the player has it, by one of its three hooks. It counts as free on the level part of a road or on the field, upright, standing, on no cable, with no wheel in mud.
- **On the large map it keeps ground of its own** for as long as it is there, with `WorldStream.Hold`, as the trailer does ([decision 55](../architecture-decisions.md#55-on-the-large-map-every-body-that-may-leave-the-player-keeps-ground-of-its-own)).
  Way 1 below, sleeping beyond 88 m in any case, was not needed, and `LoneTruck` was not changed.
- **It keeps today's look,** also when "New truck" is on: that is the player's. A second new model in the picture has a cost that nobody has measured on a phone, and what this truck shall look like is the owner's to
  [decide](#for-the-owner-to-decide). It throws up mud and dust as today's truck does, makes no sound and does not shake the phone.
- **All that the player sees, hears and feels is their own truck's.** Whoever looks for it asks `PlayersTruck`: Unity gives any of the trucks to whoever takes the first one it finds, and with this one there that is the wrong one
  (**measured**). The look of the new truck and the self-driving tests did so. The test `own-truck` goes through every part of the game and names whoever holds a part of the stuck truck.
- **If somebody stands in its place** when it is switched on, it waits until they are 20 m away.
- **Switched off it is forgotten,** in the saved game too: switched on again it is back in its place. It is hidden and not thrown away, because its meshes and materials are its own. With the trial never on, nothing of it is built.

**Measured** by the test `stuck-truck`, on a computer, in the editor:

| | |
|---|---|
| Stands for a minute, usual map and large map | moves 0.3 and 0.0 mm; touches nothing, the next tree is 9.0 and 5.0 m from its middle |
| Pulled onto the road | 20 m of cable, 17 m of way, up to 49 kN, at most 1.9 m/s down the slope; it ends 1.8 m from the middle of the road, the own truck, 12.4 t with logs, moves 0.4 cm |
| Let go there, brake on | moves 0.3 cm |
| Building it, when it is switched on | 32 ms and 3.7 MB, without what the graphics driver takes |

**Stand-ins, each to be decided by the owner** ([below](#for-the-owner-to-decide)): the reason is only told, "a dead engine"; the place; the same truck in olive green, empty; its parking brake is on when no cable has it. Each is
one value or one line in `StuckTruck`.

**Not built:** the way to it on the road and on the map, a job, money (R5). Not measured: two awake trucks on a phone, what drawing the second one costs, and driving past at speed.

## What a player can do then

On the usual map a truck stands beside a road, sunk in and unable to drive on. The map shows it. The player drives there, stands where the own truck holds, hooks to it and pulls it onto firm ground. Then nothing more happens: a word says that it is free.

## What puts the truck there

| Way | Judgement |
|---|---|
| **A part of the game of its own, `StuckTruck` in `Runtime/Game`, which `GameParts` makes when the trial is on** | **Proposed.** One line in `GameParts`. It builds the truck with `VehicleBuilder` from the same description as the player's, sets it down with `SetDown`, and gives it to `LoneTruck` |
| In the scene | The scene is a shared file, and the truck would be there with the trial off |
| `WorldStream` or `RouteBuilder` | They make land. A truck is not land |

- **While the loading page is up,** not later: building a truck takes time that was not measured.
- **The place is data:** a road, metres along it, metres beside it, a heading. One place to begin with.
- **Why it stands there has to be told.** No mud on the map holds a truck with all axles driven: the [road test](parts-and-roads.md) got through everywhere. So "stuck in the mud" would be untrue for a sound truck. Its engine is broken, or it lies
  off the road where wheels do not help. That it has no driver and no engine running is what the game simulates.
- **It is where it was left at the next start.** Until R4 it gave up its place, and the page said so.

**The switch.** It is a line on the page `LOADS`, the sixth there; the list can be moved, and the test `interface-settings` finds every line at the largest text.

## The sign

`TrailerSign` already draws a sign for one thing that stands about, on the small map and the map page, and `DeliveryRun` shows the way to a trailer that was left. Both ask for the trailer by its type.

**Proposed:** the sign is given a place and a state instead of a `TrailerUse`, by the builder of the interface, and is used twice. A second class beside it would be the same code again. The sign goes when the truck stands free: on
firm ground, upright, and not on the cable.

## Ground under a truck that rolls

On the large map ground to stand on is certain only up to 96 m from the player. A truck that stands sleeps from 80 m on and needs none. One that still rolls or slides would fall through.

| Way | Judgement |
|---|---|
| **1. Beyond 88 m it sleeps in any case, whether it stands or not** | **Proposed.** One line in `LoneTruck`. It stops there where nobody sees it, and slides on when somebody comes back. 88 is 96 less the length of a truck |
| 2. A second place that keeps its ground | Comes with M3 for the trailer. Right for a trailer that is used; for a truck that lies about it costs ground, forest and memory all the time |
| 3. Its parking brake | Built, as a choice. It keeps it from rolling off, and from coasting into the winch. It does not stop one that slides on ice or steep mud, so it does not replace way 1 |

- **A player who jumps away,** to the start of a road, is 1,000 m off within one step. `LoneTruck` looks before every step of the physics, and the land is taken away between pictures; so way 1 is in time. A test has to show it.
- **A player who jumps near:** `WorldStream.Ready` lays the ground at once, before the truck wakes at 60 m.
- **Way 1 is a small untruth:** a truck that rolls down a long hill stops half way when the player drives off. On a cable that cannot happen: 40 m is all it has.

## What it costs

| | Known | Open |
|---|---|---|
| Processor, asleep | Nothing that stands out, [on a computer](driverless-truck.md#figures) | - |
| Processor, awake | 0.04 ms in a step on a computer, half as much again as with one truck. On the phone **one** truck takes 1.9 ms of a picture, of 2.5 that are [set aside](../roadmap.md#12-budgets-on-phones) | **Two awake trucks on a phone, before R3 is offered.** If one truck more costs half as much again there too, that is 2.9 ms: over the budget. This is a guess and no measurement |
| Graphics | Same meshes and shaders | A second truck in the picture, six materials more |
| Memory | - | Not measured. Meshes are made for each truck; sharing them between two of the same kind is the first thing to try |
| Loading | - | Time to build a second truck |

If two awake trucks are too much, the way out is cheaper code for both, never a simpler truck.

## Files

| New | Changed | Not touched |
|---|---|---|
| `Runtime/Game/StuckTruck`, a test `stuck-truck` | `GameParts` one line; `LoneTruck` way 1; `TrailerSign`, `SmallMap`, `MapView` by the interface | `GameSave`, `Core/Delivery`, `WorldStream`, `Towing/` |

## Tests

- With the trial off nothing is built, and `vehicle` ends as ever.
- It stands after 60 s as it was set down, empty and loaded.
- It is pulled out with today's winch from a place that can be reached, by a script. Else the place is wrong.
- Rolling when the player jumps 1,000 m away: it does not fall, and is where it was on coming back. On the large map.
- Driving past it at speed: no jerk in the time of a step when it wakes.

## For the owner to decide

1. **Why it cannot drive on:** a broken engine (proposed, it fits [damage](damage.md), which is on trial), or a place off the road.
2. **Where it stands.** Proposed: beside the Forest Track, near its deep mud, with firm ground within 40 m. In the road it would close the road, which is a [question of its own](recovery-and-progress.md#3-how-areas-open).
3. **What it looks like.** The same truck in another colour is a stand-in. A second model is a [task of its own](vehicle-asset.md).
4. **Whether its brake is on.** With the brake it stops when the pull ends. Without it, it rolls on towards the player's truck; that is what a truck with open gears does.
