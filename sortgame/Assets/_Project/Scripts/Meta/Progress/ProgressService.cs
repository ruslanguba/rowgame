using System;
using System.Collections.Generic;

namespace Hourglass.Meta.Progress
{
    /// <summary>Level unlocks and best star ratings.</summary>
    public sealed class ProgressService
    {
        public const int MaxStars = 3;

        private readonly List<int> _bestStars;

        /// <summary>Index of the furthest level the player may start (0-based).</summary>
        public int HighestUnlocked { get; private set; }

        public int LevelCount { get; }

        /// <summary>Raised with the level index whose record changed.</summary>
        public event Action<int> LevelCompleted;

        public ProgressService(int levelCount, int highestUnlocked, IReadOnlyList<int> bestStars)
        {
            if (levelCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(levelCount));
            }

            LevelCount = levelCount;
            HighestUnlocked = Math.Max(0, Math.Min(levelCount - 1, highestUnlocked));
            _bestStars = new List<int>(new int[levelCount]);
            if (bestStars != null)
            {
                for (int i = 0; i < Math.Min(levelCount, bestStars.Count); i++)
                {
                    _bestStars[i] = Math.Max(0, Math.Min(MaxStars, bestStars[i]));
                }
            }
        }

        public bool IsUnlocked(int level) => level >= 0 && level <= HighestUnlocked;

        public int BestStars(int level) => _bestStars[level];

        public IReadOnlyList<int> AllBestStars => _bestStars;

        public int TotalStars
        {
            get
            {
                int total = 0;
                foreach (int stars in _bestStars)
                {
                    total += stars;
                }

                return total;
            }
        }

        /// <summary>
        /// Stars from efficiency: 3 within one move of the solver optimum, 2 within half the slack, otherwise 1.
        /// </summary>
        public static int RateStars(int movesUsed, int minMoves, int moveLimit)
        {
            if (movesUsed <= minMoves + 1)
            {
                return 3;
            }

            int slack = Math.Max(0, moveLimit - minMoves);
            return movesUsed <= minMoves + Math.Max(2, slack / 2) ? 2 : 1;
        }

        /// <summary>Records a win; returns the stars earned this time.</summary>
        public int Complete(int level, int movesUsed, int minMoves, int moveLimit)
        {
            if (level < 0 || level >= LevelCount)
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            int stars = RateStars(movesUsed, minMoves, moveLimit);
            _bestStars[level] = Math.Max(_bestStars[level], stars);
            if (level == HighestUnlocked && level < LevelCount - 1)
            {
                HighestUnlocked = level + 1;
            }

            LevelCompleted?.Invoke(level);
            return stars;
        }

        /// <summary>Debug panel: unlock everything.</summary>
        public void UnlockAll() => HighestUnlocked = LevelCount - 1;
    }
}
