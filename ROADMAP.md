# Roadmap — Subterranean Spire (MVP em 4 semanas)

Status atual: **Semana 4 quase concluída** (jogo no ar em https://leozappi.itch.io/subterreane-spire; falta o build Windows no itch).
Última atualização: 2026-11-29.

Baseado na seção 5 da [GDD](Subterranean%20Spire%20-%20Game%20Design%20Document%20(GDD).pdf). Decisões tomadas depois da GDD estão em [AGENTS.md](AGENTS.md#scope-decisions).

Legenda: `[x]` pronto · `[ ]` pendente

---

## Semana 0 — Fundação ✅

- [x] Monorepo: `game/` (Unity 6) + `api/` (ASP.NET Core + PostgreSQL)
- [x] Cliente do leaderboard no jogo: health check, fallback local, fila offline com sincronização
- [x] API: `/health`, `GET /scores`, `POST /scores` com rate limit, validação de plausibilidade e dedup por `runId`
- [x] Pacotes Unity: 2D, Input System, uGUI

## Semana 1 — Base Unity & Controles ✅

- [x] Cena 2D com Pixel Perfect Camera (320x180, 16 PPU)
- [x] Tilemap do porão (sala 20x11, placeholder)
- [x] Movimento WASD em 8 direções com inércia e deslize nas paredes
- [x] Tiro nas setas (4 direções) com inércia herdada pelo projétil
- [x] Teclas opostas: a última pressionada vence
- [x] Herói (criança com estilingue) com animações idle + andar em 3 direções

## Semana 2 — Salas, Inimigos & Itens ✅

- [x] `HealthSystem` com i-frames e piscar ao tomar dano
- [x] Inimigos: Chaser, Ranged Shooter, Charger/Dasher (variantes Elite a partir do andar 5)
- [x] `RoomController`: portas travadas até limpar a sala
- [x] `WaveSpawner`: spawns procedurais por andar
- [x] 12–15 layouts de sala feitos à mão (prefabs de Tilemap)
- [x] Escolha de item ao limpar a sala (ScriptableObject)
- [x] Descida de andar (1 sala por andar) com dificuldade crescente

## Semana 3 — Pontuação, Game Feel & UI ✅

- [x] `ScoreSystem`: pontos por abate e por sala, bônus de sala sem dano
- [x] Combo: 1.0x → 5.0x (+0.2 por abate, +0.5 sala sem dano, −0.2 a cada 4s, zera ao ser atingido)
- [x] HUD: pontuação, combo, andar, corações de vida e de escudo
- [x] Telas: Menu, Game Over (resumo da run)
- [x] Game feel: partículas, screen shake, flash de acerto
- [x] SFX e trilha em loop

## Semana 4 — API & Publicação

- [x] Deploy da API (Render / Railway / Fly.io) com HTTPS
- [x] Tela de Pódio / Leaderboard (top 3 em destaque + posição do jogador)
- [ ] Build WebGL e Windows publicados no itch.io
- [x] Repositório público no GitHub com README

---

## Pós-MVP

- Salas de Elite / Guardião a cada 5 andares
- Vários cômodos por andar
- Obstáculos: blocos destrutíveis, espinhos, buracos
- Polimento: hitstop, mais partículas
- Arte final no Aseprite (substituindo os placeholders)
