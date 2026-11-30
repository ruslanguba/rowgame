# DECISIONS (ADR-lite)

One entry per decision that someone could reasonably question later. Newest last. Format: context → decision → alternatives → why.

## D01 — Keep Unity 6000.5.10f1 (2026-11-26)
- **Context:** the plan named 6000.3.24f1 LTS; the project was created on 6000.5.10f1.
- **Decision:** keep 6000.5.
- **Alternatives:** recreate the project on 6000.3 LTS.
- **Why:** the project was empty, so neither option cost much; moving on was cheaper. The risk is that the Unity MCP package commit `85c101f` was proven on 6000.3 only, so watch the first compile.

## D02 — One repo rooted above the Unity project; the agent workspace is committed (2026-11-26)
- **Context:** the role is "AI Game Creator". The agent process is the main evidence of skill, next to the game itself.
- **Decision:** the git root is `C:\Belka\rowgame`; Unity lives in `sortgame/`; `AGENTS.md`, `CLAUDE.md`, `.claude/` and `ai/` are committed. Only `.claude/settings.local.json` and `ai/tmp/` are ignored.
- **Alternatives:**
  - (a) Unity-only repo with the agent workspace outside git: rejected, because the AI workflow would become unverifiable claims;
  - (b) publish a curated snapshot of the workspace: rejected, because it gives two sources of truth and extra work.
- **Why:** a reviewer can trace every README claim to a real file. The roadmap and log are the working files themselves, not copies.

## D03 — Orchestrator + three roles; AGENTS.md as the entry point (2026-11-26)
- **Context:** the author's previous projects used 7 subagents (a refactor of a large codebase) and 3 thin role wrappers (a spec-driven game, multi-vendor then Claude Code only).
- **Decision:** the orchestrator writes code, tests and docs. The `unity-runner`, `reviewer` and `game-designer` roles are defined as procedures in `ai/rules/01-PIPELINE.md` §6 with thin Claude Code wrappers. `AGENTS.md` is canonical and `CLAUDE.md` imports it.
- **Alternatives:** an 8-agent team (scout, architect, developer, test-engineer, operator, reviewer, docs, designer).
- **Why:**
  - for a prototype of a few days, hand-offs on small modules cost more context than they save;
  - the three kept roles each remove real noise (Unity logs), add an independent view (review) or own the product skill the role is hired for (design);
  - tool-agnostic entry, because the job lists Claude Code, Cursor and Codex.

## D05 — VContainer as the DI container (2026-11-26)
- **Context:** a reflection-heavy container (Zenject in the reference project) needs stripping care on WebGL/IL2CPP; a container that avoids reflection keeps composition explicit without that risk.
- **Decision:** VContainer, with its source generator so injection needs no runtime reflection. Composition lives in `LifetimeScope`s under `Bootstrap`. `Core` and `Meta` never reference VContainer; they stay plain C# with constructor parameters.
- **Alternatives:**
  - no container: a hand-written composition root;
  - Zenject/Extenject: reflection-based, barely maintained.
- **Why:**
  - shows DI-framework fluency without the WebGL stripping risk;
  - VContainer is lighter and faster than Zenject and actively maintained.
- **Watch:** IL2CPP stripping of injected types. Verify the generated injectors on the first WebGL build; add `[Preserve]`/`link.xml` only if needed.

## D06 — Concept: Hourglass Sort (2026-11-26)
- **Decision:** build concept 1 from `ai/research/2026-11-26-concepts.md`: sand-layer sorting with a limited **flip** verb and a solver-derived move limit.
- **Why:**
  - best odds of a polished build in the time budget;
  - the solver directly drives difficulty (move limit = min moves + slack);
  - the flip is a creative hook;
  - the sand feel matches a rising trend.

## D07 — Autonomous mode (2026-11-26)
- **Context:** autonomous mode after the concept was chosen.
- **Decision:**
  - the orchestrator proceeds milestone by milestone without waiting for a go;
  - it commits locally at verified step boundaries (repo-local identity checked, no AI trailers) so that every checkpoint is recoverable;
  - it still **never pushes**, never runs `gh`, never touches other projects and never deletes user data;
  - decisions go here, progress goes to LOG/STATUS.
- **Why:** local commits are reversible and make the log auditable. Pushing stays manual.

## D08 — Product name "Sandflip" (2026-11-26)
- **Decision:** the product is called Sandflip, subtitle "hourglass sort". The code namespace is `Hourglass.*`.
- **Why:** a store-style search found no game with that name; it names the flip verb, which is the hook. The namespace follows the concept, so a rename would not touch code.

## D09 — UI, sprites and sounds generated in code (2026-11-26)
- **Decision:**
  - every screen is built at runtime by `UiKit`;
  - sprites come from signed-distance functions in `SpriteFactory`;
  - sounds are synthesised by `ProceduralSoundService`;
  - the scene holds only the camera, board, input and composition root, and an editor menu builds it.
- **Alternatives:** prefabs and imported art/audio.
- **Why:**
  - no hand-edited scene or prefab files: the project rules forbid text edits, and code is easier for agents to change and for reviewers to read;
  - the WebGL download stays small;
  - no third-party art licences;
  - the look is original by construction.
- **Cost:** UI layout iterations need Play Mode screenshots instead of the Scene view.

## D10 — Long editor work runs as async jobs, never as one synchronous MCP call (2026-11-26)
- **Context:**
  - a synchronous "Generate All" menu command (several minutes) timed out over MCP;
  - the server re-sent it about 14 times, so Unity ran stale code for about 25 minutes;
  - stopping the server process was correctly refused as destructive.
- **Decision:** editor commands that can take more than a few seconds run as `EditorApplication.update` jobs, and the menu call returns immediately. Long checks run as Test Runner jobs (`run_tests`, then `get_test_job` polling).
- **Why:** MCP calls have a timeout and retry. The editor main thread must stay free.

## D11 — Economy adjustments from the designer review (2026-11-26)
- **Decision:**
  - Booster Pack = 5 Undo, 3 Extra Glass, 5 Hints;
  - the interstitial counter starts at 0 every launch;
  - the continue price escalates 150/300/450 within one attempt;
  - L2 uses a strict flip requirement;
  - no double-reward offer on L1–3;
  - `flips_used` is logged on level end.
- **Kept as A/B candidates:** a rewarded ad refills all lives; the generous starting stock.
- **Why:** the arithmetic is in `docs/GDD.md` §8–9; each fix closes a value or pacing hole the review found.

## D12 — Layering exceptions made explicit (2026-11-26)
- **Context:** the reviewer flagged three asmdef references outside the §1 graph.
- **Decision:** the graph in `02-CODE_RULES.md` §1 now allows them, each with its reason:
  - `Editor` → Gameplay, Bootstrap and VContainer (the setup tool wires the scene; the level tools write `LevelCatalog`);
  - `Tests.EditMode` → Gameplay (the content gate reads `LevelCatalog`);
  - `Services` → PrimeTween (fake SDK latency).
- **Alternatives:**
  - move `LevelCatalog` into an engine-light Content assembly;
  - give the fakes an `IScheduler`.

  Both add indirection with no benefit for a prototype.
- **Why:** all three are editor-only or test-only dependencies, or a timing utility; none creates a runtime cycle.

## D13 — Review fixes: session invariants and flow re-entry (2026-11-26)
- **Decision:**
  - paid moves and extra glasses survive Undo (they are written into the snapshot history);
  - "cannot pour from a complete glass" is a board rule, not a UI filter; the solver prune was removed and the catalog re-validated;
  - `GameFlow` gains a single `SyncInput()` and `ReturnToSessionState()`, so after an ad, a purchase or a closed side popup the player always gets the offers of the current state;
  - a won level can never cost a life;
  - board rebuilds are deferred while an animation runs;
  - celebrate glows use standalone tweens;
  - the hint distinguishes "no solution" from "search budget hit";
  - all event subscriptions are symmetric.
- **Why:** each was a reviewer BLOCKING or SHOULD finding with a concrete repro. Regression tests cover the session cases.

## D14 — WebGL size settings (2026-11-26)
- **Context:** the first build was 16.1 MB compressed, and the wasm alone was 32.9 MB uncompressed.
  - The causes: the Unity splash texture (2.7 MB) and URP post-processing textures nobody uses (~3.5 MB).
  - `OptimizeSpeed` IL2CPP codegen produced 193 MB of generic C++.
  - The code optimisation mode was "build times".
- **Decision:**
  - splash off;
  - `postProcessData` removed from both URP renderers (the game uses no post-processing);
  - IL2CPP codegen `OptimizeSize` (full generic sharing);
  - managed stripping `Medium`; `link.xml` keeps our assemblies and VContainer whole;
  - wasm code optimisation `DiskSizeLTO`, set by `BuildTool` because the setting lives in `Library`.
- **Why:** download size drives CPI and drop-off in a browser demo, and runtime speed is irrelevant for a puzzle with a handful of sprites. Medium stripping is the safe middle; High is left as a later experiment, after a full Play-through of the build.

## D04 — `.mcp.json` without machine-specific paths (2026-11-26)
- **Decision:** `"command": "uvx"`, server pinned to `mcpforunityserver==9.7.3`, no `--offline`.
- **Why:** the file is public. An absolute path leaks the local user name, and `--offline` fails on any machine without a warm uv cache. The pinned version keeps runs reproducible.

## D15 — 2.5D look: Blender-rendered shell over 2D sand (2026-11-26)
- **Context:** the procedural 2D hourglass reads well but looks flat and generic. Full 3D in Unity would cost WebGL size and rework of the pour/flip animation.
- **Decision:**
  - static parts (glass shell, posts, caps, sand mask) are rendered in Blender as sprite layers at 200 px/unit, Blender units = world units;
  - the sand stays 2D (masked sprites), so gameplay, animation and the solver are untouched;
  - the camera looks down 8°, so cap tops show as ellipses;
  - a split world lights the scene: glossy rays see a bright sky (a readable glass rim), diffuse rays a dim one (no washed-out wood);
  - `HourglassArt` is optional: without it `GlassView` falls back to the procedural art. `Hourglass > Art` switches between them.
- **Why:** the first render lost the glass silhouette (a dim world gives no rim), and the hourglass shape is the game's identity. The second pass keeps the silhouette and adds volume for four 400 px textures. The render script is re-runnable, so the look can be iterated without touching code.

## D16 — Materials: a timeboxed "Density" spike after v1, not a rewrite (2026-11-26)
- **Context:** an idea to explore: sand, granules and liquids with densities, and tools that change their state (sieves, solvents, heat, cold).
- **Decision:**
  - v1 ships first (2.5D, Pages, gif);
  - then a 1–2 session spike: sand + two liquids that settle by density (pouring a heavy liquid slides it under a light one), with a kill criterion;
  - the sieve neck, solutions, burner and cold go into the GDD as a chaptered content roadmap only.
- **Why:** density strengthens the flip instead of competing with it, and makes a readable ad hook. The full "lab" is a different game and weeks of work; an unfinished big idea weighs less in a portfolio than a finished small one.

## D17 — Glass contents drawn by one shader, not by sprites (2026-11-26)
- **Context:** the 2.5D shell looked down 8°, but the sand was stacked flat rectangles under a sprite mask: straight boundaries, no visible top, shading across a rectangle instead of the curved glass.
- **Decision:**
  - `Hourglass/SandContent` (URP, unlit, WebGL2) draws all layers of a glass on one quad in glass-local units;
  - `GlassView` keeps one `SandSlot` (colour, amount 0..1) per unit and pushes cumulative heights and colours through a `MaterialPropertyBlock` in `LateUpdate`; pours tween the amounts;
  - the shader computes the glass profile itself (same curve as `SpriteFactory` and the Blender script), so no sand mask is needed; the material is created by `Hourglass > Setup > 2` and referenced from `GameConfig`, so the shader ships in builds.
- **Why:** curved boundaries and the top ellipse are what make the contents read as volume, and they are trivial per pixel but awkward with sprites. One renderer per glass instead of 2 x capacity sprites. The same shader is the base for the heap, neck flow and liquids (M7.3b, M8).

## D18 — Sound: authored clips through a bank, cues from the animation (2026-11-27)
- **Decision:** a `SoundBank` (Services) replaces chosen procedural sounds with CC0 clips (lid open, lid close, landing sand); everything else stays synthesised. `BoardView` raises cues when the animation reaches them; `BoardPresenter` plays from the cues.
- **Layering:** the editor-only `Editor` assembly now references `Services`, because Setup creates the `SoundBank` asset (02-CODE_RULES §1 updated).
- **Why:** the pour hiss used to start at the tap and the landing at the end of the turn, both out of step with what the player sees. The clips were chosen from the SoundTool index by measured features (no one listened yet; M9.3 is a manual listening check), so the bank keeps the procedural fallback for any clip that fails the ear test.

## D19 — Hints: a faster solver plus stored solutions (2026-11-27)
- **Context:** at the start of L17 and L26 a hint searched 7–10 s and then gave up.
- **Decision:** the solver searches packed glass codes in flat arrays with an exact open-addressing visited set (~9x faster, same results); the catalog stores one shortest solution per level, and hints on that path are a lookup.
- **Why:** a booster that freezes the browser and then fails is worse than no booster. Storing solutions costs a few hundred bytes per level; the bounded search remains for players who leave the path.

## D20 — The Density spike lives outside the progression (2026-11-27)
- **Decision:** lab levels have their own catalog and a DEV-panel entry; they never touch lives, stars, rewards, coins or ads, and end in their own popup. Boosters are free in the lab (no offer popup).
- **Why:** the spike has a kill criterion (spec 08); if it fails, removing it must not touch the main flow, saves or the 30-level content gate.

## D21 — The hub follows the studio line's formats, in our own theme (2026-11-28)
- **Context:** the prototype needed a meta layer, a shop and daily events, in the formats of the studio's line. Public store pages of the studio's sort line (Brilliant Sort, Color Cube Match, Strike Jam; spec 09 lists the sources) show one counter strip on top, a home screen with one hero object that shows progress and one large "Level N" button, and collection formats (themed galleries, big pictures, albums).
- **Decision:**
  - Shop / Home / Events tabs under one counter strip (lives, stars, coins with a plus, settings);
  - Home shows the current chapter's sand-art bottle (one coloured layer per won level, a chest when full) and "Level N"; the level path moved to a "Levels" overlay;
  - Shop and Events are card lists the flow builds from data, so the view stays dumb and the cards are easy to reorder for tests;
  - no lucky wheel (a gambling-like loop that answers no prototype question).
- **Why:** the formats are genre conventions and match what the studio ships; the look, names and art are ours (AGENTS.md rule 3). A themed-gallery format fits sand art naturally and gives Home a reason to exist beyond a Play button.

## D22 — Level of the Day is a side mode; the main catalog stands in for its pool (2026-11-28)
- **Decision:** the daily level runs next to the lab mode: it costs no lives, gives no stars and ends in its own popup; boosters cost as usual and count for quests. The pool is `GameConfig.DailyLevels`; while it is empty, levels 11–30 of the main catalog (solver-validated) stand in, picked by the local date.
- **Why:** a free daily attempt is the habit hook, and a lost life there would punish the player for trying the bonus. Generating a dedicated pool is a long editor job (RUNBOOK §4); the stand-in ships the feature now, and M12.5 replaces it without code changes.
- **Update (M12.5):** the pool exists: 14 levels from `Editor/DailyCurve.cs`, two weeks of rotation by the local date, mid-curve difficulty (min 12–20 moves, slack 3–4), layouts that never repeat the campaign (tested). The stand-in stays as a fallback for an empty config.

## D23 — Home after every win past the tutorial (2026-11-29)
- **Decision:** from level 3 on, the win popup's main button is "Continue" and leads to Home, where the won layer pours into the chapter's bottle; the next level is one tap on the Level button. The two tutorial levels chain straight into the next level; the last level goes home as before.
- **Why:** the bottle is the meta's progress bar; if the player never sees it fill, the meta does not exist for them. Returning to the meta screen after each win is the genre's usual loop, and it costs one tap per level.
- **Watch:** session length and level starts per session in the analytics (`level_start` after `level_complete`); if the extra tap shows up as drop-off, a "Next level" secondary button on the win popup is the fallback.

## D24 — Release-grade code from the start (2026-11-29)
- **Decision:** the prototype's code is held to the bar of a future release project, not of a throwaway demo.
- **First step:** game code depends on SDK facades only. `GameFlow` takes `IAds` and `IIap`; the simulated SDKs' developer-panel controls moved to `IAdsDebug` and `IIapDebug`, which the composition root passes as null with a real SDK (no debug buttons, no simulated ad overlay). Swapping in a real ad or store SDK is now a change in `GameCompositionRoot` only.
- **Why:** a prototype that passes its marketability test becomes the release codebase; shortcuts taken now (fakes wired as concrete types, a god-object flow, a fragile save) become the first sprint of rework.
- **Next candidates** (each a step of its own): split `GameFlow` (2,490 lines, 19 constructor parameters) into level, hub, shop and season flows; a save with a backup copy and a checksum instead of a silent reset on a corrupt file; hint and tutorial solving spread over frames instead of one synchronous search; one source of the board rules for `SandBoard` and the solver, or a generated cross-check.

## D25 — Size limits, enforced by a test (2026-11-29)
- **Context:** the code rules had no size limits, so neither the reviewer nor the tests stopped `GameFlow` from reaching about 2,500 lines across two partial files with a 19-parameter constructor; each feature landed next to the similar one.
- **Decision:** 02-CODE_RULES §2a: a file at most 400 lines, a method or constructor body at most 40, a constructor at most 8 parameters, no `partial` types. `CodeSizeTests` enforces them in every EditMode run; the 12 files, 43 bodies, 2 constructors and 2 partial files that broke a limit on that day are listed in `CodeSizeDebt` as a ratchet (may not grow, are removed once within the limit, and get a lower number when they shrink; nothing is ever added).
- **Why:** a written rule that nothing checks is a wish; the ratchet stops growth at once without demanding the whole refactor first, and each later split shows as a shorter list.
- **How it measures (scanner):** without a compiler. Comments, preprocessor lines and literals are blanked (interpolation holes parsed as code with their own literals); outside a body, a brace block is a body when its header declares a method, constructor, operator or accessor, or when a member's expression opens a lambda block; braces inside an argument list (`base(new X { ... })`) are initializers. Same-named bodies in a file are keyed by order. A file whose braces do not balance after blanking fails the gate, so a misread can never hide a long body. Constructor parameters come from reflection over the `Hourglass.*` assemblies (editor included). `SourceMeasureTests` pins the scanner on the risky constructs; `SizeRatchetTests` covers every ratchet outcome.

## D26 — GameFlow split into single-purpose flows (2026-11-29)
- **Context:** `GameFlow` held the whole game outside the board: 2,509 lines over two partial files, a 19-parameter constructor, the level loop, win and loss, boosters, ads, the shop, the season, the hub, the tutorial and the developer panel, with shared mutable fields between all of them (D25 debt list's largest entries).
- **Decision:** `GameFlow` stays the VContainer entry point and becomes the navigator: it builds about twenty flows in `Start` and routes input to them; each flow has one job (ARCHITECTURE "The flows"). State that several flows read moved to `PlayState`, and a counter only one flow needs lives in that flow (reset on `PlayState.AttemptStarted`); flows hold direct references along an acyclic graph, and the calls back up it go through `IFlowNavigator`, so nothing references in a circle; `FlowContext` carries what nearly every flow needs, every other dependency is an explicit constructor parameter; the container passes three parameter objects (`BoardRig`, `MonetizationServices`, `PresentationServices`), so `GameFlow` takes 8 parameters. The composition root was split per concern the same way.
- **Why:** a release codebase (D24) needs a place for each rule a reader can find by name and a reviewer can check in one screen; a class that does everything cannot be tested, reviewed or handed to a second developer.
- **Not a service locator:** `FlowContext` is built once with fixed members and passed explicitly; nothing is resolved from it by type at runtime. The trade-off: flows that need only two of its members still see all eight.
- **Behaviour:** a pure refactor. Leaving an attempt now clears the lab/daily flags after the board is unbound instead of before; `BoardPresenter.Unbind` raises no events, so nothing can observe the difference.
- **Review (REQUEST_CHANGES, fixed):** the board presenter, built inside the `BoardRig` factory, was no longer disposed by the container (its unsubscriptions never ran): it is a registration of its own again. Also fixed: single-owner counters moved out of `PlayState` into their flows; the store pipeline split from the shop offers (`StorePurchases`); `GameFlow.Dispose` is null-safe after a half-finished `Start`; carried-over literals named; the unused camera registration dropped.
- **Next testability step:** `PlayState` is pure enough to test, but `UI` is outside the test assembly's references (§1) and `Begin` reads `Time.realtimeSinceStartup`; moving it behind a clock into a testable assembly is a later step. Pre-existing and out of this refactor: the star chimes and flying coins were not killed when the player left the level (§5); fixed in D24.5 (each owner has its own `CoinFlight`, which can cancel its coins; `WinFlow.Cancel` stops the chimes too; `HomeFlow.Cancel` stops the chest's coins and news when any attempt starts). No EditMode test covers it: the flows live in `UI`, which the test assembly may not reference (§1); verified in Play Mode, and the testability step above covers it.
- **Result:** no file in `UI/Flow` over 262 lines, no body over 40, no partial type; `CodeSizeDebt` lost 2 files, 9 bodies (with the composition root's `Configure`), the 19-parameter constructor and both partial files.

## D27 — A save that survives a damaged write (2026-11-29)
- **Context:** the save was one JSON string in PlayerPrefs. A damaged value was read as "no save": the player silently started over, and the next save overwrote what was left. Per-key damage is real on registry and plist platforms (a write cut short, bit rot), and through our own bad writes or a hand-edited value. On WebGL, Unity keeps all PlayerPrefs in one file synced to IndexedDB, so a closed tab loses the latest changes of every slot together rather than damaging one value; the backup slot does not help there (from the engine's documented behaviour, not measured in a build).
- **Decision:** `ResilientSaveStorage` (Meta, engine-free) over an `IKeyValueStore` (PlayerPrefs) and an `ISaveSerializer` (JsonUtility):
  - every save is a record `hgs1:<FNV-1a checksum>:<json>`; a record whose checksum does not match is not loaded;
  - each save first moves the save it replaces into a backup slot when this build can read it, so a damaged latest save falls back to the one before (at most the last change is lost); a damaged or newer primary never pushes out the good backup;
  - a save written by a newer build is never loaded and never overwritten: it goes to a held slot that saves do not touch, and the next build that can read it loads it again (progress made in the older build meanwhile is replaced; downgrades are rare and short);
  - an older version is raised to the current one, since added fields default to "never" or "nothing yet";
  - a save nothing can read is copied to an "unreadable" slot for support; the first one stays;
  - the pre-checksum key is read whenever nothing newer is readable, and deleted only once an intact backup exists (the first migrated record is never the only copy).
- **The player is told:** a backup restore, an unreadable save or a save from a newer build shows a toast at startup and logs `save_recovered` with outcome backup / unreadable / newer_version / held_restored, so a write bug after a release shows up in the data, apart from rollbacks and stale caches.
- **Review:** the first version lost a newer build's save within two saves of a downgrade (its record passed the checksum and was rotated out), could delete an intact legacy save during the first migrated write, overwrote the set-aside copy and overstated the WebGL protection; all fixed, with tests for each path.
- **Not covered:** a player editing the save on purpose (the checksum is not a signature; that needs a server), and cloud sync between devices.

## D28 — Hint searches spread over frames (2026-11-29)
- **Context:** measured in the editor, a hint asked one move off the stored solution searched for 1.0–1.5 s on levels 17, 20, 25, 26 and 28 (up to the 150,000-node budget), and the game stood still meanwhile; on 25 and 26 it then answered "too complex". WebGL runs the same code on its only thread. The tutorial hand's searches on levels 1–2 take under a millisecond and stay synchronous.
- **Decision:**
  - Core: `SolverRun` is one breadth-first search that advances a given number of states per call; `SandSolver.Solve` runs it to the end (editor tools, tests, the generator) and `SandSolver.Start` hands it out. The solver was split by job: `PackedRules` (the rules on packed glasses), `SolverNodes` (states and the visited table), `SolverRun`, `SolveResult`.
  - Gameplay: `HintFinder` (moved out of `BoardPresenter`) looks the hint up on the stored path, or starts a run and advances it in slices of about 8 ms from the game flow's tick; a move, an undo, an added glass or leaving the level cancels it. The Hint booster is taken when asked, counted when the hint shows, and refunded when the search fails or is cancelled. A second tap while searching is refused.
  - The visited table is sized for the whole budget up front (2 MB for a hint), so growing the node arrays never rehashes 130,000 states in one frame (that was a 28 ms stall).
- **Result (editor):** median slice 8.3 ms; 0–3 slices per search above 10 ms (up to 25 ms, garbage collection after the node arrays grow); the answer arrives after about 1–1.5 s of a responsive game instead of a frozen one. Not measured in a WebGL build yet.
- **Also fixed:** a failed hint in the lab refunded a booster that the lab never took (free lab boosters); refunds now go only to boosters taken from the inventory or bought with coins (no EditMode test: `BoosterFlow` is in `UI`, outside the test assembly's references, D26).
- **Review:** the first version had no tests for `HintFinder` although it sits in a tested assembly (now 8 tests: lookup, search to a legal move, stale solution, no restart while searching, cancel once, idle cancel, dead end, budget limit, with the budget injected so it runs on a generated board); leaving a level during a search showed "the board changed" (the presenter now unbinds before cancelling); the debug solve cheat now cancels a running search; a late hint keeps the glass the player picked meanwhile; the animation sound cues moved to `BoardSoundCues` so `BoardPresenter` shrinks instead of growing. Not done: a golden expansion count from the pre-split solver (equivalence rests on every shipped level re-solving to its stored minimum and on reading the code).
