using System;
using Hourglass.Meta.Ads;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Platform;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// Rewarded offers and the interstitial after a win, with their analytics; locks board input while a full-screen
    /// ad plays and, with a simulated network, draws the stand-in overlay.
    /// </summary>
    internal sealed class AdOffers : IDisposable
    {
        private readonly FlowContext _context;
        private readonly IAds _ads;
        private readonly IAdsDebug _adsDebug;
        private readonly InterstitialPolicy _interstitials;
        private readonly DebuggableClock _clock;

        public AdOffers(FlowContext context, IAds ads, IAdsDebug adsDebug, InterstitialPolicy interstitials,
            DebuggableClock clock)
        {
            _context = context;
            _ads = ads;
            _adsDebug = adsDebug;
            _interstitials = interstitials;
            _clock = clock;
            _ads.AdStarted += OnAdStarted;
            _ads.AdEnded += OnAdEnded;
        }

        public bool IsRewardedReady => _ads.IsRewardedReady;

        /// <summary>True when a rewarded offer can be shown; logs the impression of the offer.</summary>
        public bool Offer(string placement)
        {
            if (!_ads.IsRewardedReady)
            {
                return false;
            }

            _context.Analytics.Log(AnalyticsEvents.RewardedOfferShown, ("placement", placement),
                ("level", _context.State.LevelForLog));
            return true;
        }

        public void Watch(string placement, Action onReward)
        {
            UiRoot ui = _context.Ui;
            ui.Popup.Close();
            _context.Analytics.Log(AnalyticsEvents.RewardedOfferAccepted, ("placement", placement),
                ("level", _context.State.LevelForLog));
            if (!_ads.IsRewardedReady)
            {
                ui.Toast.Show("No ad available right now.");
                _context.Navigator.ReturnToSessionState();
                return;
            }

            _ads.ShowRewarded(placement, rewarded =>
            {
                _interstitials.RecordAdShown(_clock.UtcNow, wasInterstitial: false);
                if (rewarded)
                {
                    onReward?.Invoke();
                }
                else
                {
                    ui.Toast.Show("Ad closed early. No reward.");
                    _context.Navigator.ReturnToSessionState();
                }
            });
        }

        /// <summary>Runs <paramref name="next"/> after the interstitial the policy allows, or at once.</summary>
        public void AfterWin(int completed, bool continued, Action next)
        {
            if (!_interstitials.ShouldShow(completed, _clock.UtcNow, continued) || !_ads.IsInterstitialReady)
            {
                next();
                return;
            }

            _context.Analytics.Log(AnalyticsEvents.InterstitialShown, ("placement", AdPlacements.LevelEnd),
                ("level", completed + 1));
            _ads.ShowInterstitial(AdPlacements.LevelEnd, () =>
            {
                _interstitials.RecordAdShown(_clock.UtcNow, wasInterstitial: true);
                next();
            });
        }

        public void Dispose()
        {
            _ads.AdStarted -= OnAdStarted;
            _ads.AdEnded -= OnAdEnded;
        }

        private void OnAdStarted(AdKind kind, string placement)
        {
            _context.State.AdShowing = true;
            _context.Navigator.SyncInput();
            if (_adsDebug != null)
            {
                _context.Ui.AdOverlay.Show(kind, placement, _adsDebug.DurationSeconds(kind)); // a real SDK draws its own ad
            }
        }

        private void OnAdEnded(AdKind kind, string placement)
        {
            _context.State.AdShowing = false;
            _context.Ui.AdOverlay.Hide();
            _context.Navigator.SyncInput(); // the reward callback runs next and syncs again after changing the session
        }
    }
}
