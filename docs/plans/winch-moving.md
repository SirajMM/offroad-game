# The winch pulls something that moves: R1

**On trial, only with the trailer on trial, never in a release.** 31 December 2026, for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). The first step of a plan for recovery: winch the trailer out of the mud
or up a slope. Trees, posts and rocks keep today's winch, to the bit.

## What there was

From the code: the hook was a fixed point in the world, only the truck got the force, and while the drum turned the winch let the wheels of the truck roll free. That is right against a tree. Hooked to a trailer the truck would
have rolled to it.

## What is built

- **Two hooks on the trailer:** the ring at its drawbar and the end of its frame, both from its description (`TrailerController.LetWinch`). The one that looks at the truck is offered. Coupled, it has none.
- **The hook goes along** with what it is fixed to (`WinchAnchor.carrier`), **both get the same pull** the other way, each at its hook, and the closing speed counts both (`Winch.PullBoth`).
- **The truck holds itself** with all brakes while the drum turns and nobody drives. Whether the ground holds the truck is for the ground to say; nothing else does.
- **The brakes of the trailer open when the cable is tight,** 0.3 s behind like all its brakes, and close when it is loose or let go. On a slope it would roll off into a loose cable otherwise and tear at both. While the drum
  lets out they are open with up to 0.3 m of loose cable, so that the trailer follows; without that it could not be let down at all. Winding in with as little loose cable keeps them open, but does not open them.
- **Wound in on the flat, the trailer is not torn off again.** Since it has its [small wheel](trailer.md#the-small-wheel) it rolls a little faster than the drum after the first jerk, and the cable gets loose by 1 cm. Before, its
  brakes then closed and the cable caught it standing, with 32 to 44 kN every 2 s (measured in the game). With the brakes open alone the drum stayed 1 cm behind until the trailer had come to rest, and tore at it with 48 kN after
  7 s. So once the trailer comes slower than 0.9 of the speed of the empty drum, the cable is wound to where the hook will be at the end of the step. Later pulls are 6 kN now (calculated, headless). The 0.9 is judgement, tried
  out: at 0.95 the pull bounces, at 0.8 and 0.5 it is 11 and 25 kN.
- **What rolls down towards the winch is braked** once it comes faster than 1.5 times the empty drum, 1.8 m/s. The drum takes up loose cable at up to 3 m/s, so the 0.3 m alone never closed the brakes there: a trailer reached 3.6 m/s
  down 5 degrees and 4.1 down 12, now 1.8 and 1.9 (calculated, headless). The 1.5 is judgement: on the flat the first jerk alone gives 1.3.
- **All wound in, the brakes close,** also with the button still pressed: the drum stands then. In the last 2 m the drum slows down and what it pulls runs ahead of it, so it stops nearer than the 2.5 m of cable that are left:
  at 2.31 m, 0.17 of it loose cable and 0.05 to stop (measured, `lone-truck`). At worst it would be 1.7 m: 0.35 loose and 0.46 to stop from 1.8 m/s. Body to body they never came nearer than 2.22 m, and 1.61 without a brake.
- **Letting down, the drum waits** while more than 0.3 m hangs loose, as somebody who watches the cable would. Before, it came to rest on its brakes above a metre of loose cable. Down 12 degrees the empty trailer now
  comes 3.8 m in 4 s, measured in the game. Where nothing follows, as on level ground, no more cable comes out until the truck drives away from it.
- **The pull is worked out for the end of the step** (`Core/CableBetween`), see below.
- **Let go** when the trailer is set down elsewhere, stood up, coupled or switched off. After a start of the game too, with the word that is there already: the trailer is set down after the truck, so there is nothing yet to hook to.
- **A saved cable to a hook that moves can be taken up again** (`Winch.Restore`, `CableBetween.Restore`), for what already stands where it stood. So far that is the [stuck truck](stuck-truck.md) only. A steady pull stretches this
  cable by up to a fifth more than the one to a tree, and that is reckoned with: else it would start with too much pull. Its brakes are open or on before the first step, as the cable is tight or loose. In the file its foot is
  the hook itself; a tree, post or rock has its foot on the ground, so neither is taken for the other, also with a hand's breadth between them.

There is no setting of its own: there is no room on the page, and without the trailer it does nothing.

## Why the cable of the trees does not do

A cable is a stiff spring with a strong damper, 90,000 N s/m. Against a tree it moves the whole truck. The drawbar of an empty trailer pulled from the side gives way like 700 kg instead of 4,600, because the trailer turns; with the
truck at an angle too it is 530 kg. In one step of 0.01 s the damper then changes the speed by more than there was, and the pull swings up.

| 192 pulls without ground, truck 9.5 and 12.4 t, trailer 4.6 and 9.1 t, from all sides | Most the pull goes up and down between two steps | Times the cable bounced |
|---|---|---|
| Today's winch | 129,663 N | 7,498 |
| Motor and pull worked out together, the cure of [D32](winch-path.md#the-pull-of-todays-winch-flutters) | 3,578 N | 0 |
| And the pull that fits the speed at the end of the step | 666 N | 0 |

The second way holds here, but with little to spare: below about 460 kg it would swing up as well, and a lighter trailer is easily that. The third cannot: force = stiffness x stretch + damping x speed, with the speed that is
left after this force has worked. Both constants become smaller by the same share, and a steady pull stays the same. It is the implicit Euler step, which is stable for every stiffness and damping
([Catto, Soft Constraints](https://box2d.org/files/ErinCatto_SoftConstraints_GDC2011.pdf)).

| Other ways | Why not |
|---|---|
| A joint of Unity between both | It holds a length, but a drum that slips, a motor with a curve and a cable that only pulls would have to be built round it, and trees and trailers would have two kinds of winch |
| Smaller steps for the cable alone | Both bodies move only once in a step of Unity |
| A softer cable for things that move | It would feel different for each weight, and be right for none |

## Figures

Measured in the game on a computer by the test `recover-trailer`, 31 December 2026. The truck carries logs and weighs 12.4 t.

| | Trailer 4.6 t | Trailer 9.1 t |
|---|---|---|
| Without weight and ground, pulled straight or from the side: the middle of both moves | 0.4 mm | 0.5 mm |
| Flat gravel: the trailer comes, the truck moves | 13.1 m, 0.6 cm | 13.1 m, 1.3 cm |
| Out of deep mud, sunk in by | 17 cm: up to 47 kN | 38 cm: up to 64 kN |
| 20 degrees, truck on gravel, which can hold 79 kN: slope and rolling ask for | 16.3 kN | 32.5 kN |
| The cable then pulls steadily with; the truck moves | 16.6 kN; 5 cm | 32.9 kN; 6 cm |
| Let down for 2 s | 2.0 m, caught with 86 kN | 2.0 m, caught with 102 kN |
| Let go on the slope it rolls, then stands | 8 cm | 30 cm |
| 20 degrees, truck on ice, which can hold 12 kN | the truck slides over the edge | the same |

The cable pulls 0.3 to 0.4 kN more than slope and rolling ask for, which is what the [small wheel under the drawbar](trailer.md#the-small-wheel) takes. Before it had one, a leg dragged there with about 6 kN, and at 5 degrees
the empty trailer was not let down at all. Now it comes down there too: 5.1 m in 6 s, pulled up with 5.2 kN where slope and rolling ask for 4.9 (`recover-trailer`).

Hooked to posts and trees, straight, askew, round a post, let out and up the steepest hill, every place, speed and pull is the same to the bit as before (`winch-trees`, compared with the state before this work).

## Limits

- **The first jerk.** When a loose cable gets tight the pull jumps to about 50 kN for a moment, in the calculation. On ice that breaks the truck loose for a short way, even where it would hold a steady pull.
- **Let down, it catches the cable once, with 80 to 120 kN,** because the drum lets out at its full 1 m/s at once and the trailer needs up to a second to get as fast. On gravel the truck moves up to 12 cm by it, in the calculation.
- **Let go on a tight cable,** it rolls a little before its brakes have closed and stopped it.
- **More than 0.3 m of loose cable** has to be reeled in before a trailer that stands on a slope is let down. Its brakes would have to open above a loose cable otherwise.
- **Above 0.4 m/s only the rear wheels brake.** Below that the game holds all six; the handbrake works on the two rear axles. A truck that slides fast holds worse than one that stands.
- **The cable is straight.** Hooked to something that moves it does not bend around trunks, also with that trial on, and it goes through the trailer when that turns.
- **Brakes that open only on a tight cable** are judgement, not taken from a real trailer. Army practice says to release the brakes of what is towed, and to block the wheels of the vehicle that is the anchor if its weight is not
  enough ([ATP 4-31](https://ng.nc.gov/atp-4-31-recovery-and-bdar/open), 5-40 and 5-67). There are no blocks in the game.
- **The same source** reckons with a pull as large as the weight for a vehicle in mud up to its hubs, and twice that over the hubs (4-57, 4-58). These are rules of thumb for choosing a winch, not measurements of a soil.
