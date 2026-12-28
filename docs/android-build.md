# Android build

Two builds, both made by `AndroidBuild` in the editor code. There is no real release yet; see
[needed for a release](#needed-for-a-release).

| | Development | Release check: **not for distribution** |
|---|---|---|
| Menu: Offroad > Build Android | Development APK | Release check, AAB and APK |
| Method | `AndroidBuild.Development` | `AndroidBuild.ReleaseCheck` |
| Files in `Build` | `offroad-development.apk` | `offroad-release-check-NOT-FOR-DISTRIBUTION` `.aab` and `.apk` |
| App ID, for now | `com.offroad.prototype` | `com.offroad.prototype.releasecheck` |
| Name on the phone | Off-road | Off-road release check |
| Version | 1.0 | 1.0-check |
| Unity's Development option: profiler, debug logs | On | Off |
| Self-driving tests | In | Out |
| Frame timing figures | On | Off |
| Signing | Android debug key | Android debug key |
| Same in both | IL2CPP, ARM64, Android 8 and up, target 36, Vulkan then OpenGL ES 3, ASTC, landscape | |

Both fit on one phone next to each other. The release check shows that a release **would** work: stores refuse the debug
key.

## Tools

What editor 6000.0.85f2 asks for, from its own module list (`modules.json`), and what was used so far:

| Tool | Unity asks for | Used so far | Unity's download |
|---|---|---|---|
| Android Build Support | same version as the editor | installed | - |
| JDK | OpenJDK 17.0.18+8 | Temurin 21.0.13, labelled as 17 | 122 MB |
| NDK | r27c (27.2.12479018) | 28.2.13676358 | 664 MB |
| SDK platform | 36 | 36 | 66 MB |
| SDK build tools | 36.0.0 | 36.0.0 | 64 MB |
| CMake | 3.22.1 | a private copy | 22 MB |
| Command line tools | 16.0 | a private copy | 166 MB |
| Platform tools | 37.0.1 | installed | 9 MB |
| Gradle | 9.3.1, comes with Unity | the same | - |

**Recommended:** install Unity's own set through Unity Hub (about 1.1 GB). Every computer then has the same tools, and
the workarounds below are no longer needed. This also needs the Android SDK licences to be accepted.

## Build

> **Not tried yet.** The Android tools from Unity are not on the computer used so far. Every build until now was made
> [with other tools](#with-other-tools). The build script itself is tested.

1. Install editor 6000.0.85f2 in Unity Hub with **Android Build Support** and, below it, **OpenJDK** and **Android SDK &
   NDK Tools**. The Hub shows Google's licence; read it before you accept.
2. In Unity, open Preferences > External Tools and leave all "installed with Unity" boxes ticked.
3. Choose a build from the menu, or run it without a window. Close the editor first, or use a second checkout:

```bash
<Unity 6000.0.85f2>/Editor/Unity -batchmode -projectPath . -buildTarget Android \
  -executeMethod Offroad.EditorTools.AndroidBuild.Development -logFile build.log
```

4. Look for `ANDROIDBUILD Succeeded` in the log, then install: `adb install -r Build/offroad-development.apk`

Unity can use up to 5 GB of memory. After the build, the script puts all project settings back.

Two builds of the same code are not identical byte for byte. Note the commit, not the file.

## With other tools

This is how every build so far was made, with JDK 21 and NDK 28.2. A build from a clean checkout took 4 min 40 s on
28 December 2026 and gave a 45 MB app.

`AndroidBuild` writes an Android project when `ANDROID_NDK` is set; Gradle then builds the app.

```bash
ANDROID_JDK=<JDK> ANDROID_SDK=<SDK with platform 36> ANDROID_NDK=<NDK> \
  <Unity 6000.0.85f2>/Editor/Unity -batchmode -projectPath . -buildTarget Android \
  -executeMethod Offroad.EditorTools.AndroidBuild.Development -logFile android.log
```

Then, in `Build/offroad-development`:

1. Replace the NDK version `27.2.12479018` with yours in `launcher/build.gradle`, `unityLibrary/build.gradle` and
   `gradle.properties`.
2. Build with the Gradle that comes with Unity, 9.3.1:

```bash
JAVA_HOME=<JDK> ANDROID_HOME=<SDK> <JDK>/bin/java \
  -classpath <Unity 6000.0.85f2>/Editor/Data/PlaybackEngines/AndroidPlayer/Tools/gradle/lib/gradle-launcher-9.3.1.jar \
  org.gradle.launcher.GradleMain --no-daemon assembleDebug
```

The app is `launcher/build/outputs/apk/debug/launcher-debug.apk`.

- **JDK:** Unity accepts only JDK 17. The JDK 21 used so far was a folder of links whose `release` file says 17. That is a
  workaround; use a real JDK 17 where possible.
- **Editor settings:** this changes the JDK, SDK and NDK paths under Preferences > External Tools and leaves them changed.
- **Memory:** Unity used up to 5 GB.

## Last builds

28 December 2026, commit `7b8e3e4`, from a clean checkout, with JDK 21 and NDK 28.2:

| | Development APK | Release check APK | Release check AAB |
|---|---|---|---|
| Size | 44 MB | 36 MB | 36 MB |
| Test code | In | Not in | Not in |
| Debuggable, `INTERNET` permission | Yes, yes | No, no | Not looked at |
| Native libraries aligned to 16 KB | Yes | Yes | Not looked at |
| Signed with | Debug key | Debug key | Debug key |
| Installed on a phone | No | No | - |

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
