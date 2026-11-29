using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Progress;
using Hourglass.Services.Analytics;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// What the core loop feeds into the meta: quests, the Sand Jar, the sprint, season points and the starter
    /// offer. Lab levels feed nothing (D20).
    /// </summary>
    internal sealed class MetaHooks
    {
        private readonly FlowContext _context;
        private readonly SeasonFlow _season;
        private bool _offerPending;

        public MetaHooks(FlowContext context, SeasonFlow season)
        {
            _context = context;
            _season = season;
        }

        /// <summary>Season points of the last campaign win, for the win popup.</summary>
        public int LastSeasonPoints { get; private set; }

        private PlayerProfile Profile => _context.Profile;

        /// <summary>
        /// True once after a win opened the starter offer: it is shown on the way home, never over the win popup.
        /// </summary>
        public bool TakePendingOffer()
        {
            bool pending = _offerPending;
            _offerPending = false;
            return pending;
        }

        public void ReportQuest(QuestKind kind, int amount = 1)
        {
            List<int> completed = Profile.Quests.Report(kind, amount);
            foreach (int slot in completed)
            {
                QuestDefinition quest = Profile.Quests.Quest(slot);
                _context.Analytics.Log(AnalyticsEvents.QuestCompleted, ("quest", quest.Kind.ToString()), ("slot", slot));
                _context.Ui.Toast.Show($"Quest done: {quest.Text}");
            }

            if (completed.Count > 0)
            {
                Profile.Save();
            }
        }

        /// <summary>Quests count pours, flips and filled glasses in real levels and the daily level, never in the lab.</summary>
        public void OnMove(MoveOutcome outcome)
        {
            PlayState state = _context.State;
            if (state.Lab >= 0 || state.Session == null)
            {
                return;
            }

            if (outcome.Move.Kind == MoveKind.Flip)
            {
                ReportQuest(QuestKind.Flips);
                return;
            }

            ReportQuest(QuestKind.Pours);
            if (state.Session.Board.IsComplete(outcome.Move.To))
            {
                ReportQuest(QuestKind.CompletedGlasses);
            }
        }

        public void OnBoosterUsed()
        {
            if (_context.State.Lab < 0)
            {
                ReportQuest(QuestKind.BoostersUsed);
            }
        }

        /// <summary>A campaign win: quests, the jar, the season, the sprint and the starter offer. Saved by the caller.</summary>
        public void OnWin(int stars)
        {
            ReportQuest(QuestKind.Wins);
            if (stars >= ProgressService.MaxStars)
            {
                ReportQuest(QuestKind.ThreeStarWins);
            }

            Profile.Jar.OnWin();
            LastSeasonPoints = SeasonPass.PointsForWin(stars, ProgressService.MaxStars);
            _season.AddPoints(LastSeasonPoints);
            int milestone = Profile.Sprint.OnWin(Profile.Wallet, Profile.Boosters);
            if (milestone >= 0)
            {
                Reward reward = SandSprint.Rewards[milestone];
                _context.Analytics.Log(AnalyticsEvents.SprintMilestone, ("wins", SandSprint.Milestones[milestone]),
                    ("reward", reward.ToString()));
                _context.Ui.Toast.Show($"Sand Sprint: {SandSprint.Milestones[milestone]} wins! {reward}");
            }

            if (Profile.Starter.OnLevelWon(_context.State.Level + 1))
            {
                _offerPending = true;
            }
        }

        /// <summary>A campaign loss that cost a life ends the sprint run.</summary>
        public void OnLoss()
        {
            if (Profile.Sprint.Wins > 0)
            {
                _context.Analytics.Log(AnalyticsEvents.SprintReset, ("wins", Profile.Sprint.Wins));
            }

            Profile.Sprint.OnLoss();
        }
    }
}
