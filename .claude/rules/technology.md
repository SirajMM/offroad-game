# Technology rules

Set by the owner on 28 December 2026. Permanent, for every phase. The aim is the [vision](../../docs/vision.md), reached with
modern game technology and sound engineering.

## Before every new system, large feature, change of architecture or optimization

1. Look at what is there.
2. Read the current official Unity documentation, for the exact versions in use. Do not work from memory or habit.
3. Look at the modern technologies that could do the job.
4. Check that they work with the installed Unity and URP and on Android and iOS.
5. Compare them with what exists.
6. Judge speed, growth, upkeep, picture quality and accuracy of the simulation.
7. Choose the most suitable one that is ready for production.
8. Write the choice and its reasons in [architecture-decisions](../../docs/architecture-decisions.md), with what was left aside.

A small fix does not need this. A new system without it is not finished.

## What to look at, where it fits

The list is not complete; add to it as new things become ready.

| Area | Technologies |
|---|---|
| Processor | C# Job System, Burst, Unity Mathematics, Native Collections, DOTS and ECS |
| Graphics | Unity 6 features, URP, Render Graph, GPU Resident Drawer, GPU instancing, compute shaders, Vulkan and Metal |
| Picture | Physically based rendering, modern light and shadow techniques, hierarchical levels of detail |
| Speed and heat | Adaptive Performance, dynamic resolution, modern upscaling for phones |
| Ground and world | Ground simulation helped by the graphics chip, world streaming, spatial partitioning |
| Loading | Addressables, asynchronous loading |
| Input and sound | Unity Input System, spatial audio |
| Tools | Automated tests, profilers |

## Adopting something

- Stable and ready for production. Anything experimental or in preview needs the owner's explicit yes.
- Never because it is new. A working system is rewritten only for a technical gain that was **measured**.
- Jobs, Burst and ECS only where they fit, not everywhere.
- Unity and large packages are upgraded only after checking compatibility and running all tests.
- The simulation stays as accurate as it was, and Android and iOS both keep working.
- Third-party licences must fit an [open-source project](../../THIRD_PARTY_NOTICES.md#adding-something).
- Gains are measured on real phones.
- Saved games and other data from earlier versions keep working where players need them.

## What comes first

1. Realistic vehicle and ground simulation
2. High-end picture
3. Gameplay and sound that draw you in
4. Steady speed on phones
5. Heat and battery
6. A structure that can grow
7. Upkeep and extension
8. Professional open-source development

When two of these pull apart, the higher one wins. The core simulation is never weakened without the owner's explicit yes
and a technical reason.
