using System;

namespace Hourglass.Meta.Economy
{
    /// <summary>Soft currency (coins).</summary>
    public sealed class Wallet
    {
        public int Coins { get; private set; }

        /// <summary>Raised with the new balance.</summary>
        public event Action<int> CoinsChanged;

        public Wallet(int coins)
        {
            Coins = Math.Max(0, coins);
        }

        public void Add(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount));
            }

            Coins += amount;
            CoinsChanged?.Invoke(Coins);
        }

        public bool CanAfford(int amount) => amount >= 0 && Coins >= amount;

        public bool TrySpend(int amount)
        {
            if (!CanAfford(amount))
            {
                return false;
            }

            Coins -= amount;
            CoinsChanged?.Invoke(Coins);
            return true;
        }
    }
}
