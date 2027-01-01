# Saved games

What is kept between two sessions, how it survives a crash, and how it comes back. The code: `Assets/Offroad/Saving` (files
and rules, without Unity), `Runtime/GameSave.cs` (when to save, and between file and game).

## What is saved

One file, `progress.save`, in the app's own folder (`Application.persistentDataPath`). Plain values as JSON, about 1 KB. No
Unity objects. Layout version 1:

| Part | Values |
|---|---|
| Player | Money, jobs done, best pay for each job |
| Vehicles, a list | ID, type, map, place and direction; for each wheel its depth in the ground and how its tyre is stretched; to compare only: mass and the load on each wheel |
| - switches | All-wheel drive, differential lock, parking brake, gears |
| - setup | Preset, wheel travel, springs, damping up and down, anti-roll bar, tyre pressure, practice logs |
| - parts | IDs of the parts fitted in the garage ([on trial](plans/truck-parts.md#the-garage-on-trial)). Empty, as in every older file: the truck of the factory |
| - winch | Hooked or not, foot of the tree, rock or post, place of the hook, length of cable; the trunks it lies against ([on trial](plans/winch-path.md)) |
| Driving | ID of the vehicle the player drives |
| Job | ID, vehicle, cargo on the bed or not, its condition, time, tows; how far it has slid and what is left of the lashings ([on trial](plans/loose-cargo.md)) |
| Route | ID, how far driven, finished or not |
| Trailer | Place, load, wheels, on the hook or not and how it pulls at it ([on trial](plans/trailer.md)). In this file, not one of its own: it and the truck have to be of one moment |
| The stuck truck | A second vehicle, `stuck-1`, once the player was told of it ([on trial](plans/recovery-and-progress.md#r4-the-stuck-truck-is-saved)). Switched off, it is taken out |
| Cargo on the trailer | Whether the cargo of the job lies on it and not on the truck ([on trial](plans/trailer-delivery.md)). Left somewhere, both stay there; the way to it is worked out anew |

**IDs never change.** Jobs, routes and vehicles are named by an ID in the code (`logs-depot`), never by their name on screen
or their place in a list. Trees, rocks and posts have no names; they never move, so the place of their foot tells them apart. The hook of the stuck
truck does move: its foot is written as the hook itself, which no tree or rock has.

### State, and what follows from it

| | Values | Why |
|---|---|---|
| **Saved** | Place, direction, wheel depth, stretch of the tyres, load, setup, switches, cable | Cannot be worked out again |
| **Worked out at the start** | Spring travel, wheel loads, mass, centre of mass, inertia, cable pull | Follows from the saved values and the ground of today |
| **Starts anew** | Speed, engine, gear in use, steering, wheel spin | Belongs to a moving truck; a restored one stands |

**Why the tyres.** On rocks the wheels of a standing truck push against each other. That depends on how it got there, not on
its weight. Without these values the truck shifted by up to 6 cm and 3 degrees after a start on the rocks (**measured**);
with them by 0.0 cm, also after ten starts in a row.

### Not saved, on purpose

- **Speed.** A truck saved while driving stands there after the start.
- **Ruts,** unless one of the two trials below is on. The wheels press their own hollow again, the track behind is smooth. They come with the [terrain
  phase](roadmap.md#d-terrain-and-environment), in files of their own for each map.
- **Spilled cargo.** The pieces on the ground are for show: they cannot be picked up, and disappear after 90 s anyway. What
  counts is saved: the job is over, the cargo is gone and nothing is paid.
- **Half a loading or unloading.** It takes 4 s and starts again. Cargo that was half loaded was never on the job; cargo that
  was half unloaded is all still there.
- **The pay slip** on screen. The money is saved.

**Ruts along the routes,** on trial and off: when they are on, they are kept in a second file, `ruts.save`, with the same protection. They are no part of the progress, and a truck stands
safely with older ruts or none. [Why and when](plans/route-ruts.md#how-it-works).

**Ruts in the mud,** on trial and off (Settings, Place, "Ruts in mud"): `mud.save`, and `mud-large-map.save` for the large map, in the same way. Switched off, nothing of it is read or written and
the progress is the same to the byte. [The ways compared](architecture-decisions.md#50-ruts-are-kept-in-a-file-beside-the-progress-copied-in-the-frame-and-packed-outside-it).

**The large map,** [on trial](plans/large-map-play.md), has files of its own beside these: `progress-large-map.save` and `ruts-large-map.save`, with the same layout and version. The usual map
keeps its old names, so nothing about its files changes. A save that is damaged or cut off on one map cannot touch the other. Money is therefore separate too; whether there shall be one purse for all maps is
the owner's to decide.

## How it comes back

`GameSave.Start` runs after every other part has started and **before the first physics step**:

1. Find the newest whole file ([below](#files)). Without one, take over the values of version 0.1.
2. Bring it to today's layout, one version at a time.
3. Put impossible values inside their limits and say so in the log. Progress is never invented.
4. Money, jobs, best results.
5. An empty bed; then springs, tyre pressure and practice logs; then the job with its cargo, which sets mass and balance.
6. The stuck truck, on trial, where it stood: the winch may be hooked to it. Its balance is checked last.
   The truck where it stood. Wheels are at most as deep as the ground there allows today. Then the springs are measured from
   the ground.
7. The winch, if its anchor is still there and this cable can hold over this distance.
8. The tyres hold as they did. For a truck saved while moving there are no values; then they are worked out from weight,
   slope and cable.
9. **The balance is checked** ([below](#when-truck-or-ground-have-changed)). Only a truck that would stay still is left as it is.
10. Switches, then the route on the map.

### How exactly

Parked in 26 places and ways: empty and with 4.6 t, hanging on the cable at 35 degrees, lying on its side and its roof, and hung
up on a rock. Each time the truck was watched for
3 s without a restart and for 3 s after one (**measured** on a computer, [lines](results/2026-12-29-computer-restore-accuracy.txt)):

| Largest difference in any physics step | By itself | After a restart |
|---|---|---|
| Place | 0.308 mm | 0.009 mm |
| Direction | 0.0795 degrees | 0.0006 degrees |
| Jolt | 0.0095 g | 0.0011 g |
| Load on a wheel, of about 15 000 to 40 000 N | 353 N | 13 N |
| Cable pull at 35 degrees, of 73 370 N | 2.0 N | 0.5 N |

Before the first step, place and direction differ by nothing that can be seen in the numbers. A place is a 32-bit number, exact
to 0.002 mm near the middle of the map and 0.03 mm at its edge; smaller differences would not show. So "0.000 mm" means "less
than that", not "perfect". Money, job, route, switches, weight and balance were the same every time.

### When truck or ground have changed

A later version may bring other springs, another weight, other ground or a new rock. The old values then no longer fit
together, and the truck would jump: without the check by up to 14 g, or it rolled away down the hill (**measured**). So the game
adds up weight, springs, tyres and cable **before the first physics step**:

| What it finds | What it does |
|---|---|
| Everything holds, less than 0.05 g is left over | Leaves the truck exactly as it was |
| Only the tyre values do not fit, or are missing | Works them out from weight and slope |
| Springs and weight do not fit | Sets the truck down at the same place, on the ground of today, in balance. No drop |
| The same, on trial, on [tyres that give way](plans/tyre-contact.md): a file from today's tyres stands too high, also where a cable would hold it as it is | Lets it down from where it stood, at most 10 cm, and hooks the cable again with the same length. Where that gives no balance, as in the line above. [Why](results/2027-01-02-computer-jockey-and-saves.md#saved-games-from-todays-tyres) |
| The truck lies on its side or roof, leaning more than 60 degrees | Leaves it there. A restart is no free recovery |
| A rock carries part of the truck | Leaves it there when mass and the load on every wheel are what they were |
| The truck was in the air when it was saved | Stands on its wheels below. Its speed is not saved, so it would only drop |
| Something is there now, a rock or a wall | Tries 4, 8 and 12 m behind, in front and beside |
| No such place either | The start of the map |
| Off the map | The start of the map |
| The winch's anchor is gone, or the truck had to be moved | Cable loose, parking brake on, the player is told |
| Another number of wheels | Depth and tyre values are dropped, the rest as above |
| Values that are no numbers or out of all limits | Repaired or dropped when reading |
| An unknown vehicle type | Money, results, job and route stay; today's truck stands at the start with the standard setup. The next save puts it in the place of the unknown one |
| An unknown job or route | Left out. Money and results stay |
| A file from a newer game | Not touched, nothing is saved |

On the cable up to 0.25 g may be left over: swinging a little is better than letting go of a truck on a cliff. The reason is
always in the log. Tested with 20 changes (`save-changed`): none starts with more than 0.33 g, and that one is a hill that
turned to ice. 18 of them stand still from the first step.

**What stays:** where the tyres cannot hold the truck, it slides, as it would in reality. On the 35 degree hill without its
winch post it slid 6 m to the foot of the hill at 2.4 m/s and hit the ground there with 4.9 g for one step. That needs a new
map without the post.

**A way to cheat that is left:** speed is not saved. Whoever ends the game while the truck runs away or is just tipping over,
at less than 60 degrees, finds it standing still on its wheels (**from the code**). A truck that already lies there gains
nothing. Closing this means saving the movement too, so that the truck goes on falling after a start. **For the owner to
decide before the merge.** The Recover button puts a truck on its wheels free of charge anyway.

## Files

| File | What |
|---|---|
| `progress.save` | The newest save |
| `progress.save.bak` | The one before |
| `progress.save.new` | Being written |
| `....damaged` | Kept for a bug report when a file was damaged |

The first line holds the save's **number**, its length and a checksum over both number and text. The number grows by one with
every save. It decides which file is newest; dates are not looked at.

**Writing:** the new file is written completely, sent to the disk, read back and checked. Then the backup is removed, the old
file becomes the backup and the new one takes its place. After each of these steps at least one whole save is there, from the
second step on always two.

**Reading** tells six cases apart:

| Case | What happens | Saving |
|---|---|---|
| No file | Values of version 0.1, or a new game | On |
| Whole | The highest number counts | On |
| Stopped while saving | A finished new file is moved to its place; half a one is ignored | On |
| Damaged | The other file is used, the damaged one kept, the player told | On |
| **Out of reach:** held, no permission, no storage | Nothing is written or moved. A new try every 3 s, then the progress comes back | **Off** until then |
| **From a newer game** | Nothing is written or moved, the player is told | **Off** |

**One writer.** All reasons to save in one frame make one save. The values are collected on the main thread after the physics
steps of that frame and turned into text; only the text goes to another thread. That thread takes the newest text once the
disk is free, so an older state cannot land on a newer one. The same text is not written twice.

## When it saves

| Moment | Waits for the disk? |
|---|---|
| A job is taken, loaded, delivered, lost or given up; the truck is put back on its wheels | No |
| The setup panel is closed | No |
| The cargo lost more than 5 % since the last save | No |
| Every 30 s, if something changed | No |
| Another window covers the game (`OnApplicationFocus`) | No |
| **The app is left** (`OnApplicationPause`) or closed (`OnApplicationQuit`) | **Yes** |

Android may end an app in the background without another word, and [Unity does not
promise](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/monobehaviour/onapplicationquit)
`OnApplicationQuit` on phones. So the pause is the moment that counts, and the game does not rely on a call at the end. After
a crash, at most the last 30 s are lost, never a paid job.

## Money and cargo

Money, the job and the best result are in the same file, written at once. So a restart sees either all of a delivery or none
of it, and nothing is paid twice. The tests restart each of the eight jobs at 260 moments and compare the pay.

## Changing the layout

- **Needed before the truck is built:** the fitted parts. `SaveFile.Newest` looks for the newest whole save without moving a file; `GameSave` reads it properly later, as always.
- **A new value:** add a field. Older files leave it at the value written in the code. No new version.
- **A changed meaning:** raise `SaveData.Newest`, add a step to `SaveUpgrade.Run`, and a test with a real old file.
- **Never** reuse an ID or change the first line of the file.

| Later | Where it goes |
|---|---|
| Several trucks | More entries in `Vehicles` |
| Which parts the player owns | With money for them, once that is decided. What is fitted is there already, on trial |
| Fuel | `FuelUsed` of a vehicle, on trial: litres burned, 0 is a full tank; with a tank that weighs it is read before the truck is put down ([plan](plans/engine-stall.md#fuel-tank)) |
| Damage | Fields of a vehicle |
| Several maps | A file for each, [on trial](plans/large-map-play.md); its ID is also in `Map` of a vehicle |
| Ruts and other changes to the world | A `SaveFile` of its own for each map, with the same safety |

None of this is built.

## Limits

- After a crash the last 30 s at most are lost, and always the speed and the ruts.
- A phone that loses power may lose the last save if its file system kept the renaming back. The one before is there.
- The checksum finds damage. It does not stop anyone from cheating.
- An older game that opens a file with new fields drops them. Android does not install an older version over a newer one.
- There is no copy online.
