---
paths:
  - "Assets/**"
  - "ProjectSettings/**"
  - "Packages/**"
---

# Unity rules

## Lifecycle

- `Awake` sets up the object itself; `Start` uses others. `FixedUpdate` is physics, `Update` input and picture,
  `LateUpdate` the camera.
- When something is built in code, connect it before it becomes active, as `TestTrack.BuildTruck` does.
- Undo in `OnDisable` or `OnDestroy` what was set up: events, created materials, meshes and textures.
- `OnApplicationPause` is the last sure moment on a phone. Save there.
- No `Find...`, `GetComponent` or `Camera.main` in code that runs every frame.

## Serialization

- Renaming a serialized field needs `[FormerlySerializedAs]`. Otherwise its saved value is lost without a warning.
- Do not rename or move a MonoBehaviour or ScriptableObject file without its `.meta` file; the class name must match the
  file name.
- Prefer `[SerializeField] private` in new code. Existing public fields can stay until their class is worked on.
- `[NonSerialized]` for public state that only exists while playing.
- Saved games: give the data a version number, and read missing or broken data without an error.

## Assets

- Commit, move and delete an asset and its `.meta` together. Never edit a GUID.
- Note source and licence of every outside asset in the README. Only licences that allow a public repository.
- Textures: power of two, no larger than needed, mipmaps on, ASTC on Android, read/write off.
- Models: LODs, no read/write, one material where possible. Sound: compressed, long pieces streamed.
- Git LFS starts with the first models, sound or files above 10 MB; see the decision in `docs/`.

## Scenes, settings, editor

- `TestTrack.unity` is made by `OffroadMenu`. Change the code, not the scene.
- "Create Test Scene", driving tests and Android builds change tracked files. Discard them unless they are the point.
- One Unity per checkout. Tests and builds run in a second checkout, never with a copied `Library`.
- New packages, a new Unity version and project settings need the owner's agreement and a branch of their own.
