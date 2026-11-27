# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | — |
| Last closed steps | M9 sound, M10 UI style, M11 debts (hint cost, solver ~9x, late curve, aspect ratios), M8 Density spike; review fixed; WebGL 11.0 MB verified in the browser (lab level, slide-under, pours); 139/139 tests; 2026-11-27 |
| Blockers | Push and Pages are the user's (AGENTS.md rule 4). M8.1 and M9.3 need a human. |
| HEAD | `main` = `834a2f8` + this status; `gh-pages` = `7bf734c` (build of `834a2f8`); both local, unpushed |
| Left uncommitted | nothing |
| Session | 2026-11-26/27, Claude Code (desktop), orchestrator, autonomous mode (D07) |

## How to continue
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. DEV tab: "Board speed" (slow-mo / pause), "Lab: density levels" (the spike, outside progression).
- **Levels:** RUNBOOK §4 (generate, store solutions, validate; never touch `sortgame/` files while a generator job runs).
- **Art:** `tools/blender/render_hourglass.py` → copy the layers into `Art/Hourglass/` → `Hourglass > Art > Use Rendered Hourglass`. Sounds: `tools/blender/cut_sound.py`, clips in `Audio/`, bank built by Setup step 2, sources in `CREDITS.md`.
- **See an animation in Play Mode:** DEV "Board speed", or through MCP: tap only after the level has loaded, `Time.timeScale = 0.01`, poll the source `Body.localEulerAngles.z`, freeze with `Time.timeScale = 0`, screenshot, reset to 1.
- **Jump to a level (MCP):** resolve `IReadOnlyList<ITickable>` from `GameCompositionRoot.Container`, take `GameFlow`, invoke private `StartLevel(index)` or `StartLabLevel(index)`.
- **Do not:**
  - run long synchronous editor commands through MCP (D10);
  - build WebGL after a tweak: only at milestone close or on request (RUNBOOK §5);
  - name new files `*LifetimeScope.cs` (VContainer overwrites them);
  - edit `.unity`/`.asset` as text: use the `Hourglass > Setup / Art / Levels` menus;
  - stop MCP server processes (refused as destructive).

## Known environment facts
- The global git email is a work address. The repo-local identity is set; check it before every commit.
- `core.autocrlf=false` and `core.eol=lf` are set repo-locally.
- Two Unity projects are open on this machine: pin `sortgame@826506fd` and check `Application.dataPath` in mutating MCP snippets; routing can fall back to the other project during a reload.
- MCP can re-send a call after a timeout: avoid side effects in snippets that may take long.
- `Debug.Log` from MCP snippets does not show in `read_console`; record into `AppDomain.CurrentDomain.SetData` and read it back.
- The MCP screenshot tool sometimes leaves Play Mode paused: call `EditorApplication.isPaused = false` after a capture.
- Game View sizes "Portrait 9x16 (1080x1920)", "Tablet 3x4" and "Tall 9x20" exist in the Web group (indices 11, 9, 10); portrait is selected.
- Blender 5.2 renders on OptiX in about a minute for all layers. The system Python has no audio packages; Blender's `aud` cuts sounds.
