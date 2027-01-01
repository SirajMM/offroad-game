# Trailers: the first part of A12

**30 December 2026,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). **On trial and switched off.** A line in the
settings of development builds puts one beside the start. Switched off, the truck drives to the same bit as before (test `vehicle`, `d65aef70`).

## What is built

- A trailer is a body of its own, with weight, springs, brakes and four wheels on the truck's tyre model. `Core/Trailer.cs` holds its description
  and its wheels, `Runtime/Towing` the body and a stand-in look made of plain shapes.
- Truck and trailer push each other only through the hook. The ring turns freely sideways, 62 degrees up and down and 105 degrees round the drawbar;
  sideways the two bodies end it by touching.
- Hooking up closes the last half metre at 0.2 m/s, so nothing jumps. While it stands alone it rests on a [small wheel](#the-small-wheel) under the drawbar, with its brakes on.
- Its brakes follow the pedal and the hand brake of the truck, 0.3 s late.
- A rocker on each side shares the load between its two axles. Without it a small tilt would move much of the load on the hitch. **It has an end,** since 31 December 2026: a wheel goes 31 mm further down, or up, than
  its spring alone lets it, then the rocker lies against its stop, and the hanging wheel carries only what its own spring still gives. The rocker is 14.5 inches between the ends of the springs, as published for
  a [cast one](https://mpparts.com/part/trailmobile-700360-equalizer-reyco-aftermarket-replacement-700360) for axles 42 to 49 inches apart; that is an **excerpt**, the page itself was refused. That it turns 20
  degrees each way is **judgement**: no published angle was found. A wheel hangs in the middle of its spring, so it goes half as far as the end: 0.184 m x sin 20° / 2.
- A trailer wheel in the air keeps the depth of the hollow below it for as long as it stands over it, and forgets it as it moves on.

## One code for wheel and ground

`Runtime/WheelContact.cs` finds the ground under a wheel, works out the bar between two wheels and presses the rut, for truck and trailer alike. Each keeps its own
wheels, springs and forces. The truck drives to the same bit as with its own copy (test `vehicle`, `d65aef70`).

On [tyres that give way and measured soils](trailer-wheels.md), both on trial, the trailer follows the truck. Feeling the ground with those tyres is still written twice.

## The small wheel

Under the drawbar, down while the trailer is not coupled, cranked up by 35 cm once the hook carries the drawbar (since 31 December 2026; before, an invisible leg stood there and dragged). `Runtime/Towing/JockeyWheel` is
the wheel in the physics, `JockeyLook` what is seen of it, a stand-in of plain shapes.

- **It turns to wherever it is pushed,** so it resists the same in every direction, with a share of what presses on it. That is what friction does under a ball: the wheel is a ball without friction of its own whose
  friction is set, in every step, to what rolling takes on the ground below it. Unity's physics does the rest.
- **It does not hold the trailer.** It has no brake. The brakes on the four wheels keep a parked trailer where it is.
- **How hard it rolls:** on hard ground as the list of grounds says for the truck's tyre, times the root of how much smaller it is; in soft ground the depth it sinks to, over its height, on top
  ([both rules](https://en.wikipedia.org/wiki/Rolling_resistance), the second without a source there). That it sinks as deep as the wheels of the truck, and its height of 40 cm, are **judgement**. On gravel that is 4 % of
  what presses on it, in deep mud 92 %; there it slides instead, which takes 60 % (`JockeyWheel.Drags`, **judgement**: Unity's friction for ground without a material). The same on tyres that give way, [since 2 January 2027](../results/2027-01-02-computer-jockey-and-saves.md#the-small-wheel).
- **In mud it does not sink** to be seen: it stands on top, as the leg did.

## In the game

- `Runtime/Towing/TrailerUse.cs` holds the one trailer there is. Within 8 m a third button stands beside WINCH and RECOVER, or key H: HOOK UP, LET GO,
  or UPRIGHT when it lies on its side or its tail. When it cannot be done the game says why: how far to back up, stop first, too far askew.
- **UPRIGHT, and HOOK UP on its tail, set it upright and hook it up** when the ring is then at most 2.5 m from the hook and the truck stands straight in front: the trailer is moved by what is missing, along its own heading, never turned, and the truck stays.
  It then starts 10 cm behind the hook, also when it lay within reach, and is never hooked up while one of its boxes is inside the truck. Before, it was: on its tail the ring is up and back, and upright it comes forward,
  into the truck. The physics threw both apart in one step, the trailer with 0.8 m/s and the truck with 2.4, with 9.6 g on the cargo (**measured**, one run step by step). In another run of the same scene the cargo was
  lost. That loss was not seen again with the steps written down, so it is **assumed** to come from that blow.
  Further away, askew, or with something in its way, it stands where it lay, and the player is told how far to back up. Before 31 December 2026 the ring had to be within 1 m by itself, so it depended on how far the trailer
  had slid. The 2.5 m is **judgement**: after a fall on the steepest climb it lay up to 1.8 m away.
- Two icons of its own: a trailer whose ring holds the truck's, and one the truck drives away from. UPRIGHT uses the one of RECOVER.
- On the hook, and within 8 m of it, the camera looks between truck and trailer from further away, so that both are in the picture (test `interface-trailer`). The player's
  own turning and zoom stay on top of that.
- The ring has to be within 1 m of the hook. Nobody needs to get out; that is a decision about the game, not about the coupling.
- While the winch cable is hooked its panel takes the place of the button.
- RECOVER takes the truck off the trailer, and the player is told. So does everything else that puts the truck somewhere else.
- With ruts along the routes switched on, its wheels press the land and roll in what the truck has pressed, by the same code (`WheelOnGround`).
- It is kept in the [progress](../save-system.md), in the same file as the truck: place, load, wheels, and coupled or not. So the two are always of one moment, also when saving is cut off.
  A coupled one is kept as it stands to the truck. The truck is set down with the pull of the trailer, so neither jumps. One that makes no sense, or none, as in older progress, puts
  the trailer beside the start; the rest of the progress counts. While the setting is off it is kept as it was.
- Loaded and alone on a slope of 15 degrees, nose up, it tips back onto its tail: its weight is then behind its axles (worked out: from 12 degrees on with the full load, 13 with logs or rock samples). A real one
  needs a support there. LET GO is refused from 2 degrees before that on, and says why; one press brings a fallen one [back onto the hook](trailer-delivery.md#letting-it-go).
- Rolling through sand it trembled from side to side with every step. [Found and cured](../results/2026-12-30-computer-trailer-trembling.md): its wheels sank by a load that answered one step late.

## Where the values come from

| Value | Figure | Source |
|---|---|---|
| Empty weight, load | 4,594 kg, 4,536 kg | Published for the M1095, a cargo trailer behind a 6x6 of this class ([data sheet](https://generalstaff.org/CDA/Veh/FMTV/FMTV_M1095.pdf)). [Another list](https://man.fas.org/dod-101/sys/land/m1095.htm) says 9,200 lb empty, about 4,170 kg |
| Load on the hitch | 7 % of the weight | 750 lb empty and 1,400 lb loaded in a [transport test report](https://apps.dtic.mil/sti/pdfs/ADA386539.pdf); it is not certain which of its two trailers this belongs to |
| Turning of the coupling | 62 and 105 degrees | Published for [one military coupling](https://safholland.com/de/en/products/vorlandi-un96) |
| Tyres, grip, sinking | As under the truck | [Game values](../game.md) |
| Measures, springs, brakes and their delay | | Judged, no source |

Names of real products are named here as sources only. The trailer copies no design.

## Measured in Unity

Test `trailer`, 30 December 2026, on a computer. All its checks pass; the ones with a figure to compare:

| | Measured | Worked out |
|---|---|---|
| Load on the hitch, empty and loaded | 3,036 and 6,240 N | 3,278 and 6,514 N |
| Pull while the truck speeds up | 8,471 N | 8,435 N, from weight, acceleration and rolling resistance |
| Circle of the trailer's axles, hook on 13.38 m | 12.61 m, both ways round | 12.64 m |
| Folded as far as it goes | 93 degrees | 93, where the drawbar meets the corner of the frame |
| Stops from 40 km/h, loaded | 11.2 m, folded 0.0 degrees | 9 to 18 m by published grip |

It climbs the 15 degree hill with the full load and is held there, moving 1 mm in 8 s. All four routes were [driven since](trailer-delivery.md#where-there-is-room), with mud and rock; a phone is not tried.

## What is missing before it can be offered

- Jobs with a trailer: [on trial](trailer-delivery.md), as a choice of its own in the settings.
- How the two icons look and where the button stands need the owner's yes.
- A way to get it back from a place no truck reaches. Where it stands, both maps show ([on trial](trailer-delivery.md#finding-it-and-the-way)).
- The old interface has only the key.
- A model that looks like a trailer, with its lights, cable and hoses.
- The cost on a phone: four more wheels, measured there.
- Measured soils and the new tyres: [on trial](trailer-wheels.md), the trailer follows the truck. Run in Unity, not on a phone.
