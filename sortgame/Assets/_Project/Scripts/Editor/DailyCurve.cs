using Hourglass.Core.Levels;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// The Level of the Day pool (spec 09, D22): two weeks of levels from the middle of the main curve, so a daily
    /// level is a fair few minutes for a player around L10-L25. Rows mix plain, flip and wet-sand levels, and two
    /// empty glasses in most rows keep generation fast (the tight one-buffer rows of the late curve took up to an
    /// hour per tick, RUNBOOK §4). Seeds start far from the main catalog's, so no layout repeats.
    /// </summary>
    public static class DailyCurve
    {
        public const int SeedBase = 900_000;

        private readonly struct Row
        {
            public readonly int Colors, Empty, Flips, Locked, Slack, MinLo, MinHi;

            public Row(int colors, int empty, int flips, int locked, int slack, int minLo, int minHi)
            {
                Colors = colors;
                Empty = empty;
                Flips = flips;
                Locked = locked;
                Slack = slack;
                MinLo = minLo;
                MinHi = minHi;
            }
        }

        private static readonly Row[] Rows =
        {
            new Row(4, 2, 1, 0, 4, 7, 14),
            new Row(5, 2, 0, 0, 4, 9, 16),
            new Row(5, 2, 1, 1, 4, 9, 17),
            new Row(5, 1, 2, 0, 4, 9, 20),
            new Row(6, 2, 0, 0, 4, 12, 22),
            new Row(5, 2, 2, 2, 3, 10, 20),
            new Row(6, 2, 2, 1, 3, 12, 24),
            new Row(4, 2, 1, 1, 4, 8, 14),
            new Row(5, 2, 1, 0, 3, 10, 17),
            new Row(6, 2, 1, 0, 4, 11, 22),
            new Row(5, 1, 2, 1, 4, 10, 22),
            new Row(6, 2, 2, 0, 3, 12, 24),
            new Row(6, 2, 0, 0, 4, 12, 22),
            new Row(7, 2, 2, 0, 3, 14, 28)
        };

        public static int Count => Rows.Length;

        public static GeneratorParams ParamsFor(int index, int solverNodes, int maxAttempts)
        {
            Row row = Rows[index];
            return new GeneratorParams
            {
                Colors = row.Colors,
                EmptyGlasses = row.Empty,
                Capacity = LevelCurve.Capacity,
                Flips = row.Flips,
                LockedGlasses = row.Locked,
                MinMovesMin = row.MinLo,
                MinMovesMax = row.MinHi,
                Slack = row.Slack,
                SolverNodes = solverNodes,
                MaxAttempts = maxAttempts
            };
        }
    }
}
