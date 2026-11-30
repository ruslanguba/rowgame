# LOG — one entry per session

Append-only. A dry record of each session: the steps, what changed, how it was verified, what failed and how a check found it, and the time spent. Nothing about the user: no quotes, no paraphrases, no record of the user's requests, choices, approvals or remarks (AGENTS.md rule 9).

---

## Session 1 — 2026-11-26, ~03:50 → (in progress, 04:22 at last update)
**Tool:** Claude Code desktop (orchestrator), Unity MCP. **Steps:** M0.1 done, M0.2 concepts proposed.

**Agent did:**
- Inspected the folder, Unity version (found 6000.5.10f1 instead of the planned 6000.3 LTS), packages and git state (an existing clone of `ruslanguba/rowgame` with one commit from GitHub).
- Set the repo-local git identity, added `.gitattributes`, and committed the Unity template. Audited all commit metadata and file contents for the work email: clean.
- Added the Unity MCP package (pinned to the same commit as the reference project) and a portable `.mcp.json`.
- Moved this session's working directory so the project MCP config loads; `mcp__UnityMCP__*` tools appeared.
- Market scan of 2026 hybrid-casual puzzles (AppMagic-based sources), three original concepts with a recommendation (`ai/research/`).
- Studied the agent organisation of two earlier projects (read-only), proposed a structure, and revised it twice.
- Moved the git root to `rowgame/` and rebuilt the unpushed template commit so the Unity project sits in `sortgame/` from the start (`30fcfd2`).
- Wrote the agent workspace: `AGENTS.md`, `CLAUDE.md`, `ai/` rules and plan, three role wrappers, and the filesystem guard (not enabled).

**Misses and corrections:**
- The agent first proposed an 8-agent team copied from a large refactoring project. On a second look it found that team oversized for a few-day prototype and cut it to 3 roles (D03).
- Layout churn: `.git` was moved up, back down, then up again within an hour, because the target layout was settled step by step in chat instead of asked once with the trade-offs. Lesson: ask about the repo layout and its portfolio impact in a single question before touching git.
- The agent claimed a new chat was required to load `.mcp.json`. Moving the current session's directory turned out to be enough, and the context was kept.

**Decisions:** D01–D04 in `DECISIONS.md`.

**Time:** ~35 min so far (setup, research, agent organisation).

### Session 1, continued: autonomous mode (04:31 → 06:45)

**Agent did (timeline):**
- 04:31 guard hook enabled; workspace and MCP package committed; MCP connection verified (instance `sortgame`, path checked).
- 04:35–04:55 packages: template bloat removed, VContainer 1.19.0 and PrimeTween 1.5.2 added (versions at least 2 weeks old). Core + Meta + Services written; 47 tests green; commit `41aacd8`.
- 04:44–04:52 Unity was blocked by modal dialogs ("Opening file failed" for removed-package files, "Missing Signature" for unsigned packages). Found via the editor log and UI Automation; dismissed only those dialogs.
- 04:55–05:12 Gameplay (procedural sprites, glass/board views, animations, input, presenter), UI in code, GameFlow, composition root, editor tools. The game-designer subagent wrote the GDD and test plan in parallel.
- 05:10 VContainer's editor overwrote the new `GameLifetimeScope.cs` with its template; renamed to `GameCompositionRoot`.
- 05:12–05:47 level generation: the first curve was infeasible at L7; synchronous generation over MCP timed out and the server re-sent the command ~14 times. Rewrote it as an async editor job (D10). Stopping the MCP server process was refused by the permission classifier as destructive, and the agent did not work around it.
- 05:48–06:05 30 levels generated (17 min compute); the designer's economy findings were applied (D11).
- 06:05–06:30 Play Mode smoke through MCP: found and fixed a lost scene reference (asset handle invalidated by `NewScene`), the mirrored pour tilt, nested-tween errors, a teardown NullReference, HUD overlap and the star icon. 79/79 tests green, including all 30 levels re-solved. Commits `10808fc`, `4cd5c27`.
- 06:30–06:45 WebGL template, build menu, README, AI_WORKFLOW; reviewer subagent started on the diff.

**Bugs found by the agent's own checks:** the eight listed in `docs/AI_WORKFLOW.md` ("Where it failed").

**Blocker:** WebGL Build Support module not installed (M4.3).

### Review round (06:35 → 06:50)
- **The reviewer subagent returned REQUEST_CHANGES:** 7 BLOCKING, 5 SHOULD, 9 NITS. It checked PrimeTween behaviour against the package source, not from memory. The most important findings:
  - input stayed disabled after a rewarded continue;
  - resizing during an animation soft-locked the level;
  - a won level could still cost a life;
  - popups lost the way back to the continue offer;
  - Undo erased paid moves and glasses;
  - the glow tweens produced errors;
  - three asmdef references broke the layering rule.
- **The agent did not catch any of these itself.** Its Play Mode smoke followed only the happy path. All were fixed in `f0f8361` with 3 regression tests (82/82). The layering rule was updated with reasons (D12), the fixes are summarised in D13, and the re-review was requested.
- **Lesson:** the independent review earned its cost. The agent's own checks missed every state-transition bug.
- **Re-review:** verdict APPROVE_WITH_NITS. It found 2 new SHOULD items introduced by the fixes: a failed rewarded hint counted as booster use, and the Stuck popup lost its offers at the extra-glass cap. Those two and 5 nits were fixed in `7d533af`.
- **Open nit:** the hint solver's main-thread cost on WebGL is still unmeasured; measure it with the first build.

### WebGL build (11:10 → 12:35)
- WebGL Build Support installed and Unity restarted. Two editors were open (`GameLibrary` from another project, and `sortgame`); the agent pinned the MCP session to `sortgame@826506fd` and verified `Application.dataPath`.
- **Build 1** was 16.1 MB. The build report showed:
  - the splash texture: 2.7 MB;
  - unused URP post-processing textures: ~3.5 MB;
  - the wasm, 32.9 MB uncompressed because of `OptimizeSpeed` generics (193 MB of C++).
  
  Fixed (D14). **Build 2:** 13.4 MB. **Build 3:** 10.75 MB (wasm 7.7 MB gz, uncompressed 22.5 MB; data 3.2 MB).
- **A build queued via `delayCall` never ran:** that editor session's delayCall queue had stalled. Two duplicate entries were removed, and queuing moved to a one-shot `EditorApplication.update` hook.
- **The browser check (local server, no Content-Encoding) found two real bugs the editor smoke tests had missed:**
  - taps were sometimes lost: `wasPressedThisFrame` misses a press and release within one frame. `PointerInput` now uses an InputAction;
  - the tutorial hand pointed at stale positions after WebGL's initial resize.
  
  Both fixed and re-verified in the browser: first-tap select, pour, win popup.
- **Local `gh-pages`** was built from `Builds/WebGL` with a temporary index (`1b1074e`, 6 files); the `main` checkout was untouched.

### M6 feel pass (12:35 → 13:15)

**Agent did:**
- **Pace:** whole pour ~0.4–0.5 s (was ~0.75 s); sand time scales with the amount poured.
- **Tap buffer:** up to 2 taps are queued during an animation and replayed afterwards.
- **Hit zone:** one glass width wider, plus 1 unit taller.
- **Swipe-to-flip:** a mostly vertical drag over 6% of screen height.
- **Grains:** ballistic sand grains from the tilted mouth into the target, a faint stream core and a landing puff.
- **Flip:** a hang at 90° with a sparkle burst and a camera shake.
- **Completed glass:** the caps snap with a gold flash.
- **Combo:** the completion chime climbs in pitch on consecutive completions.
- **Last moves:** a tick with rising pitch plus haptic on the last 3 moves.
- **Win:** stars stamp with rising chimes, 3–8 reward coins fly into the HUD and the counter rolls up, sand confetti in each glass's colour, a camera shake.
- **Sound:** procedural ASMR pour (low-passed noise, swell, sparse grain ticks, random pitch) plus land, tick and star sounds.

**Bugs found by the browser check (low-fps hidden pane), all fixed:** a stale UI hover swallowed the first board tap; a single pending-tap slot dropped taps within one frame. Verified: four rapid taps in a throttled tab all registered.

**Not verified:** swipe-to-flip in the browser (it needs a level with flips), and the feel on a real phone.

### M7.0 2.5D spike (17:00 → 18:10)

**Agent did:**
- `tools/blender/render_hourglass.py`: headless Cycles (OptiX), glass by revolving the `SpriteFactory` profile, wooden caps, brass posts, separate layers at 200 px/unit.
- `HourglassArt` asset, `GameConfig.HourglassArt` (null unless complete), `GlassView` builds a rendered or a procedural shell, cap flash returns to a stored rest colour.
- `Hourglass > Art > Use Rendered / Use Procedural Hourglass` imports the PNGs as sprites and switches the config.
- Iteration 1: the glass silhouette vanished (dim world, no rim) and caps looked flat. Iteration 2: 8° camera tilt, split world (bright for glossy rays), softer key, lighter wood. The silhouette reads again.
- EditMode 82/82 green. Before/after: `docs/media/spike-2.5d-before-after.jpg`.

**Misses:** the Game View had lost its portrait size (index -1); a reflection call on it logged two editor GUI exceptions, which are not game errors. The view now uses 1125x2236.

**Not verified:** the rendered art in a WebGL build (size, look in a browser).

### M7.1 art tuning (18:15 → 19:05)

**Agent did:**
- Render: glass IOR 1.2 (head-on haze 0.20 → 0.10 alpha, the grazing rim stays), matte warm wood, darker rougher brass, warm key light.
- Caps are holdouts for the glass, posts and mask; in Unity the bottom cap draws behind the sand and glass, so the glass foot stands on the cap's top face.
- Sand: `SpriteFactory.SandBlock` (1 x 1 unit, cylinder shading lit from the upper left, grain, speckles) and `SandShine` (soft top band).
- Wet glasses: bluish glass on top of the tinted caps and posts.
- EditMode 82/82; Play Mode screenshot `docs/media/2.5d-level11.jpg`; WebGL 11 MB (data 3.4 MB, wasm 7.9 MB), loads in the browser.

**Misses:**
- The lit top edge of every sand unit had been invisible since M1: the shine hung on the 0.04-unit White sprite, so its offset landed far outside the mask.
- Unity MCP failed to connect after a restart; reconnected with /mcp.
- A full WebGL build after a tweak blocked the editor for several minutes. Builds now happen only at milestone close or on request.

### M7.3a volumetric contents (19:15 → 20:00)

**Agent did:**
- `Hourglass/SandContent` shader and `SandContent.mat` (D17); `GlassView` sand units replaced by tweened `SandSlot` amounts; the sand sprites, the sprite mask and `SpriteFactory.HourglassMask` are gone.
- Play Mode check on level 11: arcs, top ellipse after a pour, wet glass; EditMode 82/82.

**Bug found by the check (pre-existing since M6):** a tap buffered during a pour was replayed from inside the pour sequence's last callback; selecting a glass then stopped tweens the sequence still owned, and PrimeTween logged "nested animations" errors. `BoardView` now fires pour and flip completion on the next frame.

**Not verified:** WebGL (no build: builds only at milestone close).

### M7.3b content motion (20:00 → 21:00)

**Agent did:**
- Shader: a cone surface (`_Heap`) while sand lands; an upper stack that hangs from the ceiling and drains from its bottom (`_UpTops`, `_UpBase`); a thin wavering stream through the neck, bounded by both stacks.
- `GlassView`: `SandSlot.Upper`, `StartFlow` after the flip turn (`FlowDuration = 0.12 + 0.07 x units`, skipped for a full glass), heap timing, hinged lid (`SetLidOpen`, right-edge hinge at 40°), `CloseLidNow` for resets and the completion snap.
- `BoardView`: the straight stream sprite became a `LineRenderer` ribbon traced every frame along the grains' arc; lids open as the source glides over and close after the pour and the return.
- Checks: slowed Play Mode frames (time scale 0.05) of the heap, the neck flow and the open lids; EditMode 82/82.

**Misses:**
- The neck stream was first drawn below the sand floor too; bounded by the lower stack's top.
- The first lid offset slid the lid over the neighbouring glass; now hinged on its own right edge.
- An MCP timeout re-sent a level start, so one flow capture showed a full glass (no flow); the earlier capture covers it.

**Not verified:** WebGL (no build: milestone not closed); lid feel at full speed on a phone.

### M7.3c lid direction (21:00 → 21:40)

**Agent did:**
- Analysis on frozen frames (time scale 0 mid-pour): the lid always hinged on the right at 40°, so on a pour to the left the source's lid hung as a visor in front of the mouth and the target's lid half-covered its mouth on the stream side.
- Rule now: each lid hinges on the side away from the other glass and swings past upright (100°). The source's lid folds back off its pouring lip; the target's lid stands as a wall behind its mouth. Checked in both directions.
- DEV panel: "Board speed" cycles 1x / 0.25x / 0.1x / paused; board tweens use scaled time and UI unscaled, so only the board slows.
- `GlassView` recreates its `MaterialPropertyBlock` lazily: a script reload during Play Mode (a recompile during play) left it null.

**Not verified:** WebGL; the feel at full speed on a phone.

### M7.3d pour over the lip (21:40 → 22:30)

**Analysis (frozen frames):** the stream started at the centre of the mouth; the layers stayed square to the glass axis at 72° tilt, as if glued; the stream was a thin rope.

**Agent did:**
- Shader: the lower stack's free surface slumps towards the lower wall in a tilted glass, never steeper than the angle of repose (34°), fading out past 100° (mid-flip); while pouring, a tongue of the draining colour runs along the lower wall to the lip.
- `GlassView`: tilt from the body's real rotation, spill timing and colour from `AnimateDrain`, `LipLocal(side)`, `SetOnTop` (the pouring glass draws above the others; it used to pass behind the upper row).
- `BoardView`: the source is placed so its lower lip, not the mouth's centre, sits above the target's mouth; grains and the ribbon start at the lip; the ribbon is a sheet (0.26 wide at the lip) that narrows as it falls.
- Checked in both directions on frozen frames; EditMode 82/82.

**Not verified:** WebGL; the feel at full speed on a phone.

### M7.3e stream to the sand, collar and lid (22:30 → 23:40)

**Agent did:**
- `Hourglass/SandStream` shader for the sheet between glasses (LineRenderer, Stretch UVs): grains scroll down, frayed edges and loose grains, round shading; `SandStream.mat` from Setup step 2, `GameConfig.StreamMaterial`.
- The sheet's head grows from the lip to the target's mouth (0.09 s) and its tail follows after the pour; `BoardView` updates it every frame in `Update`.
- Inside the target the content shader continues the stream from the mouth to the sand (`BeginIncomingStream`/`EndIncomingStream`, 15 units/s), with the same frayed look; the target's sand only starts to rise once the stream reaches it, and the sequence waits for the tail before the lid closes and the turn ends.
- Blender: the top cap is split into a fixed collar (a ring the posts end in, the glass mouth visible through it) and a lid on top; glass, posts and mask use the bottom cap and the collar as holdouts, not the lid. `HourglassArt.Collar/Lid`, `ArtTool` imports them, `GlassView` draws collar + hinged lid.
- Checked on frozen frames: the sheet over the lip, the stream inside an empty glass, the stream landing on a growing heap; EditMode 82/82.

**Misses:** a str.replace patch also hit the body of `StopRibbon` and made it call itself; caught in review before compiling. A heredoc plus `< /dev/null` started an interactive Python instead of the patch; patches now go through files.

**Not verified:** WebGL; the pour now takes about 0.6 s instead of 0.45 s (the stream has to land): judge the feel at full speed.

### M7 close (23:40 → 00:20)
**Agent did:**
- `reviewer` on `dcd76b5..47024cc`: APPROVE_WITH_NITS, no BLOCKING. Fixed all 4 SHOULD: the pour sequence waits for the last fill unit (`PourTiming` + 7 EditMode tests), the heap waits for the stream, the unused mask no longer ships, the timing is tested. Fixed NITs 1, 2, 3, 7, 8, 9, 10 (lid scale, dead `Progress`, one stream width, DEV time scale reset on leaving a level, `BoardView.OnDestroy` stops the pour, shader time wrapped, cached gradient). Left: constants placement and naming (`HourglassArt` suffix, `s_contentQuad`) for a later tidy-up.
- Docs: ARCHITECTURE (how a glass is drawn), AI_WORKFLOW (tools, M6–M7 misses, time), README (look and feel, screenshot `docs/media/sandflip-2.5d.jpg`, counts, credits).
- WebGL: 11.0 MB (data 3.4 MB, wasm 7.9 MB).

**Bug found only in the browser:** level 1 (two colours per glass) drew one colour: the WebGL shader read element 0 of `_Colors` when it was indexed by a loop-computed variable. Colours are now read inside the unrolled loops. Rebuilt and verified in the browser.

**Miss:** while sortgame reloaded, MCP routed two calls to the other open project (GameLibrary); both were read-only or failed to compile. Mutating snippets now check `Application.dataPath`.

**Not verified in the browser:** a flip with the neck flow (level 1 has none).

### M9 sound pass (2026-11-27, 00:30 → 01:15)

**Agent did:**
- Clips chosen by the SoundTool index measurements (duration, attack, centroid, low-band share), not by ear: `switch17.wav` (Kenney UI SFX, recorded switch) for the lid opening, `switch_003.ogg` (Kenney Interface Sounds, 90 % of energy under 150 Hz) for the lid dropping shut, the first crunch of Peludo's sand footsteps for the stream landing. Cut, faded and converted by `tools/blender/cut_sound.py` (Blender's aud; the system Python has no audio packages).
- `SoundBank` (Services) overrides procedural sounds per `SoundId`; `ProceduralSoundService(SoundBank)`; new ids LidOpen, LidClose, NeckFlow (a procedural trickle).
- `BoardView` raises cues at the moments the animation reaches them (`LidMoved`, `StreamStarted`, `StreamLanded`, `NeckFlowStarted`); `BoardPresenter` plays sounds from them instead of guessing (the pour hiss used to start at the tap, the landing at the end of the turn).
- Checked in Play Mode with a cue recorder: tap → lid open → stream → source lid close → landed → target lid close; flip → neck. EditMode 89/89. `CREDITS.md` added.

**Not verified:** how the clips sound. Nobody has listened yet; the volumes come from measured levels (lid close is loud: RMS −8 dB, played at 0.35).

### M10 UI style to match the board (01:15 → 01:50)
**Agent did (decided autonomously: "warm workshop", the board's wood and brass carried into the UI, no new textures for the UI):**
- Blender: a shelf plank layer (`shelf.png`, 840 x 120, pivot at the contact line, 9-slice ends); `BoardView` puts one plank under each row; `GlassView` draws a soft contact shadow that stays on the shelf and fades as the glass lifts or flies.
- Background: the gradient plus soft warm bokeh that drifts on unscaled time, and a vignette (`SpriteFactory.Vignette`).
- Buttons and map nodes: `UiKit.AddDepth` adds a drop shadow and a baked bevel (`SpriteFactory.Bevel`: light rim on top, soft shade below).
- Screenshots: `docs/media/style-map-and-board.jpg`.

### Debts: hint cost, solver, late curve (01:50 → 02:30)
- **Hint cost (measured):** at the start of L17 and L26 a hint searched 7–10 s in the editor and then gave up ("too complex"). The solver handled ~17k states/s: it rebuilt a board per state and copied keys.
- **Solver rewrite:** BFS on packed glass codes, flat arrays, exact open-addressing visited set: ~150k states/s (about 9x). Same rules and the same 30 minimums; the test suite fell from ~60 s to 14 s.
- **Stored solutions:** one shortest solution per level in the catalog (`Store Solutions`, and the generator writes it); hints on that path are a lookup, a bounded search only off it. Tests replay every stored solution.
- **Late curve re-tuned (GDD §13 → §4):** L25–26 floor 19, L28 a labelled breather, finale 25 moves (one buffer glass, three flips, two wet, slack 2). A first try with a 24-move floor and two buffer glasses ran ~1 h inside one generator tick and found nothing; RUNBOOK §4 now warns about it. Levels 1–24 unchanged (diffed against the previous catalog).
- Not done: naming nits from the M7 review (`HourglassArt` suffix, constants placement) — left as accepted deviations.

### M8 Density spike (02:30 → 03:40)
- Core: `Materials` (ids 11–12 oil, 13–14 water), settling, the landing rule for pours, flips that let liquids float back; the solver mirrors it and can run classic rules. Sand-only behaviour unchanged (all 30 stored solutions still replay).
- Generator: `Liquids`, `RequireSlideUnder`, the slide-under count in the report; `LabCurve` (5 rows), `Generate Lab Levels` job, `LabCatalog.asset`; `LabLevelsTests` (each needs the slide and replays).
- Game: lab mode outside the progression (D20), DEV "Lab: density levels"; liquids drawn glossy and grain-free with a level surface, smooth liquid streams, the slide shown as the water growing under the rising oil.
- Result in `ai/specs/08-density.md`: all five need the slide, classic rules cannot solve them; kill criterion 1 not met. A first, too-tight version of rows 4–5 ran ~1 h in one tick and found nothing; the error message now separates "did not need the slide" from "unsolvable/out of range".
- Media: `docs/media/density-spike.jpg`. EditMode 138/138.

### Review of M8–M11 (03:40 → 04:10)
- `reviewer` on `6e1b3b1..fa2477f`: CHANGES_REQUESTED for one rule (Editor → Services not in the §1 graph), then APPROVE_WITH_NITS. It confirmed solver/board equivalence, the hash table after Grow, stored-hint safety, the landing-index shift and shader portability.
- Fixed: the rule and D18; lab sessions reset per-level counters and boosters are free in the lab (D20 now says so); `BoardView.OnDestroy` stops cue tweens; sand colour ids cannot reach the liquid ids; the solver starts with a 4K-node table and passes its settle scratch instead of a static; a differential test compares the packed rules with `SandBoard` on 400 random liquid boards; plus nits (summaries, one landing helper, no heap when sand sinks under water, bokeh stopped on dispose, classic-budget hits kept out of the spike's number).
- Left: duplicated tuning constants and naming suffixes (accepted, as after M7); synthesised clips that the bank overrides are not destroyed (a few KB).
- EditMode 139/139.
- WebGL check (03:50): lab level 1 draws every layer in its own colour, the slide-under pour works, main levels pour normally. Found and fixed: after a pour ends the source glides home while the ribbon's tail is still falling, and the arc was re-traced from the moving lip (a flat stripe); the arc now freezes where the sand left. Rebuilt: 11.0 MB (data 3.49 MB, wasm 7.90 MB).

### M12 Meta hub (2026-11-28, ~00:00 → 02:30)

**Agent did:**
- Research from public store pages only (spec 09): the studio's R&D titles share one counter strip, a home with one hero object and one "Level N" button, and collection formats (themed galleries, big pictures, albums). Decided on the formats, not the look (D21).
- Meta services in `Meta/Daily` with a fake clock (calendar, quests, jar, sprint, daily level, gifts, starter offer) and `SandArtShelf` (one bottle per 10-level chapter, a chest once); save v2.
- `HubScreen` (counter strip, three tabs with badges, Home hero bottle drawn from UI shapes, card lists for Shop and Events), the level path as an overlay, `GameFlow.Hub.cs` (navigation, cards, claims, IAP products for the jar and the starter pack, quest/jar/sprint/offer hooks, Level of the Day side mode, analytics of spec 09), DEV buttons "Skip 1 day", "Open starter offer", "Fill the Sand Jar".
- Art order for an image generator: `ai/art/ORDER-01-ui.md` (18 transparent illustrations, no text, original).
- Checked in Play Mode at 1080x1920: Home, Events, Shop render; gift +40, day 1 +50 and a solved daily level +100 with streak 1 reached the wallet. EditMode 155/155.

**Misses and corrections:**
- The first research pass looked at Solitaire Cruise (the studio's best-known title) instead of its sort line; corrected afterwards, and the Home screen changed from a level path to the hero-and-one-button pattern.
- A bash heredoc with C# string interpolation broke the shell quoting; long patches now go through the Write tool (as CLAUDE.md says).
- Through MCP the editor advances one frame per call while unfocused, so screenshots after a tap show half-faded screens; state was checked from data instead.

**Review (`reviewer`, REQUEST_CHANGES → fixed):**
- Blocking: every "Home" button on a popup called `ShowHome`, which never closed the popup, so after the Level of the Day the game was locked behind the result popup (the agent's own Play Mode check stopped at the popup and missed it). `ShowHub` now closes the popup first; repro in Play Mode: solve the daily level, press Home, the hub takes input.
- Fixed: cards and badges refresh when a timer flips (gift ready, offer expired, jar breakable), not only their texts; a second tap during a purchase is ignored; `shop_opened` is logged for the shop tab; the shop's rewarded impression is logged on tab open, not on tap; analytics names are constants; tests for the jar and starter-pack purchases; hub model types in their own files; the gear opens a settings popup instead of silently muting; the bottle block scales to the screen (3:4 tablet and 9:20 checked).
- Found while checking aspects: `BoardView.Clear` left the last level's shelves visible behind the hub (an old bug the full-screen map used to hide).
- Left as a design question: replays feed the jar, the sprint and the win quests (spec 09).
- EditMode 160/160.

### M12.5 Level of the Day pool (2026-11-28, morning)
- `DailyCurve` (14 mid-curve rows, mostly two buffer glasses so a tick stays short), a `Generate Daily Levels` job that stores solutions and assigns the catalog to the config, `DailyLevelsTests` (pool size and wiring, solvable at the stored minimum, slack, replay, no repeat of a campaign layout or of another daily level).
- Unity MCP timed out at the start and was reconnected. Generated in 78 s (D14 took 13 candidates, the rest one each). EditMode 176/176. Play Mode: today's daily level is D04 (limit 20, 2 flips), matching the pool index of the local date.

### M12.6 UI art (2026-11-28, afternoon)
- Order v2 matched to the finished hub (P1–P3, a style sheet first, magenta fallback), then a ChatGPT version: one paste, 24 requests, the 256-px icons as 2×2 sheets.
- **Miss:** the ChatGPT version named no save folder; the first delivery found nothing on disk (the web chat cannot write files). Fixed in the order; the images were saved to the inbox.
- Check: 24 images (one sheet came in a second pass), all with real alpha, no text, one style (warmer and more gold than ordered), readable at 96 px; `quest_booster` is the weakest (its arrow barely shows). The hub backdrop came 4:5 instead of 9:20, so the hub stretches its bottom row down instead of cropping the side shelves.
- `tools/art/process_ui_art.py` (trim to alpha, even margin, premultiplied scaling, sheet cutting along empty lines), `UiArt` asset + `Hourglass > Art > Import UI Art`, `ArtIds`, `UiKit.TryArt`; art on tabs, the counter strip, side buttons, cards, price buttons, the chest button and the HUD boosters. App icon and key art moved to `docs/media`.
- Play Mode screenshots: section titles were unreadable on the backdrop, now on dark pills; the backdrop shade was raised. EditMode 176/176.

### Icon plates (2026-11-28, afternoon)
- Card illustrations sit on a medallion (gold rim with depth, a disc in the card's colour, a soft glow); side-button art gets a warm glow. Procedural, so it matches every card colour; the Asset Store was ruled out because its EULA forbids putting asset files in a public repo.
- **Miss:** while the sortgame editor was disconnected, `set_active_instance` failed and the next `refresh_unity` went to the other connected project (GameLibrary): no files changed, but it recompiled. RUNBOOK §2.4 now requires re-pinning and a read-only `dataPath` check before every mutating call.
- EditMode 176/176.

### Warm hub palette and review of M12.5–M12.6 (2026-11-28, evening)
- **Palette:** the hub's panels, pills, tab bar and side buttons used the dusk-board purple (`PanelDark`), the backdrop shade and the Levels overlay dimmed with the purple ink, and disabled buttons and unselected tabs used the lilac `Muted`. New `UiStyle.PanelWarm` (walnut), `ShadeWarm` and `MutedWarm` replace them in the hub; the level HUD keeps the purple, which matches the board.
- `reviewer` on `5885474..43ceeda`: APPROVE_WITH_NITS. Fixed: the backdrop was 1122x1402 (not a multiple of 4, so it would ship uncompressed): re-exported at 1120x1400 and the processing script now rounds opaque outputs; icons capped at 256 px and crunched (they show at 150 canvas px); the unused bottle glass moved out of the build (`ai/art/spare/`); the tall-phone tail is a fill in the picture's sampled bottom colour with a gradient seam instead of a stretched texel row (streaks at 9:20); `UiKit.Button(art:)` replaces `IconOf`'s name lookup; the side-button glow sits under the jar's fill gauge; the jar swap needs both jar sprites; `UiArt` rebuilds its lookup in `OnEnable/OnValidate`; tests `UiArtTests` and `UiArtAssetTests` (every PNG imported once, assigned, sides multiples of 4, tail colour).
- Checked: backdrop DXT1 crunched, icons DXT5 crunched at 256; 9:20 Home with the jar at 750 coins; Shop and Events in the warm palette. EditMode 183/183.

## 2026-11-28 — Codex, order 02 item 1
**Scope:** Read `ai/art/ORDER-02-chatgpt.md`, verify the requested inbox, deliver one image per reply as required by rule 9.
**Agent did:** Confirmed `ai/tmp/art_inbox/` exists and passed a temporary write/read/delete probe. Generated `ui_tile.png` with built-in image_gen, copied it into the inbox, resized its 1254x1254 output to the required 1024x1024 with RGBA preserved. Saved the exact prompt in `ai/tmp/order02-ui_tile-prompt.txt`.
**Verification:** Pillow decoded and verified PNG 1024x1024 RGBA, alpha range 0-255 and transparent corner. Visual check: frontal brass rim, four corner rivets, dark empty walnut face, no text/icons. The centre has visible grain; its exact calmness is a visual judgement. Items 2-4 remain absent pending **next** under order rule 9. No Unity changes or tests needed; no commit.
**Environment:** Read-only Git commands used per-command `safe.directory` because sandbox identity differs from repository owner; no global config changed. HEAD is `83e7237`; prior STATUS referenced the earlier code commit.
## 2026-11-28 — Codex, order 02 remaining delivery
**Agent did:** Generated ui_pill.png, ui_tab_bar.png and ui_tab_active.png using built-in image_gen, copied each generated file into the explicitly requested inbox, cropped excessive transparent margins on wide frames and resized with RGBA preserved to exact requested dimensions. Existing ui_tile.png and other inbox images were preserved. Exact prompts saved in ai/tmp/order02-remaining-prompts.txt.
**Verification:** Pillow decoded/verified all four PNG files, exact names and sizes (1024x1024; 1536x384; 1536x384; 1024x768), RGBA, alpha range 0-255 and transparent corner pixels. Saved machine-readable receipt to ai/tmp/order02-verification.json. Visually inspected wide frames after resizing; original generations were displayed. All requested files are present. Pill/bar centres retain x-varying texture: strict identical-column rule 7 is imperfect and must be reviewed during stretchable sprite integration. No Unity changes, tests or commit.
**Miss:** Previous response followed one-image pacing literally and left three requested files absent. Corrected by completing delivery without another permission request.
## 2026-11-28 — Codex, order 03 complete UI kit delivery
**Agent did:** Generated all 12 with built-in image_gen, normalized canvas sizes and excessive margins with System.Drawing, kept originals in generated_images, saved exact filenames in the requested inbox. Preserved order 01/02 inbox art and concurrent order 02 Unity integration edits. Blue/red/grey buttons were edited from the green button and the locked node from the normal node to remove invented ornament and match base geometry. Exact prompts and selected source paths are in ai/tmp/order03-*.json.
**Misses / corrections:** Automatic transparency removal erased the opaque face of the first panel and green button. Moved those rejected outputs out of the inbox, regenerated using the explicitly allowed flat magenta fallback; final ui_card has transparency, the other 11 have magenta. Initial button variants invented extra end ornament; corrected with direct reference edits. No clarification or permission stop was needed.
**Verification:** Pillow decoded/verified all 12 PNGs, exact requested dimensions and names; central alpha >=250 for every item, transparent or pure-magenta corner as appropriate. Final receipt ai/tmp/order03-verification.json records bytes, SHA-256, centre RGBA and middle-row RGB range. Generated images and final bar sprites were visually inspected. All requested files saved. Stretch regions still vary by a few RGB levels (sand fill slightly more); strict pixel-identical requirement is not certified and Unity nine-slice appearance remains unverified. No Unity edits/tests, commit, push or remote checks.
**Existing work:** Entry HEAD 87c1765. ArtTool.cs, ArtIds.cs, UiKit.cs, HubScreen.cs, HudView.cs and four imported order 02 sprites plus meta files were already modified/untracked on entry; left intact. Updated only this session hand-over and log among tracked files.
## 2026-11-28 — Codex, order 03 version 2 repaint
**Agent did:** Read the entire v2 order and opened ui_tile, ui_pill, ui_tab_active, tab_shop and gift_box from the specified Unity art folder before generation. Repainted all 12 with built-in image_gen using those visual references. Blue/red/grey buttons were edited from the painted green button; locked token from the painted normal token. Saved exact filenames into ai/tmp/art_inbox and normalized only canvas size and excess margins, preserving the generated RGBA. All 12 succeeded with transparent backgrounds; magenta fallback was not needed. Original generated sources were preserved. Four order 02 inbox sprites and concurrent Unity integration changes were left intact.
**Corrections during work:** The image tool allows at most five reference paths; the first derived-button call was rejected with six before producing an image. Resumed with its base sprite plus four already-inspected style references. Final audit found the fill was too tall for the groove; increased its transparent inset to 28 px on the 1024x128 canvas. Read-only pixel inspection then confirmed zero fill pixels outside the track and zero overlap with its brass rim.
**Verification:** All 12 PNGs decoded/verified at requested dimensions, RGBA alpha range 0-255, transparent exterior, minimum central-face-row alpha >=245. SHA-256 changed from v1 for every sprite. Generated art and final normalized green button, track and fill were visually inspected. Receipt ai/tmp/order03v2-verification.json; prompt recipe ai/tmp/order03v2-prompts.json; selected sources/references ai/tmp/order03v2-selected.json. Stretchable painting remains generative rather than pixel-identical; Unity nine-slice rendering is UNVERIFIED because integration was outside this image-delivery task. No Unity edits/tests, commit, push or remote checks.
**Entry state:** HEAD 202388d; known concurrent changes in ArtTool.cs, ArtIds.cs, UiKit.cs, HubScreen.cs, HudView.cs and imported order 02 sprites were already present. No order 03 v1 images remained in the inbox on entry. Updated only hand-over/log among tracked files.

### M12.7 painted UI kit and the hub redesign (2026-11-28, evening)

**Agent did:**
- Order 02 (4 frames) and order 03 (12 kit pieces); they ran in Codex, which generates straight to disk. Order 03 v1 came back as flat vector fills (the agent's "plain middle" rule, turned by Codex into "solid flat colour"); v2 names reference images, allows painting that varies only across the stretch axis and forbids flat fills. Both orders now run all items in one go (the one-image-per-reply rule had stopped order 02 after its first image).
- `process_ui_art.py` frame mode (trim, scale to a height, multiples of 4); 9-slice borders measured on the art (`ArtTool.FrameBorders`); `UiKit.TryFrame` (borders scale with the element's height, procedural depth removed, row content kept off the caps, labels auto-sized); buttons pick their frame by colour role; light outlined text on enamel; `TextOutline` applies outlines once a label is live.
- Redesign: one wooden plank holds lives, stars and coins; side tiles 176 px with captions on small plates under them; the painted bottle with the chapter's sand masked to its measured hollow; a vignette over the backdrop; framed popups with padding inside the frame and a warm backdrop; wooden level tokens; painted popup header icons; light icons on HUD tiles.
- EditMode 183/183; Play Mode screenshots of Home, Shop, Events, a popup, the level map and the HUD.

**Misses and corrections:**
- **Editor crash:** importing ~50 textures with crunch compression in one pass ran crnlib out of memory (`crnlib_malloc: out of memory` in the crash log) and Unity died; the editor was reopened. Crunch is off; the import stays plain DXT.
- The tab bar was exported 1084 px wide, the 1024 cap resized it to a size that is not a multiple of 4 and it shipped uncompressed; re-exported at 1016 x 240.
- Setting a TMP outline on labels built under an inactive page threw (no material yet) and broke the Shop's card build; a copied shared material then showed boxes when the dynamic atlas grew. Outlines are applied by a small component in OnEnable.
- `ImportUiArt` read the source size of files Unity had not imported yet; it now imports them first.
- Labels and icons first sat on the frames' brass caps and rims (counters, side tiles, popup title); fixed by padding from the scaled borders and moving captions off the tiles.

### Hub feedback round (2026-11-28, evening)
**Agent did:** each counter is a painted pill with a large picture overlapping its left cap, a dark gradient behind the strip; the coin "+" is a small green enamel button from the kit; the Level button and the hero block moved up (centre 190 above the tab bar); the toast is a walnut pill with outlined text, shown low on the screen. EditMode 183/183; Home and Shop checked in Play Mode.

### Design review with the Impeccable method (2026-11-28, evening)
- Their launchers download and run a binary (Impeccable) or need Node and a browser inspector (Taste), so the agent did not run them; it applied Impeccable's native-platform critique by hand: Nielsen heuristics, the cognitive-load checklist, personas (first-timer, one-handed phone), and the craft floor (contrast, states, consistency, copy).
- Fixed: completed tasks showed six identical disabled "Done/Claimed" buttons that read as broken, now a green check stamp on a receding card (`HubCard.Completed`, new `IconKind.Check`); purple ink on parchment and brass replaced by warm walnut text (`UiStyle.InkWarm`, `InkSoft`, opaque) in cards, popups, tabs and painted buttons; long quest titles shrink instead of ending in "..."; list edges fade under the counters and the tab bar (`RectMask2D.softness`); the Home subtitle explains the bottle ("Win levels to fill the bottle").
- Checked: the Levels overlay is opaque in play (0.97); a half-visible hub in MCP screenshots is a fade caught mid-frame. EditMode 183/183.

## 2026-11-28 — Codex, order 04 painted glyph delivery
**Agent did:** Read the complete order and viewed all five specified references (coin, star, settings cog, green and blue buttons). Generated play, close, retry, plus, green check and blue video screen using built-in image_gen with those references; plus was derived from close to keep the same brass material and bar shape. Delivered exact filenames as 1024x1024 RGBA PNGs in ai/tmp/art_inbox, preserving aspect ratio and centring the main symbol with longest side about 70 percent of the canvas. All backgrounds are transparent; magenta fallback was not needed. No changes to existing game assets or code.
**Verification:** Pillow decoded and verified all six images, RGBA and exact dimensions, clear border, minimum margins >=150 px, visible bounding-box centre within 2 px of canvas centre, visible longest side 708-720 px. Retry opening is transparent; solid symbols retain their centres, green enamel and blue screen pixels are present. Generated a System.Drawing QA sheet and visually inspected all six at 50, 72 and 90 px; all remain recognizable. Receipt ai/tmp/order04-verification.json, preview ai/tmp/order04-readability.png, prompt recipe ai/tmp/order04-prompts.json, full selected prompts/references ai/tmp/order04-selected.json.
**Correction:** Close source contained a tiny disconnected white corner artefact outside the X. Read-only connected-component bounds analysis selected the main symbol for delivery framing, excluding the artefact without repainting; inspected the resulting glyph in the small-size QA sheet. Originals in generated_images were preserved.
**Entry state:** HEAD fdf5157. ORDER-01-ui.md, ArtIds.cs, UiKit.cs, HubScreen.cs, HudView.cs, MapScreen.cs and the untracked order 04 document were already modified/present; left intact. No Unity integration/tests, commit, push or remote checks.
## 2026-11-28 — Claude Code, readability pass
**Agent did:** screenshots of Home, Shop, Events, the Levels map, the HUD and the shop popup, read as a player, then:
- **Counters** (`UiKit.Counter`, shared by the hub and the HUD): the picture sits in a round wooden socket (`ui_node`) centred on the pill's left end, so a gold star or coin no longer lands on the gold cap or the bright lamp corner; the value is centred on the dark wood between the socket and the right cap (or the "+"). All values are white with an outline. HUD flips and coins use the same counter.
- **Buttons:** the row drives the label width from its words (icon LayoutElement, `childControlWidth`), so icon + label centre as one group; before, the label was centred in the space left over and looked shifted right ("Level 13", "Watch").
- **Main action colour:** `UiStyle.Primary` buttons are green enamel now (Level, map Play, Next level, Buy, Keep playing). The pale brass plate with brown text read as a disabled box.
- **Cards:** title and text stack in a column centred on the medallion's line, so one-line cards and the three-line offer sit level with the picture and the button. Action labels are 36 px bold.
- **Smaller fixes:** the Home subtitle is white with an outline (gold on the light backdrop did not read); a claimed day has a green check badge on its corner (the bare green check on the green tile was invisible); the HUD booster badges use the painted red badge, or a small green "+" button when the player has none; shop popup buttons show each product's own picture instead of four identical crates; the Levels overlay shade is opaque.
- EditMode 183/183; Play Mode screenshots after every change.

**Misses and corrections:**
- The Levels overlay "showing the hub through" was blamed on a mid-fade capture last time. Measured now: with group alpha 1 and shade alpha 0.97, the hub still showed. In linear colour space 3 % of a bright button over a very dark shade is visible after the sRGB curve. The shade is opaque now.
- An edit saved during Play Mode triggered a domain reload mid-play and MCP timed out for a minute. Stop Play before editing scripts.

## 2026-11-28 — Claude Code, order 04 glyphs wired in
**Agent did:**
- Checked the six Codex glyphs on a contact sheet at 256, 72 and 48 px (play, close, retry, plus, green check, blue video screen). They match the kit; the close artefact Codex noted is not in the delivered file.
- `process_ui_art.py` turned them into 256 px icons in `Art/UI/`; `Hourglass > Art > Import UI Art` imported them (Sprite, max 256, no crunch) and added them to `UiArt.asset`. `UiKit.ArtFor` picks them up everywhere: Level and Play buttons, the map's close button, HUD restart, every "+", the "Done" checks, the Watch button.
- Sizing: a painted glyph fills its square, so next to a label it is 0.55 of the button height (alone, 0.62); illustrations keep 0.8.
- The painted check is its own green enamel badge: card "Done" marks and claimed days show it without the green disc. A claimed day tile recedes to dim parchment, because the green tile hid the green check.
- EditMode 183/183; Play Mode screenshots of Home, Events, Shop, the Levels map and the HUD.

## 2026-11-28 — Claude Code, review of M12.5–M12.7
**Reviewer** (independent subagent, range `5885474..ac607d1`): REQUEST_CHANGES with one blocking finding, five SHOULD items and seven nits; the daily pool, its tests, `UiArt` and lifetimes checked clean. The agent verified each finding against the code before fixing it.
**Fixed:**
- **Blocking:** `UiKit.Button` framed the background before its row and label existed, so `FitRow` did nothing: the padding stayed at 20 px on the painted caps and long labels did not shrink. The frame fit now runs again once the row is built (`FitToFrame`). Checked in Play: padding 36–42 px from the caps; a 44-character test label in the shop popup shrank from 42 to 32 px and fit.
- `TextOutline` destroys the per-label material TMP makes for the outline (TMP never frees it, and popups and cards are rebuilt often); it never touches the font asset's material.
- The button label sets only its height; the row drives the width.
- `process_ui_art.py` fit mode pasted the picture with itself as the mask (squared alpha, dark edges); now a plain paste, and every output must have sides that are multiples of 4. `sand_bottle_glass.png` went through the old path, but its source is not in the inbox, so it stays as shipped.
- `ArtIds` moved to `Gameplay/Config` next to `UiArt`, with `ForIcon` (was `UiKit.ArtFor`) and `IsGlyph`; new `ArtIdsTests`: every name is delivered, every icon kind but Lock and Hand has a picture, glyphs are told from illustrations.
- Dead `UiKit.Bare` removed; kit sizing numbers named (`CapAir`, `AutoSizeFloor`, glyph and illustration shares, socket sizes); the popup header dims any painted unearned icon (the duplicate `HeaderArt` map is gone); the map's star-art lookup is hoisted out of the loop; a misplaced comment in `HubScreen` moved back; `ImportUiArt` refreshes the asset database first and logs a skipped file.
- EditMode 186/186 (three new tests); Play Mode checks of Home, Shop and the shop popup.

### Tab bar fix (2026-11-28, night)
**Agent did:** the painted tab-bar plank has rounded corners at the bottom too, and they sat on the screen's bottom edge, so the backdrop showed in the corners and the plank looked cut. The plank is now a child of the bar that runs 48 px below the screen (`TabBarBleed`); the tab buttons keep their place. EditMode 186/186; checked in Play Mode at 1080x1920.

## 2026-11-28 — Claude Code, M12 closed
**Agent did:** committed the review and tab-bar fixes (`a51da5a`); queued `Hourglass > Build > WebGL` through MCP after re-pinning sortgame (one read-only call had been routed to GameLibrary). Build succeeded: `WebGL.wasm.unityweb` 7.7 MB, `WebGL.data.unityweb` 5.1 MB, 13 MB in all (was 11 MB at M7; the painted UI art adds about 2 MB). Local check through `webgl-local`: the hub opens with the painted kit, a level starts with glasses, HUD and boosters, no console errors. `gh-pages` = `0a44c1c` (parent `7bf734c`), built with a temporary index. ROADMAP: M12 closed with M12.8.

## 2026-11-29 — Claude Code, juice: the reward moment of the meta
**Agent did:**
- **Home after a win (D23).** Past the tutorial the win popup's main button is "Continue" and leads home; the next level is one tap on the pulsing Level button. Tutorial levels still go straight to the next level, the last level still goes home.
- **The pour.** `HubScreen` remembers which layers the player has seen (only while the hub is visible, so a refresh during a level never eats a pour). A layer won since then pours in: a stream of its sand falls from the neck with a slight sway and a soft splash, the layer rises from what shows and its mound swells, the bottle bumps on landing, the chapter bar fills to the new count. Events `SandPouring`, `SandLanded`, `BottleFull` drive the neck-flow, landing and completion sounds and a haptic tick in `GameFlow`. A pending starter offer waits for the pour (`PourRemaining`) instead of covering it.
- **Painted sand.** `SpriteFactory.SandGrain` (tileable grain, white with specks, tinted per layer) and `SandMound` (oval mound with a gently wavy edge and a lit rim) replace the flat fills and plain ellipses.
- **Full bottle and chest.** The last layer's landing pops the chest button out of a burst of light. Claiming it sends coins flying from the chest into the hub counter, which rolls up as they land, then the "Bottle N is full!" window opens. The coin flight is one `FlyCoins` helper shared with the HUD reward.
- EditMode 186/186; Play Mode: a pour frozen mid-way, the landed layers, the full bottle with its chest, and the claim (8 coins, counter 1915 → 2115, then the window).

**Notes:**
- Testing in Play Mode recorded wins on levels 13–21 and claimed the chapter 2 chest in the editor's local save (the debug refresh saves every 0.5 s).
- The editor advances very few frames while unfocused; a pour was checked by setting the sequence's `elapsedTimeTotal` and pausing it.

## 2026-11-29 — Claude Code, Sand Season (season pass)
**Agent did** (written while the sortgame editor was closed, verified once the editor was reopened):
- `ai/specs/10-season-pass.md`: a 14-day season, 20 tiers of 60 points, points from wins (10, +5 for 3 stars), the Level of the Day (20), quests (10) and the quest bonus (25); a free row and a golden row (fake IAP $4.99, retroactive).
- `Meta/Daily/SeasonPass.cs` (engine-free, seasons numbered from the day epoch, reset on a new season), save v3 fields, `PlayerProfile.Season`; `IapProducts.SeasonGolden` in the fake store and the fulfiller; analytics `season_opened`, `season_tier_reached`, `season_reward_claimed`, `offer_purchased(season_golden)`.
- `Tests/EditMode/Meta/SeasonPassTests.cs`: tiers, cap, 3-star bonus, claims, golden retroactive unlock, season reset, the season end, reward table, save round trip, purchase.
- `UI/Screens/SeasonScreen.cs`: the track overlay (points bar, Golden Season button, free / golden columns, tier tokens on a filling line, claimable cells glow and pulse, claimed ones carry the check, locked golden ones a padlock), opened from a "Sand Season" card on top of Events; the Events badge counts claimable season rewards.
- Hooks in `GameFlow`: points on campaign wins (shown in the win popup), daily level wins and quest claims, a toast per tier; buying the Golden Season returns to the track.
- GDD §7 and §9 (IAP table) and TEST_PLAN §7 (events) updated.
**Note:** one `refresh_unity` with compile was routed to the GameLibrary project while sortgame was offline (a harmless asset refresh there); RUNBOOK §2.4's re-pin rule applies, and the editor's absence was only visible in `mcpforunity://instances`.
**Verified (after the editor was reopened):** compiles clean; EditMode 197/197 (11 new); Play Mode: the Events card, the track at tier 3 with claimable free rewards glowing and golden ones locked, a claim (+35 coins), the Golden Season purchase returning to the track with tiers 1–3 golden now claimable. Fixed: long reward names ("Undo x2") ran past the cell; the text column now ends inside the rim and shrinks. The editor's local save now has season points, a claim and the Golden Season from the test.

## 2026-11-29 — Claude Code, mobile web pass
**Agent did:**
- WebGL template: a loading screen in the game's style (the app icon bobbing, the name, a tagline, a brass bar with the percentage, a warm background instead of the old purple), the frame inside the safe area (`env(safe-area-inset-*)` with `viewport-fit=cover`), a "turn your phone upright" notice for phones held sideways, no long-press menu or selection, the app icon as favicon and home-screen icon, and `devicePixelRatio` capped at 2.
- Checked the WebGL quality: the Mobile level (render scale 0.8, no MSAA) is already used on WebGL; the pixel-ratio cap is the main lever left. The DEV panel now shows fps and the screen size, so a phone can be measured.
- WebGL build of `bf9c9a7` plus these changes: 13 MB (wasm 7.6 MB, data 5.1 MB). Local check at a 375x812 phone size (full screen, the loading screen, level 1 with the tutorial, no console errors) and at desktop size (a centred 9:16 column). `gh-pages` = `139787f` (parent `0a44c1c`).
- EditMode 197/197.
**Not verified:** a real phone (notch insets, the rotate notice with a touch pointer, fps). The rotate notice needs a coarse pointer, which the desktop emulator does not give in landscape.

### Published (2026-11-29)

## 2026-11-29 — Claude Code, phone readability pass (from playing the live build)
**Played** https://ruslanguba.github.io/rowgame/ at 375x812: levels 1–2, Home with the pour, Events, the season, settings.
**Agent did:**
- **Text sizes:** at 375 pt one canvas pixel is about 0.35 pt, so captions were about 9 pt. `UiStyle` is Body 48, Small 38, Heading 64, Title 84 now, with `Tiny` 30 (about 10 pt) as the floor for captions, bar labels, day tiles and auto-sizing. The starter card's text is two lines ("1000 coins and 8 boosters").
- **Level backdrop:** the violet-to-coral gradient (the old palette) is a walnut-to-amber gradient matching the hub (config values set through MCP), with a warm vignette.
- **Tutorial:** the tip sits on the painted pill with outlined bold text; the tip says "Pour into the empty glass" when the target is empty. The pointer hand is the last procedural icon: `ai/art/ORDER-05-chatgpt.md` (`icon_hand.png`); it is wired in once delivered.
- **DEV:** the button over the counters is gone; "Developer panel" sits in Settings, and the backquote key opens it on desktop (also inside a level).
- **No dead buttons:** unfinished quests and the bonus show their bar, the Sand Jar shows its bar until it can break, the free gift shows its timer, the ad coins show the check once taken; grey disabled buttons read as broken.
- **Season:** the tier being filled is bright with a pulsing token, so a fresh season has a visible goal instead of a column of locks.
- EditMode 197/197; Play Mode screenshots of Home, Shop, Events, a level with the tip, Settings and the season.

## 2026-11-29 — Codex, order 05 tutorial hand
**Agent did:** Read the entire order and viewed the specified icon_play, icon_check and coin references from the Unity UI art folder. Generated the original soft white cartoon glove, back view, upward index finger, curled other fingers and a thin golden brass cuff using built-in image_gen. Preserved the generated source. Framed/resized with System.Drawing to 1024x1024, retaining aspect and RGBA transparency, centred with longest visible side about 70 percent. Saved exact filename to ai/tmp/art_inbox/icon_hand.png.
**Verification:** Pillow decoded/verified PNG 1024x1024 RGBA; alpha 0-255; visible bbox (295,155)-(729,868), centred within 1px; transparent exterior, opaque finger/palm/wrist samples. Fingertip approximately (514.5,155), UV (0.5024,0.8486) from bottom left. Viewed a native 120x120 preview: pointer remains recognizable and bright. No generation or save failures. Receipt ai/tmp/order05-verification.json; preview ai/tmp/order05-preview120.png; exact selected prompt/source/references ai/tmp/order05-selected.json and order05-prompt.txt. Hand integration is still the next game-code step, not part of this art order.
**Entry state:** main 015e256, tracked working tree clean. Updated only STATUS and LOG among tracked files. No game code, Unity assets, tests, commit, push or remote checks.
**Controls:** the previous pass had raised text only. Now the controls too: counters 92 high (socket 116) with a 66 px "+", settings 104, side tiles 196 with 152 px pictures and 58 px caption plates, tab icons 126, card buttons 300x122, the Level button 680x176; in levels the home and restart tiles 136, the moves and flips pills 104, the coins pill 92, booster tiles 250x220 with 158 px pictures (board insets 364 / 330 to match); popup buttons 150 high with 140 / 176 px header icons; season cells 344x174 on 206 px rows with 126 px tokens; the map and season back buttons 124x112. EditMode 197/197; Home, Shop and a level checked in Play Mode with before / after screenshots.
**Order 05 v1 rejected:** the delivered hand (an upright glove seen from the back, one finger up in the middle, the others curled) reads as a raised middle finger at a glance. Not wired in; `ORDER-05-chatgpt.md` v2 asks for the classic tutorial pose: tilted about 30 degrees, the index finger at the edge of the hand with the thumb visible beside it, never an upright back-of-hand with a central finger.

## 2026-11-29 — Codex, order 05 v2 pose correction
**Agent did:** Read the entire revised file, reopened all three style references, preserved rejected v1 in ai/tmp/order05-rejected-v1/icon_hand.png, and generated a new pose with built-in image_gen. The resulting white glove has a distinct relaxed thumb on the left beside the extended index, three visible curled fingers on the right, and the thin brass cuff. Framed with aspect preserved and replaced the exact inbox icon_hand.png. Original generated sources retained.
**Verification:** PNG 1024x1024 RGBA, alpha 0-255, centred bbox (165,155)-(859,869), minimum margins 155px, intact opaque palm. File hash differs from v1. Viewed full generated pose and native 120x120 preview: index direction, thumb and curled-finger cluster remain readable. New estimated fingertip (203,165), UV (0.1982,0.8389) from bottom left, derived from opaque silhouette extreme along the up-left tapping direction. Receipt order05v2-verification.json, preview order05v2-preview120.png, exact prompt/source/refs order05v2-selected.json and order05v2-prompt.txt (all in ai/tmp).
**Miss corrected:** The previous silhouette was ambiguous and could read as a rude gesture even though the file-format checks passed. Pose review now explicitly checked the adjacent thumb, side index and palm-side angle at native display size; no reuse of the rejected pose as a reference.
**Entry state:** main 015e256, existing bigger-control edits in six game files, revised order, LOG and STATUS. Preserved them; no game code or Unity assets touched, no integration/tests, commit, push or remote checks.**Order 05 v2 wired in:** the new hand (tilted up-left, index finger at the edge with the thumb beside it, the other fingers curled) reads clearly at 64 px. `process_ui_art.py` made a 256 px icon, `Import UI Art` added it; `ArtIds.IconHand` and `ForIcon(Hand)` map it, so no procedural icon is left (`ArtIdsTests` now expects a picture for every kind but Lock). The tutorial hand is 190 px with its pivot on the fingertip (0.15, 0.82). EditMode 197/197; checked in level 1 with the tip.
**HUD layout:** The level title, the moves pill and the coins sat on three heights with three alignments (moves pushed left for a flips counter that level 1 does not have, coins pinned right). Now two rows: exit | title | restart on one axis (y -100), then the counters centred as one group with equal gaps (y -232), re-centred when the flips counter shows or hides. The exit button is the brass close glyph (the Home tab's hourglass read as a mystery button); booster tiles are 270x250 with the picture inside the rim above a bold outlined name; the tutorial tip and the board's top inset follow the new row (-400, 330). EditMode 197/197; level 1 and level 21 checked in Play Mode.
**Level map stars:** They were 44 px and sat 56 px under the token, almost on the next row. Now 66 px in an arc hugging the token's lower rim (outer stars 12 px higher), rows 250 px apart. EditMode 197/197; checked in Play Mode. Also: two more MCP calls (a refresh with compile) were routed to GameLibrary during a sortgame reload; harmless, re-pinned.

## 2026-11-29 — Claude Code, the portfolio page
**Agent did:** README rewritten as the portfolio landing: key art, the play link, a strip of four fresh screens (Home with a half-filled bottle, level 2 with the painted hand, Events, the Sand Season), a GIF of a won layer pouring into the bottle (frames captured by stepping the pour sequence), a 30-second pitch, the game, monetization and the test plan, and a "How it was made with AI" section with the numbers (about 13,900 lines of C#, 2,000 lines of tests, 197 tests, 56 painted sprites from five orders, 68 commits over three days), what worked and what went wrong. `docs/AI_WORKFLOW.md`: the art-order pipeline, playing the live build, seven new failure rows (crunch crash, rejected deliveries, MCP routing, the framed-button bug, tab bar, phone text size, the crooked HUD), the day 2–3 work and two new lessons. Found while shooting: starting a level left the season overlay on top; `HideMenus` closes it now. EditMode 197/197.

## 2026-11-29 — Claude Code, release-grade pass (D24–D28)
**Repo privacy:** a move of the log, the brief and the art orders out of git was prepared and reverted before any commit. Rule 9 added to AGENTS.md.
**Code walkthrough:** a private reading guide (`ai/tmp/`, not in git) listed eight weak spots found while reading the code.
**SDK interfaces (D24):** decision D24, release-grade code from the start. First fix from the list: `GameFlow` depended on the concrete `FakeAds` and `FakeIap` only for the developer panel's toggles. Now it takes `IAds` and `IIap`; the toggles and the simulated ad's duration live in the new `IAdsDebug` and `IIapDebug`, implemented by the fakes and registered on the same instances; with a real SDK the root passes null, and the panel hides those buttons and the game draws no ad overlay.
**Verification:** compiled (constructor reflected: `IAds`, `IIap`, `IAdsDebug`, `IIapDebug`; no compile errors); EditMode 197/197; Play Mode: the container injects the same `FakeAds` / `FakeIap` instance as service and debug controls, the panel shows the three toggles, a rewarded ad shows the simulated overlay, console clean.
**Review:** `reviewer` APPROVE_WITH_NITS, no blocking. Fixed: the debug parameters are required (the root's choice is explicit, nothing silently disappears), `IAdsDebug` and `IIapDebug` have their own files, D24 is in ROADMAP, stale "fake overlay" docs reworded, the fake ad durations are private constants. Left: the name `IAdsDebug` also covers the overlay duration (documented; rename if a second simulated-only concern appears). After the fixes: compiled (debug parameters no longer optional), EditMode 197/197, Play Mode toggles and the interstitial overlay checked, console clean.
**Size limits (D25):** the code rules had no limits on file, method or constructor size, which is how `GameFlow` grew unchecked. Added 02-CODE_RULES §2a (400 / 40 / 8, no `partial`), a line in the reviewer's checklist, and the `CodeSizeTests` gate with `CodeSizeDebt` as a shrink-only list (12 files, 42 bodies, 2 constructors, 2 partial files). The numbers were measured first with a Python prototype of the same scanner; the C# gate reproduced them exactly (green on the first full run). The gate's first catch was the agent's own new `SourceMeasure.Methods` (52 lines), split into a small scanner class. Probe: one comment line appended to `GameFlow.cs` failed the gate with "grew from 1433 to 1434"; file restored, gate green. EditMode 202/202.
**Size gate review:** `reviewer` REQUEST_CHANGES. Blocking: a misread interpolated string (a nested literal with an apostrophe or a brace) left braces unbalanced, and the scanner then silently stopped measuring the rest of the file, the opposite of what its summary claimed. Fixed: interpolation holes are parsed as code with their own literals, and any file that does not balance fails the gate. Should: same-named bodies were masked by the longest one (three `Next` in LevelTools; 43 bodies over the limit, not 42), now keyed by order; accessors, operators, `where T : new()` methods, lambda-block members, `#if` before attributes and `base(new X { })` were unmeasured or misread, now measured and pinned in `SourceMeasureTests`; the README overstated the gate, reworded; the ratchet moved into a pure `SizeRatchet` with a test per outcome; failures name the body's line; rule text matches what is measured. EditMode 212/212; no new item over a limit.
**Re-review:** APPROVE_WITH_NITS, no blocking. Fixed: `SourceMeasure` (399 lines, two jobs) split, literal blanking now in `SourceBlanker`; a lambda member with a default parameter value is named after the member (test added). Recorded as an exclusion in §2a: lambdas inside class-level collection initializers and anonymous delegate blocks count toward the file only.
**GameFlow split (D24.3, D26):** the 2,509-line partial `GameFlow` became a coordinator (entry point and `IFlowNavigator`) over about twenty single-purpose flows; shared attempt state in `PlayState`; `FlowContext` for what nearly every flow needs; three parameter objects from the container, so the constructor went from 19 to 8 parameters; the composition root split per concern. Code was moved, not rewritten: each method kept its order of calls; long methods were cut into named steps (card sections, win logging, booster apply, loss feedback). Two of the agent's own slips were caught while writing: a nonexistent wrapper type in `DebugTools`, and hub subscriptions packed several per line to fit the 40-line limit (split into Subscribe/Unsubscribe instead); a claimed side effect of the new reset order in `EndSession` was checked and turned out not to exist (`Unbind` raises no events), and the decision record says so. Compiled clean on the first build; EditMode 213/213 with the size gate (debt list: 10 files, 34 bodies, 1 constructor, 0 partial); Play Mode smoke through MCP: hub, level start, Extra Glass, Undo refusal, solve, win popup texts, Continue to home, Shop and Events tabs, season, daily and lab levels, rewarded ad input lock, a coin purchase (+600), debug panel, restart with life cost, out of lives, out of moves with a paid continue, the level-1 tutorial tip; console clean, clean exit.
**Split review:** `reviewer` REQUEST_CHANGES. Blocking: the board presenter was built inside the new `BoardRig` factory, so the container no longer disposed it and its unsubscriptions from the view and input never ran (the smoke could not show it: nothing logs). Fixed by registering the presenter on its own again. Should: the docs claimed flows reach each other only through the navigator (they hold direct references along an acyclic graph; only calls back go through it), reworded; `PlayState` had become a bag of setters for counters only one flow uses, now owned by those flows and reset on `AttemptStarted`; the store pipeline split out of `ShopFlow` into `StorePurchases`. Nits fixed: null-safe `Dispose`, named literals, unused camera registration. Recompiled clean, EditMode 213/213; Play Mode: presenter resolved from the container is the rig's, Extra Glass cap 2 per attempt and reset on the next, the win popup re-shown with its double-reward offer, paid continue 150 then 300 and back to 150 on a new attempt, a store purchase (+2,000), console clean, clean exit. Re-review: APPROVE, no new findings.

**Resilient save (D24.4, D27):** the save was a single JSON string; a damaged value meant a silent restart from zero and the next save overwrote the rest. Now `ResilientSaveStorage` in Meta writes checksummed records, keeps the last intact save as a backup, sets an unreadable save aside, refuses a save from a newer build, raises older versions and migrates the pre-checksum key. A recovery shows a startup toast and logs `save_recovered`. The old storage class was removed from `PlatformServices.cs`, which also took one of the extra public types out of that file; `ISaveStorage` got its own file. EditMode 225/225 (12 new: fresh, round trip, damaged primary to backup, damaged primary does not replace the good backup, every slot damaged, truncation, legacy migration, newer build, clear, a profile continuing from the backup, record format). Play Mode on the local editor save: the legacy key was read (4,040 coins kept) and replaced by the new format; after one more save the primary was damaged by hand, and the next start loaded the backup (4,040; the last change of 10 coins lost, as designed), set the damaged record aside, showed the toast and logged `save_recovered outcome=backup`; the start after that read the primary. Console clean.
**Save review:** `reviewer` REQUEST_CHANGES. Blocking: a downgrade lost the newer build's save within two saves (its record passed the checksum, so the older build rotated it into the backup and the next save pushed it out), the opposite of what the class and D27 promised. Fixed with a held slot that saves never touch and that a build able to read it loads again; only a save this build can read becomes the backup. Also fixed: the legacy key is read whenever nothing newer is readable and deleted only once an intact backup exists; the unreadable slot keeps the first copy; a newer-build save has its own outcome, toast and analytics value (`newer_version`) so a rollback does not look like a write bug; the WebGL claim was narrowed (one PlayerPrefs file synced to IndexedDB, so the backup does not protect against a lost sync). The agent's own downgrade test first simulated the newer build with the older storage, which is not the real case; rewritten to put the newer build's records in the slots. EditMode 228/228. Play Mode: a primary rewritten as version 4 loaded as `NewerVersion`, held untouched, toast and `save_recovered outcome=newer_version`.
**Agent miss, the local editor save lost:** to test the downgrade path on the real save, the agent copied the save to temporary keys, rewrote the primary and later restored it. An MCP call for the restore timed out but had run; the agent repeated it, and its "already restored?" check used `PlayerPrefs.GetString(key, null)`, which returns an empty string for a missing key, so the repeat wrote an empty string over the restored save and deleted the backup. The editor's local test progress (about 4,000 coins and the unlocked levels) is gone; the empty key was removed so the next start is a clean new profile. The browser save of the published game is separate and untouched. Rule added to STATUS: MCP calls that change state must be idempotent, and absence is checked with `HasKey`.
**Save re-review:** APPROVE_WITH_NITS, no blocking. Nits fixed: restoring a held save is its own outcome (`held_restored`, logged and told), so the cost of a rollback is measurable; a legacy fallback after a damaged first migrated record reports as a backup restore; a test now pins the rule that only a save this build can read becomes the backup (it fails with a checksum-only check). EditMode 229/229; Play Mode on the now empty editor save: a clean fresh start, console clean.
**Win effects on leaving a level (D24.5, 02-CODE_RULES §5):** the star chimes and the flying reward coins kept playing over the hub when the player left a level early (found by the GameFlow split review). `CoinFlight` now tracks its flights and can cancel them (sequences stopped, coins destroyed, callbacks not run); each owner gets its own instance, so cancelling the win's coins never touches the chest's. `WinFlow.Cancel` (on leaving the level and on dispose) stops the popup delay, the chimes and the coins; re-showing the win popup after the shop only stops the popup delay, so a running coin roll still lands. The chest's coin roll and "bottle full" popup are skipped when the hub is no longer visible, and `HomeFlow` is disposed. EditMode 229/229; Play Mode: the reward feedback was started and the level left in the same frame, both lists emptied, the roll flag reset, the flying coin objects gone the next frame; console clean.
**MCP misroute:** during this step a refresh and an EditMode test run reached the other open Unity project (GameLibrary) while sortgame was reloading; its console showed that project's logs. The run only executes that project's tests; sortgame was re-pinned and re-checked through `Application.dataPath` before every further call. MCP timeouts on sortgame were frequent this session (the editor stopped responding for several seconds at a time); every state-changing script was written so a repeat is harmless.
**D24.5 review:** `reviewer` REQUEST_CHANGES. Blocking: only the chest's counter roll and news were skipped; its coins still flew and clinked over a level started within about a second of claiming. Fixed: `HomeFlow.Cancel` runs on `PlayState.AttemptStarted` (campaign, lab and daily starts), the visibility check stays as a backstop. Also fixed: a win popup shown early (the shop opened and closed within 0.9 s of the win) now plays the reward chimes and coins itself, so the HUD counter no longer waits for a roll that never comes; the coin flights are one list of (sequence, coin) pairs; the chimes are stopped, not dropped, before new ones start. Exception recorded: no EditMode test for this fix, because the flows live in `UI`, outside the test assembly's references (§1, D26 testability step). EditMode 229/229; Play Mode: 12 chest coins in the air, a level started in the same frame, none left in flight and the news cancelled; the next frame showed only the HUD's own coin icon; console clean. Re-review: APPROVE, no findings.
**Hint searches over frames (D24.6, D28):** measured first: a hint one move off the stored solution froze the editor for 1.0–1.5 s on levels 17, 20, 25, 26 and 28; the tutorial hand is under a millisecond. The solver became a resumable `SolverRun` (split into `PackedRules`, `SolverNodes`, `SolverRun`, `SolveResult`; `SandSolver` is a thin front, `SandSolver.cs` left the size debt list), and `HintFinder` (out of `BoardPresenter`) advances it in slices of about 8 ms from the game flow's tick; moves, undo, an added glass and leaving the level cancel it, and the Hint booster is refunded then. Two stalls found by measuring the slices: a 28 ms rehash when the visited table doubled (the table is now sized for the budget up front) and a 2–5 ms overshoot from checking the clock every 256 states (now every 64). Result in the editor: median slice 8.3 ms, at most 3 slices per search above 10 ms (garbage collection). The size gate caught the agent's own extra line in `ApplyPour` (41 lines); the shared post-move steps became `StartTurn`. Found on the way: a failed hint in the lab refunded a booster the lab never took; fixed. EditMode 235/235 (shipped levels re-solved with the same minimums); Play Mode: a level-28 hint off the path shown and counted, a second tap refused while searching, Undo during a search cancelled it and refunded the hint; console clean. Not measured in a WebGL build.
**D24.6 review:** `reviewer` REQUEST_CHANGES. Blocking: `HintFinder` had no tests although the test assembly references Gameplay; added 8 (lookup, search to a legal move, stale solution, no restart while searching, cancel once and idle cancel, dead end, the budget limit pinned to shipped level 25). Fixed: no "board changed" toast when the level is left during a search (the presenter unbinds before cancelling, the booster flow checks `IsBound`); the debug solve cheat cancels a running search; a late hint keeps the player's selection; comments on table size and growth corrected. The new members pushed `BoardPresenter` from 419 to 427 lines and the size gate refused it; the animation sound cues moved to `BoardSoundCues`, and the file is 409 lines. Exception recorded: the lab refund fix has no EditMode test (`BoosterFlow` is in `UI`). EditMode 243/243; Play Mode: leaving level 28 during a search refunded the hint without the toast, the sound cues still subscribed; console clean. Re-review: APPROVE_WITH_NITS. Nit fixed: `HintFinder` takes its node budget (default 150,000), so the TooComplex test runs on a generated board with a budget of 5 instead of loading shipped level 25 and searching for a second; the late hint drawn beside a picked glass is the accepted trade-off. EditMode 243/243.
**History rewrite (AGENTS.md rule 9):** the log became a dry step record; the brief was removed; plans, decisions and docs lost every attribution; `git filter-branch --index-filter` removed the old log and the brief from all 72 commits and dropped attribution lines from every older version of the docs (two passes). Verified: 61 known phrases absent from all 201 file versions and from every commit message; the old log and the brief appear in no commit; the tip tree is unchanged by the rewrite.
