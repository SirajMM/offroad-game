# Ruts along the routes, in the game and switched off

**30 December 2026,** workstream D with A. First step of D1 and D2 of the [roadmap](../roadmap.md#d-terrain-and-environment). Until now wheels left ruts in four patches of mud; now they can on every
soft ground of the land: wet earth, grass, sand, snow. **Switched off:** driving stays as it is until the owner has tried it and said yes.

## How it works

| Part | Does |
|---|---|
| `RutStore` (Core) | Keeps depth in mm and passes for each cell of 5 cm, in pieces of 1.6 m that are made when a wheel presses there. At most 1365 lie open, 4 MB; the others are packed, and nothing is lost |
| `TruckController.Ruts` | Null: as before. Otherwise every wheel on soft land presses as deep as it sank, and feels the rut in front of it by the **same rule as in mud** (`RutAhead`): it is led down into it and pushes less earth |
| `RouteRuts` | Switches it, by a line under Settings, Picture in development builds. Tests use `ruts-` before the name of a part, also `ruts-axles-` |
| `RutPicture`, `OffroadRuts.hlsl` | A picture of 51 m round the truck that wraps round; the ground shader makes slope, depth and colour of it. It only reads |

How deep a wheel sinks has **not** changed: 3 cm in wet earth and grass, 4 in snow, 13 in sand, at the usual load. No new value in the simulation.

A rolling wheel presses only the cells below its middle, a standing one its whole hollow. The rut is the same, for a fifth of the work.

**Saved** in `ruts.save`, a file of its own beside the progress with the same protection: written beside the old one, read back, the one before kept. The format of the saved game has not changed.
Every 30 s, on another thread since 31 December 2026, copied 32 pieces a picture: with the 1365 that may lie open a picture waits 0.10 ms at most, all at once 1.2 to 1.9 ms (measured in the editor, where the very first save of a session takes 1.2 ms however few there are); when the app is left and when it ends. A wheel keeps for itself how deep it stands, so ruts that are lost or half a minute older than the truck only change what the ground looks like and
how easily it rolls on. Damaged, the ones before are used; from a newer game, they are left alone and the ground is whole. A new game puts them aside as a copy. When ruts get walls that hold a wheel,
truck and ruts have to be saved together; tried on the branch `trial/rut-storage`.

## Measured on a computer

| | Result |
|---|---|
| A wheel and its rut | 4 mm apart at most, in 5 cm on wet earth and 17 cm in sand |
| Same throttle for 9 s on wet earth | 21.3 m without ruts, 22.1 m the first time (the rear axles roll in the ruts of the front one), 22.7 m the second time |
| Gravel | Keeps none |
| Switched off again | The same drive; the scripted drive keeps its checksum |
| A physics step in the editor | 82 µs without, 117 to 123 µs with ruts |
| Garbage | None in known ruts; new pieces are made while there are fewer than 1365 |
| Tracks of another place in the picture | None, driving, set down 51.2 m on, and flying at 25 m/s |

Without Unity: three passes count as three at any speed, a wheel fits its own rut within 2 mm, saved and read again it is the same to the bit, and 5,000 damaged saves stop nothing.

**Not measured:** a phone, neither the step nor the picture (one more picture read on the land, six within 23 m of the truck).

## Ruts in the mud, kept

31 December 2026, for A18 and debt D23. On trial and off: Settings, PLACE, "Ruts in mud". It works without ruts along the routes, and does not change how mud is pressed. [The ways compared](../architecture-decisions.md#50-ruts-are-kept-in-a-file-beside-the-progress-copied-in-the-frame-and-packed-outside-it).

| Part | Does |
|---|---|
| `MudTracks` (Core) | Copies the patches that changed and packs their heights in whole mm |
| `MudRuts` | Every 30 s, half way between the saves of the progress, and when the app is left. Off: reads and writes nothing |
| `GroundFile` | For both kinds of ruts: copied between two steps, packed and written by another thread, read back, the one before kept. When the disk refuses, it is tried again with the next save |

| Measured on a computer | |
|---|---|
| Truck stuck 44 cm deep, saved and opened | 0.05 mm away, wheel load 8 N different, no jolt |
| Mud before and after | 0.44 mm apart at most |
| Copying, in the frame | 0.02 ms, at most 0.04; 1 KB of garbage for starting the thread, every 30 s |
| Packing, on another thread | 0.6 ms |
| Waited for when the app is left | 3.3 ms |
| File after digging in once | 1.5 KB. A patch of 12 by 40 m driven through once 11 KB, eight times 20 KB before it is text; the worst there can be 73 KB a patch |
| Progress with it and without | The same to the byte |

Damaged, empty, missing or cut in half: smooth mud, the progress as always. Each map has a file of its own; a new game puts it aside. The file of the routes holds 1.5 MB at most, then the ruts go that no wheel has used for longest.

**Not measured:** a phone, neither the copying nor its storage.

## What is missing

- **Shape.** The ground is drawn flat with light and an offset, not with real depth. Wheels go below its surface, as before. Earth pushed aside is not shown.
- **Soil** (A14): sinking by pressure and passes. The passes are counted for it, nothing uses them yet.
- **Water in ruts** in the picture of today; the forest trial shows it.
- Ruts do not grow old, and rain does not wash them.
- Side walls do not push the wheel, so a deep rut does not hold the truck as a real one does. In mud that is the same.

## For the owner to decide

Whether it drives well, and whether ruts should lie in every saved game from the start or begin whole.
