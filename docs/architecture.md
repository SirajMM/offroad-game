# Architecture

How the game is put together today, and where it is weak. The plan to improve it is in [roadmap.md](roadmap.md).

## Assemblies

```mermaid
graph RL
  Runtime[Offroad.Runtime: the game] --> Core[Offroad.Core: rules and physics]
  Runtime --> Saving[Offroad.Saving: saved games]
  Saving --> Core
  DevTools --> Saving
  DevTools[Offroad.DevTools: self-driving tests] --> Runtime
  DevTools --> Core
  Editor[Offroad.Editor: menu, look, builds] --> Runtime
  Editor --> Core
```

An arrow means "uses". Nothing points the other way, and [physics tests](testing.md#physics-tests) check it.

| Assembly, folder in `Assets/Offroad` | What it may use | In a release |
|---|---|---|
| **Core** | Plain C# only. Its definition blocks Unity | Yes |
| **Saving** | Core and plain C#. Its definition blocks Unity | Yes |
| **Runtime** | Core, Saving, Unity, URP | Yes |
| **DevTools** | Runtime, Saving, Core, Unity, URP | No: only in the editor and in development builds |
| **Editor** | Runtime, Core, Unity, URP | No: only in the editor |

`Tests.Headless` compiles Core and Saving without Unity. The game does not know its tests: they start themselves, and switch
`SavedProgress` off so that a test never touches the player's money and results.

**The rule:** physics, money and job rules go in Core, everything about the saved file in Saving, and both get a headless
test. Runtime reads the ground, applies forces, draws, and takes input.

There are no prefabs or models. The hills, places and truck are built in code when the scene starts.

## Start of the scene

`TestTrack.Awake` first asks `TestTrack.Problem`: are the [lists](#content) of ground, cargo, places and jobs right, is a material, sign
or the colour grading missing, can a truck be built from its description? If something is wrong, or if anything goes wrong while
building, `StartError` switches everything off and shows a page; the reason is in the log. Builds stop on the same check
(`Editor/LookCheck`), also from the menu "Offroad > Check Setup".

Then it builds everything in this order and connects the parts through public fields:

1. Steps of 0.01 s, a limit of 60 frames a second
2. `Land.Create`: hills, erosion and the four routes
3. The test field, with its mud, hills, logs and rocks
4. `LandMesh`: the visible hills and their colliders
5. Signs, mud holes, rocks and trees along the routes, then the five stops
6. The truck, built by `VehicleBuilder` from its [description](#trucks), with winch, setup, cargo bed and effects
7. Input, map, jobs, `GameSave`, camera and colour grading
8. `WarmUp`, on phones only

After all of it has started and before the first physics step, `GameSave.Start` brings back the
[saved game](save-system.md#how-it-comes-back).

The scene file holds only the camera, the sun, the sky and one object with `TestTrack`, its `TrackLook`, its
`Vehicle` and the three lists.

## Trucks

A truck is a `VehicleSpec`: ID, weights, balance, steering, axles, collision boxes, tyres, engine and gears, winch, bed. The class
is plain C# in Core. The asset `Assets/Offroad/Vehicles/Heavy6x6.asset` holds one, and is the **only** place for the values of the
game's truck; the tests without Unity read the same file.

- **New truck:** Create > Offroad > Vehicle, fill in everything, set it at `TestTrack.vehicle`. There are no standard values:
  what is forgotten or impossible is named on the start page, by "Offroad > Check Setup", and stops a build.
- **The ID never changes** once players have the truck. Saved games name it.
- **Play works on a copy.** The asset is only read.
- **Not in it:** springs and tyre pressure, which are the player's setup (`SuspensionPreset`), and the shape (`TruckModel`).
- **Changing a value** of the 6x6 changes the driving and needs the owner's agreement. A test compares all 125 with
  `Tests.Headless/heavy-6x6.values.txt`; change both in the same commit.

Why it is done like this: [decision 22](architecture-decisions.md#22-a-truck-is-a-plain-description-in-core-kept-in-a-unity-asset).

## Content

Three assets in `Assets/Offroad/Content`, each with one list. They are the **only** place for these values; the tests without Unity read
the same files.

| Asset | Holds | Named by |
|---|---|---|
| `Cargo` | ID, name, look, mass, height of its middle, how fragile | Jobs |
| `Work` | Places: ID, name, buildings, route or position on the field. Jobs: ID, name, cargo, from, to | Saved games name jobs |
| `Grounds` | ID, grip, share left when sliding, rolling resistance, depth | `Grounds` in Core, which looks them up once |

- **IDs** are small letters, digits and dashes. A job's ID never changes once players have it. Names on the screen may change.
- **Worked out, not written down:** distance, time allowed, pay and bonus of a job (`Jobs`, `Pace` in Core).
- **Play works on a copy.** The assets are only read.
- **Wrong lists are refused** with every fault named: `Problems()` of each list.
- **Changing a value** needs the owner's agreement. A test compares all of them, and what follows from them, with
  `Tests.Headless/content.values.txt`. After an agreed change, `dotnet run --project Tests.Headless content` prints the new list.

Why it is done like this: [decision 23](architecture-decisions.md#23-jobs-cargo-places-and-ground-are-three-lists-that-name-each-other-by-id).

## Who does what

| Class | Job |
|---|---|
| `VehicleSpec` (Core), `Vehicle`, `VehicleBuilder` | What a truck is; the asset that holds it; builds the truck |
| `TruckController` | Reads the ground under each wheel, runs the physics, applies the forces |
| `Powertrain`, `TyreModel`, `SuspensionModel`, `Steering` (Core) | The physics itself |
| `RutField` (Core), `MudField` | Shape of the mud; its picture and wheel marks |
| `WinchModel` (Core), `Winch`, `WinchAnchor` | Winch rules; cable and hook; things to hook to |
| `Land`, `Route` (Core), `LandMesh`, `SurfaceZone` | Hills and roads; their picture; which ground is where |
| `CargoList`, `WorkList`, `GroundList` (Core), `CargoTypes`, `Work`, `GroundTypes` | The lists and their checks; the assets that hold them |
| `Jobs`, `Delivery`, `CargoState` (Core) | Places and jobs; stages and pay; damage to cargo |
| `DeliveryRun`, `CargoBed` | Runs a job on screen; shows and spills cargo |
| `TruckInput`, `Pad` | Keys and touch; buttons for several fingers |
| `TruckSetup`, `RouteMap` | The setup panel; the map and job list |
| `TruckCamera`, `WheelEffects` | Camera; mud, dust and dirt |
| `TruckModel`, `Scenery`, `Props`, `MeshBuilder` | Shapes made in code |
| `PhoneQuality`, `WarmUp` | Resolution that adapts; first drawing behind a loading screen |
| `SaveData`, `SaveUpgrade`, `SaveRepair` (Saving) | What is saved; older layouts; impossible values |
| `SaveFile`, `SaveWriter` (Saving) | The file with its backup; writing on another thread |
| `GameSave`, `SavedProgress` | When to save, and between file and game; whether and where |
| `StartError`, `Notice` | Page when the game cannot start; short messages to the player |
| `DriveCheck`, `CheckMode` (DevTools) | Self-driving tests; finding out whether to run them |
| `StartCheck`, `SaveCheck`, `TimingCheck`, `FrameMeter` (DevTools) | Broken starts; restarts; time of physics steps; frames, garbage and saves while something else drives |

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

Money, results, the running job with its cargo, the truck with setup, switches and winch, and the chosen route. All of it is
in [save-system.md](save-system.md). Ruts are not saved. Self-driving tests never touch a player's progress: they switch
saving off or use a folder of their own.

## How to add things

- **A job, a cargo, a place:** add an entry to its [list](#content) in the Inspector. No code. `DriveCheck` drives eight jobs; raise that
  number. New buildings or a new look of a cargo are shapes and need code: `PlaceKind` in `Props`, `CargoKind` in `CargoBed`.
- **A route:** add a `Route` with an ID of its own in `Land.Create`. Its number is also used for sign materials
  (`TrackLook.signs`), map colours (`RouteMap.Colors`), the jobs and the tests, so each of those needs an entry too.
- **A ground:** add an entry to `Grounds`, with a source for its grip in [game.md](game.md). To use it on the map, `Grounds` in Core has to
  know it; as a road it also needs a colour in the shader, whose order is that of `Ground`.
- **A second truck:** make a [description](#trucks). Its shape still needs code: `TruckModel` knows only the 6x6. Players cannot
  choose between trucks yet.
- **Something to save:** see [changing the layout](save-system.md#changing-the-layout).

## Known weaknesses

They are listed with evidence and place in [technical-debt.md](technical-debt.md). The largest: routes and shapes written in code,
two-way links between some classes, and wheels without width. Why things are the way they are
is in [architecture-decisions.md](architecture-decisions.md).
