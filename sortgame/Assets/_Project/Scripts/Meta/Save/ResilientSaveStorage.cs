using System;

namespace Hourglass.Meta.Save
{
    /// <summary>
    /// A save that survives a damaged value and a downgrade (D27).
    /// - Every save is a checksummed record (<see cref="SaveRecord"/>). The save it replaces becomes the backup when
    ///   this build can read it, so a damaged latest save costs at most the last change.
    /// - A save written by a newer build is never loaded and never overwritten. It is held in its own slot and loaded
    ///   again once a build that can read it starts.
    /// - A save nothing can read is kept aside for support (the first one found stays).
    /// - The pre-checksum key is read when nothing newer is readable. It is deleted only once an intact backup exists.
    /// What it does not cover: on WebGL, Unity keeps all PlayerPrefs in one file synced to IndexedDB, so a failed
    /// sync loses the latest changes of every slot together (not measured here; see D27).
    /// </summary>
    public sealed class ResilientSaveStorage : ISaveStorage
    {
        public const string PrimaryKey = "hourglass.save.primary";
        public const string BackupKey = "hourglass.save.backup";
        public const string NewerKey = "hourglass.save.newer";
        public const string UnreadableKey = "hourglass.save.unreadable";
        public const string LegacyKey = "hourglass.save.v1";

        private readonly IKeyValueStore _store;
        private readonly ISaveSerializer _serializer;
        private bool _loadedHeld;

        public ResilientSaveStorage(IKeyValueStore store, ISaveSerializer serializer)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _serializer = serializer ?? throw new ArgumentNullException(nameof(serializer));
        }

        public SaveLoadOutcome LastLoad { get; private set; }

        public bool TryLoad(out SaveData data)
        {
            _loadedHeld = TryReadRecord(Get(NewerKey), out data);
            if (_loadedHeld)
            {
                return Loaded(SaveLoadOutcome.HeldRestored); // back on a build that can read the held save
            }

            string primary = Get(PrimaryKey);
            string backup = Get(BackupKey);
            string legacy = Get(LegacyKey);
            bool newer = HoldIfNewer(primary) | HoldIfNewer(backup); // both checked: the first newer one is held
            if (TryReadRecord(primary, out data))
            {
                return Loaded(SaveLoadOutcome.Primary);
            }

            if (TryReadRecord(backup, out data))
            {
                SetAsideIfDamaged(primary);
                return Loaded(newer ? SaveLoadOutcome.NewerVersion : SaveLoadOutcome.Backup);
            }

            if (TryReadPayload(legacy, out data))
            {
                SetAsideIfDamaged(primary);
                // After a damaged first migrated record the legacy copy is a backup restore, and is reported as one.
                SaveLoadOutcome fallback = primary != null ? SaveLoadOutcome.Backup : SaveLoadOutcome.Legacy;
                return Loaded(newer ? SaveLoadOutcome.NewerVersion : fallback);
            }

            LastLoad = newer ? SaveLoadOutcome.NewerVersion : NothingReadable(primary ?? backup ?? legacy);
            return false;
        }

        public void Save(SaveData data)
        {
            string current = Get(PrimaryKey);
            HoldIfNewer(current);
            // Only a save this build can read becomes the backup: a damaged or newer one must never push out the
            // last good copy (a newer one is held instead).
            if (TryReadRecord(current, out _))
            {
                _store.Set(BackupKey, current);
            }

            _store.Set(PrimaryKey, SaveRecord.Wrap(_serializer.Serialize(data)));
            if (_loadedHeld)
            {
                _store.Delete(NewerKey); // the held save is the primary now
                _loadedHeld = false;
            }

            if (SaveRecord.TryUnwrap(Get(BackupKey), out _))
            {
                _store.Delete(LegacyKey); // two intact copies exist; the legacy one is no longer needed
            }

            _store.Flush();
        }

        public void Clear()
        {
            foreach (string key in new[] { PrimaryKey, BackupKey, NewerKey, UnreadableKey, LegacyKey })
            {
                _store.Delete(key);
            }

            _store.Flush();
        }

        private string Get(string key) => _store.TryGet(key, out string value) ? value : null;

        private bool Loaded(SaveLoadOutcome outcome)
        {
            LastLoad = outcome;
            return true;
        }

        private bool TryReadRecord(string record, out SaveData data)
        {
            data = null;
            return SaveRecord.TryUnwrap(record, out string payload) && TryReadPayload(payload, out data);
        }

        /// <summary>Parses a payload and brings an older version up to date; a newer version is refused.</summary>
        private bool TryReadPayload(string payload, out SaveData data)
        {
            data = payload == null ? null : _serializer.Deserialize(payload);
            if (data == null || data.version > SaveData.CurrentVersion)
            {
                data = null;
                return false;
            }

            // Fields added in later versions default to "never" or "nothing yet" (see SaveData), so an older save
            // only needs its version raised.
            data.version = SaveData.CurrentVersion;
            return true;
        }

        /// <summary>An intact record from a newer build goes to the held slot (if it is empty); true when it was newer.</summary>
        private bool HoldIfNewer(string record)
        {
            if (!SaveRecord.TryUnwrap(record, out string payload))
            {
                return false;
            }

            SaveData data = _serializer.Deserialize(payload);
            if (data == null || data.version <= SaveData.CurrentVersion)
            {
                return false;
            }

            if (!_store.TryGet(NewerKey, out _))
            {
                _store.Set(NewerKey, record);
                _store.Flush();
            }

            return true;
        }

        /// <summary>Fresh when nothing was stored; otherwise the first slot found is kept aside as unreadable.</summary>
        private SaveLoadOutcome NothingReadable(string firstPresent)
        {
            if (firstPresent == null)
            {
                return SaveLoadOutcome.Fresh;
            }

            SetAside(firstPresent);
            return SaveLoadOutcome.Unreadable;
        }

        private void SetAsideIfDamaged(string record)
        {
            if (record != null && !SaveRecord.TryUnwrap(record, out _))
            {
                SetAside(record);
            }
        }

        /// <summary>Keeps an unreadable save for support; the first one stays, later ones do not replace it.</summary>
        private void SetAside(string raw)
        {
            if (raw == null || _store.TryGet(UnreadableKey, out _))
            {
                return;
            }

            _store.Set(UnreadableKey, raw);
            _store.Flush();
        }
    }
}
