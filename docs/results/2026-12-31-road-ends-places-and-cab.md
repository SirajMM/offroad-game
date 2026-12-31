# Trial: where roads begin, the loading places, the light in the cab, the far steps of the truck

31 December 2026, branch `trial/night-picture-2`. Trials, off by default, in development builds only. **Nothing here was measured on a phone.** It goes on from
[the yard of the depot](2026-12-31-forest-cost-and-yard.md). Colliders, ground, grip and driving are the ones of before.

## The line where a road begins on the field

A road of the hills ended on the flat field in a straight line across. `ground-ends-why` looks from straight above at all eight places where a road meets the field, measures how much brightness changes over the
edge, and switches off one suspect at a time (measured in the editor):

| Switched off | Forest Track | Sand pit | Canyon |
|---|---|---|---|
| Nothing, as it was | 228 % | 775 % | 237 % |
| Shadows | 228 % | 775 % | 237 % |
| Yards and water of the map | 86 % | 775 % | 237 % |
| The whole map | 444 % | 307 % | 32 % |
| The photos of the ground | 125 % | 271 % | 37 % |
| **The other shader: both sides drawn by one** | **42 %** | **4 %** | **8 %** |

So it was neither height (the ground drops by at most 4.5 cm there), nor normals, nor shade. **Two meshes meet, and only the shader of the hills knew that there is a road and of which earth.** The field now reads that from a
small map along its edge (320 x 520 points, 0.7 MB) and paints the last 11 m as the land behind it; the earth of the road is carried on and gets lost in patches. Two smaller lines went with it: yards ended 2 m before
the field does, and grass became denser in one step.

**After:** none of the eight places has a step that is larger than those elsewhere on the same road. The check itself is checked: with the field painted as before it finds the line at four of the eight.
**Left:** the 4.5 cm drop at the beginning of the Forest Track is still there, as wheels feel it. It can be seen only from very near.

## The loading places

Huts, stacked logs, drums, crates and boards at all five places are drawn in a design of our own, by code and with drawn pictures; only the bark is the photo the game already has. They stand where the plain ones stand, whose bodies
stay as they are and are only not drawn: `ground-places` compares all 52, and looks that nothing up to 1.9 m stands out more than 20 cm beside what is touched (found: 17 cm).

| Place | Near | From about 45 m | From about 110 m | Before |
|---|---|---|---|---|
| Depot | 17,888 triangles | 2,662 | 534 | 12,212 in 45 parts |
| Logging camp | 7,942 | 2,016 | 388 | 6,464 in 33 parts |
| Quarry | 9,894 | 1,335 | 237 | 6,792 in 19 parts |
| Radio station | 4,708 | 1,216 | 160 | 3,300 in 13 parts |
| Drill site | 10,616 | 1,232 | 194 | 7,508 in 22 parts |

- **One draw call a place** instead of up to 45, and once more for each part of the shadow. At night one more for the light on the ground. The distances hold for the detail level of phones and the depot; smaller places change nearer.
- **One picture of four layers,** 512 x 512, 5.6 MB as it is made at the start, not compressed. Making pictures and shapes takes about 0.6 s on the computer, in the time the place is loaded. That is long for a phone; the pictures could be stored instead.
- The [budget](../roadmap.md#12-budgets-on-phones) has 3 ms for plants, trees and stones and none for buildings. What the places take of it is not measured.
- The lamp at the door and the window are lit in the evening and at night. No shadow comes from that light, and it does not light the truck.

**Below a finished game, by eye:** boards are flat pictures with straight edges, without splinters or bent ends; all huts are one design in several sizes; the yard is tidy, without tools, tracks to the door or rubbish; the window shows a
drawn room. Lattice towers, stone blocks and the coloured signs at the roads are still the plain ones.

## The cab

- **Fuel gauge,** between the large dials: eight fields from E to F, amber from an eighth, red from a sixteenth. It is there only while the tank on trial is switched on, and no trace of it otherwise.
- **Light that comes in through the panes.** Before, the inside got the light of the open sky, lifted evenly: light, but flat. Now each point sees screen, side windows and rear window as large as they are from there, with sky behind them from
  the floor and land from the roof. The patch of sun lights what is round it, and the rest goes from wall to wall. **A stand-in, not a calculation of light:** how much comes back and how bright it is shown are judged by eye.
- The colours are worked out when the light outside changes, the place of the patch of sun for each picture. Each point inside costs four panes worked out at once and, while the sun comes in, two more looks at the shadow.

Brightness of 255, before and now (measured in the editor by `truckmodel-cab`; "spread" is how far light and dark parts lie apart):

| | Seen from | Darkest twentieth | Middle | Spread |
|---|---|---|---|---|
| Day | the seat | 11.2 to 11.1 | 43.1 to 46.0 | 1.94 to 1.78 |
| Day | the seat, to the corner | 11.2 to 10.0 | 44.0 to 53.9 | 1.40 to 1.87 |
| Day | the dash, to the rear | 16.8 to 11.4 | 36.5 to 45.5 | 1.42 to 2.45 |
| Evening | the seat | 6.9 to 8.2 | 24.6 to 26.1 | 1.97 to 1.88 |
| Evening | the seat, to the corner | 5.5 to 3.6 | 24.0 to 26.5 | 1.57 to 1.90 |
| Evening | the dash, to the rear | 4.4 to 3.3 | 20.8 to 22.9 | 1.88 to 1.91 |
| Rain | the seat | 12.0 to 8.9 | 39.1 to 38.7 | 1.41 to 1.46 |
| Rain | the seat, to the corner | 14.0 to 9.9 | 44.9 to 46.4 | 1.68 to 2.10 |
| Rain | the dash, to the rear | 18.0 to 15.1 | 41.5 to 45.1 | 1.73 to 2.23 |
| Night | the seat | 0.0 to 0.7 | 5.8 to 6.7 | 4.35 to 4.06 |
| Night | the seat, to the corner | 0.0 to 0.0 | 2.7 to 4.5 | 2.96 to 3.63 |
| Night | the dash, to the rear | 0.0 to 0.0 | 1.3 to 3.0 | 3.78 to 6.35 |

- **Rain and evening:** a first version made the cab darker in rain (middle from the seat 39.1 to 32.0), because it had only the panes and lost what a closed sky gives from everywhere. Now `CabLight` works out how much of the light
  outside is the sky's and how much the sun's. The more the sky gives, the more reaches every place evenly and the less comes straight from the panes. By day and at night this share is nought. The test fails when the middle in rain or
  evening falls more than a tenth below the old value.
- **Not solved:** the darkest places are still darker than before in rain and in the evening corner, most of all black floor, chrome rings and levers, which mirrored an open sky inside the cab before. From the seat the spread by day fell.

**Still open:** the wall behind the seats is one even area; seats have no wrinkles or wear; nothing but the dials lights the cab at night.

## The far steps of the truck

`truckmodel-far` shows step after step at the distance where the game changes them, from four sides, in points of a screen 1,080 high at 60 degrees. It counts how far the outline moves on average, and how many points of the
truck appear or go.

| Change | Before at | Points that jump there | Now at | Points that jump there | Outline moves |
|---|---|---|---|---|---|
| 125,150 to 38,672 triangles | 17 m | at most 0.3 % | 17 m | at most 0.3 % | 0.21 points |
| 38,672 to 9,174 | 56 m | at most 1.6 % | **80 m** | at most 1.2 % | 0.16 points |
| 9,174 to 2,336 | 145 m | 2.5 to 3.2 % | **400 m** | none | 0.12 points |

- What went at 145 m were mirrors, roof rail, front bar and grille. At 230 m up to 4.3 % still jumped, because the truck is smaller there and each point weighs more; so the last step went to 400 m.
- **The shapes are the ones of before.** Only the distances moved, so near by the far steps are as crude as they were. The price: up to 29,498 more triangles between 56 and 80 m and up to 6,838 more between 145 and 400 m, for one truck.
- The limits, half a point for the outline and 1.5 % for points that jump, are judgement. A single picture was compared, not a moving one.

## To measure on a phone

1. The depot in the picture, with the loading places of this trial and without: graphics chip and time to load.
2. The view from the seat with sun coming in, before and after: the light of the cab fills most of the picture.
3. Memory: 5.6 MB for the places, 0.7 MB for the edge of the field.
