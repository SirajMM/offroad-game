# Technologies to try out

**Proposal of 29 December 2026.** Part of the [roadmap](../roadmap.md#7-modern-technology-to-try-out). Nothing here is chosen, unless it says so.
How a choice is made: [technology rules](../../.claude/rules/technology.md). Each finished trial becomes a decision in
[architecture-decisions](../architecture-decisions.md).

**Where the facts come from.** *Docs* = Unity's documentation, read on 29 December 2026, linked. *Installed* = found in Unity 6000.0.85f2 or
its package list on that day. Unity's pages partly describe newer versions than ours; where that matters, it says so.

**How a trial works:** a `trial/...` branch, one question, the same scene for every way, figures from a phone where speed is the
question, a written result. The branch is never merged.

## T0. Which Unity version

**First, because everything else builds on it.** Unity supports 6.0 "through October 2026" and 6.3 "until December 2027"
([support page](https://unity.com/releases/unity-6/support)). 6.7 LTS is [out as well](https://unity.com/releases/unity-6); the end of its
support was not found. The project uses 6.0.

| Way | For | Against |
|---|---|---|
| Stay on 6000.0 | Everything is tested on it | No more corrections, unless on an Enterprise or Industry plan |
| **6000.3 LTS** (to try first) | Supported for another year. Has world-space UI Toolkit and Mesh LOD (since [6.2](https://docs.unity3d.com/6000.2/Documentation/Manual/WhatsNewUnity62.html)) and own materials in UI Toolkit ([6.3](https://docs.unity.com/en-us/engine/6000.3/manual/whats-new/unity63)) | The old way of drawing in URP [is removed](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity63). Our project does not use it and has no render passes of its own (from the settings) |
| 6000.7 LTS | Newest | Not looked at yet; youngest, so more surprises |

**Tried on 29 December 2026:** [result](unity-6.3.md). The comparison on a phone is begun, not finished. **An upgrade needs the owner's yes.**

## T1. Buttons, menus and driving display

Today IMGUI, which Unity advises against for players. [Unity's comparison](https://docs.unity.com/en-us/engine/6000.0/manual/uitoolkits/ui-system-compare)
recommends uGUI for games and names UI Toolkit as the alternative, strong for overlays on many screen sizes. The page partly describes a
newer version.

| | uGUI | UI Toolkit |
|---|---|---|
| In the project | Yes, 2.0.0, through URP (installed) | Built in |
| Animation with Timeline | Yes (docs) | No (docs) |
| Styles in one place, data binding | By hand | Yes (docs, installed) |
| Own materials, for example for a dial | Yes (docs) | Only from 6.3 |

**First half of the trial, done on 29 December 2026 on a computer:** the same driving display and list of eight jobs, drawn three times
([all lines](../results/2026-12-29-computer-interface-ways.txt), branch `trial/interface`). What each adds to an empty frame, two runs each on 6000.0; 6000.3 gives
the same picture:

| | Main thread, ms: driving / list | Garbage a frame: driving / list | Draw calls: driving / list | Built the first time |
|---|---|---|---|---|
| IMGUI, today | 0.12 / 0.22 | **2.0 / 7.0 KB** | 38 / 58 | 1 ms |
| uGUI with TextMesh Pro | 0.09 / 0.06 | 0 | 4 / 2 | 52 ms |
| UI Toolkit | 0.13 / 0.12 | 0 | 5 / 1 | 74 ms |

- **IMGUI is out:** garbage in every frame, against our own rule, and ten times the draw calls.
- **Between the other two the speed does not decide.** Two runs of the same way differ by up to 0.1 ms, as much as the two differ from each other.
- **Both build their first page slowly,** in 50 to 90 ms on a computer. So pages are built while loading, not on the first press.
- [Unity's page for 6000.3](https://docs.unity.com/en-us/engine/6000.3/manual/uitoolkits/ui-system-compare) still recommends uGUI for games and calls it proven in production; UI Toolkit is
  the alternative, still changing often. There it can use own materials and stand in the world too. What it still lacks: Timeline and animation clips.

**Proposed: uGUI for everything.** It is what Unity recommends in both versions, it is in the project already, and it lets dials and changing screens be animated. The
price: colours, type and distances in one place, and text from right to left, are work of our own; UI Toolkit brings them along.

**Still open, before the choice is final:** the phone, four fingers at once, cut-outs of the screen, a tablet, large text.

## T2. Keys, touch and controllers

Old Input Manager today. Input System 1.20 is [released for 6000.0](https://docs.unity.com/en-us/engine/6000.0/manual/packages-list/packages-all/pack-safe/com-unity-inputsystem);
its manual calls the old one ["available for backward compatibility"](https://docs.unity3d.com/Packages/com.unity.inputsystem@1.20/manual/index.html).
**Trial:** together with T1: delay from finger to wheel, controllers, moving buttons. **Expected:** adopt, in the same step as the new interface.

## T3. Drawing many things

Forward rendering today, GPU Resident Drawer off (from the settings).
[It needs](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/gpu-resident-drawer.html) Forward+, compute shaders and mesh renderers, and does
not work on OpenGL ES. [Hiding what is covered](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/gpu-culling.html) builds on it.
**Trial:** the forest, with today's trees and with four times as many: draw calls, main and render thread, graphics chip. Our three shaders
have to support its instancing first. **Risk:** it saves processor time, and our bottleneck is the graphics chip.

**Learned on 29 December 2026:** all trees beyond 80 m together cost only 6 to 8 % of a picture today. A way to draw them cheaper cannot save more than that; it becomes
important when there are four times as many.

## T4. Sharp picture from fewer pixels

2x edge smoothing at 65 to 85 % resolution today. STP is built in, [needs compute shaders, not OpenGL ES](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/stp/stp-upscaler.html),
and switches temporal smoothing on, which [does not work with](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/anti-aliasing.html) MSAA.
FSR 1 and plain scaling are the simpler ways. **Trial:** needles, wire, ruts and wheels, standing and driving, with STP at 60 to 75 %
against today. Look for smearing behind the wheels. **Decides** how much room the graphics chip has for everything in C and D.

**Tried on 29 December 2026, standing still** ([figures and pictures judged](../performance.md#ways-to-a-cheaper-picture)): **STP is out for this phone,** it costs 30 to 99 % more than
today. Plain scaling to 65 % with the same edge smoothing saves about 20 % and looks nearly the same. MSAA with 2 samples stays: every other way of smoothing costs as much or
more. Driving was not compared. [What URP and newer versions offer, and how it goes on](picture-and-heat.md#t4-what-there-is).

## T5. Easing off before the phone gets hot

Today: only once frames are late. Adaptive Performance 5.1.6 with an Android provider is in the package list (installed). It reports
temperature and [which chip is the limit](https://docs.unity3d.com/Packages/com.unity.adaptiveperformance@5.1/manual/user-guide.html).
Nothing was found for iOS. The other way: ask Android ourselves with a few lines. **Trial:** 20 minutes on the phone, both ways beside
the measured heat. **Compared on 31 December 2026:** [asking ourselves is proposed](picture-and-heat.md#how-to-know); the package can change the time step of the physics.

## T6. Simulation on several threads

Burst [takes no classes](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/csharp-type-support.html), and Core is made of them. Its strict
calculation, the same on every device, exists [for 64-bit only](https://docs.unity3d.com/Packages/com.unity.burst@1.8/manual/compilation-burstcompile.html).
**First** measure what a step costs on a phone: 0.13 ms on a computer. **Only if needed:** wheel rays in one batch
([RaycastCommand](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/raycastcommand)), then the soil cells of D2, which are plain
numbers in arrays and fit well. The truck last. Every step has to give the same bits, or the owner agrees to a new reference.

## T7. DOTS and ECS

Entities 1.5 is released (installed). Made for very many similar things. One truck with six wheels is not that, and moving Core there means
writing it anew. **Expected:** not for the truck. Look again for loose stones, traffic or thousands of plants, if T3 is not enough.

## T8. Soft ground everywhere

The most important trial of A and D. Today a grid of 10 cm cells on the processor, in four patches.

| Way | Judgement |
|---|---|
| Cells near the truck, on the processor, with Jobs and Burst | **To try first.** The wheel gets its depth in the same step |
| Calculated by the graphics chip, read back | Reading back [adds a few frames](https://docs.unity.com/en-us/engine/current/script-reference/unityengine/rendering/asyncgpureadback). A wheel would stand on old ground, so **not for the physics** |
| Depth on the processor, picture of it on the graphics chip | Fits with the first way: fine edges and wet shine where no wheel needs them |

**Trial:** ruts on Forest Track over its whole length: time per step, memory per 100 m, size in the saved file.

## T9. Land and large maps

Own meshes today. Unity Terrain can be [changed while playing](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/terraindata);
what that costs on a phone was not found. **Trial:** 2 by 2 km (milestone D8) in both: loading, memory, frame time, how well roads and ruts join.
Loading in pieces: Addressables 2.10.3 (installed), scenes added while playing, or cells our own code generates. First decide what is
stored at all: hills from code need none. **Compared on 31 December 2026:** [files or made while playing](map-cells.md#files-or-made-while-playing).

## T10. Models

LODGroup exists and works. Mesh LOD, which makes the simpler versions itself, comes with 6.2, so it depends on T0. **Trial:** one tree and
one rock through the whole [way in](../roadmap.md#9-picture-quality): size, LODs, compression, automatic check.

## T11. Water, weather, light, particles

- **Water:** URP [has none](https://docs.unity.com/en-us/engine/6000.0/manual/render-pipelines/choose-a-render-pipeline/feature-comparison); HDRP has. So a shader of our own over the
  depth the simulation knows.
- **Fog and clouds:** only simple fog in URP (same page). Trial for haze in valleys, with a switch to turn it off.
- **Particles:** the present system runs everywhere; VFX Graph needs compute shaders and no OpenGL ES (same page). Trial with mud from six wheels.
- **Light:** Adaptive Probe Volumes work in URP with streaming (same page). Trial once there is time of day.

## T12. Sound

| Way | Judgement |
|---|---|
| Recorded loops, blended by engine speed and load, with Unity's mixer | Plain and cheap. **No recording found** that we may share, of a heavy diesel held at several engine speeds |
| Sound made in code while playing | **Tried first,** because it needs no recording. [Runs on the sound thread](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/monobehaviour/onaudiofilterread), may not call Unity |
| FMOD or Wwise | Not for a public repository: their development files may not be passed on |

**First trial done:** [a diesel worked out from the simulation](sound-and-environment.md#the-trial-a-diesel-from-the-simulation). The owner has to listen; the phone and Unity
are open.

## T13. Vibration, languages, screen readers

- `Handheld.Vibrate` [has no strength or length](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/handheld/vibrate). Fine vibration needs
  a few lines for each system. Trial with wheel slip and winch.
- Unity's Localization package is [released for 6000.0](https://docs.unity.com/en-us/engine/6000.0/manual/packages-list/packages-all/pack-safe/com-unity-localization).
- Unity has an interface for screen readers (installed: `AccessibilityHierarchy`). No guide was found; trial with the main menu.

## Order

| When | Trials | Why |
|---|---|---|
| First | T0 | All others would have to be repeated |
| With the first wave | T1 and T2, T4, T12 | They open the way for B, C and E |
| Then | T3, T8, T10 | Forest, ruts and models of the slice |
| When the slice drives | T5, T6, T9, T11, T13 | Need a real load to measure |
