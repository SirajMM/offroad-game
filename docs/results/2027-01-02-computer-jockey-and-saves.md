# The small wheel in mud, and saved games from today's tyres, 2 January 2027

Two parts failed on the [tyres that give way](../plans/tyre-contact.md): `giving-jockey-wheel` and `giving-save-recover` ([where they were found](2027-01-01-computer-giving-loads.md#what-was-run-in-the-game)). Both are on trial and off for players.
**State:** run in the editor on a computer, not on a phone. The small wheel passes on both kinds of tyres. Of the saved games, all keep everything and stand on the same ground; two that hang on a cable dropped 2 cm. They no longer do. Let down, one of them [turned](#it-turned-by-half-a-degree), which is cured too, and a truck across a slope [went up it](#a-truck-that-leans-more-walked-up-the-slope), for which the cure **has not run in Unity yet**.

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
| tyres that give way, now, measured | 1.28 | 3.98 | 2.71 | 2.46 | 10 % |

Today's tyres gave the same before and after the change.

## Saved games from today's tyres

The two files that fail, `public-game` and `app-23`, each opened twice, have the same truck: in deep mud, 1.8 degrees nose down, a cable round a tree.

- **Why it moved down, 21 mm:** the tyres flatten, so springs and tyres are in balance lower down. Held where it was saved, the springs would lack up to 0.31 g of its weight; on a cable 0.25 g is allowed.
- **Why it moved along, 21 mm:** the search for a place did it. It is no slope and it does not slide: it was there before the first physics step. `SetDown` begins level with the ground and then nods the truck round its middle, which is 0.63 m above the point that is saved. 1.8 degrees of that are 20.5 mm, **worked out**;
  measured were 21.1. The wheels went along, 21.1 mm over the ground, so they stood 2 cm beside the hollows they had pressed. Today's tyres show that it is the search and not the tyres: searched for at that place, the same truck on them comes to rest 13.7 mm further back at the same height (0.1 mm).
- **Without a file and without a search,** let go exactly where it stood, it comes to rest after 6 s with the body 27 mm lower and 1.0 mm along, the wheels 1.0 mm over the ground and up to 7 mm deeper in the mud. Let go 5 cm higher it is 38 mm lower, the wheels 0.1 mm over the ground and up to 17 mm deeper.
- **What was lost** (measured, in both files): **the cable.** Whoever is set down anew is unhooked, with the brake on and a word about it. Money, job, cargo and logs do not hang on the place. The old check did not say so: it only reports that the bytes differ. On a steep hill the cable is what holds the truck.

**Cure:** before it is set down anew, a truck on these tyres is let down from exactly where it stood (`TruckController.LetDown`), and the cable is hooked to the same place with the same length. Further than 10 cm, or without balance, it is set down as before. Today's tyres never come there.

How far the wheels went over the ground, mm, and the body up, when the file was opened on tyres that give way:

| File | Wheels before | Wheels now | Body now |
|---|---|---|---|
| `public-game`, `app-23` | 21.1, cable lost | 2.0, cable kept | -21.5 |
| `stuck-truck-after-app-23` | 8.6 | 2.0 | -15.9 |
| `phase-1.1`, across a slope | 29.0 | 9.9 | -11.2 |
| `phase-1.2` | 6.0 | 1.8 | -23.6 |
| logs on 15 degrees | 5.4 | 1.5 | -17.5 |
| 4.6 t on 15 degrees | 10.6 | 2.6 | -19.8 |

`phase-1.1` is close to the limit of 10, [for a reason](#a-truck-that-leans-more-walked-up-the-slope). After being opened all of these move by at most 0.51 mm in 3 s, at most 0.04 mm in the last second.

### Two that hang on a cable

`stuck-truck`, and the truck that hangs on the cable at 35 degrees, were not let down. They kept everything, but dropped with the first steps: by 22.4 and 21.4 mm, with 0.19 and 0.15 g, so they fail the check's 1 cm.

- **Why:** on a cable the game takes up to 0.25 g of unrest (`StartOnCable`), because a little is better than letting the cable go. Both are below that, so they counted as standing.
- **Cure:** on tyres that give way a truck on a cable is let down as well when **both** are so: there is more unrest along the springs than a truck without a cable may have, 0.05 g, and some wheel carries here something else than in the file, by 2 % of the truck's weight or more (`TruckController.CarriedOtherwise`).
- **Why that tells the two apart:** the file holds what each wheel carried. The same tyres in the same place carry the same, whatever the cable does. In these two files a wheel differs by about 5.4 and 5.3 kN over the next 3 s; 2 % are 2.0 and 2.4 kN. At the fastest a truck may move and still count as standing, 0.05 m/s, a damper gives about 0.9 kN
  (worked out). Unrest alone would not do: a file saved while the winch was pulling has it too, and has to come back as it was. Nor would the loads alone: what stands is left standing.
- **When nobody can tell,** because the truck was moving and the file has no loads, it is held as before. **When it cannot be let down,** or the cable does not fit there, it is put back where it was and held on the cable as before.
- **The stuck truck itself** (`StuckTruck.PutBack`) has the same two limits, but always stands on today's tyres: the trial changes only the player's truck. Nothing was changed there.
- **Measured with it:** at most 2.98 instead of 21.4 mm at 35 degrees and 0.12 instead of 22.4 mm for `stuck-truck`, both keep the cable. The 0.47 mm in the last second at 35 degrees were the drop dying out: now it goes 1.81, 0.20 and 0.02 mm in the three seconds, with the cable the same length.

### It turned by half a degree

Let down like that, the truck at 35 degrees then turned by up to 0.46 degrees, and a front wheel went 16.5 mm over the ground, limit 10.

- **What the check measures:** the middle of the wheel across the line of its spring, so only how the body stands. The body itself went 2 mm and neither nodded nor leaned, so it turned round its own axis.
- **Why:** the cable pulls at the nose, and from the side. The file holds how each tyre was stretched against that: front and rear differently, which is what keeps the truck from turning. Letting it down threw this away and shared the sideways force out by the load on each wheel (`StretchTyres`). That gives the right sum and no hold against turning.
- **Worked out from one figure, the other two fit.** The tyres changed their stretch by 24.1 mm. When only a turn does that and the sum of the sideways forces stays, the truck turned by 24.1 mm / 3.1 m, 0.45 degrees, and the point that is saved went 3.1 mm aside (the axles are at 2.7, -1.3 and -2.6 m). Measured: 0.457 degrees and 2.98 mm.
  The cable then turned it with about 47 kN m, which is 12 kN sideways at the nose, a sixth of its pull.
- **So the other place was not the better one.** Nothing had pushed the truck off its place but the force we had shared out wrongly.
- **Cure:** it is let down twice, with the stretch from the file and with the stretch worked out by load, and the one that leaves less unrest is taken, sliding and turning counted too. Neither is right everywhere:
  - Shared out by load, the tyres hold a truck that only its weight pulls at, because weight pulls where the load is. A cable at the nose does not.
  - The file knows what held it against the cable. But without one it is the worse of the two: the wheels are loaded a little differently on the new tyres.
- **Measured with the stretch of the file alone:** at 35 degrees the wheels are 3.8 mm over the ground after 3 s, the truck turned by 0.00 degrees and moved by at most 0.21 mm. `phase-1.1` got worse, from at most 0.03 to 0.77 mm, turned by 0.05 degrees and went from 9.8 to 11.4 mm; logs, load and `phase-1.2` moved by up to 0.39 mm, before 0.23.
  So taking the better one of both gives each truck the way that was measured as the calmer one.
- **Left:** a file saved while the truck was moving has no stretch. Hanging on a cable from the side it may still turn like that.

### A truck that leans more walked up the slope

`phase-1.1` stands across 25 degrees. On tyres that flatten it leans 0.57 degrees further down the slope, and its wheels were 9.8 mm beside their place the moment the file was opened.

**Is that only the lean?** Worked out from the file and from how the body stood, mm, the largest of six wheels. The footprint is where the line of its spring meets the ground:

| | Middle of a wheel, as the check measures | Measured | Footprint |
|---|---|---|---|
| `phase-1.1` | 9.8 | 9.8 | **15.2** |
| `phase-1.2` | 1.8 | 1.8 | 2.6 |
| `public-game` | 2.0 | 2.0 | 3.2 |
| `phase-1.1`, leaning round the ground, **expected** | 6.0 | | 0.7 |
| `phase-1.2`, the same | 0.9 | | 0.0 |
| `public-game`, the same | 1.2 | | 0.2 |

- **The footprints had really moved,** by more than the check saw. The truck was nodded and leaned round its middle, 1.4 m above the ground, so 0.57 degrees swung all wheels up the slope.
- **Cure:** it nods and leans round the ground below its middle. Tyres hold on to the ground; what gives way is above them. **Not run in Unity yet.**
- **What the check counts of the lean itself:** the middle of a wheel is 0.55 m above the ground, so each degree of lean is about 9.6 mm, 5.5 here, also when no footprint moves. And it sees too little when a truck swings round its middle. The check was not changed; whether it should look at the footprint is a
  [question](../plans/open-decisions.md#113-where-a-wheel-stands).

The check also asks now that a file of these tyres, opened again on them, puts the truck back to 0.1 mm.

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

- `giving-save-tyres` once more in Unity, leaning round the ground and with the better one of both stretches. The table of the files above was measured before either.
- **The other way round:** a file from tyres that give way, opened on today's. Measured with the three made in the run: logs and the heavy load are set down anew, 2.8 and 5.9 mm over the ground; the one on the cable keeps it and comes up by 12 mm in the first steps. Nothing was lost. A truck like that of `public-game`, which needs more than 0.25 g, would lose its cable; that is **assumed**. Only who tries the trial and switches it off has such a file, and a cure would change how today's saved games are opened. Not done ([D63](../technical-debt.md)).
