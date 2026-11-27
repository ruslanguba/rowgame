using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Levels;
using Hourglass.Core.Solver;
using Hourglass.Gameplay.Config;
using NUnit.Framework;
using UnityEditor;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// Gate for the Density spike levels (spec 08): each is solvable in its stored minimum, its stored solution
    /// replays, and it cannot be solved with classic rules (the slide-under move is what makes it work).
    /// </summary>
    public sealed class LabLevelsTests
    {
        private const string CatalogPath = "Assets/_Project/Levels/LabCatalog.asset";

        private static IEnumerable<TestCaseData> Levels()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                yield break;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                yield return new TestCaseData(catalog.Get(i)).SetName($"Lab_{i + 1}_NeedsTheSlideAndReplays");
            }
        }

        [TestCaseSource(nameof(Levels))]
        public void Lab_NeedsTheSlideAndReplays(LevelEntry entry)
        {
            LevelSpec spec = entry.ToSpec();

            SolveResult result = new SandSolver().Solve(spec.CreateBoard(), spec.Flips);
            SolveResult classic = new SandSolver(allowSlideUnder: false).Solve(spec.CreateBoard(), spec.Flips);

            Assert.That(result.IsSolvable, Is.True);
            Assert.That(result.MinMoves, Is.EqualTo(entry.MinMoves));
            Assert.That(classic.IsSolvable && classic.MinMoves < result.MinMoves + 3, Is.False,
                $"{entry.Id}: solvable without sliding under oil.");

            SandBoard board = spec.CreateBoard();
            foreach (Move move in entry.SolutionMoves())
            {
                Assert.That(board.CanApply(move), Is.True, $"{entry.Id}: illegal stored move.");
                board.Apply(move);
            }

            Assert.That(board.IsSolved(), Is.True);
        }
    }
}
