# Roadmap

The order comes from the audit of 28 December 2026. Dates are not set. Tick a line only when it is in `main` and tested.

## 0. Project safety (now)

- [x] Version control with a tagged baseline
- [x] Test and speed baseline, documents
- [x] An online repository: [SirajMM/offroad-game](https://github.com/SirajMM/offroad-game), public
- [x] Development protocol, technical debt and decisions written down
- [ ] Unity's standard Android tools ([android-build.md](android-build.md))
- [ ] App ID, company name, signing key
- [x] Development build and release check
- [x] Assembly definitions; test code in an assembly of its own
- [x] Files for contributors: how to take part, conduct, security, third-party notices, forms
- [ ] A licence
- [ ] Automatic tests on GitHub ([proposal](testing.md#automatic-tests-proposal))
- [ ] Missing regression tests ([testing.md](testing.md))

## 1. Critical issues

- [x] Phone fixes: simpler far trees and mud, resolution that adapts, buttons for several fingers
- [ ] Check the buttons by hand with two fingers
- [ ] Save when the app goes to the background
- [ ] Shorter longest physics catch-up after a slow frame (now up to 33 steps)
- [ ] A clear message instead of a crash when `TrackLook` is missing

## 2. Architecture

- [ ] Trucks, surfaces, cargo and jobs as ScriptableObjects
- [ ] `RouteMap` and `TestTrack` split up; events instead of two-way links
- [ ] Best results saved by a job's name, not its place in the list
- [ ] First PlayMode tests

## 3. Vehicle physics

- [ ] Wheels with width and side contact
- [ ] Real solid axles
- [ ] Tyres that lose some grip per kilo under heavy load
- [ ] Manual gears, engine stall, fuel, damage

## 4. Terrain

- [ ] Ruts in snow, sand and wet earth
- [ ] One snow formula for grip and picture
- [ ] Dust, snow and splashes that match the ground
- [ ] Water: depth, current, flooding

## 5. Graphics

- [ ] Real models for trees, rocks and truck, with simpler versions far away
- [ ] Grass, bushes and dead wood
- [ ] Headlights that light the road
- [ ] Weather, day and night

## 6. Gameplay

- [ ] Sound: engine, tyres, ground, surroundings
- [ ] Main menu and a proper touch interface
- [ ] Garage, upgrades, something to spend money on
- [ ] More trucks, trailers, more jobs

## 7. Mobile

- [ ] Real quality levels (all six use the same settings today)
- [ ] Tests on a mid-range phone, a Mali phone and one with 4 GB
- [ ] iOS, once a Mac is available

Want to take one of these? See [CONTRIBUTING.md](../CONTRIBUTING.md). Sound and better trees give the most for the least
risk.

## Open decisions

- Final app ID, company name, and who keeps the signing key
- The licence. Until it is chosen, nobody may reuse the code
- Slow phones: decided once real ones are measured. Targets for the others are in [performance.md](performance.md#targets)
