# Loose cargo: a part of A12

**30 December 2026,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). **On trial and switched off.** A line in the settings of
development builds switches it on, from the next loading on. Switched off, the truck drives to the same bit as before (test `vehicle`, `d65aef70`).

## What is built

- `Core/LooseLoad.cs`: the load lies on the bed, held by friction and lashings. When both together are not enough it slides, as one piece, until it
  meets a side of the bed.
- Lashed it holds exactly what cargo is taken as lashed for today: 0.8 g to the front, 0.5 g to the sides and rear. Every bit of sliding makes the
  lashings looser; after 0.3 m friction alone holds it, and it slides on every steep slope.
- The balance of the truck goes with it, and while it speeds up or is stopped by a board it pushes the truck back with the same force.
- **It is kept.** Where the cargo has slid to and what is left of the lashings are in the saved game, in three new fields of the job. The version stays 1: a file from before
  has none of them, and the cargo then lies lashed in its place. A place outside the bed is brought to the nearest board. With the setting off again it is one with the truck.
- **A knock against a board harms it,** see below. While it slides, the truck's own pushes along the bed do not reach it and so do not harm it.
- The room comes from the pieces as they are drawn. Stone has 0.63 m to the front; crates fill the bed and hardly move.

## Where the values come from

| Value | Figure | Source |
|---|---|---|
| Friction lying still | 0.45 | Recommended for dry sawn timber on painted steel in [tests with timber on ship decks](https://moodle.lnu.se/pluginfile.php/6491815/mod_resource/content/1/TIMRA_Practical_Tests_with_Timber_Cargoes.pdf) (read in a summary, not in the original). Taken for every cargo; stone, steel barrels, wet and snow are not told apart |
| Friction sliding | 0.32 | Judged |
| What lashings hold | 0.8 and 0.5 g | [As in the game today](../game.md) |
| Sliding until they are loose | 0.3 m | Judged |
| Speed at which it may meet a board without harm | 1.1 m/s | The speed loads on pallets are run against a wall with in [ISTA procedure 3E](https://webstore.ansi.org/preview-pages/ANSI/preview_ISTA+Procedure+3E.pdf) (preview of the 2009 edition, seen in a search result; there is a 2025 edition, whose figure was not found). That test is for goods in their packaging; bare stone or logs may take more |
| What a faster knock costs | No new figure | A push of 1 g for a second takes away 9.81 m/s, so what is too fast counts by the rule for pushes that are too hard: 0.9 of its worth per g and second, times how easily it breaks. From 2.2 m/s stone loses 2 %, supplies 10 %, radio parts 22 % |

## Measured in Unity

Test `loose`, 30 December 2026, on a computer, 4.6 t of stone. All 9 checks pass:

| | Measured | Worked out |
|---|---|---|
| Lashed, full stop from 40 km/h | Does not move, 86 % of what holds it is used | Holds |
| Loose, the same stop | 0.63 m to the front board, met with 2.2 m/s; stops in 11.8 m either way | |
| Middle of the weight after that, from the wheel loads | 18.5 cm further to the front | 20.4 cm |
| Loose on the 15 and the 25 degree hill | Stays; slides to the tailgate | Slides from 24.2 degrees on |

| The knock of that stop, on a job | 97.9 % whole | 97.9 % |
| The same stop, lashed | 100 % whole | 100 % |

After a restart (test `save-slid`), half loose on flat ground and at the tailgate on the 25 degree hill, the cargo lies where it lay and the truck does not jump.

Without Unity: distance slid 1.387 m against 1.373 m, and truck and load together lose only what the ground takes. The part of the test that throws the
truck about does so on flat ground and leans it by 0.8 degrees only, so it proves little about rough routes.

## What is missing before it can be offered

- A knock is one figure for the whole load, whatever part of it meets the board. Measured damage of real cargo by speed was not found.
- Pieces that move one by one, fall over or over the side; the practice logs; cargo on the trailer.
- Tightening the lashings again: a stop at the road, with a cost in time. That is a decision about the game.
- Something that tells the player: lashings that creak, a sign. That needs sound and interface.
- Feel and cost on a phone.
