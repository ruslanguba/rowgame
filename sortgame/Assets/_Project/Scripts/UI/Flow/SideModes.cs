using System.Collections.Generic;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// Levels outside the campaign: the Density lab (spec 08, D20: no lives, stars, rewards or ads, free boosters)
    /// and the Level of the Day (D22: free, rewarded with coins, a streak and season points).
    /// </summary>
    internal sealed class SideModes
    {
        /// <summary>Without an assembled daily pool, the main catalog from this level on stands in (all solver-validated).</summary>
        private const int DailyFallbackFirstLevel = 10;

        private readonly FlowContext _context;
        private readonly BoardRig _board;
        private readonly LevelStage _stage;
        private readonly MetaHooks _meta;
        private readonly SeasonFlow _season;
        private int _dailyReward;

        public SideModes(FlowContext context, BoardRig board, LevelStage stage, MetaHooks meta, SeasonFlow season)
        {
            _context = context;
            _board = board;
            _stage = stage;
            _meta = meta;
            _season = season;
        }

        private PlayerProfile Profile => _context.Profile;
        private PlayState State => _context.State;
        private UiRoot Ui => _context.Ui;

        public void StartLab(int index)
        {
            LevelCatalog lab = _context.Config.LabLevels;
            if (lab == null || lab.Count == 0)
            {
                Ui.Toast.Show("No lab levels: run Hourglass > Levels > Generate Lab Levels");
                return;
            }

            Ui.Popup.Close();
            _context.Navigator.EndSession();
            int wrapped = ((index % lab.Count) + lab.Count) % lab.Count;
            LevelEntry entry = lab.Get(wrapped);
            State.Begin(new GameSession(entry.ToSpec()), -1, wrapped, false);
            _stage.Present(entry, hud => hud.SetTitle($"Lab {wrapped + 1}: density"));
            _context.Analytics.Log("lab_level_start", ("lab", wrapped + 1), ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit));
        }

        public void StartDaily()
        {
            if (Profile.DailyLevel.SolvedToday)
            {
                Ui.Toast.Show("Solved today. Come back tomorrow!");
                return;
            }

            LevelEntry entry = DailyEntry(out int index, out string source);
            Ui.Popup.Close();
            _context.Navigator.EndSession();
            State.Begin(new GameSession(entry.ToSpec()), -1, -1, true);
            _dailyReward = 0;
            _stage.Present(entry, hud => hud.SetTitle("Level of the day"));
            _context.Analytics.Log(AnalyticsEvents.DailyLevelStart, ("pool", source), ("index", index),
                ("streak", Profile.DailyLevel.Streak), ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit));
        }

        /// <summary>The result popup of a finished side level; <paramref name="celebrate"/> when it just ended.</summary>
        public void ShowResult(bool celebrate)
        {
            if (State.Lab >= 0)
            {
                ShowLabResult(celebrate);
            }
            else
            {
                ShowDailyResult(celebrate);
            }
        }

        private LevelEntry DailyEntry(out int index, out string source)
        {
            LevelCatalog pool = _context.Config.DailyLevels;
            if (pool != null && pool.Count > 0)
            {
                source = "daily_pool";
                index = Profile.DailyLevel.PoolIndex(pool.Count);
                return pool.Get(index);
            }

            source = "main_catalog";
            int count = _context.Config.Levels.Count;
            int first = Mathf.Min(DailyFallbackFirstLevel, count - 1);
            index = first + Profile.DailyLevel.PoolIndex(count - first);
            return _context.Config.Levels.Get(index);
        }

        private void ShowLabResult(bool celebrate)
        {
            int lab = State.Lab;
            GameSession session = State.Session;
            LevelEntry entry = _context.Config.LabLevels.Get(lab);
            bool won = session.State == SessionState.Won;
            if (celebrate && won)
            {
                _context.Sound.Play(SoundId.Win);
                _board.View.CelebrateAll(session.Board);
            }

            _context.Analytics.Log("lab_level_end", ("lab", lab + 1), ("won", won), ("moves_used", session.MovesUsed),
                ("min_moves", entry.MinMoves));
            string body = won
                ? $"{session.MovesUsed} moves, the shortest is {entry.MinMoves}."
                : "Water slides under oil, oil always floats.";
            Ui.Popup.Open(won ? "Lab level solved" : "No way forward", body, new List<PopupAction>
            {
                new PopupAction(won ? "Next lab" : "Retry", UiStyle.Primary,
                    () => StartLab(won ? lab + 1 : lab), won ? IconKind.Play : IconKind.Retry),
                new PopupAction("Home", UiStyle.Muted, _context.Navigator.ShowHome, IconKind.Close)
            });
        }

        private void ShowDailyResult(bool celebrate)
        {
            GameSession session = State.Session;
            bool won = session.State == SessionState.Won;
            if (celebrate && won)
            {
                CompleteDaily(session);
            }
            else if (celebrate)
            {
                _context.Sound.Play(SoundId.Fail);
                _context.Analytics.Log(AnalyticsEvents.DailyLevelFail, ("reason", session.State.ToString().ToLowerInvariant()),
                    ("moves_used", session.MovesUsed));
            }

            if (won)
            {
                Ui.Popup.Open("Level of the day", $"+{_dailyReward} coins, +{SeasonPass.DailyLevelPoints} season points.\nStreak: {Profile.DailyLevel.Streak} days.",
                    new List<PopupAction> { new PopupAction("Home", UiStyle.Primary, _context.Navigator.ShowHome, IconKind.Play) },
                    new[] { IconKind.Star, IconKind.Star, IconKind.Star }, 3, UiStyle.Gold);
                return;
            }

            Ui.Popup.Open("No way forward", "The level of the day costs no lives. Try again!", new List<PopupAction>
            {
                new PopupAction("Retry", UiStyle.Primary, StartDaily, IconKind.Retry),
                new PopupAction("Home", UiStyle.Muted, _context.Navigator.ShowHome, IconKind.Close)
            });
        }

        private void CompleteDaily(GameSession session)
        {
            _context.Sound.Play(SoundId.Win);
            _context.Haptics.Play(HapticKind.Success);
            _board.View.CelebrateAll(session.Board);
            if (!Profile.DailyLevel.TryComplete(Profile.Wallet, out int coins))
            {
                return;
            }

            _dailyReward = coins;
            _meta.ReportQuest(QuestKind.Wins);
            _season.AddPoints(SeasonPass.DailyLevelPoints);
            Profile.Save();
            _context.Analytics.Log(AnalyticsEvents.DailyLevelComplete, ("streak", Profile.DailyLevel.Streak), ("reward", coins),
                ("moves_used", session.MovesUsed), ("boosters_used", State.BoostersUsed),
                ("duration_s", Mathf.RoundToInt(Time.realtimeSinceStartup - State.LevelStartTime)));
        }
    }
}
