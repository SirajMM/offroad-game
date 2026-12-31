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
| Sand | Dry sand | 14.8 | 9.7 | 9.3 | 8.8 | 8.4 | 15.6 |
| Wet earth, grass | Sandy loam | 3.4 | 2.8 | 2.6 | 2.4 | 2.2 | 7.5 |
| Mud | Lean clay | 16.0 | 18.0 | 16.3 | 14.3 | 12.5 | 35.6 |
| Deep mud | Heavy clay | 34.2 | 21.4 | 19.4 | 17.0 | 14.8 | 43.9 |

- In deep mud, sand and wet earth the wheels sink less than today, in mud about as much. Today's depths were set to match a stiff wheel; a real tyre flattens.
- With so much air that the tyre cannot give way it comes within 2 % of the stiff wheel, which the [reference list](../reference-data.md#soil) works out in another way. That is the check of the formula.
- Three wheels in one track of sand: 9.3, 11.0, 12.2 cm.
- Push against a wheel in a fresh track, share of its load at 2.4 bar: sand 0.10, wet earth 0.04, mud 0.26, deep mud 0.31. Rolling resistance comes on top.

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
## Open

- **Deep mud** holds the truck now, in fresh mud backwards as well. The owner's word is asked for.
- **Deep mud** is still without a source: which soil it is, how deep it is, what lies below, and what spinning wheels dig out of it.
- Drive by the owner. Phone.
- `Softness` still gives 12 % more grip on soft ground at low pressure, by hand, and still makes the soft layer thinner.
- Earth pushed aside in front of the wheel, moisture, slip that digs by the soil's strength.
- A source for repeated passes of a wheel.
