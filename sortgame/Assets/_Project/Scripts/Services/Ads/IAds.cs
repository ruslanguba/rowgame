using System;

namespace Hourglass.Services.Ads
{
    public enum AdKind
    {
        Rewarded = 0,
        Interstitial = 1
    }

    /// <summary>Ad network facade. Callbacks always arrive, also on failure, so flows never hang.</summary>
    public interface IAds
    {
        bool IsRewardedReady { get; }
        bool IsInterstitialReady { get; }

        /// <summary>Shows a rewarded ad; the callback gets true when the reward was earned.</summary>
        void ShowRewarded(string placement, Action<bool> onFinished);

        void ShowInterstitial(string placement, Action onClosed);

        /// <summary>A full-screen ad started; the game locks input until <see cref="AdEnded"/>.</summary>
        event Action<AdKind, string> AdStarted;

        /// <summary>A full-screen ad ended.</summary>
        event Action<AdKind, string> AdEnded;
    }

    /// <summary>Placement ids, also used as analytics parameters.</summary>
    public static class AdPlacements
    {
        public const string ContinueMoves = "continue_moves";
        public const string FreeBooster = "free_booster";
        public const string RefillLives = "refill_lives";
        public const string DoubleReward = "double_reward";
        public const string LevelEnd = "level_end";
        public const string ShopCoins = "shop_coins";
    }
}
