using System;
using System.Collections.Generic;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// A campaign attempt from start to end: lives at the door, the turn loop (win, loss, tutorial), leaving and
    /// restarting with their life cost, and re-presenting the right offer after a side popup.
    /// </summary>
    internal sealed class LevelFlow
    {
        private readonly FlowContext _context;
        private readonly BoardRig _board;
        private readonly LevelStage _stage;
        private readonly WinFlow _win;
        private readonly LossFlow _loss;
        private readonly SideModes _side;
        private readonly LivesFlow _lives;
        private readonly TutorialGuide _tutorial;

        public LevelFlow(FlowContext context, BoardRig board, LevelStage stage, WinFlow win, LossFlow loss,
            SideModes side, LivesFlow lives, TutorialGuide tutorial)
        {
            _context = context;
            _board = board;
            _stage = stage;
            _win = win;
            _loss = loss;
            _side = side;
            _lives = lives;
            _tutorial = tutorial;
        }

        private PlayerProfile Profile => _context.Profile;
        private PlayState State => _context.State;
        private UiRoot Ui => _context.Ui;

        public void StartLevel(int level)
        {
            Ui.Popup.Close();
            if (Profile.Lives.Lives <= 0)
            {
                _context.Analytics.Log(AnalyticsEvents.LivesEmpty, ("source", "level_start"), ("level", level + 1));
                _context.Navigator.ShowHub(HubTab.Home, allowOffer: false); // the previous attempt must not stay playable behind the popup
                _lives.ShowOutOfLives();
                return;
            }

            EndSession();
            LevelEntry entry = _context.Config.Levels.Get(level);
            State.Begin(new GameSession(entry.ToSpec()), level, -1, false);
            int attempt = State.NextAttempt(level);
            _stage.Present(entry, hud => hud.SetLevel(level + 1));
            _context.Analytics.Log(AnalyticsEvents.LevelStart, ("level", level + 1), ("attempt", attempt),
                ("lives", Profile.Lives.Lives), ("coins", Profile.Wallet.Coins), ("min_moves", entry.MinMoves),
                ("move_limit", entry.MoveLimit), ("flips", entry.Flips), ("glasses", State.Session.Board.GlassCount));
            _tutorial.Update();
        }

        public void EndSession()
        {
            _win.Cancel();
            Ui.Tutorial.Hide();
            _board.Presenter.Unbind();
            State.End();
            Time.timeScale = 1f; // DEV "Board speed" must not follow the player out of the level
        }

        /// <summary>
        /// After a side popup (shop, booster offer, failed ad) closes, show the offers of the state the level is
        /// in again, so an out-of-moves or won board never ends up without a way forward.
        /// </summary>
        public void ReturnToSessionState()
        {
            GameSession session = State.Session;
            if (session == null)
            {
                return;
            }

            if (State.InSideMode && session.State != SessionState.Playing)
            {
                _side.ShowResult(celebrate: false);
                return;
            }

            switch (session.State)
            {
                case SessionState.OutOfMoves:
                    _loss.ShowOutOfMoves();
                    break;
                case SessionState.Stuck:
                    _loss.ShowStuck();
                    break;
                case SessionState.Won:
                    _win.ShowLastPopup();
                    break;
                default:
                    _context.Navigator.SyncInput();
                    break;
            }
        }

        public void OnTurnFinished()
        {
            GameSession session = State.Session;
            if (session == null)
            {
                return;
            }

            if (State.RebuildPending)
            {
                State.RebuildPending = false;
                _board.Presenter.Rebuild();
            }

            _stage.RefreshHud();
            _context.Navigator.SyncInput();
            if (State.InSideMode && session.State != SessionState.Playing)
            {
                _side.ShowResult(celebrate: true);
            }
            else if (session.State == SessionState.Won)
            {
                _win.OnWin();
            }
            else if (session.State == SessionState.Playing)
            {
                _tutorial.Update();
            }
            else
            {
                OnLoss(session.State);
            }
        }

        public void OnHome()
        {
            GameSession session = State.Session;
            if (session == null || _board.Presenter.IsBusy)
            {
                return;
            }

            // Lab and daily levels cost nothing, leaving a won level is free, and an untouched attempt is logged as
            // a quit without spending a life: nothing was played.
            if (State.InSideMode || session.State == SessionState.Won)
            {
                _context.Navigator.ShowHome();
            }
            else if (session.MovesUsed == 0)
            {
                _loss.FailLevel("quit", _context.Navigator.ShowHome);
            }
            else
            {
                ConfirmLifeCost("Leave level?", "Leave", IconKind.Close, () => _loss.FailLevel("quit", _context.Navigator.ShowHome));
            }
        }

        public void OnRestart()
        {
            GameSession session = State.Session;
            if (session == null || _board.Presenter.IsBusy)
            {
                return;
            }

            if (State.Lab >= 0)
            {
                _side.StartLab(State.Lab);
            }
            else if (State.Daily)
            {
                _side.StartDaily(); // the daily level costs no lives
            }
            else if (session.State == SessionState.Won)
            {
                StartLevel(State.Level); // replaying a won level costs nothing
            }
            else if (session.MovesUsed > 0)
            {
                int level = State.Level;
                ConfirmLifeCost("Restart level?", "Restart", IconKind.Retry, () => _loss.FailLevel("restart", () => StartLevel(level)));
            }
        }

        /// <summary>Feedback only when the loss happens, not each time the popup is re-presented.</summary>
        private void OnLoss(SessionState state)
        {
            _context.Sound.Play(SoundId.Fail);
            _context.Haptics.Play(HapticKind.Failure);
            if (state == SessionState.OutOfMoves)
            {
                _loss.ShowOutOfMoves();
            }
            else
            {
                _loss.ShowStuck();
            }
        }

        private void ConfirmLifeCost(string title, string confirm, IconKind icon, Action onConfirm)
        {
            Ui.Popup.Open(title, "You will lose a life.", new List<PopupAction>
            {
                new PopupAction("Keep playing", UiStyle.Primary, () => Ui.Popup.Close(), IconKind.Play),
                new PopupAction(confirm, UiStyle.Accent, onConfirm, icon)
            });
        }
    }
}
