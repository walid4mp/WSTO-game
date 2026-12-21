# Multiplayer, chat and voice

## Current state

| Feature | State in this build |
| --- | --- |
| Quick match | Offline: fills the match with AI bots, each labelled **BOT** in matchmaking, nameplates, chat and results |
| Private room | Local: a room code is generated and shown, you add or remove bots, pick the mode, ready up and start. Nobody else can join yet, and the screen says so. |
| Join room by code | Validates the code format, then explains that joining needs online multiplayer |
| Friends | Explains that friends need a linked WHSTO account and online services; manages your blocked list |
| Party chat | Local: messages are filtered (length, masked words, flood limit); bots may reply and are marked BOT |
| Mute / block / report | Work locally. Reports are queued on the device (`PlayerPrefs`) because there is no moderation endpoint yet |
| Voice chat | Not available. The HUD shows "Voice: not configured" |

Online multiplayer has **not** been tested on any device, because it does not exist yet.

## Interfaces to implement

All in `Scripts/Runtime/Net`:

- `INetworkSession`: status, current `RoomState`, `CreateRoom`, `JoinRoom(code)`, `QuickMatch`, `LeaveRoom`,
  `SetReady`, `SetMode`, `AddBot`, `RemoveBot`, plus `RoomChanged` and `Error` events. `OfflineSession` is the
  current implementation. The UI already uses only this interface.
- `IChatService`: `Send`, `History`, `Received`. `LocalChatService` is the current implementation.
- `IVoiceService`: state, mic mute, volume, reason when unavailable. `UnavailableVoiceService` is the current one.

`App` creates these in `Awake()`. Swapping in online implementations, gated by `onlineMultiplayerEnabled` and
`voiceEnabled` in `wsto_config.json`, is the intended path.

## What a real online version needs

1. **A realtime game server.** Party physics with 4 to 8 players needs a host-authoritative or
   server-authoritative simulation at 20 to 30 Hz with client prediction. Options:
   - Unity Netcode for GameObjects + Unity Relay/Lobby (needs a Unity Gaming Services project), or
   - Photon Fusion (needs a Photon App ID), or
   - Mirror or FishNet with a dedicated server build hosted somewhere that supports UDP (Render web services do
     not expose UDP).
   The WHSTO API's Socket.IO and `/game-rooms` routes are a good fit for lobbies, invites and room codes, but not for
   the physics stream itself.
2. **Identity.** Players sign in with their WHSTO account (`/auth/login` and `/auth/refresh` are already wrapped
   in `WhstoApiClient`), and the game server verifies the access token.
3. **Reconnection.** Keep a seat for about 30 seconds after a disconnect, resume the same bird at its last
   checkpoint, and replace it with a bot (clearly labelled) if the player does not come back.
4. **Server-side rewards and moderation.** Results and reward grants come from the server. Chat goes through a
   server-side filter, and reports go to a moderation endpoint.

## Voice (LiveKit)

The WHSTO API already issues LiveKit tokens for its own voice rooms (`livekit-server-sdk`). For the game:

1. Add a backend route that issues a LiveKit token for a game room the caller belongs to (room name derived from
   the game room id). The LiveKit API key and secret stay on the server.
2. Add the LiveKit Unity SDK (`io.livekit.livekit-sdk`) to the project and implement `IVoiceService` with it.
3. Ask for microphone permission only when the player turns voice on, default to push-to-talk, and keep per-player
   mute and the global voice volume (already in Settings).
4. Test on at least two physical Android devices on different networks.

## Local test-room workflow (works today)

1. Main menu > **Create Room**.
2. Add bots with **+ Bot** (up to 8 birds), choose the mode with the mode button, tap **Not ready** to become ready.
3. **START** runs a 3-second countdown and starts the match with exactly those members.
4. After the match, **Play again** restarts the same private room setup.

## Online test checklist (for when online play exists)

- [ ] Two devices on different networks create, join by code and leave a room
- [ ] Ready states and the countdown stay in sync
- [ ] Positions, falls, checkpoints and finish order match on both devices
- [ ] Killing the app on one device: seat kept, then the bot takes over
- [ ] Chat, mute, block and report work across devices
- [ ] Voice: join, mute, volume, leaving; works with the screen off and after a phone call
- [ ] Rewards granted once, by the server
