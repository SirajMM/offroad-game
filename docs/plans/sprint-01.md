# Sprint 01: production side by side

Ordered by the owner on 29 December 2026. What it brings and where it stands; the plan behind it is the [roadmap](../roadmap.md). Nothing here is finished because a
prototype of it exists.

| | Task | State | Where |
|---|---|---|---|
| 1 | Phases 1.1 to 1.4 tested and published | **Done** | [Testing](../testing.md), `main` |
| 2 | Borders between the simulation and its readers (0.12) | Built and tested, waits for a yes | `feature/truck-state` |
| 3 | Reference data (A1, A2), grip that depends on load (A8) | Built, switched off, waits for a yes | `feature/reference-data` |
| 4 | Interface in uGUI: menu, pause, settings, driving display | In work | `feature/interface-base` |
| 5 | Memory that grows | Cause found: names for tools in development builds. The proof with a release is open | [Performance](../performance.md#where-the-growth-comes-from) |
| 6 | Savings on the graphics chip | Measured on the phone: fewer pixels save 20 %, STP is too dear, far trees matter little. Nothing changed in the game yet | [Performance](../performance.md#ways-to-a-cheaper-picture) |
| 7 | Truck model of our own | Prototype in work | `trial/truck-model`, never merged as it is |
| 8 | Engine sound | Direction agreed by the owner; cost on a phone, volume and surroundings open | `feature/engine-sound` |
| 9 | Ground and forest | Planned | `trial/ground-look` |
| 10 | Unity 6000.3 | As fast as 6000.0, standing and driving; saved games, restarts, truck values pass on the phone; long runs open | [Result](unity-6.3.md) |
| 11 | A test run that checks nothing fails | Built | `fix/empty-test-run` |
