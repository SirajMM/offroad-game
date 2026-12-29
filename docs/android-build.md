# Android build

Two builds, both made by `AndroidBuild` in the editor code. There is no real release yet; see
[needed for a release](#needed-for-a-release).

| | Development | Release check: **not for distribution** |
|---|---|---|
| Menu: Offroad > Build Android | Development APK | Release check, AAB and APK |
| Method | `AndroidBuild.Development` | `AndroidBuild.ReleaseCheck` |
| Files in `Build` | `offroad-development.apk` | `offroad-release-check-NOT-FOR-DISTRIBUTION` `.aab` and `.apk` |
| App ID, for now | `com.offroad.prototype` | `com.offroad.prototype.releasecheck` |
| Name on the phone | WILDGRADE | WILDGRADE release check |
| Icon | A ridge with a tyre track; `AppIcon`, drawn by `tools/draw_icon.py` | the same |
| Version | 1.0 | 1.0-check |
| Unity's Development option: profiler, debug logs | On | Off |
| Self-driving tests | In | Out |
| Frame timing figures | On | Off |
| Signing | Android debug key | Android debug key |
| Same in both | IL2CPP, ARM64, Android 8 and up, target 36, Vulkan then OpenGL ES 3, ASTC, landscape | |

Both fit on one phone next to each other. The release check shows that a release **would** work: stores refuse the debug
key.

## Tools

The set that Unity Hub installs for editor 6000.0.85f2, from its own module list (`modules.json`), and nothing else:

| Tool | Version | Download |
|---|---|---|
| Android Build Support | same as the editor | 683 MB |
| OpenJDK | 17.0.18+8 | 122 MB |
| NDK | r27c (27.2.12479018) | 664 MB |
| SDK platforms | 36, used for the build; the Hub adds 34, 35 and 37.0 | 261 MB |
| SDK build tools | 36.0.0 | 64 MB |
| CMake | 3.22.1 | 22 MB |
| Command line tools | 16.0 | 166 MB |
| Platform tools, with `adb` | 37.0.1 | 9 MB |
| Gradle | 9.3.1 | comes with Android Build Support |

They live in the editor's own folder, under `Editor/Data/PlaybackEngines/AndroidPlayer`, so another Android Studio or JDK
on the computer does not matter. Older notes mention JDK 21 and NDK 28.2: a workaround used until 28 December 2026.

## Build

1. Install editor 6000.0.85f2 in Unity Hub with **Android Build Support** and, below it, **OpenJDK** and **Android SDK &
   NDK Tools**. The Hub shows Google's licence; read it before you accept.
2. In Unity, open Preferences > External Tools. The boxes for JDK, SDK and NDK **installed with Unity** must be ticked, as
   they are in a new installation.
3. Choose a build from the menu, or run it without a window. Close the editor first, or use a second checkout:

```bash
<Unity 6000.0.85f2>/Editor/Unity -batchmode -projectPath . -buildTarget Android \
  -executeMethod Offroad.EditorTools.AndroidBuild.Development -logFile build.log
```

4. Look for `ANDROIDBUILD Succeeded` in the log, then install: `adb install -r Build/offroad-development.apk`

After the build, the script puts all project settings back.

Two builds of the same code are not identical byte for byte. Note the commit, not the file.

### When it does not work

- **"JDK / SDK / NDK not found":** a tool is missing in the Hub, or a box in External Tools is not ticked. A message about
  a wrong NDK version means the same. Do not switch the version check off.
- **Unity Hub without a window** (3.x on Linux) cannot install modules; use its window or Unity's own command line tool.
- **Not enough memory:** Unity and Gradle together need up to 6.2 GB (measured). Close other programs.

## Last builds

29 December 2026, commits `f0f63ab`, `e536d77` and `37d92ae` (phases 1.2 to 1.4): all three without errors or warnings, 46, 37 and 37 MB,
test code only in the development app. That of phase 1.4 is a file of 59 MB with the same 45 MB in it: built over an earlier one, it has
empty space between its parts (measured). The table below is the last build that ran on a phone.

28 December 2026, commit `9652f46`, from a clean checkout on Linux, with only the tools listed above:

| | Development APK | Release check AAB | Release check APK |
|---|---|---|---|
| Time | 257 s, first import not counted | 128 s | 14 s, straight after the AAB |
| Errors, warnings | 0, 0 | 0, 0 | 0, 0 |
| Size | 45 MB | 37 MB | 37 MB |
| Test code | In | Not in | Not in |
| Debuggable, `INTERNET` permission | Yes, yes | Not looked at | No, no |
| Native libraries aligned to 16 KB | Yes | Not looked at | Yes |
| Signed with | Debug key | Debug key | Debug key |
| On a Galaxy S23 Ultra | Runs, [tests](testing.md#on-a-phone) pass | - | Starts and draws, no test code answers |

Afterwards Git showed no changed project files.

29 December 2026, commit `1d0c39f`, the candidate for phase 1.1, from a clean checkout:

| | Development APK | Release check AAB | Release check APK |
|---|---|---|---|
| Time | 129 s | 116 s | 13 s |
| Errors, warnings | 0, 0 | 0, 0 | 0, 0 |
| Test code | In | Not looked at | Not in |
| On the emulator | [Tests](testing.md) pass | - | Starts, saves, no test code answers |
| On a phone | **Not run** | - | **Not run** |
| SHA-256 begins with | `42e907d4bd7ed1b8` | `80ae04c9ffab5554` | `1413b5afdfb8c1c9` |

## Needed for a release

- [ ] Final app ID. It cannot change once the app is in a store. Development then uses the same with `.dev`
- [ ] Company and app name, icon
- [ ] **Version:** name from the Git tag (`v0.2.0` gives `0.2.0`), code from the number of commits on `main`, so it always
      goes up
- [ ] **Signing key,** kept outside the repository with a second copy in a safe place. Path and passwords come from the
      environment at build time; without them the build stops. Never in Git: `.gitignore` leaves key files out
- [ ] Notices of the parts built into the app ([third-party notices](../THIRD_PARTY_NOTICES.md))
- [ ] Debug symbols kept with each release, outside Git
- [ ] The store's rules at that time, target version included

## iOS

Unity's iOS module (251 MB) exists for this Linux editor and can write an Xcode project. Building and signing the app
then needs a Mac with Xcode and an Apple developer account. Nothing for iOS has been tried yet.
