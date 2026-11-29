# How Sandflip was built with AI

An honest account of building this prototype with coding agents. The process artefacts are committed: the entry point `AGENTS.md`, the rules and plan in `ai/`, the role definitions in `.claude/agents/`, and the session log in `ai/plan/LOG.md`. Every claim here can be checked against them.

## Tools
| Tool | Used for |
|---|---|
| **Claude Code** (desktop app, Opus-class model) as the **orchestrator** | Planning, all C# code, tests, editor tools, docs, git, driving Unity |
| **Unity MCP** (`com.coplaydev.unity-mcp` + `mcpforunityserver`) | Compiling, reading the console, running tests, executing editor menu items and C# snippets, Play Mode, screenshots |
| Subagent **`game-designer`** (`.claude/agents/game-designer.md`) | GDD and test plan: economy arithmetic, difficulty curve, KPI gates, ad creatives |
| Subagent **`reviewer`** (`.claude/agents/reviewer.md`) | Independent read-only review of the code diff |
| Subagent **`unity-runner`** | Defined for long compile/test loops; the orchestrator ran MCP directly this time (see "What I would change") |
| **Blender 5.2, headless** | The 2.5D hourglass: the agent wrote `tools/blender/render_hourglass.py`, ran it from the shell, and judged the renders from composites it built with Pillow |
| Built-in browser pane | Playing the local and the published WebGL build at phone size: input timing, load, readability; enabling GitHub Pages; reading public store pages for the meta research |
| Web search | Market scan (AppMagic-based reports) behind the concept choice |

## How tasks were given
   - worked milestone by milestone;
   - committed locally at verified checkpoints;
   - recorded every decision in `ai/plan/DECISIONS.md`;
   - never pushed.
4. **Task cards to subagents.** Each card states the goal, context files, scope, acceptance criteria and the report format (`ai/rules/01-PIPELINE.md` §6).

## What the agent did well
- **The solver became a product feature.** It sets each level's move limit (minimum + slack), drives the tutorial hand (always the next optimal move, no scripted steps) and powers the Hint booster at runtime.
- **Test-first core.** The engine-free Core and Meta were green (47 tests) before any view existed. The suite grew to 82 tests, including a content gate that re-solves all 30 shipped levels.
- **The designer role challenged the economy.** It reviewed the implemented numbers and found:
  - the Booster Pack was the worst value in the shop;
  - interstitials could fire on the first win of every launch;
  - the flip tutorial could be skipped.
  
  All three were fixed in code and recorded as decisions.
- **Independent review paid for itself.** The reviewer subagent had none of the context of how the code was written. It found seven blocking bugs in the game flow that the orchestrator's happy-path smoke tests had missed.
- **A small WebGL footprint by construction:** synthesised sounds, UI built in code from a few 9-sliced frames, a dynamic TMP font, no VFX Graph; 13 MB with the whole painted UI.
- **Art by order, checked like code.** Every generated image was opened, measured (alpha, margins, size) and judged at the size it ships before it was wired; two deliveries were rejected (flat vector fills; a tutorial hand whose pose read as a rude gesture) and re-ordered with tighter wording.
- **Playing its own build.** The agent opened the published build in a browser pane at phone size, played the first levels and turned what it saw into a ranked fix list (text about 9 pt, grey buttons that read as broken, off-style placeholders, a violet level backdrop after a warm hub).

## Where it failed, and how that was caught
| Miss | Caught by | Fix |
|---|---|---|
| Removing template packages left Unity blocked behind modal "Opening file failed" and "Missing Signature" dialogs; MCP calls timed out | Editor log plus a UI Automation check of Unity's windows | Dismissed only the dialogs for removed packages; noted the unsigned PrimeTween and VContainer packages as expected |
| VContainer's editor silently overwrote a new `GameLifetimeScope.cs` with its script template | The file-changed notice on the next turn | Renamed to `GameCompositionRoot` and documented why in the class comment |
| A long synchronous menu command (level generation) timed out, and the MCP server kept re-sending it; Unity ran stale code for about 25 minutes | Editor log showing repeated `Handling menu item command` | Made generation an editor-update job (one level per tick). Rule: never run a long synchronous editor command through MCP |
| The first difficulty curve was infeasible: "flip required" with 2 empty glasses never happens | The generator's own failure report | Flip-required levels use 1 empty glass |
| The scene builder lost the config reference: an asset handle was invalidated by `NewScene` | Play Mode smoke: the composition root logged missing references | Reload the asset after creating the scene |
| The pour tilted away from the target; nested-tween errors from PrimeTween | Screenshots in Play Mode, console | Corrected the tilt maths; added `SnapToRest` for use inside sequence callbacks |
| The star icon looked like a flower | Screenshot review | Exact star-polygon distance function |
| Gold section titles vanished on the new warm backdrop | Play Mode screenshots after wiring the art | Titles sit on dark pills |
| The first WebGL build weighed 16.1 MB: the Unity splash texture, URP post-processing textures that were never used, and "build times" code optimisation | Build report in the editor log, read before publishing | Splash off, `postProcessData` removed from both renderers, `DiskSizeLTO`, set by the build tool itself (the setting lives in `Library`, not git) |
| A build queued with `delayCall` never started: that editor session's `delayCall` queue had stalled | Editor log silent for 10 minutes; reflecting over the delegate list showed the queue | Queue builds on a one-shot `EditorApplication.update` hook (it always ticks, because the MCP bridge runs on it); the duplicate queued entries were removed first |
| Lost taps, found only in the browser build:<br>1) `wasPressedThisFrame` misses a press released in the same frame;<br>2) `IsPointerOverGameObject()` answers from a stale hover, so the first board tap after a UI button was swallowed (every touch "teleports" the pointer);<br>3) a single pending-tap slot dropped taps when several arrived in one slow frame | Browser automation against the WebGL build. The hidden browser pane ran at a low frame rate, which reproduced the slow-phone case | InputAction press events, an explicit UI raycast at the press position, and a gesture queue. Verified: four rapid taps in a throttled tab all land |
| The first 2.5D render lost the glass silhouette (a dim world gives glass no rim) and looked flat | The agent's own before/after composite | Camera tilted 8°; a "split world" (bright for glossy rays only) draws the rim without washing out the wood |
| The lit edge on every sand layer had been invisible since M1 (its offset landed outside the mask) | Found while rewriting the sand | The sand became a shader (D17); the edge is part of it |
| A tap buffered during a pour was replayed inside the pour sequence and stopped its nested tweens | A Play Mode check through MCP that tapped twice in one frame | Pour and flip completion fire on the next frame |
| A scripted find-and-replace also patched the body of the method it introduced, making it call itself | The agent's read-back before compiling | Patches go through files and are read back |
| Review of M7: the last units of a multi-unit pour snapped to full height; the heap formed before the stream landed; an unused texture shipped in the build | **The `reviewer` subagent** | Pour timing extracted to `PourTiming` with tests; heap waits for the stream; mask dropped from the build |
| Hints froze for 7–10 s at the start of the hardest levels and then gave up | The agent measured hint cost while paying a planned debt | Solver rewrite (~9x) and stored shortest solutions (D19) |
| Two generator runs blocked the editor for about an hour inside one tick (a too-strict finale floor; too-tight lab rows), and the first error message blamed the wrong cause | The editor log; the rejection counts | Rows loosened to shapes that generate at once; the message now separates "did not need the slide" from "unsolvable / out of range"; RUNBOOK §4 warns |
| A sliding pour would have shown water growing on top of the oil, then snapping under it | A frozen frame of the first lab pour | The view inserts the new units at their landing index; the oil visibly floats up |
| **Every layer drew in the bottom layer's colour in WebGL only** (fine in the editor): the shader indexed a uniform array with a loop-computed index | Playing level 1 of the WebGL build in the browser: two-colour glasses looked one colour | Colours are read inside the unrolled loops with constant indices |
| While one Unity project reloaded, MCP silently routed calls to the other open project | The editor state reported a different Unity version and scene | Pinned the instance again; mutating snippets now check `Application.dataPath` first |
| MCP routed calls to the other open Unity project several more times while sortgame reloaded, including two asset refreshes with compilation | `Application.dataPath` in the next call; `mcpforunity://instances` | Re-pin after every reload; mutating snippets check the path first |
| Framed buttons never got their padding or auto-sizing: the frame was applied before the button's row and label existed | **The `reviewer` subagent**, reading the code (no screenshot showed it) | The frame fit runs again once the row is built; a 44-character test label now shrinks to fit |
| **Seven state-transition bugs the agent's own smoke tests missed:** input left disabled after a rewarded continue; a soft-lock when resizing mid-animation; a won level that could cost a life; popups that lost the continue offer; Undo erasing paid moves and glasses; glow tween errors; layering-rule breaks | **The independent `reviewer` subagent** (read-only; it checked PrimeTween behaviour against the package source) | Fixed in one commit with regression tests; the rule exceptions documented (D12, D13) |

## Time
Wall-clock. Day 1 (2026-11-26) is timed per milestone; days 2–3 (2026-11-28/29) are listed by content. The detail is in `ai/plan/LOG.md`.

| Milestone | Budget | Actual | Notes |
|---|---|---|---|
| M0 setup, concept, agent workspace | ½ day | ~1 h 05 m | including market research and two rounds of layout discussion |
| M1 core + tests | 1 day | ~25 min | Core and Meta with 47 tests |
| M2 solver, generator, levels | ½–1 day | ~1 h | of which ~17 min of generator compute, plus ~25 min lost to the MCP retry loop |
| M3 meta, stubs, UI, flow | 1 day | ~1 h | written in parallel with the designer docs |
| M4 juice, polish, WebGL, README, review | 1 day | ~2 h 50 m | including the review round and the size work (16.1 → 10.75 MB) |
| M6 feel pass | — | ~40 min | pace, tap buffer, swipe, grains, reward juice |
| M9–M11 sound, UI style, debts | — | ~2 h | run autonomously; includes ~1 h of a generator tick that found nothing |
| M8 Density spike | 1–2 sessions | ~1 h 10 m | rules, generator, 5 lab levels, visuals, tests |
| M12 meta hub, daily pool | — | day 2 | services with a fake clock, Shop / Home / Events, Level of the Day pool |
| M12.6–M12.7 painted UI | — | day 2 | four art orders, the kit wired through 9-slice frames, the hub redesigned around it, review fixes |
| Polish before hand-in | — | day 3 | juice (the pour home), the Sand Season pass, the mobile web page, readability and layout from playing the live build, a fifth art order |

## What I would change next time
- **Ask the layout question once**, with its portfolio trade-offs, before touching git.
- **Route every long editor operation through the `unity-runner` role, as an async job.** Two incidents (the blocking dialogs and the retry loop) came from running long synchronous work through MCP on the main thread.
- **Install the WebGL module at setup**, not at build time.
- **Check animations on frozen frames from the start.** Screenshots of a 0.4 s pour at normal speed caught nothing; the lid and stream problems became obvious only once the agent paused time mid-pour. The DEV "Board speed" button now does that for anyone.
- **Look at the real build on a phone from the first UI day.** The editor's Game view at 1080x1920 hid that the text was 9 pt on a phone; the fix came only after the agent played the published build at 375 pt wide.
- **Write art orders like specs with negative examples.** The two rejected deliveries both came from wording that left a look open ("plain middle", "pointing up").
