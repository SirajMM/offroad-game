---
paths:
  - "Assets/**/*.cs"
  - "Assets/**/*.shader"
  - "Assets/**/*.hlsl"
  - "Assets/**/*.mat"
---

# Mobile performance rules

How to choose a technique: [technology rules](technology.md). The limits are in `docs/performance.md`. The graphics chip is the bottleneck on the one phone measured so far.

Do not make an important simulation simpler to gain speed: see the [vision](../../docs/vision.md#quality). Quality levels and
adaptive settings change the picture only, never how the truck drives.

## Before and after

Measure on a phone before and after a change made for speed, with the same scene and settings. Keep it only if it helps.
A number from the editor or a computer does not count for a phone.

## Processor

- No garbage in code that runs every frame: no `new` classes, LINQ, closures, text building or boxing. Reuse lists and
  arrays.
- Pool what appears and disappears often. Use the `NonAlloc` forms of physics queries, with a layer mask.
- Spread heavy work over frames. Work that need not run every frame should not.
- Known: 3,000 ground rays a second for the truck. A second truck doubles that.

## Graphics

- Count pixels first: see-through edges, overlapping layers and many texture reads cost most.
- Every object repeated more than a few times needs LODs and a distance at which it goes away.
- Share materials. `renderer.material` makes a copy; use `sharedMaterial`, or a copy on purpose.
- Only what makes a visible shadow should cast one. One light with shadows.
- New full-screen effects need a measurement and a way to switch them off on weaker phones.

## Shaders

- Custom shaders keep all material values in `UnityPerMaterial`, the same in every pass, so the SRP Batcher works.
- `half` for colours and directions, `float` for positions and texture coordinates in the world.
- Read textures only where they show. Inside a branch use the `_GRAD` forms.
- Keep keywords few; each doubles the variants. Prefer `shader_feature_local`.
- Check on Vulkan and on OpenGL ES 3.

## Memory and heat

- Set a budget before adding textures or models. Large areas are loaded and unloaded in pieces.
- Short runs lie: phones slow down when warm. Check 20 minutes before calling a speed steady.
