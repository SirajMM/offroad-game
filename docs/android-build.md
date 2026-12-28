# Android build

Today only a **test build** is set up. There is no release configuration yet; see
[the proposal](#proposed-development-and-release-builds).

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

## Test build with Unity's own tools

1. In Unity Hub, add **Android Build Support** with its JDK, SDK and NDK to editor 6000.0.85f2.
2. In Unity, choose **Offroad > Build Android App (test)**. The app is written to `Build/offroad.apk`.
3. Install it: `adb install -r Build/offroad.apk`

This way has not been tried yet: those tools are not on the computer used so far.

## Test build with other tools

This is how every build so far was made, with JDK 21 and NDK 28.2. A build from a clean checkout took 4 min 40 s on
28 December 2026 and gave a 45 MB app.

`PhoneBuild` writes an Android project when `ANDROID_NDK` is set; Gradle then builds the app.

```bash
ANDROID_JDK=<JDK> ANDROID_SDK=<SDK with platform 36> ANDROID_NDK=<NDK> \
  <Unity 6000.0.85f2>/Editor/Unity -batchmode -projectPath . -buildTarget Android \
  -executeMethod Offroad.EditorTools.PhoneBuild.Build -logFile android.log
```

Then, in `Build/android`:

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

## After a build

The build writes its settings into the project, and Unity updates two of its own files. Discard them, or build from a
separate checkout:

```bash
git restore ProjectSettings Assets/Offroad/Settings/Pipeline.asset Assets/UniversalRenderPipelineGlobalSettings.asset
```

Two builds of the same code are not identical byte for byte. Note the commit, not the file.

## Settings

| | In the project | Set by the test build |
|---|---|---|
| App ID | not set | `com.offroad.prototype` |
| Name | `offroad-game` | `Off-road` |
| Company | `DefaultCompany` | the same |
| Version, code | 1.0, 1 | the same |
| Android versions | 23 and up, target automatic | 26 and up, target 36 |
| Code, processor | not set, ARM64 | IL2CPP, ARM64 |
| Graphics | automatic | Vulkan, then OpenGL ES 3 |
| Signing | none | Android debug key |
| Type | - | Development: self-driving tests can be started |

## Needed for a release

- [ ] Final app ID. It cannot change once the app is in a store
- [ ] Company and app name, icon
- [ ] A signing key, kept **outside** the repository with a safe copy
- [ ] A release build: no Development option, signed with that key, as an AAB. The Gradle project signs even its
      release type with the debug key today
- [ ] A version code that goes up with every upload
- [ ] The store's rules at that time, target version included

All native libraries in the test build are aligned to 16 KB pages.

## Release build: tried once

On 28 December 2026, from a separate checkout with the test code taken out ([proposal](testing.md)): the same settings
without Unity's Development option, then Gradle's `bundleRelease` and `assembleRelease`.

- It worked: an AAB, and an APK of 37 MB instead of 45 MB. Both are signed with the **debug** key, so no store takes them.
- Not debuggable. The `INTERNET` permission of the test build is gone; Unity adds it for development only.
- Neither test class is in it. Without the proposed change, `CheckMode` is.
- It was not installed on a phone.

## Proposed development and release builds

Not made yet. Two methods in the build script, with everything they need as input and nothing left behind in the
project or the editor:

| | Development | Release |
|---|---|---|
| App ID | the final one with `.dev`, so both fit on one phone | the final one |
| Unity's Development option | on | off |
| Self-driving tests | in | out |
| Frame timing figures | on | off |
| IL2CPP, ARM64, Vulkan then OpenGL ES 3 | yes | yes |
| Signing | Android debug key | release key |
| File | APK | AAB, and an APK for a last test on a phone |
| Debug symbols | - | kept with each release, not in Git |

- **Version name** from the Git tag (`v0.2.0` gives `0.2.0`). **Version code** from the number of commits on `main`, so it
  always goes up.
- **Signing:** path and passwords of the key come from environment variables at build time. The build stops with a clear
  message when they are missing. The key lives outside the repository, with a second copy in a safe place.
- **Settings:** the script puts project settings back after the build, so nothing shows as changed.

## iOS

Unity's iOS module (251 MB) exists for this Linux editor and can write an Xcode project. Building and signing the app
then needs a Mac with Xcode and an Apple developer account. Nothing for iOS has been tried yet.
