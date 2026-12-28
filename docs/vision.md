# Vision and quality standards

Set by the owner on 28 December 2026. Permanent: every decision, feature and optimization has to bring the game closer to
this. It describes the **aim**. What exists today is in the [README](../README.md#what-works), what is missing in the
[roadmap](roadmap.md).

## What we are making

A high-end, ultra-realistic off-road simulation for Android and iOS, with the depth and picture quality of SnowRunner as the
measure. The long-term aim is one of the most advanced and realistic off-road simulations that phones can run.

It is **not** a casual truck game, an arcade racer, a low-quality mobile simulator, a physics demonstration or a throwaway
prototype. The prototype of today is the foundation of the complete game.

## Goals

1. Vehicle physics of simulation grade
2. Very realistic contact with the ground
3. A picture close to photographs
4. Sound of vehicle and surroundings that draws you in
5. Large, detailed, believable landscapes
6. Deep customization and progress
7. A professional game from start to end
8. Engineering for phones first
9. A structure that can be maintained and can grow
10. Professional open-source development

## Quality

**Never make an important simulation simpler just because it runs on a phone.** Look for a better way first:

- better algorithms, and detail that follows distance and need
- dividing work between processor and graphics chip, and over several threads
- Jobs and Burst, for bottlenecks that were **measured**
- space divided into cells, simpler versions far away, instancing, loading parts of the world as needed
- lighter shaders, resolution that adapts, care with memory
- easing off before the phone gets hot

**Driving stays the same on every quality level.** The picture may follow the hardware; handling, grip, sinking and jobs
may not.

## Way of working

- Look at what exists before changing it, and improve it step by step.
- Use real engineering sources. No arbitrary physics values: name the source, or say that it is judgement.
- Check the simulation with numbers, and speed on real phones.
- No optimization without a measurement, no structure without a need.
- Never show a stand-in as a finished feature. Write down limits honestly.

## Original and legal

SnowRunner is a measure of quality, not a source of code or assets. Code, vehicles, landscapes, names and content are our
own. Material from others needs a [compatible licence](../THIRD_PARTY_NOTICES.md#adding-something).

The project stays public and open source. That matters, but never comes before the quality of the game.
