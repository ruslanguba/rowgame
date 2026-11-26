# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | — |
| Last closed step | M7.0 2.5D spike: Blender-rendered shell over 2D sand, procedural fallback, 82/82 tests, 2026-11-26 (D15) |
| Next step | **M7.1 art tuning** (warmer wood, less haze in empty glasses, sand shading, wet look), then a WebGL rebuild for `gh-pages`. After v1: **M8 materials spike "Density"** (D16) |
| Blockers | Push is the user's (AGENTS.md rule 4). The 2D vs 2.5D call is the user's; the spike result is in `docs/media/spike-2.5d-before-after.jpg`. |
| HEAD | `main` = M7.0 commit; `gh-pages` = `1458450` (feel-pass build, procedural art); both local, unpushed |
| Left uncommitted | nothing |
| Session | 2026-11-26, Claude Code (desktop), orchestrator, autonomous mode (D07) |

## How to continue
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. The DEV tab opens the debug panel. Rendered art is on; `Hourglass > Art > Use Procedural Hourglass` switches back.
- **Re-render the art:** `"C:/Program Files/Blender Foundation/Blender 5.2/blender.exe" -b --factory-startup -P tools/blender/render_hourglass.py -- <out_dir>`, render into `ai/tmp/`, compare, copy the four layers (not the preview) into `sortgame/Assets/_Project/Art/Hourglass/`, then `Hourglass > Art > Use Rendered Hourglass`.
- **Jump to a level in Play Mode (MCP):** resolve `IReadOnlyList<ITickable>` from `GameCompositionRoot.Container`, take the `GameFlow`, invoke private `StartLevel(index)`.
- **Do not:**
  - run long synchronous editor commands through MCP (D10);
  - run `Hourglass > Levels > Validate All` through MCP: it is synchronous, so use the `ShippedLevelsTests` test job instead;
  - name new files `*LifetimeScope.cs` (VContainer overwrites them);
  - edit `.unity`/`.asset` as text: use the `Hourglass > Setup` / `Hourglass > Art` menus;
  - stop MCP server processes (refused as destructive).

## Known environment facts
- The global git email is a work address. The repo-local identity is set; check it before every commit.
- `core.autocrlf=false` and `core.eol=lf` are set repo-locally.
- The MCP screenshot tool sometimes leaves Play Mode paused: call `EditorApplication.isPaused = false` after a capture.
- The editor runs throttled when unfocused, so Play Mode checks through MCP are slow (a few fps).
- Game View uses the "1125x2236" size (index 7 of the Standalone group); the custom "Portrait 1080x1920" entry is gone.
- Blender 5.2 renders on OptiX in about a minute for all layers.
