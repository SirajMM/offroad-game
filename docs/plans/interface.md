# Interface: blueprint

**The look was agreed by the owner on 29 December 2026.** Blueprint for workstream B of the [roadmap](../roadmap.md). Nothing of it is built. A preview that can be clicked through exists
outside the repository: 17 screens for phone and tablet, drawn over pictures of today's prototype. **It is a drawing, not a part of the game.** The
owner allowed trials that stand apart; building the real interface needs a yes of its own. The buttons of the prototype are not the
design of the game.

## What it has to do

1. **The truck stays visible.** The middle of the picture is free while driving. What is not needed now is not there.
2. **It tells what the truck feels.** Which wheel sinks, which one carries, how hard the engine works, how tight the cable is. Always from the
   simulation, never made up.
3. **Two thumbs are enough.** Everything needed while driving is in their reach.
4. **Few steps.** From the start of the app to driving on: one tap. To another job: three.
5. **One look of its own.** Not a copy of another game.

## Screens

```mermaid
graph LR
  Start --> Menu[Main menu]
  Start -->|Saved game damaged| Rescued --> Menu
  Menu -->|Continue| Loading --> Driving
  Menu --> Games[Games: new, choose, delete] --> Loading
  Menu --> Garage & Map[Map and jobs] & Settings
  Driving --> Pause & Map
  Pause --> Driving & Map & Settings & Menu
  Driving -->|Stuck, on its side| Help[Ways out] --> Driving
  Garage --> Vehicles[Choose a truck] & Parts[Change it]
  Map -->|Take a job| Loading
  Driving -->|Delivered| Receipt --> Map & Driving
```

| Screen | Shows | Special cases |
|---|---|---|
| Main menu | The own truck in its real place and weather, filling the picture, with a slow camera; Continue with job and place | No saved game: "New game" is the large button. "Less movement": the camera stands still |
| Games | Three places for games, each with money, jobs and time; how much help a new game gives | Deleting asks once more and names what is lost. **Today there is one saved game;** three need a change of the [saved file](../save-system.md) |
| Rescued | What was damaged, what was taken from the backup, what is lost | Both copies damaged: says so, keeps the files |
| Loading | The route ahead with length, width, slope and one useful tip; what is being done now | Takes longer than usual: says so |
| Driving | Speed, gear, engine speed; load and sinking of each wheel; job; small map; drive switches; winch | Winch hooked; cargo at risk; "less" hides all but speed and pedals |
| Stuck | Which wheels spin and how deep they are; ways out in the order of what usually helps: less throttle, lock, less air, winch | Only when the simulation shows it, never as a nuisance. Can be turned off |
| On its side | What still works; winch upright, or be set upright for a price | Cargo lost: how much |
| Pause | Drive on, map, settings, leave; state of the job | Coming back from another app |
| Map and jobs | The land with height lines, routes, places; jobs with way, weight, pay; what the truck can manage | Carrying: which jobs are closed and why. Unknown areas (F6) |
| Garage | The truck, to turn around; tyres, suspension, parts, paint | Too little money; a part that does not fit, with the reason |
| Choose a truck | Weight, power, axles, what it is good at, seen in figures from the simulation | Not owned yet |
| Receipt | Pay, bonus, what was damaged and where | New best |
| Settings | Controls, picture, sound, easier to use, language | Changes work at once |
| Messages | One line, short, at the top; never over the road | Several: one after the other |

## Driving controls

| | First choice | Also |
|---|---|---|
| Steering | Two buttons, as today | [Wheel and slider](steering.md), there since 31 December 2026; tilting the phone, controller |
| Drive, brake | Two pedals that know how far they are pressed (thumb up and down) | Fixed buttons |
| Drive switches | Four buttons at the top right, lit when on | Left-handed layout, own places |
| View | A third finger, as today | Buttons for the cab and wheel cameras |

Pedals that know how far they are pressed need no change of the simulation: `DriverInput.Drive` is a number from -1 to 1 already.

## Look

A tool, not a toy: like the plates and gauges in a working truck. Proposed in the preview, open to change:

| | |
|---|---|
| Ground | Dark olive-grey, slightly see-through over the picture |
| One signal colour | Warm yellow: what is on, and the one main button. Orange only for danger |
| Type | Barlow and Barlow Condensed, inspired by road signs. Open licence (SIL OFL), to be checked and noted before use |
| Shapes | Straight, 4 px corners, no shine, no decoration |
| Pictures | From the game itself, not painted ones |

## Phone and tablet

- Drawn for 920 x 430 points (phone, landscape) and 1180 x 820 (tablet). In between it stretches; controls stay at the thumbs.
- Buttons are at least 48 points, pedals at least 88. Nothing under cut-outs or rounded corners (`Screen.safeArea`).
- The tablet is not a larger phone: controls sit lower and further out, the map is larger.
- **Checked by calculation** on four shapes of screen, from 16:9 to 20:9 and 4:3: nothing overlaps, nothing lies under a camera hole, steering and
  pedals are within 60 mm of the thumb. Two rules came out of it: on a narrow phone the speed display gets smaller, never a button; on a tablet the
  drive switches sit above the pedals, because the top corner is out of reach. A real hand on a real screen still has to say yes.

## Movement and vibration

- Screens change in 0.2 to 0.3 s, by sliding or fading; the truck in the menu keeps standing in its world. Nothing blinks.
- "Less movement" in the system switches all of it off.
- Vibration follows the simulation: slipping wheels, a hard bump, the winch at its limit. Three strengths, one of them off.

## For everyone

- Text with a contrast of at least 4.5 to 1, three sizes, all layouts checked with the largest
- Never by colour alone: routes also differ in pattern, a wheel in danger also by its fill
- Tap instead of hold; one-handed and left-handed; slower camera; no shaking
- Every sound that matters has something to see
- Names for a screen reader in menus ([trial](technology.md#t13-vibration-languages-screen-readers))
- All text in lists from the first day, so that languages can follow. Room for text that is a third longer

## How it is built

- It reads the [state of the truck and hands in commands](../roadmap.md#5-borders-between-simulation-and-the-rest). It works out no pay, damage or
  physics, as now.
- One place for colours, sizes and type. No screen has values of its own.
- uGUI or UI Toolkit: [trial T1](technology.md#t1-buttons-menus-and-driving-display).
- Old and new interface can be switched in development builds until the new one can do everything. Then the old one goes.

## Steps

| | Step | Done when |
|---|---|---|
| B3 | Agree on the look, in the preview (17 screens). **Done:** agreed on 29 December 2026 | The owner says yes to driving, map, menu |
| T1, T2 | Trial of the two technologies | Figures from a phone, decision written down |
| B4 | Base: colours, type, buttons, changing screens, safe areas | Shown on a phone and a tablet |
| B5 | Driving display and controls | All ten [steps by hand](../testing.md#by-hand-on-a-phone) pass, and again with four fingers; no garbage per frame |
| B6 | Map, jobs, receipt, and the truck setup as it is today | The played session gives the same saved file |
| B1, B8 | Menu, loading, pause, settings, messages | Start to driving in one tap; every special case above was seen |
| B7 | Garage | [On trial](truck-parts.md#the-garage-on-trial), off: axles, tyres, winch. No paint, no choice of trucks, no money |
| B9, B2 | Vibration, languages, controllers, help | Checked with a person who needs it |

**Tests:** each screen is opened, pressed and drawn by the self-driving tests in three sizes and with the largest text; a picture of each is
compared with the last agreed one.
