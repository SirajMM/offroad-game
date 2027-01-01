# The small wheel in mud, and saved games from today's tyres, 2 January 2027

Two parts failed on the [tyres that give way](../plans/tyre-contact.md): `giving-jockey-wheel` and `giving-save-recover` ([where they were found](2027-01-01-computer-giving-loads.md#what-was-run-in-the-game)). Both are on trial and off for players.
Both were faults of the game, and both are cured. Whoever tried these tyres would have noticed two things: a trailer that holds back too much in deep mud, and a winch cable that was off after loading.
**State:** run in the editor on a computer, not on a phone. What ran and what is open is [at the end](#what-ran-and-what-is-open).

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

A tyre that gives way flattens under the truck. So a truck that was saved on today's tyres stands about 2 cm too high when the file is opened on the new ones, and has to come down. What failed was `giving-save-recover`: four times, with two files of earlier builds, the truck moved 30 mm, limit 10, and saved again the file was not the same.
21 mm of that were down, which has to be so. 21 mm were along the ground, which has not. That part only says that something differs, so a new one, `save-tyres`, asks for [what has to hold](#what-the-new-check-asks-for). There were four causes, one behind the other.

### 1. It was set down anew, and the cable was taken off

- **Cause:** held where it was saved, the truck would have started with 0.28 g. On a cable 0.25 g is allowed, without one 0.05. So the game set it down anew with `SetDown`, which begins level with the ground and then nods the truck round its middle, about 0.63 m above the point that is saved. In deep mud, 1.8 degrees nose down, that moves the truck 20.5 mm back (worked out; measured 21.1).
  It did not slide: it stood there before the first physics step. On today's tyres the same search moves the same truck 13.7 mm.
- **What was lost:** the winch cable round the tree. Whoever is set down anew is unhooked, with the brake on and a word about it. Money, job, cargo and logs were all there.
- **Cure:** the truck is let down from exactly where it stood, and the cable is hooked to the same place with the same length (`TruckController.LetDown`, `GameSave.LetDown`). Further than 10 cm (judgement), or without balance, it is set down as before.

### 2. On a cable, 0.25 g passed as standing

- **Cause:** two trucks on a cable were below that limit, so nobody let them down, and they dropped by 21 and 22 mm with the first steps, with 0.15 and 0.19 g.
- **Cure:** on a cable the truck is let down as well when there is more unrest along the springs than 0.05 g **and** some wheel does not carry what it carried in the file, by 2 % of the truck's weight or more (`TruckController.CarriedOtherwise`).
- **Why both:** the same tyres in the same place carry the same, so a file from the new tyres comes back exactly as it was, also when the winch was pulling and there was unrest. In the two files a wheel was off by about 5.3 kN, where 2 % are 2.0 and 2.4 kN. The dampers of a truck that just counts as standing give 0.9 kN (worked out).
- **When it cannot be let down,** it is put back where it was and held on the cable as before. The cable is never given up for this.

### 3. The stretch of its tyres was thrown away

- **Cause:** at 35 degrees the cable pulls at the nose, and from the side. The file holds how each tyre was stretched against that. Letting the truck down replaced it by a stretch shared out by load. That has the right sum but does not keep a truck from turning: it turned by 0.46 degrees, and a front wheel went 16.5 mm.
  The new place was not a better one: a turn that stretches the tyres by the measured 24.1 mm has to be 0.45 degrees and move the truck 3.1 mm aside (worked out; measured 0.46 and 2.98).
- **Cure:** both are tried, and the one with less unrest is taken, sliding and turning counted too. By load is right where only the weight pulls, because weight pulls where the load is; the file is right where a cable pulls. With the stretch of the file alone, `phase-1.1`, which hangs on no cable, turned by 0.05 degrees.

### 4. It leaned round its middle instead of the ground

- **Cause:** across 25 degrees the truck leans 0.57 degrees further down the slope on the new tyres. It was leaned round its middle, 1.4 m above the ground, and that swung all wheels up the slope, by 9.8 mm. Their footprints, where the line of the spring meets the ground, went further still, 15.2 mm (worked out from the file and the measured place of the body, which gives the 9.8 too).
- **Cure:** it nods and leans round the ground below its middle. Tyres hold on to the ground; what gives way is above them. The footprints now stay within 0.6 mm (worked out in the same way).

### Before and now

How far a wheel was from its place, mm, the largest within 3 s; how far the body moved after the file was opened, mm; and how much lower it stood when opened:

| File | Wheels before | Wheels now | Moved before | Moved now | Lower now |
|---|---|---|---|---|---|
| `public-game`, `app-23`: deep mud, cable round a tree | 21.1, **cable lost** | 0.7, cable kept | 0.54 | 0.33 | 21.7 |
| `stuck-truck`: on a loose cable | 1.1 | 1.1 | **22.4** | 0.12 | 15.9 |
| `stuck-truck-after-app-23` | 8.6 | 1.1 | 0.05 | 0.12 | 15.9 |
| `phase-1.1`: across 25 degrees | **29.0** | 5.6 | 0.24 | 0.24 | 17.6 |
| `phase-1.2`: 15 degrees | 6.0 | 0.9 | 0.04 | 0.06 | 24.2 |
| logs, 15 degrees | 5.4 | 0.7 | 0.20 | 0.33 | 18.1 |
| 4.6 t, 15 degrees | **10.6** | 1.3 | 0.25 | 0.48 | 20.6 |
| hanging on the cable, 35 degrees | 1.8 | 1.8 | **21.4** | 0.46 | 12.6 |

**Bold** failed. Nothing is lost in any of them now, none turns (0.00 degrees), none moves by more than 0.03 mm in the last second, and opened once more on the same tyres each is put back to 0.001 mm. The cable at 35 degrees keeps its length, its pull goes from 73.52 to 73.42 kN. Logs and load move a little more than before in the first second.

### What the new check asks for

Six files of earlier builds and three made in the run: logs, 4.6 t on 15 degrees, and hanging on the cable at 35 degrees.

| What | Limit | Why this limit |
|---|---|---|
| Money, results, job, cargo, logs, weight, switches, cable | nothing may differ | |
| The middle of each wheel, across the line of its spring in the file | 1 cm | So close the game itself takes two places for the same one, and writes nothing (`GameSave.Stands`) |
| At rest: from the first step on, and in the last of 3 s | 1 cm, and 2 mm | The same; and judgement |
| Saved, opened again and left for 3 s | the same to the byte, put back to 0.1 mm | |

It also writes down, without judging it, the way back to today's tyres, and where the truck comes to rest in the mud without a file: let go exactly where it stood, 27 mm lower and its wheels 1.0 mm over the ground, up to 7 mm deeper in the mud.

## What is left for the owner

- [Question 112](../plans/open-decisions.md#112-saved-games-from-other-tyres): the old check in `giving-save-recover` goes on failing in the same four lines. Its limit was not touched, and a truck that stands 21 mm lower cannot pass it.
- [Question 113](../plans/open-decisions.md#113-where-a-wheel-stands): should the new check measure the footprint instead of the middle of the wheel? The middle is 0.55 m above the ground, so one degree of lean counts as 9.6 mm though nothing moved on the ground: about 5.5 of the 5.6 mm of `phase-1.1`. And where the footprints went 15 mm it saw 10.

## What is not covered

- **Files saved while the truck was moving.** They hold neither loads nor stretch. On a cable nobody can tell which tyres they come from, so such a truck is held as before and may drop 2 cm; let down on a cable that pulls from the side, it may turn by half a degree.
- **The way back,** from tyres that give way to today's ([D63](../technical-debt.md)). Measured with the three made in the run: nothing was lost; logs and load were set down anew, 2.8 and 5.8 mm beside their place, and the truck on the cable came up by 13 mm. One that needs more than 0.25 g would lose its cable; that is **assumed**. Only who tries the trial and switches it off has such a file, and a
  cure would change how today's saved games are opened.
- **The stuck truck** has the same two limits (`StuckTruck.PutBack`) but always stands on today's tyres. Should it ever get the new ones, it needs the same cure.
- **Tyres that also [bend](../plans/bending-tyres.md)** to the side, a further trial, were not looked at. How long it takes to let a truck down was not measured.

## What ran and what is open

In Unity, each on the commit named:

| Commit | Passed |
|---|---|
| `9201903`, all cures | `giving-save-tyres`, `giving-save-changed`, `giving-save-old`, `save-tyres`, `save-winch`, `save-changed`, `recover-save`, `vehicle` with `d65aef70` |
| `793e390`, before the last cure | `giving-save-winch` |
| `d56797f`, the small wheel and the first cure | `jockey-wheel`, `giving-jockey-wheel`, `save-tyres`, `vehicle` with `d65aef70` |

**Failed on `9201903`:** `giving-save-recover`, in its four known lines and no other: two files of earlier builds, saved on today's tyres ([question 112](../plans/open-decisions.md#112-saved-games-from-other-tyres)). Nothing on a phone.
