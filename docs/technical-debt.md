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
| D20 | The search for something to winch to makes garbage, not every frame | code | `Winch.Search` |
| D21 | Any Unity error counts as a failed driving test | measured | `DriveCheck.StopOnError` |
| D22 | "Create Test Scene" gives the scene new IDs each time | measured | `Editor/OffroadMenu.cs` |
| D23 | A restored truck stands in smooth mud: its ruts are not saved, only the depth of its wheels. On trial, off: [they are kept](plans/route-ruts.md#ruts-in-the-mud-kept) | measured | `Runtime/GameSave.cs`, `MudField` |
| D24 | Trees, rocks and posts have no IDs; a saved winch finds its anchor by place. Enough while nothing moves | code | `Runtime/Winch.cs` |
| D25 | Speed is not saved: ending the game stops a truck that runs away or tips over ([details](save-system.md#when-truck-or-ground-have-changed)) | code | `Runtime/GameSave.cs` |
| D26 | `TruckSetup.Use` writes springs and dampers into the truck without checking them. Only the three built-in settings reach it today | code | `TruckSetup`; with the workshop (F3) |
| D27 | Development builds grow by 1 to 2 MB a minute on a phone: the graphics driver keeps the names that Unity gives to parts of the picture ([measured](performance.md#where-the-growth-comes-from)). A release has no such names; that it does not grow is still to be shown on a phone | measured, release open | Not in our code. Goes away with a measured release |
| D28 | Branches between the camera and the truck are drawn in full and can hide the truck. The camera only keeps clear of what has a collider, and branches have none. Seen in the pictures of the new driving display | from the code, pictures | `TruckCamera`, needle shader; milestone C10. On trial, off: [they give way](plans/clear-view.md). Solved for the menu: [its camera knows the boughs](plans/menu-camera.md) |
| D31 | The tyres that give way, on trial and switched off, have simplifications of their own: one body with the weight of the whole truck, full rolling radius, small stones between the points missed ([list](plans/tyre-contact.md#known-to-be-simplified)) | code | `TruckController.Giving`; with the axles (A7) |
| D32 | The winch's pull goes up and down by up to 110 kN from one step to the next under steady load; its mean is right, but it hauls 12 % faster than its motor allows on 35 degrees. A cure is on trial and needs the owner's yes ([figures](plans/winch-path.md#the-pull-of-todays-winch-flutters)) | measured | `Core/Winch.cs` |
| D33 | **Solved 31 December 2026.** The loaded trailer jumped from side to side with every step in sand: its wheels sank by the load of a spring whose damper answered to that same sinking one step late. Not the sideways force of the tyres, as was thought here. Both are worked out together now ([figures](results/2026-12-30-computer-trailer-trembling.md)) | measured | `Core/Wheel.cs`, `Runtime/Towing/TrailerController.cs` |
| D34 | **Solved 31 December 2026.** Over humps in sand and mud one axle of the loaded trailer, on trial, hung at the end of its springs while the rocker still gave it half of the load; its wheels left the ground and came back with a blow. The rocker has an end to its swing now, and a wheel in the air keeps the depth of the hollow below it ([figures](results/2026-12-30-computer-trailer-trembling.md#what-was-left-of-it-another-fault)). How far the rocker swings is judged. With it a trailer that fell onto its tail lies back a little less far, and was not offered to be set upright any more; that is put right too | measured | `Core/Trailer.cs`, `Runtime/Towing/TrailerController.cs` |
| D35 | The truck has the fault of D33 too: in loose sand from about 3 m/s and in the deepest mud, with standard or road setup, the loads of its wheels jump by up to 50 kN with every step, mostly left against right; the empty truck weighs 93 kN. With little air next to nothing in sand, 10 kN in the deepest mud. **A cure is on trial and switched off;** it changes how the truck drives there, and the reference drive: **needs the owner's yes** ([before and after](plans/steady-sinking.md)) | measured | `TruckController`, `TyreModel.StepSink`; workstream A |
| D36 | While the engine brakes the truck, the losses of the drivetrain count the wrong way round: the wheels lose 10 % less than the engine takes up. A real one brakes harder by its losses, not weaker. A change of driving, so for the owner | code | `Core/Powertrain.cs`, `SubStep` |
| D37 | On trial. The drum of the winch has its full speed at once. A trailer that is let down hangs in a loose cable for up to a second and is caught with 80 to 120 kN; the first pull at a loose cable is about 50 kN. A drum that starts softly would cure both, but would change every pull at a tree | calculation without Unity | `Core/Winch.cs`, `Core/CableBetween.cs` |
| D39 | On trial. The cable to something that moves is a straight line: through trunks, and through the trailer when that turns under it | code | `Winch.cs`, `PullBoth` |
| D40 | Today's sinking counts at most 1.6 times the usual load, a limit set by judgement. So in deep mud every loaded truck reaches the same 31 cm, with 2.9 t of logs as with 4.6 t. To change it changes the drive: the owner's word | measured | `TyreModel.StepSink` |
| D41 | Today's sinking does not know how wide or high a tyre is: 395/85 R20 sink 24.8 cm on average in deep mud, today's 24.5. A wide tyre brings nothing there. The [measured soils](plans/soil-pressure.md), on trial, know it. The owner's word | measured | `TyreModel.StepSink` |
| D42 | On trial: in measured soils wet earth holds the towed truck back by 0.106 of its weight, published are 0.04 to 0.08. Before the printed footprint it was 0.069. Likely cause: the wheels stand 4.9 instead of 2.6 cm deep, and the set rolling value of wet earth, 0.050, already contains what pressing the ground costs, so that counts twice. To count only the tyre's own loss there needs the owner's word, and sand would then be too easy | worked out without the game, held by a test at 0.106 | `Soil.cs`, `TyreModel.RollingTorque`, [figures](plans/soil-pressure.md#what-holds-the-truck-back-against-published-figures) |
| D43 | On trial: in measured soils deep mud holds the towed truck back by 0.445 of its weight; the range in the list, 0.1 to 0.35, is judgement. One wheel in fresh mud by 0.54, in deep mud by 0.71 of its load, where the test allowed 0.45. Likely cause: the clays give way at 95 to 100 kPa, before the tyre does, so wheels stand 31 to 41 cm deep; whether the formula holds that deep is not known. A source for our mud, with moisture, would settle it | the same, held at 0.445, 0.538 and 0.705 | `Soil.cs` |
| D44 | **Solved 31 December 2026.** On trial, ruts on the routes made 3.2 KB for each new piece and, after about 0.7 km of fresh soft ground, up to 1 KB of garbage for each piece that was put away. The room for 1365 open pieces is made when ruts are switched on, and what is packed lies in blocks that are used again ([figures](plans/route-ruts.md#no-garbage-while-driving)) | measured without the game | `RutStore`, `ByteStock` |
| D45 | The waves on water, in tests only, are worked out by the processor and sent as a picture up to 25 times a second: about 0.4 ms together on a computer while the water moves, nothing while it is smooth. On a phone nothing was measured. If it is too much there, they go [to the graphics chip](architecture-decisions.md#57-the-waves-stay-on-the-processor-for-now-the-graphics-chip-comes-next) | measured in the editor | `Ripples`, `WaterPicture` |
| D46 | **The index of roads is solved, 31 December 2026:** it kept every point of a road for each square of 8 m, 4.6 MB on the large map; now it keeps where each stretch begins and ends, 0.4 MB, and finds the same to the bit. Heights, roads and picture of the large map, on trial, are now about 7.4 MB on a phone, below the proposed share of 10. What is left: the picture is not packed, 5.8 MB of it | measured without the game; for a phone worked out | `MapPicture` |
| D47 | The land is worked out at every start, and rain makes small differences large: with other mathematics (.NET instead of Unity's Mono) the large map comes out up to 1.5 m different, nine tenths of it within 9 cm. So a phone may have another land than the computer on which everything is tested. For the large map the file ends that; the usual map has none | measured between two programs on one computer; a phone was not asked | `Land.Rain`; the part `land-file` writes what a phone works out, to be compared |
| D48 | Unity's Terrain was compared for time, memory and heights only. How it looks and what it costs to draw is not known | measured in the editor | `TerrainTrial` |
| D49 | The session for picture and heat was only tried with a stand-in for adb and the phone. Names of the files for the clock of the graphics chip and for heat can differ on a real one | tested with a stand-in | `tools/phone-check.sh`, `tools/phone-check-test.sh` |
| D50 | What a release no longer carries was measured with builds for Linux. The way is the same for Android, but no Android build was made with it | measured on a computer | `TrialInBuilds`, `AndroidBuild` |
| D51 | The rock of today's ground chooses the size of its pictures inside a branch, where the point beside may hold anything. It can only read a picture too coarse or too fine at the edge of rock, never a wrong colour; left as it is, because a change would touch the picture of the game | from the code Unity makes | `OffroadGround.shader`, `BranchCheck` |
| D52 | Easing off before a phone gets hot was tried with made-up answers only. When it goes up again (60 s below 0.75), how much shorter shadows get (0.7) and how much earlier things get simpler (0.8) is judgement. On iOS nobody asks the phone | assumed | `Easing`, `PictureLevel`, `HeatWatch` |
| D53 | **On trial, repaired:** with the [tyres that give way](plans/tyre-contact.md) and without solid axles, the hardest setup a player can choose (2.4 Hz, 0.80, 0.90, full anti-roll bar) made an empty truck tremble while it stood: a wheel by 3.1 mm, its load by up to 4.4 kN from one step to the next. The damper worked with the speed before the step. Now it works with the one after it, as in the solid axles: 24 N, no movement. Without Unity steps of up to 23 ms are calm, before under 10. The spring of the tyre and the bump stop still work with the state before the step | measured in the editor, `rear-pair-trembles`, and without Unity | `GivingWheel.Drive`, `TruckController.Giving` |
| D54 | **On trial:** setting the truck down, at RECOVER, at the start and when the tyres are changed, takes a visible time. 60 rough places, in the editor, on average and at most: today 1.5 and 8 ms, tyres that give way 63 and 410, solid axles 217 and 1,347, the rear pair 437 and 2,694. Every try of a place asks the ground again for every wheel; the pair asks its two axles in turns on top, up to 10 times | measured in the editor, `rear-pair-down`; not on a phone | `AxleRest`, `TruckController.Axles`, `TruckController.Giving` |
| D55 | **On trial:** on the Forest Track a rear wheel is pressed with up to 247 kN for single steps on solid axles and 285 as a pair (today 104), in the Rock Canyon once with 202. Printed footprints end at 106 kN. Where and why is not known | measured in the editor, `part-roads-pair`; `part-roads-peaks` is written to find the place and has not run | `TruckController.Giving`, `TruckController.Axles` |

## Not known

- Whether the truck's shader works with the SRP Batcher: Unity's check gave two different answers.
- Garbage per frame on a phone. On the emulator 2 to 5 KB.
- How the game runs on any phone but the Galaxy S23 Ultra.
