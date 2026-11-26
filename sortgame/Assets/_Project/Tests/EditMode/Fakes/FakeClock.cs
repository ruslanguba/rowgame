using System;
using Hourglass.Meta.Time;

namespace Hourglass.Tests.Fakes
{
    public sealed class FakeClock : IClock
    {
        public DateTime UtcNow { get; set; } = new DateTime(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

        public void Advance(TimeSpan delta) => UtcNow += delta;
    }
}
