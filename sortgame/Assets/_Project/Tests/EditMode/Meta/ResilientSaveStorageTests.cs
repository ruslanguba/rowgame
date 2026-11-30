using Hourglass.Meta;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Save;
using Hourglass.Services.Platform;
using Hourglass.Tests.Fakes;
using NUnit.Framework;

namespace Hourglass.Tests.Meta
{
    public sealed class ResilientSaveStorageTests
    {
        private InMemoryKeyValueStore _store;
        private ResilientSaveStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _store = new InMemoryKeyValueStore();
            _storage = new ResilientSaveStorage(_store, new JsonSaveSerializer());
        }

        [Test]
        public void TryLoad_NothingSaved_IsFresh()
        {
            bool loaded = _storage.TryLoad(out SaveData data);

            Assert.That(loaded, Is.False);
            Assert.That(data, Is.Null);
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Fresh));
        }

        [Test]
        public void SaveThenLoad_RoundTripsFromThePrimaryAndFlushes()
        {
            _storage.Save(new SaveData { coins = 120 });

            bool loaded = _storage.TryLoad(out SaveData data);

            Assert.That(loaded, Is.True);
            Assert.That(data.coins, Is.EqualTo(120));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Primary));
            Assert.That(_store.Flushes, Is.GreaterThan(0));
        }

        [Test]
        public void TryLoad_DamagedPrimary_LoadsThePreviousSaveAndKeepsTheDamagedOneAside()
        {
            _storage.Save(new SaveData { coins = 100 });
            _storage.Save(new SaveData { coins = 200 });
            string damaged = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);
            _store.Values[ResilientSaveStorage.PrimaryKey] = damaged;

            bool loaded = _storage.TryLoad(out SaveData data);

            Assert.That(loaded, Is.True);
            Assert.That(data.coins, Is.EqualTo(100));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Backup));
            Assert.That(_store.Values[ResilientSaveStorage.UnreadableKey], Is.EqualTo(damaged));
        }

        [Test]
        public void Save_OverADamagedPrimary_KeepsTheGoodBackup()
        {
            _storage.Save(new SaveData { coins = 100 });
            _storage.Save(new SaveData { coins = 200 });
            string backup = _store.Values[ResilientSaveStorage.BackupKey];
            _store.Values[ResilientSaveStorage.PrimaryKey] = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);

            _storage.Save(new SaveData { coins = 300 });

            Assert.That(_store.Values[ResilientSaveStorage.BackupKey], Is.EqualTo(backup));
        }

        [Test]
        public void TryLoad_EverySlotDamaged_IsUnreadableAndKeepsTheSaveAside()
        {
            _storage.Save(new SaveData { coins = 100 });
            _storage.Save(new SaveData { coins = 200 });
            string primary = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);
            _store.Values[ResilientSaveStorage.PrimaryKey] = primary;
            _store.Values[ResilientSaveStorage.BackupKey] = Damage(_store.Values[ResilientSaveStorage.BackupKey]);

            bool loaded = _storage.TryLoad(out SaveData data);

            Assert.That(loaded, Is.False);
            Assert.That(data, Is.Null);
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Unreadable));
            Assert.That(_store.Values[ResilientSaveStorage.UnreadableKey], Is.EqualTo(primary));
        }

        [Test]
        public void TryLoad_TruncatedRecord_FailsTheChecksum()
        {
            _storage.Save(new SaveData { coins = 100 });
            string record = _store.Values[ResilientSaveStorage.PrimaryKey];
            _store.Values[ResilientSaveStorage.PrimaryKey] = record.Substring(0, record.Length - 10);

            Assert.That(_storage.TryLoad(out _), Is.False);
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Unreadable));
        }

        [Test]
        public void TryLoad_LegacySave_IsMigratedAndDeletedOnlyOnceABackupExists()
        {
            _store.Values[ResilientSaveStorage.LegacyKey] = Json(new SaveData { coins = 77, version = 2 });

            bool loaded = _storage.TryLoad(out SaveData data);
            _storage.Save(data);
            bool legacyAfterFirstSave = _store.Values.ContainsKey(ResilientSaveStorage.LegacyKey);
            _storage.Save(data);

            Assert.That(loaded, Is.True);
            Assert.That(data.coins, Is.EqualTo(77));
            Assert.That(data.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Legacy));
            Assert.That(legacyAfterFirstSave, Is.True, "the first migrated record is the only copy; the legacy one must stay");
            Assert.That(_store.Values.ContainsKey(ResilientSaveStorage.LegacyKey), Is.False);
        }

        [Test]
        public void TryLoad_LegacyAndADamagedFirstMigratedSave_FallsBackToTheLegacy()
        {
            _store.Values[ResilientSaveStorage.LegacyKey] = Json(new SaveData { coins = 77 });
            _storage.TryLoad(out SaveData data);
            _storage.Save(data);
            _store.Values[ResilientSaveStorage.PrimaryKey] = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);

            bool loaded = _storage.TryLoad(out SaveData again);

            Assert.That(loaded, Is.True);
            Assert.That(again.coins, Is.EqualTo(77));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Backup));
        }

        [Test]
        public void Downgrade_NewerSaveIsHeldAndSurvivesSavesOfTheOlderBuild()
        {
            // What a newer build leaves behind: both slots in its format.
            string newest = SaveRecord.Wrap(Json(new SaveData { coins = 950, version = SaveData.CurrentVersion + 1 }));
            _store.Values[ResilientSaveStorage.PrimaryKey] = newest;
            _store.Values[ResilientSaveStorage.BackupKey] = SaveRecord.Wrap(Json(new SaveData { coins = 900, version = SaveData.CurrentVersion + 1 }));

            bool loaded = _storage.TryLoad(out _);
            _storage.Save(new SaveData { coins = 1 });
            _storage.Save(new SaveData { coins = 2 });

            Assert.That(loaded, Is.False);
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.NewerVersion));
            Assert.That(_store.Values[ResilientSaveStorage.NewerKey], Is.EqualTo(newest));
            Assert.That(_store.Values.ContainsKey(ResilientSaveStorage.UnreadableKey), Is.False, "a newer save is not damage");
        }

        [Test]
        public void Upgrade_HeldSaveReadableAgain_IsLoadedAndBecomesThePrimary()
        {
            _storage.Save(new SaveData { coins = 2 });
            _store.Values[ResilientSaveStorage.NewerKey] = SaveRecord.Wrap(Json(new SaveData { coins = 950 }));

            bool loaded = _storage.TryLoad(out SaveData data);
            _storage.Save(data);
            var reloaded = new ResilientSaveStorage(_store, new JsonSaveSerializer());
            reloaded.TryLoad(out SaveData after);

            Assert.That(loaded, Is.True);
            Assert.That(data.coins, Is.EqualTo(950));
            Assert.That(_store.Values.ContainsKey(ResilientSaveStorage.NewerKey), Is.False);
            Assert.That(after.coins, Is.EqualTo(950));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.HeldRestored));
            Assert.That(reloaded.LastLoad, Is.EqualTo(SaveLoadOutcome.Primary));
        }

        [Test]
        public void Save_OverANewerPrimary_DoesNotPutItInTheBackup()
        {
            _storage.Save(new SaveData { coins = 100 });
            _storage.Save(new SaveData { coins = 200 });
            string backup = _store.Values[ResilientSaveStorage.BackupKey];
            _store.Values[ResilientSaveStorage.PrimaryKey] = SaveRecord.Wrap(Json(new SaveData { coins = 950, version = SaveData.CurrentVersion + 1 }));

            _storage.TryLoad(out SaveData data);
            _store.Values.Remove(ResilientSaveStorage.NewerKey); // only the backup rule is under test here
            _storage.Save(new SaveData { coins = 1 });

            Assert.That(data.coins, Is.EqualTo(100));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.NewerVersion));
            Assert.That(_store.Values[ResilientSaveStorage.BackupKey], Is.EqualTo(backup));
        }

        [Test]
        public void SetAside_KeepsTheFirstUnreadableSave()
        {
            _storage.Save(new SaveData { coins = 100 });
            _storage.Save(new SaveData { coins = 200 });
            string first = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);
            _store.Values[ResilientSaveStorage.PrimaryKey] = first;
            _storage.TryLoad(out _);
            _storage.Save(new SaveData { coins = 300 });
            _store.Values[ResilientSaveStorage.PrimaryKey] = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);

            _storage.TryLoad(out _);

            Assert.That(_store.Values[ResilientSaveStorage.UnreadableKey], Is.EqualTo(first));
        }

        [Test]
        public void Clear_RemovesEverySlot()
        {
            _storage.Save(new SaveData());
            _storage.Save(new SaveData());
            _store.Values[ResilientSaveStorage.UnreadableKey] = "x";
            _store.Values[ResilientSaveStorage.NewerKey] = "y";
            _store.Values[ResilientSaveStorage.LegacyKey] = "{}";

            _storage.Clear();

            Assert.That(_store.Values, Is.Empty);
        }

        [Test]
        public void Profile_OverADamagedSave_ContinuesFromTheBackup()
        {
            var clock = new FakeClock();
            var rules = new EconomyRules();
            var first = new PlayerProfile(_storage, clock, rules, 10);
            first.Wallet.Add(500);
            first.Save();
            first.Wallet.Add(1);
            first.Save();
            _store.Values[ResilientSaveStorage.PrimaryKey] = Damage(_store.Values[ResilientSaveStorage.PrimaryKey]);

            var second = new PlayerProfile(_storage, clock, rules, 10);

            Assert.That(second.Wallet.Coins, Is.EqualTo(rules.StartCoins + 500));
            Assert.That(_storage.LastLoad, Is.EqualTo(SaveLoadOutcome.Backup));
        }

        private static string Json(SaveData data) => new JsonSaveSerializer().Serialize(data);

        /// <summary>One flipped character in the payload, as bit rot leaves it (truncation has its own test).</summary>
        private static string Damage(string record)
        {
            char[] chars = record.ToCharArray();
            int middle = chars.Length / 2;
            chars[middle] = chars[middle] == '1' ? '2' : '1';
            return new string(chars);
        }
    }
}
