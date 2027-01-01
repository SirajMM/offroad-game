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
