# Sprint 01: production side by side

Ordered by the owner on 29 December 2026. What it brings and where it stands; the plan behind it is the [roadmap](../roadmap.md). Nothing here is finished because a
prototype of it exists.

| | Task | State | Where |
|---|---|---|---|
| 1 | Phases 1.1 to 1.4 tested and published | **Done** | [Testing](../testing.md), `main` |
| 2 | Borders between the simulation and its readers (0.12) | Built and tested, waits for a yes | `feature/truck-state` |
| 3 | Reference data (A1, A2), grip that depends on load (A8) | Built, switched off, waits for a yes | `feature/reference-data` |
| 4 | Interface in uGUI: menu, pause, settings, driving display | First step built and tested, waits for a phone and a yes; map, jobs, truck setup and receipt are still the old pages | `feature/interface-base` |
| 5 | Memory that grows | Cause found: names for tools in development builds. The proof with a release is open | [Performance](../performance.md#where-the-growth-comes-from) |
| 6 | Savings on the graphics chip | Measured on the phone: fewer pixels save 20 %, STP is too dear, far trees matter little. Nothing changed in the game yet | [Performance](../performance.md#ways-to-a-cheaper-picture) |
| 7 | Truck model of our own | Prototype runs in Unity and follows the simulation; cost on a phone open | [Result](vehicle-asset.md#the-prototype-made-by-our-own-code), `trial/truck-model`, never merged as it is |
| 8 | Engine sound | Direction agreed by the owner; cost on a phone, volume and surroundings open | `feature/engine-sound` |
| 9 | Ground and forest | Prototype runs in Unity and changes nothing in the drive; cost on a phone open | [Result](sound-and-environment.md#the-prototype-of-ground-and-forest), `trial/ground-look`, never merged as it is |
| 10 | Unity 6000.3 | As fast as 6000.0, standing and driving; saved games, restarts, truck values pass on the phone; long runs open | [Result](unity-6.3.md) |
| 11 | A test run that checks nothing fails | Built | `fix/empty-test-run` |

## The fifteen things asked for

As of 29 December 2026, late afternoon. "Built" is not "finished": nothing below is in `main` except the first line.

| | Asked for | What there is | What is missing |
|---|---|---|---|
| 1 | Phase 1.4 merged | **Done,** tested and published | - |
| 2 | Playable first interface | Menu, new game, settings, loading, pause, driving display in the real game; real values only; tested on a computer and as an Android app on a virtual phone. The old one can be switched back to and is what a release uses | Map, jobs, receipt and truck setup in the new look (being built), speed and touch on a phone, the owner's yes |
| 3 | Simulation: architecture | Borders with a test that holds them; reference data; grip by load, switched off | The owner's yes to switch it on, which changes how the truck drives |
| 4 | Memory that grows | Cause found, in development builds only as far as the code shows | Proof with a release on the phone, 30 and 60 minutes |
| 5 | Savings on the graphics chip | Thirteen ways measured one by one | A choice, compared by eye while driving |
| 6 | Truck model of our own | A prototype in Unity with cab, moving parts, mud and three levels of detail | Fewer triangles, worn paint, a better cab, cost on a phone, a look at its likeness to real makes |
| 7 | Engine sound to play | In development builds, direction agreed; fades out while a page stops time | Cost on a phone, volume, wind and ground |
| 8 | Unity 6000.3 | As fast, standing and driving; saved games and restarts pass on the phone | Long and hot runs, battery, iOS |
| 9 | Vertical slice | [Where it stands](vertical-slice.md) | Most of it |
| 10 | Android build | Development build of all seven branches together, tested on a virtual phone | A real phone |
| 11 | Real screenshots | Interface, truck and ground, from Unity | From a real phone |
| 12 | Automated tests | [Below](#tests-of-all-finished-branches-together) | - |
| 13 | Results from a real phone | Picture, clock, saved games, restarts, both Unity versions | Everything marked "phone" above |
| 14 | Documents and Git | Each branch carries its own; `main` untouched since it was published | - |
| 15 | Risks and what comes next | [Below](#risks) | - |

## Tests of all finished branches together

29 December 2026, one state made of the six branches `feature/truck-state`, `feature/reference-data`, `feature/engine-sound`, `fix/empty-test-run`, `docs/visual-direction` and
`docs/sprint-01`, put together for the test only.

| Where | Result |
|---|---|
| Without Unity | 204 of 204 pass |
| In Unity on a computer, all 22 groups ([lines](../results/2026-12-29-computer-all-branches.txt)) | 222 of 223 at first. The one that failed measures what saving costs; the computer had no memory left and stood still for up to 2 s. **Repeated with memory free it passes:** at most 0.06 ms |
| As an Android app on a virtual phone, 11 groups ([lines](../results/2026-12-29-emulator-all-branches.txt)) | 110 of 111, no crash. **One fails: "reading costs no garbage", -64 bytes.** The check was wrong, and worse than it looked: the counter it used stays at 0 in Unity on a computer even when 10,000 objects are made, so its passes there proved nothing. **Put right** on `feature/truck-state` with Unity's own recorder and a control that makes garbage on purpose: 0 objects in 10,000 looks, on the computer and on the virtual phone |
| On a real phone | Only the engine sound branch was started there. Not tested together |

**The same evening with the interface, seven branches:**

| Where | Result |
|---|---|
| Without Unity | 205 of 205 pass |
| In Unity on a computer, all 22 groups ([lines](../results/2026-12-29-computer-seven-branches.txt)) | 287 of 288 at first. The restart test holds a fixed list of the game's parts and did not know the two of the new interface; its list was corrected, repeated, passes. Drive the same to the bit |
| As an Android app on a virtual phone, 13 groups ([lines](../results/2026-12-29-emulator-seven-branches.txt)) | 186 of 186, no crash |
| The app used by touch there | Menu, Continue, pedal, back, home and back into the app do what they should |
| On a Galaxy S23 Ultra ([lines](../results/2026-12-29-galaxy-s23-ultra-seven-branches.txt)) | 93 of 93 checks pass, no crash; 60 frames a second on three of four routes and in mud; the fourth route was not reached. **The main thread takes 1.2 to 1.4 ms more than in phase 1.4,** not explained ([figures](../performance.md#the-seven-branches-of-sprint-01-together)). Real fingers not tested |

**Later that evening with the new pages and the corrections of garbage and camera:** without Unity all pass; in Unity on a computer 338 of 338 in 23 groups
([lines](../results/2026-12-29-computer-with-new-pages.txt)), drive the same to the bit. On a Galaxy S23 Ultra 236 of 237
([lines](../results/2026-12-29-galaxy-s23-ultra-wildgrade.txt)), no crash, progress untouched. The one that failed counted the automatic save, about 20 KB every 30 s, as garbage of the interface; the
check is corrected and waits to be run on the phone. **The garbage in bursts while driving is gone:** 0 KB in all but the frame of that save. Not run on the virtual phone, because the computer had no memory for it.

**Found on the virtual phone and put right:** behind the menu the truck of a saved game was drawn without its wheels, because they glide to their place with the time of the game, which stands still there.
**Open:** while driving, the new interface has more frames with a burst of garbage than no interface at all (mean 5.9 against 1.2 KB a frame; the median is 0 in both). Its cause is being looked for; the check has to
judge the mean as well.

### Open before the branches go into `main`

- **The longer main thread on the phone.** The drive used the old interface, so the new driving display is not shown to be the cause; the physics accounts for about 0.1 ms of it. Sound, heat and the rest have to be
  measured apart, at the same warmth and on the same way, with mean, 95 % and worst values and not only frames a second. On a phone only with the owner's yes.
- ~~Garbage in bursts from the new driving display.~~ Put right (route search, mud, display) and measured on the phone.

## Risks

- **The ground still looks like a prototype** and is the largest gap to the [visual direction](../visual-direction/README.md). A prototype closes part of it; its cost on a phone is not known, and it is not in the game.
- **Seven finished branches wait beside `main`.** The longer they wait, the more they grow apart. They fit together and were tested as one.
- **One phone, not always free.** Everything about speed, heat, battery and touch depends on it; a slower phone was never measured.
- **Memory of the development computer.** Timing checks fail when other projects fill it; such a result is repeated, never explained away.
