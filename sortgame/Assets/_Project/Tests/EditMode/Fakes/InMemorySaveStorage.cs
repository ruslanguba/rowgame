using Hourglass.Meta.Save;
using UnityEngine;

namespace Hourglass.Tests.Fakes
{
    /// <summary>
    /// Keeps the save as a JSON string produced by JsonUtility, like the production storage, so round-trip
    /// tests exercise real serialization (lists, longs) instead of sharing an object reference.
    /// </summary>
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        public string Json { get; private set; }
        public int SaveCount { get; private set; }
        public SaveLoadOutcome LastLoad { get; private set; }

        public bool TryLoad(out SaveData data)
        {
            data = Json == null ? null : JsonUtility.FromJson<SaveData>(Json);
            LastLoad = data != null ? SaveLoadOutcome.Primary : SaveLoadOutcome.Fresh;
            return data != null;
        }

        public void Save(SaveData data)
        {
            Json = JsonUtility.ToJson(data);
            SaveCount++;
        }

        public void Clear() => Json = null;
    }
}
