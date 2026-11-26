using System;
using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Levels;

namespace Hourglass.Core.Session
{
    /// <summary>Where a level attempt stands.</summary>
    public enum SessionState
    {
        Playing = 0,
        Won = 1,
        OutOfMoves = 2,
        Stuck = 3
    }

    /// <summary>What a successful move did, for views and analytics.</summary>
    public readonly struct MoveOutcome
    {
        public Move Move { get; }

        /// <summary>Units poured (0 for a flip).</summary>
        public int Amount { get; }

        /// <summary>Colour poured (0 for a flip).</summary>
        public int Color { get; }

        public MoveOutcome(Move move, int amount, int color)
        {
            Move = move;
            Amount = amount;
            Color = color;
        }
    }

    /// <summary>
    /// One attempt at a level: the board plus move and flip budgets, win/fail rules and an undo history.
    /// Boosters and continues act through the public methods; views listen to the events.
    /// </summary>
    public sealed class GameSession
    {
        private readonly Stack<Snapshot> _history = new Stack<Snapshot>();

        public SandBoard Board { get; private set; }
        public int MovesLeft { get; private set; }
        public int FlipsLeft { get; private set; }
        public int MovesUsed { get; private set; }
        public SessionState State { get; private set; }
        public LevelSpec Level { get; }

        public bool CanUndo => _history.Count > 0;
        public bool IsOver => State != SessionState.Playing;

        /// <summary>Raised after a legal move was applied.</summary>
        public event Action<MoveOutcome> MoveApplied;

        /// <summary>Raised when <see cref="State"/> changes.</summary>
        public event Action<SessionState> StateChanged;

        /// <summary>Raised when the board changed outside a normal move (undo, extra glass); views redraw fully.</summary>
        public event Action BoardReset;

        public GameSession(LevelSpec level)
        {
            Level = level ?? throw new ArgumentNullException(nameof(level));
            Board = level.CreateBoard();
            MovesLeft = level.MoveLimit;
            FlipsLeft = level.Flips;
            State = SessionState.Playing;
        }

        public bool CanApply(Move move)
        {
            if (State != SessionState.Playing)
            {
                return false;
            }

            if (move.Kind == MoveKind.Flip && FlipsLeft <= 0)
            {
                return false;
            }

            return Board.CanApply(move);
        }

        public bool TryApply(Move move)
        {
            if (!CanApply(move))
            {
                return false;
            }

            _history.Push(new Snapshot(Board.Clone(), MovesLeft, FlipsLeft, MovesUsed));
            int color = move.Kind == MoveKind.Pour ? Board.TopColor(move.From) : SandBoard.NoColor;
            int amount = move.Kind == MoveKind.Pour ? Board.Pour(move.From, move.To) : 0;
            if (move.Kind == MoveKind.Flip)
            {
                Board.Flip(move.From);
                FlipsLeft--;
            }

            MovesLeft--;
            MovesUsed++;
            MoveApplied?.Invoke(new MoveOutcome(move, amount, color));
            SetState(Evaluate());
            return true;
        }

        /// <summary>Reverts the last move, refunding its move and flip. Works after a loss too.</summary>
        public bool Undo()
        {
            if (_history.Count == 0 || State == SessionState.Won)
            {
                return false;
            }

            Snapshot snapshot = _history.Pop();
            Board = snapshot.Board;
            MovesLeft = snapshot.MovesLeft;
            FlipsLeft = snapshot.FlipsLeft;
            MovesUsed = snapshot.MovesUsed;
            BoardReset?.Invoke();
            SetState(SessionState.Playing);
            return true;
        }

        /// <summary>
        /// Continue offer: extra moves after running out. Paid moves survive Undo: they are added to every
        /// snapshot in the history too.
        /// </summary>
        public void AddMoves(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            MovesLeft += amount;
            RewriteHistory(s => new Snapshot(s.Board, s.MovesLeft + amount, s.FlipsLeft, s.MovesUsed));
            if (State == SessionState.OutOfMoves)
            {
                SetState(Evaluate());
            }
        }

        /// <summary>
        /// Extra Glass booster: appends one empty glass. The glass survives Undo: every snapshot in the history
        /// gets the same empty glass appended.
        /// </summary>
        public void AddEmptyGlass()
        {
            Board.AddEmptyGlass();
            foreach (Snapshot snapshot in _history)
            {
                snapshot.Board.AddEmptyGlass();
            }

            BoardReset?.Invoke();
            if (State == SessionState.Stuck)
            {
                SetState(Evaluate());
            }
        }

        public bool HasLegalMove() => Board.LegalMoves(FlipsLeft > 0).Count > 0;

        private void RewriteHistory(Func<Snapshot, Snapshot> change)
        {
            Snapshot[] oldestFirst = _history.ToArray();
            Array.Reverse(oldestFirst);
            _history.Clear();
            foreach (Snapshot snapshot in oldestFirst)
            {
                _history.Push(change(snapshot));
            }
        }

        private SessionState Evaluate()
        {
            if (Board.IsSolved())
            {
                return SessionState.Won;
            }

            if (MovesLeft <= 0)
            {
                return SessionState.OutOfMoves;
            }

            return HasLegalMove() ? SessionState.Playing : SessionState.Stuck;
        }

        private void SetState(SessionState state)
        {
            if (state == State)
            {
                return;
            }

            State = state;
            StateChanged?.Invoke(state);
        }

        private readonly struct Snapshot
        {
            public SandBoard Board { get; }
            public int MovesLeft { get; }
            public int FlipsLeft { get; }
            public int MovesUsed { get; }

            public Snapshot(SandBoard board, int movesLeft, int flipsLeft, int movesUsed)
            {
                Board = board;
                MovesLeft = movesLeft;
                FlipsLeft = flipsLeft;
                MovesUsed = movesUsed;
            }
        }
    }
}
