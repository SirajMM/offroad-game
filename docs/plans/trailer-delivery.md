# A delivery with the trailer

**30 December 2026,** for workstreams A and F of the [roadmap](../roadmap.md) (A12, F2). **On trial. Only a test can switch it on** (`DeliveryRun.ToTrailer`); no setting and no
button does. Without it the logs go onto the truck as before, and the truck drives to the same bit (test `vehicle`, `d65aef70`).

## What it does

The job is one that exists, `logs-depot`: the same logs, weight, places, time and pay. No price was made up. When the [trailer](trailer.md) hangs on the hook, the logs go onto it instead of the truck.

- **Where:** what carries the cargo has to stand at the place, so the trailer has to be within 9 m of it, not the truck. It counts only on the hook: let go while loading, it is empty again; let go at the
  depot, it cannot be unloaded and keeps its logs.
- **Weight and balance:** the trailer gets the weight piece by piece, the truck none. The middle of the logs lies as high above the boards as on the truck, and where the description of the trailer has its load.
- **Harm:** the logs feel what the trailer does, by the same rules as on the truck. On its side it loses them, and there is no pay.
- **Too heavy:** cargo above the 4,536 kg the trailer may carry goes onto the truck. Today that is only the stone, 4,600 kg.
- **Kept:** the [progress](../save-system.md) says that the cargo lies on the trailer (`JobSave.OnTrailer`), in the same file as truck, trailer and money. Loading or unloading that was cut off starts again, for
  the job and for the weight on the trailer. A game without the trailer finds the cargo on the truck, and only there.
- **Pieces:** copies of those of the truck, made when they are first needed. They are lashed; sliding is for the truck only.

## Tried

Test `save-towed`, on a computer. The truck is driven by pedals and wheel, with truck and trailer set down 32 m before the camp.

| | Result |
|---|---|
| From the camp to the depot, 243 m by forest road and field | Arrives coupled, logs 100 % whole. Folded up to 34 degrees, leaning up to 11 |
| Time | 87 s with a stop half way; on time is 90 s |
| Load on the hook, on flat ground | 5,290 N; worked out 5,350 N |
| All wheels together | 100.0 % of the weight |
| New start half way | Truck and trailer within 0.1 mm, same job, time and condition |
| New start while unloading | Loaded again, nothing paid; then paid once |
| Two more starts after the pay | Same money, one job done, trailer empty |
| Truck hops at 6 m/s, then the trailer | Logs lose 0 %, then 43 % |

Not tried: deep mud, other routes, other cargo than logs, the new tyres, ruts and soils together with it, a virtual or real phone.

## What is missing before a player can have it

1. **Saying it.** The game says "stop here" by the place of the truck. With a trailer it has to say that the trailer must stand there, and at the loading place whether the cargo goes onto truck or trailer.
2. **Choosing.** Whether the player chooses between truck and trailer. Proposal: the trailer when it is hooked up, and no question. Needs the owner's yes.
3. **Turning round.** The way on from a lay-by may lead back, and a narrow road does not let a trailer turn. Each place needs room, or a way through; to be tried for all eight jobs.
4. **Pay.** Whether both beds together may carry two loads, and what that pays. Needs the owner.
5. **A trailer left with cargo** has no sign on the map.
6. **Switching the trailer off in the settings** while it carries: the job goes on without its cargo until the next start or until it is switched on again. It has to be refused then.
