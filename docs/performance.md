# Performance

What has been measured, how to measure it again, and the limits to work towards. Add new runs to
[results](results); never replace old ones.

## Targets

**Targets, not results.** The frame rates were set by the owner on 28 December 2026, together with "the simulation is the same on every phone". The other
limits are **proposed** and follow from them. Measured so far: one phone, the Galaxy S23 Ultra. The other columns are corrected as soon as such a
phone was measured.

| | Flagship: S23 Ultra, 12 GB | Mid-range, 6 to 8 GB | Entry, 4 GB |
|---|---|---|---|
| Frame rate | 60 | 30 or better, steady | 30, open whether it can be reached |
| Frame time | 16.7 ms | 33.3 ms | 33.3 ms |
| Graphics chip, average | 13 ms | 26 ms | 26 ms |
| Main thread, average | 10 ms | 20 ms | 22 ms |
| Of it one physics step, at most two in a frame at 60 and four at 30 | 1.2 ms | 2.5 ms | 3 ms |
| Worst frame while driving | 50 ms | 66 ms | 66 ms |
| Memory as Android counts it, at most | 1,400 MB | 1,000 MB | 800 MB |
| Memory altogether (PSS), at most | 1,800 MB | 1,200 MB | 900 MB |
| Growth from the 5th to the 20th minute | 30 MB | 30 MB | 30 MB |
| Heat after 20 minutes, unplugged | Status 1 at most | Status 1 at most | Status 1 at most |
| Last five minutes against the first | 10 % slower at most | 10 % | 10 % |
| Ready to play after start | 5 s | 10 s | 15 s |

How the times are shared between the parts of the game: [budgets](roadmap.md#12-budgets-on-phones), proposed.

On the S23 Ultra, parts of the mud, ridge, forest, canyon and sand are above the 13 ms graphics limit today.

### Why 700 MB is no longer the limit for memory

700 MB was a guess, a little above what the game used on the day it was written. Android has real limits, from two sides (read on 29 December 2026):

| RAM of the phone | [Google Play](https://developer.android.com/topic/performance/vitals) calls a game's memory bad from | In the background | [Android 17](https://source.android.com/docs/core/perf/memory-limiter) ends a visible app at (example values, a maker may change them) |
|---|---|---|---|
| 4 GB | 2.25 GB | 2.00 GB | 2 GB |
| 6 GB | 2.75 GB | 2.50 GB | 4 GB |
| 8 GB | 3.50 GB | 2.75 GB | 5 GB |
| 12 GB | 4.00 GB | 3.20 GB | 8 GB |
| 16 GB | 5.00 GB | 3.50 GB | 10 GB |

- From 15 February 2027 a game above Google's line can be shown less in the store.
- Both count [memory without a file behind it, and what of it was swapped out](https://developer.android.com/games/optimize/memory-overview?hl=en). Program files and memory that belongs to the graphics chip alone do not
  count. PSS, which we measured so far, counts more. `tools/phone-check.sh memory` shows both.
- **Our proposal stays at about 35 % of Google's line,** because memory has a price long before a limit: loading time, heat, other apps being thrown out, and
  our own app being ended when the player answers a call.
- **More room is not a reason to fill it.** What a workstream may use is shared out in the [roadmap](roadmap.md#12-budgets-on-phones), and growth while driving is a
  fault at any size.

## How the picture is set up

From the code and settings, 28 December 2026.

**Quality levels.** Unity's six levels exist, but all use one pipeline (`Settings/Pipeline.asset`): 4x edge smoothing,
full resolution, soft shadows to 70 m in two steps, HDR. Android starts on "Medium", which differs from the others only
in small things such as vSync. The real phone settings come from the scripts below.

| On phones | What it does | Where |
|---|---|---|
| Resolution that adapts | Starts at 85 %. Every 3 s: when more than 8 % of the frames were late it goes down 10 points, to 65 % at least; after 20 calm seconds it tries one step up, and waits longer each time that fails | `PhoneQuality` |
| Less smoothing, shorter shadows | 2x edge smoothing, shadows to 45 m | `PictureLevel`, set by `PhoneQuality` |
| Three levels, development builds only | Saving: 75 to 55 %, shadows to 35 m. Usual: as above. Fine: 100 to 75 %, 4x smoothing, shadows to 60 m. Not measured yet | `PictureLevel` |
| Simpler mud | Further than 27 m, only every fourth point is drawn; back to all points within 24 m. No shadows from mud | `MudField` |
| First drawing | Everything is drawn once behind a loading screen | `WarmUp` |
| Several fingers | Buttons work while other fingers drive | `Pad` |

| On phones and computers | What it does | Where |
|---|---|---|
| Tree LOD | Three steps by size on screen: full tree, simpler needles, needles without trunk. On a phone the simpler tree starts at about 50 m, on a computer at about twice that. Trees never disappear completely | `Scenery.Forest` |
| Rock on the hills | Its six texture reads happen only where rock shows | `OffroadGround.shader` |

## What a build holds

**Measured on a computer, 31 December 2026,** with builds for Linux from the same project (`DesktopBuild.All`). An Android build packs textures another way and was not made, so what this saves on a phone is **not known**.

| Build | Size on disk | Things packed | Data files | What is on trial |
|---|---|---|---|---|
| Release, before | 133.2 MB | 52.9 MB in 1,381 files | the same files as the development build | About 23 MB, of it the truck 21.4, ground 1.4, the rest 0.2 |
| **Release, now** | **110.1 MB** | **29.8 MB in 1,256 files** | 30.0 MB | **Nothing** but the names of scripts |
| Development build, now | 239.9 MB | 53.9 MB in 1,388 files | 54.2 MB | All of it, with 1.1 MB for the heights of the large map |

- The biggest things left in a release: textures of the ground 14.8 MB, URP 6.0, interface 4.9, Unity's own start picture 2.7.
- `DesktopBuild` looks for four names of trial content in the finished files and fails when a release has one, or a development build has none. [How it is left out](architecture-decisions.md#53-what-is-on-trial-is-packed-through-the-scene-of-a-development-build-not-through-resources).

## Known bottlenecks

- **Measured:** needles, the number of pixels, the land and edge smoothing cost the graphics chip most. Without the limit of 60 it is the graphics chip that sets the speed.
- **Measured, and a correction:** its milliseconds do not say how full it is. The phone lowers its clock until the work just fits
  ([clock and load](#how-full-the-graphics-chip-really-is)).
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
end. On Ridge Ledge somebody left the game for 20 s and came back; the pause, and the main thread time of the ten seconds
after it, which still counts the pause, are not in the table. The game then drew at a lower resolution for about 30 s without
need; the 50 ms frame came as it went back up.

Do not read the difference from the run before as progress: that one started with a warmer phone and an older mud.

### Phase 1.4

Code `37d92ae`, 29 December 2026, one run so far, plugged in, battery 90 %, started cool (surface 31.4 °C). Automatic brightness, like the run before as far as known.

| Place | Frames a second | Worst frame, ms | Graphics chip, ms (28 December) | Main thread, ms (28 December) |
|---|---|---|---|---|
| Mud | 60 | 33 | 13.3 (13.9) | 8.9 (9.5) |
| Ridge Ledge | 60 | 17 | 12.3 (12.3) | 7.9 (8.2) |
| Forest Track | 60 | 33 | 12.4 (12.7) | 7.9 (7.9) |
| Rock Canyon | 60 | 17 | 12.6 (11.9) | 8.4 (8.1) |
| Sand Pit Climb | 60 | 33 | 12.2 (12.2) | 8.0 (7.7) |
| **Whole drive** | **60** | **33** | **12.4 (12.3)** | **8.1 (8.0)** |

**No slower than phase 0.3,** with saving, data and the parts taken apart in between. 22 of 69 lines are above the 13 ms limit for the graphics chip. Ready 3.7 s after
the start, thermal status 0 all the way. Memory 638 MB at the start, 657 MB at the end of the drive, 676 MB a little later.

**Longer driving:** 8 minutes of jobs at a surface of 39 °C, warmer than above ([lines](results/2026-12-29-galaxy-s23-ultra-phase-1.4.txt)): 60 frames a second in seven of the minutes, 56 in the third,
where the graphics chip took 14.9 ms on average. The 20 minutes that were planned did not come about.

**What each part of the picture costs,** in the forest ([lines](results/2026-12-29-galaxy-s23-ultra-picture-cost.txt)): trees beyond 80 m 1.8 ms, edge smoothing 1.6 ms, land 0.6 ms, needles 0.3 ms, of
13.1 ms.

**The physics on a phone, measured for the first time while driving:** a step takes 0.94 ms on average, 1.34 ms at the 95th of 100, 10.9 ms at worst.
**Where a step spends it,** measured on a computer on 31 December 2026: a tenth is our own calculation, half is Unity's physics, the rest mostly rays and asking for the ground. On the routes a step takes 10 % less now and in mud half, to the bit the same
drive. Not measured on a phone. [Part by part](plans/step-cost.md).

### The seven branches of sprint 01 together

29 December 2026, one run, charging, surface 36.5 °C at the start, so 5 °C warmer than the run above ([lines](results/2026-12-29-galaxy-s23-ultra-seven-branches.txt)). Old interface, with the engine sound.

| Place | Frames a second | Worst frame, ms | Graphics chip, ms (phase 1.4) | Main thread, ms (phase 1.4) |
|---|---|---|---|---|
| Mud | 60 | 33 | 13.6 (13.3) | 10.2 (8.9) |
| Ridge Ledge | 60 | 17 | 12.7 (12.3) | 9.1 (7.9) |
| Forest Track | 60 | 33 | 12.8 (12.4) | 9.3 (7.9) |
| Rock Canyon | 60 | 17 | 12.8 (12.6) | 9.6 (8.4) |
| Sand Pit Climb | not measured: our own limit of 600 s ended the run there | | | |

**The main thread takes 1.2 to 1.4 ms more than in phase 1.4,** everywhere. **Explained: a difference in measuring.** The drive of phase 1.4 switched off the part that also
drew the old buttons, the new one does not. Measured alike on a virtual phone ([lines](results/2026-12-29-emulator-main-thread-by-interface.txt)), main thread in ms, median and mean:

| On screen | `main` before | All branches together |
|---|---|---|
| Old buttons | 8.56, 9.31 | 8.80, 9.50 |
| Nothing | 7.54, 7.90 | 7.62, 7.98 |
| New interface | - | **8.03, 8.64** |

So the branches cost 0.1 to 0.2 ms, the old buttons about 1.0 to 1.5, and the new interface 0.4 to 0.7. The older figures of the phone left the buttons out. **Not repeated on a phone.**


**New interface** (3 s each, about 60 frames a second everywhere): garbage standing, in pause and with no interface 1.18 KB a frame on average; driving with the new display 3.0 and 6.9 KB, with the old interface
8.7 KB. The part above 1.18 comes in bursts from the driving display. Its own time on the main thread was not measured.

### Test app 18, with new truck, forest and tyres

30 December 2026, `f00a211`, development build, charging, surface 38 to 41 °C ([lines](results/2026-12-30-galaxy-s23-ultra-app-18.txt)). Both drives used the settings
on the phone: **new truck, new forest and new tyres on.** The drives of 29 December had them off, so the difference is not one of the app alone, and which part costs how much is not measured.

| | 29 December, all off | App 18, all three on |
|---|---|---|
| Mud and routes, resolution adapts | 60 a second, mostly at 85 % | **56 on average, 42 to 60, mostly at 65 %, the lowest** |
| Graphics chip / main thread there | 12.7 / 9.3 ms | 16.1 / 10.8 ms |
| Jobs for 10 minutes, resolution stuck at 85 % (a fault after "New game", solved since) | 60, once 56 (8 minutes) | **51 on average, 39 to 60 by the minute, 17 % of the pictures late** |
| Graphics chip / main thread there | 12 to 15 / 8 to 9 ms | 18.2 / 11.8 ms |
| Memory altogether (PSS) | 684 MB | 844 MB, level for 10 minutes |

### Test app 19 on the same phone, two hours later

The resolution now moves during ten minutes of jobs, between 65 and 85 %; before it stayed at 85 % after "New game". **60 pictures a second on average (58.7 to 60 by the minute), 0.7 % late, GPU 14.2 ms, main thread
10.5 ms.** This is not a measure of the changes: Android ran the graphics chip at 401 to 615 MHz, with app 18 at 295. It shows what the same picture does when the phone allows more, and what that costs: 43.5 °C at the
surface and heat level 2 after ten minutes, 40.7 °C and level 1 before. What the corrected light on the ground costs is therefore still open
([log](results/2026-12-30-galaxy-s23-ultra-app-19.txt)).

- **The 60 of the target is missed** with the three trials on. The graphics chip sets the speed: it stood at 295 MHz of 719 and was 90 to 93 % busy; the phone gave no more, with thermal status 0 and 1.
- One physics step: 0.96 ms on average, within its budget. The game kept real time. The scripted drive is the same to the bit (`568420cd`).
- The new driving display adds no garbage and about 70 draw calls while driving; its time was not measured.
- One long picture in the drive over the routes, 133 ms. Saving causes none of its own above 33 ms.
- **Not measured:** the same drives with the three off in this app, the sound's cost, unplugged, longer than 11 minutes, the end of the Sand Pit Climb.

### Test app 25, the state of main on 1 January 2027

Galaxy S23 Ultra, development build of `c5b4789`, plugged in, thermal status 0, skin up to 39.6 degrees, one drive of about six minutes each ([all lines](results/2027-01-01-galaxy-s23-ultra-app-25.txt)).
The two drives differ in map, road and settings, so their difference is not the cost of one thing.

| | As a new player has it, usual map | This player's settings: FINE, trials on, large map |
|---|---|---|
| Pictures a second, all / weakest minute | 59.8 / 59.2 | 53.0 / 46.9, falling from minute to minute |
| Late pictures | 0.33 % | 13.2 % |
| Graphics time, mean | 12.4 ms | 16.9 ms |
| Main thread, mean | 8.7 ms | 12.5 ms |
| A physics step, mean | 0.90 ms | 1.16 ms |
| Worst picture | 66.6 ms | 66.7 ms |
| Memory as Android counts it, at most | 396 MB | 394 MB |
| Share of the time the graphics chip worked | 73 to 87 % after the first minute | 91 to 95 % |

- **The phone held the graphics chip back:** it allowed 615 MHz at the start, 348 after one minute and 295 from the fourth or fifth on, though it was not warm. On 30 December the same phone gave 542 MHz on average
  on the large map, at 41 to 44 degrees, and app 23 kept 60 there. Why it allows less now is not known; a setting of the phone is possible.
- **With the player's settings the picture was already at its lowest resolution** for FINE, 0.75, from the second minute on. The game had nothing left to give.
- **Worked out:** about 3.8 million cycles a picture in the first drive, about 5.5 in the second. At 295 MHz there are 4.9 for 60 pictures a second.
- **Not measured:** the same settings at a higher clock, unplugged, 20 minutes, what each trial costs.

### The new look, drawn in another order

30 December 2026, on a computer only (Intel UHD 730, 1600 x 738, MSAA with 2 samples, without glow), test `order`: ms a picture. In each run the mean of the three fastest of nine rounds by turns;
here the mean of three runs with nothing else of ours beside them.

| | Field | Forest road | Ridge | Forest | Canyon |
|---|---|---|---|---|---|
| Ground first (before) | 18.3 | 19.0 | 15.0 | 15.8 | 14.8 |
| **Its depth first, its colour last (chosen)** | **17.1** | **17.4** | **14.7** | **15.8** | **14.8** |
| Difference in the three runs | -5 to -7 % | -8 to -9 % | -1 to -2 % | -2 to +2 % | 0 % |

- **The picture is the same.** At most 0.0016 % of the points differ by more than 2 of 255; with the same order drawn twice it is up to 0.0014 %.
- **The ground last, without its depth first, is not enough:** the hills no longer hide the trees behind them. With today's look that cost 15 to 17 % more in the forest.
- **Near trees before far ones gained nothing** and was taken out again.
- **What the parts cost on this computer:** the new truck 0.6 to 1.2 ms, everything else up to 0.6 ms each. Today's trees cost up to 2 ms more than the new ones.
- Today's look was not changed.

**On the phone the gain is not proven.** Galaxy S23 Ultra, app 21, the same evening ([all lines](results/2026-12-30-galaxy-s23-ultra-app-21.txt)):

| | |
|---|---|
| The picture | The same: at most 0.0002 % of the points differ |
| Test `order`, ground first to chosen way, middle of nine rounds | Field -3 %, forest road -4 %, ridge +3 %, forest +1 %, canyon +9 %. Android moved the clock between 220 and 615 MHz meanwhile, so these differences say nothing |
| The first six minutes of the same deliveries, app 19 to app 21 | 59.7 to 59.8 pictures a second; graphics time 14.0 to 13.9 ms, at a clock that was 5 % lower on average |

It is not slower in play, and may do about 5 % less work, but work and clock hang together, so that is no proof either. It stays on trial. To know, both ways have to be drawn at one fixed clock, or by turns for much longer.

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

## How full the graphics chip really is

29 December 2026, Galaxy S23 Ultra, development build, plugged in, truck standing, thermal status 0
([all lines](results/2026-12-29-galaxy-s23-ultra-graphics-clock.txt)). **This corrects what we wrote before.**

| | Measured |
|---|---|
| Time for a picture, as Unity gives it | 13.1 ms of 16.7 |
| Clock of the chip meanwhile | **295 MHz of 719** |
| Share of the time it works at that clock | 78 % |
| Highest clock the phone allowed after a minute | 348 MHz, though it was not warm |
| Work for one picture | **3.8 million cycles** |

- **The phone saves power:** when a picture needs less, it lowers the clock, and the milliseconds stay about the same. So 13 ms looked like "full" and was not.
- **What is left at the clock it allows now:** 3.8 of 5.8 million cycles are used, so about a third is free. Whether the phone would allow more for longer was not tried.
- **How we compare from now on:** in cycles, and only between runs at about the same clock. Our older tables in milliseconds without a limit of 60 stay useful; those
  with the limit do not show savings.
- **Budgets** of the [roadmap](roadmap.md) in milliseconds need the clock beside them. A weaker phone has less to give at any clock; none was measured.

## Ways to a cheaper picture

29 December 2026, Galaxy S23 Ultra, a trial that is never merged, each way alone from the same camera place, twice
([all lines](results/2026-12-29-galaxy-s23-ultra-picture-savings.txt)). In cycles of the graphics chip against today: 85 % of the resolution, MSAA with 2 samples.

| Way | Ridge | Forest | The picture, by eye |
|---|---|---|---|
| **Resolution 65 %, same edge smoothing** | **-19 %** | **-21 %** | A little softer; hard to see at the size of a phone |
| FSR at 65 %, same edge smoothing | -4 % | -2 % | Ground sharper, a little noisy |
| No edge smoothing | -12 % | -10 % | Steps at branches and ridges |
| FXAA | -1 % | +1 % | Soft edges |
| SMAA, low | 0 % | +3 % | Good edges, needles less so |
| TAA | +12 % | +25 % | Smooth; ground loses detail |
| STP from 60 % | +30 % | +58 % | The best edges. **19 ms a frame on the ridge: misses 60** |
| STP from 75 % | +69 % | +99 % | **22 to 25 ms a frame: misses 60** |
| Needles with simpler light | -12 % | 0 % | Shadows of trees turn into solid shapes: **not usable like this** |
| Trees beyond 80 m as pictures | -9 % | -6 % | Trees look thinner: **not good enough yet.** Processor 0.4 to 0.7 ms less |
| No trees beyond 80 m, only to compare | -8 % | -6 % | - |

- **The number of pixels is what counts,** not the far trees: all of them together are 6 to 8 %.
- **Proposed next:** let the resolution that adapts start at 75 % instead of 85 %, compared by the owner's eye while driving; then look at the ground, which covers most of the picture.
- **Nothing was changed in the game.** Two runs of each way differ by less than 2 %. Clock 295 MHz on the ridge, 220 in the forest; where a way needed a higher clock, its
  cycles look a little dearer than they are.

**Crumbs of ruts, 31 December 2026 (compared on a computer).** The ground shader read two pictures for the crumbs at the edge of a rut for every pixel, in every build. Now it reads them only while ruts are switched on;
what that saves was not measured on a phone. Six pictures of 1600 x 720 against the shader before: with ruts, on earth and on sand, the same to the bit. Without ruts 6 and 12 of 1,152,000 pixels differ, by 1 or 2 of 255 steps:
rounding, not to be seen, but not the same to the bit. A branch for each pixel, with given derivatives, would also save the far ground while ruts are on; it changed up to 608 pixels, by up to 128 steps, and was taken out.

## What fills the memory

29 December 2026, **Galaxy S23 Ultra**, development build of phase 1.4 with the memory check, truck standing, picture 1968 x 918
([all lines](results/2026-12-29-galaxy-s23-ultra-memory.txt)).

| As Android sees it | MB | |
|---|---|---|
| **What Android counts against its limits** | **324** | Memory without a file behind it, and what was swapped out |
| Everything (PSS) | 676 | Of it 319 belong to the graphics chip, 58 to 62 are program code |

| As Unity sees it | MB | On a computer |
|---|---|---|
| The picture itself, 16 buffers | 47.5 | 51.2 |
| Models | 45.6: land 16.1, truck and things 10.3, rocks 9.4, mud 9.1, trees 0.7 | 39.9 |
| Textures | 24.0: land 7.4, the rest below 6 each | 23.6 |
| Shaders | 17.6 | 25.0 |
| Objects and their parts | 5.1 | 5.1 |
| Shadows | 4.0 | 4.0 |
| **Counted by Unity, altogether** | **292** | 261 |

- **By Android's count there is plenty of room:** 324 MB of 4,000 at which Google Play calls it bad, and of the 1,400 we propose.
- **Unity's part stays level:** 292 MB after each of four rounds. On a computer the same ([lines](results/2026-12-29-computer-memory.txt)).
- **Outside of Unity's count it grows,** 1.1 to 1.7 MB a minute, standing or driving, on both Unity versions, not on a computer. The cause is known: see below.
- **22 MB of the models are held a second time** so that scripts can read them. The mud needs it, because it changes. Whether the others do is to be checked before
  anything is switched off.
- **The content is small.** Textures and models take 70 MB; the vertical slice will multiply that. That is why the limits above come first.

**Heights of the land, 31 December 2026 (measured on a computer, `interface-trials`).** Each of the 270 pieces kept a second copy of its corners and squares for the tyres on trial, in every build: 5.2 MB and a list of
squares for each. Now a piece copies only its heights, 2.9 KB, and only when such a tyre comes there: 0 bytes in a release and with today's tyres, 0.8 MB if all were asked.

### Limits for each kind

**Proposed, and waiting for the owner's yes,** as a share of the [budget](roadmap.md#12-budgets-on-phones). The part `memory` drives all roads of both maps twice with everything on trial, stops at ten places in each round, and
shares out what the world holds among these kinds: pictures and shapes by their names, our own lists and arrays by going through them. It fails, and names the three largest things, when a kind is above its limit; when the second round holds over
2 % more than the first; and when squares of the large map that were left are still there.

MB, **measured in the editor on a computer, 31 December 2026**, the fullest of twenty stops. The editor counts most pictures about twice, and packs them another way than a phone, so the limits for the computer only notice what is new.
**On a phone nothing was measured yet.**

| Kind | Usual map | Large map | Limit, computer | Limit, flagship phone |
|---|---|---|---|---|
| Squares of ground | 16.2 | 1.8 | 25 | 25 |
| Heights, roads, picture of the map | 2.2 | 12.7 | 25 | 10 |
| Textures of the ground | 32.2 | 20.0 | 50 | 90 |
| Trees, rocks, plants | 44.2 | 15.8 | 65 | 120 |
| Places | 22.9 | 2.0 | 35 | 60 |
| Ruts and mud | 29.9 | 18.1 | 32 | 25 |
| Far picture | with the squares | 2.7 | 5 | 10 |
| Nobody knows | 1.2 | 1.0 | 3 | 5 |
| **The world, mean of ten stops, first and second round** | 148.0, 148.1 | 72.9, 73.6 | | 350 with 10 of room |

- **Heights and roads take less since the afternoon of that day** (before: 3.0 and 16.8), **ruts more from the start** (before: 28.7 and 13.5): the room for all pieces that may lie open, 4.2 MB, is there [as soon as ruts are switched on](plans/route-ruts.md#no-garbage-while-driving)
  and no longer grows while driving. On the usual map that kind is now close to its limit for the computer.
- **"Nobody knows" is there on purpose:** something new with a name the test has not heard of lands there and is soon too much.
- The new truck takes 46 MB in the editor, and the picture on the screen, the pages and the sky are counted but have no limit here: they are not part of the world.
- **The large map keeps to its share on a phone** for heights, roads and picture: about 7.4 of 10 MB (worked out: 5.8 for the picture; measured on a computer: 1.6 for heights and the index of roads, 5.8 before 31 December). The picture is still [not packed](technical-debt.md), D46.
- Kinds are only known in development builds. A release is watched as a whole, with `tools/phone-check.sh memory` and `grow`.

### Where the growth comes from

29 December 2026, Galaxy S23 Ultra, development build, 13 minutes of jobs without a break
([all lines](results/2026-12-29-galaxy-s23-ultra-memory-growth.txt)).

**The cause is a helper for developers, not the game.** In development builds Unity gives every part of the picture a name (`vkCmdBeginDebugUtilsLabelEXT`), so that tools can
show it. The phone's graphics driver keeps memory for those names and does not give it back.

| | Measured |
|---|---|
| What Android counts, minute 1 to 13 of driving | 355 to 377 MB, 1.7 MB a minute |
| Of it asked for by C and C++ code | 36 to 55 MB: nearly all of the growth |
| The same app standing still for 6 minutes | 320 to 329 MB, 1.6 MB a minute, **all of it** asked for by C and C++ code |
| Not given back within 7.5 minutes, recorded one by one | 10.9 MB, **9.2 of it for those names,** in even steps of 2.3 to 2.5 MB in 2 minutes |
| All other places together | 1.9, 1.6, 1.3, 1.7 MB: level |
| The function that asks for the names, in Unity's own library | In the development version, **not in the release version** |

- **Followed from this, not measured:** a release does not grow in this way. To be shown with a release on the phone.
- **It does not come from driving, mud, jobs or loading:** the truck stands and it grows as fast. It comes with every picture that is drawn.
- **Nothing is changed in the game.** The garbage collector has nothing to do with it, and calling it would only hide the growth.
- **What it means for tests:** long sessions with a development build show about 100 MB an hour that players never see. It is taken off, not ignored.
- Still open: 30 and 60 minutes, standing and driving, with a release.

## Physics after slow frames

29 December 2026, **on a computer** ([all lines](results/2026-12-29-computer-physics-timing.txt)). Nothing in the game was
changed. What a step costs on the S23 Ultra: [0.94 ms on average](#phase-14).

**Today:** steps of 10 ms, 1.67 of them in a frame at 60 frames a second, at most 2. One step costs 0.13 ms, the worst 0.47
ms.

| Limit for catching up | Most steps after a 400 ms stop | Their work | Speed of the game at 8 / 4 fps | A frame when steps cost 12 ms more |
|---|---|---|---|---|
| **0.333 s, today** | 33 | 4.2 ms | 100 / 100 % | 322 ms |
| 0.2 s | 20 | 2.6 ms | 100 / 79 % | 237 ms |
| 0.1 s | 10 | 1.3 ms | 82 / 40 % | 122 ms |
| 0.05 s | 5 | 0.6 ms | 41 / 20 % | 61 ms |

- **At 22 frames a second and above all limits behave the same.**
- **The limit and slow frames do not change the driving.** Suspension, traction, slip, engine, braking, hill, mud, winch and
  cargo: 19 values are the same to the third decimal with stops and a limit of 0.1 s as without.
- **Falling behind for good** needs steps dearer than the 10 ms they stand for, about 75 times the cost on this computer.
- **Coming back from another app** is not a problem: on the Galaxy S23 Ultra Unity gives the first frame 20 ms of game time
  and 2 steps, after 4 s and after 20 s away, and the truck moved 0.00 cm (**measured**,
  [lines](results/2026-12-29-galaxy-s23-ultra-resume.txt)).

**Steps of another length do change the driving:**

| | 5 ms | **10 ms, today** | 12.5 ms | 20 ms |
|---|---|---|---|---|
| 0 to 30 km/h on gravel, s | 6.12 | **6.22** | 6.28 | 6.42 |
| Most wheel slip on gravel, m/s | 2.28 | **2.26** | 2.16 | 1.99 |
| Way up 25 degrees in 5 s, m | 5.79 | **5.49** | 5.34 | 4.79 |
| Way through mud in 9 s, m | 36.6 | **36.4** | 36.2 | 35.9 |
| Mean winch pull, kN | 50.5 | **49.9** | 49.7 | 48.7 |
| Cargo whole after the logs, % | 91.7 | **85.0** | 83.1 | 77.1 |
| Spring travel, height, load at rest | same | **same** | same | same |

So a longer step is no way to save time. The step stays; the limit is a question for the owner, once a phone has shown what a
step costs.

## Resolution after coming back

**Cause, measured on the S23 Ultra:** `PhoneQuality` counts late frames in windows of 3 s. The time in another app ended the
window on the very first frame. When it had just begun, 2 late frames of 10 were 20 %, above the limit of 8 %, and the
resolution dropped: 2 of 2 times when Home was pressed at the start of a window, 0 of 2 times later in it. Going back up
takes 20 calm seconds. **Now** a new window starts 2 s after coming back. Checked on the
[emulator](results/2026-12-29-emulator-resume.txt): four pauses, one 0.2 s after a window began, and no drop. The same check
on the phone is open.

## Not measured yet

- What saving costs on a phone. On a computer, each 90 times ([lines](results/2026-12-29-computer-save-cost.txt)), in ms:

  | | Mean | Median | 95 % | Worst |
  |---|---|---|---|---|
  | Main thread, parked | 0.05 | 0.05 | 0.05 | 0.06 |
  | Main thread, driving | 0.04 | 0.04 | 0.05 | 0.13 |
  | Disk, other thread, parked | 0.32 | 0.31 | 0.35 | 1.04 |
  | Disk, other thread, driving | 0.31 | 0.30 | 0.38 | 0.59 |
  | Waiting on a pause, driving, 30 times | 0.32 | 0.31 | 0.36 | 0.46 |

  4 KB of memory each time, at most 8; no difference in frame time; two files of about 1.3 KB
- The field, on the phone
- The same run three times, as described below
- Garbage per frame, draw calls and triangles on a phone. In the editor it is about 115 KB a frame; on the
  emulator, with the built app, 2 to 5 KB (measured), so the editor itself makes most of it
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
