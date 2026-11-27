using System;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Progress;
using Hourglass.Tests.Fakes;
using NUnit.Framework;

namespace Hourglass.Tests.Meta
{
    public sealed class DailyMetaTests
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

        [Test]
        public void DayClock_UsesTheInjectedOffset()
        {
            _clock.UtcNow = new DateTime(2026, 3, 10, 23, 0, 0, DateTimeKind.Utc);
            var plusTwo = new DayClock(_clock, TimeSpan.FromHours(2));

            Assert.That(plusTwo.Today, Is.EqualTo(_days.Today + 1), "23:00 UTC is already tomorrow at UTC+2");
        }

        [Test]
        public void Calendar_ClaimsOncePerDay_AndAdvances()
        {
            var calendar = new DailyRewardCalendar(_days, 0, 0);

            Assert.That(calendar.TryClaim(_wallet, _boosters, out Reward first), Is.True);
            Assert.That(first.Coins, Is.EqualTo(50));
            Assert.That(calendar.TryClaim(_wallet, _boosters, out _), Is.False, "second claim on the same day");

            _clock.Advance(TimeSpan.FromDays(1));
            Assert.That(calendar.TryClaim(_wallet, _boosters, out _), Is.True);
            Assert.That(_boosters.Count(BoosterKind.Undo), Is.EqualTo(1), "day 2 pays an Undo");
        }

        [Test]
        public void Calendar_MissedDayPauses_NeverResets()
        {
            var calendar = new DailyRewardCalendar(_days, 2, _days.Today - 1);

            _clock.Advance(TimeSpan.FromDays(5));

            Assert.That(calendar.NextIndex, Is.EqualTo(2), "the calendar waits on day 3");
            Assert.That(calendar.CanClaim, Is.True);
        }

        [Test]
        public void Calendar_ClockMovedBackwards_DoesNotReopenTheClaim()
        {
            var calendar = new DailyRewardCalendar(_days, 0, 0);
            calendar.TryClaim(_wallet, _boosters, out _);

            _clock.Advance(TimeSpan.FromDays(-3));

            Assert.That(calendar.CanClaim, Is.False);
        }

        [Test]
        public void Calendar_SeventhDayIsTheChest_ThenStartsOver()
        {
            var calendar = new DailyRewardCalendar(_days, 6, 0);

            calendar.TryClaim(_wallet, _boosters, out Reward chest);

            Assert.That(chest.Coins, Is.EqualTo(300));
            Assert.That(calendar.NextIndex, Is.EqualTo(0));
        }

        [Test]
        public void Quests_SameDay_SameQuests_DifferentKinds()
        {
            var a = new DailyQuests(_days, 0, null, null, false);
            var b = new DailyQuests(_days, 0, null, null, false);

            for (int i = 0; i < DailyQuests.PerDay; i++)
            {
                Assert.That(a.Quest(i), Is.SameAs(b.Quest(i)));
            }

            Assert.That(a.Quest(0).Kind, Is.Not.EqualTo(a.Quest(1).Kind));
            Assert.That(a.Quest(1).Kind, Is.Not.EqualTo(a.Quest(2).Kind));
        }

        [Test]
        public void Quests_Progress_Claim_Bonus_AndResetNextDay()
        {
            var quests = new DailyQuests(_days, 0, null, null, false);
            for (int slot = 0; slot < DailyQuests.PerDay; slot++)
            {
                quests.Report(quests.Quest(slot).Kind, quests.Quest(slot).Target);
            }

            for (int slot = 0; slot < DailyQuests.PerDay; slot++)
            {
                Assert.That(quests.TryClaim(slot, _wallet, out int coins), Is.True);
                Assert.That(coins, Is.GreaterThan(0));
                Assert.That(quests.TryClaim(slot, _wallet, out _), Is.False, "each quest pays once");
            }

            Assert.That(quests.TryClaimBonus(_wallet), Is.True);
            Assert.That(quests.TryClaimBonus(_wallet), Is.False);

            _clock.Advance(TimeSpan.FromDays(1));
            quests.Refresh();
            Assert.That(quests.Progress(0), Is.EqualTo(0));
            Assert.That(quests.IsClaimed(0), Is.False);
        }

        [Test]
        public void Jar_FillsPerWin_UpToCapacity_AndBreaksFromThreshold()
        {
            var jar = new SandJar(SandJar.BreakableAt - SandJar.PerWin);
            Assert.That(jar.CanBreak, Is.False);

            jar.OnWin();
            Assert.That(jar.Break(_wallet), Is.EqualTo(SandJar.BreakableAt));
            Assert.That(jar.Coins, Is.Zero);

            var full = new SandJar(SandJar.Capacity);
            full.OnWin();
            Assert.That(full.Coins, Is.EqualTo(SandJar.Capacity));
        }

        [Test]
        public void Sprint_PaysMilestonesOnce_AndResetsOnLoss()
        {
            var sprint = new SandSprint(0, 0);
            int reached = -1;
            for (int i = 0; i < SandSprint.Milestones[0]; i++)
            {
                reached = sprint.OnWin(_wallet, _boosters);
            }

            Assert.That(reached, Is.EqualTo(0));
            Assert.That(_wallet.Coins, Is.EqualTo(SandSprint.Rewards[0].Coins));

            sprint.OnLoss();
            Assert.That(sprint.Wins, Is.Zero);
            Assert.That(sprint.Best, Is.EqualTo(SandSprint.Milestones[0]));
        }

        [Test]
        public void DailyLevel_StreakGrowsOnConsecutiveDays_AndBreaksAfterAGap()
        {
            var daily = new DailyLevel(_days, 0, 0);
            daily.TryComplete(_wallet, out int first);
            Assert.That(daily.TryComplete(_wallet, out _), Is.False, "once a day");

            _clock.Advance(TimeSpan.FromDays(1));
            daily.TryComplete(_wallet, out int second);
            Assert.That(daily.Streak, Is.EqualTo(2));
            Assert.That(second, Is.GreaterThan(first));

            _clock.Advance(TimeSpan.FromDays(3));
            daily.TryComplete(_wallet, out _);
            Assert.That(daily.Streak, Is.EqualTo(1));
        }

        [Test]
        public void DailyLevel_PoolIndex_IsStableForADay_AndInRange()
        {
            var daily = new DailyLevel(_days, 0, 0);
            int index = daily.PoolIndex(14);

            _clock.Advance(TimeSpan.FromHours(5));

            Assert.That(daily.PoolIndex(14), Is.EqualTo(index));
            Assert.That(index, Is.InRange(0, 13));
        }

        [Test]
        public void Gifts_EveryFourHours_AndAdCoinsOncePerDay()
        {
            var gifts = new FreeGifts(_days, default, 0);

            Assert.That(gifts.TryClaimGift(_wallet), Is.True);
            Assert.That(gifts.TryClaimGift(_wallet), Is.False);
            _clock.Advance(FreeGifts.GiftInterval);
            Assert.That(gifts.TryClaimGift(_wallet), Is.True);

            Assert.That(gifts.TryClaimAdCoins(_wallet), Is.True);
            Assert.That(gifts.TryClaimAdCoins(_wallet), Is.False);
        }

        [Test]
        public void Gifts_ClockBackwards_NeverLocksLongerThanOneInterval()
        {
            var gifts = new FreeGifts(_days, default, 0);
            gifts.TryClaimGift(_wallet);

            _clock.Advance(TimeSpan.FromDays(-2));

            Assert.That(gifts.UntilGift, Is.LessThanOrEqualTo(FreeGifts.GiftInterval));
        }

        [Test]
        public void StarterOffer_OpensAtItsLevel_For48Hours_Once()
        {
            var offer = new StarterOffer(_clock, default, false);
            Assert.That(offer.OnLevelWon(StarterOffer.UnlockLevel - 1), Is.False);
            Assert.That(offer.OnLevelWon(StarterOffer.UnlockLevel), Is.True);
            Assert.That(offer.OnLevelWon(StarterOffer.UnlockLevel + 1), Is.False, "opens once");
            Assert.That(offer.IsOpen, Is.True);

            _clock.Advance(StarterOffer.Duration);
            Assert.That(offer.IsOpen, Is.False);
            Assert.That(offer.TryFulfil(_wallet, _boosters), Is.False);
        }

        [Test]
        public void Shelf_FillsALayerPerWonLevel_AndPaysTheChestOnce()
        {
            var progress = new ProgressService(25, 0, null);
            var shelf = new SandArtShelf(progress, 0);
            Assert.That(shelf.ChapterCount, Is.EqualTo(3));
            Assert.That(shelf.Length(2), Is.EqualTo(5), "the last chapter holds the remainder");

            for (int level = 0; level < SandArtShelf.ChapterSize - 1; level++)
            {
                progress.Complete(level, 10, 10, 20);
            }

            Assert.That(shelf.Filled(0), Is.EqualTo(9));
            Assert.That(shelf.CanClaim(0), Is.False);
            Assert.That(shelf.Current, Is.EqualTo(0));

            progress.Complete(9, 10, 10, 20);
            progress.Complete(10, 10, 10, 20);
            Assert.That(shelf.Current, Is.EqualTo(0), "an unopened full bottle stays in front");
            Assert.That(shelf.TryClaim(0, _wallet, _boosters, out Reward chest), Is.True);
            Assert.That(chest.Coins, Is.EqualTo(SandArtShelf.ChestReward.Coins));
            Assert.That(shelf.TryClaim(0, _wallet, _boosters, out _), Is.False, "one chest per bottle");
            Assert.That(shelf.Current, Is.EqualTo(1));
            Assert.That(shelf.IsLayerFilled(1, 0), Is.True);
            Assert.That(shelf.IsLayerFilled(1, 1), Is.False);
        }

        [Test]
        public void Profile_SavesAndLoadsTheHubState()
        {
            var storage = new InMemorySaveStorage();
            var rules = new EconomyRules();
            var profile = new PlayerProfile(storage, _clock, rules, 30);
            profile.DailyReward.TryClaim(profile.Wallet, profile.Boosters, out _);
            profile.Jar.OnWin();
            profile.Sprint.OnWin(profile.Wallet, profile.Boosters);
            profile.Quests.Report(profile.Quests.Quest(0).Kind);
            profile.Starter.OnLevelWon(StarterOffer.UnlockLevel);
            for (int level = 0; level < SandArtShelf.ChapterSize; level++)
            {
                profile.Progress.Complete(level, 10, 10, 20);
            }

            profile.Shelf.TryClaim(0, profile.Wallet, profile.Boosters, out _);
            profile.Save();

            var loaded = new PlayerProfile(storage, _clock, rules, 30);

            Assert.That(loaded.DailyReward.Claims, Is.EqualTo(1));
            Assert.That(loaded.DailyReward.CanClaim, Is.False);
            Assert.That(loaded.Jar.Coins, Is.EqualTo(SandJar.PerWin));
            Assert.That(loaded.Sprint.Wins, Is.EqualTo(1));
            Assert.That(loaded.Quests.Progress(0), Is.EqualTo(1));
            Assert.That(loaded.Starter.IsOpen, Is.True);
            Assert.That(loaded.Shelf.IsClaimed(0), Is.True);
        }
    }
}
