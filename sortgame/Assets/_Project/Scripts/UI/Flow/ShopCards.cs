using System.Collections.Generic;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Services.Iap;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>The Shop tab's cards, built from the profile each refresh so the view stays dumb (D21).</summary>
    internal sealed class ShopCards
    {
        private const float KitPriceFactor = 0.75f;

        private static readonly BoosterKind[] Boosters = { BoosterKind.Undo, BoosterKind.ExtraGlass, BoosterKind.Hint };

        private readonly FlowContext _context;
        private readonly ShopFlow _shop;
        private readonly StorePurchases _store;
        private readonly AdOffers _ads;

        public ShopCards(FlowContext context, ShopFlow shop, StorePurchases store, AdOffers ads)
        {
            _context = context;
            _shop = shop;
            _store = store;
            _ads = ads;
        }

        private PlayerProfile Profile => _context.Profile;

        public List<HubCard> Build()
        {
            var cards = new List<HubCard>();
            AddStarterOffer(cards);
            AddFreeCoins(cards);
            AddSandJar(cards);
            AddBoosters(cards);
            AddStoreProducts(cards);
            return cards;
        }

        private void AddStarterOffer(List<HubCard> cards)
        {
            StarterOffer starter = Profile.Starter;
            if (!starter.IsOpen)
            {
                return;
            }

            cards.Add(HubCard.Header("Special offer"));
            cards.Add(new HubCard
            {
                Title = "Starter Pack",
                Art = ArtIds.StarterPack,
                LiveBody = () => $"{StarterOffer.Contents.Coins} coins and {StarterOffer.Contents.Undo + StarterOffer.Contents.ExtraGlass + StarterOffer.Contents.Hint} boosters\nEnds in {UiKit.FormatTime(starter.Remaining)}", // two lines; the popup lists it all
                Icon = IconKind.Cart,
                Tint = UiStyle.Accent,
                ActionLabel = _store.PriceOf(IapProducts.StarterPack),
                ActionColor = UiStyle.Accent,
                OnAction = () => _store.BuyProduct(IapProducts.StarterPack, "shop"),
                Highlight = true
            });
        }

        private void AddFreeCoins(List<HubCard> cards)
        {
            FreeGifts gifts = Profile.Gifts;
            cards.Add(HubCard.Header("Free"));
            cards.Add(new HubCard
            {
                Title = "Free gift",
                Art = ArtIds.GiftBox,
                LiveBody = () => gifts.GiftReady ? $"{FreeGifts.GiftCoins} coins, ready!" : $"{FreeGifts.GiftCoins} coins in {UiKit.FormatTime(gifts.UntilGift)}",
                Icon = IconKind.Star,
                Tint = UiStyle.Secondary,
                ActionLabel = gifts.GiftReady ? "Claim" : null, // no dead button: the timer in the text says when
                ActionColor = UiStyle.Secondary,
                OnAction = _shop.ClaimGift,
                Highlight = gifts.GiftReady
            });
            cards.Add(new HubCard
            {
                Title = "Coins for an ad",
                Art = ArtIds.CoinsPile,
                Body = gifts.AdCoinsReady ? $"{FreeGifts.AdCoins} coins, once a day" : "Come back tomorrow",
                Icon = IconKind.Play,
                Tint = UiStyle.AdBlue,
                ActionLabel = gifts.AdCoinsReady && _ads.IsRewardedReady ? "Watch" : null,
                ActionIcon = IconKind.Play,
                ActionColor = UiStyle.AdBlue,
                Completed = !gifts.AdCoinsReady, // taken today: the check, not a grey button
                OnAction = _shop.WatchForCoins
            });
        }

        private void AddSandJar(List<HubCard> cards)
        {
            SandJar jar = Profile.Jar;
            cards.Add(HubCard.Header("Sand Jar"));
            cards.Add(new HubCard
            {
                Title = "Sand Jar",
                Art = jar.CanBreak ? ArtIds.SandJarFull : ArtIds.SandJar,
                Body = jar.CanBreak ? $"{jar.Coins} coins inside. Break it!" : $"+{SandJar.PerWin} coins every win. Opens at {SandJar.BreakableAt}.",
                Icon = IconKind.Coin,
                Tint = UiStyle.Gold,
                Progress = jar.Coins / (float)SandJar.Capacity,
                ProgressLabel = $"{jar.Coins} / {SandJar.Capacity}",
                ActionLabel = jar.CanBreak ? _store.PriceOf(IapProducts.SandJar) : null, // the bar shows how far it is
                OnAction = () => _store.BuyProduct(IapProducts.SandJar, "shop"),
                Highlight = jar.CanBreak
            });
        }

        private void AddBoosters(List<HubCard> cards)
        {
            cards.Add(HubCard.Header("Boosters"));
            int kitPrice = 0;
            foreach (BoosterKind kind in Boosters)
            {
                int price = Profile.Rules.PriceOf(kind);
                kitPrice += price * ShopFlow.KitCount;
                BoosterKind captured = kind;
                cards.Add(new HubCard
                {
                    Title = FlowLabels.BoosterName(kind),
                    Art = FlowLabels.BoosterArt(kind),
                    Body = $"{FlowLabels.BoosterDescription(kind)} You have {Profile.Boosters.Count(kind)}.",
                    Icon = FlowLabels.BoosterIcon(kind),
                    Tint = UiStyle.Primary,
                    ActionLabel = price.ToString(),
                    ActionIcon = IconKind.Coin,
                    OnAction = () => _shop.BuyBoosters("single_" + captured.ToString().ToLowerInvariant(), price, captured)
                });
            }

            int discounted = Mathf.RoundToInt(kitPrice * KitPriceFactor);
            cards.Add(new HubCard
            {
                Title = "Workshop kit",
                Art = ArtIds.WorkshopKit,
                Body = $"{ShopFlow.KitCount} of each booster, {Mathf.RoundToInt((1f - KitPriceFactor) * 100f)}% off",
                Icon = IconKind.Plus,
                Tint = UiStyle.Secondary,
                ActionLabel = discounted.ToString(),
                ActionIcon = IconKind.Coin,
                OnAction = () => _shop.BuyBoosters("kit", discounted, Boosters)
            });
        }

        private void AddStoreProducts(List<HubCard> cards)
        {
            cards.Add(HubCard.Header("Coins and No Ads"));
            foreach (IapProduct product in _store.Products)
            {
                if (!IapProducts.IsStoreItem(product.Id))
                {
                    continue;
                }

                bool owned = product.Id == IapProducts.NoAds && Profile.NoAds;
                IapProduct captured = product;
                cards.Add(new HubCard
                {
                    Title = product.Title,
                    Art = FlowLabels.ProductArt(product.Id),
                    Body = product.Description,
                    Icon = product.Id == IapProducts.NoAds ? IconKind.Close : product.Id == IapProducts.BoosterPack ? IconKind.Bulb : IconKind.Coin,
                    Tint = product.Id == IapProducts.NoAds ? UiStyle.Accent : UiStyle.Gold,
                    ActionLabel = owned ? "Owned" : product.Price,
                    ActionEnabled = !owned,
                    OnAction = () => _store.Buy(captured, "shop")
                });
            }
        }
    }
}
