using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// The size gate (02-CODE_RULES §2a, D25): files, method bodies and constructors stay within their limits, and
    /// no type is split with <c>partial</c>. Code that broke a limit before the rule is in <see cref="CodeSizeDebt"/>
    /// and may only shrink. Without the gate the rule is a wish: nothing stopped one flow class reaching 2,500 lines.
    /// </summary>
    public sealed class CodeSizeTests
    {
        public const int MaxFileLines = 400;
        public const int MaxMethodLines = 40;
        public const int MaxConstructorParameters = 8;

        private static readonly string[] SourceFolders = { "Scripts", "Tests" };
        private static readonly Regex PartialType = new Regex(@"\bpartial\s+(class|struct|interface|record)\b");

        [Test]
        public void Files_StayWithinTheLineLimit()
        {
            var lines = new Dictionary<string, int>();
            foreach (KeyValuePair<string, string> file in SourceFiles())
            {
                lines[file.Key] = SourceMeasure.LineCount(file.Value);
            }

            AssertWithinLimits(SizeRatchet.Problems("file", lines, CodeSizeDebt.FileLines, MaxFileLines));
        }

        [Test]
        public void MethodBodies_StayWithinTheLineLimit()
        {
            var lengths = new Dictionary<string, int>();
            var lines = new Dictionary<string, int>();
            foreach (KeyValuePair<string, string> file in SourceFiles())
            {
                var seen = new Dictionary<string, int>();
                foreach (MethodBody body in Measure(file))
                {
                    seen.TryGetValue(body.Name, out int count);
                    seen[body.Name] = ++count;
                    // Same-named bodies in one file (overloads, nested helpers) are keyed by order: Next, Next#2...
                    string key = file.Key + "::" + body.Name + (count > 1 ? "#" + count : string.Empty);
                    lengths[key] = body.Length;
                    lines[key] = body.Line;
                }
            }

            AssertWithinLimits(SizeRatchet.Problems("body", lengths, CodeSizeDebt.MethodLines, MaxMethodLines,
                key => $" (line {lines[key]})"));
        }

        [Test]
        public void Constructors_StayWithinTheParameterLimit()
        {
            const BindingFlags Declared = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance |
                                          BindingFlags.Static | BindingFlags.DeclaredOnly;
            var widest = new Dictionary<string, int>();
            foreach (Type type in ProjectTypes())
            {
                foreach (ConstructorInfo constructor in type.GetConstructors(Declared))
                {
                    widest.TryGetValue(type.FullName, out int recorded);
                    widest[type.FullName] = Math.Max(recorded, constructor.GetParameters().Length);
                }
            }

            Assert.That(widest.ContainsKey("Hourglass.Core.Session.GameSession"), Is.True,
                "the project assemblies were not found; the constructor check would pass vacuously");
            AssertWithinLimits(SizeRatchet.Problems("constructor", widest, CodeSizeDebt.ConstructorParameters,
                MaxConstructorParameters));
        }

        [Test]
        public void NoNewPartialTypes()
        {
            var problems = new List<string>();
            var found = new HashSet<string>();
            foreach (KeyValuePair<string, string> file in SourceFiles())
            {
                if (PartialType.IsMatch(SourceBlanker.Blank(file.Value)))
                {
                    found.Add(file.Key);
                    if (!CodeSizeDebt.PartialFiles.Contains(file.Key))
                    {
                        problems.Add($"{file.Key}: a partial type; split it into classes by responsibility");
                    }
                }
            }

            foreach (string listed in CodeSizeDebt.PartialFiles)
            {
                if (!found.Contains(listed))
                {
                    problems.Add($"{listed}: no longer partial; remove it from CodeSizeDebt.PartialFiles");
                }
            }

            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        private static void AssertWithinLimits(List<string> problems)
        {
            Assert.That(problems, Is.Empty, string.Join("\n", problems));
        }

        /// <summary>The file's bodies; a file the scanner cannot balance fails the gate instead of passing unmeasured.</summary>
        private static List<MethodBody> Measure(KeyValuePair<string, string> file)
        {
            try
            {
                return SourceMeasure.Methods(file.Value);
            }
            catch (FormatException exception)
            {
                Assert.Fail($"{file.Key}: {exception.Message}");
                return null;
            }
        }

        /// <summary>Every C# file under the source folders: path relative to Assets/_Project → text.</summary>
        private static IEnumerable<KeyValuePair<string, string>> SourceFiles()
        {
            string root = Path.Combine(Application.dataPath, "_Project").Replace('\\', '/') + "/";
            foreach (string folder in SourceFolders)
            {
                foreach (string path in Directory.GetFiles(root + folder, "*.cs", SearchOption.AllDirectories))
                {
                    string relative = path.Replace('\\', '/').Substring(root.Length);
                    yield return new KeyValuePair<string, string>(relative, File.ReadAllText(path));
                }
            }
        }

        /// <summary>Hand-written types of the project's own assemblies (runtime and editor, not the tests).</summary>
        private static IEnumerable<Type> ProjectTypes()
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                string name = assembly.GetName().Name;
                if (!name.StartsWith("Hourglass.", StringComparison.Ordinal) ||
                    name.StartsWith("Hourglass.Tests", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (Type type in assembly.GetTypes())
                {
                    if (!type.IsDefined(typeof(CompilerGeneratedAttribute), false))
                    {
                        yield return type;
                    }
                }
            }
        }
    }
}
