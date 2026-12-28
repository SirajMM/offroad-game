# Architecture decisions

One entry per choice that others could question. Add new ones at the end; do not change old ones, mark them
"replaced by". Entries 1 to 9 describe choices made before this file existed, written down on 28 December 2026.

## 1. Core without Unity

Physics, land and job rules are plain C# in an assembly that cannot use Unity. **Why:** they can be tested in seconds
without the editor. **Cost:** Runtime has to pass data in and out, and Core cannot use ScriptableObjects.

## 2. Rays and one rigid body instead of WheelColliders

Each wheel finds the ground with five rays; all forces act on one body. **Why:** full control over tyres and soft ground.
**Cost:** no width or side contact, and solid axles are only drawn.

## 3. A tyre tread that stretches

Grip comes from a tread modelled as a spring with a friction limit, not from a slip ratio. **Why:** it works at zero
speed, so a parked truck stays on a hill. **Cost:** no tables from real tyres can be used directly.

## 4. 100 physics steps a second

With four smaller steps for the drivetrain. **Why:** stiff tyres and springs stay stable. **Cost:** 3,000 rays a second,
and many steps to catch up after a slow frame (debt D7).

## 5. The world is built in code

No prefabs or models; `TestTrack` makes hills, truck and places at start. **Why:** a prototype without artists that is
easy to test and compare. **Cost:** limited looks, nothing for a designer to edit. **To be replaced** step by step by
assets, trees and truck first.

## 6. Ruts in patches of their own

Mud is a separate grid of 10 cm cells, not a Unity Terrain. **Why:** ruts are fine enough for a tyre and change the
driving. **Cost:** only four patches; other soft ground has no ruts.

## 7. Phones adapt by themselves

`PhoneQuality` changes the resolution with the frame time instead of offering quality levels. **Why:** it also handles
a phone that slows down when warm. **Cost:** no tiers for weaker phones yet (debt D4).

## 8. IMGUI and the old Input Manager

Used for the prototype because they need no packages or assets. **To be replaced** together, when the real touch
interface is made.

## 9. Plain Git, no LFS yet

The repository is 20 MB, its largest file 5.2 MB. LFS starts with the first models, sound or files above 10 MB, for new
files only, so history is never rewritten.

## 10. Git's normal merge for Unity files

Unity's merge tool was tried on 28 December 2026. When two branches changed the same value, it kept both and reported
success. Git's normal merge stops there. **So:** one branch at a time for a scene or material.

## 11. A public repository

The owner made it public on 28 December 2026, to develop the game as an open-source project, show the work and invite
contributions. **Cost:** the whole source and all weaknesses can be read by anyone, and bought assets whose licence
forbids sharing cannot be added.

## 12. Test code in an assembly of its own

Release builds hold no test code, and the game does not know its tests. **Cost:** three assembly definitions and one small
class. A smaller way, `#if` around `CheckMode` and its three uses, was left aside: the game would still know about its
test.

## 13. Two builds made by a script

A development build and a release check, in `AndroidBuild`. Unity's Build Profiles were left aside for now: they keep a
second copy of all player settings in files that are hard to review. **Cost:** settings are in code. **To be looked at
again** when the final app ID and key exist.

## 14. Apache License 2.0

Chosen by the owner on 28 December 2026. **Why:** well known, settles patents and the terms of contributions, and keeps the
game's name out. **Left aside:** MIT says nothing on patents or names; the GPL fits badly with Unity's closed engine and
app stores. **Cost:** anyone may publish their own version, also for money.

## 15. Automatic tests without Unity

GitHub runs only what needs no Unity. **Why:** a minute, free, no secret that code from a fork could steal. **Cost:** a
change that breaks Runtime is not noticed there, so the driving tests stay a duty of whoever makes the change.

## 16. Only the Android tools Unity installs

No other JDK, SDK or NDK, and no switched-off version check. **Why:** the same build on every computer. **Cost:** about
1.3 GB more for each editor.

## 17. Modern technology, chosen on purpose

Set by the owner on 28 December 2026: before a new system or large change, current Unity technology is compared with what
exists, and the choice is written down here. **Why:** the [vision](vision.md) needs more than habit gives. **Cost:** some
reading before each large step. The rules are in [technology](../.claude/rules/technology.md). They bring in no package and
change no system by themselves.
