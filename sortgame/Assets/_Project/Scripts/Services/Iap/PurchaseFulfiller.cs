using Hourglass.Meta;
using Hourglass.Meta.Economy;

namespace Hourglass.Services.Iap
{
    /// <summary>Grants the content of a purchased product to the player profile.</summary>
    public sealed class PurchaseFulfiller
    {
        public const int CoinsSmallAmount = 600;
        public const int CoinsLargeAmount = 2000;

        private readonly PlayerProfile _profile;

        public PurchaseFulfiller(PlayerProfile profile)
        {
            _profile = profile;
        }

        public bool Fulfill(string productId)
        {
            switch (productId)
            {
                case IapProducts.NoAds:
                    _profile.GrantNoAds();
                    return true;
                case IapProducts.CoinsSmall:
                    _profile.Wallet.Add(CoinsSmallAmount);
                    break;
                case IapProducts.CoinsLarge:
                    _profile.Wallet.Add(CoinsLargeAmount);
                    break;
                case IapProducts.SandJar:
                    if (!_profile.Jar.CanBreak)
                    {
                        return false;
                    }

                    _profile.Jar.Break(_profile.Wallet);
                    break;
                case IapProducts.StarterPack:
                    if (!_profile.Starter.TryFulfil(_profile.Wallet, _profile.Boosters))
                    {
                        return false;
                    }

                    break;
                case IapProducts.SeasonGolden:
                    if (!_profile.Season.TryUnlockGolden())
                    {
                        return false;
                    }

                    break;
                case IapProducts.BoosterPack:
                    // Priced to beat the coin packs in value per dollar (docs/GDD.md, Monetization).
                    _profile.Boosters.Add(BoosterKind.Undo, 5);
                    _profile.Boosters.Add(BoosterKind.ExtraGlass, 3);
                    _profile.Boosters.Add(BoosterKind.Hint, 5);
                    break;
                default:
                    return false;
            }

            _profile.Save();
            return true;
        }
    }
}
