using System;
using System.Collections.Generic;

namespace Hourglass.Meta.Save
{
    /// <summary>
    /// Persisted player state. A serialization DTO: public fields are deliberate here (JsonUtility and similar
    /// serializers read fields), which is the one exception to the no-public-fields rule.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int coins;
        public int undo;
        public int extraGlass;
        public int hint;
        public int lives;
        public long livesAnchorTicks;
        public int highestUnlocked;
        public List<int> bestStars = new List<int>();
        public bool noAds;
        public bool tutorialSeen;
        public int sessionCount;
    }

    /// <summary>Where the save lives (PlayerPrefs in the game, memory in tests).</summary>
    public interface ISaveStorage
    {
        bool TryLoad(out SaveData data);
        void Save(SaveData data);
        void Clear();
    }
}
