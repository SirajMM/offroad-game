# A truck that was put down was thrown up, by chance

1 January 2027, on a computer, in the editor without a window, from `55e06a3`. Found by the test `steps`: the same drive over the logs with cargo ended at 52.705 m instead of 51.850.

## What it was

`TruckController.Recover` lifted the body of the truck by 1.5 m, but not its transform. The wheels are looked for from the transform. It follows the body only with the next picture. When a physics step came before that, the wheels were found where the truck had stood before, deep in the ground,
all six springs at their end: 395 kN on each wheel for one step, where about 20 are usual.

| 30 times the same drives, every step compared to the bit | Differ from the first |
|---|---|
| Before | 13 of 29, always from the first step after the truck was put down; one ended somewhere else (52.705 m) |
| With `Recover` cured | 3 of 29, all at the one place where the test itself lifted the truck in the same way; all ended the same |
| With that line of the test cured too | **0 of 29,** the same to the bit over all 8,900 steps |

## Whom it met

| 100 times each, at 30, 60, 120 and as many pictures a second as possible | Thrown |
|---|---|
| As a player does it, from a picture | 0 |
| From a physics step, as the tests do it | 16, all at 30 pictures a second |

So no player was thrown up by RECOVER. Two runs of 30 December had the same jump with steps of 12.5 ms, where no check looks at it.

## The cure

The transform is set with the body. The scripted drive is the same to the bit, `d65aef70`, and so is every line of `vehicle`. `steps` has a check of its own now: 20 times put down between two steps, 18 of them within one picture. **With the cure 0 of 20 are thrown, without it 18.**

The values of `steps` after each putting down changed a little, because they came from the throw before: over the logs 52.705 m instead of 51.850 at 10 ms, 53.603 instead of 52.180 at 12.5 ms.

`winch-trees` compares the winch to the bit with a number, and puts the truck down five times, four of them from a physics step. Its number held the throw and had to change. That the winch itself is the same was shown from the other side:

| `winch-trees` | The five sums |
|---|---|
| Without the cure, as it was | `e8467164 0a87f33a 8a80b0a3 ac994493 9ad6ba58` |
| With the cure | `e8467164 9fa59b81 1a9fc7e7 c62bd36e 89326911` |
| **Without** the cure, but the test sets the transform itself after putting the truck down | `e8467164 9fa59b81 1a9fc7e7 c62bd36e 89326911` |

The first place is put down from a picture, so its sum never changed.

**Left as it is:** `damage`, `save-...`, `tyres` and the whole round lift the truck by its body alone in five places of the tests. Their limits are wide enough for either.
