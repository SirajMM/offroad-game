# Tyres that give way: what presses on the truck's wheels

1 January 2027, on a computer. The first two parts are **without Unity**: two slices of the truck in `Tests.Headless`, stepped 100 times a second as the game does it. What was run in the game says so. Nothing was measured on a phone.
On trial and switched off; today's tyres are not touched.

## Sinking one step late

The truck worked out how far a wheel sinks after what presses on it, one step late. Six wheels with a weight of their own, the body free to go up and down, to nod and to roll, towed at a steady speed over level ground that keeps tracks.
Mud, deep mud, sand and wet earth, today's sinking and measured soils, three setups (Standard, Road, Mud), empty and with 4,600 kg, 5 to 40 km/h: 288 drives for each kind of axle. `dotnet run -c Release -- giving-sink` prints them all.

How far the load of the worst wheel jumps to and fro with every step (root mean square), at most, and from which speed it is more than 0.5 kN:

| Ground | Before, wheels one by one | Before, solid axles | Before, rear pair | Sinking together with the load, all three |
|---|---|---|---|---|
| mud, today's sinking | 3.8 kN, 40 km/h | 4.1 kN, 40 km/h | 3.8 kN, 40 km/h | 0.03 kN |
| mud, measured soil | 17.5 kN, 30 km/h | 18.4 kN, 30 km/h | 18.4 kN, 30 km/h | 0.03 kN |
| deep mud, today's sinking | 20.0 kN, 20 km/h | 20.3 kN, 20 km/h | 20.0 kN, 20 km/h | 0.03 kN |
| deep mud, measured soil | 20.7 kN, 15 km/h | 20.4 kN, 15 km/h | 20.5 kN, 20 km/h | 0.03 kN |
| sand | 0.1 kN | 1.4 kN, 40 km/h | 1.1 kN, 40 km/h | 0.03 kN |
| wet earth | 0.03 kN | 0.03 kN | 0.03 kN | 0.03 kN |

In deep mud single wheels left the ground and came down with up to 66 kN.

**It is the length of the step and not the truck:** with steps of 1 ms nothing jumps, and the truck stands where the cured one stands. The empty truck in deep mud, measured soil, Standard, 30 km/h:

| | Jumps | Depth | Held back by, of its weight |
|---|---|---|---|
| before, 10 ms | 13.2 kN | 27.9 cm | 0.251 |
| before, 1 ms | 0.00 kN | 44.0 cm | 0.435 |
| **cured, 10 ms** | 0.00 kN | 44.0 cm | 0.435 |

- **The cure is no help out of deep mud, it is the opposite:** the jumping wheels stood too high and were held back too little. Where they jumped, the truck now stands up to 19 cm deeper and is held back by up to 0.23 of its weight more. In no drive is it held back less by more than 0.004.
- **Where nothing jumped,** in 255 of the 288 drives, depth changes by at most 1.1 cm and holding back by at most 0.006.
- **Wheels that move one by one are cured** (`GivingRocker.Sink`, as under the trailer). On solid axles and with the rear pair nothing was changed that day, because their scripted drives are agreed to the bit. **Since 2 January 2027 they are cured the same way**
  ([D57](../technical-debt.md)); the empty truck in the table above, 10 ms, jumped there as well, and with the cure stands as it does with steps of 1 ms (`GivingSinkTests`). In the game the scripted drive hardly shows it: the worst wheel goes 0.24 kN to and fro before and 0.22 after ([all figures](../plans/open-decisions.md#111-new-agreed-numbers-for-the-trial-tyres)). No part drives axles through deep mud fast enough, so the 14 to 20 kN are figures without Unity.
- **The scripted drive of these tyres gives another number,** in Unity: `c2e3bfcc` for `1794d1e9`. It goes through soft ground, where wheels are 20 cm deep. After 40 s it ends 13 cm from where it ended, after 107.6 instead of 107.3 m. Today's tyres, axles and rear pair: the same to the bit.

## The winch cable along the springs

Unity's body weighs as much as the whole truck, its springs carry only what is above the wheels. A pull from outside along the springs therefore counted too little. Seen from the side, without Unity, held by the brakes on firm ground, 40 kN at the truck and 15 kN at the trailer, 15 and 30 degrees up and
down. How much less, or more, the ground carries, as a share of what the cable pulls up or down:

| | Before | Now |
|---|---|---|
| empty truck | 0.74 to 0.77 | 1.000 |
| truck with 4,600 kg | 0.83 to 0.84 | 1.000 |
| empty trailer, on its small wheel | 0.64 to 0.67 | 1.000 |
| trailer with 4,536 kg | 0.83 | 1.000 |

With the cable 30 degrees up, the first axle of the empty truck carries 26.4 instead of 32.6 kN; 30 degrees down, 75.7 instead of 69.8.

The cable between two that both move has to know that they give way more easily now. 66 pairs, up to 75 degrees up and down: its pull goes up and at once down again by at most 889 N, as before (918); if it did not know, by 1,376. The limit of the part `recover-trailer` is 1,500.

## Two findings in the game, older than this change

Unity, part `giving-recover-trailer`, which nobody had run before. Both are the same on the code before this change.

### A wheel does not hear that the truck turned

**Truck and trailer on one cable, in free fall.** Nothing but the cable acts, so the middle of both has to fall as if there were none, whatever the winch does. The check of today's tyres switches off Unity's weight; these wheels have a weight of their own, 4 t together, so both fell 8 to 10 m and nothing was
checked. Now all of it falls, without air, after half a second in which the springs let go and the wheels come to hang. Without a cable it is off by 0.01 mm, and today's tyres by at most 0.2 mm in all twelve cases. The limit is 2 mm.

How far the middle is off after 3 s, the trailer as high as the truck, 12 m higher and 12 m lower at 20 m, turned 0 and 70 degrees, empty and full:

| | Level cable | Steep cable, 18 to 30 kN of it along the springs | Pull up and down between steps |
|---|---|---|---|
| tyres that give way, as they are | 24 to 151 mm | 178 to 1,695 mm | 60 N |
| the same without what the winch adds along the springs | 31 to 144 mm | 131 to 1,326 mm | 82 N |
| trial: the wheels hear of the turning | 3 to 11 mm | 2 to 84 mm | 44 N |
| trial: the same without what the winch adds | 2 to 11 mm | 3 to 56 mm | 43 N |

- **Cause:** a wheel keeps its speed along the springs as one number (`GivingWheel.Speed`). When the truck nods or leans, that direction turns, and so does the share of its whole speed that lies along it. That share is never added. The wheel lacks a push of 400 kg x speed x rate of turning. Worked out: at 30 km/h
  over a crest with 0.3 rad/s it is 1 kN for each wheel, where about 20 press on it; in a fall at 30 m/s it is far more. Driving straight or round a level bend it is nothing.
- **It fails, and the limit stays.** [Cured on 2 January 2027](2027-01-02-computer-giving-turn.md), not here: it is in every wheel that gives way, so it changes each drive on these tyres, and axles and rear pair have to get it together with new agreed numbers ([D62](../technical-debt.md)). With it the scripted drive ends 2 cm from where it ends now, `fa018e6e` for
  `c2e3bfcc`.
- **What the winch adds is not the cause,** but it is a part of what is left: 84 instead of 42 mm in the worst case with the term. That rest stays above 2 mm in any case. The slice has such a rest too, up to 6 cm (both on the local branch `trial/giving-fall`, never to be merged). **Assumed, not proven:** it comes from the body turning round its own middle and not round that of body and wheels together.

### The parked trailer nods, it does not creep

Full, let go on 20 degrees, the trailer moved by 3.4 cm in 4 s after it had stood for 2; the limit is 2. It was watched for 12 s on gravel. Its weight is high and the slope leans it back: its nose comes up by 7 degrees more, the small wheel hangs 0.4 m over the ground, and it nods on its rear wheels.

| After 4 s, until 12 s | Real creep, the nod taken out | Body moves for each degree of nod | Damping, of critical |
|---|---|---|---|
| full, tyres that give way | 0.02 mm/s | 15 mm | 0.08 |
| full, today's tyres | 0.00 mm/s | 16 mm | 0.12 |
| empty, tyres that give way | 0.00 mm/s | 16 mm | 0.11 |
| empty, today's tyres | 0.00 mm/s | 17 mm | 0.17 |

- **The brakes hold.** The check measures the middle of the axles on the body, which moves when it nods. In the same 4 s its rear wheel moved 2.4 mm over the ground.
- **It nods longer because a tyre gives way under the spring and hardly damps:** of each nod the spring with its damper takes only a part. The same in a slice without Unity: 0.072 of critical full and 0.093 empty, the same with a tenth of the step, and 0.107 and 0.154 on tyres thirty times as stiff. So it is neither the step nor a mistake, and
  nothing is turned for it. The damping of the tyre, 3 kN s/m, is **judgement**.
- **The check still fails** for the full trailer. Whether it should ask for the wheel instead of the body is for whoever owns the limit.
- **A parked truck does not move:** 0.03 mm in 12 s on 20 degrees, uphill and downhill, gravel and rock.
- The full trailer there hangs about 0.43 m over the ground at the small wheel, on today's tyres 0.38. From 0.4 on the game says it fell onto its tail.

**Corrected on 2 January 2027:** the slice without Unity let the springs push along a line that did not go through the wheel when the body nodded. The figures of the slice on this page are those of the corrected one; nothing changed by more than a few per cent, except that the cable that does not know flutters by 1,376 and not 1,545 N.

## What was run in the game

Short parts in the editor, on the code of this change. **Today's tyres, all passed:** `vehicle`, `axles-vehicle`, `pair-vehicle` with the same numbers as before, `recover-trailer`, `winch`, `winch-path`, `save-winch`, `save-winched`, `trailer`.
**Tyres that give way, passed:** `giving-vehicle`, `giving-winch`, `giving-winch-path`, `giving-lone-truck`, `giving-stuck-truck`, `giving-save-winch`, `giving-save-winched`, `giving-trailer`, `tyres`, `trailer-wheels`, `towing-wheels`.

**Three failed, and each fails in the same checks without this change:**

| Part | What fails | Why |
|---|---|---|
| `giving-recover-trailer` | the middle in free fall; the full trailer let go on 20 degrees | both above |
| `giving-jockey-wheel` | the cable pulls 4.37 kN more in mud, worked out 2.46, limit 25 % | The check counts at most 0.6 for the friction of the small wheel. On these tyres Unity gets that divided by 1.53 and the body makes up for it, so the whole 0.92 counts. Worked out with that it is 3.9 kN, 13 % off. Read in the code, the check was not changed |
| `giving-save-recover` | four files of earlier games, saved on today's tyres at a tree, opened on these: the truck moves by 30 mm, limit 10 | The explanation of that night, that loading is not at fault, was wrong in part: 21 mm down are what the tyres flatten, but the 21 mm along the slope and the winch cable, which was lost, were faults of loading. [Found and cured on 2 January](2027-01-02-computer-jockey-and-saves.md#saved-games-from-todays-tyres); these four lines go on failing until [question 112](../plans/open-decisions.md#112-saved-games-from-other-tyres) is decided |

The last two were [looked into and cured in the code on 2 January](2027-01-02-computer-jockey-and-saves.md): the first was a fault of the game, and the second took the cable off.

`giving-drive` and the drives in mud were not run.

## What is left

- **A pull across the springs nods the truck too little.** `dotnet run -c Release -- giving-cable`. A level cable with 40 kN asks for 55 kN m and the wheels of the empty truck give 46; full, 56 and 50. It was so before, and this change does not touch it
  ([D61](../technical-debt.md)).
- A truck that was saved on its cable **with these tyres on** was in balance with the weaker pull. If it no longer is, it is set down on the ground as always and the cable comes off. Files with today's tyres are not concerned.
