# A check for cracks that was fooled by chance

1 January 2027, on a computer, in the editor without a window, engine idling beside a wall on the large map.

**What happened:** on `8f091a9` the part `hearing` failed with "switching the echo does not crack": largest step to the sound card 0.0736, 0.0500 without, limit 1.4 times. The sound was not at fault.

**Why:** the largest step of 2 seconds without echo was held against the largest of about 5.6 seconds with switching. An idling engine makes steps that differ by much more than that by themselves.

Eight rounds of 5.6 s each, in turns, `trial/echo-steps`, never merged:

| | Middle of 112 windows of 0.4 s | Largest of 5.6 s, average | Lowest to highest |
|---|---|---|---|
| Echo off all the time | 0.0632 | 0.0723 | 0.0540 to 0.0856 |
| On all the time | 0.0611 | 0.0722 | 0.0644 to 0.0798 |
| Switched every 0.4 s | 0.0624 | 0.0752 | 0.0654 to 0.0981 |

- With the echo off all the time the old check would have called a crack in 15 of 100 comparisons. With 5.6 s on both sides still in 11.
- The single 0.0981 came at the end of a window, 0.3 s or more after the switch before it. One in 112 proves nothing either way; the check below without the engine is what rules a crack out.

**What was changed,** the limit of 1.4 is the same:

1. **Without Unity, the echo alone:** switched every 0.4 s its largest step may be at most 1.1 times that of an echo that stays. The same echo cut off hard is calculated too and has to be seen as a crack. The same every time.
2. **In the game:** right after each switch and while it then stays, in turns, 14 windows each, and the middle of both is compared. In the 24 rounds above, where every second window is held against the others, the two differed by at most 1.14 times.
   Also for the sounds of recovery. It finds what cracks at most switches, no longer a single one; for the echo that is left to the first check. For the sounds of recovery
   `HaulSoundTests` holds the largest step while everything happens at once, not at the moment of switching.

3. **"Changing the view does not crack"** compared in the old way too and had passed with little room (0.0307 against 0.0279, limit 1.3 times). It is compared like the others now, with its own limit of 1.3.
4. **Against the louder of the two states.** The first version took the middle of all windows that stay. For the view that failed, 0.0233 against 0.0147: in the cab the steps are smaller, half of those windows are in the cab, and every change still hears some of the outside. Staying is
   taken apart by state now, 7 windows each, and the larger middle counts. Without Unity, in and out of the cab while driving, the largest step is 0.095, 0.102 for who stays outside (`CabSoundTests`).

On `d3d8ef9`, with the first two changes, `hearing` passed twice: echo 0.0696 when switched and 0.0738 right after, then 0.0653 and 0.0740; recovery 0.0215 and 0.0237, then 0.0228 and 0.0230.

With all four, on `9d2003d`, `hearing` passed three times out of three. Largest step when switched / right after:

| | First | Second | Third |
|---|---|---|---|
| View, limit 1.3 | 0.0233 / 0.0273 | 0.0240 / 0.0297 | 0.0233 / 0.0254 |
| Echo, limit 1.4 | 0.0658 / 0.0744 | 0.0722 / 0.0749 | 0.0679 / 0.0753 |
| Recovery, limit 1.4 | 0.0221 / 0.0245 | 0.0224 / 0.0224 | 0.0227 / 0.0233 |

## Each direction by itself

2 January 2027. An independent reading found what this check still let through: the middle of all 14 changes throws both directions together. A crack only when the echo goes off, or only on the way into the cab, is averaged with 7 clean changes; one in up to
6 of 14 passes. The limits of 1.3 and 1.4 are the same as before.

**What was changed,** for view, echo and recovery alike (`CrackJudge`):

1. **Each direction by itself, the worse one counts:** the middle of its 7 changes against the middle of the louder state that stays.
2. **The second largest too,** against the second largest of the 7 windows that stay. That finds a hard crack that does not come each time.
3. **A counter-proof in the game:** with the view, one sample is pushed aside by twice the largest step so far, only when it goes one way. The check has to find it. It costs 11 s.
4. **The view without Unity,** as the echo has it: of three equal voices one stays outside, one stays inside and one changes. What the view adds to the sound makes no larger step while it changes (0.0560 in, 0.0448 out) than when it stays (0.0588), and cut over hard it would
   (0.1000 in, 0.1645 out). Each direction by itself, at idle, the same every time.

**Is that chance again?** Held against the 24 rounds above, each with each, 576 pairs in which nothing was known to crack (`CrackJudgeTests`, without Unity):

| | Called a crack by chance, limit 1.3 | Crack of 1.5 times the usual step at 4 of 7 | Twice at 2 of 7 |
|---|---|---|---|
| Middle of 14, as it was | 0 | not found | not found |
| Middle of each 7 | 0, at most 1.24 times | always | not found |
| Second largest against second largest | 0, at most 1.16 times | in 34 of 100 | always |
| Second largest against the middle, **not taken** | 3 in 100 | always | always |

- Before, even a crack of twice the usual step at 6 of 7 changes in one direction was found in only 8 of 576 pairs.
- Drawn at random from all windows instead of in their order, the first two together would call about 2 in 1000 by chance at 1.3 and less than 1 in 1000 at 1.4. The rounds were measured with the echo; for the view and for recovery nobody has measured such rounds.

**What it does not find:** a crack at a single change of seven, or a small one that comes only sometimes. A single window says nothing: an idling engine makes steps as large by itself, and whoever calls those a crack is back to chance. That is left to the tests without the engine's own steps, for
echo and view at idle. Not covered by any: the view while the truck drives, and the wind. What the view changes there is noise, and a hard cut is hardly larger than its own steps (0.162 against 0.143 driving, 0.100 against 0.090 for the wind), so this measure cannot tell. For recovery there is still
no test at the moment of switching.

**Run in the game on `384dac9`,** 2 January 2027, on the computer, in the editor: `hearing` passed three times out of three. Largest step, when switched in the worse direction / while it stays:

| | | First | Second | Third |
|---|---|---|---|---|
| View, limit 1.3 | middle of 7 | 0.0233 / 0.0274 | 0.0234 / 0.0274 | 0.0229 / 0.0254 |
| | second largest | 0.0269 / 0.0290 | 0.0271 / 0.0297 | 0.0249 / 0.0290 |
| Echo, limit 1.4 | middle of 7 | 0.0716 / 0.0751 | 0.0707 / 0.0708 | 0.0704 / 0.0717 |
| | second largest | 0.0779 / 0.0798 | 0.0804 / 0.0821 | 0.0768 / 0.0771 |
| Recovery, limit 1.4 | middle of 7 | 0.0231 / 0.0236 | 0.0234 / 0.0228 | 0.0233 / 0.0243 |
| | second largest | 0.0261 / 0.0253 | 0.0241 / 0.0235 | 0.0243 / 0.0265 |
| **View with a crack put in one way** | middle of 7 | 0.0479 / 0.0246 | 0.0542 / 0.0242 | 0.0584 / 0.0232 |
| | second largest | 0.0541 / 0.0259 | 0.0543 / 0.0259 | 0.0589 / 0.0269 |

- Without a crack put in, switching makes at most 1.03 times the step of staying. The crack put in makes 1.9 to 2.5 times, and was found each time. The other way, where none was put in, the middle stayed at 0.0198 to 0.0205.
- This measures samples on their way to the sound card. Nobody has listened.
