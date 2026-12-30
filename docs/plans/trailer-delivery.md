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
- Where the trailer is not for the job: "Too heavy for the trailer: loads the truck", or "Too steep for the trailer: loads the truck". The map page says it before the job is taken.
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
| Truck hops at 6 m/s, then the trailer | Logs lose 0 %, then 42 % |

The same test passes on a virtual phone.

Not tried: the new tyres, ruts and soils together with it, a real phone. Other routes, mud and cargo: [below](#where-there-is-room).

## Finding it, and the way

- **Its sign.** While the trailer stands alone, the small map and the map page show where: a trailer in a ring, yellow with the cargo of a job on it, else white. On the small map it stays at the edge when it is
  further away. On the hook there is none.
- **The way** leads to a trailer that was left with the cargo, not to the goal: line, distance and mark in the picture. The goal has no pin on the small map until the cargo hangs on the hook again.
- **Forwards only.** With a trailer on the hook the way shown never turns round on a road: it goes on to the other end and round the field. The time for the bonus is still that of the
  short way with a truck.

## Where there is room

Measured on 30 December 2026 in the simulation, on a computer (test `towing`): the room from the land and everything that stands on it, the roads and the jobs by driving with pedals and wheel.

**What truck and trailer need.** In one line they are 15.1 m long. At full lock their outermost corner draws a circle of 23.8 m, both ways round, folded 43 degrees; the lane is 5.2 m wide in it.

| Place | Room across the road beside its buildings | Largest free circle within 20 m, no steeper than 15 % | Turns round | Way through |
|---|---|---|---|---|
| Depot | On the flat field | 40 m and more | Yes | |
| Logging camp | 6.5 m | 11.7 m | No | Yes |
| Quarry | 6.0 m | 7.3 m | No | Yes |
| Radio station | 5.5 m, the tightest | 9.0 m | No | Yes |
| Drill site | 7.0 m | 10.2 m | No | Yes, but not up to it with a load |

No lay-by lets it turn, and none has to: all four roads begin and end on the field, so whoever drives in at one end comes out at the other.

**The roads, both ways, with the heaviest cargo a job brings there:**

| Road, load on the trailer | Gets through | Folded | Trailer leans, climbs | Its wheels beside the road |
|---|---|---|---|---|
| Forest Track, 2,905 kg | Both ways, through both mud holes | 20 degrees | 8 and 13 degrees | 0 |
| Rock Canyon, 1,850 kg | Both ways | 19 | 6 and 14 | 0 |
| Ridge Ledge, 3,200 kg | Both ways | 18 | 3 and 14 | 0.2 m, on the narrowest road |
| Sand Pit Climb, empty, 1.0 bar | Both ways, 196 s | 11 | 4 and 26 | 0 |
| Sand Pit Climb, empty, 2.4 bar | No: stands after 20 m, where it gets 26 to 30 % steep | | | |
| Sand Pit Climb, 1,600 or 3,200 kg, 1.0 bar | No, the same | | | |
| Down from the drill site, 3,200 kg, 1.0 bar | Out by either end | 11 | 5 and 25 | 0 |
| For comparison: 3,200 kg on the truck, 1.0 bar | Both ways, also with the empty trailer behind | | | |

**The eight jobs,** from the field, forwards only, as the map shows the way:

| Job | On the trailer | Fits and arrives | Gets away | Seconds with the cargo; for the bonus |
|---|---|---|---|---|
| 1 Food and tools for the loggers | Yes | Yes | On through the forest | 115; 90 |
| 2 Logs for the depot | Yes | Yes | On through the forest | 122; 90 |
| 3 Fuel for the drill site | **No,** too steep in the sand | On the truck, empty trailer behind, 1.0 bar | On down the other side | 241; 220 |
| 4 Stone from the quarry | **No,** 4,600 kg is too heavy | On the truck, empty trailer behind | On through the canyon | 126; 100 |
| 5 Radio parts for the ridge | Yes | Yes | On along the ledge | 201; 200 |
| 6 Fuel for the quarry | Yes | Yes | On through the canyon | 114; 110 |
| 7 Rock samples from the drill site | Yes | Empty up to it with 1.0 bar, then yes | On down the other side; from the radio station along the ledge | 183; 290 |
| 8 Logs for the radio cabin | Yes | Yes | Out by either end | 221; 220 |

The driver of the test is careful and never backs up. In the turn from the field into a road the truck cut the corner by up to 1.9 m and the trailer by 0.8 m; nothing
stands there. It came late in every job but the seventh, because the time counts the short way with a truck. No cargo lost more than 2 %.

On the way down the sand the rock samples were lost at first, although nothing had knocked them: the loaded trailer trembled there from one step of the simulation to the next. That is
[cured](../results/2026-12-30-computer-trailer-trembling.md) (D33), and the cargo feels each step again, not the mean of two:
all eight jobs are delivered, the rock samples 99 % whole.

**What the game does about it.** The map page says it before a job is taken, the card of the job before anything is loaded, and then the truck is loaded: too heavy for the trailer, or the way up too steep for
a loaded one. For what is fetched from up there it says that the empty trailer needs little air. The land is as it was.

## If a place should let it turn: a proposal, not built

Needed only if the owner wants the short way back, and the bonus with it. A level round of 26 m, that is 23.8 m and one metre all round, beside the road, which cuts its edge. The earth to move is worked out
from the land of today, without the banks round it:

| Place | Middle of the round | Cut | Filled up |
|---|---|---|---|
| Logging camp | 12 m on from the lay-by, right of the road (163, -35) | 124 m³, up to 1.5 m | 43 m³, up to 0.9 m |
| Drill site | 14 m before it, right of the road (207, 149) | 82 m³, up to 2.0 m | 582 m³, up to 4.8 m |
| Radio station | Beside it, right of the road (-27, 293) | 593 m³, up to 8.3 m | 706 m³, up to 11 m, on the side of the drop |
| Quarry | Either side | 5,400 m³, up to 27 m | None: a wall of rock |

```
                     . - ~ ~ - .
                  .'   level     '.
                 /    26 m wide    \
                |    (tree or rock  |     lane 5.2 m, so the middle
                 \   in the middle) /      12 m may stay as it is
   ===============`-.___________.-'=====================  road, 3.2 to 4.4 m
        ->  in        18 m lay-by           out  ->
```

- **The camp is the one worth it:** little earth, and two of the six jobs. The hut and the piles stand on the lay-by and stay.
- **Quarry and radio station:** leave them as ways through.
- **Drill site:** a round helps nothing as long as no loaded trailer gets up there. For that the climb would have to be longer: 14 to 17 % instead of 30, as on the other roads, so about twice as long. That is
  another road, not a small change.
- Such a round changes the land for everybody, and with it the checksum of the scene and the picture of the map. On trial it would need a second land, built when the setting is on at the start. That is not
  worth it before the owner has said whether the way back is wanted.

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
3. **Turning round: measured,** see above. Only the climb of sand is closed to a loaded trailer, and the game says so. Whether a place should let it turn needs the owner.
4. **Pay.** Whether both beds together may carry two loads, and what that pays. Whether the time for the bonus should count the longer way with a trailer. Needs the owner.
5. **A trailer left with cargo: built,** see above.
6. **Switching the trailer off in the settings** while it carries: refused now.
7. **A trailer where no truck gets,** down the slope of the ridge for instance, comes back only with a new game; a job whose cargo lies on it can be given up. A way to have it brought back, and what that
   costs, needs the owner.
