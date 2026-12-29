# Ground and materials

## Ground

**The shape comes from the simulation, never from a decoration.** What is seen of a rut, its depth and its rim is the same field that carries the wheel.
Finer detail may be added between its points as long as it moves nothing by more than 2 cm (proposed) and never shows a way that is not there.

| Ground | What it does | What one sees |
|---|---|---|
| **Mud** | Flows, sticks, is pushed out | Rounded, torn rims; tread marks in the floor of the rut; water that collects at its lowest place; wet shine beside dull drier clods |
| **Snow** | Packs | Clean cut walls, pressed tread, crumbs at the edge, bluish shadow in the track |
| **Sand** | Slides back | Soft shoulders, half-filled tracks, ripples outside, a dust trail |
| **Water** | Resists and lifts | Bow wave and wake by speed, foam only where it breaks, stones seen through shallow water, wet marks at the bank |
| **Rock** | Holds | Broken faces, scratches and rubber where wheels pass, dry above and dark below |
| **Earth, gravel** | Loosens | Stones of all sizes, thrown gravel, dust when dry |

Today only mud deforms; the others follow with the [simulation](../roadmap.md#1-the-simulation-every-milestone). Until then they are not shown as if they did.

## Materials

Physically based, all of them:

| | Metal | Roughness | Note |
|---|---|---|---|
| Machine paint, used | 0 | 0.45 to 0.65 | |
| Bare steel, worn | 1 | 0.35 to 0.6 | Dark, not chrome |
| Rubber | 0 | 0.75 to 0.95 | Never pure black: colour from 0.03 |
| Wet mud | 0 | 0.1 to 0.35 | Colour about a third darker than dry |
| Dry earth, stone | 0 | 0.8 to 1 | |
| Water | 0 | 0.02 to 0.1 | |
| Canvas, seats | 0 | 0.8 to 0.95 | |

These are **judgement**, as a start for the first materials; they are corrected against photographs and measured tables.

- Colour textures hold no light and no shadow. Values between 0.03 and 0.8.
- **Wet is a state, not another texture:** darker and smoother, the same for truck and ground, driven by the simulation.
- Same density of detail on things that lie side by side: 512 px a metre near the truck, 1,024 on the truck (proposed).
- Large surfaces are broken up twice: at 1 to 3 m and at 15 to 40 m, so that no pattern is seen from the driver's height or the hill.
