# A calmer driving display

**31 December 2026,** workstream B, for B5. **On trial and switched off.** The display of today stays beside it, unchanged; which one the game shall have is for the owner to say. The look agreed on 29 December, its colours, letters
and shapes, is the same in both. No thumb has tried it on a phone.

Settings, READING, "Driving display": TODAY or CALM. Development builds only.

## What was seen in today's display

From pictures of the game, not from the code: `interface-moments` stops ten moments of a delivery and takes each on a phone (2316 x 1080) and a tablet (2048 x 1536).

The names below are those of today's display, such as `moment-road-today-2316x1080`; the same moment with the calm one is called `-calm-`. The part fails when a picture for the cab is not taken from there.

| | What | Where it is seen | Kind |
|---|---|---|---|
| 1 | AWD, LOCK and PARK stand in the strip and again as lit buttons, AUTO under the gear and again on its button | `moment-road`, `moment-mud`, all of them | Twice |
| 2 | How far it is stands on the job card and again on the sign over the road, with the name of the place both times | `moment-road`, `moment-standing-buttons` | Twice, and it lies before the road |
| 3 | In the cab speed, turns and gear are on the dials, and which drive, lock and brake are on is on the dash and on the small screen beside it. The strip says all of it again and lies over the steering wheel | `moment-road-cab`, `moment-mud-cab`, `moment-winch-cab` | Twice, hides the cab |
| 4 | Six wheels with six numbers, also on firm ground, where they say 2 to 4 cm and nobody needs them | `moment-road`, `moment-standing-wheel` | Always there |
| 5 | WINCH and RECOVER at any speed, though both are used standing | `moment-road` | Always there |
| 6 | The job's name in capitals, the largest words of the card, the whole way long | all of them | Always there |
| 7 | On a phone the left side is a pile: card, wheels, two buttons, steering, from the upper edge to the lower one | `moment-mud`, 2316 x 1080 | Crowded |
| 8 | The strip reaches up to the rear wheels of the truck, and it is wide because of 1 | `moment-mud`, `moment-road` | Hides the truck |
| 9 | The sign over the road can stand right beside the switches and looks like one more button | `moment-mud` | Crowded |
| 10 | In the cab the sign over the road lies over the small screen on the dash | `moment-road-cab`, 2316 x 1080 | Hides the cab |
| 11 | With the winch hooked the pile on the left has no gap left: card, wheels, winch, steering | `moment-winch`, 2316 x 1080 | Crowded |
| 12 | With a trailer a third button, LET GO, stands there at 25 km/h | `moment-trailer` | Always there |
| 13 | Damage, on trial, is told once for five seconds and then nowhere any more | from the code | Missing |

**Too small to touch: nothing.** Every button has 48 points or more, pedals 88; the test measures it on seven screens.

## The calm display

One rule: **on the way there is what one drives with; standing, there is all one could do.**

| | On the way | Standing, crawling, or on its side |
|---|---|---|
| Steering, pedals, the four switches, pause, map | there | there |
| Words under the switches and pedals | only under what is on | there |
| WINCH, RECOVER, trailer | gone | there |

| Always | |
|---|---|
| Strip | Speed, engine, gear. No lamps: the buttons say what they said. A button is lit, with its word, when it is switched on or the truck has it on by itself, such as the parking brake while the winch holds it. In today's display only the lamp says that. In the cab it goes; it comes back when the head is turned to the side, in miles, with larger letters, or with something broken |
| Wheels | Only while one sinks deeper than 6 cm or spins, and 4 s longer. Where there is room they stand right beside the strip |
| Damage | A sign with how much of the worst part is broken, from 10 % on, as long as it is so. Only while damage is on trial |
| Job card | Without the job's name, which map and pause have. It is a third lower, and takes the finger as far down as ever |
| Sign over the road | Only the pin |
| Winch, hooked | As today |

- **On the way** means faster than 1.5 m/s for 2 s; **standing** slower than 0.5 m/s for half a second. In between nothing changes, so a truck that crawls over rocks keeps what it has. A truck that lies on its side has everything at once.
- With larger letters the words stay: who needs them larger needs them. What is held is never taken away. Things come and go in 0.22 s, or at once with less movement.
- Places, sizes, left hand, moved buttons and the three ways to steer are those of today. Where the places of the buttons are chosen everything is shown.
- All limits are **by judgement**.

**Not cured by it.** The pin can still stand right beside the switches (9, `moment-mud-calm`); it is smaller there and has no words. On a phone with the winch hooked the left side is as full as today (11, `moment-winch-calm`): all of it is needed then. For some
seconds after soft ground the wheels are still shown (`moment-trailer-before-calm`), so that they do not flicker.

**Tyre pressure is not on it,** as it is not on today's: it is changed in the truck setup, standing. **Which differentials are fitted** neither; whether they are locked shows on the button.

## One delivery with it, from the menu to the receipt

`interface-slice-calm` played it through: chosen in the settings, job taken, loaded, on the road, a look from the cab, stuck in the deep hole on the forest track (44 cm, rear axles alone), hooked by two taps, out after 13 s, unhooked, unloaded, receipt.
A test drove, not a person; how it feels in the hand is open.

| What disturbs | Whose it is |
|---|---|
| The strip in the cab, the words on the way, WINCH and RECOVER at speed | Interface: cured in the calm display |
| UNLOAD and LOAD lie over the rear of the truck (`calm-04`, `calm-12`), just when one wants to see how it stands | Interface: in the calm display they now stand in the place of the strip, which says nothing while the truck stands. Today's is as it was |
| Out of the hole the way on the map leads back through it, because that is shorter, and the track has no room to turn round (`calm-11`) | Gameplay: cured, [it asks where the truck looks](../architecture-decisions.md#61-the-way-shown-asks-where-the-truck-looks) |
| The cable cannot be made out from behind, neither loose nor pulling (`calm-09`, `calm-10`). While the truck helps with its own wheels the panel says "Cable loose" | Cured. It was not true: see below. In the calm display a sign stands where it is hooked |
| Late after one recovery, so no bonus. The time for the bonus does not know that somebody got stuck; the test drives slowly, so this is no measure for players | Gameplay, [the owner's](open-decisions.md#72-time-and-pay-of-the-logs) |
| At the depot the shed fills the lower left quarter (`calm-12`) | Camera and world |
| In free driving the truck carries logs already, at the camp the bed is empty and they are loaded again (`calm-03`, `calm-04`) | These are the logs for practice, taken off with the job. Now a line says so; whether they shall be there is [the owner's](open-decisions.md#73-logs-on-the-truck-at-a-new-game) |
| The pin of the goal stands beside the switches and points at nothing: the goal is outside the picture, and its sign was held at the edge | Interface: in the calm display it is shown only where the goal is; the map has it at its edge |
| Once the driver of the test put the truck on its side in the first bend after the camp, and the cargo was lost | [Worked out](bending-tyres.md#did-the-truck-of-the-test-driver-really-tip-over): speed, bend and slope do not tip it there, only leaving the road does. What took it off is not proven; the display had no part in it |

**What the cable really did** (**measured** without Unity, 28 drives with 2.9 t, pedal 0 to full, level to 20 degrees, drum turning). In 16 it pulled, 8 to 44 kN; but the motor answers the pull of the step before, so the pull was there in one step and gone in the next, and a panel that reads single steps says "loose" half of the
time. In the other 12 the truck drove as fast as the drum: no pull, and at most 1.4 cm of loose cable, because the drum takes it up at 3 m/s. So "Cable loose" was wrong in both. The panel now says the mean pull, "Tight, no pull", or "Cable loose" from 10 cm on, as just after hooking.

**Played again on 1 January 2027** with `interface-slice-calm`, on a computer: stuck at the same place, 1.4 t of pull where the panel had said "Cable loose", out after 13 s, 336 m on round the field, receipt 367, late. Today's display gives the same pictures point by point as before, but for the parts that move by themselves.
A person has not driven it yet, and no phone.

## Ways compared

| Way | Judgement |
|---|---|
| **By speed: on the way or standing** | **On trial.** One rule a player learns by itself. A stuck truck stands, so the winch is there exactly then |
| Winch only when something is in reach | Looking for trees costs garbage, and a button that is missing does not say why. Today it says so |
| Everything fades after some seconds without a touch | Usual in video players. Then things are missing while they are needed, and a tap in the picture turns the camera |
| Fewer switches, the rest behind one button | A second tap for the lock in front of a mud hole |
| The player chooses each part | Twelve lines of settings before the first drive |

## In the code

`WhatMatters` decides what matters, from the state of the truck; `Fader` lets pieces come and go; `DrivingDisplay.Soften` joins the two. All three only read. With the option off neither is used.

## Tests

`interface-today`: pictures of today's display alone, to be compared point by point with those of `main`. It was worth it: with strip and wheels on layers of their own the plate of the wheels lay over the lamps on 1920 x 1080, and
nothing else had noticed. `interface-calm` holds that now. **Measured** on the last state, 22 pictures: 14 are the same point for point as those of `main`; the other 8 differ in 13 to 145 points of the small map, and two runs of `main` differ from each other there by up to 10,870. `interface-calm`: off by default; switched on and off again today's display is the same piece by piece; nothing is said twice; AWD, LOCK and PARK are lit when the truck has them on, whoever switched them, and PARK while the winch holds the brake; WINCH and RECOVER are there again after a stop, on its side and stuck with spinning wheels, each time after they were gone; on the way, standing, on its side, in mud, in the cab, damaged; no garbage; every shape of the display with
everything on it, and beside today's nothing that takes a finger is smaller. `interface-moments` takes the pictures of both. `interface-release`: it cannot come into a release.
