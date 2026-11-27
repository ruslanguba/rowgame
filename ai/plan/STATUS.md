# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | — |
| Last closed step | **M7 closed**: 2.5D art and sand motion, review fixed, 89/89 tests, WebGL 11.0 MB verified in the browser, `gh-pages` updated, 2026-11-26 |
| Blockers | Push is the user's (AGENTS.md rule 4). |
| HEAD | `main` = M7 close commit; `gh-pages` = M7 build; both local, unpushed |
| Left uncommitted | nothing |
| Session | 2026-11-26, Claude Code (desktop), orchestrator, autonomous mode (D07) |

## How to continue
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. The DEV tab opens the debug panel. Rendered art is on; `Hourglass > Art > Use Procedural Hourglass` switches back.
- **Re-render the art:** `"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P tools/blender/render_hourglass.py -- <out_dir>`, render into `ai/tmp/`, compare, copy the six layers (glass, posts, mask, cap, collar, lid; not the previews) into `sortgame/Assets/_Project/Art/Hourglass/`, then `Hourglass > Art > Use Rendered Hourglass`.
- **See an animation in Play Mode:** in the game, DEV > "Board speed" (1x / 0.25x / 0.1x / paused). Through MCP: tap only after the level has loaded (input is off during the intro), set `Time.timeScale = 0.01`, poll the source `Body.localEulerAngles.z`, then set `Time.timeScale = 0` and screenshot. Earlier note: set `Time.timeScale = 0.05` before triggering it (taps via private `BoardPresenter.OnTapped(world)`, flips via `TryFlip(index)`), then take screenshots; reset to 1.
- **Jump to a level in Play Mode (MCP):** resolve `IReadOnlyList<ITickable>` from `GameCompositionRoot.Container`, take the `GameFlow`, invoke private `StartLevel(index)`.
- **Do not:**
  - run long synchronous editor commands through MCP (D10);
  - run `Hourglass > Levels > Validate All` through MCP: it is synchronous, so use the `ShippedLevelsTests` test job instead;
  - name new files `*LifetimeScope.cs` (VContainer overwrites them);
  - edit `.unity`/`.asset` as text: use the `Hourglass > Setup` / `Hourglass > Art` menus;
  - stop MCP server processes (refused as destructive);
  - build WebGL after a tweak: only at milestone close or on request (RUNBOOK §5).

## Known environment facts
- The global git email is a work address. The repo-local identity is set; check it before every commit.
- `core.autocrlf=false` and `core.eol=lf` are set repo-locally.
- The MCP screenshot tool sometimes leaves Play Mode paused: call `EditorApplication.isPaused = false` after a capture.
- The editor runs throttled when unfocused, so Play Mode checks through MCP are slow (a few fps).
- Two Unity projects are open on this machine: pin `sortgame@826506fd` and check `Application.dataPath` in mutating MCP snippets; the routing can fall back to the other project during a reload.
- Game View sizes "Portrait 9x16 (1080x1920)", "Tablet 3x4" and "Tall 9x20" exist in the Web group (indices 11, 9, 10); portrait is selected.
- Blender 5.2 renders on OptiX in about a minute for all layers.
