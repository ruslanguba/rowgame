# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | — |
| Last closed steps | M12.5 Level of the Day pool (14 levels, 176/176 tests); before it M12 meta hub (spec 09, D21–D22): Shop / Home / Events tabs, sand-art shelf, daily calendar, quests, Level of the Day, Sand Sprint, Sand Jar, gifts, starter offer; review fixed (popup lock after the daily level); 160/160 tests; aspects 9:16, 3:4, 9:20 checked in the editor; 2026-11-28 |
| Blockers | Push and Pages are the user's (AGENTS.md rule 4). M8.1, M9.3 and the art order need a human. |
| HEAD | `main` = `c51021b` (daily pool) + this status; `gh-pages` = `7bf734c` (build of `834a2f8`, no hub yet); both local, unpushed |
| Left uncommitted | nothing |
| Session | 2026-11-27/28, Claude Code (desktop), orchestrator, autonomous mode (D07) |

## How to continue
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. The hub opens on Home (first session goes straight into level 1). DEV tab: "Skip 1 day", "Open starter offer", "Fill the Sand Jar", "Board speed", "Lab: density levels".
- **Hub code:** `UI/Screens/HubScreen.cs` (view; card models in `Hub*.cs`), `UI/Flow/GameFlow.Hub.cs` (navigation, cards, claims, hooks, Level of the Day), services in `Meta/Daily/`.
- **Levels:** RUNBOOK §4 (generate, store solutions, validate; never touch `sortgame/` files while a generator job runs). The daily pool: `Hourglass > Levels > Generate Daily Levels` (rows in `Editor/DailyCurve.cs`), assigned to `GameConfig.DailyLevels`; with an empty config L11–L30 stand in.
- **Art:** `tools/blender/render_hourglass.py` → `Art/Hourglass/` → `Hourglass > Art > Use Rendered Hourglass`. UI illustrations will arrive in `Art/UI/` (order 01); check size, alpha and margins before wiring.
- **Play Mode through MCP:** the editor advances about one frame per MCP call while unfocused, so fades look half-done in screenshots; check state from data (CanvasGroup alpha, wallet). Press UI buttons by finding them and invoking `onClick`. Set the Game View with `PlayModeWindow.SetCustomRenderingResolution(1080, 1920, ...)` before entering Play.
- **Jump to a level (MCP):** resolve `IReadOnlyList<ITickable>` from `GameCompositionRoot.Container`, take `GameFlow`, invoke private `StartLevel(index)`, `StartLabLevel(index)` or `StartDailyLevel()`.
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
