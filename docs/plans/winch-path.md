# A winch cable that bends round things: a first trial of A12

**30 December 2026,** for workstream A of the [roadmap](../roadmap.md). **A trial, switched off.** Development builds have a line for it in the settings, off (`Option.BentCable`); with it off the truck
drives to the same bit as before (test `vehicle`, `d65aef70`).

Today the cable is a straight line from bumper to hook. It is only checked when it is hooked; if the truck then moves, it goes right through trunks.

## What is built

- `Core/CablePath`: the way of a tight cable seen from above. The truck moves its end; when the free stretch touches a trunk it lies against it, on the side it came from, and comes off
  again when it is straight. It counts how far round it goes, also more than once.
- `Winch` can use it: the length of the cable then goes round the trunks, and the pull points to the first of them. Trunks and posts are the same ones the winch can hook to.
- Saved games keep which trunks it lies against, on which side and how far round, so a truck that hangs on a bent cable still hangs after a restart. Files without this hold a straight cable.
- `Core/DrumPull`: how a winch loses pull with every layer on its drum. **Not connected,** because it changes what the winch can do; that needs the owner's yes.

## Measured

Without Unity: round a corner 20.471 m, by hand 20.471; two laps count as two and come off again. 40,000 steps at random between 60 trunks: the length never changes by more than the truck
moved (0.02 mm), and the cable is at most 5 mm inside a trunk.

In Unity, test `winch-path`, a post beside the straight way:

| | Straight, as today | Bent |
|---|---|---|
| Cable inside the post | 25 cm, right through | 0.4 cm |
| Jump of the pull when it touches | - | None |
| Way the truck is pulled close to the post | 12 degrees to the side, to the hook | 16 degrees, to the post |

The truck itself comes out only 2 cm elsewhere: it rolls on its wheels, and those lead it more than the cable does.

## What was found about real winches

| | Figure | Source |
|---|---|---|
| Pull by layer of cable | 20,000, 18,173, 16,663, 15,361 and 14,254 lb on the first to fifth layer of a 20,000 lb winch | [Table in an Army manual](https://operatormanuals.tpub.com/TM-9-2320-279-10-2/TM-9-2320-279-10-20774.htm) or one of the pages found with it; read in a summary of a search, so to be looked up before it is used |
| Loss at a block | 3 to 5 % for each sheave | [New South Wales, dogging and rigging guide](https://www.nsw.gov.au/employment/dogging-and-rigging/guide/part-1-general-rigging-principles/lifting-equipment/winches-sheaves-and-purchases-flexible-steel-wire-rope/mechanical-advantage), also from a summary |
| Friction of a cable round a trunk | Nothing found | |

One 0.1 for each layer fits the five figures to 0.22 %. Ours pulls 100 kN whatever is on the drum. With such a drum it would pull that only with nearly all of its 40 m out, and about 71 kN
close to the hook.

Friction round a trunk changes nothing for a truck that pulls **itself**: the drum is on the truck, so the truck feels what the drum pulls. The trunk and the anchor feel the difference.

## Missing

- Rocks, houses, hill tops and other trucks: only upright trunks and posts count, however high they are.
- Trunks that break or are pulled out, and cables that tear.
- A block: the cable goes to a tree and back to the truck, with nearly twice the pull at half the speed. Together with layers this makes a choice for the player.
- The buttons to choose a tree beside the way. That is a decision about the game.
- The cost on a phone. Without contact it is one short search through the trunks around.
