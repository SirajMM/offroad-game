# The small wheel in mud, and saved games from today's tyres, 2 January 2027

Two parts failed on the [tyres that give way](../plans/tyre-contact.md): `giving-jockey-wheel` and `giving-save-recover` ([where they were found](2027-01-01-computer-giving-loads.md#what-was-run-in-the-game)). Both are on trial and off for players.
**State:** read, worked out and cured in the code; headless tests pass. **The cures have not run in Unity yet**, so what they give in the game is marked as expected.

## The small wheel

**It shall take at most 60 % of what presses on it.** Where rolling would take more, it slides; [the plan](../plans/trailer.md#the-small-wheel) says so since 31 December 2026. In deep mud rolling alone would take 92 %.

- **Where the 60 % comes from** (from the code): nobody had written it down in the game. The ground has no material of its own, so Unity gives it its [default friction of 0.6](https://docs.unity.com/en-us/engine/6000.0/manual/physics-section/physics-overview/collision-section/collider-surfaces/class-physics-material),
  and of the wheel's and the ground's friction the smaller counts. As a figure for a small wheel dragged through mud it is **judgement**, without a source. So is that it sinks as deep as the truck's wheels.
- **The fault was in the game, not in the check.** On tyres that give way the wheel gets its share divided by how much heavier Unity's body is, 1.53 for the empty trailer, and the body makes up for it. 0.92 / 1.53 = 0.60 passes under the limit of the ground, and the trailer felt the whole 92 %.
- **Cure:** `JockeyWheel.Drags`, 0.6, is applied before the division. On today's tyres the friction that counts is the same number as before. The check and its 25 % are not changed.

The check works out what presses on the wheel from the weight alone, 4.4 kN. The pull at the ring, 0.9 m above the ground, nods the trailer onto it, which is why more is measured:

| Cable pull, kN | On gravel | In deep mud | More | Worked out by the check | Off |
|---|---|---|---|---|---|
| today's tyres, measured | 1.32 | 4.20 | 2.87 | 2.46 | 17 % |
| tyres that give way, measured before | 1.28 | 5.65 | 4.37 | 2.46 | 78 % |
| tyres that give way, now, **expected** | 1.28 | 4.0 | 2.7 | 2.46 | 9 % |

## Saved games from today's tyres

The two files that fail, `public-game` and `app-23`, each opened twice, have the same truck: in deep mud, 1.8 degrees nose down, a cable round a tree.

- **Why it moved down, 21 mm:** the tyres flatten, so springs and tyres are in balance lower down. Held where it was saved, the springs would lack up to 0.31 g of its weight; on a cable 0.25 g is allowed.
- **Why it moved along, 21 mm:** the search for a place did it. It is no slope and it does not slide: it was there before the first physics step. `SetDown` begins level with the ground and then nods the truck round its middle, which is 0.63 m above the point that is saved. 1.8 degrees of that are 20.5 mm, **worked out**;
  measured were 21.05. The wheels went along, so they stood 2 cm beside the hollows they had pressed.
- **What was lost** (from the code): **the cable.** Whoever is set down anew is unhooked, with the brake on and a word about it. Money, job, cargo and logs do not hang on the place. The old check did not say so: it only reports that the bytes differ. On a steep hill the cable is what holds the truck.

**Cure:** before it is set down anew, a truck on these tyres is let down from exactly where it stood (`TruckController.LetDown`), and the cable is hooked to the same place with the same length. Further than 10 cm, or without balance, it is set down as before. Today's tyres never come there.

**The old check goes on failing,** with its limit as it was: the body still stands about 21 mm lower. What to do with it is a [question for the owner](../plans/open-decisions.md#112-saved-games-from-other-tyres).

**The new check, `save-tyres`,** takes six files of earlier builds and three made in the run: logs, 4.6 t on 15 degrees, and hanging on the cable at 35 degrees. It asks for:

| What | Limit | Why this limit |
|---|---|---|
| Money, results, job, cargo, logs, weight, switches, cable | nothing may differ | |
| Each wheel, across the line of its spring in the file | 1 cm | So close the game itself takes two places for the same one, and writes nothing (`GameSave.Stands`) |
| At rest: from the first step on, and in the last of 3 s | 1 cm, and 2 mm | The same; and judgement |
| Saved, opened again and left for 3 s | the same to the byte | |

It also writes down, without judging it, where the truck comes to rest there without a file, and what happens the other way round.

## What is open

- The runs in Unity: `jockey-wheel`, `giving-jockey-wheel`, `save-tyres`, `giving-save-tyres`.
- **The other way round:** a file from tyres that give way, opened on today's. By the same reasoning the truck then stands too low, is set down anew and loses its cable with a word. Only who tries the trial and switches it off has such a file, and a cure would change how today's saved games are opened. Not done ([D63](../technical-debt.md)).
