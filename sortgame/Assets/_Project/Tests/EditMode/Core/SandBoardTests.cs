using Hourglass.Core.Board;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    public sealed class SandBoardTests
    {
        private static SandBoard Board(int capacity, params int[][] glasses)
        {
            var board = new SandBoard(capacity);
            foreach (int[] glass in glasses)
            {
                board.AddGlass(glass);
            }

            return board;
        }

        [Test]
        public void Pour_IntoEmptyGlass_MovesWholeTopRun()
        {
            SandBoard board = Board(4, new[] { 1, 2, 2 }, new int[0]);

            int moved = board.Pour(0, 1);

            Assert.That(moved, Is.EqualTo(2));
            Assert.That(board.GetColors(0), Is.EqualTo(new[] { 1 }));
            Assert.That(board.GetColors(1), Is.EqualTo(new[] { 2, 2 }));
        }

        [Test]
        public void Pour_OntoDifferentColor_IsRejected()
        {
            SandBoard board = Board(4, new[] { 1, 2 }, new[] { 1 });

            int moved = board.Pour(0, 1);

            Assert.That(moved, Is.Zero);
            Assert.That(board.CanPour(0, 1), Is.False);
        }

        [Test]
        public void Pour_IntoPartlyFullGlass_IsLimitedByFreeSpace()
        {
            SandBoard board = Board(4, new[] { 2, 2, 2 }, new[] { 1, 1, 2 });

            int moved = board.Pour(0, 1);

            Assert.That(moved, Is.EqualTo(1));
            Assert.That(board.GetColors(0), Is.EqualTo(new[] { 2, 2 }));
            Assert.That(board.GetColors(1), Is.EqualTo(new[] { 1, 1, 2, 2 }));
        }

        [Test]
        public void Pour_FromCompleteGlass_IsRejected()
        {
            SandBoard board = Board(2, new[] { 1, 1 }, new int[0]);

            Assert.That(board.CanPour(0, 1), Is.False);
            Assert.That(board.LegalMoves(true), Is.Empty);
        }

        [Test]
        public void Pour_IntoFullGlass_IsRejected()
        {
            SandBoard board = Board(2, new[] { 1 }, new[] { 1, 1 });

            Assert.That(board.CanPour(0, 1), Is.False);
        }

        [Test]
        public void Flip_ReversesLayerOrder()
        {
            SandBoard board = Board(4, new[] { 1, 2, 3 });

            bool flipped = board.Flip(0);

            Assert.That(flipped, Is.True);
            Assert.That(board.GetColors(0), Is.EqualTo(new[] { 3, 2, 1 }));
            Assert.That(board.TopColor(0), Is.EqualTo(1));
        }

        [Test]
        public void Flip_OfPalindromeGlass_IsNotALegalMove()
        {
            SandBoard board = Board(4, new[] { 1, 2, 1 });

            Assert.That(board.CanFlip(0), Is.False);
        }

        [Test]
        public void Flip_OfLockedGlass_IsRejected()
        {
            var board = new SandBoard(4);
            board.AddGlass(new[] { 1, 2 }, flippable: false);

            Assert.That(board.Flip(0), Is.False);
            Assert.That(board.GetColors(0), Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void IsSolved_WhenEveryGlassIsEmptyOrComplete_IsTrue()
        {
            SandBoard board = Board(2, new[] { 1, 1 }, new int[0], new[] { 2, 2 });

            Assert.That(board.IsSolved(), Is.True);
        }

        [Test]
        public void IsSolved_WithUniformButNotFullGlass_IsFalse()
        {
            SandBoard board = Board(2, new[] { 1 }, new[] { 1 });

            Assert.That(board.IsSolved(), Is.False);
        }

        [Test]
        public void Clone_IsIndependentOfOriginal()
        {
            SandBoard board = Board(4, new[] { 1, 2 }, new int[0]);

            SandBoard copy = board.Clone();
            copy.Pour(0, 1);

            Assert.That(board.GetColors(0), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(copy.GetColors(0), Is.EqualTo(new[] { 1 }));
        }
    }
}
