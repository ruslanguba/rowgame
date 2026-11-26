using System;
using System.Collections.Generic;
using Hourglass.Core.Board;

namespace Hourglass.Core.Levels
{
    /// <summary>
    /// Engine-free description of one level: the starting glasses plus the limits the solver derived.
    /// </summary>
    public sealed class LevelSpec
    {
        public int Capacity { get; }

        /// <summary>Each glass bottom to top.</summary>
        public IReadOnlyList<int[]> Glasses { get; }

        /// <summary>Per glass: can it be flipped ("wet sand" glasses cannot).</summary>
        public IReadOnlyList<bool> Flippable { get; }

        public int Flips { get; }
        public int MoveLimit { get; }
        public int MinMoves { get; }

        public LevelSpec(int capacity, IReadOnlyList<int[]> glasses, IReadOnlyList<bool> flippable, int flips, int moveLimit, int minMoves)
        {
            if (glasses.Count != flippable.Count)
            {
                throw new ArgumentException("Every glass needs a flippable flag.", nameof(flippable));
            }

            Capacity = capacity;
            Glasses = glasses;
            Flippable = flippable;
            Flips = flips;
            MoveLimit = moveLimit;
            MinMoves = minMoves;
        }

        public SandBoard CreateBoard()
        {
            var board = new SandBoard(Capacity);
            for (int g = 0; g < Glasses.Count; g++)
            {
                board.AddGlass(Glasses[g], Flippable[g]);
            }

            return board;
        }

        public int ColorCount
        {
            get
            {
                var colors = new HashSet<int>();
                foreach (int[] glass in Glasses)
                {
                    foreach (int color in glass)
                    {
                        colors.Add(color);
                    }
                }

                return colors.Count;
            }
        }
    }
}
