using Hourglass.Core.Board;
using Hourglass.Core.Levels;
using Hourglass.Core.Solver;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    public sealed class SolverRunTests
    {
        [TestCase(1)]
        [TestCase(7)]
        [TestCase(500)]
        public void Step_InSlices_FindsTheSameSolutionAsOneCall(int slice)
        {
            var parameters = new GeneratorParams { Colors = 4, EmptyGlasses = 2, Capacity = 4, Flips = 1, Slack = 3 };
            LevelSpec level = new LevelGenerator().TryGenerate(parameters, 3, out _);
            SolveResult whole = new SandSolver().Solve(level.CreateBoard(), level.Flips);

            SolverRun run = new SandSolver().Start(level.CreateBoard(), level.Flips);
            int steps = 0;
            while (!run.Step(slice))
            {
                steps++;
            }

            Assert.That(run.Result.MinMoves, Is.EqualTo(whole.MinMoves));
            Assert.That(run.Result.ExpandedNodes, Is.EqualTo(whole.ExpandedNodes));
            Assert.That(run.Result.Moves, Is.EqualTo(whole.Moves));
            Assert.That(steps, Is.GreaterThanOrEqualTo((whole.ExpandedNodes - 1) / slice), "the run really was spread over steps");
        }

        [Test]
        public void Start_SolvedBoard_IsDoneAtOnce()
        {
            SandBoard board = LevelCodec.Decode(2, "11|22|", 0, 0, 0).CreateBoard();

            SolverRun run = new SandSolver().Start(board, 0);

            Assert.That(run.IsDone, Is.True);
            Assert.That(run.Result.MinMoves, Is.Zero);
        }

        [Test]
        public void Step_BeforeTheEnd_HasNoResult()
        {
            var parameters = new GeneratorParams { Colors = 4, EmptyGlasses = 2, Capacity = 4, Slack = 3 };
            LevelSpec level = new LevelGenerator().TryGenerate(parameters, 3, out _);

            SolverRun run = new SandSolver().Start(level.CreateBoard(), level.Flips);
            bool done = run.Step(1);

            Assert.That(done, Is.False);
            Assert.That(run.IsDone, Is.False);
            Assert.That(run.Result, Is.Null);
        }

        [Test]
        public void Step_NodeBudgetReached_ReportsTheLimit()
        {
            var parameters = new GeneratorParams { Colors = 4, EmptyGlasses = 2, Capacity = 4, Slack = 3 };
            LevelSpec level = new LevelGenerator().TryGenerate(parameters, 3, out _);

            SolverRun run = new SandSolver(maxNodes: 5).Start(level.CreateBoard(), level.Flips);
            while (!run.Step(1))
            {
            }

            Assert.That(run.Result.IsSolvable, Is.False);
            Assert.That(run.Result.HitNodeLimit, Is.True);
        }
    }
}
