# ROADMAP

Milestones of the prototype, broken into steps. Tick a step only when its Definition of Done holds (`ai/rules/02-CODE_RULES.md` §8). The budget is wall-clock time with the agent; the actual time goes to `LOG.md`.

| Milestone | Content | Budget | Actual |
|---|---|---|---|
| M0 | Setup and docs | ½ day | ~1 h 05 m |
| M1 | Core mechanic playable with placeholder art | 1 day | ~25 min (core + tests) |
| M2 | Levels, solver and editor tool | ½–1 day | ~1 h (incl. 17 min generator compute, ~25 min lost to an MCP retry loop) |
| M3 | Meta: boosters, currency, lives, progress, ad/IAP/analytics stubs | 1 day | ~1 h |
| M4 | Juice, UI polish, WebGL build, README and gif | 1 day | ~2 h 50 m (gif waits for the published build) |

## M0 — Setup and docs
- [x] **M0.1** Environment check: Unity version, git identity, `.gitignore`/`.gitattributes`, Unity MCP package and `.mcp.json`, repo layout (root `rowgame/`, Unity in `sortgame/`), agent workspace.
- [x] **M0.2** Concept: market scan and 3 original concepts (`ai/research/`); Hourglass Sort chosen, named Sandflip (D06, D08).
- [x] **M0.3** Unity setup: template bloat removed; VContainer, PrimeTween and TMP Essentials added; asmdef layout and the `Hourglass.*` namespace; portrait, Linear colour space, company/product name; WebGL Gzip with decompression fallback and the `Portrait` 9:16 template.
- [x] **M0.4** Docs: `docs/GDD.md` and `docs/TEST_PLAN.md` (game-designer role), `docs/ARCHITECTURE.md`, `docs/AI_WORKFLOW.md`, README.
- [x] **M0.5** Filesystem guard registered in `.claude/settings.json` under autonomous mode (D07); self-test 44/44.

## M1 — Core mechanic
- [ ] **M1.1** Spec `ai/specs/01-core-model.md`. *Skipped deliberately:* the model was small enough that its EditMode tests served as the spec. Recorded as a deviation from `01-PIPELINE.md` §2.
- [x] **M1.2** `Core` model + EditMode tests (SandBoard, GameSession, solver, generator, codec).
- [x] **M1.3** Board view + presenter + input (touch and mouse), win and fail popups.
- [ ] **M1.4** Playable loop of the 3 tutorial levels without text walls: implemented (solver-driven hand) and smoke-tested by the agent through MCP. **Waiting for a manual playtest.**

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
- [x] **M3.5** `IAnalytics` with all planned events, plus a DEV panel (ads/IAP/time cheats, live event log).

## M4 — Juice, polish, WebGL, README
- [x] **M4.1** Juice: pour/flip/complete tweens, Shuriken particles, procedural sounds, haptic stub.
- [x] **M4.2** UI polish at 1080×1920; other aspect ratios checked in M11.3.
- [x] **M4.3** WebGL build: 10.75 MB (wasm 7.7 MB gz, data 3.2 MB gz), desktop 9:16 check in a browser, local `gh-pages` branch prepared.
- [ ] **M4.4** README final: play link written (Pages URL); gif pending until the build is published.
## M6 — Feel pass
- [x] **M6.1** Faster pours, tap buffer, wider hit zone, swipe-to-flip.
- [x] **M6.2** Juice: grain stream, flip hang + shake, cap snap, combo chime, last-moves tick, star stamps, coin fly + roll-up, win confetti, ASMR pour sound.
- [x] **M6.3** Input robustness found by the browser check: stale UI hover, lost taps per frame.
- [ ] **M6.4** Playtest on a real phone (manual).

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
- [ ] **M9.3** Listening check by ear (volumes and choices were picked from measurements).

## M10 — UI style to match the 2.5D board
- [x] **M10.1** Background with depth: warm bokeh that drifts, a vignette; wooden shelves under the rows and contact shadows.
- [x] **M10.2** Buttons with volume (drop shadow + baked bevel), no new textures.
- [x] **M10.3** Map nodes with the same depth.

## M11 — Debts
- [x] **M11.1** Hint cost: solver ~9x faster, stored shortest solutions make hints on the solution path instant.
- [x] **M11.2** Late curve re-tuned (L25–26 floor 19, L28 breather, finale 25 moves).
- [x] **M11.3** Aspect ratios checked in the editor: tablet 3:4, tall phone 9:20, portrait 9:16 (`docs/media/aspect-ratios.jpg`); the board's top inset raised so the coins pill never overlaps a glass on tablets.

## M12 — Meta hub (spec 09) — closed 2026-11-28
- [x] **M12.1** Meta services, engine-free and tested with a fake clock: local day, 7-day calendar, daily quests, Sand Jar, Sand Sprint, Level of the Day, free gifts, starter offer; save v2.
- [x] **M12.2** Hub UI: one counter strip, Shop / Home / Events tabs with badges. Home is one hero object and one action (the chapter's sand-art bottle, "Level N"); the level path became an overlay (D21).
- [x] **M12.3** Hooks: quests from pours, flips, filled glasses, boosters and wins; jar and sprint on wins, sprint reset on a lost life; starter offer after L10; IAP products for the jar and the starter pack; analytics events of spec 09.
- [x] **M12.4** Level of the Day as a side mode next to the lab (D22): free, no lives or stars, boosters cost as usual; reward and streak on a win.
- [x] **M12.5** Own Level of the Day pool: 14 levels from mid-curve rows (`DailyCurve`, seeds from 900 000), min 12–20 moves, generated in 78 s, stored solutions, assigned to the config; content tests (D22).
- [x] **M12.6** UI illustrations: 24 images generated in ChatGPT from `ai/art/ORDER-01-chatgpt.md`; the agent checked them (alpha, margins, no text, readable at 96 px), cut the icon sheets, and wired 32 sprites through `UiArt` (`Hourglass > Art > Import UI Art`) with the procedural icons as fallback; app icon and key art in `docs/media/`.

## M12.7 — Painted UI kit
- [x] **M12.7** Frames (order 02) and the rest of the kit (order 03 v2) generated from reference images, 9-sliced; the hub, HUD, popups and the level map redesigned around them; buttons take their painted frame by role. Then a readability pass (counters, centred labels, green main buttons) and the order 04 glyphs, so no procedural icon is left.
- [x] **M12.8** Close: independent review of M12.5–M12.7 (REQUEST_CHANGES, 1 blocking + 5 SHOULD fixed, `ArtIdsTests` added), EditMode 186/186, WebGL rebuilt (13 MB: wasm 7.7 MB, data 5.1 MB) and checked locally, `gh-pages` updated.

## D24 — Release-grade code
- [x] **D24.1** `GameFlow` depends on `IAds` / `IIap` only; simulated-SDK controls in `IAdsDebug` / `IIapDebug`, passed explicitly by the root (null with a real SDK).
- [x] **D24.2** Size limits in 02-CODE_RULES §2a and the `CodeSizeTests` gate with a shrink-only debt list (D25).
- [x] **D24.3** `GameFlow` split into single-purpose flows (D26): 2,509 lines in two partial files → about twenty classes of at most 262 lines; constructor 19 → 8 parameters.
- [x] **D24.4** A save that survives a damaged value and a downgrade (D27): checksummed records, a backup of the last readable save, a held slot for a newer build's save, an unreadable-save slot, migration, a startup toast and `save_recovered`.
- [x] **D24.5** Win chimes and flying coins stop when the player leaves the level; the chest's coins and "bottle full" news stop when a level starts (02-CODE_RULES §5).
- [x] **D24.6** Hint searches spread over frames (D28): resumable `SolverRun`, `HintFinder` slices of about 8 ms, cancelled by any move; the solver split by job.
- [ ] **D24.7+** Candidates in DECISIONS D24, each shrinking `CodeSizeDebt`: solving spread over frames; one source of the board rules; `HubScreen`, `GlassView`, `BoardView`, `DailyMeta` and the other listed files.

## Next
- [x] **M8 (spike)** Density (D16, D20, spec 08): rules in Core with tests, the generator's "needs the slide" constraint, 5 lab levels (all unsolvable with classic rules), liquid visuals, lab mode behind the DEV panel. Kill criterion 1 not met; criterion 2 waits for a playtest.
- [ ] **M8.1** Playtest the lab levels (manual) and decide: a content chapter after L30, or remove.
- [ ] **M5 (proposed)** Android port: safe area, back button, save on pause, real vibration, icon, AAB settings, hint cost on low-end phones. iOS only with a Mac or cloud build.
