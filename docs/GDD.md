# Sandflip: hourglass sort (GDD)

**Status:** playable prototype (Unity WebGL, portrait 1080x1920). This doc describes what is built; anything not built is marked *proposal*. The numbers here are v1 hypotheses, and [TEST_PLAN.md](TEST_PLAN.md) explains how they get confirmed or changed.

**Pitch:** sort coloured sand between hourglasses. When the colour you need is at the bottom, **flip the glass**.

---

## 1. Why this concept

| Evidence | Implication for Sandflip |
|---|---|
| Sort IAP revenue grew about 229% YoY in H1 2026; sort, screw and block made close to $600M IAP in H1 2026 [AppMagic H1 2026] | We stay in a proven, growing family with IAP depth |
| Water-sort is fading as a broad trend, yet its leader (Magic Sort!) still makes about $20M a quarter [Mobidictum Q3 2026] | The pour-and-sort base still retains players. The risk is looking like a clone, so we need one clear twist |
| Rising trends: physics and feel added to sort (Marble Sort!), rotation-based play, ASMR sand on the 2027 watch list [Mobidictum; Next Big Games] | **Flip** is a rotation verb, and **sand** gives the ASMR feel. Both show up in creatives within 2 seconds |
| Sort D30 in the US is about 8% (screw about 17%) [Sensor Tower via Naavik] | Sort needs a hook beyond the base mechanic to reach top-quartile retention |

Sources are listed in `ai/research/2026-11-26-market-scan.md`. The full concept comparison is in `ai/research/2026-11-26-concepts.md`.

## 2. Target audience

- **Core:** casual puzzle players aged 25–55, majority women, in tier-1 markets (US first). They play sort games in 5–10 minute sessions several times a day: commuting, on breaks, in the evening.
- **Motivation:** tidiness and completion ("everything in its place"), light planning, and satisfying feedback. They do not want time pressure or reflex tests.
- **What they accept:** opt-in rewarded ads, capped interstitials, and cheap no-ads or coin purchases.
- **What drives them away:** text tutorials, an ad before they have had any fun, and levels that feel unfair.

## 3. Core loop

```mermaid
flowchart LR
    A[Read the board] --> B[Tap a glass to lift it]
    B --> C{Pour or flip?}
    C -->|Pour| D[Top run of one colour moves onto an empty glass or the same colour]
    C -->|Flip: costs 1 move and 1 flip| E[Layer order reverses]
    D --> F{Board state}
    E --> F
    F -->|a glass becomes full of one colour| G[Glow and particles]
    G --> A
    F -->|all sorted| W[Win: stars and coins]
    F -->|moves = 0| O[Out of moves: continue offer]
    F -->|no legal move| S[Stuck: Undo, Extra Glass or Retry]
    W --> N[Next level]
    N --> A
```

**Meta loop:** win → coins → boosters → harder levels. Fail → a life is lost → wait for the lives timer, watch an ad or spend coins.

| Rule | Value | Why |
|---|---|---|
| Glass capacity | 4 sand units | A genre-standard read: a full glass is obvious at a glance |
| Pour | The top run of one colour moves onto an empty glass or onto the same colour, as much as fits | Familiar from the genre, so there is nothing to teach beyond L1 |
| **Flip** | Shown as a round button above a selected glass while flips remain. It reverses the layer order | This is the twist: one verb that turns a dead end into a plan |
| Flip cost | 1 move from the move limit **and** 1 from the per-level flip budget | Without the cost, flip becomes a free reshuffle. With it, every flip is a decision |
| Wet sand | Grey cap and a drop icon; the glass cannot be flipped | Takes the flip away from chosen glasses, so the player must plan *which* glass to flip |
| Win | Every glass is empty or full of one colour | |
| Fail | OutOfMoves (move limit reached) or Stuck (no legal move left) | Both are clear, readable end states |
| Move limit | Solver minimum + slack | Difficulty is one number per level, proven by the solver |

## 4. Level design and difficulty curve

All 30 levels come from a seeded generator. A BFS solver proves each level solvable and stores its minimum move count. Difficulty has six levers, all expressed in solver terms:

| Lever | Easier → harder | Range in L1–30 |
|---|---|---|
| Colours | fewer → more (glasses = colours + empty) | 2 → 7 |
| Empty glasses | 2 → 1 (less buffer room) | 1–2 |
| Flip budget | 0 → 3 per level | 0–3 |
| Flip-required | flips optional → the level is **unsolvable without flips** (the validator checks the no-flip case) | L2, 7, 13, 18, 23, 29 |
| Wet glasses | 0 → 3 | 0–3 |
| **Slack** (move limit − min moves) | 6 → 2 | the main tuning knob |

**Stars:** 3 stars if moves ≤ min + 1. 2 stars if moves ≤ min + max(2, slack / 2). Otherwise 1 star. In practice, 3 stars means "near-optimal" and 2 stars means "at most 2 wasted moves" (3 on L1).

**Bands:**

| Band | Levels | Goal | Slack | Target fail rate* |
|---|---|---|---|---|
| A Onboarding | 1–3 | Teach pour, flip and the move limit | 6 → 3 | ≤ 5% |
| B Basics | 4–10 | Build confidence: 3–5 colours, flips become useful | 4 | 10–15% |
| C Wet sand | 11–20 | New constraint: 2 flips, 1–2 wet glasses | 3–4 | 20–30% |
| D Mastery | 21–30 | 7 colours, 3 flips, 3 wet glasses, tight slack | 2–4 | 30–40% |
| Breathers | 8, 14, 19, 24 | Slack 5 and fewer colours after a hard stretch | 5 | ≤ 10% |

*Target fail rate means life-costing fails per level_start. These targets are measured in the test plan, and slack is the first lever we adjust.

The levels with a single empty glass are deliberate **spikes**: L5, 9, 15, 21 and 27, plus every flip-required level after the tutorial (L7, 13, 18, 23, 29). With only one buffer glass, the order of pours matters and the flip becomes the way out.

| L | Role | Colours | Empty | Glasses | Flips | Wet | Slack | Min moves (solver) | Move limit |
|---|---|---|---|---|---|---|---|---|---|
| 1 | Tutorial: pour | 2 | 1 | 3 | 0 | 0 | 6 | 3 | 9 |
| 2 | Tutorial: flip (strict: unsolvable without flips) | 2 | 1 | 3 | 1 | 0 | 4 | 6 | 10 |
| 3 | Move-limit intro | 3 | 2 | 5 | 0 | 0 | 3 | 7 | 10 |
| 4 | | 3 | 2 | 5 | 0 | 0 | 4 | 7 | 11 |
| 5 | Spike | 3 | 1 | 4 | 1 | 0 | 4 | 8 | 12 |
| 6 | | 4 | 2 | 6 | 0 | 0 | 4 | 10 | 14 |
| 7 | Flip-required | 4 | 1 | 5 | 1 | 0 | 4 | 11 | 15 |
| 8 | Breather | 3 | 2 | 5 | 0 | 0 | 5 | 7 | 12 |
| 9 | Spike | 4 | 1 | 5 | 1 | 0 | 4 | 12 | 16 |
| 10 | | 5 | 2 | 7 | 0 | 0 | 4 | 15 | 19 |
| 11 | Wet sand intro | 4 | 2 | 6 | 1 | 1 | 4 | 13 | 17 |
| 12 | | 5 | 2 | 7 | 1 | 0 | 3 | 16 | 19 |
| 13 | Flip-required | 5 | 1 | 6 | 2 | 0 | 4 | 16 | 20 |
| 14 | Breather | 4 | 2 | 6 | 0 | 0 | 5 | 10 | 15 |
| 15 | Spike | 5 | 1 | 6 | 2 | 0 | 4 | 16 | 20 |
| 16 | | 6 | 2 | 8 | 0 | 0 | 4 | 17 | 21 |
| 17 | | 5 | 2 | 7 | 2 | 2 | 3 | 16 | 19 |
| 18 | Flip-required | 6 | 1 | 7 | 1 | 0 | 4 | 16 | 20 |
| 19 | Breather | 5 | 2 | 7 | 0 | 0 | 5 | 14 | 19 |
| 20 | | 6 | 2 | 8 | 2 | 1 | 3 | 18 | 21 |
| 21 | Spike | 6 | 1 | 7 | 2 | 0 | 4 | 21 | 25 |
| 22 | | 7 | 2 | 9 | 0 | 0 | 4 | 22 | 26 |
| 23 | Flip-required | 6 | 1 | 7 | 2 | 2 | 3 | 19 | 22 |
| 24 | Breather | 5 | 2 | 7 | 0 | 0 | 5 | 16 | 21 |
| 25 | | 7 | 2 | 9 | 2 | 0 | 3 | 19 | 22 |
| 26 | | 7 | 2 | 9 | 2 | 2 | 3 | 19 | 22 |
| 27 | Spike | 7 | 1 | 8 | 3 | 0 | 4 | 25 | 29 |
| 28 | Breather | 6 | 2 | 8 | 2 | 1 | 3 | 15 | 18 |
| 29 | Flip-required | 7 | 1 | 8 | 3 | 3 | 3 | 22 | 25 |
| 30 | Finale | 7 | 1 | 8 | 3 | 2 | 2 | 25 | 27 |

The validator produced these values: every level is solvable within its limit, and every flip-required level is unsolvable without flips.

**Re-tuned late curve (2026-11-27):** the first version dipped in the late game (L25–26 at 18 moves, the L30 finale at only 17, fewer than L21–22). The floor of L25–30 now stays at 19 or more, L28 is an explicit breather (15), and the finale became the hardest level: one buffer glass, three flips, two wet glasses, slack 2, 25 moves. A floor of 24 with two buffer glasses was tried first; no layout in 1,440 candidates met it, so the finale took the one-buffer shape of L27 and L29. Levels 1–24 did not change (their seeds and rows are the same). The band fail rates in the test plan will show whether the late game is now too steep.

## 5. Onboarding (no text walls)

| Level | What the player sees | What it teaches |
|---|---|---|
| First launch | Goes straight into L1, with no map first | Shortest path to the first "aha" |
| L1 | A pulsing hand on the solver's next optimal move: "Tap a glass to pick it up", then "Pour onto the same colour" | Lift and pour |
| L2 | The hand points at the flip button: "Flip it to bring the bottom up!" The level cannot be solved without a flip, so the lesson cannot be skipped | The twist, in the second minute of play |
| L3 | One line: "Only N moves. Plan ahead!" | The move limit is real (slack 3) |

The hand always follows the solver from the current state, so it stays correct even after a wrong move.

## 6. Boosters

| Booster | Effect | Start | Price | Why it exists |
|---|---|---|---|---|
| Undo | Takes back the last move and refunds it | 3 | 60 | A cheap impulse fix for a misclick or a bad pour. It is the most used booster, so it has the lowest price |
| Hint | Runs the solver from the current state and highlights the best next move | 2 | 90 | Sells information, not power. It turns a "stuck" feeling into progress |
| Extra Glass | Adds an empty glass (max 2 per level) | 1 | 120 | Changes the puzzle itself, which is the strongest effect. It is also the main way out of a Stuck state, so it has the highest price |

With 0 owned, tapping a booster offers "Watch ad: free" or "buy for coins". Every booster therefore has a free, ad-funded path.

## 7. Meta

- **Coins (soft currency):** start with 200. A win pays 10 / 15 / 20 for 1 / 2 / 3 stars. A rewarded ad on the win popup doubles the reward.
- **Lives:** max 5, +1 every 20 minutes (a full refill takes 100 minutes). A life is lost only on a fail **after at least one move**: give up, restart, quit or stuck → retry. A win never costs a life, and leaving before the first move is free. When lives are empty, the player can refill with a rewarded ad or 250 coins, or wait.
- **Hub (spec 09):** one counter strip (lives with the timer, stars, coins with a plus, settings) over three tabs.
  - **Home:** the current chapter's sand-art bottle (one coloured layer per won level; a full bottle of 10 pays a chest of 200 coins and one of each booster), a large "Level N" button, a "Levels" overlay with the level path, the Sand Jar and the starter offer timer.
  - **Shop:** the starter offer (after L10, 48 h, once), a free gift every 4 hours and 100 coins for an ad once a day, the Sand Jar, boosters for coins (single, or a kit of 3 each at 25 % off), and coins / No Ads for money (fake IAP).
  - **Events:** the 7-day calendar (a missed day pauses it), three daily quests and an all-done bonus, the Level of the Day (free, a day streak raises its reward) and the Sand Sprint (3 / 6 / 10 wins in a row; a lost life resets it).
- **Sand Season (spec 10):** a 14-day track of 20 tiers (60 season points each) filled by play: 10 points a win (+5 for 3 stars), 20 for the Level of the Day, 10 per quest, 25 for the quest bonus. Every tier has a free reward (coins, a booster every 5th tier, a chest at tier 20) and a golden one for the Golden Season ($4.99, fake IAP), which unlocks every golden reward already reached. An engaged player finishes in 9–10 days.
- **Sand Jar:** +25 coins per win, up to 1,500; it can be broken for $1.99 once it holds 500.
- Progress and every meta state are saved locally.

## 8. Economy (the arithmetic)

**Assumptions:** the average reward is **15 coins per win**, from a star mix of about 40% 3 stars, 25% 2 stars and 35% 1 star. It is higher early and lower late. One move takes about 4 s of thinking plus animation, so an attempt lasts about (min moves × 4 s) + 10 s. With the validator's mean minimum moves per band (8.6 / 15.2 / 19.3), that gives about 44 s / 71 s / 87 s per attempt.

**8.1 Prices in levels of play**

| Item | Price | Wins to afford (15/win) | With double-reward ad on 30% of wins (19.5/win) | Free alternative |
|---|---|---|---|---|
| Undo | 60 | 4.0 | 3.1 | rewarded `free_booster` |
| Hint | 90 | 6.0 | 4.6 | rewarded `free_booster` |
| Extra Glass | 120 | 8.0 | 6.2 | rewarded `free_booster` |
| Continue (+5 moves): 1st / 2nd / 3rd in one attempt | 150 / 300 / 450 | 10 / 20 / 30 | 7.7 / 15.4 / 23.1 | rewarded `continue_moves` |
| Refill 5 lives | 250 | 16.7 | 12.8 | rewarded `refill_lives` or wait 100 min |

Every coin sink has a rewarded alternative. Coins exist for players who skip ads or get no ad fill, and that is the audience for coin packs. The continue price escalates within one attempt, so coins cannot brute-force a level: three continues cost 900 coins, more than the whole 30-level build pays out. The double-reward offer is hidden on L1–3, which does not change the no-ad numbers.

**8.2 Coins across the 30-level build**

| Source | Coins |
|---|---|
| Start balance | 200 |
| Start boosters, at coin value (3×60 + 1×120 + 2×90) | 480 (in kind) |
| L1–10 (mostly 3 stars, about 18/win) | about 180 |
| L11–20 (about 15/win) | about 150 |
| L21–30 (tight slack, about 12/win) | about 120 |
| **Spendable coins by L30 (no ads, no IAP)** | **about 650**, enough for 4 first continues (in different levels) or about 10 Undos |

The starting stock is worth about 45 wins of income, which is more than the 30 levels pay out, so coin pressure barely appears in this build. This is kept on purpose, because early friction costs D1. A smaller starting stock is an A/B candidate (TEST_PLAN §4).

**8.3 How many failures lives absorb**

| Band | Avg attempt | Life-costing fail rate | Lives lost per hour | Regen per hour | Net drain | 5 lives last |
|---|---|---|---|---|---|---|
| L1–10 | 44 s | 8% | 82 att × 0.08 = 6.5 | 3 | 3.5/h | about 86 min |
| L11–20 | 71 s | 25% | 51 × 0.25 = 12.7 | 3 | 9.7/h | about 31 min |
| L21–30 | 87 s | 35% | 41 × 0.35 = 14.5 | 3 | 11.5/h | about 26 min |

A typical 8–12 minute session in bands C and D costs about 2 lives and regenerates about 0.5. **Lives never stop a normal session.** They stop a binge of more than about 25–30 minutes, which is exactly when a refill (by ad or for 250 coins) is worth something. With 3–4 sessions a day spaced 100 or more minutes apart, every session starts with 5 lives. An OutOfMoves fail rescued by a continue costs no life.

**8.4 Content length:** with retries (attempts per level = 1 / (1 − fail rate)), 30 levels take 10 × 1.09 × 44 s + 10 × 1.33 × 71 s + 10 × 1.54 × 87 s ≈ 2,760 s, **about 46 minutes**. That is 4–5 sessions, so an engaged player finishes the build on D0–D2. This caps D3/D7 in a retention test (see TEST_PLAN §4).

## 9. Monetization: where and why

| Placement | Type | Trigger | Why here | Guardrail |
|---|---|---|---|---|
| `continue_moves` | Rewarded | OutOfMoves popup: "Watch ad: +5 moves", or pay 150 / 300 / 450 coins for the 1st / 2nd / 3rd continue in one attempt, or give up | Peak desire: the player is close and invested. A continue also saves a life | Only on OutOfMoves. Stuck offers Undo / Extra Glass / Retry instead, because more moves don't help. The coin price escalates, so a level cannot simply be bought |
| `free_booster` | Rewarded | Tapping a booster with 0 owned | The player has asked for help | Opt-in, at the moment of need |
| `refill_lives` | Rewarded | Out-of-lives popup (or 250 coins, or wait) | Desire to keep playing | Appears only after 5 life-costing fails |
| `double_reward` | Rewarded | Win popup: "Double it +N" | A positive moment and pure upside. This is the main source of ad inventory | Never blocks "Next level". Hidden on L1–3, so the tutorial stays ad-free |
| `level_end` | Interstitial | After a win, before the next level | A natural pause, and never after a loss | Grace period of the first 5 levels; at most every 3 wins, counted from 0 on every app launch; 60 s since **any** ad; never after a level with a continue; never with No Ads |

**Interstitial cadence:**

| Item | Arithmetic |
|---|---|
| First session | The earliest interstitial is after the L6 win, about 5 minutes in (6 levels at about 47 s each, including popups). The grace period ends there, and the launch already has at least 3 wins |
| Returning session | No interstitial before the 3rd win of the launch. In band C that is 3 / 0.75 = 4 attempts × (71 + 10) s ≈ **5.4 min**. In band D it is 4.6 attempts × 97 s ≈ 7.5 min |
| Mid-curve rate | About **1 per 5–6 min**. A 10-minute session gets 1, and a session of 11 minutes or more gets 2 |
| 60 s floor | Never binds between interstitials, which are at least 3 levels apart. It binds after a rewarded ad: watching "double reward" skips the interstitial that would follow |
| Whole build | L6–L30 has 25 wins, so at most 9 interstitials in one long launch. Each new launch restarts the count of 3 |

**IAP (stub, no real payments):**

| Product | Price | Content | Coin value | Coins per $ | Role |
|---|---|---|---|---|---|
| No Ads | $2.99 | Removes interstitials. Rewarded ads stay available as opt-in | n/a | n/a | Converts players annoyed by interstitials, and is the most common first purchase in the genre |
| Pouch of Coins | $1.99 | 600 | 600 | 301 | Entry pack, about 4 continues |
| Chest of Coins | $4.99 | 2,000 | 2,000 | 401 (+33%) | Value anchor |
| Booster Pack | $2.99 | 5 Undo, 3 Extra Glass, 5 Hints | 5×60 + 3×120 + 5×90 = 1,110 | 371 | Booster bundle. It beats the Pouch per dollar (+23%) and sits just below the Chest, so it reads as a deal without devaluing the big coin pack |
| Golden Season | $4.99 per season | The golden row of the Sand Season: 3,600 coins over 20 tiers, 8 boosters on every 4th tier and 9 in the final chest (the free row: 1,730 coins and 6 boosters) | 3,600 + 17 boosters × ~90 ≈ 5,100 | ~1,030 | The recurring purchase: bought once a season, worth the most per dollar, and paid back only by playing, so it rewards engagement rather than replacing it |

## 10. UX flow

```mermaid
flowchart TD
    Boot --> FS{First session?}
    FS -->|yes| L1[Level 1 with hand tutorial]
    FS -->|no| Hub[Hub: Shop / Home / Events]
    Hub -->|Level N / Levels overlay| Lives{Any lives left?}
    Hub -->|Level of the Day| Daily[Daily level: free, own result popup] --> Hub
    Lives -->|no| OOL[Out of lives: ad / 250 coins / wait]
    Lives -->|yes| Level
    L1 --> Level
    Level -->|win| Win[Win popup: stars, coins, double-reward ad]
    Win --> Int{Interstitial allowed?}
    Int -->|yes| Ad[Interstitial] --> Level
    Int -->|no| Level
    Level -->|out of moves| OOM[Continue: ad / 150-300-450 coins / give up]
    Level -->|stuck| ST[Undo / Extra Glass / Retry]
    Level -->|home, restart| Leave[Confirm: you will lose a life]
    OOM -->|give up| Hub
    Leave --> Hub
```

HUD: home, restart, level number, moves left, flips left, coins, and three booster buttons with their counts. Popups have one primary action. The ad option is always a separate, clearly labelled blue button.

## 11. Art and audio direction

- **Look:** original procedural art, with no texture files. Glass hourglasses with wooden caps, flat coloured sand layers and a dusk gradient background. It is warm and calm, a "desk toy" rather than a lab: the water-sort look is test tubes, ours is hourglasses.
- **Juice:** on a pour, the glass glides over the target, tilts, streams sand, and the units fill in. A flip is a 180° turn. Particles on pour and completion, a glow on a completed glass, a win wave.
- **Audio:** procedural sound effects (no audio files), plus a haptics stub.
- *Proposal:* colour-blind patterns per sand colour. With 7 colours, readability needs to be checked.

## 12. Genre references (market evidence, not templates)

| Reference | What it proves | What Sandflip does differently |
|---|---|---|
| Water-sort titles (e.g. Magic Sort!) | Pour-and-sort retains players at scale | The flip verb and its budget, sand instead of liquid, solver-set move limits |
| Marble Sort! | Feel and physics refresh the sort genre | ASMR sand stream and the flip turn |
| Belka's Color Cube Match and Brilliant Sort | The studio's taste: readable sorting with a twist | Our own mechanic, art and UI. Nothing is borrowed |
| The studio's home screens (Strike Jam, Brilliant Sort store pages) | Meta formats: one counter strip, one hero object and one "Level N" action, themed level collections | The hero is a sand-art bottle filled by our own levels; tabs, cards and art are ours |

## 13. Proposals not in the prototype

- More modifiers, already in the concept: cracked glass (N pours left), and a sealed layer that is revealed when exposed.
- ~~Re-tune the late min-move curve~~ — done on 2026-11-27, see §4.
- 150+ levels from the same generator for the retention test (see TEST_PLAN §4). The prototype stays at 30 levels.
- A starter pack offered after L10, and a daily login reward.

**A/B candidates, kept as is in the prototype:**
- one rewarded ad refills all 5 lives vs 1 life per ad;
- the starting stock (200 coins, 3 Undo, 1 Extra Glass, 2 Hints) vs a smaller one;
- interstitial grace of 5 vs 10 levels.
