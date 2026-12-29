# Sprint 01: production side by side

Ordered by the owner on 29 December 2026. What it brings and where it stands; the plan behind it is the [roadmap](../roadmap.md). Nothing here is finished because a
prototype of it exists.

| | Task | State | Where |
|---|---|---|---|
| 1 | Phases 1.1 to 1.4 tested and published | **Done** | [Testing](../testing.md), `main` |
| 2 | Borders between the simulation and its readers (0.12) | Built and tested, in `main` | [Architecture](../architecture.md) |
| 3 | Reference data (A1, A2), grip that depends on load (A8) | In `main`, **switched off**: switching it on changes how the truck drives and needs its own yes | [Reference data](../reference-data.md) |
| 4 | Interface in uGUI: menu, pause, settings, driving display, map, jobs, truck setup, receipt | First version in `main` for development builds; a release still uses the old one. Real fingers and speed with all pages open | `Runtime/Interface` |
| 5 | Memory that grows | Cause found: names for tools in development builds. The proof with a release is open | [Performance](../performance.md#where-the-growth-comes-from) |
| 6 | Savings on the graphics chip | Measured on the phone: fewer pixels save 20 %, STP is too dear, far trees matter little. Nothing changed in the game yet | [Performance](../performance.md#ways-to-a-cheaper-picture) |
| 7 | Truck model of our own | Prototype runs in Unity and follows the simulation; cost on a phone open | [Result](vehicle-asset.md#the-prototype-made-by-our-own-code), `trial/truck-model`, never merged as it is |
| 8 | Engine sound | In `main` for development builds, direction agreed by the owner; cost on a phone, volume and surroundings open | `Runtime/Sound` |
| 9 | Ground and forest | Prototype runs in Unity and changes nothing in the drive; cost on a phone open | [Result](sound-and-environment.md#the-prototype-of-ground-and-forest), `trial/ground-look`, never merged as it is |
| 10 | Unity 6000.3 | As fast as 6000.0, standing and driving; saved games, restarts, truck values pass on the phone; long runs open | [Result](unity-6.3.md) |
| 11 | A test run that checks nothing fails | In `main` | [Testing](../testing.md) |
| 12 | Name WILDGRADE and icon | Agreed by the owner, in `main`; the name is not checked against other games and companies | [Android build](../android-build.md) |

## The fifteen things asked for

As of 29 December 2026, evening. "In `main`" is not "finished": the last column says what is missing. Trials are not in `main`.

| | Asked for | What there is | What is missing |
|---|---|---|---|
| 1 | Phase 1.4 merged | **Done,** tested and published | - |
| 2 | Playable first interface | All pages in the real game with real values only; tested on a computer and on a Galaxy S23 Ultra. The old one can be switched back to and is what a release uses | Real fingers, speed with each page on a phone, the decision when releases use it |
| 3 | Simulation: architecture | Borders with a test that holds them; reference data; grip by load, switched off | The owner's yes to switch it on, which changes how the truck drives |
| 4 | Memory that grows | Cause found, in development builds only as far as the code shows | Proof with a release on the phone, 30 and 60 minutes |
| 5 | Savings on the graphics chip | Thirteen ways measured one by one | A choice, compared by eye while driving |
| 6 | Truck model of our own | A prototype in Unity with cab, moving parts, mud and three levels of detail | Fewer triangles, worn paint, a better cab, cost on a phone, a look at its likeness to real makes |
| 7 | Engine sound to play | In development builds, direction agreed; fades out while a page stops time | Cost on a phone, volume, wind and ground |
| 8 | Unity 6000.3 | As fast, standing and driving; saved games and restarts pass on the phone | Long and hot runs, battery, iOS |
| 9 | Vertical slice | [Where it stands](vertical-slice.md) | Most of it |
| 10 | Android build | Development build of everything together, tested on a Galaxy S23 Ultra | A release build on a phone |
| 11 | Real screenshots | Interface, truck and ground, from Unity; the menu from a real phone | The other pages from a real phone |
| 12 | Automated tests | [Below](#tests-of-all-finished-branches-together) | - |
| 13 | Results from a real phone | Picture, clock, saved games, restarts, both Unity versions | Everything marked "phone" above |
| 14 | Documents and Git | Everything finished is in `main`, no trial is | - |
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
| On a Galaxy S23 Ultra ([lines](../results/2026-12-29-galaxy-s23-ultra-seven-branches.txt)) | 93 of 93 checks pass, no crash; 60 frames a second on three of four routes and in mud; the fourth route was not reached. The main thread takes 1.2 to 1.4 ms more than in phase 1.4, explained later that evening by the old buttons ([figures](../performance.md#the-seven-branches-of-sprint-01-together)). Real fingers not tested |

**Later that evening with the new pages and the corrections of garbage and camera:** without Unity all pass; in Unity on a computer 338 of 338 in 23 groups
([lines](../results/2026-12-29-computer-with-new-pages.txt)), drive the same to the bit. On a Galaxy S23 Ultra 236 of 237
([lines](../results/2026-12-29-galaxy-s23-ultra-wildgrade.txt)), no crash, progress untouched. The one that failed counted the automatic save, about 20 KB
every 30 s, as garbage of the interface; corrected, it passes there: a save makes 19.9 KB, the interface 0 KB, standing, driving and on every page. **The garbage in bursts while driving is gone.** Not run on the virtual phone, because the computer had no memory for it.

**Found on the virtual phone and put right:** behind the menu the truck of a saved game was drawn without its wheels, because they glide to their place with the time of the game, which stands still there.
**Put right too:** bursts of garbage while driving with the new interface. The check judges the mean as well since.

### What was open before the branches went into `main`

- ~~The longer main thread on the phone.~~ Explained: the older drive left out the old buttons. Measured alike, the branches cost 0.1 to 0.2 ms ([figures](../performance.md#the-seven-branches-of-sprint-01-together)).
- ~~Garbage in bursts from the new driving display.~~ Put right (route search, mud, display) and measured on the phone.

## Risks

- **The ground still looks like a prototype** and is the largest gap to the [visual direction](../visual-direction/README.md). A prototype closes part of it; its cost on a phone is not known, and it is not in the game.
- **Trials wait beside `main`:** truck model, ground, wheels and ruts. The longer they wait, the more they grow apart.
- **One phone, not always free.** Everything about speed, heat, battery and touch depends on it; a slower phone was never measured.
- **Memory of the development computer.** Timing checks fail when other projects fill it; such a result is repeated, never explained away.
