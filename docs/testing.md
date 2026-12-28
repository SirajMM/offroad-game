# Testing

Results of 28 December 2026, from a fresh download of the public repository, commit `5945902`.

| Tests | Result | Needs |
|---|---|---|
| Physics, `Tests.Headless` | 86 of 86 pass | .NET 10 |
| Driving, winch, handling | 22 of 22 pass | Unity |
| Four routes | 4 of 4 pass | Unity |
| Eight jobs, cargo damage and spilling | 12 of 12 pass | Unity |

## Physics tests

They compile `Assets/Offroad/Core` without Unity and take a few seconds. Run them after every change in `Core`.

```bash
cd Tests.Headless
mise exec dotnet@10.0.405 -- dotnet run -c Release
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

## Before a change is finished

1. Physics tests, always.
2. Driving tests for the parts you touched; all of them before a tag.
3. On a phone, for anything that changes the picture, the buttons or the speed ([performance.md](performance.md)).
4. By hand on a phone: two buttons at the same time, the map, the setup panel, one whole job.

Write "pass" only for a test that ran.

## Still missing

- Tests that saved money, results and setup come back after a restart
- What happens when `TrackLook` is missing or broken
- Pausing and resuming the app
- Touch buttons, map and panels
- A check that a release build has no test code
- Unity Test Framework tests and automatic runs (CI). Version 1.6.0 of the framework is already there through URP.

## Test code in the game: proposal

**Not done yet.** Tried in a separate checkout on 28 December 2026.

`DriveCheck` (self-driving) and `CheckMode` (starts it, and stops tests from reading or saving progress) are in
`Runtime`. `DriveCheck` drops out of release builds by itself. `CheckMode` does not, because `TruckSetup` and
`DeliveryRun` ask it whether to save: the game depends on its test.

| Assembly | Folder | Uses | In a release |
|---|---|---|---|
| `Offroad.Core` | `Core` | nothing | yes |
| `Offroad.Runtime` (new) | `Runtime` | Core, URP | yes |
| `Offroad.DevTools` (new) | `DevTools`, with both test classes | Runtime, Core, URP | **no**: only in the editor and in development builds |
| `Offroad.Editor` (new) | `Editor` | Runtime, Core, URP | no |

The dependency turns round: Runtime gets a small switch, `SavedProgress.On`, and the test code sets it. Runtime needs an
assembly of its own because one with a definition cannot refer to Unity's default assembly.

| Found in the build | Today, release | With the change, release | With the change, development |
|---|---|---|---|
| `DriveCheck` | no | no | yes |
| `CheckMode` | **yes** | no | yes |

With the change, all 38 driving checks passed with the same figures. The tests on a phone were not run with it.
