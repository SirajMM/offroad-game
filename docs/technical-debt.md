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
| D7 | After a frame of 0.33 s, 33 physics steps run at once: 4 ms on a computer. Only if a step ever costs more than 10 ms does the game fall behind for good ([measured](performance.md#physics-after-slow-frames)). On the S23 Ultra a step takes [0.94 ms, so 33 of them about 31 ms](performance.md#phase-14) (worked out, not tried). The limit waits for the owner's decision | measured on a computer | `ProjectSettings/TimeManager.asset` |
| D8 | Routes and hills are written in code, and so are the shapes of truck, cargo and buildings | code | `Core/Land.cs`, `Runtime/TruckModel.cs`, `CargoBed`, `Props` |
| D9 | `MudField` and `SurfaceZone` know each other. Left alone: wheels ask for them in every physics step. A test keeps other circles out | measured | `Runtime` |
| D10 | The lists of jobs and routes are written twice, for a mouse and for fingers. Making one of the two changes what players see | code | `MapLists` |
| D11 | Buttons and panels use IMGUI, which makes garbage every frame | code; amount not measured | `TruckInput`, `RouteMap`, `MapLists`, `DeliveryScreen`, `TruckSetup` |
| D13 | Wheels sink into sand, snow, grass and wet earth without marking it, 15 cm deep in the Sand Pit | measured | `TruckController.LeaveRut` |
| D14 | Snow grip and snow colour use different formulas | code | `Land.Snow`, `OffroadGround.shader` |
| D15 | Mud meshes are rebuilt on the processor and the mud picture is sent again up to 10 times a second | code | `Runtime/MudField.cs` |
| D16 | No LOD for rocks and hills; no occlusion culling; everything but far mud on phones casts shadows | code | `Scenery`, `LandMesh` |

## Low

| # | Debt | Evidence | Where |
|---|---|---|---|
| D18 | Path length and screen scale are each worked out in three places | code | `Delivery`, `DeliveryRun`, `DeliveryScreen`, `TruckSetup`, `RouteMap` |
| D19 | Brown dust on snow and wet earth | code | `Runtime/WheelEffects.cs` |
| D20 | Winch search and route finding make garbage, not every frame | code | `Winch.Search`, `DeliveryRun.Update` |
| D21 | Any Unity error counts as a failed driving test | measured | `DriveCheck.StopOnError` |
| D22 | "Create Test Scene" gives the scene new IDs each time | measured | `Editor/OffroadMenu.cs` |
| D23 | A restored truck stands in smooth mud: its ruts are not saved, only the depth of its wheels | measured | `Runtime/GameSave.cs`, `MudField` |
| D24 | Trees, rocks and posts have no IDs; a saved winch finds its anchor by place. Enough while nothing moves | code | `Runtime/Winch.cs` |
| D25 | Speed is not saved: ending the game stops a truck that runs away or tips over ([details](save-system.md#when-truck-or-ground-have-changed)) | code | `Runtime/GameSave.cs` |
| D26 | Going to the start of a route while carrying cargo is refused by the button only, not by what does it. No player can reach it another way today; a new interface could | code | `MapLists`, `RouteGuide.GoTo`; goes away with the [borders](plans/next-tasks.md#n3-borders) |
| D27 | Development builds grow by 1 to 2 MB a minute on a phone: the graphics driver keeps the names that Unity gives to parts of the picture ([measured](performance.md#where-the-growth-comes-from)). A release has no such names; that it does not grow is still to be shown on a phone | measured, release open | Not in our code. Goes away with a measured release |
| D28 | Branches between the camera and the truck are drawn in full and can hide the truck. The camera only keeps clear of what has a collider, and branches have none. Seen in the pictures of the new driving display | from the code, pictures | `TruckCamera`, needle shader; milestone C10 |

## Not known

- Whether the truck's shader works with the SRP Batcher: Unity's check gave two different answers.
- Garbage per frame on a phone. On the emulator 2 to 5 KB.
- How the game runs on any phone but the Galaxy S23 Ultra.
