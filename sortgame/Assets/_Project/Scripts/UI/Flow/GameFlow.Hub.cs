using System.Collections.Generic;
using Hourglass.Core.Board;
using Hourglass.Core.Session;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta.Daily;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Progress;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Iap;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using PrimeTween;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The meta hub (spec 09): Home, Shop and Events tabs, the level path overlay, the Level of the Day side mode and
    /// the hooks that feed quests, the jar, the sprint and the starter offer from the core loop.
    /// </summary>
    public sealed partial class GameFlow
    {
        /// <summary>Without an assembled daily pool, the main catalog from this level on stands in (all solver-validated).</summary>
        private const int DailyFallbackFirstLevel = 10;

        private const float ShopKitPriceFactor = 0.75f;
        private const int ShopKitCount = 3;

        private bool _daily;
        private int _dailyReward;
        private bool _offerPending;
        private int _hubFlags = -1;

        private bool InSideMode => _lab >= 0 || _daily;

        /// <summary>The 1-based level for analytics, 0 outside a campaign level.</summary>
        private int LevelForLog => _session != null && _level >= 0 ? _level + 1 : 0;

        // ------------------------------------------------------------------ navigation

        private void SubscribeHub()
        {
            HubScreen hub = _ui.Hub;
            hub.TabClicked += OnHubTab;
            hub.PlayClicked += OnMapPlay;
            hub.LevelsClicked += OnLevelsClicked;
            hub.CoinsClicked += OnHudCoinsFromHub;
            hub.LivesClicked += OnLivesClicked;
            hub.SettingsClicked += OnSettingsClicked;
            hub.DailyClicked += OnDailyClicked;
            hub.JarClicked += ShowJar;
            hub.OfferClicked += OnOfferClicked;
            hub.ChestClicked += ClaimShelfChest;
            hub.SandPouring += OnSandPouring;
            hub.SandLanded += OnSandLanded;
            hub.BottleFull += OnBottleFull;
            _ui.Season.BackClicked += OnSeasonBack;
            _ui.Season.RewardClicked += ClaimSeasonReward;
            _ui.Season.GoldenClicked += OnSeasonGolden;
            _ui.Map.LevelClicked += OnMapLevel;
            _ui.Map.PlayClicked += OnMapPlay;
            _ui.Map.BackClicked += OnLevelsBack;
        }

        private void UnsubscribeHub()
        {
            HubScreen hub = _ui.Hub;
            hub.TabClicked -= OnHubTab;
            hub.PlayClicked -= OnMapPlay;
            hub.LevelsClicked -= OnLevelsClicked;
            hub.CoinsClicked -= OnHudCoinsFromHub;
            hub.LivesClicked -= OnLivesClicked;
            hub.SettingsClicked -= OnSettingsClicked;
            hub.DailyClicked -= OnDailyClicked;
            hub.JarClicked -= ShowJar;
            hub.OfferClicked -= OnOfferClicked;
            hub.ChestClicked -= ClaimShelfChest;
            hub.SandPouring -= OnSandPouring;
            hub.SandLanded -= OnSandLanded;
            hub.BottleFull -= OnBottleFull;
            _ui.Season.BackClicked -= OnSeasonBack;
            _ui.Season.RewardClicked -= ClaimSeasonReward;
            _ui.Season.GoldenClicked -= OnSeasonGolden;
            _ui.Map.LevelClicked -= OnMapLevel;
            _ui.Map.PlayClicked -= OnMapPlay;
            _ui.Map.BackClicked -= OnLevelsBack;
        }

        private void ShowHome() => ShowHub(HubTab.Home);

        private void ShowHub(HubTab tab, bool allowOffer = true)
        {
            _ui.Popup.Close(); // every way home starts from a popup button; a popup left open blocks the hub
            EndSession();
            _ui.Hud.Show(false);
            _ui.Tutorial.Hide();
            _ui.Map.Show(false);
            _ui.Season.Show(false);
            _ui.Hub.Show(true);
            _ui.Hub.SelectTab(tab);
            RefreshHub();
            LogShopImpressions(tab);
            if (allowOffer && _offerPending && tab == HubTab.Home && _profile.Starter.IsOpen)
            {
                _offerPending = false;
                float pour = _ui.Hub.PourRemaining;
                if (pour <= 0f)
                {
                    ShowStarterOffer("level_won");
                }
                else
                {
                    // The won sand settles first; the offer must not cover the moment the player came home to see.
                    Tween.Delay(_ui.Hub, pour + OfferAfterPour, hub =>
                    {
                        if (hub.IsVisible && hub.Tab == HubTab.Home && !_ui.Popup.IsOpen && _profile.Starter.IsOpen)
                        {
                            ShowStarterOffer("level_won");
                        }
                    });
                }
            }
        }

        private const float OfferAfterPour = 0.6f;

        // ------------------------------------------------------------------ Sand Season (spec 10)

        private int _lastSeasonPoints;

        /// <summary>Season points from play; a completed tier is logged and announced.</summary>
        private void AddSeasonPoints(int points)
        {
            SeasonPass season = _profile.Season;
            int before = season.Tier;
            if (season.Add(points) <= 0)
            {
                return;
            }

            for (int tier = before + 1; tier <= season.Tier; tier++)
            {
                Log(AnalyticsEvents.SeasonTierReached, ("tier", tier), ("season", season.Season));
            }

            _ui.Toast.Show(season.IsComplete ? "Sand Season complete!" : $"Sand Season: tier {season.Tier}!");
        }

        private void OpenSeason(string source)
        {
            _sound.Play(SoundId.Tap);
            Log(AnalyticsEvents.SeasonOpened, ("source", source), ("tier", _profile.Season.Tier));
            _ui.Season.Show(true); // before Refresh, so the reward pulses start on active objects
            _ui.Season.Refresh(_profile.Season, PriceOf(IapProducts.SeasonGolden), true);
        }

        private void OnSeasonBack()
        {
            _sound.Play(SoundId.Tap);
            _ui.Season.Show(false);
            RefreshHub();
        }

        private void ClaimSeasonReward(int tier, bool golden)
        {
            SeasonPass season = _profile.Season;
            if (!season.TryClaim(tier, golden, _profile.Wallet, _profile.Boosters, out Reward reward))
            {
                return;
            }

            _profile.Save();
            _sound.Play(SoundId.Coin);
            _haptics.Play(HapticKind.Light);
            Log(AnalyticsEvents.SeasonRewardClaimed, ("tier", tier + 1), ("track", golden ? "golden" : "free"), ("reward", reward.ToString()));
            _ui.Toast.Show($"+{reward}");
            _ui.Season.Refresh(season, PriceOf(IapProducts.SeasonGolden), false);
            _ui.Season.Bump(tier, golden);
            RefreshHub();
        }

        private void OnSeasonGolden()
        {
            Log(AnalyticsEvents.OfferShown, ("offer", "season_golden"), ("tier", _profile.Season.Tier));
            BuyProduct(IapProducts.SeasonGolden, "season");
        }

        private void OnSandPouring() => _sound.Play(SoundId.NeckFlow);

        private void OnSandLanded()
        {
            _sound.Play(SoundId.Land);
            _haptics.Play(HapticKind.Light);
        }

        private void OnBottleFull()
        {
            _sound.Play(SoundId.GlassComplete);
            _haptics.Play(HapticKind.Success);
        }

        /// <summary>Hides the hub and its overlays (level path, season) when a level starts.</summary>
        private void HideMenus()
        {
            _ui.Hub.Show(false);
            _ui.Map.Show(false);
            _ui.Season.Show(false); // an overlay over the hub must never stay over a level
        }

        private void OnHubTab(HubTab tab)
        {
            if (tab == _ui.Hub.Tab)
            {
                return;
            }

            _sound.Play(SoundId.Tap);
            _ui.Hub.SelectTab(tab);
            Log(AnalyticsEvents.HubTabOpened, ("tab", tab.ToString().ToLowerInvariant()));
            RefreshHub();
            LogShopImpressions(tab);
        }

        /// <summary>The shop's rewarded card counts as an offer shown when the Shop tab opens with it active.</summary>
        private void LogShopImpressions(HubTab tab)
        {
            if (tab == HubTab.Shop && _profile.Gifts.AdCoinsReady && _ads.IsRewardedReady)
            {
                Log(AnalyticsEvents.RewardedOfferShown, ("placement", AdPlacements.ShopCoins), ("level", 0));
            }
        }

        private void OnLevelsClicked()
        {
            _sound.Play(SoundId.Tap);
            _ui.Map.Show(true); // before Refresh, so the node tweens start on active objects
            _ui.Map.Refresh(_profile.Progress);
        }

        private void OnLevelsBack()
        {
            _sound.Play(SoundId.Tap);
            _ui.Map.Show(false);
        }

        private void OnHudCoinsFromHub() => OnHubTab(HubTab.Shop);

        private void OnDailyClicked() => OnHubTab(HubTab.Events);

        private void OnOfferClicked() => ShowStarterOffer("home");

        /// <summary>Twice a second while the hub is up: lives timer, card timers, day rollover.</summary>
        private void TickHub()
        {
            if (!_ui.Hub.IsVisible)
            {
                return;
            }

            _ui.Hub.SetLives(_profile.Lives.Lives, _profile.Lives.MaxLives, _profile.Lives.TimeToNextLife);
            _ui.Hub.SetOfferTimer(_profile.Starter.IsOpen ? UiKit.FormatTime(_profile.Starter.Remaining) : null);
            _ui.Hub.TickLive();
            if (_ui.Season.IsVisible)
            {
                _ui.Season.TickTime();
            }
            if (HubFlags() != _hubFlags)
            {
                RefreshHub(); // a timer ran out or a new day began: buttons and badges change, not only texts
            }
        }

        /// <summary>Everything that enables a card button or a badge on its own, as time passes.</summary>
        private int HubFlags()
        {
            int flags = _profile.Days.Today << 6;
            if (_profile.Gifts.GiftReady) flags |= 1;
            if (_profile.Gifts.AdCoinsReady) flags |= 2;
            if (_ads.IsRewardedReady) flags |= 4;
            if (_profile.Starter.IsOpen) flags |= 8;
            if (_profile.Jar.CanBreak) flags |= 16;
            if (_profile.Lives.IsFull) flags |= 32;
            return flags;
        }

        private void RefreshHub(bool cards = true)
        {
            if (_ui == null)
            {
                return;
            }

            _hubFlags = HubFlags();
            _profile.Quests.Refresh();
            HubScreen hub = _ui.Hub;
            hub.SetTopBar(_profile.Wallet.Coins, _profile.Progress.TotalStars, _sound.Muted);
            hub.SetLives(_profile.Lives.Lives, _profile.Lives.MaxLives, _profile.Lives.TimeToNextLife);
            bool shopBadge = _profile.Gifts.GiftReady || _profile.Starter.IsOpen;
            // Badges mean "something to claim"; an unplayed daily level is shown by its card, not a badge that never goes out.
            bool eventsBadge = _profile.DailyReward.CanClaim || _profile.Quests.AnyClaimable
                               || (_profile.Quests.AllClaimed && !_profile.Quests.BonusClaimed) || _profile.Season.AnyClaimable;
            SandArtShelf shelf = _profile.Shelf;
            hub.SetBadges(shopBadge, shelf.CanClaim(shelf.Current), eventsBadge);
            hub.SetHome(BuildHome());
            if (cards)
            {
                hub.SetCards(HubTab.Shop, BuildShopCards());
                hub.SetCards(HubTab.Events, BuildEventCards());
            }
        }

        private HubHome BuildHome()
        {
            SandArtShelf shelf = _profile.Shelf;
            int chapter = shelf.Current;
            int length = shelf.Length(chapter);
            var layers = new Color[length];
            int filled = 0;
            for (int i = 0; i < length; i++)
            {
                if (shelf.IsLayerFilled(chapter, i))
                {
                    layers[filled++] = LayerColor(chapter, i); // won levels stack from the bottom
                }
            }

            for (int i = filled; i < length; i++)
            {
                layers[i] = Color.clear;
            }

            SandJar jar = _profile.Jar;
            return new HubHome
            {
                Chapter = chapter,
                ChapterCount = shelf.ChapterCount,
                Layers = layers,
                Filled = filled,
                ChestReady = shelf.CanClaim(chapter),
                NextLevel = _profile.Progress.HighestUnlocked + 1,
                DailyBadge = _profile.DailyReward.CanClaim,
                JarCoins = jar.Coins,
                JarFill = jar.Coins / (float)SandJar.Capacity,
                JarBadge = jar.CanBreak,
                OfferTimer = _profile.Starter.IsOpen ? UiKit.FormatTime(_profile.Starter.Remaining) : null
            };
        }

        /// <summary>
        /// Each bottle has its own pattern: a fixed walk through the sand colours. The step is never a multiple of
        /// the palette size, so two neighbouring layers never share a colour.
        /// </summary>
        private Color LayerColor(int chapter, int layer)
        {
            int count = Mathf.Max(1, _config.SandColorCount);
            int step = count > 3 && count % 3 != 0 ? 3 : 1;
            int id = 1 + (chapter * 2 + layer * step) % count;
            return _config.SandColor(id);
        }

        // ------------------------------------------------------------------ shop

        private List<HubCard> BuildShopCards()
        {
            var cards = new List<HubCard>();
            StarterOffer starter = _profile.Starter;
            if (starter.IsOpen)
            {
                cards.Add(HubCard.Header("Special offer"));
                cards.Add(new HubCard
                {
                    Title = "Starter Pack",
                    Art = ArtIds.StarterPack,
                    LiveBody = () => $"{StarterOffer.Contents.Coins} coins and {StarterOffer.Contents.Undo + StarterOffer.Contents.ExtraGlass + StarterOffer.Contents.Hint} boosters\nEnds in {UiKit.FormatTime(starter.Remaining)}", // two lines; the popup lists it all
                    Icon = IconKind.Cart,
                    Tint = UiStyle.Accent,
                    ActionLabel = PriceOf(IapProducts.StarterPack),
                    ActionColor = UiStyle.Accent,
                    OnAction = () => BuyProduct(IapProducts.StarterPack, "shop"),
                    Highlight = true
                });
            }

            FreeGifts gifts = _profile.Gifts;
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
                OnAction = ClaimGift,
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
                OnAction = WatchForCoins
            });

            SandJar jar = _profile.Jar;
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
                ActionLabel = jar.CanBreak ? PriceOf(IapProducts.SandJar) : null, // the bar shows how far it is
                OnAction = () => BuyProduct(IapProducts.SandJar, "shop"),
                Highlight = jar.CanBreak
            });

            cards.Add(HubCard.Header("Boosters"));
            int kitPrice = 0;
            foreach (BoosterKind kind in new[] { BoosterKind.Undo, BoosterKind.ExtraGlass, BoosterKind.Hint })
            {
                int price = _profile.Rules.PriceOf(kind);
                kitPrice += price * ShopKitCount;
                BoosterKind captured = kind;
                cards.Add(new HubCard
                {
                    Title = BoosterName(kind),
                    Art = BoosterArt(kind),
                    Body = $"{BoosterDescription(kind)} You have {_profile.Boosters.Count(kind)}.",
                    Icon = BoosterIcon(kind),
                    Tint = UiStyle.Primary,
                    ActionLabel = price.ToString(),
                    ActionIcon = IconKind.Coin,
                    OnAction = () => BuyBoosters("single_" + captured.ToString().ToLowerInvariant(), price, captured)
                });
            }

            int discounted = Mathf.RoundToInt(kitPrice * ShopKitPriceFactor);
            cards.Add(new HubCard
            {
                Title = "Workshop kit",
                Art = ArtIds.WorkshopKit,
                Body = $"{ShopKitCount} of each booster, {Mathf.RoundToInt((1f - ShopKitPriceFactor) * 100f)}% off",
                Icon = IconKind.Plus,
                Tint = UiStyle.Secondary,
                ActionLabel = discounted.ToString(),
                ActionIcon = IconKind.Coin,
                OnAction = () => BuyBoosters("kit", discounted, BoosterKind.Undo, BoosterKind.ExtraGlass, BoosterKind.Hint)
            });

            cards.Add(HubCard.Header("Coins and No Ads"));
            foreach (IapProduct product in _iap.Products)
            {
                if (!IapProducts.IsStoreItem(product.Id))
                {
                    continue;
                }

                bool owned = product.Id == IapProducts.NoAds && _profile.NoAds;
                IapProduct captured = product;
                cards.Add(new HubCard
                {
                    Title = product.Title,
                    Art = ProductArt(product.Id),
                    Body = product.Description,
                    Icon = product.Id == IapProducts.NoAds ? IconKind.Close : product.Id == IapProducts.BoosterPack ? IconKind.Bulb : IconKind.Coin,
                    Tint = product.Id == IapProducts.NoAds ? UiStyle.Accent : UiStyle.Gold,
                    ActionLabel = owned ? "Owned" : product.Price,
                    ActionEnabled = !owned,
                    OnAction = () => Buy(captured, "shop")
                });
            }

            return cards;
        }

        private string PriceOf(string productId)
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

        private void BuyProduct(string productId, string source)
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

        /// <summary>Called by <see cref="Buy"/> after a product was granted.</summary>
        private void OnProductGranted(string productId, int jarCoins)
        {
            if (productId == IapProducts.SandJar)
            {
                Log(AnalyticsEvents.JarBroken, ("coins", jarCoins));
            }
            else if (productId == IapProducts.StarterPack)
            {
                Log(AnalyticsEvents.OfferPurchased, ("offer", "starter_pack"));
            }
            else if (productId == IapProducts.SeasonGolden)
            {
                Log(AnalyticsEvents.OfferPurchased, ("offer", "season_golden"), ("tier", _profile.Season.Tier));
            }
        }

        private void BuyBoosters(string item, int price, params BoosterKind[] kinds)
        {
            int count = kinds.Length == 1 ? 1 : ShopKitCount;
            if (!_profile.Wallet.TrySpend(price))
            {
                _sound.Play(SoundId.Error);
                _ui.Toast.Show("Not enough coins");
                return;
            }

            foreach (BoosterKind kind in kinds)
            {
                _profile.Boosters.Add(kind, count);
            }

            _profile.Save();
            _sound.Play(SoundId.Coin);
            _ui.Toast.Show(kinds.Length == 1 ? $"+1 {BoosterName(kinds[0])}" : $"+{ShopKitCount} of each booster");
            Log(AnalyticsEvents.BoosterBought, ("item", item), ("price", price));
            RefreshHub();
        }

        private void ClaimGift()
        {
            if (!_profile.Gifts.TryClaimGift(_profile.Wallet))
            {
                return;
            }

            _profile.Save();
            _sound.Play(SoundId.Coin);
            _ui.Toast.Show($"+{FreeGifts.GiftCoins} coins");
            Log(AnalyticsEvents.FreeGiftClaimed, ("kind", "timer"), ("coins", FreeGifts.GiftCoins));
            RefreshHub();
        }

        private void WatchForCoins()
        {
            if (!_profile.Gifts.AdCoinsReady)
            {
                return;
            }

            WatchRewarded(AdPlacements.ShopCoins, () =>
            {
                if (_profile.Gifts.TryClaimAdCoins(_profile.Wallet))
                {
                    _profile.Save();
                    _sound.Play(SoundId.Coin);
                    _ui.Toast.Show($"+{FreeGifts.AdCoins} coins");
                    Log(AnalyticsEvents.FreeGiftClaimed, ("kind", "rewarded"), ("coins", FreeGifts.AdCoins));
                }

                RefreshHub();
            });
        }

        private void ShowJar()
        {
            _sound.Play(SoundId.Tap);
            SandJar jar = _profile.Jar;
            var actions = new List<PopupAction>
            {
                new PopupAction($"Break it  {PriceOf(IapProducts.SandJar)}", UiStyle.Primary,
                    () => BuyProduct(IapProducts.SandJar, "jar"), IconKind.Cart, jar.CanBreak),
                new PopupAction("Close", UiStyle.Muted, () => _ui.Popup.Close())
            };
            string body = $"{jar.Coins} / {SandJar.Capacity} coins inside.\nEvery win adds {SandJar.PerWin}. " +
                          (jar.CanBreak ? "Break it to take them all." : $"It opens at {SandJar.BreakableAt}.");
            _ui.Popup.Open("Sand Jar", body, actions, new[] { IconKind.Coin }, 1, UiStyle.Gold);
        }

        private void ShowStarterOffer(string source)
        {
            if (!_profile.Starter.IsOpen)
            {
                return;
            }

            Log(AnalyticsEvents.OfferShown, ("offer", "starter_pack"), ("source", source));
            _ui.Popup.Open("Starter Pack", $"{StarterOffer.Contents}\nOnce only. Ends in {UiKit.FormatTime(_profile.Starter.Remaining)}.",
                new List<PopupAction>
                {
                    new PopupAction($"Get it  {PriceOf(IapProducts.StarterPack)}", UiStyle.Accent,
                        () => BuyProduct(IapProducts.StarterPack, "offer_" + source), IconKind.Cart),
                    new PopupAction("Later", UiStyle.Muted, () => _ui.Popup.Close())
                }, new[] { IconKind.Star }, 1, UiStyle.Accent);
        }

        private void ClaimShelfChest()
        {
            int chapter = _profile.Shelf.Current;
            if (!_profile.Shelf.TryClaim(chapter, _profile.Wallet, _profile.Boosters, out Reward reward))
            {
                return;
            }

            _profile.Save();
            _sound.Play(SoundId.Win);
            _haptics.Play(HapticKind.Success);
            Log(AnalyticsEvents.ShelfChestClaimed, ("chapter", chapter + 1), ("reward", reward.ToString()));
            Vector3 chest = _ui.Hub.ChestPosition; // before the refresh swaps the chest for the next, empty bottle
            RefreshHub();
            void Announce() => _ui.Popup.Open($"Bottle {chapter + 1} is full!", $"It goes on the shelf.\n{reward}", new List<PopupAction>
            {
                new PopupAction("Nice", UiStyle.Primary, () => _ui.Popup.Close(), IconKind.Star)
            }, new[] { IconKind.Star, IconKind.Star, IconKind.Star }, 3, UiStyle.Gold);

            if (reward.Coins <= 0)
            {
                Announce();
                return;
            }

            // The chest bursts open first: coins fly into the counter, which rolls up as they land, then the news.
            int to = _profile.Wallet.Coins;
            int from = to - reward.Coins;
            _ui.Hub.ShowCoins(from);
            FlyCoins(chest, _ui.Hub.CoinsTarget, Mathf.Clamp(reward.Coins / 25, 5, 12), ChestCoinsStart, () =>
            {
                _ui.Hub.RollCoins(from, to, 0.5f);
                Tween.Delay(_ui.Hub, AnnounceAfterCoins, _ => Announce());
            });
        }

        private const float ChestCoinsStart = 0.15f;
        private const float AnnounceAfterCoins = 0.45f;

        // ------------------------------------------------------------------ events

        private List<HubCard> BuildEventCards()
        {
            var cards = new List<HubCard>();
            SeasonPass season = _profile.Season;
            bool seasonClaim = season.AnyClaimable;
            cards.Add(HubCard.Header("Sand Season"));
            cards.Add(new HubCard
            {
                Title = season.IsComplete ? "Track complete!" : $"Tier {season.Tier} of {SeasonPass.TierCount}",
                LiveBody = () => $"Ends in {UiKit.FormatDays(season.Remaining)}" + (season.HasGolden ? ". Golden" : ""),
                Icon = IconKind.Star,
                Art = ArtIds.ChestReward,
                Tint = UiStyle.Gold,
                Progress = season.IsComplete ? 1f : season.PointsInTier / (float)SeasonPass.PointsPerTier,
                ProgressLabel = season.IsComplete ? "Complete" : $"{season.PointsInTier} / {SeasonPass.PointsPerTier}",
                ActionLabel = seasonClaim ? "Claim" : "Open",
                ActionColor = seasonClaim ? UiStyle.Secondary : UiStyle.Primary,
                OnAction = () => OpenSeason("events"),
                Highlight = seasonClaim
            });
            DailyRewardCalendar calendar = _profile.DailyReward;
            var days = new HubTile[DailyRewardCalendar.Days.Length];
            for (int i = 0; i < days.Length; i++)
            {
                HubTileState state = i < calendar.NextIndex ? HubTileState.Done
                    : i == calendar.NextIndex && calendar.CanClaim ? HubTileState.Today : HubTileState.Later;
                days[i] = new HubTile($"Day {i + 1}", ShortReward(DailyRewardCalendar.Days[i], i == days.Length - 1), state);
            }

            cards.Add(HubCard.Header("Daily reward"));
            cards.Add(new HubCard
            {
                Title = $"Day {calendar.NextIndex + 1} of {days.Length}",
                Art = calendar.NextIndex == days.Length - 1 ? ArtIds.ChestReward : ArtIds.TabEvents,
                LiveBody = () => calendar.CanClaim ? "Today's reward is ready" : $"Next in {UiKit.FormatTime(_profile.Days.UntilTomorrow)}",
                Icon = IconKind.Star,
                Tint = UiStyle.Primary,
                Tiles = days,
                ActionLabel = calendar.CanClaim ? "Claim" : "Claimed",
                Completed = !calendar.CanClaim,
                ActionEnabled = calendar.CanClaim,
                OnAction = ClaimDaily,
                Highlight = calendar.CanClaim
            });

            DailyLevel daily = _profile.DailyLevel;
            cards.Add(HubCard.Header("Level of the day"));
            cards.Add(new HubCard
            {
                Title = "Level of the day",
                Art = ArtIds.DailyLevel,
                LiveBody = () => daily.SolvedToday
                    ? $"Solved! Streak {daily.Streak}. New level in {UiKit.FormatTime(_profile.Days.UntilTomorrow)}"
                    : $"+{DailyLevel.RewardFor(daily.StreakIfSolvedToday)} coins, streak {daily.StreakIfSolvedToday}. Free to play.",
                Icon = IconKind.Drop,
                Tint = UiStyle.AdBlue,
                ActionLabel = daily.SolvedToday ? "Done" : "Play",
                Completed = daily.SolvedToday,
                ActionIcon = daily.SolvedToday ? (IconKind?)null : IconKind.Play,
                ActionEnabled = !daily.SolvedToday,
                OnAction = StartDailyLevel,
                Highlight = !daily.SolvedToday
            });

            DailyQuests quests = _profile.Quests;
            cards.Add(HubCard.Header("Daily quests"));
            for (int slot = 0; slot < DailyQuests.PerDay; slot++)
            {
                QuestDefinition quest = quests.Quest(slot);
                bool done = quests.IsDone(slot);
                bool claimed = quests.IsClaimed(slot);
                int captured = slot;
                cards.Add(new HubCard
                {
                    Title = quest.Text,
                    Art = QuestArt(quest.Kind),
                    Body = $"{quest.Coins} coins",
                    Icon = QuestIcon(quest.Kind),
                    Tint = claimed ? UiStyle.MutedWarm : UiStyle.Secondary,
                    Progress = quests.Progress(slot) / (float)quest.Target,
                    ProgressLabel = $"{quests.Progress(slot)} / {quest.Target}",
                    ActionLabel = done && !claimed ? "Claim" : null, // unfinished quests show their bar, not a grey button
                    Completed = claimed,
                    ActionColor = UiStyle.Secondary,
                    OnAction = () => ClaimQuest(captured),
                    Highlight = done && !claimed
                });
            }

            bool bonusReady = quests.AllClaimed && !quests.BonusClaimed;
            cards.Add(new HubCard
            {
                Title = "All three quests",
                Art = ArtIds.QuestScroll,
                Body = quests.BonusClaimed ? "Bonus taken. New quests tomorrow." : $"Bonus: {DailyQuests.AllDoneBonus} coins",
                Icon = IconKind.Star,
                Tint = UiStyle.Gold,
                ActionLabel = bonusReady ? "Claim" : null,
                Completed = quests.BonusClaimed,
                OnAction = ClaimQuestBonus,
                Highlight = bonusReady
            });

            SandSprint sprint = _profile.Sprint;
            var milestones = new HubTile[SandSprint.Milestones.Length];
            for (int i = 0; i < milestones.Length; i++)
            {
                int target = SandSprint.Milestones[i];
                HubTileState state = sprint.Wins >= target ? HubTileState.Done
                    : sprint.NextMilestone == i ? HubTileState.Today : HubTileState.Later;
                milestones[i] = new HubTile($"{target} wins", ShortReward(SandSprint.Rewards[i], i == milestones.Length - 1), state);
            }

            cards.Add(HubCard.Header("Sand Sprint"));
            cards.Add(new HubCard
            {
                Title = $"{sprint.Wins} wins in a row",
                Art = ArtIds.SprintFlame,
                Body = $"Win without losing. A loss starts over. Best: {sprint.Best}",
                Icon = IconKind.Flip,
                Tint = UiStyle.Accent,
                Tiles = milestones
            });
            return cards;
        }

        private static string ShortReward(Reward reward, bool chest)
        {
            if (chest)
            {
                return "Chest";
            }

            if (reward.Coins > 0)
            {
                return reward.Coins.ToString();
            }

            return reward.Undo > 0 ? "Undo" : reward.Hint > 0 ? "Hint" : "Glass";
        }

        private static string QuestArt(QuestKind kind)
        {
            switch (kind)
            {
                case QuestKind.Pours: return ArtIds.QuestPour;
                case QuestKind.Flips: return ArtIds.QuestFlip;
                case QuestKind.Wins: return ArtIds.QuestWin;
                case QuestKind.ThreeStarWins: return ArtIds.QuestStars;
                case QuestKind.CompletedGlasses: return ArtIds.QuestFill;
                default: return ArtIds.QuestBooster;
            }
        }

        private static string BoosterArt(BoosterKind kind) =>
            kind == BoosterKind.Undo ? ArtIds.BoosterUndo : kind == BoosterKind.ExtraGlass ? ArtIds.BoosterGlass : ArtIds.BoosterHint;

        private static string ProductArt(string productId)
        {
            switch (productId)
            {
                case IapProducts.NoAds: return ArtIds.NoAds;
                case IapProducts.CoinsSmall: return ArtIds.CoinsPouch;
                case IapProducts.CoinsLarge: return ArtIds.CoinsChest;
                case IapProducts.BoosterPack: return ArtIds.BoosterPack;
                default: return null;
            }
        }

        private static IconKind QuestIcon(QuestKind kind)
        {
            switch (kind)
            {
                case QuestKind.Pours: return IconKind.Drop;
                case QuestKind.Flips: return IconKind.Flip;
                case QuestKind.Wins: return IconKind.Play;
                case QuestKind.ThreeStarWins: return IconKind.Star;
                case QuestKind.CompletedGlasses: return IconKind.Plus;
                default: return IconKind.Bulb;
            }
        }

        private void ClaimDaily()
        {
            int day = _profile.DailyReward.NextIndex + 1;
            if (!_profile.DailyReward.TryClaim(_profile.Wallet, _profile.Boosters, out Reward reward))
            {
                return;
            }

            _profile.Save();
            _sound.Play(SoundId.Coin);
            _ui.Toast.Show($"Day {day}: {reward}");
            Log(AnalyticsEvents.DailyRewardClaimed, ("day", day), ("reward", reward.ToString()));
            RefreshHub();
        }

        private void ClaimQuest(int slot)
        {
            if (!_profile.Quests.TryClaim(slot, _profile.Wallet, out int coins))
            {
                return;
            }

            AddSeasonPoints(SeasonPass.QuestPoints);
            _profile.Save();
            _sound.Play(SoundId.Coin);
            _ui.Toast.Show($"+{coins} coins, +{SeasonPass.QuestPoints} season points");
            Log(AnalyticsEvents.QuestRewardClaimed, ("quest", _profile.Quests.Quest(slot).Kind.ToString()), ("coins", coins));
            RefreshHub();
        }

        private void ClaimQuestBonus()
        {
            if (!_profile.Quests.TryClaimBonus(_profile.Wallet))
            {
                return;
            }

            AddSeasonPoints(SeasonPass.QuestBonusPoints);
            _profile.Save();
            _sound.Play(SoundId.Coin);
            _ui.Toast.Show($"+{DailyQuests.AllDoneBonus} coins, +{SeasonPass.QuestBonusPoints} season points");
            Log(AnalyticsEvents.QuestRewardClaimed, ("quest", "all_done_bonus"), ("coins", DailyQuests.AllDoneBonus));
            RefreshHub();
        }

        // ------------------------------------------------------------------ hooks from the core loop

        private void ReportQuest(QuestKind kind, int amount = 1)
        {
            List<int> completed = _profile.Quests.Report(kind, amount);
            foreach (int slot in completed)
            {
                QuestDefinition quest = _profile.Quests.Quest(slot);
                Log(AnalyticsEvents.QuestCompleted, ("quest", quest.Kind.ToString()), ("slot", slot));
                _ui.Toast.Show($"Quest done: {quest.Text}");
            }

            if (completed.Count > 0)
            {
                _profile.Save();
            }
        }

        /// <summary>Quests count pours, flips and filled glasses in real levels and the daily level, never in the lab.</summary>
        private void HubOnMove(MoveOutcome outcome)
        {
            if (_lab >= 0 || _session == null)
            {
                return;
            }

            if (outcome.Move.Kind == MoveKind.Flip)
            {
                ReportQuest(QuestKind.Flips);
                return;
            }

            ReportQuest(QuestKind.Pours);
            if (_session.Board.IsComplete(outcome.Move.To))
            {
                ReportQuest(QuestKind.CompletedGlasses);
            }
        }

        private void HubOnBoosterUsed()
        {
            if (_lab < 0)
            {
                ReportQuest(QuestKind.BoostersUsed);
            }
        }

        /// <summary>A campaign win: quests, the jar, the sprint and the starter offer. Saved by the caller.</summary>
        private void HubOnWin(int stars)
        {
            ReportQuest(QuestKind.Wins);
            if (stars >= ProgressService.MaxStars)
            {
                ReportQuest(QuestKind.ThreeStarWins);
            }

            _profile.Jar.OnWin();
            _lastSeasonPoints = SeasonPass.PointsForWin(stars, ProgressService.MaxStars);
            AddSeasonPoints(_lastSeasonPoints);
            int milestone = _profile.Sprint.OnWin(_profile.Wallet, _profile.Boosters);
            if (milestone >= 0)
            {
                Reward reward = SandSprint.Rewards[milestone];
                Log(AnalyticsEvents.SprintMilestone, ("wins", SandSprint.Milestones[milestone]), ("reward", reward.ToString()));
                _ui.Toast.Show($"Sand Sprint: {SandSprint.Milestones[milestone]} wins! {reward}");
            }

            if (_profile.Starter.OnLevelWon(_level + 1))
            {
                _offerPending = true; // shown on the way back home, never over the win popup
            }
        }

        /// <summary>A campaign loss that cost a life ends the sprint run.</summary>
        private void HubOnLoss()
        {
            if (_profile.Sprint.Wins > 0)
            {
                Log(AnalyticsEvents.SprintReset, ("wins", _profile.Sprint.Wins));
            }

            _profile.Sprint.OnLoss();
        }

        // ------------------------------------------------------------------ level of the day

        private void StartDailyLevel()
        {
            if (_profile.DailyLevel.SolvedToday)
            {
                _ui.Toast.Show("Solved today. Come back tomorrow!");
                return;
            }

            LevelEntry entry = DailyEntry(out int index, out string source);
            _ui.Popup.Close();
            EndSession();
            _session = new GameSession(entry.ToSpec());
            _level = -1;
            _daily = true;
            _dailyReward = 0;
            _boostersUsed = 0;
            _continues = 0;
            _paidContinues = 0;
            _extraGlasses = 0;
            _levelStartTime = Time.realtimeSinceStartup;
            HideMenus();
            _ui.Hud.ResetCounters();
            _ui.Hud.SetTitle("Level of the day");
            _presenter.Bind(_session);
            _presenter.SetSolution(entry.SolutionMoves());
            RefreshHud();
            _ui.Hud.Show(true);
            SyncInput();
            Log(AnalyticsEvents.DailyLevelStart, ("pool", source), ("index", index), ("streak", _profile.DailyLevel.Streak),
                ("min_moves", entry.MinMoves), ("move_limit", entry.MoveLimit));
        }

        private LevelEntry DailyEntry(out int index, out string source)
        {
            LevelCatalog pool = _config.DailyLevels;
            if (pool != null && pool.Count > 0)
            {
                source = "daily_pool";
                index = _profile.DailyLevel.PoolIndex(pool.Count);
                return pool.Get(index);
            }

            source = "main_catalog";
            int first = Mathf.Min(DailyFallbackFirstLevel, LevelCount - 1);
            index = first + _profile.DailyLevel.PoolIndex(LevelCount - first);
            return _config.Levels.Get(index);
        }

        private void ShowSideResult(bool celebrate)
        {
            if (_lab >= 0)
            {
                ShowLabResult(celebrate);
            }
            else
            {
                ShowDailyResult(celebrate);
            }
        }

        private void ShowDailyResult(bool celebrate)
        {
            bool won = _session.State == SessionState.Won;
            if (celebrate && won)
            {
                _sound.Play(SoundId.Win);
                _haptics.Play(HapticKind.Success);
                _board.CelebrateAll(_session.Board);
                if (_profile.DailyLevel.TryComplete(_profile.Wallet, out int coins))
                {
                    _dailyReward = coins;
                    ReportQuest(QuestKind.Wins);
                    AddSeasonPoints(SeasonPass.DailyLevelPoints);
                    _profile.Save();
                    Log(AnalyticsEvents.DailyLevelComplete, ("streak", _profile.DailyLevel.Streak), ("reward", coins),
                        ("moves_used", _session.MovesUsed), ("boosters_used", _boostersUsed),
                        ("duration_s", Mathf.RoundToInt(Time.realtimeSinceStartup - _levelStartTime)));
                }
            }
            else if (celebrate)
            {
                _sound.Play(SoundId.Fail);
                Log(AnalyticsEvents.DailyLevelFail, ("reason", _session.State.ToString().ToLowerInvariant()), ("moves_used", _session.MovesUsed));
            }

            if (won)
            {
                _ui.Popup.Open("Level of the day", $"+{_dailyReward} coins, +{SeasonPass.DailyLevelPoints} season points.\nStreak: {_profile.DailyLevel.Streak} days.",
                    new List<PopupAction> { new PopupAction("Home", UiStyle.Primary, ShowHome, IconKind.Play) },
                    new[] { IconKind.Star, IconKind.Star, IconKind.Star }, 3, UiStyle.Gold);
                return;
            }

            _ui.Popup.Open("No way forward", "The level of the day costs no lives. Try again!", new List<PopupAction>
            {
                new PopupAction("Retry", UiStyle.Primary, StartDailyLevel, IconKind.Retry),
                new PopupAction("Home", UiStyle.Muted, ShowHome, IconKind.Close)
            });
        }
    }
}
