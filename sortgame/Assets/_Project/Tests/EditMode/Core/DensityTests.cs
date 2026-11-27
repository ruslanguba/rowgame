using Hourglass.Core.Board;
using Hourglass.Core.Solver;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    /// <summary>The density rules of ai/specs/08-density.md: ids 1-10 sand, 11-12 oil, 13-14 water.</summary>
    public sealed class DensityTests
    {
        private const int Red = 1;
        private const int Blue = 2;
        private const int Oil = 11;
        private const int Oil2 = 12;
        private const int Water = 13;
        private const int Water2 = 14;

        private static SandBoard Board(params int[][] glasses)
        {
            var board = new SandBoard(4);
            foreach (int[] glass in glasses)
            {
                board.AddGlass(glass);
            }

            return board;
        }

        [Test]
        public void Settle_PutsSandFirstThenHeavyThenLightLiquids_Stably()
        {
            var cells = new byte[] { Oil, Red, Water, Blue, Oil2, Water2 };

            Materials.Settle(cells, cells.Length);

            Assert.That(cells, Is.EqualTo(new byte[] { Red, Blue, Water, Water2, Oil, Oil2 }));
        }

        [Test]
        public void AddGlass_SettlesItsContent()
        {
            SandBoard board = Board(new[] { Oil, Red });

            Assert.That(board.GetColors(0), Is.EqualTo(new[] { Red, Oil }));
        }

        [Test]
        public void Water_SlidesUnderOil_ToJoinWater()
        {
            SandBoard board = Board(new[] { Water, Oil }, new[] { Water });

            Assert.That(board.CanPour(1, 0), Is.True);
            board.Pour(1, 0);

            Assert.That(board.GetColors(0), Is.EqualTo(new[] { Water, Water, Oil }));
        }

        [Test]
        public void Water_CannotSlideUnderOil_OntoAnotherColour()
        {
            SandBoard board = Board(new[] { Red, Oil }, new[] { Water });

            Assert.That(board.CanPour(1, 0), Is.False);
        }

        [Test]
        public void Water_SlidesUnderOil_OntoAnEmptyFloor()
        {
            SandBoard board = Board(new[] { Oil }, new[] { Water });

            board.Pour(1, 0);

            Assert.That(board.GetColors(0), Is.EqualTo(new[] { Water, Oil }));
        }

        [Test]
        public void Sand_SinksThroughLiquid_ToSandOfItsColour()
        {
            SandBoard board = Board(new[] { Red, Water }, new[] { Red });

            board.Pour(1, 0);

            Assert.That(board.GetColors(0), Is.EqualTo(new[] { Red, Red, Water }));
        }

        [Test]
        public void Oil_OnWater_IsClassic_LandsOnTop()
        {
            SandBoard board = Board(new[] { Water }, new[] { Oil });

            Assert.That(board.CanPour(1, 0), Is.False, "oil lands on water of another colour");
            SandBoard same = Board(new[] { Water, Oil }, new[] { Oil });
            Assert.That(same.CanPour(1, 0), Is.True);
        }

        [Test]
        public void Flip_ReversesSand_AndLiquidsFloatBack()
        {
            SandBoard board = Board(new[] { Red, Blue, Water, Oil });

            Assert.That(board.Flip(0), Is.True);

            Assert.That(board.GetColors(0), Is.EqualTo(new[] { Blue, Red, Water, Oil }));
        }

        [Test]
        public void Flip_OfOnlyLiquids_IsNotAMove()
        {
            SandBoard board = Board(new[] { Water, Oil });

            Assert.That(board.CanFlip(0), Is.False, "the liquids would settle back exactly as they were");
        }

        [Test]
        public void SandOnly_Rules_AreUnchanged()
        {
            SandBoard board = Board(new[] { Red, Blue }, new[] { Red });

            Assert.That(board.CanPour(1, 0), Is.False, "a pour still has to land on its own colour");
            Assert.That(board.CanPour(0, 1), Is.False);
        }

        [Test]
        public void Solver_PathOnALiquidBoard_ReplaysOnTheBoard()
        {
            // The solver keeps its own packed copy of the rules; its path must be legal move by move on SandBoard.
            SandBoard board = Board(new[] { Water, Red, Oil, Red }, new[] { Red, Water2, Oil, Water2 }, new[] { Water, Oil, Red },
                new[] { Water2, Oil, Water, Water2 }, new[] { Water }, new int[0]);

            SolveResult withSlide = new SandSolver().Solve(board.Clone(), 1);

            Assert.That(withSlide.IsSolvable, Is.True);
            foreach (Move move in withSlide.Moves)
            {
                Assert.That(board.CanApply(move), Is.True, $"illegal move {move.Kind} {move.From}->{move.To}");
                board.Apply(move);
            }

            Assert.That(board.IsSolved(), Is.True);
        }
    }
}
