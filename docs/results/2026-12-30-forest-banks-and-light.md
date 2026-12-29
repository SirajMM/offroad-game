# Trial: banks, shade, grass and mud holes of the forest road

30 December 2026, branch `trial/forest-corridor`. A trial, never merged, **not measured on a phone**. It goes on from the
[forest corridor](2026-12-30-forest-corridor.md). Everything here was counted or looked at on the computer. It changes the picture only.

## What changed

- **Banks:** each photo lies on the side of the ground that it fits, so no slope draws it out by more than about 1.4. Banks along a road of wet earth are
  earth with crumbs, washed-out stones and moss. Road and bank meet where the ground turns up. A few thin roots and stones stick in the bank. On walls of
  rock the broad pattern no longer turns into stripes.
- **Shade:** the soft light of the trial is 20 to 40 % stronger, with warm light back from sunlit ground, and trees hide less of the sky. Only trial
  shaders read it. Truck, scene settings and today's ground have the light they had.
- **Grass:** height, dryness, density and colour change in patches of about 9 m and 2 m; less yellow. The orange fronds in the middle of ferns are gone.
- **Mud holes in roads:** dark churned mud with pools along the wheel tracks. Picture only: the water stands at most 3.4 cm over the lowest place near it.
- **Far trees:** the picture of a far tree takes over from the top down between 41 and 47 m, with dots only in a narrow band.

## Triangles

| Place | Before | Now | Change | Limit (+5 %) |
|---|---|---|---|---|
| Forest | 215,100 | 214,903 | -0.1 % | 225,855 |
| Track | 207,441 | 207,964 | +0.3 % | 217,813 |
| Truck | 85,732 | 85,481 | -0.3 % | 90,018 |
| Stones | 93,360 | 93,853 | +0.5 % | 98,028 |
| Canyon | 59,024 | 60,333 | +2.2 % | 61,975 |

What is drawn into the shadows is left out, before and now.

## Share of dark points

Points of the picture below 5 % and below 10 % brightness, as stored in the picture.

| Place | Below 5 %, before | now | Below 10 %, before | now |
|---|---|---|---|---|
| Forest | 0.6 % | 0.4 % | 4.8 % | 4.2 % |
| Track | 3.9 % | 2.3 % | 16.4 % | 13.1 % |
| Truck | 4.5 % | 2.7 % | 13.4 % | 10.7 % |
| Stones | 1.4 % | 0.6 % | 6.6 % | 3.6 % |
| Canyon | 0.8 % | 0.2 % | 7.0 % | 2.0 % |

## Texture reads

From the code, not measured:

- Ground: one more on gentle slopes of banks of wet earth. Steep ones read two in place of the three to seven for rock. All other ground: the same number.
- Mud, plants, stones: none more. Trees: none more at a point of the picture; from 32 m on the shadow is read twice at each corner of a tree.
- No new texture, no new pass over the whole picture, no see-through layer, no alpha test on plants.

## Checks

On the code of this state:

- "ground missing": passed, 64 places, no point of the picture different.
- "ground vehicle": passed, `d65aef70` twice.
- "ground pictures" from the same places before and now, looked at side by side. The cab of the truck is the same in both.

## What still looks wrong

- Close by, banks are still soft beside the sharp road, and in flat view their pattern looks drawn out. They are a picture on a smooth shape of 1 m steps:
  no stone or overhanging turf breaks their outline. The roots are few and hardly seen.
- A pale patch of bare ground is left on top of the left bank in the view "track".
- Trunks and the undersides of near spruces are still very dark.
- The front of a mud hole begins in a visible line across the road, and its pools look grey and flat.
- Grass on banks stands in rows in places. Tips of far grass are still pale.
- The change of far trees was looked at in single pictures only, not while moving.
- Not looked at: other light or weather, a drive at speed, a phone.
