using System;
using System.Collections.Generic;

namespace Hourglass.Services.Iap
{
    /// <summary>A store product as the shop shows it.</summary>
    public sealed class IapProduct
    {
        public string Id { get; }
        public string Title { get; }
        public string Price { get; }
        public string Description { get; }

        public IapProduct(string id, string title, string price, string description)
        {
            Id = id;
            Title = title;
            Price = price;
            Description = description;
        }
    }

    /// <summary>Store facade. The prototype never charges real money.</summary>
    public interface IIap
    {
        IReadOnlyList<IapProduct> Products { get; }

        /// <summary>Starts a purchase; the callback gets true on success.</summary>
        void Purchase(string productId, Action<bool> onFinished);
    }

    /// <summary>Product ids, shared by the store stub, the fulfiller and analytics.</summary>
    public static class IapProducts
    {
        public const string NoAds = "no_ads";
        public const string CoinsSmall = "coins_small";
        public const string CoinsLarge = "coins_large";
        public const string BoosterPack = "booster_pack";
        public const string SandJar = "sand_jar";
        public const string StarterPack = "starter_pack";
        public const string SeasonGolden = "season_golden";

        /// <summary>Products listed in the coin shop; the jar, the starter pack and the Golden Season have their own cards.</summary>
        public static bool IsStoreItem(string id) => id != SandJar && id != StarterPack && id != SeasonGolden;
    }
}
