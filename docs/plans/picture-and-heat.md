# Sharp picture, quality levels and heat: a plan for T4, G1 and G2

**31 December 2026,** for workstreams G and C of the [roadmap](../roadmap.md#g-speed). **A plan. H1 and H2 are built since then, and not tried on a phone; nothing new is measured.** It ends with [the next session on a phone](#the-next-session-on-the-phone), minute by minute. Facts about URP were read in
the installed package 17.0.4 and in Unity's documentation for 6000.0 on that day; where a page is for another version, it says so. What was measured before stands in [performance](../performance.md#ways-to-a-cheaper-picture).

## The answer in short

- **No version of Unity brings a better way to scale up for Android today.** What newer versions add is for Windows and Apple. So the choice is between ways we have, and one of them won already: **fewer pixels, plainly scaled, with 2 samples at edges**.
- **Easing off can be built without a package:** a few lines ask Android how near the limit is. The package that does it for us can also **change the time step of the physics**, which must never happen here.
- **Three things about heat and speed are decided by nothing but a phone,** cool, unplugged and for 20 minutes. All long runs so far were at the charger.
- **A session of about three and a half hours answers them; the owner's hands are needed for about 35 minutes of it.** Five small preparations come first, or the time is wasted.

## T4: what there is

### In URP 17.0.4, installed

| Way | What the documentation or the code says | For us |
|---|---|---|
| **Render Scale with plain scaling** | [Only the world is scaled, the interface stays sharp](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/urp-reference/universalrp-asset). "Automatic" is plain (bilinear) unless whole numbers fit | **In use.** 65 % saves about 20 % of the work against 85 % (measured) |
| FSR 1.0 | Same page: sharpens, needs shader model 4.5, stays on at 100 % too. Strength can be set | At 65 % it eats most of what it saves: -2 to -4 % (measured). Not at 75 %, and not judged while driving |
| STP | [Needs compute shaders, not on OpenGL ES, switches temporal smoothing on](https://docs.unity.com/en-us/engine/6000.0/manual/cameras/urp/change-resolution-scale-urp/stp-upscaler) | **Out for the S23 Ultra:** 30 to 99 % more work (measured) |
| TAA | [Not together with MSAA, camera stacking or dynamic resolution](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/universal-render-pipeline/anti-aliasing); can smear | Out: 12 to 25 % more (measured) |
| MSAA | Same page: on phone chips cheaper than the other ways, as long as nothing else smooths and no own render passes are added | **In use,** 2 samples; 4 on the level FINE |
| Dynamic resolution of the hardware | [Android only with Vulkan, iOS only with Metal](https://docs.unity.com/en-us/engine/6000.0/manual/cameras/resolution-scale/dynamic-resolution/introduction). Buffers are not made anew, a part of them is used | To try, see below |

One page is ahead of what is installed: it names a third kind of cross-fade for steps of detail ("2x2 Stencil"); the code of 17.0.4 has two.

**Why hardware dynamic resolution is worth a look.** Today the game changes `renderScale`, by 10 points, up to every 3 seconds. Then the size of the picture buffers changes, and they have to be made anew. Whether one sees that as a hitch was **never measured**:
in the last long run single pictures took 66.7 ms in minutes in which the resolution had changed ([lines](../results/2026-12-30-galaxy-s23-ultra-app-23-large-map.txt)), which proves nothing yet. With the hardware's way the buffers stay, and smaller steps cost nothing. Against it: no OpenGL ES, and
memory stays that of the full size.

### What newer versions add

| Version | Adds | For Android |
|---|---|---|
| 6000.1 | [A coarser shading rate for parts of the picture](https://docs.unity3d.com/6000.1/Documentation/Manual/WhatsNewUnity61.html), an interface for own render passes | Needs Vulkan and a chip that can do it ([page for 6000.3](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/variable-rate-shading-introduction.html)). Could save work in the sky, in motion or behind panels. Work of our own; whether the S23 Ultra offers it to Unity is not known |
| 6000.3 | [The same five ways of scaling as today](https://docs.unity.com/en-us/engine/6000.3/manual/render-pipelines/universal-render-pipeline/urp-reference/universalrp-asset). [Adaptive Performance built in, cheaper glow, processing on the tile for XR devices](https://docs.unity.com/en-us/engine/6000.3/manual/whats-new/unity63) | The glow, perhaps. We measured [no difference in speed](unity-6.3.md#on-the-phone) otherwise |
| 6000.7 | [One list for all ways of scaling](https://discussions.unity.com/t/unity-6-7-lts-is-now-available/1743329), makers can add their own; reflections from the picture | By the [table for 7000.0](https://docs.unity3d.com/7000.0/Documentation/Manual/urp/upscaling/upscaling-introduction.html), DLSS and FSR 2 to 4 are for Windows, MetalFX for iOS 16 and later. For Android only STP and FSR 1 are left, as today |

**So T4 is no reason to upgrade.** Support is one ([T0](technology.md#t0-which-unity-version)). MetalFX is worth a look once there is an iPhone and a newer Unity.

### Proposed

1. **The usual level starts at 75 % instead of 85 %,** if the owner does not see it while driving. Saves about 10 % of the work (between the two measured points, assumed).
2. FSR at 75 % and weak sharpening gets one more chance, in the same comparison.
3. Hardware dynamic resolution as a trial on a computer first, then on the phone: longest picture at a change, both ways.
4. What is left has to come from drawing less in each point: the ground covers most of the picture. That is work for C and D.

## G1: quality levels that never change the driving

Three levels exist in development builds (`PictureLevel`); **what they cost was never measured.** The line on the settings page is hidden in releases.

| | SAVING | USUAL | FINE | May ever differ |
|---|---|---|---|---|
| Resolution, between | 55 and 75 % | 65 and 85 % | 75 and 100 % | Yes |
| Samples at edges | 2 | 2 | 4 | Yes |
| Shadows: reach, points | 35 m, 1024 | 45 m, 2048 | 60 m, 2048 | Yes |
| Detail in the distance | 1 | 1 | 1.4 | Yes |
| Size of textures | Same | Same | Same | Yes. Missing: it is what saves memory on phones with 4 to 6 GB |
| Density of grass, ferns, particles | Same | Same | Same | Yes, where wheels do not feel them |
| Pictures a second, 60 or 30 | 60 | 60 | 60 | Yes: [the owner](#for-the-owner-to-decide) |
| **100 steps a second, ground and its colliders, ruts, mud, water, tyres, loads, trees that stop a truck, where jobs are** | | | | **Never** |

**The test that holds it** is the part `quality`: the scripted drive on each of the three levels, and once with the picture changed every seventh frame through all eight ways of the session. Same checksum every time, and 100 steps a second. Nothing in `PictureLevel` touches the
simulation (from the code); the test is there for the day on which somebody adds a line.

**Which level a phone starts with:**

| Way | Judgement |
|---|---|
| 1. A list of phones | Always out of date |
| 2. By memory and name of the graphics chip | Good for the size of textures, a guess for speed |
| **3. USUAL for everybody; memory decides the textures; the resolution finds its place by itself, and what it found is remembered** | **Proposed.** Today it starts from the top each time |
| 4. A short measurement at the first start | Exact for a cool phone, wrong for a warm one |

## G2: easing off before the phone gets hot

**Today** `PhoneQuality` looks at late pictures only: more than 8 % late in 3 s, down by 10 points; 20 calm seconds, up again. A phone that gets hot is noticed when it has slowed down already. And a picture that comes in time is drawn as fine as possible, however much heat that makes.

### How to know

| Way | For | Against | Judgement |
|---|---|---|---|
| **1. Ask Android ourselves** | [`getThermalHeadroom`](https://developer.android.com/games/optimize/adpf/thermal), from Android 11: 1.0 is where strong throttling begins, and it looks some seconds ahead. There is a status with a message when it changes, too. No package, no new permission found on that page | At most one question in 10 s, or it answers "not a number". Some phones never answer. Some always say status 0. iOS needs a few lines of its own: [`thermalState`](https://developer.apple.com/documentation/foundation/processinfo/thermalstate-swift.enum) with four steps | **Proposed** |
| 2. Adaptive Performance 5.1.6 with its Android part, to read only | [Asks the same Android functions](https://docs.unity3d.com/Packages/com.unity.adaptiveperformance.google.android@5.1/manual/index.html), and tells Android how long our pictures take. Built into Unity from 6000.3 on | A package, or two. Nothing found for heat on iOS | Later, when Unity is upgraded and if telling Android helps |
| 3. The same, and let it change things | Little to write | **It does what this project forbids:** its physics part [changes `Time.fixedDeltaTime`](https://docs.unity3d.com/Packages/com.unity.adaptiveperformance@5.1/manual/samples-guide.html). It would also work against `PhoneQuality` | **No** |

**A trap to close beforehand.** `Pipeline.asset` has "Use Adaptive Performance" switched on, a value from Unity's template. It does nothing without the package (from the code of URP). On the day the package comes in, or with 6000.3, which
[adds the module by itself](unity-6.3.md#the-android-app), URP may start to change shadows and smoothing. It should be switched off in the same step.

### What to do with it

One place decides, `PhoneQuality`. A small part in Core without Unity (`Easing`) gets three things: headroom, status, share of late pictures. It gives back how far to go down. That can be tested with made-up afternoons in the sun.

| Step | When (to begin with; judgement, set after the session) | What changes |
|---|---|---|
| 0 | Below 0.75 for a minute | All that the level allows |
| 1 | From 0.85 | The upper end of the resolution comes down by 10 points, slowly, never in a bend with the cable tight |
| 2 | From 0.95, or status 2 | Resolution at the lower end, shorter shadows, less far detail |
| 3 | From 1.0, or status 3 | 30 pictures a second, if the owner agrees, with a word to the player |

**What was built** (steps 0 to 2, on trial, off by default):

- Down at once, up one step after 60 s below 0.75. Between 0.75 and 0.85 nothing changes. Counted are the headroom now and in 10 s, whichever is higher.
- **Step 3 does no more than step 2.** 30 pictures a second waits for [the owner](#for-the-owner-to-decide).
- Late pictures stay the business of `PhoneQuality`, as today; `Easing` lowers the upper end between which it moves. So `Easing` gets two things and not three.
- A phone whose first answer is 0 does not know its headroom, [says Android](https://developer.android.com/games/optimize/adpf/thermal), just as one that answers "not a number". Then only the status counts. The plan did not know that.
- Not built: waiting with a step until the cable is slack. `PhoneQuality` has never done so, and a step goes down by 10 points as after late pictures.

0.85 and 0.95 are the values at which [Android's page](https://developer.android.com/games/optimize/adpf/thermal) speaks of light and moderate throttling. The step from 60 to 30 changes nothing in the driving: there are 100 steps a second either way, up to four in a picture instead of two.
Going back up is slower than going down, as today.

**Tests:** without Unity: heat that comes and goes makes no flutter, no answer from the phone means today's behaviour, never below the lowest value. In Unity: the scripted drive with all steps by turns ends with `d65aef70`. On the phone: 20 minutes unplugged with and without.

## The next session on the phone

**For the S23 Ultra.** Nothing is installed or run without the owner's yes on that day. All values that count: [targets](../performance.md#targets).

### Before the owner comes

All of it is work without a phone. **Without these five the session is not worth its time.** All five are built, and tried against a stand-in for a phone only. [The commands, in their order](../testing.md#the-session-for-picture-and-heat).
Left open until the phone is there: whether it lets a loop go on without the cable, whether it answers for headroom, and whether the release check can be watched as the plan says.

| | What | Why |
|---|---|---|
| P1 | The clock and load of the graphics chip in `tools/phone-check.sh`, each second | Milliseconds alone say nothing: [the phone changes the clock](../performance.md#how-full-the-graphics-chip-really-is). Read by hand so far |
| P2 | Headroom, 0 and 10 s ahead, in the `meter` line, every 10 s | Decides whether G2 works on this phone at all |
| P3 | A part `levels`: stands at three places and draws eight pictures by turns, resolution fixed | Compares within seconds, at the same heat |
| P4 | Settings given with the start (`-e`), not taken from the phone. A blind pair 75 and 85 % for the owner's eye | Test app 23 ran with the player's own settings, FINE and all trials on, so it cannot be compared with older runs |
| P5 | Watching without a cable: a small loop on the phone that writes heat, clock, battery and memory into a file every 5 s; else `adb` over Wi-Fi | Unplugged is the case that counts. Which of the two works is tried on the first five minutes |

One development build with all of it, and the release check of the same commit. The release check has [an app ID of its own](../android-build.md), so it stands beside the game and touches no progress.

**Conditions:** thermal status 0, battery at 80 % or more, brightness fixed at half, room at 20 to 24 degrees and written down, no case, flight mode with Wi-Fi, other apps closed. Between runs wait until the surface is back within 1 degree of the start, at most 15 minutes.

### Part A: what costs what. At the cable, 70 minutes, hands for 25

| Minute | What | Settings | Gives | Owner |
|---|---|---|---|---|
| 0 to 8 | Backup, install both apps, first start, look at the values of the phone | - | A safe way back | Unlocks, agrees |
| 8 to 18 | `levels` at the field, Forest Track and Ridge Ledge. Eight pictures, 6 s each, three rounds by turns, and the way between | SAVING, USUAL, FINE; USUAL fixed at 65, 75 and 85 %; 75 % with FSR; 85 % with 4 samples | Cycles of each. **Values of the levels (G1), start at 75 % (T4)** | - |
| 18 to 30 | Four drives along Forest Track, 3 minutes each, by hand, 75 and 85 % in an order the owner does not know | USUAL, all trials off | **Whether one sees it.** Said right twice of two: visible | **Drives, 12 minutes** |
| 30 to 40 | Cooling. The owner looks at still pictures of FSR and the three levels side by side | - | The look of the levels | **Looks, 5 minutes** |
| 40 to 65 | Forest Track by itself, about 75 s each and a new start between them, two rounds: all trials off; only new truck; only new ground and forest; only tyres and axles; only ruts with soils; only daylight and rain; all on | USUAL, resolution fixed at 75 % | **What each trial costs,** for the order in which they go into the game | - |
| 65 to 70 | Resolution changed every 2 s for a minute, both ways if the hardware's way is built | USUAL | Hitch at a change | - |

### Part B: heat. Without a cable, 75 minutes, hands for 5

| Minute | What | Settings | Gives |
|---|---|---|---|
| 0 to 22 | `play20` on the usual map | USUAL, all trials off | **The 20 minutes that every plan waits for:** heat, battery, last five minutes against the first |
| 22 to 40 | Cable in for 2 minutes to read the file, then cooling | - | - |
| 40 to 62 | `play20` again | The set the owner wants to see in the game, at USUAL. If G2 is built: the same set with easing off | What the new things cost in heat, or what easing off gains |
| 62 to 75 | Read, compare, note | - | - |

If there is time for one run only, it is the first.

### Part C: memory of a release. At the cable, 70 minutes, hands for 5

The release check has no test parts, so nobody drives it by script. The owner starts a drive, stands on the field for 30 minutes, drives for 5, stands for 30 more. `dumpsys meminfo` once a minute.
**Gives:** whether [memory grows in a release](../performance.md#where-the-growth-comes-from) (D27). Passes when the last 20 minutes add less than 5 MB as Android counts it; the development build would add about 30.
It can run while the owner does something else, or in the evening.

### Only if there is time

In this order: the large map cold, there and back, 13 minutes; the list from [the forest's work](../results/2026-12-31-forest-cost-and-yard.md#to-be-measured-on-a-phone), points 2 to 5; the feel of the steering wheel by hand; the hot comparison with Unity 6000.3, which needs 90 minutes of its own.

### What each answer decides

| Answer | Then |
|---|---|
| 75 % is not seen | It becomes the start of USUAL |
| Status stays at 1 or lower for 20 minutes, unplugged, trials off | The base is sound; trials are added by cost |
| Status 2 or more | G2 comes before any new picture |
| Headroom answers "not a number" | G2 has only the status and late pictures on this phone |
| All on is more than 13 ms at the clock it holds after 20 minutes | The dearest trial waits, or gets cheaper first |
| The release does not grow | D27 is closed |

### A second phone

A mid-range phone with 6 to 8 GB and a Mali chip answers more than any further hour on the S23 Ultra: nothing is known about any other phone. There: part A without the owner's drives, then part B, at 30 pictures a second. About two and a half hours, no hands but for the start. Wanted besides: one with 4 GB.

## Steps, and who touches what

| | Step | Files | Waits for |
|---|---|---|---|
| **H1** | P1 to P5. **Built, not tried on a phone** | `tools/` (shared), `DevTools` | Nothing |
| **H2** | Test: same drive on every level, and with the picture changing all the way. **Built:** part `quality` | `DevTools` | Nothing |
| **H3** | `Easing` in Core with tests; asking Android; off by default. **Built, not tried on a phone.** Setting "Cooler phone", part `easing` | `Core`, `PhoneQuality` (G) | The values wait for the session |
| H4 | The session | - | **The owner, the phone** |
| H5 | Values of levels, start at 75 %, easing off switched on | `PictureLevel`, `PhoneQuality` | H4, a yes |
| H6 | Levels on the settings page of releases | `SettingsPage` (B) | H5, the new interface in releases |
| H7 | Sizes of textures by memory | C with G | H4, better on a phone with 4 to 6 GB |

## For the owner to decide

1. **When the session is, and whether a second phone can be had.** Borrowed for a day is enough. Without the first, nothing here goes further than H3.
2. **30 pictures a second when the phone gets hot?** *a) Never:* the picture gets softer, and at some point pictures come late, which looks worse. *b) By itself, with a word:* steady and cooler. *c) Only as a choice in the settings,* for those who
   want a cool phone and a full battery. **Recommended:** c at once, b as the last step before Android throttles.
3. **75 or 85 %:** by the blind drive. **Recommended:** 75 if it is not seen.
4. **Do players get the three levels, or only "automatic"?** *Automatic* asks nothing and explains nothing. *Three levels* let someone choose sharpness against battery. **Recommended:** automatic as the usual choice, and the three below it.
5. **Adaptive Performance:** not needed now. **Recommended:** decide it again with the Unity upgrade.

## Pages that could not be read

Apple's own text on `thermalState` came as a title only; the four steps are from its search result. The [support page](https://unity.com/releases/unity-6/support) names no end for 6000.7. What Snapdragon or Mali offer for scaling up outside of Unity was not looked for.
