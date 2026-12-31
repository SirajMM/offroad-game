# Tyres that bend: A9, a plan and a first calculation

**31 December 2026,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). **Only the footprint is in the code,** for the measured soils on trial (`TyreGive`, `SoilBed`); all else is worked out only. `BendingTyreTests` holds it against measured tyres. It builds on the
[tyre that gives way](tyre-contact.md), which is on trial, and goes on from the [first plan](tyres.md#a9-tyres-that-bend).

## What is missing today

Pressure changes grip, rolling and sinking by set shares (`Softness`). The trial knows how far the tyre is pressed in. The side of the tyre is stiff.

**Corrected:** this plan said that the soil on trial takes the area from load over pressure. It never did. That rule stood in the code and only a test asked for it; `SoilBed` took the whole length that the round shape of the tyre cuts.

## What a measured tyre does

A radial 11R24.5 on a steel plate, from a [report of the Texas transport department](https://library.ctr.utexas.edu/digitized/texasarchive/phase2/1190-2F.pdf) of 1989 (read: tables 4.11, B.4, B.7, B.8). Its wheel is about as large as ours, which is
an assumption: the report does not give the diameter.

| Pressure, load | Stiffness | Footprint, length and area | Worked out |
|---|---|---|---|
| 6.55 bar, 26.7 and 35.6 kN | 806 kN/m | 245 and 283 mm, 417 and 467 cm² | length within 1.7 %, area within 4.2 % |
| 7.58 bar, the same | 879 kN/m | 234 and 270 mm, 384 and 469 cm² | |

- **Length** = 0.66 of the straight line that a stiff wheel would cut out of the ground when it is pressed in as far. **Area** = 0.886 x width x length. Both shares come from these four measurements.
- Area as load / (pressure + 0.3 bar), a rule that stood in the code unused, is up to 11.9 % off.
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

Until now two rules for the area contradicted each other: by the round shape it grew by a fifth from 3.2 to 1 bar, by load over pressure nearly threefold.
Now there are measurements to decide it: [report 0-4361-1](https://library.ctr.utexas.edu/hostedPDFs/tti/0-4361-1.pdf) of the Texas Transportation Institute (read: tables 2.3 to 2.7, equations 4.1 to 4.6) printed six truck tyres at
13 to 106 kN and 2.2 to 10 bar and gives a line for each. Five are used, 172 combinations of load and pressure; the line of the sixth, 295/75 R22.5, bends upwards at high pressure and is left out.

**The rule:** area goes with load to the power of ¾ and with stiffness, which follows the pressure, to the power of -⅔.

| Rule | Usually off | At most |
|---|---|---|
| **Load ^ ¾, stiffness ^ -⅔** | **4.2 %** | 22 % |
| Round shape alone | 8.6 % | 41 % |
| Load over pressure | 16.2 % | 88 % |

- **At 2.2 instead of 6.9 bar,** the lowest that was printed: 1.50 times the area; measured 1.50 (11R22.5) and 1.44 (10.00-20).
- The two powers are fitted, not derived. Leaving out any one tyre moves them by 0.05 at most. A first try, a third of the one rule and two thirds of the other, fitted the high pressures and gave 1.74 at 2.2 bar; it was dropped.
- **Size:** for the 11R24.5, the one tyre in both reports, at most 16 % off. The reports themselves are up to 25 % apart for that size, so nothing here is more exact than that.
- An [older report](https://library.ctr.utexas.edu/digitized/TexasArchive/phase2/386-1-CTR.pdf) with eight tyres says the same: half as much load again gives 30 to 35 % more area (the rule: 36 %), half as much pressure again takes 8 to 20 % (the rule: 15 %, from 5.2 to 7.6 bar).
- **For our wheel** letting the air out from 3.2 to 1 bar gives **31 % more ground,** not nearly three times as much.

**Where it ends:** road tyres on steel. Below 2.2 bar the rule is carried on, not measured. The size at the usual load comes from the shape and a stiffness that is judgement. An off-road tyre stands on its lugs, so less rubber touches a hard
floor, and more of it in soft ground.

## In the soils on trial

Since 31 December `SoilBed` asks this rule how much of the tyre lies flat (`TyreGive.FlatOn`): as much as it takes until the tyre pushes no harder than the ground. Before, the whole straight line that a round wheel cuts counted, 1,550 cm² for our
wheel at 3.2 bar instead of 891.

**What follows:** under its usual load our tyre presses with 228 kPa at 3.2 bar and still with 173 at 1 bar. Our two clays give way at about 95 to 100 kPa. So there the ground yields before the tyre does: the tyre stays nearly
round and sinks nearly as a stiff wheel, whatever its pressure. Depths and drives before and after: [soil-pressure](soil-pressure.md#changed-on-31-december-the-printed-footprint).

**Held against a measured rut.** McDonald and others pulled a forest tyre 600/55-26.5 through a bin of clay in 1996 ([paper](https://webharvest.gov/peth04/20041024114800/http:/www.srs.fs.usda.gov/pubs/rpc/1998-09/rpc_98sep_52.pdf), read; the
cross-section of the rut read off its figure 1). By how much the rut gets smaller from 3.8 to 1 bar:

| Load | Measured, cross-section | This rule, depth, lean and heavy clay | Before |
|---|---|---|---|
| 20 kN | 27 % | 27 and 26 % | 65 and 74 % |
| 40 kN | 33 % | 32 and 33 % | 49 and 50 % |

- **So the way before made far too much of letting air out.** It is one tyre in one clay, firmer than ours. Its radius, 0.667 m, and that its stiffness goes with the air as ours does are assumptions; depth is held against
  cross-section. That it fits to a point is partly luck.
- A [forwarder of 38 t](https://www.silvafennica.fi/pdf/366) on 750/45-30.5 left ruts of 5.2, 4.5 and 4.7 cm after two passes at 300, 450 and 600 kPa: no difference that could be told from chance (read). Less air helps less than is often said.
- A [review for forest machines](https://helda.helsinki.fi/server/api/core/bitstreams/f76aeb7a-bf28-4143-ae1e-b0bfaaa62ba3/content) (read) has tyres still pressing with over 200 kPa at 100 kPa of air, as ours does.
- **Not settled:** the soil rises to meet the tyre, so more may carry than touches a hard floor; how much, no source says. And whether Bekker's formula still holds for a wheel in as deep as a third of its height; no source was found that says how
  deep it goes.

## How it would be built

| Step | What | Touches |
|---|---|---|
| 1 | Area by the rule above and rolling loss from how far it is pressed in, in `TyreGive`. **The area is in, for the measured soils on trial;** the rolling loss is worked out only | `Core/Contact` |
| 2 | The side as a second spring behind the tread, in one stiffness: no new state, no smaller step. At 100 steps a second it comes to rest (calculated) | `Core/Wheel`, as a tyre of its own, as damage does it |
| 3 | The load moves with the side: the truck leans further and tips a little sooner | `TruckController.Giving` |
| 4 | `Softness` goes, for tyres on trial only | `Core/Wheel` |

Ways left aside: a ring on springs (FTire and others) is more exact but needs many parts for each wheel and steps far below 10 ms; a tyre of finite elements is no choice for a phone.

## What has to be found or decided

1. A footprint of a 14.00 R20 or a like tyre between 1 and 2.2 bar, best in soil. Above that road tyres are measured now. Without it the area must stay on trial.
2. A measured stiffness of a truck tyre to the side. Searched for, not found.
3. **For the owner:** the truck will sway more and sit lower with little air. That is a change of how it feels.
