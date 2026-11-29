using System;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Services.Iap;
using Hourglass.Tests.Fakes;
using NUnit.Framework;

namespace Hourglass.Tests.Meta
{
    public sealed class SeasonPassTests
    {
        private FakeClock _clock;
        private DayClock _days;
        private Wallet _wallet;
        private BoosterInventory _boosters;

        [SetUp]
        public void SetUp()
        {
            _clock = new FakeClock { UtcNow = new DateTime(2026, 3, 10, 10, 0, 0, DateTimeKind.Utc) };
            _days = new DayClock(_clock, TimeSpan.Zero);
            _wallet = new Wallet(0);
            _boosters = new BoosterInventory();
        }

        private SeasonPass Fresh() => new SeasonPass(_days, 0, 0, 0, 0, false);

        [Test]
        public void OldSaveState_StartsAFreshSeason()
        {
            var pass = new SeasonPass(_days, 3, 500, 0b111, 0b1, true);

            Assert.That(pass.Season, Is.EqualTo(_days.Today / SeasonPass.SeasonDays));
            Assert.That(pass.Points, Is.Zero);
            Assert.That(pass.HasGolden, Is.False);
            Assert.That(pass.FreeClaimedMask, Is.Zero);
        }

        [Test]
        public void Points_FillTiers_AndReportTheTiersGained()
        {
            SeasonPass pass = Fresh();

            Assert.That(pass.Add(SeasonPass.PointsPerTier - 1), Is.Zero);
            Assert.That(pass.Add(1), Is.EqualTo(1));
            Assert.That(pass.Add(SeasonPass.PointsPerTier * 2 + 5), Is.EqualTo(2));
            Assert.That(pass.Tier, Is.EqualTo(3));
            Assert.That(pass.PointsInTier, Is.EqualTo(5));
        }

        [Test]
        public void Track_StopsAtTheLastTier()
        {
            SeasonPass pass = Fresh();

            pass.Add(SeasonPass.PointsPerTier * (SeasonPass.TierCount + 5));

            Assert.That(pass.Tier, Is.EqualTo(SeasonPass.TierCount));
            Assert.That(pass.IsComplete, Is.True);
            Assert.That(pass.PointsInTier, Is.Zero);
        }

        [Test]
        public void ThreeStarWins_EarnABonus()
        {
            Assert.That(SeasonPass.PointsForWin(2, 3), Is.EqualTo(SeasonPass.WinPoints));
            Assert.That(SeasonPass.PointsForWin(3, 3), Is.EqualTo(SeasonPass.WinPoints + SeasonPass.ThreeStarBonus));
        }

        [Test]
        public void FreeReward_IsClaimedOnce_OnlyWhenReached()
        {
            SeasonPass pass = Fresh();
            Assert.That(pass.TryClaim(0, false, _wallet, _boosters, out _), Is.False, "tier 1 is not reached yet");

            pass.Add(SeasonPass.PointsPerTier);

            Assert.That(pass.TryClaim(0, false, _wallet, _boosters, out Reward reward), Is.True);
            Assert.That(_wallet.Coins, Is.EqualTo(reward.Coins));
            Assert.That(pass.TryClaim(0, false, _wallet, _boosters, out _), Is.False, "claimed already");
            Assert.That(pass.IsClaimed(0, false), Is.True);
            Assert.That(pass.AnyClaimable, Is.False);
        }

        [Test]
        public void GoldenRewards_NeedTheGoldenSeason_AndUnlockRetroactively()
        {
            SeasonPass pass = Fresh();
            pass.Add(SeasonPass.PointsPerTier * 4);
            Assert.That(pass.CanClaim(2, true), Is.False);

            Assert.That(pass.TryUnlockGolden(), Is.True);
            Assert.That(pass.TryUnlockGolden(), Is.False, "owned already");

            for (int tier = 0; tier < 4; tier++)
            {
                Assert.That(pass.TryClaim(tier, true, _wallet, _boosters, out _), Is.True, $"golden tier {tier + 1}");
            }

            Assert.That(pass.CanClaim(4, true), Is.False, "tier 5 is not reached");
        }

        [Test]
        public void NewSeason_WipesPointsClaimsAndTheGoldenSeason()
        {
            SeasonPass pass = Fresh();
            pass.Add(SeasonPass.PointsPerTier * 3);
            pass.TryUnlockGolden();
            pass.TryClaim(0, false, _wallet, _boosters, out _);

            _clock.UtcNow += TimeSpan.FromDays(SeasonPass.SeasonDays);

            Assert.That(pass.Points, Is.Zero);
            Assert.That(pass.HasGolden, Is.False);
            Assert.That(pass.IsClaimed(0, false), Is.False);
        }

        [Test]
        public void Remaining_EndsAtTheSeasonsLastMidnight()
        {
            SeasonPass pass = Fresh();
            TimeSpan remaining = pass.Remaining;

            Assert.That(remaining, Is.GreaterThan(TimeSpan.Zero));
            Assert.That(remaining, Is.LessThanOrEqualTo(TimeSpan.FromDays(SeasonPass.SeasonDays)));
            int seasonNow = pass.Season;
            _clock.UtcNow += remaining - TimeSpan.FromMinutes(1);
            Assert.That(pass.Season, Is.EqualTo(seasonNow), "a minute before the end it is still this season");
            _clock.UtcNow += TimeSpan.FromMinutes(2);
            Assert.That(pass.Season, Is.EqualTo(seasonNow + 1));
        }

        [Test]
        public void Rewards_FollowTheSpec()
        {
            Assert.That(SeasonPass.FreeReward(0).Coins, Is.EqualTo(35));
            Assert.That(SeasonPass.FreeReward(4).Undo, Is.EqualTo(1), "tier 5 adds a booster");
            Assert.That(SeasonPass.FreeReward(SeasonPass.TierCount - 1).Coins, Is.EqualTo(300));
            Assert.That(SeasonPass.GoldenReward(3).Undo, Is.EqualTo(2), "golden tier 4 adds two boosters");
            Assert.That(SeasonPass.GoldenReward(SeasonPass.TierCount - 1).Hint, Is.EqualTo(3));

            int free = 0;
            int golden = 0;
            for (int tier = 0; tier < SeasonPass.TierCount; tier++)
            {
                Assert.That(SeasonPass.FreeReward(tier).IsEmpty, Is.False);
                free += SeasonPass.FreeReward(tier).Coins;
                golden += SeasonPass.GoldenReward(tier).Coins;
            }

            Assert.That(golden, Is.GreaterThan(free * 2), "the paid row is clearly worth more than the free one");
        }

        [Test]
        public void Profile_SavesAndLoadsTheSeason()
        {
            var storage = new InMemorySaveStorage();
            var rules = new EconomyRules();
            var profile = new PlayerProfile(storage, _clock, rules, 30);
            profile.Season.Add(SeasonPass.PointsPerTier * 2);
            profile.Season.TryUnlockGolden();
            profile.Season.TryClaim(1, true, profile.Wallet, profile.Boosters, out _);
            profile.Save();

            var loaded = new PlayerProfile(storage, _clock, rules, 30);

            Assert.That(loaded.Season.Points, Is.EqualTo(SeasonPass.PointsPerTier * 2));
            Assert.That(loaded.Season.HasGolden, Is.True);
            Assert.That(loaded.Season.IsClaimed(1, true), Is.True);
        }

        [Test]
        public void GoldenSeasonPurchase_IsFulfilledOncePerSeason()
        {
            var profile = new PlayerProfile(new InMemorySaveStorage(), _clock, new EconomyRules(), 30);
            var fulfiller = new PurchaseFulfiller(profile);

            Assert.That(fulfiller.Fulfill(IapProducts.SeasonGolden), Is.True);
            Assert.That(profile.Season.HasGolden, Is.True);
            Assert.That(fulfiller.Fulfill(IapProducts.SeasonGolden), Is.False);
            Assert.That(IapProducts.IsStoreItem(IapProducts.SeasonGolden), Is.False, "sold from the season, not the coin shop");
        }
    }
}
