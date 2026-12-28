# Architecture

How the game is put together today, and where it is weak. The plan to improve it is in [roadmap.md](roadmap.md).

## Two layers

| Layer | Folder | What it may use |
|---|---|---|
| **Core**: rules and physics | `Assets/Offroad/Core` | Plain C# only. Its assembly definition blocks Unity |
| **Runtime**: Unity side | `Assets/Offroad/Runtime` | Unity and Core |

`Editor` holds the Offroad menu, the look and the Android test build. `Tests.Headless` compiles Core without Unity.

**The rule:** physics, money and job rules go in Core and get a headless test. Runtime reads the ground, applies forces,
draws, and takes input.

There are no prefabs or models. The hills, places and truck are built in code when the scene starts.

## Start of the scene

`TestTrack.Awake` builds everything in this order and connects the parts through public fields:

1. Steps of 0.01 s, a limit of 60 frames a second
2. `Land.Create`: hills, erosion and the four routes
3. The test field, with its mud, hills, logs and rocks
4. `LandMesh`: the visible hills and their colliders
5. Signs, mud holes, rocks and trees along the routes, then the five stops
6. The truck, with its winch, setup, cargo bed and effects
7. Input, map, jobs, camera and colour grading
8. `WarmUp`, on phones only

The scene file holds only the camera, the sun, the sky and one object with `TestTrack` and its `TrackLook`.

## Who does what

| Class | Job |
|---|---|
| `TruckController` | Reads the ground under each wheel, runs the physics, applies the forces |
| `Powertrain`, `TyreModel`, `SuspensionModel`, `Steering` (Core) | The physics itself |
| `RutField` (Core), `MudField` | Shape of the mud; its picture and wheel marks |
| `WinchModel` (Core), `Winch`, `WinchAnchor` | Winch rules; cable and hook; things to hook to |
| `Land`, `Route` (Core), `LandMesh`, `SurfaceZone` | Hills and roads; their picture; which ground is where |
| `Jobs`, `Delivery`, `CargoState` (Core) | Places and jobs; stages and pay; damage to cargo |
| `DeliveryRun`, `CargoBed` | Runs a job on screen and saves results; shows and spills cargo |
| `TruckInput`, `Pad` | Keys and touch; buttons for several fingers |
| `TruckSetup`, `RouteMap` | The setup panel; the map and job list |
| `TruckCamera`, `WheelEffects` | Camera; mud, dust and dirt |
| `TruckModel`, `Scenery`, `Props`, `MeshBuilder` | Shapes made in code |
| `PhoneQuality`, `WarmUp` | Resolution that adapts; first drawing behind a loading screen |
| `DriveCheck`, `CheckMode` | Self-driving tests |

## One physics step

100 times a second, `TruckController.FixedUpdate`:

1. turns the front wheels, less at speed and with a different angle for each wheel
2. casts 5 rays under each of the 6 wheels to find how far it can drop
3. works out spring, damper, bump stop and anti-roll bar, which give the load on each wheel
4. lets wheels sink into soft ground, deeper when they spin
5. solves engine, clutch, gears, differentials, brakes and tyres together, in 4 smaller steps
6. applies the forces to the one rigid body
7. presses ruts, in mud only
8. adds air drag

The tyre is a tread that stretches and slides at a friction limit. It works at standstill, so the truck stays put on a
hill. Soft ground adds a bank the wheel has to push through; an existing rut makes that easier.

The truck weighs 9,500 kg empty. Cargo changes its mass and balance.

## Ground

| Surface | Peak grip | Sinks, normal load | Used in the game |
|---|---|---|---|
| Gravel | 0.65 | - | Yes |
| Rock | 0.80 | - | Yes |
| Wet earth | 0.55 | 3 cm | Yes |
| Grass | 0.50 | 3 cm | Yes |
| Sand | 0.55 | 13 cm | Yes |
| Snow | 0.20 | 4 cm | Yes |
| Mud | 0.50 | 14 cm | Yes |
| Deep mud | 0.42 | 30 cm | Yes |
| Earth | 0.68 | - | Only as a fallback |
| Asphalt, wet asphalt, ice | 0.85, 0.60, 0.10 | - | Only in tests |

Only mud keeps ruts. On sand, snow, grass and wet earth the wheel sinks without marking the ground, so it goes through
the visible surface.

## What is saved

In Unity's `PlayerPrefs`: the truck setup when its panel closes, and money, jobs done and best results after each job.
Best results are stored by the job's **place in the list**. A job in progress, the truck's position and the ruts are not
saved. Self-driving tests neither read nor save money and results.

## How to add things

- **A job:** add a `Make(...)` line at the **end** of `All` in the `Jobs` constructor (`Core/Delivery.cs`). Elsewhere in
  the list it would mix up saved best results. `DriveCheck` drives eight jobs; raise that number.
- **A route:** add a `Route` in `Land.Create`. Its number is also used for sign materials (`TrackLook.signs`), map
  colours (`RouteMap.Colors`), the jobs and the tests, so each of those needs an entry too.
- **A surface:** add it in `Core/Surface.cs`, with a source for its grip, then use it from a `SurfaceZone` or `Land`.
- **A second truck:** not supported yet. The only one is written out in `TestTrack.BuildTruck`.

## Known weaknesses

- **Fixed content:** trucks, routes, jobs, cargo and surfaces are in code. `TrackLook` is the only ScriptableObject.
- **Tight links:** no interfaces or events. `RouteMap` and `DeliveryRun` refer to each other, as do `CargoBed` and
  `TruckSetup`.
- **Mixed jobs:** `RouteMap` draws the map, shows panels, moves the truck and pauses the game. `TestTrack` builds both
  world and truck.
- **Repeated code:** path length and screen scale in three places each. Snow grip (`Land.Snow`) and snow colour
  (`OffroadGround.shader`) use different formulas, so their edges do not match everywhere.
- **Simple wheels:** no width, no side contact, no push back on loose objects. The solid axles are only drawn.
- **One assembly:** everything except Core is in Unity's default assembly, test code included.
- **No safety net:** without a valid `TrackLook` the game stops at start.
- **IMGUI:** all buttons and panels use Unity's debug-style UI, which makes garbage every frame.
