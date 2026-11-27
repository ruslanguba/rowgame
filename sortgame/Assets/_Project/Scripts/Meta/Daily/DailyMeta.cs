using System;
using System.Collections.Generic;
using Hourglass.Core.Levels;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Time;

namespace Hourglass.Meta.Daily
{
    /// <summary>
    /// The local calendar day as a number (days since 2020-01-01). The device's UTC offset is injected, so tests
    /// do not depend on the machine's time zone. Day 0 never occurs in play, so 0 doubles as "never".
    /// </summary>
    public sealed class DayClock
    {
        private static readonly DateTime Epoch = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private readonly IClock _clock;
        private readonly TimeSpan _offset;

        public DayClock(IClock clock, TimeSpan utcOffset)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _offset = utcOffset;
        }

        public IClock Clock => _clock;

        public int Today => (int)Math.Floor((_clock.UtcNow + _offset - Epoch).TotalDays);

        /// <summary>Time until the next local midnight.</summary>
        public TimeSpan UntilTomorrow
        {
            get
            {
                DateTime local = _clock.UtcNow + _offset;
                return local.Date.AddDays(1) - local;
            }
        }
    }

    /// <summary>Coins and boosters granted together.</summary>
    public readonly struct Reward
    {
        public int Coins { get; }
        public int Undo { get; }
        public int ExtraGlass { get; }
        public int Hint { get; }

        public Reward(int coins, int undo = 0, int extraGlass = 0, int hint = 0)
        {
            Coins = coins;
            Undo = undo;
            ExtraGlass = extraGlass;
            Hint = hint;
        }

        public bool IsEmpty => Coins == 0 && Undo == 0 && ExtraGlass == 0 && Hint == 0;

        public void GrantTo(Wallet wallet, BoosterInventory boosters)
        {
            if (Coins > 0)
            {
                wallet.Add(Coins);
            }

            if (Undo > 0) boosters.Add(BoosterKind.Undo, Undo);
            if (ExtraGlass > 0) boosters.Add(BoosterKind.ExtraGlass, ExtraGlass);
            if (Hint > 0) boosters.Add(BoosterKind.Hint, Hint);
        }

        public override string ToString()
        {
            var parts = new List<string>();
            if (Coins > 0) parts.Add($"{Coins} coins");
            if (Undo > 0) parts.Add($"{Undo} Undo");
            if (ExtraGlass > 0) parts.Add($"{ExtraGlass} Glass");
            if (Hint > 0) parts.Add($"{Hint} Hint");
            return string.Join(" + ", parts);
        }
    }

    /// <summary>
    /// Seven-day login calendar. One claim per local day; a missed day pauses the calendar (it never resets);
    /// after day 7 it starts over. A clock moved backwards never opens a second claim.
    /// </summary>
    public sealed class DailyRewardCalendar
    {
        public static readonly Reward[] Days =
        {
            new Reward(50),
            new Reward(0, undo: 1),
            new Reward(80),
            new Reward(0, hint: 1),
            new Reward(120),
            new Reward(0, extraGlass: 1),
            new Reward(300, 1, 1, 1) // day 7: the chest
        };

        private readonly DayClock _days;

        public int Claims { get; private set; }
        public int LastClaimDay { get; private set; }

        public DailyRewardCalendar(DayClock days, int claims, int lastClaimDay)
        {
            _days = days;
            Claims = Math.Max(0, claims);
            LastClaimDay = Math.Max(0, lastClaimDay);
        }

        /// <summary>0-based day of the 7-day cycle that the next claim pays.</summary>
        public int NextIndex => Claims % Days.Length;

        public bool CanClaim => _days.Today > LastClaimDay;

        public bool TryClaim(Wallet wallet, BoosterInventory boosters, out Reward reward)
        {
            reward = default;
            if (!CanClaim)
            {
                return false;
            }

            reward = Days[NextIndex];
            reward.GrantTo(wallet, boosters);
            Claims++;
            LastClaimDay = _days.Today;
            return true;
        }
    }

    public enum QuestKind
    {
        Pours = 0,
        Flips = 1,
        Wins = 2,
        ThreeStarWins = 3,
        CompletedGlasses = 4,
        BoostersUsed = 5
    }

    public sealed class QuestDefinition
    {
        public QuestKind Kind { get; }
        public int Target { get; }
        public int Coins { get; }
        public string Text { get; }

        public QuestDefinition(QuestKind kind, int target, int coins, string text)
        {
            Kind = kind;
            Target = target;
            Coins = coins;
            Text = text;
        }
    }

    /// <summary>
    /// Three quests a day, picked from the pool by the date (everyone gets the same three), each with its own
    /// reward, plus a bonus once all three are claimed. Progress resets with the day.
    /// </summary>
    public sealed class DailyQuests
    {
        public const int PerDay = 3;
        public const int AllDoneBonus = 100;

        public static readonly QuestDefinition[] Pool =
        {
            new QuestDefinition(QuestKind.Pours, 30, 60, "Pour sand 30 times"),
            new QuestDefinition(QuestKind.Flips, 3, 60, "Flip a glass 3 times"),
            new QuestDefinition(QuestKind.Wins, 3, 80, "Win 3 levels"),
            new QuestDefinition(QuestKind.ThreeStarWins, 2, 90, "Win 2 levels with 3 stars"),
            new QuestDefinition(QuestKind.CompletedGlasses, 12, 60, "Fill 12 glasses"),
            new QuestDefinition(QuestKind.BoostersUsed, 2, 50, "Use 2 boosters")
        };

        private readonly DayClock _days;
        private readonly int[] _quests = new int[PerDay];
        private readonly int[] _progress = new int[PerDay];
        private readonly bool[] _claimed = new bool[PerDay];

        public int Day { get; private set; }
        public bool BonusClaimed { get; private set; }

        public DailyQuests(DayClock days, int day, IReadOnlyList<int> progress, IReadOnlyList<bool> claimed, bool bonusClaimed)
        {
            _days = days;
            Day = day;
            Pick(day, _quests);
            for (int i = 0; i < PerDay; i++)
            {
                _progress[i] = progress != null && i < progress.Count ? progress[i] : 0;
                _claimed[i] = claimed != null && i < claimed.Count && claimed[i];
            }

            BonusClaimed = bonusClaimed;
            Refresh();
        }

        public QuestDefinition Quest(int slot) => Pool[_quests[slot]];
        public int Progress(int slot) => Math.Min(_progress[slot], Quest(slot).Target);
        public bool IsDone(int slot) => _progress[slot] >= Quest(slot).Target;
        public bool IsClaimed(int slot) => _claimed[slot];
        public bool AllClaimed => _claimed[0] && _claimed[1] && _claimed[2];
        public bool AnyClaimable
        {
            get
            {
                Refresh();
                for (int i = 0; i < PerDay; i++)
                {
                    if (IsDone(i) && !_claimed[i])
                    {
                        return true;
                    }
                }

                return AllClaimed && !BonusClaimed;
            }
        }

        public IReadOnlyList<int> RawProgress => _progress;
        public IReadOnlyList<bool> RawClaimed => _claimed;

        /// <summary>Starts a new set of quests when the day has changed.</summary>
        public void Refresh()
        {
            int today = _days.Today;
            if (today == Day)
            {
                return;
            }

            Day = today;
            Pick(today, _quests);
            Array.Clear(_progress, 0, PerDay);
            Array.Clear(_claimed, 0, PerDay);
            BonusClaimed = false;
        }

        /// <summary>Counts game events towards today's quests; returns the slots that were just completed.</summary>
        public List<int> Report(QuestKind kind, int amount = 1)
        {
            Refresh();
            var completed = new List<int>();
            for (int i = 0; i < PerDay; i++)
            {
                if (Quest(i).Kind != kind || IsDone(i))
                {
                    continue;
                }

                _progress[i] += amount;
                if (IsDone(i))
                {
                    completed.Add(i);
                }
            }

            return completed;
        }

        public bool TryClaim(int slot, Wallet wallet, out int coins)
        {
            Refresh();
            coins = 0;
            if (!IsDone(slot) || _claimed[slot])
            {
                return false;
            }

            _claimed[slot] = true;
            coins = Quest(slot).Coins;
            wallet.Add(coins);
            return true;
        }

        public bool TryClaimBonus(Wallet wallet)
        {
            Refresh();
            if (!AllClaimed || BonusClaimed)
            {
                return false;
            }

            BonusClaimed = true;
            wallet.Add(AllDoneBonus);
            return true;
        }

        private static void Pick(int day, int[] into)
        {
            var order = new int[Pool.Length];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            new DeterministicRandom(day * 7919 + 17).Shuffle(order);
            Array.Copy(order, into, PerDay);
        }
    }

    /// <summary>A piggy bank: every win drops coins into the jar; breaking it (a purchase) pays them out.</summary>
    public sealed class SandJar
    {
        public const int PerWin = 25;
        public const int Capacity = 1500;
        public const int BreakableAt = 500;

        public int Coins { get; private set; }

        public SandJar(int coins) => Coins = Math.Max(0, Math.Min(Capacity, coins));

        public bool IsFull => Coins >= Capacity;
        public bool CanBreak => Coins >= BreakableAt;

        public void OnWin() => Coins = Math.Min(Capacity, Coins + PerWin);

        public int Break(Wallet wallet)
        {
            if (!CanBreak)
            {
                return 0;
            }

            int paid = Coins;
            wallet.Add(paid);
            Coins = 0;
            return paid;
        }
    }

    /// <summary>Win in a row without losing; milestones pay out once per run; a loss ends the run.</summary>
    public sealed class SandSprint
    {
        public static readonly int[] Milestones = { 3, 6, 10 };

        public static readonly Reward[] Rewards =
        {
            new Reward(60),
            new Reward(80, hint: 1),
            new Reward(250, 1, 1, 1)
        };

        public int Wins { get; private set; }
        public int Best { get; private set; }

        public SandSprint(int wins, int best)
        {
            Wins = Math.Max(0, wins);
            Best = Math.Max(Wins, best);
        }

        /// <summary>The next milestone index, or -1 after the last one.</summary>
        public int NextMilestone
        {
            get
            {
                for (int i = 0; i < Milestones.Length; i++)
                {
                    if (Wins < Milestones[i])
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        /// <summary>Counts a win; returns the milestone index reached by it, or -1.</summary>
        public int OnWin(Wallet wallet, BoosterInventory boosters)
        {
            Wins++;
            Best = Math.Max(Best, Wins);
            for (int i = 0; i < Milestones.Length; i++)
            {
                if (Wins == Milestones[i])
                {
                    Rewards[i].GrantTo(wallet, boosters);
                    return i;
                }
            }

            return -1;
        }

        public void OnLoss() => Wins = 0;
    }

    /// <summary>
    /// The level of the day: an index into a pre-generated pool, the same for everyone on a date, and a streak of
    /// consecutive days it was solved.
    /// </summary>
    public sealed class DailyLevel
    {
        private readonly DayClock _days;

        public int LastSolvedDay { get; private set; }
        public int Streak { get; private set; }

        public DailyLevel(DayClock days, int lastSolvedDay, int streak)
        {
            _days = days;
            LastSolvedDay = Math.Max(0, lastSolvedDay);
            Streak = Math.Max(0, streak);
        }

        public int PoolIndex(int poolSize) => poolSize <= 0 ? -1 : ((_days.Today % poolSize) + poolSize) % poolSize;

        public bool SolvedToday => LastSolvedDay == _days.Today;

        /// <summary>The streak a solve today would show (yesterday solved = +1, otherwise 1).</summary>
        public int StreakIfSolvedToday => SolvedToday ? Streak : LastSolvedDay == _days.Today - 1 ? Streak + 1 : 1;

        public static int RewardFor(int streak) => 100 + 20 * Math.Min(Math.Max(streak, 1) - 1, 5);

        public bool TryComplete(Wallet wallet, out int coins)
        {
            coins = 0;
            if (SolvedToday)
            {
                return false;
            }

            Streak = StreakIfSolvedToday;
            LastSolvedDay = _days.Today;
            coins = RewardFor(Streak);
            wallet.Add(coins);
            return true;
        }
    }

    /// <summary>A free gift every few hours, and coins for one rewarded ad per day.</summary>
    public sealed class FreeGifts
    {
        public static readonly TimeSpan GiftInterval = TimeSpan.FromHours(4);
        public const int GiftCoins = 40;
        public const int AdCoins = 100;

        private readonly DayClock _days;

        public DateTime LastGiftUtc { get; private set; }
        public int LastAdDay { get; private set; }

        public FreeGifts(DayClock days, DateTime lastGiftUtc, int lastAdDay)
        {
            _days = days;
            LastGiftUtc = lastGiftUtc;
            LastAdDay = Math.Max(0, lastAdDay);
        }

        public TimeSpan UntilGift
        {
            get
            {
                TimeSpan left = LastGiftUtc + GiftInterval - _days.Clock.UtcNow;
                if (left > GiftInterval)
                {
                    return TimeSpan.Zero; // the clock went backwards: never lock the gift for longer than one interval
                }

                return left > TimeSpan.Zero ? left : TimeSpan.Zero;
            }
        }

        public bool GiftReady => UntilGift == TimeSpan.Zero;

        public bool TryClaimGift(Wallet wallet)
        {
            if (!GiftReady)
            {
                return false;
            }

            LastGiftUtc = _days.Clock.UtcNow;
            wallet.Add(GiftCoins);
            return true;
        }

        public bool AdCoinsReady => _days.Today > LastAdDay;

        public bool TryClaimAdCoins(Wallet wallet)
        {
            if (!AdCoinsReady)
            {
                return false;
            }

            LastAdDay = _days.Today;
            wallet.Add(AdCoins);
            return true;
        }
    }

    /// <summary>A one-time starter offer that opens after a given level and stays for 48 hours.</summary>
    public sealed class StarterOffer
    {
        public const int UnlockLevel = 10; // 1-based: shown once level 10 is won
        public static readonly TimeSpan Duration = TimeSpan.FromHours(48);
        public static readonly Reward Contents = new Reward(1000, 3, 2, 3);

        private readonly IClock _clock;

        public DateTime OpenedUtc { get; private set; }
        public bool Purchased { get; private set; }

        public StarterOffer(IClock clock, DateTime openedUtc, bool purchased)
        {
            _clock = clock;
            OpenedUtc = openedUtc;
            Purchased = purchased;
        }

        public bool IsOpen => OpenedUtc != default && !Purchased && Remaining > TimeSpan.Zero;

        public TimeSpan Remaining
        {
            get
            {
                if (OpenedUtc == default)
                {
                    return TimeSpan.Zero;
                }

                TimeSpan left = OpenedUtc + Duration - _clock.UtcNow;
                return left > TimeSpan.Zero ? (left > Duration ? Duration : left) : TimeSpan.Zero;
            }
        }

        /// <summary>Opens the offer the first time the player wins the unlock level; returns true when it just opened.</summary>
        public bool OnLevelWon(int levelNumber)
        {
            if (OpenedUtc != default || levelNumber < UnlockLevel)
            {
                return false;
            }

            OpenedUtc = _clock.UtcNow;
            return true;
        }

        public bool TryFulfil(Wallet wallet, BoosterInventory boosters)
        {
            if (!IsOpen)
            {
                return false;
            }

            Purchased = true;
            Contents.GrantTo(wallet, boosters);
            return true;
        }
    }
}
