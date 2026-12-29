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
Every 30 s, when the app is left and when it ends. A wheel keeps for itself how deep it stands, so ruts that are lost or half a minute older than the truck only change what the ground looks like and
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

## What is missing

- **Shape.** The ground is drawn flat with light and an offset, not with real depth. Wheels go below its surface, as before. Earth pushed aside is not shown.
- **Soil** (A14): sinking by pressure and passes. The passes are counted for it, nothing uses them yet.
- **Water in ruts** in the picture of today; the forest trial shows it.
- Ruts do not grow old, and rain does not wash them.
- Side walls do not push the wheel, so a deep rut does not hold the truck as a real one does. In mud that is the same.

## For the owner to decide

Whether it drives well, and whether ruts should lie in every saved game from the start or begin whole.
