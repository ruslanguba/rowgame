using System.Collections.Generic;
using Hourglass.Meta.Save;

namespace Hourglass.Tests.Fakes
{
    /// <summary>A dictionary standing in for PlayerPrefs; counts flushes so tests can see a write reached "disk".</summary>
    public sealed class InMemoryKeyValueStore : IKeyValueStore
    {
        public Dictionary<string, string> Values { get; } = new Dictionary<string, string>();
        public int Flushes { get; private set; }

        public bool TryGet(string key, out string value) => Values.TryGetValue(key, out value);

        public void Set(string key, string value) => Values[key] = value;

        public void Delete(string key) => Values.Remove(key);

        public void Flush() => Flushes++;
    }
}
