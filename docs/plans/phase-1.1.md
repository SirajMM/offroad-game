# Plan for phase 1.1: reliable saving, start and timing

**State of 29 December 2026: parts A and B are built on branches and wait for the owner's approval of the report. Part C was
only measured; nothing about the timing was changed ([results](../performance.md#physics-after-slow-frames)).** What was
built differs from this proposal in places; [save-system.md](../save-system.md) describes it.

The text below is the proposal of 28 December 2026, kept as it was. Facts are marked as
**measured**, **from the code** or **assumed**. No gameplay is added and driving stays as it is.

| Part | What | Risk | Order |
|---|---|---|---|
| [A](#a-saving-and-the-apps-life) | Saving, and what happens when the app goes away | Medium: players' progress | 2 |
| [B](#b-a-reliable-start) | A clear message instead of a dead start | Low | 1 |
| [C](#c-physics-after-a-slow-frame) | Physics after a slow frame | High: feels like driving | 3, measured on a phone first |

Each step is a branch and a pull request of its own, and can be taken back alone.

## A. Saving and the app's life

### What exists (from the code)

| Data | Saved | Where |
|---|---|---|
| Money, jobs done, best results | At once when a job ends | `PlayerPrefs`, `DeliveryRun.FixedUpdate` |
| Truck setup | When its panel is closed with the button | `PlayerPrefs`, `TruckSetup.Save` |
| Running job, cargo damage, time, truck position, ruts | Never | - |

Nothing in the code reacts to `OnApplicationPause`, `OnApplicationFocus` or `OnApplicationQuit`.

### What is wrong

- **The loss is smaller than the [technical debt](../technical-debt.md) said, and different.** Money is safe. When Android
  ends the app in the background, the player loses the **running job**, the truck's place, and setup changes in a panel that
  is still open. So a hook for the background alone helps little: the running job has to be saved too.
- Best results are stored by place in the list (D12): a new job in the middle gives players wrong results.
- Seven setup values and three job values are separate keys without a version. A later change cannot tell old from new.
- Values are used as they are read. A wrong number, such as a negative wheel travel, goes straight into the physics.

### Proposal

1. **`SaveData`, in Core.** A plain class: version, money, jobs done, best results by job **name**, setup, running job. With
   it the rules: bring an old version up to date, and check every value against its limits.
2. **`SaveFile`, in Runtime.** One JSON file in the app's private folder. Written so that it can never be half done: write a
   new file, flush it, keep the old one as `.bak`, then swap. A checksum finds damage. Reading tries the file, then `.bak`,
   then starts fresh and **keeps the damaged file** for a bug report.
3. **`GameSave`, in Runtime.** Collects data from `DeliveryRun` and `TruckSetup` and decides when to write: after a job, on
   closing the setup, and when the app goes to the background. Only when something changed, and never while driving.
4. **Running job.** Which job, its stage, cargo condition, time, number of tows, and the truck's position and direction.
   After a restart the truck stands there on its wheels with its cargo. Loading and unloading start again from the beginning.
   Ruts are not kept.
5. **Coming back.** After 20 s in another app the game drew at a lower resolution for about 30 s, although it was not slow
   (**measured** on the S23 Ultra). The first frame after the background must not count as a slow one: not for
   `PhoneQuality`, and not for the physics (part C).

**Existing progress:** read once from `PlayerPrefs` when there is no file. The old keys stay untouched for at least one
version, so going back to an older app loses nothing.

**Why not stay with `PlayerPrefs`?** It would do for today's few numbers, and Android writes it safely (assumed). But it
has no version, no backup, and no good place for a running job, a garage or several trucks.

| | |
|---|---|
| **Files** | New: `Core/SaveData.cs`, `Runtime/SaveFile.cs`, `Runtime/GameSave.cs`, `Tests.Headless/SaveTests.cs`. Changed: `DeliveryRun`, `TruckSetup`, `Core/Delivery.cs` (continue a job), `TestTrack` (connects it), `PhoneQuality` (ignores the first frame), `DevTools/DriveCheck` |
| **Architecture** | Rules in Core, files in Runtime. `SavedProgress` moves into `GameSave`, so tests still never touch a player's progress. No interface needed: `SaveFile` takes a folder, and a test gives it an empty one |
| **Speed** | About 1 KB, a few milliseconds (assumed), only when a job ends, a panel closes or the app leaves. To be measured on the phone |
| **Risks** | Losing existing progress; a job continued twice for double pay; a truck put into the ground; a phone that ends the app before the file is written |
| **Tests without Unity** | Every old version is brought up to date. Values outside limits, unknown jobs, empty and cut-off text. A running job goes in and comes out the same |
| **Tests in Unity** | Cut off writing at each step and read again. Old `PlayerPrefs` are taken over. Start, save, start again, finish the job, right pay once |
| **On the phone** | Home button while driving, while loading and with the panel open, then end the app and start it. A call. 20 times in a row |

**Done when**

- [ ] After ending the app in the background, money, results, setup and the running job are back, 20 of 20 times
- [ ] Money and results of version 0.1 are taken over without a difference
- [ ] A cut-off or damaged file never stops the start and never loses more than the last change
- [ ] Nothing is written while driving, at most one write for each reason, below 5 ms on the main thread on the phone
- [ ] All existing tests pass with the same figures

## B. A reliable start

### What exists (from the code)

`TestTrack.Awake` builds everything in one go and uses `look`, a `TrackLook` asset with 23 materials, the sign colours and
the colour grading, without looking whether it is there.

### What is wrong

- Without `look`, `Awake` stops with a `NullReferenceException` in `TestTrack.Ground` (**measured** in phase 0). The player
  sees a sky without a truck and no message.
- A single missing material does not stop anything; the object is drawn pink.
- `TruckInput`, `RouteMap` and others are never made, but `PhoneQuality` and the tests start anyway.

### Proposal

1. **`TrackLook.Missing()`** returns the names of everything that is not set.
2. **`TestTrack.Awake` asks first.** If something is missing, it builds nothing and writes one clear error: what is missing,
   in which file, and how to mend it ("Offroad > Create Test Scene").
3. **`StartError`** shows a plain page: "The game could not start", a short reason, a button to close. In a development build
   with the details, in a release without.
4. **Any other error during the start** is caught in one place, logged in full and shown the same way.
5. **Builds stop early:** `AndroidBuild` refuses to build when `Missing()` finds something. Players then never see page 3.

| | |
|---|---|
| **Files** | New: `Runtime/StartError.cs`. Changed: `TrackLook`, `TestTrack.Awake` (split into check and build), `Editor/AndroidBuild`, `DevTools/DriveCheck` |
| **Architecture** | One small class. No list of services, no general framework for checks |
| **Speed** | One look at about 30 references at the start; nothing afterwards |
| **Risks** | Catching errors could hide them. So the full error is always logged, and the tests still fail on it |
| **Tests in Unity** | New part `start`: no `look`, one material missing, no camera. Each gives the page and one error, no exception |
| **In the build** | A build with a missing material fails with its name |

**Done when**

- [ ] Each of these cases shows the page with the right name, and nothing else runs behind it
- [ ] A build with an incomplete `TrackLook` fails
- [ ] A normal start takes no longer than before, 3.5 s on the S23 Ultra
- [ ] All existing tests pass with the same figures

## C. Physics after a slow frame

### What exists (from the code)

- 100 steps a second (`Time.fixedDeltaTime = 0.01`, set by `TestTrack`), so 1 or 2 steps in a frame at 60 frames a second.
- `Maximum Allowed Timestep` is Unity's default, 0.333 s. After a slow frame, up to **33 steps** run at once.
- The steps are always 0.01 s long, so this limit changes **how much** game time passes, never how exactly it is worked out.

### What was measured

On this computer, in the editor without a window, in a throwaway copy, 28 December 2026. **Not on a phone.** The truck drove
with full throttle; the game was stopped on purpose, then every step was made slower on purpose.

| Limit | Most steps in a frame after a 400 ms stop | Game time in 484 ms | With steps 6 ms dearer | With steps 12 ms dearer |
|---|---|---|---|---|
| 0.333 s, today | 33 | 417 ms | 17 ms a frame, full speed | **230 ms** a frame, 76 % speed |
| 0.1 s | 10 | 183 ms | 17 ms a frame, full speed | 115 ms a frame, 76 % speed |
| 0.05 s | 5 | 133 ms | 17 ms a frame, full speed | 65 ms a frame, 74 % speed |

The 0.05 s row was measured once, while the computer was short of memory. The others were repeated with memory free.

- **Accuracy is not at risk.** After 900 steps with the same inputs, the truck stood at the same place to 0.01 mm, with and
  without stops, with all three limits.
- **The spiral is real, but only when a step costs more than the 10 ms it stands for.** Then physics can never catch up, and
  the limit alone decides how long a frame gets. 17 steps a frame and 4 pictures a second is what a player would see.
- **On the S23 Ultra this is far away:** its whole main thread takes 7 to 10 ms a frame, with 1 or 2 steps in it. The time of
  one step on a phone is **not measured**.

### What is wrong

- After a stop, such as loading or a call, the truck jumps ahead by up to a third of a second without the player steering.
- On a slow phone the limit of today turns "a bit too slow" into four pictures a second.

### Proposal

1. **Measure on the phone first:** time of one step in each scenario, and what follows a stop of 100 and 400 ms. Without
   that, no change.
2. **Lower `Maximum Allowed Timestep` to 0.1 s** as the first candidate, in `TestTrack` next to the other timing. After a
   stop, at most 10 steps run. The rest of the time is left out: the truck goes on where it was, instead of jumping ahead.
   0.05 s is the second candidate; it already slows the game down below 20 frames a second (from the code).
3. **After the background,** start with a normal frame.
4. **Left alone:** the 0.01 s step. Longer steps would change how tyres and springs feel, and all tests.
5. **Later, if a mid-range phone needs it:** make a step cheaper (fewer rays when standing still, Jobs), not rarer.

| | |
|---|---|
| **Files** | `TestTrack.Awake` (one line), `DevTools/DriveCheck` (measures and tests it), `docs/performance.md` |
| **Architecture** | None. An entry in the [decisions](../architecture-decisions.md) |
| **Speed** | The frame after a stop gets shorter; normal frames stay the same |
| **Risks** | Below 10 frames a second the game runs in slow motion, and job clocks with it, since they count steps. The self-driving tests run at 5 to 8 times the speed: they need more steps in a frame and have to set their own limit |
| **Tests** | New part `timing`: stops of 100 and 400 ms while driving. Counts steps, compares the way driven, step by step, with a run without stops |

**Done when**

- [ ] Time of one step is measured on the S23 Ultra in all five scenarios and written down
- [ ] After a 400 ms stop, the next frame has at most 10 steps and stays below 50 ms on the S23 Ultra
- [ ] The same inputs at the same steps give the same path with and without stops
- [ ] With 60, 30 and 20 frames a second, game time runs at full speed
- [ ] All existing tests pass with the same figures; the owner has driven it and feels no difference

## Decisions for the owner

1. Shall a **running job** survive the end of the app (A4)? Recommended: without it, part A brings little.
2. May the game show in-game time slower than real time when a phone falls below 10 frames a second (C2)? Recommended.
