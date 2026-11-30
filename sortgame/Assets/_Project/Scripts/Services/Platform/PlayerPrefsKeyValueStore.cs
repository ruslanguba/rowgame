using Hourglass.Meta.Save;
using UnityEngine;

namespace Hourglass.Services.Platform
{
    /// <summary>PlayerPrefs as a string store (the registry on Windows, IndexedDB on WebGL).</summary>
    public sealed class PlayerPrefsKeyValueStore : IKeyValueStore
    {
        public bool TryGet(string key, out string value)
        {
            value = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            return value != null;
        }

        public void Set(string key, string value) => PlayerPrefs.SetString(key, value);

        public void Delete(string key) => PlayerPrefs.DeleteKey(key);

        public void Flush() => PlayerPrefs.Save();
    }
}
