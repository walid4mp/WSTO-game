# Building the Android APK

No APK has been produced yet. The environment used to write this code had no Unity licence, so the Unity
Editor could not be started. Use one of the two routes below.

## Requirements

- Unity **2022.3.62f1** (2022.3 LTS) with the **Android Build Support** module (includes OpenJDK, Android SDK and NDK).
- A Unity licence (Personal is fine for a prototype).
- An Android phone with Android 7.0 (API 24) or newer and a 64-bit (ARM64) CPU.

## Route 1: Unity Editor on your computer

1. Open `CrazyBirdParty` in Unity Hub with 2022.3.62f1.
2. Wait for the first import. The setup script runs once automatically; you can rerun it with **WSTO > Setup Project**.
   It configures:
   - scene `Assets/WSTO/Scenes/Boot.unity` in the build list
   - company `WSTO`, product `WSTO Crazy Bird Party`, package `com.whsto.crazybirdparty`, version `0.1.0`
   - landscape only, IL2CPP, ARM64, minimum API 24, OpenGL ES 3 then Vulkan, linear colour
   - a URP asset tuned for mobile (`Assets/WSTO/Settings/WSTO_URP.asset`), assigned to every quality level
   - shader warm-up materials in `Assets/WSTO/Resources/ShaderWarmup` so runtime-created materials keep their shader variants
3. Press **Play** once in the editor to check the game starts.
4. **WSTO > Build Android APK** builds a debug-signed APK to
   `CrazyBirdParty/Builds/Android/WSTO-CrazyBirdParty.apk` (the first IL2CPP build takes 10 to 30 minutes).
5. Install it: `adb install -r CrazyBirdParty/Builds/Android/WSTO-CrazyBirdParty.apk`, or copy the file to the
   phone and open it (allow installs from unknown sources).

Command line (same result, no UI):

```
<Unity>/Editor/Unity -batchmode -nographics -quit -projectPath CrazyBirdParty \
  -buildTarget Android -executeMethod WSTO.EditorTools.BuildScript.BuildAndroid \
  -wstoOutput Builds/Android/WSTO-CrazyBirdParty.apk -logFile -
```

### Release signing (optional)

Without a keystore the APK is debug-signed, which is fine for testing. For a signed build set these
environment variables before building (never commit them, see `.env.example`):
`ANDROID_KEYSTORE_PATH`, `ANDROID_KEYSTORE_PASS`, `ANDROID_KEYALIAS_NAME`, `ANDROID_KEYALIAS_PASS`.

## Route 2: GitHub Actions (GameCI)

The workflow `.github/workflows/android-build.yml` (`Android APK (Unity)`) runs only when started by hand.

1. Get a Unity licence file for CI by following GameCI's activation guide
   (<https://game.ci/docs/github/activation>).
2. In the GitHub repository, **Settings > Secrets and variables > Actions**, add:
   - `UNITY_LICENSE` (contents of the `.ulf` file)
   - `UNITY_EMAIL`
   - `UNITY_PASSWORD`
3. **Actions > Android APK (Unity) > Run workflow** on the branch you want.
4. Job 1 compile-checks the code and runs the logic tests (no licence needed). Job 2 builds the APK with
   `WSTO.EditorTools.BuildScript.BuildAndroid` and uploads it as the artifact `WSTO-CrazyBirdParty-apk`.

This workflow has not been run yet; the first run may need adjustments (for example disk space or GameCI version).

## Why not Expo EAS?

Expo EAS builds React Native apps. It cannot build Unity projects. The existing WHSTO Expo app
(`com.whsto.app`) is a separate product and is not touched by this repository. The game uses its own package id
`com.whsto.crazybirdparty`, so both apps can be installed side by side.

## Checking the code without a Unity licence

```
# Unity's reference assemblies, Roslyn and .NET runtime from the public unityci/editor image
UNITY_DATA=<path>/Editor/Data tools/verify/compile_check.sh
UNITY_DATA=<path>/Editor/Data NUNIT_DIR=<dir with nunit.framework.dll and nunitlite.dll 3.13.3> tools/verify/run_logic_tests.sh
```

The first script compiles `WSTO.Logic`, `WSTO.Runtime` (Android player and editor defines) and `WSTO.Editor`
against the real Unity 2022.3.62f1 assemblies. URP is replaced by a small API stub, so URP-specific editor
code is only type-checked against the members the stub declares.
