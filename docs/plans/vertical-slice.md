# Vertical slice: one delivery at full quality

**Proposal of 29 December 2026.** Part of the [roadmap](../roadmap.md#10-the-vertical-slice). It is a **measure of quality, not a smaller game**: every
other milestone of the roadmap stays.

## What it is

**"Logs for the depot":** take the 6x6 at the logging camp on Forest Track, load 2.9 t of logs, bring them 240 m through wet earth and two
mud holes to the depot. About five minutes, from the main menu to the receipt.

Why this one: it exists and is tested, so quality can be compared. It has the ground that matters most, firs, a slope and a heavy load. And the
forest is the hardest place for the graphics chip, so what runs here runs elsewhere.

## What has to be true at the end

| | Bar |
|---|---|
| **Truck** | One model of our own, outside and cab, that a person who knows such trucks finds believable. Doors, lamps, wheels, springs and shafts move as in the simulation |
| **Simulation** | Wheels with width, solid axles, tyres that bend and lose grip per kilo, soil from sources. Every figure within its limit of the [reference data](../roadmap.md#1-the-simulation-every-milestone) |
| **Ground** | Ruts over the whole route, in wet earth and mud, that stay, change the driving and are there after a restart |
| **Landscape** | Trees, bushes, grass, dead wood, stones, puddles, haze. No repeating pattern, no tree that pops up |
| **Picture** | [Targets](../roadmap.md#9-picture-quality), side by side with photographs of the real thing |
| **Sound** | Engine by speed and load, gearbox, tyres on each ground, springs, logs, wind, birds. Right with closed eyes: pulling, rolling and slipping can be told apart |
| **Interface** | Menu, loading, driving display, map, pause, settings, receipt, as [agreed](interface.md) |
| **Saving** | Left and killed at any moment: the truck stands where it stood, ruts included |
| **Speed** | 60 frames a second on the Galaxy S23 Ultra for 20 minutes, unplugged; [budgets](../roadmap.md#12-budgets-on-phones) kept |
| **Polish** | A person who has never seen it plays from start to receipt without help |

## Steps

Each ends with an app on the phone that can be played.

| | Step | Contains | Ends when |
|---|---|---|---|
| S0 | Ground to stand on | Phone check of phases 1.1 to 1.4; Unity version (T0); borders to the simulation; reference data; look agreed | All decided, `main` clean, figures of today written down |
| S1 | Grey but right | New axles, wheels and tyres; ruts along the route; new driving display; first engine sound; truck and landscape still as today | It drives better than today, by figures and by hand |
| S2 | The truck | Model outside and cab, materials, dirt, lamps, cameras; all its sounds | The truck passes its bar; graphics chip within budget |
| S3 | The place | Land materials, plants, stones, puddles, haze, light; sounds of the place | Forest within budget, with everything on |
| S4 | The whole delivery | Menu to receipt, vibration, saving with ruts, mid-range settings | A stranger can play it |
| S5 | Proof | 20 minutes on each phone, full tests, comparison with photographs and reference data | The owner says: this is the standard |

S2 and S3 can run at the same time. After S5 the game grows: [wave 4](../roadmap.md#15-what-comes-next).

## Where it stands

29 December 2026, after the first days of [sprint 01](sprint-01.md). **No step is finished.** "On a branch" means built and tested there, not in the game.

| Step | Done | Left |
|---|---|---|
| **S0** Ground to stand on | Phases 1.1 to 1.4 published. Look of the interface and [visual direction](../visual-direction/README.md) agreed. Borders and reference data on branches | 20 minutes unplugged; the Unity version; merging the branches |
| **S1** Grey but right | Direction of the engine sound agreed, on a branch. Grip that depends on load, on a branch, switched off. Driving display in work | Width of the wheels, solid axles, ruts along the route: not begun |
| **S2** The truck | Model in work, as a prototype | Everything else |
| **S3** The place | Prototype of ground and forest planned | Everything else |
| **S4, S5** | - | Everything |

## What it needs that nobody here can make up

- **A truck model.** Code cannot build this one. Either somebody makes it for the project under Apache-2.0 or CC0, or one is found whose
  licence allows the source file in a public repository. Store models mostly do not. No real brand without permission.
- **Recordings** of a heavy diesel, or a library that may be shared here.
- **Photographs and measurements** for comparison.
- **A second phone** with about 6 GB, and one with a Mali chip.
