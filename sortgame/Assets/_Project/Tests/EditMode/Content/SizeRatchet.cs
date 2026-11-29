using System;
using System.Collections.Generic;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// The shrink-only rule for <see cref="CodeSizeDebt"/>: an unlisted item must be within the limit; a listed one
    /// may not grow, must be removed once within the limit, and has its recorded size lowered when it shrinks, so the
    /// slack it gave up never comes back. Pure, so every outcome is unit-tested.
    /// </summary>
    public static class SizeRatchet
    {
        /// <param name="kind">What is measured, for the messages ("file", "body", "constructor").</param>
        /// <param name="actual">Every measured item and its size; a listed item that is missing counts as 0.</param>
        /// <param name="locate">Optional suffix that points at an item, such as " (line 12)".</param>
        public static List<string> Problems(string kind, IReadOnlyDictionary<string, int> actual,
            IReadOnlyDictionary<string, int> debt, int limit, Func<string, string> locate = null)
        {
            var problems = new List<string>();
            foreach (KeyValuePair<string, int> item in actual)
            {
                if (item.Value > limit && !debt.ContainsKey(item.Key))
                {
                    string where = locate == null ? string.Empty : locate(item.Key);
                    problems.Add($"{item.Key}{where}: {kind} of {item.Value} over the limit of {limit}; split it");
                }
            }

            foreach (KeyValuePair<string, int> listed in debt)
            {
                actual.TryGetValue(listed.Key, out int now);
                if (now > listed.Value)
                {
                    problems.Add($"{listed.Key}: grew from {listed.Value} to {now}; listed debt may only shrink");
                }
                else if (now <= limit)
                {
                    problems.Add($"{listed.Key}: now {now}, within the limit; remove it from CodeSizeDebt");
                }
                else if (now < listed.Value)
                {
                    problems.Add($"{listed.Key}: shrank to {now}; lower its CodeSizeDebt entry from {listed.Value} to {now}");
                }
            }

            return problems;
        }
    }
}
