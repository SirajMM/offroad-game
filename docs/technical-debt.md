# Technical debt

Shortcuts and weaknesses in what exists. Missing features are in the [roadmap](roadmap.md). Remove a line when it is
solved, and name it in the changelog. Numbers are not used again.

**Evidence:** *measured* = it was run; *code* = read in the source, effect not measured; *assumed* = not checked.

## High

| # | Debt | Evidence | Where |
|---|---|---|---|
| D4 | All six quality levels use the same pipeline, so there is no setting for weaker phones | code | `Editor/OffroadLook.cs`, `ProjectSettings/QualitySettings.asset` |
| D6 | No real release yet: final app ID, company name, version numbers and key are missing | code | [android-build.md](android-build.md) |

## Medium

| # | Debt | Evidence | Where |
|---|---|---|---|
| D7 | After a frame of 0.33 s, 33 physics steps run at once: 4 ms on a computer. Only if a step ever costs more than 10 ms does the game fall behind for good ([measured](performance.md#physics-after-slow-frames)). The limit waits for the cost of a step on a phone and the owner's decision | measured on a computer | `ProjectSettings/TimeManager.asset` |
| D8 | Routes and hills are written in code, and so are the shapes of truck, cargo and buildings | code | `Core/Land.cs`, `Runtime/TruckModel.cs`, `CargoBed`, `Props` |
| D9 | Classes that know each other in a circle: `RouteMap` and `DeliveryRun`, `Pad` and `TruckSetup`, `MudField` and `SurfaceZone` ([plan](plans/phase-1.4.md)) | measured | `Runtime` |
| D10 | `RouteMap` draws, shows panels, moves the truck and pauses; `TestTrack` builds the world and connects everything | code | `Runtime` |
| D11 | Buttons and panels use IMGUI, which makes garbage every frame | code; amount not measured | `TruckInput`, `RouteMap`, `DeliveryRun`, `TruckSetup` |
| D13 | Wheels sink into sand, snow, grass and wet earth without marking it, 15 cm deep in the Sand Pit | measured | `TruckController.LeaveRut` |
| D14 | Snow grip and snow colour use different formulas | code | `Land.Snow`, `OffroadGround.shader` |
| D15 | Mud meshes are rebuilt on the processor and the mud picture is sent again up to 10 times a second | code | `Runtime/MudField.cs` |
| D16 | No LOD for rocks and hills; no occlusion culling; everything but far mud on phones casts shadows | code | `Scenery`, `LandMesh` |

## Low

| # | Debt | Evidence | Where |
|---|---|---|---|
| D18 | Path length and screen scale are each worked out in three places | code | `Delivery`, `DeliveryRun`, `TruckSetup`, `RouteMap` |
| D19 | Brown dust on snow and wet earth | code | `Runtime/WheelEffects.cs` |
| D20 | Winch search and route finding make garbage, not every frame | code | `Winch.Search`, `DeliveryRun.Update` |
| D21 | Any Unity error counts as a failed driving test | measured | `DriveCheck.StopOnError` |
| D22 | "Create Test Scene" gives the scene new IDs each time | measured | `Editor/OffroadMenu.cs` |
| D23 | A restored truck stands in smooth mud: its ruts are not saved, only the depth of its wheels | measured | `Runtime/GameSave.cs`, `MudField` |
| D24 | Trees, rocks and posts have no IDs; a saved winch finds its anchor by place. Enough while nothing moves | code | `Runtime/Winch.cs` |
| D25 | Speed is not saved: ending the game stops a truck that runs away or tips over ([details](save-system.md#when-truck-or-ground-have-changed)) | code | `Runtime/GameSave.cs` |
| D26 | A restart of the scene with the map open leaves time standing still. The game never restarts its scene today | measured | `RouteMap.Toggle` |

## Not known

- Whether the truck's shader works with the SRP Batcher: Unity's check gave two different answers.
- Garbage per frame on a phone. On the emulator 2 to 5 KB.
- How the game runs on any phone but the Galaxy S23 Ultra.
