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

## 2. Unity MCP session start
1. Load the `unity-mcp-skill` skill (Claude Code).
2. Read the resource `mcpforunity://instances`. The instance path must be `C:/Belka/rowgame/sortgame`. If several instances are connected, call `set_active_instance` with the exact `Name@hash`.
3. Read the `editor_state` resource; wait while `isCompiling` is true.

## 3. Compile → console → tests (after every script change)
1. `refresh_unity` (force compile).
2. Poll `editor_state` until `isCompiling == false`.
3. `read_console` with types Error and Warning. Report the first three errors as `file:line: code — text` and stop there.
4. `run_tests` (EditMode; name a filter when targeted), then `get_test_job` until it finishes. Report `RUN: PASS n/n` or `RUN: FAIL n/m` plus the failing names.
5. Never leave Play Mode running: after a smoke check call `manage_editor` with stop, then `read_console` again.

If any step can't run: `UNVERIFIED: <which step, why>`.

## 4. Levels and solver
_Filled in at M2: generator menu path, validator command, how to regenerate and re-validate all shipped levels._

## 5. WebGL build and publish
_Filled in at M4. Fixed requirements:_
- Publishing Settings → Compression **Gzip** + **Decompression Fallback** (GitHub Pages sends no `Content-Encoding`).
- A WebGL template with a centred 9:16 canvas on desktop.
- Output to `Builds/WebGL/` (git-ignored on `main`). It is copied to the `gh-pages` branch with a `.nojekyll` file.
- Report the build size (total and `.data`/`.wasm`) in LOG.

## 6. Filesystem guard
```powershell
python C:\Belka\rowgame\.claude\hooks\guard_writes.py --self-test
```
The guard blocks shell writes outside the repo, the Claude temp folder and the Claude memory folders. It is registered in `.claude/settings.json` only with the user's OK.
