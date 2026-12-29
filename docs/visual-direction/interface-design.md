# Interface design

What the screens do is in the [interface blueprint](../plans/interface.md): its screens and steps are agreed and stay. This is how they look. Values are
the starting point of the first real build and are fixed when the owner has seen it on a phone.

## Character

A good instrument in a working truck: dark, calm, exact. The world is the picture; the interface lies on it, thin and clear.

## Colours

| Name | Value | For |
|---|---|---|
| Ground | `#0E1416` at 72 to 88 % | Panels; nearly black with a little blue-green |
| Line | `#FFFFFF` at 12 % | Edges of panels, 1 point |
| Text | `#F2F1EC` | Headings, figures |
| Quiet text | `#A9B0AE` | Second lines, units |
| Amber | `#E3A02F` | The one main action, what is chosen, what is switched on |
| Green | `#5FB46A` | Works and is well |
| Red | `#E0533D` | Danger only: slipping deep, winch at its limit, cargo at risk |

- **One amber button on a screen.** Two of them mean that the screen has not decided what it is for.
- Colour never says something alone; there is always a shape, a word or a fill beside it.
- No glow, no shine, no colour gradients. The only gradient is the dark one that keeps text readable on a picture.

## Type

| | |
|---|---|
| Screen title, menu entry | Capitals, medium, letters 4 to 8 % wider |
| Figures | Tabular, so that they do not jump; the unit half the size, quiet |
| Text | Capital and small letters, 14 points at least |
| Family | One narrow and one normal cut of the same family, with an open licence |

## Shapes and icons

- Panels with 4-point corners. Round is what a thumb presses while driving; square is what one reads or chooses.
- Icons are drawn by ourselves as lines of one thickness, on a 24-point grid, always with a word unless they are pedals or the steering.
- Distances in steps of 4 points. Buttons 48 points at least, pedals 88.

## Arrangement

| Screen | Arrangement |
|---|---|
| Main menu | A real place in the game with the player's own truck in the right two thirds, low camera. Entries in a column at the left, the first one large and amber |
| Driving | Top left the job, bottom middle a flat strip with speed, gear and drive; thumbs at both lower corners; middle and truck free |
| Map | The land fills the screen, one panel at the left, tools at the right edge |
| Garage (later) | The truck in the middle, choice at the left, values at the right |

**What is shown is real.** No compass without a use, no temperature without weather, no bars of made-up figures. A thing the game cannot do has no
button.

## Movement

0.2 to 0.3 s, easing out, by fading or a short slide. Figures do not animate. "Less movement" turns it off.
