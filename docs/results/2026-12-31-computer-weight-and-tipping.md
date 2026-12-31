# Weight on each wheel and tipping, 31 December 2026

[A13](../roadmap.md#a-simulation-engine): every cargo of the game on the truck and on the trailer, against a calculation. On a computer, branch `trial/night-sim-2`. Nothing of the driving was changed.

## How

- **Worked out** (`WeightByHand`): a stiff body on its springs with their bars, and for the trailer the rocker and the hook, on a table whose left side goes up. It is moved until all forces and turning moments
  are nothing, each wheel for itself, by its own equations; a wheel that hangs carries nothing. It knows the description of truck, trailer and cargo, and nothing of the physics engine.
- **In the game** (test `weights`): the same loads on the same table, one degree a second, with so much grip that nothing slides. It tips when the wheels above carry less than 500 N together, as on the older
  tilt table. The truck is held to the table when the trailer is asked, or it would lean and tip by itself.
- **Checks of the calculation itself** (`WeightTests`): the wheels carry the whole weight; the axles share it as in the older calculation; without springs it tips by its width and height alone, 0.797 against 0.808 g.

The older calculation of the empty truck gave 0.894 g where the tilt table gives 0.85. It took all axles as equally loaded. Now it is 0.850, and the [reference list](../reference-data.md) uses it.

## Figures

**Measured** in Unity, in the editor, against the calculation. Weight in kN on one wheel of each axle, front to back; left and right are equal.

| Truck with | Weight a wheel, game | By hand | Tips, game | By hand |
|---|---|---|---|---|
| Nothing | 21.3 / 13.9 / 11.4 | 21.3 / 13.9 / 11.4 | 40.4 degrees, 0.850 g | 40.4, 0.850 |
| Radio parts, 0.65 t | 21.4 / 15.2 / 13.2 | 21.4 / 15.2 / 13.2 | 39.0, 0.811 | 39.0, 0.810 |
| Supplies, 1.8 t | 21.5 / 17.6 / 16.4 | 21.4 / 17.6 / 16.4 | 37.0, 0.754 | 37.1, 0.755 |
| Fuel drums, 1.85 t | 21.5 / 17.7 / 16.5 | 21.4 / 17.7 / 16.5 | 37.0, 0.754 | 37.0, 0.754 |
| Logs, 2.9 t | 21.5 / 19.9 / 19.4 | 21.5 / 19.9 / 19.4 | 36.2, 0.731 | 36.0, 0.725 |
| Rock samples, 3.2 t | 21.5 / 20.5 / 20.2 | 21.5 / 20.5 / 20.2 | 35.6, 0.717 | 35.5, 0.713 |
| Stone blocks, 4.6 t | 21.6 / 23.5 / 24.1 | 21.6 / 23.5 / 24.1 | 35.4, 0.710 | 35.4, 0.709 |

| Trailer with | Weight on each of its four wheels, game | By hand | Tips, game | By hand |
|---|---|---|---|---|
| Nothing | 10.4 | 10.5 | 43.2 degrees, 0.939 g | 42.7, 0.921 |
| Radio parts | 11.9 | 11.9 | 40.6, 0.858 | 40.1, 0.842 |
| Supplies | 14.5 | 14.6 | 37.4, 0.765 | 36.9, 0.751 |
| Fuel drums | 14.6 | 14.7 | 37.4, 0.765 | 36.9, 0.749 |
| Logs | 17.1 | 17.1 | 35.8, 0.722 | 35.4, 0.709 |
| Rock samples | 17.7 | 17.8 | 35.1, 0.702 | 34.6, 0.690 |

The weights are at most 0.1 % off for the truck and 0.3 % for the trailer, the angles at most 0.2 and 0.6 degrees.

Stone blocks, 4.6 t, are too heavy for the trailer, and the game does not offer them for it.

## On solid axles

The calculation above is for wheels that hang one by one and tyres that do not give. For [solid axles](../plans/solid-axles.md), on trial, it left two things out, and the game was held against the wrong figure:

- **The axles do not lean with the body.** 2.4 of the 9.5 t, three axles of 800 kg, stay beside the ground. Only what stands on the springs moves its weight to the lower side.
- **The tyres give,** so an axle leans too, by 1.2 degrees when the empty truck tips, and stands on the outer part of its lower tread.

`AxlesByHand` has a balance of its own for the body and for each axle, and takes nothing from the code of the axles. On level ground it gives the same weight on every wheel, without springs the same angle as width and height alone (0.795 against 0.808 g; `AxleTippingTests`).

**Measured** in Unity, in the editor, commit 06b8109, `pair-weights` (the axles alone, before the repair below, were within 0.1 of the pair):

| Truck with | In the game before | In the game now | Worked out for axles | For six wheels |
|---|---|---|---|---|
| Nothing | 41.9 degrees | 41.7 | 41.3 | 40.4 |
| Radio parts | 40.4 | 40.1 | 39.9 | 39.0 |
| Supplies | 38.5 | 38.2 | 37.9 | 37.1 |
| Fuel drums | 38.4 | 38.2 | 37.8 | 37.0 |
| Logs | 37.3 | 37.1 | 36.7 | 36.0 |
| Rock samples | 36.6 | 36.4 | 36.2 | 35.5 |
| Stone blocks | 36.7 | 36.5 | 36.1 | 35.4 |

The weights are at most 0.2 % off. The limit is 1.5 degrees as before; what is left, 0.2 to 0.4, is as much as with the trailer, and is not explained further.

**One thing was wrong in the game, not in the calculation.** How far a tyre is pressed in was measured straight up, but taken off along the wheel, which leans with the slope. At 42 degrees the ground then began about 1 cm too near to the hub, and what holds the truck sideways took hold that much too high.

**Still not right, and small:** the depth straight up also makes the tyre itself harder on a slope to the side, by 1 / cos² of its angle: 1.8 times at 42 degrees, 1.13 times at 20. The calculation with such tyres tips 0.15 degrees later. The weight on the wheels is right all the same.

## What it says

- A load behind lifts nothing in front: the front axle carries 21.3 to 21.6 kN a wheel with every cargo. All of it goes onto the two axles behind.
- **The truck is still harder to tip than published ones,** 0.71 to 0.75 g with a load, against 0.40 to 0.70 ([list](../reference-data.md)). That is its low centre of mass, not a mistake in the arithmetic of the game.
- The trailer tips at about the same slope as the truck with the same cargo, at most 2 degrees apart; empty it stands 3 degrees longer.
- **A first run had the trailer tip 0.8 to 2.3 degrees too soon. That was the table, not the trailer:** it turned about its own middle, half a metre under its surface, so the surface also slid to the side. The
  tyres of the game take the ground as standing still, held against that, and pushed the ring down the slope. Now it turns about a line in its surface. In the game no ground moves; ground that does, a ferry
  or a moving bridge, would need the tyres to know its speed first.
- Not in it: cargo that slides, bends, soft ground, and the two together, where the one that tips pulls at the other through the hook.
