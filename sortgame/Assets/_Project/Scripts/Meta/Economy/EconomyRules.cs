namespace Hourglass.Meta.Economy
{
    /// <summary>
    /// All economy numbers in one place. Filled from the EconomyConfig asset at startup; the rationale for each
    /// value is in docs/GDD.md (Economy).
    /// </summary>
    public sealed class EconomyRules
    {
        public int StartCoins { get; set; } = 200;
        public int LevelRewardBase { get; set; } = 10;

        /// <summary>Extra coins per star above one.</summary>
        public int LevelRewardPerStar { get; set; } = 5;

        public int UndoPrice { get; set; } = 60;
        public int ExtraGlassPrice { get; set; } = 120;
        public int HintPrice { get; set; } = 90;

        public int StartUndo { get; set; } = 3;
        public int StartExtraGlass { get; set; } = 1;
        public int StartHint { get; set; } = 2;

        public int ContinueMoves { get; set; } = 5;
        public int ContinuePrice { get; set; } = 150;

        public int MaxLives { get; set; } = 5;
        public int LifeRefillMinutes { get; set; } = 20;
        public int RefillLivesPrice { get; set; } = 250;

        public int PriceOf(BoosterKind kind)
        {
            switch (kind)
            {
                case BoosterKind.Undo: return UndoPrice;
                case BoosterKind.ExtraGlass: return ExtraGlassPrice;
                case BoosterKind.Hint: return HintPrice;
                default: return int.MaxValue;
            }
        }

        public int StartCountOf(BoosterKind kind)
        {
            switch (kind)
            {
                case BoosterKind.Undo: return StartUndo;
                case BoosterKind.ExtraGlass: return StartExtraGlass;
                case BoosterKind.Hint: return StartHint;
                default: return 0;
            }
        }
    }
}
