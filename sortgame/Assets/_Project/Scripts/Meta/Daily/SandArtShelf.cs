using System;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Progress;

namespace Hourglass.Meta.Daily
{
    /// <summary>
    /// The Sand Art Shelf (spec 09): every chapter of <see cref="ChapterSize"/> levels fills one decorative sand-art
    /// bottle, one layer per won level. A full bottle pays <see cref="ChestReward"/> once. Fill is derived from the
    /// level progress; only the claimed chests are stored.
    /// </summary>
    public sealed class SandArtShelf
    {
        public const int ChapterSize = 10;
        public const int MaxChapters = 31; // one bit per chapter in the saved mask
        public static readonly Reward ChestReward = new Reward(200, 1, 1, 1);

        private readonly ProgressService _progress;

        /// <summary>Bit <c>c</c> is set when chapter <c>c</c>'s chest was opened.</summary>
        public int ClaimedMask { get; private set; }

        public SandArtShelf(ProgressService progress, int claimedMask)
        {
            _progress = progress ?? throw new ArgumentNullException(nameof(progress));
            if (ChapterCount > MaxChapters)
            {
                throw new ArgumentException($"At most {MaxChapters * ChapterSize} levels fit on the shelf.", nameof(progress));
            }

            ClaimedMask = claimedMask;
        }

        public int ChapterCount => (_progress.LevelCount + ChapterSize - 1) / ChapterSize;

        public int FirstLevel(int chapter) => chapter * ChapterSize;

        public int Length(int chapter) => Math.Min(ChapterSize, _progress.LevelCount - FirstLevel(chapter));

        /// <summary>Won levels in the chapter: the bottle's layers.</summary>
        public int Filled(int chapter)
        {
            int filled = 0;
            int first = FirstLevel(chapter);
            for (int i = 0; i < Length(chapter); i++)
            {
                if (_progress.BestStars(first + i) > 0)
                {
                    filled++;
                }
            }

            return filled;
        }

        /// <summary>Whether a given level of the chapter is a filled layer.</summary>
        public bool IsLayerFilled(int chapter, int layer) => _progress.BestStars(FirstLevel(chapter) + layer) > 0;

        public bool IsFull(int chapter) => Filled(chapter) == Length(chapter);

        public bool IsClaimed(int chapter) => (ClaimedMask & (1 << chapter)) != 0;

        public bool CanClaim(int chapter) => IsFull(chapter) && !IsClaimed(chapter);

        /// <summary>The bottle the home screen shows: an unopened full one first, else the chapter being played.</summary>
        public int Current
        {
            get
            {
                for (int c = 0; c < ChapterCount; c++)
                {
                    if (CanClaim(c))
                    {
                        return c;
                    }
                }

                return Math.Min(_progress.HighestUnlocked / ChapterSize, ChapterCount - 1);
            }
        }

        public bool TryClaim(int chapter, Wallet wallet, BoosterInventory boosters, out Reward reward)
        {
            reward = default;
            if (chapter < 0 || chapter >= ChapterCount || !CanClaim(chapter))
            {
                return false;
            }

            ClaimedMask |= 1 << chapter;
            reward = ChestReward;
            reward.GrantTo(wallet, boosters);
            return true;
        }
    }
}
