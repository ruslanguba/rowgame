using System;
using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Solver;

namespace Hourglass.Core.Levels
{
    /// <summary>Knobs for one generated level. The difficulty curve is a sequence of these.</summary>
    public sealed class GeneratorParams
    {
        public int Colors { get; set; } = 3;
        public int EmptyGlasses { get; set; } = 2;
        public int Capacity { get; set; } = 4;
        public int Flips { get; set; }
        public int LockedGlasses { get; set; }

        /// <summary>The level must be impossible (or at least 2 moves longer) without flips.</summary>
        public bool RequireFlip { get; set; }

        /// <summary>
        /// Stricter than <see cref="RequireFlip"/>: without flips the level must be unsolvable within its move
        /// limit, so the player cannot skip the flip (used for the flip tutorial).
        /// </summary>
        public bool RequireFlipStrict { get; set; }

        public int MinMovesMin { get; set; } = 1;
        public int MinMovesMax { get; set; } = 99;

        /// <summary>Move limit = minimum moves + slack. Smaller slack = harder.</summary>
        public int Slack { get; set; } = 5;

        public int MaxAttempts { get; set; } = 400;
        public int SolverNodes { get; set; } = SandSolver.DefaultMaxNodes;
    }

    /// <summary>What the generator tried, for the editor report.</summary>
    public sealed class GenerationReport
    {
        public int Attempts { get; internal set; }
        public int RejectedTrivial { get; internal set; }
        public int RejectedUnsolvable { get; internal set; }
        public int RejectedRange { get; internal set; }
        public int RejectedFlipNotNeeded { get; internal set; }
        public int SolverNodes { get; internal set; }
        public int MinMovesWithoutFlips { get; internal set; } = -1;
    }

    /// <summary>
    /// Builds random but solvable levels: shuffles <c>Colors x Capacity</c> units into full glasses, adds empty
    /// glasses, then keeps the first candidate the solver accepts under the constraints.
    /// </summary>
    public sealed class LevelGenerator
    {
        public LevelSpec TryGenerate(GeneratorParams p, int seed, out GenerationReport report)
        {
            Validate(p);
            report = new GenerationReport();
            var random = new DeterministicRandom(seed);
            var solver = new SandSolver(p.SolverNodes);

            for (int attempt = 0; attempt < p.MaxAttempts; attempt++)
            {
                report.Attempts++;
                LevelSpec candidate = BuildCandidate(p, random, moveLimit: 0, minMoves: 0);
                SandBoard board = candidate.CreateBoard();
                if (CountCompleteGlasses(board) > 0)
                {
                    report.RejectedTrivial++;
                    continue;
                }

                SolveResult result = solver.Solve(board, p.Flips);
                report.SolverNodes += result.ExpandedNodes;
                if (!result.IsSolvable)
                {
                    report.RejectedUnsolvable++;
                    continue;
                }

                if (result.MinMoves < p.MinMovesMin || result.MinMoves > p.MinMovesMax)
                {
                    report.RejectedRange++;
                    continue;
                }

                if (p.RequireFlip || p.RequireFlipStrict)
                {
                    SolveResult withoutFlips = solver.Solve(board, 0);
                    report.SolverNodes += withoutFlips.ExpandedNodes;
                    int threshold = p.RequireFlipStrict ? result.MinMoves + p.Slack + 1 : result.MinMoves + 2;
                    bool flipNeeded = (!withoutFlips.IsSolvable && !withoutFlips.HitNodeLimit) ||
                                      (withoutFlips.IsSolvable && withoutFlips.MinMoves >= threshold);
                    if (!flipNeeded)
                    {
                        report.RejectedFlipNotNeeded++;
                        continue;
                    }

                    report.MinMovesWithoutFlips = withoutFlips.IsSolvable ? withoutFlips.MinMoves : -1;
                }

                return new LevelSpec(candidate.Capacity, candidate.Glasses, candidate.Flippable, p.Flips,
                    result.MinMoves + p.Slack, result.MinMoves);
            }

            return null;
        }

        private static LevelSpec BuildCandidate(GeneratorParams p, DeterministicRandom random, int moveLimit, int minMoves)
        {
            var units = new int[p.Colors * p.Capacity];
            for (int i = 0; i < units.Length; i++)
            {
                units[i] = 1 + i / p.Capacity;
            }

            random.Shuffle(units);
            var glasses = new List<int[]>();
            var flippable = new List<bool>();
            for (int g = 0; g < p.Colors; g++)
            {
                var glass = new int[p.Capacity];
                Array.Copy(units, g * p.Capacity, glass, 0, p.Capacity);
                glasses.Add(glass);
                flippable.Add(true);
            }

            var lockOrder = new int[p.Colors];
            for (int i = 0; i < lockOrder.Length; i++)
            {
                lockOrder[i] = i;
            }

            random.Shuffle(lockOrder);
            for (int i = 0; i < p.LockedGlasses; i++)
            {
                flippable[lockOrder[i]] = false;
            }

            for (int e = 0; e < p.EmptyGlasses; e++)
            {
                glasses.Add(Array.Empty<int>());
                flippable.Add(true);
            }

            return new LevelSpec(p.Capacity, glasses, flippable, p.Flips, moveLimit, minMoves);
        }

        private static int CountCompleteGlasses(SandBoard board)
        {
            int complete = 0;
            for (int g = 0; g < board.GlassCount; g++)
            {
                if (board.IsComplete(g))
                {
                    complete++;
                }
            }

            return complete;
        }

        private static void Validate(GeneratorParams p)
        {
            if (p.Colors < 1 || p.Colors > SandBoard.MaxColor)
            {
                throw new ArgumentOutOfRangeException(nameof(p.Colors));
            }

            if (p.Capacity < 2 || p.Capacity > SandBoard.MaxCapacity)
            {
                throw new ArgumentOutOfRangeException(nameof(p.Capacity));
            }

            if (p.LockedGlasses < 0 || p.LockedGlasses > p.Colors)
            {
                throw new ArgumentOutOfRangeException(nameof(p.LockedGlasses));
            }

            if (p.EmptyGlasses < 0 || p.Slack < 0 || p.Flips < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(p), "Counts must be non-negative.");
            }
        }
    }
}
