namespace Hourglass.Services.Ads
{
    /// <summary>
    /// Controls of a simulated ad network, for the developer panel. A real ad SDK does not offer them: the
    /// composition root passes null, and the game draws no ad overlay of its own (the SDK shows the ad).
    /// </summary>
    public interface IAdsDebug
    {
        /// <summary>When false, no ad is "available" (no fill).</summary>
        bool HasFill { get; set; }

        /// <summary>When true, rewarded ads end without granting the reward (user closed early).</summary>
        bool SimulateSkip { get; set; }

        /// <summary>How long the simulated ad of this kind runs, for the overlay's countdown.</summary>
        float DurationSeconds(AdKind kind);
    }
}
