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
| Area, half / the whole / one and a half times the load | 530 / 891 / 1,207 cm² | 578 / 972 / 1,317 cm² | 696 / 1,171 / 1,587 cm² |
| Load over area, usual load | 228 kPa | 209 kPa | 173 kPa |
| Side, up to here half as stiff as up and down: **judgement** | 298 kN/m | | 198 kN/m |
| Moves aside at a sideways force of half its load | 34 mm | | 51 mm |

## How the footprint grows with load and with less air

First step, in the headless tests only (`BendingTyreTests`, 31 December). Until now two rules for the area contradicted each other: by the round shape it grew by a fifth from 3.2 to 1 bar, by load over pressure nearly threefold.
Now there are measurements to decide it: [report 0-4361-1](https://library.ctr.utexas.edu/hostedPDFs/tti/0-4361-1.pdf) of the Texas Transportation Institute (read: tables 2.3 to 2.7, equations 4.1 to 4.6) printed six truck tyres at
13 to 106 kN and 2.2 to 10 bar and gives a line for each. Five are used, 172 combinations of load and pressure; the line of the sixth, 295/75 R22.5, bends upwards at high pressure and is left out.

**The rule:** area goes with load to the power of ¾ and with stiffness, which follows the pressure, to the power of -⅔.

| Rule | Usually off | At most |
|---|---|---|
| **Load ^ ¾, stiffness ^ -⅔** | **4.2 %** | 22 % |
| Round shape alone | 8.6 % | 41 % |
| Load over pressure, as in the trial | 16.2 % | 88 % |

- **At 2.2 instead of 6.9 bar,** the lowest that was printed: 1.50 times the area; measured 1.50 (11R22.5) and 1.44 (10.00-20).
- The two powers are fitted, not derived. Leaving out any one tyre moves them by 0.05 at most. A first try, a third of the one rule and two thirds of the other, fitted the high pressures and gave 1.74 at 2.2 bar; it was dropped.
- **Size:** for the 11R24.5, the one tyre in both reports, at most 16 % off. The reports themselves are up to 25 % apart for that size, so nothing here is more exact than that.
- An [older report](https://library.ctr.utexas.edu/digitized/TexasArchive/phase2/386-1-CTR.pdf) with eight tyres says the same: half as much load again gives 30 to 35 % more area (the rule: 36 %), half as much pressure again takes 8 to 20 % (the rule: 15 %, from 5.2 to 7.6 bar).
- **For our wheel** letting the air out from 3.2 to 1 bar gives **31 % more ground,** not nearly three times as much.

**Where it ends:** road tyres on steel. Below 2.2 bar the rule is carried on, not measured. The size at the usual load comes from the shape and a stiffness that is judgement. An off-road tyre stands on its lugs, so less rubber touches a hard
floor, and more of it in soft ground.

**What it says about the soils on trial:** `SoilBed` lets the whole straight line that a round wheel cuts carry, 1,550 cm² for our wheel at 3.2 bar. On a hard floor 0.66 of that length touches, 891 cm². In soft ground the soil rises to meet
the tyre and more may carry; how much, no source says yet. If it is less than all, wheels in measured soils sink too little on firm ground.

## How it would be built

| Step | What | Touches |
|---|---|---|
| 1 | Area by the rule above and rolling loss from how far it is pressed in, in `TyreGive`; only with the tyres on trial. **Worked out and held against measurements, not in the game** | `Core/Contact` |
| 2 | The side as a second spring behind the tread, in one stiffness: no new state, no smaller step. At 100 steps a second it comes to rest (calculated) | `Core/Wheel`, as a tyre of its own, as damage does it |
| 3 | The load moves with the side: the truck leans further and tips a little sooner | `TruckController.Giving` |
| 4 | `Softness` goes, for tyres on trial only | `Core/Wheel` |

Ways left aside: a ring on springs (FTire and others) is more exact but needs many parts for each wheel and steps far below 10 ms; a tyre of finite elements is no choice for a phone.

## What has to be found or decided

1. A footprint of a 14.00 R20 or a like tyre between 1 and 2.2 bar, best in soil. Above that road tyres are measured now. Without it step 1 must stay on trial.
2. A measured stiffness of a truck tyre to the side. Searched for, not found.
3. **For the owner:** the truck will sway more and sit lower with little air. That is a change of how it feels.
