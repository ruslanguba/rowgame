using System;

namespace Hourglass.Meta.Time
{
    /// <summary>Wall-clock time source. Lives and ad cooldowns depend on it; tests and the debug panel fake it.</summary>
    public interface IClock
    {
        DateTime UtcNow { get; }
    }
}
