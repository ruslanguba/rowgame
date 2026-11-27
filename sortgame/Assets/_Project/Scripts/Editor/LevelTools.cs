using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using Hourglass.Core.Levels;
using Hourglass.Core.Solver;
using Hourglass.Gameplay.Config;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// Editor menu for levels: generate the whole catalog from <see cref="LevelCurve"/> (seeded, so it is
    /// reproducible) and validate every shipped level with the solver.
    /// </summary>
    public static class LevelTools
    {
        public const string CatalogPath = "Assets/_Project/Levels/LevelCatalog.asset";
        private const int SolverNodes = 300_000;
        private const int MaxAttempts = 120;
        private const int SeedStride = 7919;
        private const int SeedRetries = 12;

        private static GenerationJob _job;

        /// <summary>
        /// Starts generation as an editor-update job (one level per tick) so the menu call returns at once and the
        /// editor stays responsive; progress and the final report go to the console.
        /// </summary>
        [MenuItem("Hourglass/Levels/Generate All (seeded)")]
        public static void GenerateAll()
        {
            if (_job != null)
            {
                Debug.LogWarning("[LevelTools] Generation already running.");
                return;
            }

            _job = new GenerationJob(LoadOrCreateCatalog());
            EditorApplication.update += Step;
            Debug.Log("[LevelTools] Generation started.");
        }

        public static bool IsGenerating => _job != null;

        private static void Step()
        {
            if (_job == null)
            {
                EditorApplication.update -= Step;
                return;
            }

            bool finished = _job.Next();
            if (finished)
            {
                EditorApplication.update -= Step;
                _job = null;
            }
        }

        private sealed class GenerationJob
        {
            private readonly LevelCatalog _catalog;
            private readonly LevelGenerator _generator = new LevelGenerator();
            private readonly List<LevelEntry> _entries = new List<LevelEntry>();
            private readonly StringBuilder _report = new StringBuilder("[LevelTools] Generated levels:\n");
            private readonly Stopwatch _watch = Stopwatch.StartNew();
            private int _index;

            public GenerationJob(LevelCatalog catalog)
            {
                _catalog = catalog;
            }

            /// <summary>Generates one level; returns true when the job is over (done or failed).</summary>
            public bool Next()
            {
                int i = _index;
                LevelSpec spec = null;
                GenerationReport gen = null;
                int seed = 0;
                for (int retry = 0; retry < SeedRetries && spec == null; retry++)
                {
                    seed = 1000 + i * SeedStride + retry;
                    spec = _generator.TryGenerate(LevelCurve.ParamsFor(i, SolverNodes, MaxAttempts), seed, out gen);
                }

                if (spec == null)
                {
                    Debug.LogError($"[LevelTools] Level {i + 1}: no layout met the constraints. Loosen the curve row.");
                    return true;
                }

                string layout = LevelCodec.EncodeLayout(spec.Glasses, spec.Flippable);
                var entry = new LevelEntry($"L{i + 1:00}", spec.Capacity, layout, spec.Flips, spec.MoveLimit, spec.MinMoves, seed, "");
                entry.EditorSetSolution(LevelCodec.EncodeMoves(new SandSolver(SolverNodes).Solve(spec.CreateBoard(), spec.Flips).Moves));
                _entries.Add(entry);
                string line = $"L{i + 1:00} min {spec.MinMoves,2} limit {spec.MoveLimit,2} flips {spec.Flips} colors {spec.ColorCount} " +
                              $"glasses {spec.Glasses.Count} attempts {gen.Attempts,3} noFlipMin {gen.MinMovesWithoutFlips,2} seed {seed} " +
                              $"t {_watch.Elapsed.TotalSeconds:0}s | {layout}";
                _report.AppendLine(line);
                Debug.Log("[LevelTools] " + line);
                _index++;
                if (_index < LevelCurve.Count)
                {
                    return false;
                }

                _catalog.ReplaceAll(_entries);
                EditorUtility.SetDirty(_catalog);
                AssetDatabase.SaveAssets();
                _report.AppendLine($"Total {_entries.Count} levels in {_watch.Elapsed.TotalSeconds:0.0}s");
                Debug.Log(_report.ToString());
                return true;
            }
        }

        private static int _solutionIndex = -1;

        /// <summary>
        /// Solves every shipped level and stores its shortest solution, one level per editor tick (D10), so hints
        /// on the solution path cost nothing at runtime. Re-run after editing levels by hand.
        /// </summary>
        [MenuItem("Hourglass/Levels/Store Solutions")]
        public static void StoreSolutions()
        {
            if (_solutionIndex >= 0)
            {
                Debug.LogWarning("[LevelTools] Storing solutions already running.");
                return;
            }

            _solutionIndex = 0;
            EditorApplication.update += StoreNextSolution;
            Debug.Log("[LevelTools] Storing solutions started.");
        }

        public static bool IsStoringSolutions => _solutionIndex >= 0;

        private static void StoreNextSolution()
        {
            LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog == null || _solutionIndex >= catalog.Count)
            {
                EditorApplication.update -= StoreNextSolution;
                if (catalog != null)
                {
                    EditorUtility.SetDirty(catalog);
                    AssetDatabase.SaveAssets();
                }

                Debug.Log("[LevelTools] Solutions stored.");
                _solutionIndex = -1;
                return;
            }

            LevelEntry entry = catalog.Get(_solutionIndex);
            LevelSpec spec = entry.ToSpec();
            SolveResult result = new SandSolver(SolverNodes).Solve(spec.CreateBoard(), spec.Flips);
            if (result.IsSolvable)
            {
                entry.EditorSetSolution(LevelCodec.EncodeMoves(result.Moves));
            }
            else
            {
                Debug.LogError($"[LevelTools] {entry.Id}: no solution within the solver budget.");
            }

            _solutionIndex++;
        }

        [MenuItem("Hourglass/Levels/Validate All")]
        public static void ValidateAllMenu() => ValidateAll(out _);

        /// <summary>Solves every level; checks solvability, stored minimum and move limit.</summary>
        public static bool ValidateAll(out string summary)
        {
            LevelCatalog catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            var text = new StringBuilder();
            bool ok = true;
            if (catalog == null || catalog.Count == 0)
            {
                summary = "No level catalog.";
                Debug.LogError("[LevelTools] " + summary);
                return false;
            }

            var solver = new SandSolver(SolverNodes);
            for (int i = 0; i < catalog.Count; i++)
            {
                LevelEntry entry = catalog.Get(i);
                LevelSpec spec = entry.ToSpec();
                SolveResult result = solver.Solve(spec.CreateBoard(), spec.Flips);
                string problem = null;
                if (!result.IsSolvable)
                {
                    problem = result.HitNodeLimit ? "solver budget exceeded" : "UNSOLVABLE";
                }
                else if (result.MinMoves != entry.MinMoves)
                {
                    problem = $"stored min {entry.MinMoves} != solved {result.MinMoves}";
                }
                else if (entry.MoveLimit < result.MinMoves)
                {
                    problem = "move limit below minimum";
                }

                ok &= problem == null;
                text.AppendLine($"{entry.Id}: {(problem ?? $"OK min {result.MinMoves} limit {entry.MoveLimit} nodes {result.ExpandedNodes}")}");
            }

            summary = text.ToString();
            if (ok)
            {
                Debug.Log("[LevelTools] All levels valid.\n" + summary);
            }
            else
            {
                Debug.LogError("[LevelTools] Level validation failed.\n" + summary);
            }

            return ok;
        }

        public static LevelCatalog LoadOrCreateCatalog()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(CatalogPath);
            if (catalog != null)
            {
                return catalog;
            }

            SetupTool.EnsureFolder("Assets/_Project/Levels");
            catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            AssetDatabase.CreateAsset(catalog, CatalogPath);
            return catalog;
        }
    }
}
