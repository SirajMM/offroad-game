# Tyres that bend: A9, a plan and a first calculation

**31 December 2026, built on 1 January 2027,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). On trial and off: Settings, TRUCK, "Tyres that bend", only together with the
[tyres that give way](tyre-contact.md). The footprint is used by the measured soils on trial. `BendingTyreTests` and `BendingSideTests` hold it against measured tyres. It goes on from the [first plan](tyres.md#a9-tyres-that-bend).

## What the trial does

| | Without it | With it | From |
|---|---|---|---|
| Stiffness of a tyre to the side | 200 kN/m at any pressure | 230 at 3.2 bar, 202 at 2.4, 153 at 1 | **Measured at 3 bar:** 223.1. How it goes with the air: judgement |
| Where the ground carries the truck that is pushed to the side | Under the middle of the wheel | As far aside as the tyre gives: 2 cm at 0.2 g in a bend with logs, 8 to 11 cm on the lower wheels just before it tips | Force over that stiffness |
| Rolling resistance added by less air, share of the load | 0.0044 at 2.4 bar, 0.0120 at 1 | 0.0012 and 0.0063 | **Measured law,** on a share that is judgement |
| Everything along the truck, grip, sinking | As today | The same | |

**What follows, worked out** with [a calculation of its own](../results/2026-12-31-computer-weight-and-tipping.md#on-solid-axles), not with the code of the game, at 3.2 bar: the truck tips **2.5 to 3.0 degrees sooner**.

| | Tips at, stiff side | Tips at, side that bends |
|---|---|---|
| Empty | 41.2 degrees, 0.88 g | 38.7, 0.80 |
| Logs, 2.9 t | 36.7, 0.75 | 34.0, 0.68 |
| Stone blocks, 4.6 t | 36.1, 0.73 | 33.1, 0.65 |

## In the game

Measured in Unity on the computer, 1 January 2027, with the standard setup, which has 2.4 bar; so the side is softer than in the table above, 202 kN/m. Tipping against the [calculation of its own](../results/2026-12-31-computer-weight-and-tipping.md#on-solid-axles), which takes the values of the truck but solves it in its own way; the limit stayed 1.5 degrees. The truck tips **2.8 to 3.5 degrees sooner.**

| Solid axles, truck tips at | Stiff side, game / by hand | Side that bends, game / by hand |
|---|---|---|
| Empty | 41.6 / 41.3 degrees | 38.7 / 38.4 |
| Radio parts, 0.65 t | 40.1 / 39.9 | 37.3 / 37.0 |
| Supplies, 1.8 t | 38.2 / 37.9 | 35.4 / 35.0 |
| Fuel drums, 1.85 t | 38.2 / 37.9 | 35.4 / 34.9 |
| Logs, 2.9 t | 37.0 / 36.7 | 34.0 / 33.7 |
| Rock samples, 3.2 t | 36.4 / 36.2 | 33.4 / 33.1 |
| Stone blocks, 4.6 t | 36.5 / 36.1 | 33.0 / 32.7 |

| With logs | Stiff side | Side that bends |
|---|---|---|
| Across 20 degrees: the wheels above carry, solid axles / without | 30.0 / 29.4 kN | 27.6 / 27.1 kN |
| The same, creeps in five seconds | 0.5 / 0.7 mm | 0.1 / 0.0 mm |
| Bend of 25 m at 27 km/h, 0.20 g: leans, solid axles / without | 1.00 / 1.31 degrees | 1.04 / 1.40 |
| The same, front wheels turned | 11.5 degrees | 11.5 |

- Every wheel carries what was worked out, at most 0.1 % off. Given back by a saved game it stays where it stood.
- **Switched off nothing is left behind:** the same drive of ten seconds gives the same bits before and after, and today's wheels do not notice the setting.
- The first form of that test failed, and the test was at fault: also without ever bending, the same drive came out differently when the truck was only moved to its start (`MoveTo`), because steering, contacts and the rounding of its place come from the drive before. It is now given back twice with `Restore`, drives twice before the tyres bend, and has to match to the bit each time.
- **Checksums as before this change:** the scripted drive d65aef70; tyres that give way 1794d1e9, with solid axles 6bd57497, with the rear pair 48bc89aa.

## What is missing today

Pressure changes grip, rolling and sinking by set shares (`Softness`). The tyre that gives way knows how far it is pressed in, but its load always comes up under the middle of the wheel, and its side is as stiff with little air as with much.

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

## Rolling: the rule of the first plan was wrong

The first plan took the loss for each kilo from how far the tyre is pressed in for each metre of footprint. That makes a tyre with four times the load lose twice as much **for each kilo.** Measured tyres do not.

[Pillai](https://nopr.niscpr.res.in/bitstream/123456789/9315/1/IJEMS%2011(5)%20406-412.pdf), 2004 (read), ran two radial truck tyres, 11R22.5 and 295/75R22.5, on a drum:

| | Measured | Rule of the trial | Rule of the first plan |
|---|---|---|---|
| 17, 33, 200 and 300 % more load, loss more by | 16, 32, 195 and 307 % | at most 1.7 % off | up to 97 % off |
| Loss against pressure, power of (1 / pressure) | 0.53 and 0.50 | 0.50 | 0.35 at 8 bar, 0.19 from 3.2 to 1 |

- **Chosen:** the loss goes with the load, and with one over the root of the pressure. So it is *not* worked out from how far the tyre is pressed in, as the step was first named. Pillai's own formula has the same shape as the first rule, and finds that its parts cancel out over the load.
- A fifth less air is 12 % more. A [tyre maker](https://www.continental-tires.com/us/en/products/truck/resources/insights/the-importance-of-rolling-resistance-for-fleets/) speaks of about 6 (excerpt only). The measurement counts more here; the two do not agree.
- **Carried on, not measured:** the loads were tried at 4.8 to 8.3 bar; over which pressures the power was found stands only in a figure. Two small farm tyres on concrete at 1 to 3 bar ([paper](https://www.mdpi.com/2076-3417/12/4/2251), its table of lines, read by a tool) scatter between powers of about 0.24 and 0.72.
- **Judgement:** the tyre's own share at road pressure is 0.008, all of what the list of grounds has for dry asphalt. On soft ground nothing is added, as today.

## Our wheel, worked out

2,067 kg on it, 0.40 m wide.

| | 3.2 bar | 2.4 bar | 1.0 bar |
|---|---|---|---|
| Pressed in | 34 mm | 39 mm | 51 mm |
| Area, half / the whole / one and a half times the load | 530 / 891 / 1,207 cm² | 578 / 972 / 1,317 cm² | 696 / 1,171 / 1,587 cm² |
| Load over area, usual load | 228 kPa | 209 kPa | 173 kPa |
| Side: measured at 3 bar, with the air as up and down by judgement | 230 kN/m | 202 kN/m | 153 kN/m |
| Moves aside at a sideways force of half its load | 44 mm | 50 mm | 66 mm |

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

## The side: one spring, not two

The plan wanted a second spring behind the tread, half as stiff as the tyre up and down. Then a measured one was found, and it speaks against that.

The University of Pretoria pulled a standing trailer on two Michelin 16.00 R20 XZL aside, at 3 bar: **223.1 kN/m** for a tyre ([paper](https://repository.up.ac.za/bitstreams/f083a6c7-7e70-4adb-97fa-270d6b3a70fb/download), read, section 4). It is an off-road truck tyre, the nearest to ours that anybody published, but larger. At how
much load is not said.

- That is the **whole tyre,** tread and side together. Our one spring, 200 kN/m, was always called that of the tread, but it is as soft as a whole tyre. A second one behind it would count the side twice: 120 kN/m at 3.2 bar, about half of what was measured.
- So nothing is added to the force. The one spring gets the measured stiffness, and what was missing is the other half: **the rim moves off the rubber, and the load comes up beside its middle.**
- In a long bend the tyre holds as much at the same slip as before, because that is the tread's doing: a softer tyre only rolls further until its force is there.
- A figure of 115 to 140 kN/m that a search gives for a 315/80 R22.5 is from a [paper about a car tyre](https://pdfs.semanticscholar.org/582d/8185c182464d556ce2710f863bfee6d10cb5.pdf), 235/55 R19. Not used.

**What is not known: how soft the side gets with little air.** The range at 1 bar, from as soft as that tyre gets up and down (47 %) to no softer at all, with springs and height as at 3.2 bar:

| At 1 bar | 104 kN/m | **153, in the trial** | 223 |
|---|---|---|---|
| Empty tips at | 35.9 degrees | **37.5** | 38.7 |
| 4.6 t of stone tips at | 29.8 degrees | **31.7** | 33.0 |
| Moves aside at 0.3 g, 4.6 t | 67 mm | **45 mm** | 31 mm |

## What the same tyre says about the rest

The Pretoria group also pressed that tyre on a plate and on glass ([paper](https://repository.up.ac.za/server/api/core/bitstreams/0bd8388d-b0d8-4f09-8ca0-6216661bfafd/content), read, tables 1 and 3). Nothing was changed for it; the trial tyres have to stay as they are while they are compared.

| | Measured, 16.00 R20 | The trial |
|---|---|---|
| Pressed in by 20.3 kN at 3 and at 1 bar | 37 and 67 mm | 35 and **51** mm |
| Rubber on the ground, 1 against 3 bar, mean of five loads | 1.47 times | **1.29** times |
| Side force for a small slip, 23 kN on the wheel | 272 kN/rad | **107** ([today's too](../reference-data.md)) |
| Relaxation length: that over the stiffness to the side, worked out there too | 1.2 to 1.6 m | **0.4 to 0.5 m** |

So with little air our tyre is still too stiff up and down, and its tread gives side force far too slowly for the slip. Both are values of the truck, for [the owner](open-decisions.md#82-tyres-nearer-to-a-measured-one).

## What a step costs

Worked out without Unity, .NET on the computer, one tyre in one of the four parts of a step: 13 ns before, 15 ns with it. For six wheels about 0.05 µs a step. Moving the load aside is a few products more for each wheel and was not measured by itself. No new state, no smaller step, nothing more in a saved game. On a phone: open.

## Did the truck of the test driver really tip over?

Once, on 31 December, the driver of `interface-slice-calm` put the truck with 2.9 t on its side in the first bend after the logging camp. **Speed, bend and slope do not do that.** Worked out on the real land with the rules of that driver, both ways out of the camp, 630 starts up to 20 degrees askew
and up to 4.5 m beside the middle, 75 to 150 m each:

| | Worst | Tips at |
|---|---|---|
| Sideways g from the bend | 0.06 | 0.73 |
| Slope of the ground and bend together, usual start | about 5 degrees | 36 |
| The same, worst start, with one side on the bank from the beginning | 22 degrees | 36 |

It drives at most 4.5 m/s on a road, and the first bend has a radius of 27 m on the way on and 41 m on the way back. **To tip, the wheels of one side have to be at least 1.5 m beyond the edge of the road, up the bank or down the fill,** and at many places even that is not enough. The driver of the test gets there only when nobody steers: up to 3 s are harmless, at 4 s one drive of 378 tips, at 6 s 60.

**So it was no property of truck or road. What took it off the road is not proven:** the record of that run is gone. The calculation knows no trees, stones or collisions, and no swinging of the body. The test leaves the truck rolling without steering for half a second at a picture, which is too short by itself. From now on the driver of the tests writes
down where, how fast and how far beside the road it tips over, once.

## How it is built

| Step | What | State |
|---|---|---|
| 1 | Area by the rule above; rolling loss by the measured law | Area in the measured soils, loss in `BendingTyre.RollingTorque` |
| 2 | The side: one stiffness, as measured, no second spring | `BendingTyre.Step`, `Hold`, `Standing` |
| 3 | The load moves with the side | `TruckController.Bending` |
| 4 | `Softness` goes, for tyres on trial only | Open: grip and sinking still use it |

Ways left aside: a ring on springs (FTire and others) is more exact but needs many parts for each wheel and steps far below 10 ms; a tyre of finite elements is no choice for a phone. Why it is a choice of its own: [decision 64](../architecture-decisions.md#64-a-tyre-has-one-spring-to-the-side-and-the-load-follows-it).

**Not in it:** the trailer, whose tyres are stiff. Trucks without a driver. The tyre does not turn itself straight (no aligning moment), and does not press harder on one edge.

## What has to be found or decided

1. A footprint in soil below 2.2 bar. On glass there is one now, above.
2. The stiffness to the side at another pressure than 3 bar, and at a known load.
3. **For the owner:** [does it feel right?](open-decisions.md#81-tyres-that-bend)
