using System.Collections.Generic;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>The Events tab: season, daily reward calendar, Level of the Day, daily quests and the sprint, plus their claims.</summary>
    internal sealed class EventCards
    {
        private readonly FlowContext _context;
        private readonly SeasonFlow _season;
        private readonly SideModes _side;

        public EventCards(FlowContext context, SeasonFlow season, SideModes side)
        {
            _context = context;
            _season = season;
            _side = side;
        }

        private PlayerProfile Profile => _context.Profile;

        public List<HubCard> Build()
        {
            var cards = new List<HubCard>();
            AddSeason(cards);
            AddDailyReward(cards);
            AddDailyLevel(cards);
            AddQuests(cards);
            AddSprint(cards);
            return cards;
        }

        private void AddSeason(List<HubCard> cards)
        {
            SeasonPass season = Profile.Season;
            bool claim = season.AnyClaimable;
            cards.Add(HubCard.Header("Sand Season"));
            cards.Add(new HubCard
            {
                Title = season.IsComplete ? "Track complete!" : $"Tier {season.Tier} of {SeasonPass.TierCount}",
                LiveBody = () => $"Ends in {UiKit.FormatDays(season.Remaining)}" + (season.HasGolden ? ". Golden" : ""),
                Icon = IconKind.Star,
                Art = ArtIds.ChestReward,
                Tint = UiStyle.Gold,
                Progress = season.IsComplete ? 1f : season.PointsInTier / (float)SeasonPass.PointsPerTier,
                ProgressLabel = season.IsComplete ? "Complete" : $"{season.PointsInTier} / {SeasonPass.PointsPerTier}",
                ActionLabel = claim ? "Claim" : "Open",
                ActionColor = claim ? UiStyle.Secondary : UiStyle.Primary,
                OnAction = () => _season.Open("events"),
                Highlight = claim
            });
        }

        private void AddDailyReward(List<HubCard> cards)
        {
            DailyRewardCalendar calendar = Profile.DailyReward;
            var days = new HubTile[DailyRewardCalendar.Days.Length];
            for (int i = 0; i < days.Length; i++)
            {
                HubTileState state = i < calendar.NextIndex ? HubTileState.Done
                    : i == calendar.NextIndex && calendar.CanClaim ? HubTileState.Today : HubTileState.Later;
                days[i] = new HubTile($"Day {i + 1}", FlowLabels.ShortReward(DailyRewardCalendar.Days[i], i == days.Length - 1), state);
            }

            cards.Add(HubCard.Header("Daily reward"));
            cards.Add(new HubCard
            {
                Title = $"Day {calendar.NextIndex + 1} of {days.Length}",
                Art = calendar.NextIndex == days.Length - 1 ? ArtIds.ChestReward : ArtIds.TabEvents,
                LiveBody = () => calendar.CanClaim ? "Today's reward is ready" : $"Next in {UiKit.FormatTime(Profile.Days.UntilTomorrow)}",
                Icon = IconKind.Star,
                Tint = UiStyle.Primary,
                Tiles = days,
                ActionLabel = calendar.CanClaim ? "Claim" : "Claimed",
                Completed = !calendar.CanClaim,
                ActionEnabled = calendar.CanClaim,
                OnAction = ClaimDaily,
                Highlight = calendar.CanClaim
            });
        }

        private void AddDailyLevel(List<HubCard> cards)
        {
            DailyLevel daily = Profile.DailyLevel;
            cards.Add(HubCard.Header("Level of the day"));
            cards.Add(new HubCard
            {
                Title = "Level of the day",
                Art = ArtIds.DailyLevel,
                LiveBody = () => daily.SolvedToday
                    ? $"Solved! Streak {daily.Streak}. New level in {UiKit.FormatTime(Profile.Days.UntilTomorrow)}"
                    : $"+{DailyLevel.RewardFor(daily.StreakIfSolvedToday)} coins, streak {daily.StreakIfSolvedToday}. Free to play.",
                Icon = IconKind.Drop,
                Tint = UiStyle.AdBlue,
                ActionLabel = daily.SolvedToday ? "Done" : "Play",
                Completed = daily.SolvedToday,
                ActionIcon = daily.SolvedToday ? (IconKind?)null : IconKind.Play,
                ActionEnabled = !daily.SolvedToday,
                OnAction = _side.StartDaily,
                Highlight = !daily.SolvedToday
            });
        }

        private void AddQuests(List<HubCard> cards)
        {
            DailyQuests quests = Profile.Quests;
            cards.Add(HubCard.Header("Daily quests"));
            for (int slot = 0; slot < DailyQuests.PerDay; slot++)
            {
                cards.Add(QuestCard(quests, slot));
            }

            bool bonusReady = quests.AllClaimed && !quests.BonusClaimed;
            cards.Add(new HubCard
            {
                Title = "All three quests",
                Art = ArtIds.QuestScroll,
                Body = quests.BonusClaimed ? "Bonus taken. New quests tomorrow." : $"Bonus: {DailyQuests.AllDoneBonus} coins",
                Icon = IconKind.Star,
                Tint = UiStyle.Gold,
                ActionLabel = bonusReady ? "Claim" : null,
                Completed = quests.BonusClaimed,
                OnAction = ClaimQuestBonus,
                Highlight = bonusReady
            });
        }

        private HubCard QuestCard(DailyQuests quests, int slot)
        {
            QuestDefinition quest = quests.Quest(slot);
            bool done = quests.IsDone(slot);
            bool claimed = quests.IsClaimed(slot);
            return new HubCard
            {
                Title = quest.Text,
                Art = FlowLabels.QuestArt(quest.Kind),
                Body = $"{quest.Coins} coins",
                Icon = FlowLabels.QuestIcon(quest.Kind),
                Tint = claimed ? UiStyle.MutedWarm : UiStyle.Secondary,
                Progress = quests.Progress(slot) / (float)quest.Target,
                ProgressLabel = $"{quests.Progress(slot)} / {quest.Target}",
                ActionLabel = done && !claimed ? "Claim" : null, // unfinished quests show their bar, not a grey button
                Completed = claimed,
                ActionColor = UiStyle.Secondary,
                OnAction = () => ClaimQuest(slot),
                Highlight = done && !claimed
            };
        }

        private void AddSprint(List<HubCard> cards)
        {
            SandSprint sprint = Profile.Sprint;
            var milestones = new HubTile[SandSprint.Milestones.Length];
            for (int i = 0; i < milestones.Length; i++)
            {
                int target = SandSprint.Milestones[i];
                HubTileState state = sprint.Wins >= target ? HubTileState.Done
                    : sprint.NextMilestone == i ? HubTileState.Today : HubTileState.Later;
                milestones[i] = new HubTile($"{target} wins", FlowLabels.ShortReward(SandSprint.Rewards[i], i == milestones.Length - 1), state);
            }

            cards.Add(HubCard.Header("Sand Sprint"));
            cards.Add(new HubCard
            {
                Title = $"{sprint.Wins} wins in a row",
                Art = ArtIds.SprintFlame,
                Body = $"Win without losing. A loss starts over. Best: {sprint.Best}",
                Icon = IconKind.Flip,
                Tint = UiStyle.Accent,
                Tiles = milestones
            });
        }

        private void ClaimDaily()
        {
            int day = Profile.DailyReward.NextIndex + 1;
            if (!Profile.DailyReward.TryClaim(Profile.Wallet, Profile.Boosters, out Reward reward))
            {
                return;
            }

            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            _context.Ui.Toast.Show($"Day {day}: {reward}");
            _context.Analytics.Log(AnalyticsEvents.DailyRewardClaimed, ("day", day), ("reward", reward.ToString()));
            _context.Navigator.RefreshHub();
        }

        private void ClaimQuest(int slot)
        {
            if (!Profile.Quests.TryClaim(slot, Profile.Wallet, out int coins))
            {
                return;
            }

            _season.AddPoints(SeasonPass.QuestPoints);
            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            _context.Ui.Toast.Show($"+{coins} coins, +{SeasonPass.QuestPoints} season points");
            _context.Analytics.Log(AnalyticsEvents.QuestRewardClaimed, ("quest", Profile.Quests.Quest(slot).Kind.ToString()), ("coins", coins));
            _context.Navigator.RefreshHub();
        }

        private void ClaimQuestBonus()
        {
            if (!Profile.Quests.TryClaimBonus(Profile.Wallet))
            {
                return;
            }

            _season.AddPoints(SeasonPass.QuestBonusPoints);
            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            _context.Ui.Toast.Show($"+{DailyQuests.AllDoneBonus} coins, +{SeasonPass.QuestBonusPoints} season points");
            _context.Analytics.Log(AnalyticsEvents.QuestRewardClaimed, ("quest", "all_done_bonus"), ("coins", DailyQuests.AllDoneBonus));
            _context.Navigator.RefreshHub();
        }
    }
}
