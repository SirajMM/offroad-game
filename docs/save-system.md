# Saved games

What is kept between two sessions, how it survives a crash, and how it comes back. The code: `Assets/Offroad/Saving` (files
and rules, without Unity), `Runtime/GameSave.cs` (when to save, and between file and game).

## What is saved

One file, `progress.save`, in the app's own folder (`Application.persistentDataPath`). Plain values as JSON, about 1 KB. No
Unity objects. Layout version 1:

| Part | Values |
|---|---|
| Player | Money, jobs done, best pay for each job |
| Vehicles, a list | ID, type, map, place and direction; for each wheel its depth in the ground and how its tyre is stretched |
| - switches | All-wheel drive, differential lock, parking brake, gears |
| - setup | Preset, wheel travel, springs, damping up and down, anti-roll bar, tyre pressure, practice logs |
| - winch | Hooked or not, foot of the tree, rock or post, place of the hook, length of cable |
| Driving | ID of the vehicle the player drives |
| Job | ID, vehicle, cargo on the bed or not, its condition, time, tows |
| Route | ID, how far driven, finished or not |

**IDs never change.** Jobs, routes and vehicles are named by an ID in the code (`logs-depot`), never by their name on screen
or their place in a list. Trees, rocks and posts have no names; they never move, so the place of their foot tells them apart.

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
- **Ruts.** The wheels press their own hollow again, the track behind is smooth. They come with the [terrain
  phase](roadmap.md#4-terrain), in files of their own for each map.
- **Spilled cargo.** The pieces on the ground are for show: they cannot be picked up, and disappear after 90 s anyway. What
  counts is saved: the job is over, the cargo is gone and nothing is paid.
- **Half a loading or unloading.** It takes 4 s and starts again. Cargo that was half loaded was never on the job; cargo that
  was half unloaded is all still there.
- **The pay slip** on screen. The money is saved.

## How it comes back

`GameSave.Start` runs after every other part has started and **before the first physics step**:

1. Find the newest whole file ([below](#files)). Without one, take over the values of version 0.1.
2. Bring it to today's layout, one version at a time.
3. Put impossible values inside their limits and say so in the log. Progress is never invented.
4. Money, jobs, best results.
5. An empty bed; then springs, tyre pressure and practice logs; then the job with its cargo, which sets mass and balance.
6. The truck where it stood. Wheels are at most as deep as the ground there allows today; if it is firmer now, the truck
   stands higher by as much. Then the springs are measured from the ground.
7. The winch, if its anchor is still there and this cable can hold over this distance.
8. The tyres hold as they did. For a truck saved while moving there are no values; then they are worked out from weight,
   slope and cable.
9. Switches, then the route on the map.

**When it does not fit.** Under the ground, inside a hill, a wheel inside a rock, other wheels than before: the truck is set
down from above at the same place, as with the Recover button. Off the map: it stands at the start. A winch that cannot be
hooked again stays loose; the parking brake is put on and the player is told. The reason is always in the log.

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

- **A new value:** add a field. Older files leave it at the value written in the code. No new version.
- **A changed meaning:** raise `SaveData.Newest`, add a step to `SaveUpgrade.Run`, and a test with a real old file.
- **Never** reuse an ID or change the first line of the file.

| Later | Where it goes |
|---|---|
| Several trucks, a garage | More entries in `Vehicles` |
| Upgrades, fuel, damage | Fields of a vehicle |
| Several maps | `Map` of a vehicle |
| Ruts and other changes to the world | A `SaveFile` of its own for each map, with the same safety |

None of this is built.

## Limits

- A phone that loses power may lose the last save if its file system kept the renaming back. The one before is there.
- The checksum finds damage. It does not stop anyone from cheating.
- An older game that opens a file with new fields drops them. Android does not install an older version over a newer one.
- There is no copy online.
