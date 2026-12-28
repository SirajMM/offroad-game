# Testing

Results of 28 December 2026, from a clean checkout of commit `ff5137a`. Nothing in the game changed after it.

| Tests | Result | Needs |
|---|---|---|
| Physics, `Tests.Headless` | 86 of 86 pass | .NET 10 |
| Assembly rules, `Tests.Headless` | 5 of 5 pass | .NET 10 |
| Driving, winch, handling | 22 of 22 pass | Unity |
| Four routes | 4 of 4 pass | Unity |
| Eight jobs, cargo damage and spilling | 12 of 12 pass | Unity |
| Android development build and release check ([details](android-build.md#last-builds)) | Both succeed | Unity, Android tools |
| No broken asset references | 309 of 309 found | Unity |
| By itself on a Galaxy S23 Ultra ([details](#on-a-phone)) | 31 of 31 pass, no crash | A phone |
| By hand on a Galaxy S23 Ultra ([the ten steps](#by-hand-on-a-phone)) | 10 of 10 pass, confirmed by the owner | A phone, and a person |

## Physics tests

They compile `Assets/Offroad/Core` without Unity and take a few seconds. Run them after every change. They also read the
assembly definitions: Core stays free of Unity, and the game does not use its tests.

```bash
cd Tests.Headless
dotnet run -c Release
```

The last line is `All passed`. Checks marked `REAL` compare the truck with published figures.

## Driving tests

`DriveCheck` drives the truck in Unity without a window. Unity cannot open a project twice, so close the editor first or
use a second checkout:

```bash
git worktree add ../offroad-test
```

```bash
mkdir -p /tmp/offroad-pictures
OFFROAD_CHECK=/tmp/offroad-pictures OFFROAD_PARTS="drive,winch" \
  <Unity 6000.0.85f2>/Editor/Unity -batchmode -projectPath ../offroad-test \
  -executeMethod Offroad.EditorTools.OffroadMenu.PlayTestScene -logFile drive.log
grep DRIVECHECK drive.log
```

Do not add `-quit` or `-nographics`: the test ends Unity itself and takes pictures. The exit code is 0 when all pass.

| Part | What it drives |
|---|---|
| `drive` | Mud, ruts, hills, logs, rocks, steering (12 checks) |
| `winch` | Out of the deep mud, up the 35 degree hill (5) |
| `real` | Stopping distance, turning circle, tilt table (5) |
| `route1` to `route4` | Each route from end to end (1 each) |
| `job1` to `job8` | Each job from loading to payment (1 each) |
| `spill` | Damaged and lost cargo (4) |

Join parts with commas. Without `OFFROAD_PARTS`, everything runs. The first run in a new checkout also imports the
project and can need more than 3.5 GB of memory; later runs need about 2 GB each.

`OffroadMenu.PlayTestScene` creates the scene again, so `TestTrack.unity` shows as changed afterwards. Discard that with
`git restore Assets/Offroad/Scenes/TestTrack.unity`.

### Known problems

- **Any** error in Unity prints a `DRIVECHECK FAIL script error` line, also one from Unity's connection to a phone. If
  the line `DRIVECHECK PASSED` came first, read the error before blaming the game.
- Do not copy the `Library` folder to another checkout. "Create Test Scene" then saved a `TrackLook.asset` without its
  script, and the game stopped at start. A clean checkout works.
- `DriveCheck` counts on four routes and eight jobs.
- Figures are rounded: the empty truck tips at 40 or 41 degrees from run to run, both at 0.85 g.

## Before a change is finished

1. Physics tests, always.
2. Driving tests for the parts you touched; all of them before a tag.
3. On a phone, for anything that changes the picture, the buttons or the speed ([performance.md](performance.md)).
4. By hand on a phone: the list below.

Write "pass" only for a test that ran.

## On a phone

28 December 2026, Galaxy S23 Ultra, Android 17, development build of commit `9652f46`, quality as the game sets it: scale 0.85,
edge smoothing 2x, shadows to 45 m. Test code drove; nobody touched the buttons.

| Checked | Result |
|---|---|
| Start and loading | Ready in 3.5 s |
| Driving, steering, braking, mud, ruts, logs, rocks, hills, tilt table, turning circle | 17 of 17 pass |
| Winch | 5 of 5 pass |
| Job 1, cargo breaking and spilling | 5 of 5 pass |
| Four routes at normal speed, 12 minutes | 4 of 4 pass, 60 frames a second ([figures](performance.md)) |
| Start screen, setup, map, routes, jobs, loading | Drawn; the pictures were looked at |
| Leaving with Home and coming back, twice | The same game goes on |
| Release check app | Starts and draws; does not react to the test command |
| Crashes and errors | None |

The figures are the same as on a computer. Jobs 2 to 8 were not run on the phone.

## By hand on a phone

About ten minutes. Install the development APK and note phone, Android version and commit.

Last done on 28 December 2026 by the owner: Galaxy S23 Ultra, Android 17, commit `9652f46`. All ten passed.

| | Do | Expect |
|---|---|---|
| 1 | Start the game | Loading screen, then the truck, in about 5 s on a fast phone |
| 2 | Drive straight, brake, reverse | Smooth, stays level, no jumps in the picture |
| 3 | Hold throttle **and** steer, then let go of only one | Both work together; letting go of one does not stop the other |
| 4 | Drag the view with a third finger while driving | The view turns, the truck keeps driving |
| 5 | Into the deep mud with rear drive only, until stuck | Ruts stay, wheels dig in, mud flies |
| 6 | Hook the winch, reel in | A cable to a tree or post, and it pulls the truck out |
| 7 | Take job 1, load, drive, unload | Cargo on the truck, dots on the map, pay at the end |
| 8 | Open and close the map and the setup panel | Readable, all buttons in reach, the game goes on after |
| 9 | Look at far trees, mud edges, shadows, rock | No flicker, holes or sudden changes |
| 10 | Switch to another app and back, then close and start again | No crash; money and setup are still there |

Then look for crashes: `adb logcat -d -b crash`.

## Still missing

- Tests that saved money, results and setup come back after a restart
- What happens when `TrackLook` is missing or broken
- Pausing and resuming the app
- Touch buttons, map and panels
- Unity Test Framework tests. Version 1.6.0 of the framework is already there through URP

## Test code in a build

`DevTools` holds the self-driving tests. Its assembly has the condition `UNITY_EDITOR || DEVELOPMENT_BUILD`, so Unity
leaves it out of a release. The physics tests check that nobody weakens this. To look into a finished app:

```bash
unzip -p <app.apk> assets/bin/Data/Managed/Metadata/global-metadata.dat | strings | grep -cE "DriveCheck|CheckMode"
```

A release check gives 0, a development build more. In an `.aab`, the path starts with `base/`.

## Automatic tests

GitHub runs [tests.yml](../.github/workflows/tests.yml) for every pull request and every push to `main`. It takes about a
minute and is free for a public repository.

| Check | What |
|---|---|
| Physics and assembly tests | The same `dotnet run` as above |
| Repository check, `tools/check_repository.py` | Every asset has its `.meta` file and an id of its own; links in documents work; no builds, keys, tokens or files over 10 MB |

The summary page of a run shows how many passed and names what failed.

**Safety.** The workflow may only read the repository and gets no secrets, so code from a fork cannot do harm with it. It
must stay on `pull_request`, never `pull_request_target`. The two ready-made actions, both from GitHub, are fixed to a
commit. There is no package cache, because the tests use no packages.

**Not covered:** everything that needs Unity, so compiling Runtime, the driving tests and Android builds. Run those
yourself. They could follow with [GameCI](https://game.ci), but need a Unity licence as a secret, large downloads and
a stand-in for the graphics chip, and must not run for pull requests from forks.
