using System;

namespace Hourglass.Meta.Economy
{
    /// <summary>Owned booster counts.</summary>
    public sealed class BoosterInventory
    {
        private readonly int[] _counts = new int[Enum.GetValues(typeof(BoosterKind)).Length];

        /// <summary>Raised with the booster and its new count.</summary>
        public event Action<BoosterKind, int> Changed;

        public int Count(BoosterKind kind) => _counts[(int)kind];

        public void Set(BoosterKind kind, int count)
        {
            _counts[(int)kind] = Math.Max(0, count);
            Changed?.Invoke(kind, _counts[(int)kind]);
        }

        public void Add(BoosterKind kind, int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Set(kind, Count(kind) + amount);
        }

        public bool TryConsume(BoosterKind kind)
        {
            if (Count(kind) <= 0)
            {
                return false;
            }

            Set(kind, Count(kind) - 1);
            return true;
        }
    }
}
