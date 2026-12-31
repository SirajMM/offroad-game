# Map cells: a plan for D6 and G7

**31 December 2026,** for workstreams D and G of the [roadmap](../roadmap.md#d-terrain-and-environment). **A plan. M1 to M3 are built since then.** It goes on from the trial with [2 by 2 km](large-map.md) and
[playing on it](large-map-play.md). Unity's documentation was read on that day for 6000.0, unless another version is named.

## The answer in short

- **The hard part works already.** Ground and forest come and go around the truck without a stop, and the drive is the same to the bit as with everything loaded (measured on a computer).
- **Five things are still there as a whole:** heights, places, ruts, the picture of the map, and roads as one list. Only two of them get into trouble as a map grows: **making the heights** takes too long, and **ruts** are written as a
  whole every 30 seconds.
- **Our own cells stay the way,** with heights from a file. Addressables come when there is something large to load: models and textures. Unity scenes and Unity Terrain are not needed.
- **More places need roads that meet.** Today every road begins at the field and has one place. That is a task for gameplay, and without it a larger map is only a longer way.
- **What limits the memory is not the ground,** 6 MB, but what will stand on it.

## What is there, kind by kind

| Kind | Today, on the large map | What happens when the map grows |
|---|---|---|
| Ground | Squares of 32 m to 2 km, made by other threads, colliders on the finest. At most 220 squares, 6 MB (measured on a computer) | Nothing. How many are there does not depend on the size |
| Heights | One point every 4 m, all in memory, about 1.1 MB (worked out). Noise, then rain that washes the land out, then the roads: 3.0 to 3.1 s (measured on a computer) | Memory is no problem: 4 by 4 km are about 4 MB. **Time is:** four times the land, four times the rain, about 12 s on a computer (worked out) |
| Forest | Follows from the place alone, 4 m grid, up to 160 m from a road. Drawn to 376 m | Nothing for memory. Looking for the nearest road goes through all points of all roads for each place, so the time for a square grows with the roads (from the code) |
| Roads | One list with an index of 8 m | Little |
| Places and posts | Built whole at the start (`Roadside`) | Memory and loading time grow with each place. The five places of the new ground on trial take about 0.6 s together on a computer ([figures](../results/2026-12-31-road-ends-places-and-cab.md#the-loading-places)); those of the large map were not measured alone |
| Ruts | Pieces of 1.6 m. 1,365 lie open, 4 MB; the rest is packed, but all of it stays in memory | **Every 30 s all of it is put into one text on the main thread and written.** Grows with every road driven. Gravel keeps no ruts, so the long road of today hides this |
| Mud holes | None: taken out on the large map | Have to come back as part of a cell; each has a mesh and a picture of its own |
| Far picture | Land to 900 m, coarse squares, a visible jump from one step to the next. No tree beyond 376 m | Hills in the distance look bare |
| Picture of the map | A point every 2 m, about 6 MB, 1.5 s | At 4 by 4 km about 22 MB and 6 s (worked out). Too much |

## Files, or made while playing

| Way | For | Against | Judgement |
|---|---|---|---|
| **1. Our own cells, made by our code; heights from a file that the editor wrote before** | It exists and is measured. Nothing on the main thread but handing over. The file is small: 2 bytes a point, 0.5 MB for 2 by 2 km, 2 MB for 4 by 4 (worked out). Heights by hand (D7) need a file anyway | We look after it ourselves. A changed road means writing the file again; a test has to notice when that was forgotten | **Proposed for ground, forest, ruts** |
| 2. Everything worked out while playing, as today | No file | The rain runs over the whole land in one order, so one cell alone cannot be worked out. 12 s for 4 by 4 km on a computer | Not beyond 2 by 2 km |
| 3. A Unity scene for each cell, added while playing | Can be edited by hand in Unity. Loading runs [in the background](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/scenemanagement/scenemanager/loadsceneasync) | The last part runs on the main thread, limited to [4 ms a picture by default, 2 ms at the least](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/application/backgroundloadingpriority); our own cells take 1.5 ms. The land of code would have to be turned into scenes. Single objects made by hand are not in the way of the first way | Not for the ground. For places made by hand it stays possible |
| 4. Addressables | Counts who uses what and frees it. Version 2.10.3 fits 6000.0 | A new package. Memory is freed only [when the whole bundle goes](https://docs.unity3d.com/Packages/com.unity.addressables@2.0/manual/UnloadingAddressableAssets.html); many small bundles keep the peak low, few large ones the sum ([page of 2.7](https://docs.unity3d.com/Packages/com.unity.addressables@2.7/manual/memory-assetbundles.html)). We have no large files today: textures and models together 70 MB | **Proposed for models and textures of places, trucks and trees, once there are real ones** |
| 5. Unity Terrain in tiles | Brushes for landscape by hand; neighbours are [joined by Unity](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Terrain.html) | One even grid for each tile: a point every metre at the roads means a point every metre everywhere, 4 million for 2 by 2 km, 8 MB of heights and colliders for all of it (worked out). Ours is fine near the truck only. Its textures [cannot be loaded in steps of detail](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/textures/texture-loading/texture-streaming/introduction). What it costs on a phone was not found in the documentation, nor measured | Not proposed. The [technology rules](../../.claude/rules/technology.md) ask for a comparison: a small trial on a computer, as part of M2 |

Colliders are prepared by other threads, which the documentation [allows](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/physics/bakemesh): not the same mesh twice at once, and the collider must ask for the same options.

**Loading textures in steps of detail** (mipmap streaming) does nothing for the ground: the same page rules out terrain textures and texture arrays. It may help places and trucks later.

## Kind by kind: what is proposed

### Ground and heights

- The editor writes heights after rain and roads, with a checksum of all that went into them. At the start the game reads them. When the checksum does not fit, a test fails; the game itself still works them out.
- **The usual map stays as it is,** worked out at every start: its drive has to end with `d65aef70`, and 2 bytes a point would change heights by up to a millimetre.
- Heights stay whole in memory up to 4 by 4 km. Cutting them into cells as well would only be needed beyond that. [From about 4 km out](large-map.md#far-from-the-middle-a17) the physics has to be looked at again too.

### Two places that need ground

`WorldStream` follows one thing. A trailer that was left, a truck that is stuck and a load on the ground need theirs as well. Two ways:

| Way | Judgement |
|---|---|
| **1. A short list of places to hold: the truck, and whatever is awake** | **Proposed.** Each further one costs its finest squares, about a tenth of today's memory for the ground. Things further than about 200 m from the truck are put to sleep first and have no ground |
| 2. Put everything to sleep that the truck leaves | Cheapest. But a trailer that rolls away stops in mid-roll when the truck drives on |

Way 1 with a limit of three, and way 2 beyond it. **Built is way 1 without a limit and without sleep,** because only the trailer asks so far.

### Forest

Stays as it is. The nearest road is looked up in the index of 8 m instead of going through all points. A tree the truck has knocked down, once there is such a thing, is named by its place in the grid and kept with the cell.

### Places

Each place becomes a thing that is built when the truck comes nearer than a set distance and taken away again beyond a larger one, like a square. Its parts are made ready by another thread as far as Unity allows; the mesh is handed over within the
same 1.5 ms. **What is saved belongs to the job, never to the picture of the place.** The place where jobs load and unload is known without it: `Stop` is only numbers.

### Ruts

Regions of 256 m, 160 pieces to a side. Near the truck open in memory, further away only in their file.

| Way | Judgement |
|---|---|
| 1. One file, as today | At 20 minutes on soft roads the text for one save is made on the main thread in one picture. How long that takes on a phone is not measured |
| **2. One file for each region, only those that changed** | **Proposed.** Each has number, checksum and the one before, as `SaveFile` does it now. A region that is damaged is smooth ground, and the rest is untouched |
| 3. A database | One more package, for nothing we need |

A truck can stand on ruts that are half a minute older than itself: [every wheel keeps for itself how deep it is](route-ruts.md#how-it-works). That stays true with regions. It ends when ruts get walls that hold a wheel; then truck and regions have to
carry the same number.

### Far picture

Two cheap things first: no jump between steps, by letting a square sink to the coarser one before it is changed; and forest in the distance as a colour of the ground. Then real pictures of far trees. What that costs is measured before it is chosen.

### Picture of the map

Written by the editor beside the heights, one point every 4 m beyond 2 by 2 km. Saves 1.5 s at each start of the large map and keeps the memory where it is.

### Saved games

| | Where | Change |
|---|---|---|
| Truck, job, trailer | As today | None. The version stays |
| Ruts | A folder of regions for each map | The one file of today is read once and split up, then kept as a copy. Only development builds have it |
| What changed in the world (a tree, a gate) | A list for each region, beside the ruts | Later, with the first such thing |

A phone that is switched off while it writes may leave the truck new and a region old. The test `kill` of the phone script has to cover that.

## Limits for memory

The [budget](../roadmap.md#12-budgets-on-phones) gives ground, mud, plants and stones 350, 250 and 180 MB on the three classes of phone. **That is proposed and waits for a yes. So does this way to share it out,** which is judgement:

| Kind | Has today | Flagship | Mid-range | Entry |
|---|---|---|---|---|
| Squares of ground, with colliders | 6 MB on a computer | 25 | 20 | 15 |
| Heights, roads, picture of the map | About 8 MB, worked out | 10 | 10 | 10 |
| Textures of the ground | 7.4 MB, phone, usual map | 90 | 60 | 40 |
| Trees, rocks, plants | 10 MB of models, phone, usual map | 120 | 80 | 50 |
| Places | Not measured alone | 60 | 45 | 30 |
| Ruts and mud | 4 MB open ruts; 9 MB of mud meshes, phone, usual map | 25 | 20 | 20 |
| Far picture | Part of the squares | 10 | 8 | 5 |
| Room while cells come and go | - | 10 | 7 | 10 |
| **Together** | | **350** | **250** | **180** |

Ruts and mud hardly get less on weaker phones: the ground a wheel feels is the same everywhere. What gives way are textures and what is drawn.

### The test that watches them (G7)

**Built:** the part `memory`, [figures and limits](../performance.md#limits-for-each-kind). Not run on a phone. What it was asked to be:

- **Name:** `memory`. Drives the whole outer road twice in the editor, stops at ten places, and adds up the bytes for each kind. Our own cells count what they hold themselves; textures and meshes are asked from Unity.
- **It fails** when a kind is above its share, **and names the kind and its three largest things**; when the second round holds more than 2 % more than the first; when cells that were left are still there.
- **There is a start:** a check by kind lies on the branch `perf/memory-by-category`. It is not part of the tests. Bring it in first.
- **On a phone:** counters for textures and meshes exist [only in development builds](https://docs.unity.com/en-us/engine/6000.0/manual/analysis/profiler/counters-reference). A release knows only sums, such as "System Used Memory" and "Total Used Memory".
  So kinds are watched in development builds, and the sum in a release with `dumpsys meminfo`. The command `memory` of the phone script, which shows both, lies on the same branch as the check and has to come in with it.
- The computer is not the phone: textures have another format there. The test therefore keeps limits for the computer beside those of the phone, set after one run on both.

## Steps

All on trial, development builds only, off by default. Each leaves a large map that can be played.

| | Step | What the player notices | Files | Waits for |
|---|---|---|---|---|
| **M1** | **The memory test,** on both maps. **Built** | Nothing. From here on nobody can fill the memory unseen | `DevTools`, G | Nothing. Limits count as "proposed" until the owner's yes |
| **M2** | Heights from a file, picture of the map by all cores. **Built, on trial** ([figures](#m2-measured)) | The large map starts about 4 s sooner on a computer | `Core/Land`, `Editor/`, `MapPicture` with B | Nothing. With it the small trial of Unity Terrain |
| **M3** | More than one place keeps its ground. **Built, on trial** ([decision](../architecture-decisions.md#55-on-the-large-map-every-body-that-may-leave-the-player-keeps-ground-of-its-own)) | The trailer can be used on the large map | `WorldStream`, `TrailerUse` with F | Nothing |
| M4 | Roads that meet, and more than one place at a road | Two or three more places, ways that branch | `Core/Land`, `Core/Delivery` (D and F, one after the other) | Pay for long ways and names of places: the owner |
| M5 | Places come and go | Starts sooner; more places cost no more memory | `Roadside`, `RouteBuilder` | M4, or it cannot be seen |
| M6 | Ruts in regions, only what changed is written | No pause every 30 s after a long drive | `RutStore`, `RouteRuts` | A yes to ruts at all; can be built before |
| M7 | Mud holes on the large map | Deep places far from the field | `MudField`, `RouteBuilder` | M5 |
| M8 | Far picture without jumps, forest in the distance | It looks like a country | `LandMesh`, shader (C) | A phone, for the cost |
| M9 | 4 by 4 km | More country | All | M2 to M6, landscape by hand (D7), phones measured |
| M10 | Addressables for models and textures | Nothing, if it is right | Package: shared by all | The first real models, a yes to the package |

**The smallest first step is M1, the first that can be played M2 or M3.** They touch different files.

### M2, measured

In the editor on a computer with 12 cores, 31 December 2026, part `land-file`, one run. **Not measured on a phone.**

| | Before | Now |
|---|---|---|
| Land of the large map | 3.00 s, worked out | 0.08 s, from a file of 1,078 KB. The same land to the bit |
| Picture of the large map | 1.49 s, one core | 0.19 s, all cores. The same picture to the byte |
| Picture of the usual map | 0.27 s | 0.04 s, the same to the byte |

A phone has fewer and slower cores, and its picture will gain less. The usual map is still worked out at each start: its drive has to stay as it is. Differences from this plan, and why, are in [decision 54](../architecture-decisions.md#54-the-large-map-reads-its-heights-from-a-file-its-picture-is-still-drawn-at-the-start-by-all-cores).

### Unity's Terrain, measured

The large map as four Terrains of 1,024 m with a height every metre, the part `terrain`, in the same editor. A trial for comparison, not in the game.

| | Unity's Terrain |
|---|---|
| Handing over heights and making colliders | 252 ms on the main thread, 68 ms for the longest tile, so a stop unless it is cut into smaller ones |
| Memory | 8.3 MB as Unity counts the data, 25 MB more altogether and 25 MB more for graphics (whether the second is part of the first was not looked into). Our squares, far picture, heights and index of roads: about 10 to 12 MB in two runs (part `memory`) |
| Off our land | At most 5.6 cm on the roads, at most 50.6 cm at 4,000 places elsewhere |

**Not chosen for now:** one height every metre moves the ground under the wheels, seems to need more memory than our squares, and brings nothing the map lacks today. **Not compared: the picture and what drawing it costs,** where Terrain could be better; that would be a trial of its own ([D48](../technical-debt.md)).

## Tests for every step

- **The same drive to the bit,** cells coming and going against all of them there. Exists (`world`); has to cover each new kind that wheels can touch.
- **No stop:** the longest handing over in one picture at 180 km/h. 1.0 to 3.2 ms today on a computer. One square is always finished once it was begun, so more than the 1.5 ms allowed is possible.
- **Jumps:** GO TO START and the start of the game hold the picture for 23 to 82 ms on a computer. The target for the worst picture is 50 ms. A short fade to black, with the ground made behind it, is the way out; it needs no faster code.
- **Come back after a restart** at the border of a cell, with a trailer in another one, hooked to a streamed tree. The last is [open since the forest trial](forest-stream.md#missing).
- **The usual map** keeps `d65aef70` after each step.

## For the owner to decide

1. **Will the large map be part of the game?** Everything above depends on it. Not to be answered before a phone has shown it cold and unplugged. One run on a warm phone at the charger held 59.5 pictures a second
   ([figures](large-map-play.md#on-a-phone)). **Recommended:** go on with M1 to M3, which are cheap and useful in any case, and decide after the next phone session.
2. **How large?** *2 by 2 km* is there and needs nothing for the physics. *4 by 4 km* needs landscape by hand, or it is empty. *Several maps of 2 by 2 km* with different country cost the same memory as one, and each can be finished
   alone. **Recommended:** several of 2 by 2 km.
3. **One purse for all maps** or one for each: in [recovery and progress](recovery-and-progress.md#6-one-purse-for-both-maps).
4. **The memory for each class of phone,** and with it this table. **Recommended:** agree to the sums as a first line that may be corrected by the first mid-range phone.
5. **Who shapes the landscape (D7)?** *Code* makes much and nothing special. *By hand* needs a person and a tool; heights from a file (M2) are the condition. *Real heights from public data* are possible where the licence allows it.
   **Recommended:** M2 first, then try one valley by hand.
