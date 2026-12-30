# A delivery with the trailer

**30 December 2026,** for workstreams A and F of the [roadmap](../roadmap.md) (A12, F2). **On trial and switched off.** In development builds the third choice of
Trailer in the settings, FOR JOBS, switches it on. Without it the logs go onto the truck as before, and the truck drives to the same bit (test `vehicle`, `d65aef70`).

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

## What the player reads

- At the loading place the card of the job says "loads the trailer", or, as before, only where one is: then the truck is loaded.
- With only the truck there: "Drive on: the trailer has to stand here". With the cargo on a trailer that was let go: "Your cargo is on the trailer: hook it up".
- While cargo lies on the trailer the setting cannot be switched off, and says why. A job given up while loading leaves nothing on truck or trailer; before, what was loaded so far stayed there.
- The old interface says none of this.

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

The same test passes on a virtual phone.

Not tried: deep mud, other routes, driving with other cargo than logs, the new tyres, ruts and soils together with it, a real phone.

## Finding it, and the way

- **Its sign.** While the trailer stands alone, the small map and the map page show where: a trailer in a ring, yellow with the cargo of a job on it, else white. On the small map it stays at the edge when it is
  further away. On the hook there is none.
- **The way** leads to a trailer that was left with the cargo, not to the goal: line, distance and mark in the picture. The goal has no pin on the small map until the cargo hangs on the hook again.
- **Forwards only.** With a trailer on the hook the way shown never turns round on a road: it goes on to the other end and round the field. The time for the bonus is still that of the
  short way with a truck.

## Where there is room

@@ROOM@@

## Letting it go

- It stands on its leg with its brakes on, and after a new start it is where it was, with its cargo, also on the steepest piece of forest road and ridge (test `save-parked`).
- **Too steep:** loaded, with its nose up, it would fall onto its tail as soon as the ring is free. The game works out from its weight where that begins, says so 2 degrees before, and does not let go.
- **On its tail** it can still come: RECOVER and GO TO START take the truck away without asking. UPRIGHT then sets it down and, with the hook within 1 m, hooks it up at once, because on the slope it would
  fall again.
- GO TO START is refused with cargo, wherever it lies. With an empty trailer the truck goes alone, and the player is told that the trailer came off and that the map shows it.

## Choosing truck or trailer: for the owner

Not decided. On trial it is the trailer when it hangs on the hook, without a question.

1. **As on trial.** Whoever wants the truck loaded lets the trailer go first. No new button, and the card says before loading what will be loaded. But one who takes the empty trailer along cannot load the truck.
2. **A question at the loading place.** With the trailer there, two buttons, TRUCK and TRAILER, instead of LOAD. Clear, but one more decision while driving, and one more place on a small screen. It would only
   show where both can carry the cargo.
3. **When the job is taken.** The map page asks, and shows distance, time and where the trailer stands for each. The way can then lead to the trailer first. The most to build, and the choice has to be kept in
   the saved game.

## What is missing before a player can have it

1. **Saying it: built,** see above (tests `interface-trailer`, `interface-trailer-sign`). Whether it is understood while driving, only a player can say.
2. **Choosing,** see above. Needs the owner's yes.
3. **Turning round: measured,** see above. @@OPEN@@
4. **Pay.** Whether both beds together may carry two loads, and what that pays. Whether the time for the bonus should count the longer way with a trailer. Needs the owner.
5. **A trailer left with cargo: built,** see above.
6. **Switching the trailer off in the settings** while it carries: refused now.
7. **A trailer where no truck gets** can only be fetched with the truck. One lost for good, down the slope of the ridge, comes back by a new game or by switching the setting off and on only when its place
   makes no sense. A way to have it brought back, and what that costs, needs the owner.
