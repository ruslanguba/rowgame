# Spec 10 — Sand Season (season pass)

## Why
A season pass is the genre's standard long-loop retention and monetization format: a time-limited track of reward tiers that fills from ordinary play, with a free row for everyone and a paid row on top. It turns every win and every daily task into visible progress towards a two-week goal, and its paid row is the prototype's most common hybrid-casual IAP shape. The format is a genre convention; the name, theme, art and numbers here are ours (AGENTS.md rule 3).

## Rules (Meta, engine-free, tested with a fake clock)
- **Season:** 14 local days. Seasons are numbered from the day epoch (`DayClock.Today / 14`), so everyone shares the same season and its end; nothing is stored to start one.
- **Season points** come from play:

  | Source | Points |
  |---|---|
  | Campaign level won | 10 |
  | ... with 3 stars | +5 |
  | Level of the Day won | 20 |
  | Daily quest reward claimed | 10 |
  | All-three quest bonus claimed | 25 |

- **Tiers:** 20 tiers of 60 points (1,200 for the whole track). An engaged player (about 6 wins and the daily set a day) finishes in 9–10 days; a casual one reaches the middle.
- **Two rows of rewards** per tier:
  - **Free:** coins every tier (30 + 5 x tier); tiers 5, 10 and 15 add a booster (Undo, Hint, Extra Glass) and 50 coins; tier 20 is a chest: 300 coins and one of each booster.
  - **Golden:** for the owner of the Golden Season (fake IAP, $4.99): coins every tier (60 + 10 x tier); every 4th tier adds two boosters and 100 coins; tier 20 is 800 coins and three of each booster. Buying it unlocks every golden reward already reached (the classic catch-up hook).
- **Claiming:** each reward is claimed by a tap, once; a reached tier stays claimable until the season ends. A new season resets points, claims and the Golden Season.
- **Replays** of won levels count, like they do for the jar, the sprint and the quests (open question of spec 09).

## UI
- **Events tab:** a "Sand Season" card on top: tier, a bar to the next tier, days left, "Open". The Events badge lights when a reward is claimable.
- **Season screen** (an overlay like the level path): title and time left, the points bar, a "Golden Season" button (or "Golden Season is active"), then a scrolling track: free reward on the left, the tier token in the middle on a line that fills up to the current tier, golden reward on the right (with a padlock until bought). Claimable rewards glow and pulse; claimed ones carry the check. The track opens scrolled to the current tier.
- **Win popup:** the season points the win earned under the coins; a toast when a tier is reached.

## Analytics
`season_tier_reached` (tier, season), `season_reward_claimed` (tier, track: free / golden), `offer_purchased` with `offer=season_golden`, `season_opened` (source).

## Out of scope
Cosmetic rewards (bottle skins, sand palettes), season themes and premium tier skips. They are the natural next steps once the loop is tested.
