# Subterranean Spire

Top-down pixel-art roguelite arcade (Unity 2D) with a global score podium backed by its own API.
**Play:** [leozappi.itch.io/subterreane-spire](https://leozappi.itch.io/subterreane-spire) (browser) · Design: [Subterranean Spire - Game Design Document (GDD).pdf](Subterranean%20Spire%20-%20Game%20Design%20Document%20(GDD).pdf) · Progress: [ROADMAP.md](ROADMAP.md)

| Folder | What |
|---|---|
| `game/` | Unity 6 project (C#). Leaderboard client in `Assets/Scripts/Leaderboard/`. |
| `api/` | ASP.NET Core Minimal API (.NET 10) + PostgreSQL. |
| `game/Assets/Scripts/Shared/ScoreContracts.cs` | DTOs shared by both; the API links this file into its build. Keep it C# 9 compatible. |

## Game

WASD moves, arrow keys shoot. Clear the room, pick an item, drop through the trapdoor; every floor is harder. Kills build a combo (up to 5x) that multiplies your points; getting hit resets it.

1. Open `game/` in Unity Hub with editor **6000.6.11f1** (packages are already in `Packages/manifest.json`).
2. Placeholder assets come from scripts: `python game/ArtSource/hero_sprites.py`, `enemy_sprites.py` (need Pillow) and `sfx.py` (stdlib only). The generated files are committed, so this is only needed after editing them.
3. **Spire → Build Placeholder Room Scene** rebuilds `Assets/Scenes/Room.unity` (rooms, enemies, UI, audio, leaderboard). Press Play.

The leaderboard URL is `ApiUrl` in `Assets/Scripts/Editor/RoomSceneBuilder.cs` (set on `LeaderboardManager.baseUrl`); point it at `http://localhost:8080` to play against `docker compose`.

Leaderboard flow: health check (`GET /health`) picks `HttpLeaderboardService` or `LocalFallbackLeaderboardService`. Scores that fail to reach the API are queued in PlayerPrefs and re-sent on the next successful health check (boot, game over, opening the leaderboard). Each run has a `runId` GUID so re-sends never duplicate.

## API

```sh
docker compose up --build        # Postgres + API on http://localhost:8080
dotnet test api/SubterraneanSpire.slnx
```

| Endpoint | |
|---|---|
| `GET /health` | 200 when API and DB are up |
| `GET /scores?top=10` | `{ "items": [ScoreEntry...] }`, best first (top 1–100) |
| `POST /scores` | body `ScoreEntry` → `{ "rank": n }`. 400 if implausible, 429 if rate limited (10/min per IP). Same `runId` twice is a no-op. |

Config (`appsettings.json` or env vars, `__` for nesting):

- `ConnectionStrings__Default`: Npgsql key-value format (`Host=...;Database=...;Username=...;Password=...`). Hosts that hand out a `postgres://` URL need it converted.
- `ScoreCaps__MaxPointsPerFloor`, `ScoreCaps__MinSecondsPerFloor`: sanity caps; tune once the scoring formula is final.
- `Cors__Origins__0`, `Cors__Origins__1`...: allowed browser origins (itch.io WebGL runs on `https://html-classic.itch.zone`).

- `ConnectionStrings__Default` also accepts a `postgres://user:pass@host:port/db` URL (what Render hands out); it is converted on startup.

### Deploy (Render)

[`render.yaml`](render.yaml) is a Blueprint for the API (Docker, free plan) plus a free Postgres:

1. Render Dashboard → **New → Blueprint** → pick this repo → **Apply**.
2. Wait for the first deploy, then check `https://subterranean-spire-api.onrender.com/health` returns 200. If Render gives the service another URL, update `ApiUrl` in the room builder and rebuild the scene.

Free web services sleep after 15 minutes idle (the first request takes ~30 s; the game falls back to local scores and syncs later). Free Postgres databases are deleted after 30 days unless upgraded.

## Publishing (itch.io)

1. Unity: **File → Build Profiles** → Web → **Build** into `game/Build/Web/`; Windows → **Build** into `game/Build/Windows/`. For Web, set *Player Settings → Publishing Settings → Decompression Fallback* on (itch.io does not send the Brotli/gzip headers Unity expects).
2. itch.io → **Create new project** → Kind: **HTML**. Upload `game/Build/Web/` zipped and tick *This file will be played in the browser* (viewport 1280x720). Upload `game/Build/Windows/` zipped as a downloadable.
3. The API already allows the itch.io player origin (`https://html-classic.itch.zone`) in `Cors:Origins`.
