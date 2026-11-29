using System;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Iap;
using Hourglass.Services.Platform;

namespace Hourglass.UI.Flow
{
    /// <summary>The Sand Season (spec 10): points from play, the track overlay, claims and the golden row.</summary>
    internal sealed class SeasonFlow : IDisposable
    {
        private readonly FlowContext _context;
        private readonly StorePurchases _store;

        public SeasonFlow(FlowContext context, StorePurchases store)
        {
            _context = context;
            _store = store;
            _context.Ui.Season.BackClicked += OnBack;
            _context.Ui.Season.RewardClicked += OnRewardClicked;
            _context.Ui.Season.GoldenClicked += OnGoldenClicked;
        }

        private PlayerProfile Profile => _context.Profile;

        /// <summary>Season points from play; a completed tier is logged and announced.</summary>
        public void AddPoints(int points)
        {
            SeasonPass season = Profile.Season;
            int before = season.Tier;
            if (season.Add(points) <= 0)
            {
                return;
            }

            for (int tier = before + 1; tier <= season.Tier; tier++)
            {
                _context.Analytics.Log(AnalyticsEvents.SeasonTierReached, ("tier", tier), ("season", season.Season));
            }

            _context.Ui.Toast.Show(season.IsComplete ? "Sand Season complete!" : $"Sand Season: tier {season.Tier}!");
        }

        public void Open(string source)
        {
            _context.Sound.Play(SoundId.Tap);
            _context.Analytics.Log(AnalyticsEvents.SeasonOpened, ("source", source), ("tier", Profile.Season.Tier));
            _context.Ui.Season.Show(true); // before Refresh, so the reward pulses start on active objects
            _context.Ui.Season.Refresh(Profile.Season, _store.PriceOf(IapProducts.SeasonGolden), true);
        }

        public void Dispose()
        {
            _context.Ui.Season.BackClicked -= OnBack;
            _context.Ui.Season.RewardClicked -= OnRewardClicked;
            _context.Ui.Season.GoldenClicked -= OnGoldenClicked;
        }

        private void OnBack()
        {
            _context.Sound.Play(SoundId.Tap);
            _context.Ui.Season.Show(false);
            _context.Navigator.RefreshHub();
        }

        private void OnRewardClicked(int tier, bool golden)
        {
            SeasonPass season = Profile.Season;
            if (!season.TryClaim(tier, golden, Profile.Wallet, Profile.Boosters, out Reward reward))
            {
                return;
            }

            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            _context.Haptics.Play(HapticKind.Light);
            _context.Analytics.Log(AnalyticsEvents.SeasonRewardClaimed, ("tier", tier + 1), ("track", golden ? "golden" : "free"),
                ("reward", reward.ToString()));
            _context.Ui.Toast.Show($"+{reward}");
            _context.Ui.Season.Refresh(season, _store.PriceOf(IapProducts.SeasonGolden), false);
            _context.Ui.Season.Bump(tier, golden);
            _context.Navigator.RefreshHub();
        }

        private void OnGoldenClicked()
        {
            _context.Analytics.Log(AnalyticsEvents.OfferShown, ("offer", "season_golden"), ("tier", Profile.Season.Tier));
            _store.BuyProduct(IapProducts.SeasonGolden, "season");
        }
    }
}
