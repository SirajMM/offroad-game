# Trees that hide the truck

**30 December 2026,** workstream C, for C10 and [D28](../technical-debt.md). **On trial and switched off.** In the picture only: trees, their bodies, their shadows, what the winch holds on to and the drive
stay as they are.

## What changes when it is on

- A tree between the camera behind the truck and the truck gives way where it hides the truck, the trailer with it, or the first 2 m of ground ahead. The edge is soft, in fine dots.
- What the camera is about to run into, nearer than 3.5 m, gives way too, or the camera would sit in the middle of a tree.
- A trunk no longer pulls the camera close to the truck. Rocks and the ground still do, as before.
- Behind the truck, in the garage, and in the main menu where [no side of the truck is free](menu-camera.md). Not at the wheel and not in the cab.
- On the large map as well, since 31 December. There every tree near by has the line in its shader, not only those in the way: what that costs is not measured.

A line on the page READING in the settings of development builds: "Trees in the way".

## The way

`ClearView` works out one shape for each picture: a tube along the truck, and the trailer, seen from the eye. The shader moves each point of a tree along its ray to the distance of the truck and leaves it out when it
lands in the tube. Of the 860 firs only those that can stand there, 0 to 6 in the test, get a material that can do it: Unity's own Lit with one line before it, so the light is the same. All others keep theirs. The
new forest on trial draws its trees together, so there every tree has the line, behind a switch.

| Way | Judgement |
|---|---|
| **Leave out the points in between** | **Chosen.** Only what is in the way goes, and nothing is sorted or drawn twice |
| Pull the camera closer | What trunks do today: from 12.5 to 7 m, and boughs still hide the truck. It jumps from tree to tree in a forest |
| Move the camera round the tree | The player's own direction would be taken from their finger, and in a forest the next tree stands there |
| Hide whole trees, or draw them half see-through | A forest that comes and goes; see-through needles need sorting and are dear on a phone |
| Unity's cross-fade of the levels of detail | Fades a whole tree by its size in the picture, not a part of it by place |
| An outline of the truck drawn over the trees | Shows where it is, not what the wheels do. A drawing in a realistic picture |

## Measured, on a computer

Eight places, chosen by the test: on each road and beside it, with the camera turned to where the most trees stand in between; one with a rock, one with the trailer.

| Place | Hidden of the truck before | With it, today's forest | New forest: before, with it |
|---|---|---|---|
| 1 | 89 % | 0.0 % | 93 %, 0.0 % |
| 2 | 89 % | 0.9 % | 63 %, 0.3 % |
| 3 | 85 % | 0.3 % | 67 %, 0.1 % |
| 4 | 96 % | 0.7 % | 90 %, 0.5 % |
| 6 | 23 % | 1.0 % | 0 %, 0.0 % |
| Truck and trailer | 66 % | 3.3 % | 58 %, 1.9 % |

"Before" is from where the camera stands with it, so that the pictures match; today a trunk pulls it closer at 1, 2, 3 and with the trailer. At place 5 nothing was hidden.

- With the eye outside a tree up to 8 % of the picture changes. At 1 and 4 it is inside one, and half of the picture or more does.
- Trees that wear the other material and do not give way: at most 17 of 1,152,000 points differ.
- A rock put behind the truck stops the camera at 5.2 m, with it and without.
- Off again: every fir has the material it had.
- Processor: about 0.03 ms a picture, no garbage. Graphics: at the first place, with the eye in a tree, a
  picture of 1600 x 720 takes 27.7 ms instead of 21.7 on the graphics part of a desktop processor (Intel UHD 730), in the new forest 34.4 instead of 27.3. About 1.5 ms is the shader; the rest is the land and
  trees that can be seen now. That is the dearest place found.
- The driving, winch and tilt tests pass with it on. The scripted drive is `d65aef70`, as before.

On a virtual phone, in test app 18 (`f00a211`), all of it passes too: up to 91 % hidden before and at most 0.9 % with it, in the new forest 95 % and 2.6 %. No garbage, 0.008 ms on the processor. Its graphics are
those of the computer, so its picture times say nothing about a phone.

Test: `clear`, and `clear+new` with the new forest. `clear-` before other tests has it on in them.

## Open

- **Phone:** speed, and how the dots look there.
- Plants of the new forest on trial and huts do not give way.
- The owner's word on how it looks.
