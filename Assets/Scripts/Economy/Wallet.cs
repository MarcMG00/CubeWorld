using System;

namespace CubeWorld.Economy
{
    /// <summary>Monedas de oro. Preparado para la futura tienda (TrySpend).</summary>
    public class Wallet
    {
        public int Coins { get; private set; }

        /// <summary>Se dispara con la variación (+2, -1...).</summary>
        public event Action<int> Changed;

        public void Add(int amount)
        {
            if (amount == 0) return;
            Coins += amount;
            Changed?.Invoke(amount);
        }

        public bool TrySpend(int amount)
        {
            if (amount < 0 || Coins < amount) return false;
            Coins -= amount;
            Changed?.Invoke(-amount);
            return true;
        }

        public void Set(int coins)
        {
            Coins = Math.Max(0, coins);
            Changed?.Invoke(0);
        }
    }
}
