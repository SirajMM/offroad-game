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

Then it has everything built in this order:

1. Steps of 0.01 s, a limit of 60 frames a second
2. `Land.Create`: hills, erosion and the four routes
3. `FieldBuilder`: the test field, with its mud, hills, logs and rocks
4. `LandMesh`: the visible hills and their colliders
5. `RouteBuilder`: signs, mud holes and rocks along the routes, then the five stops. Then the trees beside the mud
6. The truck, built by `VehicleBuilder` from its [description](#trucks), with winch, setup, cargo bed and effects
7. `GameParts`: input, routes, map, jobs, `GameSave`, camera and colour grading, [connected](#how-the-parts-know-each-other)
8. `WarmUp`, on phones only

With the [large map on trial](plans/large-map-play.md) `WorldStream` and `WorldForest` take the place of step 4 and of the forest. Whoever puts the truck somewhere asks `RouteGuide.Ground` first,
so that the ground is there.

After all of it has started and before the first physics step, `GameSave.Start` brings back the
[saved game](save-system.md#how-it-comes-back).

The scene file holds only the camera, the sun, the sky and one object with `TestTrack`, its `TrackLook`, its
`Vehicle` and the three lists.

## How the parts know each other

`GameParts` is the only place that knows all parts. It makes and connects them through public fields. An arrow means "knows and
calls"; dotted is an event, so the lower part does not know who listens.

```mermaid
graph TD
  TruckInput --> RouteMap & DeliveryScreen & DeliveryRun & TruckSetup & Winch
  TruckCamera --> TruckInput
  DeliveryScreen --> RouteMap & DeliveryRun
  RouteMap --> MapPicture & MapLists & RouteGuide & DeliveryRun
  MapLists --> RouteGuide & DeliveryRun
  RouteGuide --> RouteProgress[RouteProgress, Core] & DeliveryRun & Winch
  DeliveryRun --> CargoBed --> TruckSetup
  GameSave --> RouteGuide & DeliveryRun & TruckSetup & TruckInput & Winch
  DeliveryRun -.->|Changed| GameSave
  TruckSetup -.->|Closed| GameSave
```

- **Down the arrows a direct call,** because it has to happen now and in order. **Up the arrows an event** of the part itself, without values.
  Who listens stops listening in `OnDestroy`.
- **No circles.** A test reads the sources and fails when classes know each other in a circle. One is known and left alone: `MudField` and
  `SurfaceZone`, which the wheels use in every physics step.
- **The order of the parts matters:** input, routes, map, job, saving. Whoever comes first gets a tap and sees a frame first. A test holds it.
- **`RouteMap` stops the time** while the map is open, and lets it run when it ends.

Why it is done like this: [decision 24](architecture-decisions.md#24-few-parts-connected-in-one-place-and-no-circles).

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
| `MudTracks` (Core), `MudRuts` | Ruts of the mud, kept between two sessions; on trial and off |
| `GroundFile` | A file for what wheels did to the ground: copied in the frame, packed and written outside it |
| `RutStore` (Core), `RouteRuts`, `RutPicture` | [Ruts along the routes](plans/route-ruts.md), on trial and off: storage, switch, picture |
| `Soil`, `SoilBed`, `SoilBeds` (Core) | [Sinking in measured soils](plans/soil-pressure.md), on trial and off |
| `WinchModel` (Core), `Winch`, `WinchAnchor`; on trial `CableBetween` (Core) | Winch rules; cable and hook; things to hook to; the cable when both ends move |
| `LoneTruck`, `TruckController.Driverless` | [A truck without a driver](plans/driverless-truck.md): rolls, sinks, sleeps and wakes |
| `PlayersTruck` | Which truck is the player's. Whoever is not given it when the game is built asks here, never for the first truck that is found |
| `StuckTruck` | [One such truck to pull out](plans/stuck-truck.md), on trial and off: puts it beside a road, says when it is free, keeps ground under it on the large map. `GameSave` keeps where it is and gives it back before the own truck is set down Read by `TrailerSign` on both maps |
| `Land`, `Route` (Core), `LandMesh`, `SurfaceZone` | Hills and roads; their picture; which ground is where |
| `CargoList`, `WorkList`, `GroundList` (Core), `CargoTypes`, `Work`, `GroundTypes` | The lists and their checks; the assets that hold them |
| `Jobs`, `Delivery`, `CargoState` (Core) | Places and jobs; stages and pay; damage to cargo |
| `DeliveryRun`, `DeliveryScreen`, `CargoBed` | Runs a job; what the player sees of it; shows and spills cargo |
| `RouteProgress` (Core), `RouteGuide` | When a route counts as driven; follows the truck and puts it at a start |
| `TestTrack`, `FieldBuilder`, `RouteBuilder`, `GameParts` | Checks and starts everything; the test field; what stands along the routes; makes and connects the parts |
| `TruckInput`, `OldTouchControls`, `Pad`, `GuiStyles` | Keys and what the driver wants; buttons, wheel and pedals of the old interface; several fingers; the look of panels |
| `Screens`, `ScreenArea`, `Look`, `Texts`, `Options`, `NewInterface` (Interface) | [The new interface](#the-new-interface): which page is open; sizes and safe area; colours and type; all words; the settings; the switch |
| `MenuPage`, `NewGamePage`, `SettingsPage`, `PausePage`, `LoadingPage`, `MenuCamera` | One page each; the camera behind the menu |
| `Crown`, `Crowns` | [What a tree covers](plans/menu-camera.md) when one looks past it; the trees that are shown near a place, whichever forest that is |
| `DrivingDisplay`, `Dash`, `JobCard`, `SmallMap`, `WinchPanel`, `WorldMarks`, `SteeringField`, `Pedal` | What is on the screen while driving |
| `WhatMatters`, `Fader` | On trial: what of it matters now, on the way or standing, and how pieces come and go ([calm display](plans/driving-display.md)) |
| `SteeringWheel` (Core), `WheelGrip` | [The steering wheel for the thumb](plans/steering.md): what a finger going round it makes of the steering; the finger on it |
| `MapPage`, `MapCard`, `MapView`, `MapTouch`, `MapLines`, `AskPanel` | The page with map, jobs and routes; one line of its lists; the map itself; fingers on it; its roads; the question before giving up |
| `SetupPage`, `ReceiptPage`, `Aside` | The truck setup and the receipt; moves the picture aside so the truck is seen beside the receipt |
| `Say`, `ScrollList`, `Slide`, `WordButton` | How money, distances, weights and times are written, the same everywhere; a list that scrolls; a slider; a button that can be closed and says why |
| `PartList`, `Workshop`, `TruckFigures` (Core), `TruckParts`, `Garage`, `GaragePage` | [The garage](plans/truck-parts.md#the-garage-on-trial), on trial and off: what parts there are and what may be fitted; the values shown; the asset; the parts of the truck in the scene and how they are changed; the page |
| `TruckSetup`, `RouteMap`, `MapPicture`, `MapLists` | Setup of the truck and its old panel; which list and route the map shows, small map and old full page; the picture of the land; the old lists of jobs and routes |
| `TruckCamera`, `WheelEffects` | Camera; mud, dust and dirt |
| `TruckEar`, `GearTeeth` (Core) | Turn the state after each step into what can be heard: loudness of each ground, teeth a second, blows |
| `TruckSound`, `DrivingSound`, `Handover` (Core) | What is heard, as plain numbers; hands the newest of them to the sound thread, and neither thread waits |
| `TruckVoice` with `GearVoice`, `GroundVoice`, `WinchVoice`, `KnockVoice`, `StallVoice` (Core), `TruckSoundSource`; on trial `HaulEar`, `HaulVoice` (cable, logs, play, springs), `TrailerEar`, `TrailerVoice`, `TrailerSoundSource`, `PlaceEar`, `EchoVoice` | The sound worked out from it; plays it where the truck is, silent while time stands still or hurries ([why](architecture-decisions.md#29-the-trucks-sound-is-worked-out-while-playing), [the drive](architecture-decisions.md#30-the-sounds-of-driving-are-worked-out-too)) |
| `TruckModel`, `Scenery`, `Props`, `MeshBuilder` | Shapes made in code |
| `PhoneQuality`, `WarmUp` | Resolution that adapts; first drawing behind a loading screen |
| `SaveData`, `SaveUpgrade`, `SaveRepair` (Saving) | What is saved; older layouts; impossible values |
| `SaveFile`, `SaveWriter` (Saving) | The file with its backup; writing on another thread |
| `GameSave`, `SavedProgress` | When to save, and between file and game; whether and where |
| `StartError`, `Notice` | Page when the game cannot start; short messages to the player |
| `DriveCheck`, `CheckMode` (DevTools) | Self-driving tests; finding out whether to run them |
| `Easing` (Core), `HeatWatch` | On trial, off: how far the picture eases off before a phone gets hot, and what Android says about its heat. [Why](architecture-decisions.md#56-easing-off-asks-android-itself-and-a-rule-without-unity-decides) |
| `WishedSettings`, `FixedPicture`, `LevelsCheck`, `SessionCheck` (DevTools) | For measuring on a phone: settings given with the start, a picture that keeps its resolution, what Android says about heat; the eight ways to draw; whether all of that works |
| `MemoryKinds`, `MemoryCheck` (DevTools) | What the world holds in memory, shared out by kind, and its limits |
| `LandFile` (Core), `LandWriter` (Editor) | Heights of the large map before its roads, from a file or worked out; writing that file |
| `TrialParts`, `TrialInBuilds` (Editor) | Finds what is on trial, in the editor by path, in a development build through an object in its scene; a release has none ([why](architecture-decisions.md#53-what-is-on-trial-is-packed-through-the-scene-of-a-development-build-not-through-resources)) |
| `DesktopBuild` (Editor), `BuiltCheck`, `LandFileCheck`, `TerrainTrial`, `LogEndsCheck` (DevTools) | Builds for the computer and what they hold; what a real build does; the parts `land-file`, `terrain`, `log-ends` |
| `StartCheck`, `SaveCheck`, `SceneCheck`, `TimingCheck`, `FrameMeter` (DevTools) | Broken starts; restarts; the built scene as a list; time of physics steps; frames, garbage and saves while something else drives |

## The new interface

In `Runtime/Interface`, made with uGUI ([why](architecture-decisions.md#30-the-new-interface-is-made-with-ugui-by-code)). In development builds only; `NewInterface.InReleases` is the
one switch for releases and stays off until the owner has accepted it.

- **`Screens` is the only class that knows all pages.** It decides which one is open and whether time runs. Pages raise events and know nothing of each other.
- **It reads, and hands in commands, never more:** `TruckState`, `WheelState` and `DeliveryRun` in, `TruckInput.Controls` out
  ([borders](#what-others-may-read-and-how-they-give-commands)). Each value is drawn anew only when it changes, and what moves lies on another canvas than what stands still. A text
  that changes while driving is laid out once with its longest value (`Ui.Reserve`), because TextMesh Pro asks for memory whenever a text gets longer than it ever was.
- **The old pages stay for releases, the commands are shared.** With the new interface `RouteMap`, `MapLists`, `TruckSetup` and `DeliveryScreen` draw nothing. Both interfaces take a
  job, give it up, go to a start and turn a setting through the same methods, so the same job leaves the same saved file, byte for byte (tested). The map is the one picture of `MapPicture`.
- **What is closed is closed twice:** the page closes the button and says why, and the command refuses it by itself.
- **Time stands on every page but the driving display.** Lost cargo is shown on the truck for 2.5 s before its receipt opens.
- **`ScreenArea` lays out in points inside the safe area,** 430 from top to bottom on a phone and 820 on a tablet.
- **Settings are kept in `PlayerPrefs`,** apart from the saved game: a new game or a damaged save does not touch them.
- **A new game keeps the old one:** `GameSave.StartOver` puts the progress beside its file as `progress-before-<date>.save`, then writes an empty one and loads the scene again. If the disk
  refuses at any point, the progress stays as it was. The game cannot bring the copy back yet.
- **With it the scene is built in steps,** one a frame behind `LoadingPage`, in the same order as [without](#start-of-the-scene). Time stands still until all is there. A truck that was not
  restored then settles at three times the speed, with the same steps.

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

With `GivingTyres`, off unless a test or a development build sets it, steps 2, 3 and 6 are others: a tyre with width that gives way, and a wheel with a weight of its own
([plan and figures](plans/tyre-contact.md)). With `SolidAxles` besides, off as well, two wheels move as one beam
([plan and figures](plans/solid-axles.md)), and with `PairedAxles` on top the last two share their springs
([plan and figures](plans/rear-axles.md)). The old way stays beside all of them.

The tyre is a tread that stretches and slides at a friction limit. It works at standstill, so the truck stays put on a
hill. Soft ground adds a bank the wheel has to push through; an existing rut makes that easier.

The truck weighs 9,500 kg empty. Cargo changes its mass and balance.

## What others may read, and how they give commands

The simulation is written by the simulation only. Everybody else gets a **copy** and hands in **commands**.

| | How | Checked where |
|---|---|---|
| Truck: speed, engine, gear, clutch, pedals, switches, load | `TruckController.State`, a `TruckState` | - |
| Each wheel: ground, load, slip, force, sinking, spring, steering | `WheelCount`, `WheelState(i)` | - |
| Winch: cable, pull, hook | Values of `Winch` that can only be read | - |
| Pedals, gear, switches, steering | `TruckController.Input`, `SteerInput` | `DriverInput.Checked`, `Mathx.Command`: not a number is 0, too much is the limit |
| Load on the bed | `SetLoad` | Refuses what no load can be |
| Winch | `Reel`, `Hook` | Hooks only what is there and in reach, and says whether it did |
| Go to the start of a route | `RouteGuide.GoTo` | Refuses with cargo on board, and says so |

- The copy is made at the end of each step, and after starting, loading a game and recovering. Reading it makes no garbage.
- `Wheels` and `Powertrain` are for saving and for tests. A [test](../Tests.Headless/BorderTests.cs) reads the code and fails when a display, an effect or a job uses them
  or pushes the truck.
- The part `borders` of the self-driving test holds the rest: the copy equals the parts in all 4,000 steps of the scripted drive; with every reader
  switched off the drive is the same to the bit; senseless commands do no harm.
- A setting of the truck goes through `TruckSetup.Turn`, which keeps it inside `SetupLimits` and leaves out what is not a number.
- **Open:** `TruckSetup.Use` still writes the springs and dampers of a ready-made setup directly, unchecked. It gets its check with the workshop (F3).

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
in [save-system.md](save-system.md). Ruts are only saved by [trials that are switched off](save-system.md#not-saved-on-purpose). Self-driving tests never touch a player's progress: they switch
saving off or use a folder of their own.

## How to add things

- **A job, a cargo, a place:** add an entry to its [list](#content) in the Inspector. No code. `DriveCheck` drives eight jobs; raise that
  number. New buildings or a new look of a cargo are shapes and need code: `PlaceKind` in `Props`, `CargoKind` in `CargoBed`.
- **A route:** add a `Route` with an ID of its own in `Land.Create`. Its number is also used for sign materials
  (`TrackLook.signs`), map colours (`RouteColors`), the jobs and the tests, so each of those needs an entry too.
- **A ground:** add an entry to `Grounds`, with a source for its grip in [game.md](game.md). To use it on the map, `Grounds` in Core has to
  know it; as a road it also needs a colour in the shader, whose order is that of `Ground`.
- **A second truck:** make a [description](#trucks). Its shape still needs code: `TruckModel` knows only the 6x6. Players cannot
  choose between trucks yet.
- **Something to save:** see [changing the layout](save-system.md#changing-the-layout).

## Known weaknesses

They are listed with evidence and place in [technical-debt.md](technical-debt.md). The largest: routes and shapes written in code,
two-way links between some classes, and wheels without width. Why things are the way they are
is in [architecture-decisions.md](architecture-decisions.md).
