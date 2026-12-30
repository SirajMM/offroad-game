# Steady sinking of the truck's wheels, in the game and switched off

**31 December 2026,** workstream A, for [D35](../technical-debt.md). **Provisional and switched off:** it changes how the truck drives in sand and mud, so the owner decides, by the tables below.
On a computer, in the editor. Nothing of this was measured on a phone.

## What is wrong today

A wheel in soft ground sinks by the load of its spring. That lets the spring out, and its damper answers to that same movement one step late. So the wheel presses hard and lightly in turn, a hundred times a second.
The trailer had [the same fault](../results/2026-12-30-computer-trailer-trembling.md) and is cured. The truck has it in sand and mud from about 3 to 4.5 m/s, in deep mud already from 1.5 m/s with road tyres.

## What the trial does

How deep a wheel sinks and what its spring still presses then are worked out together in one step, as for the trailer. Nothing is smoothed; no spring, damper, ground or step is changed.

`TruckController.SteadySinking`, a property Unity does not store, false in every build. Line "Soft ground" under CONTROLS in the settings of development builds (LOADS is full); `steady-` before the name of a test.
Off, the scripted drive ends with `d65aef70` as before.

## Before and after

### On level ground, at steady speeds

Test `sinking`: 18 kinds of truck and ground, five speeds each, 90 drives with it and 90 without. "Jumps": how far the loads of the wheels go to and fro with every step, the worst of the five speeds. Depth and what holds
the truck back, as a share of its weight, at 4.5 m/s asked for. Setups: Standard 2.4 bar, Road 3.2, Mud 1.0. Today → on trial.

| Ground, setup, load | Jumps | Depth | Holds back | Flat out |
|---|---|---|---|---|
| Sand, Standard, empty | 58 → 0.7 kN | 11.6 → 11.4 cm | 20.5 → 20.1 % | 6.8 → 7.6 m/s |
| Sand, Standard, 3.2 t | 26 → 0.8 kN | 15.4 → 15.2 cm | 23.0 → 22.8 % | 3.4 → 4.0 m/s |
| Sand, Road, empty | 90 → 0.5 kN | 11.8 → 13.0 cm | 20.4 → 21.8 % | 4.2 → 7.0 m/s |
| Sand, Road, 3.2 t | 110 → 0.5 kN | 13.0 → 17.4 cm | 21.1 → 24.9 % | 4.0 → 4.5 m/s |
| Sand, Mud, empty | 40 → 0.7 kN | 8.5 → 8.5 cm | 17.3 → 17.3 % | 6.9 → 6.6 m/s |
| Sand, Mud, 3.2 t | 1 → 0.3 kN | 11.3 → 11.3 cm | 19.3 → 19.3 % | 3.9 → 3.9 m/s |
| Mud, Standard, empty | 72 → 0.6 kN | 12.4 → 12.2 cm | 19.2 → 19.0 % | 6.8 → 7.5 m/s |
| Mud, Standard, 3.2 t | 23 → 0.6 kN | 16.3 → 16.4 cm | 21.9 → 21.9 % | 3.6 → 3.5 m/s |
| Mud, Road, empty | 93 → 0.6 kN | 12.4 → 14.1 cm | 18.8 → 20.7 % | 3.9 → 7.3 m/s |
| Mud, Road, 3.2 t | 49 → 0.5 kN | 13.7 → 18.8 cm | 19.8 → 24.1 % | 3.9 → 4.6 m/s |
| Mud, Mud, empty | 60 → 0.6 kN | 9.1 → 9.1 cm | 15.9 → 15.9 % | 6.6 → 5.9 m/s |
| Mud, Mud, 3.2 t | 32 → 0.3 kN | 12.2 → 12.2 cm | 18.1 → 18.1 % | 5.6 → 5.6 m/s |
| Deep mud, Standard, empty | 49 → 0.4 kN | 29.2 → 26.3 cm | 38.2 → 35.8 % | 1.6 → 4.1 m/s |
| Deep mud, Standard, 3.2 t | 20 → 0.3 kN | 34.3 → 35.1 cm | 41.3 → 42.0 % | 2.0 → 2.3 m/s |
| Deep mud, Road, empty | 42 → 1.0 kN | 33.4 → 31.6 cm | 42.2 → 40.8 % | 1.1 → 1.4 m/s |
| Deep mud, Road, 3.2 t | 5 → 0.5 kN | 43.7 → 40.3 cm | 46.2 → 46.7 % | 0.0 → 2.1 m/s |
| Deep mud, Mud, empty | 59 → 0.7 kN | 20.3 → 19.6 cm | 29.9 → 29.2 % | 2.6 → 3.4 m/s |
| Deep mud, Mud, 3.2 t | 33 → 0.2 kN | 26.1 → 26.2 cm | 33.8 → 33.8 % | 2.6 → 2.6 m/s |

- **The jumping is gone** everywhere: at most 1.0 kN, before up to 110.
- **Up to 3 m/s in sand and mud it drives the same:** depth within 0.5 cm, drag within half a per cent of the weight, same speed. In deep mud the difference begins there.
- **Faster, with road tyres, the wheels sink as deep as their load asks for,** 13 to 19 cm in sand and mud. While they jumped they were without load half of the time and stood 1 to 5 cm too high. So they are held back more:
  with 3.2 t in sand 25 % of the weight instead of 21.
- **And yet the truck is mostly faster flat out,** because wheels that stay on the ground pull: in sand with road tyres 7.0 m/s instead of 4.2. In deep mud the jumping wheels dug themselves in, and the
  loaded truck with road tyres came to a stop; on trial it goes on at 2.1 m/s.
- **Slower** only with little air and no load, flat out: 6.6 instead of 6.9 m/s in sand, 5.9 instead of 6.6 in mud.

### On the routes, over humps and through ruts

Test `steady-towing-trembletruck`, against [the figures that first showed the fault](../results/2026-12-30-computer-trailer-trembling.md#the-truck). Wheel loads to and fro with every step, usual, both sums together, in kN:

| Ground, setup, load | 2 to 3 m/s | 3 to 4 | 4 to 5 |
|---|---|---|---|
| Sand Pit, Standard, empty | 2.4 → 2.1 | 28.1 → 1.4 | 49.9 → 0.8 |
| Sand Pit, Standard, 3.2 t | 0.6 → 0.5 | 30.7 → 1.0 | 46.6 → 0.7 |
| Sand Pit, Road, empty | 32.0 → 3.2 | 50.2 → 2.4 | 54.7 → 1.3 |
| Forest Track, the deepest mud, Standard, empty | 39.4 → 4.6 | 28.0 → 8.9 | - |
| Forest Track, the deepest mud, Mud, 2.9 t | - | 10.3 → 7.2 | - |

What is left in the deepest mud comes from the short hole itself, driven into and out of.

### Climbing

Test `sinking-climb`: the steepest slope it still climbs from standing, low range, all wheels driven and locked. **The same in all 18 cases,** today and on trial:

| | Standard, empty | 3.2 t | Road, empty | 3.2 t | Mud, empty | 3.2 t |
|---|---|---|---|---|---|---|
| Sand | 45 % | 41 % | 41 % | 37 % | 51 % | 49 % |
| Mud | 37 % | 33 % | 33 % | 29 % | 43 % | 41 % |
| Deep mud | 15 % | 8 % | 9 % | 2 % | 24 % | 19 % |

From standing it climbs slowly, and slowly the two ways are the same. A slope taken with a run-up was not measured.

### Routes and jobs

The autopilot, empty on the four routes and loaded on the eight jobs. Seconds, today and on trial:

| Forest Track | Ridge Ledge | Rock Canyon | Sand Pit Climb | Jobs 1 to 8 |
|---|---|---|---|---|
| 105, 105 | 225, 225 | 139, 139 | 183, 183 | 69, 66, 196, 91, 167, 102, 171, 194; on trial the same, but job 8 takes 195 |

**No place that could be passed before cannot be passed now.** All cargo arrives whole, with the same strain and pay. The autopilot goes slowly through soft ground, 2 to 4 m/s, where the two hardly differ; a player who goes
faster will notice more, as the first table says.

The driving and winch tests pass with it, all 18: through the mud, again in its own ruts, 25 degree hill, logs, rocks. In the deepest mud it is as before: with rear drive alone it digs in where it stands,
44 cm, with all wheels and the lock it backs out to the same place, and the winch pulls it out.

## Closer to published figures or further away

| Figure | Published | Today | On trial |
|---|---|---|---|
| Holding back in loose sand, [`rolling.sand`](../reference-data.md) | 0.2 to 0.4 of the load | 0.17 to 0.25; with road tyres and 3.2 t it falls from 0.25 to 0.21 as the truck gets faster | 0.17 to 0.25, the same at every speed. With little air and no load both are just below the range. **A little closer,** with road tyres only |
| Holding back in mud, `rolling.mud` | 0.1 to 0.35, judgement | 0.16 to 0.24 | 0.16 to 0.24. No difference to the figure |
| Sinking in sand, `soil.sand-sinking` | 0.156 m under 20.3 kN | 0.170 by the formula of the game. With 3.2 t, about that load: standard 0.15, road tyres 0.18 slowly and 0.13 at speed | Standard the same 0.15, road tyres 0.17 at every speed. **Closer** with road tyres at speed, else the same |
| Sinking in mud, `soil.mud-sinking` | 0.355 m | 0.183 by the formula. Standard 0.16, road tyres 0.19 slowly and 0.14 at speed | Standard the same, road tyres 0.19 at every speed. **Closer** with road tyres at speed, still far off |
| Sinking in deep mud, `soil.deep-mud-sinking` | 0.437 m | 0.392 by the formula. Standard 0.35, road tyres 0.41 slowly and 0.44 dug in | Standard 0.35, road tyres 0.40. No clear difference |

The figures of the list are for a wheel that rolls slowly. What the trial really does is that they now also hold when the truck goes faster. No published figure was found that says a wheel sinks less at 5 m/s.

## Not in it

- It counts for today's wheels only. With [tyres that give way](tyre-contact.md) or [measured soils](soil-pressure.md) the old way stays.
- A truck wheel in the air still forgets its depth by 2 cm with each step; the trailer's does not any more.

## To be decided by the owner

Whether the truck shall drive this way. If yes: the scripted drive gets a new checksum, all driving tests run anew, and the owner drives it on the phone.
