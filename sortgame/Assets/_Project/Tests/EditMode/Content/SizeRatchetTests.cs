using System.Collections.Generic;
using NUnit.Framework;

namespace Hourglass.Tests.Content
{
    public sealed class SizeRatchetTests
    {
        private const int Limit = 10;

        private static readonly Dictionary<string, int> Debt = new Dictionary<string, int> { { "old", 20 } };

        [Test]
        public void Problems_UnlistedItemOverTheLimit_IsReportedWithItsLocation()
        {
            var actual = new Dictionary<string, int> { { "old", 20 }, { "fresh", 11 }, { "small", 10 } };

            List<string> problems = SizeRatchet.Problems("body", actual, Debt, Limit, key => " (line 7)");

            Assert.That(problems, Is.EqualTo(new[] { "fresh (line 7): body of 11 over the limit of 10; split it" }));
        }

        [Test]
        public void Problems_ListedItemThatGrew_IsReported()
        {
            List<string> problems = SizeRatchet.Problems("file", new Dictionary<string, int> { { "old", 21 } }, Debt, Limit);

            Assert.That(problems, Is.EqualTo(new[] { "old: grew from 20 to 21; listed debt may only shrink" }));
        }

        [Test]
        public void Problems_ListedItemWithinTheLimit_MustBeRemoved()
        {
            List<string> problems = SizeRatchet.Problems("file", new Dictionary<string, int> { { "old", 9 } }, Debt, Limit);

            Assert.That(problems, Is.EqualTo(new[] { "old: now 9, within the limit; remove it from CodeSizeDebt" }));
        }

        [Test]
        public void Problems_ListedItemThatIsGone_MustBeRemoved()
        {
            List<string> problems = SizeRatchet.Problems("file", new Dictionary<string, int>(), Debt, Limit);

            Assert.That(problems, Is.EqualTo(new[] { "old: now 0, within the limit; remove it from CodeSizeDebt" }));
        }

        [Test]
        public void Problems_ListedItemThatShrank_MustLowerItsEntry()
        {
            List<string> problems = SizeRatchet.Problems("file", new Dictionary<string, int> { { "old", 15 } }, Debt, Limit);

            Assert.That(problems, Is.EqualTo(new[] { "old: shrank to 15; lower its CodeSizeDebt entry from 20 to 15" }));
        }

        [Test]
        public void Problems_ListedItemUnchanged_IsFine()
        {
            List<string> problems = SizeRatchet.Problems("file", new Dictionary<string, int> { { "old", 20 } }, Debt, Limit);

            Assert.That(problems, Is.Empty);
        }
    }
}
