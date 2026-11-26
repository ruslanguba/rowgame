using Hourglass.Meta.Save;

namespace Hourglass.Tests.Fakes
{
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        public SaveData Stored { get; private set; }
        public int SaveCount { get; private set; }

        public bool TryLoad(out SaveData data)
        {
            data = Stored;
            return Stored != null;
        }

        public void Save(SaveData data)
        {
            Stored = data;
            SaveCount++;
        }

        public void Clear() => Stored = null;
    }
}
