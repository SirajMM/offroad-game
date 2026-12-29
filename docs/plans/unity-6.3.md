# Unity 6000.3 LTS against 6000.0: result of the trial

**29 December 2026.** Trial [T0](technology.md#t0-which-unity-version), allowed by the owner as a trial. **The project stays on 6000.0.85f2** until the owner
decides. Everything ran in a separate copy, branch `trial/unity-6.3`, which is never merged. The old editor and its projects were not touched.

## Which version, and why now

| | 6000.0 LTS, today | **6000.3 LTS, tried** | 6000.7 LTS |
|---|---|---|---|
| Version | 6000.0.85f2 | 6000.3.31f1, 17 December 2026 | 6000.7.1f1, 17 December 2026 |
| Support for everybody | [Through October 2026: over](https://unity.com/releases/unity-6/support) | [Until December 2027](https://unity.com/releases/unity-6/support) | Date not found |
| Age as LTS | Third year | Second year, 31 corrections | Second release, no month old |
| Android | API 23 and up | API 25 and up | API 26 and up, OpenGL ES 3.1 |
| iOS | [iOS 13, Xcode 15](https://docs.unity3d.com/6000.0/Documentation/Manual/system-requirements.html) | [iOS 15, Xcode 16](https://docs.unity3d.com/6000.3/Documentation/Manual/system-requirements.html) | Not looked at |

## Result on the computer

| Question | Result | Evidence |
|---|---|---|
| Does the project open? | Yes: no errors and no warnings in our code, none in our shaders | Measured |
| Packages | URP 17.0.4 to 17.3.0, Burst 1.8.31, Mathematics 1.3.3, Collections 2.7.1. Adaptive Performance is [part of Unity now](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity63) | Measured |
| Upgrade guides [6.1](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity61), [6.2](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity62), [6.3](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity63) | None of the changed interfaces is used in our code | Read, and searched for |
| Built scene | The same to the bit, 4,543 objects | Measured |
| Values of the truck, and what each surface is made of | The same to the bit | Measured |
| All tests | **218 of 218 pass.** 201 give exactly the same figures as on 6.0; the other 17 are times, rounding below 0.01 mm, or the drive below | Measured |
| **The exact drive** | **Not the same.** It repeats itself exactly on 6.3, but differs from 6.0 from the first step on: by 0.005 mm at first, by 11.5 mm after 40 s and 110 m. The same comparison between a computer and an emulator on 6.0 gives 1 mm at most | Measured |
| Where that comes from | Unity's own part, which moves the rigid body. Our calculation gets the same numbers in | From the first step that differs |
| Pictures | 32 pairs compared. The largest differences are as large as between two runs on 6.0 (dust and shadows move). By eye no difference | Measured, and looked at |
| Saved games | Files of phases 1.1 and 1.2 open; all restart tests pass | Measured |
| iOS | Not checked, no Mac here | - |

**What Unity changes in our files:** settings of the pipeline (format 12 to 13), quality levels (4 to 5, a new field for Mesh LOD), four materials, project settings, the
list of packages. Older versions do not read the new formats safely, so the way back is Git.

## The Android app

| | 6000.0 | 6000.3 as Unity upgrades it | 6000.3, put right |
|---|---|---|---|
| Release check, APK | 36.9 MB | 43.6 MB (+18 %) | **38.1 MB (+3 %)** |
| Asks for the internet permission | No | **Yes** | **No** |
| Development build | 59.0 MB | 53.2 MB | Not built |
| Time for APK and AAB, one run each | 2 min | 3 min | 2 min |

**Two things have to be put right after an upgrade,** both tried in the copy:

- **Two modules that Unity adds by itself,** `com.unity.modules.adaptiveperformance` and `com.unity.modules.vectorgraphics`, bring UI Toolkit along, though nothing uses it.
  They stay out until somebody needs them. **All 218 tests passed once more without them.**
- **The internet permission.** This game never goes online. Most likely it comes from URP: from 17.3 on it names Unity's network classes, for a viewer that looks into
  development builds, and Unity adds the permission wherever these classes are named. A few lines in `AndroidBuild` take it out of the release.

## On the phone

Galaxy S23 Ultra, plugged in, truck standing ([picture](../results/2026-12-29-galaxy-s23-ultra-picture-cost.txt), [memory](../results/2026-12-29-galaxy-s23-ultra-memory.txt)). **One run of each,
with both added modules still in the 6000.3 app.**

| | 6000.0 | 6000.3 |
|---|---|---|
| Graphics chip, whole picture | 13.1 ms | 13.0 ms |
| Main thread | 8.1 ms | 7.9 ms |
| Memory Unity counts, after four rounds | 292 MB | 301 MB |
| Memory Android counts | 324 MB | 337 MB |
| Memory altogether (PSS) | 676 MB | 690 MB |

**No difference in speed that one run could show, and 13 MB more memory.** Single parts of the picture differ by 0.5 ms at most, both ways.

**Second run, 29 December, with the clock of the chip beside it** ([lines](../results/2026-12-29-galaxy-s23-ultra-graphics-clock.txt)): 3.83 million cycles a picture on 6000.0 and 3.84 on
6000.3, both at 295 MHz. The two are the same.

**Tests on 6000.3 on the phone, 29 December** ([lines](../results/2026-12-29-galaxy-s23-ultra-unity-6000.3.txt)):

| | Result |
|---|---|
| Truck values, scripted drive | Pass. The drive repeats itself exactly (`bf470b5b`), but is not the one of 6000.0 on the same phone (`568420cd`): after 40 s and 110 m the truck stands 1 mm away |
| Broken starts | 17 of 17 pass |
| Saving while standing, files of phases 1.1 and 1.2 | 20 of 20 pass |

**The benchmark drive, 29 December, one run of each** ([lines](../results/2026-12-29-galaxy-s23-ultra-unity-drive.txt)). Both hold 60 frames a second everywhere at 85 % resolution:

| Place | Graphics chip 6000.0 | 6000.3 | Main thread 6000.0 | 6000.3 |
|---|---|---|---|---|
| Mud | 14.5 ms, 4.67 M cycles | 14.5 ms, 4.67 M | 8.2 ms | 7.8 ms |
| Ridge Ledge | 12.6 ms, 3.18 M | 12.6 ms, 3.18 M | 7.8 ms | 7.6 ms |
| Forest Track | 13.3 ms, 3.87 M | 13.2 ms, 3.68 M | 8.0 ms | 7.8 ms |
| Rock Canyon | 12.6 ms, 3.21 M | 12.8 ms, not read | 8.3 ms | 8.7 ms |
| Sand Pit Climb | Not run | 12.5 ms, not read | Not run | 7.9 ms |

**No difference that one run could show.** The longest single picture was 33 ms on both, once 50 ms on 6000.0.

**Open:** long and hot runs, battery, and memory with a release of each. **They have to run before an upgrade.**

## What an upgrade would bring

- Corrections and security for another year, and the Android versions to come.
- [Sound generators in C# with Burst](https://docs.unity.com/en-us/engine/6000.3/manual/whats-new/unity63): the engine sound of the [trial](sound-and-environment.md#the-trial-a-diesel-from-the-simulation) without detours.
- [Mesh LOD](https://docs.unity.com/en-us/engine/6000.3/manual/whats-new/unity62), which makes simpler models on import; own materials in UI Toolkit; readers for
  the blind on more systems.

## What it would cost

- **Phones with Android 6 and 7.0 fall away** (API 23 and 24), and iPhones with iOS 13 and 14. All of them are too slow for this game (judgement).
- A new reference for the exact drive, agreed once.
- `ProjectSettings/PackageManager.policy` is new. It holds one encoded line whose meaning was not found: look into it before it goes into the
  public repository.
