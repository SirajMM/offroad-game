# What one step of the physics costs

**31 December 2026,** workstreams A and G of the [roadmap](../roadmap.md): milestones A5 and G3, and what several vehicles would need. On the S23 Ultra a step takes
[0.94 ms on average](../performance.md#phase-14), and 2.5 ms of a picture are set aside. Nobody knew which part of it costs what.

**Measured on a computer, not on a phone:** the editor with scripts compiled as for a release, i5-12400. The shares help to decide where to look. How large each part is on a phone, with IL2CPP and an ARM processor, is **not known**.

## Where the time goes

Test `step-cost`. µs a step, the middle of five rounds. One step is timed from the first script to the next step, only where two fall into one picture. Before anything was changed; [all rows of all runs](../results/2026-12-31-computer-step-cost.txt).

| | Whole step | All scripts | Unity's physics and the rest |
|---|---|---|---|
| Standing on the field | 89 | 41 | 48 |
| Driving on the field | 86 | 40 | 45 |
| Forest Track | 132 | 79 | 53 |
| Rock Canyon | 130 | 79 | 51 |
| Mud | 429 | 363 | 66 |

| Part, for all six wheels | Field | Routes | Mud |
|---|---|---|---|
| The thirty rays | 13 | 16 to 18 | 15 |
| Finding the ground: the rays, and what is made of them | 21 | 54 to 58 | 24 |
| Of it, asking what the ground is made of | 0.1 | **35** | 0.1 |
| Engine, gears and tyres, all substeps | 7 | 7 | 7 |
| Sinking | 0.9 | 1.0 | 1.1 |
| Springs, dampers, bars | 0.5 | 0.5 | 0.5 |
| The twelve pushes on the body | 1.3 | 1.3 | 1.3 |
| Writing down what others may read | 0.1 | 0.1 | 0.1 |
| **Pressing the mud, when all six roll and press** | - | - | **915** |

- **Our own calculation is small.** Engine, gears, tyres, springs and sinking together: 9 µs, a tenth of a step on the field. Without Unity, on .NET 10, 3 to 4 µs. A cheaper formula there is not worth a risk.
- **Half of a step is Unity's own,** and more is the rays. No line of ours makes that cheaper.
- **Two places were waste:** the ground of a route was worked out anew in full for each wheel, and the whole patch of mud for every wheel that pressed a few cells of it.

## What was taken out

Each a commit of its own, so each can be taken back alone. Measured one after the other in one go, with the state before them first and last: the two agree within 3 %. µs a step, the middle of five rounds, lowest and highest behind it.

| State | Driving on the field | Forest Track | Rock Canyon | Mud |
|---|---|---|---|---|
| Before, first | 88.0 (86 to 91) | 132.2 (130 to 146) | 129.7 (129 to 132) | 427.8 (416 to 444) |
| 1. The ground of a road is asked for once | 89.4 | **122.8 (120 to 124)** | **123.1 (120 to 135)** | 437.8 |
| 2. The picture of the mud: only what changed | 87.7 | 121.0 | 122.4 | **244.1 (238 to 252)** |
| 3. Pressing: only the cells under the tyre and its banks | 88.8 | 121.1 | 122.7 | **228.6 (226 to 242)** |
| 4. The five directions of the rays are kept | 87.3 | **117.2 (113 to 120)** | 117.6 (113 to 135) | 226.2 (205 to 234) |
| Before, last | 88.2 (87 to 89) | 132.4 (129 to 140) | 131.4 (131 to 136) | 417.7 (401 to 454) |

**Forest Track 11 % less, Rock Canyon 10 %, mud 47 %. On the field nothing that stands out of the noise.** By the part each one touches, where there is less noise:

| | Part, for six wheels | Before | After |
|---|---|---|---|
| 1 | What the ground is made of, on the two routes. In the middle of a road the ground is known without working out the hills beside it | 35 | 25 |
| 2 | Pressing the mud. The mesh is written and sent only when a cell has another height than was last shown | 910 | 273 |
| 3 | The heights of the mud alone. Rows end where tyre and banks end; loose earth is asked whether it stands before it is worked out | 317 | 252 |
| 4 | Finding the ground on the field: sine and cosine of five fixed angles | 21.2 | 17.6 |

- **Saving 2 costs memory:** one number for each cell to know what was shown last, 190 KB for a patch of 12 by 40 m.
- **Later the same day: which road is near a place** is kept as stretches, from one point to another, and no longer point by point. The same heights and grounds to the bit at 2.4 million places, and the ground under six
  wheels takes 3.5 to 5.3 µs instead of 4.4 to 5.6 on the four routes of the usual map (without the game, .NET 10, fully compiled, both measured alike). It was done for the memory: 0.4 instead of 4.6 MB on the large map, 0.1 instead of 0.9 on the usual one.
- Saving 4 is small and partly a matter of the editor's compiler. On a phone it may be nothing.
- Pressing when all six wheels press is the worst case. The truck in the mud of the first table did not press with all of them.

## Bits

The rule was: the same results to the bit, or it stays out.

| Check | Result |
|---|---|
| `vehicle`, the scripted drive | `d65aef70`, twice |
| `winch-trees` | `e8467164 0a87f33a 8a80b0a3 ac994493 9ad6ba58`, as before. Since 1 January another number, [not because of the winch](../results/2027-01-01-computer-put-down.md) |
| `step-cost`: heights of the land, grounds, ruts, picture of the mud | `b0b9472b 2a776a09 22a30ced 9580593e` in all six runs above |
| Without Unity: ground at 826,604 places on the usual land and 397,610 on the large map, asked the old way and the new | None differs |
| Without Unity: 60,000 presses into the mud, old code against new | None differs. A shorter run of it is kept as a test |
| `part-roads-forest`, `-field` | Every truck gets as far as before, times within 0.2 s; only the cross ruts, on the edge of falling, end differently now and then. **No proof to the bit:** this test [differs as much from itself](parts-and-roads.md#how-far-to-trust-it) |
| `save-ruts`, `interface-trials`, `drive` | Passed |

**On a phone that is not shown.** Unity's compiler there is another one (IL2CPP), and it may round elsewhere when a method changes, as [Mono does](../technical-debt.md). The checks above are from the editor.

## What a second truck would cost

**Worked out from the parts above, not measured.** Its own calculation comes to about 30 µs a step on the field and 55 on a route, after the savings: finding the ground 18 to 45, engine and tyres 7, the rest 4. To that comes its body in Unity's
physics, which was not measured alone. A trailer has no engine, but its wheels ask for the ground as well. So the ground under the wheels, not the engine, decides how many vehicles fit. A truck that sleeps costs none of this
([truck without a driver](driverless-truck.md)).

## For the owner: what more would bring, and what it would cost

Milestone A5. **Nothing of this was built.** First measure on a phone, with this same test, whether a step is too dear at all: 0.94 ms is within the 1.2 ms of the [targets](../performance.md#targets), so today nothing asks for it.

| Way | Could save, on this computer | Costs and risks |
|---|---|---|
| The rays of all wheels in one batch, `RaycastCommand` | At most the 13 to 18 µs of the rays, less what handing them over costs. With one truck probably little; with three trucks more | Works [on other threads](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/raycastcommand), and the step has to wait for it. The page does not say that hits are the same as those of `Physics.Raycast`; that has to be shown. All wheels must be asked before the first one is moved: the order inside a step changes |
| Burst for the mud | Most of what pressing still costs | Fits best: plain numbers in arrays. [Rounds the same everywhere](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/compilation-burstcompile.html) only in its strictest mode, on 64 bit. The ruts would come out other than today's in the last digit: a new reference. Core would need a border for it, since it may not use Unity |
| Burst for engine and tyres | At most 7 µs | Core is made of classes, which [Burst does not take](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/csharp-type-support.html): writing anew what works. **Not worth it** |
| Fewer steps a second, fewer substeps, fewer rays | A half and more | Changes how the truck drives. **Not proposed** |

**Proposed:** none of it now. If the phone shows that several vehicles are too dear, the rays first, then the mud.

## Left as it is

- **Beside the roads** the ground still works out three heights for each wheel to know how steep it is. A cheaper way gives other bits.
- **The rays cannot be shared:** each of the five starts elsewhere, and so do the wheels.
- **Garbage:** none in any part, counted as the quietest of nine times, because the counter sees all threads.

## Running it

`step-cost`, about 2 minutes. It fails when a step makes garbage. It names the heights, grounds, ruts and picture of the mud with a number each: two states with the same numbers give the same ground.
