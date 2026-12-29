# The next production tasks

**Proposed on 29 December 2026.** N1 is done, the others wait for the owner's yes and are not begun. The order follows [who waits for whom](../roadmap.md#4-who-waits-for-whom).
Each task gets a branch of its own from `main` and is offered for `main` by itself.

| | Task | Changes driving or picture | Waits for |
|---|---|---|---|
| N1 | Phase 1.4 into `main` | No, the same to the bit | Done on 29 December 2026 |
| N0 | Find out why [memory grows on a phone](../technical-debt.md) (D27), with 20 minutes without a break | No | The phone for an hour |
| N2 | [Unity 6000.3](unity-6.3.md) for the project (0.11) | Driving: millimetres. Picture: to be compared by eye | The rest of the phone comparison, a yes |
| N3 | Borders between the simulation and its readers (0.12) | No | **Built,** on a branch, not in `main` yet |
| N4 | Reference data and automatic comparison (A1, A2) | No | A yes |
| N5 | A limit for memory and picture cost, checked by a test (G7) | No | Budgets agreed |
| N6 | First piece of the real interface: the driving display (B5) | The display only | N3, the technology chosen. The look is agreed |

N3 and N4 touch different files and can run at the same time. N2 goes alone: it changes packages and settings that everybody shares.

## N0. Memory that grows

- 1 to 2 MB a minute outside of Unity's own count, on both Unity versions, not on a computer. Older than phase 1.4 or not: open, because it was never looked at.
- **Steps:** 20 minutes without a break; the same standing still; then parts switched off one at a time (test code, sound, buttons, mud), and a build without test functions.
- **Done when:** the cause has a name, and either it is gone or it is shown that it ends by itself.

## N2. Unity 6000.3

- **Steps:** a branch from `main` after N1; Unity's own changes in one commit; the two added modules out; the internet permission out of the release; the new reference for the
  exact drive in a commit of its own.
- **Not in it:** nothing that uses something new of 6000.3.
- **Done when:** all tests pass, the pictures were compared, and the phone is no slower than on 6000.0. Then the old editor stays installed until the first tag.
- **Way back:** the branch is not merged. After merging, Git alone, because older versions do not read the new files safely.

## N3. Borders

**Why first:** display, sound, effects and vibration all need the truck's state. Without one place to read it, each finds its own way in.

- **A struct `TruckState` in `Core/Vehicle`,** filled by `TruckController` at the end of each step: speed, engine speed and load, gear, clutch slip; for each wheel
  load, slip along and across, sinking, ground, touching or not; winch length and pull. No list, no garbage.
- **Readers move over one by one:** the display in `TruckInput`, `WheelEffects`, `DeliveryRun`. `Wheels` is no longer handed out to anybody who only reads.
- **Commands are checked where they arrive:** out of range, not a number, at the wrong time. Today, for example, only the button refuses to go to a route's start
  with cargo on board.
- **Files:** `Core/Vehicle` (new), `TruckController`, `TruckInput`, `WheelEffects`, `DeliveryRun`, tests. **Not:** anything that calculates a force.
- **Done when:** the drive of 4,000 steps and the 125 values are the same to the bit; the state equals what the parts say, step for step; wild commands do no
  harm; no garbage; the drive is the same with every reader switched off.
- **What could go wrong:** the state is read at the wrong moment, one step late. The test compares step by step for that reason.

## N4. Reference data and comparison

**Why now:** tyres, axles and soil come next, and without data nobody can say whether a change made them better. It is the longest chain of the roadmap.

- **A table in the repository:** each figure with its value, how far off we may be, and its source as a link. For the engine: full-load torque and drag. For tyres: grip
  against slip, stiffness against pressure and load. For soil: cohesion, friction, sinking under a plate. For the truck: stopping distance, turning circle, tipping
  angle, climbing.
- **Only facts from sources that may be quoted.** Where none is found, the line says "judgement", as today.
- **A test without Unity** runs the calculation for each line and prints how far off it is. A figure outside its limit is **shown, not corrected**: changing the physics
  is a task of its own and needs a yes.
- **Files:** `docs/reference-data.md`, a data file and tests in `Tests.Headless`. **Not:** `Core`.
- **Done when:** every value of the truck has a source or the word "judgement", and the comparison runs on GitHub with every change.

## N5. Limits checked by a test

- The [memory check](../performance.md#what-fills-the-memory) becomes part of the tests. It fails when a kind of content goes above its share, and says which.
- Settings that cost a lot without being seen are found the same way: a texture that scripts can read, a model kept twice, a size too large.
- **Done when:** a texture that is too large makes the test fail, and the message names it.

## N6. The driving display

The [look](interface.md) is agreed. Only after N3, and once the [technology](technology.md#t1-buttons-menus-and-driving-display) is chosen. A plan of its own follows then.

## What stays out on purpose

Tyres with width, solid axles, soil and ruts everywhere are the core of the next simulation phase. Each changes how the truck drives, so each gets its own plan and its
own yes **after** N4, one at a time.
