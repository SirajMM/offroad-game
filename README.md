# Off-road

[![Tests](https://github.com/SirajMM/offroad-game/actions/workflows/tests.yml/badge.svg?branch=main)](https://github.com/SirajMM/offroad-game/actions/workflows/tests.yml)
[![Licence: Apache-2.0](https://img.shields.io/badge/licence-Apache--2.0-blue)](LICENSE)

An open-source off-road truck simulation for phones: a heavy 6x6, deep mud that keeps its ruts, and cargo that breaks when
you drive badly. Made with Unity 6 and C#, with vehicle physics written from scratch.

![A red 6x6 truck with muddy wheels, hills and firs behind it](docs/images/truck.jpg)

| ![Mud thrown up by the rear wheels](docs/images/mud.jpg) | ![Two ruts left in the mud](docs/images/ruts.jpg) |
|---|---|

*Pictures from the game's own tests on a computer. A phone shows less detail.*

**The aim** is one of the most realistic off-road simulations that phones can run: [vision](docs/vision.md).

> **Today it is a prototype,** the foundation of that game. You can drive, winch and deliver cargo. It has no sound, menu or
> garage yet, and only one truck. It is not in any store.

## What is interesting here

- **Physics without Unity.** Tyres, suspension, engine, gearbox, differentials, winch and ruts are plain C#, tested in
  seconds without the engine.
- **Checked against published figures.** Braking distance, climbing, tipping and turning are compared with
  [real trucks and standards](docs/game.md#compared-with-real-trucks). Not with a real truck on a test track.
- **It tests itself.** The game drives its own routes and delivers its own jobs, and reports what failed.
- **Honest limits.** Weaknesses are [listed with evidence](docs/technical-debt.md), and speed is
  [measured on a phone](docs/performance.md), not promised.

## What works

| Works | Partly | Not yet |
|---|---|---|
| Truck physics, suspension setup, winch | Snow, sand and wet earth: grip and sinking, no ruts | Sound |
| Mud with ruts, saving in the middle of a job | Phone check of saving still open | Menu, garage, more trucks |
| Four routes, map, eight jobs, cargo damage | Touch buttons: work, simple look | Truck damage, fuel, water, weather |

**Speed:** about 60 frames a second on a Galaxy S23 Ultra, the only phone measured so far.

**Targets, not results:** 60 frames a second on fast phones, a steady 30 on mid-range phones with about 6 GB of memory.

## Run it

You need [Unity Hub](https://unity.com/download) and the editor **6000.0.85f2**. A free Unity Personal licence is enough,
if you meet its terms.

1. Clone this repository.
2. In the Hub choose **Add project from disk** and pick the folder. Do not accept a version change.
3. Open `Assets/Offroad/Scenes/TestTrack.unity` and press Play. The first start imports everything and takes minutes.

Drive with **W A S D**, handbrake with **Space**, **E** for the winch, **J** for jobs, **M** for the map.
[All controls](docs/game.md#controls).

If the console mentions Active Input Handling, set it to **Both** in Project Settings > Player.

For a phone, see [Android build](docs/android-build.md). For the physics tests you need only .NET 10, not Unity:

```bash
cd Tests.Headless
dotnet run -c Release
```

## Documents

| Document | About |
|---|---|
| [Vision](docs/vision.md) | What the game shall become, and the quality it is held to |
| [The game](docs/game.md) | Controls, routes, jobs, comparison with real trucks |
| [Architecture](docs/architecture.md) | How the code is put together, and how to add jobs or routes |
| [Architecture decisions](docs/architecture-decisions.md) | Why things are the way they are |
| [Roadmap](docs/roadmap.md) | Every milestone, the workstreams, what comes next |
| [Open decisions](docs/plans/open-decisions.md) | What waits for the owner, with ways to choose |
| [Technical debt](docs/technical-debt.md) | Known weaknesses, with evidence |
| [Testing](docs/testing.md) | All tests, how to run them, what is missing |
| [Performance](docs/performance.md) | Phone measurements, limits, how to measure |
| [Android build](docs/android-build.md) | Development builds and release checks |
| [Changelog](CHANGELOG.md) | What changed |

## Take part

Pull requests, bug reports, ideas and phone measurements are welcome. Start with [CONTRIBUTING.md](CONTRIBUTING.md), and please follow the
[code of conduct](CODE_OF_CONDUCT.md). Report security problems as [SECURITY.md](SECURITY.md) says.

This project is made with the help of AI tools. Their work follows the same [rules](CLAUDE.md) and tests as everyone
else's.

## Licence and credits

Copyright 2026 SirajMM and contributors. Licensed under the [Apache License 2.0](LICENSE): you may use, change and share
this work, also commercially, if you keep the licence and say what you changed. It does not cover the game's name.

**Not covered:** the ground, mud, rock and bark textures, the fir twig and the sky. They are from
[Poly Haven](https://polyhaven.com) and stay under CC0. Unity and its packages have their own terms. Which file is which:
[THIRD_PARTY_NOTICES.md](THIRD_PARTY_NOTICES.md).

An independent project, inspired by off-road games such as SnowRunner. It has no connection with their makers, with truck
manufacturers, or with Unity, and uses none of their content. All names belong to their owners.
