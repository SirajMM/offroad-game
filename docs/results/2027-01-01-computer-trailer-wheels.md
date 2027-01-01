# What the wheels of the trailer do in soft ground

1 January 2027, on a computer. Two sources, kept apart: **in the game** (Unity, parts `towing-wheels` and `trailer-wheels`, commit 0cb61d0) and **a slice without Unity** (`dotnet run --project Tests.Headless -- trailer-wheels`), four wheels, rocker, bar and a nodding body over level ground at 1.5 m/s with 2.4 bar.
Nothing was measured on a phone. [What was built](../plans/trailer-wheels.md).

## What a player meets: the trailer behind the truck, in the game

The trailer runs in the track of the truck's six wheels. What holds it back, as a share of what its wheels carry and in kN, trailer with 4,536 kg, today's tyres:

| Ground | Ruts off, as the game is now | Ruts on | Ruts on, measured soils |
|---|---|---|---|
| mud | 0.146, 11.8 kN | the same | **0.070, 5.8 kN** |
| deep mud | 0.263, 21.2 kN | the same | **0.103, 8.5 kN; the truck sticks after 20 of 40 m** |
| wet earth, Forest Track | 0.082, 6.8 kN | 0.070, 5.8 kN | **0.067, 5.6 kN** |
| sand, Sand Pit Climb, downwards | 0.192, 15.0 kN | 0.153, 12.1 kN | **0.133, 10.4 kN** |

Empty, in the same order of columns: mud 0.143 and 0.070, deep mud 0.257 and 0.101 (stuck after 29 m), wet earth 0.066, 0.068 and 0.065, sand 0.148, 0.140 and 0.127. Tyres that give way change none of these by more than 0.002.

- **Mud keeps its tracks whatever the setting says:** every mud hole of the game is a `MudField`. Roads keep them only with ruts on.
- **With ruts off, on the roads every wheel treads untouched ground,** the truck's second and third axle as well as the trailer's. That is how the game is now, for both; the code is the same.
- **Measured soils always come with ruts.** No setting gives one without the other. So the high figures below for ground that keeps no tracks (0.601 in mud) are **not met behind the truck**. A wheel comes near them only where it leaves the truck's track, such as in a tight bend or pushed backwards; that was not measured.
- **Behind the truck the trial makes the trailer easier to pull, not harder,** in all four. The truck has pressed the ground down already; that a track holds back so much less is [judgement](../plans/soil-pressure.md).

## The trailer alone in soft ground

The truck stands on hard ground ahead and pulls. In the game, measured soils, today's tyres, 4,536 kg, beside the slice without Unity:

| Ground | Ground keeps tracks: rear wheels in the front ones' track | Slice | Ground keeps none: each wheel in untouched ground | Slice |
|---|---|---|---|---|
| sand | 0.222, 17.8 kN | 0.223 | 0.296, 23.3 kN | 0.296 |
| wet earth | 0.116, 9.4 kN | 0.116 | 0.155, 12.6 kN | 0.156 |
| mud | 0.348, 27.3 kN | 0.348 | 0.601, 45.1 kN | 0.612 |
| deep mud | 0.481, 37.1 kN | 0.493 | 0.694, 51.3 kN | 0.718 |

The first run of the check had only the right half: its strip was a plain block, which keeps no tracks. It read 0.601 where the table without Unity said 0.336, and both were right, for two different cases. One more thing was wrong in the slice: the hook pulls above the ground and so takes weight off the wheels. With that in it says 0.348.

## Before and after, without Unity

Each cell: share, kN, depth of front and rear wheels. "In the track" is a track as deep as **one** wheel of the truck with 20.3 kN presses it, by the law of that column. "Before" is also what the trailer did behind a truck on measured soils.

| Ground | Load | | Before | Measured soil | Measured soil and tyres that give way |
|---|---|---|---|---|---|
| sand | 0 kg | trailer alone, no tracks kept | 0.158, 6.4 kN, 7.4 and 7.4 cm | 0.290, 11.5 kN, 9.3 and 9.3 cm | 0.289, 11.4 kN, 9.3 and 9.3 cm |
| sand | 0 kg | trailer alone, tracks kept | 0.141, 5.8 kN, 7.5 and 7.5 cm | 0.222, 8.9 kN, 9.4 and 11.1 cm | 0.222, 8.9 kN, 9.4 and 11.1 cm |
| sand | 0 kg | in the track | 0.158, 6.4 kN, 14.8 and 14.9 cm | 0.111, 4.5 kN, 14.1 and 14.8 cm | 0.111, 4.5 kN, 14.1 and 14.8 cm |
| sand | 4,536 kg | trailer alone, no tracks kept | 0.223, 17.8 kN, 14.7 and 14.7 cm | 0.296, 23.3 kN, 13.1 and 13.1 cm | 0.296, 23.3 kN, 13.1 and 13.1 cm |
| sand | 4,536 kg | trailer alone, tracks kept | 0.191, 15.4 kN, 14.7 and 14.7 cm | 0.223, 17.8 kN, 13.2 and 15.7 cm | 0.223, 17.8 kN, 13.2 and 15.7 cm |
| sand | 4,536 kg | in the track | 0.158, 12.8 kN, 14.9 and 14.9 cm | 0.137, 11.1 kN, 15.8 and 17.5 cm | 0.137, 11.1 kN, 15.8 and 17.5 cm |
| wet earth | 0 kg | trailer alone, no tracks kept | 0.066, 2.7 kN, 1.7 and 1.7 cm | 0.157, 6.3 kN, 3.3 and 3.3 cm | 0.157, 6.3 kN, 3.3 and 3.3 cm |
| wet earth | 0 kg | trailer alone, tracks kept | 0.062, 2.6 kN, 1.7 and 1.7 cm | 0.117, 4.8 kN, 3.3 and 3.9 cm | 0.117, 4.8 kN, 3.3 and 3.9 cm |
| wet earth | 0 kg | in the track | 0.066, 2.7 kN, 3.4 and 3.4 cm | 0.058, 2.4 kN, 5.2 and 5.4 cm | 0.058, 2.4 kN, 5.2 and 5.4 cm |
| wet earth | 4,536 kg | trailer alone, no tracks kept | 0.081, 6.6 kN, 3.5 and 3.5 cm | 0.156, 12.6 kN, 4.9 and 4.9 cm | 0.156, 12.5 kN, 4.9 and 4.9 cm |
| wet earth | 4,536 kg | trailer alone, tracks kept | 0.074, 6.1 kN, 3.5 and 3.5 cm | 0.116, 9.4 kN, 4.9 and 5.9 cm | 0.116, 9.4 kN, 4.9 and 5.9 cm |
| wet earth | 4,536 kg | in the track | 0.066, 5.4 kN, 3.5 and 3.5 cm | 0.071, 5.8 kN, 5.9 and 6.5 cm | 0.071, 5.8 kN, 5.9 and 6.5 cm |
| mud | 0 kg | trailer alone, no tracks kept | 0.143, 5.8 kN, 8.0 and 8.0 cm | 0.343, 13.4 kN, 9.0 and 9.0 cm | 0.343, 13.4 kN, 9.0 and 9.0 cm |
| mud | 0 kg | trailer alone, tracks kept | 0.125, 5.1 kN, 8.0 and 8.1 cm | 0.236, 9.4 kN, 9.3 and 11.0 cm | 0.236, 9.4 kN, 9.3 and 11.0 cm |
| mud | 0 kg | in the track | 0.143, 5.8 kN, 16.0 and 16.0 cm | 0.070, 2.8 kN, 30.5 and 30.5 cm | 0.070, 2.8 kN, 30.5 and 30.5 cm |
| mud | 4,536 kg | trailer alone, no tracks kept | 0.214, 17.1 kN, 15.8 and 15.8 cm | 0.612, 46.6 kN, 28.0 and 30.2 cm | 0.611, 46.6 kN, 27.7 and 30.3 cm |
| mud | 4,536 kg | trailer alone, tracks kept | 0.178, 14.3 kN, 15.9 and 15.9 cm | 0.348, 27.4 kN, 28.5 and 30.5 cm | 0.348, 27.3 kN, 28.1 and 30.5 cm |
| mud | 4,536 kg | in the track | 0.143, 11.6 kN, 16.0 and 16.0 cm | 0.070, 5.6 kN, 30.5 and 30.5 cm | 0.070, 5.6 kN, 30.5 and 30.5 cm |
| deep mud | 0 kg | trailer alone, no tracks kept | 0.254, 10.2 kN, 16.9 and 16.9 cm | 0.381, 14.8 kN, 9.2 and 9.2 cm | 0.381, 14.8 kN, 9.2 and 9.2 cm |
| deep mud | 0 kg | trailer alone, tracks kept | 0.216, 8.7 kN, 17.0 and 17.0 cm | 0.271, 10.7 kN, 9.5 and 11.3 cm | 0.271, 10.7 kN, 9.5 and 11.3 cm |
| deep mud | 0 kg | in the track | 0.256, 9.7 kN, 34.2 and 34.2 cm | 0.117, 4.4 kN, 40.8 and 41.8 cm | 0.108, 4.1 kN, 40.8 and 41.3 cm |
| deep mud | 4,536 kg | trailer alone, no tracks kept | 0.402, 31.5 kN, 31.6 and 34.7 cm | 0.718, 54.3 kN, 32.2 and 35.8 cm | 0.716, 54.1 kN, 31.8 and 35.9 cm |
| deep mud | 4,536 kg | trailer alone, tracks kept | 0.329, 26.0 kN, 31.9 and 35.0 cm | 0.493, 38.7 kN, 36.9 and 43.9 cm | 0.492, 38.6 kN, 36.8 and 43.8 cm |
| deep mud | 4,536 kg | in the track | 0.271, 21.4 kN, 34.2 and 37.2 cm | 0.131, 10.3 kN, 41.1 and 44.0 cm | 0.131, 10.3 kN, 41.3 and 44.0 cm |

Against published shares for whole vehicles ([list](../reference-data.md)): sand 0.2 to 0.4, before 0.14 to 0.19, now 0.22. Wet earth 0.04 to 0.08, before 0.06 to 0.07, **now 0.12, above it:** the truck has the same, [D42](../technical-debt.md). Mud 0.1 to 0.35, which is judgement: now 0.24 to 0.35 with tracks kept. Deep mud, the same range:
**now up to 0.49, above it,** as the truck, D43. Nothing was turned to come closer.

- **One wheel alone, in fresh ground with the same load, does what the truck's does.** Now to a thousandth. Before, the usual load its sinking is counted by was 15,500 N and the truck's 15,533, 0.2 % apart. So today's trailer has no fault of its own here. What was wrong: on measured soils the truck followed them and its trailer did not.
- **Before, load hardly counted in mud:** 0.125 to 0.178 of the weight for the trailer alone. Now 0.236 to 0.348, because clay gives way.
- **In the track of the truck it is the other way round,** as the game shows above.
- **Tyres that give way change next to nothing on level soft ground.** They count over stones and edges.

## Calm

How far the load of all four wheels jumps to and fro with each step of 10 ms; 4 soils, empty, 3.2 t and full, 1.0 and 3.2 bar, 1 to 43 km/h:

| | Most |
|---|---|
| Measured soil, today's wheels | 144 N; as a share 0.30 %, 127 N for the empty trailer |
| Tyres that give way | 41 N; as a share 0.07 %, for the empty trailer |
| Tyres that give way, sinking worked out after the load, as the truck has it on these tyres | **66,000 N,** in mud and deep mud from about 16 km/h, one setup from 7 |

So the trailer works out load and sinking together. The third line is for the trailer's weight and springs; the truck was not measured.

## Over humps, tyres that give way

Gravel, a hump every 2.1 m. What a wheel carries, least and most, kN, with steps of 10 ms and of 1 ms:

| | 10 ms | 1 ms |
|---|---|---|
| 3 cm, full, 8 m/s | 13.9 to 29.5 | 14.4 to 29.2 |
| 8 cm, full, 4 m/s | 7.6 to 34.0 | 7.4 to 33.3 |
| 8 cm, full, 8 m/s | 1.9 to 49.1 | 3.9 to 41.4 |
| 8 cm, empty, 8 m/s | 0 to 57.1 | 0 to 43.8 |

Where wheels leave the ground, the game's step makes the blow up to 30 % harder than it is. That is the price of 100 steps a second, and it was not smoothed away.

## The hook

With wheels that move by themselves Unity's body is heavier along its springs than what they carry. Left alone, the hook would carry 1.53 times its share under an empty trailer and 1.21 times under a full one (worked out). In the game, on level ground, N:

| | Today's tyres | Tyres that give way | [Worked out by hand](../plans/trailer.md#measured-in-unity) |
|---|---|---|---|
| empty | 3,079 | 3,161 | 3,278 |
| 4,536 kg | 6,064 | 6,074 | 6,514 |

All wheels carry 100.00 % of the weight, the hook is calm within 1 N, and changing the wheels while rolling is felt with at most 0.30 g.

Tried and left: giving the body the weight of its wheels by how it went faster one step ago. The hook is right by itself then, but the empty trailer rocked from side to side on hard ground and did not stop.

## Today's trailer, to the bit

With both trials off, `trailer` was run on the code before (1114a0f) and after (3b899f2), and every step written down: 35,326 steps with place, speed, turning and mass of the trailer, place and speed of the truck, and load, sinking, speed, forces and spring of each wheel, 70 figures. **All are the same to the bit,** with and without the line that lets the trailer follow the truck.

The one number the check prints for the whole way is **ea9759c3**: in seven runs of the code before (four of it as it was, three with something added to the check: the record, ruts and pressure, a line in the log) and in all five of the new code.
**Open:** the first two runs of the old code, at 10:05 and 10:07, had printed 22c95290, with the same figures in every line. The same order of runs in the same copy did not bring it back. Ruled out: the change, the ruts and pressure the check now sets, one line more in the check, the change from one commit to the other.
Whether the trailer steps before or after the truck does change the number (ce39403e before, ea9759c3 after), but gives neither time the old one. Until the cause was found a day later, the number could be compared only between runs made one after the other.

**Found on 2 January 2027: it is the check, not the game.** `trailer` was recorded step by step until two runs gave different numbers, ea9759c3 and 22c95290. They are the same to the bit for 34,625 steps and part in the one in which the trailer is unhooked at the end:
the trailer then falls 0.000001 m/s slower in one than in the other. Unity takes a destroyed joint away only at the end of the picture. Until then `Uncouple` has freed it, so it holds nothing, but Unity still counts with it, and that shows in the last bits.
How many steps that lasts depended on how many the computer still put into that one picture: five in the first run, none in the other. In play it cannot be noticed, so nothing in the game was changed.

The check now takes one step for each picture, and draws as many pictures as the computer can. **Six runs, one of them held at 60 pictures a second, all give 283afa86**, in about 30 s instead of 90. So from now on one run is enough to compare, and a different number means a different drive. The older numbers of this part, ea9759c3
and those of its forms on trial, cannot be compared with the new ones ([D60](../technical-debt.md)).

## Not run

The jobs with a loaded trailer on measured soils (`towing-jobs`), a wheel beside the truck's track, anything on a phone.
