# Why the loaded trailer trembled, 30 and 31 December 2026

[D33](../technical-debt.md) of the debt list. On a computer, branch `trial/night-sim`. **Nothing of this was measured on a phone.** The trailer is on trial and switched off.

**In short:** a wheel in soft ground sank by the load of a spring whose damper answers to that same sinking, one step late. So it pressed hard and lightly in turn with every step. Now both are worked out
together. The sideways force of the tyres, which the debt list suspected, has nothing to do with it.

## How it was measured

- **In the game,** test `towing-tremble`: truck and trailer with 3.2 t down the Sand Pit, about 4,600 steps. Every step writes down speed, roll, hook, and for each wheel load, spring, damper, bar, sideways
  force, slip angle and sinking, in `tremble.csv`.
- **To and fro** of a value is (now - 2 x one step ago + two steps ago) / 4. A value that jumps by as much up as down with every step gives half of that jump; anything a body does by itself gives almost
  nothing. "Usual" is the root of the mean square.
- `towing-tremblewhy` drives the same way again with one suspect changed at a time.
- **Without Unity,** `TrailerTrembleTests`: four wheels, rocker, bar and a body that can go up and down, sideways and roll, on level ground.

## Which suspect it was

The trailer as it was (`c90aff3`), to and fro with every step, usual:

| Changed | Sideways, 1.3 m up | Wheel loads tilt it by | Sideways tyre force tilts it by |
|---|---|---|---|
| **Nothing** | **0.770 g** | **50.0 kNm** | 0.7 kNm |
| Tread a quarter as stiff | 0.701 g | 45.7 | 0.7 |
| No anti-roll bar | 0.743 g | 48.3 | 0.6 |
| Load 0.6 m lower | 0.241 g, but goes up and down instead | 15.9 | 0.6 |
| Half the dampers | 0.048 g | 3.2 | 0.1 |
| No dampers | 0.011 g | 0.7 | 0.2 |
| Wheels sink a tenth | 0.016 g | 1.0 | 0.1 |
| Wheels do not sink | 0.011 g | 0.7 | 0.1 |

- It needs **both** dampers and sinking. Tyres and bar hardly matter; the load only decides whether it rolls or bounces.
- The loads of the wheels go between about 30 kN and nothing, left and right in turn. What they tilt by explains 97 % of the roll (correlation 0.996).
- It grows with speed: nothing at 1 to 2 m/s, 0.26 g at 2 to 3, 0.82 at 3 to 4, 0.97 at 4 to 5.

## The cause

The wheel sinks by its load. That lets the spring out, and in one step of 10 ms the damper takes a sinking of a millimetre for 0.1 m/s. The wheel is pressed less, so in the next step it sinks less, the damper
presses more, and so on. Worked out for one wheel, it overshoots more each time when

> share x (1 + softness x (spring + 2 x damper / step)) > 2

with share = (speed / radius + 1.5 while it still settles) x step, and softness = depth / load of the ground. For the trailer in sand (8.4e-6 m/N, 325 kN/m, damper 1.6 to 2.4 MN/m per step) that is
from 1.6 to 3.5 m/s on, which is where it was measured.

**A shorter step does not help:** share gets smaller as damper / step gets larger. A tenth of the step still jumped by 76 kN without Unity.

## What was done

- `TyreModel.StepSink` has a second form, used by the trailer only: the load that is left once the wheel has sunk is worked out in the same step, from what the spring answers (`SuspensionModel.Answer`). No force is
  smoothed, no damper changed, no step or solver touched. The depth it settles at is the same: 160.5 mm, before 160.5 where nothing trembled, 160.3 worked out.
- A wheel sinks no further than its own spring still reaches. The rocker pressed wheels down whose spring was at its end; they lost the ground and came back with a blow.

## After it

The same drive, 3.2 t down the Sand Pit, usual and most:

| To and fro with every step | Before | After |
|---|---|---|
| Sideways, 1.3 m up, while all wheels stay on the ground | 0.82 g usual | **0.013 g** |
| Sideways, 1.3 m up, all steps | 0.770, 1.18 g | 0.041, 0.32 g |
| Roll | 0.055, 0.084 rad/s | 0.004, 0.030 rad/s |
| Wheel loads tilt it by | 50.0, 77.0 kNm | 2.7, 21.1 kNm |
| Hook sideways | 3.8, 7.0 kN | 0.2, 4.3 kN |
| At 4 to 5 m/s, sideways | 0.973 g | 0.024 g |
| A wheel leaves the ground | 445 times | 149 times |

Wheels that do not sink at all give 0.011 g, so the first line is as low as it can be on this road.

- `towing-tremble` asked for less than 0.03 g while the wheels stay down, less than 0.1 g in all steps, and that it arrives. The trailer of before misses all but the last by far.
- Up and down the sand with every load, and the Forest Track both ways (`towing-sand`, `towing-road1`): the same roads can and cannot be driven as before, within a second.

- **Without Unity:** calm on every soft ground, empty and loaded, at 1 to 8 m/s, 144 drives. The old way jumps in the same test.
- **It sinks deeper at speed than it did.** While it trembled the wheels were without load half of the time and sank 115 to 119 mm instead of 160. So it rolls harder in deep sand now, as its weight asks for.

- **The cargo on the trailer** was told the mean of two steps, because rock samples were lost by the trembling. That is taken out again: with each step as it is all eight jobs are delivered and paid
  (`towing-jobs`), no cargo less than 99 % whole. The rock samples come nearest to harm, on this very road: strained up to 1.12, where damage begins at 1.

## What was left of it: another fault

The 0.041 g over all steps came from the 149 times a wheel left the ground, on the humps at the top and bottom. One axle hung there at the end of its springs, with 1 kN in them, while the other carried 33.
The rocker of the simulation still gave both the same half. So the hanging wheel was pressed down, left the ground, and came back with a blow of 25 kN on its damper, every 5 to 10 steps. A real rocker comes to
its stop there ([D34](../technical-debt.md)).

**Solved on 31 December** (`94ae096`, branch `trial/night-sim-2`): the rocker moves the springs instead of sharing out the force. Both carry the same until it meets its stop, 31 mm of a wheel's way
([where that comes from](../plans/trailer.md)); then the hanging wheel has only what its own spring gives, and nothing at the end of its reach. In the air it keeps the depth of the hollow below it.
The same drive again:

| To and fro with every step, usual and most | After the first cure | With the new rocker |
|---|---|---|
| Sideways, 1.3 m up, all steps | 0.041, 0.32 g | **0.010, 0.15 g** |
| Roll | 0.004, 0.030 rad/s | 0.001, 0.019 rad/s |
| Wheel loads tilt it by | 2.7, 21.1 kNm | 0.7, 9.7 kNm |
| Hook sideways | 0.2, 4.3 kN | 0.1, 2.3 kN |
| A wheel leaves the ground | 149 times | **9 times** |

`towing-tremble` now asks for less than 0.03 g in all steps, which the trailer before missed. Without Unity (`TrailerRockerTests`): over humps of 0.5 m in sand and mud the wheels leave the ground 848 times in 36
drives, before 5,263; the shape of the humps alone makes 504 of them.

## The truck

Its wheels use the first form of `StepSink`, with the same late answer. **That was not changed, and the truck is the same to the bit:** the scripted drive ends with `d65aef70`. On the way, the first version of
this fix had put both forms into one method. The tests without Unity called that the same; in Unity the drive ended with `14153229`, because its compiler rounded in other places. That is why there are two methods.

Measured on the truck alone, wheel loads to and fro in kN, usual, both sums (all up and down, left against right) together:

| Setup, load | 1 to 2 m/s | 2 to 3 | 3 to 4 | 4 to 5 |
|---|---|---|---|---|
| Sand, Standard, 2.4 bar, empty | 0.1 | 2.4 | 28.1 | **49.9** |
| Sand, Standard, 2.4 bar, 3.2 t | 1.6 | 0.6 | 30.7 | **46.6** |
| Sand, Road, 3.2 bar, empty | 0.9 | 32.0 | 50.2 | 54.7 |
| Sand, Mud, 1.0 bar, empty | 0.0 | 2.1 | 1.3 | 1.2 |
| Sand, Mud, 1.0 bar, 3.2 t | 0.0 | 1.3 | 1.1 | 1.2 |
| Forest Track, the deepest mud, Standard, empty | 11.0 | 39.4 | 28.0 | - |
| Forest Track, the deepest mud, Mud, 2.9 t | - | - | 10.3 | - |

So the truck has the same fault from about 3 m/s in loose sand and in deep mud, much less when it runs with little air. The empty truck weighs 93 kN, and most of it is left against right. What it would mean to cure it:
the truck would press and grip steadily there, with hard tyres sink deeper at speed and roll harder, so sand and mud would drive differently, and the scripted drive would end with another checksum. That is a change of
how the truck drives and **needs the owner's yes** ([D35](../technical-debt.md)). Since 31 December it can be tried: [before and after](../plans/steady-sinking.md).
