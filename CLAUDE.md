# Off-road game: development protocol

A high-end, ultra-realistic off-road simulation for phones, with the depth of SnowRunner as the measure. Android first, iOS
later. **Read [docs/vision.md](docs/vision.md) first: it is permanent, and every change has to serve it.**
How it has to look, and how a picture is judged, is just as permanent: [docs/visual-direction](docs/visual-direction/README.md).

Unity 6000.0.85f2, URP 17.0.4, C# 9, vehicle physics of our own.

Everyone who works on this project follows this file, people and AI sessions alike. The detailed rules are in
[.claude/rules](.claude/rules):

| Rules | About |
|---|---|
| [technology](.claude/rules/technology.md) | Choosing modern technology, what comes first |
| [architecture](.claude/rules/architecture.md) | Layers, modules, data, when to abstract |
| [unity](.claude/rules/unity.md) | Lifecycle, serialization, assets, scenes, editor |
| [mobile-performance](.claude/rules/mobile-performance.md) | CPU, graphics, memory, shaders |
| [testing](.claude/rules/testing.md) | What to run, what to add, what may be called a pass |
| [workstreams](.claude/rules/workstreams.md) | Working side by side: who owns what, borders, branches, what "done" means |

Read [docs/architecture.md](docs/architecture.md) before changing code, and
[docs/architecture-decisions.md](docs/architecture-decisions.md) before going against how something is done.

## The seven rules that matter most

1. **Protect what works.** Change existing systems in small, reversible steps. No rewrite without the owner's agreement
   and a measured reason.
2. **Core has no Unity.** Physics, money and job rules live in `Assets/Offroad/Core` and are tested without Unity.
3. **Physics and picture stay apart.** Effects read the simulation; they never change it. Turning effects off must not
   change how the truck drives.
4. **Phones come first, without a simpler simulation.** Every feature has a cost in frame time and memory. Measure it on a
   phone, against the [targets](docs/performance.md#targets). If it is too slow, find a better way; driving stays the same
   on every quality level.
5. **Evidence, not belief.** "Passes" means it ran. "Faster" means it was measured. A physics value has a source or is
   marked as judgement. A stand-in is never called finished.
6. **Modern technology, chosen on purpose.** Before a new system, large feature or optimization, compare what exists with
   what current Unity offers, from its official documentation, and write down the choice. Production-ready only; never
   because it is new. See the [technology rules](.claude/rules/technology.md).
7. **Side by side, with borders.** Seven [workstreams](docs/roadmap.md#2-the-workstreams) move at the same time. Each changes only its own files;
   interface, graphics, sound and gameplay read the simulation and hand in commands, never more. No milestone of the
   [simulation](docs/roadmap.md#1-the-simulation-every-milestone) is ever dropped.

## Steps for every task

1. **Look:** read the code it touches and the matching rules, and find its workstream and milestone in the [roadmap](docs/roadmap.md). Check documents against the code; the code is right.
2. **Plan:** say what changes, what could break and how it will be tested.
3. **Agree first** on: architecture, vehicle feel, packages, project settings, scenes, visual design, app identity, signing. When the
   owner asked to see or approve something first, stop there until they answer. A step is done only when it really is.
4. **Build** the smallest change that does the job, in the style of the code around it.
5. **Test** as the [testing rules](.claude/rules/testing.md) say.
6. **Write it down,** in the same change (see below).
7. **Report** what changed, what ran, what did not run, and what is left.

## What to write down

| Change | Where |
|---|---|
| Anything a player or developer notices | `CHANGELOG.md` |
| How the code is built | `docs/architecture.md` |
| A choice others could question | `docs/architecture-decisions.md` |
| A shortcut or weakness, new or solved | `docs/technical-debt.md` |
| A measurement | `docs/performance.md` and `docs/results` |
| A finished step of the plan | `docs/roadmap.md` |

New material from others goes in `THIRD_PARTY_NOTICES.md`, with its licence. Each fact has one home; other documents
link to it. Mark facts as **measured**, **from the code** or **assumed**.

## Git

- `main` belongs to the owner: AI sessions commit, merge or push only when the owner asks. Contributors use pull requests.
- This repository is **public**, on purpose. No addresses, keys, passwords, personal settings or private paths, and no
  bought or restricted assets.
- Branches: `feature/...`, `fix/...`, `docs/...`, `perf/...`, and `trial/...` for experiments that are never merged. `main` always builds and
  passes the tests. Parallel work: [branches and folders](.claude/rules/workstreams.md#branches-and-folders).
- One subject per commit. Say what changed and why.
- Tag a state that was tested on a phone: `v0.2.0` and so on.
- Never rewrite history that was pushed.
