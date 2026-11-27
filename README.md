# Sandflip: hourglass sort

**Sort coloured sand between hourglasses, and when you're stuck, flip one over.**
A hybrid-casual sort puzzle prototype built in Unity 6 with an AI-agent pipeline, as a portfolio piece for an AI Game Creator (R&D) role.

> ▶ **Play in the browser:** https://ruslanguba.github.io/rowgame/ (WebGL, served from the `gh-pages` branch)
>
> _Gameplay gif: `docs/media/` (to be recorded from the published build)._

![Sandflip: 2.5D hourglasses, sand poured over the lip](docs/media/sandflip-2.5d.jpg)

## The game
- **Core loop:** tap a glass to lift it, then tap another to pour the top layer onto an empty glass or the same colour. Finish when every glass holds a single colour.
- **The twist, FLIP:** a selected glass can be turned upside down. Its layers reverse and the buried colour comes to the top. Flips are a limited per-level budget.
- **Fail states:** out of moves (the limit is the solver's minimum plus a slack that shrinks along the curve), or no legal move left.
- **30 levels**, generated from seeds along a difficulty curve: more colours, fewer empty glasses, flips that become necessary, "wet sand" glasses that cannot flip, and less slack. A BFS solver proves every level solvable and stores its minimum move count.
- **Onboarding without text walls:** levels 1–2 show a hand pointing at the solver's next optimal move; level 3 shows one line about the move limit.
- **Boosters:** Undo, Extra Glass, and Hint (the solver's best next move from the current state).
- **Meta hub ([spec 09](ai/specs/09-meta-hub.md)):** one counter strip over Shop / Home / Events tabs. Home shows the chapter's sand-art bottle, filled one coloured layer per won level (a full bottle pays a chest), and one "Level N" button; the level path opens as an overlay. Shop: starter offer, free gifts, the Sand Jar piggy bank, boosters for coins, coins and No Ads. Events: a 7-day calendar, daily quests, the Level of the Day with a streak, and the Sand Sprint (wins in a row). Coins, 3 stars per level, 5 lives refilling every 20 minutes; everything saved to PlayerPrefs.

![Meta hub: Shop, Home and Events](docs/media/meta-hub.jpg)
- **Experimental: Density.** Five lab levels (DEV panel → "Lab: density levels") add water and oil that settle by density: water slides under oil. None of them can be solved with classic rules; see [ai/specs/08-density.md](ai/specs/08-density.md).
- **Controls:** mouse or touch (Input System). Portrait 1080×1920; desktop browsers get a centred 9:16 frame.
- **Look and feel (2.5D):** Blender-rendered glass, brass and wood over sand drawn by a shader. The sand has volume, piles into a heap as it lands, slumps when a glass tilts, pours over the lower lip in a falling sheet that reaches the sand in the other glass, and runs through the neck after a flip. Lids hinge open for a pour.

## Monetization and testing
**Monetization stubs** behind interfaces, with fakes and an on-screen **DEV panel**:
- **Rewarded:** continue (+5 moves), free booster, refill lives, double reward.
- **Interstitial** after wins, with a grace period of the first 5 levels, then at most every 3 wins and never within 60 s of another ad, never after a paid continue, never with No-Ads.
- **IAP shop:** No Ads, two coin packs, a booster pack, the Sand Jar ($1.99 once it holds 500 coins), a one-time starter pack.

**Analytics** (`IAnalytics`) logs every event a marketability or retention test needs: `session_start`, `level_start`, `level_complete`, `level_fail`, `booster_used`, `rewarded_offer_shown`, `rewarded_offer_accepted`, `interstitial_shown`, `shop_opened`, `iap_click`, `lives_empty`, plus the hub's `hub_tab_opened`, `daily_reward_claimed`, `quest_completed`, `quest_reward_claimed`, `daily_level_start`, `daily_level_complete`, `sprint_milestone`, `jar_broken`, `offer_shown`, `offer_purchased`, `free_gift_claimed`, with parameters. Full design: **[docs/GDD.md](docs/GDD.md)**.

**Test plan** in the shape of a hybrid-casual R&D pipeline:
- marketability: flip creatives vs a plain-pour control; go at CPI ≤ $1.50, IPM ≥ 13, CTR ≥ 4%;
- retention: go at D1 ≥ 40%, D3 ≥ 25%, D7 ≥ 18%;
- an ARPDAU sanity check;
- a kill / iterate / go matrix.

Full plan: **[docs/TEST_PLAN.md](docs/TEST_PLAN.md)**.

## How this was built with AI
The orchestrator was Claude Code (desktop), driving Unity through **Unity MCP**. Three role subagents supported it: a `game-designer` (GDD, economy, test plan), a `reviewer` (independent code review) and a `unity-runner`. The whole process is committed: [`AGENTS.md`](AGENTS.md) → [`ai/`](ai/) (rules, roadmap, status, decisions, session log) and [`.claude/agents/`](.claude/agents/).

- **The agent wrote** all the C# (about 7,700 lines and 770 lines of tests), two shaders, the Blender render script, the editor tools, the level generator and validator, and the docs. The designer subagent found three economy problems in the implemented numbers, and they were fixed.
- **Where it failed:** an oversized agent team at first, repo-layout churn, Unity blocked by modal dialogs, VContainer overwriting a new file, an MCP retry loop on a long synchronous editor command, an infeasible first difficulty curve, a mirrored pour animation. Each one, how it was caught and how it was fixed is in **[docs/AI_WORKFLOW.md](docs/AI_WORKFLOW.md)**.
- **Time:** M0–M3 (setup through a playable game with 30 validated levels, meta, stubs and docs) took about 3.5 hours of wall-clock time; the feel pass and the 2.5D art about 7.5 hours more; sound, UI style, a 9x faster solver, the late-curve re-tune and the Density spike about 3 hours, run autonomously overnight.

## Architecture
A pure C# core plus thin views; services behind interfaces; one VContainer composition root. See [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

| Module | What |
|---|---|
| `Core` (no UnityEngine) | board rules, session (moves, flips, undo), BFS solver, seeded generator |
| `Meta` (no UnityEngine) | wallet, boosters, lives timer, stars, interstitial policy, save DTO |
| `Services` | fake ads / IAP / analytics, procedural sound, haptics stub, save, clock |
| `Gameplay` | board and glass views, animations, input, procedural sprites, the sand and stream shaders, config SOs |
| `UI` | `GameFlow` state machine; every screen built in code |
| `Bootstrap` | `GameCompositionRoot` (VContainer) |
| `Editor` | setup, level generation and validation, art import, WebGL build |

138 EditMode tests cover the core (including the density rules), the meta, and content gates: every shipped level is re-solved and its stored solution replayed; every lab level must need the slide-under move.

## Open and build
1. Unity **6000.5.10f1**, with the WebGL Build Support module for builds. Open the `sortgame/` folder.
2. Play: open `Assets/_Project/Scenes/Main.unity` and press Play. The DEV tab at the top opens the debug panel.
3. Tests: Window → General → Test Runner → EditMode → Run All.
4. Levels: `Hourglass > Levels > Generate All (seeded)` (reproducible) and `Hourglass > Levels > Validate All`.
5. Art: `tools/blender/render_hourglass.py` re-renders the hourglass layers (Blender 5.2, headless); `Hourglass > Art > Use Rendered Hourglass` imports them.
6. WebGL: `Hourglass > Build > WebGL` writes to `Builds/WebGL` with `.nojekyll`, Gzip and decompression fallback (works on GitHub Pages). Publish that folder to the `gh-pages` branch.

## Credits
The hourglass art is rendered from `tools/blender/render_hourglass.py` (made for this project). Three short CC0 clips (Kenney, Peludo) play the lids and the landing sand; every other sound is synthesised in code. Full list: [CREDITS.md](CREDITS.md). The font is Liberation Sans (SIL OFL) from TextMesh Pro. Third-party packages: VContainer, PrimeTween, MCP for Unity.
