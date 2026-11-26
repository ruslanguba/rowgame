# ROADMAP

Milestones from the brief, broken into steps. Tick a step only when its Definition of Done holds (`ai/rules/02-CODE_RULES.md` §8). The budget is wall-clock time with the agent; the actual time goes to `LOG.md`.

| Milestone | Content | Budget | Actual |
|---|---|---|---|
| M0 | Setup and docs | ½ day | |
| M1 | Core mechanic playable with placeholder art | 1 day | |
| M2 | Levels, solver and editor tool | ½–1 day | |
| M3 | Meta: boosters, currency, lives, progress, ad/IAP/analytics stubs | 1 day | |
| M4 | Juice, UI polish, WebGL build, README and gif | 1 day | |

## M0 — Setup and docs
- [x] **M0.1** Environment check: Unity version, git identity, `.gitignore`/`.gitattributes`, Unity MCP package and `.mcp.json`, repo layout (root `rowgame/`, Unity in `sortgame/`), agent workspace.
- [ ] **M0.3** Unity setup:
  - remove template bloat (packages, TutorialInfo);
  - add packages: tween library, TMP essentials;
  - create the folder layout and asmdefs per `02-CODE_RULES.md` §1, and choose the root namespace;
  - Player settings: portrait only, colour space, company/product name;
  - WebGL settings: Gzip with decompression fallback, a 9:16 template;
  - compile green, an empty EditMode test green.
- [ ] **M0.4** Docs skeleton: `README.md` (pitch + placeholders), `docs/GDD.md` v1 (game-designer), `docs/TEST_PLAN.md` v1 (game-designer), `docs/ARCHITECTURE.md` v1, `docs/AI_WORKFLOW.md` skeleton.
- [ ] **M0.5** Filesystem guard: the user approves; register it in `.claude/settings.json`; the self-test passes.

## M1 — Core mechanic (placeholder art)
_Steps are detailed after M0.2. The shape:_
- [ ] **M1.1** Spec `ai/specs/01-core-model.md`: board state, moves, win/fail, undo stack.
- [ ] **M1.2** `Core` model + EditMode tests.
- [ ] **M1.3** Board view + presenter + input (touch and mouse), one hard-coded level, win and fail screens.

## M2 — Levels, solver, editor tool
- [ ] **M2.1** Solver (BFS/A*) in `Core`: solvable yes/no, minimum move count; tests.
- [ ] **M2.2** Level data (`LevelDefinition` + `LevelCatalog`) and an editor generator with seeded parameters.
- [ ] **M2.3** Validator: every shipped level is solved and its min moves stored; the test suite covers all levels.
- [ ] **M2.4** 25–30 levels on a difficulty curve (game-designer sets the curve; generator + validator produce it).

## M3 — Meta and monetization stubs
- [ ] **M3.1** Economy in `Meta`: soft currency, booster inventory, 2–3 boosters, rewards; tests.
- [ ] **M3.2** Lives with a timer refill (`IClock`); tests.
- [ ] **M3.3** Progress save (`ISaveStorage`) + level map/select.
- [ ] **M3.4** Services behind interfaces with fakes: rewarded (continue / free booster / refill lives), interstitial (frequency cap + grace period), IAP shop (no-ads, booster and coin packs).
- [ ] **M3.5** `IAnalytics` with all events from the brief, plus an on-screen debug panel (ads/IAP/time controls, event log).

## M4 — Juice, polish, WebGL, README
- [ ] **M4.1** Juice: move/merge/complete tweens, Shuriken particles, haptics and sound stubs.
- [ ] **M4.2** UI polish at 1080×1920, checked at several aspect ratios.
- [ ] **M4.4** README final: play link, gif, monetization and test-plan summary, AI workflow with numbers, architecture, how to build.
