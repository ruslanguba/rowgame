using System;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Lives;
using Hourglass.Meta.Progress;
using Hourglass.Meta.Save;
using Hourglass.Meta.Time;

namespace Hourglass.Meta
{
    /// <summary>
    /// The player's meta state, loaded once and saved after every change that matters (win, purchase, spend).
    /// Owns the wallet, boosters, lives and progress so they are persisted together.
    /// </summary>
    public sealed class PlayerProfile
    {
        private readonly ISaveStorage _storage;

        public Wallet Wallet { get; }
        public BoosterInventory Boosters { get; }
        public LivesService Lives { get; }
        public ProgressService Progress { get; }
        public EconomyRules Rules { get; }
        public bool NoAds { get; private set; }
        public bool TutorialSeen { get; set; }
        public int SessionCount { get; private set; }
        public bool IsFirstSession => SessionCount <= 1;

        // The meta hub (spec 09).
        public DayClock Days { get; }
        public DailyRewardCalendar DailyReward { get; }
        public DailyQuests Quests { get; }
        public SandJar Jar { get; }
        public SandSprint Sprint { get; }
        public DailyLevel DailyLevel { get; }
        public FreeGifts Gifts { get; }
        public StarterOffer Starter { get; }
        public SandArtShelf Shelf { get; }
        public SeasonPass Season { get; }

        /// <summary>Raised when No-Ads is granted.</summary>
        public event Action NoAdsGranted;

        /// <param name="utcOffset">The device's offset from UTC, so a "day" is the player's local day.</param>
        public PlayerProfile(ISaveStorage storage, IClock clock, EconomyRules rules, int levelCount, TimeSpan utcOffset = default)
        {
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (!storage.TryLoad(out SaveData data) || data == null)
            {
                data = CreateDefault(rules, clock);
            }

            Wallet = new Wallet(data.coins);
            Boosters = new BoosterInventory();
            Boosters.Set(BoosterKind.Undo, data.undo);
            Boosters.Set(BoosterKind.ExtraGlass, data.extraGlass);
            Boosters.Set(BoosterKind.Hint, data.hint);
            Lives = new LivesService(clock, rules.MaxLives, TimeSpan.FromMinutes(rules.LifeRefillMinutes),
                data.lives, new DateTime(data.livesAnchorTicks, DateTimeKind.Utc));
            Progress = new ProgressService(levelCount, data.highestUnlocked, data.bestStars);
            NoAds = data.noAds;
            TutorialSeen = data.tutorialSeen;
            SessionCount = data.sessionCount;

            Days = new DayClock(clock, utcOffset);
            DailyReward = new DailyRewardCalendar(Days, data.dailyClaims, data.dailyLastClaimDay);
            Quests = new DailyQuests(Days, data.questDay, data.questProgress, data.questClaimed, data.questBonusClaimed);
            Jar = new SandJar(data.jarCoins);
            Sprint = new SandSprint(data.sprintWins, data.sprintBest);
            DailyLevel = new DailyLevel(Days, data.dailyLevelLastDay, data.dailyLevelStreak);
            Gifts = new FreeGifts(Days, new DateTime(data.giftLastTicks, DateTimeKind.Utc), data.adCoinsLastDay);
            Starter = new StarterOffer(clock, data.starterOpenedTicks == 0 ? default : new DateTime(data.starterOpenedTicks, DateTimeKind.Utc),
                data.starterPurchased);
            Shelf = new SandArtShelf(Progress, data.shelfClaimed);
            Season = new SeasonPass(Days, data.seasonIndex, data.seasonPoints, data.seasonFreeClaimed, data.seasonGoldenClaimed,
                data.seasonGolden);
        }

        /// <summary>Counts a new app session (call once at startup) and saves.</summary>
        public void BeginSession()
        {
            SessionCount++;
            Save();
        }

        public void GrantNoAds()
        {
            NoAds = true;
            Save();
            NoAdsGranted?.Invoke();
        }

        /// <summary>Buys one booster for coins.</summary>
        public bool TryBuyBooster(BoosterKind kind)
        {
            if (!Wallet.TrySpend(Rules.PriceOf(kind)))
            {
                return false;
            }

            Boosters.Add(kind, 1);
            Save();
            return true;
        }

        public void Save()
        {
            var data = new SaveData
            {
                coins = Wallet.Coins,
                undo = Boosters.Count(BoosterKind.Undo),
                extraGlass = Boosters.Count(BoosterKind.ExtraGlass),
                hint = Boosters.Count(BoosterKind.Hint),
                lives = Lives.StoredLives,
                livesAnchorTicks = Lives.RegenAnchorUtc.Ticks,
                highestUnlocked = Progress.HighestUnlocked,
                bestStars = new System.Collections.Generic.List<int>(Progress.AllBestStars),
                noAds = NoAds,
                tutorialSeen = TutorialSeen,
                sessionCount = SessionCount,
                dailyClaims = DailyReward.Claims,
                dailyLastClaimDay = DailyReward.LastClaimDay,
                questDay = Quests.Day,
                questProgress = new System.Collections.Generic.List<int>(Quests.RawProgress),
                questClaimed = new System.Collections.Generic.List<bool>(Quests.RawClaimed),
                questBonusClaimed = Quests.BonusClaimed,
                jarCoins = Jar.Coins,
                sprintWins = Sprint.Wins,
                sprintBest = Sprint.Best,
                dailyLevelLastDay = DailyLevel.LastSolvedDay,
                dailyLevelStreak = DailyLevel.Streak,
                giftLastTicks = Gifts.LastGiftUtc.Ticks,
                adCoinsLastDay = Gifts.LastAdDay,
                starterOpenedTicks = Starter.OpenedUtc == default ? 0 : Starter.OpenedUtc.Ticks,
                starterPurchased = Starter.Purchased,
                shelfClaimed = Shelf.ClaimedMask,
                seasonIndex = Season.Season,
                seasonPoints = Season.Points,
                seasonFreeClaimed = Season.FreeClaimedMask,
                seasonGoldenClaimed = Season.GoldenClaimedMask,
                seasonGolden = Season.HasGolden
            };
            _storage.Save(data);
        }

        private static SaveData CreateDefault(EconomyRules rules, IClock clock) => new SaveData
        {
            coins = rules.StartCoins,
            undo = rules.StartUndo,
            extraGlass = rules.StartExtraGlass,
            hint = rules.StartHint,
            lives = rules.MaxLives,
            livesAnchorTicks = clock.UtcNow.Ticks
        };
    }
}
