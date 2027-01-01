# Reference data

What real trucks, tyres and soils do, where that was read, and how far the simulation is from it. Milestones A1 and A2 of the [roadmap](roadmap.md#a-simulation-engine).

**How it works.** The same figures are in `Tests.Headless/reference.values.txt`. `ReferenceTests.cs` calculates each one with the classes and the asset of the game
and prints how far off it is, with every run of the tests without Unity.

- A figure outside its limits is **shown, not corrected**. Changing the physics is a task of its own and needs the owner's yes.
- The run fails when a figure cannot be calculated, or when one that was inside its limits has left them.
- A new figure goes into the file, into `ReferenceTests.cs` and into this document; a test holds the three together.

| Evidence | Means |
|---|---|
| read | The figure stands in the source, which was opened and read on 29 December 2026 |
| excerpt | Seen only in the text a search showed. To be read in full before anything is built on it |
| judgement | No source found. The limits are an opinion |

"Read" says that the published figure is real, not that it fits our truck exactly: what had to be assumed for the comparison stands under each table.
Documents that exist only as a file to download were not opened; they are listed [below](#where-better-data-is).

## Engine and drivetrain

| Figure | Published | Limits | Game | | Evidence, source |
|---|---|---|---|---|---|
| `engine.peak-torque` | 640 to 1226 N m | the same | 900 | inside | read: 640 at 1500 rpm in the first [Ural-4320](https://en.wikipedia.org/wiki/Ural-4320), 1177 and 1226 in the [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/) |
| `engine.peak-torque-speed` | 1200 to 1700 rpm | the same | 1156 | **outside, -3.7 %** | excerpt: [6.7 litre truck engine, 286 hp, 951 N m](https://www.scribd.com/document/558067225/Cargo-2429-286hp). Read: 1300 to 1600 in the Ural-M |
| `engine.share-at-800` | 0.77 of the peak | 10 % | 0.865 | **outside, +1.8 %** | excerpt, the same engine: 733 N m |
| `engine.share-at-1000` | 0.77 | 10 % | 0.952 | **outside, +12 %** | excerpt, the same: 733 N m |
| `engine.share-at-1100` | 0.92 | 10 % | 0.983 | inside | excerpt, the same: 877 N m |
| `engine.share-at-1700` | 1.00 | 10 % | 0.950 | inside | excerpt, the same: 951 N m |
| `engine.power` | 132 to 228 kW | the same | 166 | inside | read: 132 and 177 kW in the [Ural-4320](https://en.wikipedia.org/wiki/Ural-4320), 310 hp in the Ural-M |
| `engine.highest-speed` | 2300 rpm | 10 % | 2600 | **outside, +2.8 %** | read: [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/). Ours is where the engine is given no more fuel; the page says "maximum RPM" |
| `engine.drag-at-1000` | 50 to 165 N m | the same | 109 | inside | judgement. Excerpts from the European Commission's truck calculation show -35 to -115 N m for one engine and -164 N m for another, without saying how large they are |
| `engine.fuel-at-idle` | 1.67 l/h | 1.2 to 3.0 l/h | 1.58 l/h | inside | excerpt: about 0.44 US gallons an hour for a middle-heavy truck with a 6 to 10 litre diesel, nothing else switched on ([US Department of Energy](https://www.energy.gov/node/1017831)). The upper limit covers larger engines and is judgement |
| `engine.best-consumption` | 195 to 225 g/kWh | the same | 210 g/kWh | inside | excerpt: truck diesels at their best ([BSFC](https://en.wikipedia.org/wiki/Brake-specific_fuel_consumption)) |
| `drive.low-range` | 2.07 times | 10 % | 2.2 | inside | read: 2.15 against 1.04 in the [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/) |
| `drive.axle-ratio` | 7.79 times | 10 % | 6.5 | **outside, -7.3 %** | read: axles 7.49 times the high gear of the transfer case, 1.04, in the [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/). The ratios of its gearbox are not on the page, so the whole way from engine to wheel cannot be compared |

Our engine pulls more at 1000 rpm than a real one of its strength: probably because its turbocharger does not give full pressure yet (judgement). That makes starting off and climbing slowly
easier than it should be. The curve to compare with belongs to another make, so its shape counts, not its height.

Fuel is worked out by `FuelUse`: work on the pistons = what goes out + the engine's own drag, divided by 45 % and by the energy of diesel (42.7 MJ/kg, 0.835 kg/l). The 45 % is judgement, chosen so that full
load comes out right. Idle was not fitted: it follows from the drag. Low part load is probably too thrifty, because the share is the same everywhere.

## Tyres

| Figure | Published | Limits | Game | | Evidence, source |
|---|---|---|---|---|---|
| `tyre.radius` | 0.59 m | 0.57 to 0.61 | 0.55 | **outside, -3.5 %** | read: size [425/85 R21](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/), which is 0.63 m without load; 3 to 9 % less under load is judgement |
| `tyre.width` | 0.425 m | 10 % | 0.40 | inside | read, the same size |
| `tyre.grip-on-dry-road` | 0.749 of the load | 13 % | 0.85 | **outside, +0.2 %** | read: [truck tyres on dry concrete](https://www.mdpi.com/2076-3417/15/22/12269), a curve through measurements by Segel and Ervin, 1981 |
| `tyre.grip-at-double-load` | 0.883 times | 5 % | 1.000 | **outside, +7.5 %** | read, the same curve: grip goes with load to the power of -0.179 |
| `tyre.cornering-stiffness` | 289 kN/rad | 40 % | 107 | **outside, -38 %** | read: measured on a [315/80 R22.5](https://www.mdpi.com/2227-7390/11/11/2462/htm) at 8.5 bar |
| `tyre.cornering-stiffness-at-double-load` | above 1 | 1.2 to 2.0 times | 1.000 | **outside, -17 %** | judgement on how much. That more load gives more side force is read in the [same paper](https://www.mdpi.com/2227-7390/11/11/2462/htm) |
| `tyre.slip-stiffness` | 8 to 20 loads for a slip of 1 | the same | 5.3 | **outside, -34 %** | judgement |
| `tyre.relaxation-length` | about the wheel's radius, 0.55 m | 50 % | 0.47 | inside | read: a [rule of thumb by Pacejka](https://en.wikipedia.org/wiki/Relaxation_length), at the usual load |

- **Grip:** the paper does not say at which load the 0.749 counts, nor whether it is the peak or sliding. A load twice as large changes it by 13 %; that is the limit.
- **Cornering stiffness:** the paper says "nominal conditions"; compared at 40 kN, which is assumed. It is a road tyre with more than twice our pressure, so part of the
  difference is real. The larger finding is the line after it: our tyre is as stiff under 20 kN as under 40.
- **Stiffness against pressure:** the same road tyre is measured at 1128 N/mm up and down at 8.5 bar, and calculated at 706 at 4.3 bar and 1506 at 12.8. We have nothing
  to compare: our tyre does not give way up and down at all ([A9](plans/tyres.md#a9-tyres-that-bend)).
- **Grip that falls with load** is built and [switched off](plans/tyres.md#a8-grip-that-depends-on-load).
- **Grip against slip:** no curve for a truck tyre was found that could be read. `SlideSpeed` stays judgement; `SlideRatio` only has a [list for cars](#grip-of-the-other-grounds).

## Rolling

| Figure | Published, of the weight | Game | | Evidence, source |
|---|---|---|---|---|
| `rolling.asphalt` | 0.006 to 0.010 | 0.008 | inside | read: [truck tyre on asphalt](https://www.engineeringtoolbox.com/rolling-friction-resistance-d_1303.html) |
| `rolling.gravel` | 0.02 to 0.08 | 0.022 | inside | read, the same: car tyre, 0.02 rolled, 0.04 to 0.08 loose |
| `rolling.earth` | 0.04 to 0.08 | 0.049 | inside | read, the same: car tyre, medium hard soil |
| `rolling.sand` | 0.2 to 0.4 | 0.228 | inside | read, the same: car tyre, loose sand |
| `rolling.mud` | 0.1 to 0.35 | 0.219 | inside | judgement |

Towed at 1.5 m/s with 12.4 t; asphalt and gravel at 3.2 bar, the rest at 2.4.

## Grip of the other grounds

| Figure | Published | Limits | Game | | Evidence, source |
|---|---|---|---|---|---|
| `ground.gravel-grip` | 0.60 of the load | 15 % | 0.65 | inside | excerpt, 30 December 2026: [list for cars](https://hpwizard.com/tire-friction-coefficient.html) |
| `ground.snow-grip` | 0.20, packed | 15 % | 0.20 | inside | excerpt, the same |
| `ground.ice-grip` | 0.10 | 15 % | 0.10 | inside | excerpt, the same |
| `ground.gravel-sliding` | 0.92 of the peak: 0.55 | 15 % | 0.90 | inside | excerpt, the same |
| `ground.wet-earth-sliding` | 0.73 to 0.91: 0.40 to 0.50 of 0.55 | the same | 0.82 | inside | excerpt, the same |
| `ground.snow-sliding` | 0.75: 0.15 | 15 % | 0.75 | inside | excerpt, the same |
| `ground.ice-sliding` | 0.70: 0.07 | 15 % | 0.70 | inside | excerpt, the same |

**These prove little.** The page is about cars, calls some of its own values educated guesses, and the values of the game were chosen from it. They only show when somebody moves them. The page itself could not
be opened, on neither day.

## Soil

Values for Bekker's formula: pressure = (kc / width + kphi) x depth^n. Units kN and m.

| Soil | kc | kphi | n | Cohesion, kPa | Friction angle | Source, all read |
|---|---|---|---|---|---|---|
| Dry sand | 0.99 | 1520 | 1.10 | - | - | [table B2](https://ar5iv.labs.arxiv.org/html/2506.22579) of a paper on wheel loaders |
| LETE sand | 102 | 5300 | 0.79 | 1.3 | 31.1 | the same; the last two from the [Chrono project](https://mail-archive.com/projectchrono@googlegroups.com/msg01991.html) |
| Sand | 1.0 | 1529 | 1.08 | 0.2 | 27.0 | [paper on estimating soil](https://ar5iv.arxiv.org/html/1908.00130), table II |
| Sandy loam | 11.9 | 674 | 0.81 | - | - | [table B2](https://ar5iv.labs.arxiv.org/html/2506.22579) |
| Sandy loam | 5.3 | 1515 | 0.7 | 1.7 | 29.0 | [paper on estimating soil](https://ar5iv.arxiv.org/html/1908.00130), table VI |
| Clay | 13.2 | 692 | 0.5 | 4.14 | 13.0 | the same |
| Lean clay, WES 32 | 1.52 | 119 | 0.15 | - | - | [table B2](https://ar5iv.labs.arxiv.org/html/2506.22579) |
| Heavy clay, WES 40 | 1.84 | 103 | 0.11 | - | - | the same |
| Soft snow | 6.16 | 149 | 1.53 | - | - | the same |

These papers quote older measurements; those were not read. The two sandy loams differ by more than two times, which is how far soils of one name lie apart.

| Figure | From the values above | Limits | Game | | Evidence, source |
|---|---|---|---|---|---|
| `soil.sand-grip` | 0.51 to 0.62 | the same | 0.55 | inside | read: sand and LETE sand |
| `soil.wet-earth-grip` | 0.57 | 15 % | 0.55 | inside | read: sandy loam |
| `soil.mud-grip` | 0.27 | 30 % | 0.50 | **outside, +43 %** | read: clay |
| `soil.sand-sinking` | 0.156 m | a third | 0.170 | inside | read: dry sand |
| `soil.wet-earth-sinking` | 0.074 to 0.176 m | a third | 0.039 | **outside, -21 %** | read: both sandy loams |
| `soil.mud-sinking` | 0.355 m | a third | 0.183 | **outside, -23 %** | read: lean clay |
| `soil.deep-mud-sinking` | 0.437 m | a third | 0.392 | inside | read: heavy clay |

- **Grip** of soil is tan(friction angle) + cohesion / pressure on the ground, with 100 kPa taken for the pressure (judgement).
- **Sinking** is Bekker's formula added up under a stiff wheel of our size with 20.3 kN on it. A real tyre flattens and sinks less.
- **Wet earth** hardly gives way in the game: half as deep as the firmer of the two loams at the most. No change without the owner; [measured soils](plans/soil-pressure.md) are on trial.
- **Which soil is our mud** is judgement: mud has no published name. Lugs that reach firm ground under the mud grip better than the clay alone, so 0.27 is the low end.
- **Snow:** ours is packed, the published one is soft and deep. Not compared. Kept here for [A14 and A15](roadmap.md#a-simulation-engine).

## The whole truck

| Figure | Published | Limits | Game | | Evidence, source |
|---|---|---|---|---|---|
| `truck.kerb-mass` | 7370 to 9800 kg | the same | 9500 | inside | read: [Ural-M chassis](https://uralaz.ru/en/models/ural-m/ural-m-chassis/) and flatbed |
| `truck.heaviest-loaded` | at most 14,975 kg | up to 14,975 | 14,100 | inside | read: the lighter [Ural-4320](https://en.wikipedia.org/wiki/Ural-4320); Ural-M 20,080. Ours with the stone, the heaviest job |
| `truck.towed` | at most 11,500 kg | up to 11,500 | 9130 | inside | read: [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/). Ours is the trailer on trial, full |
| `truck.wheelbase` | 3.45 to 4.83 m | the same | 4.0 | inside | read: [Ural-M chassis](https://uralaz.ru/en/models/ural-m/ural-m-chassis/), front to middle axle |
| `truck.top-speed` | 75 to 85 km/h | the same | 82 | inside | read: 75 and 82 in the [Ural-4320](https://en.wikipedia.org/wiki/Ural-4320), 85 in the Ural-M |
| `truck.stop-from-50-mph` | at most 65.8 m | 25.0 to 65.8 | 40.2 | inside | read: [US rule 121](https://www.law.cornell.edu/cfr/text/49/571.121), loaded single truck, 216 feet |
| `truck.steepest-climb` | at least 60 % | from 60 | 81 | inside | read: [M1083](https://man.fas.org/dod-101/sys/land/m1083.htm), 6x6 with 4.5 t; the [MTVR](https://handwiki.org/wiki/Engineering:Medium_Tactical_Vehicle_Replacement) has 60 % too |
| `truck.parking-brake` | at least 20 % | from 20 | 45 | inside | read: [US rule 121](https://www.law.cornell.edu/cfr/text/49/571.121), up and down, loaded |
| `truck.turning-radius` | 11.4 m | 15 % | 10.2 | inside | excerpt: [Ural-4320](https://deagel.com/armies/ural-4320/a002606), wheel not stated |
| `truck.fuel-at-60` | 24 to 34 l for 100 km | the same | 26 | inside | excerpt, 1 January 2027: about 28 at 60 km/h for the [Ural-4320](https://military-review.com/12527369-ural-as-a-brand); other pages say 24 and 30 to 34, without load or speed |
| `truck.fuel-in-service` | 35.8 l for 100 km | 15 % | 36 | inside | read, 1 January 2027: [Russian norm](https://meganorm.ru/mega_doc/norm/vremennye-normy/0/lineynye_normy_raskhoda_topliva_dlya_avtomobilnogo.html) for the Ural-4320, 32 l and 1.3 for each tonne of load |
| `truck.tipping` | 0.40 to 0.70 g | the same | 0.727 | **outside, +3.8 %** | read: [0.5 g half loaded, 0.7 g light](https://www.mdpi.com/2076-3417/15/22/12269), road trucks; 40 % side slope for the loaded [MTVR](https://handwiki.org/wiki/Engineering:Medium_Tactical_Vehicle_Replacement) |
| `truck.tipping-empty` | 0.70 g | 0.60 to 0.80 | 0.850 | **outside, +6.2 %** | read: [road trucks, light](https://www.mdpi.com/2076-3417/15/22/12269); how far off it may be is judgement |

- **Fuel** (`truck.fuel-at-60` steady, `truck.fuel-in-service` up to 60 km/h with a stop each kilometre, both 12.4 t on asphalt) shows the size only: one stop every 500 m gives 49 l, one every 5 km 28. How often it stops is judgement, the norm covers a truck in service
  without saying how it is driven, and no measurement of such a truck was found that could be read. [More](plans/engine-stall.md#consumption).
- **Stopping:** a rule says what a truck must reach, not what it does. The low limit is what grip of 1.02, that of the test road, allows at best.
- **Climbing and stopping** are worked out with the load moving between the axles, but without the swing of the springs. On asphalt.
- **Turning** is worked out from the steering angle alone; the driven circle in Unity is 10.8 m.
- **Tipping** is worked out with the body leaning and pitching on its springs, each wheel for itself ([figures for every cargo](results/2026-12-31-computer-weight-and-tipping.md)); the tilt table in Unity gives 0.74 g loaded and 0.85 empty.

Further checks against published figures, older than this list, are in `Program.RealWorld` and in [game.md](game.md#compared-with-real-trucks). Their source for grip on
gravel, snow and ice could not be opened again; what a search shows of it is [compared above](#grip-of-the-other-grounds).

## Every value of the truck: compared or judged

Each value of `Heavy6x6.asset` and `Grounds.asset`, checked by a test: a new one without a line here fails. "Through" means that the value itself has no source, but a result it decides is compared above.

| Compared with a published figure | By |
|---|---|
| `KerbMass`, `Tyre.Radius`, `Tyre.Width`, `Tyre.RelaxationLength` | Figures of the same name |
| `Axles.Z` | `truck.wheelbase` for the first two axles. The third is judgement |
| `Powertrain.TorqueCurve`, `Powertrain.MaxRpm` | `engine.*`; the shape only by excerpts |
| `Powertrain.LowRange`, `Powertrain.FinalDrive` | `drive.*` |
| `Ground.Grip` | Asphalt, sand, wet earth and mud read; gravel, snow, ice by an excerpt. **Rock, grass, dry earth, deep mud: judgement** |
| `Ground.SlideRatio` | Gravel, wet earth, snow, ice by an excerpt about cars. **The rest: judgement** |
| `Ground.RollingResistance` | Asphalt, gravel, earth, sand read. **Rock, wet earth, grass, mud, snow, ice: judgement** |
| `Ground.SinkDepth` | Sand, wet earth, mud, deep mud through Bekker's formula. **Grass and snow: judgement** |

| Judged, but compared through a result | Which |
|---|---|
| `DesignMass` | It is our truck with the logs, no figure of a real one; `truck.heaviest-loaded` |
| `CentreOfMass`, `Axles.TrackWidth`, `Bed.Load` | `truck.tipping`, `truck.tipping-empty`: both say that ours is too hard to tip |
| `RollAssist` | The same. It is a help for the player and exists in no truck |
| `DragArea`, `Powertrain.Gears`, `Powertrain.Efficiency` | `truck.top-speed`, `truck.steepest-climb`. Several mistakes could cancel out there |
| `Steering.LowSpeedAngle`, `Axles.Steer` | `truck.turning-radius` |
| `Tyre.Stiffness` | `tyre.cornering-stiffness`, `tyre.slip-stiffness` |
| `Tyre.SinkResistance` | `rolling.sand`; mud is judgement |
| `Powertrain.IdleRpm`, `Powertrain.DragAtZero`, `Powertrain.DragAtMax` | `engine.fuel-at-idle`, `engine.drag-at-1000` |
| `Powertrain.BrakeTorque`, `Powertrain.HandbrakeTorque`, `Axles.Drive.Handbrake` | `truck.stop-from-50-mph`, `truck.parking-brake` |

| Judgement alone | Which |
|---|---|
| Body | `Axles.MountHeight`, `Boxes.Centre`, `Boxes.Size`, `Bed.LogMass`, `Axles.Drive.AlwaysDriven` |
| Steering | `Steering.HighSpeedAngle`, `Steering.HighSpeed`, `Steering.Rate` |
| Tyres | `Tyre.Pressure`, `Tyre.Inertia`, `Tyre.Damping`, `Tyre.SlideSpeed`, `Tyre.RutRelief`, `Tyre.DigRate` |
| Engine and clutch | `Powertrain.EngineInertia`, `Powertrain.ClutchTorque`, `Powertrain.ClutchStartRpm`, `Powertrain.ClutchFullRpm` |
| Gearbox | `Powertrain.ReverseGear`, `Powertrain.ShiftTime`, `Powertrain.ShiftCooldown`, `Powertrain.UpshiftRpm`, `Powertrain.DownshiftRpm` |
| How it is worked out or driven, no property of a truck | `Powertrain.Substeps`, `Powertrain.AutoHold` |
| Winch, all of it | `Winch.Motor.MaxPull`, `Winch.Motor.MaxHold`, `Winch.Motor.LineSpeed`, `Winch.Motor.SlackSpeed`, `Winch.Motor.LetOutSpeed`, `Winch.Motor.MaxLength`, `Winch.Motor.MinLength`, `Winch.Motor.Stiffness`, `Winch.Motor.Damping`, `Winch.Fairlead`, `Winch.DrumTop`, `Winch.MaxAngle` |

The springs are no part of the truck's values but [ready-made settings](game.md#compared-with-real-trucks); they are compared with the European drop test, at most 2.0 Hz and at least 20 % damping.
**Still open for A1:** the winch, tyre damping and inertia, the clutch, the ratios of a gearbox, and everything about rock and grass.

## Where better data is

Found, but only as a file to download, behind a payment, or refused to a program. Worth reading by a person before A6, A8 or A9 is switched on:

- University of Michigan, truck tyre [braking and cornering measurements](https://deepblue.lib.umich.edu/bitstream/handle/2027.42/867/79336.0001.001.pdf;sequence=2), and the "Factbook" of heavy truck parts, DOT HS 807 125
- US Department of Transportation, [48 formulas for the grip of six truck tyres](https://rosap.ntl.bts.gov/view/dot/68266) against load, speed and road
- University of Pretoria, [large off-road tyres](https://repository.up.ac.za/bitstreams/f083a6c7-7e70-4adb-97fa-270d6b3a70fb/download) of the kind our truck has: the best match for stiffness and relaxation length. Used since 1 January 2027 for the [tyres that bend](plans/bending-tyres.md#what-the-same-tyre-says-about-the-rest); it also says that our cornering stiffness is less than half of theirs
- Segel and Ervin, Vehicle System Dynamics 10, 1981: the measurements behind the grip curve above
- J. Y. Wong, Theory of Ground Vehicles: soil values with moisture
