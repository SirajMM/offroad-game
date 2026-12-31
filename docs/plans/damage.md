# Damage of the truck: A10

**On trial, switched off.** 31 December 2026, for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). No prices and no costs of repair: that is for the owner. The damage of cargo is another thing and stays as it is.

## What there was

From the code: nothing breaks. The simulation knows all that is needed: load on each wheel, engine speed, slip and torque of the clutch, and Unity gives the push of everything the body hits.

## What is built

`Core/Harm.cs` has the rules and knows no Unity. `TruckDamage` hands it the blows. Each part goes from 0, whole, to 1, broken. Harm adds up and stays until `Repair`.

| Part | Broken by | Then |
|---|---|---|
| Engine | a blow at the front; too fast; water it breathes while it turns | up to 60 % less torque; broken, it pulls nothing |
| Gearbox and clutch | a blow from below; heat of a slipping clutch | the clutch carries up to 80 % less and slips |
| Spring, damper and rod of a wheel | a peak of load; a blow close to the wheel | up to a quarter less spring and nine tenths less damper; a steered wheel points up to 4 degrees to its own side |
| Tyre of a wheel | the rim touching the ground, sooner with little air: today's wheels know it from a peak of load, [tyres that give way](#tyres-that-give-way) from how far they are pressed in | loses its air: softer, lower, rolls hard and pulls to its side |

- **A blow** is the speed that the whole truck loses within 0.05 s, push divided by weight. Harm grows with its square, as energy does.
- **A peak of load** counts once, by its highest value, however many steps it lasts.
- **Set down by hand,** by a recovery or a load, the truck takes no harm for 2 s.
- **A whole truck drives the same to the bit** with the trial on: it gets back its own values, not copies.

## What it covers and what not

From the code, 1 January 2027.

| | Covered | Not covered |
|---|---|---|
| Engine | blow at the front, too fast, water | heat of its own, oil |
| Gearbox, clutch | blow from below, heat of slipping | differentials, shafts, axles |
| Springs, dampers, rods | today's wheels: load, blow beside the wheel | tyres that give way and solid axles: neither break nor act |
| Tyres | today's wheels: load; tyres that give way, on solid axles or not: how far they are pressed in | a cut in the side by a sharp edge, a tyre that comes off its rim at low pressure, one that gets hot |
| Brakes | nothing | heat, and that they fade |
| Trailer | nothing | everything |
| Body, cab, winch, cable | nothing | everything |
| Afterwards | it drives accordingly | saved game, picture, sound, repair |

**Why tyres that give way came next:** it was the first limit this plan named, the ground is felt there already, and it needs no new judged number. Left for later: springs on those wheels, which need the damper and spring of each wheel in
three places that solve the balance; the saved game, described below; brakes, which need a model of their heat.

## Tyres that give way

On trial like all of this, and only together with that trial. The contact with the ground knows how far a tyre is pressed in at its highest point, measured towards the hub (`TyreTouch.Pressed`). When that passes the way to the rim, 23 cm, the tyre is cut.
Load alone cannot tell: slowly pressed down, the rim is reached at

| Times the usual load | 3.2 bar | 1.2 bar |
|---|---|---|
| Level ground | 16.5 | 9.5 |
| Log 30 cm thick, half in the ground | 7.4 | 4.3 |
| Stone 15 cm wide and long, 12 cm high | 6.4 | 3.7 |
| The same 25 cm high | 1.5 | 0.8 |

- **A cut tyre is lower by itself:** it loses its air, and less air lets it in further, 6.8 cm instead of 3.4 without any. Today's wheels need a smaller radius for that, which is judgement.
- **How much is cut** follows the share of the way to the power of 1.5, as force grows with depth on level ground. The worst case, twice that at which the rim touches, is the judged one of today's wheels.
- **It says nothing about how sharp a thing is.** An edge that cuts the side of a tyre long before the rim touches is not in it.
- **Evidence:** the stiffness against pressure is [published](tyres.md). The way to the rim is judgement. That little air makes such cuts likelier follows from the model here; no source that could be read says so for trucks or gives a figure.

One wheel with a sixth of 12.4 t rolls over it at 3, 10, 20 and 30 km/h, without Unity (`RimTests`):

| | 3.2 bar | 0.8 bar |
|---|---|---|
| Hump of 15 cm, 1.2 m long | 43 to 65 % of the way to the rim | 55 to 77 % |
| Log 30 cm thick, half in the ground | 32 to 56 % | 44 to 67 % |
| Stone 12 cm high | 61 to 66 % | 71 to 75 % |
| Stone 20 cm high, at six speeds from 3 to 30 km/h | nothing cut | up to 8 % cut |
| Stone 25 cm high | 8 to 35 % cut | 23 to 38 % cut |

Of stones this wide, those from 19 cm cut a tyre with little air, and from 21 cm one with road pressure. The figures jump by some per cent from one speed to the next, because the tyre feels the ground at 45 points and a stone falls between them now more, now less.

In the game, part `damage`, 1 January 2027, empty truck, 9.5 t:

| | Tyres that give way | Solid axles |
|---|---|---|
| Humps of 15 cm at 11 km/h | 56 % of the way to the rim, nothing cut | the same |
| Stone 25 cm high under the left wheels at 11 km/h | 117 %, worst tyre 21 % cut, right side whole | 118 %, 22 % |
| Fall of 4 m on level ground | 113 %, worst tyre 15 % cut | the same |
| Front tyre flat: its middle, once the truck stands | 2.5 cm lower | 2.5 cm lower |
| 9 s flat out, front tyre flat | 3.4 m to that side, 3.8 m less far | 3.5 m, 3.9 m |

- **It pulls to its side far more than on today's wheels,** 3.4 m against 0.4 m. Here it keeps nearly its whole load, 19.5 of 21.5 kN, and rolls hard under it. Today's flat wheel gets 18 cm smaller, so its spring should press it less; that load was not measured. How hard a flat tyre rolls is judgement on both.
- **It swings longer.** Dropped from 1.8 m, the load of the front wheel is calm to 0.1 kN about 8 s later on whole tyres, and 12 to 14 s later with a flat one. It does come to rest. Whether a real truck swings that long is not known.
- **A fall of 4 m cuts tyres less than today's wheels say,** 15 % against 100 %: the force there is worked out from the load alone.

## Ways compared

| Way | Judgement |
|---|---|
| **A state for each part, worked out from what the simulation has** | **Chosen.** Few numbers to save, testable without Unity, no cost while whole |
| One number for the whole truck, as for cargo | Simple, but a broken tyre and a broken engine would feel alike |
| Bodies and joints that break off | Another truck model and other physics; for the picture perhaps, later |

## Where the values come from

| Value | Figure | Evidence |
|---|---|---|
| Blow that does no harm | 1.1 m/s | read: 2.5 miles an hour, at which [the rule for bumpers of cars](https://www.law.cornell.edu/cfr/text/49/581.5) allows no harm to lamps, cooling and body. It is for cars. No figure for trucks was found |
| Pressure and how far a tyre is pressed in | 0.034 m at the usual load | [tyres](tyres.md) and [tyre contact](tyre-contact.md) |
| Damper: half of it gone matters | 20 % longer braking | excerpt: [test from 80 km/h](https://yadda.icm.edu.pl/baztech/element/bwmeta1.element.baztech-a5a86717-564b-4662-af1f-91077e0767d8/c/konieczny_braking_tp_2_2018.pdf). It says only that the effect is real |
| Engine beyond its highest speed is damaged | no figure | excerpt: [valves no longer close in time](https://www.motor.com/magazine-summary/trouble-shooter-may-2009/) |
| Everything else: worst blow, loads, 1.1 times the engine speed, heat of the clutch, how much each part loses | in `DamageModel` | **judgement** |

## Without Unity

`DamageTests`: what each limit does by hand; a blow counts the same in one step or in four; harmed parts slow the truck from 53 to 44 km/h (engine half broken), 33 (clutch burnt) and 48 (one tyre flat) after 15 s; nonsense in a saved state is
made harmless. A step costs 0.03 µs whole and 0.06 µs with everything broken, on a computer, without garbage.

## Driven in Unity

Part `damage`, 31 December 2026, on a computer, truck with all its logs for practice:

| | Seen | Broken |
|---|---|---|
| Flat out and braking | 1.8 times the usual load on a wheel | nothing |
| Humps of 15 cm at 11 and 22 km/h | 4.2 and 4.7 times | nothing |
| The scripted drive of 40 s (`breaking-vehicle`) | 4.5 times, 76 % of what the rim needs, clutch 9 K warmer; it runs into something with a blow of 7.8 m/s | engine 75 % |
| Wall at 4, 11, 22 and 36 km/h | blows of 0.8, 3.0, 6.0 and 9.8 m/s | engine 0, 10, 44 and 100 % |
| Fall of 0.3, 1, 2 and 4 m | 2.5, 4.6, 9.9 and 14.2 times | springs 0, 0, 17 and 45 %; tyres 0, 0, 59 and 100 % |

| 9 s flat out on gravel, hands off | Speed | Aside |
|---|---|---|
| Whole | 37 km/h | 0.0 m |
| Engine half broken, clutch burnt | 30 and 24 km/h | 0.0 m |
| Rod bent on the left | 37 km/h | 11.3 m to the left |
| Front tyre flat, left or right | 35 km/h | 0.4 m to that side |

## What a saved game would keep

`TruckController.Damage.Harm`, a `TruckHarm`: `Engine`, `Gearbox`, and `Springs` and `Tyres` with one number for each wheel, all from 0 to 1. Missing or empty means whole, so old files need nothing. Read it back with
`LetBreak(true, harm)`; what cannot be is made harmless there. Today nothing saves it: after a restart the truck is whole. The heat of the clutch is not kept.

## Limits

- Springs and rods count for today's wheels, not for the tyres that give way or solid axles on trial, and nothing counts for the trailer. With those on, springs and rods take no harm and what they had does nothing
  (`DamageModel.SpringsBreak`, held by the test `damage`); engine and gearbox break as ever, and tyres [in their own way](#tyres-that-give-way).
- The nearest wheel suffers from a blow only within 1.2 m of its middle.
- An engine turned too fast by a slope needs a gearbox that holds the gear; the automatic one changes up before.
- Nothing is seen of it: no dents, no smoke. A flat tyre keeps its round shape in the picture and stands up to 18 cm in the ground; with tyres that give way about 3 cm deeper than a whole one.

## For the owner to decide

1. Whether trucks shall break at all, and how much. The limits are judgement and made to be changed in one place, `DamageModel`.
2. What a repair costs, where it is done and whether a broken truck can be towed.
3. Whether a broken engine ends a job.
