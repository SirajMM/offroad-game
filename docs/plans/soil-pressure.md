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
| Grip | A set value per ground, 0.42 in both kinds of mud | Sand, wet earth and mud: what the soil holds by itself for each bit of ground the tyre stands on, and by the load on it. Mud 0.34 to 0.37; dug in to the end of the soft layer the lugs reach wet loam, 0.57. Grass and snow as today |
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
| Firm ground below the mud is wet loam, and lugs reach it with the square of the depth | **Judgement** |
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

One table of 49 numbers for each soil, worked out when the pressure changes. In a step each wheel looks up one depth and takes four powers. No garbage. Not measured on a phone.

## Driven, in the editor on a computer

| Check | Result |
|---|---|
| Sand pit, 9 s at the same throttle, fresh sand and then its own track | 3.2 bar: 8.04 and 8.44 m, 13.0 and 15.4 cm deep. 1.0 bar: 8.20 and 8.49 m, 11.4 and 13.5 cm. Without: 7.36 m |
| Forest Track, wet earth, the same | 3.2 bar: 22.2 and 24.4 m, 4.5 and 5.3 cm. 1.0 bar: 23.2 and 24.7 m, 3.5 and 4.4 cm |
| Driving, winch and tilt tests with measured soil | 20 passed, **2 not:** in deep mud rear drive alone gets to z 85 instead of digging in before 72, and from there all wheels with the lock do not back out again (z 71). With grip as today it was 88 and 74 |
| Switched off | The same drive as before, to the bit |

**Why deep mud holds the truck less than today:** the depth is now that of published clay under a tyre that flattens, 19 cm instead of 34, so there is less to push. Grip from the strength of the same clay
takes back a small part of it only. No value was turned until the tests pass: either the mud hole of the game is softer than any clay in the table, or something is still missing, most likely earth that is
dug away and pushed ahead of the wheel. Until that is settled this is **not ready to be agreed to**.

## Open

- **Deep mud:** which soil it is, and what spinning wheels dig out of it. A source for either.
- Drive by the owner. Phone.
- `Softness` still gives 12 % more grip on soft ground at low pressure, by hand, and still makes the soft layer thinner.
- Earth pushed aside in front of the wheel, moisture, slip that digs by the soil's strength.
- A source for repeated passes of a wheel.
