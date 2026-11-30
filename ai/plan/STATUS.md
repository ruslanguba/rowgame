# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | Release-grade code pass (D24, 2026-11-29). Done: SDK interfaces (D24.1), size gate (D24.2, D25), `GameFlow` split (D24.3, D26), resilient save (D24.4, D27), win effects stop with their screen (D24.5), hint searches spread over frames (D24.6, D28). |
| Last closed steps | Hint searches over frames D24.6 / D28 (reviewed: APPROVE_WITH_NITS after one REQUEST_CHANGES round): EditMode 243/243 (14 new); editor: median slice 8.3 ms where one search used to freeze the game for 1.0–1.5 s; Play Mode: a level-28 hint off the stored path shown, a search cancelled by Undo refunded. Win and chest effects stop with their screen D24.5 (reviewed: APPROVE after one REQUEST_CHANGES round): EditMode 229/229; Play Mode: win feedback (5 coins, 3 chimes) and chest coins (12) each cut off by leaving in the same frame, nothing left in flight. Resilient save D24.4 / D27 (reviewed: APPROVE_WITH_NITS after one REQUEST_CHANGES round, nits fixed): EditMode 229/229; Play Mode: legacy migration, damaged primary restored from the backup, a newer build's save held with its toast and `newer_version`; 2026-11-29. The developer's local editor save was lost by an agent test script (LOG). Before it: `GameFlow` split `c0ed809`. |
| Next step | **Agent, next:** one source of the board rules for `SandBoard` and `PackedRules` (or a generated cross-check), then the largest `CodeSizeDebt` entries (`HubScreen`, `GlassView`, `BoardView`); measure the hint slices in a WebGL build. **Manual:** push; phone check of the live build, sounds (M9.3), lab playtest (M8.1). |
| Blockers | M8.1 and M9.3 need a human; the phone check needs a phone. |
| HEAD | `main` = `c0ed809` (D24.1–D24.3), not pushed; `gh-pages` = `db68bf1` (build of `55c9750`; the refactors since change no behaviour). |
| Left uncommitted | D24.6 (Core/Solver split: PackedRules.cs, SolverNodes.cs, SolverRun.cs, SolveResult.cs, SandSolver.cs; Gameplay/Board/HintFinder.cs, BoardSoundCues.cs, HintResult.cs, BoardPresenter.cs; DebugTools.cs; HintFinderTests; UI/Flow/BoosterFlow.cs, GameFlow.cs; SolverRunTests, PackedRulesTests, CodeSizeDebt), D24.5 (CoinFlight.cs, WinFlow.cs, HomeFlow.cs, GameFlow.cs) and D24.4 resilient save: `Meta/Save/` (ISaveStorage.cs, SaveLoadOutcome.cs, IKeyValueStore.cs, ISaveSerializer.cs, SaveRecord.cs, ResilientSaveStorage.cs; SaveData.cs), `Services/Platform/` (PlayerPrefsKeyValueStore.cs, JsonSaveSerializer.cs; PlayerPrefsSaveStorage removed from PlatformServices.cs), `Services/Analytics/IAnalytics.cs` (`save_recovered`), GameFlow.cs (startup report), GameCompositionRoot.cs, tests (ResilientSaveStorageTests, SaveRecordTests, InMemoryKeyValueStore, InMemorySaveStorage), SaveLoadOutcome.NewerVersion; 02-CODE_RULES §6, TEST_PLAN §7, DECISIONS D27, ROADMAP, ARCHITECTURE, README, AI_WORKFLOW, LOG, STATUS. |
| Session | 2026-11-29, Claude Code; prompt-history review, no-prompts rule, SDK interfaces (D24.1), size gate (D25), GameFlow split (D26), resilient save (D27). |

## How to continue
- **Order 05 v2 delivered:** `ai/tmp/art_inbox/icon_hand.png` now has a palm-side tapping pose tilted about 30 degrees, index pointing up-left, adjacent clearly visible thumb and three curled fingers. It replaces the rejected upright back-view hand. PNG 1024x1024 RGBA, clear exterior, visible bbox (165,155)-(859,869), reviewed at 120px. New tap point approximately (203,165) in top-left PNG pixels, UV (0.1982,0.8389) from bottom left; the old centre-top tap point is obsolete. Verification: `ai/tmp/order05v2-verification.json`; preview: `ai/tmp/order05v2-preview120.png`; exact prompt/source/refs: `ai/tmp/order05v2-selected.json` and `ai/tmp/order05v2-prompt.txt`. Rejected v1 backed up in `ai/tmp/order05-rejected-v1/`. No Unity integration performed.
- **Order 04 (imported 2026-11-28):** the six files from `ai/art/ORDER-04-chatgpt.md` came to `ai/tmp/art_inbox/`: `icon_play`, `icon_close`, `icon_retry`, `icon_plus`, `icon_check`, `icon_ad` (PNG). Each is 1024x1024 RGBA with transparency and the symbol centred at about 70 percent of canvas. Exact prompt recipe: `ai/tmp/order04-prompts.json`; selected sources/full prompts: `ai/tmp/order04-selected.json`; verification: `ai/tmp/order04-verification.json`; inspected readability sheet: `ai/tmp/order04-readability.png`. Retry has its transparent opening; green check and blue video face are intact. During framing the close icon was cropped around its main connected symbol to exclude a tiny stray corner fragment. They are processed to 256 px in `Art/UI/` and imported.
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. The hub opens on Home (first session goes straight into level 1). DEV tab: "Skip 1 day", "Open starter offer", "Fill the Sand Jar", "Board speed", "Lab: density levels".
- **Flow code (D26):** `UI/Flow/GameFlow.cs` builds the flows and routes input; one class per job (ARCHITECTURE "The flows"): `HubFlow`/`HomeFlow` (hub), `ShopCards`/`EventCards` (cards), `ShopFlow`, `SeasonFlow`, `MetaHooks` (quests, jar, sprint, offer), `SideModes` (lab, Level of the Day), `LevelFlow`/`WinFlow`/`LossFlow`. Views in `UI/Screens/`, services in `Meta/Daily/`.
- **Levels:** RUNBOOK §4 (generate, store solutions, validate; never touch `sortgame/` files while a generator job runs). The daily pool: `Hourglass > Levels > Generate Daily Levels` (rows in `Editor/DailyCurve.cs`), assigned to `GameConfig.DailyLevels`; with an empty config L11–L30 stand in.
- **Art:** hourglass: `tools/blender/render_hourglass.py` → `Art/Hourglass/` → `Hourglass > Art > Use Rendered Hourglass`. UI: RUNBOOK §3b (orders 01–03, `tools/art/process_ui_art.py`, `Hourglass > Art > Import UI Art`). Frames are 9-sliced by `ArtTool.FrameBorders`; buttons pick their painted frame by colour (`UiKit.FrameFor`); generator receipts and prompts are in `ai/tmp/order0*`.
- **Never crunch the UI art in one pass:** crunching ~50 textures ran the editor out of memory and crashed it (2026-11-28); the import uses plain DXT.
- **Edit scripts only with Play Mode stopped:** a save during Play triggers a domain reload mid-play and MCP times out.
- **MCP calls that time out may still have run** (and may be retried by the server): scripts that change state must be idempotent, and "missing" must be checked with `PlayerPrefs.HasKey`, never with `GetString(key, null)` (it returns "" for a missing key).
- **Play Mode through MCP:** the editor advances about one frame per MCP call while unfocused, so fades look half-done in screenshots; check state from data (CanvasGroup alpha, wallet). Press UI buttons by finding them and invoking `onClick`. Set the Game View with `PlayModeWindow.SetCustomRenderingResolution(1080, 1920, ...)` before entering Play.
- **Jump to a level (MCP):** resolve `IReadOnlyList<ITickable>` from `GameCompositionRoot.Container`, take `GameFlow`; call `StartLevel(index)` through `GetInterface("IFlowNavigator")` (explicit implementation), or read the private field `_side` (`SideModes`) and call `StartLab(index)` / `StartDaily()`. Attempt state is in the private field `_state` (`PlayState`).
- **Do not:**
  - run long synchronous editor commands through MCP (D10);
  - build WebGL after a tweak: only at milestone close or on request (RUNBOOK §5);
  - name new files `*LifetimeScope.cs` (VContainer overwrites them);
  - edit `.unity`/`.asset` as text: use the `Hourglass > Setup / Art / Levels` menus;
  - write bash heredocs with C# interpolation: patches go through files written with the Write tool;
  - stop MCP server processes (refused as destructive).

## Known environment facts
- The global git email is a work address. The repo-local identity is set; check it before every commit.
- `core.autocrlf=false` and `core.eol=lf` are set repo-locally.
- Two Unity projects can be open on this machine: pin `sortgame@826506fd` and check `Application.dataPath` in mutating MCP snippets; routing can fall back to the other project during a reload.
- MCP can re-send a call after a timeout or a transport error: check state before repeating a call with side effects.
- `Debug.Log` from MCP snippets does not show in `read_console`; record into `AppDomain.CurrentDomain.SetData` and read it back.
- MCP screenshots must go to a project-relative folder: `Captures/` (git-ignored).
- Blender 5.2 renders on OptiX in about a minute for all layers. The system Python has PIL (used to compose `docs/media` images) but no audio packages; Blender's `aud` cuts sounds.
