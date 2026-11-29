using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Economy;
using Hourglass.Services.Ads;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;

namespace Hourglass.UI.Flow
{
    /// <summary>The out-of-lives offer: refill for an ad or coins, or wait for the timer.</summary>
    internal sealed class LivesFlow
    {
        private readonly FlowContext _context;
        private readonly AdOffers _ads;

        public LivesFlow(FlowContext context, AdOffers ads)
        {
            _context = context;
            _ads = ads;
        }

        public void OnLivesClicked()
        {
            if (_context.Profile.Lives.IsFull)
            {
                _context.Ui.Toast.Show("Lives are full");
                return;
            }

            ShowOutOfLives();
        }

        public void ShowOutOfLives()
        {
            PlayerProfile profile = _context.Profile;
            EconomyRules rules = profile.Rules;
            var actions = new List<PopupAction>();
            if (_ads.Offer(AdPlacements.RefillLives))
            {
                actions.Add(new PopupAction("Watch ad: refill", UiStyle.AdBlue,
                    () => _ads.Watch(AdPlacements.RefillLives, Refill), IconKind.Play));
            }

            actions.Add(new PopupAction($"Refill for {rules.RefillLivesPrice}", UiStyle.Primary, () =>
            {
                if (profile.Wallet.TrySpend(rules.RefillLivesPrice))
                {
                    Refill();
                }
                else
                {
                    _context.Navigator.OpenShop("lives");
                }
            }, IconKind.Coin));
            actions.Add(new PopupAction("Wait", UiStyle.Muted, () =>
            {
                _context.Ui.Popup.Close();
                _context.Navigator.ShowHome();
            }));
            _context.Ui.Popup.Open("Out of lives", $"Next life in {UiKit.FormatTime(profile.Lives.TimeToNextLife)}", actions,
                new[] { IconKind.Heart }, 0, UiStyle.Accent);
        }

        private void Refill()
        {
            _context.Profile.Lives.RefillAll();
            _context.Profile.Save();
            _context.Ui.Popup.Close();
            _context.Ui.Toast.Show("Lives refilled!");
            _context.Navigator.ShowHome();
        }
    }
}
