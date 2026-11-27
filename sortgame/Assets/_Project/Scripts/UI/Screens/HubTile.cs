namespace Hourglass.UI.Screens
{
    /// <summary>One tile of a card's strip (the daily calendar, sprint milestones).</summary>
    public readonly struct HubTile
    {
        public string Top { get; }
        public string Bottom { get; }
        public HubTileState State { get; }

        public HubTile(string top, string bottom, HubTileState state)
        {
            Top = top;
            Bottom = bottom;
            State = state;
        }
    }
}
