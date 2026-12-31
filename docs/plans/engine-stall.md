# Engine stall and fuel tank: first piece of A10

**On trial, switched off.** 31 December 2026, fuel that weighs 1 January 2027, for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). Development builds have it in the settings. Without it the truck drives as before, to the last bit.

## Stalling

**Today** the clutch opens by itself below 760 turns a minute, above the 700 the engine idles at. So the engine never gets below idle: in fifth gear on a steep hill the clutch slips for as long as the player likes.

**On trial:** Settings, TRUCK, Gears, CAN STALL. It counts only in a gear the driver holds, not with the truck's own gears, in low range, high range or reverse.

1. The clutch closes as it always did, until it can carry all that keeps engine and gearbox in step.
2. Once closed it stays closed as long as the pedal is pressed. A truck that gets too slow for its gear now drags the engine down with it.
3. **It does not slip for ever.** After three seconds of slipping the driver lets it in within one more, whatever comes of it: in a gear low enough the truck goes, in one too high the engine dies.
4. Below half of its idle speed the engine stops. It gives nothing and burns nothing; the brake holds the truck.
5. Pedal let go, a lower gear, pedal pressed again: the starter turns for one second, then the truck starts off.

The clutch opens as before when the pedal is let go, to brake, and to change gear. So stopping never stalls it, nor does starting off on the flat, but in top gear with a load.

| | Where from |
|---|---|
| Why it stalls: the load takes more than the engine can give in this gear | Worked out by the simulation from the torque curve, the gears, weight and slope. Nothing decides it by a rule |
| Below which speed it no longer runs, half of idle | Judgement; no source was found that could be read |
| How long the clutch slips, 3 s, and how fast it is let in then, 1 s | Judgement. Searched on 31 December; sources describe the slipping of truck clutches, none that could be read says how long a driver does it |
| Starter: 1 s, turning it at 30 % of idle | Judgement |
| The brake holds the truck meanwhile | A help for the player, as on a stopped truck today |

**Checked without Unity** (`StallTests`), loaded truck, 12.4 t, on gravel. The least slope on which each gear dies, against the strongest pull of the engine worked out by hand:

| Gear | Dies from | Worked out |
|---|---|---|
| 2 | 32.6 % | 32.7 % |
| 3 | 17.8 % | 17.8 % |
| 4 | 9.7 % | 9.5 % |
| 5 | 5.6 % | 5.4 % |

**Starting off from standing,** loaded truck, 12.4 t, on gravel, pedal down (`StallTests`). Until 31 December 2026 every gear that did not go slipped its clutch for as long as the pedal was pressed:

| Slope | Goes in gear | Dies in gear |
|---|---|---|
| Flat | 1 to 4 | 5, after 4.0 s |
| 5 and 10 % | 1 to 3 | 4 and 5, after 4.0 s |
| 20 % | 1 and 2 | 3 after 4.0 s, 4 after 4.8, 5 after 5.3 |
| 30 % | 1 | 2 after 4.0 s, 3 after 5.3, 4 after 6.3, 5 after 6.8 |

Where it takes longer than 4 s the truck rolls back and is braked in between; that time does not count. In first gear a light foot does not stall it either, up to 20 %.

**Checked in Unity** (test `trials`): with 3.2 t the second gear dies 5.8 m up the hill of 25 degrees, the player is told, the truck stands, and in first gear it starts and climbs on. Without the trial nothing
stalls there. The tank adds up what the engine burns. With everything off the scripted drive ends with `d65aef70`, as before.
Starting off from standing on the test field's first hill in third: the engine stalls after 7.3 s, having rolled back 3.3 m with the brake catching it in between (test `trials`, 31 December 2026).

First gear, low range and the truck's own gears climb 20 % without stalling. With the truck's own gears 6,000 steps with changing pedals are the same to the bit with the trial on and off.

**Known to be simplified:** the clutch neither gets hot nor wears, and three seconds count for every driver and every hill. The truck does not shake before the engine dies; it is only heard shaking. A loaded truck at rest on a hill does not roll while the starter runs.

## Fuel tank

**On trial:** Settings, LOADS, Fuel tank: OFF, COUNTS or WEIGHS. Both add up what `FuelUse` reads from the engine ([source](../reference-data.md#engine-and-drivetrain)).

- **300 l,** the first of the two tanks of a truck like ours ([Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/): 300 and 210 l).
- **COUNTS** only counts and shows, as before. An empty tank stops nothing and the truck gets no lighter.
- **WEIGHS** is the [next section](#fuel-that-weighs). Nobody can fill either.
- **Shown** as a line under that setting, "287.4 of 300 l left". That is a **stand-in**: a gauge in the cab or on the driving display belongs to the interface.
- **Saved** as `FuelUsed` of the vehicle, litres burned since it was full, in steps of 0.1 l. Files from before have none, which means full. The version of the file stays. While the setting is off the figure is kept as it was.
- Compared with published figures since 1 January 2027: [consumption](#consumption).

### Fuel that weighs

Since 1 January 2027, `TruckController.Fuel`.

1. **The weight of the truck counts with a full tank.** What is burned is taken off, 0.835 kg for each litre, at the place of the tank: 0.85 m to the right, between the first two axles. So a full tank is today's truck to the bit,
   and an empty one is 250 kg lighter.
2. **An empty tank stops the engine by the way of a stall.** It gives and burns nothing, so its own drag turns it down, or the truck turns it through the clutch until it is slow. Below half of its idle speed it stands. The starter turns it for a second as after
   every stall, but it does not catch. This holds in every gear and also where engines do not stall.
3. **Nothing brings it back but the setting,** and the player is told so. RECOVER and a restart do not. Where fuel is had is [for the owner](open-decisions.md#80-out-of-fuel).

**Why a choice of its own and not a part of COUNTS:** whoever has COUNTS on today would find a lighter truck, and a saved game with 300 l burned would find a dead one that nobody can fill. COUNTS also drives the same to the bit as no tank at all; WEIGHS cannot.

| Weight on each wheel, kN, left and right, worked out by hand | First axle | Second | Third | Tips to the right at |
|---|---|---|---|---|
| Empty truck, full tank, as today | 21.3 and 21.3 | 13.9 and 13.9 | 11.4 and 11.4 | 40.3 degrees |
| Empty truck, empty tank | 21.2 and 20.5 | 13.8 and 13.1 | 11.4 and 10.7 | 40.9 |
| With its logs, full tank | 21.5 and 21.5 | 19.9 and 19.9 | 19.4 and 19.4 | 36.0 |
| With its logs, empty tank | 21.4 and 20.6 | 19.9 and 19.2 | 19.4 and 18.7 | 36.3 |

So the weight of the fuel is **a small thing**: 2.6 % of the empty truck, up to 6 % on one wheel, 0.6 degrees until it tips, and all of that only after some 1,000 km. Running dry is what a player would notice.

**In the game** (part `fuel`, 1 January 2027): each wheel carries what was worked out by hand, at most 0.3 % off, empty and loaded, with 0, 125 and 250 kg of fuel gone. From 30 km/h an empty tank stops the truck after 16 s and 79 m; on the hill it stands
and stays. After a restart it weighs the same to the bit (`save-fuel`). The scripted drive with a tank that is filled before each step is today's to the bit (`fuelled-vehicle`).

**Out of fuel, worked out without Unity** (`FuelTests`): standing or in neutral the engine stands after 1.3 s. From 54 km/h with the pedal down on gravel the truck rolls 186 m, held back by the engine through the gears as with the pedal up (189 m); in neutral 473 m, by hand 454. Up 20 %
the engine stands after 3 s and the brake holds the truck.

| | Where from |
|---|---|
| 0.835 kg a litre | read: 0.820 to 0.845 in the [European standard](https://en.wikipedia.org/wiki/Diesel_fuel) |
| Place of the tank | from the new truck model, the only one with room for 300 l; the old one draws 220 |
| The weight of the truck counts with a full tank | **judgement.** For our 9,500 kg the maker does not say it. An excerpt of the [European rule on weights](https://www.legislation.gov.uk/eur/2012/1230/article/2) counts a tank at least 90 % full; the [M1083](https://man.fas.org/dod-101/sys/land/m1083.htm) is given without fuel (read) |
| The starter turns it in vain, a second for each try | as after a [stall](#stalling), judgement |

**Known to be simplified:** what is left lies still in the middle of the tank; it does not slosh, and it does not lie at the bottom, which would lower the middle of the truck by about 2 mm (worked out). A tank on its side or roof goes on feeding. The winch pulls without the engine, as it does after a stall. No air
in the pipes after running dry, no second tank.

### Consumption

Compared with the [reference list](../reference-data.md#the-whole-truck); nothing was tuned.

| 12.4 t on asphalt | Game | Published |
|---|---|---|
| Steady 60 km/h | 26 l for 100 km | 24 to 34, excerpts, most without load or speed |
| Up to 60 km/h, a stop each kilometre | 38 | 35.8: [Russian norm](https://meganorm.ru/mega_doc/norm/vremennye-normy/0/lineynye_normy_raskhoda_topliva_dlya_avtomobilnogo.html) for the Ural-4320, 32 l and 1.3 for each tonne of load, read |
| The same with a stop every 500 m, 2 km, 5 km | 49, 31, 28 | |

- **It proves the size, not more:** how often it stops is our choice, and it moves the figure from 28 to 49 l. The norm is what a firm may count for a truck in service.
- **At 40 km/h the truck burns more than at 50,** 29 against 23 l: the gearbox changes up by speed alone, so the fourth gear stays in at 1,870 rpm where a driver with a light foot would take the fifth. Not changed; it is the feel of the gearbox.
- An American truck of that kind goes [483 km with 204 l](https://trucks5ton.tpub.com/TM-9-2320-392-10-1/TM-9-2320-392-10-10051.htm) at 40 km/h on average with its heaviest load, 42 l for 100 km (read). That is what its handbook promises, not what was measured.

## For the owner to decide

1. Whether stalling belongs in the game, and for whom: always with gears by hand, or as a choice of its own as now.
2. Whether the engine starts by the pedal, as now, or by a button.
3. What an empty tank does, where fuel is had and what it costs, and whether its weight counts: [question 80](open-decisions.md#80-out-of-fuel).

**Not tried on a phone.** [How it sounds](sound-and-environment.md#the-engine-that-stalls) when the engine dies is worked out and measured, but nobody has listened yet.
