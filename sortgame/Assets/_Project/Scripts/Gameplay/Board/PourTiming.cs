using System;

namespace Hourglass.Gameplay.Board
{
    /// <summary>
    /// Timing of one pour, as plain arithmetic so it can be tested. Times are seconds from the moment sand starts
    /// to leave the source's lip:
    ///   the source drains for <c>pour</c> seconds, then glides back for <c>back</c> seconds;
    ///   the target's units start rising once the stream has landed (<c>arrival</c>), each a little after the
    ///   previous one, and each takes <c>pour</c> seconds.
    /// The turn must not end before the last unit is full, or the next redraw snaps it to full height.
    /// </summary>
    public static class PourTiming
    {
        /// <summary>How far behind the previous one each unit starts, as a share of the pour time.</summary>
        public const float StaggerShare = 0.6f;

        /// <summary>Start delay of fill unit <paramref name="index"/> (0-based) out of <paramref name="count"/>.</summary>
        public static float UnitDelay(int index, int count, float pour) =>
            index * pour / Math.Max(1, count) * StaggerShare;

        /// <summary>When the last of <paramref name="count"/> units is full.</summary>
        public static float FillEnd(float arrival, int count, float pour) =>
            arrival + UnitDelay(Math.Max(0, count - 1), count, pour) + pour;

        /// <summary>
        /// Seconds to hold after the source is back, so the sequence ends no earlier than the fill. The stream's
        /// tail lands by <c>pour + arrival</c>, which is never later than the fill end, so this covers it too.
        /// </summary>
        public static float HoldAfterReturn(float arrival, int count, float pour, float back) =>
            Math.Max(0f, FillEnd(arrival, count, pour) - pour - back);
    }
}
