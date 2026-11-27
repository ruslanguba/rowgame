# Spec 09 — Meta hub: home, shop, daily events

## Research (public sources only, 2026-11-28)
Belka Games' live titles build their meta from recurring, simple formats: daily tournaments, new events every week, a "sprint" event (finish N levels in a row without losing to climb to a reward), a safe/vault that grows with accumulated rewards, a lucky wheel, and a travel-style progression of destinations ([Business Wire, 2020](https://www.businesswire.com/news/home/20201001005181/en/ADDING-MULTIMEDIA-All-Aboard%21-Belka-Games-Takes-You-Around-the-World-with-Solitaire-Cruise); [App Store listing](https://apps.apple.com/us/app/id1500251668)). We take the **formats**, which are genre conventions, never a title's look, names or art (AGENTS.md rule 3). The wheel is left out: it adds a gambling-like loop without helping the prototype's questions.

## Structure
A bottom tab bar with three tabs and a shared top bar (lives, coins, settings):

| Shop | **Home** | Events |
|---|---|---|

- **Home:** the level path (current map), a big Play button, the **Sand Jar** (piggy bank), badges for anything claimable.
- **Shop:** sections top to bottom: Starter Offer (after L10, 48 h, once), Free (gift every 4 h; coins for a rewarded ad once a day), Sand Jar (break it), Boosters for coins (single and ×3 at a discount), Coins and No-Ads for money (fake IAP).
- **Events:**
  - **Daily Reward:** a 7-day calendar; a missed day pauses it, never resets it; day 7 is a chest; then it starts over.
  - **Daily Quests:** three per day from a pool, picked by the date; coins per quest, a bonus for all three.
  - **Level of the Day:** one solver-validated level per day from a pre-generated pool, the same for everyone; a day streak.
  - **Sand Sprint:** win levels in a row without losing; milestones at 3, 6 and 10 wins pay out; a loss resets the run.

## Rules (Meta, engine-free, tested with a fake clock)
- A **day** is the local calendar date: UTC plus the device's offset, injected (0 in tests).
- Every reward goes through the wallet / booster inventory and is saved at once.
- The Sand Jar collects 25 coins per win up to 1,500; it can be broken (fake IAP, $1.99) once it holds at least 500.
- Clock moving backwards never grants a second claim on the same day.

## Analytics (for the test plan)
`hub_tab_opened`, `daily_reward_claimed`, `quest_completed`, `quest_reward_claimed`, `daily_level_start`, `daily_level_complete`, `sprint_milestone`, `jar_broken`, `offer_shown`, `offer_purchased`, `free_gift_claimed`.

## Art
Optional illustrated sprites (order: `ai/art/ORDER-01-ui.md`); every one falls back to the procedural icon when missing.
