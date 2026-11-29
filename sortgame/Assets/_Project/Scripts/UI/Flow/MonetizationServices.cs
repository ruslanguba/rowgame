using Hourglass.Meta.Ads;
using Hourglass.Services.Ads;
using Hourglass.Services.Iap;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The ad and store facades with the rules around them. The debug controls are null with a real SDK (D24).
    /// </summary>
    public sealed class MonetizationServices
    {
        public IAds Ads { get; }
        public IIap Iap { get; }
        public PurchaseFulfiller Fulfiller { get; }
        public InterstitialPolicy Interstitials { get; }
        public IAdsDebug AdsDebug { get; }
        public IIapDebug IapDebug { get; }

        public MonetizationServices(IAds ads, IIap iap, PurchaseFulfiller fulfiller, InterstitialPolicy interstitials,
            IAdsDebug adsDebug, IIapDebug iapDebug)
        {
            Ads = ads;
            Iap = iap;
            Fulfiller = fulfiller;
            Interstitials = interstitials;
            AdsDebug = adsDebug;
            IapDebug = iapDebug;
        }
    }
}
