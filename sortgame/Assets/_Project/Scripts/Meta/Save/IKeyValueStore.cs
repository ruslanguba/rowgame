namespace Hourglass.Meta.Save
{
    /// <summary>A persistent string store (PlayerPrefs in the game, a dictionary in tests).</summary>
    public interface IKeyValueStore
    {
        bool TryGet(string key, out string value);

        void Set(string key, string value);

        void Delete(string key);

        /// <summary>Writes pending changes to disk (or IndexedDB on WebGL).</summary>
        void Flush();
    }
}
