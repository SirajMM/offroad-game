# Roadmap

The way from today's prototype to the [vision](vision.md). The order comes from the audit of 28 December 2026. Dates are not
set. Tick a line only when it is in `main` and tested.

**(V)** marks milestones that were missing and were added when the roadmap was compared with the vision, on the same day.
They are goals, not designs: each needs a plan and the owner's agreement before work starts.

## 0. Project safety (now)

- [x] Version control with a tagged baseline
- [x] Test and speed baseline, documents
- [x] An online repository: [SirajMM/offroad-game](https://github.com/SirajMM/offroad-game), public
- [x] Development protocol, technical debt and decisions written down
- [x] Unity's standard Android tools ([android-build.md](android-build.md))
- [ ] App ID, company name, signing key
- [x] Development build and release check
- [x] Assembly definitions; test code in an assembly of its own
- [x] Files for contributors: how to take part, conduct, security, third-party notices, forms
- [x] A licence: [Apache-2.0](../LICENSE)
- [x] Automatic tests on GitHub ([what they cover](testing.md#automatic-tests))
- [ ] Missing regression tests ([testing.md](testing.md))

## 1. Critical issues

Phases 1.1 to 1.3 are in `main` since 29 December 2026. **Their check on a phone is still open** ([what is missing](testing.md)); until then no
version is tagged.

- [x] Phone fixes: simpler far trees and mud, resolution that adapts, buttons for several fingers
- [x] Check the buttons by hand with two fingers
- [x] Save when the app goes to the background; phone check open
- [ ] Shorter longest physics catch-up after a slow frame (now up to 33 steps)
- [x] A clear message instead of a crash when `TrackLook` is missing

## 2. Architecture

- [x] Trucks as data ([plan](plans/phase-1.2.md)); phone check open
- [x] Surfaces, cargo and jobs as data too ([plan](plans/phase-1.3.md)); phone check open
- [ ] `RouteMap` and `TestTrack` split up; events instead of two-way links ([plan](plans/phase-1.4.md)): built on
      branches, waits for the phone and the owner's approval
- [x] Best results saved by a job's ID, not its place in the list
- [ ] First PlayMode tests
- [x] **(V)** Saved games with a version number, so an update never loses progress; phone check open
- [ ] **(V)** Decide how several threads fit with Core: Jobs and Burst cannot use its classes, and Core may not use Unity.
      Only once a measurement shows the need

## 3. Vehicle physics

- [ ] Wheels with width and side contact
- [ ] Real solid axles
- [ ] Tyres that lose some grip per kilo under heavy load
- [ ] Manual gears, engine stall, fuel, damage
- [ ] **(V)** Reference data: engine curves, tyre and soil measurements with sources, instead of values set by judgement
- [ ] **(V)** Automatic comparison with that data, with limits for how far off each figure may be
- [ ] **(V)** A test that driving is the same on every quality level and at low frame rates
- [ ] **(V)** Loose cargo that shifts, trailers with a real coupling, a winch cable that bends around things

## 4. Terrain

- [ ] Ruts in snow, sand and wet earth
- [ ] **(V)** Soft ground everywhere on the map, not in four patches: cells that are loaded and saved near the truck
- [ ] **(V)** A soil model with sources: moisture, repeated passes, ground pressure
- [ ] One snow formula for grip and picture
- [ ] Dust, snow and splashes that match the ground
- [ ] Water: depth, current, flooding

## 5. Graphics

- [ ] Real models for trees, rocks and truck, with simpler versions far away
- [ ] Grass, bushes and dead wood
- [ ] Headlights that light the road
- [ ] Weather, day and night
- [ ] **(V)** An art direction, and a way for models and textures to come in: sizes, LODs, compression, automatic checks
- [ ] **(V)** Instancing for plants and stones, and hiding what is behind hills

## 6. Gameplay

- [ ] Sound: engine, tyres, ground, surroundings
- [ ] **(V)** Sound that follows the simulation: engine load and speed, each surface, echo, inside and outside the cab
- [ ] Main menu and a proper touch interface
- [ ] Garage, upgrades, something to spend money on
- [ ] More trucks, trailers, more jobs
- [ ] **(V)** Truck parts that change the physics: engine, gearbox, tyres, differentials, snorkel
- [ ] **(V)** Names, brands and trucks of our own; the game's final name
- [ ] **(V)** Several languages, controllers, buttons that can be moved, help for players with limited sight or movement

## 7. Mobile

- [ ] Real quality levels (all six use the same settings today)
- [ ] **(V)** Easing off before the phone gets hot: today the game reacts only when frames are already late
- [ ] **(V)** The missing figures on phones: battery, memory over an hour, garbage, physics time, draw calls
- [ ] **(V)** Speed compared automatically between versions, on the same phones
- [ ] Tests on a mid-range phone, a Mali phone and one with 4 GB
- [ ] iOS, once a Mac is available

## 8. A large world (V)

Today everything is built at start, on one small map. All of this is missing:

- [ ] Maps cut into cells that load and unload around the truck, without stops
- [ ] Physics that stays exact far from the middle of the map
- [ ] Tools to make landscapes by hand, on top of what the code generates
- [ ] A memory limit for each kind of content, checked by a test
- [ ] First: a trial with one map of 2 by 2 km, measured on a fast and a mid-range phone

Want to take one of these? See [CONTRIBUTING.md](../CONTRIBUTING.md). Sound and better trees give the most for the
least risk. The large world and soft ground everywhere carry the most risk, so try them out early.

## Open decisions

- Final app ID, company name, and who keeps the signing key
- Slow phones: decided once real ones are measured. Targets for the others are in [performance.md](performance.md#targets)
