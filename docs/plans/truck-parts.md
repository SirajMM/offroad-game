# Truck parts: the base for the garage (F3, F1, B7)

**30 December 2026,** for workstream F of the [roadmap](../roadmap.md#f-gameplay-and-content). **Rules and tests only. There are no parts in the game,** no
shop and no garage, and nothing in the game reads this yet.

## What is built

`Core/Parts.cs`:

- **A part is data,** like a truck or a cargo: ID, name, place (engine, gears, tyres, winch), price, weight, the trucks it fits, another part it needs, and what it
  changes: a value of the truck's description times a factor. It has no rating of its own such as "power +2". What it does to the simulation is all it does.
- **`Workshop`** knows what the player owns and what is fitted. Buying, fitting and taking off either work or say why not: how much money is short, which part is
  needed first, that it does not fit this truck. What would make a truck that cannot be built is refused by the check every truck goes through.
- **The truck is always worked out anew** from the factory's description. With all parts off it is the factory's truck to the last digit, after 50 changes too.
- A saved list may come in any order. Parts that are no more are left out and named.

Tested without Unity, 14 checks, with parts made up for the test. One goes through the drivetrain: axles 1.25 times as short give 66 instead of 82 km/h at the top.

## What is missing

| | |
|---|---|
| Real parts | Values with a source each, such as published gear ratios and tyre sizes. None is chosen |
| In the game | A truck is built once when the scene starts. Fitting a part means building it anew, standing still |
| Saving | Owned and fitted parts for each truck. It raises the version of the [saved game](../save-system.md), once, together with everything else that waits for it |
| The look | Larger tyres have to be drawn larger. A part that changes the look needs its model |
| Garage page | B7, in the agreed look, only with parts that really exist |
| Raised air intake | After [water](../roadmap.md#a-simulation-engine) (A16) |

## Decisions of the owner before it goes on

1. Which parts come first. Proposed: axles, tyres and the winch, because they change most how it drives off-road.
2. Prices. A job pays a few hundred dollars today; nothing has been compared.
3. Whether parts can be sold again, and whether they belong to one truck or to all.
