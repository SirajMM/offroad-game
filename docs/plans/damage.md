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
| Tyre of a wheel | a peak of load at which the rim touches the ground, sooner with little air | loses its air: softer, lower, rolls hard and pulls to its side |

- **A blow** is the speed that the whole truck loses within 0.05 s, push divided by weight. Harm grows with its square, as energy does.
- **A peak of load** counts once, by its highest value, however many steps it lasts.
- **Set down by hand,** by a recovery or a load, the truck takes no harm for 2 s.
- **A whole truck drives the same to the bit** with the trial on: it gets back its own values, not copies.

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

- Springs and tyres count for today's wheels, not for the tyres that give way or solid axles on trial, and not for the trailer. With those on, springs, rods and tyres take no harm and what they had does nothing
  (`DamageModel.WheelsBreak`, held by the test `damage`); engine and gearbox break as ever. Until 31 December a high load went on breaking tyres there, and the drivetrain felt a flat one that the ground did not.
- The nearest wheel suffers from a blow only within 1.2 m of its middle.
- An engine turned too fast by a slope needs a gearbox that holds the gear; the automatic one changes up before.
- Nothing is seen of it: no dents, no smoke. A flat tyre keeps its round shape in the picture and stands up to 18 cm in the ground.

## For the owner to decide

1. Whether trucks shall break at all, and how much. The limits are judgement and made to be changed in one place, `DamageModel`.
2. What a repair costs, where it is done and whether a broken truck can be towed.
3. Whether a broken engine ends a job.
