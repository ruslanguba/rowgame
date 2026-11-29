using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Services.Iap;

namespace Hourglass.UI.Flow
{
    /// <summary>Names, descriptions, icons and painted art of boosters, store products and quests, shared by the flows.</summary>
    internal static class FlowLabels
    {
        public static string BoosterName(BoosterKind kind) =>
            kind == BoosterKind.Undo ? "Undo" : kind == BoosterKind.ExtraGlass ? "Extra Glass" : "Hint";

        public static string BoosterDescription(BoosterKind kind) =>
            kind == BoosterKind.Undo ? "Take back your last move."
            : kind == BoosterKind.ExtraGlass ? "Adds an empty glass to this level."
            : "Shows the best next move.";

        public static IconKind BoosterIcon(BoosterKind kind) =>
            kind == BoosterKind.Undo ? IconKind.Undo : kind == BoosterKind.ExtraGlass ? IconKind.Plus : IconKind.Bulb;

        public static string BoosterArt(BoosterKind kind) =>
            kind == BoosterKind.Undo ? ArtIds.BoosterUndo : kind == BoosterKind.ExtraGlass ? ArtIds.BoosterGlass : ArtIds.BoosterHint;

        public static string ProductArt(string productId)
        {
            switch (productId)
            {
                case IapProducts.NoAds: return ArtIds.NoAds;
                case IapProducts.CoinsSmall: return ArtIds.CoinsPouch;
                case IapProducts.CoinsLarge: return ArtIds.CoinsChest;
                case IapProducts.BoosterPack: return ArtIds.BoosterPack;
                default: return null;
            }
        }

        public static string QuestArt(QuestKind kind)
        {
            switch (kind)
            {
                case QuestKind.Pours: return ArtIds.QuestPour;
                case QuestKind.Flips: return ArtIds.QuestFlip;
                case QuestKind.Wins: return ArtIds.QuestWin;
                case QuestKind.ThreeStarWins: return ArtIds.QuestStars;
                case QuestKind.CompletedGlasses: return ArtIds.QuestFill;
                default: return ArtIds.QuestBooster;
            }
        }

        public static IconKind QuestIcon(QuestKind kind)
        {
            switch (kind)
            {
                case QuestKind.Pours: return IconKind.Drop;
                case QuestKind.Flips: return IconKind.Flip;
                case QuestKind.Wins: return IconKind.Play;
                case QuestKind.ThreeStarWins: return IconKind.Star;
                case QuestKind.CompletedGlasses: return IconKind.Plus;
                default: return IconKind.Bulb;
            }
        }

        /// <summary>A reward in a few characters, for the day and milestone tiles.</summary>
        public static string ShortReward(Reward reward, bool chest)
        {
            if (chest)
            {
                return "Chest";
            }

            if (reward.Coins > 0)
            {
                return reward.Coins.ToString();
            }

            return reward.Undo > 0 ? "Undo" : reward.Hint > 0 ? "Hint" : "Glass";
        }
    }
}
