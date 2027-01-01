# What the wheels of the trailer do in soft ground

1 January 2027, worked out on a computer **without Unity**: a slice of the trailer with four wheels, rocker, bar and a body that nods round the hook and rolls, pulled over level ground at 1.5 m/s with 2.4 bar. Nothing here was seen in the game or measured on a phone.
The laws are those of the game's own code (`Core`); body, hook and ground are a model of the test. Again with `dotnet run --project Tests.Headless -- trailer-wheels`. [What was built](../plans/trailer-wheels.md).

## Before and after

Each cell: what holds the trailer back as a share of what its wheels carry, in kN, and how deep front and rear wheels stand. "In the track" is a track as deep as a wheel of the truck with 20.3 kN presses it, by the law of that column. "Before" is also what the trailer did behind a truck on measured soils.

| Ground | Load | | Before | Measured soil | Measured soil and tyres that give way |
|---|---|---|---|---|---|
| sand | 0 kg | fresh | 0.142, 5.9 kN, 7.7 and 7.7 cm | 0.222, 9.2 kN, 9.6 and 11.4 cm | 0.222, 9.2 kN, 9.6 and 11.4 cm |
| sand | 0 kg | in the track | 0.158, 6.6 kN, 14.8 and 14.9 cm | 0.112, 4.7 kN, 14.1 and 14.8 cm | 0.112, 4.7 kN, 14.1 and 14.8 cm |
| sand | 4,536 kg | fresh | 0.194, 16.1 kN, 15.2 and 15.2 cm | 0.222, 18.5 kN, 13.4 and 16.0 cm | 0.222, 18.5 kN, 13.4 and 16.0 cm |
| sand | 4,536 kg | in the track | 0.160, 13.3 kN, 15.2 and 15.2 cm | 0.138, 11.5 kN, 15.9 and 17.6 cm | 0.138, 11.5 kN, 15.9 and 17.6 cm |
| wet earth | 0 kg | fresh | 0.062, 2.6 kN, 1.8 and 1.8 cm | 0.117, 4.9 kN, 3.4 and 4.0 cm | 0.117, 4.9 kN, 3.4 and 4.0 cm |
| wet earth | 0 kg | in the track | 0.066, 2.7 kN, 3.4 and 3.4 cm | 0.058, 2.4 kN, 5.2 and 5.4 cm | 0.058, 2.4 kN, 5.2 and 5.4 cm |
| wet earth | 4,536 kg | fresh | 0.074, 6.2 kN, 3.5 and 3.5 cm | 0.116, 9.7 kN, 5.0 and 5.9 cm | 0.116, 9.7 kN, 5.0 and 5.9 cm |
| wet earth | 4,536 kg | in the track | 0.066, 5.5 kN, 3.5 and 3.5 cm | 0.071, 5.9 kN, 5.9 and 6.5 cm | 0.071, 5.9 kN, 5.9 and 6.5 cm |
| mud | 0 kg | fresh | 0.126, 5.2 kN, 8.2 and 8.2 cm | 0.243, 10.1 kN, 10.0 and 11.9 cm | 0.243, 10.1 kN, 10.0 and 11.9 cm |
| mud | 0 kg | in the track | 0.143, 5.9 kN, 16.0 and 16.0 cm | 0.070, 2.8 kN, 30.5 and 30.5 cm | 0.070, 2.8 kN, 30.5 and 30.5 cm |
| mud | 4,536 kg | fresh | 0.182, 15.1 kN, 16.4 and 16.4 cm | 0.336, 27.6 kN, 28.8 and 30.5 cm | 0.336, 27.6 kN, 28.6 and 30.5 cm |
| mud | 4,536 kg | in the track | 0.145, 12.1 kN, 16.4 and 16.4 cm | 0.070, 5.6 kN, 30.5 and 30.5 cm | 0.070, 5.6 kN, 30.5 and 30.5 cm |
| deep mud | 0 kg | fresh | 0.220, 9.2 kN, 17.7 and 17.7 cm | 0.280, 11.6 kN, 10.4 and 12.4 cm | 0.280, 11.6 kN, 10.4 and 12.4 cm |
| deep mud | 0 kg | in the track | 0.256, 9.9 kN, 34.2 and 34.2 cm | 0.117, 4.4 kN, 40.8 and 41.8 cm | 0.108, 4.2 kN, 40.8 and 41.3 cm |
| deep mud | 4,536 kg | fresh | 0.339, 28.0 kN, 33.1 and 36.6 cm | 0.477, 39.4 kN, 38.4 and 44.0 cm | 0.478, 39.5 kN, 38.0 and 44.0 cm |
| deep mud | 4,536 kg | in the track | 0.273, 22.4 kN, 34.2 and 37.7 cm | 0.131, 10.4 kN, 41.2 and 44.0 cm | 0.130, 10.4 kN, 41.3 and 44.0 cm |

Against published shares for whole vehicles ([list](../reference-data.md)): sand 0.2 to 0.4, before 0.14 to 0.19, now 0.22. Wet earth 0.04 to 0.08, before 0.06 to 0.07, **now 0.12, above it:** the truck has the same, [D42](../technical-debt.md). Mud 0.1 to 0.35, which is judgement: now 0.24 to 0.35. Deep mud, the same range:
**now up to 0.48, above it,** as the truck, D43. Nothing was turned to come closer.

- **One wheel alone, in fresh ground with the same load, does what the truck's does.** Now to a thousandth. Before, the usual load its sinking is counted by was 15,500 N and the truck's 15,533, 0.2 % apart. So today's trailer has no fault of its own here. What was wrong: on measured soils the truck followed them and its trailer did not.
- **Before, load hardly counted in mud:** 0.126 to 0.182 of the weight. Now 0.243 to 0.336, because clay gives way: the loaded trailer holds back with 27.6 kN where it was 15.1.
- **In the track of the truck it is the other way round.** In mud the loaded trailer now holds back with 5.6 kN where it was 12.1: the truck has pressed the soft layer down to what is below it, and the trailer presses nothing any more. Straight behind the truck it rolls easier than before, beside the track much harder. The rule for
  repeated passes is [judgement](../plans/soil-pressure.md).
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

With wheels that move by themselves Unity's body is heavier along its springs than what they carry. Left alone, the hook would carry 1.53 times its share under an empty trailer and 1.21 times under a full one (worked out). With what was built: 3,278 and 6,514 N, as [worked out by hand](../plans/trailer.md#measured-in-unity), and it comes to
that from one side, without swinging. **That is a model of Unity's joint, not Unity's joint.**

Tried and left: giving the body the weight of its wheels by how it went faster one step ago. The hook is right by itself then, but the empty trailer rocked from side to side on hard ground and did not stop.

## Not run

Anything in Unity: that today's trailer and truck are the same to the bit, the joint, the switch while driving, saved games, the jobs.
