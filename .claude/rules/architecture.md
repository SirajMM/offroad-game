---
paths:
  - "Assets/**/*.cs"
  - "Assets/**/*.asmdef"
---

# Architecture rules

Which technology to build on is decided by the [technology rules](technology.md).

## Layers

| Layer | May use | Holds |
|---|---|---|
| Core | nothing but C# | Simulation, jobs, money, rules |
| Runtime | Core, Unity | Reads input and ground, applies forces, draws, plays sound |
| DevTools | Runtime, Core, Unity | Self-driving tests; never in a release |
| Editor | Runtime, Core, Unity | Tools and builds |

Dependencies point towards Core, and the game never uses DevTools or Editor. Core never knows that Unity exists: its
assembly has `noEngineReferences` on, and that stays so. This is Clean Architecture as far as it helps a game; do not
add layers for their own sake.

## Modules

- One class, one reason to change. When a class mixes rules, picture and buttons, take the rules out first.
- **Gameplay and presentation apart:** a panel shows state and passes on what was pressed. It does not decide pay, damage
  or physics.
- **Simulation and effects apart:** `WheelEffects` reads wheels; it never writes to them.
- New features go in their own class or folder instead of growing `TestTrack`, `RouteMap` or `TruckInput`.
- References go one way. If two parts need to tell each other things, the lower one raises a C# event.
- No global state except where the project already has it. No service locator, no singletons.

## When to abstract

SOLID is a tool, not a goal. Add an interface or base class when it meets a real need in one of these, and say which:

- **Architecture:** it keeps a layer or module from knowing another one.
- **Testing:** the code cannot be tested well without it.
- **Dependency inversion:** Core or a lower part needs something that a higher part provides.
- **Extension:** more kinds are planned in the [roadmap](../../docs/roadmap.md), such as more trucks or cargo.

One implementation is enough when such a need exists. Without one, use the class directly. Avoid both mistakes:
abstraction "in case", and parts tied together that should not know each other.

## Data

- Things a designer tunes or adds (trucks, tyres, surfaces, cargo, jobs) move to ScriptableObjects **as they are
  worked on**, not all at once.
- Core cannot use ScriptableObject. Keep the plain, serializable class in Core (such as `TyreConfig`) and wrap it in an
  asset in Runtime.
- Assets hold settings only. Never write play state into them.
- Units belong in the comment of every physical value, and its source or "set by judgement".

## Physics

- Everything that moves the truck runs in `FixedUpdate`, with the fixed step it is given.
- Any change to a value or formula under tyres, suspension, drivetrain, winch or ground needs the owner's agreement and
  the full set of tests.
- The simulation must stay the same for the same input. No `Random` in Core without a fixed seed.
