# The next two weeks: what runs side by side

**31 December 2026,** for 1 to 14 January 2027. **A proposal.** It orders the pieces of [recovery and progress](recovery-and-progress.md), [map cells](map-cells.md) and [picture and heat](picture-and-heat.md) with what is being built already. **The order counts, not the days:** how long
a piece takes was not estimated. All that waits for the owner stands on [one page](open-decisions.md).

## What limits us

- **Two that write code at the same time,** any number that only read, plan or design ([rule](../../.claude/rules/workstreams.md#sessions-and-agents)).
- **One Unity at a time** on the machine. So tests are the narrow place, not writing: beside a piece that needs many Unity tests goes one that is tested without Unity.
- **The owner's time:** a yes for `main`, an hour or two with a phone, an ear, a hand on the wheel.
- **No change of the driving** gets into anything but a trial without a yes.

## The files that collide

Counted from what the pieces have to touch. Two pieces in the same line never run at the same time.

| File | Wanted by | Rule for these two weeks |
|---|---|---|
| `Options`, `SettingsPage`, `Texts` | Every new trial. **Both branches of today change `Texts`** | One small commit for a new option, at once and first; the other branch takes it over before going on. The number of an option is given out once and never used again |
| `GameParts`, `TestTrack` | R3, M2, M3 | One at a time, in the order of the list below |
| `GameSave`, `Saving/` | R4, M6 | R4 first. No new version for either |
| `TruckController`, `VehicleBuilder` | Differentials, R2 | The same builder, one after the other |
| `Winch`, `Core/Winch`, `Towing/` | R1, R6 | The same builder |
| `RutStore`, `RouteRuts`, `MudField` | Ruts on `trial/day-game`, M6, M7 | The same builder |
| `WorldStream` | M3, R8 | M3 first |
| `Core/Land`, `Core/Delivery` | M2, M4, R5 | One after the other; R5 and M4 both change what a job is, so their plan is agreed together |
| `PhoneQuality`, `PictureLevel` | H3, H5 | One builder |
| `tools/`, `DevTools/CheckMode` | H1, every new test | H1 first |
| `CHANGELOG`, `docs/testing.md`, `docs/roadmap.md` | All | Own lines only; put together when branches are joined |

## First: join what is there

1. `trial/day-sim` (differentials, faults of the trailer) and `trial/day-game` (ruts, garage, trials off in releases) are finished and reported.
2. They are joined into one state. **The full tests run on that state, once,** when the owner is back.
3. The owner decides what goes into `main` ([decision 1](open-decisions.md#1-what-of-the-collected-trials-goes-into-main)). New branches begin from there. Until then they begin from the joined state, and that is written into their plan.

## Two builders

R, M and H are the steps of the three plans.

| | Builder 1: simulation and recovery (A, F) | Builder 2: world, speed, tools (D, G) | Do they touch? |
|---|---|---|---|
| **Week 1** | **R1** The winch pulls the trailer | **H1** What the phone session needs: clock, headroom, levels by turns, settings at the start | No |
| | Two masses on one cable, tested without Unity, come first | **H2** Same drive on every level | No |
| | | **M1** Memory by kind, as a test. Brings in `perf/memory-by-category` | No |
| **Week 2** | **R2** A truck without a driver, in a test | **M2** Heights and map picture from a file | No |
| | **R3** One stuck truck to find and pull out | **M3** The trailer on the large map | **Yes: `GameParts`, `Towing/`.** M3 waits for R1, and goes in before R3 |
| | Which part gets up which road: drives of what exists | **H3** Easing off, off by default | No |

If one builder is free early: the test drives with each part on each road (R), or the change without a jump between coarse and fine ground (part of M8). Both touch nothing the other needs.

**Beside them, without writing code:**

- Bring the [roadmap](../roadmap.md) and the [next tasks](next-tasks.md) up to the state of the code. Known to be behind: the borders (N3) and reference data (N4) are in `main`; D4 in the [debts](../technical-debt.md) says there is no setting for weaker
  phones, and a first one exists in development builds; the numbers 28 and 30 stand twice in the [decisions](../architecture-decisions.md).
- A search for sources: how hard a stuck truck of 9.5 t has to be pulled out of mud, and where a real one is hooked. R1 to R3 need it to be judged.
- A plan for roads that meet (M4) together with a job without cargo (R5), because both change `Core/Delivery`.
- A one-page brief for the person who shall model one wheel (V3), ready to be sent when the owner says yes.

## What waits for the owner

| Waits | For | Until then |
|---|---|---|
| Anything into `main` | [1](open-decisions.md#1-what-of-the-collected-trials-goes-into-main) | Joined on a branch, tested |
| H4, H5, every word about speed and heat | [2](open-decisions.md#2-the-next-session-on-a-phone) | H1 to H3 are prepared |
| Unity 6000.3 | [3](open-decisions.md#3-unity-version) | Nothing that only the new version has |
| Trials of the driving switched on | [5 to 9](open-decisions.md#the-driving), after 3 | They stay trials |
| R5 and all after it | [14 to 16](open-decisions.md#the-game) | R1 to R4 |
| M4: names, pay | [28](open-decisions.md#28-pay-for-long-ways-names) | M1 to M3 |
| Steps of the truck model from V3 on | [4](open-decisions.md#4-the-truck-model) | The brief |

**When the owner has one day,** this order gets the most out of it: the results of the full tests and decision 1 in the morning; then part C of the session, which needs no hands; then parts A and B; decisions 5 to 8 with the game in hand while the phone cools down.
Those are drives of a few minutes on a computer or a second phone, never on the one that is being measured.

## If something goes wrong

- **The full tests find a fault in the joined state:** both builders stop new pieces until it is found. A second pile on top of a broken one costs more than a lost day.
- **Unity runs out of memory:** the tests without Unity go on, the Unity tests run one by one. Nobody starts a second Unity.
- **R1 swings up:** it ends as a result that is written down, and builder 1 goes on with R2 in a test.

## Done after two weeks

- [ ] One joined state, all tests passed, and an answer to decision 1
- [ ] The winch pulls out a trailer, with a test for it
- [ ] A test that says which kind of content fills the memory, on both maps
- [ ] A phone session that can start within ten minutes, or its results
- [ ] The large map starts from a file and keeps its ground under a trailer
- [ ] No value of the driving changed, `vehicle` ends with `d65aef70`
