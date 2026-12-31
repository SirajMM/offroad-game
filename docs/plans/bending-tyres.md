# Tyres that bend: A9, a plan and a first calculation

**31 December 2026,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). **Nothing of it is in the game.** The rules stand in `BendingTyreTests`, held against measured tyres. It builds on the
[tyre that gives way](tyre-contact.md), which is on trial, and goes on from the [first plan](tyres.md#a9-tyres-that-bend).

## What is missing today

Pressure changes grip, rolling and sinking by set shares (`Softness`). The trial knows how far the tyre is pressed in, and an area from load and pressure, which only the soil on trial asks for. The side of the tyre is stiff.

## What a measured tyre does

A radial 11R24.5 on a steel plate, from a [report of the Texas transport department](https://library.ctr.utexas.edu/digitized/texasarchive/phase2/1190-2F.pdf) of 1989 (read: tables 4.11, B.4, B.7, B.8). Its wheel is about as large as ours, which is
an assumption: the report does not give the diameter.

| Pressure, load | Stiffness | Footprint, length and area | Worked out |
|---|---|---|---|
| 6.55 bar, 26.7 and 35.6 kN | 806 kN/m | 245 and 283 mm, 417 and 467 cm² | length within 1.7 %, area within 4.2 % |
| 7.58 bar, the same | 879 kN/m | 234 and 270 mm, 384 and 469 cm² | |

- **Length** = 0.66 of the straight line that a stiff wheel would cut out of the ground when it is pressed in as far. **Area** = 0.886 x width x length. Both shares come from these four measurements.
- Area as load / (pressure + 0.3 bar), as in the trial, is up to 11.9 % off.
- 15 % more air made two tyres 9 and 14 % stiffer; the line of the trial says 10.5 %.
- **Rolling:** what a tyre loses goes with how far it is pressed in for each metre of footprint. A fifth less air gives 8 % more; [published for truck tyres](https://www.continental-tires.com/us/en/products/truck/resources/insights/the-importance-of-rolling-resistance-for-fleets/)
  is about 6 % (excerpt).

## Our wheel, worked out

2,067 kg on it, 0.40 m wide.

| | 3.2 bar | 2.4 bar | 1.0 bar |
|---|---|---|---|
| Pressed in | 34 mm | 39 mm | 51 mm |
| Area by its shape | 891 cm² | 949 cm² | 1,084 cm² |
| Area by load and pressure | 579 cm² | 751 cm² | 1,560 cm² |
| Side, up to here half as stiff as up and down: **judgement** | 298 kN/m | | 198 kN/m |
| Moves aside at a sideways force of half its load | 34 mm | | 51 mm |

**The two rules for the area do not agree** outside of the pressures that were measured. By its shape the footprint grows by a fifth from 3.2 to 1 bar, by load and pressure nearly threefold. Real off-road tyres lie between them, and nobody
can say where without a measurement below 4 bar. This decides how much letting air out helps in mud, so it must not be guessed.

## How it would be built

| Step | What | Touches |
|---|---|---|
| 1 | Length, area and rolling loss from how far it is pressed in, in `TyreGive`; only with the tyres on trial | `Core/Contact` |
| 2 | The side as a second spring behind the tread, in one stiffness: no new state, no smaller step. At 100 steps a second it comes to rest (calculated) | `Core/Wheel`, as a tyre of its own, as damage does it |
| 3 | The load moves with the side: the truck leans further and tips a little sooner | `TruckController.Giving` |
| 4 | `Softness` goes, for tyres on trial only | `Core/Wheel` |

Ways left aside: a ring on springs (FTire and others) is more exact but needs many parts for each wheel and steps far below 10 ms; a tyre of finite elements is no choice for a phone.

## What has to be found or decided

1. A load table or a footprint of a 14.00 R20 or a like tyre between 1 and 4 bar. Without it step 1 must stay on trial.
2. A measured stiffness of a truck tyre to the side. Searched for, not found.
3. **For the owner:** the truck will sway more and sit lower with little air. That is a change of how it feels.
