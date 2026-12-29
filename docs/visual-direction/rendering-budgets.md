# Rendering budgets on phones

Limits for the whole game are [targets](../performance.md#targets); their shares by workstream are in the [roadmap](../roadmap.md#12-budgets-on-phones); the truck has
[its own](../plans/vehicle-asset.md#budgets). Here is only what an artist or a shader needs besides. **All proposed;** corrected by the first
finished scene on a phone.

| | Flagship | Mid-range |
|---|---|---|
| Triangles in the picture | 1,000,000 | 450,000 |
| Draw calls after batching | 300 | 200 |
| Textures in one material | 4 | 3 |
| Largest texture: truck, ground | 2,048 px | 1,024 px |
| Compression | ASTC 5x5 for bumps, 6x6 for the rest, 8x8 far away | The same |
| See-through layers over each other, on average | 1.5 | 1.3 |
| Lights besides the sun that cast shadows | 1, only at night | 0 |
| Passes over the whole screen | 2 | 1 |

- **Every picture effect has a switch and a measured price.** Its price is the difference between two runs at the same place, with and without, at a fixed
  resolution, at least two runs each.
- **Room first:** the graphics chip has [none to spare today](../performance.md#targets). A new effect is accepted when its cost fits, or when a saving of the same size comes with it.
- **Not a saving:** fewer plants, no shadows or less of the world, only to win frames.
- Quality levels change resolution, textures, distance and density. Never ruts, sinking, what can be seen of danger, or driving.
- Heat counts: what holds 60 frames for a minute and 45 after fifteen is a 45-frame solution.
