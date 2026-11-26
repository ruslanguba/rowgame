using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Hourglass.EditorTools
{
    /// <summary>
    /// WebGL build for GitHub Pages: builds into Builds/WebGL at the repository root (git-ignored on main),
    /// adds .nojekyll and logs the size per file so every build's footprint is recorded in the log.
    /// </summary>
    public static class BuildTool
    {
        private const string OutputRelative = "../Builds/WebGL";

        [MenuItem("Hourglass/Build/WebGL")]
        public static void BuildWebGL()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[BuildTool] WebGL Build Support is not installed for this editor (Unity Hub > Installs > Add modules).");
                return;
            }

            string output = Path.GetFullPath(Path.Combine(Application.dataPath, "..", OutputRelative));
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = output,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildTool] WebGL build {report.summary.result}: {report.summary.totalErrors} errors.");
                return;
            }

            File.WriteAllText(Path.Combine(output, ".nojekyll"), string.Empty);
            Debug.Log("[BuildTool] WebGL build succeeded.\n" + SizeReport(output));
        }

        public static string SizeReport(string folder)
        {
            var text = new StringBuilder();
            long total = 0;
            foreach (string file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories).OrderByDescending(f => new FileInfo(f).Length))
            {
                long size = new FileInfo(file).Length;
                total += size;
                text.AppendLine($"{size / 1024f,10:0.0} KB  {file.Substring(folder.Length + 1)}");
            }

            text.AppendLine($"{total / (1024f * 1024f),10:0.00} MB  total");
            return text.ToString();
        }
    }
}
