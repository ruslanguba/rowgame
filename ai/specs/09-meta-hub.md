# Spec 09 — Meta hub: home, shop, daily events

## Research (public sources only, 2026-11-28)
Belka Games' live titles build their meta from recurring, simple formats: daily tournaments, new events every week, a "sprint" event (finish N levels in a row without losing to climb to a reward), a safe/vault that grows with accumulated rewards, a lucky wheel, and a travel-style progression of destinations ([Business Wire, 2020](https://www.businesswire.com/news/home/20201001005181/en/ADDING-MULTIMEDIA-All-Aboard%21-Belka-Games-Takes-You-Around-the-World-with-Solitaire-Cruise); [App Store listing](https://apps.apple.com/us/app/id1500251668)). We take the **formats**, which are genre conventions, never a title's look, names or art (AGENTS.md rule 3). The wheel is left out: it adds a gambling-like loop without helping the prototype's questions.

The studio's sort line is the closer reference. **Brilliant Sort** (Google Play `com.belkagames.ds`, App Store id6749456493) lists these meta formats: Themed Galleries (a curated group of levels with a reward for finishing it), Big Picture (one large image whose segments are separate levels), Event Locations (time-limited maps played with event energy), Season Albums (card collections from packs) and coins that unlock stages. Its store screenshots show a light, uncluttered screen where the level content is the hero, with a coin pill and a settings gear as the only chrome. **Color Cube Match** (id6749919145) shows one compact counter strip in a level: level number, coins, lives with a timer, booster count. **Strike Jam** (id6749139418) shows the same strip on its home screen (avatar, coins with a plus, lives with a timer, a booster counter, settings) above one hero object that visualises progress (a building with a power bar) and a single large "Level N" button at the bottom; there is no level path on the home screen. The studio's newer R&D titles on the same publisher page (Samfinaco LLC: Foam Sort, Pixel Bop, Fluffy Swipe, Trail Twins, Hypno Ball) are separate mechanics with the same light, minimal chrome. Our take on the formats, in our own theme: the **Sand Art Shelf** (below) is a themed-gallery collection, and the top bar stays a single strip of counters.

## Structure
A bottom tab bar with three tabs and a shared top bar (lives, coins, settings):

| Shop | **Home** | Events |
|---|---|---|

- **Home:** one hero object and one action (a genre convention for hybrid-casual home screens): the current **sand-art bottle** in the middle with a chapter progress bar, a large "Level N" button at the bottom, a "Levels" button that opens the level path, the **Sand Jar** (piggy bank) and badges for anything claimable. The **Sand Art Shelf**: every chapter of 10 levels fills one decorative sand-art bottle, one coloured layer per won level. A full bottle pays a chest (200 coins + 1 of each booster) once and stands on the shelf.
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
`hub_tab_opened`, `daily_reward_claimed`, `quest_completed`, `quest_reward_claimed`, `daily_level_start`, `daily_level_complete`, `daily_level_fail`, `sprint_milestone`, `sprint_reset`, `jar_broken`, `offer_shown`, `offer_purchased`, `free_gift_claimed`, `shelf_chest_claimed`, `booster_bought`. Between levels the shop is a tab, so `shop_opened` (with its `source`) is logged when something sends the player to it; the shop's rewarded card logs `rewarded_offer_shown` when the Shop tab opens with it active.

**Open design question (for the game designer):** replays of won levels feed the jar, the sprint and the win quests, like they already pay coins. Replaying level 1 is the cheapest way to fill them; a playtest decides whether replays should count.

## Art
Optional illustrated sprites (order: `ai/art/ORDER-01-ui.md`); every one falls back to the procedural icon when missing.
