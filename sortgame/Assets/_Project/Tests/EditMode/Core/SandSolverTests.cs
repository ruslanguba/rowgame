using Hourglass.Core.Board;
using Hourglass.Core.Levels;
using Hourglass.Core.Solver;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    public sealed class SandSolverTests
    {
        [Test]
        public void Solve_AlreadySolvedBoard_ReturnsZeroMoves()
        {
            SandBoard board = LevelCodec.Decode(2, "11|22|", 0, 0, 0).CreateBoard();

            SolveResult result = new SandSolver().Solve(board, 0);

            Assert.That(result.IsSolvable, Is.True);
            Assert.That(result.MinMoves, Is.Zero);
        }

        [Test]
        public void Solve_OnePourPuzzle_FindsOneMove()
        {
            SandBoard board = LevelCodec.Decode(2, "1|1", 0, 0, 0).CreateBoard();

            SolveResult result = new SandSolver().Solve(board, 0);

            Assert.That(result.MinMoves, Is.EqualTo(1));
            Assert.That(result.Moves[0].Kind, Is.EqualTo(MoveKind.Pour));
        }

        [Test]
        public void Solve_FlipRequiredLevel_PathContainsAFlipAndReplays()
        {
            var parameters = new GeneratorParams { Colors = 3, EmptyGlasses = 1, Capacity = 3, Flips = 1, RequireFlip = true };
            LevelSpec level = new LevelGenerator().TryGenerate(parameters, seed: 7, out _);
            Assert.That(level, Is.Not.Null, "Seed 7 is pinned because it yields a flip-required layout.");
            SandBoard board = level.CreateBoard();

            SolveResult withFlip = new SandSolver().Solve(board, 1);
            SolveResult withoutFlip = new SandSolver().Solve(board, 0);
            foreach (Move move in withFlip.Moves)
            {
                board.Apply(move);
            }

            Assert.That(withFlip.Moves, Has.Some.Matches<Move>(m => m.Kind == MoveKind.Flip));
            Assert.That(!withoutFlip.IsSolvable || withoutFlip.MinMoves >= withFlip.MinMoves + 2, Is.True);
            Assert.That(board.IsSolved(), Is.True);
        }

        [Test]
        public void Solve_PathReplay_SolvesTheBoard()
        {
            SandBoard board = LevelCodec.Decode(4, "1212|2121||", 0, 0, 0).CreateBoard();

            SolveResult result = new SandSolver().Solve(board, 0);
            foreach (Move move in result.Moves)
            {
                Assert.That(board.Apply(move), Is.True, $"Move {move} must be legal when replayed.");
            }

            Assert.That(board.IsSolved(), Is.True);
            Assert.That(result.MinMoves, Is.EqualTo(result.Moves.Count));
        }

        [Test]
        public void Solve_UnsolvableBoard_ReportsUnsolvableWithoutHittingLimit()
        {
            SandBoard board = LevelCodec.Decode(2, "12|21", 0, 0, 0).CreateBoard();

            SolveResult result = new SandSolver().Solve(board, 0);

            Assert.That(result.IsSolvable, Is.False);
            Assert.That(result.HitNodeLimit, Is.False);
        }

        [Test]
        public void Solve_TinyNodeBudget_ReportsLimitInsteadOfUnsolvable()
        {
            SandBoard board = LevelCodec.Decode(4, "1234|2341|3412|4123||", 0, 0, 0).CreateBoard();

            SolveResult result = new SandSolver(maxNodes: 5).Solve(board, 0);

            Assert.That(result.IsSolvable, Is.False);
            Assert.That(result.HitNodeLimit, Is.True);
        }
    }
}
