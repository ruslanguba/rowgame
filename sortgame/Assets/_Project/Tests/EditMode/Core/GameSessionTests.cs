using Hourglass.Core.Board;
using Hourglass.Core.Levels;
using Hourglass.Core.Session;
using NUnit.Framework;

namespace Hourglass.Tests.Core
{
    public sealed class GameSessionTests
    {
        private static GameSession Session(string layout, int capacity = 2, int flips = 0, int moveLimit = 10) =>
            new GameSession(LevelCodec.Decode(capacity, layout, flips, moveLimit, 0));

        [Test]
        public void TryApply_SolvingMove_SetsStateWon()
        {
            GameSession session = Session("1|1");
            SessionState? raised = null;
            session.StateChanged += s => raised = s;

            bool applied = session.TryApply(Move.Pour(0, 1));

            Assert.That(applied, Is.True);
            Assert.That(session.State, Is.EqualTo(SessionState.Won));
            Assert.That(raised, Is.EqualTo(SessionState.Won));
        }

        [Test]
        public void TryApply_LastMoveWithoutWin_SetsOutOfMoves()
        {
            GameSession session = Session("12|21||", capacity: 2, moveLimit: 1);

            session.TryApply(Move.Pour(0, 2));

            Assert.That(session.State, Is.EqualTo(SessionState.OutOfMoves));
            Assert.That(session.MovesLeft, Is.Zero);
        }

        [Test]
        public void TryApply_IllegalMove_ChangesNothing()
        {
            GameSession session = Session("12|21||");

            bool applied = session.TryApply(Move.Pour(0, 1));

            Assert.That(applied, Is.False);
            Assert.That(session.MovesUsed, Is.Zero);
            Assert.That(session.CanUndo, Is.False);
        }

        [Test]
        public void TryApply_Flip_ConsumesFlipAndMove()
        {
            GameSession session = Session("12||", flips: 1);

            bool applied = session.TryApply(Move.Flip(0));

            Assert.That(applied, Is.True);
            Assert.That(session.FlipsLeft, Is.Zero);
            Assert.That(session.MovesLeft, Is.EqualTo(9));
            Assert.That(session.CanApply(Move.Flip(0)), Is.False, "No flips left.");
        }

        [Test]
        public void Undo_AfterOutOfMoves_RestoresMoveAndState()
        {
            GameSession session = Session("12|21||", moveLimit: 1);
            session.TryApply(Move.Pour(0, 2));

            bool undone = session.Undo();

            Assert.That(undone, Is.True);
            Assert.That(session.State, Is.EqualTo(SessionState.Playing));
            Assert.That(session.MovesLeft, Is.EqualTo(1));
            Assert.That(session.Board.GetColors(0), Is.EqualTo(new[] { 1, 2 }));
        }

        [Test]
        public void AddMoves_WhenOutOfMoves_ResumesPlay()
        {
            GameSession session = Session("12|21||", moveLimit: 1);
            session.TryApply(Move.Pour(0, 2));

            session.AddMoves(5);

            Assert.That(session.State, Is.EqualTo(SessionState.Playing));
            Assert.That(session.MovesLeft, Is.EqualTo(5));
        }

        [Test]
        public void Undo_AfterExtraGlass_KeepsThePaidGlass()
        {
            GameSession session = Session("12|21||");
            session.TryApply(Move.Pour(0, 2));
            session.AddEmptyGlass();
            session.TryApply(Move.Pour(1, 3));

            session.Undo();
            session.Undo();

            Assert.That(session.Board.GlassCount, Is.EqualTo(5), "The extra glass was paid for; Undo must not remove it.");
            Assert.That(session.Board.IsEmpty(4), Is.True);
        }

        [Test]
        public void Undo_AfterContinue_KeepsBonusMoves()
        {
            GameSession session = Session("12|21||", moveLimit: 1);
            session.TryApply(Move.Pour(0, 2));
            session.AddMoves(5);
            session.TryApply(Move.Pour(1, 3));

            session.Undo();
            session.Undo();

            Assert.That(session.MovesLeft, Is.EqualTo(6), "1 original + 5 bought, all refunded by the undos.");
        }

        [Test]
        public void AddEmptyGlass_AddsAGlassAndRaisesReset()
        {
            GameSession session = Session("12|21");
            bool reset = false;
            session.BoardReset += () => reset = true;

            session.AddEmptyGlass();

            Assert.That(session.Board.GlassCount, Is.EqualTo(3));
            Assert.That(reset, Is.True);
        }
    }
}
