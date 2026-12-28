---
paths:
  - "Assets/**/*.cs"
  - "Tests.Headless/**"
---

# Testing rules

Commands and current results are in `docs/testing.md`.

| Changed | Run |
|---|---|
| Core | All physics tests, and the driving tests of that part |
| Runtime | The driving tests of that part |
| Vehicle, ground or tyres | Everything |
| Picture, buttons, speed | On a phone too |
| Settings, packages, Unity version | Everything, and an Android build from a clean checkout |

- A new rule in Core comes with a physics test. A fixed bug comes with a test that failed before.
- A test that fails is a finding. Do not loosen its limit to make it pass; first understand why.
- Limits taken from published figures name their source.
- Test code lives in `DevTools` and `Tests.Headless`. The game never uses it, and a release never holds it.
- Say "passes" only for a test that ran on this code. List what did not run, and why.
