# Water: a first step of A16

**30 December 2026,** for workstreams A and D of the [roadmap](../roadmap.md#a-simulation-engine). **A trial. There is no water in the game,** and none to look
at: only the test `water` fills a level over flat ground. Without water the truck drives to the same bit as before (test `vehicle`, `d65aef70`).

## What is built

- `Core/Wading.cs`: water lifts each part of the truck by the weight of the water it pushes away, and holds it back with the square of its speed against
  the water. So a stream pushes a standing truck, and both pull at the place where the part is.
- The parts come from the description of the truck: its five boxes and its wheels. Lifted, the wheels carry less, and grip goes down by itself.
- An engine that breathes water for half a second stops. Then nothing drives the truck; brake and steering stay. It runs again when it is dried.
- `Runtime/Water`: `Waters`, a level surface over a rectangle, with a current; `TruckInWater`, which pushes the truck.

## Where the values come from

| Value | Figure | Source |
|---|---|---|
| Depth to compare with | 0.76 m | 30 inches without a kit, published for [a 6x6 of this class](https://trucks5ton.tpub.com/TM-9-2320-392-10-1/TM-9-2320-392-10-10051.htm); an [older one](https://trucks5tonops.tpub.com/TM-9-2320-272-10/css/TM-9-2320-272-10_309.htm) gets 78 inches with a kit (both read in a summary of a search, not in the original) |
| Drag coefficient | 1.05 | Usual for a blunt box, from general knowledge, no source looked up |
| How tight each part is, the place of the air intake, half a second | 8 to 78 %, about 1.6 m above the ground | Judged |

## Measured in Unity

Test `water`, 30 December 2026, on a computer, truck without load, 9,500 kg:

| | Measured | Worked out |
|---|---|---|
| Still water of 0.76 m and of 1.20 m | Lifts 1,572 and 2,887 kg off the wheels | The same as the weight of the water pushed away |
| Rolling out from 6.2 m/s in 0.76 m | Loses 2.46 m/s in the first second, on land 0.24 | 2.34 by water, 0.24 by the ground |
| Full throttle, after 12 s | 51 km/h on land, 17 km/h in 0.76 m, 15 km/h in 1.20 m | |
| A stream from the side, 1.2 m deep, brakes on | 1 m/s (4.6 kN) does not move it; 5 m/s (23 kN) carries it 14 m away in 10 s | |

With the air intake under water the engine stops; dried it runs again.

## What is known to be wrong

- Each part is held back as if it stood alone. The rear wheels really run in the wake of the front ones, so the truck is held back **too much.**
- Nothing for the water that has to be set moving with the truck, for waves and for the water the truck pushes ahead of itself.
- How tight cab, bed and frame are never changes; in truth they fill up in time.
- The ground under water keeps its grip.

## What comes next

1. A place for it: a stream or a pond in the ground of the map (D3), with depth from the real ground, and a look of its own.
2. Drying the engine, recovering a truck from the water, and a sign that it gets too deep. These are decisions about the game.
3. A raised air intake as the first part to buy (F3), with the depth it allows.
4. Sound and spray, from the speed of the wheels in the water. The cost on a phone.
