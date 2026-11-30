using System;
using Hourglass.Gameplay.Board;
using Hourglass.Gameplay.Config;
using Hourglass.Gameplay.Input;
using Hourglass.Gameplay.Visual;
using Hourglass.Meta;
using Hourglass.Meta.Ads;
using Hourglass.Meta.Economy;
using Hourglass.Meta.Save;
using Hourglass.Meta.Time;
using Hourglass.Services.Ads;
using Hourglass.Services.Analytics;
using Hourglass.Services.Audio;
using Hourglass.Services.Iap;
using Hourglass.Services.Platform;
using Hourglass.UI.Flow;
using Hourglass.UI.Kit;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Hourglass.Bootstrap
{
    /// <summary>
    /// Composition root (a VContainer LifetimeScope). Every service is registered here and nowhere else; fakes
    /// stand in for ad, store and analytics SDKs behind their interfaces. Engine-free classes are built with
    /// factory lambdas, so their constructors are called directly (no reflection, nothing for IL2CPP to strip).
    /// Named "...CompositionRoot" because VContainer's editor overwrites new files ending in "LifetimeScope.cs"
    /// with its script template.
    /// </summary>
    public sealed class GameCompositionRoot : LifetimeScope
    {
        [SerializeField] private GameConfig _config;
        [SerializeField] private Camera _camera;
        [SerializeField] private BoardView _board;
        [SerializeField] private PointerInput _input;

        protected override void Configure(IContainerBuilder builder)
        {
            if (_config == null || _config.Levels == null || _camera == null || _board == null || _input == null)
            {
                Debug.LogError($"[{nameof(GameCompositionRoot)}] Missing scene references; run Hourglass > Setup > 3 Build Main Scene.", this);
                return;
            }

            GameConfig config = _config;
            builder.RegisterInstance(config);
            builder.RegisterComponent(_board);
            builder.RegisterComponent(_input);
            RegisterMeta(builder, config);
            RegisterMonetization(builder, config);
            RegisterPresentation(builder, config, _camera);
            builder.RegisterEntryPoint(r => new GameFlow(config, r.Resolve<PlayerProfile>(), r.Resolve<ISaveStorage>(),
                r.Resolve<IAnalytics>(), r.Resolve<DebuggableClock>(), r.Resolve<BoardRig>(),
                r.Resolve<MonetizationServices>(), r.Resolve<PresentationServices>()), Lifetime.Singleton);
        }

        private static void RegisterMeta(IContainerBuilder builder, GameConfig config)
        {
            builder.Register(_ => new DebuggableClock(), Lifetime.Singleton).AsSelf().As<IClock>();
            builder.Register(_ => new ResilientSaveStorage(new PlayerPrefsKeyValueStore(), new JsonSaveSerializer()), Lifetime.Singleton)
                .As<ISaveStorage>();
            builder.Register(_ => config.Economy.ToRules(), Lifetime.Singleton);
            builder.Register(r => new PlayerProfile(r.Resolve<ISaveStorage>(), r.Resolve<IClock>(), r.Resolve<EconomyRules>(),
                config.Levels.Count, TimeZoneInfo.Local.GetUtcOffset(DateTime.UtcNow)), Lifetime.Singleton);
            builder.Register(_ => new ConsoleAnalytics(), Lifetime.Singleton).As<IAnalytics>();
        }

        private static void RegisterMonetization(IContainerBuilder builder, GameConfig config)
        {
            builder.Register(_ => new InterstitialPolicy(config.Ads.GraceLevels, config.Ads.LevelsBetween,
                TimeSpan.FromSeconds(config.Ads.MinSecondsBetween)), Lifetime.Singleton);
            // Swapping in a real SDK: register it as IAds / IIap, drop the debug registrations and pass null for the
            // debug controls below (the panel then hides their buttons and no simulated ad overlay is drawn).
            builder.Register(_ => new FakeAds(), Lifetime.Singleton).As<IAds>().As<IAdsDebug>();
            builder.Register(_ => new FakeIap(), Lifetime.Singleton).As<IIap>().As<IIapDebug>();
            builder.Register(r => new PurchaseFulfiller(r.Resolve<PlayerProfile>()), Lifetime.Singleton);
            builder.Register(r => new MonetizationServices(r.Resolve<IAds>(), r.Resolve<IIap>(), r.Resolve<PurchaseFulfiller>(),
                r.Resolve<InterstitialPolicy>(), r.Resolve<IAdsDebug>(), r.Resolve<IIapDebug>()), Lifetime.Singleton);
        }

        private static void RegisterPresentation(IContainerBuilder builder, GameConfig config, Camera worldCamera)
        {
            builder.Register(_ => new ProceduralSoundService(config.Sounds), Lifetime.Singleton).As<ISoundService>();
            builder.Register(_ => new StubHaptics(), Lifetime.Singleton).As<IHaptics>();
            builder.Register(_ => new SpriteFactory(), Lifetime.Singleton);
            builder.Register(r => new UiKit(r.Resolve<SpriteFactory>(), config), Lifetime.Singleton);
            builder.Register(r => new PresentationServices(r.Resolve<UiKit>(), r.Resolve<SpriteFactory>(),
                r.Resolve<ISoundService>(), r.Resolve<IHaptics>()), Lifetime.Singleton);
            // The presenter is its own registration: it is IDisposable, and only what the container builds and
            // returns is disposed by it on teardown (its unsubscriptions from the view and input run there).
            builder.Register(r =>
            {
                var board = r.Resolve<BoardView>();
                board.Initialize(r.Resolve<SpriteFactory>(), config, worldCamera);
                var input = r.Resolve<PointerInput>();
                input.Initialize(worldCamera);
                return new BoardPresenter(board, input, r.Resolve<ISoundService>(), r.Resolve<IHaptics>());
            }, Lifetime.Singleton);
            builder.Register(r => new BoardRig(r.Resolve<BoardView>(), r.Resolve<BoardPresenter>(), r.Resolve<PointerInput>(),
                worldCamera), Lifetime.Singleton);
        }
    }
}
