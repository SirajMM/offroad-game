# Performance

What has been measured, how to measure it again, and the limits to work towards. Add new runs to
[results](results); never replace old ones.

## Budget

These are **proposed** limits. Change them once a mid-range phone has been measured.

| | High (Galaxy S23 Ultra) | Middle (6-8 GB, 2-3 years old) |
|---|---|---|
| Frame rate | 60 | 30 or better, steady |
| Frame time | 16.7 ms | 33.3 ms |
| Graphics chip, average | 13 ms | 26 ms |
| Main thread, average | 10 ms | 20 ms |
| Worst frame while driving | 50 ms | 66 ms |
| Memory (PSS) | 700 MB | 700 MB |
| Ready to play after start | 5 s | 10 s |

On the S23 Ultra, parts of the mud, ridge, forest, canyon and sand are above the 13 ms graphics limit today.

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

- The whole Sand Pit Climb, and the field, on the phone
- Garbage per frame, physics time, draw calls and triangles on a phone
- Battery use, and heat with the phone unplugged or over 20 minutes
- Any other phone

## How to measure

### Every run

1. Build a **development** build from a tagged or committed state ([android-build.md](android-build.md)).
2. Note the phone, Android version, commit, battery, room temperature, and whether it is plugged in.
3. Start cool: thermal status 0, battery at 50 % or more, fixed brightness, other apps closed.
4. Run the self-driving test three times, letting the phone cool in between.
5. Compare the middle one of the three. Look into anything more than 10 % worse.
6. Save the lines in `docs/results/<date>-<phone>.txt` and add a row above.

### The self-driving test

Development builds only. It drives the mud, then Ridge Ledge, Forest Track, Rock Canyon and Sand Pit Climb at normal
speed. Allow 13 minutes, and check that the last line says `PASSED`.

```bash
adb logcat -c
adb shell am force-stop com.offroad.prototype
adb shell am start -n com.offroad.prototype/com.unity3d.player.UnityPlayerGameActivity -e offroad phone
adb logcat -s Unity | grep DRIVECHECK
```

With `-e offroad cost` instead, the truck stands in the forest and one thing at a time is left out, as in the table
above.

### Other figures

| Figure | Tool |
|---|---|
| Memory | `adb shell dumpsys meminfo com.offroad.prototype`, the "TOTAL PSS" line |
| Heat | `adb shell dumpsys thermalservice`, the `SKIN` sensor and `mStatus` |
| Garbage, physics, draw calls, triangles | Unity Profiler connected to a development build |
| One frame in detail | Unity Frame Debugger |

Whether the truck's shader is drawn in batches is open: Unity's own check gave two different answers. Look at it in
the Frame Debugger.
