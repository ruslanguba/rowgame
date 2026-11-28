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
    /// Gate for the Level of the Day pool (spec 09, D22): the catalog is there and wired into the config, every level
    /// is solvable in its stored minimum with a fair move limit, its stored solution replays, and no layout repeats a
    /// campaign level.
    /// </summary>
    public sealed class DailyLevelsTests
    {
        private const string CatalogPath = "Assets/_Project/Levels/DailyCatalog.asset";
        private const string MainCatalogPath = "Assets/_Project/Levels/LevelCatalog.asset";
        private const string ConfigPath = "Assets/_Project/Configs/GameConfig.asset";
        private const int PoolSize = 14;

        private static IEnumerable<TestCaseData> Levels()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null)
            {
                yield break;
            }

            for (int i = 0; i < catalog.Count; i++)
            {
                yield return new TestCaseData(catalog.Get(i)).SetName($"Daily_{i + 1:00}_SolvableAndReplays");
            }
        }

        [Test]
        public void Pool_HasTwoWeeksOfLevels_AndIsAssigned()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            Assert.That(catalog, Is.Not.Null, "run Hourglass > Levels > Generate Daily Levels");
            Assert.That(catalog.Count, Is.EqualTo(PoolSize));

            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(ConfigPath);
            Assert.That(config, Is.Not.Null);
            Assert.That(config.DailyLevels, Is.SameAs(catalog));
        }

        [Test]
        public void Pool_NeverRepeatsACampaignLayout()
        {
            var daily = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            var main = AssetDatabase.LoadAssetAtPath<LevelCatalog>(MainCatalogPath);
            Assume.That(daily != null && main != null);

            var campaign = new HashSet<string>();
            for (int i = 0; i < main.Count; i++)
            {
                campaign.Add(main.Get(i).Layout);
            }

            var seen = new HashSet<string>();
            for (int i = 0; i < daily.Count; i++)
            {
                string layout = daily.Get(i).Layout;
                Assert.That(campaign.Contains(layout), Is.False, $"{daily.Get(i).Id} repeats a campaign level.");
                Assert.That(seen.Add(layout), Is.True, $"{daily.Get(i).Id} repeats another daily level.");
            }
        }

        [TestCaseSource(nameof(Levels))]
        public void Daily_SolvableAndReplays(LevelEntry entry)
        {
            LevelSpec spec = entry.ToSpec();

            SolveResult result = new SandSolver().Solve(spec.CreateBoard(), spec.Flips);

            Assert.That(result.IsSolvable, Is.True);
            Assert.That(result.MinMoves, Is.EqualTo(entry.MinMoves));
            Assert.That(entry.MoveLimit, Is.GreaterThan(entry.MinMoves), $"{entry.Id}: no slack in the move limit.");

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
