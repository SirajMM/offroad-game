# Changelog

Newest first. Tags in brackets.

## Not released

- Documents: architecture, roadmap, testing, performance, Android build, instructions for AI assistants. The README now
  names the exact Unity version and points to them.
- First phone speed results kept in `docs/results`.
- Development protocol for people and AI sessions in `CLAUDE.md` and `.claude/rules`.
- Lists of technical debt and of architecture decisions. The Android document names the exact tool versions Unity asks
  for and proposes development and release builds. The performance document explains the phone settings and has test
  scenarios.
- The repository is online and public, with files for contributors, a new README and third-party notices.
- Test code is in an assembly of its own and no longer in release builds. The rest of the game has assemblies too, and
  the physics tests check who may use what.
- Two Android builds: development, and a release check that is not for distribution. They put project settings back.

## 28 December 2026 (`phase0-baseline`)

- Phones: simpler trees and mud far away, resolution that adapts, everything drawn once behind a loading screen, buttons
  that work while other fingers drive, larger panels.
- Rock on the hills is worked out only where it shows.
- Speed test on the phone, and an Android test build from the Offroad menu.

## 28 December 2026 (`audit-baseline`)

First version under version control:

- A 6x6 truck with simulated tyres, engine, gearbox, differentials and suspension, and a setup panel
- Mud that keeps ruts; sand, snow, rock, gravel, grass and wet earth
- Four routes through generated hills, a map, a winch
- Eight delivery jobs with cargo that can be damaged or lost
- 86 physics checks without Unity, and self-driving checks in Unity
