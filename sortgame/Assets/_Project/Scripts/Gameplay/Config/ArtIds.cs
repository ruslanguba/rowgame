using Hourglass.Gameplay.Visual;

namespace Hourglass.Gameplay.Config
{
    /// <summary>
    /// Names of the UI illustrations (file names in Art/UI, ai/art/ORDER-01-ui.md), in one place, next to the UiArt
    /// asset that holds them, so content tests can check that every name is delivered.
    /// </summary>
    public static class ArtIds
    {
        private const string GlyphPrefix = "icon_";

        public const string TabShop = "tab_shop";
        public const string TabHome = "tab_home";
        public const string TabEvents = "tab_events";
        public const string Coin = "coin";
        public const string Heart = "heart";
        public const string Star = "star";
        public const string SettingsGear = "settings_gear";
        public const string LevelsMap = "levels_map";
        public const string HubBackground = "hub_background";
        public const string BottleGlass = "sand_bottle_glass";

        // Painted glyphs for buttons (ai/art/ORDER-04-chatgpt.md); until they arrive the procedural icon stays.
        public const string IconPlay = "icon_play";
        public const string IconClose = "icon_close";
        public const string IconRetry = "icon_retry";
        public const string IconPlus = "icon_plus";
        public const string IconCheck = "icon_check";
        public const string IconAd = "icon_ad";
        public const string IconHand = "icon_hand"; // the tutorial pointer (ai/art/ORDER-05-chatgpt.md v2)

        // Painted, 9-sliced frames (ai/art/ORDER-02-chatgpt.md).
        public const string FramePill = "ui_pill";
        public const string FrameTile = "ui_tile";
        public const string FrameTabBar = "ui_tab_bar";
        public const string FrameBrass = "ui_tab_active";

        // The rest of the painted kit (ai/art/ORDER-03-chatgpt.md).
        public const string Card = "ui_card";
        public const string Panel = "ui_panel";
        public const string ButtonGreen = "ui_button_green";
        public const string ButtonBlue = "ui_button_blue";
        public const string ButtonRed = "ui_button_red";
        public const string ButtonGrey = "ui_button_grey";
        public const string BarTrack = "ui_bar_track";
        public const string BarFill = "ui_bar_fill";
        public const string Badge = "ui_badge";
        public const string Node = "ui_node";
        public const string NodeLocked = "ui_node_locked";
        public const string DayTile = "ui_day_tile";

        public const string CoinsPile = "coins_pile";
        public const string CoinsPouch = "coins_pouch";
        public const string CoinsChest = "coins_chest";
        public const string ChestReward = "chest_reward";
        public const string GiftBox = "gift_box";
        public const string SandJar = "sand_jar";
        public const string SandJarFull = "sand_jar_full";
        public const string BoosterUndo = "booster_undo";
        public const string BoosterGlass = "booster_glass";
        public const string BoosterHint = "booster_hint";
        public const string BoosterPack = "booster_pack";
        public const string WorkshopKit = "workshop_kit";
        public const string StarterPack = "starter_pack";
        public const string NoAds = "no_ads";
        public const string DailyLevel = "daily_level";
        public const string SprintFlame = "sprint_flame";
        public const string QuestScroll = "quest_scroll";
        public const string QuestPour = "quest_pour";
        public const string QuestFlip = "quest_flip";
        public const string QuestWin = "quest_win";
        public const string QuestStars = "quest_stars";
        public const string QuestFill = "quest_fill";
        public const string QuestBooster = "quest_booster";

        /// <summary>
        /// A painted glyph from order 04 fills its square (a bare symbol); an illustration keeps wide margins inside
        /// its square. Buttons size the two differently.
        /// </summary>
        public static bool IsGlyph(string id) => id != null && id.StartsWith(GlyphPrefix, System.StringComparison.Ordinal);

        /// <summary>The painted picture that stands for a procedural icon kind; null keeps the procedural shape.</summary>
        public static string ForIcon(IconKind kind)
        {
            switch (kind)
            {
                case IconKind.Undo: return BoosterUndo;
                case IconKind.Plus: return IconPlus;
                case IconKind.Bulb: return BoosterHint;
                case IconKind.Flip: return QuestFlip;
                case IconKind.Heart: return Heart;
                case IconKind.Coin: return Coin;
                case IconKind.Star: return Star;
                case IconKind.Gear: return SettingsGear;
                case IconKind.Play: return IconPlay;
                case IconKind.Close: return IconClose;
                case IconKind.Retry: return IconRetry;
                case IconKind.Cart: return TabShop;
                case IconKind.Drop: return TabHome;
                case IconKind.Check: return IconCheck;
                case IconKind.Hand: return IconHand;
                default: return null; // Lock: the painted locked token carries its own padlock
            }
        }
    }
}
