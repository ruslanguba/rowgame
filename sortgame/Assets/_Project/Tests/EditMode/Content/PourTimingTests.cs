using Hourglass.Gameplay.Board;
using NUnit.Framework;

namespace Hourglass.Tests.Content
{
    /// <summary>
    /// The pour sequence must outlast the fill animation: when the turn ends, the next redraw sets every unit to
    /// full height, so a unit still rising would visibly snap (review finding, M7).
    /// </summary>
    public sealed class PourTimingTests
    {
        private const float Back = 0.13f;

        [TestCase(1, 0.17f, 0.10f)]
        [TestCase(3, 0.27f, 0.30f)]
        [TestCase(4, 0.32f, 0.05f)]
        [TestCase(8, 0.52f, 0.30f)]
        public void SequenceEnd_IsNotBeforeLastUnitIsFull(int count, float pour, float arrival)
        {
            float sequenceEnd = pour + Back + PourTiming.HoldAfterReturn(arrival, count, pour, Back);
            float lastUnitEnd = arrival + PourTiming.UnitDelay(count - 1, count, pour) + pour;

            Assert.That(sequenceEnd, Is.GreaterThanOrEqualTo(lastUnitEnd - 1e-5f));
        }

        [Test]
        public void SequenceEnd_IsNotLaterThanNeeded()
        {
            float pour = 0.27f;
            float arrival = 0.30f;
            float sequenceEnd = pour + Back + PourTiming.HoldAfterReturn(arrival, 3, pour, Back);

            Assert.That(sequenceEnd, Is.EqualTo(PourTiming.FillEnd(arrival, 3, pour)).Within(1e-5f));
        }

        [Test]
        public void Hold_IsZero_WhenTheFillEndsDuringTheReturn()
        {
            Assert.That(PourTiming.HoldAfterReturn(0f, 1, 0.17f, 0.5f), Is.EqualTo(0f));
        }

        [Test]
        public void UnitDelay_GrowsWithIndex_AndStartsAtZero()
        {
            Assert.That(PourTiming.UnitDelay(0, 3, 0.3f), Is.EqualTo(0f));
            Assert.That(PourTiming.UnitDelay(2, 3, 0.3f), Is.GreaterThan(PourTiming.UnitDelay(1, 3, 0.3f)));
        }
    }
}
