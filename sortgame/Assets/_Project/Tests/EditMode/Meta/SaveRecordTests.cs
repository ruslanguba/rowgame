using Hourglass.Meta.Save;
using NUnit.Framework;

namespace Hourglass.Tests.Meta
{
    public sealed class SaveRecordTests
    {
        [Test]
        public void WrapThenUnwrap_ReturnsThePayload()
        {
            Assert.That(SaveRecord.TryUnwrap(SaveRecord.Wrap("{\"coins\":5}"), out string payload), Is.True);
            Assert.That(payload, Is.EqualTo("{\"coins\":5}"));
        }

        [Test]
        public void TryUnwrap_RawJsonOrGarbage_IsRejected()
        {
            Assert.That(SaveRecord.TryUnwrap("{\"coins\":5}", out _), Is.False);
            Assert.That(SaveRecord.TryUnwrap("hgs1:zz", out _), Is.False);
            Assert.That(SaveRecord.TryUnwrap(null, out _), Is.False);
        }
    }
}
