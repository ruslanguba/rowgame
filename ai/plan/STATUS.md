# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | Polish days before hand-in (2026-11-29). Done: juice, Sand Season, mobile web, readability, layout, the painted hand, the portfolio page (README, AI_WORKFLOW). |
| Last closed steps | Portfolio page: README as the landing (key art, play link, screens strip, pour GIF, pitch, AI section with numbers), AI_WORKFLOW updated for days 2–3; season overlay closed on level start; 197/197; 2026-11-29. Level map stars; even HUD; bigger controls; painted hand; 2026-11-29 |
| HEAD | `main` = the portfolio-page commit; `gh-pages` = `db68bf1` (build of `55c9750`; the season-overlay fix is not in it, unreachable through the UI). |
| Left uncommitted | Nothing tracked (the untracked `sortgame/Assets/Resources/` is a Performance Testing artefact of the build; not committed). |
| Session | 2026-11-29, Codex; order 05 v2 pose correction and delivery. Prior game work: Claude Code, M12 close and polish. |

## How to continue
- **Order 05 v2 delivered:** `ai/tmp/art_inbox/icon_hand.png` now has a palm-side tapping pose tilted about 30 degrees, index pointing up-left, adjacent clearly visible thumb and three curled fingers. It replaces the rejected upright back-view hand. PNG 1024x1024 RGBA, clear exterior, visible bbox (165,155)-(859,869), reviewed at 120px. New tap point approximately (203,165) in top-left PNG pixels, UV (0.1982,0.8389) from bottom left; the old centre-top tap point is obsolete. Verification: `ai/tmp/order05v2-verification.json`; preview: `ai/tmp/order05v2-preview120.png`; exact prompt/source/refs: `ai/tmp/order05v2-selected.json` and `ai/tmp/order05v2-prompt.txt`. Rejected v1 backed up in `ai/tmp/order05-rejected-v1/`. No Unity integration performed.
- **Order 04 (imported 2026-11-28):** the six files from `ai/art/ORDER-04-chatgpt.md` came to `ai/tmp/art_inbox/`: `icon_play`, `icon_close`, `icon_retry`, `icon_plus`, `icon_check`, `icon_ad` (PNG). Each is 1024x1024 RGBA with transparency and the symbol centred at about 70 percent of canvas. Exact prompt recipe: `ai/tmp/order04-prompts.json`; selected sources/full prompts: `ai/tmp/order04-selected.json`; verification: `ai/tmp/order04-verification.json`; inspected readability sheet: `ai/tmp/order04-readability.png`. Retry has its transparent opening; green check and blue video face are intact. During framing the close icon was cropped around its main connected symbol to exclude a tiny stray corner fragment. They are processed to 256 px in `Art/UI/` and imported.
- **Playable now:** open `sortgame/Assets/_Project/Scenes/Main.unity` and press Play. The hub opens on Home (first session goes straight into level 1). DEV tab: "Skip 1 day", "Open starter offer", "Fill the Sand Jar", "Board speed", "Lab: density levels".
- **Hub code:** `UI/Screens/HubScreen.cs` (view; card models in `Hub*.cs`), `UI/Flow/GameFlow.Hub.cs` (navigation, cards, claims, hooks, Level of the Day), services in `Meta/Daily/`.
- **Levels:** RUNBOOK §4 (generate, store solutions, validate; never touch `sortgame/` files while a generator job runs). The daily pool: `Hourglass > Levels > Generate Daily Levels` (rows in `Editor/DailyCurve.cs`), assigned to `GameConfig.DailyLevels`; with an empty config L11–L30 stand in.
- **Art:** hourglass: `tools/blender/render_hourglass.py` → `Art/Hourglass/` → `Hourglass > Art > Use Rendered Hourglass`. UI: RUNBOOK §3b (orders 01–03, `tools/art/process_ui_art.py`, `Hourglass > Art > Import UI Art`). Frames are 9-sliced by `ArtTool.FrameBorders`; buttons pick their painted frame by colour (`UiKit.FrameFor`); generator receipts and prompts are in `ai/tmp/order0*`.
- **Never crunch the UI art in one pass:** crunching ~50 textures ran the editor out of memory and crashed it (2026-11-28); the import uses plain DXT.
- **Edit scripts only with Play Mode stopped:** a save during Play triggers a domain reload mid-play and MCP times out.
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
