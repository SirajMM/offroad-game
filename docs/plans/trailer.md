# Trailers: the first part of A12

**30 December 2026,** for workstream A of the [roadmap](../roadmap.md#a-simulation-engine). **On trial.** Nobody can hook one up in the game: only
the test `trailer` builds one. The truck knows nothing about it, so it drives as before.

## What is built

- A trailer is a body of its own, with weight, springs, brakes and four wheels on the truck's tyre model. `Core/Trailer.cs` holds its description
  and its wheels, `Runtime/Towing` the body and a stand-in look made of plain shapes.
- Truck and trailer push each other only through the hook. The ring turns freely sideways, 62 degrees up and down and 105 degrees round the drawbar;
  sideways the two bodies end it by touching.
- Hooking up closes the last half metre at 0.2 m/s, so nothing jumps. While it stands alone it rests on a leg with its brakes on.
- Its brakes follow the pedal and the hand brake of the truck, 0.3 s late.
- A rocker on each side shares the load between its two axles. Without it a small tilt would move much of the load on the hitch.

## Where the values come from

| Value | Figure | Source |
|---|---|---|
| Empty weight, load | 4,594 kg, 4,536 kg | Published for the M1095, a cargo trailer behind a 6x6 of this class ([data sheet](https://generalstaff.org/CDA/Veh/FMTV/FMTV_M1095.pdf)). [Another list](https://man.fas.org/dod-101/sys/land/m1095.htm) says 9,200 lb empty, about 4,170 kg |
| Load on the hitch | 7 % of the weight | 750 lb empty and 1,400 lb loaded in a [transport test report](https://apps.dtic.mil/sti/pdfs/ADA386539.pdf); it is not certain which of its two trailers this belongs to |
| Turning of the coupling | 62 and 105 degrees | Published for [one military coupling](https://safholland.com/de/en/products/vorlandi-un96) |
| Tyres, grip, sinking | As under the truck | [Game values](../game.md) |
| Measures, springs, brakes and their delay | | Judged, no source |

Names of real products are named here as sources only. The trailer copies no design.

## What is missing before it can be offered

- Choosing, hooking up and unhooking in the game; the interface; jobs with a trailer.
- Saving. A saved truck with a trailer behind it would not come back right.
- Finding the ground under a wheel is written a second time in `TrailerController`. It has to become one piece of code with `TruckController`
  before this leaves the trial, together with the new tyres and axles.
- A model that looks like a trailer, with its lights, cable and hoses.
- The cost on a phone: four more wheels, measured there.
- Loose cargo and a winch cable that bends, the other parts of A12.
