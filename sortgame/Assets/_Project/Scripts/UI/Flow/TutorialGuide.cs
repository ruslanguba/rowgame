using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
using Hourglass.Core.Solver;
using Hourglass.Gameplay.Board;
using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// Tutorial levels point at the solver's next move instead of scripted steps, so they stay correct for any
    /// layout: hand on the source glass, then on the target (or the flip button). The level after them gets one tip.
    /// </summary>
    internal sealed class TutorialGuide
    {
        /// <summary>Levels 1 and 2 are taught with the hand; they chain into each other without the hub.</summary>
        public const int TutorialLevels = 2;

        private const int SolverNodes = 20_000;

        private readonly FlowContext _context;
        private readonly BoardRig _board;

        public TutorialGuide(FlowContext context, BoardRig board)
        {
            _context = context;
            _board = board;
        }

        public void Update()
        {
            PlayState state = _context.State;
            TutorialView tutorial = _context.Ui.Tutorial;
            GameSession session = state.Session;
            if (session == null || state.InSideMode || state.Level > TutorialLevels || session.IsOver)
            {
                tutorial.Hide();
                return;
            }

            if (state.Level == TutorialLevels)
            {
                if (session.MovesUsed == 0)
                {
                    tutorial.ShowHintOnly($"Only {session.MovesLeft} moves. Plan ahead!");
                }
                else
                {
                    tutorial.Hide();
                }

                return;
            }

            SolveResult result = new SandSolver(SolverNodes).Solve(session.Board, session.FlipsLeft);
            if (!result.IsSolvable || result.Moves.Count == 0)
            {
                tutorial.Hide();
                return;
            }

            PointAt(result.Moves[0], session);
        }

        private void PointAt(Move next, GameSession session)
        {
            TutorialView tutorial = _context.Ui.Tutorial;
            IReadOnlyList<GlassView> glasses = _board.View.Glasses;
            bool sourceSelected = _board.Presenter.Selected == next.From;
            if (next.Kind == MoveKind.Flip)
            {
                if (sourceSelected)
                {
                    tutorial.Show("Flip it: tap the button or swipe the glass", BoardView.FlipButtonPosition(glasses[next.From]), _board.Camera);
                }
                else
                {
                    tutorial.Show("Tap this glass", glasses[next.From].transform.position, _board.Camera);
                }

                return;
            }

            if (sourceSelected)
            {
                string tip = session.Board.IsEmpty(next.To) ? "Pour into the empty glass" : "Pour onto the same colour";
                tutorial.Show(tip, glasses[next.To].transform.position, _board.Camera);
            }
            else
            {
                string tip = session.MovesUsed == 0 ? "Tap a glass to pick it up" : "Keep sorting the sand";
                tutorial.Show(tip, glasses[next.From].transform.position, _board.Camera);
            }
        }
    }
}
