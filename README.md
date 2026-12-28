# Off-road truck prototype

A heavy 6x6 truck on a small proving ground, for phones. Unity 6000.0.85f2, URP 17.0.4, C#. A prototype: it has no
sound, menu or garage yet.

| Document | About |
|---|---|
| [Architecture](docs/architecture.md) | How the code is put together, and how to add jobs or routes |
| [Roadmap](docs/roadmap.md) | What comes next, and open decisions |
| [Architecture decisions](docs/architecture-decisions.md) | Why things are the way they are |
| [Technical debt](docs/technical-debt.md) | Known weaknesses, with evidence |
| [Testing](docs/testing.md) | All tests, how to run them, what is missing |
| [Performance](docs/performance.md) | Phone measurements, limits, how to measure |
| [Android build](docs/android-build.md) | Test builds, and what a release needs |
| [Changelog](CHANGELOG.md) | What changed |

Everyone who works on the project, people and AI sessions alike, follows [CLAUDE.md](CLAUDE.md).

## What works today

| Works | Partly | Not yet |
|---|---|---|
| Truck physics, suspension setup, winch | Snow, sand and wet earth: grip and sinking, no ruts | Sound |
| Mud with ruts | Saving: money, results and setup, not a running job | Menu, garage, more trucks |
| Four routes, map, eight jobs, cargo damage | Touch buttons: work, simple look | Truck damage, fuel, water, weather |

## Open it

1. Install Unity Hub and editor **6000.0.85f2** with **Android Build Support**.
2. In the Hub choose **Add project from disk** and pick this folder. Do not accept a version change; that belongs in a
   branch of its own.
3. Open `Assets/Offroad/Scenes/TestTrack.unity` and press Play.

**Offroad > Create Test Scene** makes the scene again and resets the materials to the values in `OffroadLook`. It is only
needed after changing that file, and it always shows the scene as changed in Git.

If the console mentions Active Input Handling, set it to **Both** in Project Settings > Player.

| Key | Action |
|---|---|
| W / S | Drive; brake, then reverse |
| A / D | Steer |
| Space | Handbrake |
| F / G | All-wheel drive / diff lock |
| Q | Gear mode: Auto, Low, High, Neutral |
| R | Put the truck back on its wheels |
| E | Hook the winch to the best thing in reach, or unhook |
| X / Z | Reel in / let out |
| T | Truck setup: springs, wheel travel, damping, anti-roll bar, tyre pressure, logs on board |
| J | List of delivery jobs |
| L | Load or unload, standing still at the right place |
| M | Map with the routes and places |
| Right mouse, scroll | Look around, zoom |

Phones get on-screen buttons. Straight ahead is mud, then deep mud; hills of 15, 25 and 35 degrees are on
the right; logs, rocks and bumps are on the left. The routes start at the edges of the field, behind coloured signs.

## Routes

| Route | Length | Width | Steepest | Ground |
|---|---|---|---|---|
| Forest Track | 366 m | 4.0 m | 14 % | wet earth, two mud holes |
| Rock Canyon | 316 m | 4.2 m | 14 % | rock and boulders between walls |
| Ridge Ledge | 744 m | 3.2 m | 17 %, 8 % in the snow | gravel, 96 m of snow, a drop at one side |
| Sand Pit Climb | 320 m | 4.4 m | 30 % | loose sand |

The truck is 2.5 m wide. `Land` holds the hills and routes; change the points there to move a road.

## Delivery jobs

Eight jobs between five places: the depot on the field and one stop on each route. Take a job (**J**), follow the
dots on the map, stop at the place and press **L**. A job pays for its length, weight and how fragile the cargo is,
with a bonus for being on time. Broken cargo pays less. Each time the truck is put back on its wheels with cargo
costs a tenth of the pay, and a truck on its side loses the load. Money and best results are saved; a job in
progress is not.

Cargo is taken as lashed for 0.8 g towards the front and 0.5 g to the sides and rear, the values
cargo-securing guidelines quote for EN 12195-1 (not checked in the standard itself). Below that nothing happens to it; how fast it breaks beyond that is set by judgement, as are the
limits for hard bumps, in `CargoState`. Jobs, places and pay are in `Jobs` (`Core/Delivery.cs`).

## On an Android phone

About 60 frames a second on a Galaxy S23 Ultra, the only phone measured so far ([details](docs/performance.md)).

What a phone does differently: `PhoneQuality` draws the world at 85 % of the screen's resolution and goes down to
65 % by itself when frames come late, with less edge smoothing and shadows to 45 m. Far trees and far mud are
simpler. `WarmUp` draws everything once behind the loading screen, so nothing stops the picture later. `Pad` makes
buttons that work while other fingers drive.

## Compared with real trucks

Checked against published figures, not against a real truck. The truck is like a Ural-4320 / Ural-M:
9.5 t empty, 12.4 t with the logs.

| | Game | Published |
|---|---|---|
| Top speed, loaded | 82 km/h | 75-85 km/h ([Ural-4320](https://en.wikipedia.org/wiki/Ural-4320), [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/)) |
| Climbs, loaded | 60 % | [60 %](https://deagel.com/armies/ural-4320/a002606) |
| Turning radius | 10.8 m, outer front wheel | [11.4 m](https://deagel.com/armies/ural-4320/a002606), wheel not stated |
| Parking brake holds | 18 % | [18 %, UN R13](https://eur-lex.europa.eu/eli/reg/2016/194/oj) |
| Springs, 80 mm drop test | 1.21-1.70 Hz | [2.0 Hz at most](https://www.legislation.gov.uk/eudr/1996/53/annex/II/data.pdf) |
| Stops from 50 km/h on gravel | 17.8 m | 14-22 m, from the grip below |
| Peak grip: asphalt, gravel, wet earth, snow, ice | 0.85, 0.65, 0.55, 0.20, 0.10 | [0.8-0.9, 0.6, 0.55, 0.20, 0.10](https://hpwizard.com/tire-friction-coefficient.html) |
| Rolling resistance: asphalt, gravel | 0.008, 0.022 | [0.006-0.01, 0.02](https://engineeringtoolbox.com/rolling-friction-resistance-d_1303.html) |
| Tips over sideways | 36 degrees loaded, 40 empty | none found for this truck; [fully loaded highway trucks tip much earlier](https://comt.ca/english/programs/trucking/Stability/UMTRI%20Rollover%20of%20Heavy%20Commercial%20Vehicles%201999.pdf) |

There was no published figure for mud ruts, tyre pressure in mud, or the winch cable; those are set by judgement.

## Layout

- `Assets/Offroad/Core`: tyres, suspension, engine, gearbox, differentials, winch, mud ruts (`RutField`),
  hills and roads (`Land`, `Route`), jobs (`Delivery`). Plain C#, no Unity code.
- `Assets/Offroad/Runtime`: `TruckController` (reads the ground, applies forces), input, camera, test
  track, and `MudField`, which draws the mud and its ruts. The look: `TruckModel` (the truck), `Scenery` (hills,
  firs, rocks, logs) and `WheelEffects` (thrown mud, dust, dirt on the truck). `LandMesh` builds the hills,
  `TruckSetup` and `RouteMap` are the two panels, `DeliveryRun` runs the jobs, `CargoBed` shows the cargo and
  `Props` builds the places. `Pad`, `PhoneQuality` and `WarmUp` are for phones. `DriveCheck` drives the track and all
  routes and jobs by itself; see [Testing](docs/testing.md).
- `Assets/Offroad/Shaders`: ground and mud, truck with dirt, particles.
- `Assets/Offroad/Editor`: the Offroad menu, and `OffroadLook`, which sets up the renderer (URP), textures,
  materials, sky and light. `PhoneBuild` makes the Android test build.
- `Tests.Headless`: physics tests that run without Unity.

Ruts change the driving: a wheel in an existing rut meets less mud, and a spinning wheel digs its own hole.

Tune the truck on its `TruckController` and the ground on each `SurfaceZone`. Physics runs at 100 steps a second.

## Credits

Ground, mud, rock and bark textures, the fir twig and the sky are from [Poly Haven](https://polyhaven.com),
licence CC0: brown_mud_03, rocky_trail, forest_ground_04, rock_boulder_dry, bark_brown_02,
kloofendal_48d_partly_cloudy_puresky.
