using System;
using Hourglass.Meta.Save;
using Hourglass.Meta.Time;
using UnityEngine;

namespace Hourglass.Services.Platform
{
    /// <summary>System clock with a debug offset, so the debug panel can fast-forward life regeneration.</summary>
    public sealed class DebuggableClock : IClock
    {
        public TimeSpan Offset { get; set; }

        public DateTime UtcNow => DateTime.UtcNow + Offset;
    }

    /// <summary>Saves the profile as JSON in PlayerPrefs (IndexedDB-backed on WebGL).</summary>
    public sealed class PlayerPrefsSaveStorage : ISaveStorage
    {
        private const string Key = "hourglass.save.v1";

        public bool TryLoad(out SaveData data)
        {
            data = null;
            if (!PlayerPrefs.HasKey(Key))
            {
                return false;
            }

            try
            {
                data = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(Key));
                return data != null;
            }
            catch (ArgumentException exception)
            {
                Debug.LogError($"[{nameof(PlayerPrefsSaveStorage)}] Corrupt save ignored: {exception.Message}");
                return false;
            }
        }

        public void Save(SaveData data)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(data));
            PlayerPrefs.Save();
        }

        public void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }
    }

    public enum HapticKind
    {
        Light = 0,
        Medium = 1,
        Success = 2,
        Failure = 3
    }

    /// <summary>Haptics facade; real vibration needs a native plugin, which is out of scope.</summary>
    public interface IHaptics
    {
        bool Enabled { get; set; }
        void Play(HapticKind kind);
        event Action<HapticKind> Played;
    }

    /// <summary>Stub: records the request (visible in the debug panel) instead of vibrating.</summary>
    public sealed class StubHaptics : IHaptics
    {
        public bool Enabled { get; set; } = true;

        public event Action<HapticKind> Played;

        public void Play(HapticKind kind)
        {
            if (Enabled)
            {
                Played?.Invoke(kind);
            }
        }
    }
}
