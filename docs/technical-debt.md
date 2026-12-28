# Technical debt

Shortcuts and weaknesses in what exists. Missing features are in the [roadmap](roadmap.md). Remove a line when it is
solved, and name it in the changelog. Numbers are not used again.

**Evidence:** *measured* = it was run; *code* = read in the source, effect not measured; *assumed* = not checked.

## High

| # | Debt | Evidence | Where |
|---|---|---|---|
| D2 | A missing or broken `TrackLook` stops the game at start | measured | `Runtime/TestTrack.cs` |
| D3 | When Android ends the app in the background, the running job, the truck's place and setup changes in an open panel are lost. Money and results are safe: they are saved when a job ends ([plan](plans/phase-1.1.md)) | code | `Runtime/TruckSetup.cs`, `DeliveryRun.cs` |
| D4 | All six quality levels use the same pipeline, so there is no setting for weaker phones | code | `Editor/OffroadLook.cs`, `ProjectSettings/QualitySettings.asset` |
| D6 | No real release yet: final app ID, company name, version numbers and key are missing | code | [android-build.md](android-build.md) |

## Medium

| # | Debt | Evidence | Where |
|---|---|---|---|
| D7 | After a frame of 0.33 s, 33 physics steps run at once. If a step ever costs more than 10 ms, the game falls to about four frames a second ([measured](plans/phase-1.1.md#what-was-measured)) | measured on a computer | `ProjectSettings/TimeManager.asset` |
| D8 | Trucks, routes, jobs, cargo and surfaces are written in code | code | `TestTrack.BuildTruck`, `Core/Land.cs`, `Core/Delivery.cs` |
| D9 | `RouteMap` and `DeliveryRun` refer to each other, as do `CargoBed` and `TruckSetup` | code | `Runtime` |
| D10 | `RouteMap` draws, shows panels, moves the truck and pauses; `TestTrack` builds world and truck | code | `Runtime` |
| D11 | Buttons and panels use IMGUI, which makes garbage every frame | code; amount not measured | `TruckInput`, `RouteMap`, `DeliveryRun`, `TruckSetup` |
| D12 | Best results are saved by a job's place in the list | code | `Runtime/DeliveryRun.cs` |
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

## Not known

- Whether the truck's shader works with the SRP Batcher: Unity's check gave two different answers.
- Garbage per frame on a phone.
- How the game runs on any phone but the Galaxy S23 Ultra.
