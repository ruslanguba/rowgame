using Hourglass.Core.Levels;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// The five "Density" spike levels (ai/specs/08-density.md): sand plus water and oil, each level built so the
    /// slide-under move is needed (classic rules are impossible or at least 3 moves longer). They live in their
    /// own catalog, played from the DEV panel, outside the main progression.
    /// </summary>
    public static class LabCurve
    {
        private readonly struct Row
        {
            public readonly int Colors, Liquids, Empty, Flips, Locked, Slack, MinLo, MinHi;

            public Row(int colors, int liquids, int empty, int flips, int locked, int slack, int minLo, int minHi)
            {
                Colors = colors;
                Liquids = liquids;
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
            new Row(3, 2, 1, 0, 0, 4, 3, 12),  // water + oil + one sand: meet the slide
            new Row(4, 2, 1, 1, 0, 4, 5, 16),  // two sand colours and a flip
            new Row(4, 3, 1, 0, 0, 4, 6, 18),  // two waters under one oil
            // Rows 4-5 first asked for two buffer glasses and four liquids: 1,440 candidates, none valid (mostly
            // unsolvable or out of range). One buffer glass and three liquids, like rows 1-3, generate at once.
            new Row(5, 2, 1, 1, 1, 3, 8, 22),  // a wet glass joins in
            new Row(6, 3, 1, 2, 1, 3, 10, 26)  // two waters and an oil over three sands, every lever
        };

        public static int Count => Rows.Length;

        public static GeneratorParams ParamsFor(int index, int solverNodes, int maxAttempts)
        {
            Row row = Rows[index];
            return new GeneratorParams
            {
                Colors = row.Colors,
                Liquids = row.Liquids,
                EmptyGlasses = row.Empty,
                Capacity = LevelCurve.Capacity,
                Flips = row.Flips,
                LockedGlasses = row.Locked,
                RequireSlideUnder = true,
                MinMovesMin = row.MinLo,
                MinMovesMax = row.MinHi,
                Slack = row.Slack,
                MaxAttempts = maxAttempts,
                SolverNodes = solverNodes
            };
        }
    }
}
