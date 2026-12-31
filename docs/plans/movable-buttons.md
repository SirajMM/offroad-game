# Buttons that can be moved

**31 December 2026,** workstream B, first step of B2. The sketch came first; the first way below is now built as a **trial**, in development builds only, and nothing moves until somebody moves it. The look and what may be moved are for
the owner to agree. No thumb has tried it on a phone yet.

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
| Classes | `MovedButtons` (what is stored, what is allowed), `PlacesPage` (dragging), `DrivingDisplay.Moves` |
| Read | Every number is checked. After another size of buttons or text, another way to steer or another screen the shift is made smaller until nothing overlaps; if that is not possible, the usual place |
| Little room | On a phone the usual places are tight: steering has the winch right above it and goes higher only after the winch was moved aside. The page says "no room there" while a finger holds a group where it cannot stay |
| Not looked at | The place for messages and the marks in the world stay where they are; a group that is moved up there can lie over them. Both are only read, but for the buttons on trees while a hook is chosen |

## Ways compared

| Way | Judgement |
|---|---|
| **Four groups, shifted from their usual places** | **On trial.** Little to learn, nothing can be lost, and new buttons come with their group |
| Every button by itself, with its size | What shooters offer. Twelve things to place on a phone, and each new button has no place in old arrangements |
| Three finished arrangements to choose from | Simplest, but the reach of a thumb is not one of three |
| Only a height for each side | Covers most of it, since thumbs differ mostly in height. The smaller first step, if four groups are too much |

## Tests

`interface-places`: 4,000 made-up pages and stored texts that cannot be; then with made-up fingers move, keep, steer there, restart, left hand, leave without keeping, usual again; 168 arrangements on seven shapes of display with every size, for both hands and all ways to steer.

## For the owner

- Four groups, or only the height for each side as a first step?
- Shall the size be changed there too, by group? Today one line does it for all.
