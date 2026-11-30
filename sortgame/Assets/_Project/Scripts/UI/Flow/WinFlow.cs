using System;
using System.Collections.Generic;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Ads;
using Hourglass.Meta.Economy;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using PrimeTween;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// A won campaign level: stars, coins and meta progress, the celebration, the win popup with its double-reward
    /// offer, and the way on (home after every win past the tutorial, D23), behind an interstitial when one is due.
    /// </summary>
    internal sealed class WinFlow : IDisposable
    {
        private const float PopupDelay = 0.9f;
        private const float StarStampDelay = 0.2f;
        private const float StarStampStep = 0.15f;
        private const float StarPitchStep = 0.15f;
        private const float CoinRollTime = 0.4f;
        private const float RewardOrigin = 0.06f; // below the canvas centre, in screen heights
        private const int CoinsPerFlyingCoin = 4;
        private const int MinFlyingCoins = 3;
        private const int MaxFlyingCoins = 8;

        private readonly FlowContext _context;
        private readonly BoardRig _board;
        private readonly CoinFlight _coins;
        private readonly AdOffers _ads;
        private readonly InterstitialPolicy _interstitials;
        private readonly MetaHooks _meta;
        private readonly List<Tween> _chimes = new List<Tween>();
        private Tween _popupDelay;
        private bool _feedbackPending;
        private int _lastStars;
        private int _lastReward;
        private int _coinsBeforeReward;

        public WinFlow(FlowContext context, BoardRig board, CoinFlight coins, AdOffers ads,
            InterstitialPolicy interstitials, MetaHooks meta)
        {
            _context = context;
            _board = board;
            _coins = coins;
            _ads = ads;
            _interstitials = interstitials;
            _meta = meta;
        }

        private PlayerProfile Profile => _context.Profile;
        private PlayState State => _context.State;
        private int LevelCount => _context.Config.Levels.Count;

        public void OnWin()
        {
            _context.Ui.Tutorial.Hide();
            _context.Navigator.SyncInput();
            LevelEntry entry = _context.Config.Levels.Get(State.Level);
            int stars = Profile.Progress.Complete(State.Level, State.Session.MovesUsed, entry.MinMoves, entry.MoveLimit);
            EconomyRules rules = Profile.Rules;
            int reward = rules.LevelRewardBase + rules.LevelRewardPerStar * (stars - 1);
            _lastStars = stars;
            _lastReward = reward;
            _coinsBeforeReward = Profile.Wallet.Coins;
            State.CoinRollPending = true; // the HUD counter rolls up when the reward coins land, not instantly
            Profile.Wallet.Add(reward);
            if (State.Level == 0)
            {
                Profile.TutorialSeen = true;
            }

            _meta.OnWin(stars);
            Profile.Save();
            _interstitials.RecordCompletion();
            LogComplete(entry, stars, reward);
            Celebrate();
            int completed = State.Level;
            _feedbackPending = true; // the chimes and coins come with the first showing of the popup, delayed or early
            _popupDelay = Tween.Delay(PopupDelay, () => ShowPopup(completed, stars, reward));
        }

        /// <summary>Shows the popup of the last win again (after the shop or a failed ad closed over it).</summary>
        public void ShowLastPopup() => ShowPopup(State.Level, _lastStars, _lastReward);

        private void ShowPopup(int completed, int stars, int reward)
        {
            StopPopupDelay(); // shown early (e.g. back from the shop): the pending delayed show must not repeat it
            string next = completed < TutorialGuide.TutorialLevels ? "Next level" : completed + 1 < LevelCount ? "Continue" : "Home";
            var actions = new List<PopupAction>
            {
                new PopupAction(next, UiStyle.Primary, () => Proceed(completed), IconKind.Play)
            };
            if (completed >= TutorialGuide.TutorialLevels + 1 && _ads.Offer(AdPlacements.DoubleReward))
            {
                actions.Add(new PopupAction($"Double it  +{reward}", UiStyle.AdBlue,
                    () => _ads.Watch(AdPlacements.DoubleReward, () => DoubleReward(completed, reward)), IconKind.Play));
            }

            _context.Ui.Popup.Open($"Level {completed + 1} complete!", $"+{reward} coins\n+{_meta.LastSeasonPoints} season points",
                actions, new[] { IconKind.Star, IconKind.Star, IconKind.Star }, stars);
            if (_feedbackPending)
            {
                _feedbackPending = false;
                PlayRewardFeedback(stars, reward);
            }
        }

        /// <summary>
        /// The player left the level: the pending popup, the star chimes and the reward coins stop with it, so none of
        /// them plays over the hub or the next level (02-CODE_RULES §5). The coins are already in the wallet.
        /// </summary>
        public void Cancel()
        {
            StopPopupDelay();
            _feedbackPending = false;
            StopChimes();
            _coins.Cancel();
        }

        public void Dispose() => Cancel();

        private void StopChimes()
        {
            foreach (Tween chime in _chimes)
            {
                if (chime.isAlive)
                {
                    chime.Stop();
                }
            }

            _chimes.Clear();
        }

        private void StopPopupDelay()
        {
            if (_popupDelay.isAlive)
            {
                _popupDelay.Stop();
            }
        }

        private void LogComplete(LevelEntry entry, int stars, int reward)
        {
            GameSession session = State.Session;
            _context.Analytics.Log(AnalyticsEvents.LevelComplete, ("level", State.Level + 1), ("moves_used", session.MovesUsed),
                ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit), ("stars", stars),
                ("duration_s", Mathf.RoundToInt(Time.realtimeSinceStartup - State.LevelStartTime)),
                ("boosters_used", State.BoostersUsed), ("continues", State.Continues), ("reward", reward),
                ("flips_used", session.Level.Flips - session.FlipsLeft));
        }

        private void Celebrate()
        {
            _context.Sound.Play(SoundId.Win);
            _context.Haptics.Play(HapticKind.Success);
            _board.View.CelebrateAll(State.Session.Board);
        }

        /// <summary>Stars "stamp" in with rising chimes, then reward coins fly into the HUD counter.</summary>
        private void PlayRewardFeedback(int stars, int reward)
        {
            StopChimes();
            for (int i = 0; i < stars; i++)
            {
                float pitch = 1f + i * StarPitchStep;
                _chimes.Add(Tween.Delay(_context.Sound, StarStampDelay + i * StarStampStep, sound => sound.Play(SoundId.Star, pitch)));
            }

            UiRoot ui = _context.Ui;
            Vector3 from = ui.Canvas.transform.position + Vector3.down * Screen.height * RewardOrigin;
            int count = Mathf.Clamp(reward / CoinsPerFlyingCoin, MinFlyingCoins, MaxFlyingCoins);
            _coins.Fly(from, ui.Hud.CoinsTarget, count, StarStampDelay + stars * StarStampStep, () =>
            {
                State.CoinRollPending = false;
                ui.Hud.RollCoins(_coinsBeforeReward, Profile.Wallet.Coins, CoinRollTime);
            });
        }

        private void DoubleReward(int completed, int reward)
        {
            Profile.Wallet.Add(reward);
            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            _context.Ui.Toast.Show($"+{reward} coins");
            Proceed(completed);
        }

        private void Proceed(int completed)
        {
            _context.Ui.Popup.Close();
            _ads.AfterWin(completed, State.Continues > 0, () =>
            {
                IFlowNavigator navigator = _context.Navigator;
                if (completed >= TutorialGuide.TutorialLevels && completed + 1 < LevelCount)
                {
                    // Home after every win past the tutorial: the won layer pours into the chapter's bottle there,
                    // and the next level is one tap on the pulsing Level button.
                    navigator.ShowHome();
                }
                else if (completed + 1 < LevelCount)
                {
                    navigator.StartLevel(completed + 1);
                }
                else
                {
                    navigator.ShowHome();
                    _context.Ui.Toast.Show("You finished every level!");
                }
            });
        }
    }
}
