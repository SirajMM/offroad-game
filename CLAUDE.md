# Off-road game: instructions for AI assistants

A realistic off-road truck game for phones. Unity 6000.0.85f2, URP 17.0.4, C# 9. Read
[docs/architecture.md](docs/architecture.md) before changing code and [docs/roadmap.md](docs/roadmap.md) before
proposing new work.

## Rules

- **Core stays free of Unity.** Physics, money and job rules go in `Assets/Offroad/Core` with a check in
  `Tests.Headless`. Runtime only connects them to Unity.
- **Improve step by step.** No rewrite of working systems. Agree on changes to architecture, vehicle feel, packages or
  project settings before making them.
- **Physical values need a source.** Name it in the README table, or say plainly that the value was set by judgement.
- **Match the code around you:** short classes, `/// <summary>` in plain words, units in comments, no new packages without
  asking.
- **Keep `.meta` files with their assets:** add, move and delete them together.
- **No secrets in the repository:** signing keys, passwords and tokens stay outside.

## Tests and measurements

- After every change in Core, run the physics tests. After a change in Runtime, run the driving tests it touches. The
  commands are in [docs/testing.md](docs/testing.md).
- Say "passes" only for a test that ran, and give a speed only if it was measured, with the phone and the build.
- A change to picture, buttons or speed is not finished until it was tried on a phone, or the report says it was not.
- Do not add new test code to `Runtime`.

## Unity

- The project may be open in the editor. Run batch tests and builds in a separate checkout, never with a copied
  `Library`.
- "Create Test Scene", the driving tests and Android builds change tracked files. Discard those changes unless they are
  the point of the work.

## Git

- Commit, merge or push only when the owner asks.
- Work on a `feature/...`, `fix/...` or `docs/...` branch. `main` always builds and passes the tests.
- Edit a scene or material in one branch at a time.
- With each change, update `CHANGELOG.md` and the documents it affects.
