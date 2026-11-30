# Sandflip: test plan

How Sandflip would move through Belka-style R&D gates, with a go / iterate / kill decision at each gate. The rules:
- **one iteration is one weekly sprint**, and a gate gets at most 2 iterations before a kill;
- every threshold below names its source.

**Benchmarks are orientation only.** They come from agency blogs and aggregated reports that measure different populations, and many republish older data. A real studio replaces them with its own historical tests of the same line. Where a number is our own assumption, it is labelled **(assumption)**.

**Prerequisite:** the WebGL build is a demo. Gates 1–4 need an Android build with a real ads, IAP and analytics SDK behind the existing interfaces (`IAds`, `IIap`, `IAnalytics`). This is out of scope for the prototype.

## 1. Gates at a glance

| Gate | Question | Sample / cost | Primary metrics | Decides |
|---|---|---|---|---|
| 0 Internal playtest | Do people learn pour, flip and the move limit without help? | 5–8 people, think-aloud | L1–3 completed unaided, flip found on L2 | Fix the FTUE before spending money |
| 1 Marketability | Does the flip sell? | 5 creatives × about 20k impressions, about $2k, 3–5 days | CTR, IPM, CPI | Build further or kill cheaply |
| 2 Technical launch | Does the build hold up, and does the FTUE funnel work? | About 1k installs | Crash-free rate, load time, L1→L10 funnel | Ready for a retention read |
| 3 Retention | Will players come back? | About 1k installs per arm | D1 / D3 / D7, D0 playtime | Invest in content and meta |
| 4 D30 + monetization | Can it pay back its CPI? | Same cohorts at D30 | D30, ARPDAU, LTV/CPI | Soft launch / scale |

## 2. Gate 1: marketability test

**Setup:** US Android (sort IAP revenue is concentrated in tier-1). Campaigns run on Meta to a store listing, plus one playable network for C4. Per creative: about $400 at an assumed $20 CPM gives about 20k impressions. That yields a CTR 95% CI of about ±0.3 pp at a 4% CTR, and about 260 installs at IPM 13. All creatives are screen recordings of the real build, so there is no fake gameplay and the store-to-game expectations match, which protects D1.

**Creatives built around the flip**

| ID | Concept | First 3 s (hook) | Beat | End card | Hypothesis |
|---|---|---|---|---|---|
| C0 | **Control: plain pour** | Standard pour-only sorting, no flip | 15 s of clean sorting | "Sort the sand" | Baseline for the base mechanic. Every other creative is read *relative to C0* |
| C1 | **One flip from done** | One glass is left, and its needed colour is buried at the bottom. A finger hovers and rejects every pour | Flip → the layers cascade → glow → win wave | "Stuck? Turn it over." | The flip is a readable "aha" within 3 s |
| C2 | **Sand ASMR** | Macro close-up of a sand stream with a soft hiss, no UI | A slow 180° flip, the layers settle, a glass completes | Logo + "Flip. Pour. Relax." | The sand feel (ASMR sand is on the 2027 watch list) carries CTR without a puzzle hook |
| C3 | **One move short** | Counter "Moves: 1", then the board fails one glass short | Rewind: the player flips early this time and wins with moves to spare | "Plan your flip." | The challenge plus planning framing attracts puzzle players, not tappers |
| C4 | **Playable: the only way is up** (15–30 s) | 3 glasses, 2 colours, 1 flip. Only a flip solves it within 3 moves | After 2 wrong taps the hand points at the flip button. Win → end card | Store CTA | Interaction proves the hook. This is the IPM read on playable inventory |

**The funnel arithmetic** links the thresholds: IPM = CTR × CVR(click→install) × 1000, and CPI = CPM / IPM.

| Step | Go example |
|---|---|
| CTR 4.0% × CVR 33% | = 1.32% of impressions install → **IPM 13.2** |
| CPM $20 (assumption) / IPM 13.2 | = **CPI $1.52** |

**Thresholds (US Android)**

| Metric | Kill | Iterate | Go | Basis |
|---|---|---|---|---|
| CPI | > $3.00 | $1.50–3.00 | ≤ $1.50 | US casual/puzzle Android CPI is $1.2–3.5 [GGA CPI 2026]; tier-1 hybrid-casual is $2.5–6 [Antier]. Go means the bottom of the range |
| IPM | < 7 | 7–13 | ≥ 13 | Derived from the CPI bars at a $20 CPM (assumption). All-genre IPM is 8.62 [Adjust via GGA KPIs 2026] |
| CTR (video) | < 2% | 2–4% | ≥ 4% | Casual CTR averages 9.4% on Android, but that figure includes hyper-casual and its format is undefined [Liftoff & Singular]. So the bars sit well below it |
| **Flip lift:** CTR of the best of C1–C4 / CTR of C0 | < 1.0 | 1.0–1.2 | ≥ 1.2 | **(assumption)** This is the key product read: does our twist beat the plain genre? |
| CVR click→install | < 20% | 20–33% | ≥ 33% | (assumption) Diagnoses the store page, not the ad |

**Decision:**
- **Go** needs the CPI and IPM bars plus a flip lift of 1.2 or more.
- **Iterate** if CTR is fine but CVR is low (fix the icon and screenshots), or if C2 wins but C1/C4 lose (lead with feel, rework the hook).
- **Kill** if every creative, including the control, is in the kill range after 2 creative rounds, or if the flip lift stays below 1.0: then the twist adds nothing over a crowded genre.

## 3. Gate 2: technical launch

| Metric | Kill / block | Go | Event source |
|---|---|---|---|
| Crash-free sessions | < 99.0% | ≥ 99.5% | SDK crash reporting |
| Time to first tap (cold start) | > 20 s | ≤ 10 s | SDK + `session_start` |
| L1 start → L1 complete | < 85% | ≥ 95% | `level_start` / `level_complete` (level=1) |
| L2 complete / L1 complete (flip learned; L2 cannot be won without a flip) | < 75% | ≥ 90% | same |
| Voluntary flip adoption: share of wins with `flips_used` > 0 on levels that have flips but do not require them (L5, 9, 11, 12, 15, 17, 20, 21, 25–28, 30) | < 20% | ≥ 40% (assumption) | `level_complete.flips_used` |
| Installs reaching L10 on D0 | < 40% | ≥ 60% (assumption) | `level_start(level=10)` |

## 4. Gate 3: retention test

**Content prerequisite:** the 30-level build lasts about 46 minutes (GDD §8.4), and an engaged player finishes it on D0–D2. That makes D3/D7 a measure of content length, not of the game. The prototype stays at 30 levels by decision, so **before this gate, generate 150+ levels** from the existing generator and curve, with the late-curve re-tune from GDD §13 applied first.

**Sample:** to read D1 = 40% within ±3 pp at 95% confidence, n = 1.96² × 0.40 × 0.60 / 0.03² ≈ **1,025 installs per arm**. D7 = 15% within ±2.2 pp needs about the same. At a $1.50–3.00 CPI, that costs $1.5–3k per arm. A cheaper tier-1 proxy (UK/CA/AU, $1.00–2.50 [GGA KPIs]) is acceptable for retention, which transfers between geos better than monetization does.

| Metric | Kill | Iterate | Go | Basis |
|---|---|---|---|---|
| D1 | < 30% | 30–40% | ≥ 40% | Casual/puzzle Android D1 is 28–32% (AppsFlyer 2022); all-genre top quartile is 25–27% Android [GGA KPIs 2026] |
| D3 | < 16% | 16–25% | ≥ 25% | No public D3 benchmark. Interpolated on a power curve between our D1 and D7 bars (assumption) |
| D7 | < 10% | 10–18% | ≥ 18% | Casual/puzzle Android D7 is 9–12% (AppsFlyer 2022). About 18% is the hybrid-casual paid-UA break-even [GGA KPIs; GGA hybrid-casual 2026] |
| D0 playtime | < 12 min | 12–20 min | ≥ 20 min | All-genre median daily playtime is about 12 min [GGA KPIs]. The bar is set above the median (assumption) |
| Session length | < 4 min | 4–8 min | ≥ 8 min | All-genre median is 3.1–3.5 min [GGA KPIs]; casual sessions typically last 3–6 min [GGA hybrid-casual] |
| Sessions per DAU | < 2.5 | 2.5–3.5 | ≥ 3.5 | All-genre median is 3.8–3.9 [GGA KPIs]. The lives refill (100 min) is designed for 3–4 sessions a day |

**Level health (diagnostics, not gates):** life-costing fail rate per level vs the GDD band targets (A ≤ 5%, B 10–15%, C 20–30%, D 30–40%, breathers ≤ 10%), plus the share of quits per level. A level that misses its band by more than 10 pp gets its slack moved by ±1. That is one data change and a regenerate. Watch L28 and L30 in particular. Their minimum-move counts (15 and 17) are below L21–27, so if band D's fail rate comes from wet glasses and slack 2–3 alone, these levels will read as a dip (GDD §4).

**A/B candidates (kept as is in the prototype; run only with budget for about 1k installs per arm):**
- interstitial grace of 5 vs 10 levels (watch D1 vs ad ARPDAU);
- `refill_lives` giving a full refill (current) vs 1 life per ad;
- the starting stock (200 coins + 3 Undo / 1 Extra Glass / 2 Hints, current) vs about half of it (watch D1 vs booster purchases and `shop_opened`).

## 5. Gate 4: D30 and monetization sanity

**Expected ARPDAU of this build (US, orientation):**

| Stream | Per DAU | eCPM / price (assumption) | ARPDAU |
|---|---|---|---|
| Interstitials | about 3.5 (3 sessions × 1–2 per session, since the count of 3 wins restarts each launch, minus the D0 grace) | $12 | $0.042 |
| Rewarded | about 4 (about 20% of about 6.5 offers per session × 3 sessions) | $20 | $0.080 |
| IAP | 0.3% daily payers × $3 | n/a | $0.009 |
| **Total** | | | **about $0.13**, just under the hybrid-casual band of $0.15–0.50 [GGA KPIs]. The per-launch interstitial reset trades about $0.02 for a calmer session start |

**Payback check:** on the go retention curve (D1 40%, D7 18%, power fit, giving D30 ≈ 10%), a player is active about 5.6 days by D30 and about 15 days by D180 (assumption: the power law holds). So LTV180 ≈ 15 × ARPDAU, and **break-even ARPDAU = CPI / 15: $0.10 at a $1.50 CPI, $0.20 at $3.00.** The build's estimated $0.13 pays back a CPI up to about $1.95 (15 × $0.13).

| Metric | Kill | Iterate | Go | Basis |
|---|---|---|---|---|
| D30 | < 5% | 5–8% | ≥ 8% | Sort US D30 is about 8%; hybrid-casual D30 is 5–7.5% [Naavik / Sensor Tower, market scan] |
| ARPDAU (blended) | < $0.08 | $0.08–0.15 | ≥ $0.15 | Hybrid-casual $0.15–0.50; hypercasual $0.03–0.08 [GGA KPIs] |
| Projected LTV180 / CPI | < 0.5 | 0.5–1.0 | ≥ 1.0 | Payback arithmetic above |
| Rewarded accept rate (accepted / shown) | < 10% | 10–20% | ≥ 20%; `continue_moves` ≥ 30% | (assumption) |
| D1 cost of interstitials (A/B) | > 3 pp | 1–3 pp | ≤ 1 pp | (assumption) The guardrail that keeps ads from eating retention |

ARPDAU alone never kills the game, because monetization is the cheapest thing to iterate. A kill needs LTV/CPI below 0.5 after 2 monetization sprints.

## 6. Decision matrix: symptom → iteration lever

| Symptom | Likely cause | Lever (one sprint) |
|---|---|---|
| All creatives low, including C0 | Channel or targeting, or a saturated genre | New audience or geo; if that doesn't help, kill |
| C0 ≈ flip creatives | The flip doesn't read in a thumbnail | Show the flip in the first second, make the turn bigger, add the playable |
| CTR fine, IPM low | Store page | Icon and screenshots with the flip moment |
| L1→L3 funnel drop | FTUE | Hand timing, L2 slack, the L3 line |
| D1 fine, D3 low | Content or meta depth | More levels, daily reward, starter offer (GDD §13) |
| Quit spikes on the one-empty-glass levels (L5, 7, 9, 13, 15, 18, 21, 23, 27, 29) | Spike levels too sharp | Slack +1 on that level |
| Band D fail rate below 30%, or L28/L30 play as a dip | The late min-move curve is not monotonic | Re-tune the late curve's min-move floors (GDD §13) |
| Many coin continues at 300/450 | Players are buying through hard levels | Check that the level's slack fits its band before touching prices |
| Booster use near 0 | Prices or visibility | Lower Undo to 40, pulse the booster on Stuck |
| `lives_empty` before 10 minutes | Fail rate above the band | Slack +1 in that band before touching lives |

## 7. Analytics: events and the metrics they compute

All events go through `IAnalytics` (console + debug log in the prototype). The user id, timestamp and install date come from the SDK in a real build.

| Event | Parameters | Feeds |
|---|---|---|
| `session_start` | session, first_session, coins, highest_level, no_ads | Installs (first_session), D1/D3/D7/D30, sessions per DAU, coin balance distribution, No Ads share |
| `save_recovered` | outcome (backup / unreadable / newer_version / held_restored) | Save health: share of sessions that lost the latest save (backup) or all of it (unreadable); a rise after a release points at a write bug. `newer_version` counts players served an older build than they last played (a rollback or a stale cache), kept apart from damage; `held_restored` counts their return, when what the older build saved is replaced |
| `level_start` | level, attempt, lives, coins, min_moves, move_limit, flips, glasses | Level funnel (unique users per level), attempts per level, lives at start |
| `level_complete` | level, moves_used, min_moves, move_limit, stars, duration_s, boosters_used, continues, reward, flips_used | Win rate, slack used (moves_used − min_moves), star mix (validates the 15-coin average), playtime, coin faucet, flip adoption |
| `level_fail` | level, reason (out_of_moves / stuck / restart / quit), moves_used, min_moves, duration_s, boosters_used, continues, life_spent, lives_left, flips_used | Fail rate per level and band, quit spikes, playtime, lives drain, whether fails come from not flipping |
| `booster_used` | type, level, source (inventory / coins / rewarded), moves_used | Booster demand and price fit, coin sink |
| `rewarded_offer_shown` | placement, level | Rewarded opportunities per DAU |
| `rewarded_offer_accepted` | placement, level | Accept rate per placement, rewarded imps per DAU (with ad revenue) |
| `interstitial_shown` | placement, level | Interstitials per DAU, the A/B guardrail |
| `shop_opened` | source (map / hud / continue / booster / lives), coins | Shop funnel entry: which need drives the shop |
| `iap_click` | product, price, source | Purchase intent per product and source |
| `lives_empty` | source (level_start / level_fail), level | Lives pressure per DAU; refill conversion (followed by `refill_lives` accepted, or a `shop_opened(lives)`) |
| `season_opened` | source (events / purchase), tier | Season reach: share of DAU that opens the track |
| `season_tier_reached` | tier, season | Season pace: tier per day since install or season start; share finishing the track |
| `season_reward_claimed` | tier, track (free / golden), reward | Claim rate (forgotten rewards = a UX problem), golden row usage |
| `offer_purchased` (`offer=season_golden`) | offer, tier | Golden Season conversion, and at which tier players buy it (catch-up value) |

**Metric formulas**

| Metric | Formula |
|---|---|
| D*N* retention | Users with `session_start` on install day + N / users with `first_session=true` on the install day |
| D0 playtime | Σ `duration_s` of `level_complete` + `level_fail` per user on day 0. This is a lower bound that excludes menus; the SDK session length is the upper bound |
| Life-costing fail rate (level L) | `level_fail(life_spent=true)` / `level_start` for L |
| FTUE funnel | Unique users with `level_complete(level=k)` / installs, k = 1…10 |
| Rewarded accept rate | `rewarded_offer_accepted` / `rewarded_offer_shown`, per placement |
| Voluntary flip adoption | `level_complete(flips_used > 0)` / `level_complete`, on levels with flips that do not require them |
| Continue depth | Distribution of `continues` on `level_complete` / `level_fail` (1 / 2 / 3 corresponds to the 150 / 300 / 450 coin price steps) |
| ARPDAU | (ad revenue + IAP revenue) / DAU. This needs the gaps below |

**Instrumentation gaps (proposed, not built):**
1. `rewarded_completed(placement, level, rewarded)`: "accepted" is not "watched", and the debug panel can already simulate a skip.
2. `iap_purchase(product, price, currency, result)`: `iap_click` measures intent only.
3. Impression-level ad revenue (`ad_impression(format, placement, revenue)`) for ARPDAU.
4. Persisting `attempt` across app launches. It currently resets per launch, which undercounts retries.
5. `tutorial_step(step)` inside L1–L2, and a `session_end` or length if the SDK doesn't provide one.

## Sources
The last three sources were found while writing this plan (2026-11-26) and are not yet in the research file. All of them are orientation only.

- Market scan (AppMagic H1 2026, Mobidictum Q3 2026, Naavik, Game Growth Advisor CPI 2026, Antier): `ai/research/2026-11-26-market-scan.md`
- Game Growth Advisor, Mobile game KPIs and benchmarks 2026 (retention, engagement, ARPDAU, CPI by geo, Adjust IPM): https://gamegrowthadvisor.com/blog/2026-03-17-mobile-game-kpis-benchmarks-2026/
- Game Growth Advisor, Hybrid-casual game design strategy 2026 (D7 break-even, ARPDAU band): https://gamegrowthadvisor.com/blog/2026-04-16-hybrid-casual-game-design-strategy-2026/
- Liftoff & Singular, Casual Games 2025 (summary; CTR): https://gamedevreports.substack.com/p/liftoff-and-singular-casual-games
