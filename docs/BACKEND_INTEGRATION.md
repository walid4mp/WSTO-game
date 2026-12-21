# Backend integration

## What was inspected (read-only)

Nothing on Render or in the WHSTO backend was changed: no deploys, environment variable edits, database
queries or migrations.

**Render** (through the Render API, workspace "WHSTO"):

| Service | Type | Details |
| --- | --- | --- |
| `whsto-api-new` | Web service, Node, free plan | Repository `walid4mp/WHSTO`, branch `claude/peaceful-franklin-ii3rac`; URL `https://whsto-api-new.onrender.com`; no health-check path configured |
| `WHSTO` | Static site | Web front end |

Reaching `onrender.com` from the build environment was blocked by its network policy, so the API's
`/health` endpoint has **not** been called. Free Render services sleep when idle; the first request can take
30 to 60 seconds.

**WHSTO backend source** (`apps/api` in `walid4mp/WHSTO`): Fastify 5, PostgreSQL with Drizzle, Redis,
Socket.IO, LiveKit server SDK, Firebase Admin, Stripe, Zod, Argon2 and rate limiting. Relevant routes:

| Route | Use |
| --- | --- |
| `GET /health` | `{ ok, service: "whsto-api", time }` |
| `POST /auth/login` `{ identifier, password, deviceName? }` | `{ user, accessToken, refreshToken, sessionId, expiresIn }`, or `{ mfaRequired, mfaToken }` |
| `POST /auth/refresh` `{ refreshToken }` | Rotating refresh tokens |
| `GET /auth/me` | Current user (Bearer token) |
| `/game-rooms`, `/game-rooms/code/:code`, join / leave / kick / lock / invite | Room management for WHSTO's **turn-based** games |
| `/games/:slug/...`, `/game-sessions/*`, `/me/game-stats`, `/leaderboards`, `/achievements`, `/me/xp` | Game catalogue, sessions, stats and XP for those games |
| Socket.IO (`handshake.auth.token`) | Realtime events for the social app and turn-based games |
| LiveKit token issuing (voice rooms) | Used by the WHSTO social app |

The existing game engines (chess, domino, quiz, party games) are turn-based. There is **no realtime 3D game
server** (no authoritative physics, no tick-based state sync). That is the main reason online play is not
enabled; see [MULTIPLAYER_SETUP.md](MULTIPLAYER_SETUP.md).

## What the game uses today

`WSTO.Net.WhstoApiClient` implements only `GET /health`, `POST /auth/login`, `POST /auth/refresh` and
`GET /auth/me`, using `UnityWebRequest` over HTTPS (plain HTTP URLs are refused). The UI only exposes the health
check (**Settings > Server > Check**). Login is implemented in the client class but not shown in the UI yet,
because a game account flow needs product decisions (WHSTO account required or optional, MFA screen, Google
sign-in). Tokens are kept in memory only and are never written to disk or source.

The server URL comes from `CrazyBirdParty/Assets/WSTO/Resources/wsto_config.json`:

```json
{ "apiBaseUrl": "", "onlineMultiplayerEnabled": false, "voiceEnabled": false, "maxPlayersPerMatch": 8 }
```

It ships **empty**, so the prototype makes no network requests. To try the health check against the
existing service, set `"apiBaseUrl": "https://whsto-api-new.onrender.com"` and rebuild. That URL is public and
not a secret. Never put API keys, database URLs, LiveKit secrets or Firebase service accounts in this file or
anywhere in the game: everything in an APK can be extracted.

## Rewards and anti-cheat

Offline, `ProfileOps.ApplyMatch` computes XP and coins on the device from the rules in
`WSTO.Logic.ProgressionRules` (capped at 400 XP and 150 coins per match). Coins only buy cosmetics, there is no
real-money store and nothing affects gameplay. When matches go online, rewards must be granted by the server
from the server's own match result, never from a number the client sends. Because `WSTO.Logic` has no Unity
dependency, the same rules can be ported or shared with a server.

## Suggested backend additions (not implemented, need your approval)

None of these exist yet. All are additive and would not touch existing tables or routes.

1. `GET /crazy-bird/profile` and `PUT /crazy-bird/profile/cosmetics`: cloud save for level, XP, coins, owned cosmetics (new table, one row per user).
2. `POST /crazy-bird/matches/:id/result`: called by the game server, not the client, to grant rewards.
3. `POST /crazy-bird/reports`: receives the player reports currently queued on the device (`Moderation.Report`).
4. A LiveKit token endpoint for game rooms, reusing the existing LiveKit setup (see MULTIPLAYER_SETUP.md).
5. A health-check path on the Render service (for example `/health`) so Render can detect a broken deploy.
