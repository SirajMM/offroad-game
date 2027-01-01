# Architecture decisions

One entry per choice that others could question. Add new ones at the end; do not change old ones, mark them
"replaced by". Entries 1 to 9 describe choices made before this file existed, written down on 28 December 2026.

## 1. Core without Unity

Physics, land and job rules are plain C# in an assembly that cannot use Unity. **Why:** they can be tested in seconds
without the editor. **Cost:** Runtime has to pass data in and out, and Core cannot use ScriptableObjects.

## 2. Rays and one rigid body instead of WheelColliders

Each wheel finds the ground with five rays; all forces act on one body. **Why:** full control over tyres and soft ground.
**Cost:** no width or side contact, and solid axles are only drawn.

## 3. A tyre tread that stretches

Grip comes from a tread modelled as a spring with a friction limit, not from a slip ratio. **Why:** it works at zero
speed, so a parked truck stays on a hill. **Cost:** no tables from real tyres can be used directly.

## 4. 100 physics steps a second

With four smaller steps for the drivetrain. **Why:** stiff tyres and springs stay stable. **Cost:** 3,000 rays a second,
and many steps to catch up after a slow frame (debt D7).

## 5. The world is built in code

No prefabs or models; `TestTrack` makes hills, truck and places at start. **Why:** a prototype without artists that is
easy to test and compare. **Cost:** limited looks, nothing for a designer to edit. **To be replaced** step by step by
assets, trees and truck first.

## 6. Ruts in patches of their own

Mud is a separate grid of 10 cm cells, not a Unity Terrain. **Why:** ruts are fine enough for a tyre and change the
driving. **Cost:** only four patches; other soft ground has no ruts.

## 7. Phones adapt by themselves

`PhoneQuality` changes the resolution with the frame time instead of offering quality levels. **Why:** it also handles
a phone that slows down when warm. **Cost:** no tiers for weaker phones yet (debt D4).

**Added on 30 December 2026, on trial in development builds:** three levels the player chooses, `PictureLevel`. The adapting resolution stays and moves between the limits of the level.
They are values set on the one pipeline asset by code, [as Unity describes](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/quality/change-urp-asset-settings.html). Left aside: one
asset for each of Unity's quality levels, because the levels differ in a handful of numbers and each asset can bring shader variants of its own into the app; the Adaptive Performance package,
which belongs to easing off before the phone gets hot (G2). No level takes plants, trees or shadows away. The values of "saving" and "fine" are judgement until they are measured.

## 8. IMGUI and the old Input Manager

Used for the prototype because they need no packages or assets. **To be replaced** together, when the real touch
interface is made.

## 9. Plain Git, no LFS yet

The repository is 20 MB, its largest file 5.2 MB. LFS starts with the first models, sound or files above 10 MB, for new
files only, so history is never rewritten.

## 10. Git's normal merge for Unity files

Unity's merge tool was tried on 28 December 2026. When two branches changed the same value, it kept both and reported
success. Git's normal merge stops there. **So:** one branch at a time for a scene or material.

## 11. A public repository

The owner made it public on 28 December 2026, to develop the game as an open-source project, show the work and invite
contributions. **Cost:** the whole source and all weaknesses can be read by anyone, and bought assets whose licence
forbids sharing cannot be added.

## 12. Test code in an assembly of its own

Release builds hold no test code, and the game does not know its tests. **Cost:** three assembly definitions and one small
class. A smaller way, `#if` around `CheckMode` and its three uses, was left aside: the game would still know about its
test.

## 13. Two builds made by a script

A development build and a release check, in `AndroidBuild`. Unity's Build Profiles were left aside for now: they keep a
second copy of all player settings in files that are hard to review. **Cost:** settings are in code. **To be looked at
again** when the final app ID and key exist.

## 14. Apache License 2.0

Chosen by the owner on 28 December 2026. **Why:** well known, settles patents and the terms of contributions, and keeps the
game's name out. **Left aside:** MIT says nothing on patents or names; the GPL fits badly with Unity's closed engine and
app stores. **Cost:** anyone may publish their own version, also for money.

## 15. Automatic tests without Unity

GitHub runs only what needs no Unity. **Why:** a minute, free, no secret that code from a fork could steal. **Cost:** a
change that breaks Runtime is not noticed there, so the driving tests stay a duty of whoever makes the change.

## 16. Only the Android tools Unity installs

No other JDK, SDK or NDK, and no switched-off version check. **Why:** the same build on every computer. **Cost:** about
1.3 GB more for each editor.

## 17. Modern technology, chosen on purpose

Set by the owner on 28 December 2026: before a new system or large change, current Unity technology is compared with what
exists, and the choice is written down here. **Why:** the [vision](vision.md) needs more than habit gives. **Cost:** some
reading before each large step. The rules are in [technology](../.claude/rules/technology.md). They bring in no package and
change no system by themselves.

## 18. Saved games in one checked file

Progress is one JSON file with a number, a checksum and a backup, written by code of our own in an assembly without Unity
([save-system.md](save-system.md)). Compared on 28 December 2026, with Unity's documentation for 6000.0:

| Looked at | Result |
|---|---|
| `PlayerPrefs`, as before | No version, no backup, one value at a time. Money and job could be saved apart from each other |
| **JSON with `JsonUtility`, in `persistentDataPath`** | **Chosen.** Part of Unity, works on other threads, unknown and missing fields do no harm, a person can read it |
| Binary formats, `BinaryFormatter` | Smaller, but 1 KB is small already. `BinaryFormatter` is unsafe and must not be used |
| Unity's Newtonsoft JSON package | Can do more, such as dictionaries. Nothing here needs it, and it is one more package |
| Unity Cloud Save | Needs an account, a network and data protection. May come on top of the file later |
| `Task.Run` or `Awaitable.BackgroundThreadAsync` | Both are ready for production. A task, because the writer lives in the part without Unity |
| Jobs and Burst | For calculations, not for files |

**Cost:** about 550 lines of our own to look after. In return nearly every fault can be played through without Unity.

**A step that was missed.** The [protocol](../CLAUDE.md) asks for the owner's agreement before a change of architecture, and
the task asked to show the layout of the file first. The AI session wrote a first version of the code before that and marked
the step as done. The owner was told, reviewed the layout afterwards and agreed under conditions on 28 December 2026. The
code was then changed to meet them. Since then the protocol says: stop there until they answer, and a step is done only when
it really is.

## 19. The truck comes back standing, from few values

Saved is only what cannot be worked out again: place, depth of the wheels, stretch of the tyres, load, switches, cable.
Springs, loads and balance come from today's ground and setup. **Why:** saved forces that no longer fit the ground would
throw the truck. **Left aside:** saving the speed. A truck that starts at 40 km/h while the player is still looking for the
buttons helps nobody. **Cost:** whoever ends the game while driving starts standing.

**Added on 29 December 2026:** the values are used only when weight, springs, tyres and cable balance; otherwise the truck is
set down anew in balance. **Why:** with changed springs, load or ground the old values gave jolts up to 14 g. **Left aside:** a
version number for vehicle and map, because it has to be raised by hand and says nothing about how much changed; dropping
the truck from above, because on a slope it rolls away.

## 20. The start checks its parts and says what is missing

One try and catch around the whole start, one page, one check that builds use too. **Why:** a player saw a sky without a
truck and no reason. **Left aside:** stand-ins for missing parts, because the fault would then go unnoticed. The error is
always logged in full.

## 21. Physics timing stays as it is, for now

Measured on 29 December 2026 ([performance.md](performance.md#physics-after-slow-frames)): the 10 ms step and the limit of
0.333 s for catching up. A longer step changes the driving and is ruled out as a way to save time. A lower limit changes no
driving value, but below 10 frames a second (0.1 s) or 20 (0.05 s) the game would run in slow motion. **Open:** the cost of a
step on a phone, then the owner decides.

## 22. A truck is a plain description in Core, kept in a Unity asset

Agreed by the owner on 29 December 2026 with the start of [phase 1.2](plans/phase-1.2.md). The documentation of Unity 6000.0
was read on that day; the manual page of ScriptableObject was only reachable for 6000.1 and 2022.3, which say the same.

| Way | Judgement |
|---|---|
| Numbers in the code, as before | A second truck needs a copy of the code. A designer cannot change anything |
| **A serializable class in Core, held by a ScriptableObject** | **Chosen.** Unity names this use: [data made during development, read while playing](https://docs.unity3d.com/6000.1/Documentation/Manual/class-ScriptableObject.html). It can be edited in the Inspector, is part of the build and needs no package. Core stays without Unity |
| ScriptableObject alone, with the values in it | Core and the tests without Unity could not read it |
| JSON files in the app | On Android a file in `StreamingAssets` [cannot be opened directly](https://docs.unity3d.com/6000.0/Documentation/Manual/StreamingAssets.html), only through `UnityWebRequest`: the start would have to wait for it. No Inspector. Worth another look if players shall make trucks of their own |
| [Addressables](https://docs.unity3d.com/Packages/com.unity.addressables@2.2/manual/index.html) | Ready for production; for loading and releasing content while playing. With one truck, always needed, it only adds a package and a build step. Comes with the large world |
| ECS with baked data | The physics of the truck runs on Unity's normal physics. A rewrite without a measured gain |

**Unity's rules that shape it** ([serialization](https://docs.unity3d.com/6000.0/Documentation/Manual/script-serialization-rules.html)):
only fields, no properties, no `readonly`; an inline object that is null comes back as an empty one, so the description is
checked for impossible values instead of for null; no lists inside lists.

**Play never changes the asset.** In the editor Unity would keep such a change, in a built app not. The truck therefore gets a
copy.

**What is not in it:** the five setups for springs and tyre pressure. They are the player's choice and count relative to the
weight, so they fit every truck. The shape of the truck is still made by code (`TruckModel`).

## 23. Jobs, cargo, places and ground are three lists that name each other by ID

Agreed by the owner on 29 December 2026 with the start of [phase 1.3](plans/phase-1.3.md). Documentation of Unity 6000.0 read on that
day. That they are plain classes in Core held by a ScriptableObject follows [decision 22](#22-a-truck-is-a-plain-description-in-core-kept-in-a-unity-asset);
this one is about how they are cut.

| Way | Judgement |
|---|---|
| **Three assets with one list each, links by ID** | **Chosen.** Small, easy to compare in Git, and the tests without Unity follow the links |
| One asset for each entry, linked by dragging | Unity's usual way, good with hundreds of entries. Here 31 files, and links as Unity's own numbers, which the tests without Unity cannot follow. Worth another look when the lists grow |
| Jobs that hold their cargo directly | Unity stores a shared object [once for every place that uses it](https://docs.unity3d.com/6000.0/Documentation/Manual/script-serialization-rules.html): one cargo would become many copies |

**What it costs:** a wrong ID is only found by a check. So the check runs at the start, from the menu, before a build and in the tests.

**IDs and names are separate.** The ID is for saved games and links and never changes; the name is for the screen and may. The look
(`CargoKind`, `PlaceKind`) is a third thing: two cargos may look alike, and a place keeps its buildings under another name.

**Ground by number.** `Grounds` looks its entries up once. A wheel gets its ground from the land by the number in `Ground`, never by
text. The order of `Ground` belongs to the shader and is held by a test.

**What stays in the code:** routes and hills, the rules for distance, time, pay and damage, and all shapes. The number of pieces of a
cargo belongs to its shape; it was kept twice and is now counted where the pieces are made.

## 24. Few parts, connected in one place, and no circles

Agreed by the owner on 29 December 2026 with [phase 1.4](plans/phase-1.4.md), where the ways are compared with links to the documentation
of Unity 6000.0.

| Way | Judgement |
|---|---|
| **Few components, plain classes behind them, connected by `GameParts`** | **Chosen.** No package, nothing searched while playing, and who knows whom can be read in one file |
| A component for everything | Unity does not promise the order in which objects get the same call; more components mean more places where that matters |
| A global event bus, or events as assets | Hides who depends on whom, and leaves listeners behind more easily |
| A package that connects parts | A new package for about ten parts |
| Other buttons (uGUI, UI Toolkit) at the same time | Unity advises against IMGUI for players, so this is right, but it changes what they see. It belongs to the touch interface of the [roadmap](roadmap.md) |

**Two events are enough,** `DeliveryRun.Changed` and `TruckSetup.Closed`. The circle between map and jobs needed no third one: it went away
when running a job and drawing it became two classes.

**`RouteColors` is static** because it holds four fixed colours and no state.

## 25. Workstreams side by side

Set by the owner on 29 December 2026. Seven [workstreams](roadmap.md#2-the-workstreams) move at the same time instead of one phase after the other.

| Way | Judgement |
|---|---|
| **Owners by file, few agreed borders, small branches from `main`** | **Chosen.** Uses what is there: assemblies, `GameParts`, content lists, versions of the saved game |
| An assembly for every workstream | More walls than seven parts of one small game need. Can follow for sound and interface once they are large |
| Interfaces between all parts | Layers without a user, against our [rule](../.claude/rules/architecture.md#when-to-abstract) |
| Stacked branches, as in phases 1.1 to 1.4 | Right for one line of work. With several, one that is turned down blocks the rest |

**The one new border** is a small struct with the state of the truck. Display, sound and effects need it, three users from the start.

**Cost:** more care when putting things together, a queue for tests, rules that have to be kept.

## 26. Memory limits follow Android's, not a guess

29 December 2026. The limits are **proposed** to the owner; the reasons are recorded here.

| Way | Judgement |
|---|---|
| **A limit for each class of phone, about 35 % of Google Play's line, shared out to the workstreams** | **Chosen as the proposal.** Comes from published limits and leaves room for other apps |
| 700 MB for all, as before | A guess near what the game used that day. Too tight for a flagship and unproven for a small phone |
| No limit until something breaks | The store punishes it from February 2027, and Android 17 can end the app |

**Cost:** more than one number to watch, and a phone of each class to measure on. Figures and sources: [performance](performance.md#why-700-mb-is-no-longer-the-limit-for-memory).

## 27. A new Unity version is tried in a separate copy first

29 December 2026, allowed by the owner. A copy of its own, a branch that is never merged, and the same tests and drives on both versions. The project changes only
after the owner's yes. **Left aside:** upgrading the project on a branch, because Unity rewrites settings and materials on opening and old versions cannot read them;
staying without looking, because support for 6000.0 ended in October 2026. Result: [Unity 6000.3](plans/unity-6.3.md).

## 28. Readers get a copy of the truck's state

29 December 2026, milestone 0.12.

| Way | Judgement |
|---|---|
| **Two plain structs, filled once a step, handed out as read-only references** | **Chosen.** No garbage, no copying for the reader, cannot be written to, works without Unity. Costs about 400 bytes to fill for six wheels |
| Go on reading `Wheels` and `Powertrain` | Anybody could change a wheel by accident, and each reader finds its own way in |
| Interfaces for each reader | A layer without a second implementation |
| Events for every change | Values change in every step, so there would be 100 events a second |

**Commands are checked where they arrive,** so that touch, keyboard, controller, tests and a damaged saved game all go through the same check. **Left aside:** copying the
winch too, because `Winch` hands out values that can only be read already.

**Cost:** a new value of a wheel has to be added in one more place before others can see it. That is wanted.

## 29. The truck's sound is worked out while playing

29 December 2026, milestone E1. **Agreed by the owner** on the same day, after listening to 66 seconds of it: this is the direction.
It stays in development builds until its cost is measured on a phone and the player can set how loud it is.

| Way | Judgement |
|---|---|
| **Our own voice in plain C# on Unity's sound thread, fed by the state of the truck** | **Built.** Follows load, speed, gears, slip and ground exactly, never repeats, no licence, a few kilobytes. Weakness: a trained ear tells a worked-out engine from a recorded one ([study](plans/sound-and-environment.md#three-ways-to-an-engine)) |
| Recorded loops | Most real at one engine speed, but no free recordings of a heavy diesel held at several speeds were found, and none may be bought without a yes |
| Both: our engine with recorded layers for tyres, stones, doors, surroundings | The likely end, once free recordings (CC0) are agreed. The voice stays as it is |
| FMOD, Wwise | Their files may not be passed on in a public repository |
| Burst for the voice | Not needed so far; to be decided with the cost on a phone |

The sound reads the copy of the truck's state after each step ([borders](architecture.md#what-others-may-read-and-how-they-give-commands)). Between physics and sound thread only whole
snapshots are handed over, and the voice glides between them, because the two have clocks of their own.

## 30. The new interface is made with uGUI, by code

29 December 2026, milestones B1, B4, B5 and B8, [trial T1](plans/technology.md#t1-buttons-menus-and-driving-display).

| Way | Judgement |
|---|---|
| **uGUI 2.0.0 with TextMesh Pro** | **Chosen.** In the project already, recommended by Unity for games, own materials for dials, Timeline. No garbage and few draw calls in the trial |
| UI Toolkit | As fast in the trial. Own materials only from Unity 6.3, no Timeline. To be looked at again for long lists after an upgrade |
| IMGUI, as before | Garbage in every frame and ten times the draw calls. Unity advises against it for players |

**Pages are built by code, not in prefabs:** sizes for phone, tablet, left hand and larger text are worked out in one place, and a test builds every page in 308 shapes and looks for overlaps.
Weakness: nobody can arrange a page with the mouse. If a designer joins, this has to be decided again.

**The old interface stays** until the new one has passed on a phone and the owner has accepted it: the player can switch in development builds, and both hand in the same commands.

**Typefaces:** Oswald Bold and Liberation Sans, both under the SIL Open Font License, which allows a public repository ([notices](../THIRD_PARTY_NOTICES.md)).
## 48. The sounds of driving are worked out too

29 December 2026, milestones E1 and E2. **Not yet judged by ear;** in development builds only, like the engine.

| Way | Judgement |
|---|---|
| **Each part with a small voice of its own, fed by the same copy of the state** | **Built.** Pitch, load, slip and depth are exactly those of the drive, nothing repeats, no licence. The engine of decision 29 stays the same to the bit |
| Free recordings for stones, mud and knocks, chosen by chance ([the plan before](plans/sound-and-environment.md#proposed)) | Real, but none is agreed yet, and a recording does not know how deep a wheel is. Can still be laid over any part |
| Unity's sound generators with Burst | Only from 6000.3 on, and the game is on 6000.0 |

- **`TruckEar` listens on the side of the physics,** because gears, blows and springs need the step before. The game, the tests and the demo use the same one.
- **Blows are counted, not switched on.** Unity asks for sound [about every 20 ms](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/monobehaviour/onaudiofilterread), so it misses every second step.
- **No lock any more** between physics and sound: three places and one exchange, `Handover`.
- **The kind of ground is told from its values,** because a wheel knows grip and depth but no name. A test fails when a ground of the list gets the wrong sound.
  **Cost:** a new ground with unusual values needs a look at `GroundLevels.Kind`. A name in `Surface` would be cleaner, but that belongs to the simulation.
- **Judgement, all of it:** numbers of teeth (23:41, pairs of 64 together, transfer case 31, axle 6:39; they give the ratios within 3 %), space between lugs, resonances, every loudness.
## 47. Trial: small things on the ground are one drawing order for each kind

29 December 2026, on the branch `trial/ground-look`, never merged. Thousands of tufts, stones and twigs round the camera cannot be objects.
Read in the documentation of Unity 6000.0:
[RenderMeshIndirect](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Graphics.RenderMeshIndirect.html),
[RenderMeshInstanced](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Graphics.RenderMeshInstanced.html).

| Way | Judgement |
|---|---|
| **`Graphics.RenderMeshIndirect`, 32 bytes a piece in one buffer** | **Chosen.** One order for each kind and level, however many pieces. The buffer is written only when what can be seen changes. Own data for each piece (lean, tone, how dry) without more buffers |
| `Graphics.RenderMeshInstanced` | At most 1023 pieces an order, 511 with both matrices. All matrices are handed over again for every picture, and further data for each piece need a property block. Works on more phones |
| GPU Resident Drawer | Needs an object for each piece, and Forward+ |
| Unity's terrain with its grass | The land is not a Unity terrain, and its details follow no rule of ours |

**Culling** is ours: squares of 4 m, tested against the camera before the buffer is written. Unity tests an order only as a whole.

**Cost:** the shader reads a buffer while it places corners. Some phones with OpenGL ES cannot (`SystemInfo.maxComputeBufferInputsVertex` is 0);
they show no small things. A game would need the second way for them. Neither way was measured on a phone.

## 31. Tyres and axles that move for themselves, stepped as plainly as the rest

**On trial, switched off.** 30 December 2026, for A6, A7 and the first part of A9. Figures: [tyres](plans/tyre-contact.md), [axles](plans/solid-axles.md).

A real tyre bends round a stone, and a beam with a mass needs something soft below it. So tyre, wheel and axle became springs and masses of their own between ground and body.

| Way | Judgement |
|---|---|
| **Our own masses, 100 plain steps a second** | **Chosen.** Core without Unity, no garbage. The fastest swing, 9.6 Hz, holds with steps of up to 27 ms; with the hardest setup 22 ms, since all dampers work with the speed after the step |
| Smaller steps for the axles | Not needed for that, and dearer |
| Unity's `ConfigurableJoint` or `ArticulationBody` for the axles | Tied to Unity's solver: another result with another version or order, and Core could not be tested without it |
| `WheelCollider` | See [decision 2](#2-rays-and-one-rigid-body-instead-of-wheelcolliders) |

Price: a step takes 0.1 to 0.14 ms longer in the editor, 0.08 to 0.09 ms on a Galaxy S23 Ultra, the latter measured with the tyres only. Both ways stay in the code until the owner has chosen.

## 32. Ruts everywhere are kept in small pieces of our own, and drawn by the ground shader

**On trial, switched off.** 30 December 2026, for D1 and D2. [Plan and figures](plans/route-ruts.md).

| Way | Judgement |
|---|---|
| **Pieces of 1.6 m on the processor, made where a wheel presses; one picture round the truck for the shader** | **Chosen.** Physics and picture read the same millimetres, nothing waits for the graphics chip, 4 MB at most, and it can be saved |
| Depth worked out on the graphics chip | Cheap for large areas, but the physics would have to read it back some pictures later, and phones differ in rounding: the same drive would not be the same |
| `RutField` for the whole land | It is one closed field of 10 cm: 744 m of route would need it by the hundred, and it lifts a wheel put back into its own rut by up to 19 cm |
| Unity's `Terrain` with changed heights | The land is not one, and its finest step is far too coarse for a tyre |
| Real geometry round the truck | Looks best from low down. Comes after the picture was measured on a phone |

## 33. How deep a wheel sinks is read from a table for each soil

**On trial, switched off.** 30 December 2026, first step of A14. [Plan and figures](plans/soil-pressure.md).

| Way | Judgement |
|---|---|
| **Bekker's formula with published values, added up under a tyre that flattens, once for each soil and pressure** | **Chosen.** Core without Unity, no garbage, and every value but the one for repeated passes comes from a source or from the tyre we have |
| The set depths of today, with more shares set by hand | Cheapest, but nothing says what a new truck, load or pressure should do |
| The same formula at each point of the tread in every step | Needed once earth is pushed aside. The trial found the contact in mud too coarse for it, and it costs a power for each point |
| Soil as particles, or worked out on the graphics chip | Far beyond a phone for six wheels, and phones differ in rounding |

## 34. Trees between camera and truck are left out point by point

**On trial, switched off.** 30 December 2026, for C10. The needle shader leaves out the points of a tree that would hide the truck; the few trees that can be in the way get a material for it. Unity's
[cross-fade](https://docs.unity3d.com/6000.0/Documentation/Manual/class-LODGroup.html) fades whole trees only, and see-through needles would need sorting. [All ways, figures and what is open](plans/clear-view.md).

## 35. The new ground is drawn twice: its depth first, its colour last

**On trial, switched off** with the new look. 30 December 2026, for C6 and G. [Figures](performance.md#the-new-look-drawn-in-another-order), from a computer only.

| Way | Judgement |
|---|---|
| **Depth of the ground alone, then truck, plants and trees, then its colour** | **Chosen.** The costly shader of the ground runs only where the ground is seen, and hills still hide the trees behind them. The picture is the same |
| Ground last, without its depth first | Trees behind hills are worked out in full; dearer in the forest |
| URP's own depth priming | Its code leaves it out as soon as MSAA is on, and we use MSAA. It would also draw every tree twice, not only the ground |
| Near trees before far ones | Tried, gained nothing, taken out again |

Price: the corners of the ground are worked out twice. On a Galaxy S23 Ultra the picture is the same, but no gain could be shown, so it does not become the usual way yet.

## 36. Each map keeps its progress in a file of its own

**On trial, switched off,** with the large map. 30 December 2026, for D6. [Plan and figures](plans/large-map-play.md).

| Way | Judgement |
|---|---|
| **A `SaveFile` for each map, the usual one with its old name** | **Chosen.** The usual progress cannot be harmed by the trial, not even by a save that is cut off; old files load as before; no new version. When the trial is dropped, its file is simply not read any more |
| One file, with a place of the truck, a job and a route for each map | One purse for all maps. But the file changes for everybody, an older game drops what it does not know, and a fault in the trial can cost the real progress |
| One file, truck back at the start with each change of map | Loses the place and the job under way |

Price: money and jobs done are separate. If the owner wants one purse, money moves to a small file for all maps, with a step that takes over what is there.

## 37. Which jobs the trailer can do stands with the road

**On trial, switched off** with the jobs for the trailer. 30 December 2026, for A12 and F2. [Figures](plans/trailer-delivery.md#where-there-is-room).

| Way | Judgement |
|---|---|
| **A mark on the road, `Route.UpWithTrailer`, set after driving it** | **Chosen.** One road has it. The game can say it before the job is taken, and a test drives the road and fails when the mark is wrong |
| Worked out from slope, ground, load and air | Would follow the player's tyre pressure and new trucks. The game would promise what a formula says, and 26 % in loose sand is just where a small error decides |
| Another land with room for the trailer while the setting is on | Changes the place for the trial only, but means two lands to keep, two pictures of the map and saved games between them |
| Nothing: the player finds out | Finds it out half way up, with the cargo |

## 38. Another part is fitted by saving and building the place anew

**On trial, switched off.** 30 December 2026, for B7 and F3. [What it does and what is open](plans/truck-parts.md#the-garage-on-trial).

| Way | Judgement |
|---|---|
| **Save the game with the other parts, load the scene, build the truck with them** | **Chosen.** One way back for truck, cargo, trailer and job, the one every restart takes and the `save-` tests hold. Nothing old can stay behind in the new truck. Price: the loading page after each fitting; so several places are chosen first and fitted at once |
| Build only the truck anew in the running scene | Quicker to look at, but more than ten parts of the game hold on to the truck, its winch or its body. Each would need a way to let go, and a second way back for cargo and trailer beside the tested one |
| Change the values of the running truck | Quickest. The truck takes its mass, wheels and drivetrain from the description once, when it is built; wheels and mudguards are shapes made then. It would mean changing the simulation's own code for a menu |

The truck has to know its parts before `GameSave` starts, so the save is looked into once more, earlier, without touching a file.

## 39. The trailer's sinking is worked out together with its spring, the truck's is not

**On trial, switched off** with the trailer. 31 December 2026, for D33. [How the cause was found](results/2026-12-30-computer-trailer-trembling.md).

| Way | Judgement |
|---|---|
| **Work out in one step how deep a wheel sinks and what its spring then still presses, for the trailer only** | **Chosen.** Takes the cause away: nothing is smoothed, the depth is the same, step and solver stay. A method beside the old one, because one line more in the old one changed the bits of the truck in Unity |
| The same for the truck at once | It has the same fault in sand and deep mud. But it would drive differently there, and that is for the owner to decide (D35). Since then on trial for the truck too, switched off, with [figures of both](plans/steady-sinking.md) |
| A shorter step | Tried without Unity with a tenth of it: it jumps as much. And it would change the truck |
| Weaker dampers, or a limit on how fast the load may change | Hides it. The trailer would swing for longer everywhere, on ground that never trembled too |

## 40. A loading place is one mesh, drawn by code

**On trial, switched off** with the new ground. 31 December 2026. [Figures](results/2026-12-31-road-ends-places-and-cab.md#the-loading-places).

| Way | Judgement |
|---|---|
| **One mesh and one material for each place, made when it is loaded, its pictures drawn by code as layers of one texture** | **Chosen.** One draw call instead of up to 45, three steps of detail with `LODGroup`, no file and no licence. Costs about 0.6 s of loading on the computer |
| A mesh for each kind of thing, drawn many times by instancing | Better once there are many places. With five it saves little memory and costs several calls a place |
| Bought or free models | Need a licence that fits a public repository, and would not match each other. Open to the owner |
| Pictures stored as compressed files | Would load faster and take less memory. The next step if the phone shows that loading is too slow |

## 41. An echo is worked out from the distance to the walls, not from a preset

**On trial, switched off.** 31 December 2026, for E2. A store of a third of a second that is read where the walls of the land are, instead of Unity's reverb or Steam Audio.
[The ways compared](plans/sound-and-environment.md#echo-water-and-clods).

## 42. Friction in a differential is worked out as the clutch is

**On trial, switched off.** 31 December 2026, for A11. The torque that would bring both sides to one speed within the part of a step, but no more than the friction holds: from the transfer case down to the wheels, in one pass. A
smooth curve of the difference in speed would let a standing truck creep; Unity's joints cannot be tested in Core. [All ways, sources and figures](plans/differentials.md).

## 43. Damage is a state for each part, and a whole part is the very part of today

**31 December 2026, on trial.** Each wheel can have a tyre of its own (`Wheel.Own`), and engine and clutch a share that is left. Whole means none of it: the truck gets back the objects it always had, so its drive keeps every bit.
The rules know no Unity; `TruckDamage` only hands them the blows. Left aside: one number for the whole truck, and parts that break off as bodies. [Plan and sources](plans/damage.md).

## 44. Water that goes along with the truck is felt one step late

**31 December 2026, on trial.** The force is worked out from the speed gained since the last step. That stays calm because this water weighs less than the truck, 15 % of it in a depth of 1.2 m; for something lighter than the water it
carries it would swing. Changing the mass of the body instead would also change its weight and every other force. [Plan](plans/water.md).

## 45. The pull between two things that move fits the speed at the end of the step

**31 December 2026, on trial.** The cable of the winch is the same stiff spring and damper, but its force is the one that is right after it has worked for a step (implicit Euler): a trailer pulled at its drawbar from the side gives
way so easily that the cable of the trees would swing up. Trees keep their own way through the code, to the bit. Left aside: a joint of Unity, and a softer cable. [Plan, figures and source](plans/winch-moving.md).

## 46. A truck without a driver is the same truck without its drivetrain

**31 December 2026, in a test only.** Its wheels turn as those under the trailer do. Asleep its steps stop and its body sleeps in Unity's physics, so that whoever runs into it meets its real weight. Left aside: an engine that
idles, and a body that is held fast. [Plan](plans/driverless-truck.md).

## 50. Ruts are kept in a file beside the progress, copied in the frame and packed outside it

**On trial, switched off.** 31 December 2026, for D2, A18 and D23. [Figures](plans/route-ruts.md#ruts-in-the-mud-kept).

| Way | Judgement |
|---|---|
| **A file of its own for each map and kind of ground: only heights that changed, in whole mm, packed on another thread** | **Chosen.** A damaged one costs ruts and never progress. Without the trial there is no file and the progress is the same to the byte. The game only waits for the copy; ruts along the routes can be many, so they are copied over several pictures |
| Fields in the progress | One moment for truck and ruts. But the progress, a few KB today, would carry the ruts with every save, a fault in them could cost it, and it would change for everybody |
| All heights as they are, 4 bytes each | Simplest and exact. 114,000 cells make about 450 KB before it is text, most of it smooth mud |
| Pressing the ruts again from the way the truck took | Smallest. It has to run the pressing again at each start, and any change to a tyre would change ruts of long ago |
| Packing in slices over several frames | No other thread, but the ground changes between two slices, so it needs the copy as well |

Price: ruts can be up to 30 s older than the truck after a crash. A wheel remembers itself how deep it stands, so the truck does not jump.

## 51. The phone vibrates by what its system has for buttons, not by a motor of our own timing

**On trial, switched off.** 31 December 2026, for B9. No permission, the player's setting for the whole phone counts, and three strengths are enough to tell a stone from a rock. [The ways compared](plans/vibration.md#ways-compared).

## 52. A run on a phone gets its settings with the start

**31 December 2026, development builds only.** The test app took what the player had chosen on the phone, so no two runs could be compared.

| Way | Judgement |
|---|---|
| **Given with the start of the app,** by the names in `Options.cs`, held in memory only | **Chosen.** One line starts a run and says in its log what it was. The player's own choice is neither read nor written. A name or value that does not exist refuses the whole run |
| Writing the settings of the phone and putting them back | Lost when a run is cut off, and then the player's settings are gone |
| An app of its own for tests | The cleanest, but it needs a second package name for development builds, and what the owner plays would no longer be what is measured |

The price: a run with settings given has to keep out everything that changes a setting by itself. `track` looks at its end whether it kept what it was started with.

## 53. What is on trial is packed through the scene of a development build, not through "Resources"

**31 December 2026.** Nothing on trial can be chosen in a release, but releases carried all of it: Unity puts [everything in folders called "Resources" into every build](https://docs.unity.com/en-us/engine/6000.0/manual/assets-and-media/assets-managing-runtime/assets-resources-system/loading-resourcesat-runtime), with all it points to.
[What that was](performance.md#what-a-build-holds).

| Way | Judgement |
|---|---|
| **The files lie in folders called "Loaded". While Unity builds a development build, [`IProcessSceneWithReport`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityeditor/build/iprocessscenewithreport) puts one object that points to them into its copy of the scene** (`TrialInBuilds`, `TrialParts`) | **Chosen.** No scene, setting or package changes, nothing is moved while building, so a build that breaks off leaves nothing behind. A release that holds something on trial after all says so as an error. One trap, closed: Unity takes what it packed for the build before when no script and no file changed, also from a development build for a release (measured). The object therefore has a field that only development builds know |
| Moving the folders away before a release and back after it | Leaves somebody's project without them when the build breaks off |
| A second scene with the parts, only in the list of development builds | As good, but one more scene to keep, and the list of scenes is a setting of the project |
| Addressables or asset bundles | A new package, or a second build beside the first. Worth it when content has to be loaded and freed, [not now](plans/map-cells.md#files-or-made-while-playing) |
| Leaving them in | The simplest. Every player would carry it |

To give something on trial to everybody: move its files into a folder that a released object points to, or put it on `TrackLook`. In the editor the files are found by their path, so nothing has to be built there.

## 54. The large map reads its heights from a file; its picture is still drawn at the start, by all cores

**On trial, development builds only.** 31 December 2026, step M2 of [map cells](plans/map-cells.md#steps).

| Way | Judgement |
|---|---|
| **Heights as the very numbers, 4 bytes each, before the roads are laid** (`LandFile`) | **Chosen.** The same land to the bit as worked out, so nothing that was tested changes, and where the file is missing or does not fit the game works them out. A changed road needs no new file |
| 2 bytes each, as planned | Half the file, but the land with the file and the land without it would differ by up to a millimetre, and so would every drive |
| **The picture of the map worked out by all cores at once** (`MapPicture`) | **Chosen instead of a file.** Each row follows from the land alone, so the picture is the same to the byte. It helps the usual map and releases too, and can never be out of date |
| The picture from a file, as planned | Quicker still, but another file to write again after each change of a road, a colour or a rock, and some MB in the repository |
| Unity's Terrain | Measured for comparison, [not chosen](plans/map-cells.md#unitys-terrain-measured) |

How the file knows that it is out of date: it holds size, field and amount of rain, and 64 heights from before the rain, which are worked out again and compared to a millimetre, not to the bit, because a phone may work out the last digit otherwise. A change of the
rain itself is only noticed by the tests, which work out all of it.

## 55. On the large map every body that may leave the player keeps ground of its own

**On trial, development builds only.** 31 December 2026, step M3 of [map cells](plans/map-cells.md#steps).

| Way | Judgement |
|---|---|
| **`WorldStream.Hold(body, place)`: the squares are chosen round the truck and round each body that asked; round those only the finest, within 24 m** | **Chosen.** One rule for a trailer that was left, one that rolls away, and later a truck without a driver. The map is still covered exactly once, nothing jumps when the truck comes back, and each costs up to about 30 squares |
| The ground round the truck reaches to the trailer as well | Everything between the two would have to be fine |
| Put the body to sleep and take the ground away | What rolls would stop in mid-roll. [Way 2 of the plan](plans/map-cells.md#two-places-that-need-ground), for when there are more than a few |
| A stream of its own for each body | Two squares in one place, and trees twice |

The ground is there before the body is: `Hold` comes back when the squares below that place are finished. A body that is destroyed is forgotten by itself. **Who puts a body somewhere on the large map, or lets it go there, calls `Hold`.**

## 56. Easing off asks Android itself, and a rule without Unity decides

31 December 2026. On trial, switched off. [The plan](plans/picture-and-heat.md#g2-easing-off-before-the-phone-gets-hot) compares the ways.

**Decision.** `HeatWatch` asks Android for headroom and status, at most every 10.5 s and for everybody together. `Easing` in Core makes a step from 0 to 3 of it. `PhoneQuality`, which already decides about the resolution, does what the
step means. Nothing of it knows the simulation.

**Left aside.** Adaptive Performance: a package, nothing found for heat on iOS, and its physics part changes the step of the simulation. The message that Android sends when the status changes: some phones always say 0, so headroom has
to be asked anyway. A rule inside `PhoneQuality`: it could not be tested with made-up afternoons.

**Price.** Two questions to Android in 21 s, only while the setting is on. The values are Android's or judgement; none is measured. On iOS nobody answers yet, so nothing changes there.

## 57. The waves stay on the processor for now; the graphics chip comes next

31 December 2026. **Proposed.** There is no water in the game, only in tests. [What was measured](plans/water.md#what-the-waves-cost): while the water moves about 0.2 ms a step and 0.2 ms for its picture, on a computer in the editor; nothing while it is smooth.
Compared on paper, for Unity 6000.0, URP 17.0.4 and Burst 1.8.30, which are in the project. What the pages do not say is marked.

| | A job with Burst | A compute shader |
|---|---|---|
| What it takes away | The step from the main thread. Shaping the picture can go into the job too, because the numbers of a texture [can be written directly](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/texture2d/getrawtexturedata). Sending it, `Apply`, stays | The step, the picture and sending it. What is left is to say where the parts of the truck push |
| Does it fit the task | Yes: plain numbers. But [no classes, and no arrays of C#](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/csharp-type-support.html) other than fixed tables: `Ripples` would be written anew with containers of Unity | Yes: each cell by itself, from its neighbours. **Nothing has to be read back,** because only the picture uses the waves. [Reading back takes some pictures](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/rendering/asyncgpureadback), so the day waves shall rock a truck this way is closed |
| Border of Core | Containers and Burst are Unity's. Either Core may use them, or the waves leave Core. **The owner's decision** | The waves leave Core for a shader. The version in Core stays as what it is tested against, and for phones without compute shaders |
| Phones | Everywhere. [Processors of 64 bits](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/building-projects.html), which is what this project builds for | [Android with Vulkan or OpenGL ES 3.1, iOS with Metal](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/shaders/writing-custom/class-compute-shader/introduction). Has to be asked with `SystemInfo.supportsComputeShaders`. The game still allows Android 6, where a phone may have less |
| Traps | **Building:** the same page says that Android projects built with the editor on Linux cannot use Burst. Apps built here on Linux do hold a library of Burst for 64 bits, with URP's jobs in it, so it works, but Unity does not promise it | [Only four buffers are sure on OpenGL ES 3.1](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/shaders/writing-custom/class-compute-shader/crossplatform), and a texture that is read and written has to have exactly the format its type stands for. Two textures by turns, or two buffers, avoid both |
| Tests | Without Unity only the plain version | Only with a graphics chip; compared with the version in Core, which needs reading back in the test |
| Heat | A little work on another core | 16,384 cells are about 1.4 % of the pixels of one picture at 1600 x 738, 25 times a second. Worked out, **not measured** |

**Chosen.**

1. **Now: neither.** The plain version in Core has lost most of its cost, rests with the water, and needs no package and no new border.
2. **When a map gets water: measure it on a phone first,** with `ford`. The limit is judgement: together no more than 0.3 ms in a picture in which a step falls.
3. **Above that: the compute shader.** The waves are only seen, so they belong where they are drawn, and it is the only way that also ends sending a picture 25 times a second. The version in Core stays for phones that cannot.
4. **Burst is left aside here.** It would save the smaller part, asks for a new border of Core, and rests on something Unity's page excludes for this computer. For the mud, whose numbers the wheels need in the same step, it is still
   [the better fit](plans/step-cost.md#for-the-owner-what-more-would-bring-and-what-it-would-cost).

**Left aside too.** Fewer cells or fewer steps: coarser waves, a poorer picture. A thread of our own for the plain version: it would hide the cost from the picture and not from the battery; possible any time, without a package.

## 58. The rear axles share one pack of springs, as a rule for the spring and not as a new body

**On trial, switched off.** 31 December 2026, second step of A7. [Plan, sources and figures](plans/rear-axles.md).

| Way | Judgement |
|---|---|
| **The spring over an axle is pressed by the mean of both** | **Chosen.** One pack of leaf springs on a pivot, as on trucks of this kind. No new mass, no new swing, no new value; when both axles move alike every force is the same to the bit |
| A walking beam as a body of its own | Shares alike too. Needs a mass, a second kind of spring and stops, all without a source for our truck |
| Moving load from one axle to the other after the springs | Right while standing; while driving it would push without anything that moves |

A choice of its own, `RearPair`, and not a fourth one of the tyres: four plates in one line leave about 60 points for its words with the largest text, and what is stored for the tyres keeps its meaning. It waits while the solid axles are off. It reaches the player's truck only.

**Price.** 5 µs a step in the editor at most, no garbage. Setting the truck down takes twice as long as on solid axles alone, which is long already (D54). No road is driven faster with it; what it brings is even load, and with all but the heaviest load less time with wheels in the air.

## 59. The stuck truck is saved as a second vehicle, without a new field

31 December 2026, on trial with [the stuck truck](plans/stuck-truck.md). How it works: [step R4](plans/recovery-and-progress.md#r4-the-stuck-truck-is-saved).

| | A second entry in `Vehicles` | Fields of its own in the file | A file of its own, like the ruts |
|---|---|---|---|
| Older games | Read the player's truck by its name, leave the second entry alone and write it back (**measured** with the public game and app 23) | They drop what they do not know at the next save | They do not see it |
| One moment | Both trucks and the cable are written together | The same | Two files may be from two moments; a cable between them would tear |
| What is missing | Whether the player was told, and whether it is free | Nothing | Nothing |

**Chosen: the second entry.** What it cannot say is not needed: it is written only once the player was told, and whether it is free shows from how it stands. The version of the file stays 1.

**Its cable** has no field either. The foot of an anchor that moves is written as the hook itself. A tree, post or rock has its foot on the ground and the hook on its bark, so the two are never the same.

## 60. The calm driving display is a rule over the same pieces, not a second display

31 December 2026, on trial with [the calm display](plans/driving-display.md).

| | A rule that hides pieces of today's display | A second display beside it | A layout file for each kind |
|---|---|---|---|
| Places, sizes, left hand, moved buttons, three ways to steer | Shared, so both stay right together | All of it twice, 448 shapes to keep right in both | Needs a reader and an editor; the sums for narrow screens stay |
| Today's display untouched | Has to be tested: off, on, off is the same piece by piece | By itself | By itself |
| If the owner says no | Two classes and some lines go | One class goes | - |

**Chosen: the rule.** `WhatMatters` reads the state of the truck and knows no piece of the page; `DrivingDisplay` asks it.

**Coming and going** is done with Unity's [Canvas Group](https://docs.unity3d.com/Packages/com.unity.ugui@2.0/manual/class-CanvasGroup.html), which is made for that: one opacity for all pieces under it, and `blocksRaycasts` off while they go, so that the camera has
the place at once. What is gone is switched off and is not drawn. The groups are made only once the calm display is chosen.

**By the time of the game,** not of the clock: while a page is open nothing comes or goes behind it.

## 61. The way shown asks where the truck looks

1 January 2027. The shortest way led back through the deep mud of the Forest Track, 299 m, to a truck that had just been pulled out of it and looked on, where 338 m lead out without any mud (**measured**, headless tests). Roads are 3.2 to 5 m wide and the truck is 7.9 m long: it cannot turn there. At the
logging camp there are 6.5 m across beside the buildings and a free circle of 11.7 m ([measured](plans/trailer-delivery.md#where-there-is-room)); at full lock the truck needs more than 20 m.

| | Shortest way, as before | Never back, as with a trailer | Backing up counts as a longer way | Mud counts as a longer way |
|---|---|---|---|---|
| Out of the mud, looking on | Back through it | On | On | On |
| 40 m past the camp | Back, 40 m | Round and in again, 346 m | Back, 40 m | Back |
| Needs | - | Nothing new | One number by judgement | A number for each kind of mud, wheel and load, which nobody has |

**Chosen: backing up counts three times as long** (`Jobs.Backwards`): at a walk, against the 3.2 m/s a steady driver makes on such roads. By judgement. With a trailer on the hook it stays as it was: on, and round. **Time and pay** of the jobs still come from the shortest way; whether they should is
[for the owner](plans/open-decisions.md#72-time-and-pay-of-the-logs).

Mud is not avoided and no way round is made up: from the camp the way back goes through one hole and the way on through the deep one, and there is no third.

## 62. Fuel weighs by what is gone from a full tank

**1 January 2027,** on trial. [Plan, figures, sources](plans/engine-stall.md#fuel-that-weighs).

| | What is gone is taken off the weight of today | The truck without fuel, and the fuel on top | A body of its own on the truck |
|---|---|---|---|
| A full tank | Today's truck, to the bit | A new weight and middle of the empty truck, without a source | Another drive, and one more joint to solve |
| Cost | The balance is worked out anew each 0.1 l, every few seconds | The same | In every step |
| Sloshing | No | No | Possible |

**Chosen: what is gone.** It uses the same way as the load (`SetLoad`), so solid axles and tyres that give way follow by themselves. The steps of 0.1 l are those of the saved game: a truck weighs the same after a restart, and stands as it stood.

**An empty tank is a stall,** not another state: `Powertrain.Dry` takes the fuel away and the engine dies by its own drag. Left aside: `EngineDead`, the way of the water, which leaves the engine turning at idle in the simulation and opens the gears.

## 63. Mirrors show an outline of what is behind, not a second picture

1 January 2027, on trial with the new truck. [What was seen](results/2027-01-01-logging-route-picture.md).

| | Outline of land and trees, worked out in the shader | A second camera for each mirror | A [reflection probe](https://docs.unity3d.com/6000.0/Documentation/Manual/RefProbePerformance.html) that is drawn anew | The sky, as before |
|---|---|---|---|---|
| What it shows | That there is a bank, a wood or open sky, and on which side | All of it | All of it, from one place, small | Sky where a bank is |
| Cost | One direction of 16 in each picture, one read for a point of the glass | The forest drawn again | Six pictures of the forest, spread over 14 frames at best, and a picture that is not compressed | None |
| Use for reversing | None | Yes | Hardly | None |

**Chosen: the outline,** because flat sky beside a bank looks broken, and a wood drawn twice does not fit the [budget](visual-direction/rendering-budgets.md). It is no stand-in for the mirrors as a setting, which are still to come.
It reads `Land` and the trees that are drawn, writes nothing of the simulation, and asks nothing unless somebody sits in the cab.

## 64. A tyre has one spring to the side, and the load follows it

**1 January 2027,** on trial. [Plan, figures, sources](plans/bending-tyres.md).

| | A second spring behind the tread, as planned | One spring, as stiff as measured, and the load moves with it | A ring on springs, FTire and others |
|---|---|---|---|
| Against the one measured off-road truck tyre, 223 kN/m | 120: the side counted twice | 223 | Would have to be fitted; the data is not public |
| New state in a wheel, in a saved game | None | None | Much |
| Step | 10 ms | 10 ms | Far below |
| Tipping | Sooner | Sooner, about 3 degrees | Sooner |

**Chosen: the one spring.** `BendingTyre` has methods of its own beside those of `TyreModel`, because Unity's compiler rounds elsewhere when a line is added to them.

**A choice of its own, `BendingTyres`,** not a part of the new tyres: whoever compares those now has to find them as they were, to the bit, and each thing that is new can be judged by itself. It does nothing without them: today's wheel does not stand on its tread but under its middle, and does not know how far it is pressed in.

**Rolling loss by load and the root of the pressure,** not by how far the tyre is pressed in: two measured truck tyres say so, and the rule of the first plan was up to 97 % off.

## 65. What recovery sounds like is told from changes of the simulation

**1 January 2027,** on trial. [What follows what](plans/sound-and-environment.md#recovering-and-carrying).

| | Compare each step with the one before, and play it with the voices there are | Recordings of cable, wood and steel | Ask the simulation for more: logs that move, play in the gears |
|---|---|---|---|
| Follows the drive | Yes | Only when and how loud | Yes, and truer |
| Needs | Nothing | Recordings that may be passed on; [none chosen](plans/sound-and-environment.md#proposed) | New state in the drive and in saved games, another checksum |
| Cost | A third of the engine's voice | Less | More in each step |

**Chosen: the first.** It gives nothing back, needs nothing bought, and off it does not exist for the sound thread. Recordings stay possible: only `HaulVoice` would change, not what it is told.

**The cable by its evened-out pull** (`CableReading`), not by single steps: those jump between nothing and twice the pull, and a voice that followed them would rattle. Nothing in `WinchModel` was changed for it.

**An option of its own, `SoundHaul`,** not part of "Echo": whoever listens has to be able to judge the one without the other. It is not yet in the line that switches all new looks on, because nobody has listened.

## 66. Setting the truck down learns from its last steps

**1 January 2027,** on trial, only for tyres that give way. [Figures](results/2027-01-01-computer-quick-rest.md).

| | Steps that learn, wheels rough at first | Small steps, as before | Spread over several pictures |
|---|---|---|---|
| Rear pair, average, in the editor | 12 ms | 76 ms | As before, but shared out |
| Where it stands | Within the same limits, mostly the same place | | The same |
| The truck meanwhile | Nothing to do | Nothing to do | Must not fall, be driven or be saved half set down |

**Chosen: the first.** It is a calculation that ends within one call, so nothing else has to know of it. The last step is always exact, to the limits of before, and a place is refused only when the small steps find no balance there either. Today's wheels keep their small steps, because their places must not change by a bit.

## 67. The trailer's wheels are the truck's, with a rocker between them

**1 January 2027,** on trial. [Plan](plans/trailer-wheels.md), [figures](results/2027-01-01-computer-trailer-wheels.md).

| | The truck's laws, a rocker of our own | Unity's `WheelCollider` | The wheels as bodies with joints |
|---|---|---|---|
| Soil and tyre as under the truck | Yes, the same code | No soil, one ray | The tyre yes, the springs no |
| Load shared through the rocker | To the newton, without a damper between the wheels | Not there | Four bodies more, with joints that give way a little |
| Steps of 10 ms | Calm in the slice without Unity | | Stiff springs need more of them |

**Chosen: the first.** No new package, no new technology. Load and sinking are solved together, because one after the other they tremble in clay.

For the body two ways were compared. Making the spring forces larger, as the truck does, and adding at the hook what is then missing, is calm. Giving the body the weight of its wheels by its motion one step ago needs nothing at the hook, but the empty trailer rocked on hard ground.

## 68. One body for two weights

**2 January 2027,** on trial, only for tyres that give way. [Figures](results/2027-01-02-computer-giving-body.md).

Across the springs the wheels go with the body, along them they move alone. Unity's body has one weight and one middle.

| | Its middle lies where it is right for both, and it is given what is missing | The missing push, from how the body moved in the last step | Each wheel a body of Unity's with a joint |
|---|---|---|---|
| Free fall, limit 2 mm | 0.55 mm | Not tried | Not tried |
| What it has to remember | Nothing | The motion of the last step, which kicks after every set down | Nothing |
| How calm | The turning goes into the numbers of the body, nothing swings | Leaning, half of the answer comes back one step late; for the empty trailer more | Stiff joints need more steps |
| Cost | One sum for the whole truck | The same | Six to ten bodies more |

**Chosen: the first.** No new technology; the middle and the turning of a body are ordinary settings of Unity's. Collisions stay as Unity has them.
