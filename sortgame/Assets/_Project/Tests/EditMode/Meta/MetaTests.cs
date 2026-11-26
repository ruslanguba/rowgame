using System;
using Hourglass.Meta;
using Hourglass.Meta.Ads;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Lives;
using Hourglass.Meta.Progress;
using Hourglass.Tests.Fakes;
using NUnit.Framework;

namespace Hourglass.Tests.Meta
{
    public sealed class WalletTests
    {
        [Test]
        public void TrySpend_MoreThanBalance_FailsAndKeepsBalance()
        {
            var wallet = new Wallet(50);

            bool spent = wallet.TrySpend(60);

            Assert.That(spent, Is.False);
            Assert.That(wallet.Coins, Is.EqualTo(50));
        }

        [Test]
        public void Add_RaisesChangedWithNewBalance()
        {
            var wallet = new Wallet(10);
            int reported = -1;
            wallet.CoinsChanged += c => reported = c;

            wallet.Add(5);

            Assert.That(reported, Is.EqualTo(15));
        }
    }

    public sealed class LivesServiceTests
    {
        private static readonly TimeSpan Interval = TimeSpan.FromMinutes(20);

        [Test]
        public void TrySpend_FromFull_StartsRegeneration()
        {
            var clock = new FakeClock();
            var lives = new LivesService(clock, 5, Interval, 5, clock.UtcNow);

            lives.TrySpend();

            Assert.That(lives.Lives, Is.EqualTo(4));
            Assert.That(lives.TimeToNextLife, Is.EqualTo(Interval));
        }

        [Test]
        public void Lives_AfterTwoIntervals_RegainsTwo()
        {
            var clock = new FakeClock();
            var lives = new LivesService(clock, 5, Interval, 5, clock.UtcNow);
            lives.TrySpend();
            lives.TrySpend();
            lives.TrySpend();

            clock.Advance(TimeSpan.FromMinutes(45));

            Assert.That(lives.Lives, Is.EqualTo(4));
            Assert.That(lives.TimeToNextLife, Is.EqualTo(TimeSpan.FromMinutes(15)));
        }

        [Test]
        public void Lives_NeverExceedMax()
        {
            var clock = new FakeClock();
            var lives = new LivesService(clock, 5, Interval, 4, clock.UtcNow);

            clock.Advance(TimeSpan.FromHours(10));

            Assert.That(lives.Lives, Is.EqualTo(5));
            Assert.That(lives.TimeToNextLife, Is.EqualTo(TimeSpan.Zero));
        }

        [Test]
        public void TrySpend_AtZero_Fails()
        {
            var clock = new FakeClock();
            var lives = new LivesService(clock, 5, Interval, 0, clock.UtcNow);

            Assert.That(lives.TrySpend(), Is.False);
        }

        [Test]
        public void ClockGoingBackwards_DoesNotGrantLives()
        {
            var clock = new FakeClock();
            var lives = new LivesService(clock, 5, Interval, 2, clock.UtcNow);

            clock.Advance(TimeSpan.FromHours(-5));

            Assert.That(lives.Lives, Is.EqualTo(2));
        }
    }

    public sealed class ProgressServiceTests
    {
        [TestCase(10, 10, 15, 3)]
        [TestCase(11, 10, 15, 3)]
        [TestCase(12, 10, 15, 2)]
        [TestCase(15, 10, 15, 1)]
        public void RateStars_ByEfficiency(int used, int min, int limit, int expected)
        {
            Assert.That(ProgressService.RateStars(used, min, limit), Is.EqualTo(expected));
        }

        [Test]
        public void Complete_HighestLevel_UnlocksNext()
        {
            var progress = new ProgressService(5, 0, null);

            progress.Complete(0, 5, 5, 8);

            Assert.That(progress.HighestUnlocked, Is.EqualTo(1));
            Assert.That(progress.BestStars(0), Is.EqualTo(3));
        }

        [Test]
        public void Complete_Replay_KeepsBestStars()
        {
            var progress = new ProgressService(5, 1, new[] { 3 });

            progress.Complete(0, 20, 5, 25);

            Assert.That(progress.BestStars(0), Is.EqualTo(3));
            Assert.That(progress.HighestUnlocked, Is.EqualTo(1));
        }
    }

    public sealed class InterstitialPolicyTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        [Test]
        public void ShouldShow_DuringGrace_IsFalse()
        {
            var policy = new InterstitialPolicy(graceLevels: 4, levelsBetween: 3, minInterval: TimeSpan.Zero);
            policy.RecordCompletion();

            Assert.That(policy.ShouldShow(2, Now, false), Is.False);
        }

        [Test]
        public void ShouldShow_AfterGrace_ThenCappedByLevelsBetween()
        {
            var policy = new InterstitialPolicy(graceLevels: 4, levelsBetween: 3, minInterval: TimeSpan.Zero);
            policy.RecordCompletion();
            policy.RecordCompletion();
            Assert.That(policy.ShouldShow(4, Now, false), Is.False, "Only 2 wins this launch.");
            policy.RecordCompletion();
            Assert.That(policy.ShouldShow(4, Now, false), Is.True);
            policy.RecordAdShown(Now, wasInterstitial: true);

            policy.RecordCompletion();
            policy.RecordCompletion();

            Assert.That(policy.ShouldShow(6, Now, false), Is.False);
            policy.RecordCompletion();
            Assert.That(policy.ShouldShow(7, Now, false), Is.True);
        }

        [Test]
        public void ShouldShow_WithinMinInterval_IsFalse()
        {
            var policy = new InterstitialPolicy(0, 1, TimeSpan.FromSeconds(60));
            policy.RecordAdShown(Now, wasInterstitial: false);
            policy.RecordCompletion();

            Assert.That(policy.ShouldShow(5, Now.AddSeconds(30), false), Is.False);
            Assert.That(policy.ShouldShow(5, Now.AddSeconds(61), false), Is.True);
        }

        [Test]
        public void ShouldShow_NoAdsOrContinued_IsFalse()
        {
            var policy = new InterstitialPolicy(0, 1, TimeSpan.Zero) { NoAds = true };
            policy.RecordCompletion();
            Assert.That(policy.ShouldShow(5, Now, false), Is.False);

            policy.NoAds = false;
            Assert.That(policy.ShouldShow(5, Now, continuedThisLevel: true), Is.False);
        }
    }

    public sealed class PlayerProfileTests
    {
        [Test]
        public void NewProfile_StartsWithRulesDefaults()
        {
            var rules = new EconomyRules();
            var profile = new PlayerProfile(new InMemorySaveStorage(), new FakeClock(), rules, 10);

            Assert.That(profile.Wallet.Coins, Is.EqualTo(rules.StartCoins));
            Assert.That(profile.Boosters.Count(BoosterKind.Undo), Is.EqualTo(rules.StartUndo));
            Assert.That(profile.Lives.Lives, Is.EqualTo(rules.MaxLives));
        }

        [Test]
        public void SaveThenLoad_RoundTripsState()
        {
            var storage = new InMemorySaveStorage();
            var clock = new FakeClock();
            var rules = new EconomyRules();
            var first = new PlayerProfile(storage, clock, rules, 10);
            first.Wallet.Add(100);
            first.Progress.Complete(0, 5, 5, 8);
            first.Progress.Complete(1, 9, 5, 9);
            first.Boosters.Add(BoosterKind.Hint, 4);
            first.Lives.TrySpend();
            DateTime anchor = first.Lives.RegenAnchorUtc;
            first.GrantNoAds();

            var second = new PlayerProfile(storage, clock, rules, 10);

            Assert.That(second.Wallet.Coins, Is.EqualTo(rules.StartCoins + 100));
            Assert.That(second.Progress.HighestUnlocked, Is.EqualTo(2));
            Assert.That(second.Progress.BestStars(0), Is.EqualTo(3));
            Assert.That(second.Progress.BestStars(1), Is.EqualTo(1));
            Assert.That(second.Boosters.Count(BoosterKind.Hint), Is.EqualTo(rules.StartHint + 4));
            Assert.That(second.Boosters.Count(BoosterKind.Undo), Is.EqualTo(rules.StartUndo));
            Assert.That(second.Lives.Lives, Is.EqualTo(rules.MaxLives - 1));
            Assert.That(second.Lives.RegenAnchorUtc, Is.EqualTo(anchor));
            Assert.That(second.NoAds, Is.True);
        }

        [Test]
        public void TryBuyBooster_SpendsCoinsAndAddsBooster()
        {
            var rules = new EconomyRules();
            var profile = new PlayerProfile(new InMemorySaveStorage(), new FakeClock(), rules, 10);
            int before = profile.Boosters.Count(BoosterKind.Hint);

            bool bought = profile.TryBuyBooster(BoosterKind.Hint);

            Assert.That(bought, Is.True);
            Assert.That(profile.Boosters.Count(BoosterKind.Hint), Is.EqualTo(before + 1));
            Assert.That(profile.Wallet.Coins, Is.EqualTo(rules.StartCoins - rules.HintPrice));
        }
    }
}
