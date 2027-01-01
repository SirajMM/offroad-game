# The trailer's wheels on measured soils and on tyres that give way

Roadmap A12 and A14, 1 January 2027. **On trial, switched off.** It has no switch of its own: the trailer follows the truck's, "New tyres" and ruts in measured soils. With both off nothing of this runs. Run in Unity on a computer, not on a phone. [Figures](../results/2027-01-01-computer-trailer-wheels.md).

## What was missing

The truck could stand on [measured soils](soil-pressure.md) and on [tyres that give way](tyre-contact.md); behind it the trailer kept today's wheels and today's shares. So in the same mud one rolled by load, tyre and soil, and the other by a set share.

## What is there now

| | Where | |
|---|---|---|
| Measured soils | `TrailerController.SoilGrounds` | The same soils and the same law as the truck, for the trailer's own tyre and its pressure. Sinking is worked out together with spring, damper and rocker |
| Tyres that give way | `TrailerController.GivingTyres` | Each wheel weighs 400 kg and moves by itself; the ground is felt by the same `TyreContact` and `WheelGround` |
| The rocker | `Core/Contact/GivingRocker` | While it can turn, both springs are pushed by the mean of both wheels: one goes up, the other down, and no damper feels it. At its stop each wheel has its own spring |
| Following the truck | `TrailerController.Match` | Called by `TrailerUse` in every picture, as ruts and pressure were before |

- **Setting down:** each wheel is found where ground and spring agree, so a saved trailer needs no new field. Files are as they were.
- **Changed while driving,** the wheels are found anew in the next step.

## The hook

Unity's body weighs as much as the whole trailer, and the springs carry only what is above the wheels. Truck and trailer solve that by making the forces of their springs larger by as much ([one body for two weights](../results/2027-01-02-computer-giving-body.md)). What pulls at the body from outside is then too weak along the springs, and a hook that holds both ends together makes up for it: it would carry half as much
again under an empty trailer. `GivingHook` adds the missing part, from what the joint gave in the last step. Added at once it would swing round the right value; divided by how much heavier the body is, it does not.

**The truck has the same gap on these tyres:** of what presses on its hook its wheels feel 0.75 when it is empty. The trailer now adds that part to the truck too, only on these tyres. This is the one place where the trailer pushes the truck other than through the joint. The winch had the same gap; since 1 January 2027 it adds its part itself, in the same step, because it knows its own pull ([figures](../results/2027-01-01-computer-giving-loads.md#the-winch-cable-along-the-springs)).

## Which ground the wheels meet

A wheel sinks less, and is held back far less, in a track that is there already. Behind the truck the trailer runs in the track of six wheels, so it is held back by 0.070 of its load in mud, not by the 0.348 or 0.601 of a trailer alone in fresh soil. Mud always keeps tracks; the roads do with ruts on, and measured soils never come without ruts.
[Each case by itself](../results/2027-01-01-computer-trailer-wheels.md#what-a-player-meets-the-trailer-behind-the-truck-in-the-game).

## Known to be simplified

- The wheels hang one by one, not on solid axles, also when the truck has those. The tyres of the trailer do not bend to the side when the truck's do.
- The small wheel under the drawbar still rolls by today's list of grounds.
- `TrailerController.Giving` repeats what `TruckController.Giving` does to feel the ground, about 50 lines: the truck was not to be touched here. Both belong in one class.
- The weight of a wheel, 400 kg, is the truck's, **judgement**. So is the swing of the rocker.

## What is left

- [ ] The tests in Unity: [`trailer-wheels`](../testing.md), and those of today's trailer, whose way has to be the same to the bit
- [ ] Whether the jobs can still be driven in mud with a loaded trailer
- [ ] The cost on a phone: four more wheels that feel the ground at 45 points each
- [ ] The owner's yes: [question 110](open-decisions.md#110-the-trailer-follows-the-trucks-trials)
