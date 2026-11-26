using System;
using PrimeTween;
using UnityEngine;

namespace Hourglass.Services.Ads
{
    /// <summary>
    /// Stand-in for an ad SDK. Simulates a short full-screen ad with unscaled time; the debug panel toggles fill
    /// and failures so every branch of the monetization flow can be exercised without a network.
    /// </summary>
    public sealed class FakeAds : IAds
    {
        private bool _isShowing;

        public float RewardedSeconds { get; set; } = 2.5f;
        public float InterstitialSeconds { get; set; } = 1.5f;

        /// <summary>When false, no ad is "available" (no fill).</summary>
        public bool HasFill { get; set; } = true;

        /// <summary>When true, rewarded ads end without granting the reward (user closed early).</summary>
        public bool SimulateSkip { get; set; }

        public bool IsRewardedReady => HasFill && !_isShowing;
        public bool IsInterstitialReady => HasFill && !_isShowing;

        public event Action<AdKind, string> AdStarted;
        public event Action<AdKind, string> AdEnded;

        public void ShowRewarded(string placement, Action<bool> onFinished)
        {
            if (!IsRewardedReady)
            {
                Debug.Log($"[{nameof(FakeAds)}] Rewarded '{placement}' not ready.");
                onFinished?.Invoke(false);
                return;
            }

            Play(AdKind.Rewarded, placement, RewardedSeconds, () => onFinished?.Invoke(!SimulateSkip));
        }

        public void ShowInterstitial(string placement, Action onClosed)
        {
            if (!IsInterstitialReady)
            {
                onClosed?.Invoke();
                return;
            }

            Play(AdKind.Interstitial, placement, InterstitialSeconds, onClosed);
        }

        private void Play(AdKind kind, string placement, float seconds, Action onDone)
        {
            _isShowing = true;
            Debug.Log($"[{nameof(FakeAds)}] {kind} '{placement}' started.");
            AdStarted?.Invoke(kind, placement);
            Tween.Delay(seconds, () =>
            {
                _isShowing = false;
                AdEnded?.Invoke(kind, placement);
                onDone?.Invoke();
            }, useUnscaledTime: true);
        }
    }
}
