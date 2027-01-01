# The rear axles share their load, on trial and switched off

**31 December 2026,** workstream A, second step of milestone A7 of the [roadmap](../roadmap.md#a-simulation-engine). It stands on the [solid axles](solid-axles.md), which are on trial themselves,
and works only with them. Development builds only, off by default. Driving stays as it is until the owner has tried it and said yes.

## What is there

Three solid axles, each on two springs of its own under a stiff frame. A bump under the middle axle then takes load from the last one: with 10 cm under it, it carries 59 kN and the last axle 25. On
trucks of this kind the two rear axles sit on one pack of springs on each side, which rocks on a pivot between them.

## Sources

*Read*: the page or paper itself. *Excerpt*: only what a search showed of it. *Judgement*: nobody's figure but ours.

| What | Figure | From |
|---|---|---|
| How it is built | The middle of a leaf spring is clamped to a seat that turns on an axle at the frame; its ends rest on the two axles. Rods hold the axles, buffers of rubber stop them below the frame, dampers and anti-roll bars belong to each axle | read: [a patent of a maker of such trucks](https://patents.google.com/patent/RU200694U1/en) |
| The same on military and building trucks | Two axles joined by rods, the spring turns on its pivot, and the load is the same on both | read: [a training manual](https://constructionmanuals.tpub.com/14273/css/Figure-8-13-Auxiliary-spring-304.htm) |
| The other way, a walking beam | A stiff beam with the pivot in its middle and an axle at each end, the spring above the pivot. Shares alike as well | read: [a maker's brochure](https://www.hendrickson-intl.com/getattachment/270ff0b8-16f2-4eb4-872f-04da68507db4/45745-352.pdf) |
| Distance of the axles | 1.40 m on 6x6 trucks of our weight, 1.44 m on heavier ones. **Ours has 1.30 m** and keeps it | read: [a catalogue](https://irim3.com/comauto/catalog/ural); 1.40 to 1.50 m on others, excerpt |
| Travel against each other | "Diagonal articulation" up to 38 cm with beams, 43 cm with rubber springs. How it is measured is not said | read: the same brochure |
| How evenly they share | Most pairs of axles within 10 % of equal shares, on roads | excerpt: [Sweatman 1983](https://trid.trb.org/view/201654); the page could not be opened |
| Braking | Moves load between the axles of a pair where nothing takes the turning of the axles; rods are there for that | read: [a patent](https://patents.google.com/patent/US3177003A/en); excerpt: [SAE 852344](https://saemobilus.sae.org/content/852344/) |
| Length and slope of the rods | Not found | judgement: level and parallel |

## The way chosen: one pack of leaf springs on a pivot

Both ways share alike. A walking beam has the spring above the pivot; it would need a mass of its own and a second kind of spring. With the leaf spring everything that is there stays, and only one
thing changes: **the spring over an axle is pressed by the mean of both axles**. No new mass, no new swing, no new value.

| | On solid axles | As a pair |
|---|---|---|
| Spring over an axle | Pressed by this axle | Pressed by the mean of both |
| Damper, buffer at the end of the travel | Each axle its own | The same |
| Anti-roll bar the player sets | Each axle its own | The same |
| Bar that stands in for springs further out | Each axle its own | On the pivot with the springs: holds the truck as before, lets the axles twist against each other |
| Ends of the travel | Today's | Today's |

As stiff as today in sum: when both axles move alike, every spring force is the same to the bit, and the whole truck leans and nods as stiffly.

**Drive and brakes.** Rods above and below an axle that lie level take its turning to the frame, and nothing pushes up or down. So the push at the ground turns the whole truck and leaves the two axles
alike. That is how the solid axles work already. Worked out for other rods, braking with 0.6 g and 12.4 t, 28 kN on each rear axle: rods that slope by 5 degrees would move 1.5 kN from one axle to the other; no
rods at all, 16 kN.

## Known to be simplified

- Rods lie level and parallel, whatever the axles do. Friction between the leaves and in the pivot is left out, and so is the small weight of the pack.
- **An axle hangs no lower than today.** With a load the springs are pressed by 8 to 9 cm, so the axles can stand about 18 cm apart in height before one hangs. Real pairs reach further (table above).
  From then on the other axle carries for both.
- The pair is the last two axles of a truck with three or more, when neither steers. The vehicle's file does not name it; it should, once this is agreed.

## Against calculation, without Unity

The truck of the axle tests on plain tyres, 100 steps a second (`AxlePairTests`). Axle loads in kN, front, middle, last, 12.4 t:

| | Axles alone | As a pair | By levers or equations |
|---|---|---|---|
| Level | 42.5 40.0 39.2 | 42.6 39.5 39.5 | the same, each within 0.1 kN |
| 10 cm under the middle axle | 37.8 **59.0 24.8** | 42.6 39.5 39.5 | the same |
| 10 cm under one middle wheel | 40.2 49.5 32.0 | 42.6 39.5 39.5 | the same |
| Last axle over a hollow of 10 cm | 39.0 54.3 28.3 | 42.6 39.5 39.5 | the same |
| Last axle over a ditch, 80 cm | | 29.8 91.9 0.0 | the same |
| Standing on 30 % / 60 % | | 32.0 44.8 44.8 / 23.6 49.0 49.0 | the same |
| Braking with 0.6 g / gaining 0.3 g | | 64.8 28.4 28.4 / 31.5 45.1 45.1 | the same |

With a pair the three axles are two supports, so levers alone give the load, whatever the springs do. The last row but two shows the price: over a ditch too deep for the pair **one axle carries 92 kN**.

**Steps of 10 ms** hold with every setup, empty and loaded, with the weakest and the hardest dampers a player can choose: the shortest limit found is 22 ms.

That was not so at first, and the fault was in the solid axles, not in the pair. With the hardest setup and **no load** both trembled by one to two millimetres from 9.5 ms on. The older test had looked only at an axle
under a body that is held still. Now all dampers of an axle work with the speed after the step, as its bar did already, and what they took is what the body gets. A second fault: an axle that hung with a
load on it hung askew by 2 mm, because the stops were asked one after the other; both at once now. The first changes the solid axles on trial a little, the second only while they hang.

## In the game

In the editor on a computer, 31 December 2026, commit 5811f66 where nothing else is said; standing over the ditch and the second truck on later ones. "Today" are the wheels of the game, "alone" solid axles without the pair. Nothing was turned to make the pair look better.

**Standing** (`rear-pair`, 12.4 t, kN on front, middle and last axle):

| | Today | Tyres that give way | Alone | As a pair |
|---|---|---|---|---|
| 10 cm under the middle axle | 36.9 65.5 19.4 | 38.0 59.6 24.5 | 38.0 60.1 23.7 | **43.5 39.0 39.2** |
| 10 cm under one middle wheel | 40.0 52.6 29.1 | 40.4 50.1 31.8 | 40.4 49.8 31.6 | **43.2 39.2 39.2** |
| On a slope of 25 % | 33.0 41.2 43.9 | 33.2 41.2 43.8 | 33.2 41.1 43.8 | 32.8 42.6 42.6 |

**On the roads** (`part-roads-pair`, the same driver, 12.4 t / empty). In the air: share of the time, mean of the four rear wheels. Apart: how much more one rear axle carries than the other, mean over the drive.

| | In the air, %: today | alone | pair | Apart, kN: today | alone | pair | Time, s: today | alone | pair |
|---|---|---|---|---|---|---|---|---|---|
| Logs | 7.8 / 19.8 | 4.2 / 18.2 | **2.0 / 12.3** | 33 / 25 | 24 / 22 | 16 / 19 | 19 / 19 | 19 / 19 | 19 / 18 |
| Rocks | 0.4 / 3.7 | 0.1 / 2.0 | 0.2 / 0.8 | 12 / 13 | 11 / 11 | 7 / 7 | 18 / 18 | 18 / 18 | 18 / 18 |
| Cross humps | 23 / 30 | 18 / 21 | **9 / 14** | 16 / 11 | 15 / 9 | 12 / 9 | 17 / 15 | 15 / 14 | 14 / 14 |
| Cross ruts | falls over | 4.3 / 8.1 | 1.3 / 8.0 | | 7 / 8 | 5 / 4 | | 16 / 19 | 16 / 18 |
| Forest Track | 0.1 / 3.1 | 0.0 / 1.1 | 0.0 / 0.2 | 10 / 11 | 8 / 8 | **3 / 4** | 105 / 109 | 104 / 103 | 104 / 104 |
| Rock Canyon | 0.1 / 0.8 | 0.1 / 0.5 | 0.1 / 0.3 | 11 / 12 | 8 / 9 | **3 / 3** | 139 / 138 | 138 / 138 | 138 / 138 |

- **It does what it is for:** the rear axles carry nearly alike on every road and with every load. Over logs and humps the wheels are in the air half as long as on solid axles alone with 12.4 t, and a third less empty.
- **Not with the heaviest load:** with 4.6 t of stone they are in the air a little longer, 1.7 instead of 0.8 % over logs, 8.1 instead of 6.4 over humps, 3.2 instead of 1.8 in the cross ruts. All of it is little, and one drive each.
- **The axles twist more against each other,** at most 21 instead of 13 degrees on the cross humps.
- **It makes the truck no faster on any road,** with no load, 2.9 t or 4.6 t. All kinds get through everywhere but for the cross ruts: there today's truck lies on its side with two loads of three, and solid axles alone get over it as well as the pair. That place [tells little](parts-and-roads.md).
- **Hanging wheels on a slope,** 25 % with blocks of 25 cm left and right in turn: with 12.4 t only the pair got to the top (18 % of the work slipped away), the others stood with spinning wheels after 6 to 10 m. Empty none did. One drive each: a hint, no proof.
- **A gap of 1 m:** all get across in 15 to 16 s. The pair slips a little more, 25 % of the work instead of 21, and holds its axles closer, 4 instead of 7 kN apart.
- **Tipping** (`pair-weights`): 41.9 degrees empty and 37.3 with logs, as solid axles alone within 0.1. That was before 31 December's repair, and against a calculation without axles ([now](../results/2026-12-31-computer-weight-and-tipping.md#on-solid-axles)).
- **Round a bend** of 25 m on asphalt at 18, 27 and 32 km/h: steering, lean and load on the inner wheels as on solid axles alone, within 0.1 degrees and 1 % of the load.
- **The hardest setup:** both stand still, empty and loaded. The tyres that give way without solid axles did not; [D53](../technical-debt.md).
- **Cost of a step:** 140 µs on gravel and 177 over bumps, solid axles alone 135 and 179, tyres that give way 131 and 174, today 35 and 47. No garbage. Not measured on a phone.

### Over a ditch, and what the tyre is sourced for

When the last axle hangs, the middle one carries for both: 92 to 93 kN, 46 to 47 on a wheel (`rear-pair-ditch`, commit 45f4bc9). That is so on **every** kind of wheels, today's too (93 kN); the pair only goes there later, and with the nose higher (5 degrees up instead of 2 to 3), because its
springs give way under both axles' share.

| What the tyre model rests on | Reaches to | 46 kN a wheel |
|---|---|---|
| Printed footprints ([source](bending-tyres.md#how-the-footprint-grows-with-load-and-with-less-air)) | 13 to 106 kN, at 2.2 to 10 bar | Inside by load. Below 2.2 bar outside; whether one was printed with so much load and so little air at once was not looked up |
| What a 14.00 R20 may carry, driving on roads | 31 kN at 4.5 bar, the least in the [maker's table](https://business.michelin.com.au/tyres/michelin-xzl-plus) (read; given for an axle, halved here), to 50 kN at 7.7 bar | Under its most, but only with far more air than we have. For slow driving off the road no table was found |
| Stiffness: one straight line for every load | Judgement in its size | Nothing to compare with |
| Grip by load, on trial | Limits at 10 and 81 kN are judgement | Inside |

So the load itself is one a tyre of this size can carry, and no figure that was found covers it at 1 to 3.2 bar, with which we drive. Judgement: a real tyre at 2.4 bar would be pressed in further than a straight line says, or stand on its rim; ours cannot. **Outside of what is sourced.**

### Peaks

For single steps a rear wheel is pressed far harder than any footprint was printed. The most seen on a drive, kN, 12.4 t / empty:

| | Today | Alone | As a pair |
|---|---|---|---|
| Forest Track, there | 91 / 74 | 181 / 132 | **209 / 122** |
| Forest Track, back | 96 / 75 | 181 / 137 | **204 / 127** |
| Rock Canyon, there | 83 / 74 | 44 / 57 | 38 / 39 |
| Rock Canyon, back | 80 / 70 | 53 / 46 | 83 / **202** |

With 4.6 t of stone on the Forest Track up to 285 as a pair and 247 alone, today 104. So most of it came with the solid axles or the tyres that give way, and the pair adds up to a sixth with a load. It was neither the axles nor a stone, but two faults of the tyres that give way, at the edge of the deep mud and beside rocks. **Both are repaired:** [what it was, and the
figures since](tyre-contact.md#hits-that-no-ground-gave), [D55](../technical-debt.md).

### Setting it down

A saved game that no longer fits the ground is set down where everything is in balance. (RECOVER, a new start and a change of the tyres do not look for it, as was written here.) Each try asks both axles of the pair in turns until neither moves the other by a hundredth of a millimetre: at 60 places on logs, rocks and bumps at most 10 of the 20 turns that are
allowed, and 3 where the truck ends up since it begins there from a place found roughly. If 20 were not enough, the rest would swing out in the first steps; more than 1 mm where the truck ends up is written to the log, and has not happened.

| In the editor | Today | Tyres that give way | Alone | As a pair |
|---|---|---|---|---|
| Time on average / at most, until 31 December | 1.5 / 8 ms | 63 / 410 ms | 217 / 1,347 ms | **437 / 2,694 ms** |
| Since then, commit 632ee74 | 1.3 / 6 ms | 22 / 99 ms | 72 / 408 ms | **110 / 585 ms** |
| Since 1 January 2027, commit a5f64f3 | 1.3 / 6 ms | 17 / 76 ms | 51 / 277 ms | **72 / 401 ms** |
| Since 1 January 2027, [fewer tries](../results/2027-01-01-computer-quick-rest.md) | 1.3 / 6 ms | 7 / 14 ms | 10 / 20 ms | **12 / 30 ms** |
| Places refused, of 60 | 3 | 1, since then 0 | 0 | 0 |
| Moved in the second after, at most | 12 cm | 7 cm | 8 cm | 5 cm |

It was made cheaper by beginning each search for rest where the last one ended, instead of over the whole travel of the spring: the body moves by millimetres between two tries. Any place to begin leads to the same rest, within a tenth of a millimetre (tested without Unity: the
ground is asked 70 times instead of 406). The figures are from the whole part `rear-pair`. `rear-pair-down` alone begins
in another state of the truck and fails its limit of 5 cm in the second after: 5.15 cm, and 5.18 on `main` before this change. The limit stays; what differs is not known. The longest is still about two pictures: [D54](../technical-debt.md).

### A second truck

The option reaches **only the player's truck**. The stuck truck and any other that is built stay on today's wheels, also when the player drives as a pair. The pair works on another truck too, switched on by a test: set down on logs, rocks, bumps and level ground it stood, fell asleep, woke
and moved less than today's truck does (at most 9 mm, today's 42). Whether all trucks should follow the option is a question for when it is agreed.

## What the picture would need

Nothing draws the pair: the axles are not drawn as beams at all, and the wheels stand where the simulation has them. For workstream C, once the look is wanted:

- **Three beams.** Middle and lean of each follow from the two hubs, which the truck already shows. Nothing new is needed from the simulation.
- **A pack of springs on each side,** clamped in its middle at the pivot, 1.95 m behind the middle of the truck, 0.5 m to each side, with its ends on the two axles. It turns by the difference in height of the axles over their distance of 1.30 m and bends by their mean.
- **Rods** from the frame to the axles, two on each side below and one above; level at rest.
- A seat for the pivot under the frame, and stops above the axles.

## For the owner

**How far may the axles stand apart?** In ours an axle hangs once they are 18 cm apart in height with a load; makers give 38 to 43 cm for real pairs (how they measure it is not said). *Leave it:* today's springs and travel, nothing else changes. *Longer droop for the pair:* closer to real
trucks and to deep cross ruts, but another travel than the one the player sets, and new values that need a source. **Recommended:** leave it for the trial, and decide with the choice of the axles.

## Way back

Switch off, or take the branch out again. No saved game and no asset knows about it.
