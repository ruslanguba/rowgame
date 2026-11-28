# STATUS — the only carrier of status

Rewritten completely at the end of every session (`ai/rules/01-PIPELINE.md` §5). Keep it short; history goes to `LOG.md`.

## Where we are

| Field | Value |
|---|---|
| In progress | — |
| Last closed steps | Order 04 glyphs wired in (play, close, retry, plus, check, ad; glyph sizing in buttons, the painted check as its own badge); 183/183 tests; 2026-11-28. Hub readability pass (counters with the picture in a wooden socket, icon + label centred in buttons, green main buttons, card text centred, opaque Levels overlay, painted HUD badges, product pictures in the shop popup); 2026-11-28. M12.7 painted UI kit; 2026-11-28 |
| Blockers | Push and Pages are the user's (AGENTS.md rule 4). M8.1 and M9.3 need a human. |
| HEAD | `main` = `fdf5157` (latest UI fixes on entry); `gh-pages` = `7bf734c` (build of `834a2f8`, no hub yet); local, unpushed. |
| Left uncommitted | Everything since `fdf5157`: the icon-art mapping, the readability pass, the order 04 glyphs (`Art/UI/icon_*.png` + meta, `UiArt.asset`), C# in `UI/` (`UiKit`, `ArtIds`, `HubScreen`, `HudView`, `MapScreen`, `PopupView`, `GameFlow`), `ai/art/ORDER-01-ui.md`, untracked `ai/art/ORDER-04-chatgpt.md`, `ai/plan/STATUS.md`, `ai/plan/LOG.md`. No commit requested. |
| Session | 2026-11-28, Claude Code; readability pass over every panel, order 04 glyphs wired in. |

## How to continue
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
