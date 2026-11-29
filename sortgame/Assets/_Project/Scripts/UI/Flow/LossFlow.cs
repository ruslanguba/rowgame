using System;
using System.Collections.Generic;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Economy;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// A campaign attempt that ran out of moves or got stuck: continue for an ad or coins (each paid continue in the
    /// same attempt costs more), undo or add a glass, or give up and pay a life (only if the player played).
    /// </summary>
    internal sealed class LossFlow : IDisposable
    {
        private readonly FlowContext _context;
        private readonly AdOffers _ads;
        private readonly BoosterFlow _boosters;
        private readonly MetaHooks _meta;
        private int _paidContinues;

        public LossFlow(FlowContext context, AdOffers ads, BoosterFlow boosters, MetaHooks meta)
        {
            _context = context;
            _ads = ads;
            _boosters = boosters;
            _meta = meta;
            _context.State.AttemptStarted += OnAttemptStarted;
        }

        private PlayerProfile Profile => _context.Profile;
        private PlayState State => _context.State;
        private UiRoot Ui => _context.Ui;

        public void ShowOutOfMoves()
        {
            Ui.Tutorial.Hide();
            EconomyRules rules = Profile.Rules;
            var actions = new List<PopupAction>();
            if (_ads.Offer(AdPlacements.ContinueMoves))
            {
                actions.Add(new PopupAction($"Watch ad: +{rules.ContinueMoves} moves", UiStyle.AdBlue,
                    () => _ads.Watch(AdPlacements.ContinueMoves, Continue), IconKind.Play));
            }

            // Each further paid continue in the same attempt costs more, so coins cannot flatten the curve.
            int price = rules.ContinuePrice * (1 + _paidContinues);
            actions.Add(new PopupAction($"+{rules.ContinueMoves} moves for {price}", UiStyle.Primary, () =>
            {
                if (Profile.Wallet.TrySpend(price))
                {
                    _paidContinues++;
                    Profile.Save();
                    Continue();
                }
                else
                {
                    _context.Navigator.OpenShop("continue");
                }
            }, IconKind.Coin));
            actions.Add(new PopupAction("Give up", UiStyle.Muted, () => FailLevel("out_of_moves", _context.Navigator.ShowHome)));
            Ui.Popup.Open("Out of moves", "So close! Keep pouring?", actions);
        }

        public void ShowStuck()
        {
            Ui.Tutorial.Hide();
            var actions = new List<PopupAction>
            {
                new PopupAction("Undo last move", UiStyle.Primary, () =>
                {
                    Ui.Popup.Close();
                    _boosters.OnBooster(BoosterKind.Undo);
                }, IconKind.Undo),
                new PopupAction("Extra glass", UiStyle.Secondary, () =>
                {
                    Ui.Popup.Close();
                    _boosters.OnBooster(BoosterKind.ExtraGlass);
                }, IconKind.Plus),
                new PopupAction("Retry", UiStyle.Muted,
                    () => FailLevel("stuck", () => _context.Navigator.StartLevel(State.Level)), IconKind.Retry)
            };
            Ui.Popup.Open("No moves left", "Every pour is blocked.", actions);
        }

        /// <summary>Ends the attempt as a loss: costs a life (only if the player actually played).</summary>
        public void FailLevel(string reason, Action then)
        {
            Ui.Popup.Close();
            GameSession session = State.Session;
            if (session != null && session.State == SessionState.Won)
            {
                then?.Invoke(); // a won level can never be failed
                return;
            }

            if (session != null && State.Level >= 0)
            {
                bool played = session.MovesUsed > 0;
                if (played)
                {
                    Profile.Lives.TrySpend();
                    _meta.OnLoss();
                    Profile.Save();
                }

                LogFail(reason, session, played);
            }

            then?.Invoke();
        }

        public void Dispose() => _context.State.AttemptStarted -= OnAttemptStarted;

        private void OnAttemptStarted() => _paidContinues = 0;

        private void Continue()
        {
            Ui.Popup.Close();
            State.Continues++;
            State.Session.AddMoves(Profile.Rules.ContinueMoves);
            _context.Navigator.RefreshHud();
            _context.Navigator.SyncInput();
            Ui.Toast.Show($"+{Profile.Rules.ContinueMoves} moves");
            _context.Navigator.UpdateTutorial();
        }

        private void LogFail(string reason, GameSession session, bool played)
        {
            LevelEntry entry = _context.Config.Levels.Get(State.Level);
            _context.Analytics.Log(AnalyticsEvents.LevelFail, ("level", State.Level + 1), ("reason", reason),
                ("moves_used", session.MovesUsed), ("min_moves", entry.MinMoves),
                ("duration_s", Mathf.RoundToInt(Time.realtimeSinceStartup - State.LevelStartTime)),
                ("boosters_used", State.BoostersUsed), ("continues", State.Continues), ("life_spent", played),
                ("flips_used", session.Level.Flips - session.FlipsLeft), ("lives_left", Profile.Lives.Lives));
            if (played && Profile.Lives.Lives == 0)
            {
                _context.Analytics.Log(AnalyticsEvents.LivesEmpty, ("source", "level_fail"), ("level", State.Level + 1));
            }
        }
    }
}
