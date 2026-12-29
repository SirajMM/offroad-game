# Vision and quality standards

Set by the owner on 28 December 2026, extended on 29 December 2026. Permanent: every decision, feature and optimization has to bring the game closer to
this. It describes the **aim**. What exists today is in the [README](../README.md#what-works), what is missing in the
[roadmap](roadmap.md).

## What we are making

A high-end, ultra-realistic off-road simulation for Android and iOS, with the depth and picture quality of SnowRunner as the
measure. The long-term aim is one of the most advanced and realistic off-road simulations that phones can run.

It is **not** a casual truck game, an arcade racer, a low-quality mobile simulator, a physics demonstration or a throwaway
prototype. The prototype of today is the foundation of the complete game.

It is a **complete game of premium quality**: not only an advanced physics engine, and not a pretty arcade game either.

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

## How it looks

Photorealistic, natural, original. The standard and the way it is checked are in the [visual direction](visual-direction/README.md), set by the owner on 29 December
2026. The look of the prototype is not the standard. Picture and simulation grow together: no visual gain may weaken the simulation.

## The simulation is never cut

None of this may be removed, reduced or simplified to save time, money or frame time. It is all planned; what exists today is in
the [roadmap](roadmap.md#1-the-simulation-every-milestone).

- Vehicle physics of our own; engine torque, gearbox, differentials and drivetrain
- Tyres that bend, grip and lose grip with their load
- Suspension and axles that twist over the ground; weight that shifts; the centre of mass
- An advanced winch
- Cargo with weight that moves and can be damaged
- Ground that deforms: mud, snow, sand and wet soil, each in its own way
- Water that resists and lifts
- Fuel and mechanical damage
- A world that stays as the player left it

It is as exact on a cheap phone as on a fast one. When it costs too much, it gets a better method, not a smaller model.

## Everything grows together

Since 29 December 2026 the game is no longer built one part after the other. Simulation, interface, graphics, landscape, sound, gameplay
and speed are [workstreams](roadmap.md#2-the-workstreams) that move at the same time, with [clear borders](../.claude/rules/workstreams.md).

**One small piece at full quality comes first:** one truck, one landscape, one delivery, with everything as good as the finished game shall be
([vertical slice](plans/vertical-slice.md)). It sets the standard. It does not shrink the game; more content follows once the standard is met.

## Way of working

- Look at what exists before changing it, and improve it step by step.
- Use real engineering sources. No arbitrary physics values: name the source, or say that it is judgement.
- Check the simulation with numbers, and speed on real phones.
- No optimization without a measurement, no structure without a need.
- Never show a stand-in, a drawing or a trial as a finished feature. Write down limits honestly.
- Every larger change of the picture goes through the eight steps of the [visual direction](visual-direction/README.md): references, technique, prototype, real pictures,
  comparison, phone, improvement, record.
- The interface of the prototype is not the design of the game. New design is shown first, then agreed, then built.

## Original and legal

SnowRunner is a measure of quality, not a source of code or assets. Code, vehicles, landscapes, names and content are our
own. Material from others needs a [compatible licence](../THIRD_PARTY_NOTICES.md#adding-something).

The project stays public and open source. That matters, but never comes before the quality of the game.
