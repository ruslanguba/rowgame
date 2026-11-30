using System;
using System.Collections.Generic;
using System.Diagnostics;
using Hourglass.Core.Board;
using Hourglass.Core.Solver;

namespace Hourglass.Gameplay.Board
{
    /// <summary>
    /// The next move of a shortest solution for the Hint booster (D19, D28). On the level's stored solution path it
    /// is a lookup. Off the path it is a search spread over frames (a few milliseconds each), because one search can
    /// take over a second and WebGL has only the main thread: the game keeps animating, and the player can move,
    /// which cancels the search.
    /// </summary>
    public sealed class HintFinder
    {
        /// <summary>Enough for mid-game states of every shipped level; above it the hint reports "too complex".</summary>
        public const int NodeBudget = 150_000;

        private const double SliceSeconds = 0.008; // of a 16.7 ms frame at 60 fps; the rest stays for the game
        private const int ExpansionsPerCheck = 64; // small enough that a slice overshoots its time by well under a millisecond

        private readonly Dictionary<string, Move> _path = new Dictionary<string, Move>();
        private readonly Stopwatch _clock = new Stopwatch();
        private readonly int _nodeBudget;
        private SolverRun _run;

        /// <param name="nodeBudget">States one search may visit before it reports TooComplex.</param>
        public HintFinder(int nodeBudget = NodeBudget)
        {
            _nodeBudget = nodeBudget;
        }

        public bool IsSearching => _run != null;

        /// <summary>Raised when a search ends: Shown (with the move), NoSolution, TooComplex or Cancelled.</summary>
        public event Action<HintResult, Move> Finished;

        /// <summary>
        /// Remembers the states along the level's stored shortest solution, each with its next move. Null clears it.
        /// </summary>
        public void SetSolution(SandBoard start, int flips, IReadOnlyList<Move> solution)
        {
            _path.Clear();
            if (start == null || solution == null)
            {
                return;
            }

            SandBoard board = start.Clone();
            foreach (Move move in solution)
            {
                if (!board.CanApply(move))
                {
                    _path.Clear(); // a stale solution must never give a wrong hint
                    return;
                }

                _path[StateKey(board, flips)] = move;
                board.Apply(move);
                flips -= move.Kind == MoveKind.Flip ? 1 : 0;
            }
        }

        /// <summary>Shown with the move at once, or Searching: the answer comes through <see cref="Finished"/>.</summary>
        public HintResult Request(SandBoard board, int flips, out Move move)
        {
            if (_path.TryGetValue(StateKey(board, flips), out move))
            {
                return HintResult.Shown;
            }

            if (_run == null)
            {
                _run = new SandSolver(_nodeBudget).Start(board, flips); // reads the board now; later moves cancel it
            }

            return HintResult.Searching;
        }

        /// <summary>Advances a running search for one frame's slice of time.</summary>
        public void Tick()
        {
            if (_run == null)
            {
                return;
            }

            _clock.Restart();
            while (!_run.Step(ExpansionsPerCheck))
            {
                if (_clock.Elapsed.TotalSeconds >= SliceSeconds)
                {
                    return;
                }
            }

            SolveResult result = _run.Result;
            _run = null;
            if (!result.IsSolvable || result.Moves.Count == 0)
            {
                Finished?.Invoke(result.HitNodeLimit ? HintResult.TooComplex : HintResult.NoSolution, default);
                return;
            }

            Finished?.Invoke(HintResult.Shown, result.Moves[0]);
        }

        /// <summary>The board changed or the level ended: a running search would answer for a board that is gone.</summary>
        public void Cancel()
        {
            if (_run == null)
            {
                return;
            }

            _run = null;
            Finished?.Invoke(HintResult.Cancelled, default);
        }

        private static string StateKey(SandBoard board, int flipsLeft)
        {
            var key = new System.Text.StringBuilder(board.GlassCount * 9 + 2);
            key.Append(flipsLeft).Append(':');
            for (int g = 0; g < board.GlassCount; g++)
            {
                key.Append(board.EncodeGlass(g).ToString("X8"));
            }

            return key.ToString();
        }
    }
}
