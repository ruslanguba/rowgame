using System;
using System.Collections.Generic;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Daily;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Platform;
using Hourglass.UI.Kit;
using Hourglass.UI.Screens;
using PrimeTween;
using UnityEngine;

namespace Hourglass.UI.Flow
{
    /// <summary>
    /// The Home tab's hero: the chapter's sand-art bottle (one layer per won level), its sounds while the won sand
    /// pours in, and the chest a full bottle pops.
    /// </summary>
    internal sealed class HomeFlow : IDisposable
    {
        private const float ChestCoinsStart = 0.15f;
        private const float AnnounceAfterCoins = 0.45f;
        private const float RollTime = 0.5f;
        private const int CoinsPerFlyingCoin = 25;
        private const int MinFlyingCoins = 5;
        private const int MaxFlyingCoins = 12;

        private readonly FlowContext _context;
        private readonly CoinFlight _coins;
        private Tween _announce;

        public HomeFlow(FlowContext context, CoinFlight coins)
        {
            _context = context;
            _coins = coins;
        }

        private PlayerProfile Profile => _context.Profile;

        public HubHome Build()
        {
            SandArtShelf shelf = Profile.Shelf;
            int chapter = shelf.Current;
            SandJar jar = Profile.Jar;
            Color[] layers = Layers(shelf, chapter, out int filled);
            return new HubHome
            {
                Chapter = chapter,
                ChapterCount = shelf.ChapterCount,
                Layers = layers,
                Filled = filled,
                ChestReady = shelf.CanClaim(chapter),
                NextLevel = Profile.Progress.HighestUnlocked + 1,
                DailyBadge = Profile.DailyReward.CanClaim,
                JarCoins = jar.Coins,
                JarFill = jar.Coins / (float)SandJar.Capacity,
                JarBadge = jar.CanBreak,
                OfferTimer = Profile.Starter.IsOpen ? UiKit.FormatTime(Profile.Starter.Remaining) : null
            };
        }

        public void OnSandPouring() => _context.Sound.Play(SoundId.NeckFlow);

        public void OnSandLanded()
        {
            _context.Sound.Play(SoundId.Land);
            _context.Haptics.Play(HapticKind.Light);
        }

        public void OnBottleFull()
        {
            _context.Sound.Play(SoundId.GlassComplete);
            _context.Haptics.Play(HapticKind.Success);
        }

        public void ClaimChest()
        {
            int chapter = Profile.Shelf.Current;
            if (!Profile.Shelf.TryClaim(chapter, Profile.Wallet, Profile.Boosters, out Reward reward))
            {
                return;
            }

            Profile.Save();
            _context.Sound.Play(SoundId.Win);
            _context.Haptics.Play(HapticKind.Success);
            _context.Analytics.Log(AnalyticsEvents.ShelfChestClaimed, ("chapter", chapter + 1), ("reward", reward.ToString()));
            Vector3 chest = _context.Ui.Hub.ChestPosition; // before the refresh swaps the chest for the next, empty bottle
            _context.Navigator.RefreshHub();
            if (reward.Coins <= 0)
            {
                AnnounceBottle(chapter, reward);
                return;
            }

            BurstChest(chest, chapter, reward);
        }

        /// <summary>The chest bursts open first: coins fly into the counter, which rolls up as they land, then the news.</summary>
        private void BurstChest(Vector3 chest, int chapter, Reward reward)
        {
            HubScreen hub = _context.Ui.Hub;
            int to = Profile.Wallet.Coins;
            int from = to - reward.Coins;
            hub.ShowCoins(from);
            int count = Mathf.Clamp(reward.Coins / CoinsPerFlyingCoin, MinFlyingCoins, MaxFlyingCoins);
            _coins.Fly(chest, hub.CoinsTarget, count, ChestCoinsStart, () =>
            {
                if (!hub.IsVisible)
                {
                    return; // backstop: Cancel runs when a level starts; the roll and the news belong to the hub
                }

                hub.RollCoins(from, to, RollTime);
                _announce = Tween.Delay(hub, AnnounceAfterCoins, shown =>
                {
                    if (shown.IsVisible)
                    {
                        AnnounceBottle(chapter, reward);
                    }
                });
            });
        }

        /// <summary>
        /// The hub is going away (a level starts, or the game shuts down): the chest's coins and its news stop with it.
        /// </summary>
        public void Cancel()
        {
            _coins.Cancel();
            if (_announce.isAlive)
            {
                _announce.Stop();
            }
        }

        public void Dispose() => Cancel();

        private void AnnounceBottle(int chapter, Reward reward)
        {
            _context.Ui.Popup.Open($"Bottle {chapter + 1} is full!", $"It goes on the shelf.\n{reward}", new List<PopupAction>
            {
                new PopupAction("Nice", UiStyle.Primary, () => _context.Ui.Popup.Close(), IconKind.Star)
            }, new[] { IconKind.Star, IconKind.Star, IconKind.Star }, 3, UiStyle.Gold);
        }

        /// <summary>Won levels stack from the bottom; the rest of the bottle is clear.</summary>
        private Color[] Layers(SandArtShelf shelf, int chapter, out int filled)
        {
            int length = shelf.Length(chapter);
            var layers = new Color[length];
            filled = 0;
            for (int i = 0; i < length; i++)
            {
                if (shelf.IsLayerFilled(chapter, i))
                {
                    layers[filled++] = LayerColor(chapter, i);
                }
            }

            for (int i = filled; i < length; i++)
            {
                layers[i] = Color.clear;
            }

            return layers;
        }

        /// <summary>
        /// Each bottle has its own pattern: a fixed walk through the sand colours. The step is never a multiple of
        /// the palette size, so two neighbouring layers never share a colour.
        /// </summary>
        private Color LayerColor(int chapter, int layer)
        {
            int count = Mathf.Max(1, _context.Config.SandColorCount);
            int step = count > 3 && count % 3 != 0 ? 3 : 1;
            int id = 1 + (chapter * 2 + layer * step) % count;
            return _context.Config.SandColor(id);
        }
    }
}
