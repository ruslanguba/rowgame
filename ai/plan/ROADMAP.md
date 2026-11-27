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
- [x] **M4.2** UI polish at 1080×1920; other aspect ratios checked in M11.3.
- [ ] **M4.4** README final: play link written (Pages URL); gif pending until the build is published.
## M6 — Feel pass
- [x] **M6.1** Faster pours, tap buffer, wider hit zone, swipe-to-flip.
- [x] **M6.2** Juice: grain stream, flip hang + shake, cap snap, combo chime, last-moves tick, star stamps, coin fly + roll-up, win confetti, ASMR pour sound.
- [x] **M6.3** Input robustness found by the browser check: stale UI hover, lost taps per frame.

## M7 — Art (2.5D) — closed 2026-11-26
- [x] **M7.0** 2.5D spike: Blender renders the glass shell, posts, mask and cap as sprite layers (`tools/blender/render_hourglass.py`); `HourglassArt` + `Hourglass > Art` switch with the procedural fallback; before/after in `docs/media/spike-2.5d-before-after.jpg` (D15).
- [x] **M7.1** Art tuning: warmer matte wood, golden posts, half the glass haze (IOR 1.2), caps as holdouts so the glass foot stands on the bottom cap, shaded sand (cylinder light, grain, lit top edge), bluish glass for "wet" glasses. WebGL rebuilt, `gh-pages` updated.
- [x] **M7.3a** Volumetric content shader `Hourglass/SandContent`: one quad per glass, layers as front arcs of tilted circles, the top layer shows its top ellipse, side light follows the hourglass profile, contact shadows between colours, hairlines between same-colour units; pours tween per-unit amounts (D17).
- [x] **M7.3c–e** Lids hinge away from the other glass; pour over the lip (slumping surface, tongue, sheet); a real stream down to the sand; collar + lid split.
- [x] **M7.4** Close: independent review (APPROVE_WITH_NITS, 4 SHOULD fixed), docs, WebGL rebuilt (11 MB) and `gh-pages` updated; a WebGL-only shader bug found and fixed.
- [x] **M7.3b** Content motion: the landing sand piles into a cone and settles; after a flip the sand hangs at the top and runs through the neck unit by unit (a full glass just turns); the stream between glasses is a ribbon along the grains' ballistic arc; both top caps hinge open for a pour and drop shut after it.
- [ ] **M7.2 (deferred)** Art pipeline with Codex for the rest (background, UI icons, map): orders → deliveries → validation → integration.

## M9 — Sound pass
- [x] **M9.1** Authored CC0 clips for the lids and the landing sand through a `SoundBank`; the rest stays procedural; `CREDITS.md`.
- [x] **M9.2** Sounds follow the animation's cues (lid, stream start, landing, neck flow) instead of fixed delays.

## M10 — UI style to match the 2.5D board
- [x] **M10.1** Background with depth: warm bokeh that drifts, a vignette; wooden shelves under the rows and contact shadows.
- [x] **M10.2** Buttons with volume (drop shadow + baked bevel), no new textures.
- [x] **M10.3** Map nodes with the same depth.

## M11 — Debts
- [x] **M11.1** Hint cost: solver ~9x faster, stored shortest solutions make hints on the solution path instant.
- [x] **M11.2** Late curve re-tuned (L25–26 floor 19, L28 breather, finale 25 moves).
- [x] **M11.3** Aspect ratios checked in the editor: tablet 3:4, tall phone 9:20, portrait 9:16 (`docs/media/aspect-ratios.jpg`); the board's top inset raised so the coins pill never overlaps a glass on tablets.

## Next
- [ ] **M8 (timeboxed spike, 1–2 sessions)** Materials, direction A "Density" (D16): sand + two liquids that settle by density; rules in Core with tests; generator constraint "needs a slide-under"; 5 solver-validated levels; simple visuals. Kill criterion: the generator cannot produce levels that require the new move, or they do not play better. The rest of the idea (sieve neck, solutions, burner, cold) goes to the GDD as a content roadmap only.
- [ ] **M5 (proposed)** Android port: safe area, back button, save on pause, real vibration, icon, AAB settings, hint cost on low-end phones. iOS only with a Mac or cloud build.
