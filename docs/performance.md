# Performance

What has been measured, how to measure it again, and the limits to work towards. Add new runs to
[results](results); never replace old ones.

## Targets

**Targets, not results.** The frame rates were set by the owner on 28 December 2026; the other limits are proposed and
follow from them. Fast phones are measured on the Galaxy S23 Ultra. No mid-range phone has been measured yet. Slow phones
get a target once real ones are measured.

| | Fast (Galaxy S23 Ultra) | Mid-range (about 6 GB) |
|---|---|---|
| Frame rate | 60 | 30 or better, steady |
| Frame time | 16.7 ms | 33.3 ms |
| Graphics chip, average | 13 ms | 26 ms |
| Main thread, average | 10 ms | 20 ms |
| Worst frame while driving | 50 ms | 66 ms |
| Memory (PSS) | 700 MB | 700 MB |
| Ready to play after start | 5 s | 10 s |

On the S23 Ultra, parts of the mud, ridge, forest, canyon and sand are above the 13 ms graphics limit today.

## How the picture is set up

From the code and settings, 28 December 2026.

**Quality levels.** Unity's six levels exist, but all use one pipeline (`Settings/Pipeline.asset`): 4x edge smoothing,
full resolution, soft shadows to 70 m in two steps, HDR. Android starts on "Medium", which differs from the others only
in small things such as vSync. The real phone settings come from the scripts below.

| On phones | What it does | Where |
|---|---|---|
| Resolution that adapts | Starts at 85 %. Every 3 s: when more than 8 % of the frames were late it goes down 10 points, to 65 % at least; after 20 calm seconds it tries one step up, and waits longer each time that fails | `PhoneQuality` |
| Less smoothing, shorter shadows | 2x edge smoothing, shadows to 45 m | `PhoneQuality` |
| Simpler mud | Further than 27 m, only every fourth point is drawn; back to all points within 24 m. No shadows from mud | `MudField` |
| First drawing | Everything is drawn once behind a loading screen | `WarmUp` |
| Several fingers | Buttons work while other fingers drive | `Pad` |

| On phones and computers | What it does | Where |
|---|---|---|
| Tree LOD | Three steps by size on screen: full tree, simpler needles, needles without trunk. On a phone the simpler tree starts at about 50 m, on a computer at about twice that. Trees never disappear completely | `Scenery.Forest` |
| Rock on the hills | Its six texture reads happen only where rock shows | `OffroadGround.shader` |

## Known bottlenecks

- **Measured:** the graphics chip limits the speed. Needles, the number of pixels, the land and edge smoothing cost most.
- **From the code:** no LOD for rocks and hills, no occlusion culling, IMGUI garbage, mud sent again 10 times a second,
  long physics catch-up. See [technical-debt.md](technical-debt.md).
- **Assumed:** weaker phones will be limited by the graphics chip too. No other phone was measured.

## Measured on a phone

One phone only: Galaxy S23 Ultra, Android 17, Adreno 740, Vulkan, 2316x1080, on 28 December 2026.

### Before the phone fixes (`audit-baseline`, with test code added)

The phone was already warm, thermal status 1, surface about 40 °C.

- Forest, limited to 60: 53 to 60 frames a second in 10-second averages, graphics chip 13.3 to 17.5 ms, main
  thread 7 to 9 ms, memory about 695 MB.
- One spot in the forest without a limit: about 24.9 ms a frame, graphics chip 23 ms, main thread 9.7 ms, render
  thread 4.9 ms.

Leaving out one thing at a time at that spot:

| Left out | ms a frame |
|---|---|
| Nothing | 24.9 |
| Fir needles | 16.7 |
| 30 % of the resolution (drawn at 70 %) | 16.8 |
| The land | 17.1 |
| Edge smoothing (MSAA) | 18.6 |
| Trees beyond 80 m | 20.0 |
| Shadows | 20.7 |
| Colour grading | 22.1 |
| HDR | 24.9 |

### With the phone fixes

The same spot took 16.6 ms. A drive over the mud and the routes, limited to 60
([all lines](results/2026-12-28-galaxy-s23-ultra.txt)):

| Place | Frames a second | Graphics chip, ms | Main thread, ms |
|---|---|---|---|
| Mud | 56-60, worst frame 100 ms | 16.5-16.8 | 8.6-10.8 |
| Ridge Ledge | 60 | 10.6-15.1 | 7.1-9.9 |
| Forest Track | 60 | 11.6-15.9 | 7.8-9.1 |
| Rock Canyon | 60 | 12.0-15.3 | 8.1-10.0 |
| Sand Pit Climb, first part only | 60 | 11.7-14.7 | 7.9-9.0 |

Ready 4.1 s after the start. The surface stayed at 40 to 41 °C. Memory was about 640 to 690 MB. The mud was made
cheaper after this run; a later check gave 60 there, but its lines were not kept.

The limit of 60 hides how much is left over. Compare graphics chip and main thread times, not only frame rates.

### Built with Unity's own Android tools

Commit `9652f46`, 28 December 2026, one run, plugged in, battery 93 %, started cool
([all lines](results/2026-12-28-galaxy-s23-ultra-official-tools.txt)):

| Place | Frames a second | Worst frame, ms | Graphics chip, ms | Main thread, ms |
|---|---|---|---|---|
| Mud | 60 | 17 | 13.3-14.8 | 8.9-10.4 |
| Ridge Ledge | 60 | 50 | 10.7-13.8 | 6.6-9.7 |
| Forest Track | 60 | 17 | 11.7-13.5 | 7.4-8.8 |
| Rock Canyon | 60 | 17 | 10.3-13.4 | 6.6-9.5 |
| Sand Pit Climb, all of it | 60 | 17 | 11.4-13.3 | 6.4-9.1 |

Ready 3.5 s after the start. Thermal status 0 all the way, surface 37.0 to 37.6 °C. Memory 607 MB at the start, 694 MB at the
end. On Ridge Ledge somebody left the game for 20 s and came back; the pause, and the main thread
time of the ten seconds after it, which still counts the pause, are not in the table. The game then drew at a lower resolution
for about 30 s without need; the 50 ms frame came as it went back up.

Do not read the difference from the run before as progress: that one started with a warmer phone and an older mud.

## Measured on a computer

Views at 2316x1080 in the editor, **before** the phone fixes, so without simpler far trees:

| View | Draw calls | Triangles |
|---|---|---|
| Field at the start | 1,560 | 1.28 million |
| Ridge | 1,082 | 0.80 million |
| Forest | 801 | 0.57 million |
| Canyon | 701 | 0.58 million |
| Sand | 448 | 0.37 million |

The game's own `FixedUpdate` code took 0.17 to 0.18 ms a frame. This says little about a phone.

## Not measured yet

- The field, on the phone
- The same run three times, as described below
- Garbage per frame, physics time, draw calls and triangles on a phone
- Battery use, and heat with the phone unplugged or over 20 minutes
- Any other phone

## How to measure

### Every run

1. Build a **development** build from a committed state ([android-build.md](android-build.md)).
2. Note phone, Android version, commit, battery, room temperature, and whether it is plugged in.
3. Start cool: thermal status 0, battery at 50 % or more, fixed brightness, other apps closed.
4. Run each scenario three times, letting the phone cool in between, and compare the middle run.
5. Look into anything more than 10 % worse.
6. Save the lines in `docs/results/<date>-<phone>.txt` and add a row above.

### Scenarios

| Scenario | How | Length |
|---|---|---|
| Mud, Ridge, Forest, Canyon, Sand | Self-driving test, one run in that order | 13 minutes |
| General driving | By hand: job 1, then job 4, with map and setup panel opened once | 10 minutes |
| Heat and long session | Self-driving test twice in a row, unplugged | 26 minutes |
| Worst case | `cost` test, standing in the forest | 1 minute |

The recorded run stopped on the sand. Wait for the line `phone PASSED`.

```bash
adb logcat -c
adb shell am force-stop com.offroad.prototype
adb shell am start -n com.offroad.prototype/com.unity3d.player.UnityPlayerGameActivity -e offroad phone
adb logcat -s Unity | grep DRIVECHECK
```

For the `cost` test, replace `phone` with `cost`.

### Figures and tools

| Figure | Tool | Recorded so far |
|---|---|---|
| Frames a second, 95 % and worst frame | Self-driving test | Yes |
| Processor (main thread) and graphics chip time | Self-driving test | Yes |
| Memory | `adb shell dumpsys meminfo com.offroad.prototype`, "TOTAL PSS", at start and end | Yes |
| Heat | `adb shell dumpsys thermalservice`, `SKIN` and `mStatus`, every 30 s | Yes |
| Battery | `adb shell dumpsys battery` before and after, unplugged (`adb` over Wi-Fi) | No |
| Garbage per frame | Unity Profiler on a development build, "GC Allocated In Frame" | No |
| Physics | Profiler, `FixedUpdate.PhysicsFixedUpdate` and `TruckController.FixedUpdate` | No |
| Draw calls, triangles | Profiler, Rendering module | On a computer only |
| Long session | Speed and memory of the last 5 minutes against the first 5 | No |

Attach the Profiler in a run of its own: it slows the game down, so do not mix its frame times with the others.

Whether the truck's shader is drawn in batches is open. Look at it in the Frame Debugger.
