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
    /// Content gate: every level in the shipped catalog must be solvable within its move limit, and its stored
    /// minimum must match what the solver finds today. Runs the solver on all levels (slowest test in the suite).
    /// </summary>
    public sealed class ShippedLevelsTests
    {
        private const string CatalogPath = "Assets/_Project/Levels/LevelCatalog.asset";
        private const int SolverNodes = 400_000;

        private static IEnumerable<TestCaseData> Levels()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                yield break;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                yield return new TestCaseData(catalog.Get(i)).SetName($"Level_{i + 1:00}_IsSolvableWithStoredMinimum");
            }
        }

        [Test]
        public void Catalog_HasTheBriefsLevelCount()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);

            Assert.That(catalog, Is.Not.Null);
            Assert.That(catalog.Count, Is.InRange(25, 30));
        }

        [TestCaseSource(nameof(Levels))]
        public void Level_IsSolvable(LevelEntry entry)
        {
            LevelSpec spec = entry.ToSpec();
            SandBoard board = spec.CreateBoard();

            SolveResult result = new SandSolver(SolverNodes).Solve(board, spec.Flips);

            Assert.That(result.IsSolvable, Is.True, $"{entry.Id} unsolvable (node limit hit: {result.HitNodeLimit}).");
            Assert.That(result.MinMoves, Is.EqualTo(entry.MinMoves), $"{entry.Id} stored minimum is stale.");
            Assert.That(entry.MoveLimit, Is.GreaterThanOrEqualTo(result.MinMoves), $"{entry.Id} move limit below minimum.");
        }

        private static IEnumerable<TestCaseData> Replays()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                yield break;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                yield return new TestCaseData(catalog.Get(i)).SetName($"Level_{i + 1:00}_StoredSolutionReplays");
            }
        }

        [TestCaseSource(nameof(Replays))]
        public void Level_StoredSolutionReplays(LevelEntry entry)
        {
            LevelSpec spec = entry.ToSpec();
            SandBoard board = spec.CreateBoard();
            int flips = spec.Flips;
            var moves = entry.SolutionMoves();

            Assert.That(moves.Count, Is.EqualTo(entry.MinMoves), $"{entry.Id}: stored solution length.");
            foreach (Move move in moves)
            {
                Assert.That(board.CanApply(move), Is.True, $"{entry.Id}: illegal stored move {move.Kind} {move.From}->{move.To}.");
                if (move.Kind == MoveKind.Flip)
                {
                    Assert.That(flips, Is.GreaterThan(0), $"{entry.Id}: stored solution flips too often.");
                    flips--;
                }

                board.Apply(move);
            }

            Assert.That(board.IsSolved(), Is.True, $"{entry.Id}: stored solution does not solve the level.");
        }

        [Test]
        public void Levels_EveryColorFillsWholeGlasses()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            foreach (LevelEntry entry in catalog.Levels)
            {
                Dictionary<int, int> counts = entry.ToSpec().CreateBoard().CountColors();
                foreach (KeyValuePair<int, int> pair in counts)
                {
                    Assert.That(pair.Value % entry.Capacity, Is.Zero, $"{entry.Id}: colour {pair.Key} has {pair.Value} units.");
                }
            }
        }
    }
}
