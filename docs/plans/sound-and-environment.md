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

Built on `feature/driving-sounds`, on top of the engine ([decision 48](../architecture-decisions.md#48-the-sounds-of-driving-are-worked-out-too)). Development builds only.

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

**Open:** whether it sounds good, which only ears can tell; Unity's own build and the self-driving tests; the cost on a phone; how much of the low tones a phone's loudspeaker gives.

**Found on the way:** while the winch reels, its pull in the simulation jumps between two values from one step to the next, 0 and 100 kN against a resistance of 50 kN. The mean is right and
the truck moves evenly. The sound uses the mean of two steps. The cause is in `WinchModel`: the damping answers to the speed of the cable, and that to the pull of the step before.

### The engine that stalls

31 December 2026, branch `trial/night-sound`, for the [engine that can stall](engine-stall.md), which is on trial and switched off. `StallVoice`, `TruckEar.CanStall`. Everything below is **judgement for the ear** unless it names the
simulation; nobody has listened yet.

| Moment | From the simulation | What is heard |
|---|---|---|
| Dragged down | Engine speed below 1.12 of idle, with a load on the clutch | The crank hesitates before each ignition, its mean stays; no two ignitions are alike; frame and sheet metal shake at 49, 103, 236 and 640 Hz |
| Dies | `Stalled`, engine speed | No fire: it only breathes. It runs down as the simulation says, and falls back in its mounts |
| Stands | Engine speed 0 | Nothing. After 1.4 s the voice does no work. Wind and forest go on, and the ear opens for them within 2.5 s, three times as loud |
| Starter | `Starting`, new in the state of the truck | A motor whose pitch is the speed of the crank times 132 teeth of the flywheel, going in and out with a knock |
| First ignitions | The simulation goes from 208 to 711 turns in one step | The ear takes 0.55 s for that, and 1.1 s until the engine runs evenly |

Water in the engine, which only tests have: the simulation keeps it idling and lets it give nothing, so the ear makes it run down by its own drag (4.6 s).

Checked without Unity, `Tests.Headless/StallSoundTests.cs`: the loaded truck on a slope of 20 % in fourth, driven by the simulation.

| | Measured |
|---|---|
| Note at 500 turns | 25.0 Hz, as calculated |
| Below 150 Hz, dragged down | 7.5 dB louder than without the shaking; ignitions differ by 15 % instead of 8 |
| Pulling, last 0.4 s, running down, standing | -10.4, -18.5, -37.4 dB, then exactly 0 |
| Starter | 437 Hz, 457 calculated; it wavers with the pistons |
| First ignitions | Differ by 27 %, later 7 % |
| Largest step between two samples from 2 s before it dies to 3 s after it runs | 0.118; 0.130 while pulling before. In the cab 0.025 and 0.022 |
| While it stands | Forest -27.8 dB, calm valley -42.4; with the engine on the forest has -37.3 and the engine idles at -20.3 |
| Trial off, compared with `0429768` over 94 s of driving and 20 s of wind | The same to the bit |

### From the seat

31 December 2026. **From the code:** the view from the cab was already joined to the ear: `TyreTrial.Update` tells `TruckSoundSource` and `AirSoundSource` whether the camera sits there. Only development builds have that view, with the new
truck on trial. No line had to be added; the part `hearing` now holds it.

What was missing is the cab itself. Until now it only took high tones away. Now what comes in excites the **room between its walls**: 1.9 by 1.7 by 1.4 m, the cab that can hit something less 5 cm of wall. A box of that size sings at
90, 101, 122, 152 and 182 Hz, by calculation; how much, and that seats swallow it within 18 ms, is judgement. Rain on the roof is as it was.

| `Tests.Headless/CabSoundTests.cs`, loudness as the ear weighs it, against 12 m behind the truck | |
|---|---|
| Idle; slow and pulling; 1500 turns; 2300 pulling; rolling; spinning | -5.8, -1.0, -6.6, -7.1, -7.7, -8.6 dB(A) |
| Every engine speed from 700 to 2500, pulling | -2.5 (at 1100) to -7.0 dB(A): none booms |
| 4 to 8 kHz against 63 to 125 Hz | 24.0 dB less than outside; 19.7 before |
| In and out ten times while it drives and knocks | Largest step 0.095, for who stays outside 0.102 |
| Outside | The same to the bit as before |

### The trailer

31 December 2026, on trial with the trailer; without one nothing is made or worked out. `TrailerEar`, `TrailerVoice`, `TrailerSoundSource`: a sound of its own, at the place of the trailer, so it is behind the ear in the cab.

| Heard | From the simulation | Judgement |
|---|---|---|
| The ring knocks in the hook | The force in the coupling changes its side, along the drawbar or upwards; the faster it changes, the louder. Also when it is hung in and taken out | From 1.2 % of the weight on, all of it from five times the weight in a second |
| Boards and chains | What wheels and hook carry against the weight, so how much the floor is thrown up or falls away; from 0.12 g on | A load holds nine tenths of it down |
| Tyres on their ground | Each wheel by speed, load, slip and depth, like those of the truck, with noise of their own | - |
| Springs | At their ends, like those of the truck | - |

**Missing in the simulation, and not invented:** the play in the coupling, in mm: the ring is held without any, so a knock is told from the force alone. Boards, chains and lashings as moving things. Brakes as a sound: only their torque is
known, not whether they squeal.

| `Tests.Headless/TrailerSoundTests.cs`, on real springs and weights | |
|---|---|
| Pulled steadily, trembling by 200 N, pulled ever harder | No knock. From pulling to braking: one |
| Changing to 1 kN and to 9 kN the other way | Strength 0.39 and 1.00 |
| Boards over bumps of 2 cm at 7 m/s | Empty 0.55, loaded 0.02, on a smooth road and at 1 m/s 0 |
| Loaded against empty over the same bumps | 4.9 dB less at 500 Hz, 5.9 at 1 kHz; on the whole the same, because loaded tyres press harder |
| Grounds | The closest two 3.7 dB apart |
| Engine in front of it | 9.9 dB on bumps of 2 cm, 7.5 on 4 cm |
| Standing, coupled or not | Exactly 0 |
| Garbage | None |

### Recovering and carrying

1 January 2027, **on trial, switched off:** the line "Recovery" on the page for sound. Off, nothing of it is worked out and the sound is the same to the bit. `HaulEar`, `HaulVoice` ([decision 65](../architecture-decisions.md#65-what-recovery-sounds-like-is-told-from-changes-of-the-simulation)).

**Heard before, and left as it was:** the motor of the winch (pitch by the speed of the cable, loudness by its pull, a hum when it stalls), creaking while the pull changes, teeth, a gear going out and in, a knock when the load changes its side, springs at their ends, one knock of any cargo when its lashings give way.

**New:**

| Heard | From the simulation | Judgement |
|---|---|---|
| The cable comes tight | `Winch.ShownPull`, the mean of `CableReading`: how far it rises within 0.03 s. Once for each time it was loose | Full strength at all the motor can pull; below 4 % none |
| The cable falls | The mean goes to nothing for 0.1 s, or the cable is taken off tight. Strength by the pull it had | When the motor stops, the truck rolls on and the pull is gone for 0.06 s: that is not a fall |
| Letting out | `Reel` below 0: the motor runs lighter and lower. The brake of the drum rubs by speed of the cable and pull; also when it slips above its 130 kN | That the brake holds the load then: the simulation has one drum and does not say what holds it |
| Logs knock | What the cargo feels, in g: it changes to the other side or end (from 0.15 g), they land after less than 0.6 g, the lashings give way (`Strain` above 1); loose, on trial: how fast they meet the board (`LooseLoad.Knock`) | At most five in a second. **Lashed logs do not move in the simulation:** the knock is told from the push alone |
| Logs creak | How fast what they feel changes, and how far they lean; loose ones by how fast they slide | Sticks and lets go 16 to 46 times a second |
| Play is taken up | The clutch carries again after 0.25 s without load, from the same side as before: setting off, after each gear | 0.15 to 0.7, below the knock of a load that changes its side |
| Axles are joined or freed | `DiffLock`, `AllWheelDrive` change | One click |
| Springs rub | How far a loaded spring moves without turning back, 0.12 s evened out, from 5 cm/s on | That they are leaves that rub |

**Copies handed out for it,** nothing that is calculated: `CargoState.Ahead`, `Aside`, `Pressed`. Winch, bed and truck were not touched.

| `Tests.Headless/HaulSoundTests.cs`, with winch, cargo and drivetrain of the game, on a computer | |
|---|---|
| Pulled out of mud that holds 50 kN | One blow, then exactly 0 for 5 s of even pull, while the pull of single steps jumps by 100 kN |
| Lever at 15 % and full | Strength 0.21 and 0.60, 9 dB |
| Let down with 38 and with 20 kN | The brake 4.9 dB louder |
| Logs over ruts of 15 cm at 1.5 and at 3 m/s | 5 and 20 knocks in 12 s, hardest 0.28 and 0.76, 13 dB louder |
| Standing, level or leaning | Exactly 0 |
| Three gears under load | The play is taken up four times: setting off, and after each gear |
| Everything at once | Largest step between two samples 0.06, peak of the whole truck 0.81; silent 0.4 s after |
| Nonsense for 50 s; garbage | A number each time, then exactly 0; none |
| Trial off, against `fc6dd4e`, 94 s of driving, outside, engine alone and cab | The same to the bit |
| Cost | Voice 48 ns a sample with everything at once, 0.37 of the engine, 0.2 % of one core; ear 0.05 µs more in a step, of the 500 of the main thread |

**Beside the engine,** compared in octaves over 0.08 s: a cable that comes tight at full speed and the play after a gear change stand up to 3 dB over the rest, a fall 2 to 8 below, the brake between 3 dB below and 2 above; logs in ruts that are too fast for them come near it, and soft knocks are hidden by an engine that pulls. In the mix they may be too quiet.

**In the game** (`hearing`, in the editor): pulled out of the mud the cable strikes once and falls once. With logs on the field, driven, swerved and braked for 9 s: four knocks at up to 0.40 g, the play taken up three times, creaking up to 0.99 and springs up to 0.90 of their most. Whether that
is too much creaking over a whole drive was not measured. Switched on and off nine times it does not crack. The scripted drive is the same, `d65aef70`.

**Open:** nobody has listened; the cost on a phone; cargo other than logs keeps its one knock; logs on a trailer are heard from the truck; the practice logs without a job are silent, because the simulation does not work out what they feel; differentials one by one; creaking of the frame.

### Echo, water and clods

31 December 2026, **on trial, switched off:** the line "Echo" under PICTURE in the settings of development builds. Off, the sound is the same to the bit, and nothing of it is worked out.

| Way to an echo | Judgement |
|---|---|
| **A store of a third of a second, read at two walls and four places in a forest** (`EchoVoice`) | **Chosen.** Times are calculated from the distance, open country is exactly silent, a tenth of the engine in time (**measured** on a computer), tested without Unity |
| Unity's [reverb zone](https://docs.unity.com/en-us/engine/6000.0/manual/audio/reference/class-audio-reverb-zone) or [reverb filter](https://docs.unity.com/en-us/engine/6000.0/manual/audio/reference/filters/class-audio-reverb-filter) | Made for rooms: presets, delay and decay, nothing about distances to walls or cost in its description. It would have to be steered from the land anyway and can only be judged inside Unity |
| Steam Audio | Follows the real shape of the place, but is a package more, and wants the land as a mesh of its own. Only with the owner's yes, if this one is not good enough |

| Heard | From where | Judgement |
|---|---|---|
| Two walls | `PlaceEar` looks at the heights of the land in one of eight directions each tenth of a second, up to 45 m. Later by the way there and back at 343 m/s, weaker with the way; between two walls to and fro | Answers from a slope of 0.8 on, fully from 1.8; snow swallows most |
| Forest | The trees the wind already counts | Four faint, dull answers between 9 and 31 m |
| Open country | Neither | Nothing |
| Wheels in water | Depth at the wheel and its speed | Wash, spray, bubbles. The game has no water yet, only the tests: silent until then |
| Clods on the mudguards | A wheel in mud that slips, by the speed of its tread | Dull and short |

**Not there:** boulders, trunks and buildings do not answer as walls, only the land does. The trailer, wind and rain have no echo. How rough or wet a wall is, the land does not say.

| `Tests.Headless/PlaceSoundTests.cs` | |
|---|---|
| A click against a wall 34 and 8 m away | Back after 198.3 and 46.7 ms; calculated 198.3 and 46.6 |
| Between rocks 8 and 12 m away; in a forest | The echo is 10.3 and 20.3 dB below the truck; the whole changes by 0.1 dB |
| Walls that come, go and jump | Largest step 0.077, without echo 0.076 |
| Roads of the large map | A wall answers at 67 of 337 places, at 34 from two sides |
| Wheels in water | 0 standing, -33 dB at 1.5 m/s, -27 at 5; clods -32; the truck pulling -17.5 |

### What it costs

**Measured** on a computer, 31 December 2026, `Tests.Headless/SoundCost.cs`; a phone is not measured.

| | Share of the engine |
|---|---|
| Engine | 1, about 125 ns a sample |
| All other sounds of the truck at once | 0.67 |
| With water and clods; echo; the room of the cab | 0.07; 0.12; 0.09 |
| Trailer, everything rattling; standing | 0.33; 0.04 |
| Air with forest and rain | 0.24 |
| **Everything at once** | **2.4**, that is 1.5 % of one core |

- **Voices do not add up.** Three sources in the world: truck, trailer, air. In each the number of things that can ring at once is fixed: 8 on the ground, 6 in water, 6 boards, 4 of the winch.
- **Found and fixed: numbers that get smaller for ever.** About 6 s after the last load the truck cost twice as much on this computer (117, then 239 ns), and calm air 13 times as much (12, then 157), because some values fell
  towards 0 without reaching it, which a processor works on slowly. They are now 0 as soon as they are far below what a sample can hold; everything that was heard before is the same to the bit. Whether phones were slowed down too is not known.
- **The check of the cost no longer depends on what else the computer does.** All voices take turns every hundredth of a second, each is compared with the engine beside it, and the middle of 41 such comparisons counts, for
  each step on its own, so that rare blows still count. The limit is the old one. With four other programs on the same two cores: 72 and 77 %, else 67 and 68.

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

## The prototype of ground and forest

29 December 2026, branch `trial/ground-look`, never merged as it is. Six parts, each with a switch of its own, made by our own code from the pictures the project has. No downloads.

| Part | What it does |
|---|---|
| Cover | Ten kinds of tufts, plants, stones, twigs and needles, placed by rule from the kind of ground, slope and firs; none in the wheel tracks. 1,000 to 5,500 pieces in view, at most 157,000 triangles |
| Mud | Crumbs, torn rims, pools at the lowest place, tyre tread. By calculation nothing is drawn more than 2 cm off the ground the wheels feel |
| Air | Haze by height and distance in the colour of the sky at the horizon |
| Rocks | Broken faces, damp foot, some moss, half buried stones |
| Firs | Light tips, dark insides, sun through the needles |
| Land | Rock layers, growth and wheel tracks instead of one blurred photo on the hills |

**The drive is the same to the bit** with everything on (`d65aef70`).

Measured in pictures from fixed places as in the [quality standards](../visual-direction/quality-standards.md), today and with everything on:

| Place | Fine detail | Fine detail, lower half | Spread of brightness |
|---|---|---|---|
| **Reference boards** | **0.049 to 0.061** | **0.041 to 0.069** | **0.16 to 0.25** |
| Truck at the mud | 0.034, now 0.039 | 0.040, now 0.047 | 0.19, now 0.21 |
| Forest | 0.034, now 0.046 | 0.033, now 0.051 | 0.17, now 0.23 |
| Forest track | 0.033, now 0.041 | 0.039, now 0.050 | 0.14, now 0.18 |
| Rocks | 0.037, now 0.047 | 0.043, now 0.063 | 0.19, now 0.21 |
| Canyon | 0.027, now 0.035 | 0.028, now 0.034 | 0.21, now 0.17 |
| Valley | 0.017, now 0.024 | 0.022, now 0.031 | 0.15, now 0.14 |

**Still far from the boards:** firs of one kind, no undergrowth, no fallen trunks; tufts instead of a carpet of grass; mud too even and too dry; growth that visibly repeats in the wide view; streaks on steep
walls; small things without shadows. **Not known:** what it costs on a phone, how it looks in motion, plants that bend under wheels.

**As an Android app on a virtual phone** (Vulkan) it draws, the drive is the same as without it, no crash. The first try showed single pixels far too bright on needles and grass: with MSAA a sliver smaller than a
pixel was read beside itself. Put right with values taken inside the triangle; gone in the second app. Preparing the ground took about 4 s there.

**To solve before it can enter the game:** rocks are drawn up to 11 % of their width away from the shape the wheels touch (7 % today); loose stones up to 8 cm high have no body; the start takes about 2 s longer in the
editor; phones whose OpenGL ES cannot read a buffer while placing corners would see no cover.

**What has to stay where it is** (from the code): `Scenery.Forest` draws its random numbers for the shapes of the near firs and for the places of all trees from one row, so new shapes made there would move every tree.
A saved game finds the tree its winch was hooked to by place, within 0.5 m, and its hook within 0.1 m of the bark (`Winch.Restore`). So before the new forest may be called a change of the picture only: tests that every
tree, winch anchor and collider is the same as today, and that a game saved earlier while winching is taken up again. The prototype leaves `Scenery` as it is; **these tests do not exist yet.** It stays a trial until the
rocks fit and the loose stones are settled.

## The page for sound

31 December 2026, for E5, on trial: the sound itself is in development builds only. Settings, SOUND.

| Line | Does | Usual |
|---|---|---|
| All sound | Everything the game makes, as a factor in each voice. Not by `AudioListener.volume`: at 0 there was still something in what the test reads 3 s later, and a voice that is off need not be worked out | Full |
| Truck | Engine, gears, tyres, winch, trailer | Full |
| Surroundings | Wind, forest, rain | Full |
| Buttons | A tick of 30 ms in menus, worked out in code | **Off:** until now there was none |
| Recovery | [Cable, logs, play, springs](#recovering-and-carrying), on trial | Off |
| Echo | As before; it moved here from PICTURE, and what was stored counts. New with it: each piece of cargo that is loaded or unloaded knocks once | Off |

Low is a factor of 0.4, 8 dB less (**judgement**). Full is what it was, to the bit. What is off does no work on the sound thread. Three steps, because every other line has them; a slider would be finer and is **open**.

**What Unity 6.0 says, read on 31 December 2026,** and what follows from it. No project setting was changed.

| Case | Unity | In this game |
|---|---|---|
| Music of another app | ["Mute Other Audio Sources"](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/android/getting-started/class-player-settings) stops it when on; when off both are heard | It is **off**: the player's music goes on, and our lines set how loud the truck is beside it |
| The phone rings | With that setting off, [the game is muted while it rings, from Android 6](https://docs.unity3d.com/ScriptReference/PlayerSettings-muteOtherAudioSources.html) (*excerpt*) | Nothing to add, and no permission for the state of the phone |
| A call is taken, another app opened | The app is paused | The game opens its pause page, time stands, every voice fades to nothing. Back in the game it waits there |
| Headphones come or go | [`OnAudioConfigurationChanged`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/audiosettings) | **New:** the voices are made anew for the samples a second of the new way out, and go on. Before, they stayed stopped, or would have sounded too high or too low |
| The phone's own volume is 0 | [`AudioSettings.Mobile`](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/audiosettings/mobile) can stop the sound thread | Not used: it would save battery, but nobody has measured it. To be tried on a phone |

**Not tested:** a call, music and a headset on a real phone. The test `hearing` changes the samples a second on a computer.
