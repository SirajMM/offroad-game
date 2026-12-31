# Recovery and progress: a plan for F5 and F7

**31 December 2026,** for workstreams F and A of the [roadmap](../roadmap.md#f-gameplay-and-content). **A plan; nothing of it is built.** It invents no price, no pay and no balance: where one is
needed, the ways to choose from stand [at the end](#for-the-owner-to-decide). Statements about the game were read in the code on that day, unless marked otherwise.

## What it shall be

Somewhere on the map a truck is stuck. The player finds it, puts the own truck where it can hold, hooks the winch to it, pulls it out and brings it home. What is reached that way opens more of the game. It has to be
**won by driving**: the pull, the ground and the weight decide, never a bar that fills.

## What is there

| | Today | Good for this |
|---|---|---|
| Winch | Hooks to trees, posts and big rocks (`WinchAnchor`). 100 kN, 40 m of cable | Its arithmetic (`WinchModel.Step`) takes a distance and a closing speed and does not care who moves |
| Trailer | On trial: one, with own wheels, brakes, tipping, cargo, saved place | **It is already a second thing that can be stuck** |
| Second truck | `VehicleBuilder` builds several that share nothing (test `save-two`). A made-up two-axle truck exists only in that test | The body to be pulled |
| A place that is no place of a job | `Stop` for a trailer that was left, with the way to it and a sign, on both maps | The same for a stuck truck |
| Jobs | One kind only: cargo from A to B | The stages, the card and the receipt; not the kind |
| Saved games | `Vehicles` is a list, with place, sinking, load and winch of each. Broken entries are repaired one by one | A second truck needs no new version |
| Parts | [On trial](truck-parts.md): axles, tyres, winch. `Workshop` can buy and own; nothing has a price | What a hard recovery needs |
| Mud that holds | [On trial](soil-pressure.md): deep mud holds the truck, and lets it out with all wheels | A truck that is stuck for a reason |
| Large map | [On trial](large-map-play.md): two places, one job, 2 by 2 km | Room for something to be found |

## What is missing

1. **The winch pulls only its own truck.** The hook is a fixed point in the world, and only the truck with the drum gets the force (`Winch.FixedUpdate`). A thing that moves needs three changes: the hook goes along with
   it, it gets the same force the other way, and the closing speed counts both.
2. **Nothing holds the pulling truck.** While the drum turns and nobody drives, the winch lets the wheels roll free (`WinchModel.Assist`), so that the truck comes to the tree. Hooked to another truck it would simply roll there.
   Then the brakes have to hold instead.
3. **A truck without a driver.** `TruckController` always has an engine, a gearbox and a driver's commands. Needed: engine off, gears open, brakes off, steering straight or following the pull.
4. **`GameSave` knows one truck.** It writes `truck-1` only. Others in the list stay in the file untouched, but nobody builds them.
5. **No job without cargo.** `Jobs.Make` needs a cargo and two places; its stages are loading, carrying, unloading.
6. **Nothing is ever lost, so nobody needs recovery.** RECOVER sets the truck upright for nothing without cargo, and for a tenth of the pay with it. GO TO START takes it to any road for nothing. This is the largest open question, and it is
   [the owner's](#1-what-it-costs-to-be-stuck).
7. **Progress is money, a count of jobs and the best pay for each job.** No areas that open, no owned trucks, no owned parts in the file, nothing found.
8. **On the large map the ground is there only around one truck.** Colliders exist at least 96 m around the followed one (`WorldStream`). A second one further away has nothing to stand on. For that reason the trailer is refused there.

### What physics will say

Worked out, not driven. The winch pulls with up to 100 kN. An empty truck weighs 93 kN. On ground that holds with half of its weight, brakes can keep back about 47 kN, so **the pulling truck slides long before the winch is at its limit**.
That is right, and it is the game in this: a loaded truck holds better, uphill of the other is better, and a tree behind the pulling truck would be best. There is no second cable to a tree, so this last way is missing.

## The choices

### What is stuck

| Way | Judgement |
|---|---|
| **1. First the trailer, then a truck** | **Proposed.** The trailer has everything but the hook. It also solves an open problem: [one that is left where no truck gets](trailer-delivery.md#what-is-missing-before-a-player-can-have-it) comes back only with a new game today |
| 2. A second truck at once | The goal, but five of the eight missing things have to be there before anything can be tried |
| 3. A box with friction that looks like a truck | Quick, and wrong: it would not roll, sink, tip or dig in. Against the [vision](../vision.md) |

### How the second truck is simulated

| Way | Judgement |
|---|---|
| **1. Our own truck without engine, asleep until somebody comes near** | **Proposed.** Same wheels, same ground, same mud. Asleep it costs nothing; awake it is 3,000 ground rays a second more, as many as the player's truck (from the [rules](../../.claude/rules/mobile-performance.md)) |
| 2. Always awake | On the warm S23 Ultra one truck takes 1.9 ms of a picture on average ([measured](../results/2026-12-30-galaxy-s23-ultra-app-23-large-map.txt)), of 2.5 that are [set aside](../roadmap.md#12-budgets-on-phones) for the simulation. Twice that all the time is too much |
| 3. Unity's `WheelCollider` for the other truck | Two kinds of truck that behave differently in the same mud |

What two awake trucks cost on a phone has to be measured before R3 is offered. If it is too much, the way out is cheaper code for both, never a simpler truck.

### Bringing it home

| Way | Judgement |
|---|---|
| **1. Free is free: on the road, on its wheels, and the job is done** | **Proposed for the first job.** Everything it needs is built in R1 to R3 |
| 2. Towed home behind the player's truck | What F5 asks for in the end. Wants a tow bar between two trucks. The coupling of the trailer is a joint already and can serve as the pattern; braking with 9.5 t behind that have no driver has to be tried |
| 3. The player gets in and drives it home | Good, once there is [a choice of trucks](#5-a-second-truck-of-ones-own). Then the own truck is left behind |

### Finding it

| Way | Judgement |
|---|---|
| **1. The map shows the place, as for the trailer that was left** | **Proposed for the start.** `Stop` and the sign exist |
| 2. The map shows a circle; one has to look | Good on the large map, dull on the usual one, where a road is short. Later, with F6 |
| 3. Nothing is shown | Only for those who like to search; as a bonus, never the only way |

## Steps

Each is on trial: development builds only, off by default. Each can be played or shown by a test alone, and can be taken back alone.

| | Step | What a player can do then | Files | Waits for |
|---|---|---|---|---|
| **R1** | **The winch pulls something that moves: the trailer.** Hook goes along, equal force on both, own brakes hold, the trailer's brakes open while it hangs on the cable | Winch a trailer out of the mud or up from below the ridge | `Winch`, `WinchAnchor`, `Core/Winch` (A), `Towing/` | Nothing |
| R2 | A truck without a driver: engine off, rolls, sinks, sleeps. In a test at first | Nothing yet | `TruckController`, `VehicleBuilder` (A) | R1 |
| R3 | [First step built, on trial](stuck-truck.md#what-is-built). One stuck truck on the usual map, always at the same place, put there by the settings. Sign, way, winch | Find it and pull it onto the road. No job, no money | `Runtime/Game` (F), `GameParts` | R2, a phone for the cost |
| R4 | [Built, on trial](#r4-the-stuck-truck-is-saved). It is saved: a second entry in `Vehicles`, with its place and what it hangs on | Stop in the middle of it and go on tomorrow | `GameSave` (shared) | R3 |
| R5 | It becomes a job: a kind of job, card, receipt. **Without a sum until the owner names a rule** | Take the job, bring the truck out | `Core/Delivery`, `WorkList`, `JobCard` | R4, [decision 2](#2-what-a-recovery-pays) |
| R6 | A tow bar, and the way home | Tow it to the depot | `Towing/`, A | R5, the trailer agreed |
| R7 | What opens the next area or truck | Progress | F, B | Decisions [3](#3-how-areas-open) to [5](#5-a-second-truck-of-ones-own) |
| R8 | The same on the large map: a second place where the ground is kept | Search far out | `WorldStream` (D) | [Map cells](map-cells.md#steps), step M3 |

**The smallest first step that can be played is R1.** It needs no price, no new kind of job, no new model and no change in the saved game: the trailer's place is saved already. What is new in the file is only that the winch
hangs on a trailer, and a hook that finds nothing is let go today with a word, which is safe as a beginning.

### R4: the stuck truck is saved

31 December 2026, on trial and off like the truck itself. No new version of the file and no new field.

- **A second entry in `Vehicles`,** `stuck-1`: place, direction, depth, tyres and load of its wheels, like the player's truck. It is written from the moment the player was told of it. So its being there says "told"; before that the
  truck stands where it always stands, and there is nothing to keep.
- **Whether it was free is worked out,** not written: standing still, upright, on no cable and on firm ground. If the game ends in the half second between that and the word, the word is not said any more. If it was pushed back into
  the mud after it was free, it is stuck again after the next start.
- **The cable** is in the entry of the player's truck, as for a tree. Its foot is the hook itself, which tells it from trees, posts and rocks.
- **The order at the start.** `GameSave` gives the entry to `StuckTruck` before it sets down the player's truck. The stuck one is then put in its place and can be hooked to; the player's truck is set down at the same moment and in the
  same way as before, with its cable; after that the stuck one is judged with the pull of that cable. Its brakes are open or on before the first step, as the cable is tight or loose.
- **All of it or none:** both trucks, the cable and the trailer are of one moment.
- **Something is wrong with the entry:** the stuck truck is set down there on the ground of today, or goes back to where it was found. The cable is let go with the word that is there already, and the parking brake is on. The player's
  truck, money and job do not depend on it.
- **Switched off,** the entry is taken out and nothing of it is written.
- **A build without the trial** lets the cable go with the same word, keeps the entry as it is and writes it back with every save. A build with the trial finds the stuck truck there again, off the cable.

**Measured** by the test `recover-save`, on a computer, in the editor. The game was ended at twelve moments, one of them on the large map; for 3 s after the start both trucks were watched:

| Largest difference in any physics step | Own truck | Stuck truck |
|---|---|---|
| Standing: found, hooked, half out, let go, free, 116 m away, on a hill of 15 degrees with the cable tight (24 kN) and loose | 0.02 mm | 0.11 mm |
| Ended while the winch pulls, 1.1 m/s | 0.12 mm | 4 mm: it stands, as a truck saved while driving does |
| Not found yet | 0.01 mm | 28 mm: it is put there anew |

**Files of other builds,** kept in `Tests.Headless/saves`. Each was written by the code of that build, made to run once with a small test beside it:

| File | Written by | Opened by | Result |
|---|---|---|---|
| `public-game.save`, `app-23.save` | The public game of 30 December (`303adc3`); app 23 (`cd063ea`), with a parked trailer. Job on the bed, own setup, cable round a tree | Today's code, trial on and off | All is there, and saved again the file is the same to the byte. What the file has learned since is empty |
| `stuck-truck.save` | Today's code, 0.7 m into pulling it out | App 23 and the public game | Money, best pay, job, its condition and the player's truck whole, the truck 0.0 mm from its place; cable off with the word, parking brake on. **Saved again,** the entry `stuck-1` has the same values; only empty fields that they do not know are gone |
| `stuck-truck-after-app-23.save` | App 23, from the file above | Today's code | The stuck truck stands where it was, off the cable; the player is not told of it again |

## What one needs trucks and parts for

Only what the simulation makes true. A part never "allows" a place by a rule: the ground does it.

| What is needed | Why, in the simulation | State |
|---|---|---|
| Stronger winch | More pull, slower. Helps only if the own truck holds; see above | On trial |
| Larger tyres, axles with more reduction | Less sinking, slower and stronger. How much further one gets on each road: **not measured** | On trial |
| Weight on the own bed | Holds better while winching | There |
| Trailer | More kilos for each way | On trial |
| Raised air intake | After [water](water.md) | Open |
| Second truck | One that is light for soft ground, or one that is heavy to pull | Needs a second [model](vehicle-asset.md) and a second set of values with sources |

**Before any of it gets a price,** a test should say for each road and each part whether the truck gets up, loaded and empty. Otherwise a player buys tyres that open nothing. The scripted drives over the roads exist and can be run
once for each part; that is work for F without a decision.

## Tests

| Test | Says |
|---|---|
| Without Unity: two masses on one cable | The forces are equal and opposite; the middle of the mass stays where it is; no swinging up at 100 steps a second with the empty trailer, 4.6 t, against a truck of 12.4 t. The cable is stiffer for two free masses than for one against a tree, so this can fail |
| Trees as before | Hooked to a tree every pull is the same to the bit; `vehicle` ends with `d65aef70` |
| `recover-trailer` | Loaded and empty, out of mud and up a slope; the own truck slides when the calculation says so |
| `recover-sleep` | A sleeping truck does not move in 60 s, wakes when touched, hooked or approached, and stands as it stood |
| `recover-save` | Built. Stopped at twelve moments: before, hooked, half out, free, on a hill. Both trucks come back within the limits of `save-stand`. Old files open unchanged |
| By hand, by the owner | Whether it is clear what to do, and whether it is fun |

## What could go wrong

- **The pull flutters** by up to 110 kN from step to step ([D32](../technical-debt.md)). Between two trucks that shakes both. R1 should use the cure that is on trial, `Even`, for things that move only. Trees keep today's pull until the owner decides.
- **A truck that is pulled over.** The hook is low on a real truck, at the frame. Where ours is hooked has to come from the model, not from the middle of the body.
- **Nobody gets it out.** Then the player needs a way to give the job up. It exists for cargo.
- **The place is a puzzle with one answer.** Three places with different ground say more about the idea than ten jobs at one.

## For the owner to decide

In the order in which they hold something up. R1 to R4 wait for none of them.

### 1. What it costs to be stuck

As long as RECOVER and GO TO START are free, no recovery is ever needed, and neither is a winch.

- **a) As today.** Friendly, but recovery stays a side show for other people's trucks.
- **b) RECOVER only sets upright, on the spot; going to a start costs something or is allowed only from a road.** Being stuck means the winch. Hard for beginners.
- **c) Chosen at the start of a game:** easy as today, hard as b. Two ways to balance and to test.

**Recommended:** a as long as all of this is on trial, then c. The sum in b is the owner's.

### 2. What a recovery pays

- **a) By the rule of the deliveries,** with the weight of the truck as cargo. One rule for all. It knows nothing about how hard the place is.
- **b) A sum for each job,** written by hand. Fits each place; every one has to be tried out.
- **c) No money: something opens,** an area, a part or the truck itself. Gives recovery a purpose of its own.

**Recommended:** c for the first ones, because it needs no balance yet.

### 3. How areas open

- **a) Everything is open and the ground is the lock.** The truest to a simulation. A beginner may drive somewhere hopeless, and has to be told.
- **b) By reaching a place once.** Rewards exploring; fits F6.
- **c) By a job: pull out the truck that blocks the road.** A strong picture. A road that is closed for the simulation as well needs something that stands there.
- **d) By money or a number of jobs.** Easy to build, and the most like a toy.

**Recommended:** a, with b for what the map shows. c for single roads later.

### 4. What the first parts cost, and where they are fitted

Stands in [truck parts](truck-parts.md#decisions-of-the-owner-before-it-goes-on) with its four questions. **Recommended:** decide it after the drives with each part on each road, because only then it is known what a part is worth.

### 5. A second truck of one's own

- **a) Found and brought home,** then it belongs to the player. Ties recovery and progress together.
- **b) Bought.** Needs prices, and a reason to want it.
- **c) Not yet:** one truck until the first model is finished.

**Recommended:** c now, a as the aim. A second truck costs a second model, and memory: up to 150 MB are [set aside](../roadmap.md#12-budgets-on-phones) for all trucks together.

### 6. One purse for both maps?

Today each has its own. Progress across maps needs one, or the player earns twice from nothing. **Recommended:** one purse and one list of owned things, in a file of its own beside the two of the maps. To be decided **before** the large map is
offered to players, because joining two purses later means deciding whose money counts.
