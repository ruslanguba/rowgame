using System.Collections.Generic;
using Hourglass.Meta;
using Hourglass.Meta.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Iap;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The store pipeline: the catalogue and its prices, one purchase at a time (input locked meanwhile), granting
    /// what was bought, and returning to where the player was (the hub tab, the season track, or the level's offer).
    /// </summary>
    internal sealed class StorePurchases
    {
        private readonly FlowContext _context;
        private readonly IIap _iap;
        private readonly PurchaseFulfiller _fulfiller;
        private readonly InterstitialPolicy _interstitials;

        public StorePurchases(FlowContext context, IIap iap, PurchaseFulfiller fulfiller, InterstitialPolicy interstitials)
        {
            _context = context;
            _iap = iap;
            _fulfiller = fulfiller;
            _interstitials = interstitials;
        }

        public IReadOnlyList<IapProduct> Products => _iap.Products;

        private PlayerProfile Profile => _context.Profile;

        public string PriceOf(string productId)
        {
            foreach (IapProduct product in _iap.Products)
            {
                if (product.Id == productId)
                {
                    return product.Price;
                }
            }

            return "?";
        }

        public void BuyProduct(string productId, string source)
        {
            foreach (IapProduct product in _iap.Products)
            {
                if (product.Id == productId)
                {
                    Buy(product, source);
                    return;
                }
            }
        }

        public void Buy(IapProduct product, string source)
        {
            PlayState state = _context.State;
            if (state.Purchasing)
            {
                return; // a second tap while the store answers must never start a second purchase
            }

            _context.Analytics.Log(AnalyticsEvents.IapClick, ("product", product.Id), ("price", product.Price), ("source", source));
            _context.Ui.Popup.Close();
            state.Purchasing = true;
            _context.Navigator.SyncInput();
            int jarCoins = Profile.Jar.Coins;
            _iap.Purchase(product.Id, success => OnPurchaseFinished(product, success, jarCoins));
        }

        private void OnPurchaseFinished(IapProduct product, bool success, int jarCoins)
        {
            UiRoot ui = _context.Ui;
            _context.State.Purchasing = false;
            if (success && _fulfiller.Fulfill(product.Id))
            {
                LogGranted(product.Id, jarCoins);
                _interstitials.NoAds = Profile.NoAds;
                _context.Sound.Play(SoundId.Coin);
                ui.Toast.Show($"Purchased: {product.Title}");
            }
            else
            {
                ui.Toast.Show("Purchase failed (simulated)");
            }

            _context.Navigator.RefreshHud();
            if (_context.State.Session != null)
            {
                _context.Navigator.ReturnToSessionState(); // e.g. bought coins from "out of moves": show the continue offer again
                return;
            }

            _context.Navigator.ShowHub(ui.Hub.Tab);
            if (product.Id == IapProducts.SeasonGolden)
            {
                _context.Navigator.OpenSeason("purchase"); // back to the track, where the golden row is now open
            }
        }

        private void LogGranted(string productId, int jarCoins)
        {
            if (productId == IapProducts.SandJar)
            {
                _context.Analytics.Log(AnalyticsEvents.JarBroken, ("coins", jarCoins));
            }
            else if (productId == IapProducts.StarterPack)
            {
                _context.Analytics.Log(AnalyticsEvents.OfferPurchased, ("offer", "starter_pack"));
            }
            else if (productId == IapProducts.SeasonGolden)
            {
                _context.Analytics.Log(AnalyticsEvents.OfferPurchased, ("offer", "season_golden"), ("tier", Profile.Season.Tier));
            }
        }
    }
}
