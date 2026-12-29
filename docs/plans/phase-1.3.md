# Plan for phase 1.3: jobs, cargo and ground as data

**Agreed by the owner on 29 December 2026.** Built on the branches `feature/cargo-data`, `feature/job-data` and `feature/ground-data`, each on
top of the one before, on phase 1.2 (`feature/vehicle-data`). In `main` since that day, not tested on a phone. Pay, jobs and driving stay exactly as
they are. Facts are **from the code** unless marked, and describe the state before this phase.

## Why

Eight jobs, six kinds of cargo and twelve kinds of ground are written into the code. A new job needs a programmer, and some links
between the parts are hidden:

| What | Where it is today | What can go wrong |
|---|---|---|
| Jobs: ID, title, cargo, from, to | Lines in the constructor of `Jobs` (Core) | A new job means new code |
| Cargo: mass, height, how fragile, pieces | Fixed objects in `Cargo` (Core) | Has no ID. Rock samples and supplies are both `Crates`, so the kind says only how it looks |
| Places | `Jobs`, by the **number** of a route | Another order of the routes moves every place |
| What stands at a place: hut, drums, logs | `Props.Place`, by the **shown name** | Renaming "Quarry" on screen makes its buildings vanish, without an error |
| Pieces that fall off | `Cargo.Pieces`, and once more in `CargoBed` | Two numbers for one thing: the weight of a fallen piece is wrong when they differ |
| Ground: grip, sliding, rolling, sinking | Fixed values in `Surface` (Core) | Asphalt, wet asphalt and ice are used only by tests |
| Colour of a road | The **place in the list** `Ground`, given to the shader | Another order changes the picture |

## Aim

Jobs, cargo, places and ground are lists in assets, as the truck is since phase 1.2. Everything names everything else by an ID.
The tests without Unity read the same files.

**Not in this phase:** new jobs, cargo or places for players; changed pay, grip or any other value; routes and hills as data; the
rules for pay, time and damage, which are rules and stay in Core; shaders; the shapes of cargo and buildings; new packages.

## The ways compared

Documentation of Unity 6000.0 read on 29 December 2026. The choice between code, ScriptableObject, JSON, Addressables and ECS is made in
[decision 22](../architecture-decisions.md#22-a-truck-is-a-plain-description-in-core-kept-in-a-unity-asset) and its reasons hold here
too. New is how the lists are cut:

| Way | Judgement |
|---|---|
| **Three assets, each with one list; links by ID** | **Proposed.** `Cargo`, `Work` (places and jobs) and `Grounds`. Small, easy to compare in Git, and the tests can read the links |
| One asset for each job, cargo and ground, linked by dragging | Unity's usual way, and good with hundreds of entries. Here 31 small files, and links as Unity's own numbers, which the tests without Unity cannot follow |
| Jobs that hold their cargo directly | Does not work: Unity stores a shared object [once for every place that uses it](https://docs.unity3d.com/6000.0/Documentation/Manual/script-serialization-rules.html), so one cargo would become many copies |

What an ID costs: a wrong one is only noticed by a check. So the check is part of the work: at the start, in the menu, before a build
and in the tests.

## Sections

Each has a branch of its own, can be taken back alone, and ends with all tests of phases 1.1 and 1.2 passing. Cargo and jobs come
first: they do not touch the physics, and they are what new content needs. Ground comes last because every wheel uses it.

| | Section | Done when |
|---|---|---|
| 1 | **Hold on to today's figures,** before anything moves: six cargos, five places, eight jobs with distance, time, pay and bonus; twelve grounds; the ground at every metre of the map; a drive on each ground. All as bits | The lists are in the repository, and two runs give the same |
| 2 | **Cargo:** description with ID in Core, asset, look named separately (`CargoKind`). The number of pieces is checked against what the bed shows | Same six cargos, same damage, same weight on the bed |
| 3 | **Places and jobs:** a place names its route by ID and its buildings by a key, not by its shown name. A job names cargo and places by ID. Distance, time and pay are still worked out by the same rules | All eight jobs equal to the bit; a renamed place keeps its buildings |
| 4 | **Ground:** the list replaces the fixed values. Looked up once at the start, then by number: a wheel must not search for text | Same ground at every metre, same drives to the bit, no slower and no garbage (measured) |
| 5 | Documents, builds, emulator | As in phase 1.2. The phone stays open until it is offered |

## Checks

- **Equal:** every value and result of section 1, the drive of phase 1.2 (`vehicle`), the four routes and eight jobs in Unity.
- **Old saved games:** the [file of phase 1.1](../../Tests.Headless/saves/phase-1.1.save), and one from phase 1.2 with a job running. Both
  come back the same, byte for byte. Job IDs do not change; cargo and places are not saved, so they need no upgrade.
- **Refused, with the reason on the start page:** no list, an empty list, an ID twice or with wrong letters, a job with an unknown
  cargo or place, from and to the same, an unknown route, a mass, grip or height that cannot be, sliding grip above full grip, a number
  that is no number, pieces that do not match the bed.
- **Proof that it is data:** a cargo, a place and a job that only the test knows can be taken, driven, paid and saved.
- **Play never changes an asset,** as with the truck.

## Risks

| Risk | Against it |
|---|---|
| A value changes on the way | Section 1 first; compared as bits after each section |
| A job disappears from old saved games | IDs are compared with the fixed list in `SaveUpgrade`; a missing one fails the tests |
| Roads change colour | The list `Ground` that the shader uses keeps its order; a test holds it |
| Looking up the ground costs time in each of 100 steps a second | By number, not by text; measured before and after with `timing` |
| A fault found later on the phone in phase 1.1 or 1.2 | Fixed there first, then carried over |

## Decisions for the owner

1. **The structure:** three assets with lists, linked by IDs. This changes the architecture, so it needs a yes.
2. **The order:** cargo, jobs, ground. Ground stands alone and could come first; cargo has to come before jobs.

Both were agreed.

## State on 29 December 2026

| Section | State |
|---|---|
| 1 Hold on to today's figures | Done: [56 lines](../../Tests.Headless/content.values.txt), a saved game of phase 1.2 and what all 261 surfaces of the scene are made of |
| 2 Cargo | Done. Unlike planned the number of pieces is not checked against the bed but gone from the list: it is counted where the pieces are made |
| 3 Places and jobs | Done. Added: a running job goes on after the lists were turned round and everything renamed, and is paid once |
| 4 Ground | Done. A physics step costs the same: 0.18 ms after, 0.17 to 0.18 ms before, measured on a computer side by side, twice. Garbage on the emulator: median 3.1 KB a frame, before 3.1 to 4.5 |
| 5 Documents, builds, emulator, phone | Done. The phone together with [phase 1.4](../testing.md#phase-14-the-map-and-the-start-taken-apart) |
