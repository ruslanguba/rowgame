using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Levels;
using Hourglass.Core.Solver;
using Hourglass.Gameplay.Board;
using NUnit.Framework;

namespace Hourglass.Tests.Gameplay
{
    public sealed class HintFinderTests
    {
        private HintFinder _finder;
        private List<(HintResult result, Move move)> _finished;
        private SandBoard _start;
        private int _flips;
        private IReadOnlyList<Move> _solution;

        [SetUp]
        public void SetUp()
        {
            _finder = new HintFinder();
            _finished = new List<(HintResult, Move)>();
            _finder.Finished += (result, move) => _finished.Add((result, move));
            var parameters = new GeneratorParams { Colors = 4, EmptyGlasses = 2, Capacity = 4, Slack = 3 };
            LevelSpec level = new LevelGenerator().TryGenerate(parameters, 3, out _);
            _start = level.CreateBoard();
            _flips = level.Flips;
            _solution = new SandSolver().Solve(_start, _flips).Moves;
        }

        [Test]
        public void Request_OnTheStoredPath_ShowsTheNextMoveAtOnce()
        {
            _finder.SetSolution(_start, _flips, _solution);

            HintResult result = _finder.Request(_start, _flips, out Move move);

            Assert.That(result, Is.EqualTo(HintResult.Shown));
            Assert.That(move, Is.EqualTo(_solution[0]));
            Assert.That(_finder.IsSearching, Is.False);
            Assert.That(_finished, Is.Empty);
        }

        [Test]
        public void Request_OffThePath_SearchesThenFinishesOnceWithALegalMove()
        {
            _finder.SetSolution(_start, _flips, _solution);
            SandBoard board = OffPath();

            HintResult result = _finder.Request(board, _flips, out _);
            RunToEnd();

            Assert.That(result, Is.EqualTo(HintResult.Searching));
            Assert.That(_finished.Count, Is.EqualTo(1));
            Assert.That(_finished[0].result, Is.EqualTo(HintResult.Shown));
            Assert.That(board.CanApply(_finished[0].move), Is.True);
        }

        [Test]
        public void SetSolution_ThatDoesNotFitTheBoard_NeverAnswersFromThePath()
        {
            _finder.SetSolution(_start, _flips, new[] { Move.Pour(0, 0) });

            HintResult result = _finder.Request(_start, _flips, out _);

            Assert.That(result, Is.EqualTo(HintResult.Searching));
        }

        [Test]
        public void Request_WhileSearching_KeepsTheFirstSearch()
        {
            SandBoard solved = LevelCodec.Decode(2, "11|22|", 0, 0, 0).CreateBoard();

            _finder.Request(OffPath(), _flips, out _);
            HintResult second = _finder.Request(solved, 0, out _);
            RunToEnd();

            Assert.That(second, Is.EqualTo(HintResult.Searching));
            Assert.That(_finished.Count, Is.EqualTo(1));
            Assert.That(_finished[0].result, Is.EqualTo(HintResult.Shown), "a restart on the solved board would report no move");
        }

        [Test]
        public void Cancel_WhileSearching_ReportsCancelledOnce_AndTickAfterwardsReportsNothing()
        {
            _finder.Request(OffPath(), _flips, out _);

            _finder.Cancel();
            _finder.Cancel();
            _finder.Tick();

            Assert.That(_finder.IsSearching, Is.False);
            Assert.That(_finished.Count, Is.EqualTo(1));
            Assert.That(_finished[0].result, Is.EqualTo(HintResult.Cancelled));
        }

        [Test]
        public void Cancel_WhenIdle_ReportsNothing()
        {
            _finder.Cancel();

            Assert.That(_finished, Is.Empty);
        }

        [Test]
        public void Request_OnADeadEnd_ReportsNoSolution()
        {
            SandBoard deadEnd = LevelCodec.Decode(2, "12|21", 0, 0, 0).CreateBoard();

            _finder.Request(deadEnd, 0, out _);
            RunToEnd();

            Assert.That(_finished.Count, Is.EqualTo(1));
            Assert.That(_finished[0].result, Is.EqualTo(HintResult.NoSolution));
        }

        [Test]
        public void Request_BeyondTheNodeBudget_ReportsTooComplex()
        {
            var finder = new HintFinder(nodeBudget: 5);
            HintResult outcome = HintResult.Searching;
            finder.Finished += (result, move) => outcome = result;

            finder.Request(OffPath(), _flips, out _);
            for (int i = 0; i < 1000 && finder.IsSearching; i++)
            {
                finder.Tick();
            }

            Assert.That(outcome, Is.EqualTo(HintResult.TooComplex));
        }

        /// <summary>The start board after one legal move that is not the solution's first, so the path has no answer.</summary>
        private SandBoard OffPath()
        {
            SandBoard board = _start.Clone();
            foreach (Move move in board.LegalMoves(false))
            {
                if (!move.Equals(_solution[0]))
                {
                    board.Apply(move);
                    return board;
                }
            }

            Assert.Fail("the generated level has only one legal first move");
            return null;
        }

        /// <summary>Ticks until the search ends, however long each slice takes on this machine.</summary>
        private void RunToEnd()
        {
            for (int i = 0; i < 100_000 && _finder.IsSearching; i++)
            {
                _finder.Tick();
            }

            Assert.That(_finder.IsSearching, Is.False, "the search did not end");
        }
    }
}
