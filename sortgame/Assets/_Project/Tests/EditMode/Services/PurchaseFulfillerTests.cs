using System;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Services.Iap;
using Hourglass.Tests.Fakes;
using NUnit.Framework;

namespace Hourglass.Tests.Services
{
    public sealed class PurchaseFulfillerTests
    {
        private FakeClock _clock;
        private InMemorySaveStorage _storage;
        private PlayerProfile _profile;
        private PurchaseFulfiller _fulfiller;

        [SetUp]
        public void SetUp()
        {
            _clock = new FakeClock { UtcNow = new DateTime(2026, 3, 10, 10, 0, 0, DateTimeKind.Utc) };
            _storage = new InMemorySaveStorage();
            _profile = new PlayerProfile(_storage, _clock, new EconomyRules(), 30);
            _fulfiller = new PurchaseFulfiller(_profile);
        }

        [Test]
        public void SandJar_BelowTheThreshold_IsRefused()
        {
            _profile.Jar.OnWin();
            int coins = _profile.Wallet.Coins;
            int saves = _storage.SaveCount;

            Assert.That(_fulfiller.Fulfill(IapProducts.SandJar), Is.False);
            Assert.That(_storage.SaveCount, Is.EqualTo(saves), "a refused purchase saves nothing");
            Assert.That(_profile.Wallet.Coins, Is.EqualTo(coins));
            Assert.That(_profile.Jar.Coins, Is.EqualTo(SandJar.PerWin), "the jar keeps its coins");
        }

        [Test]
        public void SandJar_FromTheThreshold_PaysEverythingAndSaves()
        {
            while (!_profile.Jar.CanBreak)
            {
                _profile.Jar.OnWin();
            }

            int jar = _profile.Jar.Coins;
            int coins = _profile.Wallet.Coins;

            Assert.That(_fulfiller.Fulfill(IapProducts.SandJar), Is.True);
            Assert.That(_profile.Wallet.Coins, Is.EqualTo(coins + jar));
            Assert.That(_profile.Jar.Coins, Is.Zero);
            var loaded = new PlayerProfile(_storage, _clock, new EconomyRules(), 30);
            Assert.That(loaded.Wallet.Coins, Is.EqualTo(coins + jar), "the purchase is saved at once");
        }

        [Test]
        public void StarterPack_NotOpen_IsRefused()
        {
            Assert.That(_fulfiller.Fulfill(IapProducts.StarterPack), Is.False);
        }

        [Test]
        public void StarterPack_GrantsOnce()
        {
            _profile.Starter.OnLevelWon(StarterOffer.UnlockLevel);
            int coins = _profile.Wallet.Coins;
            int hints = _profile.Boosters.Count(BoosterKind.Hint);

            Assert.That(_fulfiller.Fulfill(IapProducts.StarterPack), Is.True);
            Assert.That(_profile.Wallet.Coins, Is.EqualTo(coins + StarterOffer.Contents.Coins));
            Assert.That(_profile.Boosters.Count(BoosterKind.Hint), Is.EqualTo(hints + StarterOffer.Contents.Hint));
            Assert.That(_fulfiller.Fulfill(IapProducts.StarterPack), Is.False, "a one-time offer");
        }

        [Test]
        public void StoreItems_ExcludeTheCardOnlyProducts()
        {
            Assert.That(IapProducts.IsStoreItem(IapProducts.SandJar), Is.False);
            Assert.That(IapProducts.IsStoreItem(IapProducts.StarterPack), Is.False);
            Assert.That(IapProducts.IsStoreItem(IapProducts.CoinsSmall), Is.True);
        }
    }
}
