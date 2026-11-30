using System;
using System.Collections.Generic;

namespace Hourglass.Services.Analytics
{
    /// <summary>One logged event, kept for the debug panel.</summary>
    public readonly struct AnalyticsRecord
    {
        public DateTime TimeUtc { get; }
        public string Name { get; }
        public IReadOnlyDictionary<string, object> Parameters { get; }

        public AnalyticsRecord(DateTime timeUtc, string name, IReadOnlyDictionary<string, object> parameters)
        {
            TimeUtc = timeUtc;
            Name = name;
            Parameters = parameters;
        }
    }

    /// <summary>
    /// Product analytics. The production build would forward to an SDK; the prototype logs to the console and
    /// keeps a ring buffer for the debug panel. Event names and parameters are specified in docs/TEST_PLAN.md.
    /// </summary>
    public interface IAnalytics
    {
        void Log(string eventName, IReadOnlyDictionary<string, object> parameters = null);

        IReadOnlyList<AnalyticsRecord> Recent { get; }

        event Action<AnalyticsRecord> Logged;
    }

    /// <summary>Event names, one place, matching the test plan.</summary>
    public static class AnalyticsEvents
    {
        public const string SessionStart = "session_start";
        public const string SaveRecovered = "save_recovered";
        public const string LevelStart = "level_start";
        public const string LevelComplete = "level_complete";
        public const string LevelFail = "level_fail";
        public const string BoosterUsed = "booster_used";
        public const string RewardedOfferShown = "rewarded_offer_shown";
        public const string RewardedOfferAccepted = "rewarded_offer_accepted";
        public const string InterstitialShown = "interstitial_shown";
        public const string ShopOpened = "shop_opened";
        public const string IapClick = "iap_click";
        public const string LivesEmpty = "lives_empty";

        // The meta hub (spec 09).
        public const string HubTabOpened = "hub_tab_opened";
        public const string DailyRewardClaimed = "daily_reward_claimed";
        public const string QuestCompleted = "quest_completed";
        public const string QuestRewardClaimed = "quest_reward_claimed";
        public const string DailyLevelStart = "daily_level_start";
        public const string DailyLevelComplete = "daily_level_complete";
        public const string SprintMilestone = "sprint_milestone";
        public const string JarBroken = "jar_broken";
        public const string OfferShown = "offer_shown";
        public const string OfferPurchased = "offer_purchased";
        public const string FreeGiftClaimed = "free_gift_claimed";
        public const string ShelfChestClaimed = "shelf_chest_claimed";
        public const string DailyLevelFail = "daily_level_fail";
        public const string SprintReset = "sprint_reset";
        public const string BoosterBought = "booster_bought";

        // The Sand Season (spec 10).
        public const string SeasonOpened = "season_opened";
        public const string SeasonTierReached = "season_tier_reached";
        public const string SeasonRewardClaimed = "season_reward_claimed";
    }
}
