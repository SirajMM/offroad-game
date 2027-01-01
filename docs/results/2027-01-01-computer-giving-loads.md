# Tyres that give way: what presses on the truck's wheels

1 January 2027, on a computer, **without Unity**: two slices of the truck in `Tests.Headless`, stepped 100 times a second as the game does it. Nothing here was driven in the game or on a phone yet.
On trial and switched off; today's tyres are not touched.

## Sinking one step late

The truck worked out how far a wheel sinks after what presses on it, one step late. Six wheels with a weight of their own, the body free to go up and down, to nod and to roll, towed at a steady speed over level ground that keeps tracks.
Mud, deep mud, sand and wet earth, today's sinking and measured soils, three setups (Standard, Road, Mud), empty and with 4,600 kg, 5 to 40 km/h: 288 drives for each kind of axle. `dotnet run -c Release -- giving-sink` prints them all.

How far the load of the worst wheel jumps to and fro with every step (root mean square), at most, and from which speed it is more than 0.5 kN:

| Ground | Before, wheels one by one | Before, solid axles | Before, rear pair | Sinking together with the load, all three |
|---|---|---|---|---|
| mud, today's sinking | 3.8 kN, 40 km/h | 4.1 kN, 40 km/h | 3.8 kN, 40 km/h | 0.03 kN |
| mud, measured soil | 17.5 kN, 30 km/h | 18.4 kN, 30 km/h | 18.4 kN, 30 km/h | 0.03 kN |
| deep mud, today's sinking | 20.0 kN, 20 km/h | 20.3 kN, 20 km/h | 20.0 kN, 20 km/h | 0.03 kN |
| deep mud, measured soil | 20.7 kN, 15 km/h | 20.4 kN, 15 km/h | 20.5 kN, 20 km/h | 0.03 kN |
| sand | 0.1 kN | 1.4 kN, 40 km/h | 1.1 kN, 40 km/h | 0.03 kN |
| wet earth | 0.03 kN | 0.03 kN | 0.03 kN | 0.03 kN |

In deep mud single wheels left the ground and came down with up to 66 kN.

**It is the length of the step and not the truck:** with steps of 1 ms nothing jumps, and the truck stands where the cured one stands. The empty truck in deep mud, measured soil, Standard, 30 km/h:

| | Jumps | Depth | Held back by, of its weight |
|---|---|---|---|
| before, 10 ms | 13.2 kN | 27.9 cm | 0.251 |
| before, 1 ms | 0.00 kN | 44.0 cm | 0.435 |
| **cured, 10 ms** | 0.00 kN | 44.0 cm | 0.435 |

- **The cure is no help out of deep mud, it is the opposite:** the jumping wheels stood too high and were held back too little. Where they jumped, the truck now stands up to 19 cm deeper and is held back by up to 0.23 of its weight more. In no drive is it held back less by more than 0.004.
- **Where nothing jumped,** in 255 of the 288 drives, depth changes by at most 1.1 cm and holding back by at most 0.006.
- **Wheels that move one by one are cured** (`GivingRocker.Sink`, as under the trailer). **On solid axles and with the rear pair nothing was changed,** although they have the same fault and the same cure works in the slice: their scripted drives are agreed to the bit
  ([D57](../technical-debt.md)).
- **The scripted drive of these tyres will give another number than 1794d1e9.** The drive goes through soft ground: in the kept traces of today's wheels and of the rear pair a wheel is 20 and 22 cm deep. By how much the way changes is for Unity to say.

## The winch cable along the springs

Unity's body weighs as much as the whole truck, its springs carry only what is above the wheels. A pull from outside along the springs therefore counted too little. Seen from the side, without Unity, held by the brakes on firm ground, 40 kN at the truck and 15 kN at the trailer, 15 and 30 degrees up and
down. How much less, or more, the ground carries, as a share of what the cable pulls up or down:

| | Before | Now |
|---|---|---|
| empty truck | 0.74 to 0.77 | 1.000 |
| truck with 4,600 kg | 0.83 to 0.84 | 1.000 |
| empty trailer, on its small wheel | 0.64 to 0.67 | 1.000 |
| trailer with 4,536 kg | 0.83 | 1.000 |

With the cable 30 degrees up, the first axle of the empty truck carries 26.4 instead of 32.6 kN; 30 degrees down, 75.3 instead of 69.5.

The cable between two that both move has to know that they give way more easily now. 66 pairs, up to 75 degrees up and down: its pull goes up and at once down again by at most 894 N, as before (886); if it did not know, by 1,545. The limit of the part `recover-trailer` is 1,500.

## What is left

- **A pull across the springs nods the truck too little.** `dotnet run -c Release -- giving-cable`. A level cable with 40 kN asks for 55 kN m and the wheels of the empty truck give 46; full, 56 and 50. It was so before, and this change does not touch it
  ([D61](../technical-debt.md)).
- A truck that was saved on its cable **with these tyres on** was in balance with the weaker pull. If it no longer is, it is set down on the ground as always and the cable comes off. Files with today's tyres are not concerned.
- Everything in Unity.
