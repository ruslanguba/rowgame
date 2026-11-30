using System.Collections.Generic;
using Hourglass.Core.Board;

namespace Hourglass.Core.Solver
{
    /// <summary>Outcome of a solver run.</summary>
    public sealed class SolveResult
    {
        public bool IsSolvable { get; }

        /// <summary>Minimum number of moves (pours + flips) to solve; -1 when unsolvable or the budget ran out.</summary>
        public int MinMoves { get; }

        public IReadOnlyList<Move> Moves { get; }

        public int ExpandedNodes { get; }

        /// <summary>True when the search stopped at the node budget, so "unsolvable" is not proven.</summary>
        public bool HitNodeLimit { get; }

        public SolveResult(bool isSolvable, int minMoves, IReadOnlyList<Move> moves, int expandedNodes, bool hitNodeLimit)
        {
            IsSolvable = isSolvable;
            MinMoves = minMoves;
            Moves = moves;
            ExpandedNodes = expandedNodes;
            HitNodeLimit = hitNodeLimit;
        }
    }
}
