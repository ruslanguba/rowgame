namespace Hourglass.Gameplay.Board
{
    /// <summary>Outcome of a hint request.</summary>
    public enum HintResult
    {
        Shown = 0,
        NoSolution = 1,

        /// <summary>The search hit its budget: the board may still be solvable.</summary>
        TooComplex = 2,
        Unavailable = 3,

        /// <summary>Off the stored solution: a search runs over the next frames and reports when it ends.</summary>
        Searching = 4,

        /// <summary>The board changed or the level ended before the search finished.</summary>
        Cancelled = 5
    }
}
