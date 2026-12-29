# Plan for phase 1.4: the map and the start taken apart

**Agreed by the owner on 29 December 2026.** Built the same day on branches, each on top of the one before, on `main` (`490a22f`), and
merged the same day with the owner's yes (`b6d6d6d`). The game looks, drives, pays and saves exactly as before. Facts are **from the code** unless marked, and
describe the state before this phase; **measured** means in the Unity editor on a computer on that day.

| | Section | Branch | State |
|---|---|---|---|
| 1 | Hold on to today | `feature/scene-record` | Done: parts `scene` and `save-session`, twice the same |
| 2 | Small knots | `feature/panel-knots` | Done, all equal |
| 3 | Routes | `feature/route-guide` | Done, all equal; 14 tests without Unity |
| 4 | Jobs | `feature/delivery-screen` | Done, all equal |
| 5 | Map | `feature/map-parts` | Done, all equal; the standing time is mended; part `save-restarts` |
| 6 | Start | `feature/start-parts` | Done, all equal |
| 7 | Test against circles, documents, builds, emulator | `docs/phase-1.4-results` | Done ([results](../testing.md#phase-14-the-map-and-the-start-taken-apart)). The S23 Ultra passed, 20 minutes without a break are open |

**Different from the plan:** the colours of the routes got a small class of their own (`RouteColors`). The order of calls is held by the
order of the parts and by the played session, not written down as a list of its own. That a job cannot be left by "Go to start" while
carrying was tried with real taps in the touch version; the mouse version has the same lines as before and was only read.

## Why

Sound, a main menu, a garage and weather come next in the [roadmap](../roadmap.md). Each would today have to be added to one of two
classes that already do too much:

| Class | What it does today |
|---|---|
| `RouteMap`, 388 lines | Paints the map; remembers how far a route was driven; moves the truck to a start; stops the game's time; shows the small map, the route's name and the full page with jobs and routes, for mouse and for fingers |
| `TestTrack`, 279 lines | Checks the assets; builds field, hills, logs, rocks, signs, mud and places; makes truck, input, map, jobs, saving, camera and light, and connects them |

`DeliveryRun` (249 lines) is mixed in the same way: it runs the job and also draws bar, goal mark and receipt.

Three pairs of classes know each other in a circle (measured with a script over all 34 types of `Runtime`):

| Circle | Because of | In this phase |
|---|---|---|
| `DeliveryRun` and `RouteMap` | The map shows and takes jobs; the job asks the map for the land, its colours and whether it is open, and opens it for the next job | Solved |
| `Pad` and `TruckSetup` | Buttons ask how much of the screen the panel covers; the panel is made of buttons | Solved |
| `MudField` and `SurfaceZone` | A zone may be mud; mud has a zone | **Left alone:** wheels use it in every physics step, and terrain is not part of this phase |

## How the parts depend on each other

An arrow means "knows and calls". Dotted: an event, so the lower part does not know who listens.

**Today**

```mermaid
graph TD
  TestTrack -->|makes and connects| all[all parts below]
  TruckInput --> RouteMap & DeliveryRun & TruckSetup & Winch
  TruckCamera --> TruckInput
  RouteMap <-->|circle| DeliveryRun
  RouteMap --> Winch
  DeliveryRun --> CargoBed --> TruckSetup
  GameSave --> RouteMap & DeliveryRun & TruckSetup & TruckInput & Winch
  DeliveryRun -.->|Changed| GameSave
  TruckSetup -.->|Closed| GameSave
```

**After**

```mermaid
graph TD
  TestTrack --> GameParts & FieldBuilder & RouteBuilder
  GameParts -->|makes and connects| all[all parts below]
  TruckInput --> RouteMap & DeliveryScreen & TruckSetup & Winch
  TruckCamera --> TruckInput
  DeliveryScreen --> RouteMap & DeliveryRun
  RouteMap --> MapPicture & RouteGuide & DeliveryRun
  RouteGuide --> RouteProgress[RouteProgress, Core] & DeliveryRun & Winch
  DeliveryRun --> CargoBed --> TruckSetup
  GameSave --> RouteGuide & DeliveryRun & TruckSetup & TruckInput & Winch
  DeliveryRun -.->|Changed| GameSave
  TruckSetup -.->|Closed| GameSave
```

| Part | Its one job | Kind |
|---|---|---|
| `RouteProgress` | How far a route was driven, and when it is finished. A rule, so it gets tests without Unity | Plain class in Core |
| `RouteGuide` | Feeds it the truck's place; chooses a route; puts the truck at its start | Component |
| `MapPicture` | Paints map and arrow once, and frees them | Plain class, owned by `RouteMap` |
| `RouteMap` | Small map and full page; opening, closing, and stopping time while open | Component, as today |
| `DeliveryRun` | Runs the job. Draws nothing and knows no map | Component, as today |
| `DeliveryScreen` | Bar, goal mark, receipt, Load button | Component |
| `FieldBuilder`, `RouteBuilder` | Build the test field; signs, mud, rocks and places along the routes | Plain classes |
| `GameParts` | Makes truck, input, map, jobs, saving, camera, and connects them | Plain class |
| `TestTrack` | The assets, the check, the order of building, the error page | Component, as today: the scene file does not change |

The lists of jobs and routes for mouse and for fingers stay as they are, moved into a file of their own. Making one of the two would
change what players see.

**Direct call or event:** down the arrows, a direct call: the caller needs it to happen now and in order, as in "unhook the cable, then
move the truck". Up the arrows, an event of the part itself, without values, for "something happened, whoever cares". Two exist and are
enough. The circle needs no new event: it goes away when drawing and running a job are separate classes.

## The ways compared

Documentation of Unity 6000.0 read on 29 December 2026.

| Way | Judgement |
|---|---|
| **Few components, plain classes behind them, connected in one place** | **Proposed.** The way `VehicleBuilder` works already. No package, nothing searched while playing |
| A component for everything | Unity does [not promise the order](https://docs.unity.com/en-us/engine/6000.0/manual/scripting/managing-update-order/execution-order) in which different objects get the same call. More components mean more places where that matters |
| A global event bus, or events as assets | Hides who depends on whom, and leaves listeners behind more easily. Against the [architecture rules](../../.claude/rules/architecture.md#modules) |
| A package that connects parts (dependency injection) | A new package for about ten parts that are connected in 30 lines |
| New buttons at the same time | Unity [advises against IMGUI](https://docs.unity.com/en-us/engine/6000.0/manual/uitoolkits/uielements/ui-imgui/guiscripting-guide) for players and [names uGUI, with UI Toolkit as the alternative](https://docs.unity.com/en-us/engine/6000.0/manual/uitoolkits/ui-system-compare). Right, but it changes what players see, so it belongs to the "proper touch interface" of the roadmap. This phase prepares it: afterwards a panel can be replaced without touching jobs or routes |

**Not in this phase:** new packages, project settings, physics or its timing, shaders, terrain, new buttons, anything players would notice.

## Order that must stay

Written down in section 1 and compared after each section:

1. `Awake`: step length and frame limit, check, then field, land, routes, places, trees, light, truck, input, map, jobs, saving, camera.
   The order also decides which tree or rock the winch offers first.
2. `Start`: all parts, then `GameSave`, which has a fixed late place (100), before the first physics step. Among the others nothing is
   promised; section 1 writes down what happens.
3. Each frame: physics steps, input, route and way; `GameSave` last, in `LateUpdate`, one save however many reasons.
4. Buttons: input, map, job. Whoever comes first gets the tap. Today this follows from the order in which the parts are added
   (measured: `TruckInput, RouteMap, DeliveryRun, GameSave`). Unity does not promise it, so new parts take the place of what they were
   cut from, and a test holds the order.
5. Leaving: `GameSave` saves at once on a pause and on quitting. Nothing else in this phase reacts to it.

## Sections

One local branch each, on top of the one before. Each can be taken back alone and ends with all earlier tests passing.

| | Section | Done when |
|---|---|---|
| 1 | **Hold on to today** (list below), before anything moves | Two runs give the same |
| 2 | **Small knots:** `Pad` itself keeps how much is covered; the text styles move out of `TruckSetup.cs` | One circle less, all equal |
| 3 | **Routes:** `RouteProgress` in Core, `RouteGuide` | Route rules tested without Unity; saved games the same, byte for byte |
| 4 | **Jobs:** `DeliveryScreen` out of `DeliveryRun` | No circle between map and jobs |
| 5 | **Map:** `MapPicture` and the lists out of `RouteMap` | Same picture to the bit, same pages |
| 6 | **Start:** `FieldBuilder`, `RouteBuilder`, `GameParts` out of `TestTrack` | Same scene, object by object |
| 7 | A test against new circles; documents, builds, emulator | As in phase 1.3. The phone stays open until it is offered |

## Checks

**Written down first, then equal:**

- The scene as a list: all 4,543 objects (measured) in their order, with place, parts in order, shapes, colliders, ground, material
- The map picture, 411 x 477, as a checksum
- A played session by script: how often each event is raised, how often is saved, and the file at the end
- The order of calls of the parts listed above
- Pictures of every page on the emulator: start, setup, small map, both lists, touch, pick-up, carrying, receipt. First it is measured how
  far two runs of the same app differ; that is the limit
- Everything from before: `vehicle` drive bit by bit, 157 tests without Unity, 204 in Unity, files of phases 1.1 and 1.2
- Speed: time of the start (measured: a restart takes 2.4 s), physics step, garbage a frame. None may get worse beyond the scatter

**Ending and starting again.** Measured today over six restarts: always one listener on each event, one map picture, 1,244 meshes and 954
anchors for the winch. So nothing is left behind, and it has to stay that way. New tests:

- Ten restarts: the same counts; one tap takes one job, one change makes one save
- A restart with the map open, with a job loading, with the setup open
- A start that breaks off: no listener, no stopped time, no half-made part
- Parts that end in any order: the order of `OnDestroy` [cannot be set](https://docs.unity.com/en-us/engine/6000.0/manual/scripting/managing-update-order/script-execution-order) when a scene
  ends
- Leaving the app with the map open: saved once, the same file
- Without saving switched on, events have no listener and nothing breaks
- Wrong use: choosing a route that is not there, opening twice, taking a job while loading: as today

## One fault found while planning

**A restart with the map open leaves the time standing still** (measured). Players cannot reach it: the game never restarts its scene.
A main menu would. Proposed: `RouteMap` starts time again when it ends while open. This is the only intended change of behaviour.

## Risks

| Risk | Against it |
|---|---|
| Another order of building changes the scene or the winch's first choice | The list of the scene, compared after each section |
| A tap reaches another button | Order of the parts held by a test; pages tried on the emulator |
| Cargo feels a step earlier or later | `DeliveryRun` keeps its physics part untouched; jobs compared by strain and pay |
| Splitting for its own sake | A new class only for a job in the table above. No interfaces: none is needed |
| A fault found later on the phone in an earlier phase | Fixed there first, then carried over |

## Decisions for the owner

1. **The structure** and the order of the sections. It changes the architecture, so it needs a yes.
2. **The standing time** after a restart with the map open: mend it in section 5 as proposed, or leave it.
