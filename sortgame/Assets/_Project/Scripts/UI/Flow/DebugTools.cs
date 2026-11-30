using System;
using System.Collections.Generic;
using System.Text;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
using Hourglass.Core.Solver;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Save;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Iap;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using PrimeTween;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The developer panel: economy and clock cheats, simulated-SDK toggles, board speed, the lab, a solver cheat,
    /// a save reset, and a status line with the frame rate and the latest analytics events.
    /// </summary>
    internal sealed class DebugTools : IDisposable
    {
        private const float FpsWindow = 1f;
        private const int CoinGrant = 500;
        private const int BoosterGrant = 3;
        private const int LogLines = 16;
        private const int ClockSkipMinutes = 20;
        private const float SlowSpeed = 0.25f;
        private const float SlowerSpeed = 0.1f;

        private readonly FlowContext _context;
        private readonly ISaveStorage _storage;
        private readonly DebuggableClock _clock;
        private readonly MonetizationServices _monetization;
        private readonly BoardRig _board;
        private readonly LevelFlow _level;
        private readonly SideModes _side;
        private string _lastHaptic = "-";
        private int _fpsFrames;
        private float _fpsTime;
        private float _fps;

        public DebugTools(FlowContext context, ISaveStorage storage, DebuggableClock clock,
            MonetizationServices monetization, BoardRig board, LevelFlow level, SideModes side)
        {
            _context = context;
            _storage = storage;
            _clock = clock;
            _monetization = monetization;
            _board = board;
            _level = level;
            _side = side;
            _context.Haptics.Played += OnHapticPlayed;
            _context.Ui.Debug.Opened += Refresh;
        }

        private PlayerProfile Profile => _context.Profile;

        public void Build()
        {
            DebugPanelView panel = _context.Ui.Debug;
            AddEconomyButtons(panel);
            AddSdkButtons(panel);
            AddPlayButtons(panel);
        }

        /// <summary>A frame-rate readout for the panel, so a phone build can be measured without tools.</summary>
        public void CountFrame()
        {
            _fpsFrames++;
            _fpsTime += Time.unscaledDeltaTime;
            if (_fpsTime >= FpsWindow)
            {
                _fps = _fpsFrames / _fpsTime;
                _fpsFrames = 0;
                _fpsTime = 0f;
            }
        }

        public void Refresh()
        {
            UiRoot ui = _context.Ui;
            Profile.Save();
            _context.Navigator.RefreshHud();
            if (_context.State.Session == null)
            {
                _context.Navigator.RefreshHub(cards: false); // rebuilding the cards every 0.5 s would swallow taps on them
                if (ui.Map.IsVisible)
                {
                    ui.Map.Refresh(Profile.Progress);
                }
            }

            ui.Debug.SetStatus($"coins {Profile.Wallet.Coins} | lives {Profile.Lives.Lives} (next {UiKit.FormatTime(Profile.Lives.TimeToNextLife)}) | " +
                               $"no-ads {Profile.NoAds} | session {Profile.SessionCount} | clock +{_clock.Offset.TotalMinutes:0}m | haptic {_lastHaptic}\n" +
                               $"fps {_fps:0} | screen {Screen.width}x{Screen.height}");
            var log = new StringBuilder();
            IReadOnlyList<AnalyticsRecord> recent = _context.Analytics.Recent;
            for (int i = recent.Count - 1; i >= 0 && i >= recent.Count - LogLines; i--)
            {
                log.AppendLine($"{recent[i].TimeUtc:HH:mm:ss} {ConsoleAnalytics.Format(recent[i])}");
            }

            ui.Debug.SetLog(log.ToString());
        }

        public void Dispose()
        {
            _context.Haptics.Played -= OnHapticPlayed;
            _context.Ui.Debug.Opened -= Refresh;
        }

        private void AddEconomyButtons(DebugPanelView panel)
        {
            panel.AddButton($"+{CoinGrant} coins", () => Profile.Wallet.Add(CoinGrant));
            panel.AddButton("Refill lives", () => Profile.Lives.RefillAll());
            panel.AddButton("Lose a life", () => Profile.Lives.TrySpend());
            panel.AddButton($"Skip {ClockSkipMinutes} minutes", () => _clock.Offset += TimeSpan.FromMinutes(ClockSkipMinutes));
            panel.AddButton("Skip 1 day", () => _clock.Offset += TimeSpan.FromDays(1));
            panel.AddButton("Open starter offer", () => Profile.Starter.OnLevelWon(StarterOffer.UnlockLevel));
            panel.AddButton("Fill the Sand Jar", () =>
            {
                while (!Profile.Jar.IsFull)
                {
                    Profile.Jar.OnWin();
                }
            });
        }

        private void AddSdkButtons(DebugPanelView panel)
        {
            IAdsDebug ads = _monetization.AdsDebug;
            if (ads != null)
            {
                panel.AddButton(() => $"Ad fill: {(ads.HasFill ? "ON" : "OFF")}", () => ads.HasFill = !ads.HasFill);
                panel.AddButton(() => $"Rewarded: {(ads.SimulateSkip ? "skip" : "complete")}", () => ads.SimulateSkip = !ads.SimulateSkip);
            }

            IIapDebug iap = _monetization.IapDebug;
            if (iap != null)
            {
                panel.AddButton(() => $"IAP: {(iap.SimulateFailure ? "fail" : "succeed")}", () => iap.SimulateFailure = !iap.SimulateFailure);
            }

            IHaptics haptics = _context.Haptics;
            panel.AddButton(() => $"Haptics: {(haptics.Enabled ? "ON" : "OFF")}", () => haptics.Enabled = !haptics.Enabled);
        }

        private void AddPlayButtons(DebugPanelView panel)
        {
            // Slows or freezes the board's animations (scaled time) to check pours, flips and lids frame by frame.
            // Most UI runs on unscaled time; the win popup waits on scaled time, so it waits too. Reset on leaving
            // the level.
            panel.AddButton(() => Time.timeScale <= 0f ? "Board speed: paused" : $"Board speed: {Time.timeScale:0.##}x",
                () => Time.timeScale = Time.timeScale >= 1f ? SlowSpeed : Time.timeScale >= SlowSpeed ? SlowerSpeed : Time.timeScale > 0f ? 0f : 1f);
            panel.AddButton("Lab: density levels", () => _side.StartLab(_context.State.Lab >= 0 ? _context.State.Lab + 1 : 0));
            panel.AddButton("Unlock all levels", () => Profile.Progress.UnlockAll());
            panel.AddButton("Solve level (cheat)", SolveCurrentLevel);
            panel.AddButton($"+{BoosterGrant} of each booster", () =>
            {
                Profile.Boosters.Add(BoosterKind.Undo, BoosterGrant);
                Profile.Boosters.Add(BoosterKind.ExtraGlass, BoosterGrant);
                Profile.Boosters.Add(BoosterKind.Hint, BoosterGrant);
            });
            panel.AddButton("Reset save + reload", () =>
            {
                _storage.Clear();
                Tween.StopAll();
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            });
        }

        private void SolveCurrentLevel()
        {
            GameSession session = _context.State.Session;
            if (session == null || session.IsOver || _board.Presenter.IsBusy)
            {
                return;
            }

            _board.Presenter.CancelHint(); // the cheat changes the board behind the presenter
            SolveResult result = new SandSolver().Solve(session.Board, session.FlipsLeft);
            if (!result.IsSolvable)
            {
                _context.Ui.Toast.Show("Solver: no solution from this state");
                return;
            }

            foreach (Move move in result.Moves)
            {
                session.TryApply(move);
            }

            _board.View.Refresh(session.Board);
            if (_context.Ui.Debug.IsOpen)
            {
                _context.Ui.Debug.Toggle();
            }

            _level.OnTurnFinished();
        }

        private void OnHapticPlayed(HapticKind kind) => _lastHaptic = kind.ToString();
    }
}
