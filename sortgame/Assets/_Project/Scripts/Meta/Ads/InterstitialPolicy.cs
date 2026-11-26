using System;

namespace Hourglass.Meta.Ads
{
    /// <summary>
    /// Decides whether an interstitial may show after a completed level:
    /// never during the first <see cref="GraceLevels"/> levels, at most once every <see cref="LevelsBetween"/>
    /// completions, never within <see cref="MinInterval"/> of the previous ad (rewarded ads count too), never
    /// after a level the player continued (with coins or a rewarded ad), and never with No-Ads purchased.
    /// </summary>
    public sealed class InterstitialPolicy
    {
        private int _completionsSinceAd;
        private DateTime _lastAdUtc = DateTime.MinValue;

        public int GraceLevels { get; }
        public int LevelsBetween { get; }
        public TimeSpan MinInterval { get; }
        public bool NoAds { get; set; }

        public InterstitialPolicy(int graceLevels, int levelsBetween, TimeSpan minInterval)
        {
            if (graceLevels < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(graceLevels));
            }

            if (levelsBetween < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(levelsBetween));
            }

            if (minInterval < TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(minInterval));
            }

            GraceLevels = graceLevels;
            LevelsBetween = levelsBetween;
            MinInterval = minInterval;
            // Starts at zero on every launch: a returning player gets LevelsBetween wins before the first ad
            // instead of an interstitial on their first win of the session.
            _completionsSinceAd = 0;
        }

        /// <summary>Call on every level win, then ask <see cref="ShouldShow"/>.</summary>
        public void RecordCompletion() => _completionsSinceAd++;

        public bool ShouldShow(int completedLevelIndex, DateTime nowUtc, bool continuedThisLevel)
        {
            if (NoAds || continuedThisLevel)
            {
                return false;
            }

            if (completedLevelIndex + 1 <= GraceLevels)
            {
                return false;
            }

            if (_completionsSinceAd < LevelsBetween)
            {
                return false;
            }

            return nowUtc - _lastAdUtc >= MinInterval;
        }

        /// <summary>Call when any full-screen ad finished (interstitial or rewarded).</summary>
        public void RecordAdShown(DateTime nowUtc, bool wasInterstitial)
        {
            _lastAdUtc = nowUtc;
            if (wasInterstitial)
            {
                _completionsSinceAd = 0;
            }
        }
    }
}
