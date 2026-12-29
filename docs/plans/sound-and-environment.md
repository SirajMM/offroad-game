# Sound and landscape: research and first trial

**29 December 2026,** for workstreams C, D and E of the [roadmap](../roadmap.md). One trial for the engine sound was built, on the branch
`trial/engine-sound`; **nothing of this is in the game.** Linked pages were read on that day; *excerpt* means only the search result was seen.

## Sound

### The rule

Sound reads the state of the truck after each physics step and gives nothing back. With the sound off the truck drives the same to the bit.

### Three ways to an engine

| | Recorded loops, blended | A recorded run-up, cut into grains | Worked out while playing |
|---|---|---|---|
| Needs | A loop for each engine speed, pulling and rolling | One clean run-up and run-down | No recording |
| Sounds like | A real truck, but the same one again and again | The most real | Follows load and speed exactly; the naked engine is told from a real one |
| Cost for the processor | Low | Middle | Higher; measured below |
| Licence | Recordings we may share. **None found** of a heavy diesel held at several engine speeds | A paid tool, [licensed for each game](https://john-twigg.squarespace.com/faq) | Our own code |

In a [listening test with 27 people](https://etheses.whiterose.ac.uk/28802/6/Fu_203026484_ThesisDeposit.pdf) all of them told a worked-out engine from a recorded
one when it ran alone. With tyres and distance added, 19 of 27 could not.

**FMOD and Wwise** do not fit a public repository: FMOD's development files
[may not be passed on](https://www.fmod.com/legal), Wwise's neither (*excerpt*). Unity's own sound is enough to begin with.

### The trial: a diesel from the simulation

`Trials/EngineSound` on `trial/engine-sound`: the **real** simulation core drives the 6x6 without Unity, and a synthesizer in plain C# hears nothing but its
state: engine speed, pedal, load on the clutch, gear, wheel speed, slip, sinking, winch. 66 seconds: idle, up through the gears on gravel, rolling,
braking, low range in mud, stuck, winch, idle.

| Checked by the program | Result |
|---|---|
| Three ignitions in each turn: the note at 700, 1,200, 1,800 and 2,400 turns a minute | 35, 60, 90 and 120 Hz, as calculated |
| Pulling against rolling at the same engine speed | 10.7 dB louder |
| No cylinder that misfires | Half orders 32 dB below the note |
| Gravel bright, mud dull | 19.6 dB more above 1.5 kHz; 16.5 dB more around 200 Hz |
| No clicks, never overdriven, the same drive gives the same sound | Yes |
| Memory while running | None, after 4.7 KB at the start |
| Cost | 0.14 µs a sample: 0.7 % of one core of **this computer**. On a phone: **not measured** |

**What the trial says:** the state of the simulation is enough to drive a sound, and the cost looks small. **What it does not say:** whether it sounds good.
That is for ears, not for a program. All strengths and resonances are judgement.

**Found on the way:** the first version misfired once a cycle, because one of the six cylinders began before zero. The check of the note found it,
and it now has a check of its own.

### The sounds of driving

Built on `feature/driving-sounds`, on top of the engine ([decision 30](../architecture-decisions.md#30-the-sounds-of-driving-are-worked-out-too)). Development builds only.

| Part | Follows | Not in it, because the simulation has none |
|---|---|---|
| Gears | Teeth that meet in a second in gearbox, transfer case and axles; what they carry. The highest gear goes straight through and is quiet. A knock when the load changes direction, a click and air for each gear | Differentials one by one |
| Tyres | Rolling and sliding apart, for each wheel by speed, load, slip and depth. Six characters: gravel, earth, mud, sand, snow, hard | **Water:** no wheel ever stands in it |
| Winch | Pitch by the speed of the cable, loudness by its pull; the cable creaks while the pull changes | - |
| Springs | Speed at which the stop is reached; a wheel that drops out | How fast a wheel drops: it does so in one step, so only the distance counts |
| Cargo | `CargoState.Strain` above 1 | Pieces that move. **Not connected yet:** `GameParts` has to hand `run` to `TruckSoundSource.Add` |

Checked without Unity, `Tests.Headless/DrivingSoundTests.cs`, 29 December 2026, on a computer:

| | Measured |
|---|---|
| Pitch of the teeth in four gears | At most 0.1 Hz beside the calculated one |
| Whine from a tenth to nine tenths of the torque | 15 dB louder |
| Truck stands | Everything but the engine exactly 0 |
| Grounds, octaves compared with the loudness taken out | The closest two are 3.5 dB apart rolling, 3.3 dB sliding |
| Like a loop, 1 would be one | 0.09 for the wave, 0.28 for its loudness |
| Engine in front of everything else | 4.8 dB when spinning in mud, 7 to 13 dB when rolling |
| Garbage | None |
| Engine alone against the version before | The same to the bit |
| Cost, 48 kHz | Engine 116 ns a sample; gears 33, gravel 19 or mud 42, winch 14, blows 3. Over the demo drive 220 against 148 ns |

**Open:** whether it sounds good, which only ears can tell; Unity's own build and the self-driving tests; the cost on a phone; how much of the low tones a phone's loudspeaker gives;
a view from the cab, without which the sound of the cab is only in the demo.

**Found on the way:** while the winch reels, its pull in the simulation jumps between two values from one step to the next, 0 and 100 kN against a resistance of 50 kN. The mean is right and
the truck moves evenly. The sound uses the mean of two steps. The cause is in `WinchModel`: the damping answers to the speed of the cable, and that to the pull of the step before.

### Proposed

1. The owner listens. If the engine is not believable: recordings of a real truck, blended with the worked-out load, instead of more formulas.
2. Compare with recordings that are CC0: a [diesel semi, start and idle](https://freesound.org/people/YellowJacketStudios/sounds/435656/),
   [the same reversing](https://freesound.org/people/YellowJacketStudios/sounds/435667/), a [large truck on gravel](https://freesound.org/people/craigsmith/sounds/487157/), a
   [car stuck in mud](https://freesound.org/people/craigsmith/sounds/675266/), [air brakes](https://freesound.org/people/rabbydaw/sounds/504865/). Nothing was downloaded yet.
   The old film recordings need a look at where their rights come from.
3. Into Unity: on 6000.0 through [`OnAudioFilterRead`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/monobehaviour/onaudiofilterread), on 6000.3 through the new
   [sound generators with Burst](https://docs.unity.com/en-us/engine/6000.3/manual/audio/scriptable-processors/generators). Measure both on the phone.
4. Impacts, springs, cargo, birds, wind: short CC0 recordings with Unity's
   [random container](https://docs.unity.com/en-us/engine/6000.0/manual/audio/random-container/ui). Wind over a landscape is not sound "in a room": plain left, right and distance first,
   [Steam Audio](https://valvesoftware.github.io/steam-audio/) only if echo in the canyon is worth it.

**Budget, proposed:** 0.5 ms of the main thread, 5 % of one core for the sound thread, 24 voices at once, 20 MB. Sonniss' free recordings
[may not be passed on](https://sonniss.com/gdc-bundle-license) as files, and the BBC's are not for commercial use (*excerpt*): both stay out.

## Landscape

### The rule

What it looks like is what it does. Wetness, ruts and depth of water come from the ground the wheels stand on. A place that shines wet is wet;
where the truck will sink can be seen before.

### Plants and trees

| Question | What was found |
|---|---|
| Hundreds of trees with little work for the processor | The [GPU Resident Drawer](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/in-urp/reduce-draw-calls-urp/reduce-rendering-work-on-cpu/gpu-resident-drawer) needs Vulkan and Forward+. It adds some work for the graphics chip, and that is our limit. So it has to be measured, [T3](technology.md#t3-drawing-many-things) |
| Needles and leaves | Arm and [Qualcomm](https://docs.qualcomm.com/bundle/publicresource/80-78185-2/topics/mobile_best_practices.md) both advise against holes cut into surfaces: they stop the chip from skipping what is hidden. So leaves are modelled closely around their shape, drawn after solid things, and far ones are solid |
| Steps of detail | Blending from one to the next [costs on weak phones](https://docs.unity.com/en-us/engine/6000.6/manual/render-pipelines/universal-render-pipeline/introduction/configure-for-better-performance). The model import can make simpler versions itself from 6000.2 on ([Mesh LOD](https://docs.unity.com/en-us/engine/6000.3/manual/analysis/graphics-performance-profiling/lod/mesh-lod/mesh-lod-introduction)) |
| Free models | [Poly Haven](https://polyhaven.com/license), CC0: firs, pines, shrubs, grass. The fir has 7.9 million polygons for three trees, so it is a source for our own light version, not something to use |

### Ground

Unity's own terrain reads [up to 13 pictures for each pixel](https://raw.githubusercontent.com/Unity-Technologies/Graphics/6000.0/staging/Packages/com.unity.render-pipelines.universal/Shaders/Terrain/TerrainLitPasses.hlsl) for four kinds of ground.
Ours reads less, because it picks kinds by slope and place. **Proposed trial:** a patch of 30 by 30 m with four kinds, joined by height, ruts and
wetness from the simulation; everything against a packed version with two pictures for each kind.

### Light and weather

| | Found |
|---|---|
| Time of day | Probe volumes with [sky occlusion](https://docs.unity.com/en-us/engine/6000.3/manual/lighting-overview/lighting/probevolumes/probe-volumes-change-lighting-at-runtime/skyocclusion): one calculation in advance, any time of day. An error on OpenGL ES 3 [will not be fixed](https://issuetracker.unity.com/issues/17405/error-blitter-is-already-initialized-is-present-when-adaptive-probe-volumes-are-used-with-opengles3): Vulkan only |
| Haze | URP has only plain fog by distance. Fog by height is a small formula in our own shaders |
| Fog with depth, clouds | Nothing in URP. Open packages exist; their cost on a phone was not found |
| Rain, wet ground | A wetness from 0 to 1 for each kind of ground, that also changes its grip. First in the simulation ([A14](../roadmap.md#a-simulation-engine)), then in the picture |
| Reflections in puddles | One small reflection picture for each place. Reflections of the screen only come with 6000.7 |

### Proposed order

Ground patch with wetness, then one fir through the [way in](vehicle-asset.md#every-file-has-papers), then haze by height, then grass. Each on a `trial/...` branch,
in the same view, with the time of the graphics chip before and after.
