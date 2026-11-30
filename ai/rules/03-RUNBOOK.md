# 03 — Runbook: commands and environment

## 0. Environment
| Item | Value |
|---|---|
| Repo root | `C:\Belka\rowgame` (git, `origin` = github.com/ruslanguba/rowgame, branch `main`) |
| Unity project | `C:\Belka\rowgame\sortgame`, Unity **6000.5.10f1**, URP 17.5, Input System 1.20, Test Framework 1.7 |
| Unity MCP | package `com.coplaydev.unity-mcp` @ `85c101f`; server `uvx mcpforunityserver==9.7.3` (`.mcp.json`) |
| Python | 3.12 (guard hook self-test) |
| Shells | PowerShell 5.1 (primary), Git Bash |

## 1. Git
```powershell
git -C C:\Belka\rowgame status --short
git -C C:\Belka\rowgame log -5 --oneline
git -C C:\Belka\rowgame config user.email   # must be 122637366+ruslanguba@users.noreply.github.com
```
- Repo-local config: `user.name=ruslanguba`, `user.email=<noreply above>`, `core.autocrlf=false`. The text is stored as LF (`.gitattributes`).
- Commit only on the user's request. No AI trailers. Never push and never run `gh` unless asked.
- The `gh-pages` branch holds only the WebGL build output (§5). The user pushes it.

## 2. Unity MCP session start
1. Load the `unity-mcp-skill` skill (Claude Code).
2. Read the resource `mcpforunity://instances`. The instance path must be `C:/Belka/rowgame/sortgame`. If several instances are connected, call `set_active_instance` with the exact `Name@hash`.
3. Read the `editor_state` resource; wait while `isCompiling` is true.
4. **Before every mutating call** (refresh, compile, menu item, play, asset change): if `set_active_instance` failed or a domain reload just happened, read `mcpforunity://instances` again, pin `sortgame@826506fd`, and confirm `Application.dataPath == "C:/Belka/rowgame/sortgame/Assets"` with a read-only snippet. With only another project connected, stop: the server routes un-pinned calls to whatever instance it has (2026-11-28: a refresh reached the other project this way).

## 3. Compile → console → tests (after every script change)
1. `refresh_unity` (force compile).
2. Poll `editor_state` until `isCompiling == false`.
3. `read_console` with types Error and Warning. Report the first three errors as `file:line: code — text` and stop there.
4. `run_tests` (EditMode; name a filter when targeted), then `get_test_job` until it finishes. Report `RUN: PASS n/n` or `RUN: FAIL n/m` plus the failing names.
5. Never leave Play Mode running: after a smoke check call `manage_editor` with stop, then `read_console` again.

If any step can't run: `UNVERIFIED: <which step, why>`.

## 3b. UI art
- Order: `ai/art/ORDER-01-ui.md` (list) and `ai/art/ORDER-01-chatgpt.md` (one paste for ChatGPT). Downloads go to `ai/tmp/art_inbox/` under any names.
- The agent looks at every image, writes a mapping (`{"file.png": {"name": ..., "size": ...}}`, sheets as `{"sheet": [4 names]}`), then runs `python -I tools/art/process_ui_art.py <mapping.json> ai/tmp/art_inbox sortgame/Assets/_Project/Art/UI`.
- In Unity: `Hourglass > Art > Import UI Art` (sprite settings, `UiArt.asset`, config). Names live in `Gameplay/Config/ArtIds.cs` (with `ForIcon`, the picture for each procedural icon kind; `ArtIdsTests` checks every name is delivered); `UiKit.TryArt` puts an illustration on an icon and keeps the procedural one when it is missing.

## 4. Levels and solver
- **Level of the Day pool:** rows in `Editor/DailyCurve.cs`; `Hourglass > Levels > Generate Daily Levels` writes `Levels/DailyCatalog.asset`, stores solutions and assigns it to the config (about 80 s). `DailyLevelsTests` gates it.
- **Curve:** one row per level in `Editor/LevelCurve.cs` (colours, empty glasses, flips, wet glasses, slack, min-move range, flip-required). Rationale in `docs/GDD.md` §4.
- **Generate:** `Hourglass > Levels > Generate All (seeded)`. An editor-update job, one level per tick; seeds depend only on the level index, so unchanged rows reproduce the same levels. The whole catalog is written at the end, so a script reload during the job loses the run: **do not touch files under `sortgame/` while it runs.** A level with a strict row (a high min-move floor) can block the editor for many minutes inside its tick; progress goes to `sortgame/Logs/Editor.log` (`[LevelTools] Lxx ...`).
- **Store solutions:** `Hourglass > Levels > Store Solutions` (also an update job) writes one shortest solution per level; hints on that path are instant. The generator writes solutions too; re-run this after editing levels by hand.
- **Validate:** run the `ShippedLevelsTests` test job (solvable, stored minimum still matches, move limit ≥ minimum, stored solution replays in exactly `MinMoves`). The menu `Validate All` does the same synchronously; do not call it through MCP (D10).
- **Solver:** `Core/Solver/SandSolver.cs`, BFS over packed glass codes; ~150k states/s in the editor. The rules mirror `SandBoard`; the stored minimums and the replay tests keep the two in step.

## 5. WebGL build and publish
- **When (rule, 2026-11-26):** build only when a milestone closes or the user asks. Never after a tweak: a build blocks the editor for minutes. Verify tweaks in Play Mode instead.
- **Build:** `Hourglass > Build > WebGL`. It only queues the build on a one-shot `EditorApplication.update` hook and returns, so it is safe through MCP. Watch `sortgame/Logs/Editor.log` for `[BuildTool] WebGL build succeeded.` and the size table.
  - Never call `BuildTool.BuildWebGL()` directly through MCP: it blocks for minutes and the call would time out and be retried.
- **Settings (D14):** Gzip + Decompression Fallback (GitHub Pages sends no `Content-Encoding`); template `PROJECT:Portrait`; splash off; IL2CPP codegen `OptimizeSize`; stripping `Medium`; wasm `DiskSizeLTO` (set by `BuildTool`).
- **Template** (`Assets/WebGLTemplates/Portrait`): a loading screen in the game's style (`TemplateData/icon.png`, a brass progress bar), the frame kept inside the safe area (notch, home indicator), a "turn your phone upright" notice for phones held sideways, long-press menus off, and `devicePixelRatio` capped at 2 (3x phones would triple the fill rate). The DEV panel shows fps and the screen size for checks on a phone.
- **Output:** `Builds/WebGL/` at the repo root, git-ignored on `main`. `.nojekyll` is added and `*_DoNotShip` symbol folders are deleted.
- **Local check:** run the `webgl-local` configuration in `.claude/launch.json` (`python -m http.server 8765` on the build folder; no `Content-Encoding` header, like GitHub Pages), then open `http://127.0.0.1:8765`.
- **gh-pages:** the branch is created from the build folder with a temporary index, so `main`'s checkout is never touched:
  ```bash
  export GIT_INDEX_FILE=<scratch>/ghpages.index
  git --work-tree=Builds/WebGL add -A -f .
  tree=$(git write-tree); commit=$(git commit-tree "$tree" -m "WebGL build <sha>")   # add -p <old gh-pages> for history
  git update-ref refs/heads/gh-pages "$commit"; unset GIT_INDEX_FILE
  ```
  The user pushes: `git push origin gh-pages`. Then GitHub → Settings → Pages → branch `gh-pages`, folder `/`.
- **Report** the build size (total, `.wasm`, `.data`) in LOG.

## 6. Filesystem guard
```powershell
python C:\Belka\rowgame\.claude\hooks\guard_writes.py --self-test
```
The guard blocks shell writes outside the repo, the Claude temp folder and the Claude memory folders. It is registered in `.claude/settings.json` only with the user's OK.
