# One round of tests on everything joined, 30 December 2026

State `671089c` of the local test branch `trial/progress-2026-12-30`: every trial of the night in one place, switched off. It is never merged.
Later commits there change only what is named under "Changed afterwards". **Nothing of this was measured on a phone.**

## On the computer

| What | Result |
|---|---|
| Tests without Unity | All pass |
| 46 groups in Unity: truck, borders, drive, winch, routes 1 to 4, jobs 1 to 8, start, scene, truck model, tyres, axles, cameras, picture levels, daylight, air sound, soil, spray, forest, tracks, interface, saving; and drive, routes, jobs and saving again on ruts and solid axles | 45 pass, 1 fails |
| The scripted drive | `d65aef70`, as before |

- **Fails, and is right to:** `soil-drive,winch,real`. On the new soil the rear wheels alone do not dig into deep mud, and the truck does not back out of it with all
  wheels and the lock. Why is in [soil pressure](../plans/soil-pressure.md). The new soil is not ready.
- **Hung once:** jobs 5 to 8, before any test had begun; the reason is not known. Run again, they passed.

## On the virtual phone

| What | Result |
|---|---|
| Start as a player with tyres, ruts, truck and forest on trial; gas; to the background and back | No error |
| Night, night from the cab, rain, evening | Shown, no error |
| `vehicle` | `c04afabb`, as before on this device |
| `axles-drive`, `quality`, `soil`, `interface`, `interface-whole`, `save-restarts` | Pass |
| `tracks`, `beams`, `day` | Failed at first, see below |

## Changed afterwards, and tested again

| Failed | Reason | Change |
|---|---|---|
| `tracks` | The test saw the tyres the player had chosen in the settings | Tests no longer see the player's settings; measurements still do |
| `beams` | The test put its block under the drawn wheel, which lags behind when pictures are slow | It uses the simulated wheel |
| `day` | In the shade the evening was nearly as dark as the night, on the computer too (6 against 5 of 255) | More light from the sky in the evening: 12 against 5 |

On the computer `day`, `tracks`, `beams` and the tests without Unity pass with these changes.
Then a new app was built. On the virtual phone, with every trial switched on in the settings, `vehicle`, `tracks`, `beams` and `day` pass; the drive is `c04afabb` again.
