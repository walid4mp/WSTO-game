# Project architecture

## Principles

- **Everything is generated at runtime.** The only scene (`Boot.unity`) is empty. `App` starts itself through
  `[RuntimeInitializeOnLoadMethod]` and builds the camera, audio, particles, UI and each map in code. This keeps
  the repository free of imported art and makes every object reviewable as C#.
- **Rules are separate from Unity.** `WSTO.Logic` has `noEngineReferences: true`. Progression, rewards, missions,
  achievements, the roster, localisation strings, Arabic shaping, room codes, race standings and chat filtering
  live there, so they can be unit-tested outside Unity and reused by a server.
- **Offline first, honest about it.** Networking goes through interfaces (`INetworkSession`, `IChatService`,
  `IVoiceService`). The shipped implementations are local only and say so in the UI.

## Assemblies

| Assembly | Folder | References | Content |
| --- | --- | --- | --- |
| `WSTO.Logic` | `Scripts/Logic` | none (no UnityEngine) | Rules and data |
| `WSTO.Runtime` | `Scripts/Runtime` | Logic, uGUI, URP | The game |
| `WSTO.Editor` | `Scripts/Editor` | Runtime, URP | Project setup, Android build |
| `WSTO.Tests.EditMode` | `Tests/EditMode` | Logic, NUnit | Unit tests |

`WSTO_URP` is defined through `versionDefines` when the URP package is present. Without URP the game falls back
to built-in shaders (`Mat.cs`).

## Runtime folders

| Folder | Main types | Notes |
| --- | --- | --- |
| `Core` | `App`, `Loc`, `SaveSystem`, `GameConfig`, `QualityManager`, `Palette`, `Haptics`, `CoroutineHost`, `GameObjectPool` | `App` owns services and the flow splash → menu → match → results. The profile is JSON in `Application.persistentDataPath/wsto_profile.json`, written atomically. |
| `Rendering` | `Mat`, `Shapes`, `FX` | Cached instanced materials (URP Simple Lit / Unlit), procedural meshes (cone, torus, hemisphere, star, sky dome) and pooled particle systems (confetti, puffs, splashes, stars, tears, hearts, sparks). |
| `Characters` | `BirdBuilder`, `BirdRig`, `BirdAnimator`, `BirdMotor`, `BirdAgent` | A bird is built from primitives (body, belly, head, eyes with lids and brows, two-part beak, crest, wings, tail, legs) plus accessories. `BirdAnimator` is fully procedural (no Animator controllers): locomotion, air, dive, tumble, squash and stretch, blinking, expressions and emotes. `BirdMotor` is a Rigidbody controller with coyote time, jump buffering, dive, knockback, tumble, slippery/bouncy/conveyor surfaces and moving-platform carry. `BirdAgent` ties model, motor, brain, respawn and falls together. |
| `Gameplay` | `ThirdPersonCamera`, obstacles | Orbit camera with collision and showcase mode. Obstacles: moving platforms, rotators, pendulums, bumpers, falling tiles, trigger zones, foam cannons, bobbers. |
| `World` | `EnvironmentKit`, `RaceCourseBuilder`, `ArenaBuilders` | Crazy Island sky, sea, islands, clouds, palms; the race course; the Party Room, Hide & Seek garden, Prank War arena and the menu podium. Static geometry is batched with `StaticBatchingUtility`. |
| `AI` | `RaceBotBrain`, `LobbyBotBrain`, `HiderBotBrain`, `SeekerBotBrain`, `PrankBotBrain`, `PodiumBrain`, `IdleBrain` | Brains return a `BirdInput` each physics step, exactly like the player's `PlayerBrain`. Race bots follow waypoints, time moving platforms, retry after falls and respawn if stuck. |
| `Modes` | `GameModeBase`, `CrazyRaceMode`, `PartyRoomMode`, `HideAndSeekMode`, `PrankWarMode` | A mode builds its world, spawns members, runs the countdown and returns a `MatchOutcome` plus result rows. |
| `UI` | `UIKit`, `UIRoot`, `UIScreen`, `HudScreen`, menu screens, touch controls | uGUI built in code at 1920×1080 reference resolution with safe-area support. Screens are rebuilt when the language changes. RTL layouts mirror horizontally. |
| `Audio` | `Synth`, `AudioManager` | All sound effects and music are synthesized at startup (original, no licences needed). Music is generated on a worker thread. |
| `Net` | `INetworkSession`, `OfflineSession`, `IChatService`, `LocalChatService`, `IVoiceService`, `UnavailableVoiceService`, `Moderation`, `WhstoApiClient` | See [MULTIPLAYER_SETUP.md](MULTIPLAYER_SETUP.md) and [BACKEND_INTEGRATION.md](BACKEND_INTEGRATION.md). |

## Flow

```
Boot scene ─► App.Boot() ─► SplashScreen ─► App.EnterMenu() (menu podium + preview bird)
   MainMenu ─► ModeSelect ─► MatchmakingScreen (OfflineSession.QuickMatch fills bots)
            ─► RoomScreen (local private room: code, bots, mode, ready, countdown)
            ─► Party Room (portals start any mode)
   App.StartMatch(setup) ─► LoadingScreen ─► mode.Begin() ─► HudScreen
   mode.Finish(outcome, rows) ─► App.FinishMatch ─► ProfileOps.ApplyMatch + save ─► ResultsScreen
```

## Physics notes

- Birds use layer 2 (Ignore Raycast) so ground checks and the camera ignore other birds.
- Rotation is frozen on the Rigidbody; tumbling is visual only, so a bird can never get stuck on its back.
- Every map has a kill height. Falling plays a splash and respawns the bird at its last checkpoint or spawn
  after about one second. Falls are counted for funny stats and missions but never cost rewards.

## Performance choices for Android

- One shared material per colour (GPU instancing), static batching for scenery, pooled particles, pooled audio sources.
- No post-processing or HDR; MSAA only on High (2x). Shadows, render scale (0.75/0.9/1.0) and texture mip limit depend on the quality preset.
- `QualityManager` picks Low/Medium/High from device memory and CPU count (Auto) and sets 30 or 60 FPS.
- Physics at 40 Hz on Low, 50 Hz otherwise.

## Adding content

- **A bird**: add a `BirdDefinition` to `Roster.Birds` plus `bird.<id>.title/desc` strings in `StringTable`.
- **A cosmetic**: add a `CosmeticItem` and a builder case in `Accessories.Apply` (`BirdBuilder.cs`).
- **An emote**: add an `EmoteDefinition`, an `Emote` enum value, its animation in `BirdAnimator`, and a case in `HudScreen.EmoteFromId`.
- **A mode**: subclass `GameModeBase`, add a `GameModeId`, and a case in `App.StartMatchRoutine`.
