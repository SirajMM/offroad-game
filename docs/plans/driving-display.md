# A calmer driving display

**31 December 2026,** workstream B, for B5. **On trial and switched off.** The display of today stays beside it, unchanged; which one the game shall have is for the owner to say. The look agreed on 29 December, its colours, letters
and shapes, is the same in both. No thumb has tried it on a phone.

Settings, READING, "Driving display": TODAY or CALM. Development builds only.

## What was seen in today's display

From pictures of the game, not from the code: `interface-moments` stops ten moments of a delivery and takes each on a phone (2316 x 1080) and a tablet (2048 x 1536).

**Not looked at yet: the cab, the winch and the trailer.** The first run was cut off after the mud, and its pictures called `-cab` show the truck from outside: the new truck, which has the cab, was off. The part now fails when a picture for the cab is not
taken from there. Nothing below says how the cab looks.

| | What | Where it is seen | Kind |
|---|---|---|---|
| 1 | AWD, LOCK and PARK stand in the strip and again as lit buttons, AUTO under the gear and again on its button | `moment-road`, `moment-mud`, all of them | Twice |
| 2 | How far it is stands on the job card and again on the sign over the road, with the name of the place both times | `moment-road`, `moment-standing-buttons` | Twice, and it lies before the road |
| 3 | *The cab: open* | | |
| 4 | Six wheels with six numbers, also on firm ground, where they say 2 to 4 cm and nobody needs them | `moment-road`, `moment-standing-wheel` | Always there |
| 5 | WINCH and RECOVER at any speed, though both are used standing | `moment-road` | Always there |
| 6 | The job's name in capitals, the largest words of the card, the whole way long | all of them | Always there |
| 7 | On a phone the left side is a pile: card, wheels, two buttons, steering, from the upper edge to the lower one | `moment-mud`, 2316 x 1080 | Crowded |
| 8 | The strip reaches up to the rear wheels of the truck, and it is wide because of 1 | `moment-mud`, `moment-road` | Hides the truck |
| 9 | The sign over the road can stand right beside the switches and looks like one more button | `moment-mud` | Crowded |
| 10 | Damage, on trial, is told once for five seconds and then nowhere any more | from the code | Missing |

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
| Strip | Speed, engine, gear. No lamps: the switch itself is lit. In the cab it goes; it comes back when the head is turned to the side, in miles, with larger letters, or with something broken. **How that looks is open** |
| Wheels | Only while one sinks deeper than 6 cm or spins, and 4 s longer. Where there is room they stand right beside the strip |
| Damage | A sign with how much of the worst part is broken, from 10 % on, as long as it is so. Only while damage is on trial |
| Job card | Without the job's name, which map and pause have. It is a third lower, and takes the finger as far down as ever |
| Sign over the road | Only the pin |
| Winch, hooked | As today |

- **On the way** means faster than 1.5 m/s for 2 s; **standing** slower than 0.5 m/s for half a second. In between nothing changes, so a truck that crawls over rocks keeps what it has. A truck that lies on its side has everything at once.
- With larger letters the words stay: who needs them larger needs them. What is held is never taken away. Things come and go in 0.22 s, or at once with less movement.
- Places, sizes, left hand, moved buttons and the three ways to steer are those of today. Where the places of the buttons are chosen everything is shown.
- All limits are **by judgement**.

**Tyre pressure is not on it,** as it is not on today's: it is changed in the truck setup, standing. **Which differentials are fitted** neither; whether they are locked shows on the button.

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

`interface-today`: pictures of today's display alone, to be compared point by point with those of `main`. `interface-calm`: off by default; switched on and off again today's display is the same piece by piece; nothing is said twice; WINCH and RECOVER are there again after a stop, on its side and stuck with spinning wheels, each time after they were gone; on the way, standing, on its side, in mud, in the cab, damaged; no garbage; every shape of the display with
everything on it, and beside today's nothing that takes a finger is smaller. `interface-moments` takes the pictures of both. `interface-release`: it cannot come into a release.
