# Open decisions of the owner

**31 December 2026.** Everything in the plans, debts, decisions and results that waits for a word of the owner, on one page. **Nothing here is decided.** Each has ways to choose from, a recommendation, and the place where the reasons
stand. They are in the order of what they hold up: the first ones first. A decision that was taken goes out of this page and into [architecture decisions](../architecture-decisions.md) or the document it belongs to.

**If there are only ten minutes:** 1, 2, 3 and 4. **If something shall be tried by hand:** 5 to 9.

| | Decision | Holds up | Recommended, in short |
|---|---|---|---|
| 1 | [What of the trials goes into `main`](#1-what-of-the-collected-trials-goes-into-main) | Everything: all new work stands on them | All of it, switched off, after the full tests |
| 2 | [The next session on a phone](#2-the-next-session-on-a-phone) | Every word about speed, heat, memory | Three and a half hours, prepared before |
| 3 | [Unity version](#3-unity-version) | Every change of the driving, packages, a release | 6000.3, after 1 and before 5 |
| 4 | [Source of the truck model](#4-the-truck-model) | The slice, a second truck | One wheel first, by a person |
| 5 to 13 | [The driving](#the-driving) | The slice; ruts and recovery build on it | One at a time, faults first |
| 14 to 24 | [The game](#the-game) | Garage, recovery, progress, trailer | Cost of being stuck first |
| 25 to 28 | [Large map](#the-large-map) | Everything in the wide world | After the phone session |
| 29 to 38 | [Picture and interface](#picture-and-interface) | What players see | By eye, on the phone |
| 39 to 41 | [Sound](#sound) | Sound in releases | By ear, on the phone |
| 42 to 47 | [Release and phones](#release-and-phones) | The first real release | App ID early: it can never be changed |
| 48 to 59 | [New on 31 December](#new-on-31-december) | Soils, recovery, two faults of today's game | 48, 51 and 56 are quick |
| 70, 71 | [The same day](#70-which-driving-display) | Which driving display, tyre pressure beside the wheels | 70 after both were driven on a phone |
| 72, 73, 80 to 82, 90 | [New on 1 January 2027](#72-time-and-pay-of-the-logs) | The way and the pay of the first delivery, the bed at a new game, where fuel is had | 72 before the guide goes into `main` |
| 110 to 117 | [New on 1 and 2 January 2027](#110-the-trailer-follows-the-trucks-trials) | The tyres on trial, for truck and trailer | 111 first: without it nobody can say that a later change left them as they were |

## First

### 1. What of the collected trials goes into `main`?

`trial/joined-26` is 615 commits ahead of `main` (counted at midday on 31 December). All of it is switched off by default, so the scripted drive is the same. The longer it stands beside `main`, the more dangerous the day on which it goes in.

- *All at once, everything off:* one full round of tests, one decision. A large change that nobody can read as a whole.
- *Piece by piece from `main`:* each can be read. But the pieces stand on each other, so each has to be taken apart and tested anew.
- *Leave it:* costs nothing today and more every week.

**Recommended:** all at once and off, after the full tests that are due on your return, and only with the check that nothing on trial can act in a release (`interface-release`, being built on `trial/day-game`). Then each trial gets a yes of its own.

### 2. The next session on a phone

No drive without a cable and no 20 minutes in a row were ever measured. Nearly every plan ends with "phone open".

- *S23 Ultra only,* three and a half hours, your hands for about 35 minutes: [the plan](picture-and-heat.md#the-next-session-on-the-phone).
- *A mid-range phone with a Mali chip as well,* borrowed for a day: two and a half hours more, hardly any hands. Nothing is known about any other phone.

**Recommended:** both, the S23 Ultra first, and not before the five preparations are done.

### 3. Unity version

Support for 6000.0 ended in October 2026. 6000.3 is supported until December 2027, and all 218 tests of that day passed on it. It needs a new reference for the scripted drive (differences of millimetres).
That Unity drops Android 6 and 7.0 costs nothing: our builds ask for Android 8 already (`AndroidBuild`).

- *6000.3:* tried. Left are long, hot runs, battery and memory of a release.
- *6000.7:* newest long-term version, since December. Not tried at all.
- *Stay:* no more corrections.

**Recommended:** 6000.3, after decision 1 and **before** any change of the driving is switched on, so that the reference changes once for Unity alone. One line in a new settings file has to be understood before it is published. [Result of the trial](unity-6.3.md).

### 4. The truck model

The truck made by our own code is good for a prototype, not for the slice. Store models may not lie in a public repository, and no free one was found.

- *A person makes it for the project,* under a free licence: best quality. One studio's advertising names 4,000 to 8,000 dollars and more.
- *Go on with code:* costs nothing, stays plain.
- *A closed file outside the repository:* would allow store models, but nobody else could build the game as it is.

**Recommended:** the first, beginning with [one wheel](vehicle-asset.md#steps), which shows quality and price for little. Until then the prototype goes on. A person has to look whether it resembles a real make. Where files above 10 MB are kept is decided with it.

## The driving

Each changes how the truck drives and gives the scripted drive a new checksum. **One at a time,** with all driving tests and a drive by you after each. All can be tried in development builds now. The order below is the recommended one.

### 5. The winch without flutter (D32)

Its pull jumps by up to 110 kN from step to step, and it hauls 12 % faster than its motor allows on 35 degrees. A cure is on trial. *Yes,* *no,* or *only together with the bent cable,* as now. **Recommended:** yes, it is a fault. [Figures](winch-path.md#the-pull-of-todays-winch-flutters).

### 6. Steady sinking (D35)

In sand and deep mud the loads of the wheels jump by up to 110 kN with every step. The cure makes the truck go differently there. *Yes,* or *leave it*. **Recommended:** yes, before all other changes to tyres and ground. [Before and after](steady-sinking.md).

### 7. Grip that falls with load (A8)

A heavily loaded tyre holds less for each kilo. Loss 0.179 at a reference load of 20.3 kN, from a source. *Yes with these values,* *weaker,* or *no*. **Recommended:** yes. [What changes](tyres.md#a8-grip-that-depends-on-load).

### 8. Wheels with width that give way, and solid axles (A6, A7, A9)

The truck feels stones it ignores today, sits lower, and its axles move as one beam. The largest change of the feel. *Both together,* *tyres first,* or *no*. If yes, softer anti-roll bars are a second question, because today's keep the axles from twisting.
**Recommended:** tyres first, then axles, then bars. [Tyres](tyre-contact.md), [axles](solid-axles.md).

### 9. Measured soils, and ruts along the roads (A14, D1, D2)

Sinking and grip come from published soils, and wheels leave ruts everywhere on soft ground. Deep mud then really holds the truck. *Soils and ruts together,* *ruts alone,* or *not yet*. With ruts comes a question for old saved games: begin whole, or with ruts lying there.
**Recommended:** after 6 to 8, both together; old games begin whole. [Soils](soil-pressure.md), [ruts](route-ruts.md#for-the-owner-to-decide).

### 10. What the winch can do

Four things are built or thought of: pull that falls with each layer on the drum, a cable that bends round trunks, buttons to choose the tree, and a block that doubles the pull. *Each alone.* **Recommended:** choosing the tree and the bent cable first; the layers together with a block, or the winch only gets weaker.
[Plan](winch-path.md).

### 11. After a very slow picture (D7)

If a picture takes long, up to 0.33 s are caught up at once: 33 steps, about 31 ms on the S23 Ultra (worked out). *Leave it,* or *limit it to 0.1 s:* then the game runs in slow motion below 10 pictures a second, and nothing else changes. **Recommended:** 0.1 s, once a slower phone was measured.
[Figures](../performance.md#physics-after-slow-frames).

### 12. Ending the game to escape (D25)

Speed is not saved. Who ends the game while the truck runs away finds it standing. *Save the movement too,* or *leave it:* RECOVER is free anyway. **Recommended:** leave it as long as RECOVER is free; decide it with 14. [Details](../save-system.md#when-truck-or-ground-have-changed).

### 13. Stalling and fuel (A10)

The engine can die in too high a gear, and a tank counts what is burned. Open: for whom it stalls, whether pedal or button starts it, what an empty tank does, where fuel is bought, what it costs and whether it weighs something.
*Always with gears by hand,* or *a choice of its own*. **Recommended:** a choice of its own, started by the pedal; for the tank see [80](#80-out-of-fuel). [Plan](engine-stall.md#for-the-owner-to-decide).

## The game

### 14. What it costs to be stuck

RECOVER and GO TO START are free without cargo. So nobody needs a winch or help. *As today,* *a price or a limit,* or *chosen at the start of a game: easy or hard*. **Recommended:** the choice at the start. [Reasons](recovery-and-progress.md#1-what-it-costs-to-be-stuck).

### 15. What a recovery pays

*By the rule of the deliveries,* *a sum written for each job,* or *no money, something opens instead*. **Recommended:** the last for the first ones; it needs no balance. [Reasons](recovery-and-progress.md#2-what-a-recovery-pays).

### 16. How areas open

*All open and the ground is the lock,* *by reaching a place,* *by a job that clears the road,* or *by money*. **Recommended:** the ground is the lock. [Reasons](recovery-and-progress.md#3-how-areas-open).

### 17. Parts: which, for how much, for which truck, where

Three parts are on trial and free. Open: which come first, prices, selling again, whether a part belongs to one truck or all, and whether it is fitted anywhere or only at the depot. **Recommended:** axles, tyres, winch first; fitted at the depot; prices only after it was measured what each part makes possible.
[Questions](truck-parts.md#decisions-of-the-owner-before-it-goes-on).

### 18. A second truck

*Found and brought home,* *bought,* or *not yet*. It needs a second model and a second set of values with sources. **Recommended:** not yet; found later. [Reasons](recovery-and-progress.md#5-a-second-truck-of-ones-own).

### 19. The trailer for players

It works on trial. *Offer it now,* *after decisions 20 to 22,* or *not at all*. Its button and icon were not agreed either. **Recommended:** after them. [What is missing](trailer-delivery.md#what-is-missing-before-a-player-can-have-it).

### 20. Truck or trailer when loading

*Whatever hangs on the hook,* as on trial; *a question at the loading place;* or *when the job is taken*. **Recommended:** the question at the loading place, only where both can carry it. [Three ways](trailer-delivery.md#choosing-truck-or-trailer-for-the-owner).

### 21. Two loads, and time with a trailer

May truck and trailer carry a load each, and what does that pay? Does the time for the bonus count the longer way with a trailer? *One load as now,* or *two with a rule for pay*. **Recommended:** one load for now, and a longer time where the way is longer.

### 22. Room for the trailer, and getting it back

Nowhere can a loaded trailer turn, and one that lies where no truck gets comes back only with a new game. *A round of 26 m at the logging camp* changes the land and the reference; *leave the places as ways through*. Bringing it back: *the winch can pull it out,* *a button with a price,* or both.
**Recommended:** no change of the land; the winch, which is the [first step of recovery](recovery-and-progress.md#steps). [Places measured](trailer-delivery.md#if-a-place-should-let-it-turn-a-proposal-not-built).

### 23. Cargo that slides

Logs and crates shift, and lashings get loose. Built, off. Open: whether to offer it, and whether tightening them costs a stop. *For everybody,* *a choice,* or *not*. **Recommended:** a choice, after the player can hear or see that a lashing gives. [Missing](loose-cargo.md#what-is-missing-before-it-can-be-offered).

### 24. Water in the game (A16)

Water that resists, lifts and drowns the engine runs in a test. Open: where it lies on a real map, how it looks, how an engine that took in water runs again, and how one gets out. **Recommended:** one ford on the large map first; none on the usual map, whose drive is the reference. [Next steps](water.md#what-comes-next).

## The large map

### 25. Is it part of the game?

One job can be played on 2 by 2 km. On a warm phone at the charger it held 59.5 pictures a second. *Yes,* *no,* or *after the session*. **Recommended:** after the session; the first three steps are worth doing in any case. [Plan](map-cells.md#for-the-owner-to-decide).

### 26. How large, and who shapes it

*Several maps of 2 by 2 km,* or *one of 4 by 4*. Landscape *by code,* *by hand,* or *from real heights* where a licence allows it. **Recommended:** several small ones; one valley by hand as a trial.

### 27. One purse for all maps?

Today each has its own money and progress. *One purse,* or *one for each*. **Recommended:** one, and decided before players get the large map, because joining two later takes somebody's money away or doubles it. [Reasons](recovery-and-progress.md#6-one-purse-for-both-maps).

### 28. Pay for long ways, names

The rule was made for 240 to 700 m and gives 960 and 240 more for 1.65 km. *Keep it* or *a rule for long ways*. Names of the far camp and the fifth road, and its colour, are stand-ins. **Recommended:** keep the rule until there are five long jobs to compare. [Figures](large-map-play.md#how-it-works).

## Picture and interface

### 29. The new interface in releases

Releases still have the old buttons. The new ones run in development builds. *Yes after the session,* or *later*. Open with it: which of the three ways to steer is the usual one, and whether the wheel for the thumb turns and runs back rightly. **Recommended:** yes, once you have driven with it; the usual way to steer is the one your hand
prefers. [Steering](steering.md#open).

### 30. Where sharpness starts: 75 or 85 %

75 % saves about a tenth of the work. *Decided by a drive in which you do not know which one runs.* **Recommended:** 75 if you do not see it. [Plan](picture-and-heat.md#proposed).

### 31. 30 pictures a second when the phone is hot

*Never,* *by itself with a word,* or *as a choice*. The driving is the same. **Recommended:** a choice now, by itself as the last step later. [Reasons](picture-and-heat.md#for-the-owner-to-decide).

### 32. Quality levels for players

*Automatic only,* or *automatic and three levels*. **Recommended:** both, automatic as the usual one, after the levels were measured.

### 33. The new look: ground, forest, truck, cab, loading places

All built by code and off. Together they were too much for the S23 Ultra on 30 December: 51 to 56 pictures a second instead of 60. *All,* *one after the other by cost,* or *wait for real models*. **Recommended:** by cost, after part A of the session. The order in which the ground is drawn (ADR 35) goes with it.

### 34. Trees and boulders beside the road that stop a truck

The new forest has plants one can drive through, more than 6 m beside the road. *Give them bodies,* which changes the simulation; or *leave them as picture*. **Recommended:** bodies for all that is thicker than an arm, before the new forest is switched on. [Open points](../results/2026-12-30-forest-corridor.md#what-is-open).

### 35. Trees that give way to the camera

They get dots when they hide the truck. *Yes,* *no,* or *other pattern*. **Recommended:** look at it on the phone, where the dots are smaller. [Pictures](clear-view.md).

### 36. Daylight, rain, headlights

Three times of day and rain can be chosen. *Fixed for each job,* *chosen by the player,* or *time that passes,* which the saved game has to know. A switch for the lights belongs to it. **Recommended:** chosen by the player first. Rain does not change the grip yet, for want of sources, and should say so. [Open](daylight-and-rain.md#open).

### 37. The garage page

It works on trial; its look was never agreed. *Agree,* or *say what to change*. **Recommended:** look at it on the phone together with 29.

### 38. Models for places

Huts, tanks and stacks are drawn by code. *Stay with code,* *free models* (CC0), or *bought ones,* which mostly may not be published. **Recommended:** code until the truck model is settled, then the same maker or CC0.

## Sound

### 39. Does it sound right?

The direction of the engine is agreed. Driving on each ground, wind and forest, trailer, cab, echo and the dying engine were never heard by you. *Agree, or name what is wrong.* **Recommended:** ten minutes with earphones, beside the session.

### 40. Recordings from outside

If something does not convince: *CC0 recordings,* some are [listed](sound-and-environment.md#proposed), *own recordings,* or *worked-out sound only*. Steam Audio would be one more package. **Recommended:** worked-out sound first, CC0 where you say it fails, no Steam Audio.

### 41. Sound in releases, and how loud

Only development builds have it. *With the new interface,* or *later*. **Recommended:** together with 29, after its cost was measured.

## Release and phones

### 42. App ID, company name, key

`com.offroad.prototype` is a stand-in. The ID can never be changed after the first release in a store, and a lost key ends the updates. *Your own name,* *a company's,* or *the project's*. **Recommended:** decide the ID now, the key when the release is near, with a second copy in a safe place. [What a release needs](../android-build.md#needed-for-a-release).

### 43. Is the name WILDGRADE free?

Agreed as a name, never compared with other games and companies. *A search by yourself,* or *by a lawyer*. **Recommended:** a search in both stores and the trademark registers before 42.

### 44. Budgets for memory and picture

1,400, 1,000 and 800 MB for three classes of phone, and how the parts share them, are proposed. The test that watches them needs a number. *Agree for now,* or *change*. **Recommended:** agree for now; the first mid-range phone corrects them. [Memory](../performance.md#targets), [shares](../roadmap.md#12-budgets-on-phones), [on the ground](map-cells.md#limits-for-memory).

### 45. Slow phones

Whether 4 GB phones are supported, and with which targets. *Yes,* *no,* or *after one was measured*. **Recommended:** after measuring; until then nothing is built that rules them out.

### 46. Packages

Each needs a yes of its own. *Input System:* wanted for controllers. *Addressables:* when the first real models come. *Adaptive Performance:* not needed; it can also change the time step of the physics, which must stay off. *Localization:* when a second language comes.
**Recommended:** Input System after the Unity upgrade, the others later. [Trials](technology.md).

### 47. iPhone

Needs a Mac, a developer account and a device. *Now,* or *after Android*. **Recommended:** after the slice; until then nothing is chosen that only runs on Android.

## New on 31 December

What came up while the trials were joined. 48, 52 and 56 are about today's game; the others about things on trial.

### 48. Pale dots along the edges of the truck

Edges thinner than a point of the screen shine as dotted lines. Two steps are ready on `fix/pale-edges`, not joined: points that are too bright in 12 pictures go from 4,739 to 987 with the first, to 393 with both. *Both,* *the first alone,* or *neither*. It changes the picture a little and was not measured on a phone.
**Recommended:** both.

### 49. Mud in which less air hardly helps

Our clays give way at about 95 to 100 kPa, and the tyre presses with more than that even at 1 bar. So less air saves time in sand and next to none in mud. *Leave it,* *a firmer clay in the shallow mud,* or *firmer everywhere*. The one firmer clay with published values gives ruts of 5 to 6 cm, which is hardly mud.
**Recommended:** drive it by hand first; then the firmer clay in the shallow mud only. [Figures](soil-pressure.md).

### 50. What rolling costs in measured soils

Probably counted twice: once in the set value for the ground, once in the work of pressing it. In wet earth the truck is held back by 0.106 of its weight, published are 0.04 to 0.08 (D42). With the tyre's own loss alone wet earth fits, but sand is too easy. *Leave it as a known fault,* or *count the tyre alone*.
**Recommended:** leave it until a value is found with which both fit.

### 51. Out of fresh deep mud

With measured soils a truck that has dug itself in does not get out backwards, with all axles driven and locked either. One check of `soil-drive` fails for that reason and is left so. *That is what the winch is for,* or *it shall get out*. **Recommended:** the winch; the check is then turned round.

### 52. Snow where the wheels have it

On 28 % of the snowy road today's ground shows something else than the wheels feel. The ground on trial is cured. *The same for today's ground,* or *leave it until the new ground comes*. **Recommended:** the same now, if the new ground does not go into releases soon. [How](snow.md#for-the-owner-the-same-in-todays-ground).

### 53. The truck to pull out

A first one stands beside the Forest Track, off by default. Four things are stand-ins: *why* it stands there (a dead engine, only told), *where*, *how it looks* (ours in olive green, empty), and that *its brake is on*. **Recommended:** the reason and the brake as they are; place and look by eye. [List](stuck-truck.md#for-the-owner-to-decide).

### 54. A drum that starts softly (D37)

The drum has its full speed at once. A trailer that is let down is caught with 80 to 120 kN. A soft start would cure that, and would change every pull at a tree. *For everything,* *for what moves only,* or *no*. **Recommended:** together with 5, so that the winch changes once.

### 55. The usual map from a file (D47)

It is worked out at every start, and a phone may get slightly other hills than the computer on which everything is tested. The large map has a file. *A file too,* or *leave it*. **Recommended:** ask a phone first; the part `land-file` does that in the next session.

### 56. Losses while the engine brakes (D36)

They count the wrong way round: the wheels lose 10 % less than the engine takes up. A real truck brakes harder by its losses. Small, and a change of the driving. *Yes,* or *no*. **Recommended:** yes, together with 5 or 6.

### 57. Real strengths of vibration

As built it uses what the phone has for buttons and needs no permission. Own strengths and lengths would need `VIBRATE`: players are not asked, but it is listed in the store. *Ask for it,* or *stay with the buttons' own*. **Recommended:** feel it in the hand first, and stay without if that is good enough. [How it is built](vibration.md).

### 58. How far the rear axles may stand apart

With the [rear axles as a pair](rear-axles.md), on trial, one of them hangs once they stand 18 cm apart in height with a load. Makers give 38 to 43 cm for real pairs; how they measure it is not said. *Leave it:* today's springs and travel. *Longer droop for the pair:* nearer to real trucks in deep
cross ruts, but new values that need a source, and another travel than the one the player sets. **Recommended:** leave it for the trial, and decide together with the choice of the axles (5 to 13). [What the pair brings](rear-axles.md#in-the-game).

### 59. Out of deep mud with today's wheels

Where deep mud ends and wet earth begins, the wheels of the game are put 13 to 17 cm higher from one step to the next, because the limit of the new ground counts at once. A rear wheel then carries 74 to 96 kN for a step, about five times its share; on hard ground it climbs out over about its own radius, as it should.
The tyres on trial do that everywhere since 31 December. *Today's wheels too:* the truck comes out of the mud holes of the Forest Track more softly, but it is a change of the driving, and the scripted drive may get another checksum. *Leave it.* **Recommended:** yes, together with the next change of the driving
(5 or 6), so that the figures change once. [Where it was found](tyre-contact.md#hits-that-no-ground-gave).

### 70. Which driving display

Both are in the settings of test builds, READING, "Driving display". *Today's,* *the calm one,* or *the calm one without a part of it*: (a) winch and way back onto the wheels only while the truck stands or crawls, (b) wheels only while one sinks or spins, (c) words under the switches only while
standing, (d) no strip in the cab, (e) the sign over the road without name and distance, (f) the job card without the job's name. **Recommended:** the calm one, after both were driven on a phone; if one part is left out, then (c), because new players learn the signs by their words. [What it does](driving-display.md).

### 71. Tyre pressure while driving

It decides in sand and is seen only in the truck setup, two taps away, and in the new cab. *Leave it there,* or *show it beside the wheels while they sink, and a tap there opens the setup*. The second is a new way through the pages, so nothing of it is built. **Recommended:** the second, once 70 is decided.

### 72. Time and pay of the logs

"Logs for the depot" pays 370 and 90 for being on time, within 90 s. Both are worked out for the shortest way: 240 m, back through the first mud hole. A truck that came from the depot looks the other way and cannot turn at the camp. On, it is 397 m through the deep hole; by the same sums that would be 120 s.
The test driver was in the deep mud 32 s after loading and needed about 85 s from behind it to the depot, so with one use of the winch it was late: 367 paid, no bonus. It drives slowly; how long a person takes was not measured. The [plan](vertical-slice.md#what-it-is) speaks of 240 m *and* two mud holes, which is no way there is.
*Leave it:* the bonus is for whoever backs out. *Work both out for the way on*, for all jobs that start on a road. *More time, the same pay.* *A place to turn at the camp*, as in [the question about trailers](trailer-delivery.md#where-there-is-room); that changes the land. **Recommended:** the second, once a person has
driven it with a clock.
Until it is decided this weighs more than before: [the way shown](../architecture-decisions.md#61-the-way-shown-asks-where-the-truck-looks) now leads a truck that came from the depot on, through the deep hole, where most will need the winch, instead of back through the shallow one.

### 73. Logs on the truck at a new game

A new game starts with 2.9 t of practice logs on the bed. Whoever takes the job to fetch logs loses them and loads the same again; since 1 January a line says so. *Leave it at the line,* or *start with an empty bed*; the logs stay in the truck setup. The second changes how the first minutes drive and nothing in saved games.
**Recommended:** the empty bed.

### 80. Out of fuel

On trial there is a tank that only counts and one that weighs and can run empty; then the engine dies, and nothing but the setting brings it back. A tank lasts about 1,000 km, so a player would meet that after many hours. Open: *whether it runs out at all,* and *how one gets on then*: a filling
station, a can on the truck, being fetched, or RECOVER filling it. None of it is built, and no price is named. **Recommended:** let the weight count for everybody, because it is right and hardly felt; let it run out only once there is a way to fill it, or a player is stuck for good.
[What it does](engine-stall.md#fuel-that-weighs).

### 81. Tyres that bend

On trial, Settings, TRUCK, "Tyres that bend", only with the new tyres. Across a slope or in a fast bend the truck leans a little further, and it tips about 3 degrees sooner, with logs at 34 instead of 37. With little air it rolls more easily than before: letting it out costs less on a road. Steering is as before.
*Leave it off,* *part of the new tyres,* or *a choice of its own until the new tyres are agreed*. **Recommended:** drive it on a phone, then make it part of the new tyres, because its stiffness is measured and that of today's side is not. [Figures and sources](bending-tyres.md).

### 82. Tyres nearer to a measured one

The same off-road tyre of the University of Pretoria says that ours gives side force too slowly for its slip, by more than half, and that with 1 bar it is pressed in by 51 mm where theirs is by 67. Nearer to it the truck would answer the wheel faster, and little air would be felt more: lower, softer, more ground under the
tread. Theirs is a larger tyre, so its figures cannot be taken over as they are. *Leave ours,* or *a trial with both values*. **Recommended:** the trial, after 81. [The figures](bending-tyres.md#what-the-same-tyre-says-about-the-rest).

### 90. The sound of recovery

On trial, Settings, SOUND, "Recovery": cable, brake of the drum, logs, play, springs. All loudnesses and pitches are judgement, and nobody has listened. *Leave it off,* *on together with the new looks of the first delivery,* or *other voices, from recordings*. **Recommended:** listen to a winch recovery and to logs over ruts on a
phone, with its loudspeaker and with headphones, set the loudness by ear, then the second. [What follows what](sound-and-environment.md#recovering-and-carrying).

### 110. The trailer follows the truck's trials

On trial, no switch of its own: with the new tyres or measured soils under the truck, the trailer has them too. Measured in the game: behind the truck, in its track, a full trailer then holds back **half as much** in mud, 6 instead of 12 kN, and in deep mud 8 instead of 21, but there the truck itself sticks. Where its wheels tread untouched ground it holds back much harder. So staying in the track counts more.
*Keep it joined,* or *a switch of its own*. **Recommended:** joined; a truck and a trailer that stand in different mud cannot be explained to a player. Drive the jobs first. [Figures](../results/2027-01-01-computer-trailer-wheels.md).

### 111. New agreed numbers for the trial tyres

On trial, off: tyres that give way had four faults that change how the truck drives on them. All four are cured now: sinking one step late ([D57](../technical-debt.md)), wheels that did not hear that the truck nods or leans and one middle for two weights ([D62](../technical-debt.md)), and pulls from outside that nodded it too little ([D61](../technical-debt.md), not in these drives).
So the scripted drives end elsewhere. Today's truck, `d65aef70`, is not touched.

| Scripted drive, 40 s | Agreed | Proposed | Way, agreed and proposed | End agreed, m | End proposed, m |
|---|---|---|---|---|---|
| Wheels one by one, `giving-vehicle` | `1794d1e9` | `ebc4ac59` | 107.3 and 107.6 m | not noted here | -6.437 0.771 24.585 |
| Solid axles, `axles-vehicle` | `6bd57497` | `7ad79ec8` | 107.4 and 107.6 m | -6.597 0.771 24.714 | -6.539 0.770 24.691 |
| Rear pair, `pair-vehicle` | `48bc89aa` | `37dad99e` | 107.6 and 107.9 m | -6.509 0.769 24.591 | -6.418 0.767 24.524 |

Run on `864bb9a`, each drive twice and the same to the bit. What the wheels carry and how deep they stand at the end, left and right, from the first axle to the last; for today's truck too, which takes another way (110.0 m, end -2.494 0.699 16.768) and so stands on other ground. The agreed drives did not print this.

| | Loads, kN | Depth, cm | Depth on the way, mean and most | Worst wheel to and fro |
|---|---|---|---|---|
| Today's truck, `d65aef70` | 21.0 21.9, 20.5 20.5, 19.2 18.6 | 18.4 18.4, 16.4 16.8, 16.3 16.9 | 8.6 and 19.6 cm | 5.20 kN |
| Wheels one by one | 26.1 14.1, 15.6 33.3, 20.5 11.8 | 0 0, 15.2 0, 17.5 16.1 | 9.5 and 22.0 | 0.22 |
| Solid axles | 26.4 13.9, 15.1 33.9, 20.4 12.1 | 0 0, 15.5 0, 17.8 16.1 | 9.5 and 22.0 | 0.22 |
| Solid axles before D57 was cured, `d59bf276` | 25.7 14.4, 16.5 33.4, 19.6 12.1 | 0 0, 14.9 0, 17.5 16.4 | 9.5 and 21.9 | 0.24 |
| Rear pair | 27.6 15.0, 14.0 25.5, 20.2 19.3 | 0 0, 16.5 0, 17.4 16.6 | 9.5 and 24.8 | 0.22 |
| Rear pair before D57 was cured, `259a7ca9` | 22.9 16.8, 14.3 28.1, 20.0 22.0 | 0 0, 16.2 0, 17.4 17.3 | 9.6 and 25.7 | 0.24 |

The cure of D57 hardly shows in this drive, because its mud is neither fast nor deep enough; that it stops wheels from jumping by 14 kN and more in deep mud is shown without Unity only. The free fall on the winch cable that seemed wrong in one direction was a fault of its check (D62), so these numbers stay.
*Agree to the new numbers once, all three together,* or *go back to the agreed ones and keep the faults*. **Recommended:** the first, once the cause of that last case is known, and before anybody drives these tyres on a phone. Figures: [sinking](../results/2027-01-01-computer-giving-loads.md), [turning](../results/2027-01-02-computer-giving-turn.md),
[the middle](../results/2027-01-02-computer-giving-body.md), [pulls](../results/2027-01-02-computer-giving-pulls.md).
Once new numbers are agreed, the parts shall compare them: today they only print theirs, and nothing fails when one changes.

### 112. Saved games from other tyres

On trial, off. A game saved on today's tyres stands about 21 mm lower on tyres that give way, because these flatten. One part of `giving-save-recover` asks that the truck moves by less than 10 mm and that the file, saved again, is the same to the byte. On other tyres neither can be true, and it fails; its limit was not touched.
*Ask it of the same tyres only* and let the new part `save-tyres` judge files from other tyres: nothing lost, wheels on the same ground within 1 cm, at rest, then the same to the byte; or *leave it failing* until the tyres are agreed; or *write the kind of tyres into the file*, which then also cures the way back ([D63](../technical-debt.md)).
**Recommended:** the first now, `giving-save-tyres` has passed; the third together with agreeing to the tyres, because it is a new field in every player's file. [Figures](../results/2027-01-02-computer-jockey-and-saves.md#saved-games-from-todays-tyres).

### 113. Where a wheel stands

The part `save-tyres` asks that a wheel stands within 1 cm of where it stood, and measures the **middle** of the wheel. Two figures speak against that. A truck that leans one degree more counts as 9.6 mm, though nothing moved on the ground. And when a whole truck swung up a slope by 15 mm, it saw 10.
*Leave it,* or *measure the footprint*, where the line of the spring meets the ground, with the same 1 cm. **Recommended:** the second. It is stricter where wheels really move and silent where only the body leans. Nobody has to decide it for the cure. [Figures](../results/2027-01-02-computer-jockey-and-saves.md#4-it-leaned-round-its-middle-instead-of-the-ground).

### 114. How hard the trailer's dampers are

Parked on a slope of 20 degrees on the tyres on trial, the full trailer nods on for more than ten seconds: only 0.07 of critical damping full and 0.09 empty, worked out without Unity. That follows from its springs and dampers (0.30 and 0.45 of critical for a wheel that goes up and down), which are **judged, like its springs and brakes**; in our own documents there is no source for
what a real trailer of that kind has, and nothing was changed.

**Looked up on 2 January 2027:** the one published figure found is in Council Directive [96/53/EC, Annex II](https://eur-lex.europa.eu/legal-content/EN/TXT/HTML/?uri=CELEX:31996L0053), points 2.3 to 2.5: loaded and bouncing straight up and down, a suspension counts as equal to air suspension with more than 0.20 of critical damping and at most 2.0 Hz. It is written for driving axles, not for trailers, and says nothing about nodding.
The trailer's values, 0.30 and 0.45 at 1.9 Hz, lie within it. So this figure gives no reason to call the dampers too soft; that the trailer nods on for long would follow from its axles, only 1.3 m apart under a box of 5.3 m, which gives springs and dampers a short lever (**reasoned from its measures, not tried**). For nodding no published figure was found.

*Leave them,* and let the check at 20 degrees wait longer or ask how far it still nods; or *try harder ones by feel*. **Recommended:** the first; harder dampers change how the trailer behaves behind the truck on today's tyres too, and no source asks for them. [Figures](../results/2027-01-02-computer-giving-pulls.md#what-was-wrong-under-the-trailer).

### 115. Time for the eighth job when the trials are on

On trial, off. With the settings a player would try together (new tyres that also bend, rear pair, measured soils and the rest) the self-driving test needs 219 of 220 s from the logging camp to the radio station, is paid as late (559 instead of 700) and `job8` fails. Before the cure of [D57](../technical-debt.md) it took 216 s, with it 219,
twice each on the joined versions, and the same with that one change alone: wheels on axles now sink as deep as they should, and that holds the truck back. On today's tyres it takes 194 to 195 s. The time the game gives follows from the length of the way and a pace for each road, judged for today's tyres. The other seven jobs are paid in full. Measured on a computer with a pilot that drives the same each time; a person will rather be slower.
*Leave it* until it is decided which tyres the game gets, and let `job8` fail with the trials on; or *more time now*, for everybody; or *a pace of its own for the tyres on trial*. **Recommended:** the first, and then set the pace of each road anew from drives, together with [question 72](#72-time-and-pay-of-the-logs). Today's game would only get easier by a change now.

### 116. Whether today's truck is held in its place too when it is set down

When a saved game no longer fits the ground, the truck is set down anew. The search for its balance turned and lifted it and let it slide aside along the ground, where the tyres hold it anywhere. On tyres that give way it is held in its place now ([figures](../results/2027-01-01-computer-quick-rest.md#two-stands-of-one-save)); the limits of `moving-save` stayed as they were.
Today's wheels are set down by the same kind of search and were **not changed**. Over the five routes they end at most 1.1 to 1.7 cm from where they were saved, height counted too; how much of it is along the ground was not measured. It does not add up: once the truck stands, the next save fits.
*Leave it,* or *hold today's truck too:* a few lines, but every place where today's game sets a truck down changes by up to that much, and the tests of saves have to run again. **Recommended:** leave it; nobody notices 1.7 cm after loading, and it is gone when the new tyres become those of the game.

### 117. How long a truck may rock before it stands still

`tyres` drops the truck at 24 places on logs, rocks and bumps, waits 10 s, and asks that the next second ends within 1 mm of where it began. On tyres that give way it now fails at one place, by 2.2 mm. It does not creep: wheels are in the air there, it rocks itself out and then stands. Before the changes of these days it rocked as long, and the check passed because a swing happened
to end near where it began. Way in each stretch of 1.2 s, mm, in brackets how far its ends are apart:

| Ends after, s | 6.0 | 7.2 | 8.4 | 9.6 | 10.8 | 12.0 | 13.2 | 14.4 | 15.6 | 16.8 | 18.0 | 19.2 | 20.4 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `264672e`, before | 61.5 (11.8) | 33.2 (9.5) | 20.5 (3.5) | 14.5 (1.5) | 7.7 (2.3) | 4.6 (1.1) | 3.3 (0.1) | 1.9 (0.5) | 1.0 (0.3) | 0.8 (0.1) | 0.5 (0.2) | 0.2 | 0.1 |
| `c5b63ee`, now | 36.1 (12.7) | 27.2 (7.7) | 14.0 (5.7) | 11.1 (2.6) | 5.5 (2.6) | 4.5 (0.8) | 2.2 (1.1) | 1.8 (0.2) | 0.9 (0.4) | 0.8 (0.0) | 0.3 (0.2) | 0.3 | 0.1 |

The way is down to 1 mm after about 16 s and to 0.3 mm after about 19 s, and a second run that wrote down every step says the same.
*Ask for the way and not for the ends, still after 10 s:* stricter, and both states fail. *Ask for the way, at most 1 mm in a second, after a longer wait,* such as 20 s: the wait is **judged**, and is the word of the owner on how long a truck may rock. *Look for more damping:* that changes the truck. **Recommended:** the second. Limit and time stay, and the check goes on failing until then.
