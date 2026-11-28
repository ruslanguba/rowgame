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
        public const string LabCatalogPath = "Assets/_Project/Levels/LabCatalog.asset";
        public const string DailyCatalogPath = "Assets/_Project/Levels/DailyCatalog.asset";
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

        private static LabJob _labJob;

        /// <summary>
        /// Generates the Density spike levels (LabCurve) into their own catalog, one level per editor tick, and logs
        /// the spike's numbers: attempts, candidates rejected because the slide was not needed, the classic-rules
        /// minimum, and how many moves of the shortest solution slide under oil.
        /// </summary>
        [MenuItem("Hourglass/Levels/Generate Lab Levels (density)")]
        public static void GenerateLab()
        {
            if (_labJob != null)
            {
                Debug.LogWarning("[LevelTools] Lab generation already running.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(LabCatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, LabCatalogPath);
            }

            _labJob = new LabJob(catalog);
            EditorApplication.update += StepLab;
            Debug.Log("[LevelTools] Lab generation started.");
        }

        public static bool IsGeneratingLab => _labJob != null;

        private static void StepLab()
        {
            if (_labJob == null || _labJob.Next())
            {
                EditorApplication.update -= StepLab;
                _labJob = null;
            }
        }

        private sealed class LabJob
        {
            private readonly LevelCatalog _catalog;
            private readonly LevelGenerator _generator = new LevelGenerator();
            private readonly List<LevelEntry> _entries = new List<LevelEntry>();
            private readonly StringBuilder _report = new StringBuilder("[LevelTools] Lab levels:\n");
            private int _index;

            public LabJob(LevelCatalog catalog)
            {
                _catalog = catalog;
            }

            public bool Next()
            {
                int i = _index;
                LevelSpec spec = null;
                GenerationReport gen = null;
                int seed = 0;
                int attempts = 0;
                int notNeeded = 0;
                int unsolvable = 0;
                int outOfRange = 0;
                for (int retry = 0; retry < SeedRetries && spec == null; retry++)
                {
                    seed = 50_000 + i * SeedStride + retry;
                    spec = _generator.TryGenerate(LabCurve.ParamsFor(i, SolverNodes, MaxAttempts), seed, out gen);
                    attempts += gen.Attempts;
                    notNeeded += gen.RejectedSlideNotNeeded;
                    unsolvable += gen.RejectedUnsolvable;
                    outOfRange += gen.RejectedRange;
                }

                if (spec == null)
                {
                    // Only the "solvable without it" share speaks to spec 08's kill criterion; the rest means the row
                    // itself is too tight.
                    Debug.LogError($"[LevelTools] Lab {i + 1}: no valid layout in {attempts} candidates: {notNeeded} did not " +
                                   $"need the slide-under move, {unsolvable} were unsolvable within the budget, {outOfRange} " +
                                   "were out of the min-move range. Loosen the LabCurve row.");
                    return true;
                }

                string layout = LevelCodec.EncodeLayout(spec.Glasses, spec.Flippable);
                var entry = new LevelEntry($"LAB{i + 1}", spec.Capacity, layout, spec.Flips, spec.MoveLimit, spec.MinMoves, seed, "");
                entry.EditorSetSolution(LevelCodec.EncodeMoves(new SandSolver(SolverNodes).Solve(spec.CreateBoard(), spec.Flips).Moves));
                _entries.Add(entry);
                string line = $"LAB{i + 1} min {spec.MinMoves} classic {(gen.MinMovesClassic < 0 ? "impossible" : gen.MinMovesClassic.ToString())} " +
                              $"slides {gen.SlideUnderMoves}/{spec.MinMoves} candidates {attempts} notNeeded {notNeeded} seed {seed} | {layout}";
                _report.AppendLine(line);
                Debug.Log("[LevelTools] " + line);
                _index++;
                if (_index < LabCurve.Count)
                {
                    return false;
                }

                _catalog.ReplaceAll(_entries);
                EditorUtility.SetDirty(_catalog);
                AssignLabCatalog(_catalog);
                AssetDatabase.SaveAssets();
                Debug.Log(_report.ToString());
                return true;
            }
        }

        private static void AssignLabCatalog(LevelCatalog catalog)
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>(SetupTool.ConfigPath);
            if (config != null)
            {
                config.EditorAssignLabLevels(catalog);
                EditorUtility.SetDirty(config);
            }
        }

        private static DailyJob _dailyJob;

        /// <summary>
        /// Generates the Level of the Day pool (DailyCurve) into its own catalog, one level per editor tick, stores
        /// each shortest solution and assigns the catalog to the game config (D22).
        /// </summary>
        [MenuItem("Hourglass/Levels/Generate Daily Levels")]
        public static void GenerateDaily()
        {
            if (_dailyJob != null)
            {
                Debug.LogWarning("[LevelTools] Daily generation already running.");
                return;
            }

            var catalog = AssetDatabase.LoadAssetAtPath<LevelCatalog>(DailyCatalogPath);
            if (catalog == null)
            {
                SetupTool.EnsureFolder("Assets/_Project/Levels");
                catalog = ScriptableObject.CreateInstance<LevelCatalog>();
                AssetDatabase.CreateAsset(catalog, DailyCatalogPath);
            }

            _dailyJob = new DailyJob(catalog);
            EditorApplication.update += StepDaily;
            Debug.Log("[LevelTools] Daily generation started.");
        }

        public static bool IsGeneratingDaily => _dailyJob != null;

        private static void StepDaily()
        {
            if (_dailyJob == null || _dailyJob.Next())
            {
                EditorApplication.update -= StepDaily;
                _dailyJob = null;
            }
        }

        private sealed class DailyJob
        {
            private readonly LevelCatalog _catalog;
            private readonly LevelGenerator _generator = new LevelGenerator();
            private readonly List<LevelEntry> _entries = new List<LevelEntry>();
            private readonly StringBuilder _report = new StringBuilder("[LevelTools] Daily levels:\n");
            private readonly Stopwatch _watch = Stopwatch.StartNew();
            private int _index;

            public DailyJob(LevelCatalog catalog)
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
                    seed = DailyCurve.SeedBase + i * SeedStride + retry;
                    spec = _generator.TryGenerate(DailyCurve.ParamsFor(i, SolverNodes, MaxAttempts), seed, out gen);
                }

                if (spec == null)
                {
                    Debug.LogError($"[LevelTools] Daily {i + 1}: no layout met the constraints. Loosen the DailyCurve row.");
                    return true;
                }

                string layout = LevelCodec.EncodeLayout(spec.Glasses, spec.Flippable);
                var entry = new LevelEntry($"D{i + 1:00}", spec.Capacity, layout, spec.Flips, spec.MoveLimit, spec.MinMoves, seed, "");
                entry.EditorSetSolution(LevelCodec.EncodeMoves(new SandSolver(SolverNodes).Solve(spec.CreateBoard(), spec.Flips).Moves));
                _entries.Add(entry);
                string line = $"D{i + 1:00} min {spec.MinMoves,2} limit {spec.MoveLimit,2} flips {spec.Flips} colors {spec.ColorCount} " +
                              $"glasses {spec.Glasses.Count} attempts {gen.Attempts,3} seed {seed} t {_watch.Elapsed.TotalSeconds:0}s | {layout}";
                _report.AppendLine(line);
                Debug.Log("[LevelTools] " + line);
                _index++;
                if (_index < DailyCurve.Count)
                {
                    return false;
                }

                _catalog.ReplaceAll(_entries);
                EditorUtility.SetDirty(_catalog);
                var config = AssetDatabase.LoadAssetAtPath<GameConfig>(SetupTool.ConfigPath);
                if (config != null)
                {
                    config.EditorAssignDailyLevels(_catalog);
                    EditorUtility.SetDirty(config);
                }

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
