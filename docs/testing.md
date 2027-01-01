# Testing

## `main` with phases 1.1 to 1.4, before publishing

29 December 2026, commit `b6d6d6d`; everything after it up to publishing changes documents only. Run once more on a computer, on exactly this state.

| Tests | Result |
|---|---|
| Physics, saved files, routes, circles between classes, assembly rules, `Tests.Headless` | 174 of 174 pass |
| All parts together in Unity: driving, routes, jobs, cargo, winch, restarts, old and damaged files, broken starts | 218 of 218 pass, the same 218 lines as before the merge |
| The scripted drive, 4,000 steps | Same checksum as before, `d65aef70` on this computer |
| The built scene, 4,543 objects | Same checksum as before, `8e4af4bd` |
| References between assets | 158 files with an ID, none twice; 219 references, none missing |
| Secrets, private paths, licences, file rules (`tools/check_repository.py`) and a search through every line that is published | 0 problems |
| Development build for Android | Succeeds, 0 errors, 0 warnings, 45 MB |
| Release check for Android, app and bundle | Both succeed, 0 errors, 0 warnings, 37 MB each. No test code inside; not for passing on, because it is signed with a test key |

**Not run on this very state:** the phone and the emulator. They ran on phase 1.4 before the merge; what is still open there stands in the next section.
## The sound of the truck, on its branch

29 December 2026, on a computer, branch `feature/engine-sound`.

| Tests | Result |
|---|---|
| All tests without Unity, among them the note at three engine speeds, wild values, garbage | All pass |
| `borders`, `vehicle`, `start`, `scene`, `save-session`, `save-winch` in Unity | 56 of 56 pass |
| The scripted drive with the sound and without it | The same to the bit, `d65aef70` |
| The played session and the saved winch | The same lines as on `main` |
| The built scene | One object more, the sound: 4,544 |

**Not tested:** how it sounds in the game, on a phone, and what it costs there. In these tests Unity has no loudspeaker.

## Phase 1.4, the map and the start taken apart

29 December 2026, commit `37d92ae`, in `main` since that day as `b6d6d6d` with one more test in it. Run on a computer, an emulator and a phone.

| Tests | Result | Needs |
|---|---|---|
| Physics, saved files, driving a route, circles between classes, assembly rules, `Tests.Headless` | 174 of 174 pass | .NET 10 |
| The built scene: 4,543 objects, and the picture of the map | Equal, bit by bit, after every section | Unity |
| A played session with jobs, routes, setup and winch, and the file it saves | Equal after every section ([how](#the-same-scene-and-session-as-before)) | Unity |
| All parts together: driving, routes, jobs, cargo, restarts, trucks, lists, old files, broken starts | 218 of 218 pass, every driving figure had come out before | Unity |
| Android 17 ([lines](results/2026-12-29-emulator-map-parts.txt)) | 132 of 132 pass, one of them an update from the app of phase 1.3 with a running job: nothing moved or lost | [An emulator](#on-an-emulator) |
| The same 8 taps on the app before and after, with cargo on board | All 8 pictures the same, pixel by pixel. "Go to start" does nothing while carrying | Emulator |
| Garbage | Same as in phase 1.3: 3.1 KB a frame, median | Emulator |
| Development build and release check | Both succeed; the release has no test code and starts on the emulator | Unity, Android tools |
| "Go to start" pressed with a mouse, by clicks from outside the game | 5 of 5 pass: works without cargo, does nothing with cargo (moved 0.000 m, map stays open), works again after giving up the job; "Choose" beside it works with cargo | [A desktop test build](#with-a-mouse), sway |
| Galaxy S23 Ultra: update from the app of 28 December, and the [benchmark drive](performance.md#phase-14) | Nothing of the progress lost; all four routes driven, no crash | A phone |
| Galaxy S23 Ultra: restarts with job, cargo and winch, damaged and old files, changed trucks and ground, broken starts, truck values ([lines](results/2026-12-29-galaxy-s23-ultra-phase-1.4.txt)) | 177 of 177 pass, no crash | A phone |
| The same: away for 4, 20 and 180 s, five times quickly, ended by Android, swiped away | Money and picture as before; the truck moved 0.00 cm, after 180 s too | A phone |
| The same: ended hard while saving, 10 times | 10 of 10 whole | A phone |
| The same: up to three fingers at once | 6 of 6 pass | A phone, test code of `perf/memory-by-category` |
| The same: screen off and phone locked for 10 s | Paused, saved, went on at 60 frames a second, truck moved 0.00 cm | A phone. [Not the same as in a release](#on-a-phone) |
| The same: the played session of `save-session`, twice | Gives the same both times, 28 lines | A phone |
| The same: jobs one after the other, 8 minutes without a break | 4 of 4 delivered, 60 frames a second in seven minutes, 56 in one. 26 saves; a frame of 33 ms fell together with one of them | A phone |
| **Open** on the S23 Ultra: 20 minutes without a break and unplugged, unlocking with a release build, a mouse | Ended early on 29 December | A phone |

The one change on purpose: when the scene ends while the map is open, time runs again. Without that line three tests of
`save-restarts` fail.

## Phase 1.3, jobs, cargo and ground as data

29 December 2026, commit `e536d77`. In `main` since that day. Not run on a phone.

| Tests | Result | Needs |
|---|---|---|
| Physics, saved files, lists and their links, assembly rules, `Tests.Headless` | 157 of 157 pass | .NET 10 |
| Same content as before: 56 lines with every distance, time, pay, ground and road | Equal, bit by bit | .NET 10 |
| Same driving as before: 125 values, a drive of 4000 steps, what 261 surfaces are made of | Equal, bit by bit | Unity |
| Driving, routes, jobs, cargo | 38 of 38 pass, every figure had come out before | Unity |
| Restarts, `save-` parts of phase 1.1 | 97 of 97 pass | Unity |
| The two-axle truck | 19 of 19 pass | Unity |
| New content that only the test knows; lists turned round and renamed under a running job | 14 of 14 pass | Unity |
| Files written by phases 1.1 and 1.2 | 14 of 14 pass | Unity |
| Broken starts | 17 of 17 pass | Unity |
| Android 17 ([lines](results/2026-12-29-emulator-content-data.txt)) | 117 of 117 pass, one of them an update from the app of phase 1.2 with a running job: nothing moved or lost. The scripted drive has the same checksum as in phase 1.2 | [An emulator](#on-an-emulator) |
| Development build and release check | Both succeed; the release has no test code and starts on the emulator | Unity, Android tools |
| **Open:** everything on the S23 Ultra | Not run | A phone |

## Phase 1.2, trucks as data

29 December 2026, commit `f0f63ab`. In `main` since that day. Not run on a phone.

| Tests | Result | Needs |
|---|---|---|
| Physics, saved files, descriptions of trucks, assembly rules, `Tests.Headless` | 148 of 148 pass | .NET 10 |
| Same driving as before: 125 values, a drive of 4000 steps | Equal, bit by bit | Unity |
| Driving, routes, jobs, cargo | 38 of 38 pass, figures as before | Unity |
| Restarts, `save-` parts of phase 1.1 | 97 of 97 pass | Unity |
| The two-axle truck, trucks from one asset | 19 of 19 pass | Unity |
| A file written by phase 1.1 | 8 of 8 pass | Unity |
| Broken starts | 11 of 11 pass | Unity |
| Android 17 ([lines](results/2026-12-29-emulator-vehicle-data.txt)) | 97 of 97 pass, one of them an update from the app of phase 1.1 with a running job: nothing moved or lost | [An emulator](#on-an-emulator) |
| Development build and release check | Both succeed; the release has no test code and starts on the emulator | Unity, Android tools |
| **Open:** everything on the S23 Ultra | Not run | A phone |

"As before" for the 38 means: every printed figure had come out before the change too. Three of them (tilt table 40 or 41 degrees,
climbing without the winch 2.5 or 2.6 m, strain on job 6 0.91 or 0.94) differ from run to run, then as now.

## Phase 1.1 and earlier

Results of 29 December 2026 for commit `1d0c39f`, the **candidate for phase 1.1**, in `main` since that day. The check on a phone
is **pending, not passed**. Lines marked with another commit are older.

| Tests | Result | Needs |
|---|---|---|
| Physics, saved files, assembly rules, `Tests.Headless` | 142 of 142 pass | .NET 10 |
| Driving, winch, handling | 22 of 22 pass | Unity |
| Four routes | 4 of 4 pass | Unity |
| Eight jobs, cargo damage and spilling | 12 of 12 pass | Unity |
| Restarts, `save-` parts ([how exactly](save-system.md#how-exactly)) | 97 of 97 pass | Unity |
| Broken starts | 8 of 8 pass | Unity |
| Restarts and broken starts again, on Android 17 ([lines](results/2026-12-29-emulator-candidate.txt)) | 105 of 105 pass | [An emulator](#on-an-emulator) |
| Left and came back 8 times, for 1 to 60 s and locked; ended by Android; swiped away | Nothing moved or lost, resolution stays | Emulator |
| The app ended hard while saving: 10 times on the [emulator](results/2026-12-29-emulator-candidate.txt); 7 times on the [S23 Ultra](results/2026-12-29-galaxy-s23-ultra-killed-while-saving.txt) | 17 of 17 whole. The 7 are from before the candidate | Emulator, phone |
| Release check app: starts, ignores the test command, saves when left | Passes | Emulator |
| **Open:** the candidate on the S23 Ultra: restarts, pausing, cost of saving and of a physics step, speed, heat | Not run | A phone |
| Driving figures compared with those before saving was added | 37 of 37 the same | Unity |
| Android development build and release check ([details](android-build.md#last-builds)) | Both succeed | Unity, Android tools |
| No broken asset references | 309 of 309 found | Unity |
| By itself on a Galaxy S23 Ultra, `9652f46` ([details](#on-a-phone)) | 31 of 31 pass, no crash | A phone |
| By hand on a Galaxy S23 Ultra, `9652f46` ([the ten steps](#by-hand-on-a-phone)) | 10 of 10 pass, confirmed by the owner | A phone, and a person |

## Physics tests

They compile `Assets/Offroad/Core` and `Saving` without Unity and take a few seconds. Run them after every change. They also
read the assembly definitions: Core stays free of Unity, and the game does not use its tests.

```bash
cd Tests.Headless
dotnet run -c Release
```

The last line is `All passed`. Checks marked `REAL` compare the truck with published figures.

`dotnet run -c Release -- giving-sink` and `-- giving-cable` print the tables behind [what presses on the wheels](results/2027-01-01-computer-giving-loads.md) with tyres that give way, `-- giving-turn` those behind [a wheel that hears that the truck turned](results/2027-01-02-computer-giving-turn.md), `-- giving-body` those of [the free fall in all directions](results/2027-01-02-computer-giving-body.md). `-- giving-cable` also prints [what a pull across the springs does](results/2027-01-02-computer-giving-pulls.md), and `-- giving-nod` how the trailer nods parked on a slope.

## Driving tests

`DriveCheck` drives the truck in Unity without a window. Unity cannot open a project twice, so close the editor first or
use a second checkout:

```bash
git worktree add ../offroad-test
```

```bash
mkdir -p /tmp/offroad-pictures
OFFROAD_CHECK=/tmp/offroad-pictures OFFROAD_PARTS="drive,winch" \
  <Unity 6000.0.85f2>/Editor/Unity -batchmode -projectPath ../offroad-test \
  -executeMethod Offroad.EditorTools.OffroadMenu.PlayTestScene -logFile drive.log
grep DRIVECHECK drive.log
```

Do not add `-quit` or `-nographics`: the test ends Unity itself and takes pictures. The exit code is 0 when all pass.

| Part | What it drives |
|---|---|
| `drive` | Mud, ruts, hills, logs, rocks, steering (12 checks) |
| `winch` | Out of the deep mud, up the 35 degree hill (5) |
| `real` | Stopping distance, turning circle, tilt table (5) |
| `route1` to `route4` | Each route from end to end (1 each) |
| `job1` to `job8` | Each job from loading to payment (1 each) |
| `spill` | Damaged and lost cargo, a job given up while loading, and the truck set down where lost cargo lies (7) |
| `start` | Broken starts: no look, a part missing, no truck, an impossible truck, no or impossible lists of cargo, jobs and ground, an error (17). Alone, not with others |
| `scene` | Writes down every object of the built scene in its order, with place, shape, collider, ground and connections, and a checksum of the map picture; twice (3). [How to compare](#the-same-scene-and-session-as-before) |
| `newgame` | Loads the place twice, as at the start and for a new game: nothing hangs in the air, one part looks after the resolution, loading does not change it and slow pictures lower it and detailed trees are seen as far as before (10). About half a minute. On a computer it makes the parts that only phones have |
| `order` | Draws five places with the ground first, last, and its depth first: the pictures must be the same but for what differs with the same order twice (20). Writes down what each way costs, and each part of the new look. Alone on the computer, or the times say nothing. About two minutes |
| `route-pictures` | On trial. The way from the camp to the depot with new truck, ground and forest, 25 pictures from fixed places for a person to compare before and after: behind the truck, from the seat, mirrors, banks, spruces at 7, 24 and 50 m. Writes down things and triangles of each, and looks whether the mirrors know the land and ask nothing otherwise (2). About a minute |
| `glints` | Looks at the new ground and the new truck from 144 places, 48 of them the first picture a player sees, before the glow is added: no point is brighter than 12, where the sun on white paint gives about 3 (4). Saves a close picture of the worst point. In the editor it also reads the [translated code of the shaders](#points-that-are-not-a-number) |
| `white` | For a real build: `tools/run-build.sh <build> white <folder>`. The start place at night with everything on trial at once, before the glow and after it: at most 1 % of the picture is white. If not, it names what is drawn there and the setting without which it is gone |
| `ground-ends`, `ground-ends-why` | On trial. Where the roads begin on the field: no step in brightness at the edge that is larger than elsewhere on the same road, with a control that finds the old line. `why` switches one suspect off at a time |
| `ground-snow` | Does the ground look like snow where wheels grip as on snow? The land from straight above by its own shader, held against `SurfaceAt`, for today's ground (written down only) and the one on trial (on roads at most 10 % may differ). Pictures: a map (white: both, red: only the wheels, blue: only to the eye) and the road where its snow begins and ends. About three minutes |
| `ground-places` | On trial. The loading places: the bodies are the ones of before, nothing is seen where nothing is touched, one draw call each. Writes down triangles and time |
| `truckmodel-cab` | On trial. The fuel gauge with and without a tank; corners of the cab by day, evening, night and rain, neither black nor flat; nothing changes outside |
| `truckmodel-far` | On trial. Each step of detail of the truck beside the next at the distance where they change: how far the outline moves, how many points jump |
| `ground-missing`, `ground-sheets` | New ground and forest, along all roads: whether anything is left out that can be seen (compared with a picture of everything), and whether far trees on narrow sheets, near ones first, give the picture they gave before (compared by numbers) |
| `quality` | The scripted drive is the same to the bit on each of the three picture levels, with slow pictures, and with the picture changed every seventh frame through all eight ways of `levels`; always 100 steps a second. Alone |
| `interface` | The new interface on a saved game of its own: opens every page, presses its buttons with made-up fingers, several at once, and looks whether what they say comes true; every page in 308 shapes without overlaps; contrast; the menu camera sees the truck; a new game keeps the old one, also when the disk refuses; the same drive to the bit. `interface-look` takes the pictures, `interface-cost` measures on the real screen: garbage in KB a second, median, mean and worst frame, and draw calls, with the interface shown and hidden by turns. At most 2 KB a second more than without it. It stands far from mud, so that nothing but the interface differs. Only in a development build do these numbers count: in the editor TextMesh Pro makes strings for its own window |
| `interface-settings` | The settings at the smallest screen with the largest text: every line can be brought into sight and pressed, none stands on two pages |
| `log-ends` | On trial. Logs that are carried show sawn ends; bodies and weights stay the same, copies and fallen logs take the look along and give it back |
| `interface-release` | Every option chosen in a development build, then the game as in a release: goes through all options there are, and an option that is not written down as released must give its usual value; the place is built the same as with nothing chosen, with the same parts at work, cargo that lies fast and a straight cable |
| `interface-places` | On trial. Groups of buttons dragged elsewhere: they work there, are there after a restart, and never lie on each other or outside, whatever is stored |
| `interface-slice` | The first whole delivery with all looks on trial and the simulation of today, 18 pictures from the menu to the receipt; that the line for all looks changes nothing of how the truck drives |
| `interface-moments` | Pictures of the driving display in ten moments of a delivery, for a person to look at: standing, on the road, in mud, at the winch, with the trailer, from behind and from the cab, with the three ways to steer, on a phone and a tablet, each with the display of today and the calm one. [What was seen](plans/driving-display.md) |
| `interface-calm` | On trial. [The calm driving display](plans/driving-display.md): off by default and nothing left when it is switched off again; what goes on the way and comes back standing, in mud, in the cab, damaged; WINCH and RECOVER are there for whoever is stuck with spinning wheels, on its side or has stopped; with either display nothing of the dash lies under its plates; what the truck has on is lit, also when the winch did it; nothing said twice; no garbage; every shape of the display, and nothing that takes a finger smaller than today |
| `interface-slice-calm` | On trial. The first whole delivery with the calm display, chosen in the settings: job, camp, stuck in the mud on the way, winched out, depot, receipt; by fingers on the screen but for the steering along the road, 15 pictures |
| `interface-logging` | What stood in the way of one delivery of logs: that one is told about the practice logs; how much of the bed of the truck LOAD covers; the pin in twelve directions; the way shown behind the deep mud, looking on and back; the words about the winch cable against the simulation in every picture. The display of today is measured beside the calm one |
| `interface-today` | Pictures of today's driving display alone over a plain ground, 22 states and shapes that come out the same each time. To be compared point by point with those of another state of the code; judges nothing itself |
| `interface-trials` | What trials do besides being seen: a scene with the new forest, evening, rain and ruts leaves nothing of them to the next one; mud that a wheel just changed is drawn without garbage; the land has no second copy of its heights until a tyre on trial asks, and then those a ray finds; what one map has and the other cannot is refused with a word |
| `interface-steer` | The three ways to steer: the stored choice of before, buttons to the bit, the slider, the wheel turned by made-up fingers with gas, brake and camera at the same time and for either hand, everything that lets go of it, no garbage, every shape of the display with the wheel (about 230 pages), pictures. [Why it is as it is](plans/steering.md) |
| `interface-view`, `interface-view-large`, `interface-view-new` | [The camera of the menu](plans/menu-camera.md): the truck left at 40 to 50 places on the usual map, the large one, and with the new forest, on roads, beside them and deep in the forest. Counts in the picture how much of the truck is seen, from the menu and turned in the garage; the lens in nothing; no jumps; chosen once, no garbage |
| `interface-pages` | Map, jobs, routes, truck setup and receipt: every button with made-up fingers, one and two fingers on the map, everything that is closed and why, giving up, all kinds of receipt, every setting from least to most; no memory asked for while an open page rests; all pages in seven sizes with normal and largest text; one job with the old commands and with the new pages leaves the same saved file. `interface-look-pages` takes only their pictures |
| `big-map` | The large map on trial, as a player meets it: chosen in the settings, one delivery driven by pedals from the depot to the far camp with ground looked for at every step, put back on its wheels, left and started again half way, paid by the rule of all jobs, put at the start of two roads; then the usual map with its old progress, also after saves that were cut off on either map. Writes down the longest handing over and takes five pictures. Alone |
| `big-map-garbage` | Who makes the garbage of a picture on both maps: the editor, the game, the streaming. Counts bytes round single calls and round the player loop, with controls; a new square of the large map may leave 4 KB. Alone |
| `trailer`, `interface-trailer`, `interface-trailer-sign` | On trial. The trailer by its numbers; its button, texts and camera; its sign on both maps, the way to it, what is said about jobs it cannot do, no garbage |
| `trailer-switch` | On trial. The trailer switched off and on in the settings while the truck rolls: it rolls along without a blow. Air let out in the setup reaches its tyres, and it comes back as it stood (2) |
| `trailer-wheels` | On trial. [The trailer's wheels](plans/trailer-wheels.md) on tyres that give way and in measured soils: weight on all wheels and on the hook, what the hook feels of four soils against the law, on ground that keeps tracks and on ground that keeps none, both trials changed while it rolls. `trailer` writes one number for the whole way of the trailer, to compare to the bit with a run of the old code made right before (D60); with `giving-` before its name the trailer has those tyres |
| `towing` | On trial. Truck and trailer: the circle they need and the room each place has, all four roads both ways, how far they get up the sand, all eight jobs forwards only. About ten minutes. In pieces: `towing-room`, `towing-roads`, `towing-sand`, `towing-jobs`, `towing-road1+job3`. Pictures of each loading place, and of where the trailer is furthest beside a road |
| `towing-wheels` | On trial. What holds the trailer back **behind the truck**: fresh mud and deep mud, Sand Pit Climb downwards and Forest Track, empty and full, with ruts off and on, today's sinking, measured soils and tyres that give way. [Figures](results/2027-01-01-computer-trailer-wheels.md). About three minutes |
| `towing-tremble`, `towing-tremblewhy`, `towing-trembletruck` | On trial. The loaded trailer down the sand, every step written to `tremble.csv`: it does not jump to and fro. `why` changes one suspect at a time; `truck` only measures the truck alone ([what was found](results/2026-12-30-computer-trailer-trembling.md)) |
| `recover-trailer` | On trial. [The winch pulls the trailer](plans/winch-moving.md): which hook is offered, both without weight in the air (on tyres that give way in free fall, [counted with what the wheels have at the start](results/2027-01-02-computer-giving-body.md#what-it-was)), on the flat, out of deep mud, up 20 degrees with the truck on gravel and on ice, and when the cable is let go; empty and loaded. Empty at 12 degrees and at 5 too; and the cable pulls no more than slope and rolling ask for |
| `jockey-wheel` | On trial. [The small wheel](plans/trailer.md#the-small-wheel) under the drawbar: down and on the ground when the trailer is alone, up on the hook, turned to where it is pulled; and that the cable pulls harder by what is worked out when only this wheel runs in mud |
| `stuck-truck` | On trial. [The truck to pull out](plans/stuck-truck.md): none with the trial off; it stands in its place and touches nothing, on both maps; the player is told once; the winch of the game brings it onto the road, where it counts as free; left rolling on the large map with the player gone at once it stays on the ground |
| `interface-stuck-sign` | On trial. The sign of that truck on the small map and on the map page, and what the player is told on the way past |
| `winch-trees` | Hooked to what stands still the winch pulls as ever: one number for every place, speed and pull. Compare it as that of `vehicle` |
| `own-truck` | With the stuck truck there, all on trial that is drawn, heard or felt belongs to the player's truck: every part of the game is searched for what it holds, with everything on from the start and switched on beside it. The scripted drive is the same to the bit, `d65aef70` |
| `lone-truck` | On trial. [A truck without a driver](plans/driverless-truck.md): stands, rolls as worked out, sinks, sleeps and wakes, is awake when it is taken over asleep, holds with its parking brake if it is given one, is winched out of the mud with it and without, and what it costs in a step on this computer |
| `damage` | On trial. [Damage of the truck](plans/damage.md): off and whole it drives the same, ordinary driving breaks nothing, walls and falls do, what each broken part does, repair; with tyres that give way and with solid axles: springs do nothing, a flat tyre stands lower and pulls, a high stone cuts it and humps do not, and it comes to rest (17). Switched on and whole it drives to the same bit: `breaking-vehicle` |
| `differentials` | On trial. [Kinds of differential](plans/differentials.md) beside each other: cross ruts, a slope with ice under one side, a bend on asphalt, standing on a slope (5) |
| `brakes` | On trial. What each wheel does while the truck stops on gravel, with grip by load and without it, with rear drive and with all-wheel drive |
| `sinking`, `sinking-climb` | On trial. [Steady sinking](plans/steady-sinking.md) against today's: at steady speeds and flat out over level sand and mud, and the steepest climb there |
| `weights` | Every cargo on the truck and on the trailer, on a table that is tilted: weight on each wheel and the angle at which it tips, against a [calculation without the physics engine](results/2026-12-31-computer-weight-and-tipping.md) |
| `grip-`, `steady-` before any name | The same part with grip by load, or with steady sinking, such as `steady-route3`; `grip-` comes first |
| `easing` | On trial. Easing off before a phone gets hot, with a phone that is none: off it is not asked and changes nothing; the hotter, the less work for the picture, never below its level; the scripted drive is the same to the bit while it goes down and is taken back (100 steps a second). When it does so is tested without Unity |
| `vibration` | On trial. When the hand would feel something: not standing, not driving, dropped, stuck with spinning wheels. The phone itself is left out |
| `hearing` | The ear in the game: from the seat when the view is from there, without a crack at the sound card, each direction by itself, and one put in is found ([how that is told](results/2027-01-01-computer-echo-check.md)); a dead engine is silent and the wind is heard. On trial: the knock in the hook, a wall that answers, wheels in water, a cable that comes tight and falls, logs that creak; three sources, never more. The lines of the page for sound, silence behind a page, and another number of samples a second as with headphones |
| `trials` | On trial. Tyre grip by load, an engine that stalls, and the fuel tank: off until asked for, each alone, and off again |
| `fuel` | On trial. [Fuel that weighs](plans/engine-stall.md#fuel-that-weighs): a tank that counts changes nothing, the load on each wheel is what is worked out by hand with 300, 150 and no litres, empty and with a cargo; it runs dry on the road and on a hill, starts in vain, and runs again with the setting |
| `part-roads-forest`, `-canyon`, `-ridge`, `-sand`, `-field`, `-soils`, `-pair`, `-peaks` | [Which part gets over which road](plans/parts-and-roads.md): up to 18 trucks, one after the other, with the same driver. A table, no judgement; fails when the first truck does not drive the same again at the end, with the gear changes of its first drive; the driver itself may change gear a metre earlier or later in a soft place, [which can cost 18 s](results/2027-01-01-computer-full-tests.txt). 2 to 4 minutes each. `-peaks` also writes every step round the hardest hit on a rear wheel, `part-roads-peaks-steps.csv` |
| `step-cost` | [What a step of the physics costs](plans/step-cost.md), part by part, on this computer: field, routes and mud. A table; fails when a step makes garbage. Numbers for heights, grounds, ruts and picture of the mud show whether two states give the same ground. About 2 minutes, alone |
| `garage` | [The garage on trial](plans/truck-parts.md#the-garage-on-trial): what each place shows, no price anywhere; a finger turns the truck; other parts fitted half way through a job, with cargo, setup and a trailer on the hook; restarts; driven with them; refused with the winch hooked, rolling, on its side; switched off and on; a part that is no more; the new truck model; all sizes of screen and text. Alone |
| `vehicle` | Every value of the built truck against its description; what everything in the scene is made of; a scripted drive, bit by bit (5). Alone. Says too what the wheels carry and how deep they stand at its end, and how far their load jumped to and fro on the way; that is not in the checksum. [How to compare](#the-same-driving-as-before) |

**Restarts.** Each part below runs alone. It uses a save folder of its own, never the player's. "Restarting" means loading
the scene again, so everything is built anew and reads the file.

| Part | What it checks |
|---|---|
| `save-job` | Old progress taken over; job, cargo, setup and switches come back; stopped while loading and unloading; spilled cargo |
| `save-stand`, `save-load` | The truck stands as it stood, empty and with 4.6 t: flat, 15 and 25 degree hills, uphill, downhill and across, mud, rocks, logs, sand, snow. Empty also: lying on its side, on its roof, hung up on a rock |
| `save-again` | Ten starts in a row on a hill and on rocks; out of deep mud after a start; saved while driving |
| `save-winch` | Hanging on the cable at 35 degrees, loose cables, an anchor that is gone, impossible places |
| `save-changed` | Other springs, load, tyre values, ground, a new rock, a missing post: no jump, no rolling away |
| `save-two` | A truck with two axles that only the test knows: drives, steers, climbs, carries, winches, comes back; its description stays untouched. Two trucks from one asset share nothing; a renamed asset changes no saved game |
| `save-work` | A cargo, a place and a job that only the test knows: taken, damaged, saved, resumed, paid; then opened by a game without them. A running job while all lists are turned round and everything is renamed: same job, weight, damage, clock and results, paid once. The lists stay untouched |
| `save-old` | Files written by phases [1.1](../Tests.Headless/saves/phase-1.1.save) and [1.2](../Tests.Headless/saves/phase-1.2.save), never changed since: loaded and saved again every byte of them is still there, and what the file has learned since (trailer, sliding cargo, winch round trees) says "nothing". A truck this game does not know. In the editor only |
| `save-towed`, `save-parked` | On trial. A job with the trailer: loaded, driven, unloaded and paid, restarted half way, and the tyres changed while time stands still: the file keeps the pull on the hook. And the trailer let go with its cargo, on the flat and on the steepest pieces of forest road, ridge and sand: it stays, also after a restart, the way leads to it, and where it would tip over it is not let go; fallen onto its tail, one press brings it back onto the hook; lying on its side with the ring 0.5 to 2.4 m away too, at 3 m or with a rock in the way it is set upright there and the player is told how far to back up |
| `save-left` | On trial. The trailer on the large map: towed, left at a road, the truck as far away as the road goes, a new start there, fetched again. A ball that rolls down a hill far from the truck has ground all the way when it asked for some, and falls through when it did not |
| `save-winched` | On trial. The game ends while the winch hangs on the trailer: the cable is let go with a word, and both stand where they stood |
| `recover-save`, the same as `save-recover` | On trial. The stuck truck is saved: the game ends at twelve moments of pulling it out, both trucks, cable and brakes go on there; a tree beside its hook; fourteen broken entries, each leaves the player's truck, money and job whole; switched off nothing of it is written; [files](plans/recovery-and-progress.md#r4-the-stuck-truck-is-saved) of the public game and of app 23, and one that app 23 saved again |
| `save-tyres` | A file from today's tyres on the tyres of this run, so it means most as `giving-save-tyres`: six files of earlier builds, logs, a load on a slope, hanging on the cable. Nothing is lost, the wheels stand on the same ground, at rest, and from then on the same to the byte. [Limits and why](results/2027-01-02-computer-jockey-and-saves.md#saved-games-from-todays-tyres) |
| `save-session` | A played session by script: what each step changes, tells and saves, and the file at the end; twice. [How to compare](#the-same-scene-and-session-as-before) |
| `save-restarts` | Ten restarts, also with the map open, while loading and with the setup open: nothing left behind, nothing told or saved twice, time runs. Left with the map open; parts that end in any order; no saving |
| `save-files` | Damaged, out of reach, from a newer game; pause; what saving costs |
| `save-ruts` | On trial. Ruts in the mud after a restart, each map its own, files damaged, missing or refused by the disk, a new game; without the trial no file and the same progress to the byte; what a save costs |
| `save-fuel` | On trial. A truck that has burned 183 l stands after a restart as it stood, on the flat and on a hill, and weighs the same to the bit; an empty tank stays empty; a file without the figure means a full one; without the trial the figure is kept |
| `save-cost` | Each part of saving 90 times, parked and while driving: mean, median, 95 %, worst. Two minutes |
| `keep`, then `kept` | `keep` saves without a break until you kill the app; `kept` looks at the file in a new start |
| `save` | All `save-` parts after each other |

A restored truck passes when, in the 3 s after the start, it moves less than 5 cm, turns less than 1 degree, feels less than
0.25 g, wheel loads change by less than 25 % of the heaviest, and springs and cable pull stay within 3 cm and 15 %. The line also
gives the real differences, what the truck does without a restart, and how exact the numbers are; these are what to compare.

**Timing.** These measure and change nothing for good. Only what is named as checked can fail; the times themselves are for reading:

| Part | What it measures |
|---|---|
| `timing` | Cost of a physics step, and what slow frames and slow steps do, with four limits. It checks that 100 steps are made a second, that no picture has more steps than fit into the limit, and that shorter pictures lose no game time (10). About a minute |
| `tyres` | The tyres that give way: weight, standing still, garbage, changing them while driving, and what a step costs beside the wheels of today. On 2 January 2027 it fails at one place, where the truck rocks for about 16 s ([question](plans/open-decisions.md#117-how-long-a-truck-may-rock-before-it-stands-still)) |
| `giving-` before any name | The same part with these tyres, such as `giving-drive` |
| `breaking-` before any name | The same part with [damage](plans/damage.md) switched on. `breaking-vehicle` mends the truck before each step and has to end with the bits of `vehicle` |
| `fuelled-` before any name | The same part with [fuel that weighs](plans/engine-stall.md#fuel-that-weighs). `fuelled-vehicle` fills the tank before each step and has to end with the bits of `vehicle` |
| `beams` | The same on solid axles, and one wheel on a block beside wheels that move alone |
| `moving-save` | What becomes of a save that was made while the truck drove: how many are set down anew, and how far that moves the truck ([results](results/2026-12-31-computer-moving-save.md)). With tyres that give way each is set down both ways, by small steps and as now: the same place, none refused only now. It stands within 0.5 mm of the place asked for along the ground, and not held there it does not. A save where it had to be let go is named in that line. All routes, three kinds of wheels. Where both are more than 1 mm apart it says how the two stands differ and whether each is at rest. `moving-save-forest`: the Forest Track alone |
| `rear-pair` | On trial. The [rear axles as a pair](plans/rear-axles.md) beside today's truck, giving tyres and solid axles alone: bumps, the hardest setup, a ditch, a slope, a bend, setting down, a second truck, the cost of a step. One alone: `rear-pair-bumps`, `-trembles`, `-ditch`, `-slope`, `-bend`, `-down`, `-again`, `-quick`, `-second`, `-cost`. `-quick` sets the truck down in 60 places with two setups, by small steps as before and as now: tries, questions to the ground, time, and how far apart the places are. `-again` sets the truck down in 60 places twice, asking the ground anew each time and keeping its last answer: the same to the bit, with the time of both; and in each place after standing in two other ones, the same to the bit too |
| `tyres-bend` | On trial. [Tyres that bend](plans/bending-tyres.md): the setting, the same bits once they are off again, standing across a slope and given back there, a bend |
| `bending-` before any name | The same part with them, on today's wheels without effect, such as `bending-axles-weights` for tipping |
| `axles-` before any name | The same part on solid axles, such as `axles-drive` |
| `pair-` before any name | The same part with the rear axles as a pair, such as `pair-weights` |
| `tracks` | Ruts along the routes: depth, rolling in them, none on gravel, none of another place in the picture, saved and damaged files, a new game; with pictures |
| `ruts-` before any name | The same part with these ruts, such as `ruts-axles-route1` |
| `steps` | The same drives with steps of different length; with the same length and slow pictures they end the same. And a truck that is put down between two steps of one picture falls and is not thrown up (20 times) |
| `resume` | Frames, processor, graphics, steps and resolution before leaving and after coming back, with real saves. Press Home and return while it runs |
| `resumed` | After `resume` was ended in the background: is everything as it was when the app was left? |
| `phone` | The benchmark drive: mud and four routes, without saves, about 12 minutes |
| `play20` | One job after the other with real saves, here 20 minutes; a summary every minute |
| `levels` | Eight ways to draw (three levels; 65, 75 and 85 %; 75 % with FSR; 85 % with 4 samples) at three places, by turns, three rounds, and a picture of each. Without the clock of the graphics chip its milliseconds say little |
| `track` | The Forest Track once by itself. With settings given at the start it says what one trial costs |
| `blind` | The Forest Track driven by hand for three minutes; the script of the phone chooses the resolution and tells nobody |
| `memory` | [What the world holds](performance.md#limits-for-each-kind), by kind, on both maps, two rounds each: limits, growth, squares that stay. About 10 minutes |
| `land-file` | The heights of the large map from their file are the land worked out, to the bit; the picture of both maps is the same with one core and with all; how long each takes. Writes `land-usual.bytes`, to compare a phone with a computer |
| `terrain` | A trial, not a check: the large map as Unity's Terrain, [figures](plans/map-cells.md#unitys-terrain-measured) |
| `built` | Only in a real build: a release holds nothing on trial, starts and drives with everything chosen; a development build has all of it. With `tools/run-build.sh`, see below |
| `session` | Whether everything a session on a phone needs works: settings given at the start, a kept resolution, heat asked as seldom as Android wants it. Checked |

`resume`, `phone`, `play` and `save-cost` print `meter` lines: frame times with their spread, processor and graphics, cost of a
physics step and of all steps in a frame, garbage, memory, and the frames with a save.

Join the driving parts (`drive`, `winch`, `real`, `route1` to `route4`, `job1` to `job8`, `spill`) with commas; all others run alone. A name that does not fit, or a run that checks nothing, fails. Without `OFFROAD_PARTS`, everything runs. The first run in a new checkout also imports the
project and can need more than 3.5 GB of memory; later runs need about 2 GB each.

`OffroadMenu.PlayTestScene` creates the scene again, so `TestTrack.unity` shows as changed afterwards. Discard that with
`git restore Assets/Offroad/Scenes/TestTrack.unity`.

### Known problems

- **Any** error in Unity prints a `DRIVECHECK FAIL script error` line, also one from Unity's connection to a phone. If
  the line `DRIVECHECK PASSED` came first, read the error before blaming the game.
- Do not copy the `Library` folder to another checkout. "Create Test Scene" then saved a `TrackLook.asset` without its
  script, and the game stopped at start. A clean checkout works.
- A test may hold a file or change the test's own `Time` values. Never run two parts in one checkout at once.
- `DriveCheck` counts on four routes and eight jobs.
- Figures are rounded: the empty truck tips at 40 or 41 degrees from run to run, both at 0.85 g.

### The same driving as before

After a change that must not touch the driving, run the part `vehicle` before and after it. It writes `vehicle-values.txt` and
`vehicle-trace.txt` into the folder of the test. The trace holds place, speed, loads and forces every 100 of 4000 physics steps as
bits, and a checksum over all steps. Two files that are equal mean the same driving, step for step.

The trace of the truck before phase 1.2 is [kept](results/2026-12-29-computer-vehicle-trace.txt). It is only valid for the same
Unity version, processor type and map; on another machine record a new one before the change.

### The same scene and session as before

After a change of the code that builds the scene or connects its parts, run `scene` and `save-session` before and after it, and compare the
files in the folder of the test:

| File | Equal means |
|---|---|
| `scene-list.txt` | The same objects in the same order, with the same shapes, colliders, materials and ground. Numbers are bits |
| `scene-parts.txt` | The parts of the game are connected as before |
| `session.txt` | Each step told, saved and changed the same, and the saved file is the same. Only how far a route was driven is compared to the centimetre: it comes from the smoothed place in the picture |

The files are valid for the same machine only, like the trace above.

## Before a change is finished

1. Physics tests, always.
2. Driving tests for the parts you touched; all of them before a tag.
3. On a phone, for anything that changes the picture, the buttons or the speed ([performance.md](performance.md)).
4. By hand on a phone: the list below.

Write "pass" only for a test that ran.

## On an emulator

For what the game does, not for how fast it is: pictures, times and heat of an emulator say nothing about a phone. The same
development APK runs there, because Android's images for computers translate ARM code. Make a virtual phone of its own, so
that nobody's changes.

- About 6 GB of memory, so not next to Unity. Newer Android versions always take 4 GB, whatever `-memory` says.
- Android's one-time hint about full screen takes the focus and pauses the game: `adb shell settings put secure
  immersive_mode_confirmations confirmed`
- Unity brings its own `adb`. If another version runs, each stops the other and the connection breaks; use the one from
  Unity.
- **An Android build in Unity ends every other `adb` on the computer,** at its start, and once more at its end: a test on a phone at the same time loses its
  connection. Give the build a process space and a port of its own: `ANDROID_ADB_SERVER_PORT=5039 unshare -c -p -f --mount-proc --kill-child <Unity> ...`

```bash
adb shell am start -n com.offroad.prototype/com.unity3d.player.UnityPlayerGameActivity -e offroad save-stand
```

## On a phone

[tools/phone-check.sh](../tools/phone-check.sh) runs the parts and keeps the results outside the repository. It works with one
phone or emulator and never uninstalls. Everything but `backup` stops unless there is a backup **of this very device from
today**, with every file unchanged; `install` and `migrate` also stop when somebody has played since. If Android refuses an
update, stop there: uninstalling would delete the player's progress.

| Step | Command | About |
|---|---|---|
| 1 | `tools/phone-check.sh backup` | 1 min. Saved progress, old values and the installed app |
| 2 | `tools/phone-check.sh install <development APK>` | 1 min |
| 3 | `tools/phone-check.sh restore` | 15 min |
| 4 | `tools/phone-check.sh life`, then `kill 10` | 10 min. Unlock the phone once when asked |
| 5 | `tools/phone-check.sh run save-cost`, then `run timing` | 4 min |
| 6 | `tools/phone-check.sh bench 3` | 50 min, with breaks to cool down |
| 7 | `tools/phone-check.sh play 20` | 25 min |
| 8 | `tools/phone-check.sh same`, then `migrate` | 2 min. Progress untouched, then the first real start |

### A build for the computer

`-executeMethod Offroad.EditorTools.DesktopBuild.All -buildTarget Linux64` builds a development build, a release, a release with the tests in it and a development build again, writes down what each holds, and looks for trial content in the
finished files. `tools/run-build.sh Build/desktop/release-tests/offroad built <folder>` then runs one part in it, on a screen nobody sees and with a home of its own, so no settings or saves of yours are touched. It needs sway with Xwayland.
After a change of the rain or of the amount of rain on the large map: **Offroad > Write the heights of the large map**. The headless tests say when that was forgotten.

### Points that are not a number

One such point on the picture becomes a white ball, because the glow spreads it. Two causes were found so far, both at edges:

- **Read beside a triangle** (30 December): with MSAA a value is worked out in the middle of a point that the triangle covers only in part. Cure: `centroid` on what may not run away.
- **Asked for in a branch** (31 December): `ddx` and `ddy` compare with the point beside. In a branch that each point takes for itself, the point beside may hold what was left from before. The mud did so with the ground around it.
  **The compiler moves such a line into the branch when its result is needed only there,** wherever it is written. So the result has to be used before the branch as well: see `Steps` in `TrialGround.hlsl`.

What is left from before changes with every edit, so such a fault comes and goes, and a picture without it proves little: two tries to look at it made it vanish. `glints` therefore reads the code Unity makes of our shaders
for OpenGL. Three shaders are left out, each with its reason in `BranchCheck`.

### The session for picture and heat

What [the plan](plans/picture-and-heat.md#the-next-session-on-the-phone) asks for, so that it can begin within ten minutes. **Not tried on a phone.** `tools/phone-check-test.sh` runs all of it against a stand-in for `adb` and a phone; that shows
that the script does what it says, not that a phone answers.

| Step | Command | About |
|---|---|---|
| 1 | `tools/phone-check.sh ready` | 10 s. Only looks: heat, battery, light, what is wrong with the conditions, and whether the phone tells the clock of its graphics chip |
| 2 | `tools/phone-check.sh session <development APK> <release check APK>` | 5 min. `ready`, `backup`, both apps. The release check stands beside the game |
| 3 | `tools/phone-check.sh levels` | 10 min. Work of each way in million cycles for one picture |
| 4 | `tools/phone-check.sh blind` | 15 min. Four drives by hand; asks after each pair, says at the end what was right |
| 5 | `SCALE=0.75 tools/phone-check.sh turns 2` | 25 min. Nothing on trial, each trial alone, all of them |
| 6 | `tools/phone-check.sh unplugged 20`, pull out the cable when it says so, then `collect` | 25 min. A loop on the phone writes heat, clock, battery and memory every 5 s; it needs no cable and no Wi-Fi |
| 7 | `tools/phone-check.sh memory`, then `grow 60` | 5 min, then an hour that somebody drives and stands |

**After step 6 every [limit](performance.md#targets) gets an answer:** `collect` ends with `tools/phone_verdict.py`, which says kept, broken or not measured, and why. Not measured is never a pass: heat, growth of memory and the last five
minutes need 20 minutes that were watched, heat without the cable. It reads any recorded drive again without a phone: `tools/phone_verdict.py <drive>.log <drive>.watch`, with `--class mid` or `entry` for other phones. Tested by
`python3 tools/phone_verdict_test.py`, also that its limits are those of the table.

**Settings go with the start,** never with what the player has chosen: `SET="NewTyres=2,Rain=1"` by the names in `Options.cs`, `SET=usual` when nothing is said, `SET=own` for the player's. `SCALE=0.75` keeps the resolution. Nothing of it is stored on the phone, and every
run says both in its first lines. On a computer the same two are called `OFFROAD_SETTINGS` and `OFFROAD_SCALE`. For `blind` with the slider for steering `SET=SteerBySlider=1`, with the wheel `SteerBySlider=2`.

Over Wi-Fi the script works too, with the same backup: the phone is known by its own number, not by its address. Pairing is done by hand, in Android's developer options under "Wireless debugging".

### The first run on a phone

28 December 2026, Galaxy S23 Ultra, Android 17, development build of commit `9652f46`, quality as the game sets it: scale
0.85, edge smoothing 2x, shadows to 45 m. Test code drove; nobody touched the buttons.

| Checked | Result |
|---|---|
| Start and loading | Ready in 3.5 s |
| Driving, steering, braking, mud, ruts, logs, rocks, hills, tilt table, turning circle | 17 of 17 pass |
| Winch | 5 of 5 pass |
| Job 1, cargo breaking and spilling | 5 of 5 pass |
| Four routes at normal speed, 12 minutes | 4 of 4 pass, 60 frames a second ([figures](performance.md)) |
| Start screen, setup, map, routes, jobs, loading | Drawn; the pictures were looked at |
| Leaving with Home and coming back, twice | The same game goes on |
| Release check app | Starts and draws; does not react to the test command |
| Crashes and errors | None |

The figures are the same as on a computer. Jobs 2 to 8 were not run on the phone.

## With a mouse

A click made up inside the game would skip the way a real one takes. So the test build for the computer runs on a screen nobody sees, and the clicks come from outside.
It cannot reach the screen you sit at. Needs `sway`, `Xwayland`, `grim` and Python.

```bash
tools/mouse-check.sh <folder for log and pictures> [test build]
```

The first click goes to the same button without cargo and has to work. Without it, a click that never arrives would look like a pass; that is how the first version of
this test was caught. The test build is made with `-executeMethod Offroad.EditorTools.DesktopBuild.Development -buildTarget Linux64`. Script and test part are on the branch
`perf/memory-by-category`, not in `main`.

## By hand on a phone

About ten minutes. Install the development APK and note phone, Android version and commit.

Last done on 28 December 2026 by the owner: Galaxy S23 Ultra, Android 17, commit `9652f46`. All ten passed.

| | Do | Expect |
|---|---|---|
| 1 | Start the game | Loading screen, then the truck, in about 5 s on a fast phone |
| 2 | Drive straight, brake, reverse | Smooth, stays level, no jumps in the picture |
| 3 | Hold throttle **and** steer, then let go of only one | Both work together; letting go of one does not stop the other |
| 4 | Drag the view with a third finger while driving | The view turns, the truck keeps driving |
| 5 | Into the deep mud with rear drive only, until stuck | Ruts stay, wheels dig in, mud flies |
| 6 | Hook the winch, reel in | A cable to a tree or post, and it pulls the truck out |
| 7 | Take job 1, load, drive, unload | Cargo on the truck, dots on the map, pay at the end |
| 8 | Open and close the map and the setup panel | Readable, all buttons in reach, the game goes on after |
| 9 | Look at far trees, mud edges, shadows, rock | No flicker, holes or sudden changes |
| 10 | Switch to another app and back, then close and start again | No crash; money and setup are still there |

Then look for crashes: `adb logcat -d -b crash`.

## Still missing

- Touch buttons, map and panels
- Unity Test Framework tests. Version 1.6.0 of the framework is already there through URP

## Test code in a build

`DevTools` holds the self-driving tests. Its assembly has the condition `UNITY_EDITOR || DEVELOPMENT_BUILD`, so Unity
leaves it out of a release. The physics tests check that nobody weakens this. To look into a finished app:

```bash
unzip -p <app.apk> assets/bin/Data/Managed/Metadata/global-metadata.dat | strings | grep -cE "DriveCheck|CheckMode"
```

A release check gives 0, a development build more. In an `.aab`, the path starts with `base/`.

## Automatic tests

GitHub runs [tests.yml](../.github/workflows/tests.yml) for every pull request and every push to `main`. It takes about a
minute and is free for a public repository.

| Check | What |
|---|---|
| Physics and assembly tests | The same `dotnet run` as above |
| Repository check, `tools/check_repository.py` | Every asset has its `.meta` file and an id of its own; links in documents work; no builds, keys, tokens or files over 10 MB |

The summary page of a run shows how many passed and names what failed.

**Safety.** The workflow may only read the repository and gets no secrets, so code from a fork cannot do harm with it. It
must stay on `pull_request`, never `pull_request_target`. The two ready-made actions, both from GitHub, are fixed to a
commit. There is no package cache, because the tests use no packages.

**Not covered:** everything that needs Unity, so compiling Runtime, the driving tests and Android builds. Run those
yourself. They could follow with [GameCI](https://game.ci), but need a Unity licence as a secret, large downloads and
a stand-in for the graphics chip, and must not run for pull requests from forks.
