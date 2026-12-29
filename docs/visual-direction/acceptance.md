# Acceptance

A visual change is accepted when all of it is true. Who made it does not accept it: the owner does, from real pictures.

## Checks

- [ ] Pictures come from Unity, from the fixed viewpoints, before and after, same time of day and size, not edited
- [ ] Side by side with the reference; it is written down what is reached and what is not
- [ ] Holds while moving: no popping, shimmering, crawling shadows or jumping steps of detail, seen in a film of 20 s
- [ ] Near (2 m), driver's height and far were looked at, dry and dirty, sun and shade
- [ ] What is seen is what is simulated: ruts, sinking, contact and axles checked at a stop; a wheel is at most 2 cm off its ground (proposed)
- [ ] The scripted drive has the same checksum with the effect on and off
- [ ] Measured on a phone: graphics chip, main thread, memory, and 20 minutes for anything large. Within budget, or **"phone check open"** is written on it
- [ ] Looks right on mid-range settings too
- [ ] Every outside file is in the [third-party notices](../../THIRD_PARTY_NOTICES.md)
- [ ] Nothing in it can be taken for a brand, a real maker's truck or another game

## Fixed viewpoints

The self-driving test takes them at the same place, step and camera each time (`Picture` in `DriveCheck`).

| Name | Shows | Compared with |
|---|---|---|
| `0-front` | Truck standing, from the front | Board 02 |
| `9-chase` | Driver's view from behind | Board 01, driving; board 04 |
| `3-stuck`, `6-ruts`, `10-spray` | Mud, ruts, thrown mud | Board 03, mud |
| `4-hill`, `5-rocks` | Twisting, contact with stones | Board 03, rock |
| `11-winch`, `13-hill-winch` | Winch and cable | Board 02, details |
| `route1` to `route8` | Landscapes along the routes | Board 04 |
| Main menu, driving, pause | Interface, in three screen shapes | Board 01 |

## Words

| Word | Means |
|---|---|
| Concept | Not from the game: drawn, generated or rendered elsewhere |
| Blockout | Right in size, not in look |
| Prototype | Runs in Unity, stands apart, not accepted |
| Accepted | All checks above, and the owner's yes |

A plan or a prototype never closes a milestone.
