# Contributing

Thank you for taking a look. The game is a prototype, and its owner decides on direction, vehicle feel and releases.

## Licence of your work

The project is under the [Apache License 2.0](LICENSE). What you hand in is under the same licence, as its section 5 says;
there is nothing to sign, and you keep your copyright. Hand in only what is yours to give: if you wrote it at work, check
that your employer agrees. For material from others see [third-party notices](THIRD_PARTY_NOTICES.md#adding-something).

## Good ways to help

- **Measure a phone.** Only one was measured so far. [How to](docs/performance.md#how-to-measure).
- **Report a bug** or something that behaves unlike a real truck, with a source if you have one.
- **Take a milestone** from the [roadmap](docs/roadmap.md) or the [technical debt](docs/technical-debt.md). Say so in an issue
  first, so nobody does it twice.
- **Improve a document** that did not help you.

Ask in an issue **before** you start on: architecture, vehicle or ground physics, new packages, project settings, scenes,
or anything larger than a day. Work without that agreement may be turned down, however good it is.

## Set up

1. Install Unity **6000.0.85f2** and open the project: [README](README.md#run-it).
2. Run the physics tests: [testing](docs/testing.md#physics-tests).
3. Read [architecture](docs/architecture.md) and the rules in [CLAUDE.md](CLAUDE.md). They are written for people and AI
   tools alike.

To build for a phone, see [Android build](docs/android-build.md).

## Make a change

1. Fork, and start a branch from `main`: `feature/...`, `fix/...`, `docs/...` or `perf/...`. Keep to the files of one
   [workstream](.claude/rules/workstreams.md).
2. Keep it small and about one thing. No reformatting or renaming on the side.
3. Follow the [architecture](.claude/rules/architecture.md), [Unity](.claude/rules/unity.md) and
   [phone speed](.claude/rules/mobile-performance.md) rules. In short:
   - Rules and physics go in `Core`, which never uses Unity.
   - The picture never changes how the truck drives.
   - Test code stays in `DevTools` and `Tests.Headless`.
4. Move or rename assets inside Unity, so each keeps its `.meta` file.
5. Add tests, and update the documents the change makes wrong. A new rule in `Core` needs a physics test; a fixed bug needs
   a test that failed before.
6. Run what the [testing rules](.claude/rules/testing.md) ask for.
7. Run `python3 tools/check_repository.py`. It looks for missing `.meta` files, broken links and files that must not be here.
8. Open a pull request and fill in the form.

## What gets a change turned down

- Tests that fail, or limits loosened so that they pass
- "Faster" without figures from before and after, on a named phone
- A change to driving that was not agreed
- Generated project files, builds, keys or personal settings
- Assets without a licence that allows sharing them here: [third-party notices](THIRD_PARTY_NOTICES.md#adding-something)

## AI tools

They are welcome; much of this project was made with them. The person who opens the pull request is responsible for it:

- Say which parts were made with AI.
- Read and understand every line, and be able to explain it.
- Run the tests yourself. A tool's claim that they pass is not a result.
- Check that names, figures and sources exist. Do not submit code copied from somewhere else.

## Review

[Automatic tests](docs/testing.md#automatic-tests) run on every pull request and have to pass. They cannot start Unity, so
say in the form which driving tests you ran. For your first pull request the owner may have to start them.

The owner reviews every pull request and may ask for changes. This is a spare-time project, so answers can take a while.
