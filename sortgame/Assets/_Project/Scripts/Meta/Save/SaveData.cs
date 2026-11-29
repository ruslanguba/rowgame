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
        public const int CurrentVersion = 3;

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

        // Version 2: the meta hub (spec 09). Zero / empty means "never" or "nothing yet", so older saves load as is.
        public int dailyClaims;
        public int dailyLastClaimDay;
        public int questDay;
        public List<int> questProgress = new List<int>();
        public List<bool> questClaimed = new List<bool>();
        public bool questBonusClaimed;
        public int jarCoins;
        public int sprintWins;
        public int sprintBest;
        public int dailyLevelLastDay;
        public int dailyLevelStreak;
        public long giftLastTicks;
        public int adCoinsLastDay;
        public long starterOpenedTicks;
        public bool starterPurchased;
        public int shelfClaimed;

        // Version 3: the Sand Season (spec 10). A season number that is not the current one starts a fresh season.
        public int seasonIndex;
        public int seasonPoints;
        public int seasonFreeClaimed;
        public int seasonGoldenClaimed;
        public bool seasonGolden;
    }

    /// <summary>Where the save lives (PlayerPrefs in the game, memory in tests).</summary>
    public interface ISaveStorage
    {
        bool TryLoad(out SaveData data);
        void Save(SaveData data);
        void Clear();
    }
}
