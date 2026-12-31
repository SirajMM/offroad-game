# Water: a first step of A16

**30 December 2026,** for workstreams A and D of the [roadmap](../roadmap.md#a-simulation-engine). **A trial. There is no water in the game.** Only two tests have any: `water` fills a level over flat ground and
`ford` drives through a brook that can be seen. Without water the truck drives to the same bit as before (test `vehicle`, `d65aef70`).

## What is built

- `Core/Wading.cs`: water lifts each part of the truck by the weight of the water it pushes away, and holds it back with the square of its speed against
  the water. So a stream pushes a standing truck, and both pull at the place where the part is.
- The parts come from the description of the truck: its five boxes and its wheels. Lifted, the wheels carry less, and grip goes down by itself.
- **The rear wheels run in the wake** of the front ones, and in a stream from the side those behind in the wake of the others. Which wheel shelters which follows from the direction of the water against the truck.
- **Water that goes along:** when the truck gains or loses speed, half of the water it pushes away has to do so too. Set down somewhere else it does not count.
- **The cab fills** in 90 s to the level outside. The truck stands heavier then, and carries the water out with it until it has run off.
- **The air intake is data:** `Wading.UsualIntake` under the bonnet, `Wading.RaisedIntake` beside the roof, or any other place for `TruckInWater.intake`. While [damage](damage.md) is on trial too, an engine that breathes water is harmed, the more the
  faster it turns.
- An engine that breathes water for half a second stops. Then nothing drives the truck; brake and steering stay. It runs again when it is dried.
- `Runtime/Water`: `Waters`, a level surface over a rectangle, with a current; `InWater`, which pushes a body on wheels, the truck (`TruckInWater`) and a trailer (`TrailerInWater`) in the same way.

## Where the values come from

| Value | Figure | Source |
|---|---|---|
| Depth to compare with | 0.76 m | 30 inches without a kit, published for [a 6x6 of this class](https://trucks5ton.tpub.com/TM-9-2320-392-10-1/TM-9-2320-392-10-10051.htm); an [older one](https://trucks5tonops.tpub.com/TM-9-2320-272-10/css/TM-9-2320-272-10_309.htm) gets 78 inches with a kit (both read in a summary of a search, not in the original) |
| Drag coefficient | 1.05 | Usual for a blunt box, from general knowledge, no source looked up |
| Wake: nearly closed up to 3.25 times the width of the wheel | 3.25 | Excerpt of a study of [cylinders one behind the other](https://flair.monash.edu/publications/pdfs/PaTuSmBuTh_pof_2024.pdf): there the drag of the second one jumps. Beyond it the wake slows down with the root of the distance: general knowledge. How slow it is (60 %) is judged |
| Water that goes along | half of the water pushed away | Exact for a [ball](https://en.wikipedia.org/wiki/Added_mass) (read). For a box somewhat more: no table was found |
| Cab full after 90 s, one tenth of it never; places of the intakes | | Judged |
| How tight each part is, the place of the air intake, half a second | 8 to 78 %, about 1.6 m above the ground | Judged |

## Measured in Unity

Test `water`, 31 December 2026, on a computer, truck without load, 9,500 kg. In brackets as it was the day before, without wake and water that goes along:

| | Measured | Worked out |
|---|---|---|
| Still water of 0.76 m and of 1.20 m | Lifts 1,572 and 2,887 kg off the wheels | The same as the weight of the water pushed away |
| Rolling out from 6.6 m/s in 0.76 m | Loses 1.72 m/s in the first second (2.46 from 6.2 m/s), on land 0.24 | 1.57 by water, 0.24 by the ground |
| Held back in 0.76 m at 4.8 m/s | 11.7 kN | 21.4 kN if each part stood alone |
| Full throttle, after 12 s | 51 km/h on land, 22 (17) km/h in 0.76 m, 17 (15) km/h in 1.20 m | |
| A stream from the side, 1.2 m deep, brakes on | 1 m/s, 3.0 (4.6) kN, does not move it; 5 m/s, 23 kN, carries it 12 (14) m away in 10 s | |
| Standing in 1.9 m | Lifted 4,295 kg, after 100 s 3,777: the cab is full to the level outside, a quarter of it | |
| Set down in water from full speed | No faster than on land | |
| A step of the water, in the editor | 8 µs in 1.2 m; without any water on the map it ends at once | |

With the air intake under water the engine stops; dried it runs again. With the raised intake it runs on in 1.9 m, at 12 km/h. With damage on trial the drowned engine was 53 % broken.

## How it looks

- `Land.CreateFord`: a small land of its own with a winding brook, up to 1.3 m deep, and a gravel road through it, 0.68 m deep at most. No map of the game has it.
- `Runtime/Water/WaterPicture`: the surface lies at the level the physics use. How deep it is at each point comes with the mesh, from the same land the wheels stand on, so the shader needs
  neither a picture of the depth nor a copy of the screen. Both would cost every phone in every picture, and the project has them switched off.
- `Shaders/OffroadWater`: silt that hides the ground with depth, reflection of the sky, small waves that go with the current.
- `Core/Water/Ripples`: waves on a square of 32 m round the truck. Each part of the truck takes its place from the water and gives it back when it moves on, so a standing truck makes
  none and a stream round it does. Only 22 % of that is shown; all of it would be waves of half a metre, which break in real water. Judged by eye.
- Foam and drops at the wheels, from their speed through the water.

Test `ford`, 30 December 2026, on a computer: the picture and the ground agree within 11 cm at 2,221 places (the mesh has a point each metre). The truck gets through at about 16 km/h with
its load; the water lifts up to 1,311 kg. Waves 6 m and more from it are up to 15 cm high. **With and without the picture the drive is the same to the bit,** 3,041 of 3,041 steps.
What the waves cost, and where they should be worked out one day, stands [below](#what-the-waves-cost).

## What the waves cost

31 December 2026. 25 steps a second, on a square of 128 by 128 cells. **Measured on a computer, not on a phone.**

**What was wasted**

- **Smooth water cost as much as waves:** every cell was worked out, whether anything had ever moved or not.
- **It never came to rest.** The outermost ring of cells was not worked out, but the square moves on with the truck, and what lay in that ring stayed there for good and threw waves back. Four minutes after a truck had left, water still stood up to 2 cm high in that ring and moved beside it; without the ring everything is still after a minute.
- **Numbers too small to be normal.** What was left ran down towards 0 without reaching it, and the processor of the computer needs much longer for such numbers: a step in "smooth" water took up to 450 µs, one in the wake of a truck 190.
- **A third of the cells matters** at 16 km/h: elsewhere the water is moved by less than 0.01 mm. At 4 km/h the waves run ahead of the truck, and it is nearly three quarters.
- **A standing truck** gave its water back and took it again in every step, and the same picture was sent to the graphics chip 25 times a second.

**What was done,** all inside Core and the picture of the water, without a package: the outermost ring is always smooth; each row is worked out from its first to its last cell that moves by 0.01 mm or more; a part that keeps its place makes no
wave; smooth water is neither worked out nor sent; cells beside each other share what they read.

| Without the game, .NET 10, µs a step | Before | Now |
|---|---|---|
| Nothing ever moved | 118 | 0 |
| In the wake at 16 km/h | 192 | 33 |
| At 4 km/h | 112 | 54 to 59 |
| Four minutes after the truck has left | 113 to 452 | 0 |

| In the editor, test `ford`, µs | Before | Now |
|---|---|---|
| Standing on the bank: a step of the waves, their picture | 1,359, 388 | 6, not sent |
| The whole drive: a step of the waves, mean of 759 | 1,346 | 140 |
| Their picture, each time it is sent | 384, 748 times | 172, 484 times |
| After the drive, once the water is smooth | 1,354, 380 | 0, not sent |

**The waves look the same.** In made-up drives at 16, 4 and 0.5 km/h and standing, 150 pictures each, no byte of the picture is off by more than one step of 255 where the shader shows them, and one step off are at most 0.6 % of all bytes. At the very edge, which
the shader leaves out, up to seven steps: there the old waves were wrong. A test holds the new way against every cell of the square worked out in the simplest way: 0.4 mm apart at most.

**Where it should go if a phone still finds it dear** is compared in [decision 57](../architecture-decisions.md#57-the-waves-stay-on-the-processor-for-now-the-graphics-chip-comes-next): the graphics chip, not a job with Burst. Nothing of that is built.

## What is known to be wrong

- Frame, cab and bed are held back as if each stood alone; only wheels shelter each other. So the truck is still held back somewhat **too much.**
- Nothing for waves and for the water the truck pushes ahead of itself, and no blow when it drives into deep water.
- Only the cab fills. What has run in counts at the middle of the cab and does not slosh.
- The ground under water keeps its grip.

## What real water in the game still needs

- `TruckInWater`, and `TrailerInWater` for a trailer, on the vehicles of a map that has water. Today only tests put them there.
- A saved game that knows a drowned engine and how full the cab is. Otherwise a restart dries the truck.
- Grip under water: the wheels ask only for the ground. Wet stones and a muddy bed need values of their own, with a source.
- Ruts and mud under water, and loose cargo that floats.

## What comes next

1. A place for it: a stream or a pond in the ground of a real map (D3). How it looks needs the owner's yes.
2. Drying the engine, recovering a truck from the water, and a sign that it gets too deep. These are decisions about the game.
3. A raised air intake as the first part to buy (F3), with the depth it allows.
4. Sound. The cost on a phone, and the material in a build: the test looks the shader up by its name, which works in the editor only.
5. Dust still flies from wheels that are under water, the truck does not get wet or clean, and the ground at the edge is not darker. Nothing bends behind the surface.
6. The level is flat everywhere. A stream that runs downhill needs more than one.
