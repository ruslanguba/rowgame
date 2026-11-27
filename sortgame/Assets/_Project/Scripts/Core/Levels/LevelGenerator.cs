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

        /// <summary>
        /// How many of <see cref="Colors"/> are liquids (spec 08): water first, then oil, a second water, a second
        /// oil. 0 keeps every level sand-only and the random sequence exactly as before.
        /// </summary>
        public int Liquids { get; set; }

        /// <summary>The level must be impossible, or at least 3 moves longer, without sliding liquids under oil.</summary>
        public bool RequireSlideUnder { get; set; }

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
        public int RejectedSlideNotNeeded { get; internal set; }

        /// <summary>The classic-rules search ran out of budget, so whether the slide is needed is unknown.</summary>
        public int RejectedClassicUnknown { get; internal set; }

        /// <summary>Shortest solution under classic rules (no slide-under); -1 = impossible or not checked.</summary>
        public int MinMovesClassic { get; internal set; } = -1;

        /// <summary>Pours in the shortest solution that slid a liquid under a lighter one (the spike's signal).</summary>
        public int SlideUnderMoves { get; internal set; }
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

                if (p.RequireSlideUnder)
                {
                    SolveResult classic = new SandSolver(p.SolverNodes, allowSlideUnder: false).Solve(board, p.Flips);
                    report.SolverNodes += classic.ExpandedNodes;
                    if (classic.HitNodeLimit)
                    {
                        report.RejectedClassicUnknown++;
                        continue;
                    }

                    bool slideNeeded = (!classic.IsSolvable && !classic.HitNodeLimit) ||
                                       (classic.IsSolvable && classic.MinMoves >= result.MinMoves + 3);
                    if (!slideNeeded)
                    {
                        report.RejectedSlideNotNeeded++;
                        continue;
                    }

                    report.MinMovesClassic = classic.IsSolvable ? classic.MinMoves : -1;
                }

                report.SlideUnderMoves = CountSlideUnders(candidate.CreateBoard(), result.Moves);

                return new LevelSpec(candidate.Capacity, candidate.Glasses, candidate.Flippable, p.Flips,
                    result.MinMoves + p.Slack, result.MinMoves);
            }

            return null;
        }

        /// <summary>Liquid colour ids in the order a level gets them (spec 08).</summary>
        private static readonly int[] LiquidOrder = { Materials.FirstWater, Materials.FirstOil, Materials.FirstWater + 1, Materials.FirstOil + 1 };

        /// <summary>Colour id of the c-th colour of a level: sand ids first, then the liquids.</summary>
        private static int ColorId(GeneratorParams p, int c)
        {
            int sandColors = p.Colors - p.Liquids;
            return c < sandColors ? 1 + c : LiquidOrder[c - sandColors];
        }

        /// <summary>Pours in a solution whose run came to rest below the target's top (slid under a lighter liquid).</summary>
        public static int CountSlideUnders(SandBoard board, IReadOnlyList<Move> moves)
        {
            int slides = 0;
            foreach (Move move in moves)
            {
                if (move.Kind == MoveKind.Pour && board.CanPour(move.From, move.To) &&
                    board.LandingIndex(move.To, board.TopColor(move.From)) < board.CountAt(move.To))
                {
                    slides++;
                }

                board.Apply(move);
            }

            return slides;
        }

        private static LevelSpec BuildCandidate(GeneratorParams p, DeterministicRandom random, int moveLimit, int minMoves)
        {
            var units = new int[p.Colors * p.Capacity];
            for (int i = 0; i < units.Length; i++)
            {
                units[i] = ColorId(p, i / p.Capacity);
            }

            random.Shuffle(units);
            var glasses = new List<int[]>();
            var flippable = new List<bool>();
            for (int g = 0; g < p.Colors; g++)
            {
                var glass = new int[p.Capacity];
                Array.Copy(units, g * p.Capacity, glass, 0, p.Capacity);
                if (p.Liquids > 0)
                {
                    // Store the settled order, so the layout text shows what the player sees.
                    var cells = new byte[p.Capacity];
                    for (int i = 0; i < cells.Length; i++)
                    {
                        cells[i] = (byte)glass[i];
                    }

                    Materials.Settle(cells, cells.Length);
                    for (int i = 0; i < cells.Length; i++)
                    {
                        glass[i] = cells[i];
                    }
                }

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

            if (p.Liquids < 0 || p.Liquids > LiquidOrder.Length || p.Liquids > p.Colors)
            {
                throw new ArgumentOutOfRangeException(nameof(p.Liquids));
            }

            if (p.Colors - p.Liquids > Materials.FirstOil - 1)
            {
                throw new ArgumentOutOfRangeException(nameof(p.Colors), "Sand colour ids must stay below the liquid ids.");
            }

            if (p.EmptyGlasses < 0 || p.Slack < 0 || p.Flips < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(p), "Counts must be non-negative.");
            }
        }
    }
}
