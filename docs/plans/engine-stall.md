# Engine stall and fuel tank: first piece of A10

**On trial, switched off.** 31 December 2026, for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). Development builds have it in the settings. Without it the truck drives as before, to the last bit.

## Stalling

**Today** the clutch opens by itself below 760 turns a minute, above the 700 the engine idles at. So the engine never gets below idle: in fifth gear on a steep hill the clutch slips for as long as the player likes.

**On trial:** Settings, TRUCK, Gears, CAN STALL. It counts only in a gear the driver holds, not with the truck's own gears, in low range, high range or reverse.

1. The clutch closes as it always did, while engine and gearbox come to the same speed.
2. Once closed it stays closed as long as the pedal is pressed. A truck that gets too slow for its gear now drags the engine down with it.
3. Below half of its idle speed the engine stops. It gives nothing and burns nothing; the brake holds the truck.
4. Pedal let go, a lower gear, pedal pressed again: the starter turns for one second, then the truck starts off.

The clutch opens as before when the pedal is let go, to brake, and to change gear. So stopping and starting off on the flat never stalls it.

| | Where from |
|---|---|
| Why it stalls: the load takes more than the engine can give in this gear | Worked out by the simulation from the torque curve, the gears, weight and slope. Nothing decides it by a rule |
| Below which speed it no longer runs, half of idle | Judgement; no source was found that could be read |
| Starter: 1 s, turning it at 30 % of idle | Judgement |
| The brake holds the truck meanwhile | A help for the player, as on a stopped truck today |

**Checked without Unity** (`StallTests`), loaded truck, 12.4 t, on gravel. The least slope on which each gear dies, against the strongest pull of the engine worked out by hand:

| Gear | Dies from | Worked out |
|---|---|---|
| 2 | 32.6 % | 32.7 % |
| 3 | 17.8 % | 17.8 % |
| 4 | 9.7 % | 9.5 % |
| 5 | 5.6 % | 5.4 % |

**Checked in Unity** (test `trials`): with 3.2 t the second gear dies 5.8 m up the hill of 25 degrees, the player is told, the truck stands, and in first gear it starts and climbs on. Without the trial nothing
stalls there. The tank adds up what the engine burns. With everything off the scripted drive ends with `d65aef70`, as before.

First gear, low range and the truck's own gears climb 20 % without stalling. With the truck's own gears 6,000 steps with changing pedals are the same to the bit with the trial on and off.

**Known to be simplified:** the clutch is only held once it was closed. Whoever starts off in too high a gear on a hill slips it for as long as they like, as today. The engine does not shake before it dies. A loaded truck at rest on a hill does not roll while the starter runs.

## Fuel tank

**On trial:** Settings, LOADS, Fuel tank. It adds up what `FuelUse` reads from the engine ([source](../reference-data.md)).

- **300 l,** the first of the two tanks of a truck like ours ([Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/): 300 and 210 l).
- **Only counted and shown.** An empty tank stops nothing, the truck gets no lighter, nobody can fill it.
- **Shown** as a line under that setting, "287.4 of 300 l left". That is a **stand-in**: a gauge in the cab or on the driving display belongs to the interface.
- **Saved** as `FuelUsed` of the vehicle, litres burned since it was full, in steps of 0.1 l. Files from before have none, which means full. The version of the file stays. While the setting is off the figure is kept as it was.
- For scale, worked out by the simulation, not compared with a published figure: 28.3 l for 100 km at a steady 60 km/h on asphalt with 12.4 t, about 1,060 km with a tank.

## For the owner to decide

1. Whether stalling belongs in the game, and for whom: always with gears by hand, or as a choice of its own as now.
2. Whether the engine starts by the pedal, as now, or by a button.
3. What an empty tank does, where fuel is bought and what it costs, and whether its weight counts.

**Not tried on a phone.** How it sounds when the engine dies was not listened to.
