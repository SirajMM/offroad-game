# One snow for wheels and picture: A15

**31 December 2026,** milestone A15 of the [roadmap](../roadmap.md#a-simulation-engine). Changed: only the ground on trial. Today's ground looks as it did and the driving is the same to the bit. The way for today's ground is described below, for the owner.

## Where snow lies

| | Snow lies where | What makes its edge uneven |
|---|---|---|
| Wheels: `Land.Snow`, `SurfaceAt` | the height is above 46.5 m, up to 5 m more or less | the noise of the land, in waves of 22 m |
| Today's ground: `OffroadGround.shader` | the height is above 45 m, and not on steep faces | a photo of the forest floor, laid out over 91 m |
| Ground on trial, until now: `TrialGround.hlsl` | the same | two pictures of its own |

Three formulas, so three edges. Only one road gets that high, **Ridge Ledge:** for 91 of its 744 m wheels grip as on snow (0.20), and 109 m lie above 41 m without snow for them (gravel, 0.65). About 15,000 m² of the land have snow.

## Measured

The test `ground-snow` draws the land from straight above with its real shader, in even white light and without anything on it, and holds every quarter of a metre against what the wheels get. Snow is the only ground that is bluer than red; that this tells it
apart is judgement, looked at in pictures.

| m² | Snow for both | Only for the wheels | Only to the eye | Do not agree |
|---|---|---|---|---|
| **Roads,** today's ground | 448 | 78 | 94 | 28 % |
| Roads, ground on trial, until now | 507 | 20 | 319 | 40 % |
| **Roads, ground on trial, now** | 522 | 5 | 28 | **6 %** |
| Beside them, today / trial until now / now | 5,604 / 5,862 / 5,896 | 307 / 49 / 14 | 719 / 2,785 / 292 | 15 / 33 / 5 % |

![Left today's ground, right the one on trial](../images/snow.jpg)

Left today's ground, right the one on trial. Above, the west end of the snow on Ridge Ledge from above: white is snow for both, red only for the wheels, blue only to the eye. Below, the east end, from 9 m before it.

On faces steeper than 38 degrees the wheels would find snow where rock is seen, about 5,500 m² in all of them. Nobody drives there and snow does not hold there, so the picture is left as it is.

- **Today's ground:** on the road up, snow is seen in patches about 15 m before the wheels feel it, and in the tracks the earth shows through where they grip as on snow.
- **In the middle of the snow there is a bare place** on the road, about 6 m across: the road lies at 48.92 m and the snow begins at 49.14 there. Today's picture covers it with snow.

## What was changed, on trial

`Land.SnowFrom` says from which height on wheels grip as on snow. The driving does not ask for it; a test without Unity holds it against `SurfaceAt` at 32,000 places. `GroundMap` writes it into a small picture, one value for every second metre, 0.1 MB. The shader
draws its edge there, frayed into patches, on a road less than beside it: a road climbs so little that a hand's breadth of height is metres.

The shader reads one picture more, only above 38 m. What that costs on a phone was not measured.

## For the owner: the same in today's ground

It would change how the game looks, so it was not done.

- **How:** the fourth value of the colours of the land (`LandMesh`) is always 1 and nobody reads it. `Land.SnowFrom` fits in there, and one line of `OffroadGround.shader` compares the height with it instead of the photo. No picture more to read, no memory more.
  The large map takes its colours from the same place.
- **What would be seen:** on Ridge Ledge the snow would begin where the truck begins to slide, some metres further up than now, and there would be a bare place in the middle of the snow. The mountains would hardly look different.
- **The other way round,** wheels following the picture, would change the drive and needs a photo to be read for physics. Not proposed.

## Open

Snow is only a grip and a depth of 4 cm; packed or fresh, ice, and ruts in it are not in the game.
