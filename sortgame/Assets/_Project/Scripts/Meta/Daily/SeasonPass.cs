using System;
using Hourglass.Meta.Economy;

namespace Hourglass.Meta.Daily
{
    /// <summary>
    /// The Sand Season (spec 10): a 14-day track of 20 tiers that fills with season points from play. Every tier has
    /// a free reward and a golden one; golden rewards need the Golden Season (fake IAP), and buying it unlocks every
    /// golden reward already reached. Seasons are numbered from the day epoch, so a new season resets the state the
    /// first time it is looked at; nothing has to start one.
    /// </summary>
    public sealed class SeasonPass
    {
        public const int SeasonDays = 14;
        public const int TierCount = 20;
        public const int PointsPerTier = 60;

        public const int WinPoints = 10;
        public const int ThreeStarBonus = 5;
        public const int DailyLevelPoints = 20;
        public const int QuestPoints = 10;
        public const int QuestBonusPoints = 25;

        private const int BoosterTierStep = 5;   // free row: a booster every 5th tier
        private const int GoldenBoosterStep = 4; // golden row: two boosters every 4th tier

        private readonly DayClock _days;
        private int _season;
        private int _points;
        private int _freeClaimed;
        private int _goldenClaimed;
        private bool _golden;

        /// <param name="season">The season the saved state belongs to; another number (0 for "never") starts fresh.</param>
        public SeasonPass(DayClock days, int season, int points, int freeClaimed, int goldenClaimed, bool golden)
        {
            _days = days ?? throw new ArgumentNullException(nameof(days));
            _season = season;
            _points = Math.Max(0, points);
            _freeClaimed = freeClaimed;
            _goldenClaimed = goldenClaimed;
            _golden = golden;
            Refresh();
        }

        /// <summary>The current season's number (days since the epoch / 14).</summary>
        public int Season
        {
            get
            {
                Refresh();
                return _season;
            }
        }

        public int Points
        {
            get
            {
                Refresh();
                return _points;
            }
        }

        public bool HasGolden
        {
            get
            {
                Refresh();
                return _golden;
            }
        }

        /// <summary>Tiers reached, 0..<see cref="TierCount"/>.</summary>
        public int Tier => Math.Min(TierCount, Points / PointsPerTier);

        public bool IsComplete => Tier >= TierCount;

        /// <summary>Points earned inside the tier being filled (0 once the track is complete).</summary>
        public int PointsInTier => IsComplete ? 0 : Points % PointsPerTier;

        /// <summary>Time until the season ends at local midnight of its last day.</summary>
        public TimeSpan Remaining
        {
            get
            {
                int dayInSeason = Mod(_days.Today, SeasonDays);
                return _days.UntilTomorrow + TimeSpan.FromDays(SeasonDays - 1 - dayInSeason);
            }
        }

        /// <summary>Raw claim masks for the save (bit n = tier n + 1 claimed).</summary>
        public int FreeClaimedMask
        {
            get
            {
                Refresh();
                return _freeClaimed;
            }
        }

        public int GoldenClaimedMask
        {
            get
            {
                Refresh();
                return _goldenClaimed;
            }
        }

        /// <summary>Adds season points; returns how many tiers they completed (0 when none).</summary>
        public int Add(int points)
        {
            Refresh();
            if (points <= 0)
            {
                return 0;
            }

            int before = Tier;
            _points += points;
            return Tier - before;
        }

        /// <summary>Points a campaign win is worth.</summary>
        public static int PointsForWin(int stars, int maxStars) => WinPoints + (stars >= maxStars ? ThreeStarBonus : 0);

        public bool IsClaimed(int tier, bool golden) => tier >= 0 && tier < TierCount && ((golden ? GoldenClaimedMask : FreeClaimedMask) & (1 << tier)) != 0;

        /// <param name="tier">0-based tier index.</param>
        public bool CanClaim(int tier, bool golden) =>
            tier >= 0 && tier < Tier && !IsClaimed(tier, golden) && (!golden || HasGolden);

        public bool AnyClaimable
        {
            get
            {
                for (int i = 0; i < Tier; i++)
                {
                    if (CanClaim(i, false) || CanClaim(i, true))
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public bool TryClaim(int tier, bool golden, Wallet wallet, BoosterInventory boosters, out Reward reward)
        {
            reward = default;
            if (!CanClaim(tier, golden))
            {
                return false;
            }

            reward = golden ? GoldenReward(tier) : FreeReward(tier);
            reward.GrantTo(wallet, boosters);
            if (golden)
            {
                _goldenClaimed |= 1 << tier;
            }
            else
            {
                _freeClaimed |= 1 << tier;
            }

            return true;
        }

        /// <summary>Grants the Golden Season for this season; false when it is already owned.</summary>
        public bool TryUnlockGolden()
        {
            Refresh();
            if (_golden)
            {
                return false;
            }

            _golden = true;
            return true;
        }

        /// <summary>The free reward of a tier (0-based): coins, a booster every 5th tier, a chest at the end.</summary>
        public static Reward FreeReward(int tier)
        {
            int number = tier + 1;
            if (number == TierCount)
            {
                return new Reward(300, 1, 1, 1);
            }

            if (number % BoosterTierStep == 0)
            {
                switch (number / BoosterTierStep % 3)
                {
                    case 1: return new Reward(50, undo: 1);
                    case 2: return new Reward(50, hint: 1);
                    default: return new Reward(50, extraGlass: 1);
                }
            }

            return new Reward(30 + 5 * number);
        }

        /// <summary>The golden reward of a tier (0-based): more coins, two boosters every 4th tier, a big chest at the end.</summary>
        public static Reward GoldenReward(int tier)
        {
            int number = tier + 1;
            if (number == TierCount)
            {
                return new Reward(800, 3, 3, 3);
            }

            if (number % GoldenBoosterStep == 0)
            {
                switch (number / GoldenBoosterStep % 3)
                {
                    case 1: return new Reward(100, undo: 2);
                    case 2: return new Reward(100, hint: 2);
                    default: return new Reward(100, extraGlass: 2);
                }
            }

            return new Reward(60 + 10 * number);
        }

        /// <summary>A new season wipes points, claims and the Golden Season.</summary>
        private void Refresh()
        {
            int current = _days.Today / SeasonDays;
            if (current == _season)
            {
                return;
            }

            _season = current;
            _points = 0;
            _freeClaimed = 0;
            _goldenClaimed = 0;
            _golden = false;
        }

        private static int Mod(int value, int m) => ((value % m) + m) % m;
    }
}
