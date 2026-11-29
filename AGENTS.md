# AGENTS.md

Subterranean Spire: top-down pixel-art roguelite arcade (Unity 2D, C#) with a global score podium served by its own API. Full design in `Subterranean Spire - Game Design Document (GDD).pdf`; decisions below override the GDD where they differ.

Progress lives in [ROADMAP.md](ROADMAP.md): when you finish a roadmap item, tick its box and update the status line in the same commit.

## Layout

- `game/`: Unity 6 project (editor 6000.6.11f1; packages: 2D feature set, Input System, uGUI). Scripts in `game/Assets/Scripts/`.
- `api/`: ASP.NET Core Minimal API (.NET 10) + PostgreSQL (raw Npgsql, schema created on startup in `Program.cs`).
- `game/Assets/Scripts/Shared/ScoreContracts.cs`: DTOs shared by both. The API links this file (`<Compile Include>`), so there is one source of truth.

## Commands

```sh
dotnet test api/SubterraneanSpire.slnx   # build + API tests
docker compose up --build                # Postgres + API on http://localhost:8080
```

Unity code can only be compiled by opening `game/` in the Unity Editor.

## Rules

- **Shared DTOs**: C# 9 only (Unity); no records, no file-scoped namespaces. Public camelCase **fields**, not properties, because Unity `JsonUtility` serializes fields only and the names are the JSON keys. JSON lists are wrapped (`ScoreList { items }`) because `JsonUtility` can't parse top-level arrays. The API sets `IncludeFields = true`.
- **Unity networking**: coroutines + `UnityWebRequest`, no `async`/threads (WebGL target). Persist with `PlayerPrefs` (works on WebGL without manual FS sync).
- **Leaderboard**: game code talks to `LeaderboardManager` only. Health check (`GET /health`) picks `HttpLeaderboardService` or `LocalFallbackLeaderboardService`; failed submits go to a PlayerPrefs queue that is flushed on the next successful health check. Every run has a client `runId` GUID; the API dedups on it (`ON CONFLICT DO NOTHING`).
- **Score validation** (`api/.../ScoreRules.cs`): rate limit (10/min per IP) + sanity caps from config. Any change there needs a test in `SubterraneanSpire.Api.Tests`.
- **Input**: Input System package (`Keyboard.current`, `InputAction`), never legacy `UnityEngine.Input`.
- **UI**: uGUI (Canvas + TextMeshPro) for HUD and menus, not UI Toolkit.
- **Art pipeline**: placeholder sprites are text grids in `game/ArtSource/*.py` (run with `python`, writes PNGs into `Assets/Art/`). `Spire → Build Placeholder Room Scene` (`Assets/Scripts/Editor/RoomSceneBuilder.cs`) slices/imports them and rebuilds `Assets/Scenes/Room.unity`. Sprite animation is code-driven (`HeroAnimator`), not Animator.
- **Audio pipeline**: placeholder SFX + music loop are synthesized by `game/ArtSource/sfx.py` (stdlib only, writes WAVs into `Assets/Audio/`); the room builder wires them. Run it before the builder.
- Gameplay data (items, enemies, floor scaling) goes in ScriptableObjects; systems talk through C# events (ScoreSystem, HealthSystem -> HUD/audio/game feel).
- Keep it small: no abstractions with one implementation besides `ILeaderboardService`, no new dependencies for what a few lines do.

## Scope decisions

- **MVP**: 1 room per floor (floor index = room index). Multi-room floors and Elite/Guardian rooms every 5 floors are **Post-MVP**.
- **Rooms**: 12–15 hand-made layouts as text grids in `game/ArtSource/rooms.txt`, turned into Tilemap prefabs by the room builder; central trapdoor opens when the room is clear. Enemy spawns and rewards procedural per floor.
- **Enemies (MVP)**: Chaser, Ranged Shooter, Charger/Dasher; stronger variants from floor 5 in normal rooms.
- **Controls**: WASD moves (8 directions, wall sliding); arrow keys shoot (4 directions, projectile inherits part of player velocity).
- **Combo**: starts 1.0x, +0.2x per kill, +0.5x for a no-hit room, cap 5.0x, -0.2x every 4s without a kill (paused while no enemies are alive), reset to 1.0x on hit.
- **Health/shield HUD**: red hearts, then blue/grey shield hearts to their right; shield is consumed first.
- **Art**: 16x16 tiles, 16 PPU on every sprite and Tilemap, Filter Mode Point, Compression None, Pixel Perfect Camera. Dark desaturated floor, walls that read as collision, vibrant high-contrast player/enemies/projectiles.
