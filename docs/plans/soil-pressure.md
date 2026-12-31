# Sinking by load and air pressure, in the game and switched off

**30 December 2026,** workstream A. Milestone A14 of the [roadmap](../roadmap.md#a-simulation-engine), first step, with the pressure on the ground that was left of A9. **Provisional and switched off:**
driving stays as it is until the owner has tried it and said yes. Moisture, soil that gets firmer, and earth pushed aside are not in it.

## What changes when it is on

| | Today | In measured soil |
|---|---|---|
| Depth | A set depth per ground, in a straight line with the load, up to 1.6 times the usual load | From how the soil pushes back when pressed, for every load |
| Less air | 35 % less depth at 1.0 bar, set by hand | The tyre is flat over a longer piece, so it presses less on each bit of ground. Nothing set by hand |
| A second wheel in the track | Never deeper by rolling | A little deeper, by less each time |
| Push of the soil against the wheel | A share of depth and load; half of it in a track that is there | The work of pressing the ground from the depth of the track to the new one |
| Grip | A set value per ground, 0.42 in both kinds of mud | Sand, wet earth and mud: what the soil holds by itself for each bit of ground the tyre stands on, and by the load on it. Mud 0.28; dug in to the end of the soft layer the lugs stand in wet loam, 0.57. Grass and snow as today |
| Digging in with spinning wheels, the end of the soft layer | | As today |

It holds for sand, wet earth, grass, mud and deep mud. Hard ground and snow stay as they are: the snow of the game is packed, the published one soft and deep.

## Figures

Depth in cm under the usual 20.3 kN, worked out by the headless tests:

| Ground | Soil | Today, 2.4 bar | 3.2 bar | 2.4 | 1.6 | 1.0 | Stiff wheel, published formula |
|---|---|---|---|---|---|---|---|
| Sand | Dry sand | 14.8 | 13.8 | 13.3 | 12.7 | 12.1 | 15.6 |
| Wet earth, grass | Sandy loam | 3.4 | 5.3 | 4.9 | 4.5 | 4.0 | 7.5 |
| Mud | Lean clay | 16.0 | 33.8 | 33.1 | 32.1 | 30.9 | 35.6 |
| Deep mud | Heavy clay | 34.2 | 41.6 | 40.7 | 39.4 | 37.9 | 43.9 |

Since the [printed footprint](#changed-on-31-december-the-printed-footprint) of 31 December. What was driven before that, further down, was driven with a tyre that lay flat over too long a piece.

- In sand the wheels sink about as today, in wet earth, mud and deep mud deeper.
- With so much air that the tyre cannot give way it comes within 2 % of the stiff wheel, which the [reference list](../reference-data.md#soil) works out in another way. That is the check of the formula.
- Three wheels in one track of sand: 13.3, 15.8, 17.5 cm.
- Push against a wheel in a fresh track, share of its load at 2.4 bar: sand 0.21, wet earth 0.11, mud 0.54, deep mud 0.71. Rolling resistance comes on top. Published are 0.2 to 0.4 in sand and 0.04 to 0.08 in earth.

## Where the values come from

| Value | From |
|---|---|
| How each soil pushes back | [Published](../reference-data.md#soil), Bekker's formula |
| Which soil is which ground | Judgement: mud has no published name |
| Strength of sand, loam and clay: what holds by itself, and the angle of friction | [Published](../reference-data.md#soil). Neither of the two WES clays has one; both use that of the only clay with a value |
| Firm ground below the mud is wet loam | **Judgement** |
| It is felt only as deep as the lugs stand in it, 25 mm, at the end of the soft layer | Height of the lugs: 25.0 mm on a tyre of our size, 425/85 R21 ([ZC Rubber](https://www.zc-rubber.com/index.php/service/info/cs100/948), an **excerpt**: the page did not answer); 22.5 mm read for the similar [365/85 R20](https://business.michelinman.com/tires/michelin-xzl). That grip grows evenly over that height is judgement |
| How far the tyre goes in at each pressure | [Tyres that give way](tyre-contact.md): shares from a source, 600 kN/m at road pressure continued from it |
| How much a second wheel adds: depth to the power of 4, added up | **Judgement.** Today's "nothing" is too little, soil that never gets firmer (sand 16, 20, 23 cm) too much. No usable figure was found, neither on 29 nor on 30 December |

## The switch

`TruckController.SoilGrounds`, a property that Unity does not store, empty in every build. Third choice of the line "Ruts on the routes" in the settings of development builds. Tests set it with `soil-` before
the name of a part. No saved game and no asset knows about it; the ruts are kept in the [same file](route-ruts.md) as without it.

## Ruts that are there already

Ruts are kept as a depth in millimetres, and the file does not say which way of sinking made them. Nothing is converted, in either direction:

- **Older ruts, new soil:** a wheel goes at least as deep as the rut, a little deeper by its own load, and never below the soft layer. In a rut deeper than its own depth there is no push. Tested from 1 mm to 5 m.
- **New ruts, today's way:** the rut leads the wheel down as every rut does, with the same end.
- A file that is damaged or from a newer game is handled as [before](route-ruts.md).

## Cost

One table of 49 numbers for each soil, worked out when the pressure changes. In a step each wheel looks up a depth a few times, until it [agrees with its spring](#changed-on-31-december-a-wheel-sinks-together-with-its-spring). No garbage. Not measured on a phone.

## Driven, in the editor on a computer

| Check | Result |
|---|---|
| Sand pit, 9 s at the same throttle, fresh sand and then its own track | 3.2 bar: 8.04 and 8.44 m, 13.0 and 15.4 cm deep. 1.0 bar: 8.20 and 8.49 m, 11.4 and 13.5 cm. Without: 7.36 m |
| Forest Track, wet earth, the same | 3.2 bar: 22.2 and 24.4 m, 4.5 and 5.3 cm. 1.0 bar: 23.2 and 24.7 m, 3.5 and 4.4 cm |
| Driving, winch and tilt tests with measured soil | 20 passed, **2 not:** in deep mud rear drive alone gets to z 85 instead of digging in before 72, and from there all wheels with the lock do not back out again (z 71). With grip as today it was 88 and 74 |
| Switched off | The same drive as before, to the bit |

**Why deep mud holds the truck less than today:** the depth is now that of published clay under a tyre that flattens, 19 cm instead of 34, so there is less to push. Grip from the strength of the same clay
takes back a small part of it only. No value was turned until the tests pass. The reason was found later and is [corrected](#changed-on-31-december-the-firm-ground-holds-only-the-lugs-that-are-in-it).

### Looked into on 30 December: why

Worked out with the code of `SoilBed`, not driven: six equal loads of 20.3 kN, road pressure, wheels one behind the other. Forces as a share of the load of one wheel. "Left over" is what the four rear wheels hold minus
what holds the truck back, just before they slip and when they spin.

| Clay | Grip of what is below | Front wheels sink | Left over, rear drive | Spinning | All wheels, spinning |
|---|---|---|---|---|---|
| As published | 0.57, as now | 21 cm | **0.44** | -0.03 | 0.66 |
| As published | 0.40 | 21 cm | 0.19 | -0.21 | 0.42 |
| As published | none, clay all the way | 21 cm | **0.01** | -0.33 | 0.26 |
| 20 % softer | 0.57 | 44 cm | 0.85 | 0.17 | 1.17 |
| 20 % softer | none | 44 cm | -0.29 | -0.63 | -0.03 |

- **It is the firm ground below, which is judgement.** Its grip comes in with the square of the depth and grows faster than what holds the truck back, so the deeper the wheels, the better they get away. With the
  published clay alone rear drive has nothing left over and all wheels still get through: just what the two tests ask for.
- **A softer clay is not the answer.** With the firm ground below as it is now, it lets the truck through more easily.
- **Earth pushed ahead of the wheel is a small part.** By the passive earth pressure of Wong's book, as given in a [thesis](https://webthesis.biblio.polito.it/28757/1/tesi.pdf) (equation 1.2.7, clay of 17.3 kN/m³), it
  adds 0.06 at 21 cm and 0.14 at 44 cm for each front wheel. Worth having, not enough alone.
- **Backing out:** in both runs the truck went about 14 m back in the 12 s of the test. It was not stuck; it had gone in too far to be out in time.
- Known from tests that a [report](https://conservancy.umn.edu/server/api/core/bitstreams/4be65704-ab96-494e-9385-92fb376b3585/content) names: in sticky soil a driven wheel sinks deeper than a towed one. No formula with
  figures for clay was found.

### Changed on 31 December: the firm ground holds only the lugs that are in it

Until then its grip came in with the square of the depth: a wheel 21 cm deep, with 23 cm of clay still below it, already had a quarter of it. A lug cannot hold on to what it does not reach. So now there is clay
alone, 0.28 for 20.3 kN, until the last 25 mm, the height of the lugs, and wet loam, 0.57, once they are in it. No value was turned to make a test pass. The grip of clay is now also that of the
[reference list](../reference-data.md#soil), 0.27.

Driven in the editor on a computer (test `soil-drive,winch`), all 18 checks pass:

| In the deepest mud, starting at z 57 | Before | Now | Asked for | Today's way of sinking |
|---|---|---|---|---|
| Rear drive alone | gets to z 85 | **z 57, dug in 44 cm** | not past 72 | z 57, 44 cm |
| Back out, all wheels and lock | only to z 71 | **z 41.5** | before 52 | z 41.8 |

**So the deep mud holds the truck,** and lets it out again with all wheels, as the published clay said by itself ([only in its own track](#changed-on-31-december-a-wheel-sinks-together-with-its-spring), as came out later). In shallower mud the ruts are 28 cm deep instead of 17, and all wheels get through. The four routes and the
jobs were not driven anew with it.

### Changed on 31 December: a wheel sinks together with its spring

The [drives over the roads](parts-and-roads.md) showed tyres 395/85 R20 sinking deeper in the deepest mud than today's: 24.9 against 23.3 cm. They press less on the ground, so by the formula they have to sink less.

- **The rule:** in Bekker's formula more width makes the ground carry more and never less, and a higher wheel stands on a longer piece. Published formulas for ground pressure all fall with width and diameter as well (table 1 of a
  [study of forest machines](https://hrcak.srce.hr/file/300555), read). A measured depth of ruts against width of tyre was not found.
- **What was not the reason:** the formula, the limit of the load, the passes, wheels that dig. On paper the order was right all along: 14.3 against 14.8 cm at 1 bar.
- **The reason:** the fault of [D35](../technical-debt.md). The damper answered to the sinking one step late, so the load on a wheel jumped by 37 kN with every step. In clay a third more load is twice the depth. So the blows
  said how deep a wheel went, not the tyre.
- **Now** depth and spring are worked out together in each step (`SoilSinking`). It is the same rule: with a spring that does not answer, the same to the bit. No value was turned. Only measured soils have it; today's sinking and the drive are
  the same to the bit.

| Deep mud, average depth, cm | Before | Now |
|---|---|---|
| In the game: today's tyre / 395/85 R20 | 23.3 / 24.9 | **18.1 / 17.7** |
| Without the game: the same | 23.0 / 24.2 | **18.4 / 17.7** |
| Without the game: a quarter wider | not kept | **7.3** |
| Push of all wheels, to and fro with every step, pulled through every soil | up to 138 kN | up to 0.1 kN |

**The gain is small because 395/85 R20 are 7 % higher but 3 % narrower than today's.** The test holds the order over width, height, load and air: on paper in 784 pairs, pulled through its own tracks in 72, and driving.

**One case is left the other way round, and is right:** a wheel that has dug in ends at 0.8 of its radius, as today. There the higher tyre is deeper, 47 against 44 cm.

**Cost:** 5.6 instead of 1.0 µs a step for six wheels at first, because the place where depth and spring agree was searched for between nothing and the end of the soft layer. **Now 1.2,** measured in the same way, and 0.2 when a wheel rolls on as before: how deep
it would go under the load of the old depth is the other end, so one try gives both ends and two or three more the place. Worked out without the game, on a computer.

**Is it the same?** Not to the bit. In 1.8 million cases drawn by lot, with a load left on the wheel, at most 0.011 mm apart. For that the spring gives about 40 N on a wheel that carries 20,000. **Judged as not to be felt:** the load of a wheel changes by more than that
with every step on level ground. Where nothing presses the wheel any more the rule itself jumps, and both ways stop at up to 0.18 mm from each other.

**Backing out of deep mud depends on the truck's own track.** The test `soil-drive,winch` fails in one of its 18 checks since then: dug in at z 57, the truck does not back out any more (z 56.9; asked for 52). The correction is not
what holds it:

| Dug in 44 cm, then 12 s back, all wheels and lock, 0 and 2.9 t; worked out without the game | Before | Now |
|---|---|---|
| Fresh mud behind the truck, or a track that ends 4 m or more behind its middle | stays, 0.1 m | stays, 0.1 m |
| A track of 22 or 28 cm up to 2 m behind its middle, or further | 14 to 16 m back | 14 to 16 m back |

In the game too it stayed at five places in fresh mud, empty and loaded, before and after the correction. The test crosses the mud first: just before the correction (`35ea65b`, run again) that drive ended at z 57.4 and left a track right to the place, and the truck
backed out to 41.5. Now it ends at 48.9, and behind the truck lies fresh mud. **So the check passed by luck,** and what stands above, "lets it out again with all wheels", is only true in a track. Today's sinking lets the truck out of fresh mud too, 14 to 15 m.

Nothing was turned and the check was left as it is, so it fails. **For the owner:** shall a truck that has dug itself into fresh deep mud get out backwards by itself, or is that what the winch is for? The winch gets it out (z 57 to 94).

### Changed on 31 December: the printed footprint

How much of a tyre lies flat now follows from [172 printed footprints](bending-tyres.md#in-the-soils-on-trial) instead of its round shape. No value was turned. The rule is one commit; whoever takes it back also has to take back the figures that the tests hold since then.

| Depth, cm, 20.3 kN, today's tyre / 395/85 R20 | Air | Before | Now |
|---|---|---|---|
| Sand | 3.2 / 2.4 / 1.0 bar | 9.7 / 9.6, 9.3 / 9.2, 8.4 / 8.4 | 13.8 / 13.7, 13.3 / 13.2, 12.1 / 12.0 |
| Wet earth | the same | 2.8 / 2.8, 2.6 / 2.6, 2.2 / 2.2 | 5.3 / 5.3, 4.9 / 4.9, 4.0 / 4.0 |
| Mud | the same | 18.0 / 17.6, 16.3 / 15.9, 12.5 / 12.2 | 33.8 / 32.5, 33.1 / 31.9, 30.9 / 29.8 |
| Deep mud | the same | 21.4 / 20.7, 19.4 / 18.8, 14.8 / 14.3 | 41.6 / 39.1, 40.7 / 38.4, 37.9 / 36.0 |

Grip of a wheel that has not reached the firm ground stays the same within 0.01: sand 0.56, wet earth 0.57, both clays 0.28. The depths are those of the soil alone. Our mud ends at 35 cm at 3.2 bar, 31 at 2.4 and 23 at 1 bar, so with less air the wheels now stand on the firm ground, 0.57.

Driven in the game, on a computer, 2.9 t of logs, the same driver with low range and lock (`part-roads-soils`):

| Way, today's tyre / 395/85 R20 | Air | Time, s, before | Now | Mean depth, cm, before | Now |
|---|---|---|---|---|---|
| Mud, 58 m | 3.2 bar | 12.7 / 12.7 | 13.4 / 13.4 | 21.9 / 21.7 | 34.1 / 34.2 |
| | 2.4 bar | 12.6 / 12.6 | 13.1 / 13.1 | 19.8 / 19.7 | 29.9 / 30.0 |
| | 1.0 bar | 12.3 / 12.3 | 12.7 / 12.7 | 15.2 / 15.1 | 22.4 / 22.4 |
| Deep mud, 60 m | 3.2 bar | 13.9 / 13.9 | **37.1 / 35.5** | 26.2 / 25.5 | 42.9 / 45.7 |
| | 2.4 bar | 13.8 / 13.7 | **37.2 / 35.5** | 23.8 / 23.2 | 42.9 / 45.5 |
| | 1.0 bar | 13.4 / 13.4 | **37.2 / 35.3** | 18.2 / 17.7 | 42.8 / 43.7 |
| Forest Track, 366 m | 3.2 bar | 106 / 107 | 133 / 124 | 4.8 / 4.8 | 8.3 / 8.5 |
| | 2.4 bar | 106 / 106 | 131 / 129 | 4.4 / 4.4 | 7.8 / 9.3 |
| | 1.0 bar | 105 / 105 | 127 / 130 | 3.5 / 3.5 | 9.8 / 11.3 |
| Sand Pit Climb, 320 m | 3.2 bar | 183 / 165 | 222 / 192 | 9.5 / 9.5 | 13.5 / 13.6 |
| | 2.4 bar | 181 / 167 | 218 / 186 | 9.1 / 9.1 | 13.0 / 13.0 |
| | 1.0 bar | 179 / 162 | 197 / 179 | 8.3 / 8.3 | 11.8 / 11.8 |

- **The truck still gets through everywhere,** in deep mud nearly three times as slowly.
- **Letting air out, 1 bar instead of 3.2:** the climb out of the sand pit takes 11 % less time (before 2 %). In wet earth the truck gets 17 % further in 9 s at the same throttle (before 4 %; test `soil`). Over the whole Forest Track, with its mud holes, it saves
  4 % with today's tyres and costs 5 % with 395/85. Mud 5 % less time. **In deep mud it brings nothing:** the wheels stand on the firm ground at every pressure. That is what comes out of the measured footprint and the published clays. It was not made to look better.
- **The order holds** wherever the soil decides: on paper in 784 pairs; pulled through its own tracks in 72 drives for each of the 210 wheels that do not stand on the firm ground; and driving off in sand, wet earth and mud. The other 222 wheels stand on the
  firm ground, to a tenth of a millimetre. Down there the order cannot hold: that ground lies at 0.8 of the radius, 47 cm for the higher tyre and 44 for today's.
- **Driving off out of deep mud from a standstill without the lock** does not work any more at 1 bar, with today's tyre, with 395/85 and with one a quarter wider (worked out without the game). With the first two it did. The test names these three and fails when the list changes.
- **Wet earth is worse against published figures than before the footprint, sand is better.** [Next section](#what-holds-the-truck-back-against-published-figures).
- The test `soil-drive,winch` fails in the same one check as before, by the same figure (z 56.9).
- **Garbage:** the test `soil` failed at first, 12 objects in the second drive along the forest track. They are new pieces of ruts: that drive now ends 4 m past the first one, on fresh ground. Counted in every step by itself: **none in steps without a new piece,** 12 in
  those that laid 4. So sinking in measured soil makes none. The test now fails when anything is made in a step without a new piece, or more than three objects for a piece; it no longer sees how many pieces are laid. On fresh ground a piece is made every half
  metre, 132 objects in 21 m, which stay; what comes after 0.7 km is [D44](../technical-debt.md).

#### What holds the truck back, against published figures

The empty truck towed at 1.5 m/s with 2.4 bar, all six wheels, the rear ones in the track of the front ones, worked out without the game. Published figures are for whole vehicles, so this is what they are held against:

| Share of the weight | [Published](../reference-data.md#rolling) | Before | Now | |
|---|---|---|---|---|
| Sand | 0.2 to 0.4 | 0.143, too little | 0.203 | inside now |
| **Wet earth** | 0.04 to 0.08 | 0.069, inside | **0.106** | **outside now, by a third** |
| Mud | 0.1 to 0.35, judgement | 0.203 | 0.314 | inside |
| **Deep mud** | the same | 0.259, inside | **0.445** | **outside now** |

A single wheel in fresh ground: wet earth 0.036, now 0.106; mud 0.26, now 0.54; deep mud 0.31, now 0.71. The old limit of the test, 0.45 for one wheel, was judgement.

**Why wet earth is outside:**

- **Not the clay:** wet earth is a loam. The strength of the clays, 95 to 100 kPa, only decides mud and deep mud.
- **Not a change of the push formula:** at the same depth it gives the same as before, 0.04 at 2.8 cm and 0.12 at 5.3. It is the work of pressing the track.
- **The depth:** 4.9 instead of 2.6 cm under the first wheel, because less of the tyre lies flat. The work grows with depth to the power of 1.7, so nearly twice as deep is three times the push.
- **And most likely something counted twice, which was there before:** on top comes the set rolling value of the ground, 0.050 for wet earth. That alone already fills the published range, and a published figure for a vehicle on earth contains what pressing the ground
  costs. A truck tyre on asphalt loses 0.006 to 0.010 (published). With 0.010 in place of the set value the truck would be at 0.066, inside. But sand would then be at 0.12, below its range, so this alone is not the answer. **Nothing was changed.**
- The published car stood on "medium hard soil"; how firm our loam is against that is not known. The other published loam is softer and would make it worse.

Both deviations stand in the tests by name, with the published range beside them and held to 0.005: they can neither grow nor go away unseen ([D42 and D43](../technical-debt.md)).

**For the owner, together with the question about air:** shall the rolling value of soft ground count only what the tyre itself loses once measured soils are used? It is one value for each ground, with a source for the tyre on asphalt only.

#### Is this mud what the game wants?

**For the owner:** is mud in which air hardly matters what the game wants? Two honest ways are open, both without turning the tyre: a firmer published clay for our mud, since which soil our mud is was judgement all along, or keeping it as it is and
leaving deep mud to lock and winch. The [list](../reference-data.md#soil) has one firmer clay: with it our tyre stands 6.5, 6.0 and 4.8 cm deep at 3.2, 2.4 and 1 bar (worked out, not driven). There air counts, a quarter less depth, but it is hardly mud. A clay
between the two, with figures, was not found.

## Open

- **Deep mud** holds the truck now, in fresh mud backwards as well. The owner's word is asked for.
- **Deep mud** is still without a source: which soil it is, how deep it is, what lies below, and what spinning wheels dig out of it.
- Drive by the owner. Phone.
- `Softness` still gives 12 % more grip on soft ground at low pressure, by hand, and still makes the soft layer thinner.
- Earth pushed aside in front of the wheel, moisture, slip that digs by the soil's strength.
- A source for repeated passes of a wheel.
