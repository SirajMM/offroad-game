# The game: controls, routes, jobs and real-world figures

## Controls

| Key | Action |
|---|---|
| W / S | Drive; brake, then reverse |
| A / D | Steer |
| Space | Handbrake |
| F / G | All-wheel drive / diff lock |
| Q | Gear mode: Auto, Low, High, Neutral |
| R | Put the truck back on its wheels |
| E | Hook the winch to the best thing in reach, or unhook |
| X / Z | Reel in / let out |
| T | Truck setup: springs, wheel travel, damping, anti-roll bar, tyre pressure, logs on board |
| J | List of delivery jobs |
| L | Load or unload, standing still at the right place |
| M | Map with the routes and places |
| Right mouse, scroll | Look around, zoom |

Phones get on-screen buttons. Straight ahead is mud, then deep mud; hills of 15, 25 and 35 degrees are on
the right; logs, rocks and bumps are on the left. The routes start at the edges of the field, behind coloured signs.

Ruts change the driving: a wheel in an existing rut meets less mud, and a spinning wheel digs its own hole.

## Routes

| Route | Length | Width | Steepest | Ground |
|---|---|---|---|---|
| Forest Track | 366 m | 4.0 m | 14 % | wet earth, two mud holes |
| Rock Canyon | 316 m | 4.2 m | 14 % | rock and boulders between walls |
| Ridge Ledge | 744 m | 3.2 m | 17 %, 8 % in the snow | gravel, 96 m of snow, a drop at one side |
| Sand Pit Climb | 320 m | 4.4 m | 30 % | loose sand |

The truck is 2.5 m wide. `Land` holds the hills and routes; change the points there to move a road.

## Delivery jobs

Eight jobs between five places: the depot on the field and one stop on each route. Take a job (**J**), follow the
dots on the map, stop at the place and press **L**. A job pays for its length, weight and how fragile the cargo is,
with a bonus for being on time. Broken cargo pays less. Each time the truck is put back on its wheels with cargo
costs a tenth of the pay, and a truck on its side loses the load. Everything is saved,
also a job in progress: after closing the game, the truck stands where it stood, with its cargo and its damage.

Cargo is taken as lashed for 0.8 g towards the front and 0.5 g to the sides and rear, the values cargo-securing
guidelines quote for EN 12195-1 (not checked in the standard itself). Below that nothing happens to it; how fast it
breaks beyond that is set by judgement, as are the limits for hard bumps, in `CargoState`. Jobs, places and
cargo are [lists in assets](architecture.md#content); pay and time are worked out from them by `Jobs` (`Core/Delivery.cs`).

## Compared with real trucks

Checked against published figures, not against a real truck. The truck is like a Ural-4320 / Ural-M:
9.5 t empty, 12.4 t with the logs.

| | Game | Published |
|---|---|---|
| Top speed, loaded | 82 km/h | 75-85 km/h ([Ural-4320](https://en.wikipedia.org/wiki/Ural-4320), [Ural-M](https://uralaz.ru/en/models/ural-m/ural-m-onboard-cabover/)) |
| Climbs, loaded | 60 % | [60 %](https://deagel.com/armies/ural-4320/a002606) |
| Turning radius | 10.8 m, outer front wheel | [11.4 m](https://deagel.com/armies/ural-4320/a002606), wheel not stated |
| Parking brake holds | 18 % | [18 %, UN R13](https://eur-lex.europa.eu/eli/reg/2016/194/oj) |
| Springs, 80 mm drop test | 1.21-1.70 Hz | [2.0 Hz at most](https://www.legislation.gov.uk/eudr/1996/53/annex/II/data.pdf) |
| Stops from 50 km/h on gravel | 17.8 m | 14-22 m, from the grip below |
| Peak grip: asphalt, gravel, wet earth, snow, ice | 0.85, 0.65, 0.55, 0.20, 0.10 | [0.8-0.9, 0.6, 0.55, 0.20, 0.10](https://hpwizard.com/tire-friction-coefficient.html) |
| Rolling resistance: asphalt, gravel | 0.008, 0.022 | [0.006-0.01, 0.02](https://engineeringtoolbox.com/rolling-friction-resistance-d_1303.html) |
| Tips over sideways | 36 degrees loaded, 40 empty | none found for this truck; [fully loaded highway trucks tip much earlier](https://comt.ca/english/programs/trucking/Stability/UMTRI%20Rollover%20of%20Heavy%20Commercial%20Vehicles%201999.pdf) |

The single values behind these figures (engine curve, gears, clutch, tyre stiffness, balance, winch) are set by judgement so that
the truck reaches them. They are in `Assets/Offroad/Vehicles/Heavy6x6.asset`; their units are written in `Core/Vehicle.cs` and the
classes it names.

There was no published figure for mud ruts, tyre pressure in mud, or the winch cable; those are set by judgement.
