# Saves made while the truck drives, 31 December 2026

A phone wrote after a start on the large map: "the truck cannot stand as it did, it would start with 0.08 g", and set the truck down anew. Why, how far it moves, and whether every such save does it. On a computer, branch `feature/sim-wheel-hits`; nothing of saving was changed.

## Why

The truck was driving when that game was saved. `GameSave` writes how the tyres are stretched only while the truck stands, below 5 cm a second; in that save the list is empty. While it drives its springs are never quite in balance. When the game starts again it stands still in the same pose, and what is missing is the unrest.

**Worked out** from the place, the sinking and the parts in that save, on the land of today: the springs carry 87.0 of 94.5 kN, 0.079 g too little. That is the 0.08 g of the message. So it was neither the ground, which is the same, nor the larger tyres, axles and winch, which are counted in.

## How far, and how often

**Measured** in the editor, test `moving-save`, commit 632ee74: four routes, a save every 2 s of the drive, 45 on each, put back as the game does it.

| Wheels | Set down anew, of 180 | Unrest at most | Moved at most |
|---|---|---|---|
| Today's | 89 | 0.75 g | 1.9 cm, 1.1 degrees |
| Tyres that give way, on trial | 100 | 0.97 g | 3.3 cm, 1.3 degrees |
| Rear pair, on trial | 97 | 0.55 g | 2.0 cm, 0.6 degrees |

None had to stand somewhere else. A truck that is saved while it stands stands as it did, on all four routes and all three kinds of wheels.

## What it says

- About every second save made while driving is set down anew. It costs the player nothing but the speed, which is not saved in any case.
- The limit of 0.05 g is right: a truck that stood is not touched by it. The message sounds like a fault and is none.
- Not tried: with a trailer, on the cable, and on the large map itself.
