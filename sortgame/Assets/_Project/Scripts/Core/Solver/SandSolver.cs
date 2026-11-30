using System;
using Hourglass.Core.Board;

namespace Hourglass.Core.Solver
{
    /// <summary>
    /// Shortest solutions by breadth-first search over packed board states (<see cref="SolverRun"/>), within a node
    /// budget. <see cref="Solve"/> runs to the end in one call (editor tools, tests); <see cref="Start"/> returns a run
    /// the caller advances over frames (in-game hints, D28).
    /// </summary>
    public sealed class SandSolver
    {
        public const int DefaultMaxNodes = 400_000;

        private readonly int _maxNodes;
        private readonly bool _slideUnder;

        /// <param name="allowSlideUnder">
        /// False = classic rules: a pour must land on top of a matching colour, liquids never slide under lighter
        /// ones. The generator solves both ways to find levels that need the slide-under move.
        /// </param>
        public SandSolver(int maxNodes = DefaultMaxNodes, bool allowSlideUnder = true)
        {
            if (maxNodes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxNodes));
            }

            _maxNodes = maxNodes;
            _slideUnder = allowSlideUnder;
        }

        public SolveResult Solve(SandBoard start, int flipsAvailable)
        {
            SolverRun run = Start(start, flipsAvailable);
            run.Step(int.MaxValue); // the node budget ends every search long before this many expansions
            return run.Result;
        }

        public SolverRun Start(SandBoard start, int flipsAvailable) => new SolverRun(start, flipsAvailable, _maxNodes, _slideUnder);
    }
}
