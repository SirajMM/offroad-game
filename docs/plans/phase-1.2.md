# Plan for phase 1.2: vehicles as data

**Agreed by the owner on 29 December 2026, before the phone tests of phase 1.1.** Built on the branch `feature/vehicle-data`, on top of
the frozen phase 1.1 (`1d0c39f`). In `main` since that day, not tested on a phone. Driving stays exactly as it is. Facts are **from the code** unless marked, and
describe the state before this phase.

## Why

There is one truck, and it is written into the code. A second one would need a copy of that code.

| What | Where it is today |
|---|---|
| Mass 9 500 kg, five collision boxes, three axles, what they drive | `TestTrack.BuildTruck` |
| Design load 12 400 kg, balance, steering, air drag | Field values in `TruckController` |
| Engine, gears, brakes | Field values in `PowertrainConfig` (Core) |
| Tyres, suspension, five presets | `TyreConfig`, `SuspensionConfig`, `SuspensionPreset` (Core) |
| Winch strength, cable, where it sits | `WinchConfig` (Core), `Winch` |
| Bed: where cargo lies, straps | `CargoBed`, `TruckModel` |
| ID and type in saved games | Two constants in `GameSave` |
| The same mass once more, for the tests | `Tests.Headless/Program.cs` |

## Aim

A truck is one description. The game builds it from that, the tests read the same numbers, and a saved game names it by its ID.

**Not in this phase:** a second truck for players, a garage, new models, changed driving values, a new way to load content.

## Sections

Each one is small, can be taken back alone, and ends with all tests giving the same figures as before.

| | Section | Done when |
|---|---|---|
| 1 | **Compare the ways** as the [technology rules](../../.claude/rules/technology.md) ask, from the official documentation: ScriptableObject around plain Core classes, JSON files, code; whether Addressables help with one truck. Write the choice down | The owner has agreed |
| 2 | **Hold on to today's figures:** a test that writes every value of the truck, and every driving figure, before anything moves | The list is in the repository |
| 3 | **`VehicleSpec` in Core:** plain, serializable, with ID, masses, axles, boxes, engine, tyres, suspension, winch, bed. Units and sources with each value. Rules that find impossible descriptions | Tests without Unity read it; the values equal the list |
| 4 | **The asset in Runtime:** holds a `VehicleSpec` and references to the picture parts. `BuildTruck` builds from it. A missing or wrong one shows the page of the start check | The same truck, the same figures |
| 5 | **Saved games:** ID and type come from the description. Old files keep working; an unknown truck is left out, as today | All restart tests, and an update from the old version |
| 6 | **Proof that it is data:** a test truck with two axles and other weights, only in the test code | It drives, saves and comes back without a line changed in the game |
| 7 | Documents, build, emulator, phone | As in phase 1.1 |

## Risks

| Risk | Against it |
|---|---|
| A value changes on the way, and the truck feels different | Section 2 first; figures compared after each section |
| Play changes the asset, as Unity keeps such changes in the editor | The truck works on a copy; a test compares the asset before and after |
| Two places for one value | The defaults in the code go when the description has them |
| Saved games of phase 1.1 | Same ID and type; the balance check of [saved games](../save-system.md#when-truck-or-ground-have-changed) catches the rest |

## Likely choice, to be checked in section 1

A plain class in Core with a ScriptableObject around it. The [architecture rules](../../.claude/rules/architecture.md#data)
already ask for that, it needs no package, and Core stays testable without Unity. Addressables, Jobs, Burst and ECS bring
nothing for one truck; they belong to the large world and to measured needs. **Assumed**, not measured.

## Decided

1. Phase 1.2 starts before the phone tests of 1.1. If the phone finds a fault there, it is fixed in 1.1 first and 1.2 moved onto it.
2. A second truck only for tests. It exists in the test code alone.

## State on 29 December 2026

| Section | State |
|---|---|
| 1 Compare the ways | Done: [decision 22](../architecture-decisions.md#22-a-truck-is-a-plain-description-in-core-kept-in-a-unity-asset) |
| 2 Hold on to today's figures | Done: 125 values and a [drive bit by bit](../results/2026-12-29-computer-vehicle-trace.txt) |
| 3 `VehicleSpec` in Core | Done |
| 4 The asset in Runtime | Done. Unlike planned it holds no picture parts: the shape is still made by code, so there are none |
| 5 Saved games | Done. The **type** comes from the description. The ID `truck-1` stays with the game: it names the player's own truck, not its kind |
| 6 Proof that it is data | Done: `save-two` |
| 7 Documents, build, emulator, phone | Done. The phone together with [phase 1.4](../testing.md#phase-14-the-map-and-the-start-taken-apart) |

Left out on purpose: the five setups for springs and tyre pressure stay one list for all trucks, as they count relative to the weight.
