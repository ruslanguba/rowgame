# ROADMAP

Milestones from the brief, broken into steps. Tick a step only when its Definition of Done holds (`ai/rules/02-CODE_RULES.md` §8). The budget is wall-clock time with the agent; the actual time goes to `LOG.md`.

| Milestone | Content | Budget | Actual |
|---|---|---|---|
| M0 | Setup and docs | ½ day | ~1 h 05 m |
| M1 | Core mechanic playable with placeholder art | 1 day | ~25 min (core + tests) |
| M2 | Levels, solver and editor tool | ½–1 day | ~1 h (incl. 17 min generator compute, ~25 min lost to an MCP retry loop) |
| M3 | Meta: boosters, currency, lives, progress, ad/IAP/analytics stubs | 1 day | ~1 h |
| M4 | Juice, UI polish, WebGL build, README and gif | 1 day | in progress |

## M0 — Setup and docs
- [x] **M0.1** Environment check: Unity version, git identity, `.gitignore`/`.gitattributes`, Unity MCP package and `.mcp.json`, repo layout (root `rowgame/`, Unity in `sortgame/`), agent workspace.
- [x] **M0.3** Unity setup: template bloat removed; VContainer, PrimeTween and TMP Essentials added; asmdef layout and the `Hourglass.*` namespace; portrait, Linear colour space, company/product name; WebGL Gzip with decompression fallback and the `Portrait` 9:16 template.
- [x] **M0.4** Docs: `docs/GDD.md` and `docs/TEST_PLAN.md` (game-designer role), `docs/ARCHITECTURE.md`, `docs/AI_WORKFLOW.md`, README.
- [x] **M0.5** Filesystem guard registered in `.claude/settings.json` under autonomous mode (D07); self-test 44/44.

## M1 — Core mechanic
- [ ] **M1.1** Spec `ai/specs/01-core-model.md`. *Skipped deliberately:* the model was small enough that its EditMode tests served as the spec. Recorded as a deviation from `01-PIPELINE.md` §2.
- [x] **M1.2** `Core` model + EditMode tests (SandBoard, GameSession, solver, generator, codec).
- [x] **M1.3** Board view + presenter + input (touch and mouse), win and fail popups.

## M2 — Levels, solver, editor tool
- [x] **M2.1** BFS solver in `Core`: solvable yes/no, minimum move count, node budget; tests.
- [x] **M2.2** Level data (`LevelEntry` + `LevelCatalog`) and an editor generator with seeded parameters (async editor job, D10).
- [x] **M2.3** Validator menu + `ShippedLevelsTests`: every shipped level is re-solved and its stored minimum checked.
- [x] **M2.4** 30 levels on the curve in `LevelCurve.cs` (re-tune of L25–30 proposed in GDD §13).

## M3 — Meta and monetization stubs
- [x] **M3.1** Economy in `Meta`: coins, booster inventory, 3 boosters, rewards; tests.
- [x] **M3.2** Lives with a timer refill (`IClock`); tests incl. a clock moving backwards.
- [x] **M3.3** Progress save (`ISaveStorage`, PlayerPrefs JSON) + level map.
- [x] **M3.4** Fakes: rewarded (continue / free booster / refill lives / double reward), interstitial (grace + cap + interval), IAP shop (no-ads, coin and booster packs).
- [x] **M3.5** `IAnalytics` with all brief events, plus a DEV panel (ads/IAP/time cheats, live event log).

## M4 — Juice, polish, WebGL, README
- [x] **M4.1** Juice: pour/flip/complete tweens, Shuriken particles, procedural sounds, haptic stub.
- [ ] **M4.2** UI polish at 1080×1920: done for portrait 9:16. **Other aspect ratios not checked yet.**
- [ ] **M4.4** README final: play link written (Pages URL); gif pending until the build is published.
## M6 — Feel pass
- [x] **M6.1** Faster pours, tap buffer, wider hit zone, swipe-to-flip.
- [x] **M6.2** Juice: grain stream, flip hang + shake, cap snap, combo chime, last-moves tick, star stamps, coin fly + roll-up, win confetti, ASMR pour sound.
- [x] **M6.3** Input robustness found by the browser check: stale UI hover, lost taps per frame.

## Next
- [ ] **M7** Art pipeline with Codex (orders → deliveries → validation → integration), 2.5D look via Blender renders.
- [ ] **M5 (proposed)** Android port: safe area, back button, save on pause, real vibration, icon, AAB settings, hint cost on low-end phones. iOS only with a Mac or cloud build.
