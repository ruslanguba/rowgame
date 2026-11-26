namespace Hourglass.Gameplay.Board
{
    /// <summary>Outcome of a hint request.</summary>
    public enum HintResult
    {
        Shown = 0,
        NoSolution = 1,

        /// <summary>The search hit its budget: the board may still be solvable.</summary>
        TooComplex = 2,
        Unavailable = 3
    }
}
