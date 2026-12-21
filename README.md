# WSTO Crazy Bird Party (prototype)

An original, funny 3D party game about clumsy birds, built with **Unity 2022.3 LTS + URP** in C#, Android-first.
You play **KIRO, the Crazy Secret Bird**, or one of six other original birds, on **Crazy Island**.

> **Status: playable-prototype source code. It has not been run in Unity or on a phone yet.**
> All C# compiles against the real Unity 2022.3.62f1 assemblies and the 22 logic unit tests pass (see
> [docs/TEST_REPORT.md](docs/TEST_REPORT.md)). No APK was built in this environment because building
> needs a Unity licence. Online multiplayer and voice chat are **not** available: matches are offline
> with AI bots, and the bots are always labelled **BOT**.

## What is in the game

| Area | Status |
| --- | --- |
| **Crazy Race**: sweepers, moving platforms, mushroom bouncers, falling tiles, pendulums, foam cannons, banana slide, checkpoints, finish line, podium, results | Implemented (offline, up to 8 birds) |
| **Party Room**: social lobby with dance floor, jukebox, trampolines, beach ball, slide tower, confetti button, wardrobe, portals into every game, dance battles, random crazy events | Implemented (offline) |
| **Hide & Seek**: garden with bushes, hay piles and crates; hide, sneak, seek, tag, jail; every 3rd round you are the seeker | Implemented (offline) |
| **Prank War**: two teams, prank boxes (pie, banana peel, whoopee cushion, confetti bomb), random events (rubber duck rain, wind, soap floor, bouncy floor) | Implemented (offline) |
| 7 original birds: Kiro, Zaza, Noumi, Pipo, Lola, Nox, Tamtam | Procedural models, built in code |
| Procedural animation: idle, walk, run, jump, fall, land, sneak, dive, tumble, swim, 10 emotes and dances, facial expressions | Implemented |
| Wardrobe (hats, eyewear, neck items), levels, XP, coins, daily missions, achievements, stats | Implemented, stored on the device |
| Menus: splash, loading, main menu, profile, bird select, wardrobe, mode select, matchmaking, private room, join room, friends, settings, results, rewards | Implemented (uGUI built in code) |
| English, French, Arabic (right-to-left) with a working language selector | Implemented |
| Audio: synthesized original sound effects and music loops, music/SFX/voice volume | Implemented (no third-party audio) |
| Text chat with quick phrases, mute, block, report | Local only (bots answer) |
| Online rooms, matchmaking with real people, voice chat | **Not available**: interfaces exist, see [docs/MULTIPLAYER_SETUP.md](docs/MULTIPLAYER_SETUP.md) |

Everything visual is generated at runtime (meshes, materials, particles, sky, UI sprites), so the project
has no imported art: no copied characters, maps or assets from other games.

## Open and play in the Unity Editor

1. Install **Unity 2022.3.62f1** (any 2022.3 LTS should work) with **Android Build Support**.
2. Open the `CrazyBirdParty` folder as a project. The first import downloads URP and generates `Library/`.
3. The editor script runs automatically once (or use **WSTO > Setup Project**). It creates
   `Assets/WSTO/Scenes/Boot.unity`, a URP pipeline asset, Android player settings and shader warm-up materials.
4. Open `Assets/WSTO/Scenes/Boot.unity` and press **Play**. The game creates itself; the scene stays empty.

Editor controls: **WASD** move, **Space** jump (hold for a higher jump), **Shift** or **F** dive,
**E** action/interact, **Ctrl** or **C** sneak, **right mouse drag** look, **Tab** chat, **Esc** pause/back.
On a phone: left thumb joystick, right side drag to look, round buttons for jump, dive and action.

## Build an Android APK

See [docs/BUILD_ANDROID.md](docs/BUILD_ANDROID.md). In short: **WSTO > Build Android APK** in the editor
writes `CrazyBirdParty/Builds/Android/WSTO-CrazyBirdParty.apk`, or run the manual GitHub Actions workflow
`Android APK (Unity)` after adding the `UNITY_LICENSE`, `UNITY_EMAIL` and `UNITY_PASSWORD` secrets.

## Repository layout

```
CrazyBirdParty/                  Unity project
  Packages/manifest.json         URP 14, uGUI, Test Framework
  ProjectSettings/               Unity fills in the rest on first open
  Assets/WSTO/
    Scripts/Logic/               Pure C# rules (no UnityEngine): progression, missions, roster, strings, Arabic shaping, room codes
    Scripts/Runtime/             Game: Core, Rendering, Characters, Audio, Gameplay, World, AI, Modes, UI, Net
    Scripts/Editor/              Project setup + Android build script
    Tests/EditMode/              NUnit tests for the Logic assembly
    Resources/wsto_config.json   Public client config (no secrets)
tools/verify/                    Compile check and logic tests without a Unity licence
docs/                            Architecture, build, backend, multiplayer, test report
.github/workflows/android-build.yml
```

## Documentation

- [docs/PROJECT_ARCHITECTURE.md](docs/PROJECT_ARCHITECTURE.md): how the code is organised
- [docs/BUILD_ANDROID.md](docs/BUILD_ANDROID.md): APK builds, locally and in CI
- [docs/BACKEND_INTEGRATION.md](docs/BACKEND_INTEGRATION.md): what exists on the WHSTO backend and how the game uses it
- [docs/MULTIPLAYER_SETUP.md](docs/MULTIPLAYER_SETUP.md): what online play and voice need
- [docs/TEST_REPORT.md](docs/TEST_REPORT.md): what was verified, what was not, known issues

The WHSTO Expo mobile app is a separate project and is not touched by this repository.
