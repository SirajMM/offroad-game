# Rules for working side by side

Set by the owner on 29 December 2026. Permanent. What each workstream shall reach is in the [roadmap](../../docs/roadmap.md); this file
says how they work without getting in each other's way.

## The workstreams and what they own

"Owns" means: others do not change these files without asking first. New files of a workstream go in its own folder.

| | Workstream | Owns today | New work goes to |
|---|---|---|---|
| A | Simulation engine | `Core/Powertrain`, `Core/Wheel`, `Core/Suspension`, `Core/Vehicle`, `Core/Winch`, `Core/Mathx`, `TruckController`, `Vehicle`, `VehicleBuilder`, `Winch`, `WinchAnchor`, `Vehicles/` | `Core` |
| B | Interface | `TruckInput`, `Pad`, `GuiStyles`, `TruckSetup`, `RouteMap`, `MapPicture`, `MapLists`, `RouteColors`, `DeliveryScreen`, `Notice`, `StartError` | `Runtime/Interface` |
| C | Graphics | `Shaders/`, `Materials/`, `Textures/`, `Settings/`, `TruckModel`, `MeshBuilder`, `WheelEffects`, `TruckCamera`, `TrackLook` | `Runtime/Picture`, `Art/` |
| D | Terrain and environment | `Core/Land`, `Core/Route`, `Core/RutField`, `MudField`, `SurfaceZone`, `LandMesh`, `Scenery`, `Props`, `FieldBuilder`, `RouteBuilder`, `GroundTypes` | `Runtime/World` |
| E | Sound | Nothing yet | `Runtime/Sound`, `Sound/` |
| F | Gameplay and content | `Core/Delivery`, `Core/Cargo`, `Core/Work`, `Core/RouteProgress`, `DeliveryRun`, `CargoBed`, `CargoTypes`, `Work`, `RouteGuide`, `Content/` | `Runtime/Game` |
| G | Speed | `PhoneQuality`, `WarmUp`, `FrameMeter`, `TimingCheck`, `docs/performance.md` | Measures everybody; changes others' files only with them |

Existing files are **not moved** for this. They move when they are worked on anyway, with their `.meta` file.

## Shared files

One workstream at a time, announced first, in a small change of its own:

- `Scenes/TestTrack.unity`, prefabs, `Settings/Pipeline.asset`, `ProjectSettings/`, `Packages/`
- `GameParts`, `TestTrack`: the one place where parts are connected
- `Saving/`, `GameSave`, `SavedProgress`: the version number of saved games goes up once per change, never in two branches at the same time
- `Core/Grounds`, `Core/Surface`: used by A and D
- `Editor/`, `tools/`, `CLAUDE.md`, `.claude/rules/`, `docs/roadmap.md`

Tests (`DevTools`, `Tests.Headless`) belong to the workstream whose behaviour they check. A new test gets a file of its own.

## Borders between the workstreams

1. **The simulation is written only by the simulation.** Interface, graphics, sound and gameplay read its state and hand in commands. They
   never set a speed, a force, a sinking depth or a wheel.
2. **Commands are checked where they arrive,** not by who sends them: a value out of range or at the wrong time does nothing harmful.
3. **What is read may not change anything.** With every reader switched off, the scripted drive gives the same checksum.
4. **A border is agreed before both sides build on it,** in [architecture](../../docs/architecture.md), with a test that holds it. After
   that it changes only together with everyone who uses it.
5. **No layer "for later".** A border is a struct, a method or an event that somebody uses now. See
   [when to abstract](architecture.md#when-to-abstract).

## Branches and folders

- One task, one branch, from `main`: `feature/<workstream>-<task>`, such as `feature/sound-engine`. Not on top of another workstream's
  branch, unless it needs that code; then say so in the plan.
- Parallel work gets its own `git worktree` with its own `Library`. Never copy a `Library`, never two Unity editors in one folder.
- A branch lives days, not weeks. Bring `main` in often. What cannot be finished soon is cut into smaller steps.
- An experiment is called `trial/...`, is never merged, and ends with a written result.
- **Only the owner's word merges into `main` or pushes.** One branch at a time, with the full tests on the merged state.

## Sessions and agents

- Each gets one task with: goal, files it may change, files it may not, tests to run, what "done" means. No two write the same file.
- At most **two** that write code at the same time, plus any that only read, plan or design. First check the memory: one Unity at a
  time, no emulator beside it.
- The result of an agent is a claim. Whoever puts the work together reads the change and runs the tests.

## Done means

A task may be offered for `main` when all of it is true. A stand-in, a drawing or a trial is named as such and never counts as done.

- [ ] The tests of the [testing rules](testing.md) ran on this very state, and new behaviour has a test of its own
- [ ] The scripted drive and the vehicle values are the same, or the owner agreed to the change and a source is named
- [ ] The game starts and can be played from start to delivery
- [ ] Within the [budget](../../docs/roadmap.md#12-budgets-on-phones) of the workstream, measured on a phone; or marked "phone check open"
- [ ] Every outside asset is in [third-party notices](../../THIRD_PARTY_NOTICES.md) with a licence that allows this public repository
- [ ] Rules of architecture and technology kept, documents and changelog updated, commits about one thing each
