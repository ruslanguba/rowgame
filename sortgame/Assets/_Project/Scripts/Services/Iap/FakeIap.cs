using System;
using System.Collections.Generic;
using PrimeTween;
using UnityEngine;

namespace Hourglass.Services.Iap
{
    /// <summary>
    /// Store stub with a fixed catalogue. Purchases "succeed" after a short delay unless the debug panel
    /// simulates a failure; nothing is charged.
    /// </summary>
    public sealed class FakeIap : IIap, IIapDebug
    {
        private const float PurchaseDelaySeconds = 0.6f;

        private readonly List<IapProduct> _products = new List<IapProduct>
        {
            new IapProduct(IapProducts.NoAds, "No Ads", "$2.99", "Removes interstitial ads forever"),
            new IapProduct(IapProducts.CoinsSmall, "Pouch of Coins", "$1.99", "600 coins"),
            new IapProduct(IapProducts.CoinsLarge, "Chest of Coins", "$4.99", "2000 coins"),
            new IapProduct(IapProducts.BoosterPack, "Booster Pack", "$2.99", "5 Undo, 3 Extra Glass, 5 Hints"),
            new IapProduct(IapProducts.SandJar, "Sand Jar", "$1.99", "Every coin in the jar"),
            new IapProduct(IapProducts.StarterPack, "Starter Pack", "$4.99", "1000 coins, 3 Undo, 2 Extra Glass, 3 Hints"),
            new IapProduct(IapProducts.SeasonGolden, "Golden Season", "$4.99", "The golden reward row of this Sand Season")
        };

        public bool SimulateFailure { get; set; }

        public IReadOnlyList<IapProduct> Products => _products;

        public void Purchase(string productId, Action<bool> onFinished)
        {
            bool known = _products.Exists(p => p.Id == productId);
            Debug.Log($"[{nameof(FakeIap)}] Purchase '{productId}' requested.");
            Tween.Delay(PurchaseDelaySeconds, () => onFinished?.Invoke(known && !SimulateFailure), useUnscaledTime: true);
        }
    }
}
