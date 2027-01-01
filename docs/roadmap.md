# Master roadmap

The way from today's prototype to the [vision](vision.md): a complete, ultra-realistic off-road simulation for phones.

**Approved by the owner on 29 December 2026, with conditions.** Workstreams move side by side instead of one part after the other. All earlier
milestones are still here, in their own words, and none may be dropped.

| Allowed now | Needs a yes of its own |
|---|---|
| Phone checks, measuring | Every merge into `main` |
| Trying Unity 6000.3 in a separate copy | Changing the Unity version of the project |
| Design of the interface, trials that stand apart | Building the real interface |
| Research on truck model, sound, landscape; trials | Buying anything; a change of the physics or its timing; large rewrites |

**How to read it.** Every milestone has a number that never changes. **(V)** was added when the first roadmap was compared with the vision, on
28 December 2026; **(N)** is new on 29 December 2026. A milestone is a goal, not a design: each needs a plan and the owner's yes.
Dates are not set.

| State | Means |
|---|---|
| Done | In `main` and tested |
| Done, phone open | In `main`, tested on a computer and an emulator, not on a phone |
| Built | On branches, tested, not in `main` |
| Partly | Some of it works |
| Open | Not begun |

## 1. The simulation: every milestone

Nothing here may be cut or made simpler: [vision](vision.md#the-simulation-is-never-cut).

**Where it stands** (from the code):

| Capability | Today | Missing | Milestones |
|---|---|---|---|
| Vehicle physics of our own | Works, 100 steps a second, same bits every time | Checked against real measurements only in part | A1, A2 |
| Tyres that bend and grip | The tread stretches and slides; softer with less pressure | The shape does not bend; no width, no side of the tyre | A6, A9 |
| Grip that depends on load | Missing | Everything | A8 |
| Suspension and twisting axles | Springs, dampers, bump stops, anti-roll bars | Solid axles | A7 |
| Weight that shifts, centre of mass | Works, cargo changes both | Checked against calculation | A13 |
| Engine and drivetrain | Torque curve, clutch, drag, losses | Stall, reference curves | A1, A10 |
| Gearbox and differentials | Automatic gears, low range, all-wheel drive, lock | Manual gears, other kinds of differential | A10, A11 |
| Winch | Pull, stall, cable length, saved | Cable that bends around things | A12 |
| Cargo | Weight and damage | Movement | A12 |
| Ground that deforms | In mud, in four patches | Everywhere else | D1, D2, A14 |
| Mud, snow, sand, wet soil | Each its own grip, sinking and drag | Ruts outside mud, moisture | D1, A14, A15 |
| Water | Missing | Everything | A16, D3 |
| Fuel and damage | Missing; on trial both | Where fuel is had, repair | A10 |
| A world that stays | Truck, job, cargo, winch | Ruts, moved things, water | A18 |

### A. Simulation engine

| | Milestone | State | Needs |
|---|---|---|---|
| A1 | **(V)** Reference data: engine curves, tyre and soil measurements with sources, instead of values set by judgement | Partly: 51 figures with a source, and for every value of the truck it is said whether it has one ([list](reference-data.md)). Winch, clutch and gear changes are judged | - |
| A2 | **(V)** Automatic comparison with that data, with limits for how far off each figure may be | Built: every figure with a source is compared in the tests, 35 of 51 inside their limits | A1 |
| A3 | **(V)** A test that driving is the same on every quality level and at low frame rates | Built: same on the three levels, with slow frames, and with the picture changing all the way; the phone is open | G1 |
| A4 | Shorter longest physics catch-up after a slow frame (now up to 33 steps) | Open | Phone |
| A5 | **(V)** Decide how several threads fit with Core: Jobs and Burst cannot use its classes, and Core may not use Unity. Only once a measurement shows the need | Open; a step taken apart on a computer, and what each way would bring ([figures](plans/step-cost.md)) | Phone, T6 |
| A6 | Wheels with width and side contact | On trial, switched off ([figures](plans/tyre-contact.md)) | A2 |
| A7 | Real solid axles | First step on trial, switched off ([figures](plans/solid-axles.md)); second, the rear axles share their load, on trial too ([figures](plans/rear-axles.md)) | A2 |
| A8 | Tyres that lose some grip per kilo under heavy load | On trial, switched off ([figures](plans/tyres.md#a8-grip-that-depends-on-load)) | A1, A2 |
| A9 | **(N)** Tyres that bend: a footprint that grows with load and with less pressure, and a side that gives way | On trial: a side as stiff as a measured one, the load that moves with it, rolling loss by a measured law; the footprint, held against five measured tyres and a measured rut, only in the soils on trial. `Softness` still decides grip and sinking ([plan](plans/bending-tyres.md)) | A6, A8 |
| A10 | Manual gears, engine stall, fuel, damage | On trial, switched off: gears by hand, an engine that stalls, a tank that counts, or weighs and runs empty ([plan](plans/engine-stall.md)), and [damage](plans/damage.md) | A2 |
| A11 | **(N)** Several kinds of differential and transfer case, as data of the truck | On trial, switched off; no truck has them ([plan](plans/differentials.md)) | A10 |
| A12 | **(V)** Loose cargo that shifts, trailers with a real coupling, a winch cable that bends around things | Open; a first trailer ([plan](plans/trailer.md)), jobs with it as a choice in development builds, on trial ([plan](plans/trailer-delivery.md)), cargo that slides ([plan](plans/loose-cargo.md)) and a cable that lies against trunks ([plan](plans/winch-path.md)) on trial, switched off; the winch pulls the trailer too ([plan](plans/winch-moving.md)) | A7 |
| A13 | **(N)** Weight on each wheel and tipping, checked against calculation for every load | Weight on each wheel and tipping: [checked for every cargo](results/2026-12-31-computer-weight-and-tipping.md), truck and trailer | A2 |
| A14 | **(V)** A soil model with sources: moisture, repeated passes, ground pressure | First step on trial, switched off: pressure, passes, grip from strength; deep mud holds the truck since 31 December, and a tyre that presses less sinks less; with the printed footprint clay nearly takes no notice of air ([figures](plans/soil-pressure.md)) | A1, T8 |
| A15 | One snow formula for grip and picture | On trial: the new ground draws snow where wheels have it. Today's ground agrees on 72 % of the road in the snow; how it could follow is described, the owner's word is open ([figures](plans/snow.md)) | D |
| A16 | **(N)** Water that resists and lifts, and an engine that takes it in | Open; a first trial in a test, no water in the game ([plan](plans/water.md)) | D3 |
| A17 | **(V)** Physics that stays exact far from the middle of the map | Open; a trial on a computer says 2 by 2 km need nothing for it ([plan](plans/large-map.md)) | D6 |
| A18 | **(N)** The world stays as it was left: ruts, moved things, water | [Ruts on trial](plans/route-ruts.md#ruts-in-the-mud-kept); moved things and water open | D2 |

## 2. The workstreams

Who owns which files, and how they work beside each other: [rules](../.claude/rules/workstreams.md). A is above.

### 0. Foundation

Done: version control with a tagged baseline; test and speed baseline, documents; an online repository,
[SirajMM/offroad-game](https://github.com/SirajMM/offroad-game), public; development protocol, technical debt and decisions written down;
[Unity's standard Android tools](android-build.md); development build and release check; assembly definitions, test code in an assembly of
its own; files for contributors; a licence, [Apache-2.0](../LICENSE); [automatic tests on GitHub](testing.md#automatic-tests); phone
fixes: simpler far trees and mud, resolution that adapts, buttons for several fingers, checked by hand with two fingers.

| | Milestone | State |
|---|---|---|
| 0.1 | App ID, company name, signing key | Open, owner |
| 0.2 | Missing regression tests ([testing.md](testing.md)) | Partly |
| 0.3 | First PlayMode tests | Open |
| 0.4 | Save when the app goes to the background | Done, phone open |
| 0.5 | A clear message instead of a crash when `TrackLook` is missing | Done |
| 0.6 | Trucks as data ([plan](plans/phase-1.2.md)) | Done, phone open |
| 0.7 | Surfaces, cargo and jobs as data too ([plan](plans/phase-1.3.md)) | Done, phone open |
| 0.8 | `RouteMap` and `TestTrack` split up; events instead of two-way links ([plan](plans/phase-1.4.md)) | Built |
| 0.9 | Best results saved by a job's ID, not its place in the list | Done |
| 0.10 | **(V)** Saved games with a version number, so an update never loses progress | Done, phone open |
| 0.11 | **(N)** A Unity version that is still supported. 6.0 was, until October 2026 ([T0](plans/technology.md#t0-which-unity-version)) | Open, owner |
| 0.12 | **(N)** [Borders](#5-borders-between-simulation-and-the-rest) between simulation and everything that reads it | Done: [how](architecture.md#what-others-may-read-and-how-they-give-commands). Ground at a place follows with D1 |

### B. Interface

| | Milestone | State | Needs |
|---|---|---|---|
| B1 | Main menu and a proper touch interface | First step on `feature/interface-base`; the phone is open | B4 |
| B2 | **(V)** Several languages, controllers, buttons that can be moved, help for players with limited sight or movement | [Buttons that can be moved on trial](plans/movable-buttons.md) | B4, T2 |
| B3 | **(N)** The look, agreed in a preview | Agreed by the owner on 29 December 2026 | - |
| B4 | **(N)** Base: colours, type, buttons, changing screens, phone and tablet | Built, phone open | B3, T1 |
| B5 | **(N)** Driving display and controls | Built, phone open | B4, 0.12 |
| B6 | **(N)** Map, choice of jobs, receipt, truck setup as it is today | Built, phone open | B4 |
| B7 | **(N)** Garage: choose, look at and change a truck | On trial, off: [look at it and change three places](plans/truck-parts.md#the-garage-on-trial). No choice of trucks | B4, F3 |
| B8 | **(N)** Continue and new game, loading, pause, settings, messages | Built, phone open | B4 |
| B9 | **(N)** Vibration that follows the simulation | [On trial, not felt yet](plans/vibration.md) | 0.12 |

### C. Graphics

| | Milestone | State | Needs |
|---|---|---|---|
| C1 | Real models for trees, rocks and truck, with simpler versions far away | Open | C3, a model |
| C2 | Headlights that light the road | On trial, off: [two beams](plans/daylight-and-rain.md), no shadows | D5 |
| C3 | **(V)** An art direction, and a way for models and textures to come in: sizes, LODs, compression, automatic checks | Open | - |
| C4 | **(V)** Instancing for plants and stones, and hiding what is behind hills | Open | T3 |
| C5 | Dust, snow and splashes that match the ground | Partly: mud and dust | 0.12 |
| C6 | **(N)** The inside of the cab, with gauges that work | Open | C1 |
| C7 | **(N)** Materials for paint, glass, rubber, rust and wood, physically based | Partly | C3 |
| C8 | **(N)** Dirt and water on the truck, where the simulation puts them | Partly: dirt | 0.12 |
| C9 | **(N)** Light, reflections and shadows | Partly: sun, shadows to 45 m | T4, T11 |
| C10 | **(N)** Cameras: behind, cab, wheel, winch, garage | Partly: behind; wheel in development builds; the cab waits for C6. On trial, off: [trees that hide the truck give way](plans/clear-view.md) | - |
| C11 | **(N)** Haze, fog, rain, falling snow, drops on the lens | On trial, off: haze and [rain](plans/daylight-and-rain.md) | D5, T11 |

### D. Terrain and environment

| | Milestone | State | Needs |
|---|---|---|---|
| D1 | Ruts in snow, sand and wet earth | [First step on trial](plans/route-ruts.md) | T8 |
| D2 | **(V)** Soft ground everywhere on the map, not in four patches: cells that are loaded and saved near the truck | [Storage and saving in the game, on trial](plans/route-ruts.md); cells for the whole map open | T8, A14 |
| D3 | Water: depth, current, flooding | Open; a brook to look at in a test ([plan](plans/water.md)) | T11 |
| D4 | Grass, bushes and dead wood | Open | C3, C4 |
| D5 | Weather, day and night | On trial, off: [three times of day, rain](plans/daylight-and-rain.md); time does not pass | C9 |
| D6 | **(V)** Maps cut into cells that load and unload around the truck, without stops | Ground and forest in the trial of D8; the rest open ([plan](plans/map-cells.md)) | D8 |
| D7 | **(V)** Tools to make landscapes by hand, on top of what the code generates | Open | D8 |
| D8 | **(V)** First: a trial with one map of 2 by 2 km, measured on a fast and a mid-range phone | Trial runs on a computer, phones not measured ([plan](plans/large-map.md)); trees and rocks along 900 m of it too ([plan](plans/forest-stream.md)); one job on it can be played in development builds, off by default ([plan](plans/large-map-play.md)) | T9 |

### E. Sound

| | Milestone | State | Needs |
|---|---|---|---|
| E1 | Sound: engine, tyres, ground, surroundings | The voice of the truck is built and its direction agreed; wind, forest and the way into the cab built, to be judged by ear; phone cost and volume open | 0.12, recordings |
| E2 | **(V)** Sound that follows the simulation: engine load and speed, each surface, echo, inside and outside the cab | Open | E1 |
| E3 | **(N)** Gearbox, differentials, springs, cargo, winch | [On trial](plans/sound-and-environment.md#recovering-and-carrying), off: cable, logs, play, springs; to be judged by ear; phone cost, differentials one by one and other cargo open | E1, A10 |
| E4 | **(N)** Mud, water, wind, weather, places | On trial: wind, forest; rain, off | E1, D3, D5 |
| E5 | **(N)** Volumes, calls and other apps' music, a budget for voices and memory | [Volumes on trial](plans/sound-and-environment.md#the-page-for-sound); budget open | E1 |

### F. Gameplay and content

| | Milestone | State | Needs |
|---|---|---|---|
| F1 | Garage, upgrades, something to spend money on | Open: on trial [parts can be fitted](plans/truck-parts.md#the-garage-on-trial), but nothing costs anything | F3 |
| F2 | More trucks, trailers, more jobs | Partly: a second truck exists in tests | C1, A12 |
| F3 | **(V)** Truck parts that change the physics: engine, gearbox, tyres, differentials, snorkel | Open; rules and tests exist, no parts ([plan](plans/truck-parts.md)). [Driven over every road](plans/parts-and-roads.md): today no part opens one | A11 |
| F4 | **(V)** Names, brands and trucks of our own; the game's final name | Open, owner | - |
| F5 | **(N)** Recovery: find, winch out and bring home a stuck truck | Open ([plan](plans/recovery-and-progress.md)); first steps on trial: the winch pulls [the trailer](plans/winch-moving.md), and [a truck without a driver](plans/driverless-truck.md) in a test | A12 |
| F6 | **(N)** Exploration: areas and places that have to be found | Open | D6 |
| F7 | **(N)** Progress: owning trucks, opening areas, pay and prices in balance | Open ([plan](plans/recovery-and-progress.md#for-the-owner-to-decide)) | F1 |

### G. Speed

Runs all the time, across all others.

| | Milestone | State | Needs |
|---|---|---|---|
| G1 | Real quality levels (Unity's six use the same settings) | First step in development builds. The session that sets the values is prepared, and waits for a phone ([plan](plans/picture-and-heat.md)) | T4 |
| G2 | **(V)** Easing off before the phone gets hot: today the game reacts only when frames are already late | Open ([plan](plans/picture-and-heat.md#g2-easing-off-before-the-phone-gets-hot)) | T5 |
| G3 | **(V)** The missing figures on phones: battery, memory over an hour, garbage, physics time, draw calls | Open | Phone |
| G4 | **(V)** Speed compared automatically between versions, on the same phones | Partly: a script | Phone |
| G5 | Tests on a mid-range phone, a Mali phone and one with 4 GB | Open | Phones |
| G6 | iOS, once a Mac is available | Open | Mac |
| G7 | **(V)** A memory limit for each kind of content, checked by a test | Test built, with [limits that are proposed](performance.md#limits-for-each-kind); the phone and the yes are open | G3 |

## 3. What works today

A game that can be played: one 6x6, four routes, eight jobs, cargo that breaks, mud with ruts, winch, setup, saving in the middle of a job.
About 60 frames a second on a Galaxy S23 Ultra ([measured](performance.md) before phases 1.1 to 1.4). No sound, no menu, no garage. Shapes are made
by code.

Phases 1.1 to 1.4 are in `main` since 29 December 2026 and passed the [check on a phone](testing.md#phase-14-the-map-and-the-start-taken-apart), except 20 minutes without a break. Until
that has run, no version is tagged.

## 4. Who waits for whom

```mermaid
graph TD
  P[Phone check, Unity version] --> S[0.12 Borders]
  P --> G[G Speed: figures, budgets]
  S --> B5[B Driving display] & E1[E Engine sound] & C5[C Effects, dirt]
  A1[A1, A2 Reference data] --> A6[A6 to A9 Tyres and axles]
  A1 --> A14[A14 Soil]
  A14 --> D1[D1, D2 Ruts everywhere] --> A18[A18 World stays]
  C3[C3 Way in for models] --> C1[C1 Truck, trees, rocks] --> C6[C6 Cab]
  C3 --> D4[D4 Plants]
  G --> C1 & D4
  A10[A10, A11 Gears, damage] --> F3[F3 Parts] --> F1[F1, B7 Garage]
  D8[D8 Trial 2 by 2 km] --> D6[D6 Large maps] --> F6[F6 Exploration]
  B5 & E1 & C6 & D1 & D4 & A6 --> VS[Vertical slice]
```

The three long chains: **reference data → tyres and soil → ruts everywhere**; **way in for models → truck → cab**; **trial of a large map → cells →
exploration**. They decide how long it takes, so each starts early.

## 5. Borders between simulation and the rest

Most of this exists; it is written down and gets tests. No new layer.

| Border | Today | To do |
|---|---|---|
| **State of the truck**, read by display, sound, effects and vibration | [`TruckState` and `WheelState`](architecture.md#what-others-may-read-and-how-they-give-commands), a copy after each step | - |
| **Commands of the driver** | `DriverInput`, steering, winch, load, going to a start: checked where they arrive | Springs and dampers, with the workshop |
| **Ground at a place** | `Land.SurfaceAt`, `MudField` | One question for A, C and E: which ground, how wet, how deep. Together with D1 |
| **Content** | [Lists in assets](architecture.md#content) with IDs and checks | Parts and prices in the same way |
| **Saved games** | [Versions, upgrade, repair](save-system.md) | One change of the layout at a time |
| **The game's parts** | [`GameParts`](architecture.md#how-the-parts-know-each-other), a test against circles | New folders for sound, interface, world |

**The test for all of them:** with every reader on or off, the scripted drive gives the same checksum. It exists for the whole game; it gets one
line more for each new reader.

## 6. Side by side, and one after the other

**Can run at the same time** (different files, no waiting):

| Group | Tasks |
|---|---|
| Always | Reference data (A1), figures on phones (G3), look (B3), art direction (C3), names (F4) |
| After the borders | Driving display (B5), engine sound (E1), effects (C5), vibration (B9) |
| In the slice | Truck model and cab (C1, C6) beside landscape (D4, C11) beside tyres and axles (A6 to A9) |
| After the slice | Weather (D5), garage (B7, F1), large maps (D6), cargo and trailers (A12) |

**One after the other:**

| Order | Why |
|---|---|
| Unity version, then every trial | Otherwise each trial is done twice |
| Borders, then display, sound, effects | Otherwise three ways to read the truck |
| Reference data, then tyres, axles, soil | Otherwise nobody can say whether a change is better |
| Tyres and axles one by one | Each changes the driving; mixed, a fault cannot be found |
| Soil, then ruts everywhere, then saving them | Each builds on the numbers of the one before |
| Anything in pipeline settings, packages, saved games, the scene | Shared by all: one at a time |
| Merging into `main` | One branch, full tests, the owner's word |

## 7. Modern technology to try out

Fourteen trials with question, candidates, facts from Unity's documentation and what would decide: [technology.md](plans/technology.md).
The ones that open doors: **T0** Unity version, **T1** interface, **T4** sharp picture from fewer pixels, **T8** soft ground, **T12** engine sound.
Two answers are already clear enough to plan with: the truck does not move to ECS, and wheels never wait for the graphics chip.

## 8. The interface

[Blueprint](plans/interface.md): what it must do, all screens with their special cases, controls, look, phone and tablet, movement, vibration, help
for everyone, steps and tests. The owner agreed to the look in a preview to click through (B3). Building it needs a yes of its own.

## 9. Picture quality

Measured on the slice, next to photographs. **All values are proposed** and are fixed after T4 and the first model.

| | Today | Target on a fast phone | Mid-range |
|---|---|---|---|
| Resolution, share of the screen | 65 to 85 % | Looks like 100 %, drawn at 60 to 75 % | Drawn at 50 to 65 % |
| Truck, close up | Shapes from code | 80,000 to 120,000 triangles outside, 40,000 inside, 4 steps of detail | One step lower |
| Truck materials | One texture set | Paint, metal, glass, rubber; dirt and wetness that follow the simulation | The same, smaller textures |
| Trees | Cards from code, 3 steps | Models, 4 steps, no visible change of step | Fewer steps, nearer |
| Ground near the truck | 1K textures, ruts in mud | Ruts everywhere, wet shine, stones and twigs; no repeat within 30 m | Without twigs |
| Shadows | To 45 m, 2 steps | To 80 m, soft near the truck | To 40 m |
| Air | None | Haze with distance and height, dust that stays | Haze only |
| Cab | None | Working gauges, mirrors as a setting | Without mirrors |

**Every way in for a model or texture checks by itself:** size, steps of detail, compression, licence row, budget.

**Never different between levels:** ruts, sinking, grip, what can be seen of danger on the road.

## 10. The vertical slice

[One delivery at full quality](plans/vertical-slice.md): "Logs for the depot", from menu to receipt, 60 frames a second for 20 minutes on the S23
Ultra.

| | Step | Workstreams |
|---|---|---|
| S0 | Ground to stand on: phone check, Unity version, borders, reference data, look | 0, A, B, G |
| S1 | Grey but right: tyres, axles, ruts along the route, driving display, first engine sound | A, D, B, E |
| S2 | The truck: outside, cab, dirt, all its sounds | C, E |
| S3 | The place: ground, plants, stones, haze, sounds | D, C, E |
| S4 | The whole delivery: menu to receipt, saving with ruts, mid-range settings. **On trial since 31 December 2026:** one line switches all looks on, the job "Logs for the depot" is driven from menu to receipt by `interface-slice`, ruts are kept. Open: a phone, mid-range settings, unloaded logs that lie somewhere | B, F, G |
| S5 | Proof: 20 minutes, full tests, comparison, the owner's yes | All |

## 11. Putting it together and testing

| When | What runs |
|---|---|
| Every commit | Tests without Unity: physics, saved files, lists, assemblies, circles (174 today, about a minute, also on GitHub) |
| Every branch, before it is offered | The driving tests of its part; the same scene, session and drive as before; both builds if settings or packages changed |
| Before a merge, on the merged state | Everything: 218 checks in Unity today; the emulator when saving, start or buttons changed |
| Once a week while several branches are open | All open branches put together in a throw-away branch, tests run. Finds trouble early |
| At the end of every step of the slice | A phone: speed, memory, 20 minutes of heat, the steps by hand |

New kinds of tests to come: comparison with reference data (A2), pictures of every screen, sound against the simulation's state, memory for each
kind of content (G7), quality levels drive the same (A3).

What "done" means: [rules](../.claude/rules/workstreams.md#done-means).

## 12. Budgets on phones

The targets for frame rate, memory and start are in [performance.md](performance.md#targets). This is how they are shared out. **All proposed, none
measured this way yet;** the first phone run corrects them.

**Galaxy S23 Ultra, 60 frames a second:**

| Graphics chip | ms | | Main thread | ms |
|---|---|---|---|---|
| Land and roads (D) | 3.5 | | Simulation (A) | 2.5 |
| Plants, trees, stones (D, C) | 3.0 | | Preparing the picture (C) | 3.5 |
| Truck, cab, cargo (C) | 2.0 | | Effects, cameras (C) | 0.7 |
| Mud and water (D) | 1.5 | | Interface (B) | 0.8 |
| Shadows (C) | 1.0 | | Loading pieces of the world (D) | 0.5 |
| Whole-screen effects, scaling (C) | 1.0 | | Sound (E) | 0.5 |
| Particles, weather (C) | 0.7 | | Jobs, saving (F) | 0.5 |
| Interface (B) | 0.3 | | In reserve | 1.0 |
| **Together** | **13.0** | | **Together** | **10.0** |

- **The graphics chip has about a third left** at the clock the S23 Ultra allows ([measured](performance.md#how-full-the-graphics-chip-really-is)); earlier we wrote "no room", from
  milliseconds alone. Weaker phones have less, so room is still made first (T4, T3).
- **Memory,** as Android counts it, in MB. Judgement, until the [memory check](performance.md#what-fills-the-memory) ran on a phone:

  | | Flagship | Mid-range | Entry |
  |---|---|---|---|
  | Unity, driver, program | 350 | 300 | 270 |
  | Ground, mud, plants, stones (D) | 350 | 250 | 180 |
  | The picture itself, shadows, effects (C) | 250 | 130 | 80 |
  | Trucks and cargo (C) | 150 | 100 | 80 |
  | Interface and map (B) | 60 | 50 | 40 |
  | Sound (E) | 60 | 40 | 30 |
  | Simulation, jobs, saving (A, F) | 50 | 40 | 40 |
  | In reserve | 130 | 90 | 80 |
  | **Together** | **1,400** | **1,000** | **800** |

  The simulation gets the same on every phone as far as it needs it: its part is small. Savings come from the size of pictures and models.
- No garbage per frame from new code. 20 minutes unplugged: thermal status at most 1 (proposed), the last five minutes at most 10 % slower
  than the first.
- Mid-range: twice the time, the same simulation.

## 13. Branches and folders

[Rules](../.claude/rules/workstreams.md#branches-and-folders). In short:

```mermaid
gitGraph
  commit id: "main"
  branch feature/borders
  commit
  checkout main
  merge feature/borders
  branch feature/sound-engine
  commit
  checkout main
  branch feature/interface-base
  commit
  checkout main
  merge feature/sound-engine
  merge feature/interface-base
```

- Branches start from `main` and no longer pile up on each other.
- Each parallel task has its own `git worktree`. The owner's computer carries one Unity at a time, so writing runs in parallel, **testing in a queue**.
- Merging and pushing only on the owner's word, one branch at a time.
- Git LFS starts with the first model or recording ([decision 9](architecture-decisions.md#9-plain-git-no-lfs-yet)).

## 14. Risks

| Risk | How likely, how bad | What we do |
|---|---|---|
| **No truck model with a fitting licence** | Likely, stops the slice | Decide early: have one made, or search. Until then code shapes, named as stand-ins |
| **Unity 6.0 gets no more corrections** | Certain on a free plan | T0 before everything else |
| **No room on the graphics chip** | Likely | T4 and T3 before models; a budget per workstream; measure in every step |
| **Memory at its limit already** | Likely | G3 first; load pieces only when needed |
| **Four phases without a phone check** | A fault found late is costly | Phone check before the slice begins |
| **Soft ground everywhere is too much for the processor** | Possible | T8 early, only near the truck, Jobs and Burst; never by making the soil simpler |
| **Parallel work gets into each other's way** | Likely without rules | Owners, borders, small branches, weekly trial of all together |
| **Tests and the owner's time are the narrow place, not writing** | Certain | At most two that write; small branches; decisions collected |
| **Realism nobody can prove** | Possible | A1, A2; every value with a source or marked as judgement |
| **Quality sinks under many features** | Possible | The slice sets the bar; stand-ins are named; nothing half-done in `main` |
| **Licences of sounds, fonts, tools** | Possible | [Third-party notices](../THIRD_PARTY_NOTICES.md#adding-something) before the first use |
| **Old saved games break** | Possible | One change at a time, old files kept as tests |

## 15. What comes next

| | Task | Workstream | Needs from the owner |
|---|---|---|---|
| 1 | Phase 1.4 into `main`. In since 29 December 2026 | 0 | Done |
| 2 | Memory that grows on a phone ([D27](technical-debt.md)): cause found; left: a release for an hour, and 20 minutes unplugged (G3) | 0, G | The S23 Ultra, about an hour |
| 3 | T0: Unity 6000.3, [tried](plans/unity-6.3.md) on a computer, on a phone in part | 0 | A yes to the rest of the phone comparison, then to the upgrade |
| 4 | 0.12: borders, with tests. No change in driving or picture | A | A yes to the plan |
| 5 | A1, A2: reference data and automatic comparison. No change in driving | A | A yes to the plan |
| 6 | B3: the look. Agreed on 29 December 2026 | B | Done |
| 7 | T1 and T12: first trials done ([interface](plans/technology.md#t1-buttons-menus-and-driving-display), [sound](plans/sound-and-environment.md)). T2, T4 open | B, C, E, G | An ear for the engine sound |
| 8 | C3: art direction, and [where the truck model comes from](plans/vehicle-asset.md) | C | A decision about the model |

**First wave:** 4 and 5 beside 6, then 7. **Second wave:** steps S1 to S3 of the slice. **Third wave:** S4 and S5. **Fourth wave:** the game grows: more
trucks, trailers, garage, large maps, weather, water, recovery, exploration.

The order for the first two weeks of January 2027: [next two weeks](plans/next-two-weeks.md).

Want to take one of these? See [CONTRIBUTING.md](../CONTRIBUTING.md).

## Open decisions

**All of them, with ways to choose and a recommendation: [one page](plans/open-decisions.md).** The oldest:

- Final app ID, company name, and who keeps the signing key
- Slow phones: decided once real ones are measured. Targets for the others are in [performance.md](performance.md#targets)
- Unity version (0.11), source of the truck model
- The [budgets for memory](performance.md#targets) on each class of phone: proposed, wait for a yes
