using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Iap;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The shop's offers on top of <see cref="StorePurchases"/>: the in-level shop popup, boosters for coins, the
    /// free gifts, and the Sand Jar and starter offer popups.
    /// </summary>
    internal sealed class ShopFlow
    {
        public const int KitCount = 3;

        private readonly FlowContext _context;
        private readonly StorePurchases _store;
        private readonly AdOffers _ads;

        public ShopFlow(FlowContext context, StorePurchases store, AdOffers ads)
        {
            _context = context;
            _store = store;
            _ads = ads;
        }

        private PlayerProfile Profile => _context.Profile;
        private UiRoot Ui => _context.Ui;

        /// <summary>Between levels the shop is a tab of the hub; inside a level it is a popup over the board.</summary>
        public void OpenShop(string source)
        {
            _context.Analytics.Log(AnalyticsEvents.ShopOpened, ("source", source), ("coins", Profile.Wallet.Coins));
            if (_context.State.Session == null)
            {
                _context.Navigator.ShowHub(HubTab.Shop);
                return;
            }

            var actions = new List<PopupAction>();
            foreach (IapProduct product in _store.Products)
            {
                if (!IapProducts.IsStoreItem(product.Id))
                {
                    continue;
                }

                bool owned = product.Id == IapProducts.NoAds && Profile.NoAds;
                string label = owned ? $"{product.Title}  owned" : $"{product.Title}  {product.Price}";
                actions.Add(new PopupAction(label, owned ? UiStyle.Muted : UiStyle.Primary, () => _store.Buy(product, source),
                    IconKind.Cart, !owned, FlowLabels.ProductArt(product.Id))); // each product shows its own picture
            }

            actions.Add(new PopupAction("Close", UiStyle.Muted, () =>
            {
                Ui.Popup.Close();
                _context.Navigator.ReturnToSessionState();
            }));
            Ui.Popup.Open("Shop", "Test build: no real payments.", actions);
        }

        public void BuyBoosters(string item, int price, params BoosterKind[] kinds)
        {
            int count = kinds.Length == 1 ? 1 : KitCount;
            if (!Profile.Wallet.TrySpend(price))
            {
                _context.Sound.Play(SoundId.Error);
                Ui.Toast.Show("Not enough coins");
                return;
            }

            foreach (BoosterKind kind in kinds)
            {
                Profile.Boosters.Add(kind, count);
            }

            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            Ui.Toast.Show(kinds.Length == 1 ? $"+1 {FlowLabels.BoosterName(kinds[0])}" : $"+{KitCount} of each booster");
            _context.Analytics.Log(AnalyticsEvents.BoosterBought, ("item", item), ("price", price));
            _context.Navigator.RefreshHub();
        }

        public void ClaimGift()
        {
            if (!Profile.Gifts.TryClaimGift(Profile.Wallet))
            {
                return;
            }

            Profile.Save();
            _context.Sound.Play(SoundId.Coin);
            Ui.Toast.Show($"+{FreeGifts.GiftCoins} coins");
            _context.Analytics.Log(AnalyticsEvents.FreeGiftClaimed, ("kind", "timer"), ("coins", FreeGifts.GiftCoins));
            _context.Navigator.RefreshHub();
        }

        public void WatchForCoins()
        {
            if (!Profile.Gifts.AdCoinsReady)
            {
                return;
            }

            _ads.Watch(AdPlacements.ShopCoins, () =>
            {
                if (Profile.Gifts.TryClaimAdCoins(Profile.Wallet))
                {
                    Profile.Save();
                    _context.Sound.Play(SoundId.Coin);
                    Ui.Toast.Show($"+{FreeGifts.AdCoins} coins");
                    _context.Analytics.Log(AnalyticsEvents.FreeGiftClaimed, ("kind", "rewarded"), ("coins", FreeGifts.AdCoins));
                }

                _context.Navigator.RefreshHub();
            });
        }

        public void ShowJar()
        {
            _context.Sound.Play(SoundId.Tap);
            SandJar jar = Profile.Jar;
            var actions = new List<PopupAction>
            {
                new PopupAction($"Break it  {_store.PriceOf(IapProducts.SandJar)}", UiStyle.Primary,
                    () => _store.BuyProduct(IapProducts.SandJar, "jar"), IconKind.Cart, jar.CanBreak),
                new PopupAction("Close", UiStyle.Muted, () => Ui.Popup.Close())
            };
            string body = $"{jar.Coins} / {SandJar.Capacity} coins inside.\nEvery win adds {SandJar.PerWin}. " +
                          (jar.CanBreak ? "Break it to take them all." : $"It opens at {SandJar.BreakableAt}.");
            Ui.Popup.Open("Sand Jar", body, actions, new[] { IconKind.Coin }, 1, UiStyle.Gold);
        }

        public void ShowStarterOffer(string source)
        {
            if (!Profile.Starter.IsOpen)
            {
                return;
            }

            _context.Analytics.Log(AnalyticsEvents.OfferShown, ("offer", "starter_pack"), ("source", source));
            Ui.Popup.Open("Starter Pack", $"{StarterOffer.Contents}\nOnce only. Ends in {UiKit.FormatTime(Profile.Starter.Remaining)}.",
                new List<PopupAction>
                {
                    new PopupAction($"Get it  {_store.PriceOf(IapProducts.StarterPack)}", UiStyle.Accent,
                        () => _store.BuyProduct(IapProducts.StarterPack, "offer_" + source), IconKind.Cart),
                    new PopupAction("Later", UiStyle.Muted, () => Ui.Popup.Close())
                }, new[] { IconKind.Star }, 1, UiStyle.Accent);
        }
    }
}
