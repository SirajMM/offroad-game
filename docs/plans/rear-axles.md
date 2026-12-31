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
