using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using PrimeTween;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The meta hub (spec 09) between levels: tabs, the level path overlay, settings, the twice-a-second refresh of
    /// timers and badges, and the starter offer on the way home after a win.
    /// </summary>
    internal sealed class HubFlow : IDisposable
    {
        private const float OfferAfterPour = 0.6f;

        private readonly FlowContext _context;
        private readonly AdOffers _ads;
        private readonly ShopFlow _shop;
        private readonly ShopCards _shopCards;
        private readonly EventCards _eventCards;
        private readonly MetaHooks _meta;
        private readonly HomeFlow _home;
        private readonly LivesFlow _lives;
        private int _flags = -1;

        public HubFlow(FlowContext context, AdOffers ads, ShopFlow shop, ShopCards shopCards, EventCards eventCards,
            MetaHooks meta, HomeFlow home, LivesFlow lives)
        {
            _context = context;
            _ads = ads;
            _shop = shop;
            _shopCards = shopCards;
            _eventCards = eventCards;
            _meta = meta;
            _home = home;
            _lives = lives;
            Subscribe();
        }

        private PlayerProfile Profile => _context.Profile;
        private UiRoot Ui => _context.Ui;

        public void Show(HubTab tab, bool allowOffer)
        {
            Ui.Popup.Close(); // every way home starts from a popup button; a popup left open blocks the hub
            _context.Navigator.EndSession();
            Ui.Hud.Show(false);
            Ui.Tutorial.Hide();
            Ui.Map.Show(false);
            Ui.Season.Show(false);
            Ui.Hub.Show(true);
            Ui.Hub.SelectTab(tab);
            Refresh();
            LogShopImpressions(tab);
            if (allowOffer && tab == HubTab.Home && Profile.Starter.IsOpen && _meta.TakePendingOffer())
            {
                ShowOfferAfterPour();
            }
        }

        /// <summary>Twice a second while the hub is up: lives timer, card timers, day rollover.</summary>
        public void Tick()
        {
            if (!Ui.Hub.IsVisible)
            {
                return;
            }

            Ui.Hub.SetLives(Profile.Lives.Lives, Profile.Lives.MaxLives, Profile.Lives.TimeToNextLife);
            Ui.Hub.SetOfferTimer(Profile.Starter.IsOpen ? UiKit.FormatTime(Profile.Starter.Remaining) : null);
            Ui.Hub.TickLive();
            if (Ui.Season.IsVisible)
            {
                Ui.Season.TickTime();
            }

            if (Flags() != _flags)
            {
                Refresh(); // a timer ran out or a new day began: buttons and badges change, not only texts
            }
        }

        public void Refresh(bool cards = true)
        {
            _flags = Flags();
            Profile.Quests.Refresh();
            HubScreen hub = Ui.Hub;
            hub.SetTopBar(Profile.Wallet.Coins, Profile.Progress.TotalStars, _context.Sound.Muted);
            hub.SetLives(Profile.Lives.Lives, Profile.Lives.MaxLives, Profile.Lives.TimeToNextLife);
            bool shopBadge = Profile.Gifts.GiftReady || Profile.Starter.IsOpen;
            // Badges mean "something to claim"; an unplayed daily level is shown by its card, not a badge that never goes out.
            bool eventsBadge = Profile.DailyReward.CanClaim || Profile.Quests.AnyClaimable
                               || (Profile.Quests.AllClaimed && !Profile.Quests.BonusClaimed) || Profile.Season.AnyClaimable;
            SandArtShelf shelf = Profile.Shelf;
            hub.SetBadges(shopBadge, shelf.CanClaim(shelf.Current), eventsBadge);
            hub.SetHome(_home.Build());
            if (cards)
            {
                hub.SetCards(HubTab.Shop, _shopCards.Build());
                hub.SetCards(HubTab.Events, _eventCards.Build());
            }
        }

        public void Dispose() => Unsubscribe();

        private void ShowOfferAfterPour()
        {
            float pour = Ui.Hub.PourRemaining;
            if (pour <= 0f)
            {
                _shop.ShowStarterOffer("level_won");
                return;
            }

            // The won sand settles first; the offer must not cover the moment the player came home to see.
            Tween.Delay(Ui.Hub, pour + OfferAfterPour, hub =>
            {
                if (hub.IsVisible && hub.Tab == HubTab.Home && !Ui.Popup.IsOpen && Profile.Starter.IsOpen)
                {
                    _shop.ShowStarterOffer("level_won");
                }
            });
        }

        /// <summary>Everything that enables a card button or a badge on its own, as time passes.</summary>
        private int Flags()
        {
            int flags = Profile.Days.Today << 6;
            if (Profile.Gifts.GiftReady) flags |= 1;
            if (Profile.Gifts.AdCoinsReady) flags |= 2;
            if (_ads.IsRewardedReady) flags |= 4;
            if (Profile.Starter.IsOpen) flags |= 8;
            if (Profile.Jar.CanBreak) flags |= 16;
            if (Profile.Lives.IsFull) flags |= 32;
            return flags;
        }

        private void OnTab(HubTab tab)
        {
            if (tab == Ui.Hub.Tab)
            {
                return;
            }

            _context.Sound.Play(SoundId.Tap);
            Ui.Hub.SelectTab(tab);
            _context.Analytics.Log(AnalyticsEvents.HubTabOpened, ("tab", tab.ToString().ToLowerInvariant()));
            Refresh();
            LogShopImpressions(tab);
        }

        /// <summary>The shop's rewarded card counts as an offer shown when the Shop tab opens with it active.</summary>
        private void LogShopImpressions(HubTab tab)
        {
            if (tab == HubTab.Shop && Profile.Gifts.AdCoinsReady && _ads.IsRewardedReady)
            {
                _context.Analytics.Log(AnalyticsEvents.RewardedOfferShown, ("placement", AdPlacements.ShopCoins), ("level", 0));
            }
        }

        private void OnLevelsClicked()
        {
            _context.Sound.Play(SoundId.Tap);
            Ui.Map.Show(true); // before Refresh, so the node tweens start on active objects
            Ui.Map.Refresh(Profile.Progress);
        }

        private void OnLevelsBack()
        {
            _context.Sound.Play(SoundId.Tap);
            Ui.Map.Show(false);
        }

        private void OnMapLevel(int level)
        {
            if (Profile.Progress.IsUnlocked(level))
            {
                _context.Sound.Play(SoundId.Tap);
                _context.Navigator.StartLevel(level);
            }
        }

        private void OnPlay() => _context.Navigator.StartLevel(Profile.Progress.HighestUnlocked);

        private void OnCoins() => OnTab(HubTab.Shop);

        private void OnDaily() => OnTab(HubTab.Events);

        private void OnOffer() => _shop.ShowStarterOffer("home");

        private void OnSettings()
        {
            _context.Sound.Play(SoundId.Tap);
            bool muted = _context.Sound.Muted;
            Ui.Popup.Open("Settings", "Test build: no real payments or ads.", new List<PopupAction>
            {
                new PopupAction(muted ? "Sound: off" : "Sound: on", muted ? UiStyle.Muted : UiStyle.Secondary, () =>
                {
                    _context.Sound.Muted = !_context.Sound.Muted;
                    Refresh();
                    OnSettings();
                }),
                new PopupAction("Developer panel", UiStyle.AdBlue, () =>
                {
                    Ui.Popup.Close();
                    Ui.Debug.Toggle();
                }),
                new PopupAction("Close", UiStyle.Muted, () => Ui.Popup.Close())
            }, new[] { IconKind.Gear }, 1);
        }

        private void Subscribe()
        {
            HubScreen hub = Ui.Hub;
            hub.TabClicked += OnTab;
            hub.PlayClicked += OnPlay;
            hub.LevelsClicked += OnLevelsClicked;
            hub.CoinsClicked += OnCoins;
            hub.LivesClicked += _lives.OnLivesClicked;
            hub.SettingsClicked += OnSettings;
            hub.DailyClicked += OnDaily;
            hub.JarClicked += _shop.ShowJar;
            hub.OfferClicked += OnOffer;
            hub.ChestClicked += _home.ClaimChest;
            hub.SandPouring += _home.OnSandPouring;
            hub.SandLanded += _home.OnSandLanded;
            hub.BottleFull += _home.OnBottleFull;
            Ui.Map.LevelClicked += OnMapLevel;
            Ui.Map.PlayClicked += OnPlay;
            Ui.Map.BackClicked += OnLevelsBack;
        }

        private void Unsubscribe()
        {
            HubScreen hub = Ui.Hub;
            hub.TabClicked -= OnTab;
            hub.PlayClicked -= OnPlay;
            hub.LevelsClicked -= OnLevelsClicked;
            hub.CoinsClicked -= OnCoins;
            hub.LivesClicked -= _lives.OnLivesClicked;
            hub.SettingsClicked -= OnSettings;
            hub.DailyClicked -= OnDaily;
            hub.JarClicked -= _shop.ShowJar;
            hub.OfferClicked -= OnOffer;
            hub.ChestClicked -= _home.ClaimChest;
            hub.SandPouring -= _home.OnSandPouring;
            hub.SandLanded -= _home.OnSandLanded;
            hub.BottleFull -= _home.OnBottleFull;
            Ui.Map.LevelClicked -= OnMapLevel;
            Ui.Map.PlayClicked -= OnPlay;
            Ui.Map.BackClicked -= OnLevelsBack;
        }
    }
}
