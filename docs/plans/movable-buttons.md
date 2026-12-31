# Buttons that can be moved

**31 December 2026,** workstream B, first step of B2. **A plan with a sketch: nothing of it is built.** The look and what may be moved are for the owner to agree.

![Sketch: the driving display today and while its groups are moved](movable-buttons.svg)

## What moves

Four groups, each as a whole, so that what belongs together stays together: **steering** (buttons, slider or wheel), **pedals** (drive and brake), **switches** (all-wheel, lock, gears, parking brake) and **winch** (hook, back on the wheels,
trailer). Pause, job, map, the strip and the place for messages stay: they are read, not held, and the camera and the marks in the world are laid out round them.

## How

1. Settings, CONTROLS, "Places of the buttons": MOVE. The driving display opens over the standing game, the four groups with an edge.
2. A finger drags a group. It goes in steps of 8 points, never outside the safe area.
3. Where it would lie on another one or on what stays, it turns red, and goes back to its last good place when it is let go. So no arrangement can hide a button.
4. DONE keeps it, USUAL puts all back, the back key asks nothing and keeps nothing.

## In the code

| | |
|---|---|
| Where | `DrivingDisplay.Arrange` works out the usual places as today. After it each group is shifted. Without a shift nothing changes, to the bit |
| Stored | In PlayerPrefs beside the other settings, not in the saved game: a version and for each group its shift in points, counted towards the middle and upwards, so that it stays right for the left hand. Phones and tablets apart |
| Read | Every number is checked. After another size of buttons or text, another way to steer or another screen the shift is made smaller until nothing overlaps; if that is not possible, the usual place |
| Rules of where it may lie | In a class without Unity's screen, tested alone with thousands of screens and shifts |

## Ways compared

| Way | Judgement |
|---|---|
| **Four groups, shifted from their usual places** | Proposed. Little to learn, nothing can be lost, and new buttons come with their group |
| Every button by itself, with its size | What shooters offer. Twelve things to place on a phone, and each new button has no place in old arrangements |
| Three finished arrangements to choose from | Simplest, but the reach of a thumb is not one of three |
| Only a height for each side | Covers most of it, since thumbs differ mostly in height. The smaller first step, if four groups are too much |

## Tests

Shifts and screens at random without Unity: never outside, never overlapping, at least 48 points for each button. In the game with made-up fingers: move, keep, restart, left hand, largest text, usual again. Pictures of the shapes of display in `interface`.

## For the owner

- Four groups, or only the height for each side as a first step?
- Shall the size be changed there too, by group? Today one line does it for all.
