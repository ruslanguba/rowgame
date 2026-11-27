using System.Collections.Generic;
using Hourglass.Core.Levels;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// The difficulty curve as data: one row per level. Difficulty rises through colours, fewer empty glasses,
    /// flips that become necessary, wet (non-flippable) glasses and a shrinking move slack; every fourth or
    /// fifth level is a breather. Rationale: docs/GDD.md, "Level design".
    /// </summary>
    public static class LevelCurve
    {
        public const int Capacity = 4;

        private readonly struct Row
        {
            public readonly int Colors, Empty, Flips, Locked, Slack, MinLo, MinHi;
            public readonly bool RequireFlip, Strict;

            public Row(int colors, int empty, int flips, int locked, int slack, int minLo, int minHi, bool requireFlip = false, bool strict = false)
            {
                Strict = strict;
                Colors = colors;
                Empty = empty;
                Flips = flips;
                Locked = locked;
                Slack = slack;
                MinLo = minLo;
                MinHi = minHi;
                RequireFlip = requireFlip;
            }
        }

        private static readonly Row[] Rows =
        {
            new Row(2, 1, 0, 0, 6, 2, 5),            // 1 tutorial: pour
            new Row(2, 1, 1, 0, 4, 2, 7, true, true), // 2 tutorial: flip (cannot be skipped)
            new Row(3, 2, 0, 0, 3, 4, 8),            // 3 move limit
            new Row(3, 2, 0, 0, 4, 5, 9),
            new Row(3, 1, 1, 0, 4, 5, 10),
            new Row(4, 2, 0, 0, 4, 7, 12),
            new Row(4, 1, 1, 0, 4, 6, 14, true),     // 7 flip required (one empty glass makes the flip matter)
            new Row(3, 2, 0, 0, 5, 5, 9),            // 8 breather
            new Row(4, 1, 1, 0, 4, 8, 14),
            new Row(5, 2, 0, 0, 4, 9, 16),           // 10
            new Row(4, 2, 1, 1, 4, 8, 14),           // 11 wet sand intro
            new Row(5, 2, 1, 0, 3, 10, 17),
            new Row(5, 1, 2, 0, 4, 9, 20, true),
            new Row(4, 2, 0, 0, 5, 7, 12),           // 14 breather
            new Row(5, 1, 2, 0, 4, 11, 20),
            new Row(6, 2, 0, 0, 4, 12, 22),
            new Row(5, 2, 2, 2, 3, 11, 20),
            new Row(6, 1, 2, 0, 4, 11, 26, true),
            new Row(5, 2, 0, 0, 5, 9, 16),           // 19 breather
            new Row(6, 2, 2, 1, 3, 13, 24),          // 20
            new Row(6, 1, 2, 0, 4, 14, 26),
            new Row(7, 2, 0, 0, 4, 15, 28),
            new Row(6, 1, 2, 1, 3, 12, 28, true),
            new Row(5, 2, 0, 0, 5, 10, 18),          // 24 breather
            // L25-30 re-tuned (GDD 13): the minimum-move floor stays near L21-22, the finale is the longest of
            // the band, and L28 is an explicit breather.
            new Row(7, 2, 2, 0, 3, 19, 30),
            new Row(7, 2, 2, 2, 3, 19, 30),
            new Row(7, 1, 3, 0, 4, 19, 34),
            new Row(6, 2, 2, 1, 3, 14, 28),          // 28 breather
            new Row(7, 1, 3, 2, 3, 19, 34, true),
            new Row(7, 1, 3, 2, 2, 21, 34)           // 30 finale: one buffer glass, every lever on, the tightest slack
        };

        public static int Count => Rows.Length;

        public static GeneratorParams ParamsFor(int index, int solverNodes, int maxAttempts)
        {
            Row row = Rows[index];
            return new GeneratorParams
            {
                Colors = row.Colors,
                EmptyGlasses = row.Empty,
                Capacity = Capacity,
                Flips = row.Flips,
                LockedGlasses = row.Locked,
                RequireFlip = row.RequireFlip,
                RequireFlipStrict = row.Strict,
                MinMovesMin = row.MinLo,
                MinMovesMax = row.MinHi,
                Slack = row.Slack,
                SolverNodes = solverNodes,
                MaxAttempts = maxAttempts
            };
        }

        public static IEnumerable<int> Indices()
        {
            for (int i = 0; i < Rows.Length; i++)
            {
                yield return i;
            }
        }
    }
}
