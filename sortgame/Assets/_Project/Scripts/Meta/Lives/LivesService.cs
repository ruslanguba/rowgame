using System;
using Hourglass.Meta.Time;

namespace Hourglass.Meta.Lives
{
    /// <summary>
    /// Lives that regenerate one at a time on a fixed interval, computed lazily from the clock, so no timer has
    /// to run while the game is closed. A life is spent when a level is failed or abandoned, not when it starts.
    /// </summary>
    public sealed class LivesService
    {
        private readonly IClock _clock;
        private readonly TimeSpan _refillInterval;
        private int _storedLives;
        private DateTime _regenAnchorUtc;

        public int MaxLives { get; }

        /// <summary>Raised when the visible life count changes because of a spend, refill or regeneration.</summary>
        public event Action<int> LivesChanged;

        public LivesService(IClock clock, int maxLives, TimeSpan refillInterval, int storedLives, DateTime regenAnchorUtc)
        {
            if (maxLives < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLives));
            }

            if (refillInterval <= TimeSpan.Zero)
            {
                throw new ArgumentOutOfRangeException(nameof(refillInterval));
            }

            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            MaxLives = maxLives;
            _refillInterval = refillInterval;
            _storedLives = Math.Max(0, Math.Min(maxLives, storedLives));
            _regenAnchorUtc = regenAnchorUtc;
        }

        public int Lives
        {
            get
            {
                Regenerate();
                return _storedLives;
            }
        }

        public bool IsFull => Lives >= MaxLives;

        /// <summary>Time until the next life; zero when full.</summary>
        public TimeSpan TimeToNextLife
        {
            get
            {
                Regenerate();
                if (_storedLives >= MaxLives)
                {
                    return TimeSpan.Zero;
                }

                TimeSpan elapsed = _clock.UtcNow - _regenAnchorUtc;
                TimeSpan left = _refillInterval - elapsed;
                return left < TimeSpan.Zero ? TimeSpan.Zero : left;
            }
        }

        /// <summary>For saving: the stored count and the anchor of the running regeneration.</summary>
        public int StoredLives => Lives;

        public DateTime RegenAnchorUtc
        {
            get
            {
                Regenerate();
                return _regenAnchorUtc;
            }
        }

        public bool TrySpend()
        {
            Regenerate();
            if (_storedLives <= 0)
            {
                return false;
            }

            if (_storedLives == MaxLives)
            {
                _regenAnchorUtc = _clock.UtcNow; // regeneration starts with the first missing life
            }

            _storedLives--;
            LivesChanged?.Invoke(_storedLives);
            return true;
        }

        public void RefillAll()
        {
            _storedLives = MaxLives;
            _regenAnchorUtc = _clock.UtcNow;
            LivesChanged?.Invoke(_storedLives);
        }

        private void Regenerate()
        {
            if (_storedLives >= MaxLives)
            {
                return;
            }

            DateTime now = _clock.UtcNow;
            if (now < _regenAnchorUtc)
            {
                _regenAnchorUtc = now; // clock moved backwards: restart the interval instead of granting lives
                return;
            }

            long gained = (now - _regenAnchorUtc).Ticks / _refillInterval.Ticks;
            if (gained <= 0)
            {
                return;
            }

            int before = _storedLives;
            _storedLives = (int)Math.Min(MaxLives, _storedLives + gained);
            _regenAnchorUtc = _storedLives >= MaxLives ? now : _regenAnchorUtc.AddTicks(gained * _refillInterval.Ticks);
            if (_storedLives != before)
            {
                LivesChanged?.Invoke(_storedLives);
            }
        }
    }
}
