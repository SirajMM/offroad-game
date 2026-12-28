# Android build

Today only a **test build** exists. There is no release build yet.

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
- [ ] A look at the `INTERNET` permission, which the test build has and the game does not use
- [ ] The store's rules at that time, target version included

All native libraries in the test build are aligned to 16 KB pages.

## Proposed profiles

| | Development | Release |
|---|---|---|
| App ID | the final one with `.dev` | the final one |
| Signing | debug key | release key |
| Self-driving tests | in | out |
| File | APK | AAB |

## iOS

Not possible on the current computer. It needs Unity's iOS module, a Mac with Xcode, and an Apple developer account.
