using System;
using Hourglass.Meta.Time;
using UnityEngine;

namespace Hourglass.Services.Platform
{
    /// <summary>System clock with a debug offset, so the debug panel can fast-forward life regeneration.</summary>
    public sealed class DebuggableClock : IClock
    {
        public TimeSpan Offset { get; set; }

        public DateTime UtcNow => DateTime.UtcNow + Offset;
    }

    public enum HapticKind
    {
        Light = 0,
        Medium = 1,
        Success = 2,
        Failure = 3
    }

    /// <summary>Haptics facade; real vibration needs a native plugin, which is out of scope.</summary>
    public interface IHaptics
    {
        bool Enabled { get; set; }
        void Play(HapticKind kind);
        event Action<HapticKind> Played;
    }

    /// <summary>Stub: records the request (visible in the debug panel) instead of vibrating.</summary>
    public sealed class StubHaptics : IHaptics
    {
        public bool Enabled { get; set; } = true;

        public event Action<HapticKind> Played;

        public void Play(HapticKind kind)
        {
            if (Enabled)
            {
                Played?.Invoke(kind);
            }
        }
    }
}
