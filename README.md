# Sandflip: hourglass sort

![Sandflip key art](docs/media/key-art.jpg)

**Sort coloured sand between hourglasses, and when you're stuck, flip one over.**
A hybrid-casual sort puzzle with a full meta layer, built in Unity 6 by one developer directing AI agents, as a portfolio piece for an AI Game Creator (R&D) role.

> ▶ **Play in the browser (phone or desktop):** https://ruslanguba.github.io/rowgame/

![Home with the sand-art bottle, a level, Events and the Sand Season](docs/media/screens.jpg)

## In 30 seconds
- **A known genre with one new verb.** Sand sort is a proven hybrid-casual format; the twist is **FLIP**: turn a glass upside down and its buried colour comes to the top. A solver proves every one of the 30 levels solvable and sets its move limit.
- **The meta of a live game, at prototype scale.** A home screen whose hero is a sand-art bottle filled one layer per won level, a shop, daily events, a 14-day **season pass** with a paid row, lives, stars and boosters. Every system is engine-free, tested and logged for a marketability and retention test.
- **Built by an AI pipeline, in the open.** Claude Code wrote all of the code and docs and drove the Unity editor through MCP; image generators painted the UI from orders the agent wrote. The whole process, including the mistakes, is committed: [How it was made](#how-it-was-made-with-ai).

![The won layer pours into the chapter's bottle](docs/media/bottle-pour.gif)

## The game
- **Core loop:** tap a glass to lift it, tap another to pour the top layer onto the same colour or into an empty glass. Win when every glass holds one colour; lose when moves run out or nothing can move.
- **FLIP:** a limited number of flips per level turns a glass over and reverses its layers. Later levels need flips, and "wet sand" glasses cannot flip.
- **30 levels** from seeds along a difficulty curve (more colours, fewer empty glasses, less slack). A BFS solver validates each level, stores its shortest solution and powers the Hint booster and the tutorial hand.
- **Onboarding without text walls:** a painted hand points at the solver's next best move on levels 1–2, with one short tip at a time.
- **Boosters:** Undo, Extra Glass, Hint.
- **Meta hub** ([spec 09](ai/specs/09-meta-hub.md)): counters on top, Shop / Home / Events tabs below.
  - **Home:** the chapter's sand-art bottle and one big "Level N" button. After each win the player comes home and watches the won layer pour in; a full bottle pops a chest that bursts into coins.
  - **Shop:** a starter offer, free gifts, the Sand Jar piggy bank, boosters for coins, coins and No Ads.
  - **Events:** a 7-day calendar, daily quests, the Level of the Day with a streak, the Sand Sprint.
- **Sand Season** ([spec 10](ai/specs/10-season-pass.md)): a 14-day track of 20 tiers filled by wins, the daily level and quests, with a free row and a golden row (fake IAP, unlocks retroactively).
- **Look and feel:** Blender-rendered glass, brass and wood; sand drawn by a shader that heaps, slumps and pours over the lip; a painted UI kit; sounds on the animation's cues.
- **Experimental: Density** ([spec 08](ai/specs/08-density.md)): five lab levels where water slides under oil (Settings → Developer panel → "Lab: density levels").
- **Platforms:** portrait 1080×1920. In the browser it fills a phone screen (safe area, rotate notice, capped pixel ratio) and shows a centred 9:16 column on desktop.

## Monetization, analytics and the test plan
- **Ads (stubs behind interfaces):** rewarded continue, free booster, refill lives, double reward; an interstitial after wins with a grace period and a cadence cap, never after a paid continue or with No Ads.
- **IAP (fake store):** No Ads, two coin packs, a booster pack, the Sand Jar, a starter pack, the Golden Season.
- **Analytics:** every event a marketability or retention test needs (level funnel, boosters, ads, shop, meta and season events), with parameters. Event list and metric formulas: [docs/TEST_PLAN.md §7](docs/TEST_PLAN.md).
- **Test plan:** marketability (flip creatives against a plain-pour control; go at CPI ≤ $1.50, IPM ≥ 13, CTR ≥ 4 %), retention (D1 ≥ 40 %, D3 ≥ 25 %, D7 ≥ 18 %), an ARPDAU sanity check and a kill / iterate / go matrix: [docs/TEST_PLAN.md](docs/TEST_PLAN.md).
- **Design:** core loop, curve, economy arithmetic and monetization placement: [docs/GDD.md](docs/GDD.md).

## How it was made with AI
**Team:** Claude Code (desktop) as the orchestrator, driving Unity through **Unity MCP**; subagents for game design, independent code review and editor runs; ChatGPT / Codex image generation for the 2D art; Blender, run headless by the agent, for the 3D hourglass.

| | |
|---|---|
| **Code** | about 13,900 lines of C# and 2,000 lines of tests, all written by the agent; 243 EditMode tests, including a size gate that enforces 400-line files and 40-line methods; the code that predates the limits is on a shrink-only debt list |
| **Art** | 56 painted UI sprites from five art orders the agent wrote ([ai/art/](ai/art/)); the agent processed, keyed, 9-sliced and imported every image with its own tools |
| **Process** | rules, roadmap, decisions and a session log in [`ai/`](ai/); role definitions in [`.claude/agents/`](.claude/agents/); entry point [`AGENTS.md`](AGENTS.md) |
| **Time** | three days of sessions (2026-11-26 → 29), 68 commits |

**What worked**
- **The solver as a product feature:** it sets move limits, drives the tutorial hand and the Hint booster.
- **Independent review as a gate:** a read-only reviewer subagent with no memory of how the code was written found blocking bugs twice, including a framed-button layout bug that no screenshot showed.
- **Art by order:** the agent wrote each image order as one self-contained instruction with references, sizes, names and a save folder, then checked every delivery before wiring it in.
- **The agent played its own build:** it opened the published WebGL build at phone size in a browser pane, played the first levels and fixed what a player would see (tiny text, dead-looking buttons, off-style placeholders).

**What went wrong, and how it was caught** (the full list is in [docs/AI_WORKFLOW.md](docs/AI_WORKFLOW.md))
- Flat vector art from one order and a tutorial hand whose first pose read as a rude gesture: both rejected and re-ordered with tighter wording.
- Crunching about 50 textures in one import ran the editor out of memory and crashed it; the import now uses plain block compression.
- MCP silently routed calls to another open Unity project during reloads; every mutating call now checks the project path first.
- Many layout and readability problems were caught by manual review, not by the agent's checks; the lesson is to look at the real build on a phone early.

## Architecture
A pure C# core and meta, thin views, services behind interfaces, one VContainer composition root. Details: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

| Module | What |
|---|---|
| `Core` (no UnityEngine) | board rules, session (moves, flips, undo), BFS solver, seeded generator, density rules |
| `Meta` (no UnityEngine) | wallet, boosters, lives, stars, daily meta, Sand Jar, sprint, season pass, interstitial policy, save |
| `Services` | fake ads / IAP / analytics, procedural sound, haptics stub, save storage, clock |
| `Gameplay` | board and glass views, animations, input, procedural sprites, sand and stream shaders, config |
| `UI` | `GameFlow` (entry point and navigator) over single-purpose flows (level, win, loss, boosters, ads, shop, season, hub, tutorial), and every screen, built in code from a painted UI kit |
| `Bootstrap` | `GameCompositionRoot` (VContainer) |
| `Editor` | setup, level generation and validation, UI art import, WebGL build |

The tests cover the core (including density), the meta and the season with a fake clock, and content gates: every shipped level is re-solved and its stored solution replayed, every UI art name must be delivered.

## Open and build
1. Unity **6000.5.10f1** with WebGL Build Support. Open the `sortgame/` folder.
2. Play: open `Assets/_Project/Scenes/Main.unity` and press Play. Settings (the gear) → Developer panel, or the backquote key, opens the debug tools.
3. Tests: Window → General → Test Runner → EditMode → Run All.
4. Levels: `Hourglass > Levels > Generate All (seeded)` and `Hourglass > Levels > Validate All`.
5. Art: `tools/art/process_ui_art.py` turns generated images into sprites; `Hourglass > Art > Import UI Art` wires them. `tools/blender/render_hourglass.py` re-renders the hourglass.
6. WebGL: `Hourglass > Build > WebGL` writes `Builds/WebGL`, published to the `gh-pages` branch.

## Credits
UI illustrations generated with ChatGPT / Codex image generation from the orders in [ai/art/](ai/art/); the hourglass rendered from a Blender script made for this project; three short CC0 clips (Kenney, Peludo), every other sound synthesised in code. Full list: [CREDITS.md](CREDITS.md). Font: Liberation Sans (SIL OFL). Packages: VContainer, PrimeTween, MCP for Unity.
