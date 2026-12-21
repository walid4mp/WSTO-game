# Test report

Date: 2026-12-21. Environment: Linux cloud container **without** Unity Editor licence, Android device or GPU.

## Summary

| Check | Result |
| --- | --- |
| C# compile: `WSTO.Logic` | **Passed** (0 errors) |
| C# compile: `WSTO.Runtime` with Android player defines (`UNITY_ANDROID`, `WSTO_URP`) | **Passed** (0 errors, 0 warnings) |
| C# compile: `WSTO.Runtime` with editor defines | **Passed** |
| C# compile: `WSTO.Editor` (setup + build script) | **Passed** (URP types checked against an API stub) |
| Logic unit tests (NUnit 3.13.3 via NUnitLite on .NET 6) | **Passed: 22 / 22** |
| Unity import, Play mode, scene setup script | **Not run**: no Unity licence here |
| Android APK build | **Not run**: no APK exists yet |
| On-device test (controls, performance, Arabic font) | **Not run** |
| Online multiplayer, voice | **Not applicable**: not implemented (offline with bots) |
| WHSTO API `/health` | **Not run**: `onrender.com` is blocked by this environment's network policy |

## How the compile check works

`tools/verify/compile_check.sh` uses the reference assemblies, Roslyn compiler and .NET runtime that ship inside
the public `unityci/editor:2022.3.62f1-base-3` image. It builds `UnityEngine.UI.dll` from the uGUI package source,
then compiles the project assemblies exactly as their `.asmdef` files define them. It proves the code compiles
against Unity 2022.3.62f1; it does not prove the game behaves correctly.

## Unit tests (22, all passing)

`CrazyBirdParty/Assets/WSTO/Tests/EditMode/LogicTests.cs`, also runnable in Unity's Test Runner (EditMode).

- Progression: XP curve, level-up with remainder, negative XP ignored, max level cap, reward caps, winners earn more, losers still earn, falls never reduce rewards
- Room codes: 500 generated codes valid, normalisation of case, spaces and dashes, ambiguous characters rejected
- Roster: at least 6 birds with unique ids, unknown id falls back to Kiro, every default cosmetic exists, prices are soft currency
- Localisation: every key has English, French and Arabic text; every key used by birds, cosmetics, emotes, achievements, missions and languages exists; `{0}` placeholders match across languages; fallback to English then the key
- Arabic shaping: initial/final forms and the lam-alef ligature; visual reordering keeps Latin words readable
- Profile: deterministic daily missions, progress cap, single claim, match stats and achievements, buying gated by level and coins
- Race standings ordering and time format; chat length limit and flood limit

One test initially failed because the test's own arithmetic was wrong (level 2 needs 142 XP, not 140). The test
was corrected; the game code was not changed.

## Manual test plan (to run in Unity and on a phone)

Editor (Play mode):
1. Splash appears, then the main menu with Kiro on the podium and the **OFFLINE MODE · bots** badge.
2. **PLAY > Crazy Race**: matchmaking lists you plus bots tagged [BOT]; 3-2-1-GO; reach the finish; results show placement, XP and coins; profile stats update.
3. Fall into the sea on purpose: splash, respawn at the last checkpoint within about 1 second.
4. **Party Room**: dance floor, jukebox (♦ near it), trampolines, beach ball, wardrobe, confetti button; walk into a portal to start a game.
5. **Hide & Seek** three times: the third round makes you the seeker (blindfold, then tag with ♦).
6. **Prank War**: pick up boxes, throw a pie, drop a banana, use the whoopee cushion; a crazy event every ~20 s.
7. Settings: switch to Arabic and French; every screen rebuilds; Arabic is right-to-left. Change volumes and quality.
8. Create Room: add/remove bots, change mode, ready, start. Join Room with `ABC123`: shows the offline message.
9. Chat: send a quick phrase, mute, block and report a bot; check the blocked list in Friends.
10. Rewards: claim a completed mission and an achievement; coins update.

Phone:
- Joystick, look drag, buttons respond on press; no stuck input after pausing.
- Frame rate on a low-end device (Auto picks Low: 30 FPS, no shadows, render scale 0.75).
- Arabic text renders with a system font (see known issues).

## Known issues and limitations

1. **Not run in Unity yet.** Runtime behaviour (layout sizes, physics tuning, bot navigation, camera feel) is
   unverified and will need tuning after the first Play-mode session.
2. **No APK.** Build with the steps in [BUILD_ANDROID.md](BUILD_ANDROID.md).
3. **Offline only.** No online rooms, real players, friends or voice. The UI says so wherever it matters.
4. **Arabic text** uses legacy uGUI `Text` with code-side shaping. Long Arabic lines that wrap may show the lines
   in the wrong order, and the font depends on the phone having an Arabic system font (most Android phones do).
   A TextMeshPro version with a bundled Arabic font would fix both.
5. **Symbols in the UI** use glyphs from the built-in font (Arial set). Emoji were avoided because they do not
   render with Unity's legacy text.
6. **Reports** are stored on the device until a moderation endpoint exists.
7. **Rewards are client-side** while offline. They must move server-side before any online economy.
8. **The GitHub Actions workflow has never run.** The first run may need adjustments.
9. **Models are procedural placeholders** made of primitives, not finished hand-made 3D models. They are
   original and consistent in style, but a 3D artist should replace or refine them for a commercial release.
10. Bots are deliberately imperfect (they fall, hesitate and goof around). Difficulty is not yet tuned per level.
