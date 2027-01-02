# Setting the truck down in fewer tries

1 January 2027, on a computer, in the editor without a window, beside other work. **Not measured on a phone.** Only tyres that give way, on trial; today's wheels are set down as before. [D54](../technical-debt.md).

## Where the time went

60 places on logs, rocks and bumps, turned any way, 2.9 t of logs, on `fc6dd4e`. Average / most:

| | Tyres that give way | Solid axles | Rear pair |
|---|---|---|---|
| Time | 18 / 90 ms | 48 / 178 ms | 76 / 444 ms |
| Of it, finding what each wheel touches | 16.4 / 80 | 43.8 / 162 | 70.0 / 421 |
| Tries of the body | 18 / 123 | 16 / 81 | 14 / 48 |
| A wheel felt the ground | 557 / 2,137 times | 1,537 / 6,580 | 2,349 / 8,664 |
| Turns between the two axles of the pair | - | - | 45 / 164 |

- **Nine tenths is the ground.** Looking which things are near takes 0.3 ms, pressing into soil nothing that could be seen: the sinking is found once in a try. The springs and axles themselves are the small rest.
- **Most tries are spent on the last millimetres.** At the slow places each step left the same share over, 80 to 95 %. At the worst one for the pair the truck was within 0.05 g after 9 tries and needed 39 more.
- **Each try found every wheel to half a newton,** also while the body still hung 10 cm too high. For a solid axle the height was searched anew for each lean.
- **Many rays went beside the thing they were meant for:** 3 of 10 with tyres that give way, a little more than half with the axles.

## What was changed

1. **The body learns from its last three steps** (`Closing`, Anderson's way, a secant in three directions). When a step makes it worse, or other wheels touch the ground than before, or none does, it forgets them and goes on from the plain step.
2. **Wheels are found roughly while the body is far off:** to a hundredth of what the body has left over, at most 200 N. Where the truck ends up they are found to half a newton, as before.
3. **Height and lean of an axle at once** (`AxleRest.Near`), from where it was. Near a stop, or when it does not get there in eight tries, the whole search of before does it.
4. **It stops after 20 tries without a better one** and takes the best. There the ground has an edge just under a tyre, and before all 150 tries went round and round. **When the best is still above 0.05 g, the small steps of before begin anew:** only they may refuse a place.
5. **No ray for a thing that lies beside the point.** This one holds in every step while driving too, and changes no bit.

The limits are the same: 0.003 g left over, refused above 0.05 g, half a newton, a hundredth of a millimetre between the axles of the pair.

## What came of it

`rear-pair-quick`, both ways in turn at each place in the same run. "Before" has the fifth change already, so it is quicker than in the table above.

Commit 428dd7a, average / most:

| | Time before | Time now | Tries before | Tries now | A wheel felt the ground before | Now |
|---|---|---|---|---|---|---|
| Tyres that give way, 2.9 t of logs | 16.3 / 80 ms | **7.5 / 20** | 17.8 / 123 | 11.4 / 26 | 557 / 2,137 | 265 / 631 |
| Solid axles, the same | 35.8 / 164 | **8.3 / 23** | 15.7 / 81 | 11.3 / 25 | 1,445 / 6,498 | 330 / 646 |
| Rear pair, the same | 55.7 / 261 | **10.9 / 27** | 14.0 / 48 | 10.9 / 17 | 2,239 / 8,664 | 451 / 992 |
| Tyres that give way, mud setup, empty | 18.8 / 106 | **7.0 / 14** | 24.9 / 150 | 11.5 / 25 | 633 / 3,085 | 243 / 475 |
| Solid axles, the same | 39.9 / 204 | **8.1 / 18** | 20.9 / 150 | 11.6 / 24 | 1,609 / 8,240 | 319 / 784 |
| Rear pair, the same | 65.3 / 257 | **11.6 / 29** | 18.6 / 56 | 11.9 / 25 | 2,639 / 9,200 | 479 / 1,234 |

- **Against the start, fc6dd4e, same places, rear pair: 76 to about 12 ms on average, 444 to about 30 at most.** None refused.
- **Goal, one picture at 60 a second, 16.7 ms:** reached on average, in the editor. Not at the worst places, where it is about two: the longest seen is 36 ms, the rear pair with the mud setup within `rear-pair`. On a phone: not measured, and a phone is slower.
- **On the four routes,** `moving-save`, 198 saves set down both ways: at most 25 tries, at most 0.54 mm apart, none refused.
- **More places:** 300 for each of the six, before the repair below: at most 53 ms, which was with solid axles; rear pair with the mud setup 65.8 to 13.6 ms on average and 447 to 52 at most. Of 1,800 places one was refused, before 13.

## A fault on the way, found and repaired

The first version passed at all the rough places and still refused one of 45 saves of the rear pair on deep sand, in `moving-save`. The small steps set all of them down. All wheels hung in the air at first; from two steps that changed nothing it learned a slope that was none, went far too low, and gave up after 20 tries without the front axle on the ground. Forgetting
at each change of the wheels that touch cured it, 9.8 tries on that sand instead of 23.8, and made the other places quicker too. `moving-save` now sets each save down both ways and compares.

## Is it the same place?

**These two comparisons were made before that repair,** with the rules otherwise as they are. Against a search to a fifteenth of the limit, at the same 60 places with logs, height and lean (at 2.5 m), middle and most:

| | Before | Now |
|---|---|---|
| Tyres that give way | 0.26 / 1.9 mm | 0.18 / 2.2 |
| Solid axles | 0.25 / 0.9 | 0.15 / 1.2 |
| Rear pair | 0.26 / 0.8 | 0.17 / 1.4 |

There it stands as exactly as before. With the mud setup, empty, the middle is the same, 0.15 to 0.3 mm, but single places are further off both ways: before up to 12.7 mm, now up to 6.3.

**Along the ground** it may stand elsewhere than before, middle 0.15 to 0.3 mm, most 3 to 9 at these 60 places: nothing pulls it to one place there, and where it stops depends on the way. Since 2 January 2027 it is [held there](#two-stands-of-one-save).

**Not every place is the same one.** At the 300 places of each of the six, old way against new: height and lean in the middle 0.3 to 0.4 mm apart, 19 of 20 within 1.5, single ones up to 44; along the ground 19 of 20 within about 4, single ones up to 51. On some rocks there is more than one place to stand, and both are in balance within the same limit.
In the second after it moves as far as before.

With the repair, at the 60 places of the table, old way against new, all directions together: middle 0.25 to 0.33 mm, sixth last 0.7 to 1.6, most 2.8 to 21.

## Same bits

Scripted drives, unchanged: today's wheels `d65aef70`, tyres that give way `1794d1e9`, solid axles `6bd57497`, rear pair `48bc89aa`. None of them sets the truck down with `SetDown`. **What does change,** mostly by less than a millimetre, at single rough places by up to 2 cm in the tests above and 5 cm among 1,800 places before the repair, is where `SetDown` leaves a truck on tyres that give way.

**2 January 2027: the same place did not always give the same bits.** `rear-pair-again` failed in 1 of 180 places, by 1.8 micrometres. Traced with every try written down: no kept answer of the ground was wrong, in 10,522 compared. The place set down twice in the same way, asking anew both times, differed just as much: before the first try Unity's
body was one last bit higher, with the place asked for, the turn, the middle and the wheels all equal. Something of where the truck stood before went along, and the search then took another way to its end.

A set-down on tyres that give way now begins the same whatever was before: the middle of the body as it stands level, springs let out, treads not stretched; the place is given to Unity last, after the turn; and what is left over is worked out from where the truck was put, not from what Unity rounds it to. How exactly Unity carries
the bit is not known, only that it did. How deep the wheels were still goes along, on purpose. The trailer on such tyres forgets its middle and springs in the same way; that it carried anything was read from the code, not seen. `rear-pair-again` now also sets the truck down in each place from two other ones. **Run on `c5b63ee`: 60 of 60 places for each of the three kinds,** as before and from two other places. Until this day that
check compared loads that were not filled in yet, so it held place, turn and wheel heights only.

## Two stands of one save

2 January 2027, `moving-save-forest` on `c5b63ee`: one save on the Forest Track, rear axles as a pair, is set down 13.95 mm apart by small steps and the quick way. The check allows 5 and fails.

| | Small steps | Quick |
|---|---|---|
| Tries | 16 | 28 |
| Loads, kN, left and right, from the first axle | 21.20 22.32, 11.12 13.68, 14.10 10.77 | 21.24 22.36, 11.17 13.66, 14.06 10.84 |
| Left over when put there, mg; the search stops below 3 | 2.19 | 2.50 |
| Begun 1 mm beside, to four sides: along the ground from the first stand of the small steps | 0.97, 1.01, 0.98, 1.00 mm | 17.27, 13.03, 15.20, 9.53 mm |

Height differs by 0.40 mm, the lean not at all: there is no one place to stand but a patch of them, where the treads hold the truck wherever it is put.

**Why they went aside.** Each try moves the truck along its own upright and turns it about its middle. It leans differently from try to try, so going down and up again does not lead back to the same spot, and the search looks only at height, nodding and leaning. Traced try by try, in the ruts of the same three drives, two saves
with single wheels, solid axles and rear pair; mm along the ground from the save:

| | Small steps | Quick | Between the two |
|---|---|---|---|
| `c5b63ee`, the save above | 17.37 | 3.54 | 13.95 |
| `c5b63ee`, the other five | 15.8 to 16.5 | 13.7 to 16.2 | 0.25 to 2.09 |
| `399212a`, before the middle followed the wheels, all six | 25.7 to 28.0 | 24.6 to 27.9 | 0.08 to 2.05 |
| The same twelve, held in their place | 0.00 | 0.00 to 0.01 | 0.00 to 0.01 |

So it is older than the changes of these days and was larger. Both ways slid alike, and the check, which compared only the two, did not see it. At the save above the quick way rocked up and down more often and came back by chance; held, it needs 17 tries there instead of 28.

**Cured on tyres that give way:** while `SetDown` looks for the balance, the truck goes up and down on its own upright through the place it was asked to stand in. A place tried beside it is held in the same way. Letting a truck down from where it stood (`LetDown`) is not touched: there it shall swing round the ground.
Today's wheels are as they were, which is [a question](../plans/open-decisions.md#116-whether-todays-truck-is-held-in-its-place-too-when-it-is-set-down). `moving-save` now also asks that it stands within 0.5 mm of the place along the ground, which is **judged**, and sets each save down once without holding it: that has to fail. The figures above are from a trial with the same rule.

**Run on `ca592d2`:** `moving-save`, `giving-moving-save` and `moving-save-forest` pass, all five routes, single wheels and rear pair. Held, the truck stands at most 0.005 mm aside on the Forest Track and 0.016 mm at the worst, on Ridge Ledge; not held it slid up to 20.8 mm with single wheels and 21.4 with the rear pair. On the Forest Track the two ways are 0.40 mm apart at most, before 13.95.
From where it was saved, height counted too, it is at most 1.2 cm away with single wheels and 0.8 with the rear pair, before 2.4 and 2.2. The five numbers of the scripted drives are the same.

**At one rough place it was refused.** `rear-pair` failed on `ca592d2` in one line: single giving wheels, suspension "Mud", no load, place 48 of 60. Both ways of searching together used 182 tries where 60 are allowed, and refused the place. In a run of an earlier state, without the hold, the place took 12 tries and none was refused. That state also lacked the cure above for
what goes along from the last stand; that the hold did it was shown by the next run only. Two more places came out differently: at 53 the two ways stood 66 mm apart, before 1.8, and at 35 the quick way took 54 tries, before 24.

**The way out:** where the truck cannot stand held, it is let go along the ground and searched for quickly again from the very beginning, and only then by small steps. A little aside is better than refused, since a saved game then tries metres away. Where it stands held, nothing of this is used. `moving-save` and `rear-pair-quick` say which places were let go, why, and
`rear-pair-quick` how far aside the truck then stands.

**Run on `99fe847`:** `rear-pair-quick` passes, and none of the 60 places is refused, with any of the three kinds of wheels and both setups. The other parts that set a truck down pass as well: `rear-pair-again`, `rear-pair-down`, `moving-save` (at most 0.016 mm aside on five routes, no save let go) and the saves parked, changed, with other tyres, towed, on the winch and winched. Let go were two places, both with single wheels, "Mud", no load:

| | By small steps | Quickly |
|---|---|---|
| Place 48: left over held, limit 0.05 g | 0.143 g | 0.126 g |
| then let go it stands aside by | 33.5 mm | 33.4 mm |
| tries | 169 | 45 |
| Place 53: left over held | 0.062 g | it stands held |
| then let go it stands aside by | 40.8 mm | |
| tries, limit 60 for the quick way | 300 | **57** |

At place 48 both ways refuse while held and both stand once let go, in one run on one code, 0.62 mm apart. So **the hold was the cause of the refusal:** neither search finds a balance exactly there, and there is one 3 cm beside. That a wheel stands on an edge there is still only likely. 57 of 60 tries at place 53 is close to the limit.

**What remains: at one or two of the 60 places the two ways do not stand alike,** all with "Mud" and no load. The check allows it, since it asks for less than 5 mm at the sixth last place, where 0.50 to 0.62 was seen:

| Place | | Apart | Turned against each other | Quick way higher by | Tries, small steps and quick |
|---|---|---|---|---|---|
| 53 | Single wheels | 33.83 mm | 0.65 degrees | 0.6 mm | 300 and 57 |
| 53 | Solid axles | 46.29 mm | 1.06 degrees | 7.0 mm | 150 and 23 |
| 35 | Solid axles | 13.26 mm | 0.30 degrees | -0.3 mm | 150 and 32 |
| 35 | Rear pair | 21.90 mm | 0.50 degrees | 0.2 mm | 150 and 22 |

"Apart" is the larger of the way between the two and what the turn moves 2.5 m from the middle. In the last three it is the turn: the truck leans otherwise and does not stand 46 mm elsewhere.

- **From the code:** small steps end early only when less than 3 mg is left over. In these four they used up all their 150 tries, so they stopped by count and not because they had arrived, and were accepted with up to 50 mg left. They also stop where the last step led and not at the best place they met, as the quick way does. What they are compared with was therefore not finished there.
- **A reading, not shown:** that this is why the two differ. Some places with 150 tries still agree within 0.3 to 2.3 mm, and the quick way too may stop at up to 50 mg; what it had left over there is not printed. Two real balances, one on and one off an edge, would look the same.

**Runs cannot be compared place by place.** `ca592d2` was run with all of `rear-pair`, `99fe847` with `-quick` alone, and already the first place differs a little, before anything was let go: 246 and 240 questions to the ground. What goes along from the parts before is not known. So all of `rear-pair` was run once more on `72d4cf6`, the same code: it passes. No place is refused, one is let go (48, both ways, 33.5 mm aside), and the quick way needs at most 54 tries, at place 35. Place 53 with single wheels stays 66.28 mm apart by this measure, as without the way out: 1.52 degrees of turn and 12.2 mm of height. The same two parts on `ca592d2`, without the way out, both fail at place 48 after 182 tries.

## The last try

2 January 2027. An independent reading of the code found one way out of the search that did not keep the promise above, that the wheels are found exactly where the truck ends up: when the very last of the 150 tries was good enough but its wheels were found only roughly. They are now found exactly there too. Nobody has seen that case, and no test reaches it; nothing else of
the search was changed.

| Part, on `384dac9` | Result |
|---|---|
| `rear-pair-quick` | Passed. None of the 60 places refused, with any wheels or setup. Let go as on `99fe847`: place 48 both ways, 33.5 and 33.4 mm aside, and 53 by small steps, 40.8 mm. At most 57 tries, place 53, limit 60 |
| `moving-save` | Passed, four routes: at most 15 tries, the two ways at most 0.41 mm apart, at most 0.016 mm aside along the ground, no save let go |
| The whole `rear-pair` | Passed. None refused; one let go, place 48 in the mud on giving tyres; at most 54 tries, limit 60 |
| `rear-pair-again`, `rear-pair-down` | Passed |
| `giving-save-winch`, `giving-save-winched`, `giving-save-changed` | Passed |

The parts of the last three rows passed on `99fe847` or `72d4cf6` too, which are the same code, without this change and without that of [the saved pull](2027-01-02-computer-giving-pulls.md#the-pull-that-is-saved).

## Tried and left out

| | Why not |
|---|---|
| Begin lower by what the weight presses the springs in | A fifth quicker on average, but 1 mm aside in the middle, and more places with an edge |
| Share out the sideways forces twice in each try | One or two tries fewer, each dearer |
| Keep what was learned although a step made it worse | Runs away: up to 5 of 60 places refused |
| Smaller steps after each worse one, as before | More tries, up to 150 |
| Spread over several pictures | Not needed for the average, and a truck that is half set down would have to be kept from falling, driving and being saved |

## What is left

- The worst places: an edge under a tyre, where the force jumps and the whole search is asked several times.
- RECOVER with the button does not look for balance at all: it drops the truck from 1.5 m (`TruckController.Recover`, from the code). A new start does not either, and a change of tyres finds the wheels once, for the place where the body is. With tyres that give way the search is used when a saved game no longer fits the ground, at up to 13 places in a row until one will do; a place that is refused is now searched twice, held and let go. The stuck truck uses it too, but stays on today's wheels.

## What ran

On 428dd7a in the editor: `vehicle`, `giving-vehicle`, `axles-vehicle`, `pair-vehicle`, `moving-save`, `rear-pair-quick`, `tyres-bend`, `save-changed` passed, and the tests without Unity. `rear-pair-down` alone fails its limit of 5 cm with 51.5 mm, as before this change (51.5 and 51.8). The whole `rear-pair` passed: there the same places with logs took the rear pair 11.5 ms on average and 29.5 at most, tyres that give way 7.2 and 14, solid axles 9.6 and 20. Not run: the other `save-` parts, the stuck truck, a phone.
