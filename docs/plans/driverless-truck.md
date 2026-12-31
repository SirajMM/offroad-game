# A truck without a driver: R2

**In a test only; nothing in the game uses it.** 31 December 2026, for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). The second step of a plan for recovery, after [the winch that pulls something that
moves](winch-moving.md): the body that is to be found and pulled out later.

## What is built

- **`TruckController.Driverless`:** engine off, gears open, brakes off, wheels straight. It is the same truck with the same weight, springs, tyres, ground, mud and damage; only the drivetrain is left out, and its wheels turn as those
  under the trailer do (`FreeWheels`). It takes no commands. From outside it shows an engine at 0 and neutral.
- **`TruckController.Parked`:** its parking brake, on the axles that have one and as strong as with a driver. **Off unless a test asks for it.** `LoneTruck` then opens it while a cable holds the truck and closes it when the cable is
  loose, as the trailer's; that somebody beside it does so is judgement.
- **`LoneTruck`:** lets it sleep and wakes it, and gives it three hooks: the two at the front, where the model draws them, and the coupling at the back.
- **Whoever takes it over finds it awake** (since 31 December 2026), also when it slept until then or was taken out of the world asleep. Before, it could be moved without its springs, dropped and was thrown up as it woke.
- **Asleep** its own steps stop and its body sleeps in Unity's physics. It falls asleep when the player is more than 80 m away and it has stood still for 2 s, slower than 2 cm/s;
  the 2 s count at any distance.
- **It wakes** when the player is nearer than 60 m, or when something touches or pulls it: Unity wakes the body then, with the right push, and the springs follow a step later, going on from where they stopped.
  When somebody only comes near, the springs wake the body, so that it does not fall for a step first. 60 and 80 m are judgement; the winch reaches 40 m.

## Ways compared

| Way | Judgement |
|---|---|
| **The same truck, without its drivetrain** | **Chosen.** One kind of truck in the mud. Cheaper than with an engine that idles |
| The same truck with `EngineDead` and no pedal | The engine still turns in it, and shows 700 turns a minute |
| Body held fast while it sleeps (`isKinematic`) | Whoever runs into it would hit a wall |

## Figures

Measured by the test `lone-truck` on 31 December 2026, on a computer.

| | |
|---|---|
| Down 8 degrees of asphalt | 1.180 m/s², worked out 1.181 from weight, rolling, air and what turns |
| Sinks in deep mud | 36.4 cm, as the truck with a driver |
| Asleep for 60 s | does not move by a bit |
| Woken by somebody coming near | at most 0.7 mm/s and 0.4 mm. Before the springs were let to wake the body it was 81 mm/s and 2 mm |
| Hit by 1 t at 4 m/s while asleep | goes 0.35 m/s; 0.76 at most without wheels and ground |
| Winched out of deep mud by a truck of its kind | up to 48 kN; the pulling truck moves 3 cm |

**What it costs in a step of the physics, on this computer. This is not a number for a phone,** and says nothing about one but that it has to be measured there:

| | Median | 95 % within |
|---|---|---|
| The player's truck alone, driving in a circle | 0.076 ms | 0.132 |
| And a second one, asleep | 0.077 ms | 0.137 |
| And a second one, awake | 0.116 ms | 0.196 |

In the editor, 3,760 steps each, in turns. A second run gave 0.076, 0.081 and 0.114 ms: awake it costs 0.04 ms, asleep nothing that stands out from the noise. The whole step is counted, with Unity's physics. Drawing a second truck costs more on top and was not measured.

## Limits

- **Without the parking brake it has none at all.** Winched out onto firm ground it coasts on towards the winch when the pull ends; in the test it came to rest 1.7 m before it. On a slope it rolls off when nothing holds it.
- **A push or a pull from outside wakes it one step late,** so it falls for that step without its springs: at most 0.1 m/s.
- **The hooks at the front** are where the model draws them, by hand. With another truck they would have to come from its description.
- **It is not in the saved game,** not on the map, makes no sound, and nothing puts one into the world. Two trucks in mud press into the same mud, each for itself.
- **Ground must be there where it sleeps:** on the large map ground to stand on is certain only up to 96 m from the player ([large map](large-map.md)). One that stands sleeps before that; one that still rolls
  when the player leaves would fall. To be solved before one is put into the world.
