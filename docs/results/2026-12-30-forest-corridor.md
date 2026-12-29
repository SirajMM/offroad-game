# Trial: a stretch of wet forest road

30 December 2026, branch `trial/forest-corridor`. A trial, never merged, **not measured on a phone**. Everything here was counted or looked at on the
computer. It changes the picture only: the scripted drive keeps its checksum `d65aef70`.

## What changed

- **Forest:** 83 groups along the Forest Track from 78 to 292 m, with 696 trees, 39 mossy boulders and 23 fallen trunks, and gaps between them.
  Undergrowth is thickest at the feet of the groups. The trees of the land are the same. None of the new things has a body, so each hard one is asked to
  stand at least 6 m beyond the edge of every road and lay-by; the nearest stands at 6.4 m.
- **Road:** wetness in three sizes (20 m, 2 m, 40 cm), darker wheel tracks, puddles that mirror sky and tree tops, with a dark edge and a soaked rim.
  Banks beside the road are earth and moss in place of pale rock.
- **Movement:** a fine tree bends into the plain one in place of melting in dots, and far trees lean as near ones do.
- **Shadows:** only trees whose shadow can fall into the picture are drawn into it.

## Triangles

| Place | Before | Now | Limit (+10 %) |
|---|---|---|---|
| Forest | 201,489 | 215,100 | 221,638 |
| Track | 190,377 | 207,441 | 209,414 |
| Truck | 80,806 | 85,732 | 88,886 |
| Stones | 98,136 | 93,360 | 107,949 |
| Canyon | 64,328 | 59,024 | 70,760 |

These numbers leave out what is drawn into the shadows, before and now. With shadows that end at 45 m, as on a phone, the trees add 38,456 (forest) and
46,394 (track) triangles there. The same number was not counted for the state before.

## Texture reads

- Ground: one more, only on roads of wet earth. The mirrored tree tops and the banks are worked out without a read.
- Trees and boulders: none more. No new texture, no new pass over the whole picture, no see-through layer, no alpha test on plants.

## Checks

- "ground missing": passed, 64 places. It now looks at the shadows of trees too. That found a real fault on the way: shadows that fall down a canyon wall
  were left out. The light is now followed from each tree to the ground.
- "ground vehicle": passed, `d65aef70` twice.
- "ground pictures walk slowly", 36 pictures 5 cm apart at two places: nothing jumps from one to the next.
- Preparing takes about 1.7 s on the computer, 1.3 s before.

## What is open

- The phone: the state before had nothing left at 60 pictures a second. More trees, more shadows and one more read can only cost more.
- Far trees still change in fine dots between 44 and 47 m.
- Steep banks look smeared and blurred close by. The mud holes in the road are streaky. Grass is too even and too yellow.
- Young trees of the groups have only a round shade at the foot, no real shadow.
- A truck that leaves the road by more than 6 m can drive through the new trees and boulders. Before this could be more than a trial, they need bodies, which
  changes the simulation and is for the owner to decide.
- Not looked at: the stretch in a drive at speed, other light or weather.
