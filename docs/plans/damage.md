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

