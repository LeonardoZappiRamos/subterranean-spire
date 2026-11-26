# Subterranean Spire

Top-down pixel-art roguelite arcade (Unity 2D) with a global score podium backed by its own API.
Design: [Subterranean Spire - Game Design Document (GDD).pdf](Subterranean%20Spire%20-%20Game%20Design%20Document%20(GDD).pdf) · Progress: [ROADMAP.md](ROADMAP.md)

| Folder | What |
|---|---|
| `game/` | Unity 6 project (C#). Leaderboard client in `Assets/Scripts/Leaderboard/`. |
| `api/` | ASP.NET Core Minimal API (.NET 10) + PostgreSQL. |
| `game/Assets/Scripts/Shared/ScoreContracts.cs` | DTOs shared by both; the API links this file into its build. Keep it C# 9 compatible. |

## Game

1. Unity Hub → **Add → Add project from disk** → select `game/`, pick a Unity 6 LTS editor. Unity generates `ProjectSettings/` and `Packages/` on first open; commit them and the `.meta` files.
2. Package Manager: install **2D** (Sprite, Tilemap, Aseprite Importer, Pixel Perfect) and **Input System**.
3. Add `LeaderboardManager` to a persistent GameObject and set `baseUrl` (default `http://localhost:8080`).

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

Deploy (Render / Railway / Fly.io): Docker build with context = repo root and Dockerfile `api/Dockerfile`; container listens on 8080.
